using System;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.UI;

namespace WizardOfOz.Witch.Engine
{
    internal interface EventHandler
    {
        void Handle(Command command, CommandInvokationStuff stuff, Action defaultAction);
        void UserAskedToPutString(string text, Action defaultAction);
        void DoUserActionByName(string actionName);
        void CheckKeyContext(KeyContextResult result);
        void Invoke(ListenerRunner runner);
        void ProcessNavigationCommand(Action cmd, Func<bool> abortCommand);
        void RunCustomCommand(CustomCommandPrecondition precondition, Action action, Action<Action<Action>> runBeforeLeavingControl);
        bool ParkedControlIs(ControlBase controlBase);
        void WrapInvokingFromQueue(Command command, Func<IControl, IControl> controlBase, bool doNotRepeatInMultiSelect, Action<IControl> invoke, Action raiseAgain);
        void ProcessUnhandledCommand(Command c, Action doDefault);
        void SendKeys(Keys keys);
        void GoTo(Func<IControl, IControl> control, Command commandToInvokeBefore, Action gotoAction);
        void ExpandParkedColumn();
    }

    delegate EventHandler EventHandlerWrapperForProcessSingleEvent(EventHandler original, Action reEnqueueEvent);

    internal delegate void AllowUserToHandleEventBefore(bool isWithinActiveTask, Action<Command, ControlBase> raiseCommand, Action runWithoutCommand);

    delegate void DoDefaultAction();

    internal class InvokeParams : ListenerRunner
    {
        Command _command;
        readonly object[] _untypedArgs;
        IControl _control;
        DoDefaultAction _defaultAction;
        EventHandler _eventHandler;
        bool _ignorePrecondition;
        bool _runHandlersOfDisabledCommands;
        bool _commandDefaultActionCalled;

        public InvokeParams(Command command, object[] untypedArgs, IControl control, DoDefaultAction defaultAction, EventHandler eventHandler, bool ignorePrecondition, bool runHandlersOfDisabledCommands)
        {
            _command = command;
            _untypedArgs = untypedArgs;
            _control = control;
            _defaultAction = defaultAction;
            _eventHandler = eventHandler;
            _ignorePrecondition = ignorePrecondition;
            _runHandlersOfDisabledCommands = runHandlersOfDisabledCommands;
        }

        public void RunNormalListener(Predicate<IControl> checkControl, TriggerForCheck trigger, ModuleController moduleController)
        {
            if (checkControl(_control))
                trigger.CheckTriggerApplies(new TriggerClass(this, moduleController), _runHandlersOfDisabledCommands, 
                    obj =>
                    {
                        _command = obj;
                        _commandDefaultActionCalled = true;
                    }, _untypedArgs);
        }
        class TriggerClass : Trigger
        {
            InvokeParams _parent;
            ModuleController _moduleController;

            public TriggerClass(InvokeParams parent, ModuleController moduleController)
            {
                _parent = parent;
                _moduleController = moduleController;
            }

            public void TranslateKey(Command ifMatchesThisCommand, Action<Command> runThis)
            {
                _parent._command.TranslateKey(ifMatchesThisCommand, runThis, _parent._eventHandler.CheckKeyContext);
            }

            public void DoOnCommand(Action<Command> what)
            {
                what(_parent._command);
            }

            public bool WasInvokedFromSameApplication()
            {
                return _parent._command.BelongsTo(_moduleController);

            }

            public void RunCustomCommand(CustomCommandPrecondition precondition, Action action, bool cancelTrigger)
            {
                if (_parent._ignorePrecondition || precondition == CustomCommandPrecondition.None)
                    action();
                else
                    _parent._eventHandler.RunCustomCommand(precondition, action,
                        saveControlDataToColumnAndDo =>
                        {
                            if (cancelTrigger && !_parent._commandDefaultActionCalled)
                            {
                                saveControlDataToColumnAndDo(
                                    () =>
                                    {
                                        _parent._commandDefaultActionCalled = true;
                                        _parent._command.DefaultAction(
                                            new EventHandlerForRunningCommandsBeforeACustomCommandWithPrecondition(
                                                _parent._eventHandler),
                                            new CommandInvokationStuff(_parent._control, new object[0]), () => { });
                                        _parent._defaultAction = () => { };
                                    });
                            }
                        });
            }
        }

