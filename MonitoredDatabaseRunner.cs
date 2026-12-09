using System;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.Engine;
using EventHandler = WizardOfOz.Witch.Engine.EventHandler;

namespace Firefly.Box.Data.DataProvider
{
    public class DatabaseErrorEventArgs
    {
        DatabaseErrorType _errorType;
        DatabaseErrorHandlingStrategy _strategy, _default;
        Exception _exception;

        public DatabaseErrorEventArgs(Entity entity, DatabaseErrorType errorType, DatabaseErrorHandlingStrategy strategy, Exception exception, int retries, DateTime start)
        {
            _errorType = errorType;
            _strategy = strategy;
            _default = strategy;
            _exception = exception;
            _entity = entity;
            RetryCounter = retries;
            OperationTime = start;

        }

        public DateTime OperationTime { get; private set; }
        public int RetryCounter { get; private set; }

        public Exception Exception { get { return _exception; } }
        Entity _entity;
        /// <summary>
        /// Sets or gets the <returnType/> for handling this error
        /// </summary>
        public DatabaseErrorHandlingStrategy HandlingStrategy
        {
            get { return _strategy; }
            set
            {
                _strategy = value == DatabaseErrorHandlingStrategy.Default ? _default : value;
            }
        }


        bool _Propagate = true;
        /// <summary>
        /// Determines whether or not to allow other handlers to process this event. When set to false, no other handler will be activated
        /// </summary>
        public bool Handled
        {
            get { return !_Propagate; }
            set { _Propagate = !value; }
        }
        /// <summary>
        /// Returns the <returnType/> of this error
        /// </summary>
        public DatabaseErrorType ErrorType
        {
            get { return _errorType; }
        }


        public Entity Entity
        {
            get { return _entity; }
        }
    }

    /// <summary>
    /// Represents the method that handles a database error event.
    /// </summary>
    /// <param name="e"><paramtype/> that contains the error data.</param>
    /// <MYEXAMPLE code=""DatabaseErrorHandling">the event flow of a database error</MYEXAMPLE>
    public delegate void DatabaseErrorEventHandler(DatabaseErrorEventArgs e);

    /// <summary>
    /// Determines the way in which database errors are handled
    /// </summary>
    /// <remarks>
    /// When using this handler it's important to remember that the <see cref="DatabaseErrorEventArgs.HandlingStrategy"/> property can only be set by the first handling handler.
    /// Any setting done after that will simply be ignored
    /// </remarks>
    /// <MYEXAMPLE code=""DatabaseErrorHandling">the event flow of a database error</MYEXAMPLE>
    public class DatabaseErrorHandler : ListenerInternal
    {
        DatabaseErrorType _errorType;

        internal DatabaseErrorHandler(DatabaseErrorType errorType)
        {
            _errorType = errorType;
        }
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


        /// <summary>
        /// The <see cref="DatabaseErrorEventHandler"/> that will be Executed when the a database error occurs and all conditions are met
        /// </summary>
        public event DatabaseErrorEventHandler Invokes;

        bool ListenerInternal.ApplyAndReturnTrueToPropegate(ScopeChecker scope, ListenerRunner runner, RunInTaskEventsContext runInTaskEventsContext, bool applyExpressionEvents)
        {
            if (!scope.Check(_scope))
                return true;
            return runner.RunErrorListenerAndReturnTrueToPropogate(_errorType, x =>
                                                                                   {
                                                                                       if (_condition())
                                                                                           try
                                                                                           {
                                                                                               runInTaskEventsContext(x, true);
                                                                                           }
                                                                                           catch (FlowAbortException e)
                                                                                           {
                                                                                               e.DoYourStuff();
                                                                                           }
                                                                                   }, Invokes);
        }

        void ListenerInternal.SendCustomCommandByNameTo(string name, Action<CustomCommand> action)
        {
        }

        void ListenerInternal.ApplyTimerAndExpressionEvents(TimerAndExpressionHandlerRunner runner)
        {
        }

        void ListenerInternal.IfYouCanRun(object thisTask, InvokeCommand runThisWithTheAppropriateCommand)
        {
        }

        bool ListenerInternal.WillThisCommandTriggerYou(Command command, WizardOfOz.Witch.UI.IControl sender, ScopeChecker scopeChecker, bool ignoreCondition)
        {
            return false;
        }

        void ListenerInternal.ApplyExpressionEvents(TimerAndExpressionHandlerRunner runner)
        {
        }

