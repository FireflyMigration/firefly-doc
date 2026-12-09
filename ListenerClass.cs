using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Flow;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;

namespace Firefly.Box
{
    /// <summary>
    /// This class is used to determine the way an invoked <see cref="Command"/> will be handled
    /// </summary>
    /// <MYEXAMPLE code="HandlerScopeDemo"></MYEXAMPLE>
    public class Handler : ListenerInternal
    {
        Command _trigger;
        ControlIdentifierForHandler _control;
        ModuleController _module;

        internal Handler(Command trigger, ControlIdentifierForHandler control, ModuleController module, Task task)
        {
            _module = module;

            _trigger = trigger;
            _control = control;
            _eventColumns = new ColumnCollection(
                delegate (ColumnBase obj)
                {
                    obj.SetChangeObserver(new myColumnChangeObserver(this, task));
                    //                        _select(obj);
                }, delegate { });
        }
        class myColumnChangeObserver : ColumnChangeObserver
        {
            Task _recManager;
            Handler _parent;
            public myColumnChangeObserver(Handler parent, Task recManager)
            {
                _parent = parent;
                _recManager = recManager;
            }

            public void ValueWasSet(bool supressRowChange, ValueChangedHandler valueChanged, ValueChangedHandler valueHasChangedForRecomputeUse, bool becauseOfBindValue)
            {
                if (!supressRowChange)
                    _recManager.MarkRowWasChanged();
                if (valueChanged.HasAny)
                    valueChanged.ExecuteValueChangedEvent(DummyContextInstance.Instance);
            }
        }
        bool _isRunning = false;

        Func<bool> _condition = Bool.Yes;
        /// <summary>
        /// Determines if this handler is enabled
        /// </summary>
        /// <MYEXAMPLE code="HandlerScopeDemo"></MYEXAMPLE>

        HandlerScope _scope = HandlerScope.CurrentContext;
        /// <summary>
        /// The scope of this handler <seealso cref="HandlerScope"/>
        /// </summary>
        /// <MYEXAMPLE code="HandlerScopeDemo"></MYEXAMPLE>
        public HandlerScope Scope
        {
            set { _scope = value; }
            get { return _scope; }
        }
        public void BindEnabled(Func<bool> condition)
        {
            _condition = condition;
        }



        Stack<ParametersClass> _stackedParameters = new Stack<ParametersClass>();

        class TriggerForCheckClass : TriggerForCheck
        {
            Handler _parent;
            Action _callIfHandled;
            HandlerInvokeEventArgs _e;
            Action<Action> _runIfEnabled;
            bool _applyExpressionEvents;
            Func<bool> _conditionResult;

            public TriggerForCheckClass(Handler parent, HandlerInvokeEventArgs e, Action callIfHandled, Action<Action> runIfEnabled, bool applyExpressionEvents)
            {
                _parent = parent;
                _callIfHandled = callIfHandled;
                _e = e;
                _runIfEnabled = runIfEnabled;
                _applyExpressionEvents = applyExpressionEvents;
                _conditionResult = _parent._condition;
            }

            public void CheckTriggerApplies(Trigger trigger, bool ignoreEnabled, Action<Command> callIfHandledAndPossiblySwitchCommand, object[] args)
            {
                if (_parent._trigger == null)
                    return;
                _parent._trigger.CheckTriggerApplies(new myTriggerWrapper(this, trigger), ignoreEnabled, _applyExpressionEvents,
                    delegate (Action<Action<Command>> switchCommand, RunWithinContext runWithContext)
                    {
                        if (_conditionResult())
                            _runIfEnabled(
                                delegate
                                {
                                    if (_parent.Invokes != null)
                                    {
                                        WizardOfOz.Witch.Types.ParametersClass parameters =
                                            new WizardOfOz.Witch.Types.ParametersClass();
                                        _parent._stackedParameters.Push(parameters);
                                        try
                                        {
                                            foreach (var p in _parent._stackedParameters)
                                            {
                                                p.SuspendChangeListener();
                                            }
                                            bool prevIsRunning = _parent._isRunning;
                                            _parent._isRunning = false;
                                            foreach (ColumnBase column in _parent._eventColumns)
                                                parameters.RegisterColumn(column);
                                            //   parameters.SetParametersToDefaultValues();
                                            parameters.BindUntypedParameters(args);
                                            parameters.BindHandlerParametersAndEvaluateValue();
                                            foreach (var p in _parent._stackedParameters)
                                            {
                                                p.ResumeChangeListener();
                                            }
                                            if (args == null)
                                                args = new object[] { null };
                                            for (int i = args.Length; i < _parent._eventColumns.Count; i++)
                                            {
                                               _parent._eventColumns[i].SetYourValueToTheBindValueExpression();
                                            }
                                            _parent._isRunning = true;
                                            runWithContext(
                                                delegate
                                                {
                                                    if (_parent.Invokes != null)
                                                        _parent.Invokes(_e);
                                                });
                                            _parent._isRunning = false;

                                            parameters.SetParamatersWithReturnValue();
                                            _parent._isRunning = prevIsRunning;
                                        }
                                        finally
                                        {

                                            if (_parent._stackedParameters.Pop() != parameters)
                                                throw new InvalidOperationException("Event Recursion error");
                                        }
                                    }
                                    switchCommand(callIfHandledAndPossiblySwitchCommand);
                                    _callIfHandled();
                                });
                    });
            }

