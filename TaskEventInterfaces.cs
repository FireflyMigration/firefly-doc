using System;
using System.Collections.Generic;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.Engine;
using EventHandler=WizardOfOz.Witch.Engine.EventHandler;

namespace Firefly.Box
{
   


    internal delegate void RunWithCommandContext(Command command, Action whatToRun);

    delegate void RunInTaskEventsContext(Action whatToRun, bool allowParentViewAccordingToHandlerContext);

    interface ListenerInternal
    {
        bool ApplyAndReturnTrueToPropegate(ScopeChecker scope, ListenerRunner runner, RunInTaskEventsContext runInTaskEventsContext, bool applyExpressionEvents);
        void SendCustomCommandByNameTo(string name, System.Action<CustomCommand> action);
        void ApplyTimerAndExpressionEvents(TimerAndExpressionHandlerRunner runner);
        void IfYouCanRun(object thisTask, InvokeCommand runThisWithTheAppropriateCommand);
        bool WillThisCommandTriggerYou(Command command, WizardOfOz.Witch.UI.IControl sender, ScopeChecker scopeChecker, bool ignoreCondition);
        void ApplyExpressionEvents(TimerAndExpressionHandlerRunner runner);
        bool RunBeforeOtherHandlers();
        void SendObjectColumnEventName(ColumnBase comColumn, Action<string> doThis);
    }

    interface TimerAndExpressionHandlerRunner
    {
        bool CheckScopeAndControl(HandlerScope scope, Func<WizardOfOz.Witch.UI.IControl, bool> checkControl);
        void WrapRunningOfHandler(Action runHandler);
        void RunCustomCommand(CustomCommand command, Action runCommand);
    }

    interface ListenerRunner
    {
        void RunNormalListener(Predicate<WizardOfOz.Witch.UI.IControl> checkControl, TriggerForCheck trigger, ModuleController moduleController);
        void DoDefaultAction(EventHandler handler);
        bool RunErrorListenerAndReturnTrueToPropogate(DatabaseErrorType type, Action<Action> doIfEnabled, DatabaseErrorEventHandler invokes);
        void Report(Action<Command> toMe);
    }

    /// <summary>
    /// Determines the scope a specific <see cref="Handler"/> is valid
    /// </summary>
    /// <MYEXAMPLE code="HandlerScopeDemo"></MYEXAMPLE>
    public enum HandlerScope
    {
        /// <summary>
        /// Only commands invoked by the current task are handled
        /// </summary>
        CurrentTaskOnly,
        /// <summary>
        /// Any command invoked by the current task, or commands that were invoked by tasks that were called by the current task
        /// </summary>
        CurrentContext,
        /// <summary>
        /// Relevant for handlers that reside in a task that inherits from <see cref="ModuleController"/>.
        /// Any command that was triggered by a task that's associated to the current task (using the <see cref="UIController.Module"/>property or the <see cref="BusinessProcess.Module"/> property)
        /// And the action was not handled by any task and any other task that are associated from <see cref="ModuleController"/>.
        /// Typically used as a default behavior for a command.
        /// </summary>
        UnhandledCustomCommandInModule
    }

    interface ParentEventManagers
    {
        bool Empty { get; }
        void ForEach(Action<Task> runOnEventManager);
        bool BottomEventManagerIs(Task task);
    }

    class DummyParentEventManagers : ParentEventManagers
    {
        public bool Empty
        {
            get { return true; }
        }

        public void ForEach(Action<Task> runOnEventManager)
        {
        }

        public bool BottomEventManagerIs(Task task)
        {
            return false;
        }
    }
}

namespace WizardOfOz.Witch.Engine
{
    delegate void RunListener(Action<Action<Command>> switchCommand, RunWithinContext runWithContext);

    delegate void RunWithinContext(Action action);

    interface Trigger
    {
        void TranslateKey(Command ifMatchesThisCommand, System.Action<Command> runThis);
        void DoOnCommand(Action<Command> what);
        bool WasInvokedFromSameApplication();
        void RunCustomCommand(CustomCommandPrecondition precondition, Action action, bool cancelTrigger);
    }

    interface ScopeChecker
    {
        bool Check(HandlerScope scope);
    }
    class ScopeCheckerClass : ScopeChecker
    {
        List<HandlerScope> _scopes;
        public ScopeCheckerClass(params HandlerScope[] scopes)
        {
            _scopes = new List<HandlerScope>(scopes);
        }
        public bool Check(HandlerScope scope)
        {
            return _scopes.Contains(scope);
        }
        public void AddScope(HandlerScope scope)
        {
            _scopes.Add(scope);
        }
    }
    class ScopeCheckerWhichDoesNotCheck : ScopeChecker
    {
        public bool Check(HandlerScope scope)
        {
            return true;
        }
    }
}
