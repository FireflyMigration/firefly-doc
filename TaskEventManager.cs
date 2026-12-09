using System;
using System.Drawing;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.UI;
using CancelEventArgs=System.ComponentModel.CancelEventArgs;

namespace WizardOfOz.Witch.Engine
{
    interface TaskForForm 
    {
        void IncrementalSearch(Func<FilterCondition> byValue, ColumnBase column);
        void HandleMouseHit(Control control, Point location, Action dispatchToWindows, Action sendMouseUp);
        void AutoSkipToNextColumn(char lastChar);
        void AddMultipleRowsControl(GridForTask control);
        void UserStartedEditing();

        void InvokeOnUIThread(Action what);
        bool Has(ColumnBase column);
        bool TaskHasEnded();
        SelectedRowsData GetSelectedRowsData();
        SelectedRows GetSelectedRows();
        void RowWasChanged();

        void Raise(Command e, IControl control, Action defaultAction);

        void HandleCommand(Command command,object[] args, ControlBase sender, Action<CommandHandling> handle);
        void ControlEditingEndedWithoutLeave();
        bool IsExpandable(IControl control);
        void ClearBeforeControlClickCommand();
        object GetContext();
        
        void InvokeOnLogicThread(Action action);
        void Enqueue(Action action);
        void ReevaluateExpand();
        void RefreshPartialView(Action refreshOnlyRelevantStuff);
        void CheckStateInCallStack(TaskStateInCallStackVisitor check);
        bool FocusIsAllowedForAllControls();
        void SetAsFocusedContext();
        void ExpandAttemptedOnNonFocusableControl();
        void InnerTextBoxClicked();
        void WrapTextBoxCursorMovementCommnad(Action action);
        void MouseDownOnControlSentToWindows();
        void SendCurrentRowTo(Action<DataProviderRow> action);
        void BeginInvoke(Action action);
        void RunInFlowContext(Action action, FlowActionVisitor flowActionVisitor);
        void RunHandlers(KeyCombination key, ControlBase controlBase, Action defaultAction);
        bool IsCurrentInCallStack();
        void ReloadSubFormInActiveTask(SubForm subForm);
        void EnqueueAsFirst(Action action);
        void HandleCloseFormByUser(Action handled);
        void TabOrderChanged();
        void ActivateOnDisplay(Action activate);
        void DoWhileCurrentHandledKeyIs(string key, Action action);
    }

    class DummyTaskForForm : TaskForForm
    {
        public void IncrementalSearch(Func<FilterCondition> byValue, ColumnBase column)
        {
        }

        public void HandleMouseHit(Control control, Point location, Action dispatchToWindows, Action sendMouseUp)
        {
            dispatchToWindows();
        }

        public void AutoSkipToNextColumn(char lastChar)
        {
        }

        public void AddMultipleRowsControl(GridForTask control)
        {
        }

        public void UserStartedEditing()
        {
        }

        public bool Has(ColumnBase column)
        {
            return false;
        }

        public bool TaskHasEnded()
        {
            return false;
        }

        public SelectedRowsData GetSelectedRowsData()
        {
            return null;
        }

        public SelectedRows GetSelectedRows()
        {
            return null;
        }

        public void RowWasChanged()
        {
        }

        public void Raise(Command e, IControl control, Action defaultAction)
        {
            defaultAction();
        }

        public void HandleCommand(Command command, object[] args, ControlBase sender, Action<CommandHandling> handle)
        {
        }

        public void ControlEditingEndedWithoutLeave()
        {
        }

        public bool IsExpandable(IControl control)
        {
            return false;
        }

        public void ClearBeforeControlClickCommand()
        {
        }

        public object GetContext()
        {
            return null;
        }

        public void InvokeOnUIThread(Action action)
        {
            action();
        }

        public void InvokeOnLogicThread(Action action)
        {
            action();
        }

        public void Enqueue(Action action)
        {
            action();
        }

        public void ReevaluateExpand()
        {
        }

        public void RefreshPartialView(Action refreshOnlyRelevantStuff)
        {
            refreshOnlyRelevantStuff();
        }

        public void CheckStateInCallStack(TaskStateInCallStackVisitor check)
        {
        }

        public bool FocusIsAllowedForAllControls()
        {
            return false;
        }

        public void SetAsFocusedContext()
        {
        }

        public void ExpandAttemptedOnNonFocusableControl()
        {
        }

        public void InnerTextBoxClicked()
        {
        }

        public void WrapTextBoxCursorMovementCommnad(Action action)
        {
            action();
        }

        public void MouseDownOnControlSentToWindows()
        {
        }

        public void SendCurrentRowTo(Action<DataProviderRow> action)
        {
        }

        public void BeginInvoke(Action action)
        {
            action();
        }

        public void RunInFlowContext(Action action, FlowActionVisitor flowActionVisitor)
        {
            action();
        }

        public void RunHandlers(KeyCombination key, ControlBase controlBase, Action defaultAction)
        {
        }

        public bool IsCurrentInCallStack()
        {
            return false;
        }

        public void ReloadSubFormInActiveTask(SubForm subForm)
        {
        }

        public void EnqueueAsFirst(Action action)
        {
            action();
        }

        public void HandleCloseFormByUser(Action handled)
        {
        }

        public void TabOrderChanged()
        {
        }

        public void ActivateOnDisplay(Action activate)
        {
            activate();
        }

        public void DoWhileCurrentHandledKeyIs(string key, Action action)
        {
            action();
        }
    }

    interface CommandHandling
    {
        void OnThisTask(Action<CommandRaisingAndInvoking> doThis);
        void OnCurrentlyActiveTask(Action<CommandRaisingAndInvoking> doThis);
        void OnCurrentlyActiveTask(Action<CommandRaisingAndInvoking> doThis, bool onlyIfThereIsAHandlerInThisTask);
    }

    interface CommandRaisingAndInvoking
    {
        void Raise(Func<EventHandler, bool> cancelCommand,bool replaceColumnsWithValuesInArgs);
        void Raise(bool replaceColumnsWithValuesInArgs);
        void RaiseCommandToBeHandledBeforeAllOtherCommandsEvenIfNotEnabled(bool raiseOnlyIfHandlerExists,bool replaceColumnsWithValuesInArgs);
        void Invoke(Action defaultAction);
        void RaiseNavigationCommand();
        void RaiseAndRepeatInMultiSelect();
        void RaiseEvenIfNotEnabled(bool replaceColumnsWithValuesInArgs);
    }

    interface SelectedRowsData
    {
        int GetCurrentIndex();
    }

    interface SelectedRows
    {
        void StopIteration();
        void Clear();
        void Iterate(Action runForEachRow);
        int GetCount();
    }

    class DummySelectedRowsData : SelectedRowsData, SelectedRows
    {
        public static DummySelectedRowsData Instance = new DummySelectedRowsData();

        DummySelectedRowsData()
        {
        }

        public int GetCurrentIndex()
        {
            return -1;
        }

        public void StopIteration()
        {
        }

        public void Clear()
        {
        }

        public void Iterate(Action runForEachRow)
        {
            runForEachRow();
        }

        public int GetCount()
        {
            return 0;
        }
    }


    delegate void GoToControl(IControl control, Action callAfterColumnIsReached);
}