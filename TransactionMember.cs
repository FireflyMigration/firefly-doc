using System;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.DataAccess.Transactions;
using Firefly.Box.Engine;
using WizardOfOz.Witch.DataAccess;

namespace Firefly.Box
{
    /// <summary>
    /// Represents the deferent types of transaction scopes. See <Transactions/>
    /// </summary>
    public enum TransactionScopes
    {
        /// <summary>
        /// Represents a row transaction scope. The transaction will begin before the LeaveRow event, and will end after the row was saved to the database.
        /// </summary>
        LeaveRow,

        /// <summary>
        /// Represents a row transaction scope. The transaction will begin before the SavingRow event - only if the row was changed, and will end after the row was saved to the database.
        /// </summary>
        SavingRow,

        /// <summary>
        /// Represents a row transaction scope. The transaction will begin before the row is saved to the database and will end immediately afterwards.
        /// </summary>
        SaveToDatabase,

        /// <summary>
        /// No Transaction will be used for this process
        /// </summary>
        None,

        /// <summary>
        /// Represents an on lock transaction scope. The transaction will begin before The lock is initiated (according to the <see name="LockingStrategy"/>
        ///  and end after the row was saved to the database.
        /// </summary>
        RowLocking,

        /// <summary>
        /// Represents a row transaction scope. The transaction will begin before the EnterRow event, and will end after the row was saved to the database.
        /// </summary>
        Row,

        /// <summary>
        /// Represents a task transaction scope. This transaction scope includes the entire task. The transaction will begin before the Start event, and end after the End event. 
        /// </summary>
        Task,
        /// <summary>
        /// Represents a task transaction scope. Availabe only in <t_BusinessProcess/>. This transaction scope includes the all the rows in the group specified. The transaction will begin before the Enter event, and end after the Leave event. 
        /// </summary>
        Group

    }



    /// <summary>
    /// The base class for all transaction scope classes. Please use one of the deriving inner classes
    /// </summary>
    internal abstract class TransactionScopesStrategy
    {
        internal static TransactionScopesStrategy CreateTransactionScopesStrategy(TaskTransactionManager tm,
            TransactionScopes transactionScope)
        {
            TransactionScopesStrategy result = null;
            switch (transactionScope)
            {
                case TransactionScopes.LeaveRow:
                    result = new TransactionScopesStrategy.BeforeLeaveRow();
                    break;
                case TransactionScopes.SavingRow:
                    result = new TransactionScopesStrategy.BeforeSavingRow();
                    break;
                case TransactionScopes.SaveToDatabase:
                    result = new TransactionScopesStrategy.BeforeSaveToDatabase();
                    break;
                case TransactionScopes.None:
                    result = new TransactionScopesStrategy.None();
                    break;
                case TransactionScopes.RowLocking:
                    result = new TransactionScopesStrategy.OnLock();
                    break;
                case TransactionScopes.Row:
                    result = new TransactionScopesStrategy.Row();
                    break;
                case TransactionScopes.Task:
                    result = new TransactionScopesStrategy.Task();
                    break;
                case TransactionScopes.Group:
                    result = new TransactionScopesStrategy.Group();
                    break;
                default:
                    throw new System.Exception("Unknon Transaction Scopes");
            }
            result._transactionManager = tm;
            return result;
        }

        protected TransactionScopesStrategy() { }

        protected TaskTransactionManager _transactionManager;

        internal virtual void SetTransactionScopeGroup(Firefly.Box.Group transactionGroup)
        {
        }
        internal virtual void BeforeEnterRow()
        {

        }

        internal virtual void AfterRowWasSaved()
        {
        }
        internal virtual void BeforeLeaveRowHappens()
        {
        }
        public virtual void BeforeSavingRowHappens()
        {

        }
        internal abstract void CheckLockingStrategy(LockingStrategy RowLocking);

        internal abstract void RunMonitoredRowLevelCommand(Action command, Action callMeIfYouRollbacked);

        internal abstract void UserAskedToUndo(bool doRollback);

        internal abstract void RunMonitoredTaskLevelCommand(Action action);
        internal virtual void BeforeLockRow()
        {
        }
        internal virtual void RowAboutToBeSavedToDB()
        {

        }

        /// <summary>
        /// No Transaction will be used for this process
        /// </summary>
        class None : TransactionScopesStrategy
        {
            internal override void RunMonitoredRowLevelCommand(Action command, Action callMeIfYouRollbacked)
            {

                _transactionManager.RunRecoverableMonitoredCommand(command, callMeIfYouRollbacked, false);
            }

