using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box;
using Firefly.Box.Advanced;
using WizardOfOz.Witch.Engine;

namespace Firefly.Box
{
    /// <summary>
    /// Represents the Task locking strategy
    /// </summary>
    public enum LockingStrategy
    {
        /// <summary>
        /// A lock will never occur
        /// </summary>
        None,
        /// <summary>
        /// A lock will start immediately after the row is loaded
        /// </summary>
        OnRowLoading,
        /// <summary>
        /// A lock will start before the row is saved to the database and after the row saving event
        /// </summary>
        OnRowSaving,
        /// <summary>
        /// A lock will start when the row is changed. See <see cref="UIController.RowChanged"/> for more information.
        /// </summary>
        OnUserEdit
    }
}

namespace WizardOfOz.Witch.DataAccess
{
    interface ILockingStrategy : IDisposable
    {
        void StartOfRow();
        void RowAboutToBeSavedToDB();
        void UserEdit();
        void Loaded(object context, DataProviderRow row, Action reloadColumnData);
        void LockCurrentRow();
        void RowWasLeft();
        void AboutToRunSavingRow();
        bool LockAllRows(Func<bool> inTransaction, bool isForRelation);
        bool ShouldRollbackOnUndoAndRowTransaction(Activities activity, bool suppressLockingInBrowseMode);
        void RelationRowUnloaded(DataProviderRow row);
    }

    class DummyLockingStrategy : ILockingStrategy
    {
        public void StartOfRow()
        {
        }

        public void RowAboutToBeSavedToDB()
        {
        }

        public void UserEdit()
        {
        }

        public void Loaded(object context, DataProviderRow row, Action reloadColumnData)
        {
        }

        public void LockCurrentRow()
        {
        }

        public void RowWasLeft()
        {

        }

        public void AboutToRunSavingRow()
        {

        }

        public bool LockAllRows(Func<bool> inTransaction, bool isForRelation)
        {
            return false;
        }

        public void Dispose()
        {
        }

        public bool ShouldRollbackOnUndoAndRowTransaction(Activities activity, bool suppressLockingInBrowseMode)
        {
            return false;
        }

        public void RelationRowUnloaded(DataProviderRow row)
        {
        }
    }

    interface RowLocker
    {
        void Lock(DataProviderRow row, bool CheckForChanges);
        void StartOfRow();
        void Unlock();
        bool AllowLock();
        void AfterLockWithCheckChanges();
        void UnlockRelatedRow(DataProviderRow row);
    }
    class LockDoesntMatchTransactionScope : Exception
    {
        public LockDoesntMatchTransactionScope(TransactionScopes trans, LockingStrategy locking)
            : base(
            string.Format("{0} transaction scope doesn't match {1} locking strategy", trans.ToString(), locking))
        {
        }
    }
    class Locking
    {
        public static ILockingStrategy Create(LockingStrategy strategy, RowLocker locker)
        {
            switch (strategy)
            {
                case LockingStrategy.None:
                    return new NoneRowLocking(locker);
                case LockingStrategy.OnRowLoading:
                    return new OnRowLoaded(locker);
                case LockingStrategy.OnRowSaving:
                    return new OnRowSaveToDatabase(locker);
                case LockingStrategy.OnUserEdit:
                    return new OnUserInput(locker);
                default:
                    throw new Error.DidNotAnticipateThis();
            }
        }
        class NoneRowLocking : lockingBase
        {
            internal NoneRowLocking(RowLocker locker)
                : base(locker)
            {
            }
            public override void StartOfRow()
            {

            }
            public override void Loaded(object context, DataProviderRow row, Action reloadColumnData)
            {

            }
            public override void LockCurrentRow()
            {
                throw new InvalidOperationException("Rows cannot be locked when row locking is set to None");
            }

            public override void RowWasLeft()
            {
            }

            public override bool LockAllRows(Func<bool> inTransaction, bool isForRelation)
            {
                return false;
            }
        }

