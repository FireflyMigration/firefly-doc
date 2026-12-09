using System;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.DataAccess.Transactions;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.UI;

namespace WizardOfOz.Witch.Engine
{
    interface ITaskInCallStack
    {
        void ExecuteEvent(EventDelegate currentEvent);

        void Populate(TaskCollection collection);

        void HandleCommand(Command command, ControlBase control, object[] args, Action<CommandRaisingAndInvoking> handle);
        void DoOnBottomTask(System.Action<HostedItem> thisCommand, HostedItem childHostedItem);

        void UserTriedToCloseContainer(Action cancelClosing);
        void DoOnTaskTransactionContainer(Action<TaskTransactionContainer> doOnTrans);
        void ProcessTimerAndExpressionEvents(bool forceEvents);
        void RemoveFromContextTree(Action<bool> remove);
        void AddChildApplicationToContextTreeNode(Action addCommand);
        void RemoveChildApplicationFromContextTree(Action<bool> removeCommand);
        void Activate();
        void CallMeIfYouHaveATransactionalEntitiy(EntityTransactionInfo andTellMeIfLocksAreOn);
        void ActivateForm(Action noFormFoundToActivate);
        void ReactivateForm(Action noFormFoundToActivate);
        void SearchForHandlerThatRuns(object thisTask, InvokeCommand andRunThisWithTheAppropriateCommand);
        void Deactivated();
        void MakeYourselfTheCurrentContext(bool forContextUser, bool keepQueuedCommandsEvenIfCallStackCollapsed);
        void SendMessageHandler(Action<WindowsMessageLoop.MessageHandler> toMe);
        void ForTestingOnlyWrapEventProcessing(Action action);
        void RestoreCommandsEnabledState();
        void MakeYourselfTheCurrentParentViewContext();
        void Close(Action doBeforeClosing);
        void DoExitApplication(Action andDo);
        bool InTransaction { get; }
        void RefreshSubForm(Func<IControl, bool> isThisTheSubformToRefresh);
        System.Windows.Forms.Form GetTopMostForm();
        void NavigationIdle();
        void SetCommandsEnabledState();
        void CloseDueToCloseAllTasksAndRun(Action run, EventHandler eventHandler);
        void CloseChildDueToCloseAllTasksAndRun(Action run, EventHandler eventHandler);
        void AddStateTo(Action<SavedState> add);
        void EventProcessingCompleted();
        void RunOnTask(Action<Task> runThis);
    }
}