            internal override void UserAskedToUndo(bool suppressRollbackInRowTransaction)
            {

            }
            internal override void RunMonitoredTaskLevelCommand(Action action)
            {
                _transactionManager.RunMonitoredCommand(action,
                   delegate
                   {
                   });
            }

            internal override void CheckLockingStrategy(LockingStrategy RowLocking)
            {
                if (RowLocking == LockingStrategy.None)
                    return;
                throw new LockDoesntMatchTransactionScope(TransactionScopes.None, RowLocking);
            }
        }
        class Group : TransactionScopesStrategy
        {
            public Group()
            {
            }

            internal override void CheckLockingStrategy(LockingStrategy RowLocking)
            {

            }

            internal override void RunMonitoredRowLevelCommand(Action command, Action callMeIfYouRollbacked)
            {
                command();
            }

            internal override void UserAskedToUndo(bool suppressRollbackInRowTransaction)
            {

            }

            internal override void RunMonitoredTaskLevelCommand(Action action)
            {
                _transactionManager.RunMonitoredCommand(action,
                                                        delegate (bool recover)
                                                        {
                                                        });
            }
            public override void GroupEnter(Firefly.Box.Group group)
            {
                if (group == _group)
                    _transactionManager.StartTransaction(false);
            }
            public override void GroupLeave(Firefly.Box.Group group)
            {
                if (group == _group)
                    _transactionManager.Commit();
            }

            Firefly.Box.Group _group;
            internal override void SetTransactionScopeGroup(Box.Group transactionGroup)
            {
                _group = transactionGroup;
            }
        }
        /// <summary>
        /// Represents a task transaction scope. The transaction will begin before the <see cref="Task.Start"/> event, and end after the <see cref="Task.End"/> event.
        /// </summary>
        class Task : TransactionScopesStrategy
        {
            public Task()
            {
            }

            internal override void RunMonitoredRowLevelCommand(Action command, Action callMeIfYouRollbacked)
            {
                command();
            }

            internal override void UserAskedToUndo(bool suppressRollbackInRowTransaction)
            {

            }

            internal override void RunMonitoredTaskLevelCommand(Action action)
            {
                bool rerun = true;
                while (rerun)
                {
                    rerun = false;
                    try
                    {
                        _transactionManager.StartTransaction(false);
                    }
                    catch (RollbackException e)
                    {
                        return;
                    }
                    bool rollbacked = false;
                    _transactionManager.RunMonitoredCommand(action,
                                                            delegate (bool recover)
                                                            {
                                                                rollbacked = true;
                                                                rerun = recover;
                                                            });
                    if (!rollbacked)
                        _transactionManager.Commit();
                }
            }
            internal override void CheckLockingStrategy(LockingStrategy RowLocking)
            {
            }
        }
        /// <summary>
        /// Represents a row transaction scope. The transaction will begin before the <see cref="Task.EnterRow"/> event, and end after the row was saved to the database.
        /// </summary>
        class Row : TransactionScopesStrategy
        {
            /// <summary>
            /// Determines what to do when a rollback happens.
            /// </summary>
            public Row()
            {
            }
            internal override void BeforeEnterRow()
            {
                _transactionManager.StartTransaction(false);
            }
            internal override void AfterRowWasSaved()
            {
                _transactionManager.Commit();
            }
            internal override void RunMonitoredRowLevelCommand(Action command, Action callMeIfYouRollbacked)
            {
                _transactionManager.RunRecoverableMonitoredCommand(command, callMeIfYouRollbacked, true);
            }
            internal override void UserAskedToUndo(bool rollback)
            {
                if (rollback)
                    _transactionManager.RollbackIfYouAreARootTransaction();
                else
                    _transactionManager.Commit();

            }
            internal override void RunMonitoredTaskLevelCommand(Action action)
            {
                _transactionManager.RunMonitoredCommand(action,
                    delegate
                    {
                    });
            }

            internal override void CheckLockingStrategy(LockingStrategy RowLocking)
            {
            }

            
        }
        /// <summary>
        /// Represents an on lock transaction scope. The transaction will begin before The lock is initiated (according to the <see name="LockingStrategy"/>
        ///  and end after the row was saved to the database.
        /// </summary>
        class OnLock : Row
        {
            /// <summary>
            /// Determines what to do when a rollback happens.
            /// </summary>
            public OnLock()
                : base()
            {

            }
            internal override void UserAskedToUndo(bool suppressRollbackInRowTransaction)
            {
                _transactionManager.Commit();
            }

