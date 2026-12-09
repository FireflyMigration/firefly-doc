using System;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.UI;

namespace WizardOfOz.Witch.Engine
{
    interface TaskType
    {
        void Run(RunToolsForTaskType options, EventHandlerBuilder builder);
        bool BrowseInitialActivityAllowed();
        bool InsertInitialActivityAllowed();
        bool UpdateInitialActivityAllowed();
        bool DeleteInitialActivityAllowed();
        void AColumnWasSelected(ColumnBase obj);
        void SelectMandatoryColumns(System.Action<ColumnBase> select);
        ITask GetTaskForCallStack();
        void AboutToRun(RecomputeManager rm, Action<Action> clearSavedDataViewBeforeRerun, Action forceRefreshOfSubformsOnDoCompute);
        void ReevaluateExpand();
        void WrapEventInvokation(Action action, bool repeatInMultiselection, Action raiseActionAgain);

        void RunTaskAction(TaskAction action);
        void RowLevelTransactionFailed();
        void NavigateTo(NavigationTarget navigationTarget);
        void IncrementalSearchOn(Func<FilterCondition> filter, ColumnBase column);
        void DoAfterLeavingRow(Action whatToDo);
        void ResetFilters();
        void RunCustomCommand(CustomCommandPrecondition precondition, Action action, Action<Action<Action>> runBeforeLeavingControl);
        SelectedRowsData GetSelectedRowsData();
        SelectedRows GetSelectedRows();
        void YouAreNowTheActiveTask(ContextInstance contextInstance);
        void RunActionWhichMayCauseNavigationAwayFromYou(Action action);
        void UseCallingTaskCurrentHandledCommandAndKeys(Action use);
        bool ForceFinalCommandToBeExit(bool exitCausedByExitCommand, bool beforeEnteringRow);
        bool IsExpandable(IControl control);
        bool IgnoreLockExceptions();
        void ProcessUnhandledCommand(Command c, Action enqueueCommandAgain, Action doDefault);
        void HandleChar(Action enqueueAsInputText, Action dispatchToWindows);
        bool EvaluateForceDeleteBeforeSavingRow();
        void RunTaskSection(FlowEvent flowEvent);
        bool RunTaskCondition(Func<bool> condition);
        void RunTaskSection(Action action);
        void RunInFlowContext(Action action, FlowActionVisitor flowActionVisitor);
        void UpdatedRowWasChangedSinceLoaded();
        void RecoverFromRowLevelExceptionWithoutRollback();
        bool FocusIsAllowedForAllControls();
        void PrepareQueryEarly(Action prepare);
        void ExpandAttemptedOnNonFocusableControl();
        void CloseSemiModal(Action close, Action callAfterLeavingControl, bool closingAll);
        void DisposeGlobalHandler();
        void SendCurrentRowTo(Action<DataProviderRow> action);
        void InvokeNavigationCommand(IControl control);
        void ExpandParkedColumn();
        void ReachedByNavigation();
        void DatabaseErrorOccured();
        void IllegalInitialActivity();
        void AfterLockWithCheckChanges();
        void NavigationIdle();
        void EventProcessingCompleted();
        void TabOrderChanged();
        bool AllowRepeatingRaisedCommandInMultiSelect();
        void HandleCloseFormByUser(Action handled);
        void AddMandatoryColumns(Action doit);
        bool TaskFormMayParentChildForms();
    }
}