        public void DoDefaultAction(EventHandler handler)
        {
            _defaultAction();
        }

        public bool RunErrorListenerAndReturnTrueToPropogate(DatabaseErrorType type, Action<Action> doIfEnabled, DatabaseErrorEventHandler invokes)
        {
            return true;
        }

        public void Report(Action<Command> toMe)
        {
            toMe(_command);
        }
    }

    delegate void TaskAction(NavigateInRowFlow navigate);
    delegate void NavigateInRowFlow(IControl control, Action callAfterColumnIsReached);
    interface EventHandlerBuilder
    {
        void Add(Command command, ActionWithParameters actionInTask);
        void Add(Command command, ActionWithParameters actionInTask, Action<Action<bool>> notifyEnabledTo);
    }
    internal delegate void ActionWithParameters(IControl control, object[] args);

    class CommandInvokationStuff
    {
        IControl _control;
        object[] _args;

        public CommandInvokationStuff(IControl control, object[] args)
        {
            _control = control;
            _args = args;
        }

        public void Invoke(ActionWithParameters actionWithParameters)
        {
            actionWithParameters(_control, _args);
        }
    }

    class NullEventHandler : EventHandler
    {
        public void Handle(Command command, CommandInvokationStuff stuff, Action defaultAction)
        {
            defaultAction();
        }

        public void UserAskedToPutString(string text, Action defaultAction)
        {
            defaultAction();
        }

        public void DoUserActionByName(string actionName)
        {

        }

        public void CheckKeyContext(KeyContextResult result)
        {
        }

        public void Invoke(ListenerRunner runner)
        {
        }

        public void ProcessNavigationCommand(Action cmd, Func<bool> abortCommand)
        {
            cmd();
        }

        public void RunCustomCommand(CustomCommandPrecondition precondition, Action action, Action<Action<Action>> runBeforeLeavingControl)
        {
            action();
        }

        public bool ParkedControlIs(ControlBase controlBase)
        {
            return false;
        }

        public void WrapInvokingFromQueue(Command command, Func<IControl, IControl> controlBase, bool doNotRepeatInMultiSelect, Action<IControl> invoke, Action raiseAgain)
        {
            invoke(controlBase(null));
        }

        public void ProcessUnhandledCommand(Command c, Action doDefault)
        {
            doDefault();
        }

        public void SendKeys(Keys keys)
        {
        }

        public void GoTo(Func<IControl, IControl> control, Command commandToInvokeBefore, Action gotoAction)
        {
            gotoAction();
        }

        public void ExpandParkedColumn()
        {
        }
    }

    class EventHandlerForRunningCommandsBeforeACustomCommandWithPrecondition : EventHandler
    {
        EventHandler _eventHandler;

        public EventHandlerForRunningCommandsBeforeACustomCommandWithPrecondition(EventHandler eventHandler)
        {
            _eventHandler = eventHandler;
        }

        public void Handle(Command command, CommandInvokationStuff stuff, Action defaultAction)
        {
            if (command != Command.Expand) return;
            _eventHandler.ExpandParkedColumn();
        }

        public void UserAskedToPutString(string text, Action defaultAction)
        {
        }

        public void DoUserActionByName(string actionName)
        {
        }

        public void CheckKeyContext(KeyContextResult result)
        {
        }

        public void Invoke(ListenerRunner runner)
        {
        }

        public void ProcessNavigationCommand(Action cmd, Func<bool> abortCommand)
        {
        }

        public void RunCustomCommand(CustomCommandPrecondition precondition, Action action, Action<Action<Action>> runBeforeLeavingControl)
        {
        }

        public bool ParkedControlIs(ControlBase controlBase)
        {
            return false;
        }

        public void WrapInvokingFromQueue(Command command, Func<IControl, IControl> controlBase, bool doNotRepeatInMultiSelect, Action<IControl> invoke, Action raiseAgain)
        {
        }

        public void ProcessUnhandledCommand(Command c, Action doDefault)
        {
        }

        public void SendKeys(Keys keys)
        {
        }

        public void GoTo(Func<IControl, IControl> control, Command commandToInvokeBefore, Action gotoAction)
        {
        }

        public void ExpandParkedColumn()
        {
        }
    }
}