            internal override void BeforeEnterRow()
            {
            }
            internal override void BeforeLockRow()
            {
                _transactionManager.StartTransaction(true);
            }
        }
        /// <summary>
        /// Represents a row transaction scope. The transaction will begin before the <see cref="Task.LeaveRow"/> event, and end after the row was saved to the database.
        /// </summary>
        class BeforeLeaveRow : Row
        {
            /// <summary>
            /// Determines what to do when a rollback happens.
            /// </summary>
            public BeforeLeaveRow()
                : base()
            {
            }

            internal override void BeforeEnterRow()
            {
                _inTrans = false;
            }

            bool _inTrans = false;
            internal override void BeforeLeaveRowHappens()
            {
                if (_inTrans)
                    return;

                _transactionManager.StartTransaction(false);
                _inTrans = true;
            }
            internal override void CheckLockingStrategy(LockingStrategy RowLocking)
            {
                if (RowLocking == LockingStrategy.OnRowSaving || RowLocking == LockingStrategy.None)
                    return;
                throw new LockDoesntMatchTransactionScope(TransactionScopes.LeaveRow, RowLocking);
            }

        }


        class BeforeSavingRow : Row
        {
            /// <summary>
            /// Determines what to do when a rollback happens.
            /// </summary>
            public BeforeSavingRow()
                : base()
            {
            }

            internal override void BeforeEnterRow()
            {
                _inTrans = false;
            }

            bool _inTrans = false;


            public override void BeforeSavingRowHappens()
            {
                if (_inTrans)
                    return;

                _transactionManager.StartTransaction(false);
                _inTrans = true;
            }

            internal override void CheckLockingStrategy(LockingStrategy RowLocking)
            {
                if (RowLocking == LockingStrategy.OnRowSaving || RowLocking == LockingStrategy.None)
                    return;
                throw new LockDoesntMatchTransactionScope(TransactionScopes.SavingRow, RowLocking);
            }

        }        /// <summary>
        /// Represents a row transaction scope. The transaction will begin before the row is saved to the database and will end immediately afterwards.
        /// </summary>
        class BeforeSaveToDatabase : Row
        {
            /// <summary>
            /// Determines what to do when a rollback happens.
            /// </summary>
            public BeforeSaveToDatabase()
                : base()
            {
            }

            internal override void BeforeEnterRow()
            {
                _inTrans = false;
            }
            bool _inTrans = false;
            internal override void RowAboutToBeSavedToDB()
            {

                if (_inTrans)
                    return;

                _transactionManager.StartTransaction(false);
                _inTrans = true;
            }
            internal override void CheckLockingStrategy(LockingStrategy RowLocking)
            {
                if (RowLocking == LockingStrategy.OnRowSaving || RowLocking == LockingStrategy.None)
                    return;
                throw new LockDoesntMatchTransactionScope(TransactionScopes.SaveToDatabase, RowLocking);
            }

        }


        public virtual void GroupEnter(Box.Group group)
        {

        }
        public virtual void GroupLeave(Box.Group group)
        {

        }

        


    }
}
namespace WizardOfOz.Witch.DataAccess
{




    interface TransactionProvider
    {
        void AddActiveTransactionTo(ITransactionCollector collector, MonitoredDatabaseClient monitorClient);
        void CallMeIfYouHaveTransactions(TaskTransactionalEntitiesInfo andTellMeIfLocksAreOn);
    }
    interface TaskTransactionManager
    {
        void StartTransaction(bool checkRowLocking);
        void Commit();
        void RunMonitoredCommand(Action command, TransactionRollbackDelegate callMeIfYouRollbacked);
        void RollbackIfYouAreARootTransaction();
        void RunRecoverableMonitoredCommand(Action command, Action callMeIfYouRollbacked, bool throwExceptionIfNotRecover);
    }

    interface TransactionStartStrategy
    {
        void StartTransaction(TaskRunContext context, bool checkLocking, Action yes);
        void ApplyLockingStrategy(Action yes);
        void CheckThatLockingIsInATransaction(Action yes);
    }
    class TransactionStartStrategyTrue : TransactionStartStrategy
    {
        public void ApplyLockingStrategy(Action yes)
        {
            yes();
        }

        public void CheckThatLockingIsInATransaction(Action yes)
        {
            yes();
        }

        public void StartTransaction(TaskRunContext context, bool checkLocking, Action yes)
        {
            yes();
        }
    }

    internal delegate void TransactionRollbackDelegate(bool recover);

}