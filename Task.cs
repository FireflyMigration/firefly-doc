using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.DataAccess;
using Firefly.Box.Engine;
using Firefly.Box.Flow;
using Firefly.Box.Interop;
using Firefly.Box.UI;
using Firefly.Box.UnderConstruction.Advanced;
using Firefly.Box.UnderConstruction.UI.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;
using Firefly.Box.UI.Advanced;
using Control = System.Windows.Forms.Control;
using EventHandler = WizardOfOz.Witch.Engine.EventHandler;
using Form = Firefly.Box.UI.Form;
using Timer = Firefly.Box.Engine.Timer;
using System.Linq;


namespace Firefly.Box.Advanced
{


    class HandlersAddDoc : Firefly.Box.Doc.DocumentationAttribute
    {
        protected override void DocumentMethod(Firefly.Box.Doc.DocumentItem item, MethodBase method, Firefly.Box.Doc.SpecialMethodTools tools)
        {
            item.SetSummary("Creates a {0} and adds it to the handlers collection");
            tools.Param("column", "The {0} to that triggers the event, that this handler should listen to.", typeof(ComColumn<>));
            tools.Param("eventName", "The name of the activeX event that will trigger the handler.");
            tools.Param("keyCombination", "The key combination that will trigger this handler.");
            tools.Param("triggeringCommand", "The command that will trigger this handler.");
            tools.Param("triggeringCustomCommand", "The CustomCommand that will trigger this handler.");
            tools.Param("triggeringControl",
                        "Binds the handler to only be triggered if the specified control is the current control");
            tools.Param("triggeringControlsTag",
                        "Binds the handler to only be triggered if the current control's tag, matches this value");
            tools.Param("ifControlMatches",
                        "Binds the handler to only be triggered if the current control matches this predicate.");
        }
    }
    /// <summary>
    /// Represents a task's handler collection.
    /// </summary>
    /// <remarks>
    /// Handlers are added and created by this object, in <see cref="UIController"/> and <see cref="BusinessProcess"/>.
    /// These handler can change the default behaviours of <see cref="Command"/>s.
    /// </remarks>
    /// <MYEXAMPLE code="HandlerScopeDemo"></MYEXAMPLE>
    [DebuggerDisplay("Count = {Count}")]
    public class HandlerCollection : System.Collections.IEnumerable
    {
        TaskFlowRunner _taskFlowRunner;

        List<ListenerInternal> _handlers;
        Task _parent;
        TaskType _taskType;
        internal HandlerCollection(TaskFlowRunner taskFlowRunner, List<ListenerInternal> handlers, Task parent, TaskType taskType)
        {
            _parent = parent;
            _taskFlowRunner = taskFlowRunner;
            _handlers = handlers;
            _taskType = taskType;

        }

        [HandlersAddDoc]
        public Handler Add<T>(ComColumn<T> column, string eventName, HandlerScope scope) where T : class
        {
            var x = Add(column, eventName);
            x.Scope = scope;
            return x;
        }

        public Handler Add<T>(ComColumn<T> column, string eventName) where T : class
        {
            return Add(new ObjectEvent<T>(column, eventName));
        }

        public Handler Add<T>(string eventName, HandlerScope scope) where T : class
        {
            var x = Add<T>(eventName);
            x.Scope = scope;
            return x;
        }

        public Handler Add<T>(string eventName) where T : class
        {
            return Add(new ObjectEvent<T>(null, eventName));
        }

        public Handler Add(Keys keyCombination, HandlerScope scope)
        {
            var x = Add(keyCombination);
            x.Scope = scope;
            return x;
        }

        public Handler Add(Keys keyCombination)
        {
            return Add(new KeyCombination(keyCombination));
        }

        public Handler Add(Keys keyCombination, ControlBase triggeringControl, HandlerScope scope)
        {
            var x = Add(keyCombination, triggeringControl);
            x.Scope = scope;
            return x;
        }

        public Handler Add(Keys keyCombination, ControlBase triggeringControl)
        {
            return Add(new KeyCombination(keyCombination), triggeringControl);
        }

        public Handler Add(Keys keyCombination, Predicate<ControlBase> ifControlMatches, HandlerScope scope)
        {
            var x = Add(keyCombination, ifControlMatches);
            x.Scope = scope;
            return x;
        }

        public Handler Add(Keys keyCombination, Predicate<ControlBase> ifControlMatches)
        {
            return Add(new KeyCombination(keyCombination), ifControlMatches);
        }

        public Handler Add(Keys keyCombination, string triggeringControlTag, HandlerScope scope)
        {
            var x = Add(keyCombination, triggeringControlTag);
            x.Scope = scope;
            return x;
        }

        public Handler Add(Keys keyCombination, string triggeringControlTag)
        {
            return Add(new KeyCombination(keyCombination), triggeringControlTag);
        }

        public Handler Add(Command triggeringCommand, HandlerScope scope)
        {
            var x = Add(triggeringCommand);
            x.Scope = scope;
            return x;
        }

        public Handler Add(Command triggeringCommand)
        {
            return Add(triggeringCommand, ControlIdentifierForHandler.MatchesAll);
        }

        public Handler Add(Command triggeringCommand, ControlBase triggeringControl, HandlerScope scope)
        {
            var x = Add(triggeringCommand, triggeringControl);
            x.Scope = scope;
            return x;
        }

        public Handler Add(Command triggeringCommand, ControlBase triggeringControl)
        {
            return Add(triggeringCommand, new ControlIdentifierForHandler(triggeringControl));
        }

        public Handler Add(Command triggeringCommand, string triggeringControlTag, HandlerScope scope)
        {
            var x = Add(triggeringCommand, triggeringControlTag);
            x.Scope = scope;
            return x;
        }

        public Handler Add(Command triggeringCommand, string triggeringControlTag)
        {
            return Add(triggeringCommand, new ControlIdentifierForHandler(triggeringControlTag));
        }

        public Handler Add(Command triggeringCommand, Predicate<ControlBase> ifControlMatches, HandlerScope scope)
        {
            var x = Add(triggeringCommand, ifControlMatches);
            x.Scope = scope;
            return x;
        }

        public Handler Add(Command triggeringCommand, Predicate<ControlBase> ifControlMatches)
        {
            return Add(triggeringCommand, new ControlIdentifierForHandler(ifControlMatches));
        }

        Handler Add(Command triggeringCommand, ControlIdentifierForHandler control)
        {
            var handler = new Handler(triggeringCommand, control, _parent.Module, _parent);
            _handlers.Add(handler);
            return handler;
        }



        /// <summary>
        /// Adds a <see cref="DatabaseErrorHandler"/>
        /// </summary>
        /// <param name="triggeringError">The error to monitor</param>
        /// <returns>A <see cref="DatabaseErrorHandler"/> that will be invoked when this error ocures</returns>
        /// <MYEXAMPLE code="DatabaseErrorHandling"></MYEXAMPLE>
        public DatabaseErrorHandler AddDatabaseErrorHandler(DatabaseErrorType triggeringError, HandlerScope scope)
        {
            var x = AddDatabaseErrorHandler(triggeringError);
            x.Scope = scope;
            return x;
        }

        public DatabaseErrorHandler AddDatabaseErrorHandler(DatabaseErrorType triggeringError)
        {
            var l = new DatabaseErrorHandler(triggeringError);
            _handlers.Add(l);
            return l;
        }
        /// <summary>
        /// Gets the number of handlers in this collection
        /// </summary>
        [Obfuscation]
        public int Count
        {
            get { return _handlers.Count; }
        }

        public IEnumerator GetEnumerator()
        {
            return _handlers.GetEnumerator();
        }
    }
}

namespace Firefly.Box
{
    /// <summary>
    /// Used to determine the timing in which a task is exited.
    /// </summary>
    /// <MYEXAMPLE code="Exit">Usage of exit</MYEXAMPLE>
    public enum ExitTiming
    {
        /// <summary>
        /// After the row is loaded, but before the EnterRow event.
        /// </summary>
        BeforeRow,
        /// <summary>
        /// After the row is saved to the Database
        /// </summary>
        AfterRow,
        /// <summary>
        /// As soon as possible
        /// </summary>
        ///<remarks>
        /// If the row was not loaded yet, it behaves the same as <see cref="BeforeRow"/>. 
        /// Otherwise it will be checked after each action the user performs, or when the row is left.
        /// </remarks>
        AsSoonAsPossible
    }

    [System.ComponentModel.ToolboxItem(false)]
    [DebuggerDisplay("{Title}")]
    internal class Task : ITask
    {
        TaskExit _exitStrategy = DoNotExit.Instance;
        RecomputeManager _recomputeManager;
        TaskType _taskType;
        HostEnvironment _host;
        EventHandler _currentEventHandler;
        DataAndUserFlow _dataAndUserFlow;
        internal FormForTask _mainForm = DummyForm.Instance;
        string _title = "";
        [Obfuscation]

        ModuleController _module;
        HostedItemClass _hostedItem;
        TaskFlowRunner _taskFlowRunner;
        ParametersClass _parameters = new ParametersClass();

        class myContextRunner : ContextRunner
        {
            Task _parent;

            public myContextRunner(Task parent)
            {
                _parent = parent;
            }

            public void RunInContext(Action command)
            {
                _parent._currentContext.RunInContext(command);
            }

            public ContextInstance CreateContextInstance()
            {
                return _parent._currentContext.CreateContextInstance();
            }
        }

        bool _suppresLockingInBrowseMode;
        bool _showEmptyRowValuesWhenNoRows;
        bool _parentViewAccordingToHandlerContext;
        bool _processExpressionCommandHandlersInOrderWithOtherHandlers;
        bool _useChildOpenTransaction;
        public Task(TaskType taskType, TaskSettings settings)
        {
            _useChildOpenTransaction = settings.UseChildOpenTransaction;
            _suppresLockingInBrowseMode = settings.SuppressRowLockingInBrowseActivity;
            _showEmptyRowValuesWhenNoRows = settings.ShowEmptyRowValuesWhenNoRows;
            _parentViewAccordingToHandlerContext = settings.ParentViewAccordingToHandlerContext;
            _processExpressionCommandHandlersInOrderWithOtherHandlers = settings.ProcessExpressionCommandHandlersInOrderWithOtherHandlers;
            _leaveRow = new FlowEvent();
            _enterRow = new doEnterRow(this);

            _transactionScopeStrategy = TransactionScopesStrategy.CreateTransactionScopesStrategy(new myTaskTransactionManager(this), Box.TransactionScopes.None);

            if (settings.ConditionalTransaction)
                _transactionStarter = new ConditinedTransactionStarter(this);
            else
                _transactionStarter = new TransactionStartStrategyTrue();
            _recomputeManager = new RecomputeManager(new myContextRunner(this), settings.AccumulateChangeEventOnReevaluation, settings.BindValuesInActiveControllerContext);
            _currentEventHandler = new NullEventHandler();
            _taskFlowRunner = new myTaskFlowRunner(this);
            _taskType = taskType;


            _dataAndUserFlow =
                new DataAndUserFlow(_recomputeManager,
                                    new MyMonitoredDatabaseClient(this),
                                    taskType.AColumnWasSelected, x => _transactionTypeStrategy.IgnoreSessionRowsSource() ? x : _currentContext.WrapRowsSource(x), taskType.PrepareQueryEarly, settings.GetSorting());



            _handlersCollection = new HandlerCollection(_taskFlowRunner, _handlers, this, _taskType);
            _hostedItem = new HostedItemClass(this);
        }

        public interface TaskSettings
        {
            bool UseChildOpenTransaction { get; }
            bool SuppressRowLockingInBrowseActivity { get; }
            bool ShowEmptyRowValuesWhenNoRows { get; }
            bool ParentViewAccordingToHandlerContext { get; }
            bool ProcessExpressionCommandHandlersInOrderWithOtherHandlers { get; }
            bool ConditionalTransaction { get; }
            bool AccumulateChangeEventOnReevaluation { get; }
            bool BindValuesInActiveControllerContext { get; }


            RowsProgressHandler GetSorting();
        }

        public class DefaultTaskSettings : TaskSettings
        {
            public bool UseChildOpenTransaction { get; private set; }
            public bool SuppressRowLockingInBrowseActivity { get; private set; }
            public bool ShowEmptyRowValuesWhenNoRows { get; private set; }
            public bool ParentViewAccordingToHandlerContext { get; private set; }
            public bool ProcessExpressionCommandHandlersInOrderWithOtherHandlers { get; private set; }
            public bool ConditionalTransaction { get; private set; }
            public bool AccumulateChangeEventOnReevaluation { get; private set; }
            public bool BindValuesInActiveControllerContext { get; private set; }



            RowsProgressHandler TaskSettings.GetSorting()
            {
                return null;
            }
        }



        class myTaskTransactionManager : TaskTransactionManager
        {
            Task _parent;

            public myTaskTransactionManager(Task parent)
            {
                _parent = parent;
            }

            public void StartTransaction(bool checkRowLocking)
            {
                _parent._transactionStarter.StartTransaction(_parent._currentContext, checkRowLocking, () => _parent._currentContext.StartTransaction(_parent._transactionTypeStrategy, new MyMonitoredDatabaseClient(_parent)));
            }

            public void Commit()
            {
                _parent._currentContext.Commit(new MyMonitoredDatabaseClient(_parent));
            }

            public void RunMonitoredCommand(Action command, TransactionRollbackDelegate callMeIfYouRollbacked)
            {
                _parent._currentContext.RunMonitoredCommand(command, callMeIfYouRollbacked);
            }

            public void RollbackIfYouAreARootTransaction()
            {
                _parent._currentContext.RollbackIfYouAreARootTransaction();
            }

            public void RunRecoverableMonitoredCommand(Action command, Action callMeIfYouRollbacked, bool throwExceptionIfNotRecover)
            {
                _parent._currentContext.RunRecoverableMonitoredCommand(command, callMeIfYouRollbacked, throwExceptionIfNotRecover);
            }
        }

        void RunMonitoredRowLevelCommand(Action command, bool considerEndingTask)
        {
            _transactionScopeStrategy.RunMonitoredRowLevelCommand(command,
                () =>
                {
                    if (considerEndingTask && RunTaskCondition(() => _exitStrategy.AfterLeaveRow()))
                        EndTask(false);
                    _lockingStrategy.RowWasLeft();
                    RunMonitoredRowLevelCommand(() => _taskType.RowLevelTransactionFailed(), considerEndingTask);
                });
        }

        public event DatabaseErrorEventHandler PreviewDatabaseError, DatabaseErrorOccurred;

        class MyMonitoredDatabaseClient : MonitoredDatabaseClient
        {
            Task _parent;

            public MyMonitoredDatabaseClient(Task parent)
            {
                _parent = parent;
            }

            public void PreviewError(DatabaseErrorEventArgs e)
            {
                _parent._taskType.DatabaseErrorOccured();
                if (_parent.PreviewDatabaseError != null)
                    _parent.PreviewDatabaseError(e);
            }

            public void RunCallStackHandlers(ListenerRunner e)
            {
                _parent._currentEventHandler.Invoke(e);
            }

            public void ErrorLastHandler(DatabaseErrorEventArgs e)
            {
                if (_parent.DatabaseErrorOccurred != null)
                    _parent.DatabaseErrorOccurred(e);
                if (e.HandlingStrategy == DatabaseErrorHandlingStrategy.Ignore && e.ErrorType == DatabaseErrorType.FailedToInitializeEntity)
                    _parent._wasLastErrorEntityInitializationThatWasSupposedToBeIgnored = true;
                if (e.ErrorType == DatabaseErrorType.UpdatedRowWasChangedSinceLoaded && e.HandlingStrategy != DatabaseErrorHandlingStrategy.Ignore)
                    _parent._taskType.UpdatedRowWasChangedSinceLoaded();
            }
        }

