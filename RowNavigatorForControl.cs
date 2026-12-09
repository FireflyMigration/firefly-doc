using System;
using System.Windows.Forms;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;

namespace Firefly.Box.Engine
{
    interface RowNavigatorForControl
    {
        void GotoRow(DataProviderRow row,bool cancelMultiselection, bool multiselectAsYouGo, bool multiselectToRow, Action doAfterLeavingRow, Action<GoToControl> provideGotoControl);
        void AdjustScrollBar(GridScrollBarBase scrollBar);
        void ChangeSortTo(Sort sort, Action success, bool gotoFirstRowOnSort);
        DataProviderRow GetCurrentRow();
        void UseTempCursor(Action<TempCursor> action, bool restoreToPreviousState);
        void CreateRow();
        bool IsRowSelected(DataProviderRow row);
        void NavigateInFlow(TaskAction action);
        void SelectRow(DataProviderRow row, bool clearPreviousSelection, bool selectRange);
        bool IsActive();
        void SetGridRowStateToControls(Action setState);
        void RefreshPagingCommandsEnabledState();
        void AddStateTo(StateCollector collector);
    }

    class dummyRowNavigatorForControl : RowNavigatorForControl
    {
        public void GotoRow(DataProviderRow row, bool cancelMultiselection, bool multiselectAsYouGo, bool multiselectToRow, Action doAfterLeavingRow, Action<GoToControl> provideGotoControl)
        {
        }

        public void AdjustScrollBar(GridScrollBarBase scrollBar)
        {
        }

        public void ChangeSortTo(Sort sort, Action success, bool gotoFirstRowOnSort)
        {
        }

        public DataProviderRow GetCurrentRow()
        {
            return null;
        }

        public void UseTempCursor(Action<TempCursor> action, bool restoreToPreviousState)
        {
        }

        public void CreateRow()
        {
        }

        public bool IsRowSelected(DataProviderRow row)
        {
            return false;
        }

        public void NavigateInFlow(TaskAction action)
        {
        }

        public void SelectRow(DataProviderRow row, bool clearPreviousSelection, bool selectRange)
        {
        }

        public bool IsActive()
        {
            return true;
        }

        public void SetGridRowStateToControls(Action setState)
        {
            setState();
        }

        public void RefreshPagingCommandsEnabledState()
        {
        }

        public void AddStateTo(StateCollector collector)
        {
        }
    }
}