            class myTriggerWrapper : Trigger
            {
                TriggerForCheckClass _parent;
                Trigger _trigger;

                public myTriggerWrapper(TriggerForCheckClass parent, Trigger trigger)
                {
                    _parent = parent;
                    _trigger = trigger;
                }

                public void TranslateKey(Command ifMatchesThisCommand, Action<Command> runThis)
                {
                    _trigger.TranslateKey(ifMatchesThisCommand, runThis);
                }

                public void DoOnCommand(Action<Command> what)
                {
                    _trigger.DoOnCommand(what);
                }

                public bool WasInvokedFromSameApplication()
                {
                    return _trigger.WasInvokedFromSameApplication();
                }

                public void RunCustomCommand(CustomCommandPrecondition precondition, Action action, bool cancelTrigger)
                {
                    var x = _parent._conditionResult();
                    _parent._conditionResult = () => x;
                    if (x)
                        _trigger.RunCustomCommand(precondition, action, cancelTrigger);
                }
            }
        }

        ColumnCollection _eventColumns;

        List<Action<object, Action>> _tasksCalledFromThisListener = new List<Action<object, Action>>();
        /// <summary>
        /// The <see cref="Action"/> that will be Executed when the <see cref="CommandBase"/> is invoked and all conditions are met
        /// </summary>
        /// <MYEXAMPLE code="HandlerScopeDemo"></MYEXAMPLE>
        public event HandlerInvokeHandler Invokes;
        ///<summary>Used to associate columns as parameters of this event</summary>
        /// <remarks>Rarely if ever used</remarks>
        /// <MYEXAMPLE code=HandlerParameters pubs="N">Usage of handler parameters</MYEXAMPLE>
        public ColumnCollection Parameters
        {
            get { return _eventColumns; }
        }
        /// <summary>
        /// Associates a task with the <this/>
        /// </summary>
        /// <typeparam name="taskType">The type of the associated task</typeparam>
        /// <param name="cachedTaskBase">the associated task</param>
        /// <remarks>Used mainly in master detail scenarios. See <see cref="CachedTask{taskClass}"/></remarks>
        public void RegisterCalledTask<taskType>(CachedTask<taskType> cachedTaskBase) where taskType : class
        {
            RegisterCalledTask(cachedTaskBase, () => true);
        }

        /// <summary>
        /// Associates a task with the <this/>
        /// </summary>
        /// <typeparam name="taskType">The type of the associated task</typeparam>
        /// <param name="cachedTaskBase">the associated task</param>
        /// <remarks>Used mainly in master detail scenarios. See <see cref="CachedTask{taskClass}"/></remarks>
        public void RegisterCalledTask<taskType>(CachedTask<taskType> cachedTaskBase, Func<bool> condition) where taskType : class
        {
            _tasksCalledFromThisListener.Add(
                (taskToMatch, doIfMatches) =>
                {
                    ((CachedTaskBase)cachedTaskBase).IfYourTaskIsOfTheSameTypeAs(taskToMatch,
                        () =>
                        {
                            if (condition()) doIfMatches();
                        });
                });
        }

        bool ListenerInternal.ApplyAndReturnTrueToPropegate(ScopeChecker scope, ListenerRunner runner, RunInTaskEventsContext runInTaskEventsContext, bool applyExpressionEvents)
        {
            if (!scope.Check(_scope))
                return true;
            bool handled = false;
            if (_trigger == null)
                return true;

            var e = new HandlerInvokeEventArgs();
            try
            {
                runner.RunNormalListener(cb => _control.Check(cb), new TriggerForCheckClass(this, e, delegate { handled = true; },
                    x => runInTaskEventsContext(x, _trigger.AllowParentViewAccordingToHandlerContext()), applyExpressionEvents), _module);
            }
            catch (Firefly.Box.Advanced.FlowAbortException ex)
            {
                ex.DoYourStuff();
                throw;
            }
            return !handled || !e.Handled;
        }

        void ListenerInternal.SendCustomCommandByNameTo(string name, Action<CustomCommand> action)
        {
            if (_trigger != null)
                _trigger.SendCustomCommandByNameTo(name, action);
        }

        void ListenerInternal.ApplyTimerAndExpressionEvents(TimerAndExpressionHandlerRunner runner)
        {
            ApplyEvent(runner, (command, action) => command.ApplyTimerAndExpressionEvents(action, _condition, runner.RunCustomCommand));
        }