        public bool CloseMainForm()
        {
            var result = _mainForm.Deactivate(true);
            if (result)
                _cachedTaskForTask.FormClosed();
            _currentContext = TaskRunContextDummy.Instance;
            _currentEventHandler = new NullEventHandler();
            return result;
        }

        class myTaskFlowRunner : TaskFlowRunner
        {
            Task _parent;

            public myTaskFlowRunner(Task parent)
            {
                _parent = parent;
            }


            public void UserChangedValueReevaluateExpand()
            {
                _parent._taskType.ReevaluateExpand();
            }

            public bool IsNewRow()
            {
                return _parent._activityStrategy.IsNewRow();
            }

            public void GroupLeave(Group group)
            {
                _parent._transactionScopeStrategy.GroupLeave(group);
            }

            public void GroupEnter(Group group)
            {
                _parent._transactionScopeStrategy.GroupEnter(group);
            }

            public void InvokeComEvent(Command command, bool immediate, object[] args)
            {
                _parent._currentContext.InvokeOnLogicThread(
                    () => _parent.HandleCommand(command, args, null, handling => handling.OnCurrentlyActiveTask(
                        invoking =>
                        {
                            if (immediate)
                                invoking.Invoke(() => { });
                            else
                                invoking.Raise(true);
                        }, false)));
            }

            public void ForEachObjectColumnEvent(ColumnBase comColumn, Action<string> doThis)
            {
                _parent._handlers.ForEach(listenerInternal => listenerInternal.SendObjectColumnEventName(comColumn, doThis));
            }

            public void RunInContext(Action command)
            {
                _parent._currentContext.RunInContext(command);
            }

            public ContextInstance CreateContextInstance()
            {
                return _parent._currentContext.CreateContextInstance();
            }

            public void AddDeltaOf(ColumnBase column, Action<Number> addValue, Func<Number> expression)
            {
                _parent._currentContext.RunOnCurrentTask(
                    t =>
                    {
                        Number startValue = 0, currentValue = 0;
                        Number delta = 0;
                        delta = t._recomputeManager.DeltaOf(expression, t._activityStrategy, out currentValue, out startValue);
                        if (column.Entity != null && column.Entity != t.From)
                        {
                            foreach (var item in t.Relations)
                            {
                                if (item.From == column.Entity)
                                {
                                    item.AddDeltaOf(addValue, startValue, currentValue, delta);
                                    return;
                                }
                            }
                        }
                        addValue(delta);
                    });
            }

            public void RefreshControl(Action refresh)
            {
                refresh();
            }
        }

        #region Run Methods
        TaskRunContext _currentContext = TaskRunContextDummy.Instance;

        TransactionScopes _transactionScope = Box.TransactionScopes.None;

        TransactionScopesStrategy _transactionScopeStrategy;

        private ILockingStrategy _lockingStrategy = new DummyLockingStrategy();
        LockingStrategy _lockingStrategyEnum = LockingStrategy.None;

        public LockingStrategy RowLocking
        {
            get { return _lockingStrategyEnum; }
            set
            {
                _lockingStrategyEnum = value;
            }
        }

        RowLocker _myRowLocker;
        class BrowseActivitySuppressor : RowLocker
        {
            RowLocker _source;
            Task _parent;

            public BrowseActivitySuppressor(RowLocker source, Task parent)
            {
                _source = source;
                _parent = parent;
            }

            public void Lock(DataProviderRow row, bool CheckForChanges)
            {
                if (_parent.Activity != Box.Activities.Browse)
                    _source.Lock(row, CheckForChanges);
            }

            public void StartOfRow()
            {
                if (_parent.Activity != Box.Activities.Browse)
                    _source.StartOfRow();
            }

            public void Unlock()
            {
                if (_parent.Activity != Activities.Browse)
                    _source.Unlock();
            }

            public bool AllowLock()
            {
                return _parent.Activity != Activities.Browse;
            }

            public void AfterLockWithCheckChanges()
            {
                if (_parent.Activity != Activities.Browse)
                    _source.AfterLockWithCheckChanges();
            }

            public void UnlockRelatedRow(DataProviderRow row)
            {
            }
        }
        class myRowLocker : RowLocker
        {
            Task _parent;
            bool _wasRowLocked = false;

            public myRowLocker(Task parent)
            {
                _parent = parent;
            }

            List<DataProviderRow> _lockedRows = new List<DataProviderRow>();
            public void Lock(DataProviderRow row, bool CheckForChanges)
            {
                if (!_wasRowLocked)
                {
                    _wasRowLocked = true;
                    _parent._transactionScopeStrategy.BeforeLockRow();
                }
                bool rowWasLocked = true;
                if (_parent._taskType.IgnoreLockExceptions())
                    row.LockAndIgnoreExceptions();
                else
                    row.Lock(() =>
                    {
                        if (CheckForChanges)
                            _parent._taskType.UpdatedRowWasChangedSinceLoaded();
                        rowWasLocked = false;
                    }, CheckForChanges);
                if (rowWasLocked)
                {
                    _lockedRows.Add(row);
                    _parent._lockListener(row);
                }
            }

            public void StartOfRow()
            {
                _lockedRows.Clear();
                _wasRowLocked = false;
            }

            public void Unlock()
            {
                foreach (var list in _lockedRows)
                {
                    list.Unlock();
                    _parent._unlockListener(list);
                }
                _lockedRows.Clear();
                _wasRowLocked = false;
            }

            public bool AllowLock()
            {
                return true;
            }

            public void AfterLockWithCheckChanges()
            {
                _parent._taskType.AfterLockWithCheckChanges();
            }

            public void UnlockRelatedRow(DataProviderRow row)
            {
                var x = _lockedRows.IndexOf(row);
                if (x >= 0)
                {
                    row.Unlock();
                    _lockedRows.RemoveAt(x);
                }
            }
        }
        bool _taskEnded = false;
        OnRowLoadedDelegate _onRowLoaded;
        bool _suppressLockingDuringInit;
        class TaskRelationRowLoadingHelper : RelationRowLoadingHelper
        {
            Task _parent;

            public TaskRelationRowLoadingHelper(Task parent)
            {
                _parent = parent;
            }

            public void OnRowLoaded(object context, DataProviderRow row, Action resetDataToColumns)
            {
                _parent._onRowLoaded(context, row,
                    resetDataToColumns);
            }
            public void OnRowUnLoaded(DataProviderRow row)
            {
                _parent._lockingStrategy.RelationRowUnloaded(row);
            }

            public bool LockAllRows(bool isForRelation)
            {
                return !_parent._suppressLockingDuringInit && _parent._lockingStrategy.LockAllRows(() => _parent.InTransaction, isForRelation);
            }
        }
        class EnqueActivationCommands
        {
            Queue<Action> _que;

            public EnqueActivationCommands(Queue<Action> que)
            {
                _que = que;
            }
            public void Do(Action what)
            {
                _que.Equals(what);
            }
        }
        class PerformActivationCommandStrategy
        {
            public static PerformActivationCommandStrategy Instance = new PerformActivationCommandStrategy();
            PerformActivationCommandStrategy()
            {
            }

            public void Do(Action what)
            {
                what();
            }
        }
        bool _wasLastErrorEntityInitializationThatWasSupposedToBeIgnored = false;
        Action<bool> _displaySubForms = delegate { };
        bool _afterLoad;
        public void Run(TaskRunner taskRunner)
        {
            _host = Context.Current.HostContext;
            var activationCommands = new Queue<Action>();
            _runActivationCommand = new EnqueActivationCommands(activationCommands).Do;

            RunTask runTask =
                delegate (TaskRunContext context)
                {
                    if (Context.Current.ActiveTasks.Count > 1)
                        _taskType.UseCallingTaskCurrentHandledCommandAndKeys(
                        () =>
                        {
                            _currentHandledCommand = Context.Current.ActiveTasks[Context.Current.ActiveTasks.Count - 2].CurrentHandledCommand;
                        });

                    context.PushEventManager(this);
                    bool hadLoadTask = false;
                    try
                    {
                        _currentContext = context;
                        _callMeBeforeYouAreRunned();
                        taskRunner.LoadTask(
                            delegate (LoadTaskCommandDelegate loadTaskCommand, bool allowForm)
                            {
                                hadLoadTask = true;
                                var runTools = new RunToolsForTaskTypeClass(this, context);
                                _currentEventHandler = runTools;
                                var disconnectColumnsFromTask = new List<Action>();
                                _dataAndUserFlow.BeginTaskForColumns(_taskFlowRunner, disconnectColumnsFromTask.Add);
                                List<Action> internalDisposedCommands = null;
                                try
                                {
                                    _load.Do();
                                    _afterLoad = true;
                                    _activityStrategy.ReplaceActivityWithActivityOfParent(
                                        () =>
                                        {
                                            if (Context.Current.ActiveTasks.Count > 1)
                                                SetActivity(Context.Current.ActiveTasks[Context.Current.ActiveTasks.Count - 2].Activity);
                                            else
                                                SetActivity(Activities.Browse);
                                        });

                                    _transactionScopeStrategy.SetTransactionScopeGroup(TransactionScopeGroup);
                                    _myRowLocker = new myRowLocker(this);
                                    if (_suppresLockingInBrowseMode)
                                        _myRowLocker = new BrowseActivitySuppressor(_myRowLocker, this);

                                    _onRowLoaded = (c, a, reloadColumnData) =>
                                    {
                                        if (!_suppressLockingDuringInit)
                                            _lockingStrategy.Loaded(c, a, reloadColumnData);
                                    };
                                    _dataAndUserFlow.SetRowLoadedListener(new TaskRelationRowLoadingHelper(this));
                                    _lockingStrategy = WizardOfOz.Witch.DataAccess.Locking.Create(LockingStrategy.None, _myRowLocker);
                                    _transactionStarter.ApplyLockingStrategy(
                                        delegate
                                        {
                                            //    _transactionScopeStrategy.CheckLockingStrategy(_lockingStrategyEnum);
                                            _lockingStrategy = WizardOfOz.Witch.DataAccess.Locking.Create(_lockingStrategyEnum, _myRowLocker);
                                        });
                                    _dataAndUserFlow.AddTransactionProviderTo(provider => _currentContext.AddTransactionProvider(provider, new MyMonitoredDatabaseClient(this)));

                                    _mainForm.BeforeBindingFormToTask();
                                    _canChangeForm = false;

                                    _runActivationCommand = PerformActivationCommandStrategy.Instance.Do;
                                    while (activationCommands.Count > 0)
                                    {
                                        activationCommands.Dequeue()();
                                    }



                                    bool crashTaskBecauseEntityNotInitialized = false;
                                    _wasLastErrorEntityInitializationThatWasSupposedToBeIgnored = false;
                                    _transactionScopeStrategy.RunMonitoredTaskLevelCommand(
                                        delegate
                                        {
                                            if (internalDisposedCommands != null)
                                                internalDisposedCommands.ForEach(a => a());
                                            try
                                            {
                                                internalDisposedCommands = new List<Action>();

                                                _dataAndUserFlow.BeginTaskForEntities(internalDisposedCommands.Add, () => _currentContext.IsOptimisticConcurrencyRequired());
                                                if (_lockingStrategyEnum != LockingStrategy.None)
                                                {
                                                    _transactionStarter.CheckThatLockingIsInATransaction(() =>
                                                    {
                                                        bool needTransactions = false;
                                                        context.CallMeIfYouHaveATransactionalEntitiy((locksAreOn, requireTransactionForLocking) =>
                                                        {
                                                            if (locksAreOn && requireTransactionForLocking)
                                                                needTransactions = true;
                                                        });
                                                        if (needTransactions)
                                                            if (_transactionScope == TransactionScopes.None)
                                                            {
                                                                TransactionScope = TransactionScopes.RowLocking;
                                                            }
                                                            else
                                                            {
                                                                _transactionScopeStrategy.CheckLockingStrategy(_lockingStrategyEnum);
                                                            }
                                                    });
                                                }
                                                if (_wasLastErrorEntityInitializationThatWasSupposedToBeIgnored)
                                                {
                                                    crashTaskBecauseEntityNotInitialized = true;
                                                    throw new RollbackException(false);
                                                }

                                                _dataAndUserFlow.AddMandatoryColumns(_taskFlowRunner,
                                                                                     delegate (Action obj)
                                                                                     {
                                                                                         internalDisposedCommands.Add(obj);
                                                                                     },
                                                                                     x =>
                                                                                     {
                                                                                         _taskType.
                                                                                             SelectMandatoryColumns(x);
                                                                                         _mainForm.DoOnColumns(x);
                                                                                     }, _taskType.AddMandatoryColumns);

                                                _taskType.AboutToRun(_recomputeManager, c => _subFormRunningState.ClearSavedDataViewBeforeRerun(c), _mainForm.ForceRefreshOfSubformsOnDoCompute);
                                                _recomputeManager.TaskStart();

                                                _taskType.ResetFilters();
                                                runTools.ClearCommands();
                                                runTools.Add(Command.ExitApplication,
                                                             delegate { _currentContext.ExitApplication(); }, action => { });
                                                runTools.Add(Command.CloseForm, (control, args) =>
                                                    Raise(Command.Exit, false, new object[0], () => { }, null, enqueue => enqueue.BeforeOtherQueuedCommands(true)));

                                                _mainForm.AddActionsTo(runTools);

                                                if (_showForm && allowForm)
                                                {
                                                    _mainForm = Context.Current.GetFormForTask(_mainForm);
                                                    _currentContext.SendCurrentForm(form => _mainForm.SetParent(form, false));
                                                    _mainForm.Load(runTools, _recomputeManager, _subFormRunningState);
                                                    _recomputeManager.DoExtractRecomputePathButDoNotDoCompute(false, false);
                                                    _currentContext.DisplayForm((container, manager) => _mainForm.Display(container, manager));
                                                }
                                                else
                                                    _recomputeManager.DoExtractRecomputePathButDoNotDoCompute(false, false);
                                                _dataAndUserFlow.AfterFormDisplay();
                                                _displaySubForms =
                                                    refresh =>
                                                    {
                                                        _mainForm.DisplaySubForms(_recomputeManager, refresh);
                                                        _displaySubForms = delegate { };
                                                    };
                                                runTools.Reset();
                                                _refreshFilterAfterStart = false;
                                                taskRunner.RunTaskSection(() => RunTaskSection(_start));
                                                if (_refreshFilterAfterStart)
                                                    runTools.Reset();
                                                _idleProcessingTimer.Reset();
                                                loadTaskCommand(runTools);
                                                if (_suppressEndTask)
                                                    _suppressEndTask = false;
                                                else
                                                    taskRunner.RunTaskEnd(() => RunTaskSection(_end), _host.WaitForOwnedContexts);
                                            }
                                            catch
                                            {
                                                _lockingStrategy.RowWasLeft();
                                                throw;
                                            }
                                            finally
                                            {
                                                _displaySubForms = delegate { };
                                            }
                                        });
                                    if (crashTaskBecauseEntityNotInitialized)
                                        throw new RollbackException(false);
                                    _parameters.SetParamatersWithReturnValue();
                                }
                                finally
                                {
                                    if (internalDisposedCommands != null)
                                    {
                                        foreach (var internalDisposedCommand in internalDisposedCommands)
                                            internalDisposedCommand();
                                    }
                                    var forceFormClosing = false;
                                    if (_showForm && allowForm)
                                        context.AboutToDeactivateForm(_subFormRunningState, () => forceFormClosing = true);
                                    runTools.DeactivateGrid();
                                    if (forceFormClosing || !_KeepFormVisibleAfterExit())
                                    {
                                        _cachedTaskForTask.TaskExitingWithoutKeepingFormVisible();
                                        CloseMainForm();
                                    }
                                    else
                                    {
                                        _mainForm.Deactivate(false);
                                    }
                                    _dataAndUserFlow.DisposeTaskResources();
                                    _activityStrategy = _originalActivityStrategy;
                                    _lockingStrategy.Dispose();

                                    _recomputeManager.TaskEnded();
                                    taskRunner.DisconnectColumnsFromTask(disconnectColumnsFromTask);

                                    _onRowLoaded = null;
                                }
                            });
                    }
                    finally
                    {

                        if (!hadLoadTask)
                            _currentContext = TaskRunContextDummy.Instance;
                        _taskEnded = true;
                        if (context.PopEventManager() != this) throw new Error.DidNotAnticipateThis();
                    }
                };
            if (_running)
                throw new InvalidOperationException("Task is already running");
            _running = true;

            try
            {
                taskRunner.Execute(_host, _hostedItem, runTask, () => _running = false);
            }
            catch (AbortTaskException)
            {
            }
            finally
            {
                _running = false;
                _taskEnded = false;
                _currentHandledCommand = null;
                _finalHandledCommandSet = false;
                _afterLoad = false;
            }
        }

