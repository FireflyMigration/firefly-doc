using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.Engine;

using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.UI;
using Form = Firefly.Box.UI.Form;
using Firefly.Box.Data;

namespace Firefly.Box.Advanced
{

    /// <summary>
    /// Binds multiple tasks as a module
    /// </summary>
    /// <remarks>

    /// </remarks>
    public sealed class ModuleController : ITask
    {
        Task _task;
        public ModuleController() : this(new AdvancedSettings()) { }
        public ModuleController(AdvancedSettings settings)
        {
            _task = new Task(new ApplicationTaskType(this), settings);
            _task.Module = this;
        }
        internal bool RunMessageLoop = true;
        bool _activated = false;
        List<ModuleController> _referencedModule = new List<ModuleController>();
        /// <summary>
        /// Binds another <This/> as a component of this <This/>. <seealso cref="ModuleController"/>
        /// </summary>
        /// <param name="moduleController"></param>
        public void AddReference(ModuleController moduleController)
        {
            _referencedModule.Add(moduleController);
        }
        internal void ActivateAsAComponentOfAnApplication(Action whatToDo)
        {
            _task.Run(new ExecuteCommandAsApplicationRunner(this, whatToDo, false));
        }

        internal void ActivateAsReference(Action whatToDo)
        {
            if (!_task.IsRunning())
                _task.Run(new ExecuteCommandAsApplicationRunner(this, whatToDo, true));
            else
                whatToDo();
        }
        [Doc.Exit]
        public void Exit(Func<bool> condition)
        {
            _task.Exit(ExitTiming.AsSoonAsPossible, condition);
        }
        [Doc.Exit]
        public void Exit()
        {
            _task.Exit(ExitTiming.AsSoonAsPossible, () => true);
        }
        class ExecuteCommandAsApplicationRunner : TaskRunner
        {
            ModuleController _app;
            Action _cmd;
            bool _asReference;

            public ExecuteCommandAsApplicationRunner(ModuleController app, Action cmd, bool asReference)
            {
                _app = app;
                _cmd = cmd;
                _asReference = asReference;
            }

            public void Execute(HostEnvironment host, HostedItem hostedItem, RunTask runTask, Action allowNestedRuns)
            {
                if (_asReference)
                {
                    allowNestedRuns();
                    runTask(TaskRunContextDummy.Instance);
                }
                else
                    host.ExecuteApplication(new myHostedItemWrapperForCommandAsApplication(hostedItem), _app, runTask);
            }

            class myHostedItemWrapperForCommandAsApplication : HostedItem
            {
                HostedItem _wrapped;

                public myHostedItemWrapperForCommandAsApplication(HostedItem wrapped)
                {
                    _wrapped = wrapped;
                }

                public void HandleCommand(Command command, ControlBase control, object[] args, Action<CommandRaisingAndInvoking> handle)
                {
                    _wrapped.HandleCommand(command, control, args, handle);
                }

                public bool BelongsToTheTaskCreatedBy(CachedTaskBase taskFactory)
                {
                    return _wrapped.BelongsToTheTaskCreatedBy(taskFactory);
                }

                public void ExecuteEvent(EventDelegate @event)
                {
                    _wrapped.ExecuteEvent(@event);
                }

                public void NavigateTo(NavigationTarget navigationTarget)
                {
                    _wrapped.NavigateTo(navigationTarget);
                }

                public void Close(Action callBeforeActiallyClosing, bool closingAll)
                {
                    _wrapped.Close(callBeforeActiallyClosing, closingAll);
                }

                public void ProcessTimerAndExpressionEvents(bool forceEvents)
                {
                    _wrapped.ProcessTimerAndExpressionEvents(forceEvents);
                }

                public void Activated()
                {
                    _wrapped.Activated();
                }

                public bool IsSameTaskAs(HostedItem item)
                {
                    return _wrapped.IsSameTaskAs(item);
                }

