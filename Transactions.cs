using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.Engine;
using Firefly.Box.Testing;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;

namespace Firefly.Box.DataAccess.Transactions
{
    interface TaskInCallStackForTransaction
    {
        void DoOnParentTransaction(System.Action<TaskTransactionContainer> parentTrans);
        void DoOnCurrentActiveTaskTransactionInCallstack(Action<TaskTransactionContainer> container);
        void RollbackHappened();
        void RecoverFromRowLevelExceptionWithoutRollback();
        bool UseChildTransaction();
        void AddStateTo(Action<SavedState> add);
    }
    interface Transaction
    {
        void OpenTransaction(TransactionTypeStrategy transactionTypeStrategy, MonitoredDatabaseClient monitorClient);
        void IsThereAnOpenTransaction(Action<Transaction, TransactionType> yes);
        void AParentTransactionWasOpened(DbTransaction t, MonitoredDatabaseClient monitorClient);
        void RollbackIfYouAreARootTransaction();
        void Commit(MonitoredDatabaseClient monitorClient);

        void AProviderWasAdded(TransactionProvider provider, MonitoredDatabaseClient monitorClient);
        void Catched(RollbackException e, Action callMeIfYouRollbacked);
        IRowsSource WrapRowsSource(IRowsSource wrapMe);
        bool IsOptimisticConcurrencyRequired();
    }

    class TaskTransactionContainer
    {
        Transaction _transaction;
        TaskInCallStackForTransaction _task;
        List<TransactionProvider> _providers = new List<TransactionProvider>();


        public TaskTransactionContainer(TaskInCallStackForTransaction task)
        {
            _task = task;

            _transaction = new WithinTransaction(this);
        }
        public void DoOnCurrentTransactionIfUseChildTransaction(System.Action<Transaction> whatToDo)
        {
            if (_task.UseChildTransaction())
                _task.DoOnCurrentActiveTaskTransactionInCallstack(y => whatToDo(y._transaction));
        }

        public void DoOnParentTransaction(System.Action<Transaction> whatToDo)
        {
            _task.DoOnParentTransaction(
                delegate (TaskTransactionContainer obj)
                {
                    whatToDo(obj._transaction);
                });
        }


        public void AddTransactionProvider(TransactionProvider provider, MonitoredDatabaseClient monitorClient)
        {
            _providers.Add(provider);
            _transaction.AProviderWasAdded(provider, monitorClient);
        }


        public void StartTransaction(TransactionTypeStrategy transactionTypeStrategy, MonitoredDatabaseClient monitorClient)
        {
            _transaction.OpenTransaction(transactionTypeStrategy, monitorClient);
        }

        public void Commit(MonitoredDatabaseClient monitorClient)
        {
            _transaction.Commit(monitorClient);
        }

        public void RunMonitoredCommand(Action command, TransactionRollbackDelegate callMeIfYouRollbacked)
        {
            try
            {
                command();
            }
            catch (RollbackException e)
            {
                _transaction.Catched(e, delegate () { callMeIfYouRollbacked(e.Recover); });
            }
            catch (Exception)
            {
                _transaction.RollbackIfYouAreARootTransaction();
                throw;
            }
        }

        public void RollbackIfYouAreARootTransaction()
        {
            _transaction.RollbackIfYouAreARootTransaction();
        }

        public void RunRecoverableMonitoredCommand(Action command, Action callMeIfYouRollbacked, bool throwExceptionIfNotRecover)
        {
            try
            {
                command();
            }
            catch (RollbackException e)
            {
                if (throwExceptionIfNotRecover && !e.Recover)
                {
                    _transaction.Catched(e, () => { });
                    throw;
                }
                else
                    _transaction.Catched(e, callMeIfYouRollbacked);
            }
        }

        public bool InTransaction
        {
            get
            {
                var result = false;
                _transaction.IsThereAnOpenTransaction(delegate { result = true; });
                return result;
            }
        }

        public void AssertRootTransaction()
        {
            Should.InstanceOfType(typeof(DbTransaction), _transaction);
        }

        public void AssertSubTransaction()
        {
            Should.InstanceOfType(typeof(WithinTransaction), _transaction);
        }

        public void DoOnCurrentActiveTaskTransactionInCallstack(System.Action<TaskTransactionContainer> doOnContainer)
        {
            _task.DoOnCurrentActiveTaskTransactionInCallstack(doOnContainer);
        }

        public void AParentTransactionWasOpened(DbTransaction t, MonitoredDatabaseClient monitorClient)
        {
            AddTransactionMembersTo(t, monitorClient);
            _transaction.AParentTransactionWasOpened(t, monitorClient);

        }

        public void SetTransaction(Transaction transaction)
        {
            _transaction = transaction;

        }

        public void AddTransactionMembersTo(DbTransaction transaction, MonitoredDatabaseClient monitorClient)
        {
            foreach (TransactionProvider provider in _providers)
            {
                provider.AddActiveTransactionTo(transaction, monitorClient);
            }
        }
        TaskTransactionalEntitiesInfo _myTransactionInfo = null;
        public void CallMeIfYouHaveATransactionalEntitiy(EntityTransactionInfo andTellMeIfLocksAreOn)
        {
            if (_myTransactionInfo == null)
            {
                _myTransactionInfo = new TaskTransactionalEntitiesInfo();
                foreach (TransactionProvider provider in _providers)
                {
                    provider.CallMeIfYouHaveTransactions(_myTransactionInfo);
                }
            }
            _myTransactionInfo.CallMeIfYouHaveTransactions(andTellMeIfLocksAreOn);


        }

        public void RollbackHappened()
        {
            _task.RollbackHappened();
        }