        void RunTaskSection(FlowEvent action)
        {
            _taskType.RunTaskSection(action);
        }

        bool _running = false;

        bool _suppressEndTask = false;
        public void Run()
        {
            try
            {
                using (_cachedTaskForTask.GetRunnungOfTaskWrapper())
                    Run(new RegularTaskRunner(
                                delegate (RunTools runTools)
                                {
                                    if (!_activityStrategy.InitialActivityIsLegal(_taskType))
                                        _taskType.IllegalInitialActivity();
                                    else if (!_taskEnded)
                                        _taskType.Run(runTools, runTools);
                                }, _module));

            }
            catch (FlowAbortException ex)
            {
                ex.DoYourStuff();
            }
        }

        internal void RunApplication(ModuleController applic)
        {
            Run(new ApplicationRunner(applic,
                                      delegate (RunTools runTools)
                                      {
                                          if (!_taskEnded)
                                              _taskType.Run(runTools, runTools);
                                      }));
        }

        #endregion

        void WrapEventProcessing(Action eventProcessing)
        {
            RunMonitoredRowLevelCommand(eventProcessing, false);
        }

        Firefly.Box.Engine.Timer _idleProcessingTimer = new TimerClass(100);

        void BeforeEnteringRow(DataProviderRow row, Action discardRow, Action<DataProviderRow> useThisRowForReloadData)
        {
            _suppressLockingDuringInit = false;
            _transactionScopeStrategy.BeforeEnterRow();
            _lockingStrategy.StartOfRow();

            var r = new myDataProviderRow(row, discardRow);
            try
            {
                _lockingStrategy.Loaded(this, r, delegate { });
                useThisRowForReloadData(r);
            }
            finally
            {
                r.BeforeEnteringRowCompleted();
            }
        }

        class myDataProviderRow : DataProviderRow
        {

            DataProviderRow _row;
            bool _rowWasAlreadyLoaded = false;
            Action _rowShouldBeRemoved;

            public myDataProviderRow(DataProviderRow row, Action rowShouldBeRemoved)
            {
                _row = row;
                _rowShouldBeRemoved = rowShouldBeRemoved;
            }

            public void SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups()
            {
                _row.SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups();
            }

            public void UpdateDatabaseAcordingToValues()
            {
                _row.UpdateDatabaseAcordingToValues();
            }

            public void Delete()
            {
                _row.Delete();
            }
            public void DoUpdateOrInsertOnSavingRow()
            {
                _row.DoUpdateOrInsertOnSavingRow();
            }

            public void DoDeleteOnSavingRow()
            {
                _row.DoDeleteOnSavingRow();
            }

            public void Lock(Action callIfRowDoesNotExist, bool checkForChanges)
            {
                _rowWasAlreadyLoaded = true;
                _row.Lock(() =>
                {
                    _rowShouldBeRemoved();
                    callIfRowDoesNotExist();
                }, checkForChanges);
            }

            public bool IsNewRow()
            {
                return _row.IsNewRow();
            }

            public void ReloadRowData(Action callIfRowDoesNotExist)
            {
                if (!_rowWasAlreadyLoaded)
                    _row.ReloadRowData(callIfRowDoesNotExist);
            }

            public void ReloadRowDataAndIgnoreExceptions()
            {
                _row.ReloadRowDataAndIgnoreExceptions();
            }

            public bool IsEqualTo(DataProviderRow b)
            {
                var x = b as myDataProviderRow;
                if (x != null)
                    _row.IsEqualTo(x._row);
                return _row.IsEqualTo(b);

            }

            public void Unlock()
            {
                _row.Unlock();
            }

            public void LockAndIgnoreExceptions()
            {
                _row.LockAndIgnoreExceptions();
            }

            public bool HasJoins()
            {
                return _row.HasJoins();
            }

            public DataRowFilter GetFilterChecker()
            {
                return _row.GetFilterChecker();
            }

            public void AddEqualToColumn(ColumnBase parentIdColumn, ColumnBase columnToTakeTheValueFrom, FilterCollection fc)
            {
                _row.AddEqualToColumn(parentIdColumn, columnToTakeTheValueFrom, fc);
            }

            public void BeforeEnteringRowCompleted()
            {
                _rowShouldBeRemoved = () => { };
            }
        }

        void InitRow(DataProviderRow row, RowInitHelper helper)
        {
            _suppressLockingDuringInit = true;
            try
            {
                if (helper.DoBeforeEnteringRowAndReturnTrueToContinueInit(row, BeforeEnteringRow))
                {
                    var prevActivity = Activity;
                    _activityStrategy = _activityStrategy.GetStatusForExistingRow();
                    if (prevActivity != Activity)
                        if (ActivityChanged != null)
                            ActivityChanged();

                    if (helper.DoInitAndReturnTrueToContinue(row, InitRowAndReturnIfMatchesFilter))
                        helper.ComputeNonDataItems(forCurrentRow =>
                            _recomputeManager.ComputeNonDataItems(forCurrentRow));
                    else
                        helper.CleanUp(InitCleanup);
                }
                else
                    helper.CleanUp(InitCleanup);
            }
            finally
            {
                _suppressLockingDuringInit = false;
            }
        }

        void InitCleanup()
        {
            _transactionScopeStrategy.AfterRowWasSaved();
            _lockingStrategy.RowWasLeft();
        }
        bool InitRowAndReturnIfMatchesFilter(DataProviderRow row, bool updateOriginalValues, bool excludeDatabaseRange)
        {
            var rowMatchesFilter = true;
            RunTaskSection(
                () =>
                {
                    _recomputeManager.Init(row, updateOriginalValues,
                        initializer =>
                        {
                            rowMatchesFilter = _dataAndUserFlow.CurrentDataFitsRange(excludeDatabaseRange, initializer);
                            if (rowMatchesFilter)
                                initializer.FinilizeCompute();
                        });
                });
            return rowMatchesFilter;
        }
        void InitNewRow(DataProviderRow row, bool doCompute, bool aboutToEnterRow)
        {
            if (aboutToEnterRow)
            {
                _transactionScopeStrategy.BeforeEnterRow();
                _lockingStrategy.StartOfRow();
                _lockingStrategy.Loaded(this, row, delegate { });
                _recomputeManager.SetOriginalValues(true);
            }
            _recomputeManager.Init(row, aboutToEnterRow,
                initializer =>
                {
                    _dataAndUserFlow.ResetDataToNoRowAndNoDataState();
                    if (doCompute)
                        initializer.Compute(true);
                    else
                        initializer.ExctractRecomputeOnly();
                });
            if (doCompute && aboutToEnterRow)
                _mainForm.ClearDefaultDataFromControls();
        }

        class myQueryConsumerForIterateRows : QueryConsumer
        {
            Task _parent;
            Action _runForEachRow;

            public myQueryConsumerForIterateRows(Task parent, Action runForEachRow)
            {
                _parent = parent;
                _runForEachRow = runForEachRow;
            }

            public void Populate(QueryResult result)
            {
                var state = _parent._recomputeManager.SaveCurrentState();
                _parent._mainForm.BlockUIChangesWhile(
                    () =>
                    {
                        try
                        {
                            var x = new myRowInitHelper();
                            while (result.MoveNext())
                            {
                                _parent.InitRow(result.Current, x);
                                if (!x.GoodRow) continue;
                                _runForEachRow();
                                if (_parent._recomputeManager.RowWasChanged)
                                    result.Current.UpdateDatabaseAcordingToValues();
                            }
                        }
                        catch (FlowAbortException) { }
                        finally
                        {
                            result.Dispose();
                            state.Restore();
                            _parent._recomputeManager.ComputeNonDataItems(true);
                        }
                    });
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

                public bool GoodRow;
                public bool DoInitAndReturnTrueToContinue(DataProviderRow row, InitRowAndReturnIfMatchesFilter initRowAndReturnIfMatchesFilter)
                {
                    GoodRow = initRowAndReturnIfMatchesFilter(row, true, true);
                    return GoodRow;
                }

                public void CleanUp(Action initCleanup)
                {
                }
            }

            public void UserResultProvider(QueryResultProvider provider)
            {
                Populate(provider.FromStart());
            }

            public void UseQueryResult(ResetableQueryResult result, SubQueryResultProvider subQueryResultProvider)
            {
                Populate(new ResettableQueryResultToQueryResult(result));
            }
        }

        public void ReadAllRows(Action runForEachRow)
        {
            var toDispose = new List<IDisposable>();
            foreach (var item in Entities)
            {
                toDispose.Add(Firefly.Box.Testing.TempVal.Create(() => item.Cached, true, item));
                toDispose.Add(Firefly.Box.Testing.TempVal.Create(() => item.CacheEmptyResults, true, item));
                toDispose.Add(Firefly.Box.Testing.TempVal.Create(() => item.CacheNonUniqueResults, true, item));
                toDispose.Add(Firefly.Box.Testing.TempVal.Create(() => item.AllowRowLocking, false, item));
            }
            try
            {
                _dataAndUserFlow.ProviderQueryConsumerHandler(false,
                    delegate (Action<QueryConsumer> obj)
                    {
                        obj(new myQueryConsumerForIterateRows(this, runForEachRow));
                    }, () => { }, false);
            }
            finally
            {
                toDispose.ForEach(x => x.Dispose());
            }
        }

        #region Inner Classes

        class RunToolsForTaskTypeClass : RunTools, RunToolsForTaskType, EventHandler, EventHandlerBuilder, TaskForForm
        {
            Task _parent;
            TaskRunContext _context;
            System.Action<QueryConsumer, bool> _provideQueryTo;

            RowCycleActionsClass _r;
            public RunToolsForTaskTypeClass(Task parent, TaskRunContext context)
            {
                _r = new RowCycleActionsClass(this);
                _parent = parent;
                _context = context;
                _multipleRowsControl = new DummyGridForTask();
            }

            public void Reset()
            {
                _provideQueryTo = delegate (QueryConsumer obj, bool refreshFilter)
                {
                    obj.UserResultProvider(new DummyQuery());
                };

                _parent._dataAndUserFlow.ProviderQueryConsumerHandler(true,
                    delegate (Action<QueryConsumer> obj)
                    {
                        _provideQueryTo = (consumer, b) => obj(consumer);
                    }, PaintForm, _parent._activityStrategy.UseEmptyDataView());
            }

            public void InitRow(DataProviderRow row, RowInitHelper helper)
            {
                _parent.InitRow(row, helper);
            }

            public void InitNewRow(DataProviderRow row, bool doCompute, bool aboutToEnterRow)
            {
                _parent.InitNewRow(row, doCompute, aboutToEnterRow);
            }

            public void ProvideQueryResultTo(QueryConsumer consumer, bool refreshFilter)
            {
                _parent._dataAndUserFlow.ClearRelationsCache();
                _parent._mainForm.RefreshListSources();
                _provideQueryTo(new myQuesryConsumer(this, consumer), refreshFilter);
                _provideQueryTo = delegate (QueryConsumer cons, bool refFilter)
                                      {
                                          var x = false;
                                          _parent._dataAndUserFlow.ProviderQueryConsumerHandler(refFilter,
                                              delegate (Action<QueryConsumer> obj)
                                              {
                                                  obj(cons);
                                                  x = true;
                                              }, () => { }, _parent._activityStrategy.UseEmptyDataView());
                                          if (!x)
                                              cons.UserResultProvider(new DummyQuery());
                                      };
            }

            class myQuesryConsumer : QueryConsumer
            {
                RunToolsForTaskTypeClass _parent;
                QueryConsumer _wrapped;

                public myQuesryConsumer(RunToolsForTaskTypeClass parent, QueryConsumer wrapped)
                {
                    _parent = parent;
                    _wrapped = wrapped;
                }

                public void UserResultProvider(QueryResultProvider provider)
                {
                    _wrapped.UserResultProvider(_parent._parent._activityStrategy.UseEmptyDataView() ?
                        new QueryResultProviderForEmptyDataView(provider) : provider);
                }

                public void UseQueryResult(ResetableQueryResult result, SubQueryResultProvider subQueryResultProvider)
                {
                    if (_parent._parent._activityStrategy.UseEmptyDataView())
                        _wrapped.UseQueryResult(new EmptyQueryResult(), new QueryResultProviderForEmptyDataView(subQueryResultProvider));
                    else
                        _wrapped.UseQueryResult(result, subQueryResultProvider);
                }
            }

            public void UserAskedToUndo()
            {
                _parent._transactionScopeStrategy.UserAskedToUndo(_parent._lockingStrategy.ShouldRollbackOnUndoAndRowTransaction(_parent.Activity, _parent._suppresLockingInBrowseMode));
                _parent._recomputeManager.UndoChangesInCurrentRow();
                _parent._lockingStrategy.RowWasLeft();
            }

            public GridForTask MultipleRowsControl
            {
                get { return _multipleRowsControl; }
            }

            public ActivityStrategy ActivityStrategy
            {
                get { return _parent._activityStrategy; }
            }


            public void RunInteractiveLoop(Func<bool> stop)
            {
                if (!TaskHasEnded())
                {
                    _context.RunMessageLoop(
                        () => stop(), new myMessageHandler(_parent), _parent.WrapEventProcessing);
                }
            }

            public void AddMultipleRowsControl(GridForTask control)
            {
                _multipleRowsControl = control;
            }

            public void UserStartedEditing()
            {
                _parent._lockingStrategy.UserEdit();
            }

            public bool Has(ColumnBase column)
            {
                return _parent.Columns.Contains(column);
            }

            GridForTask _multipleRowsControl;

            bool DoAfterLeaveRowAndReturnTrueIfRowDeleted(LeaveRowTools tools, bool deleteRow, bool forceDeleteRow, bool needNewStateBeforeDelete)
            {
                var rowDeleted = false;
                _multipleRowsControl.ReplaceWithCurrentStateIfParkedOnRow();

                if (deleteRow ||
                    _parent._activityStrategy.DoForceDelete && (_parent._taskType.EvaluateForceDeleteBeforeSavingRow() ? forceDeleteRow : _parent._deleteRowAfterLeavingIt()))
                {

                    ActivityStrategy oldActivity = _parent._activityStrategy;
                    _parent._activityStrategy = new DeleteActivity();
                    bool saveRow;
                    try
                    {
                        if (needNewStateBeforeDelete)
                            _parent._recomputeManager.ResetBeginingOfRow();
                        _parent.RunTaskSection(_parent._leaveRow);
                        saveRow = SavingRow(tools);
                        if (saveRow)
                        {

                            tools.DoOnRow(row => _parent._activityStrategy.UpdateRowToDatabase(row));
                            _parent._dataAndUserFlow.UpdateLookupedTablesToTheDatabase(_parent._activityStrategy.SuppressCreationOfRowsByRelations());
                            _parent.RunTaskSection(_parent._afterSavingRow);
                        }
                    }
                    finally
                    { _parent._activityStrategy = oldActivity; }

                    if (saveRow)
                        rowDeleted = true;
                }

                return rowDeleted;
            }
            class myRowForOnSavingRow : Row
            {