                public void RemoveFromContextTree(Action<bool> remove)
                {
                    _wrapped.RemoveFromContextTree(remove);
                }

                public void Deactivated()
                {
                    _wrapped.Deactivated();
                }

                public void NavigateInFlow(TaskAction action)
                {
                    _wrapped.NavigateInFlow(action);
                }

                public void GetNavigationCommandInvoker(Action<InvokeCommand> sendInvoker)
                {
                    _wrapped.GetNavigationCommandInvoker(sendInvoker);
                }

                public void SearchForHandlerThatRunsYou(InvokeCommand runCommand)
                {
                    _wrapped.SearchForHandlerThatRunsYou(runCommand);
                }

                public void SearchForHandlerThatRuns(object thisTask, InvokeCommand andRunThisWithTheAppropriateCommand)
                {
                    _wrapped.SearchForHandlerThatRuns(thisTask, andRunThisWithTheAppropriateCommand);
                }

                public void MakeYourFormParentOf(Action<Form> me, Action delegateUpCallStack)
                {
                    delegateUpCallStack();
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
                    return true;
                }

                public void AddTaskTo(TaskCollection collection)
                {
                    _wrapped.AddTaskTo(collection);
                }

                public void SendMessageHandler(Action<WindowsMessageLoop.MessageHandler> toMe)
                {
                    _wrapped.SendMessageHandler(toMe);
                }

                public void RunActionWhichMayCauseNavigationAwayFromYou(Action action)
                {
                    _wrapped.RunActionWhichMayCauseNavigationAwayFromYou(action);
                }

                public void ForTestingOnlyWrapEventProcessing(Action action)
                {
                    _wrapped.ForTestingOnlyWrapEventProcessing(action);
                }

                public bool IsRunning()
                {
                    return _wrapped.IsRunning();
                }

                public void EndEditingDueToChangingFocus(ControlBase controlWhichMayRequireFocus, Action andDo)
                {
                    _wrapped.EndEditingDueToChangingFocus(controlWhichMayRequireFocus, andDo);
                }

                public bool IgnoreRootContextInFormNavigation()
                {
                    return _wrapped.IgnoreRootContextInFormNavigation();
                }

                public void RollbackHappened()
                {
                    _wrapped.RollbackHappened();
                }

                public void RefreshSubForm(Func<IControl, bool> isThisTheSubformToRefresh, Action noSubformToRefresh)
                {
                    noSubformToRefresh();
                }

                public void NavigationIdle()
                {
                    _wrapped.NavigationIdle();
                }

                public void RecoverFromRowLevelExceptionWithoutRollback()
                {
                    _wrapped.RecoverFromRowLevelExceptionWithoutRollback();
                }

                public bool UseChildTransaction()
                {
                    return _wrapped.UseChildTransaction();
                }

                public ContextNode GetContextNodeBasedOn(ContextNode newNode)
                {
                    return newNode;
                }

                public bool CloseWhen(HostedItem thisItemCloses)
                {
                    return _wrapped.CloseWhen(thisItemCloses);
                }

                public bool CloseDueToStartingOf(HostedItem hostedItem)
                {
                    return _wrapped.CloseDueToStartingOf(hostedItem);
                }

                public bool KeepQueuedCommandsEvenIfCallStackCollapsed()
                {
                    return true;
                }

                public void ReachedByNavigation()
                {
                    _wrapped.ReachedByNavigation();
                }

                public void AddStateTo(Action<SavedState> add)
                {
                    _wrapped.AddStateTo(add);
                }

                public void EventProcessingCompleted()
                {
                    _wrapped.EventProcessingCompleted();
                }

                public void RunOnTask(Action<Task> runThis)
                {
                    _wrapped.RunOnTask(runThis);
                }
            }

