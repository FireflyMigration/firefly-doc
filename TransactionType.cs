using System;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.DataAccess.Transactions;
using Firefly.Box.Engine;
using WizardOfOz.Witch.DataAccess;

namespace Firefly.Box
{
    public enum TransactionType
    {
        Database,
        Inherit,
        Virtual,
        NewVirtual
    }

    interface TransactionTypeStrategy
    {
        bool IgnoreSessionRowsSource();
        void OpenTransaction(TransactionType currentTransactionType, TaskTransactionContainer container, MonitoredDatabaseClient monitorClient);
        bool IgnoreConditionedTransactionStarter();
    }

    abstract class TransactionTypeStrategyBase : TransactionTypeStrategy
    {
        public static TransactionTypeStrategy Create(TransactionType fromEnum)
        {
            switch (fromEnum)
            {
                case TransactionType.Database:
                    return new TransactionTypeStrategyDatabase();
                case TransactionType.Inherit:
                    return new TransactionTypeStrategyInherit();
                case TransactionType.Virtual:
                    return new TransactionTypeStrategyVirtual();
                case TransactionType.NewVirtual:
                    return new TransactionTypeStrategyNewVirtual();
                default:
                    throw new ArgumentOutOfRangeException("fromEnum");
            }
        }

        public virtual bool IgnoreSessionRowsSource()
        {
            return false;
        }

        public abstract void OpenTransaction(TransactionType currentTransactionType, TaskTransactionContainer container, MonitoredDatabaseClient monitorClient);
        public virtual bool IgnoreConditionedTransactionStarter()
        {
            return false;
        }
    }

    class TransactionTypeStrategyDatabase : TransactionTypeStrategyBase
    {
        public override bool IgnoreSessionRowsSource()
        {
            return true;
        }

        public override void OpenTransaction(TransactionType currentTransactionType, TaskTransactionContainer container, MonitoredDatabaseClient monitorClient)
        {
            if (currentTransactionType == TransactionType.Database) return;
            bool abort = false;
            container.DoOnCurrentTransactionIfUseChildTransaction(//to reproduce stupid magic transaction bug W2524
                transaction =>
                {
                    transaction.IsThereAnOpenTransaction((openedTransaction, openedTransactionType) =>
                                                             {
                                                                 if (openedTransactionType == TransactionType.Database)
                                                                 {
                                                                     abort = true;
                                                                     container.AddTransactionMembersTo((DbTransaction)openedTransaction, monitorClient);
                                                                 }
                                                             });

                });
            if (abort)
                return;
            var t = new DbTransaction(container);
            container.SetTransaction(t);
            container.AddTransactionMembersTo(t, monitorClient);
            container.DoOnCurrentActiveTaskTransactionInCallstack(obj => obj.AParentTransactionWasOpened(t, monitorClient));
        }
    }

    abstract class TransactionTypeStrategyNonDatabaseBase : TransactionTypeStrategyBase
    {
        public override bool IgnoreSessionRowsSource()
        {
            return false;
        }
        public override bool IgnoreConditionedTransactionStarter()
        {
            return true;
        }
    }

    class TransactionTypeStrategyVirtual : TransactionTypeStrategyNonDatabaseBase
    {
        public override void OpenTransaction(TransactionType currentTransactionType, TaskTransactionContainer container, MonitoredDatabaseClient monitorClient)
        {
            if (currentTransactionType == TransactionType.Database)
                throw new Error.ShouldntHappen("Virtual transaction cannot start within a database transaction");

            if (currentTransactionType == TransactionType.Virtual) return;

            container.SetTransaction(new SessionTransaction(container));
        }
    }

    class TransactionTypeStrategyNewVirtual : TransactionTypeStrategyNonDatabaseBase
    {
        public override void OpenTransaction(TransactionType currentTransactionType, TaskTransactionContainer container, MonitoredDatabaseClient monitorClient)
        {
            container.SetTransaction(new SessionTransaction(container));
        }
    }

    class TransactionTypeStrategyInherit : TransactionTypeStrategyNonDatabaseBase
    {
        public override void OpenTransaction(TransactionType currentTransactionType, TaskTransactionContainer container, MonitoredDatabaseClient monitorClient)
        {
        }
    }
}