                Row _row;
                public myRowForOnSavingRow(Row row)
                {
                    _row = row;
                }
                public void Delete()
                {
                    _row.DoDeleteOnSavingRow();
                }

                public void DoDeleteOnSavingRow()
                {
                    _row.DoDeleteOnSavingRow();
                }

                public void DoUpdateOrInsertOnSavingRow()
                {
                    _row.DoUpdateOrInsertOnSavingRow();
                }

                public void Update()
                {
                    _row.DoUpdateOrInsertOnSavingRow();
                }
            }
            bool SavingRow(LeaveRowTools tools)
            {
                tools.RowMarkedForSaving();
                _parent._lockingStrategy.AboutToRunSavingRow();
                var x = new SavingRowEventArgs();
                if (_parent._savingRow != null)
                    _parent.RunTaskSection(() =>
                    {
                        _parent._savingRow(x);
                    });
                if (!x.Cancel)
                {
                    tools.DoOnRow(row => _parent._activityStrategy.UpdateRowToDatabase(new myRowForOnSavingRow(row)));
                    _parent._dataAndUserFlow.DoOnSavingRowForLookupedTables();

                }
                tools.DoThingsBeforeSavingRowToDatabase();
                if (!x.Cancel && !_wasRowAboutToBeSavedRun)
                {
                    _wasRowAboutToBeSavedRun = true;
                    _parent._transactionScopeStrategy.RowAboutToBeSavedToDB();
                    _parent._lockingStrategy.RowAboutToBeSavedToDB();
                }
                if (!x.Cancel)
                    x.Cancel = _parent._subFormRunningState.EndTaskAfterEnterRow();
                if (x.CancelAndUndo)
                {
                    UserAskedToUndo();
                }
                return !x.Cancel;
            }

            bool _wasRowAboutToBeSavedRun;

            void DoUpdateSave(LeaveRowTools tools)
            {
                bool saveRow = SavingRow(tools);

                if (saveRow)
                {
                    tools.DoOnRow(row => _parent._activityStrategy.UpdateRowToDatabase(row));
                    _parent._dataAndUserFlow.UpdateLookupedTablesToTheDatabase(_parent._activityStrategy.SuppressCreationOfRowsByRelations());
                    _parent.RunTaskSection(_parent._afterSavingRow);
                }
            }

            public void LeaveRow(LeaveRowTools tools, FlowToEndOfRow userFLowForLeaveRow, bool deleteRow)
            {
                _wasRowAboutToBeSavedRun = false;

                bool leaveRowSucceeded = false;
                bool rowDeleted = false;
                bool forceDeleteRow = false;
                if (_parent._taskType.EvaluateForceDeleteBeforeSavingRow())
                    forceDeleteRow = _parent._deleteRowAfterLeavingIt();

                bool needNewStateBeforeDelete = false;

                if (deleteRow)
                    _parent._lockingStrategy.UserEdit();
                bool doRest = true;

                _parent._transactionScopeStrategy.BeforeLeaveRowHappens();

                try
                {
                    _parent.RunTaskSection(_parent._leaveRow);

                    if ((_parent._recomputeManager.RowWasChanged && !_parent._subFormRunningState.EndTaskAfterEnterRow()) ||
                        tools.ShouldAlwaysPerformUserLeaveRow(_parent._dataAndUserFlow.HasAnyRelationThatShouldInsert))
                    {
                        _parent._transactionScopeStrategy.BeforeSavingRowHappens();
                        needNewStateBeforeDelete = true;
                        doRest = false;
                        if (deleteRow || !tools.HasUserFlow)
                        {
                            DoUpdateSave(tools);
                            rowDeleted = DoAfterLeaveRowAndReturnTrueIfRowDeleted(tools, deleteRow, forceDeleteRow, needNewStateBeforeDelete);
                            leaveRowSucceeded = true;
                        }
                        else
                            userFLowForLeaveRow(
                                delegate ()
                                {
                                    DoUpdateSave(tools);
                                    rowDeleted = DoAfterLeaveRowAndReturnTrueIfRowDeleted(tools, deleteRow, forceDeleteRow, needNewStateBeforeDelete);
                                    leaveRowSucceeded = true;
                                });
                    }

                    if (doRest)
                    {
                        tools.DoThingsBeforeSavingRowToDatabase();
                        if (_parent._recomputeManager.RowWasChanged && !_parent._subFormRunningState.EndTaskAfterEnterRow())
                        {
                            tools.DoOnRow(row => _parent._activityStrategy.UpdateRowToDatabase(row));
                            _parent._dataAndUserFlow.UpdateLookupedTablesToTheDatabase(_parent._activityStrategy.SuppressCreationOfRowsByRelations());
                            _parent.RunTaskSection(_parent._afterSavingRow);
                        }
                        rowDeleted = DoAfterLeaveRowAndReturnTrueIfRowDeleted(tools, deleteRow, forceDeleteRow, needNewStateBeforeDelete);
                        leaveRowSucceeded = true;
                    }
                }
                catch (FlowAbortException ex)
                {
                    ex.DoYourStuff();
                    tools.Aborted(() => leaveRowSucceeded = true);
                    if (!leaveRowSucceeded)
                        throw;
                }

                if (leaveRowSucceeded)
                {
                    _parent._transactionScopeStrategy.AfterRowWasSaved();
                    _parent._lockingStrategy.RowWasLeft();

                    if (tools.EvaluateExitCondition(rowDeleted && forceDeleteRow) && _parent.RunTaskCondition(() => _parent._exitStrategy.AfterLeaveRow()))
                        _parent.EndTaskByExitStrategy();

                    tools.RowWasLeft(rowDeleted);
                }
            }

            public void DoRowCycle(Action<RowCycleActions> rowCycle)
            {
                _parent.RunMonitoredRowLevelCommand(
                    () => rowCycle(_r),
                    true);
            }

            class RowCycleActionsClass : RowCycleActions
            {
                RunToolsForTaskTypeClass _parent;

                public RowCycleActionsClass(RunToolsForTaskTypeClass parent)
                {
                    _parent = parent;
                }

                public void ProcessWindowsMessagesAndEvents(bool forceEvents)
                {
                    _parent._context.ProcessWindowsMessagesOrSingleEvent(new myMessageHandler(_parent._parent), _parent._parent._currentEventHandler, _parent._parent._mainForm);
                    _parent._parent.ProcessTimerAndExpressionEvents(forceEvents);
                }

                public void ForcePaint()
                {
                    _parent._context.ForcePaint();
                }

                public void ProcessWindowsMessages()
                {
                    _parent._context.ProcessWindowsMessages(new myMessageHandler(_parent._parent));
                }
            }

            Dictionary<Command, ActionWithParameters> _actions = new Dictionary<Command, ActionWithParameters>();

            public void Add(Command command, ActionWithParameters actionInTask)
            {
                Add(command, actionInTask, obj => obj(true));
            }

            public void Add(Command command, ActionWithParameters actionInTask, Action<Action<bool>> notifyEnabledTo)
            {
                if (command == null) return;

                bool enabled = command.GetDefaultEnabled();
                notifyEnabledTo(delegate (bool obj)
                {
                    if (obj == enabled) return;
                    enabled = obj;
                    _context.SetActionState(command, enabled);
                });
                _actions.Add(command, delegate (IControl ctrl, object[] args)
                {
                    if (enabled)
                        actionInTask(ctrl, args);
                });
            }

            public void Handle(Command command, CommandInvokationStuff stuff, Action defaultAction)
            {
                ActionWithParameters a;
                if (_actions.TryGetValue(command, out a))
                    stuff.Invoke(a);
                else
                    defaultAction();
            }

            public void UserAskedToPutString(string text, Action defaultAction)
            {
                if (_parent._mainForm != null)
                    _parent._mainForm.UserAskedToPutString(text, defaultAction);
            }

            public void DoUserActionByName(string actionName)
            {
                _parent.RunOnEventListeners(
                    delegate (ListenerInternal obj, Task t)
                    {
                        bool propagate = true;
                        obj.SendCustomCommandByNameTo(actionName,
                                                      delegate (CustomCommand obj1)
                                                      {
                                                          propagate = false;
                                                          _parent.Raise(obj1, true, new object[0], delegate { },
                                                                         null);
                                                      });
                        return propagate;
                    }, delegate { }, delegate { });
            }

            public SavedState GetCurrentRowState()
            {
                return _parent._recomputeManager.SetOriginalValuesAndGetState();

            }

            public void AddStateTo(StateCollector collector)
            {
                collector.Add(_parent._recomputeManager.SaveCurrentState());
            }

            public SavedState GetCurrentRowStateWithControlExpressions()
            {
                var a = _parent._activityStrategy;
                var sc = new SavedStateClass();
                sc.Add(new SavedStateCommand(() => _parent._activityStrategy = a));
                _parent._recomputeManager.AddCurrentStateWithControlExpressions(sc);
                return sc;
            }

            public void AddToRecompute(RecomputeItem item, Action<Action> sendDisposeCommandToMe)
            {
                _parent._recomputeManager.AddItemToRecomputeFlow(item, sendDisposeCommandToMe);
            }

            public void RemoveDisplayedDataFromForm(bool entityColumnsOnly = false)
            {
                _parent._mainForm.RemoveDisplayedDataFromControls(entityColumnsOnly);
                _multipleRowsControl.Clear();
            }

            public void SwitchToActivity(ActivityStrategy newActivityStrategy, bool causedByCommand)
            {
                var x = _parent._activityStrategy;
                _parent._activityStrategy = newActivityStrategy;
                if (_parent.ActivityChanged != null)
                    _parent.ActivityChanged();
                if (x.GetMode() != newActivityStrategy.GetMode() || causedByCommand)
                    _parent._mainForm.NotifySubformsOfActivitySwitch();
            }

            public void RunApplicationMessageLoop()
            {
                _context.RunMessageLoop(() => TaskHasEnded() || TaskShouldEndNow(), new myMessageHandler(_parent), delegate (Action obj) { obj(); });
            }

            public void ClearValuesForDitto()
            {
                foreach (ColumnBase columnBase in _parent._dataAndUserFlow.Columns)
                {
                    columnBase.ClearValueForDitto();
                }
            }

            public void StoreValuesForDitto()
            {
                foreach (ColumnBase columnBase in _parent._dataAndUserFlow.Columns)
                {
                    columnBase.StoreValueForDitto();
                }
            }

            public void SaveRowToDB(DataProviderRow row)
            {

                row.UpdateDatabaseAcordingToValues();
                _parent._dataAndUserFlow.UpdateLookupedTablesToTheDatabase(_parent._activityStrategy.SuppressCreationOfRowsByRelations());
                _parent._transactionScopeStrategy.AfterRowWasSaved();

                _parent._lockingStrategy.RowWasLeft();

            }

            public void ComputeNonDataItems()
            {
                _parent._recomputeManager.ComputeNonDataItems(true);
            }
            class NavigationCompletedDelegate : SendCurrentRowTools
            {
                Task _parent;
                GridForTask _multipleRowsControl;
                RunToolsForTaskTypeClass _tools;

                public NavigationCompletedDelegate(Task parent, GridForTask multipleRowsControl, RunToolsForTaskTypeClass tools, Action<bool> enableInsertCommand, Action<bool> enableDeleteCommand, Action<bool> enableDittoCommand)
                {
                    _tools = tools;
                    _parent = parent;
                    _multipleRowsControl = multipleRowsControl;
                    _enableInsertCommand = enableInsertCommand;
                    _enableDeleteCommand = enableDeleteCommand;
                    _enableDittoCommand = enableDittoCommand;

                    _tools._invokeNoDataCommand = false;
                }

                Action<bool> _enableInsertCommand;
                Action<bool> _enableDeleteCommand;
                Action<bool> _enableDittoCommand;




                public void SendCurrentRowToMe(Action rowEntered, Action enterRowCompleted)
                {
                    if (!_tools.DoBeforeEnterRowAndReturnTrueIfTaskEnded())
                    {
                        rowEntered();
                        _tools.DoAfterEnterRowIfRowEntered();
                        _parent._activityStrategy.EnableRowActions(_enableInsertCommand, _enableDeleteCommand, _enableDittoCommand, _multipleRowsControl.EnableInsertRowWhileInsertInUpdate);
                        enterRowCompleted();
                    }
                }
                public void CallMeIfThereIsNoCurrentRow()
                {
                    _parent._dataAndUserFlow.ResetDataToNoRowAndNoDataState();
                }

                public void SwichToNoRowState(Func<bool> cancelNoDataCommand)
                {
                    _parent._recomputeManager.DoExtractRecomputePathButDoNotDoCompute(true, true);
                    _parent._recomputeManager.ComputeNonDataItems(true);
                    if (!_parent._showEmptyRowValuesWhenNoRows)
                        _tools.RemoveDisplayedDataFromForm();
                    else
                        _multipleRowsControl.ShowDummyRow();
                    _multipleRowsControl.Repaint();

                    _parent._activityStrategy.EnableRowActions(_enableInsertCommand, delegate { }, delegate { }, true);
                    _enableDeleteCommand(false);
                    _enableDittoCommand(false);
                    _parent._subFormRunningState.InvokeNoData(
                        () =>
                        {
                            _tools._invokeNoDataCommand = true;
                            _parent.Raise(Command.NoData, false, new object[0], () => { }, null, enqueue => enqueue.Normal(true),
                                handler =>
                                {
                                    var x = _tools._invokeNoDataCommand;
                                    _tools._invokeNoDataCommand = false;
                                    return !x || !_tools._context.IsCurrentInCallStack();
                                }, false, false, false);
                        });
                }
            }

            bool _invokeNoDataCommand;
            public void NavigationCompleted(SendCurrentRow sendCurrentRow, Action<bool> enableInsertCommand, Action<bool> enableDeleteCommand, Action<bool> enableDittoCommand)
            {
                var x = new NavigationCompletedDelegate(_parent, _multipleRowsControl, this, enableInsertCommand, enableDeleteCommand, enableDittoCommand);
                sendCurrentRow(x);
                DoAfterEnterRowEvenIfRowWasNotEntered();
            }

            public void ClearRelationCache()
            {
                _parent._dataAndUserFlow.ClearRelationsCache();
                _parent._mainForm.RefreshListSources();
            }

            public void EndTask()
            {
                _parent.EndTask(true);
            }

            public bool TaskShouldEndNow()
            {
                return (_parent._subFormRunningState.EndTaskAfterEnterRow() ||
                    _parent.RunTaskCondition(() => _parent._exitStrategy.TaskShouldEndNow())) && !TaskHasEnded();
            }

            public bool LastInitializedRowIs(DataProviderRow row)
            {
                return _parent._recomputeManager.LastInitializedRowIs(row);
            }

            public void SuspendRecomputeAndRestoreState(Action thisIsRunning)
            {
                _parent._recomputeManager.SuspendRecompute();
                var ss = GetCurrentRowStateWithControlExpressions();
                try
                {
                    thisIsRunning();
                }
                finally
                {
                    ss.Restore();
                    _parent._recomputeManager.ResumeRecompute();
                }
            }

            public void PerformDuplicateIndexCheckFor(Entity entity, Sort sort)
            {
                try
                {
                    _parent._dataAndUserFlow.PerformDuplicationIndexCheckFor(entity, sort);
                }
                catch (RollbackException e)
                {
                    if (_parent.InTransaction)
                        throw;
                    else
                        throw new FlowAbortException();
                }
            }

            public void EndTaskByExitStrategy()
            {
                _parent.InitCleanup();
                _parent.EndTaskByExitStrategy();
            }