        public bool RunBeforeOtherHandlers()
        {
            return false;
        }

        public void SendObjectColumnEventName(ColumnBase comColumn, Action<string> doThis)
        {
        }
    }

    /// <summary>
    /// Determines the strategy in which the error will be handled
    /// </summary>
    /// <MYEXAMPLE code="DatabaseErrorHandling"></MYEXAMPLE>
    public enum DatabaseErrorHandlingStrategy
    {
        /// <summary>
        /// Ignore the error, and try to process
        /// </summary>
        Ignore,
        /// <summary>
        /// The default behavior of the error
        /// </summary>
        Default,
        /// <summary>
        /// The operation will be retried
        /// </summary>
        Retry,
        /// <summary>
        /// The transaction will be rolled back, and the task that started the transaction will try to recover according to the <see cref="UIController.OnDatabaseErrorRetry"/> property
        /// </summary>
        RollbackAndRecover,
        /// <summary>
        /// The transaction will be rolled back, and the task that started the transaction will be terminated.
        /// </summary>
        Rollback,
        /// <summary>
        /// The exception will be thrown and the transaction will be rolled back.
        /// </summary>
        Throw,
        /// <summary>
        /// All open tasks will be closed.
        /// </summary>
        AbortAllTasks,
        /// <summary>
        /// The current task will close.
        /// </summary>
        AbortTask
    }

    /// <summary>
    /// The deferent types of errors
    /// </summary>
    /// <MYEXAMPLE code="DatabaseErrorHandling"></MYEXAMPLE>
    public enum DatabaseErrorType
    {
        /// <summary>
        /// Represents any and all errors
        /// </summary>
        AllErrors,
        /// <summary>
        /// An error that is not specificly defined
        /// </summary>
        UnknownError,
        /// <summary>
        /// Occurs when values are updated or inserted to the database, and at least one of the unique contraints is violated
        /// </summary>
        DuplicateIndex,
        /// <summary>
        /// An attempt to lock a row failed because the row is already locked by another session
        /// </summary>
        LockedRow,
        /// <summary>
        /// An attempt to perform update, insert or delete failed for an unspecified reason
        /// </summary>
        DataChangeFailed,
        ConstraintFailed,
        RowDoesNotExist,
        RowWasChangedSinceLoaded,
        Deadlock,
        ReadOnlyEntityUpdate,

        TriggerFailed,
        NullInOnlyOnePartOfDateTimePair,
        FailedToInitializeEntity,
        InvalidSQLStatement,
        UpdatedRowWasChangedSinceLoaded,
        TransactionRolledBack
    }
}

namespace Firefly.Box.Data
{

    class MonitoredDatabaseRunnerClass : MonitoredDatabaseRunner
    {
        MonitoredDatabaseClient _client;
        Entity _entity;


        public MonitoredDatabaseRunnerClass(MonitoredDatabaseClient client, Entity entity)
        {
            _client = client;
            _entity = entity;
        }
        bool _running = false;
        public void RunQuery(RunMonitoredCommand command, bool isUpdateOrInsert)
        {
            if (_running)
            {
                command.Run();
                return;
            }
            _running = true;
            int retries = 0;
            DateTime start = DateTime.MinValue;
            bool rerun = true;
            try
            {
                while (rerun)
                {
                    rerun = false;
                    myMonitorStrategy s = new myMonitorStrategy(delegate { rerun = true; }, _client, _entity,
                        isUpdateOrInsert, retries++);
                    try
                    {
                        command.Run();
                    }
                    catch (DatabaseErrorException e)
                    {
                        if (start == DateTime.MinValue)
                            start = DateTime.Now;
                        s.ErrorOccured(e, start);
                    }
                    catch (Exception e)
                    {
                        if (start == DateTime.MinValue)
                            start = DateTime.Now;
                        s.ErrorOccured(
                            new DatabaseErrorException(DatabaseErrorType.UnknownError, e,
                                DatabaseErrorHandlingStrategy.Throw), start);
                    }
                    s.AfterCommandExecuted();
                }
            }
            finally
            {
                _running = false;
            }
        }

        class myMonitorStrategy
        {
            Action _rerunCommand;
            Action _onResume;
            public void AfterCommandExecuted()
            {
                if (_onResume != null)
                    _onResume();
            }

            MonitoredDatabaseClient _client;
            Entity _entity;
            bool _isUpdateOrInsert;
            public myMonitorStrategy(Action rerunCommand, MonitoredDatabaseClient client, Entity entity, bool isUpdateOrInsert, int retries)
            {
                _client = client;
                _rerunCommand = rerunCommand;
                _entity = entity;
                _isUpdateOrInsert = isUpdateOrInsert;
                _retries = retries;
            }