        void ListenerInternal.IfYouCanRun(object thisTask, InvokeCommand runThisWithTheAppropriateCommand)
        {
            if (_trigger == null)
                return;
            if (!_condition()) return;
            foreach (var action in _tasksCalledFromThisListener)
            {
                var found = false;
                action(thisTask, () =>
                                     {
                                         runThisWithTheAppropriateCommand(_trigger, _control);
                                         found = true;
                                     });
                if (found) return;
            }
        }

        bool ListenerInternal.WillThisCommandTriggerYou(Command command, IControl sender, ScopeChecker scopeChecker, bool ignoreCondition)
        {
            if (_trigger == null)
                return false;
            return _trigger.WillThisCommandTriggerYou(command) && _control.Check(sender) && scopeChecker.Check(_scope) && (ignoreCondition || _condition());
        }

        void ApplyEvent(TimerAndExpressionHandlerRunner runner, Action<Command, Action> checkTriggerAndRun)
        {
            if (!runner.CheckScopeAndControl(_scope, c => _control.Check(c)))
                return;
            if (_trigger == null) return;

            checkTriggerAndRun(_trigger,
                               () =>
                               {
                                   if (Invokes != null)
                                       runner.WrapRunningOfHandler(() => Invokes(new HandlerInvokeEventArgs()));
                               });

        }

        void ListenerInternal.ApplyExpressionEvents(TimerAndExpressionHandlerRunner runner)
        {
            ApplyEvent(runner, (command, action) => command.ApplyExpressionEvents(action, _condition, runner.RunCustomCommand));
        }

        bool ListenerInternal.RunBeforeOtherHandlers()
        {
            return _control.RunBeforeOtherHandlers();
        }

        public void SendObjectColumnEventName(ColumnBase comColumn, Action<string> doThis)
        {
            _trigger.SendObjectColumnEventName(comColumn, doThis);
        }
    }

    class ControlIdentifierForHandler
    {
        IControl _control;
        string _controlTag;
        Predicate<ControlBase> _ifControlMatches;

        public static ControlIdentifierForHandler MatchesAll = new ControlIdentifierForHandler();

        ControlIdentifierForHandler()
        {

        }

        public ControlIdentifierForHandler(string controlTag)
        {
            _controlTag = controlTag;
        }

        public ControlIdentifierForHandler(IControl control)
        {
            _control = control;
        }

        public ControlIdentifierForHandler(Predicate<ControlBase> ifControlMatches)
        {
            _ifControlMatches = ifControlMatches;
        }

        public bool Check(IControl checkMe)
        {
            if (_control != null)
                return checkMe != null && _control.AreYouThis(checkMe);

            if (!string.IsNullOrEmpty(_controlTag))
                return checkMe != null && checkMe.TagEquals(_controlTag);

            if (_ifControlMatches != null)
            {
                if (checkMe == null) return _ifControlMatches(null);
                return checkMe.Matches(_ifControlMatches);
            }
            return true;
        }

        public IControl GetIControlForMatching()
        {
            return new myControlForMatching(this);
        }

        class myControlForMatching : IControl
        {
            ControlIdentifierForHandler _parent;

            public myControlForMatching(ControlIdentifierForHandler parent)
            {
                _parent = parent;
            }

            public void Init(ActionsForControls actionsForControls, Suspended suspendManager)
            {
            }

            public void ActivateUI()
            {

            }

            public void DoOnColumnControl(Action<ColumnControl> what)
            {
            }

            public bool AreYou(Control control)
            {
                if (_parent._control == null && string.IsNullOrEmpty(_parent._controlTag)) return false;
                var cb = control as ControlBase;
                return cb == null ? false : _parent.Check(cb);
            }

            public void ResetDeferredBounds()
            {
            }

            public void AddDataViewElements(DataViewElementsCollector toMe)
            {
            }

            public void BindProperties(PropertyBinder binder)
            {
            }

            public void BlockUIChanges()
            {
            }

            public void UnblockUIChanges()
            {
            }

            public bool SuppressFocusedControlValidationInNavigation
            {
                get { return false; }
            }

            bool IControl.TagEquals(string controlTag)
            {
                return controlTag.Equals(_parent._controlTag, StringComparison.InvariantCultureIgnoreCase);
            }

            public void ApplyLoadingTimeOnlyBindings()
            {

            }

            public void VisitSubForm(Action<ISubForm> visit)
            {
            }

            public void ProvideMaxToleratedFormWidthReduction(Action<int> provide)
            {
            }

            public void ReevaluateTabIndex()
            {
            }

            public bool AllowedToCauseExpandOfOtherControls()
            {
                return false;
            }

            public bool AreYouThis(IControl checkMe)
            {
                return _parent._control == null ? false : _parent._control.AreYouThis(checkMe);
            }

            public bool Matches(Predicate<ControlBase> ifControlMatches)
            {
                return _parent._control == null ? false : _parent._control.Matches(ifControlMatches);
            }
        }

        public bool RunBeforeOtherHandlers()
        {
            return _control != null || !string.IsNullOrEmpty(_controlTag) || _ifControlMatches != null;
        }
    }
}