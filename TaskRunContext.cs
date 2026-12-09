using System;
using System.Collections.Generic;
using Firefly.Box.Data;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.DataAccess;
using Firefly.Box.UI;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.UI;
using EventHandler = WizardOfOz.Witch.Engine.EventHandler;

namespace Firefly.Box.Engine
{
    interface TaskRunContext
    {
        void DisplayForm(Action<FormContainer, FormsManager> display);
        void RunInContext(Action command);
        void ExitApplication();
        void RunMessageLoop(WindowsMessageLoop.StopLoop stopLoop, WindowsMessageLoop.MessageHandler messageHandler, Action<Action> wrapEventProcessing);
        void SetActionState(Command command, bool enabled);
        void AboutToDeactivateForm(SubFormRunningState subFormRunningState, Action forceFormClosing);
        ContextInstance CreateContextInstance();
        void ProcessWindowsMessagesOrSingleEvent(WindowsMessageLoop.MessageHandler messageHandler, EventHandler handler, FormForTask form);
        void ForcePaint();
        void RunWhileYouAreTheParentView(Action action);
        void PushEventManager(Task currentEventManager);
        Task PopEventManager();
        void PushEventStack(Task currentEventManager);
        void PopEventStack();
        object GetContext();
        void InvokeOnUIThread(Action action);
        void InvokeOnLogicThread(Action action);
        void DoOnParentEventManagers(Action<ParentEventManagers> doThis);
        void CallMeIfYouHaveATransactionalEntitiy(EntityTransactionInfo andTellMeIfLocksAreOn);

        void AddTransactionProvider(TransactionProvider provider,MonitoredDatabaseClient monitorClient);
        void StartTransaction(TransactionTypeStrategy transactionTypeStrategy,MonitoredDatabaseClient monitorClient);
        void Commit(MonitoredDatabaseClient monitorClient);
        void RunMonitoredCommand(Action command, TransactionRollbackDelegate callMeIfYouRollbacked);
        void RollbackIfYouAreARootTransaction();
        void RunRecoverableMonitoredCommand(Action command, Action callMeIfYouRollbacked, bool throwExceptionIfNotRecover);
        bool InTransaction { get; }
        IRowsSource WrapRowsSource(IRowsSource wrapMe);
        void ProcessSingleEvent(EventHandlerWrapperForProcessSingleEvent eventHandlerWrapper);
        bool IsCurrentInCallStack();
        bool IsOptimisticConcurrencyRequired();
        void SetAsFocusedContext();
        void ProcessWindowsMessages(WindowsMessageLoop.MessageHandler messageHandler);
        void InnerTextBoxClicked();
        void WrapTextBoxCursorMovementCommnad(Action action);
        void SendCurrentForm(Action<Form> doOnForm);
        bool CloseForm();
        void RunOnCurrentTask(Action<Task> runThis);
    }

    class TaskRunContextDummy : TaskRunContext
    {
        public static TaskRunContextDummy Instance
        {
            get
            {
                var x = Firefly.Box.Context.Current[typeof(TaskRunContextDummy)] as TaskRunContextDummy;
                if (x == null)
                {
                    x = new TaskRunContextDummy();
                    Firefly.Box.Context.Current[typeof(TaskRunContextDummy)] = x;
                }
                return x;
            }
        }

        TaskRunContextDummy()
        {

        }
        public void DisplayForm(Action<FormContainer, FormsManager> display)
        {
        }

        public void RunInContext(Action command)
        {
            command();
        }

        public void ExitApplication()
        {
        }

        public void RunMessageLoop(WindowsMessageLoop.StopLoop stopLoop, WindowsMessageLoop.MessageHandler messageHandler, Action<Action> wrapEventProcessing)
        {
        }

        public void SetActionState(Command command, bool enabled)
        {
        }

        public void AboutToDeactivateForm(SubFormRunningState subFormRunningState, Action forceFormClosing)
        {
        }

        public ContextInstance CreateContextInstance()
        {
            return DummyContextInstance.Instance;
        }

        public void ProcessWindowsMessagesOrSingleEvent(WindowsMessageLoop.MessageHandler messageHandler, EventHandler handler, FormForTask form)
        {

        }

        public void ForcePaint()
        {
        }

        public void RunWhileYouAreTheParentView(Action action)
        {
            action();
        }

        Stack<Task> _dummyStack = new Stack<Task>();
        public void PushEventManager(Task currentEventManager)
        {
            _dummyStack.Push(currentEventManager);
        }

        public Task PopEventManager()
        {
            return _dummyStack.Pop();
        }

        public void PushEventStack(Task currentEventManager)
        {
        }

        public void PopEventStack()
        {
        }

        public object GetContext()
        {
            return Context.Current.HostContext;
        }

        public void InvokeOnUIThread(Action action)
        {
            action();
        }

        public void InvokeOnLogicThread(Action action)
        {
            action();
        }

        public void DoOnParentEventManagers(Action<ParentEventManagers> doThis)
        {
            Context.Current.CallStack.DoOnParentEventManagers(doThis);
        }

        public void CallMeIfYouHaveATransactionalEntitiy(EntityTransactionInfo andTellMeIfLocksAreOn)
        {
        }

        public void AddTransactionProvider(TransactionProvider provider, MonitoredDatabaseClient monitorClient)
        {
        }

        public void StartTransaction(TransactionTypeStrategy transactionTypeStrategy, MonitoredDatabaseClient monitorClient)
        {
        }

        public void Commit(MonitoredDatabaseClient monitorClient)
        {
        }

        public void RunMonitoredCommand(Action command, TransactionRollbackDelegate callMeIfYouRollbacked)
        {
            command();
        }

        public void RollbackIfYouAreARootTransaction()
        {
        }

        public void RunRecoverableMonitoredCommand(Action command, Action callMeIfYouRollbacked, bool throwExceptionIfNotRecover)
        {
            command();
        }

        public bool InTransaction
        {
            get { return false; }
        }

        public IRowsSource WrapRowsSource(IRowsSource wrapMe)
        {
            return wrapMe;
        }

        public void ProcessSingleEvent(EventHandlerWrapperForProcessSingleEvent eventHandlerWrapper)
        {
        }

        public bool IsCurrentInCallStack()
        {
            return false;
        }

        public bool IsOptimisticConcurrencyRequired()
        {
            return false;
        }

        public void SetAsFocusedContext()
        {
        }

        public void ProcessWindowsMessages(WindowsMessageLoop.MessageHandler messageHandler)
        {
        }

        public void InnerTextBoxClicked()
        {
        }

        public void WrapTextBoxCursorMovementCommnad(Action action)
        {
            action();
        }

        public void SendCurrentForm(Action<Form> doOnForm)
        {
        }

        public bool CloseForm()
        {
            return false;
        }

        public void RunOnCurrentTask(Action<Task> runThis)
        {
        }
    }
}
