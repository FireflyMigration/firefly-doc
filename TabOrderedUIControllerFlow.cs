using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Flow;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.Engine
{
    class TabOrderedUIControllerFlow : UIControllerFlow
    {
        TaskForFlow _task;
        List<UserFlowConditionalItem> _flowItems = new List<UserFlowConditionalItem>();
        List<UserFlowConditionalItem> _flowItemsIncludingControlsOutOfDataView = new List<UserFlowConditionalItem>();
        int _firstColumnPosition = -1;
        int _lastColumnPosition = -1;

        public TabOrderedUIControllerFlow(TaskForFlow task)
        {
            _task = task;
        }

        public int GetItemCount()
        {
            return _flowItems.Count;
        }
        public void AddMandatoryColumns(Action doit)
        {
            doit();
        }
        public UserFlowItemActivationResult CreateUserFlowItemActivationResult(UserFlowItemActivationResultHelper helper)
        {
            return new myUserFlowItemActivationResult(helper);
        }

        public UserFlowConditionalItem GetUserConditionalItemAtIndex(int index)
        {
            return _flowItems[index];
        }

        public int FindIndex(Predicate<UserFlowConditionalItem> predicate)
        {
            return _flowItems.FindIndex(predicate);
        }

        public int GetLastColumnPosition()
        {
            return _lastColumnPosition;
        }

        public int GetFirstColumnPosition()
        {
            return _firstColumnPosition;
        }

        public void AColumnWasSelected(ColumnBase column)
        {

        }

        public void AboutToRun(Action<FlowBuilderForForm> haveFormPopulateFlow)
        {
            haveFormPopulateFlow(new myFlowBuilderForForm(this));
        }

        public void NoControlFoundToFocus(bool isNewRow, Action exitTask)
        {
            if (isNewRow) exitTask();
        }

        public void ProcessSingleEventSpecialAfterNavigatedTaskCloses(Action process)
        {
        }

        public void RunExpandEventOfParkedColumnEvenIfRaisedByOtherControls(Action runExpandEvent)
        {
            runExpandEvent();
        }

        public void NavigateToOutOfFlowControl(int position, Predicate<UserFlowConditionalItem> control, Action<Direction> skipInDirection)
        {
            var i = _flowItemsIncludingControlsOutOfDataView.FindIndex(control);
            if (i == -1) return;
            var j = _flowItemsIncludingControlsOutOfDataView.IndexOf(_flowItems[position]);
            skipInDirection(i < j ? Direction.Backward : Direction.Forward);
        }

        public void TabOrderChanged(Action<FlowBuilderForForm> rePopulateFlow)
        {
            rePopulateFlow(new myFlowBuilderForForm(this));
        }

        public bool AllowFlowWhenNoRows()
        {
            return true;
        }

        public bool SuppressSavingRowInExitAsSoonAsPossibleBeforeFirstControlFocused()
        {
            return false;
        }

        class myFlowBuilderForForm : FlowBuilderForForm
        {
            TabOrderedUIControllerFlow _parent;

            public myFlowBuilderForForm(TabOrderedUIControllerFlow parent)
            {
                _parent = parent;
            }

            public void AddColumn(ColumnBase column, ControlForFlow controlForFlow)
            {
                var x = new ColumnInUserFlow(column, controlForFlow);
                if (_parent._task.ColumnInDataView(column))
                    AddColumnInFlow(x);
                _parent._flowItemsIncludingControlsOutOfDataView.Add(x);

            }

            void AddColumnInFlow(ColumnInUserFlow c)
            {
                if (_parent._firstColumnPosition == -1) _parent._firstColumnPosition = _parent._flowItems.Count;
                _parent._lastColumnPosition = _parent._flowItems.Count;
                _parent._flowItems.Add(c);
            }

            public void AddTask(Func<Task> task, FlowForRunTask flowForRunTask, Action runCommand)
            {
                if (_parent._firstColumnPosition == -1) _parent._firstColumnPosition = _parent._flowItems.Count;
                _parent._lastColumnPosition = _parent._flowItems.Count;
                _parent._flowItems.Add(new RunTaskUserFlowItem(task, flowForRunTask, runCommand));
            }

            public void AddControl(ControlForFlow controlForFlow)
            {
                AddColumnInFlow(new ColumnInUserFlow(controlForFlow));
            }

            public void Clear()
            {
                _parent._flowItems.Clear();
                _parent._flowItemsIncludingControlsOutOfDataView.Clear();
                _parent._firstColumnPosition = -1;
                _parent._lastColumnPosition = -1;
            }
        }

        class myUserFlowItemActivationResult : UserFlowItemActivationResult
        {
            UserFlowItemActivationResultHelper _helper;

            public myUserFlowItemActivationResult(UserFlowItemActivationResultHelper helper)
            {
                _helper = helper;
            }

            public void ParkedOnColumn(FocusedColumn column)
            {
                _helper.ParkedOnColumn(column);
            }

            public void MovePositionTo(UserFlowConditionalItem myEndBlock)
            {
                throw new NotImplementedException();
            }

            public void SwitchToStepModeIfYouAreTryingToMoveInFastModeToBetween(UserFlowConditionalItem a,
                                                                                UserFlowConditionalItem b)
            {
                throw new NotImplementedException();
            }

            public void WrapRunnedTask(Action runTask, bool andParkOnTask)
            {
                _helper.WrapRunnedTask(runTask, andParkOnTask);
            }
        }
    }
}
