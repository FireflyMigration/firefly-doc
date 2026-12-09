using System;
using Firefly.Box;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Engine;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.DataAccess;
using ColumnBase=Firefly.Box.Data.Advanced.ColumnBase;


namespace WizardOfOz.Witch.Engine
{
    
    interface LeaveRowTools
    {
        void RowWasLeft(bool rowDeleted);
        Bool ShouldAlwaysPerformUserLeaveRow(bool hasAnyRelationThatShouldInsert);
        void DoThingsBeforeSavingRowToDatabase();
        void DoOnRow(System.Action<Row> action);
        bool HasUserFlow { get; }
        void Aborted(Action quitRowWithoutThrowingException);
        void RowMarkedForSaving();
        bool EvaluateExitCondition(bool rowDeletedDueToDeleteRowAfterLeavingIt);
    }

    interface Navigator
    {
        void Move(CursorMover directedRows);
        void CreateNewRow();
        void Reload(ReloadAction action);
        void CollectStateForGrid(Action<WhereToParkAfterRefreshingView> whereToPark, bool clearCache, CursorMover directedRows);
        void SetPositionToRow(DataProviderRow row);
        void DoBeforeEnteringRow(Action action);
        void RefreshDisplayedData(bool alwaysReturnToTheSameGridRowIndex, bool forceReloadEachRowData, bool forceClearCache, bool reloadData);
        void MovementCompleted();
    }

    delegate bool DontMoveTheFirstTime();
    
    delegate void ReloadAction(Reloader reloader);
    delegate void ReloadDataView(ReloadAction action);

    interface Reloader
    {
        void SetActivity(ActivityStrategy activity);
        void ParkOnDefaultRow();
        void ParkOnLastRow();
        void ParkOnFirstRow();
        void ParkOnPreviouslyParkedRow(bool moveToNextRowIfNotFound);
        void ParkOnRowAccordingToParkFilter(bool refreshFilter);
        void ParkOnRow(FilterCollection usingThisFilter, bool ifNotFoundGoToPreviouslyParkedRow);
        void ParkOnRowForIncrementalSearch(FilterCollection usingThisFilter, ColumnBase column);
        void ReloadData(bool refreshFilter);
        void RepaintGrid();
        void RunTemplateView(ViewMode viewMode, Action runAfterClearingUi);
        void RepositionGridToStartOnRowPosition();
        void ExitTemplateView();
        void NextRow();
        void PreviousRow();
        void ClearRowsCache();
        void RefreshParkFilter();
    }

    internal interface UserFlowItemActivationResult
    {
        void ParkedOnColumn(FocusedColumn column);
        void MovePositionTo(UserFlowConditionalItem myEndBlock);
        void SwitchToStepModeIfYouAreTryingToMoveInFastModeToBetween(UserFlowConditionalItem a, UserFlowConditionalItem b);
        void WrapRunnedTask(Action runTask, bool andParkOnTask);
    }

    interface FocusedColumn
    {
        bool IsNullable();
        void Ditto();
        bool CanYouExpand();
        void SetToNull();
        void DoExpand(Action moveToNextColumnCommand, Action doDefault);
        bool Matches(UI.IControl control);
        bool IsEditable();
    }
    
    class DummyFocusedColumn : FocusedColumn
    {
        public bool CanYouExpand()
        {
            return false;
        }

        public void Ditto()
        {
        }

        public bool IsNullable()
        {
            return false;
        }

        public void SetToNull()
        {
        }

        public void DoExpand(Action moveToNextColumnCommand, Action doDefault)
        {
            doDefault();
        }

        public bool Matches(UI.IControl control)
        {
            return false;
        }

        public bool IsEditable()
        {
            return false;
        }
    }


    delegate bool Step(CursorMover cursorMover);
    interface Scroller
    {
        bool IsOnEdgeOfPage(GridForScroller grid);
        int EdgeRowIndex(GridForScroller grid);
        bool StepWithDirection(Step step);
        CursorMover GetDirectedRows();
        void Scroll(GridParkedRow gridParkedRow);
        CursorMover GetCursorForNonGridScreen();
        void MoveActiveRow(int stepsRemainingForFullScroll, Action<int> moveBy  );
        bool AlwaysRecollectState();
    }

    interface GridForScroller
    {
        bool AreYouParkedOnLastParkableRow();
        bool AreYouParkedOnFirstVisibleRow();
        int GetFirstRowIndex();
        int GetLastParkableRowIndex();
    }

    class NextScroller : Scroller
    {
        public bool IsOnEdgeOfPage(GridForScroller grid)
        {
            return grid.AreYouParkedOnLastParkableRow();
        }

        public int EdgeRowIndex(GridForScroller grid)
        {
            return grid.GetLastParkableRowIndex();
        }

        public bool StepWithDirection(Step step)
        {
            return step(new RowsMovingForward(false));
        }

        public CursorMover GetDirectedRows()
        {
            return new RowsMovingForward(false);
        }

        public void Scroll(GridParkedRow gridParkedRow)
        {
            gridParkedRow.MoveDownOne();
        }

        public CursorMover GetCursorForNonGridScreen()
        {
            return new RowsMovingForward(true);
        }

        public void MoveActiveRow(int stepsRemainingForFullScroll, Action<int> moveBy)
        {
        }

        public bool AlwaysRecollectState()
        {
            return false;
        }
    }
    class PreviousScroller : Scroller
    {
        public bool IsOnEdgeOfPage(GridForScroller grid)
        {
            return grid.AreYouParkedOnFirstVisibleRow();
        }

        public int EdgeRowIndex(GridForScroller grid)
        {
            return grid.GetFirstRowIndex();
        }

        public bool StepWithDirection(Step step)
        {
            return step(new RowsMovingBackwards(false));
        }

        public CursorMover GetDirectedRows()
        {
            return new RowsMovingBackwards(false);
        }

        public void Scroll(GridParkedRow gridParkedRow)
        {
            gridParkedRow.MoveUpOne();
        }

        public CursorMover GetCursorForNonGridScreen()
        {
            return new RowsMovingBackwards(true);
        }

        public void MoveActiveRow(int stepsRemainingForFullScroll, Action<int> moveBy)
        {
            moveBy(-stepsRemainingForFullScroll);
        }

        public bool AlwaysRecollectState()
        {
            return true;
        }
    }
}
