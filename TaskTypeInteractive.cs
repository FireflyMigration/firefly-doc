using System;
using System.Collections.Generic;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.DataAccess;

namespace WizardOfOz.Witch.Engine
{
    delegate void FlowToEndOfRow(Action andDo);
    
    interface RunToolsForTaskType
    {
        void UserAskedToUndo();
        GridForTask MultipleRowsControl { get;}
        ActivityStrategy ActivityStrategy { get; }
        void InitRow(DataProviderRow row, RowInitHelper helper);
        void InitNewRow(DataProviderRow row, bool doCompute, bool aboutToEnterRow);
        void ProvideQueryResultTo(QueryConsumer consumer, bool refreshFilter);
        void RunInteractiveLoop(Func<bool> stop);
        void LeaveRow(LeaveRowTools tools, FlowToEndOfRow userFLowForLeaveRow, bool deleteRow);
        void DoRowCycle(Action<RowCycleActions> rowCycle);
        SavedState GetCurrentRowState();
        SavedState GetCurrentRowStateWithControlExpressions();
        void AddToRecompute(RecomputeItem item, Action<Action> sendDisposeCommandToMe);
        void RemoveDisplayedDataFromForm(bool entityColumnsOnly = false);
        void SwitchToActivity(ActivityStrategy newActivityStrategy, bool causedByCommand);
        void RunApplicationMessageLoop();
        void ClearValuesForDitto();
        void StoreValuesForDitto();
        void SaveRowToDB(DataProviderRow row);
        void ComputeNonDataItems();

        void NavigationCompleted(SendCurrentRow sendCurrentRow, System.Action<bool> enableInsertCommand,
            System.Action<bool> enableDeleteCommand, System.Action<bool> enableDittoCommand);

        void ClearRelationCache();
        void EndTask();
        bool TaskHasEnded();
        bool TaskShouldEndNow();
        bool LastInitializedRowIs(DataProviderRow row);
        void SuspendRecomputeAndRestoreState(Action thisIsRunning);
        void PerformDuplicateIndexCheckFor(Entity entity, Sort sort);
        void EndTaskByExitStrategy();
        void EndTaskByExitStrategy(bool suppressEnd);
        void PaintForm();
        void IterateRows(QueryResult queryResult, Action runForEachRow);
        void SetOriginalValues();
        bool ShouldPerformDuplicateCheckOn(ColumnBase column);
        bool AllowLockAllRowsForFromEntity();
        void ResetBeginingOfRow();
        bool WasColumnAddedBecauseItWasMandatoryAndNotBecauseItExisted(ColumnBase col);
        bool ShouldExitTaskAfterRow();
        void ProcessSingleEvent(EventHandlerWrapperForProcessSingleEvent eventHandlerWrapper);
        void SetCurrentHandledCommand(Command command);
        void SaveDataViewForRerun(Action save);
        void EnterRowFastForBusinessProcess(GroupCollection groups);
        void DoCompute();
        void DoWhileCurrentCommandIs(Command command, Action action);
        bool IsInsertActivityOrUpdateInInsert();
        void EnqueueExitAsSoonAsPossibleCheck();

        void SetOriginalValuesForRelationColumns();
        void RecheckCurrentDataFitsRangeAfterLock();
        void EnqueueOnIdleAction(Action x);
        void AddStateTo(StateCollector collector);
        bool ShouldExitBeforeEnterRow();
        void DeleteSelectedRow(Action delete);
        bool CheckExpandHandlerExists(UI.IControl control);
        void PerformDuplicateIndexCheckForEntities();
    }

    internal delegate void SendCurrentRow(SendCurrentRowTools tools);
    interface SendCurrentRowTools
    {
        void SendCurrentRowToMe(Action what, Action enterRowCompleted);
        void CallMeIfThereIsNoCurrentRow();
        void SwichToNoRowState(Func<bool> cancelNoDataCommand);
    }

    internal delegate void BeforeEnteringRow(
        DataProviderRow row, Action discardRow, Action<DataProviderRow> useThisRowForReloadData);

    internal delegate bool InitRowAndReturnIfMatchesFilter(
        DataProviderRow row, bool updateOriginalValues, bool excludeDatabaseRange);

    interface RowInitHelper
    {
        bool DoBeforeEnteringRowAndReturnTrueToContinueInit(DataProviderRow row, BeforeEnteringRow beforeEnteringRow);
        void ComputeNonDataItems(Action<bool> computeTrueForCurrentRow);
        bool DoInitAndReturnTrueToContinue(DataProviderRow row, InitRowAndReturnIfMatchesFilter initRowAndReturnIfMatchesFilter);
        void CleanUp(Action initCleanup);
    }

}