            public void EndTaskByExitStrategy(bool suppressEnd)
            {
                _parent._suppressEndTask = suppressEnd;
                EndTaskByExitStrategy();
            }

            public void PaintForm()
            {
                _parent._mainForm.PaintImmediate();
            }

            public void IterateRows(QueryResult queryResult, Action runForEachRow)
            {
                new myQueryConsumerForIterateRows(_parent, runForEachRow).Populate(queryResult);
            }

            public void SetOriginalValues()
            {
                _parent._recomputeManager.SetOriginalValues(false);
            }

            public bool ShouldPerformDuplicateCheckOn(ColumnBase column)
            {
                if (_parent.From == column.Entity)
                    return column.IsInUseAndWasChanged || _parent.Activity == Activities.Insert;
                foreach (var r in _parent.Relations)
                {
                    if (column.Entity == r.From)
                    {
                        return column.IsInUseAndWasChanged || r.ShouldInsert;
                    }
                }
                return false;

            }

            public bool AllowLockAllRowsForFromEntity()
            {
                return _parent._lockingStrategy.LockAllRows(() => _parent.InTransaction, false);
            }

            public void ResetBeginingOfRow()
            {
                _parent._recomputeManager.ResetBeginingOfRow();
            }

            public bool WasColumnAddedBecauseItWasMandatoryAndNotBecauseItExisted(ColumnBase col)
            {
                return _parent._dataAndUserFlow.WasColumnAddedBecauseItWasMandatoryAndNotBecauseItExisted(col);
            }

            public bool ShouldExitTaskAfterRow()
            {
                return _parent.RunTaskCondition(_parent._exitStrategy.AfterLeaveRow);
            }

            public void ProcessSingleEvent(EventHandlerWrapperForProcessSingleEvent eventHandlerWrapper)
            {
                _context.ProcessSingleEvent(eventHandlerWrapper);
            }

            public void SetCurrentHandledCommand(Command command)
            {
                _parent._currentHandledCommand = command;
            }

            public void SaveDataViewForRerun(Action save)
            {
                _parent._subFormRunningState.SaveDataViewForRerun(save);
            }
            public bool ShouldExitBeforeEnterRow()
            {
                if (_parent.RunTaskCondition(() => _parent._exitStrategy.BeforeEnterRow()))
                {
                    _parent.EndTask(false, true);
                    return true;
                }
                return false;
            }
            bool DoBeforeEnterRowAndReturnTrueIfTaskEnded()
            {
                if (_parent.RunTaskCondition(() => _parent._exitStrategy.BeforeEnterRow()))
                {
                    _parent._lockingStrategy.RowWasLeft();
                    _parent._transactionScopeStrategy.AfterRowWasSaved();

                    _parent.EndTask(false, true);
                    return true;
                }
                return false;
            }

            void DoAfterEnterRowIfRowEntered()
            {
                _multipleRowsControl.AddCurrentStateIfNotParkedOnRow();
                _multipleRowsControl.Repaint();
                _parent.RunTaskSection(_parent._enterRow);
            }

            void DoAfterEnterRowEvenIfRowWasNotEntered()
            {
                if (!TaskHasEnded())
                {
                    _parent._subFormRunningState.DisplaySubFormsBeforeEnteringRow(_parent._displaySubForms);
                    _parent._mainForm.NotifySubformsOfEnteringRow();
                }
                if (_parent._subFormRunningState.EndTaskAfterEnterRow())
                    _parent._taskType.DoAfterLeavingRow(_parent.EndTaskByExitStrategy);
            }

            public void EnterRowFastForBusinessProcess(GroupCollection groups)
            {
                if (!DoBeforeEnterRowAndReturnTrueIfTaskEnded())
                {
                    groups.EnterRow();
                    DoAfterEnterRowIfRowEntered();
                }
                DoAfterEnterRowEvenIfRowWasNotEntered();
            }

            public void DoCompute()
            {
                _parent._recomputeManager.DoCompute();
            }

            public void DoWhileCurrentCommandIs(Command command, Action action)
            {
                _parent.DoWhileCurrentCommandIs(command, null, action);
            }

            public bool IsInsertActivityOrUpdateInInsert()
            {
                return _parent._activityStrategy.IsInsertActivityOrUpdateInInsert();
            }

            public void EnqueueExitAsSoonAsPossibleCheck()
            {
                _parent._host.EnqueueNavigationCommand(
                    handler =>
                    {
                        if (_parent._running && _parent._currentContext.IsCurrentInCallStack() && TaskShouldEndNow())
                            _parent._taskType.DoAfterLeavingRow(_parent.EndTaskByExitStrategy);
                    });
            }

            public void SetOriginalValuesForRelationColumns()
            {
                _parent._dataAndUserFlow.SetOriginalValuesForRelationColumns();
            }

            public bool TaskHasEnded()
            {
                return _parent._taskEnded;
            }

            public SelectedRowsData GetSelectedRowsData()
            {
                return _parent._taskType.GetSelectedRowsData();
            }

            public SelectedRows GetSelectedRows()
            {
                return _parent._taskType.GetSelectedRows();
            }

            public void RowWasChanged()
            {
                _parent._recomputeManager.MarkRowWasChanged();
            }

            public void CheckKeyContext(KeyContextResult result)
            {
                _parent._mainForm.CheckKeyContext(result);
            }

            public void Invoke(ListenerRunner runner)
            {
                runner.Report(
                    command =>
                    {
                        if (_parent.ProcessingCommand != null)
                            _parent.ProcessingCommand(command);
                    });
                _parent.Raise((l, checker, runInTaskEventsContext) => l.ApplyAndReturnTrueToPropegate(checker, runner, runInTaskEventsContext, _parent._processExpressionCommandHandlersInOrderWithOtherHandlers), () => runner.DoDefaultAction(this));
            }

            public void ProcessNavigationCommand(Action cmd, Func<bool> abortCommand)
            {
                if (!abortCommand())
                    cmd();
            }

            public void RunCustomCommand(CustomCommandPrecondition precondition, Action action, Action<Action<Action>> runBeforeLeavingControl)
            {
                _parent._taskType.RunCustomCommand(precondition, action, runBeforeLeavingControl);
            }

            public bool ParkedControlIs(ControlBase controlBase)
            {
                return _parent._mainForm.ParkedControlIs(controlBase);
            }

            public void WrapInvokingFromQueue(Command command, Func<IControl, IControl> controlBase, bool doNotRepeatInMultiSelect, Action<IControl> invoke, Action raiseAgain)
            {
                try
                {
                    var focusedControl = _parent._mainForm.GetCurrentControl();
                    command.WrapInvokingFromQueue(_parent.DoWhileCurrentCommandIs, CheckKeyContext,
                        _parent.DoWhileCurrentHandledKeyIs,
                        controlBase(focusedControl),
                        () =>
                        {
                            if (!_parent._processExpressionCommandHandlersInOrderWithOtherHandlers)
                                _parent.Raise(delegate (ListenerInternal l, ScopeChecker checker, RunInTaskEventsContext runInTaskEventsContext)
                                {
                                    l.ApplyExpressionEvents(new myTimerAndExpressionHandlerRunner(_parent, checker, controlBase(focusedControl), runInTaskEventsContext));
                                    return true;
                                }, delegate { });

                            _parent._taskType.WrapEventInvokation(() => _parent._taskType.RunInFlowContext(() => invoke(controlBase(focusedControl)), FlowSectionVisitorTypes.None),
                                !doNotRepeatInMultiSelect && command.IsRepeatedInMultiSelection(CheckKeyContext), raiseAgain);
                        });
                }
                catch (FlowAbortException)
                {
                }
            }

            public void ProcessUnhandledCommand(Command c, Action doDefault)
            {
                _parent._taskType.ProcessUnhandledCommand(c, () => _parent.RaiseBeforeOtherQueuedCommands(c), doDefault);
            }

            public void SendKeys(Keys keys)
            {
                _parent._mainForm.SendKeys(keys, () => _parent._host.SendKeys(keys));
            }

            public void GoTo(Func<IControl, IControl> control, Command commandToInvokeBefore, Action gotoAction)
            {
                WrapInvokingFromQueue(commandToInvokeBefore, control, true, ctrl => Invoke(new InvokeParams(commandToInvokeBefore, new object[0], ctrl, delegate { gotoAction(); }, this, false, false)), () => { });
            }

            public void ExpandParkedColumn()
            {
                _parent._taskType.ExpandParkedColumn();
            }

            public void InnerTextBoxClicked()
            {
                _parent._currentContext.InnerTextBoxClicked();
            }

            public void WrapTextBoxCursorMovementCommnad(Action action)
            {
                _parent._currentContext.WrapTextBoxCursorMovementCommnad(action);
            }

            public void MouseDownOnControlSentToWindows()
            {
                EnqueueExitAsSoonAsPossibleCheck();
            }

            public void SendCurrentRowTo(Action<DataProviderRow> action)
            {
                _parent._taskType.SendCurrentRowTo(action);
            }

            public void BeginInvoke(Action action)
            {
                _parent._host.BeginInvoke(action);
            }

            public void RunInFlowContext(Action action, FlowActionVisitor flowActionVisitor)
            {
                _parent._taskType.RunInFlowContext(action, flowActionVisitor);
            }

            public void RunHandlers(KeyCombination key, ControlBase controlBase, Action defaultAction)
            {
                _parent.RunHandlers(key, controlBase, defaultAction);
            }

            public bool IsCurrentInCallStack()
            {
                return _context.IsCurrentInCallStack();
            }

            public void ReloadSubFormInActiveTask(SubForm subForm)
            {
                if (_context.IsCurrentInCallStack())
                    ((IControl)subForm).VisitSubForm(form => form.RefreshSubForm());
                else
                    _parent._subFormRunningState.RefreshPartial(() => { });

            }

            public void Raise(Command e, IControl control, Action defaultAction)
            {
                _parent.Raise(e, false, new object[] { }, defaultAction, control);
            }

            public void IncrementalSearch(Func<FilterCondition> byValue, ColumnBase column)
            {
                _parent.RunMonitoredRowLevelCommand(() => _parent._taskType.IncrementalSearchOn(byValue, column), false);
            }

            public void HandleMouseHit(Control control, Point location, Action dispatchToWindows, Action sendMouseUp)
            {
                new myMessageHandler(_parent).HandleMouseDown(control, true, location, dispatchToWindows, sendMouseUp);
            }

            public void AutoSkipToNextColumn(char lastChar)
            {
                InvokeOnLogicThread(
                    () =>
                    {
                        ActionWithParameters goToNextColumnAction;
                        if (_actions.TryGetValue(Command.GoToNextControl, out goToNextColumnAction))
                            _parent.DoWhileCurrentHandledKeyIs(lastChar.ToString(), () => goToNextColumnAction(null, new object[0]));
                    });
            }

            public void HandleCommand(Command command, object[] args, ControlBase sender, Action<CommandHandling> handle)
            {
                InvokeOnLogicThread(() => _parent.HandleCommand(command, args, sender, handle));
            }

            public void ControlEditingEndedWithoutLeave()
            {
                if (TaskShouldEndNow())
                    _parent._taskType.DoAfterLeavingRow(_parent.EndTaskByExitStrategy);
            }

            public bool IsExpandable(IControl control)
            {
                return _parent._taskType.IsExpandable(control) || CheckExpandHandlerExists(control);
            }

            public void ClearBeforeControlClickCommand()
            {
                if (_parent._currentHandledCommand == Command.BeforeControlClick)
                    _parent._currentHandledCommand = null;
            }

            public object GetContext()
            {
                return _parent._currentContext.GetContext();
            }

            public void InvokeOnUIThread(Action action)
            {
                _parent._currentContext.InvokeOnUIThread(action);
            }

            public void InvokeOnLogicThread(Action action)
            {
                _parent._currentContext.InvokeOnLogicThread(action);
            }

            public void Enqueue(Action action)
            {
                _parent._host.Enqueue(handler => action());
            }

            public void ReevaluateExpand()
            {
                _parent._taskType.ReevaluateExpand();
            }

            public void RefreshPartialView(Action refreshOnlyRelevantStuff)
            {
                if (_parent._running && !TaskHasEnded())
                {
                    refreshOnlyRelevantStuff();
                    return;
                }
                _parent._subFormRunningState.RefreshPartial(refreshOnlyRelevantStuff);
            }

            public void CheckStateInCallStack(TaskStateInCallStackVisitor check)
            {
                _parent.RefreshSubForm(check);
            }

            public bool FocusIsAllowedForAllControls()
            {
                return _parent._taskType.FocusIsAllowedForAllControls();
            }

            public void SetAsFocusedContext()
            {
                _parent._currentContext.SetAsFocusedContext();
            }

            public void ExpandAttemptedOnNonFocusableControl()
            {
                Enqueue(() =>
                {
                    if (!TaskHasEnded())
                        _parent._taskType.ExpandAttemptedOnNonFocusableControl();
                });
            }

            public void DeactivateGrid()
            {
                _multipleRowsControl.Deactivate();
            }

            public void ClearCommands()
            {
                _actions.Clear();
            }

            public void RecheckCurrentDataFitsRangeAfterLock()
            {
                _parent._dataAndUserFlow.RecheckCurrentDataFitsRangeAfterLock();
            }

            public void EnqueueOnIdleAction(Action x)
            {
                var chk = _parent.CurrentHandledKey;
                _parent._host.EnqueueAtBottom(handler => _parent.DoWhileCurrentHandledKeyIs(chk, x));
            }

            public void EnqueueAsFirst(Action action)
            {
                _parent._host.EnqueueAtBottom(h => action());
            }

            public void HandleCloseFormByUser(Action handled)
            {
                _parent._taskType.HandleCloseFormByUser(handled);
            }

            public void TabOrderChanged()
            {
                _parent._taskType.TabOrderChanged();
            }

            public void ActivateOnDisplay(Action activate)
            {
                if (!_parent._subFormRunningState.EndTaskAfterEnterRow()) activate();
            }

            public void DeleteSelectedRow(Action delete)
            {
                _parent.WrapEventProcessing(delete);
            }

            public bool CheckExpandHandlerExists(IControl control)
            {
                return _parent.CheckHandlerExists(Command.Expand, control, true);
            }

            public void DoWhileCurrentHandledKeyIs(string key, Action action)
            {
                if (!string.IsNullOrEmpty(key))
                    _parent.DoWhileCurrentHandledKeyIs(key, action);
                else
                    action();
            }

            public void PerformDuplicateIndexCheckForEntities()
            {
                foreach (var e in _parent._dataAndUserFlow.Entities)
                    e.PerformDuplicateIndexChecks(null, new myDuplicateIndexCheckHelper(this));
            }

            class myDuplicateIndexCheckHelper : DuplicateIndexCheckHelper
            {
                RunToolsForTaskTypeClass _parent;
                public myDuplicateIndexCheckHelper(RunToolsForTaskTypeClass parent)
                {
                    _parent = parent;
                }
                public void CheckDuplicateIndex(Entity entity, Sort sort)
                {
                    var cols = new List<ColumnBase>(new List<SortSegment>(sort.Segments).ConvertAll(input => input.Column));
                    foreach (var col in cols.ToArray())
                        if (!col._inActiveTask()) return;

                    _parent.PerformDuplicateIndexCheckFor(entity, sort);
                }

                public bool PerformDuplicateCheckOn(ColumnBase column)
                {
                    return _parent.ShouldPerformDuplicateCheckOn(column);
                }
            }
        }

        internal string GetCurrentFilterString()
        {
            return _dataAndUserFlow.GetCurrentFilterString();
        }

        void HandleCommand(Command command, object[] args, ControlBase sender, Action<CommandHandling> handle)
        {
            handle(new myCommandHandling(this, command, args, sender));
        }

