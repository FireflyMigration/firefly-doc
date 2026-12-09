using System;
using System.Collections.Generic;
using System.Text;
using EnvDTE;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.Types;
using Firefly.Box;

namespace WizardOfOz.Witch.DataAccess
{
    interface DataProviderRow
    {
        void SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups();
        void UpdateDatabaseAcordingToValues();
        void DoUpdateOrInsertOnSavingRow();
        void DoDeleteOnSavingRow();
        void Delete();
        void Lock(Action callIfRowDoesNotExist, bool checkForChanges);
        bool IsNewRow();
        void ReloadRowData(Action callIfRowDoesNotExist);
        void ReloadRowDataAndIgnoreExceptions();
        bool IsEqualTo(DataProviderRow b);
        void Unlock();
        void LockAndIgnoreExceptions();
        bool HasJoins();
        DataRowFilter GetFilterChecker();
        void AddEqualToColumn(ColumnBase parentIdColumn, ColumnBase columnToTakeTheValueFrom,FilterCollection fc);
    }
    class DataProviderRowComparer
    {
        public static bool AreRowsSame(DataProviderRow a, DataProviderRow b)
        {
            if (a == b) return true;
            if (a == null || b == null) return false;
            return a.IsEqualTo(b);
        }
    }

    class DummyDataProviderRow : DataProviderRow
    {

        DummyDataProviderRow()
        {
        }

        public static DummyDataProviderRow Instance { get { return new DummyDataProviderRow(); } }

        public void SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups()
        {
        }

        public void UpdateDatabaseAcordingToValues()
        {
        }

        public void Delete()
        {
        }

        public void Lock(Action callIfRowDoesNotExist, bool checkForChanges)
        {

        }

        public bool IsNewRow()
        {
            return false;
        }

        public void ReloadRowData(Action callIfRowDoesNotExist)
        {

        }

        public void ReloadRowDataAndIgnoreExceptions()
        {
        }

        public bool IsEqualTo(DataProviderRow b)
        {
            return false;
        }

        public void Unlock()
        {
        }

        public void LockAndIgnoreExceptions()
        {
        }

        public bool HasJoins()
        {
            return false;
        }

        public DataRowFilter GetFilterChecker()
        {
            return DummyDataRowFitler.Instance;
        }

        public void AddEqualToColumn(ColumnBase parentIdColumn, ColumnBase columnToTakeTheValueFrom, FilterCollection fc)
        {
            
        }

        public void DoUpdateOrInsertOnSavingRow()
        {
            
        }

        public void DoDeleteOnSavingRow()
        {
            
        }
    }

    class DummyNewDataProviderRow : DataProviderRow
    {
        public void SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups()
        {
        }

        public void UpdateDatabaseAcordingToValues()
        {
            _updated = true;
        }

        public void Delete()
        {
            _updated = true;
        }

        public void Lock(Action callIfRowDoesNotExist, bool checkForChanges)
        {
        }
        public void DoUpdateOrInsertOnSavingRow()
        {

        }

        public void DoDeleteOnSavingRow()
        {

        }

        bool _updated = false;
        public bool IsNewRow()
        {
            return !_updated;
        }

        public void ReloadRowData(Action callIfRowDoesNotExist)
        {
        }

        public void ReloadRowDataAndIgnoreExceptions()
        {
        }

        public bool IsEqualTo(DataProviderRow b)
        {
            return false;
        }

        public void Unlock()
        {
        }

        public void LockAndIgnoreExceptions()
        {
        }

        public bool HasJoins()
        {
            return false;
        }

        public DataRowFilter GetFilterChecker()
        {
            return DummyDataRowFitler.Instance;
        }

        public void AddEqualToColumn(ColumnBase parentIdColumn, ColumnBase columnToTakeTheValueFrom, FilterCollection fc)
        {
            
        }
    }
}
