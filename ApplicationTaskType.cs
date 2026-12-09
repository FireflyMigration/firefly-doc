using System;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.Engine
{
    class ApplicationTaskType : TaskType
    {
        ModuleController _taskForCallStack;

        public ApplicationTaskType(ModuleController taskForCallStack)
        {
            _taskForCallStack = taskForCallStack;
        }

        public void Run(RunToolsForTaskType options, EventHandlerBuilder builder)
        {
            builder.Add(Command.Exit, delegate { options.EndTask(); });
            options.InitRow(DummyDataProviderRow.Instance, new myRowInitHelper());
            if (_taskForCallStack.RunMessageLoop)
                options.RunApplicationMessageLoop();
            else _taskForCallStack._andWhat();
        }

        class myRowInitHelper : RowInitHelper
        {
            public bool DoBeforeEnteringRowAndReturnTrueToContinueInit(DataProviderRow row, BeforeEnteringRow beforeEnteringRow)
            {
                return true;
            }

            public void ComputeNonDataItems(Action<bool> compute)
            {
                compute(true);
            }

            public bool DoInitAndReturnTrueToContinue(DataProviderRow row, InitRowAndReturnIfMatchesFilter initRowAndReturnIfMatchesFilter)
            {
                return initRowAndReturnIfMatchesFilter(row, true, false);
            }

            public void CleanUp(Action initCleanup)
            {
                initCleanup();
            }
        }


        public bool BrowseInitialActivityAllowed()
        {
            return false;
        }
        public bool InsertInitialActivityAllowed()
        {
            return false;
        }
        public bool UpdateInitialActivityAllowed()
        {
            return false;
        }
        public bool DeleteInitialActivityAllowed()
        {
            return false;
        }

        public void AColumnWasSelected(ColumnBase obj)
        {

        }

        public void SelectMandatoryColumns(Action<ColumnBase> select)
        {

        }

        public ITask GetTaskForCallStack()
        {
            return _taskForCallStack;
        }

        public void AboutToRun(RecomputeManager rm, Action<Action> clearSavedDataViewBeforeRerun, Action forceRefreshOfSubformsOnDoCompute)
        {

        }

        public void ReevaluateExpand()
        {

        }

        public void WrapEventInvokation(Action action, bool repeatInMultiselection, Action raiseActionAgain)
        {
            action();
        }

        public void RunTaskAction(TaskAction action)
        {
        }

        public void RowLevelTransactionFailed()
        {

        }

        public void NavigateTo(NavigationTarget navigationTarget)
        {

        }

        public void IncrementalSearchOn(Func<FilterCondition> filter, ColumnBase column)
        {

        }

        public void DoAfterLeavingRow(Action whatToDo)
        {
            whatToDo();
        }

        public void ResetFilters()
        {

        }

        public void RunCustomCommand(CustomCommandPrecondition precondition, Action action, Action<Action<Action>> runBeforeLeavingControl)
        {
            action();
        }

        public SelectedRowsData GetSelectedRowsData()
        {
            return DummySelectedRowsData.Instance;
        }

        public SelectedRows GetSelectedRows()
        {
            return DummySelectedRowsData.Instance;
        }

        public void YouAreNowTheActiveTask(ContextInstance contextInstance)
        {

        }

        public void RunActionWhichMayCauseNavigationAwayFromYou(Action action)
        {
            action();
        }

        public void UseCallingTaskCurrentHandledCommandAndKeys(Action use)
        {
        }

        public bool ForceFinalCommandToBeExit(bool exitCausedByExitCommand, bool beforeEnteringRow)
        {
            return beforeEnteringRow;
        }

        public bool IsExpandable(IControl control)
        {
            return false;
        }

        public bool IgnoreLockExceptions()
        {
            return false;
        }

        public void ProcessUnhandledCommand(Command c, Action enqueueCommandAgain, Action doDefault)
        {
            doDefault();
        }

        public void HandleChar(Action enqueueAsInputText, Action dispatchToWindows)
        {
            dispatchToWindows();
        }

        public bool EvaluateForceDeleteBeforeSavingRow()
        {
            return false;
        }

        public void RunTaskSection(FlowEvent flowEvent)
        {
            flowEvent.Do();
        }

        public bool RunTaskCondition(Func<bool> condition)
        {
            return condition();
        }

        public void RunTaskSection(Action action)
        {
            action();
        }

        public void RunInFlowContext(Action action, FlowActionVisitor flowActionVisitor)
        {
            action();
        }

        public void UpdatedRowWasChangedSinceLoaded()
        {
        }

        public void RecoverFromRowLevelExceptionWithoutRollback()
        {
        }

        public bool FocusIsAllowedForAllControls()
        {
            return false;
        }

        public void PrepareQueryEarly(Action prepare)
        {
        }

        public void ExpandAttemptedOnNonFocusableControl()
        {
        }

        public void CloseSemiModal(Action close, Action callAfterLeavingControl, bool closingAll)
        {
            callAfterLeavingControl();
            close();
        }

        public void DisposeGlobalHandler()
        {
            _taskForCallStack.DisposeGlobalHandler();
        }

        public void SendCurrentRowTo(Action<DataProviderRow> action)
        {
        }

        public void InvokeNavigationCommand(IControl control)
        {
        }

        public void ExpandParkedColumn()
        {
        }

        public void ReachedByNavigation()
        {
        }

        public void DatabaseErrorOccured()
        {
        }

        public void IllegalInitialActivity()
        {
        }

        public void AfterLockWithCheckChanges()
        {
        }

        public void NavigationIdle()
        {
        }

        public void EventProcessingCompleted()
        {
        }

        public void TabOrderChanged()
        {
        }

        public bool AllowRepeatingRaisedCommandInMultiSelect()
        {
            return true;
        }

        public void HandleCloseFormByUser(Action handled)
        {
        }

        public void AddMandatoryColumns(Action doit)
        {
            doit();
        }

        public bool TaskFormMayParentChildForms()
        {
            return false;
        }
    }
}