            int _retries;


            public void ErrorOccured(DatabaseErrorException e, DateTime start)
            {
                var args = e.CreateErrorArgs(_entity, _isUpdateOrInsert, _retries, start);
                _client.PreviewError(args);
                var l = new ErrorListenerRunner(args);
                l.RunHandlers(_client);

                _client.ErrorLastHandler(args);
                switch (args.HandlingStrategy)
                {
                    case DatabaseErrorHandlingStrategy.Retry:
                        _rerunCommand();
                        break;
                    case DatabaseErrorHandlingStrategy.RollbackAndRecover:
                        DoThrow(new RollbackException(true));
                        break;
                    case DatabaseErrorHandlingStrategy.Throw:
                        DoThrow(e);
                        break;
                    case DatabaseErrorHandlingStrategy.AbortAllTasks:
                        DoThrow(new AbortAllTasksException(e));
                        break;
                    case DatabaseErrorHandlingStrategy.AbortTask:
                        DoThrow(new AbortTaskException(e));
                        break;
                    case DatabaseErrorHandlingStrategy.Rollback:
                        DoThrow(new RollbackException(false));
                        break;
                    case DatabaseErrorHandlingStrategy.Ignore:
                        break;
                    default:
                        throw new NotImplementedException();

                }
            }
            void DoThrow(Exception e)
            {
                if (_onResume == null)
                    _onResume = delegate
                    {
                        Context.Current.DiscardPendingCommandsIfOnUIThread();
                        throw e;
                    };
            }


        }
    }

    internal class ErrorListenerRunner : ListenerRunner
    {
        DatabaseErrorEventArgs _d;
        DatabaseErrorType _errorType;
        public ErrorListenerRunner(DatabaseErrorEventArgs d)
        {
            _d = d;
            _errorType = _d.ErrorType;
        }

        public void RunNormalListener(Predicate<WizardOfOz.Witch.UI.IControl> checkControl, TriggerForCheck trigger, ModuleController moduleController)
        {

        }

        public void DoDefaultAction(EventHandler handler)
        {
        }

        public bool RunErrorListenerAndReturnTrueToPropogate(DatabaseErrorType type,
                                                            Action<Action> doIfEnabled,
                                                             DatabaseErrorEventHandler invokes)
        {
            bool haveWeDoneAnything = false;
            if (_errorType == type)
            {
                doIfEnabled(delegate ()
                                {
                                    haveWeDoneAnything = true;
                                    if (invokes != null)
                                        invokes(_d);

                                });
            }
            var result = !haveWeDoneAnything || !_d.Handled;
            if (!result && !_handled)
                _handled = true;
            return result;
        }
        bool _handled = false;
        public void Report(Action<Command> toMe)
        {
        }

        public void RunHandlers(MonitoredDatabaseClient client)
        {
            client.RunCallStackHandlers(this);
            if (!_handled && _errorType != DatabaseErrorType.AllErrors)
            {
                _errorType = DatabaseErrorType.AllErrors;
                client.RunCallStackHandlers(this);

            }
        }
    }



    class DummyMonitorClient : MonitoredDatabaseClient
    {
        public void PreviewError(DatabaseErrorEventArgs e)
        {

        }

        public void RunCallStackHandlers(ListenerRunner e)
        {
        }

        public void ErrorLastHandler(DatabaseErrorEventArgs e)
        {
        }
    }

    interface MonitoredDatabaseRunner
    {
        void RunQuery(RunMonitoredCommand command, bool isUpdateOrInsert);
    }
    class ActionMonitoredCommand : RunMonitoredCommand
    {
        Action _action;

        public ActionMonitoredCommand(Action action)
        {
            _action = action;
        }

        public void Run()
        {
            _action();
        }
    }
    interface RunMonitoredCommand
    {
        void Run();
    }
    class MonitoredDatabaseRunnerDummy : MonitoredDatabaseRunner
    {
        public void RunQuery(RunMonitoredCommand command, bool isUpdateOrInsert)
        {
            command.Run();
        }
    }

    interface MonitoredDatabaseClient
    {
        void PreviewError(DatabaseErrorEventArgs e);
        void RunCallStackHandlers(ListenerRunner e);
        void ErrorLastHandler(DatabaseErrorEventArgs e);
    }
}