        class lockingBase : ILockingStrategy
        {
            protected RowLocker _locker;
            protected bool _isRowLocked = false;
            protected bool _parkedOnRow = false;

            Dictionary<object, DataProviderRow> _rowsToLock = new Dictionary<object, DataProviderRow>();

            internal lockingBase(RowLocker locker)
            {
                _locker = locker;
            }
            public virtual bool ShouldRollbackOnUndoAndRowTransaction(Activities activity, bool suppressLockingInBrowseMode)
            {
                return true;
            }

            public virtual void StartOfRow()
            {
                _locker.StartOfRow();
                _isRowLocked = false;
                _rowsToLock.Clear();
                if (_parkedOnRow)
                    throw new InvalidOperationException();
                _parkedOnRow = true;
            }
            public virtual void RowAboutToBeSavedToDB()
            {

            }

            public virtual void UserEdit()
            {

            }
            public void RelationRowUnloaded(DataProviderRow row)
            {
                _locker.UnlockRelatedRow(row);
                foreach (var r in _rowsToLock)
                {
                    if (r.Value == row)
                    {
                        _rowsToLock.Remove(r.Key);
                        break;
                    }
                }
            }

            public virtual void Loaded(object context, DataProviderRow row, Action reloadColumnData)
            {
                if (_isRowLocked)
                    _locker.Lock(row, false);
                else
                    if (_parkedOnRow)
                    _rowsToLock[context] = row;
            }

            public virtual void LockCurrentRow()
            {
                if (!_isRowLocked && _parkedOnRow)
                {
                    _isRowLocked = true;

                    try
                    {
                        foreach (var row in _rowsToLock.Values)
                        {
                            _locker.Lock(row, true);
                        }
                        _locker.AfterLockWithCheckChanges();
                    }
                    catch
                    {
                        _isRowLocked = false;
                        _locker.Unlock();
                        throw;
                    }
                }
            }

            public virtual void RowWasLeft()
            {
                _parkedOnRow = false;
                _isRowLocked = false;
                _locker.Unlock();
            }

            public virtual void AboutToRunSavingRow()
            {

            }

            public virtual bool LockAllRows(Func<bool> inTransaction, bool isForRelation)
            {
                return _isRowLocked && _locker.AllowLock(); ;
            }

            public virtual void Dispose()
            {

            }


        }
        class OnUserInput : lockingBase
        {
            public OnUserInput(RowLocker locker)
                : base(locker)
            {
            }

            public override void UserEdit()
            {
                base.LockCurrentRow();
            }

            public override void AboutToRunSavingRow()
            {
                /*  if (!_isRowLocked)
                      LockCurrentRow();*/
            }
            public override void RowAboutToBeSavedToDB()
            {
                if (!_isRowLocked)
                    LockCurrentRow();
            }
        }
        class OnRowSaveToDatabase : lockingBase
        {
            public OnRowSaveToDatabase(RowLocker locker)
                : base(locker)
            {
            }
            public override void RowAboutToBeSavedToDB()
            {
                base.LockCurrentRow();
                base.RowAboutToBeSavedToDB();
            }
        }
        class OnRowLoaded : lockingBase
        {
            public OnRowLoaded(RowLocker locker)
                : base(locker)
            {
            }
            public override bool ShouldRollbackOnUndoAndRowTransaction(Activities activity, bool suppressLockingInBrowseMode)
            {
                if (suppressLockingInBrowseMode && activity == Activities.Browse)
                    return true;
                return false;
            }

            public override void Loaded(object context, DataProviderRow row, Action reloadColumnData)
            {
                if (!_parkedOnRow)
                    return;
                _locker.Lock(row, false);
                reloadColumnData();
            }

            public override bool LockAllRows(Func<bool> inTransaction, bool isForRelation)
            {
                return (isForRelation && _parkedOnRow || !isForRelation && inTransaction()) && _locker.AllowLock();
            }
        }
    }


}