        void RunExpressionCommands(string key)
        {
            DoWhileCurrentHandledKeyIs(key,
                () => Raise(
                    delegate (ListenerInternal l, ScopeChecker checker, RunInTaskEventsContext runInTaskEventsContext)
                    {
                        l.ApplyExpressionEvents(new myTimerAndExpressionHandlerRunner(this, checker, null, runInTaskEventsContext));
                        return true;
                    }, delegate { }));
        }

        void RunHandlers(KeyCombination key, ControlBase controlBase, Action defaultAction)
        {
            DoWhileCurrentHandledKeyIs(key.GetKeyText(),
                () =>
                {
                    if (!_processExpressionCommandHandlersInOrderWithOtherHandlers)
                        Raise(delegate (ListenerInternal l, ScopeChecker checker, RunInTaskEventsContext runInTaskEventsContext)
                        {
                            l.ApplyExpressionEvents(new myTimerAndExpressionHandlerRunner(this, checker, null, runInTaskEventsContext));
                            return true;
                        }, delegate { });
                    Raise(key, true, new object[] { }, defaultAction, controlBase);
                });
        }

        void RunTaskSection(Action action)
        {
            _taskType.RunTaskSection(action);
        }

        public bool RunTaskCondition(Func<bool> func)
        {
            return _taskType.RunTaskCondition(func);
        }

        internal void RaiseBeforeOtherQueuedCommands(Command c)
        {
            Raise(c, false, new object[0], () => { }, null, enqueue => enqueue.BeforeOtherQueuedCommands(true));
        }

        void EndTaskByExitStrategy()
        {
            EndTask(false);
        }

        class myCommandHandling : CommandHandling
        {
            Task _parent;
            Command _command;
            ControlBase _control;
            object[] _args;
            public myCommandHandling(Task parent, Command command, object[] args, ControlBase control)
            {
                _parent = parent;
                _command = command;
                _control = control;
                _args = args;
            }

            public void OnThisTask(Action<CommandRaisingAndInvoking> doThis)
            {
                doThis(new onThisTask(this));
            }

            class onThisTask : CommandRaisingAndInvoking
            {
                myCommandHandling _parent;

                public onThisTask(myCommandHandling parent)
                {
                    _parent = parent;
                }

                public void Raise(Func<EventHandler, bool> cancelCommand, bool replaceColumnsWithValuesInArgs)
                {
                    _parent._parent.Raise(_parent._command, false, _parent._args, () => { }, _parent._control,
                        enqueue => enqueue.Normal(replaceColumnsWithValuesInArgs), cancelCommand, false, false, false);
                }

                public void Raise(bool replaceColumnsWithValuesInArgs)
                {
                    _parent._parent.Raise(_parent._command, false, _parent._args, () => { }, _parent._control,
                        enqueue => enqueue.Normal(replaceColumnsWithValuesInArgs));
                }

                public void RaiseEvenIfNotEnabled(bool replaceColumnsWithValuesInArgs)
                {
                    _parent._parent.Raise(_parent._command, false, _parent._args, () => { }, _parent._control,
                        enqueue => enqueue.Normal(replaceColumnsWithValuesInArgs), handler => false, false, true, false);
                }
                public void RaiseCommandToBeHandledBeforeAllOtherCommandsEvenIfNotEnabled(bool raiseOnlyIfHandlerExists, bool replaceColumnsWithValuesInArgs)
                {
                    if (!raiseOnlyIfHandlerExists || _parent.CheckHandlerExists())
                        _parent._parent.Raise(_parent._command, false, _parent._args, () => { }, _parent._control,
                            enqueue => enqueue.BeforeOtherQueuedCommands(replaceColumnsWithValuesInArgs), handler => false, false, true, false);
                }

                public void Invoke(Action defaultAction)
                {
                    if (!_parent._parent._running)
                        return;
                    try
                    {
                        var repeat = false;
                        do
                        {
                            repeat = false;
                            _parent._parent._taskType.WrapEventInvokation(() => _parent._parent.DoWhileCurrentCommandIs(_parent._command, _parent._control,
                                () => _parent._parent.Raise(_parent._command, true, _parent._args, defaultAction, _parent._control)),
                                _parent._command.IsRepeatedInMultiSelection(result => { }), () => repeat = true);
                        } while (repeat);
                    }
                    catch (FlowAbortException) { }
                }

                public void RaiseNavigationCommand()
                {
                    _parent._parent.Raise(_parent._command, false, _parent._args, () => { }, _parent._control,
                        enqueue => enqueue.NavigationCommand());
                }

                public void RaiseAndRepeatInMultiSelect()
                {
                    _parent._parent.Raise(_parent._command, false, _parent._args, () => { }, _parent._control,
                        enqueue => enqueue.Normal(true), c => false, false, false, true);
                }
            }

            public void OnCurrentlyActiveTask(Action<CommandRaisingAndInvoking> doThis)
            {
                OnCurrentlyActiveTask(doThis, true);
            }

            public void OnCurrentlyActiveTask(Action<CommandRaisingAndInvoking> doThis, bool onlyIfThereIsAHandlerInThisTask)
            {
                if (!onlyIfThereIsAHandlerInThisTask || CheckHandlerExists())
                    _parent._host.HandleOnCurrentTask(_command, _control, _args, doThis);
            }

            bool CheckHandlerExists()
            {
                return _parent.CheckHandlerExists(_command, _control, false);
            }
        }

        bool CheckHandlerExists(Command command, IControl control, bool ignoreHandlerScopeAndCondition)
        {
            var result = false;
            var searchingThisTask = true;
            var searchingGlobal = false;
            RunOnEventListeners(
                (l, t) =>
                {
                    var c = new ScopeCheckerClass(HandlerScope.UnhandledCustomCommandInModule);
                    if (!searchingGlobal)
                    {
                        c.AddScope(HandlerScope.CurrentContext);
                        if (searchingThisTask || ignoreHandlerScopeAndCondition)
                            c.AddScope(HandlerScope.CurrentTaskOnly);
                    }
                    if (l.WillThisCommandTriggerYou(command, control, c, ignoreHandlerScopeAndCondition))
                    {
                        result = true;
                        return false;
                    }
                    return true;
                }, task => searchingThisTask = false,
                () => searchingGlobal = true);
            return result;
        }

        Action<Action> _runActivationCommand = delegate (Action obj) { };

        class HostedItemClass : HostedItem
        {
            Task _parent;

            public HostedItemClass(Task parent)
            {
                _parent = parent;
            }
            class ActivatedClass
            {
                Task _parent;

                public ActivatedClass(Task parent)
                {
                    _parent = parent;
                }
                public void Activated()
                {
                    if (_parent.Activated != null) _parent.Activated();
                }
            }
            public void Activated()
            {
                _parent._runActivationCommand(new ActivatedClass(_parent).Activated);

            }

            public void AddTaskTo(TaskCollection collection)
            {
                collection.Add(_parent._taskType.GetTaskForCallStack());
            }

            public void SendMessageHandler(Action<WindowsMessageLoop.MessageHandler> toMe)
            {
                toMe(new myMessageHandler(_parent));
            }

            public void RunActionWhichMayCauseNavigationAwayFromYou(Action action)
            {
                _parent._taskType.RunActionWhichMayCauseNavigationAwayFromYou(action);
            }

            public void ForTestingOnlyWrapEventProcessing(Action action)
            {
                _parent.WrapEventProcessing(action);
            }

            public bool IsRunning()
            {
                return _parent._running;
            }

            public void EndEditingDueToChangingFocus(ControlBase controlWhichMayRequireFocus, Action andDo)
            {
                _parent._mainForm.EndEditingDueToChangingFocus(controlWhichMayRequireFocus, andDo);
            }

            public bool IgnoreRootContextInFormNavigation()
            {
                return _parent._parentViewAccordingToHandlerContext;
            }

            public void RollbackHappened()
            {

            }

            public void RefreshSubForm(Func<IControl, bool> isThisTheSubformToRefresh, Action noSubformToRefresh)
            {
                _parent._mainForm.RefreshSubForm(isThisTheSubformToRefresh, noSubformToRefresh);
            }

            public void NavigationIdle()
            {
                if (_parent._taskEnded) return;
                _parent._taskType.NavigationIdle();
            }

            public void RecoverFromRowLevelExceptionWithoutRollback()
            {
                _parent._taskType.RecoverFromRowLevelExceptionWithoutRollback();
            }

            public bool UseChildTransaction()
            {
                return _parent._useChildOpenTransaction;
            }

            ContextNode _node;
            public ContextNode GetContextNodeBasedOn(ContextNode newNode)
            {
                if (_node == null || !_node.Matches(newNode))
                {
                    _node = newNode;
                }

                return _node;
            }

            public bool CloseWhen(HostedItem thisItemCloses)
            {
                if (_parent._running) return false;
                var i = thisItemCloses as HostedItemClass;
                return i != null && _parent._cachedTaskForTask.CloseWhen(i._parent._cachedTaskForTask);
            }

            public bool CloseDueToStartingOf(HostedItem hostedItem)
            {
                if (_parent._running) return false;
                var i = hostedItem as HostedItemClass;
                return i != null && _parent._cachedTaskForTask.CloseDueToStartingOf(i._parent._cachedTaskForTask);
            }

            public bool KeepQueuedCommandsEvenIfCallStackCollapsed()
            {
                return false;
            }

            public void ReachedByNavigation()
            {
                _parent._taskType.ReachedByNavigation();
            }

            public void HandleCommand(Command command, ControlBase control, object[] args, Action<CommandRaisingAndInvoking> handle)
            {
                new myCommandHandling(_parent, command, args, control).OnThisTask(handle);
            }

            public bool BelongsToTheTaskCreatedBy(CachedTaskBase taskFactory)
            {
                return taskFactory.CreatedThisTask(_parent);
            }

            public void ExecuteEvent(EventDelegate @event)
            {
                if (!_parent._taskEnded)
                {
                    @event(_parent._currentEventHandler);
                }
            }

            public void NavigateTo(NavigationTarget navigationTarget)
            {
                _parent._taskType.NavigateTo(navigationTarget);
            }

            public void Close(Action callBeforeActiallyClosing, bool closingAll)
            {
                _parent._mainForm.CloseSemiModal(() => _parent._taskType.CloseSemiModal(() => _parent.EndTask(true), callBeforeActiallyClosing, closingAll), closingAll);
            }

            public void ProcessTimerAndExpressionEvents(bool forceEvents)
            {
                if (!_parent._taskEnded)
                    _parent.ProcessTimerAndExpressionEvents(forceEvents);
            }

            public bool IsSameTaskAs(HostedItem item)
            {
                HostedItemClass hostedItem = item as HostedItemClass;
                return (hostedItem != null && hostedItem._parent == _parent);
            }

            public void RemoveFromContextTree(Action<bool> remove)
            {
                if (_parent._KeepFormVisibleAfterExit())
                {
                    if (!_parent._showForm)
                        remove(true);
                }
                else remove(false);
            }

            class DeActivatedClass
            {
                Task _parent;

                public DeActivatedClass(Task parent)
                {
                    _parent = parent;
                }
                public void Deactivated()
                {
                    if (_parent.Deactivated != null) _parent.Deactivated();
                }
            }

            public void Deactivated()
            {
                _parent._runActivationCommand(new DeActivatedClass(_parent).Deactivated);
            }

            public void NavigateInFlow(TaskAction action)
            {
                _parent._taskType.RunTaskAction(action);
            }

            public void GetNavigationCommandInvoker(Action<InvokeCommand> sendInvoker)
            {
                sendInvoker((cmd, ctrl) =>
                {
                    _parent.Raise(cmd, false, new object[] { }, () => { }, null, enqueue => enqueue.NavigationCommand(), handler => false, false, false, false);
                    _parent._taskType.InvokeNavigationCommand(ctrl.GetIControlForMatching());
                });
            }

            public void SearchForHandlerThatRunsYou(InvokeCommand runCommand)
            {
                _parent._cachedTaskForTask.SendTaskBase(
                    taskBase =>
                    {
                        _parent._host.SearchForHandlerThatRuns(taskBase, runCommand);
                    });
            }

            public void SearchForHandlerThatRuns(object thisTask, InvokeCommand andRunThisWithTheAppropriateCommand)
            {
                foreach (ListenerInternal listenerInternal in _parent._handlers)
                {
                    bool found = false;
                    listenerInternal.IfYouCanRun(thisTask,
                                                 (cmd, ctrl) =>
                                                 {
                                                     andRunThisWithTheAppropriateCommand(cmd, ctrl);
                                                     found = true;
                                                 });
                    if (found) return;
                }
            }

            public void ReactivateForm(Action activateFormInParent)
            {
                _parent._mainForm.Reactivate(activateFormInParent);
            }

            public void ActivateForm(Action activateFormInParent)
            {
                _parent._mainForm.Activate(activateFormInParent);
            }

            public bool CloseForm()
            {
                return _parent.CloseMainForm();
            }

            public void MakeYourFormParentOf(Action<Form> me, Action delegateUpCallStack)
            {
                if (_parent._taskType.TaskFormMayParentChildForms())
                    _parent._mainForm.MakeParentOf(me, delegateUpCallStack);
                else
                    delegateUpCallStack();
            }

            public void AddStateTo(Action<SavedState> add)
            {
                add(_parent._recomputeManager.SaveCurrentState());
            }

            public void EventProcessingCompleted()
            {
                _parent._taskType.EventProcessingCompleted();
            }

            public void RunOnTask(Action<Task> runThis)
            {
                runThis(_parent);
            }
        }

        void ProcessTimerAndExpressionEvents(bool forceEvents)
        {
            if (!forceEvents && !_idleProcessingTimer.Elapsed()) return;
            _idleProcessingTimer.Reset();
            DoWhileCurrentHandledKeyIs("",
                () =>
                {
                    Raise(delegate (ListenerInternal l, ScopeChecker checker, RunInTaskEventsContext runInTaskEventsContext)
                    {
                        l.ApplyTimerAndExpressionEvents(new myTimerAndExpressionHandlerRunner(this, checker, null, runInTaskEventsContext));
                        return true;
                    }, delegate { });
                });
        }

        class myTimerAndExpressionHandlerRunner : TimerAndExpressionHandlerRunner
        {
            Task _parent;
            ScopeChecker _checker;
            IControl _control;
            RunInTaskEventsContext _runInTaskEventContext;

            public myTimerAndExpressionHandlerRunner(Task parent, ScopeChecker checker, IControl control, RunInTaskEventsContext runInTaskEventContext)
            {
                _parent = parent;
                _checker = checker;
                _control = control;
                _runInTaskEventContext = runInTaskEventContext;
            }

            public bool CheckScopeAndControl(HandlerScope scope, Func<IControl, bool> checkControl)
            {
                return _checker.Check(scope) && (_control == null || checkControl(_control));
            }

            public void WrapRunningOfHandler(Action runHandler)
            {
                _runInTaskEventContext(runHandler, true);
            }

            public void RunCustomCommand(CustomCommand command, Action runCommand)
            {
                if (command.Precondition == CustomCommandPrecondition.None)
                    runCommand();
                else
                    _parent.Raise(command, new object[0]);
            }
        }


        #endregion

        class myMessageHandler : WindowsMessageLoop.MessageHandler
        {
            Task _parent;

            public myMessageHandler(Task parent)
            {
                _parent = parent;
            }

            public void HandleMouseDown(Control control, bool leftButtonWasUsed, Point location, Action dispatchToWindows, Action sendMouseUp)
            {
                if (control == null)
                {
                    dispatchToWindows();
                    return;
                }
                Form form = control.FindForm() as Form;
                if (form == null)
                {
                    dispatchToWindows();
                    return;
                }
                ((FormForTask)form).HandleMouseDown(control, leftButtonWasUsed, location, dispatchToWindows, sendMouseUp);
            }

