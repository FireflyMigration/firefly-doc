using System;
using System.Windows.Forms;
using Firefly.Box.Data;
using WizardOfOz.Witch.DataAccess;
using Cursor = WizardOfOz.Witch.DataAccess.Cursor;

namespace WizardOfOz.Witch.Engine
{
    internal interface RowsNavigator:IDisposable
    {
        DataProviderRow CurrentRow { get;}
        void GoToBeforeStartOfRows();
        void GoToAfterEndOfRows();
        void SetPositionTo(DataProviderRow row, bool clearCache, CurrentRowRefetchStrategy currentRowRefetchStrategy);
        DataAccess.Cursor Cursor { get;}
        void InsertRowAfterCurrentPosition();
        void RemoveCurrentRow(bool andMoveBackOneRow);
        bool PositionOutsideKnownList();
        QueryResult FetchRowsThatMatchFilterOrAreAfterIt(FilterCondition filter, bool reverseParkOnRowOrder);
        SavedState SavePositionState();
        bool ShouldCreateANewRowIfAtEnd();
        int IndexOf(DataProviderRow row);
        DataProviderRow GetRowAt(int index);
        void ProvideStateForScrollBar(StateForScrollBar toMe);
        void PrepareForCollectStateForGrid(Action cacheCleared, Action reloadRowsWhileCollectingState);
        void RefreshDisplayedData(Action reloadDisplayedRows);
        void YouAreReplacing(RowsNavigator rowsNavigator);
        void AddRowToReloadTheNextTimeItBecomesCurrent(DataProviderRow row);
        bool ShouldReloadCurrentRow();
        void ReloadDataInInsertActivity(Action switchToUpdateActivity);
        void ActivateRowNavigationCommands(Action<RowNavigationCommandsActivator> listener);
        bool ShouldReloadEachRowDataWhenRefreshingDisplayedData();
        void DisablePagingCommands(ActionForDisablePagingCommands action);
        void ClearCache();
        bool CurrentRowIsLast();
        void ProvideStateForRerun(Action<object> toMe);
        void RestoreState(object state);
    }

    delegate void ActionForDisablePagingCommands(DataProviderRow firstRow, DataProviderRow lastRow);

    interface RowNavigationCommandsActivator
    {
        void EnableGotoNextRow(Action<bool> enable);
        void EnableGotoPreviousRow(Action<bool> enable);
    }
    class RowNavigationCommandsActivatorClass : RowNavigationCommandsActivator
    {
        bool _currentRowIsFirst;
        bool _currentRowIsLast;

        public RowNavigationCommandsActivatorClass(bool currentRowIsFirst, bool currentRowIsLast)
        {
            _currentRowIsFirst = currentRowIsFirst;
            _currentRowIsLast = currentRowIsLast;
        }

        public void EnableGotoNextRow(Action<bool> enable)
        {
            enable(!_currentRowIsLast);
        }

        public void EnableGotoPreviousRow(Action<bool> enable)
        {
            enable(!_currentRowIsFirst);
        }
    }
    delegate void StateForScrollBar(int index, int count, bool firstReached, bool lastReached);

    delegate void RefetchCurrentRow(bool reverseFetching, bool ifNotFoundGotoLastRow);

    interface CurrentRowRefetchStrategy
    {
        void Refetch(RefetchCurrentRow refech, Action doNotRefetch);
    }

    class DoNotRefetchCurrentRowRefetchStrategy : CurrentRowRefetchStrategy
    {
        public void Refetch(RefetchCurrentRow refech, Action doNotRefetch)
        {
            doNotRefetch();
        }
    }

    class RefechCurrentRowRefetchStrategy : CurrentRowRefetchStrategy
    {
        bool _reverseFetching;
        bool _ifNotFoundGotoLastRow;

        public RefechCurrentRowRefetchStrategy(bool reverseFetching, bool ifNotFoundGotoLastRow)
        {
            _reverseFetching = reverseFetching;
            _ifNotFoundGotoLastRow = ifNotFoundGotoLastRow;
        }

        public RefechCurrentRowRefetchStrategy(bool reverseFetching)
        {
            _reverseFetching = reverseFetching;
        }

        public void Refetch(RefetchCurrentRow refech, Action doNotRefetch)
        {
            refech(_reverseFetching, _ifNotFoundGotoLastRow);
        }
    }

    class RowsNavigatorDummy : RowsNavigator
    {
        public void Dispose()
        {
        }

        public DataProviderRow CurrentRow
        {
            get { return null; }
        }

        public void GoToBeforeStartOfRows()
        {
        }

        public void GoToAfterEndOfRows()
        {
        }

        public void SetPositionTo(DataProviderRow row, bool clearCache, CurrentRowRefetchStrategy currentRowRefetchStrategy)
        {
        }

        public Cursor Cursor
        {
            get { throw new NotImplementedException(); }
        }

        public void InsertRowAfterCurrentPosition()
        {
        }

        public void RemoveCurrentRow(bool andMoveBackOneRow)
        {
        }

        public bool PositionOutsideKnownList()
        {
            return false;
        }

        public QueryResult FetchRowsThatMatchFilterOrAreAfterIt(FilterCondition filter, bool reverseParkOnRowOrder)
        {
            throw new NotImplementedException();
        }

        public SavedState SavePositionState()
        {
            throw new NotImplementedException();
        }

        public bool ShouldCreateANewRowIfAtEnd()
        {
            throw new NotImplementedException();
        }

        public int IndexOf(DataProviderRow row)
        {
            return -1;
        }

        public DataProviderRow GetRowAt(int index)
        {
            throw new NotImplementedException();
        }

        public void ProvideStateForScrollBar(StateForScrollBar toMe)
        {
        }

        public void PrepareForCollectStateForGrid(Action cacheCleared, Action reloadRowsWhileCollectingState)
        {
        }

        public void RefreshDisplayedData(Action reloadDisplayedRows)
        {
        }

        public void YouAreReplacing(RowsNavigator rowsNavigator)
        {
        }

        public void AddRowToReloadTheNextTimeItBecomesCurrent(DataProviderRow row)
        {
        }

        public bool ShouldReloadCurrentRow()
        {
            return false;
        }

        public void ReloadDataInInsertActivity(Action switchToUpdateActivity)
        {
        }

        public void ActivateRowNavigationCommands(Action<RowNavigationCommandsActivator> listener)
        {
        }

        public bool ShouldReloadEachRowDataWhenRefreshingDisplayedData()
        {
            return false;
        }

        public void DisablePagingCommands(ActionForDisablePagingCommands action)
        {
        }

        public void ClearCache()
        {
        }

        public bool CurrentRowIsLast()
        {
            return false;
        }

        public void ProvideStateForRerun(Action<object> toMe)
        {
        }

        public void RestoreState(object state)
        {
        }
    }
}