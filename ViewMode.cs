
using System;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;

namespace Firefly.Box.Engine
{
    interface ViewMode
    {
        RowsNavigator GetRowsNavigator();
        void InitRow(Action init);
        void SaveRow(Action saveRow);
        bool ModeExited();
        void Exit(Action doDefault);
        bool IsFlowDisabled();
        void RunFlowItem(Action runFlowItemNormally, Action runFlowItemInTemplateMode);
        void DoAfterLeavingRow(Action doAfterLeavingRow, Action whatToDo);
        void RunActionWhichMayCauseNavigationAwayFromYou(Action action);
        void RunTempCursor(Action run);
        void SetGridRowStateToControls(Action setState);
        bool FocusIsAllowedForAllControls();
        bool TaskShouldEndNow(Func<bool> shouldEnd);
    }

    class NormalViewMode : ViewMode
    {
        Func<RowsNavigator> _getRows;

        public NormalViewMode(Func<RowsNavigator> getRows)
        {
            _getRows = getRows;
        }

        public RowsNavigator GetRowsNavigator()
        {
            return _getRows();
        }

        public void InitRow(Action init)
        {
            init();
        }

        public void SaveRow(Action saveRow)
        {
            saveRow();
        }

        public void Exit(Action doDefault)
        {
            doDefault();
        }

        public bool IsFlowDisabled()
        {
            return false;
        }

        public void RunFlowItem(Action runFlowItemNormally, Action runFlowItemInTemplateMode)
        {
            runFlowItemNormally();
        }

        public void DoAfterLeavingRow(Action doAfterLeavingRow, Action whatToDo)
        {
            doAfterLeavingRow();
        }

        public void RunActionWhichMayCauseNavigationAwayFromYou(Action action)
        {
            action();
        }

        public void RunTempCursor(Action run)
        {
            run();
        }

        public void SetGridRowStateToControls(Action setState)
        {
            setState();
        }

        public bool FocusIsAllowedForAllControls()
        {
            return false;
        }

        public bool ModeExited()
        {
            return false;
        }

        public bool TaskShouldEndNow(Func<bool> shouldEnd)
        {
            return shouldEnd();
        }
    }

}
