using System;
using WizardOfOz.Witch.Engine;

namespace Firefly.Box.Engine
{
    interface CacheStrategy
    {
        void RowAdded(int cacheSize, Action removeRowFromOtherEnd);
        void ClearCache(Action clearCache);
        void NotifyCurrentRowChangedListener(RowNavigationCommandsActivator activator, Action<RowNavigationCommandsActivator> listener);
        bool ShouldReloadEachRowDataWhenRefreshingDisplayedData();
        void DisablePagingCommands(Action action);
        bool AlwaysLookBeyondTheEdgeOfKnownData();
        void RetryCursorPastEdgeRows(Action dispose);
        void ProvideStateForRerun(Action provide);
    }

    class FullCache : CacheStrategy
    {
        public void RowAdded(int cacheSize, Action removeRowFromOtherEnd)
        {
        }

        public void ClearCache(Action clearCache)
        {
            
        }

        public void NotifyCurrentRowChangedListener(RowNavigationCommandsActivator activator, Action<RowNavigationCommandsActivator> listener)
        {
            listener(activator);
        }

        public bool ShouldReloadEachRowDataWhenRefreshingDisplayedData()
        {
            return false;
        }

        public void DisablePagingCommands(Action action)
        {
            action();
        }

        public bool AlwaysLookBeyondTheEdgeOfKnownData()
        {
            return false;
        }

        public void RetryCursorPastEdgeRows(Action dispose)
        {
        }

        public void ProvideStateForRerun(Action provide)
        {
            provide();
        }
    }

    class NoCache : CacheStrategy
    {
        RowsOnScreen _rowsOnScreen;

        public NoCache(RowsOnScreen rowsOnScreen)
        {
            _rowsOnScreen = rowsOnScreen;
        }

        public void RowAdded(int cacheSize, Action removeRowFromOtherEnd)
        {
            if (cacheSize > _rowsOnScreen.HowManyRowsAreVisible())
                removeRowFromOtherEnd();
        }

        public void ClearCache(Action clearCache)
        {
            clearCache();
        }

        public void NotifyCurrentRowChangedListener(RowNavigationCommandsActivator activator, Action<RowNavigationCommandsActivator> listener)
        {
            listener(new DummyRowNavigationCommandsActivator());
        }

        public bool ShouldReloadEachRowDataWhenRefreshingDisplayedData()
        {
            return false;
        }

        public void DisablePagingCommands(Action action)
        {
        }

        public bool AlwaysLookBeyondTheEdgeOfKnownData()
        {
            return true;
        }

        public void RetryCursorPastEdgeRows(Action dispose)
        {
            if (_rowsOnScreen.HowManyRowsAreVisible() > 1)
                dispose();
        }

        public void ProvideStateForRerun(Action provide)
        {
        }

        class DummyRowNavigationCommandsActivator : RowNavigationCommandsActivator
        {
            public void EnableGotoNextRow(Action<bool> enable)
            {
                enable(true);
            }

            public void EnableGotoPreviousRow(Action<bool> enable)
            {
                enable(true);
            }
        }
    } 

    class PartialCache : CacheStrategy
    {
        public void RowAdded(int cacheSize, Action removeRowFromOtherEnd)
        {
        }

        public void ClearCache(Action clearCache)
        {

        }

        public void NotifyCurrentRowChangedListener(RowNavigationCommandsActivator activator, Action<RowNavigationCommandsActivator> listener)
        {
            listener(activator);
        }

        public bool ShouldReloadEachRowDataWhenRefreshingDisplayedData()
        {
            return true;
        }

        public void DisablePagingCommands(Action action)
        {
            action();
        }

        public bool AlwaysLookBeyondTheEdgeOfKnownData()
        {
            return false;
        }

        public void RetryCursorPastEdgeRows(Action dispose)
        {
        }

        public void ProvideStateForRerun(Action provide)
        {
            provide();
        }
    }
}
