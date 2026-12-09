using System;
using System.Text;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Engine;
using Firefly.Box.UI;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.UI;

namespace WizardOfOz.Witch.Engine
{
    interface GridForTask
    {
        void SetRowNavigator(RowNavigatorForControl rowNavigatorForControl);
        void AddCurrentState();
        void InsertCurrentStateAtTop();
        void Repaint();
        void ReplaceWithCurrentStateIfParkedOnRow();
        void AddCurrentStateIfNotParkedOnRow();

        void SelectedRowsChanged();
        void Remove(DataProviderRow row, Action rowRemovedFromGrid);
        bool AllowMultiSelection { get; }
        bool ActiveRowConsideredSelected { get; }
        bool EnableInsertRowWhileInsertInUpdate { get; }

        void ScrollScreen(Scroller scroller, Action<Action<Navigator, Step>> leaveRowAndDo);
        void Clear();
        void InsertCurrentState(DataProviderRow afterThisOne);
        GridParkedRow GetGridParkedRow();
        void Deactivate();
        void Initialize(SubQueryResultProvider queryResultProvider, Action<Action<RowInitializer>> provideRowInitializer, bool preloadData, Action<RowsNavigator> toMe, Action<RowsOnScreen> useRowsOnScreen);
        int GetParkedRowIndex();
        void CollectState(Action<CollectStateHelper> collect);
        void ForcePaintForEveryRowInBusinessProcess(Action forcePaint);
        void ShowDummyRow();
        void OrderByChanged();
        bool PagingWouldDoNothing(DataProviderRow becauseThisRowIsAlreadyVisible);
        void ScrollToEdgeRow(Scroller scroller, Action<Action<Navigator, Step>> leaveRowAndDo);
        void CheckKeyContext(KeyContextResult result);
        bool AllowInsertActivity();
        void GotoNextOrPreviousRow(Action go);
        void Idle();
        bool ScrollRowsOnMouseWheel(bool mouseWheelScrollsRowsOnlyIfFormContainsGrid);
    }

    interface CollectStateHelper
    {
        void RepositionTo(RowOrientedCursor cursor, Action<WhereToParkAfterRefreshingView> whereToPark, int oldParkedRowIndex);
        DataProviderRow GetTopRow();
        void Repaint();
        DataProviderRow GetRowAtPosition(int i);
        void Clear();
        bool Contains(DataProviderRow oldRow);
    }

    class DummyGridForTask : GridForTask
    {

        public void SelectedRowsChanged()
        {
        }

        public void Remove(DataProviderRow row, Action rowRemovedFromGrid)
        {
        }

        public bool AllowMultiSelection
        {
            get { return false; }
        }

        public bool ActiveRowConsideredSelected
        {
            get { return false; }
        }

        public bool EnableInsertRowWhileInsertInUpdate
        {
            get
            {
                return false;
            }
        }

        public void ScrollScreen(Scroller scroller, Action<Action<Navigator, Step>> leaveRowAndDo)
        {

            leaveRowAndDo(
                (navigator, step) =>
                    navigator.Move(scroller.GetCursorForNonGridScreen()));
        }

        public void Clear()
        {
        }

        public void InsertCurrentState(DataProviderRow afterThisOne)
        {
        }

        public GridParkedRow GetGridParkedRow()
        {
            return new DummyGridParkedRow();
        }

        public void Deactivate()
        {
        }

        public void Initialize(SubQueryResultProvider queryResultProvider, Action<Action<RowInitializer>> provideRowInitializer, bool preloadData, Action<RowsNavigator> toMe, Action<RowsOnScreen> useRowsOnScreen)
        {
            useRowsOnScreen(new dummyRowsOnScreen());
        }

        class dummyRowsOnScreen : RowsOnScreen
        {
            public bool RowExists(DataProviderRow row)
            {
                return false;
            }

            public int HowManyRowsAreVisible()
            {
                return 1;
            }
        }

        public int GetParkedRowIndex()
        {
            return 0;
        }

        public void CollectState(Action<CollectStateHelper> collect)
        {
        }

        public void ForcePaintForEveryRowInBusinessProcess(Action forcePaint)
        {
        }

        public void ShowDummyRow()
        {
        }

        public void OrderByChanged()
        {

        }

        public bool PagingWouldDoNothing(DataProviderRow becauseThisRowIsAlreadyVisible)
        {
            return false;
        }

        public void ScrollToEdgeRow(Scroller scroller, Action<Action<Navigator, Step>> leaveRowAndDo)
        {
        }

        public void CheckKeyContext(KeyContextResult result)
        {
        }

        public bool AllowInsertActivity()
        {
            return true;
        }

        public void InsertCurrentStateAtTop()
        {
        }

        public void AddCurrentState()
        {
        }

        public void Repaint()
        {
        }

        public void ReplaceWithCurrentStateIfParkedOnRow()
        {
        }

        public void AddCurrentStateIfNotParkedOnRow()
        {
        }

        public void SetRowNavigator(RowNavigatorForControl rowNavigatorForControl)
        {
        }

        public void GotoNextOrPreviousRow(Action go)
        {
            go();
        }

        public void Idle()
        {
        }

        public bool ScrollRowsOnMouseWheel(bool mouseWheelScrollsRowsOnlyIfFormContainsGrid)
        {
            return !mouseWheelScrollsRowsOnlyIfFormContainsGrid;
        }
    }

    class DummyGridParkedRow : GridParkedRow
    {

        public void MoveDownOne()
        {
        }

        public void MoveUpOne()
        {
        }
    }

    interface WhereToParkAfterRefreshingView
    {
        void First();
        void Last();
        void AsBefore(DataProviderRow previouslyParkedRow);
        void Default();
    }
}