            public void HandleKeyboard(Control control, Keys keyData, Action dispatchToWindows)
            {
                if (control == null)
                {
                    dispatchToWindows();
                    return;
                }
                var form = control.FindForm() as Form;
                if (form == null && !_parent._host.ShouldKeyBeProcessed(control))
                {
                    dispatchToWindows();
                    return;
                }
                _parent._mainForm.HandleKey(keyData,
                    dispatchToWindows,
                    toWindows => _parent.Raise(new KeyCombination(keyData), false, new object[] { }, toWindows, null));
            }

            public void HandleLeftDoubleClick(Control controlClicked, Point location, Action dispatchToWindows)
            {
                if (controlClicked == null)
                {
                    dispatchToWindows();
                    return;
                }
                var form = controlClicked.FindForm() as Form;
                if (form == null)
                {
                    dispatchToWindows();
                    return;
                }
                _parent._mainForm.HandleDoubleClick(controlClicked, location, dispatchToWindows);
            }

            public void HandleChar(char c, Action dispatchToWindows)
            {
                _parent._taskType.HandleChar(
                    () => _parent.RaiseBeforeOtherQueuedCommands(Firefly.Box.Command.InputText(c.ToString())),
                    () => _parent._mainForm.HandleChar(c, dispatchToWindows));
                if (!char.IsControl(c))
                    _parent.RunExpressionCommands(c.ToString());
            }

            public void HandleLeftMouseUp(Control controlClicked)
            {
                if (controlClicked == null)
                    return;
                var form = controlClicked.FindForm() as Form;
                if (form == null)
                    return;
                _parent._mainForm.HandleLeftMouseUp(controlClicked);
            }
        }



        bool _showForm = true;
        Func<bool> _keepFormVisibleAfterExit = Bool.No;

        bool _KeepFormVisibleAfterExit()
        {
            return _subFormRunningState.AlwaysKeepFormVisibleAfterExit() || _keepFormVisibleAfterExit();
        }

        public void LockCurrentRow()
        {
            _lockingStrategy.LockCurrentRow();
        }

        TransactionStartStrategy _transactionStarter;

        class ConditinedTransactionStarter : TransactionStartStrategy
        {
            Task _parent;
            Action<TaskRunContext, bool, Action> _checkStartTransaction;

            public ConditinedTransactionStarter(Task parent)
            {
                _parent = parent;
                _checkStartTransaction =
                    (context, checkLocking, yes) =>
                    {
                        var startTransaction = false;
                        context.CallMeIfYouHaveATransactionalEntitiy((locksAreOn, requireTransactionForLocking) =>
                        {
                            if (locksAreOn || !checkLocking)
                                startTransaction = true;
                        });
                        if (startTransaction)
                        {
                            _checkStartTransaction = (context1, checkLocking1, yes1) => yes1();
                            yes();
                        }
                        else
                            _checkStartTransaction = delegate { };
                    };
            }

            public void ApplyLockingStrategy(Action yes)
            {
                _parent._dataAndUserFlow.DoIfHasEntities(yes);
            }

            public void CheckThatLockingIsInATransaction(Action yes)
            {
                yes();
            }

            public void StartTransaction(TaskRunContext context, bool checkLocking, Action yes)
            {
                if (_parent._transactionTypeStrategy.IgnoreConditionedTransactionStarter())
                {
                    yes();
                    return;
                }
                _checkStartTransaction(context, checkLocking, yes);
            }
        }

        public TaskFlowRunner GetTaskFlowRunner()
        {
            return _taskFlowRunner;
        }

        List<ListenerInternal> _handlers = new List<ListenerInternal>();

        interface HowToEnqueue
        {
            void Normal(bool replaceColumnsWithValuesInArgs);
            void BeforeOtherQueuedCommands(bool replaceColumnsWithValuesInArgs);
            void NavigationCommand();
        }

        class myHowToEnqueue : HowToEnqueue
        {
            HostEnvironment _host;
            EventDelegate _ed;
            Action _fixColumnParameterValues;

            public myHowToEnqueue(HostEnvironment host, EventDelegate ed, Action fixColumnParameterValues)
            {
                _host = host;
                _ed = ed;
                _fixColumnParameterValues = fixColumnParameterValues;
            }

            public void Normal(bool replaceColumnsWithValuesInArgs)
            {
                if (replaceColumnsWithValuesInArgs)
                    _fixColumnParameterValues();
                _host.Enqueue(_ed);
            }

            public void BeforeOtherQueuedCommands(bool replaceColumnsWithValuesInArgs)
            {

                _host.EnqueueAtBottom((h) =>
                {
                    if (replaceColumnsWithValuesInArgs)
                        _fixColumnParameterValues(); _ed(h);
                });
            }

            public void NavigationCommand()
            {
                _host.EnqueueNavigationCommand(_ed);
            }
        }

        void Raise(Command command, bool immediate, object[] untypedArgs, Action defaultAction, IControl control)
        {
            Raise(command, immediate, untypedArgs, defaultAction, control, enqueue => enqueue.Normal(true));
        }

        void Raise(Command command, bool immediate, object[] untypedArgs, Action defaultAction, IControl control, Action<HowToEnqueue> enqueueUsingMe)
        {
            Raise(command, immediate, untypedArgs, defaultAction, control, enqueueUsingMe, handler => false, immediate, false, false);
        }

        void Raise(Command command, bool immediate, object[] untypedArgs, Action defaultAction, IControl controlBase, Action<HowToEnqueue> enqueueUsingMe, Func<EventHandler, bool> cancelCommand, bool ignorePrecondition, bool runHandlersOfDisabledCommands,
            bool forceRepeatInMultiSelect)
        {
            var doNotRepeatInMultiSelect = !forceRepeatInMultiSelect && !_taskType.AllowRepeatingRaisedCommandInMultiSelect();
            var host = _host;
            var commandHandler = _subFormRunningState.GetCommandHandler(command, untypedArgs, () => _running);

            if (immediate)
                _currentContext.RunInContext(() =>
                InvokeFromRaise(command, immediate, untypedArgs, defaultAction, cancelCommand, ignorePrecondition,
                    runHandlersOfDisabledCommands, _currentEventHandler, controlBase, commandHandler));
            else
                EnqueueFromRaise(enqueueUsingMe, _host, command, controlBase, untypedArgs, doNotRepeatInMultiSelect, defaultAction, cancelCommand, ignorePrecondition,
                    runHandlersOfDisabledCommands, commandHandler);
        }

        static void InvokeFromRaise(Command command, bool immediate, object[] untypedArgs, Action defaultAction, Func<EventHandler, bool> cancelCommand, bool ignorePrecondition, bool runHandlersOfDisabledCommands,
            EventHandler eventHandler, IControl ctrl, Action<Action> commandHandler)
        {
            if (cancelCommand(eventHandler)) return;
            eventHandler.Invoke(new InvokeParams(command, untypedArgs, ctrl,
                () =>
                {
                    if (immediate)
                    {
                        defaultAction();
                        return;
                    }
                    commandHandler(
                        () =>
                            {
                                command.DefaultAction(eventHandler, new CommandInvokationStuff(ctrl, untypedArgs),
                                    () =>
                                    {
                                        eventHandler.ProcessUnhandledCommand(command, () => { });
                                        defaultAction();
                                    });
                            });
                }, eventHandler, ignorePrecondition, immediate || runHandlersOfDisabledCommands));
        }

        static void EnqueueFromRaise(Action<HowToEnqueue> enqueueUsingMe, HostEnvironment host, Command command, IControl controlBase, object[] untypedArgs, bool doNotRepeatInMultiSelect,
             Action defaultAction, Func<EventHandler, bool> cancelCommand, bool ignorePrecondition, bool runHandlersOfDisabledCommands, Action<Action> commandHandler)
        {
            Action enqueue = () => { };

            enqueue =
                () =>
                {
                    enqueueUsingMe(
                        new myHowToEnqueue(host,
                        eventHandler =>
                        {
                            eventHandler.WrapInvokingFromQueue(command, focusedControl => controlBase ?? focusedControl,
                                doNotRepeatInMultiSelect, c => InvokeFromRaise(command, false, untypedArgs, defaultAction, cancelCommand, ignorePrecondition, runHandlersOfDisabledCommands, eventHandler, c, commandHandler),
                                () =>
                                {

                                    host.ClearEvents();
                                    enqueue();
                                });
                        },
                            () =>
                            {
                                if (untypedArgs != null)
                                {
                                    for (int i = 0; i < untypedArgs.Length; i++)
                                    {
                                        var cb = untypedArgs[i] as ColumnBase;
                                        if (cb != null)
                                            untypedArgs[i] = cb.Value;
                                    }
                                }
                            }));
                };
            enqueue();
        }


        delegate bool ApplyAndReturnTrueToPropogate(ListenerInternal l, ScopeChecker checker, RunInTaskEventsContext runInTaskEventsContext);

        private delegate bool RunAndReturnTrueToPropogate(ListenerInternal l, Task task);

        static ScopeCheckerClass CreateChecker(Task task, HandlerScope handlerScope)
        {
            ScopeCheckerClass checker = new ScopeCheckerClass(handlerScope);
            if (handlerScope == HandlerScope.CurrentTaskOnly)
                checker.AddScope(HandlerScope.CurrentContext);
            task._currentContext.DoOnParentEventManagers(
                managers =>
                {
                    if (managers.Empty)
                        checker.AddScope(HandlerScope.UnhandledCustomCommandInModule);
                });
            return checker;
        }


        void RunListener(TaskRunContext context, Action action, bool allowParentViewAccordingToHandlerContext)
        {
            context.PushEventStack(this);
            try
            {
                if (_parentViewAccordingToHandlerContext && allowParentViewAccordingToHandlerContext)
                    _currentContext.RunWhileYouAreTheParentView(action);
                else
                    action();
            }
            finally
            {
                context.PopEventStack();
            }
        }

        void Raise(ApplyAndReturnTrueToPropogate applyAndReturnTrueToPropogate, Action defaultAction)
        {
            ScopeCheckerClass checker = CreateChecker(this, HandlerScope.CurrentTaskOnly);
            bool propegate = true;
            TaskRunContext c = _currentContext;
            RunOnEventListeners(
                delegate (ListenerInternal obj, Task task)
                {
                    if (!applyAndReturnTrueToPropogate(obj, checker,
                        (action, allowParentViewAccordingToHandlerContext) => task.RunListener(c, action, allowParentViewAccordingToHandlerContext)))
                    {
                        propegate = false;
                    }
                    return propegate;
                },
                delegate (Task obj)
                {
                    checker = CreateChecker(obj, HandlerScope.CurrentContext);
                },
                delegate { checker = new ScopeCheckerClass(HandlerScope.UnhandledCustomCommandInModule); });

            if (propegate) defaultAction();
        }

        internal void AddToGlobalHandlers()
        {
            if (_host == null)
                _host = Context.Current.HostContext;
            _host.AddGlobalHandler(this);

        }

        internal void RemoveFromGlobalHandlers()
        {
            if (_host == null)
                _host = Context.Current.HostContext;
            _host.RemoveGlobalHandler(this);
        }

        bool RunOnEventListenersAndReturnTrueToPropagate(System.Predicate<ListenerInternal> runAndReturnTrueToPropagate)
        {
            bool propagate = true;

            foreach (var listenerInternal in _handlers)
            {
                if (!listenerInternal.RunBeforeOtherHandlers()) continue;
                propagate = runAndReturnTrueToPropagate(listenerInternal);
                if (!propagate) return false;
            }
            foreach (var listenerInternal in _handlers.ToArray())
            {
                if (listenerInternal.RunBeforeOtherHandlers()) continue;
                propagate = runAndReturnTrueToPropagate(listenerInternal);
                if (!propagate) return false;
            }

            return true;
        }

        void RunOnEventListeners(RunAndReturnTrueToPropogate runAndReturnTrueToPropagate,
                                 System.Action<Task> switchedToTask,
                                 Action switchedToGlobalHandlers)
        {
            if (!RunOnEventListenersAndReturnTrueToPropagate(l => runAndReturnTrueToPropagate(l, this))) return;

            var propagate = true;
            _currentContext.DoOnParentEventManagers(
                parentEventManagers =>
                {
                    parentEventManagers.ForEach(
                        task =>
                        {
                            if (propagate)
                            {
                                switchedToTask(task);
                                propagate = task.RunOnEventListenersAndReturnTrueToPropagate(l => runAndReturnTrueToPropagate(l, task));
                            }
                        });

                    if (!propagate) return;

                    switchedToGlobalHandlers();

                    foreach (Task g in _host.GetGlobalHandlers())
                    {
                        if (parentEventManagers.BottomEventManagerIs(g)) continue;
                        foreach (ListenerInternal listenerInternal1 in g._handlers)
                        {
                            propagate = runAndReturnTrueToPropagate(listenerInternal1, g);
                            if (!propagate) return;
                        }
                    }
                });
        }

        public TransactionScopes TransactionScope
        {
            get { return _transactionScope; }
            set
            {
                _transactionScope = value;
                _transactionScopeStrategy = TransactionScopesStrategy.CreateTransactionScopesStrategy(new myTaskTransactionManager(this), value);
            }
        }

        bool _canChangeForm = true;
        public void SetForm(FormForTask form, Action formSetSuccessfully)
        {
            if (_canChangeForm || _mainForm == DummyForm.Instance)
            {
                _mainForm = form;
                formSetSuccessfully();
            }
        }

        public override string ToString()
        {
            return _title;
        }

        [Obfuscation]
        public string Title
        {
            get { return _title; }
            set { _title = value; }
        }

        Entity _from;

        public Entity From
        {
            set
            {
                _from = value;
                _dataAndUserFlow.SetFrom(value);
                Entities.Add(value);
            }
            get { return _from; }
        }


        Sort _orderBy;

        public Sort OrderBy
        {
            set
            {
                _dataAndUserFlow.TableKey = value;
                _orderBy = value;
            }
            get
            {
                if (_orderBy == null)
                    OrderBy = new Sort();
                return _orderBy;
            }
        }


        ActivityStrategy _activityStrategy = new UpdateActivity();
        ActivityStrategy _originalActivityStrategy = new UpdateActivity();

        public Form View
        {
            get { return _mainForm.GetForm(); }
        }

        public Activities Activity
        {
            set
            {
                SetActivity(value);
                if (!_afterLoad)
                    _originalActivityStrategy = _activityStrategy;
            }
            get { return _activityStrategy.GetMode(); }
        }

        void SetActivity(Activities value)
        {
            switch (value)
            {
                case Activities.Update:
                    _activityStrategy = new UpdateActivity();
                    break;
                case Activities.Delete:
                    _activityStrategy = new DeleteActivity();
                    break;
                case Activities.Insert:
                    _activityStrategy = new InsertActivity();
                    break;
                case Activities.Browse:
                    _activityStrategy = new BrowseActivity();
                    break;
                case Activities.AsParent:
                    _activityStrategy = new AsParentActivity();
                    break;
                default:
                    throw new System.Exception("activity not supported yet = " + value);
            }
            if (value != Activities.AsParent && ActivityChanged != null)
                ActivityChanged();
        }

        public event Action ActivityChanged;


        FlowEvent _start = new FlowEvent();
        FlowEvent _end = new FlowEvent(), _afterSavingRow = new FlowEvent();
        FlowEvent _enterRow;
        class doEnterRow : FlowEvent
        {
            Task _parent;

            public doEnterRow(Task parent)
            {
                _parent = parent;
            }

            public override void Do()
            {
                try
                {
                    base.Do();
                }
                catch (FlowAbortException e)
                {
                    _parent.EndTask(false);
                    _parent._suppressEndTask = true;
                    throw;
                }
            }
        }
        FlowEvent _leaveRow;
        FlowEvent _load = new FlowEvent();