        public IRowsSource WrapRowsSource(IRowsSource wrapMe)
        {
            return _transaction.WrapRowsSource(wrapMe);
        }

        public bool IsOptimisticConcurrencyRequired()
        {
            return _transaction.IsOptimisticConcurrencyRequired();
        }

        public void RecoverFromRowLevelExceptionWithoutRollback()
        {
            _task.RecoverFromRowLevelExceptionWithoutRollback();
        }

        internal void AddStateTo(Action<SavedState> add)
        {
            _task.AddStateTo(add);
        }
    }

    class DbTransaction : Transaction, ITransactionCollector
    {
        TaskTransactionContainer _task;

        readonly List<ITransaction> _members = new List<ITransaction>();
        readonly HashSet<ITransaction> _membersForContains = new HashSet<ITransaction>();
        SavedStateClass _state = new SavedStateClass();
        public DbTransaction(TaskTransactionContainer task)
        {
            _task = task;
            _task.AddStateTo(_state.Add);


        }
        public void Add(ITransaction member)
        {
            if (_membersForContains.Contains(member))
                return;
            _members.Add(member);
            _membersForContains.Add(member);
        }

        public void OpenTransaction(TransactionTypeStrategy transactionTypeStrategy, MonitoredDatabaseClient monitorClient)
        {
            throw new Error.ShouldntHappen("a transaction is already open");
        }

        public void IsThereAnOpenTransaction(Action<Transaction, TransactionType> yes)
        {
            yes(this, TransactionType.Database);
        }

        public void AParentTransactionWasOpened(DbTransaction t, MonitoredDatabaseClient monitorClient)
        {
            if (t == this)
                return;
            ResetTransaction();
            _task.DoOnParentTransaction(
                delegate (Transaction obj)
                {
                    obj.AParentTransactionWasOpened(t, monitorClient);
                });
        }


        void Rollback(bool ignoreExceptions)
        {
            foreach (ITransaction member in _members)
                try
                {
                    member.Rollback();
                }
                catch
                {
                    if (!ignoreExceptions)
                        throw;
                }
            _state.Restore();
            ResetTransaction();
            _task.RollbackHappened();
        }
        void ResetTransaction()
        {
            _task.SetTransaction(new WithinTransaction(_task));
        }

        public void RollbackIfYouAreARootTransaction()
        {
            Rollback(true);
        }

        public void Commit(MonitoredDatabaseClient monitorClient)
        {
            var monitor = new MonitoredDatabaseRunnerClass(monitorClient, null);
            foreach (ITransaction member in _members)
            {
                try
                {
                    monitor.RunQuery(new CommitMonitoredCommand(member), false);
                }
                catch (Exception)
                {
                    break;
                }
            }
            ResetTransaction();
        }

        class CommitMonitoredCommand : RunMonitoredCommand
        {
            ITransaction _transaction;

            public CommitMonitoredCommand(ITransaction transaction)
            {
                _transaction = transaction;
            }

            public void Run()
            {
                _transaction.Commit();
            }
        }

        public void AProviderWasAdded(TransactionProvider provider, MonitoredDatabaseClient monitorClient)
        {
            provider.AddActiveTransactionTo(this, monitorClient);
        }

        public void Catched(RollbackException e, Action callMeIfYouRollbacked)
        {
            Rollback(true);
            callMeIfYouRollbacked();
        }

        public IRowsSource WrapRowsSource(IRowsSource wrapMe)
        {
            return wrapMe;
        }

        public bool IsOptimisticConcurrencyRequired()
        {
            return false;
        }
    }
    class WithinTransaction : Transaction
    {
        TaskTransactionContainer _container;

        public WithinTransaction(TaskTransactionContainer task)
        {
            _container = task;
        }

        public void OpenTransaction(TransactionTypeStrategy transactionTypeStrategy, MonitoredDatabaseClient monitorClient)
        {
            var tt = TransactionType.Inherit;
            _container.DoOnParentTransaction(obj => obj.IsThereAnOpenTransaction((t, type) => tt = type));
            transactionTypeStrategy.OpenTransaction(tt, _container, monitorClient);
        }

        public void IsThereAnOpenTransaction(Action<Transaction, TransactionType> yes)
        {
            _container.DoOnParentTransaction(
                delegate (Transaction obj)
                {
                    obj.IsThereAnOpenTransaction(yes);
                });
        }

        public void AParentTransactionWasOpened(DbTransaction t, MonitoredDatabaseClient monitorClient)
        {
            _container.DoOnParentTransaction(
                delegate (Transaction obj)
                {
                    obj.AParentTransactionWasOpened(t, monitorClient);
                });
        }

        public void RollbackIfYouAreARootTransaction()
        {

        }

        public void Commit(MonitoredDatabaseClient monitorClient)
        {

        }

        public void AProviderWasAdded(TransactionProvider provider, MonitoredDatabaseClient monitorClient)
        {
            _container.DoOnParentTransaction(
                delegate (Transaction obj)
                {
                    obj.AProviderWasAdded(provider, monitorClient);
                });
        }

        public void Catched(RollbackException e, Action callMeIfYouRollbacked)
        {
            IsThereAnOpenTransaction(delegate { throw e; });
            callMeIfYouRollbacked();
        }

        public IRowsSource WrapRowsSource(IRowsSource wrapMe)
        {
            var result = wrapMe;
            _container.DoOnParentTransaction(transaction => result = transaction.WrapRowsSource(wrapMe));
            return result;
        }

        public bool IsOptimisticConcurrencyRequired()
        {
            var result = false;
            _container.DoOnParentTransaction(transaction => result = transaction.IsOptimisticConcurrencyRequired());
            return result;
        }
    }

}
