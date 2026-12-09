using System;
using System.Collections;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.UI;
using Form=Firefly.Box.UI.Form;


namespace WizardOfOz.Witch.Engine
{
    delegate bool BooleanDelegate();

    interface HostEnvironment
    {
        
        TaskCollection Tasks { get; }
        void ExecuteTask(HostedItem task, ModuleController module, RunTask cmd);
        void ExecuteApplication(HostedItem task, ModuleController applic, RunTask cmd);
        bool InTransaction { get;}
        Keys Suspend(int milliseconds, bool delayWindowActivation);
        void Enqueue(EventDelegate thisEvent);
        bool ShouldKeyBeProcessed(System.Windows.Forms.Control activeControl);
        int GetIdleSeconds();
        void SearchForHandlerThatRuns(object thisTask, InvokeCommand andRunThisWithTheAppropriateCommand);
        void PushEventManager(Task eventManager);
        Task PopEventManager();
        void AddGlobalHandler(Task task);
        void RemoveGlobalHandler(Task task);
        IEnumerable GetGlobalHandlers();
        void EnqueueAtBottom(EventDelegate thisEvent);

        void HandleOnCurrentTask(Command command, ControlBase sender, object[] args, Action<CommandRaisingAndInvoking> handle);
        void SetCurrentHandledKey(string keyText);
        string GetCurrentHandledKey();
        void ClearEvents();
        void EnqueueNavigationCommand(EventDelegate ed);
        void SendKeys(Keys keys);
        void BeginInvoke(Action action);
        void WaitForOwnedContexts(Action andDo);
    }

    interface ContextNode
    {
        bool Matches(ContextNode newNode);
    }

    interface HostedItem 
    {
        void HandleCommand(Command command, ControlBase control, object[] args, Action<CommandRaisingAndInvoking> handle);
        bool BelongsToTheTaskCreatedBy(CachedTaskBase taskFactory);

        void ExecuteEvent(EventDelegate @event);
        void NavigateTo(NavigationTarget navigationTarget);
        void Close(Action callBeforeActiallyClosing, bool closingAll);
        void ProcessTimerAndExpressionEvents(bool forceEvents);
        void Activated();
        bool IsSameTaskAs(HostedItem item);
        void RemoveFromContextTree(Action<bool> remove);
        void Deactivated();
        void NavigateInFlow(TaskAction action);
        void GetNavigationCommandInvoker(Action<InvokeCommand> sendInvoker);
        void SearchForHandlerThatRunsYou(InvokeCommand runCommand);
        void SearchForHandlerThatRuns(object thisTask, InvokeCommand andRunThisWithTheAppropriateCommand);
        void MakeYourFormParentOf(Action<Form> me, Action delegateUpCallStack);
        void ReactivateForm(Action activateFormInParent);
        void ActivateForm(Action activateFormInParent);
        bool CloseForm();
        void AddTaskTo(TaskCollection collection);
        void SendMessageHandler(Action<WindowsMessageLoop.MessageHandler> toMe);
        void RunActionWhichMayCauseNavigationAwayFromYou(Action action);
        void ForTestingOnlyWrapEventProcessing(Action action);
        bool IsRunning();
        void EndEditingDueToChangingFocus(ControlBase controlWhichMayRequireFocus, Action andDo);
        bool IgnoreRootContextInFormNavigation();
        void RollbackHappened();
        void RefreshSubForm(Func<IControl, bool> isThisTheSubformToRefresh, Action noSubformToRefresh);
        void NavigationIdle();
        void RecoverFromRowLevelExceptionWithoutRollback();
        bool UseChildTransaction();
        ContextNode GetContextNodeBasedOn(ContextNode newNode);
        bool CloseWhen(HostedItem thisItemCloses);
        bool CloseDueToStartingOf(HostedItem hostedItem);
        bool KeepQueuedCommandsEvenIfCallStackCollapsed();
        void ReachedByNavigation();
        void AddStateTo(Action<SavedState> add);
        void EventProcessingCompleted();
        void RunOnTask(Action<Task> runThis);
    }

    delegate void InvokeCommand(Command command, ControlIdentifierForHandler control);

    class DummyHostedItem : HostedItem
    {
        public long Counter
        {
            get { return 0; }
        }

        public void HandleCommand(Command command, ControlBase control, object[] args, Action<CommandRaisingAndInvoking> handle)
        {
        }

        public bool BelongsToTheTaskCreatedBy(CachedTaskBase taskFactory)
        {
            return false;
        }

        public void ExecuteEvent(EventDelegate @event)
        {
            
        }

        public void NavigateTo(NavigationTarget navigationTarget)
        {
        }

        public void Close(Action callBeforeActiallyClosing, bool closingAll)
        {
        }

        public void ProcessTimerAndExpressionEvents(bool forceEvents)
        {
            
        }

        public void Activated()
        {
            
        }

        public bool IsSameTaskAs(HostedItem item)
        {
            return false;
        }

        public void RemoveFromContextTree(Action<bool> remove)
        {
        }

        public void Deactivated()
        {
        }

        public void NavigateInFlow(TaskAction action)
        {
        }

        public void GetNavigationCommandInvoker(Action<InvokeCommand> sendInvoker)
        {
        }

        public void SearchForHandlerThatRunsYou(InvokeCommand runCommand)
        {
        }

        public void SearchForHandlerThatRuns(object thisTask, InvokeCommand andRunThisWithTheAppropriateCommand)
        {
        }

        public void MakeYourFormParentOf(Action<Form> me, Action delegateUpCallStack)
        {
        }

        public void ReactivateForm(Action activateFormInParent)
        {
            activateFormInParent();
        }

        public void ActivateForm(Action activateFormInParent)
        {
            activateFormInParent();
        }

        public bool CloseForm()
        {
            return false;    
        }

        public void AddTaskTo(TaskCollection collection)
        {
            
        }

        public void SendMessageHandler(Action<WindowsMessageLoop.MessageHandler> toMe)
        {
            toMe(new DefaultMessageHandler());
        }

        public void RunActionWhichMayCauseNavigationAwayFromYou(Action action)
        {
            action();
        }

        public void ForTestingOnlyWrapEventProcessing(Action action)
        {
            action();
        }

        public bool IsRunning()
        {
            return false;
        }

        public void EndEditingDueToChangingFocus(ControlBase controlWhichMayRequireFocus, Action andDo)
        {
            andDo();
        }

        public bool IgnoreRootContextInFormNavigation()
        {
            return false;
        }

        public void RollbackHappened()
        {
        }

        public void RefreshSubForm(Func<IControl, bool> isThisTheSubformToRefresh, Action noSubformToRefresh)
        {
            noSubformToRefresh();
        }

        public void NavigationIdle()
        {
        }

        public void RecoverFromRowLevelExceptionWithoutRollback()
        {
        }

        public bool UseChildTransaction()
        {
            return false;
        }

        public ContextNode GetContextNodeBasedOn(ContextNode newNode)
        {
            return newNode;
        }

        public bool CloseWhen(HostedItem thisItemCloses)
        {
            return false;
        }

        public bool CloseDueToStartingOf(HostedItem hostedItem)
        {
            return false;
        }

        public bool KeepQueuedCommandsEvenIfCallStackCollapsed()
        {
            return false;
        }

        public void ReachedByNavigation()
        {
        }

        public void AddStateTo(Action<SavedState> add)
        {
            
        }

        public void EventProcessingCompleted()
        {
        }

        public void RunOnTask(Action<Task> runThis)
        {
        }
    }
}