        public event Action<Command> ProcessingCommand;
        public event Action Start
        {
            add { _start.e += value; }
            remove { _start.e -= value; }
        }
        public event Action End
        {
            add { _end.e += value; }
            remove { _end.e -= value; }
        }
        public event Action EnterRow
        {
            add { _enterRow.e += value; }
            remove { _enterRow.e -= value; }
        }
        public event Action LeaveRow
        {
            add { _leaveRow.e += value; }
            remove { _leaveRow.e -= value; }
        }
        public event Action AfterSavingRow
        {
            add { _afterSavingRow.e += value; }
            remove { _afterSavingRow.e -= value; }
        }

        event SavingRowEventHandler _savingRow;
        public event SavingRowEventHandler SavingRow
        {
            add { _savingRow += value; }
            remove { _savingRow -= value; }
        }
        public event Action Load
        {
            add { _load.e += value; }
            remove { _load.e -= value; }
        }

        public event Action Activated, Deactivated;

        public void AddAllColumns()
        {
            _dataAndUserFlow.SelectAll();
        }

        #region Update Methods

        public Number DeltaOf(Func<Number> expression)
        {
            Number a, b;
            return _recomputeManager.DeltaOf(expression, _activityStrategy, out a, out b);
        }



        #endregion

        #region Properties

        public ModuleController Module
        {
            set { _module = value; }
            get { return _module; }
        }


        public FilterCollection Filter
        {
            get { return _dataAndUserFlow.Filter; }
        }
        public FilterCollection NonDbFilter
        {
            get { return _dataAndUserFlow.NonDbFilter; }
        }

        Func<bool> _deleteRowAfterLeavingIt = Bool.No;

        public void DeleteRowAfterLeavingItIf(Func<bool> value)
        {
            _deleteRowAfterLeavingIt = value;
        }

        public void Exit(ExitTiming timing, Func<bool> condition)
        {
            switch (timing)
            {
                case ExitTiming.BeforeRow:
                    _exitStrategy = new ExitBeforeEnterRowClass(condition);
                    break;
                case ExitTiming.AfterRow:
                    _exitStrategy = new ExitAfterLeaveRowClass(condition);
                    break;
                case ExitTiming.AsSoonAsPossible:
                    _exitStrategy = new ExitAsSoonAsPossible(condition);
                    break;
                default:
                    throw new NotImplementedException();
            }
        }

        public bool ShowForm
        {
            set { _showForm = value; }
            get { return _showForm; }
        }

        public bool KeepFormVisibleAfterExit
        {
            set { _keepFormVisibleAfterExit = Bool.From(value); }
            get { return _KeepFormVisibleAfterExit(); }
        }
        public void BindKeepFormVisibleAfterExit(Func<bool> condition)
        {
            _keepFormVisibleAfterExit = condition;
        }

        #endregion

        #region Event Methods

        public void Raise(Command command, object[] untypedArgs)
        {
            InvokeInternal(command, false, untypedArgs);
        }
        public void Raise<T>(Command command, ArrayColumn<T> untypedArgs)
        {
            Raise(command, new object[] { untypedArgs });
        }

        public void Raise(System.Windows.Forms.Keys keyCombination, params object[] untypedArgs)
        {
            InvokeInternal(new KeyCombination(keyCombination, true), false, untypedArgs);
        }
        public void Raise<T>(System.Windows.Forms.Keys keyCombination, ArrayColumn<T> untypedArgs)
        {
            Raise(keyCombination, new object[] { untypedArgs });
        }
        public void Invoke(Command command, params object[] untypedArgs)
        {
            InvokeInternal(command, true, untypedArgs);
        }
        public void Invoke<T>(Command command, ArrayColumn<T> untypedArgs)
        {
            Invoke(command, new object[] { untypedArgs });
        }

        public void Invoke(System.Windows.Forms.Keys keyCombination, params object[] untypedArgs)
        {
            InvokeInternal(new KeyCombination(keyCombination), true, untypedArgs);
        }
        public void Invoke<T>(System.Windows.Forms.Keys keyCombination, ArrayColumn<T> untypedArgs)
        {
            Invoke(keyCombination, new object[] { untypedArgs });
        }


        public void Raise(string customCommandKey, params object[] untypedArgs)
        {
            InvokeInternal(new CustomCommandKeyCommandBase(customCommandKey, Module), false, untypedArgs);
        }
        public void Raise<T>(string customCommandKey, ArrayColumn<T> untypedArgs)
        {
            Raise(customCommandKey, new object[] { untypedArgs });
        }

        public void Invoke(string customCommandKey, params object[] untypedArgs)
        {
            InvokeInternal(new CustomCommandKeyCommandBase(customCommandKey, Module), true, untypedArgs);
        }
        public void Invoke<T>(string customCommandKey, ArrayColumn<T> untypedArgs)
        {
            Invoke(customCommandKey, new object[] { untypedArgs });
        }

        internal void InvokeInternal(Command command, bool immediate, object[] args)
        {
            Raise(command, immediate, args, delegate { }, null);
        }

        HandlerCollection _handlersCollection;

        public HandlerCollection Handlers
        {
            get { return _handlersCollection; }
        }

        #endregion

        public Firefly.Box.Data.Advanced.EntityCollection Entities
        {
            get { return _dataAndUserFlow.Entities; }
        }

        public bool InTransaction
        {
            get { return _currentContext.InTransaction; }
        }

        Command _currentHandledCommand = null;
        ControlBase _currentHandledControl;
        bool _finalHandledCommandSet = false;
        public Command CurrentHandledCommand
        {
            get { return _currentHandledCommand; }
        }

        public string CurrentHandledKey
        {
            get { return _host.GetCurrentHandledKey(); }
        }

        public ControlBase CurrentHandledControl
        {
            get { return _currentHandledControl; }
        }

        void DoWhileCurrentCommandIs(Command command, IControl controlBase, Action action)
        {
            var old = _currentHandledCommand;
            _currentHandledCommand = command;
            var oldControl = _currentHandledControl;
            _currentHandledControl = controlBase as ControlBase;
            try
            {
                action();
            }
            finally
            {
                _currentHandledControl = oldControl;
                if (!_finalHandledCommandSet)
                    _currentHandledCommand = old;
            }
        }

        void DoWhileCurrentHandledKeyIs(string keyText, Action action)
        {
            _host.SetCurrentHandledKey(keyText);
            action();
        }

        void EndTask(bool causedByExitCommand)
        {
            EndTask(causedByExitCommand, false);
        }

        void EndTask(bool causedByExitCommand, bool beforeEnteringRow)
        {
            _finalHandledCommandSet = true;

            if (_taskType.ForceFinalCommandToBeExit(causedByExitCommand, beforeEnteringRow) && (_currentHandledCommand == null ||
                    Array.IndexOf(new[] { Command.Select, Command.UndoChangesInRowAndExit, Command.Exit },
                    _currentHandledCommand) == -1))
                _currentHandledCommand = Command.Exit;

            _taskEnded = true;
        }


        public ColumnCollection Columns
        {
            get { return _dataAndUserFlow.Columns; }
        }

        public RelationCollection Relations
        {
            get { return _dataAndUserFlow.Relations; }
        }

        Action<DataProviderRow> _lockListener = delegate { };

        public void SetLockListener(Action<DataProviderRow> listener)
        {
            _lockListener = listener;
        }

        public void NoConditionedTransaction()
        {
            _transactionStarter = new TransactionStartStrategyTrue();
        }

        SubFormRunningState _subFormRunningState = NotSubFormState.Instance;

        Action _callMeBeforeYouAreRunned = delegate { };

        CachedTaskForTask _cachedTaskForTask = new dummyCachedTaskForTask();
        Action<DataProviderRow> _unlockListener = row => { };
        public Group TransactionScopeGroup;

        public void RunAsSubFormDisplay(Action runTask, Action callMeToStopMonitoring, SubFormRunningState subFormRunningState)
        {
            _callMeBeforeYouAreRunned = delegate
            {
                callMeToStopMonitoring();
                _callMeBeforeYouAreRunned = delegate { };
            };
            _subFormRunningState = subFormRunningState;
            runTask();
        }

        public bool ColumnInDataView(ColumnBase column)
        {
            return _dataAndUserFlow.ColumnInDataView(column);
        }
        public event Action RowChanging { add { _recomputeManager.RowChanging += value; } remove { _recomputeManager.RowChanging -= value; } }
        public bool RowWasChanged
        {
            get { return _recomputeManager.RowWasChanged; }
        }


        TransactionTypeStrategy _transactionTypeStrategy = TransactionTypeStrategyBase.Create(default(TransactionType));
        TransactionType _transactionType;
        public TransactionType TransactionType
        {
            get { return _transactionType; }
            set
            {
                _transactionType = value;
                _transactionTypeStrategy = TransactionTypeStrategyBase.Create(_transactionType);
            }
        }

        public bool AutoCompute
        {
            get { return _recomputeManager.AutoCompute; }
            set { _recomputeManager.AutoCompute = value; }
        }

        public bool InitEntireRowOnWhereExpression
        {
            get { return _recomputeManager.InitEntireRowOnWhereExpression; }
            set
            {
                _recomputeManager.InitEntireRowOnWhereExpression = value;
            }
        }

        public void SetCachedTask(CachedTaskForTask cachedTaskForTask)
        {
            _cachedTaskForTask = cachedTaskForTask;
        }

        public void SetUnlockListener(Action<DataProviderRow> listener)
        {
            _unlockListener = listener;
        }

        public void InternalForTestSetTimers(Timer idleProcessingTimer)
        {
            _idleProcessingTimer = idleProcessingTimer;
        }

        internal void MarkRowWasChanged()
        {
            _recomputeManager.MarkRowWasChanged();
        }

        internal bool IsRunning()
        {
            return _running && !_subFormRunningState.Reloading();
        }

        internal void ShowOrHideForm(bool show, Action showAction)
        {
            if (!show && IsRunning()) return;
            _mainForm.ShowOrHide(show, showAction);
        }

        internal void RefreshSubForm(TaskStateInCallStackVisitor check)
        {
            if (!_running)
                check.NotInCallStack();
            else if (_currentContext.IsCurrentInCallStack())
                check.TheCurrentTask();
        }

        internal void DoWhileRecomputeIsSuspended(Action action)
        {
            _recomputeManager.SuspendRecompute();
            try
            {
                action();
            }
            finally
            {
                _recomputeManager.ResumeRecompute();
            }
        }

        internal void DisposeGlobalHandler()
        {
            _taskType.DisposeGlobalHandler();
        }

        public void Invoke(Action action)
        {
            _currentContext.RunInContext(action);
        }

        internal void EndSubForm()
        {
            _subFormRunningState = NotSubFormState.Instance;
            if (!_currentContext.CloseForm())
                CloseMainForm();
        }

        internal void ParentTaskOfSubFormActivityChanged(Action reloadSubForm)
        {
            _originalActivityStrategy.ReplaceActivityWithActivityOfParent(reloadSubForm);
        }

        bool _refreshFilterAfterStart;
        internal void RefreshWhere()
        {
            _refreshFilterAfterStart = true;
        }
    }

    class CustomCommandKeyCommandBase : Command
    {
        string _key;
        ModuleController _app;

        public CustomCommandKeyCommandBase(string key, ModuleController app)
        {
            _key = key;
            _app = app;
        }

        internal override void CheckTriggerApplies(Trigger trigger, bool ignoredEnabled, bool includeExpressions, RunListener runThis)
        {
        }


        internal override void DefaultAction(EventHandler handler, CommandInvokationStuff stuff, Action defaultAction)
        {
        }

        internal override KeyCombination GetKeys()
        {
            return null;
        }

        internal override bool MatchesKey(string key)
        {
            return _key == key;
        }

        internal override bool BelongsTo(ModuleController app)
        {
            return _app == app;
        }
    }

    interface TaskRunner
    {
        void Execute(HostEnvironment host, HostedItem hostedItem, RunTask runTask, Action allowNestedRuns);
        void LoadTask(LoadTask load);
        void RunTaskSection(Action andDo);
        void RunTaskEnd(Action end, Action<Action> waitForOwnedContexts);
        void DisconnectColumnsFromTask(IEnumerable<Action> disconnectColumnsFromTask);
    }
    class RegularTaskRunner : TaskRunner
    {
        LoadTaskCommandDelegate _afterLoadTask;
        ModuleController _module;

        public RegularTaskRunner(LoadTaskCommandDelegate afterLoadTask, ModuleController module)
        {
            _afterLoadTask = afterLoadTask;
            _module = module;
        }

        public void Execute(HostEnvironment host, HostedItem hostedItem, RunTask runTask, Action allowNestedRuns)
        {
            host.ExecuteTask(hostedItem, _module, runTask);
        }

        public void LoadTask(LoadTask load)
        {
            load(_afterLoadTask, true);
        }

        public void RunTaskSection(Action andDo)
        {
            andDo();
        }

        public void RunTaskEnd(Action end, Action<Action> waitForOwnedContexts)
        {
            end();
        }

        public void DisconnectColumnsFromTask(IEnumerable<Action> disconnectColumnsFromTask)
        {
            foreach (Action disconnectColumn in disconnectColumnsFromTask)
            {
                disconnectColumn();
            }
        }
    }
    class ApplicationRunner : TaskRunner
    {
        ModuleController _app;
        Action<RunTools> _afterLoadTask;

        public ApplicationRunner(ModuleController app, Action<RunTools> afterLoadTask)
        {
            _app = app;
            _afterLoadTask = afterLoadTask;
        }

        public void Execute(HostEnvironment host, HostedItem hostedItem, RunTask runTask, Action allowNestedRuns)
        {
            host.ExecuteApplication(hostedItem, _app, runTask);
        }

        public void LoadTask(LoadTask load)
        {
            load(delegate (RunTools runTools)
            {
                _afterLoadTask(runTools);
            }, true);
        }

        public void RunTaskSection(Action andDo)
        {
            andDo();
        }

        public void RunTaskEnd(Action end, Action<Action> waitForOwnedContexts)
        {
            waitForOwnedContexts(end);
        }

        public void DisconnectColumnsFromTask(IEnumerable<Action> disconnectColumnsFromTask)
        {
            foreach (Action disconnectColumn in disconnectColumnsFromTask)
            {
                disconnectColumn();
            }
        }
    }

    interface RunTools : RunToolsForTaskType, EventHandlerBuilder
    {
        void DeactivateGrid();
    }
    delegate void LoadTask(LoadTaskCommandDelegate loadTaskCommand, bool allowForm);
    delegate void LoadTaskCommandDelegate(RunTools runTools);
    interface ShowFormStrategy
    {
        void LoadForm();
    }

    interface CachedTaskForTask
    {
        void FormClosed();
        void SendTaskBase(Action<object> toMe);
        IDisposable GetRunnungOfTaskWrapper();
        bool CloseWhen(CachedTaskForTask thisTaskCloses);
        bool CloseDueToStartingOf(CachedTaskForTask cachedTaskForTask);
        void TaskExitingWithoutKeepingFormVisible();
    }
    class myDisposable : IDisposable
    {
        Action _onDispose;

        public myDisposable(Action onDispose)
        {
            _onDispose = onDispose;
        }
        public myDisposable()
        {
            _onDispose = delegate { };
        }

        public void Dispose()
        {
            _onDispose();
        }
    }
    class dummyCachedTaskForTask : CachedTaskForTask
    {
        public void FormClosed()
        {

        }

        public void SendTaskBase(Action<object> toMe)
        {

        }

        public IDisposable GetRunnungOfTaskWrapper()
        {
            return new myDisposable();
        }

        public bool CloseWhen(CachedTaskForTask thisTaskCloses)
        {
            return false;
        }

        public bool CloseDueToStartingOf(CachedTaskForTask cachedTaskForTask)
        {
            return false;
        }

        public void TaskExitingWithoutKeepingFormVisible()
        {
        }
    }
}