            public void LoadTask(LoadTask load)
            {
                if (_app._activated)
                {
                    _cmd();
                    return;
                }
                _app.LoadModule(
                    () =>
                    {
                        load(tools =>
                                 {
                                     tools.InitRow(DummyDataProviderRow.Instance, new myRowInitHelper());
                                     _cmd();
                                 }, false);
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

                public bool DoInitAndReturnTrueToContinue(DataProviderRow row, InitRowAndReturnIfMatchesFilter initRowAndReturnIfMatchesFilter)
                {
                    return initRowAndReturnIfMatchesFilter(row, true, false);
                }

                public void CleanUp(Action initCleanup)
                {
                }
            }

            public void RunTaskSection(Action andDo)
            {
                if (_asReference)
                    _app.ActivateAsAComponentOfAnApplication(andDo);
                else andDo();
            }

            public void RunTaskEnd(Action end, Action<Action> waitForOwnedContexts)
            {
                if (_asReference || Context.Current.ActiveTasks.Count == 1) end();
                else _app._disploseGlobalHandler.Add(end);
            }

            public void DisconnectColumnsFromTask(IEnumerable<Action> disconnectColumnsFromTask)
            {
           

            }
        }

        void LoadModule(Action andDo)
        {
            if (_activated) return;

            var _loadedComonents = new List<ModuleController>();
            Action<int> loadComponent = (referenceIndex) => { };
            loadComponent =
                (referenceIndex) =>
                {
                    if (_referencedModule.Count > referenceIndex)
                    {
                        var c = _referencedModule[referenceIndex];
                        Action loadNext = () => loadComponent(++referenceIndex);
                        if (!_loadedComonents.Contains(c))
                        {
                            _loadedComonents.Add(c);
                            c.ActivateAsReference(() => loadNext());
                        }
                        else
                            loadNext();
                    }
                    else
                    {
                        _activated = true;
                        andDo();
                    }
                };
            _task.AddToGlobalHandlers();
            try
            {
                loadComponent(0);
            }
            finally
            {
                _task.RemoveFromGlobalHandlers();
            }
        }

        public void Run()
        {
            LoadModule(() => { _task.RunApplication(this); });
        }

        internal Action _andWhat = delegate { };




        [Doc.Invoke]
        public void Raise(Command command, params object[] untypedArgs)
        {
            _task.Raise(command, untypedArgs);
        }


        public void Raise(Keys keyCombination, params object[] untypedArgs)
        {
            _task.Raise(keyCombination, untypedArgs);
        }


        public void Invoke(string customCommandKey, params object[] untypedArgs)
        {
            _task.Invoke(customCommandKey, untypedArgs);
        }
      
        public void Invoke(Command command, params object[] untypedArgs)
        {
            _task.Invoke(command, untypedArgs);
        }

        public void Invoke(System.Windows.Forms.Keys keyCombination, params object[] untypedArgs)
        {
            _task.Invoke(keyCombination, untypedArgs);
        }
        public void Invoke(CommandWithArgs command)
        {
            _task.Invoke(command._trigger, command._args);
        }
        public void Raise(CommandWithArgs command)
        {
            _task.Raise(command._trigger, command._args);
        }

        public void Raise(string customCommandKey, params object[] untypedArgs)
        {
            _task.Raise(customCommandKey, untypedArgs);
        }
        public void Raise<T>(Command command, ArrayColumn<T> untypedArgs)
        {
            _task.Raise(command, untypedArgs);
        }


        public void Raise<T>(Keys keyCombination, ArrayColumn<T> untypedArgs)
        {
            _task.Raise(keyCombination, untypedArgs);
        }


        public void Invoke<T>(string customCommandKey, ArrayColumn<T> untypedArgs)
        {
            _task.Invoke(customCommandKey, untypedArgs);
        }

        public void Invoke<T>(Command command, ArrayColumn<T> untypedArgs)
        {
            _task.Invoke(command, untypedArgs);
        }

        public void Invoke<T>(System.Windows.Forms.Keys keyCombination, ArrayColumn<T> untypedArgs)
        {
            _task.Invoke(keyCombination, untypedArgs);
        }

        public void Raise<T>(string customCommandKey, ArrayColumn<T> untypedArgs)
        {
            _task.Raise(customCommandKey, untypedArgs);
        }
        public void Invoke(Action action)
        {
            _task.Invoke(action);
        }
        public HandlerCollection Handlers
        {
            get { return _task.Handlers; }
        }

        /// <summary>
        /// The <returnType/> that will be displayed when this <This/> is activated.
        /// </summary>
        public Form View
        {
            get { return _task.View; }
            set { _task.SetForm(value, () => { }); }
        }

        [Doc.PropertyDocumentation]
        public string Title
        {
            get { return _task.Title; }
            set { _task.Title = value; }
        }
        [Doc.ShowView]
        public bool ShowView
        {
            set { _task.ShowForm = value; }
            get { return _task.ShowForm; }
        }

        [Doc.Columns]
        public ColumnCollection Columns
        {
            get { return _task.Columns; }
        }
        [Doc.EndEvent]
        public event Action End
        {
            add { _task.End += value; }
            remove { _task.End -= value; }
        }
        [Doc.StartEvent]
        public event Action Start { add { _task.Start += value; } remove { _task.Start -= value; } }

        public event Action<Command> ProcessingCommand { add { _task.ProcessingCommand += value; } remove { _task.ProcessingCommand -= value; } }
        [Doc.LoadEvent(true)]
        public event Action Load
        {
            add { _task.Load += value; }
            remove { _task.Load -= value; }
        }

        public EntityCollection Entities { get { return _task.Entities; } }
        internal Task GetTask()
        {
            return _task;
        }

        [Doc.PreviewDatabaseError]
        public event DatabaseErrorEventHandler PreviewDatabaseError
        {
            add { _task.PreviewDatabaseError += value; }
            remove { _task.PreviewDatabaseError -= value; }
        }
        [Doc.DataBaseErrorOccurred]
        public event DatabaseErrorEventHandler DatabaseErrorOccurred
        {
            add { _task.DatabaseErrorOccurred += value; }
            remove { _task.DatabaseErrorOccurred -= value; }
        }
        [Doc.Relations]
        public RelationCollection Relations
        {
            get { return _task.Relations; }
        }

        Activities ITask.Activity
        {
            get { return Activities.Update; }
        }

        bool ITask.InTransaction
        {
            get { return false; }
        }
        LockingStrategy ITask.RowLocking
        {
            get { return LockingStrategy.None; }
        }

        public Command CurrentHandledCommand
        {
            get { return null; }
        }

        public string CurrentHandledKey
        {
            get { return null; }
        }

        public ControlBase CurrentHandledControl
        {
            get { return null; }
        }

        List<Action> _disploseGlobalHandler = new List<Action>();
        internal void DisposeGlobalHandler()
        {
            while (_disploseGlobalHandler.Count > 0)
            {
                var x = _disploseGlobalHandler.ToArray();
                _disploseGlobalHandler.Clear();
                Array.ForEach(x, action => action());
            }
        }

        public void RunAction(Action action)
        {
            Context.Current.RunActionWithModuleController(this, action);
        }

        public class AdvancedSettings : Task.TaskSettings
        {
            bool Task.TaskSettings.UseChildOpenTransaction { get { return false; } }

            bool Task.TaskSettings.SuppressRowLockingInBrowseActivity { get { return false; } }
            bool Task.TaskSettings.ShowEmptyRowValuesWhenNoRows { get { return false; } }

            public bool ParentViewAccordingToHandlerContext { get; set; }

            public bool ProcessExpressionCommandHandlersInOrderWithOtherHandlers { get; set; }

            bool Task.TaskSettings.ConditionalTransaction { get { return false; } }

            public bool AccumulateChangeEventOnReevaluation { get; set; }

            public bool BindValuesInActiveControllerContext { get; set; }

            RowsProgressHandler Task.TaskSettings.GetSorting()
            {
                return null;
            }
        }
    }
}

