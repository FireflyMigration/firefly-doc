using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Web;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.DataAccess;
using Firefly.Box.DataAccess.Transactions;
using Firefly.Box.Engine;
using Firefly.Box.Testing;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using Microsoft.Win32.SafeHandles;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.UI;
using ControlStyles = System.Windows.Forms.ControlStyles;
using Form = Firefly.Box.UI.Form;

namespace Firefly.Box.Advanced
{
    /// <summary>
    /// Represents a collection of tasks.
    /// </summary>
    /// <remarks>
    /// used in <see cref="TaskContext123"/>.<see cref="TaskContext123.ActiveTasks"/>
    /// </remarks>

    [DebuggerDisplay("Count = {Count}")]
    [DebuggerTypeProxy(typeof(myDebug))]
    public class TaskCollection : IEnumerable<ITask>
    {
        CallStackClass _parent;

        internal TaskCollection(ITaskInCallStack lastTask)
        {
            lastTask.Populate(this);
        }


        class myDebug
        {
            TaskCollection _parent;

            public myDebug(TaskCollection parent)
            {
                _parent = parent;
            }
            [DebuggerBrowsable(DebuggerBrowsableState.RootHidden)]
            [Obfuscation]
            public ITask[] Items
            {
                get { return _parent._list.ToArray(); }
            }
        }
        List<ITask> _list = new List<ITask>();
        /// <summary>
        /// Returns the number of tasks
        /// </summary>    
        [Obfuscation]
        public int Count
        {
            get { return _list.Count; }
        }
        /// <summary>
        /// Returns the <see cref="ITask"/> at the specified <paramref name="index"/>
        /// </summary>
        /// <param name="index">The index of the <see cref="ITask"/> to be returned</param>
        /// <returns>The <see cref="ITask"/> that matches the <paramref name="index"/></returns>
        public ITask this[int index]
        {
            get { return _list[index]; }
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return _list.GetEnumerator();
        }

        internal void Add(ITask task)
        {
            _list.Add(task);
        }

        public IEnumerator<ITask> GetEnumerator()
        {
            return _list.GetEnumerator();
        }
    }
}

namespace WizardOfOz.Witch.Engine
{
    interface RunnedTasksCollector
    {
        void RegisterRunnedTask(HostedItem task);
    }

    interface NavigationTarget
    {
        bool Matches(UserFlowConditionalItem flowConditionalItem);
        void UnableToReach();
        void WrapRunnedTask(Action runTask);
    }

    delegate void RunTask(TaskRunContext context);

    class CallStackClass : HostEnvironment
    {
        ITaskInCallStack _currentTask;
        ITaskInCallStack _runningTask;
        readonly List<ModuleController> _loadedModules = new List<ModuleController>();
        bool _inFloatingState = false;

        MainThread _mainThread;

        class MainThread
        {
            MultiThreadedMessageLoop _mLoop;

            System.Windows.Forms.Form _mdiContainer = null;
            bool _inModalState = false;

            CallStackClass _myContext;
            WindowsMessageLoop.MessageLoop _baseMessageLoop = new WindowsMessageLoop.WindowsEvilMessageLoop();
            WeakReference _openFormOnThread;

            public MainThread(CallStackClass myContext)
            {
                _myContext = myContext;
                var threadId = System.Threading.Thread.CurrentThread.ManagedThreadId;
                _mLoop = new MultiThreadedMessageLoop(_myContext, (howToProcessIt, waitMS, addWaitHandles) =>
                    _baseMessageLoop.ProcessNextMessage(x => { howToProcessIt(new myMessage(x, myContext)); }, waitMS, addWaitHandles), () => System.Threading.Thread.CurrentThread.ManagedThreadId == threadId);
            }

            void _InvokeOnUIThread(Action command, object context)
            {
                _mLoop.InvokeOnUIThread(command, context);
            }

            class myMessage : WindowsMessageLoop.Message
            {
                WindowsMessageLoop.Message _wrapped;
                object _context;

                public myMessage(WindowsMessageLoop.Message wrapped, object mainContext)
                {
                    _wrapped = wrapped;
                    _context = mainContext;
                }

                public void DispatchMessage(WindowsMessageLoop.MessageHandler messageHandler, Action<Action, object> doOnUiThread)
                {
                    _wrapped.DispatchMessage(messageHandler, doOnUiThread);
                }

                public object GetContext()
                {
                    return _wrapped.GetContext() ?? _context;
                }
            }

            internal void RunMDIForTests(System.Windows.Forms.Form mdi, Action runMe)
            {
                _mdiContainer = mdi;
                try
                {
                    runMe();
                }
                finally
                {
                    _mdiContainer = null;
                }
            }

            public WindowsMessageLoop.MessageLoop GetMessageLoopFor(object context)
            {
                if (context == _myContext)
                    return new UIMessageLoop(this);

                return new SonThreadMessageLoop(this, context);
            }

            public void RegisterMockMessageLoopCommand(DispatchMessage command, object callStackClass)
            {
                var mockLoop = _baseMessageLoop as MockMessageLoopWithQueue;
                if (mockLoop == null)
                {
                    mockLoop = new MockMessageLoopWithQueue();
                    _baseMessageLoop = mockLoop;
                }
                mockLoop.AddMessage(command, callStackClass);
            }

            class UIMessageLoop : WindowsMessageLoop.MessageLoop
            {
                MainThread _parent;

                public UIMessageLoop(MainThread parent)
                {
                    _parent = parent;
                }

                public void ProcessNextMessage(Action<WindowsMessageLoop.Message> howToProcessIt, int waitMS, Action<Action<IntPtr>> addWaitHandles)
                {
                    _parent._mLoop.ProcessNextUIThreadMessage(howToProcessIt, waitMS);
                }

                public void UpdateAllWindows()
                {
                    _parent._mLoop.ProcessInvokeOnUIThread();
                    _parent._baseMessageLoop.UpdateAllWindows();
                }

                public void WrapRunFirstMessageLoop(Action run)
                {
                    throw new NotImplementedException();
                }
            }
            class SonThreadMessageLoop : WindowsMessageLoop.MessageLoop
            {
                MainThread _parent;
                object _context;

                public SonThreadMessageLoop(MainThread parent, object context)
                {
                    _parent = parent;
                    _context = context;
                }

                public void ProcessNextMessage(Action<WindowsMessageLoop.Message> howToProcessIt, int waitMS, Action<Action<IntPtr>> addWaitHandles)
                {
                    _parent._mLoop.ProcessSonThreadMessage(_context, howToProcessIt, waitMS);
                }

                public void UpdateAllWindows()
                {
                    _parent._InvokeOnUIThread(() => _parent._baseMessageLoop.UpdateAllWindows(), _context);
                }

                public void WrapRunFirstMessageLoop(Action run)
                {
                    throw new NotImplementedException();
                }
            }

            class myTarget : IWindowTarget
            {
                IWindowTarget _target;

                public myTarget(IWindowTarget target)
                {
                    _target = target;
                }

                public void OnHandleChange(IntPtr newHandle)
                {
                    _target.OnHandleChange(newHandle);
                }

                public void OnMessage(ref Message m)
                {
                    if (m.Msg == 61) return;
                    _target.OnMessage(ref m);
                }
            }

            internal void RunAsMDI(System.Windows.Forms.Form mdi, Action what)
            {
                _mdiContainer = mdi;
                _openFormOnThread = new WeakReference(mdi);

                _mdiContainer.FormClosing +=
                    ((sender, e) => Context.Current.CallStack._currentTask.UserTriedToCloseContainer(() => e.Cancel = true));

                _mdiContainer.Activated +=
                    (o, args) =>
                    {
                        var x = _mdiContainer.ActiveMdiChild as Form;
                        if (x != null) x._Activated();
                    };

                _mdiContainer.Show();

                if (!Form.AccessibilityEnabled)
                {
                    foreach (Control control in _mdiContainer.Controls)
                    {
                        if (control is MdiClient)
                            control.WindowTarget = new myTarget(control.WindowTarget);
                    }
                }

                var ac = new ApplicationContext();
                Action a = delegate
                    {
                        try
                        {
                            what();
                        }
                        finally
                        {
                            _mdiContainer.Close();
                            _mdiContainer = null;
                            ac.ExitThread();
                        }
                    };
                _mdiContainer.BeginInvoke(a);
                Application.Run(ac);
            }

            void BeginModalLoop()
            {
                typeof(System.Windows.Forms.Application).InvokeMember("BeginModalMessageLoop",
                    BindingFlags.NonPublic | BindingFlags.InvokeMethod | BindingFlags.Static, null, null, new object[] { });
            }

            void EndModalLoop()
            {
                typeof(System.Windows.Forms.Application).InvokeMember("EndModalMessageLoop",
                    BindingFlags.NonPublic | BindingFlags.InvokeMethod | BindingFlags.Static, null, null, new object[] { });
            }

            public delegate void RunBeforeDeactivatingForm(Action forceFormClosing);
            public void AddChildForm(Form form, System.Windows.Forms.Form topMostForm, System.Windows.Forms.Form ownerForTopLevelForm, bool dock, bool floatingWindow, bool modal, bool forceTopLevel, Action<RunBeforeDeactivatingForm> addToRunBeforeDeactivatingForm)
            {
                if (_openFormOnThread == null ||
                    !_openFormOnThread.IsAlive || ((Control)_openFormOnThread.Target).IsDisposed)
                    _openFormOnThread = new WeakReference(form);

                if (modal && !_inModalState)
                {
                    _inModalState = true;
                    addToRunBeforeDeactivatingForm(
                        delegate
                        {
                            _inModalState = false;
                        });
                }

                if (dock && topMostForm != null && topMostForm != _mdiContainer)
                {
                    form.DockWithinNonMDIForm(topMostForm);
                }
                else if (_inModalState || floatingWindow || forceTopLevel)
                {
                    topMostForm = topMostForm ?? _mdiContainer;
                    if (form.ContextMenuStrip == null && topMostForm != null)
                        form.ContextMenuStrip = topMostForm.ContextMenuStrip;

                    if (_inModalState)
                        form.BeginModalLoop(
                            () =>
                            {
                                addToRunBeforeDeactivatingForm(
                                    forceFormClosing =>
                                    {
                                        EndModalLoop();
                                        forceFormClosing();
                                    });
                                BeginModalLoop();
                            });

                    if (forceTopLevel)
                        form.ShowInTaskbar = true;
                    else if (form.Parent == null)
                        form.Owner = ownerForTopLevelForm ?? topMostForm;
                }
                else if (_mdiContainer != null)
                {
                    form.MdiParent = _mdiContainer;
                    if (dock)
                        form.Dock = System.Windows.Forms.DockStyle.Fill;
                }
                else if (form.TopLevel && topMostForm == null)
                    form.ShowInTaskbar = true;
            }

            public void BeginInvokeOnLogicThreadThroughUIThread(Action action, object context, Action failed)
            {
                Action a =
                    () =>
                    {
                        try
                        {
                            InvokeOnLogicThread(() =>
                          Context.Current.CallStack._eventQue.EnqueueUnclearableCommand(handler => action()), context);
                        }
                        catch
                        {
                            failed();
                        }
                    };
                var f = _openFormOnThread == null ? (Control)null :
                    _openFormOnThread.Target as System.Windows.Forms.Control;
                if (f != null && f.IsHandleCreated)
                    f.BeginInvoke(a);
                else
                    failed();
            }


            public bool ShouldKeyBeProcessed(Control activeControl)
            {
                if (activeControl == _mdiContainer ||
                    (activeControl is MdiClient && activeControl.FindForm() == _mdiContainer)) return true;
                return false;
            }


            public FormForTask GetFormForTask(FormForTask form, object context)
            {
                if (_myContext == context || form is myFormForTask)
                    return form;

                return new myFormForTask(form, x => _InvokeOnUIThread(x, context));
            }
            class myFormForTask : FormForTask
            {
                FormForTask _form;
                Action<Action> _invokeOnUIThread;

                public myFormForTask(FormForTask form, Action<Action> invokeOnUiThread)
                {
                    _form = form;
                    _invokeOnUIThread = invokeOnUiThread;
                }

                public void Load(TaskForForm task, RecomputeManager recomputeManager, SubFormRunningState subFormRunningState)
                {
                    _form.Load(task, recomputeManager, subFormRunningState);
                }

                public bool Deactivate(bool close)
                {
                    var result = false;
                    _invokeOnUIThread(() => result = _form.Deactivate(close));
                    return result;

                }

                public void MakeParentOf(Action<Form> me, Action delegateUpCallStack)
                {
                    _invokeOnUIThread(() => _form.MakeParentOf(me, delegateUpCallStack));
                }

                public void AddActionsTo(EventHandlerBuilder handler)
                {
                    _form.AddActionsTo(handler);
                }

                public void Display(FormContainer formContainer, FormsManager formsManager)
                {
                    _invokeOnUIThread(() => _form.Display(formContainer, formsManager));
                }

                public void SetParent(Form parent, bool lockParent)
                {
                    _invokeOnUIThread(() => _form.SetParent(parent, lockParent));
                }

                public IControl GetCurrentControl()
                {
                    return _form.GetCurrentControl();
                }

                public void RemoveDisplayedDataFromControls(bool entityColumnsOnly = false)
                {
                    _invokeOnUIThread(() => _form.RemoveDisplayedDataFromControls(entityColumnsOnly));
                }

                public void UserAskedToPutString(string stringToPut, Action defaultAction)
                {
                    _form.UserAskedToPutString(stringToPut, defaultAction);
                }

                public void HandleKey(Keys keyData, Action dispatchToWindows, LetFrameworkHandleKey letFrameworkHandle)
                {
                    _invokeOnUIThread(() => _form.HandleKey(keyData, dispatchToWindows, letFrameworkHandle));
                }

                public void CheckKeyContext(KeyContextResult result)
                {
                    _invokeOnUIThread(() => _form.CheckKeyContext(result));
                }

                public void Reactivate(Action activateFormInParentTask)
                {
                    _form.Reactivate(activateFormInParentTask);
                }

                public void DoOnColumns(Action<ColumnBase> selectColumn)
                {
                    _form.DoOnColumns(selectColumn);
                }

                public void DisplaySubForms(RecomputeManager recomputeManager, bool refresh)
                {
                    _form.DisplaySubForms(recomputeManager, refresh);
                }

                public void InitializeAsSubForm(SubForm subFormControl)
                {
                    _invokeOnUIThread(() => _form.InitializeAsSubForm(subFormControl));
                }

                public Form GetForm()
                {
                    return _form.GetForm();
                }

                public void HandleDoubleClick(Control controlClicked, Point location, Action dispatchToWindows)
                {
                    _form.HandleDoubleClick(controlClicked, location, dispatchToWindows);
                }

                public void RefreshListSources()
                {
                    _form.RefreshListSources();
                }

                public bool ParkedControlIs(ControlBase controlBase)
                {
                    return _form.ParkedControlIs(controlBase);
                }

                public void BlockUIChangesWhile(Action runningThis)
                {
                    _form.BlockUIChangesWhile(runningThis);
                }

                public void PaintImmediate()
                {
                    _invokeOnUIThread(() => _form.PaintImmediate());
                }

                public void HandleMouseDown(Control controlClicked, bool leftButtonWasUsed, Point location, Action dispatchToWindows, Action sendMouseUp)
                {
                    _form.HandleMouseDown(controlClicked, leftButtonWasUsed, location, dispatchToWindows, sendMouseUp);
                }

                public void EndEditingDueToChangingFocus(ControlBase controlWhichMayRequireFocus, Action andDo)
                {
                    _form.EndEditingDueToChangingFocus(controlWhichMayRequireFocus, andDo);
                }

                public void SendKeys(Keys keys, Action sendToContainer)
                {
                    _invokeOnUIThread(() => _form.SendKeys(keys, sendToContainer));
                }

                public void ShowOrHide(bool show, Action showAction)
                {
                    _invokeOnUIThread(() => _form.ShowOrHide(show, showAction));
                }

                public void CloseSemiModal(Action close, bool closingAll)
                {
                    _form.CloseSemiModal(close, closingAll);
                }

                public void RefreshSubForm(Func<IControl, bool> isThisTheSubformToRefresh, Action noSubformToRefresh)
                {
                    _form.RefreshSubForm(isThisTheSubformToRefresh, noSubformToRefresh);
                }

                public void HandleChar(char c, Action dispatchToWindows)
                {
                    _form.HandleChar(c, dispatchToWindows);
                }

                public void BeforeBindingFormToTask()
                {
                    _invokeOnUIThread(() => _form.BeforeBindingFormToTask());
                }

                public void Activate(Action activateFormInParent)
                {
                    _form.Activate(activateFormInParent);
                }

                public void AlwaysForcePaintWhileBusyProcessing(Action paint)
                {
                    _form.AlwaysForcePaintWhileBusyProcessing(paint);
                }

                public void ClearDefaultDataFromControls()
                {
                    _form.ClearDefaultDataFromControls();
                }

                public void NotifySubformsOfActivitySwitch()
                {
                    _form.NotifySubformsOfActivitySwitch();
                }

                public void ForceRefreshOfSubformsOnDoCompute()
                {
                    _form.ForceRefreshOfSubformsOnDoCompute();
                }

                public void NotifySubformsOfEnteringRow()
                {
                    _form.NotifySubformsOfEnteringRow();
                }

                public void HandleLeftMouseUp(Control controlClicked)
                {
                    _form.HandleLeftMouseUp(controlClicked);
                }
            }

            public void AddContext(CallStackClass callStackClass)
            {
                _mLoop.AddContext(callStackClass);
            }

            public void RemoveContext(CallStackClass callStackClass)
            {
                _mLoop.RemoveContext(callStackClass);
            }

            public void InvokeOnUIThread(Action command, object context)
            {
                _InvokeOnUIThread(command, context);
            }

            public void InvokeOnLogicThread(Action action, object context)
            {
                _mLoop.InvokeOnNonUIThread(action, context);
            }

            public void SendKeys(Keys keys)
            {
                var f = _myContext._currentTask.GetTopMostForm() ?? _mdiContainer;
                if (f == null) return;

                _myContext.UICommands.AddCommandForResume(
                    () =>
                    {
                        if (f.IsDisposed || !f.IsHandleCreated) return;
                        var m = new Message() { HWnd = f.ActiveControl != null && f.ActiveControl.IsHandleCreated ? f.ActiveControl.Handle : f.Handle, Msg = 256, WParam = (IntPtr)keys };
                        f.PreProcessControlMessage(ref m);
                    });
            }

            public void RequestReactivation(Form form, Action reactivate)
            {
                if (_mdiContainer == null || form.MdiParent != _mdiContainer)
                {
                    reactivate();
                    return;
                }
                foreach (var control in _mdiContainer.Controls)
                {
                    var mdiClient = control as MdiClient;
                    if (mdiClient != null)
                    {
                        foreach (var c in mdiClient.Controls)
                        {
                            var ff = c as Form;
                            if (ff == form)
                            {
                                reactivate();
                                return;
                            }
                            if (ff != null && ff.GetContext() != form.GetContext())
                            {
                                ff.GetInternalForm().ReturnFocusToActiveForm();
                                return;
                            }
                        }
                        break;
                    }
                }
                reactivate();
            }

            internal bool IsMdiContainer(System.Windows.Forms.Form f)
            {
                return f == _mdiContainer;
            }

            bool _inMessageLoop;
            internal void WrapRunMessageLoop(Action run)
            {
                if (_inMessageLoop)
                {
                    run();
                    return;
                }
                _inMessageLoop = true;
                try
                {
                    _baseMessageLoop.WrapRunFirstMessageLoop(run);
                }
                finally
                {
                    _inMessageLoop = false;
                }
            }
        }

        internal void RunExpressionCommands()
        {
            _currentTask.ProcessTimerAndExpressionEvents(true);
        }

        internal void CloseAllTasks()
        {
            DoExitApplication(() => { });
        }

        internal bool IsMdiContainer(System.Windows.Forms.Form f)
        {
            return _mainThread.IsMdiContainer(f);
        }

        internal void DoOnParentEventManagers(Action<ParentEventManagers> doThis)
        {
            doThis(new myParentEventManagers(_eventsCallStack));
        }

        internal void DiscardPendingCommandsIfOnUIThread(HostEnvironment host)
        {
            if (_isUIThread)
                host.ClearEvents();
        }

        void DoExitApplication(Action andDo)
        {
            _currentTask.Close(() => _eventQue.EnqueueNavigationCommand(delegate { _currentTask.DoExitApplication(andDo); }));
        }

        bool _isUIThread = true;

        internal void RunMDIForTests(System.Windows.Forms.Form mdi, Action runMe)
        {
            _mainThread.RunMDIForTests(mdi, runMe);
        }

        internal void RunAsMDI(System.Windows.Forms.Form mdi, Action what)
        {
            if (!_isUIThread)
            {
                what();
                return;
            }

            _mainThread.RunAsMDI(mdi,
                () =>
                {
                    what();
                    WaitForOwnedContexts();
                });
            HandleUIException();
        }

        void WaitForOwnedContexts()
        {
            while (_ownedContexts.Count > 0)
                Suspend(1000, false);
        }

        void HostEnvironment.WaitForOwnedContexts(Action andDo)
        {
            WaitForOwnedContexts();
            andDo();
        }

        public static CallStackClass Create(Context owner)
        {
            return new CallStackClass(owner);
        }

        Context _owner;
        CallStackClass(Context owner)
        {
            _owner = owner;
            _eventQue = new myEventQueue(() => _currentHandledKey = "");
            _currentTask = new NullTaskInCallStack(this);
            _runningTask = _currentTask;
            _rootContextTreeNode = new ContextTreeNode(new DummyHostedItem(), this, null);
            _currentContextTreeNode = _rootContextTreeNode;
            _eventsCallStackStack.Push(new Stack<Task>());

            _mainThread = new MainThread(this);
            _messageLoop = _mainThread.GetMessageLoopFor(this);
            try
            {
                new AspNetHostingPermission(AspNetHostingPermissionLevel.High).Demand();
                SetupApplicationEvents();
            }
            catch
            {
            }


        }

        void SetupApplicationEvents()// please do not inline for hosting permission level.
        {
            Application.ThreadException += ApplicationOnThreadException;
            System.Windows.Forms.Application.EnterThreadModal += EnterThreadModal;
        }

        void ApplicationOnThreadException(object sender, ThreadExceptionEventArgs threadExceptionEventArgs)
        {
            _uiException = threadExceptionEventArgs.Exception;
        }
        static void EnterThreadModal(object sender, EventArgs e)
        {
            Context.Current.UICommands.Flush(true);
        }



        public void OnResume()
        {
            if (_lastActiveTask == _currentTask) return;
            if (_lastActiveTask != null) _lastActiveTask.Deactivated();
            if (_currentTask != null) _currentTask.Activate();
            _lastActiveTask = _currentTask;
        }

        private void RunTask(HostedItem task, bool isApplication, RunTask commandToExecute)
        {
            ITaskInCallStack parentTask = _currentTask;
            var oldRunningTask = _runningTask;
            var oldNode = _currentContextTreeNode;
            var result = new TaskInCallStack(task, isApplication, parentTask, oldRunningTask, this, new myParentEventManagers(_eventsCallStack));
            result.AddToContextTreeNode(
                delegate
                {
                    _currentContextTreeNode = _currentContextTreeNode.AddChild(task);
                });
            var ctn = _currentContextTreeNode;
            Action<bool> setAsCurrentContext =
                forContextUser =>
                {
                    _currentTask = result;
                    _currentContextTreeNode = ctn;
                };
            result.RunThisToSetYourselfAsTheCurrentContext(setAsCurrentContext);
            result.RunThisToSetYourselfAsTheCurrentParentViewContext(
                () =>
                {
                    _currentContextTreeNode = ctn;
                });

            oldRunningTask.RestoreCommandsEnabledState();
            setAsCurrentContext(false);
            _runningTask = result;
            try
            {
                commandToExecute(_isUIThread ? (TaskRunContext)result : new TaskRunContextNoUIWrapper(result));
                if (parentTask == null && InTransaction)
                {
                    throw new Error.DidNotAnticipateThis();
                }
            }
            catch (Exception x)
            {
                _uiException = null;
                throw;
            }
            finally
            {
                _runningTask = oldRunningTask;
                _currentTask.RemoveFromContextTree(
                    onlyIfHasNoChildItems =>
                    {
                        if (!onlyIfHasNoChildItems || _currentContextTreeNode.HasNoChildItems())
                            oldNode.RemoveChild(_currentContextTreeNode);
                    });
                _currentContextTreeNode = oldNode;
                if (_currentTask != result)
                    throw new Error.DidNotAnticipateThis();
                _currentTask.RestoreCommandsEnabledState();
                oldRunningTask.SetCommandsEnabledState();
                parentTask.MakeYourselfTheCurrentContext(false, task.KeepQueuedCommandsEvenIfCallStackCollapsed());
            }
        }

        class myParentEventManagers : ParentEventManagers
        {
            Task[] _parentEventManagers;
            public myParentEventManagers(Stack<Task> eventsCallStack)
            {
                _parentEventManagers = eventsCallStack.ToArray();
            }
            public bool Empty
            {
                get { return _parentEventManagers.Length == 0; }
            }

            public void ForEach(Action<Task> runOnEventManager)
            {
                for (int i = 0; i < _parentEventManagers.Length; i++)
                    runOnEventManager(_parentEventManagers[i]);
            }

            public bool BottomEventManagerIs(Task task)
            {
                return _parentEventManagers.Length > 0 && _parentEventManagers[_parentEventManagers.Length - 1] == task;
            }
        }

        ContextTreeNode _rootContextTreeNode;


        ContextTreeNode _currentContextTreeNode;
        class ContextTreeNode : ContextNode
        {
            HostedItem _item;

            System.Collections.Generic.List<ContextTreeNode> _childNodes =
                new List<ContextTreeNode>();

            CallStackClass _parent;
            public ContextTreeNode(HostedItem item, CallStackClass parent, ContextTreeNode parentNode)
            {
                _item = item;
                _parent = parent;
                _parentNode = parentNode;
            }

            public ContextTreeNode AddChild(HostedItem hostedItem)
            {
                foreach (ContextTreeNode childNode in _childNodes)
                {
                    if (childNode._item == hostedItem) return childNode;
                }
                ContextTreeNode newNode = new ContextTreeNode(hostedItem, _parent, this);
                newNode = (ContextTreeNode)hostedItem.GetContextNodeBasedOn(newNode);

                _childNodes.Add(newNode);

                return newNode;
            }

            void CloseChildrenDueToStartingOf(HostedItem hostedItem, int onlyCloseChildrenAtThisLevelBelowYou)
            {
                if (_parentNode != null)
                    _parentNode.CloseChildrenDueToStartingOf(hostedItem, onlyCloseChildrenAtThisLevelBelowYou + 1);
                else
                    CloseChildrenDueToStartingOfBranchRecursion(hostedItem, onlyCloseChildrenAtThisLevelBelowYou);
            }

            void CloseChildrenDueToStartingOfBranchRecursion(HostedItem hostedItem, int onlyCloseChildrenAtThisLevelBelowYou)
            {
                if (onlyCloseChildrenAtThisLevelBelowYou == 1)
                {
                    _childNodes.RemoveAll(
                        node =>
                        {
                            if (node._item.CloseDueToStartingOf(hostedItem))
                            {
                                node.CloseAndCloseChildren();
                                return true;
                            }
                            return false;
                        });
                }
                else
                {
                    foreach (var childNode in _childNodes)
                        childNode.CloseChildrenDueToStartingOfBranchRecursion(hostedItem, onlyCloseChildrenAtThisLevelBelowYou - 1);
                }
            }

            delegate void EnqueueGoToCommand(ContextTreeNode abortIfCurrentContextTreeNodeIsThis, bool goingIntoHandler);

            public void GoTo(HostedItem item, Action<GoToControl> andDo, AllowUserToHandleEventBefore allowUserToHandleEventBefore, ControlBase controlWhichMayRequireFocus)
            {
                EnqueueGoToCommand enqueueGoToCommand = delegate { };
                enqueueGoToCommand =
                    delegate (ContextTreeNode abortIfCurrentContextTreeNodeIsThis, bool goingIntoHandler)
                    {
                        _parent._eventQue.EnqueueNavigationCommand(
                            delegate (EventHandler eventHandler)
                            {
                                eventHandler.ProcessNavigationCommand(
                                    () =>
                                    {
                                        Action gotoAction =
                                            () =>
                                            {
                                                _parent._currentContextTreeNode._item.EndEditingDueToChangingFocus(controlWhichMayRequireFocus,
                                                    () => _parent._currentContextTreeNode.PrivateGoTo(item, andDo, enqueueGoToCommand, abortIfCurrentContextTreeNodeIsThis, goingIntoHandler));
                                            };
                                        allowUserToHandleEventBefore(_parent._currentContextTreeNode._item.IsSameTaskAs(item),
                                            (command, control) => eventHandler.GoTo(focusedControl => control, command, gotoAction), gotoAction);
                                    }, () => _parent._currentContextTreeNode == abortIfCurrentContextTreeNodeIsThis);
                            });
                    };

                enqueueGoToCommand(null, false);
            }

            void PrivateGoTo(HostedItem item, Action<GoToControl> andDo, EnqueueGoToCommand enqueueGoToCommand, ContextTreeNode abortIfCurrentContextTreeNodeIsThis, bool goingIntoHandler)
            {
                var reactivateForm = true;
                if (_item.IsSameTaskAs(item))
                {
                    _item.ReachedByNavigation();
                    andDo(
                        delegate (IControl control, Action callAfterColumnIsReached)
                        {
                            _item.NavigateInFlow(
                                delegate (NavigateInRowFlow navigateInRowFlow)
                                {
                                    navigateInRowFlow(control, callAfterColumnIsReached);
                                });
                        });
                }
                else
                {
                    _item.RunActionWhichMayCauseNavigationAwayFromYou(
                        () =>
                        {
                            foreach (ContextTreeNode node in _childNodes)
                            {
                                bool stop = false;
                                node.If(item,
                                        delegate
                                        {
                                            stop = true;
                                            _item.NavigateTo(new NavigationTargetClass(this, node,
                                                                                       delegate (Action runTask, bool goingIntoHandler1)
                                                                                       {
                                                                                           reactivateForm = false;
                                                                                           enqueueGoToCommand(this, goingIntoHandler1);
                                                                                           runTask();
                                                                                       }));
                                        });
                                if (stop) return;
                            }
                            if (_parentNode != null)
                            {
                                if (goingIntoHandler && !_parentNode.IsItemAboveMe(item)) return;

                                if (_parentNode.GetChildRecursiveWithExclusion(item, this, false, _item.IgnoreRootContextInFormNavigation()))
                                {
                                    _item.Close(
                                        () =>
                                        {
                                            enqueueGoToCommand(abortIfCurrentContextTreeNodeIsThis, false);
                                        }, false);
                                    reactivateForm = _item.IsRunning();
                                }
                            }
                        });
                }
                if (reactivateForm)
                    _item.ActivateForm(() => { });
            }

            private bool IsItemAboveMe(HostedItem item)
            {
                if (_item.IsSameTaskAs(item)) return true;
                if (_parentNode == null) return false;
                return _parentNode.IsItemAboveMe(item);
            }

            void If(HostedItem thisItemIsInYourPath, Action runMeIfFound)
            {
                if (GetChildRecursiveWithExclusion(thisItemIsInYourPath, null, true, false))
                {
                    runMeIfFound();
                }
            }

            class NavigationTargetClass : NavigationTarget
            {
                ContextTreeNode _current;
                ContextTreeNode _target;
                Action<Action, bool> _wrapRunnedTask;

                public NavigationTargetClass(ContextTreeNode current, ContextTreeNode target, Action<Action, bool> wrapRunnedTask)
                {
                    _current = current;
                    _target = target;
                    _wrapRunnedTask = wrapRunnedTask;
                }

                public bool Matches(UserFlowConditionalItem flowConditionalItem)
                {
                    var visitor = new UnderlyingUserFlowObjectVisitorClass();
                    flowConditionalItem.WhoAreYouReally(visitor);
                    return visitor.ResultTaskFactory != null &&
                        _target._item.BelongsToTheTaskCreatedBy(visitor.ResultTaskFactory);
                }

                public void UnableToReach()
                {
                    _target._item.SearchForHandlerThatRunsYou(
                            (cmd, ctrl) => _wrapRunnedTask(
                                () =>
                                {
                                    _current._item.GetNavigationCommandInvoker(
                                        action =>
                                        {
                                            if (_current._childNodes.Contains(_target))
                                                action(cmd, ctrl);
                                        });
                                }, true));
                }

                public void WrapRunnedTask(Action runTask)
                {
                    _wrapRunnedTask(runTask, false);
                }
            }

            public void RemoveChild(ContextTreeNode node)
            {
                if (_childNodes.Contains(node))
                {
                    if (_parentNode != null)
                        _parentNode.CloseChildrenDueToStartingOf(node._item, 2);

                    node.CloseAndCloseChildren();
                    _childNodes.Remove(node);
                }
                _childNodes.RemoveAll(
                    treeNode =>
                    {
                        if (treeNode.CloseWhen(node))
                        {
                            treeNode.CloseAndCloseChildren();
                            return true;
                        }
                        return false;
                    });
            }

            bool CloseWhen(ContextTreeNode nodeCloses)
            {
                return _item.CloseWhen(nodeCloses._item);
            }

            bool GetChildRecursiveWithExclusion(HostedItem itemToFind, ContextTreeNode excludeMe, bool searchBrachesOnly, bool ignoreRootNode)
            {
                if (_item == itemToFind && !(searchBrachesOnly && _item.IsRunning())) return true;
                if (ignoreRootNode && (_parentNode == null || _parentNode._parentNode == null)) return false;
                foreach (ContextTreeNode node in _childNodes)
                {
                    if (node != excludeMe && node.GetChildRecursiveWithExclusion(itemToFind, excludeMe, true, ignoreRootNode))
                        return true;
                }
                if (!searchBrachesOnly && _parentNode != null)
                    return _parentNode.GetChildRecursiveWithExclusion(itemToFind, this, false, ignoreRootNode);
                return false;
            }

            bool CloseAndCloseChildren()
            {
                bool result = false;
                while (_childNodes.Count > 0)
                {
                    var node = _childNodes[0];
                    if (node.CloseAndCloseChildren())
                        result = true;
                    _childNodes.Remove(node);
                }
                return _item.CloseForm() || result;
            }

            public T GetCachedTaskInstance<T>(Func<T> create, Func<T, Task> getTask, object uniqueIdentifier, object groupIdentifier, bool forKeepViewVisibleAfterExitOnly)
            {
                HashSet<object> o;
                if (_cachedTasks.TryGetValue(uniqueIdentifier, out o))
                {
                    foreach (var t in o)
                    {
                        var theTask = getTask((T)t);
                        if (theTask == null || !theTask.IsRunning())
                            return (T)t;
                    }
                }
                else
                {
                    o = new HashSet<object>();
                    _cachedTasks.Add(uniqueIdentifier, o);
                }

                T task = create();
                var x = getTask(task);
                o.Add(task);
                if (x != null)
                    x.SetCachedTask(new myCachedTaskForTask(task,
                        () =>
                        {
                            HashSet<object> hs;
                            if (_cachedTasks.TryGetValue(uniqueIdentifier, out hs))
                            {
                                hs.Remove(task);
                                if (hs.Count == 0) _cachedTasks.Remove(uniqueIdentifier);
                            }
                        }, groupIdentifier, forKeepViewVisibleAfterExitOnly));
                return task;
            }

            class myCachedTaskForTask : CachedTaskForTask
            {
                object _task;
                bool _formClosed;
                Action _removeInstance;
                object _groupIdentifier;
                bool _forKeepViewVisibleAfterExitOnly;

                public myCachedTaskForTask(object task, Action removeInstance, object groupIdentifier, bool forKeepViewVisibleAfterExitOnly)
                {
                    _task = task;
                    _removeInstance = removeInstance;
                    _groupIdentifier = groupIdentifier;
                    _forKeepViewVisibleAfterExitOnly = forKeepViewVisibleAfterExitOnly;
                }

                public void FormClosed()
                {
                    _formClosed = true;
                    if (_disposed)
                        _removeInstance();
                }
                bool _disposed = false;

                public void SendTaskBase(Action<object> toMe)
                {
                    toMe(_task);
                }

                public IDisposable GetRunnungOfTaskWrapper()
                {
                    _disposed = false;



                    return new myDisposable(() =>
                                                {
                                                    if (_formClosed || _forKeepViewVisibleAfterExitOnly && _taskExitingWithoutKeepingFormVisible)
                                                        _removeInstance();
                                                    _disposed = true;
                                                });
                }

                public bool CloseWhen(CachedTaskForTask thisTaskCloses)
                {
                    var x = thisTaskCloses as myCachedTaskForTask;
                    return x != null && x._groupIdentifier == _groupIdentifier;
                }

                public bool CloseDueToStartingOf(CachedTaskForTask cachedTaskForTask)
                {
                    return CloseWhen(cachedTaskForTask);
                }

                bool _taskExitingWithoutKeepingFormVisible;
                public void TaskExitingWithoutKeepingFormVisible()
                {
                    _taskExitingWithoutKeepingFormVisible = true;
                }
            }

            Dictionary<object, HashSet<object>> _cachedTasks = new Dictionary<object, HashSet<object>>();

            ContextTreeNode _parentNode;
            void _SetParentForm(Action<Form> setParentForm)
            {
                _item.MakeYourFormParentOf(setParentForm, () => SetParentForm(setParentForm));
            }

            public void SetParentForm(Action<Form> setParentForm)
            {
                if (_parentNode != null)
                    _parentNode._SetParentForm(setParentForm);
            }

            public bool Matches(ContextNode newNode)
            {
                var z = newNode as ContextTreeNode;
                if (z == null)
                    return false;
                if (z._parentNode == _parentNode)
                    return true;
                return false;
            }

            public void ReactivateLastForm()
            {
                if (_parentNode == null) return;
                Action<int> activate = i => { };
                activate =
                    i =>
                    {
                        if (i < 0)
                            _parentNode.ReactivateLastForm();
                        else
                        {
                            if (_parentNode._childNodes[i] == this)
                                activate(i - 1);
                            else
                                _parentNode._childNodes[i]._item.ReactivateForm(() => activate(i - 1));
                        }
                    };
                activate(_parentNode._childNodes.Count - 1);
            }

            internal bool CloseChild(HostedItem hostedItem)
            {
                var x = _childNodes.Find(i => i._item == hostedItem);
                if (x != null)
                    RemoveChild(x);
                return x != null;
            }

            internal bool HasNoChildItems()
            {
                return _childNodes.Count == 0;
            }
        }

        class NullTaskInCallStack : ITaskInCallStack
        {
            CallStackClass _parent;

            public NullTaskInCallStack(CallStackClass parent)
            {
                _parent = parent;
            }

            public void Activate()
            {
            }

            public void CallMeIfYouHaveATransactionalEntitiy(EntityTransactionInfo andTellMeIfLocksAreOn)
            {
            }

            public void ActivateForm(Action noFormFoundToActivate)
            {
                noFormFoundToActivate();
            }

            public void ReactivateForm(Action noFormFoundToActivate)
            {
                noFormFoundToActivate();
            }

            public void SearchForHandlerThatRuns(object thisTask, InvokeCommand andRunThisWithTheAppropriateCommand)
            {
            }

            public void Deactivated()
            {
            }

            bool _blockClosingContainerByUser;
            public void MakeYourselfTheCurrentContext(bool forContextUser, bool keepQueuedCommandsEvenIfCallStackCollapsed)
            {
                _blockClosingContainerByUser = true;
                try
                {
                    _parent._currentTask = this;
                    while (!keepQueuedCommandsEvenIfCallStackCollapsed && _parent._eventQue.Count != 0)
                        _parent._eventQue.Dequeue()(new ContainerEventHandler());
                    foreach (var globalHandler in _parent._globalHandlers)
                        globalHandler.DisposeGlobalHandler();
                    _parent.WaitForOwnedContexts();
                    if (_parent._isUIThread)
                    {
                        var contextToReactivate = (CallStackClass)null;
                        lock (_contextsZOrder)
                        {
                            _contextsZOrder.Remove(_parent);
                            if (_contextsZOrder.Count > 0)
                                contextToReactivate = _contextsZOrder[0];
                        }
                        Context.Current.UICommands.Resume();
                        if (contextToReactivate != null)
                            contextToReactivate.EnqueueNavigationCommand(handler => contextToReactivate.ReturnFocusToActiveForm());
                    }
                }
                finally
                {
                    _blockClosingContainerByUser = false;
                }
            }

            public void SendMessageHandler(Action<WindowsMessageLoop.MessageHandler> toMe)
            {
                toMe(new DefaultMessageHandler());
            }

            public void ForTestingOnlyWrapEventProcessing(Action action)
            {
            }

            public void Close()
            {
            }

            public void Close(Action doBeforeClosing)
            {
                doBeforeClosing();
            }

            public void DoExitApplication(Action andDo)
            {
                andDo();
            }

            public bool InTransaction
            {
                get { return false; }
            }

            public void RefreshSubForm(Func<IControl, bool> isThisTheSubformToRefresh)
            {
            }

            public System.Windows.Forms.Form GetTopMostForm()
            {
                return null;
            }

            public void NavigationIdle()
            {
            }

            public void SetCommandsEnabledState()
            {
            }

            public void CloseDueToCloseAllTasksAndRun(Action run, EventHandler eventHandler)
            {
                run();
            }

            public void CloseChildDueToCloseAllTasksAndRun(Action run, EventHandler eventHandler)
            {
                run();
            }

            public void RestoreCommandsEnabledState()
            {
            }
            public void MakeYourselfTheCurrentParentViewContext()
            {
                _parent._currentContextTreeNode = _parent._rootContextTreeNode;
            }
            public void ExecuteEvent(EventDelegate currentEvent)
            {
                throw new Error.DidNotAnticipateThis();
            }

            public void Populate(TaskCollection collection)
            {
            }

            public void HandleCommand(Command command, ControlBase control, object[] args, Action<CommandRaisingAndInvoking> handle)
            {

            }

            public void DoOnBottomTask(Action<HostedItem> thisCommand, HostedItem childHostedItem)
            {
                thisCommand(childHostedItem);
            }

            public void UserTriedToCloseContainer(Action cancelClosing)
            {
                if (_blockClosingContainerByUser) cancelClosing();
            }

            public void DoOnTaskTransactionContainer(Action<TaskTransactionContainer> doOnTrans)
            {

            }

            public void ProcessTimerAndExpressionEvents(bool forceEvents)
            {

            }

            public void RemoveFromContextTree(Action<bool> remove)
            {
            }

            public void AddChildApplicationToContextTreeNode(Action addCommand)
            {
                addCommand();
            }

            public void RemoveChildApplicationFromContextTree(Action<bool> removeCommand)
            {
                removeCommand(false);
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

        class ContainerEventHandler : EventHandler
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
                runner.DoDefaultAction(this);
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

        class TaskInCallStack : ITaskInCallStack, TaskRunContext, TaskInCallStackForTransaction
        {
            HostedItem _hostedItem;
            bool _isApplication;
            ITaskInCallStack _parentTaskWatchOutICanReturnAnApplication;
            TaskTransactionContainer _transactionContainer;
            CallStackClass _parent;
            ITaskInCallStack _previouslyRunningTask;
            ParentEventManagers _parentEventManagers;

            public TaskInCallStack(HostedItem hostedItem, bool isApplication, ITaskInCallStack parentTask, ITaskInCallStack runningTask, CallStackClass parent,
                ParentEventManagers parentEventManagers)
            {
                _parent = parent;
                _hostedItem = hostedItem;
                _isApplication = isApplication;
                _parentTaskWatchOutICanReturnAnApplication = parentTask;
                _previouslyRunningTask = runningTask;
                _transactionContainer = new TaskTransactionContainer(this);
                _parentEventManagers = parentEventManagers;
            }

            public void ProcessTimerAndExpressionEvents(bool forceEvents)
            {
                _hostedItem.ProcessTimerAndExpressionEvents(forceEvents);
            }

            public void AddToContextTreeNode(Action addCommand)
            {
                if (_isApplication)
                    _parentTaskWatchOutICanReturnAnApplication.AddChildApplicationToContextTreeNode(addCommand);
                else
                    addCommand();
            }

            public void RemoveFromContextTree(Action<bool> remove)
            {
                if (_isApplication)
                    _parentTaskWatchOutICanReturnAnApplication.RemoveChildApplicationFromContextTree(remove);
                else
                    _hostedItem.RemoveFromContextTree(remove);
            }

            public void AddChildApplicationToContextTreeNode(Action addCommand)
            {
            }
            public void RemoveChildApplicationFromContextTree(Action<bool> removeCommand)
            {
            }

            public void DisplayForm(Action<FormContainer, FormsManager> display)
            {
                display(new FormContainerClass(this), new FormsManagerClass(this, _parent));
            }

            public void SendCurrentForm(Action<Form> doOnForm)
            {
                _parent._currentContextTreeNode.SetParentForm(doOnForm);
            }

            class FormsManagerClass : FormsManager
            {
                TaskInCallStack _parent;
                CallStackClass _callSTack;

                public FormsManagerClass(TaskInCallStack parent, CallStackClass callStack)
                {
                    _parent = parent;
                    _callSTack = callStack;
                }

                public void GoTo(Action<GoToControl> cmd, AllowUserToHandleEventBefore allowUserToHandleEventBefore, ControlBase controlWhichMayRequireFocus)
                {
                    if (!_parent._isApplication)
                        _callSTack._currentContextTreeNode.GoTo(_parent._hostedItem, cmd, allowUserToHandleEventBefore, controlWhichMayRequireFocus);
                }

                public void RefreshSubForm(Func<IControl, bool> isThisTheSubformToRefresh)
                {
                    _parent.RefreshSubForm(isThisTheSubformToRefresh);
                }

                public void ReturnFocusToActiveForm()
                {
                    _parent._parent.ReturnFocusToActiveForm();
                }

                public void RequestReactivation(Form form, Action reactivate)
                {
                    _callSTack.RequestReactivation(form, reactivate);
                }
            }

            public void RefreshSubForm(Func<IControl, bool> isThisTheSubformToRefresh)
            {
                _hostedItem.RefreshSubForm(isThisTheSubformToRefresh, () => _parentTaskWatchOutICanReturnAnApplication.RefreshSubForm(isThisTheSubformToRefresh));
            }

            public System.Windows.Forms.Form GetTopMostForm()
            {
                if (_form != null)
                {
                    var f = _form.TopLevelControl as System.Windows.Forms.Form;
                    if (f != null && f.Owner == null) return f;
                }
                return _parentTaskWatchOutICanReturnAnApplication.GetTopMostForm();
            }

            public void NavigationIdle()
            {
                _hostedItem.NavigationIdle();
            }

            public void SetCommandsEnabledState()
            {
                if (!_parent._isUIThread) return;

                foreach (KeyValuePair<Command, bool> pair in _commandsForActivation)
                    pair.Key.Enabled = pair.Value;
            }

            public void CloseDueToCloseAllTasksAndRun(Action run, EventHandler eventHandler)
            {
                _parentTaskWatchOutICanReturnAnApplication.CloseChildDueToCloseAllTasksAndRun(run, eventHandler);
            }

            public void CloseChildDueToCloseAllTasksAndRun(Action run, EventHandler eventHandler)
            {
                eventHandler.ProcessNavigationCommand(
                    () => eventHandler.GoTo(focusedControl => focusedControl, Command.Exit, () => _parent._currentTask.Close(() => _parent.EnqueueNavigationCommand(handler => _parent.PrivateCloseAllTasksAndRun(run, handler)))), () => false);
            }

            Form _form;
            class FormContainerClass : FormContainer
            {
                TaskInCallStack _parent;

                public FormContainerClass(TaskInCallStack parent)
                {
                    _parent = parent;
                }

                public void AddChildForm(Form form, Form callingForm, bool dock, bool floatingWindow, bool modal, bool forceTopLevel)
                {
                    _parent._form = form;
                    if ((floatingWindow || forceTopLevel) && !_parent._parent._inFloatingState)
                    {
                        _parent._parent._inFloatingState = true;
                        _parent._runBeforeDeactivatingForm.Add(closing => _parent._parent._inFloatingState = false);
                    }

                    _parent._parent._mainThread.AddChildForm(form, _parent._parentTaskWatchOutICanReturnAnApplication.GetTopMostForm(),
                        callingForm != null ? callingForm.TopLevelControl as System.Windows.Forms.Form : null,
                        dock, _parent._parent._inFloatingState, modal, forceTopLevel, x => _parent._runBeforeDeactivatingForm.Add(a => _parent.InvokeOnUIThread(() => x(a))));
                }
            }

            List<MainThread.RunBeforeDeactivatingForm> _runBeforeDeactivatingForm = new List<MainThread.RunBeforeDeactivatingForm>();

            public void RunInContext(Action command)
            {
                if (_parent._currentTask == this)
                {
                    command();
                    return;
                }
                var previousTask = _parent._currentTask;
                MakeYourselfTheCurrentContext(false, false);
                try
                {
                    command();
                }
                finally
                {
                    previousTask.MakeYourselfTheCurrentContext(false, false);
                }
            }
            class MyContextInstance : ContextInstance
            {
                CallStackClass _parent;
                TaskInCallStack _theTask;

                public MyContextInstance(CallStackClass parent, TaskInCallStack theTask)
                {
                    _parent = parent;
                    _theTask = theTask;
                }

                ITaskInCallStack _previousTask;

                public void NeedContext()
                {
                    if (_previousTask != null)
                        return;
                    _previousTask = _parent._currentTask;
                    _theTask.MakeYourselfTheCurrentContext(true, false);
                }

                public void Dispose()
                {
                    if (_previousTask != null)
                        _previousTask.MakeYourselfTheCurrentContext(true, false);
                }
            }
            public ContextInstance CreateContextInstance()
            {
                if (_parent._currentTask == this)
                {
                    return DummyContextInstance.Instance;
                }
                return new MyContextInstance(_parent, this);
            }

            void ProcessWindowsMessages(Action<Action<WindowsMessageLoop.MessageHandler>> callProessMessages)
            {
                Context.Current.SuspendMenus();
                Context.Current.UICommands.Flush(true);
                callProessMessages(
                    messageHandler =>
                    {
                        _parent._messageLoop.ProcessNextMessage(
                            delegate (WindowsMessageLoop.Message msg)
                            {
                                _parent.DispatchMssage(msg, messageHandler);
                                Context.Current.UICommands.Flush(true);
                            }, 0, delegate { });
                    });
            }

            public void ProcessWindowsMessagesOrSingleEvent(WindowsMessageLoop.MessageHandler messageHandler, EventHandler handler, FormForTask form)
            {
                ProcessWindowsMessages(
                    callProessMessages =>
                    {
                        _parent._eventQue.ProcessUnclearableCommands();
                        if (_parent._eventQue.Count > 0)
                            _parent._eventQue.Dequeue()(handler);
                        else
                        {
                            form.AlwaysForcePaintWhileBusyProcessing(_parent._messageLoop.UpdateAllWindows);
                            callProessMessages(messageHandler);
                        }
                    });
            }

            public void ForcePaint()
            {
                Context.Current.UICommands.Flush(true);
                _parent._messageLoop.UpdateAllWindows();
            }

            public object GetContext()
            {
                return _parent;
            }

            public void InvokeOnUIThread(Action action)
            {
                _parent.InvokeInUIThread(action);
            }

            public void InvokeOnLogicThread(Action action)
            {
                _parent.InvokeOnLogicThread(action);
            }

            public void DoOnParentEventManagers(Action<ParentEventManagers> doThis)
            {
                doThis(_parentEventManagers);
            }
            public void RunWhileYouAreTheParentView(Action action)
            {
                if (_parent._currentTask == this)
                {
                    action();
                    return;
                }
                var previousTask = _parent._currentTask;
                MakeYourselfTheCurrentParentViewContext();
                try
                {
                    action();
                }
                finally
                {
                    previousTask.MakeYourselfTheCurrentParentViewContext();
                }
            }

            public void PushEventManager(Task currentEventManager)
            {
                _parent.PushEventManager(currentEventManager);
            }

            public Task PopEventManager()
            {
                return _parent.PopEventManager();
            }

            public void PushEventStack(Task currentEventManager)
            {
                var arr = _parent._eventsCallStack.ToArray();
                Array.Reverse(arr);
                var i = Array.IndexOf(arr, currentEventManager);
                if (i == -1)
                {
                    // (Yoni:) Should not really happen but happends in a tests so I supported it...
                    Array.Resize(ref arr, arr.Length + 1);
                    arr[arr.Length - 1] = currentEventManager;
                }
                else
                    Array.Resize(ref arr, i + 1);
                _parent._eventsCallStackStack.Push(new Stack<Task>(arr));
            }

            public void PopEventStack()
            {
                _parent._eventsCallStackStack.Pop();
            }

            public void ExitApplication()
            {
                List<CallStackClass> l;
                lock (_parent._ownedContextsSync)
                    l = new List<CallStackClass>(_parent._ownedContexts);
                foreach (var ownedContext in l.ToArray())
                {
                    var o = ownedContext;
                    o._mainThread.BeginInvokeOnLogicThreadThroughUIThread(() => o.ExitContext(), o,
                        () => o.EnqueueNavigationCommand(handler => o.ExitContext()));
                }
                if (_parent._mainContext != null)
                    _parent._mainContext.EnqueueNavigationCommand(
                        x => _parent._mainContext._currentTask.UserTriedToCloseContainer(() => { }));
                _parent.EnqueueNavigationCommand(handler => _parent.DoExitApplication(() => { }));
            }

            public void RunMessageLoop(WindowsMessageLoop.StopLoop stopLoop, WindowsMessageLoop.MessageHandler messageHandler, Action<Action> wrapEventProcessing)
            {
                bool stopMessageLoop = false;
                Action checkStopLoop =
                    delegate
                    {
                        _parent.HandleUIException();
                        _parent.ProcessEvents(() => stopLoop());
                        stopMessageLoop = stopLoop();
                        Context.Current.ResumeMenus();
                        if (!stopMessageLoop)
                            Context.Current.UICommands.Flush(false);
                    };
                wrapEventProcessing(checkStopLoop);
                while (!stopMessageLoop)
                {
                    wrapEventProcessing(
                        delegate
                        {
                            _parent._messageLoop.ProcessNextMessage(
                                delegate (WindowsMessageLoop.Message msg)
                                {
                                    _parent.DispatchMssage(msg, messageHandler);
                                }, 100, delegate { });
                            checkStopLoop();
                        });
                }
            }

            public void SetActionState(Command command, bool enabled)
            {
                _commandsForActivation[command] = enabled;
                if (_parent._currentTask == this)
                    command.Enabled = enabled;
            }

            public void AboutToDeactivateForm(SubFormRunningState subFormRunningState, Action forceFormClosing)
            {
                _runBeforeDeactivatingForm.ForEach(runBeforeDeactivatingForm => runBeforeDeactivatingForm(forceFormClosing));
                _runBeforeDeactivatingForm = new List<MainThread.RunBeforeDeactivatingForm>();
                if (!subFormRunningState.EndTaskAfterEnterRow())
                    _previouslyRunningTask.ReactivateForm(
                        () => _parent._currentContextTreeNode.ReactivateLastForm());
            }

            public void DoOnTaskTransactionContainer(Action<TaskTransactionContainer> doOnTrans)
            {
                doOnTrans(_transactionContainer);
            }

            public void HandleCommand(Command command, ControlBase control, object[] args, Action<CommandRaisingAndInvoking> handle)
            {
                _hostedItem.HandleCommand(command, control, args, handle);
            }

            public void Populate(TaskCollection collection)
            {
                _parentTaskWatchOutICanReturnAnApplication.Populate(collection);

                _hostedItem.AddTaskTo(collection);
            }

            public void ExecuteEvent(EventDelegate currentEvent)
            {
                _hostedItem.ExecuteEvent(currentEvent);
            }

            Dictionary<Command, bool> _commandsForActivation = new Dictionary<Command, bool>();
            public void Activate()
            {
                _hostedItem.Activated();
            }

            public void ActivateForm(Action noFormFoundToActivate)
            {
                _hostedItem.ActivateForm(() => _previouslyRunningTask.ActivateForm(noFormFoundToActivate));
            }

            public void ReactivateForm(Action noFormFoundToActivate)
            {
                if (_isApplication)
                    _previouslyRunningTask.ReactivateForm(noFormFoundToActivate);
                else
                    _hostedItem.ReactivateForm(() => _previouslyRunningTask.ReactivateForm(noFormFoundToActivate));
            }

            public void SearchForHandlerThatRuns(object thisTask, InvokeCommand andRunThisWithTheAppropriateCommand)
            {
                bool found = false;
                _hostedItem.SearchForHandlerThatRuns(thisTask,
                    (cmd, ctrl) =>
                    {
                        andRunThisWithTheAppropriateCommand(cmd, ctrl);
                        found = true;
                    });
                if (!found)
                    _parentTaskWatchOutICanReturnAnApplication.SearchForHandlerThatRuns(thisTask, andRunThisWithTheAppropriateCommand);
            }

            public void Deactivated()
            {
                _hostedItem.Deactivated();
            }

            public void MakeYourselfTheCurrentContext(bool forContextUser, bool keepQueuedCommandsEvenIfCallStackCollapsed)
            {
                _setAsTheCurrentContext(forContextUser);
            }

            public void SendMessageHandler(Action<WindowsMessageLoop.MessageHandler> toMe)
            {
                _hostedItem.SendMessageHandler(toMe);
            }

            public void ForTestingOnlyWrapEventProcessing(Action action)
            {
                _hostedItem.ForTestingOnlyWrapEventProcessing(action);
            }

            public void Close(Action doBeforeClosing)
            {
                _hostedItem.Close(doBeforeClosing, true);
            }

            public void DoExitApplication(Action andDo)
            {
                _hostedItem.HandleCommand(_isApplication ? Command.ExitApplication : Command.Exit, null, new object[0], invoking => invoking.Invoke(delegate { }));
                _parent.DoExitApplication(andDo);
            }

            public void RestoreCommandsEnabledState()
            {
                if (_parent._isUIThread)
                    foreach (var c in _commandsForActivation.Keys)
                        c.Enabled = c.GetDefaultEnabled();
            }

            Action _runToMakeYourselfTheCurrentParentViewContext = () => { };
            public void MakeYourselfTheCurrentParentViewContext()
            {
                _runToMakeYourselfTheCurrentParentViewContext();
            }

            public void DoOnBottomTask(Action<HostedItem> thisCommand, HostedItem childHostedItem)
            {
                _parentTaskWatchOutICanReturnAnApplication.DoOnBottomTask(thisCommand, _hostedItem);
            }

            public void UserTriedToCloseContainer(Action cancelClosing)
            {
                cancelClosing();
                _hostedItem.HandleCommand(Command.ExitApplication, null, new object[0], invoking => invoking.Raise(true));
            }

            public void DoOnParentTransaction(Action<TaskTransactionContainer> parentTrans)
            {
                _parentTaskWatchOutICanReturnAnApplication.DoOnTaskTransactionContainer(parentTrans);
            }

            public void DoOnCurrentActiveTaskTransactionInCallstack(Action<TaskTransactionContainer> container)
            {
                _parent._currentTask.DoOnTaskTransactionContainer(container);
            }

            public void RollbackHappened()
            {
                _hostedItem.RollbackHappened();
            }

            public void RecoverFromRowLevelExceptionWithoutRollback()
            {
                _hostedItem.RecoverFromRowLevelExceptionWithoutRollback();
            }

            public bool UseChildTransaction()
            {
                return _hostedItem.UseChildTransaction();
            }

            public void CallMeIfYouHaveATransactionalEntitiy(EntityTransactionInfo andTellMeIfLocksAreOn)
            {
                bool done = false;
                _transactionContainer.CallMeIfYouHaveATransactionalEntitiy((locksAreOn, requireTransactionForLocking) =>
                {
                    done = true;
                    andTellMeIfLocksAreOn(locksAreOn, requireTransactionForLocking);
                });
                if (!done)
                    _parentTaskWatchOutICanReturnAnApplication.CallMeIfYouHaveATransactionalEntitiy((locksAreOn, requireTransactionForLocking) => andTellMeIfLocksAreOn(false, requireTransactionForLocking));
            }

            Action<bool> _setAsTheCurrentContext = x => { };
            public void RunThisToSetYourselfAsTheCurrentContext(Action<bool> action)
            {
                _setAsTheCurrentContext = action;
            }

            public void RunThisToSetYourselfAsTheCurrentParentViewContext(Action action)
            {
                _runToMakeYourselfTheCurrentParentViewContext = action;
            }

            public void AddTransactionProvider(TransactionProvider provider, MonitoredDatabaseClient monitorClient)
            {
                _transactionContainer.AddTransactionProvider(provider, monitorClient);
            }

            public void StartTransaction(TransactionTypeStrategy transactionTypeStrategy, MonitoredDatabaseClient monitorClient)
            {
                _transactionContainer.StartTransaction(transactionTypeStrategy, monitorClient);
            }

            public void Commit(MonitoredDatabaseClient monitorClient)
            {
                _transactionContainer.Commit(monitorClient);
            }

            public void RunMonitoredCommand(Action command, TransactionRollbackDelegate callMeIfYouRollbacked)
            {
                _transactionContainer.RunMonitoredCommand(command, callMeIfYouRollbacked);
            }

            public void RollbackIfYouAreARootTransaction()
            {
                _transactionContainer.RollbackIfYouAreARootTransaction();
            }

            public void RunRecoverableMonitoredCommand(Action command, Action callMeIfYouRollbacked, bool throwExceptionIfNotRecover)
            {
                _transactionContainer.RunRecoverableMonitoredCommand(command, callMeIfYouRollbacked, throwExceptionIfNotRecover);
            }

            public bool InTransaction
            {
                get { return _transactionContainer.InTransaction; }
            }

            public IRowsSource WrapRowsSource(IRowsSource wrapMe)
            {
                return _transactionContainer.WrapRowsSource(wrapMe);
            }

            public void ProcessSingleEvent(EventHandlerWrapperForProcessSingleEvent eventHandlerWrapper)
            {
                _parent.ProcessSingleEvent(eventHandlerWrapper);
            }

            public bool IsCurrentInCallStack()
            {
                return _parent._runningTask == this;
            }

            public bool IsOptimisticConcurrencyRequired()
            {
                return _transactionContainer.IsOptimisticConcurrencyRequired();
            }

            public void SetAsFocusedContext()
            {
                var focusedContext = _focusedContext;
                if (focusedContext == _parent) return;
                _focusedContext = _parent;
                lock (_contextsZOrder)
                {
                    _contextsZOrder.Remove(_parent);
                    _contextsZOrder.Insert(0, _parent);
                }
                _parent.InvokeOnLogicThread(() =>
                {
                    Command.ForEach(command => command.RefreshBoundMenus());
                    Context.Current.InvokeFocusedContextChanged(
                        focusedContext == null ? null : focusedContext._owner);
                });
            }

            public void ProcessWindowsMessages(WindowsMessageLoop.MessageHandler messageHandler)
            {
                ProcessWindowsMessages(action => action(messageHandler));
            }

            public void InnerTextBoxClicked()
            {
                _parent._blockTextBoxCursorCommands = true;
            }

            public void WrapTextBoxCursorMovementCommnad(Action action)
            {
                if (!_parent._blockTextBoxCursorCommands)
                    action();
            }

            public void AddStateTo(Action<SavedState> add)
            {
                _hostedItem.AddStateTo(add);
                _parentTaskWatchOutICanReturnAnApplication.AddStateTo(add);
            }

            public void EventProcessingCompleted()
            {
                _hostedItem.EventProcessingCompleted();
            }

            public bool CloseForm()
            {
                return _parent._currentContextTreeNode.CloseChild(_hostedItem);
            }

            public void RunOnCurrentTask(Action<Task> runThis)
            {
                _parent._currentTask.RunOnTask(runThis);
            }

            public void RunOnTask(Action<Task> runThis)
            {
                _hostedItem.RunOnTask(runThis);
            }
        }

        void ExitContext()
        {
            var e = new CancelEventArgs();
            Context.Current.InvokeBeforeExit(e);
            if (!e.Cancel)
                DoExitApplication(() => { });
        }

        void RunIfFocused(Action activate)
        {
            if (_contextsZOrder.Count == 0 || _contextsZOrder[0] == this) activate();
        }


        void RequestReactivation(Form form, Action reactivate)
        {
            _mainThread.RequestReactivation(form, reactivate);
        }

        bool _preventRecursiveReturnFocusToActiveForm;
        void ReturnFocusToActiveForm()
        {
            if (_preventRecursiveReturnFocusToActiveForm) return;
            _preventRecursiveReturnFocusToActiveForm = true;
            try
            {
                _currentTask.ActivateForm(() => { });
            }
            finally
            {
                _preventRecursiveReturnFocusToActiveForm = false;
            }
        }

        bool _blockTextBoxCursorCommands;
        static List<CallStackClass> _contextsZOrder = new List<CallStackClass>();
        static CallStackClass _focusedContext;
        ITaskInCallStack _lastActiveTask;

        public TaskCollection Tasks
        {
            get
            {
                return new TaskCollection(_currentTask);
            }
        }

        public TaskCollection RunningTasks
        {
            get
            {
                return new TaskCollection(_runningTask);
            }
        }

        void HostEnvironment.ExecuteTask(HostedItem task, ModuleController module, RunTask cmd)
        {
            RunActionWithModuleController(module, () => RunTask(task, false, cmd));
        }

        void HostEnvironment.ExecuteApplication(HostedItem task, ModuleController applic, RunTask commandToExecute)
        {
            if (_loadedModules.Contains(applic))
                throw new Error.DidNotAnticipateThis();
            _loadedModules.Add(applic);
            try
            {
                RunTask(task, true, commandToExecute);
            }
            finally
            {
                ModuleController poped = _loadedModules[_loadedModules.Count - 1];
                if (poped != applic)
                    throw new Error.DidNotAnticipateThis();
                _loadedModules.RemoveAt(_loadedModules.Count - 1);
            }
        }

        void HostEnvironment.Enqueue(EventDelegate thisEvent)
        {
            Enqueue(thisEvent);
        }

        public bool ShouldKeyBeProcessed(System.Windows.Forms.Control activeControl)
        {
            return _mainThread.ShouldKeyBeProcessed(activeControl);
        }
        internal void Enqueue(EventDelegate thisEvent)
        {
            _eventQue.Enqueue(thisEvent);
        }

        myEventQueue _eventQue;

        class myEventQueue
        {
            List<EventDelegate> _commands = new List<EventDelegate>();
            List<EventDelegate> _navigationCommands = new List<EventDelegate>();
            List<EventDelegate> _unclearableCommands = new List<EventDelegate>();
            List<EventDelegate> _delayedUnclearableCommands = new List<EventDelegate>();
            DateTime _timestampOfLastEnqueue = DateTime.Now;
            Action _beforeDequeue;

            public myEventQueue(Action beforeDequeue)
            {
                _beforeDequeue = beforeDequeue;
            }

            public void Enqueue(EventDelegate cmd)
            {
                lock (this)
                {
                    _commands.Add(cmd);
                }
                _timestampOfLastEnqueue = DateTime.Now;
            }

            public EventDelegate Dequeue()
            {
                lock (this)
                {
                    _beforeDequeue();
                    if (_unclearableCommands.Count > 0)
                    {
                        var r = _unclearableCommands[0];
                        _unclearableCommands.RemoveAt(0);
                        return r;
                    }
                    if (_navigationCommands.Count > 0)
                    {
                        var r = _navigationCommands[0];
                        _navigationCommands.RemoveAt(0);
                        return r;
                    }
                    if (_commands.Count > 0)
                    {
                        var result = _commands[0];
                        _commands.RemoveAt(0);
                        return result;
                    }
                    if (_delayedUnclearableCommands.Count > 0)
                    {
                        var r = _delayedUnclearableCommands[0];
                        _delayedUnclearableCommands.RemoveAt(0);
                        return r;
                    }
                    return null;
                }
            }

            public void EnqueueAtBottom(EventDelegate cmd)
            {
                lock (this)
                {
                    _commands.Insert(0, cmd);
                }
                _timestampOfLastEnqueue = DateTime.Now;
            }

            public void EnqueueNavigationCommand(EventDelegate cmd)
            {
                lock (this)
                {
                    _navigationCommands.Insert(0, cmd);
                }
                _timestampOfLastEnqueue = DateTime.Now;
            }

            public void EnqueueUnclearableCommand(EventDelegate cmd)
            {
                lock (this)
                {
                    _unclearableCommands.Add(cmd);
                }
            }

            public int Count
            {
                get { return _commands.Count + _navigationCommands.Count + _unclearableCommands.Count + _delayedUnclearableCommands.Count; }
            }

            public void Clear()
            {
                lock (this)
                {
                    _navigationCommands.Clear();
                    _commands.Clear();
                }
            }

            public int GetIdleSeconds()
            {
                return (int)((TimeSpan)(DateTime.Now - _timestampOfLastEnqueue)).TotalSeconds;
            }

            public bool HasNavigationCommands { get { return _navigationCommands.Count > 0; } }

            public void EnqueueDelayedUnclearableCommand(Action action)
            {
                lock (this)
                {
                    _delayedUnclearableCommands.Add(handler => action());
                }
            }

            internal void ProcessUnclearableCommands()
            {
                while (_unclearableCommands.Count > 0)
                    Dequeue()(new NullEventHandler());
            }
        }

        internal void ProcessEvents(Func<bool> stopProcessing)
        {
            bool happened = false;
            while (_eventQue.Count != 0)
            {
                bool stop = true;
                if (!_eventQue.HasNavigationCommands)
                    _currentTask.NavigationIdle();
                _currentTask.ExecuteEvent(
                    delegate (EventHandler eventHandler)
                    {
                        happened = true;

                        _eventQue.Dequeue()(eventHandler);
                        stop = false;
                    });
                if (stop || stopProcessing())
                    return;
            }
            _blockTextBoxCursorCommands = false;
            _currentTask.NavigationIdle();
            _currentTask.EventProcessingCompleted();
            if (!happened)
                _currentTask.ProcessTimerAndExpressionEvents(false);
        }

        public bool InTransaction
        {
            get { return _currentTask.InTransaction; }
        }

        public bool CommandsPending
        {
            get { return _eventQue.Count > 0; }
        }

        void ProcessSingleEvent(EventHandlerWrapperForProcessSingleEvent wrapper)
        {
            if (_eventQue.Count > 0)
                _currentTask.ExecuteEvent(
                    delegate (EventHandler eventHandler)
                    {
                        _eventQue.ProcessUnclearableCommands();
                        if (_eventQue.Count == 0) return;
                        var dequeuedAction = _eventQue.Dequeue();
                        dequeuedAction(wrapper(eventHandler, () => _eventQue.EnqueueAtBottom(dequeuedAction)));
                    });
        }

        void PrivateCloseAllTasksAndRun(Action run, EventHandler eventHandler)
        {
            _currentTask.CloseDueToCloseAllTasksAndRun(run, eventHandler);
        }

        public void CloseAllTasksAndRun(Action run)
        {
            PrivateCloseAllTasksAndRun(run, new NullEventHandler());
        }

        WindowsMessageLoop.MessageLoop _messageLoop;

        public static void RegisterMockMessageLoopCommand(DispatchMessage command)
        {
            Context.Current.CallStack.PrivateRegisterMockMessageLoopCommand(command);
        }

        public void RegisterMockMessageLoopCommand(DispatchMessage command, object context)
        {
            _mainThread.RegisterMockMessageLoopCommand(command, context);
        }

        void PrivateRegisterMockMessageLoopCommand(DispatchMessage command)
        {
            _mainThread.RegisterMockMessageLoopCommand(command, this);
        }

        public delegate void DispatchMessage(WindowsMessageLoop.MessageHandler messageHandler);
        class MockMessageLoopWithQueue : WizardOfOz.Witch.UI.WindowsMessageLoop.MessageLoop
        {
            System.Collections.Generic.Queue<WindowsMessageLoop.Message> _messages =
                new System.Collections.Generic.Queue<WindowsMessageLoop.Message>();

            public void ProcessNextMessage(Action<WindowsMessageLoop.Message> howToProcessIt, int waitMS, Action<Action<IntPtr>> addWaitHandles)
            {
                if (_messages.Count > 0)
                    howToProcessIt(_messages.Dequeue());
            }

            public void UpdateAllWindows()
            {
            }

            public void AddMessage(DispatchMessage thatDoesThis, object context)
            {
                _messages.Enqueue(new MockMessage(thatDoesThis, context));
            }

            public void WrapRunFirstMessageLoop(Action run)
            {
                run();
            }

            class MockMessage : WizardOfOz.Witch.UI.WindowsMessageLoop.Message
            {
                DispatchMessage _action;
                object _context;
                public MockMessage(DispatchMessage action, object context)
                {
                    _context = context;
                    _action = action;
                }
                public void DispatchMessage(WindowsMessageLoop.MessageHandler messageHandler, Action<Action, object> doOnUiThread)
                {
                    _action(new myMockMessageHandler(messageHandler, doOnUiThread, _context));
                }

                class myMockMessageHandler : WindowsMessageLoop.MessageHandler
                {
                    WindowsMessageLoop.MessageHandler _wrapped;
                    Action<Action, object> _doOnUiThread;
                    object _context;

                    public myMockMessageHandler(WindowsMessageLoop.MessageHandler wrapped, Action<Action, object> doOnUiThread, object context)
                    {
                        _wrapped = wrapped;
                        _doOnUiThread = doOnUiThread;
                        _context = context;
                    }

                    public void HandleMouseDown(Control control, bool leftButtonWasUsed, Point location, Action dispatchToWindows, Action sendMouseUp)
                    {
                        _wrapped.HandleMouseDown(control, leftButtonWasUsed, location, () => _doOnUiThread(dispatchToWindows, _context), sendMouseUp);
                    }

                    public void HandleKeyboard(Control control, Keys keyData, Action dispatchToWindows)
                    {
                        _wrapped.HandleKeyboard(control, keyData, () => _doOnUiThread(dispatchToWindows, _context));
                    }

                    public void HandleLeftDoubleClick(Control controlClicked, Point location, Action dispatchToWindows)
                    {
                        _wrapped.HandleLeftDoubleClick(controlClicked, location, () => _doOnUiThread(dispatchToWindows, _context));
                    }

                    public void HandleChar(char c, Action dispatchToWindows)
                    {
                        _wrapped.HandleChar(c, () => _doOnUiThread(dispatchToWindows, _context));
                    }

                    public void HandleLeftMouseUp(Control controlClicked)
                    {
                        _wrapped.HandleLeftMouseUp(controlClicked);
                    }
                }

                public object GetContext()
                {
                    return _context;
                }
            }
        }

        void DispatchMssage(WindowsMessageLoop.Message message,
            WindowsMessageLoop.MessageHandler handler)
        {
            message.DispatchMessage(new myMessageHandlingWrapper(handler), _mainThread.InvokeOnUIThread);
        }

        class myMessageHandlingWrapper : WindowsMessageLoop.MessageHandler
        {
            WindowsMessageLoop.MessageHandler _wrapped;

            public myMessageHandlingWrapper(WindowsMessageLoop.MessageHandler wrapped)
            {
                _wrapped = wrapped;
            }

            public void HandleKeyboard(System.Windows.Forms.Control control, Keys keyData, Action dispatchToWindows)
            {
                Firefly.Box.UI.Form.InvokeUserInput();
                _wrapped.HandleKeyboard(control, keyData, dispatchToWindows);
            }

            public void HandleLeftDoubleClick(System.Windows.Forms.Control controlClicked, Point location, Action dispatchToWindows)
            {
                Firefly.Box.UI.Form.InvokeUserInput();
                _wrapped.HandleLeftDoubleClick(controlClicked, location, dispatchToWindows);
            }

            public void HandleChar(char c, Action dispatchToWindows)
            {
                _wrapped.HandleChar(c, dispatchToWindows);
            }

            public void HandleMouseDown(Control control, bool leftButtonWasUsed, Point location, Action dispatchToWindows, Action sendMouseUp)
            {
                Firefly.Box.UI.Form.InvokeUserInput();
                _wrapped.HandleMouseDown(control, leftButtonWasUsed, location, () =>
                                                                                   {
                                                                                       dispatchToWindows();
                                                                                   }, sendMouseUp);
            }

            public void HandleLeftMouseUp(Control controlClicked)
            {
                _wrapped.HandleLeftMouseUp(controlClicked);
            }
        }

        public Keys Suspend(int milliseconds, bool delayWindowActivation)
        {
            _currentHandledKey = "";
            Firefly.Box.Engine.Timer timer = new TimerClass(milliseconds);
            Context.Current.UICommands.Resume(delayWindowActivation);
            bool cancelDelay = false;
            System.Windows.Forms.Keys result = System.Windows.Forms.Keys.None;
            _currentTask.SendMessageHandler(
                messageHandler =>
                {
                    while (!timer.Elapsed() && !cancelDelay)
                    {
                        _messageLoop.ProcessNextMessage(
                                delegate (WindowsMessageLoop.Message msg)
                                {
                                    var handler = new MessageHandlerForSuspend(messageHandler, _currentTask);
                                    var x = _eventQue.Count;
                                    DispatchMssage(msg, handler);
                                    cancelDelay = handler.UserHitKeyboad || _eventQue.Count > x;
                                    result = handler.KeyHitByUser;
                                }, timer.RemainingMilliseconds(), delegate { });
                    }
                });
            Context.Current.UICommands.Suspend();
            return result;
        }

        class MessageHandlerForSuspend : WindowsMessageLoop.MessageHandler
        {
            public bool UserHitKeyboad = false;
            public System.Windows.Forms.Keys KeyHitByUser = System.Windows.Forms.Keys.None;

            WindowsMessageLoop.MessageHandler _wrapped;
            ITaskInCallStack _currentTask;

            public MessageHandlerForSuspend(WindowsMessageLoop.MessageHandler wrapped, ITaskInCallStack currentTask)
            {
                _wrapped = wrapped;
                _currentTask = currentTask;
            }

            public void HandleMouseDown(Control control, bool leftButtonWasUsed, Point location, Action dispatchToWindows, Action sendMouseUp)
            {
                _wrapped.HandleMouseDown(control, leftButtonWasUsed, location, dispatchToWindows, sendMouseUp);
            }

            public void HandleKeyboard(System.Windows.Forms.Control control, System.Windows.Forms.Keys keyData, Action dispatchToWindows)
            {
                UserHitKeyboad = true;
                KeyHitByUser = keyData;
                _wrapped.HandleKeyboard(control, keyData, dispatchToWindows);
            }

            public void HandleLeftDoubleClick(System.Windows.Forms.Control controlClicked, Point location, Action dispatchToWindows)
            {
                _wrapped.HandleLeftDoubleClick(controlClicked, location, dispatchToWindows);
            }

            public void HandleChar(char c, Action dispatchToWindows)
            {
                _wrapped.HandleChar(c, () => _currentTask.HandleCommand(Command.InputText(c.ToString()), null, new object[0], h => h.Raise(false)));
            }

            public void HandleLeftMouseUp(Control controlClicked)
            {
                _wrapped.HandleLeftMouseUp(controlClicked);
            }
        }

        int HostEnvironment.GetIdleSeconds()
        {
            return _eventQue.GetIdleSeconds();
        }


        public void SearchForHandlerThatRuns(object thisTask, InvokeCommand andRunThisWithTheAppropriateCommand)
        {
            _currentTask.SearchForHandlerThatRuns(thisTask, andRunThisWithTheAppropriateCommand);
        }
        Stack<Stack<Task>> _eventsCallStackStack = new Stack<Stack<Task>>();
        Stack<Task> _eventsCallStack { get { return _eventsCallStackStack.Peek(); } }

        SuspendManager _uiCommands;
        internal SuspendManager UICommands
        {
            get { return _uiCommands; }
        }

        List<Task> _globalHandlers = new List<Task>();
        List<Task> _globalHandlersOfCustomCommands = new List<Task>();
        public void PushEventManager(Task eventManager)
        {
            _eventsCallStack.Push(eventManager);
        }

        public Task PopEventManager()
        {
            return _eventsCallStack.Pop();
        }

        public void AddGlobalHandler(Task task)
        {
            if (_globalHandlers.Contains(task)) throw new Error.DidNotAnticipateThis();
            _globalHandlers.Add(task);
            _globalHandlersOfCustomCommands.Add(task);
        }

        public void RemoveGlobalHandler(Task task)
        {
            _globalHandlersOfCustomCommands.Remove(task);
        }

        public IEnumerable GetGlobalHandlers()
        {
            return _globalHandlersOfCustomCommands;
        }

        void HostEnvironment.EnqueueAtBottom(EventDelegate thisEvent)
        {
            _eventQue.EnqueueAtBottom(thisEvent);
        }

        void HostEnvironment.BeginInvoke(Action action)
        {
            _eventQue.EnqueueUnclearableCommand(h => action());
        }

        void HostEnvironment.HandleOnCurrentTask(Command command, ControlBase sender, object[] args, Action<CommandRaisingAndInvoking> handle)
        {
            _currentTask.HandleCommand(command, sender, args, handle);
        }

        public void SetCurrentHandledKey(string keyText)
        {
            _currentHandledKey = keyText;
        }

        public string GetCurrentHandledKey()
        {
            return _currentHandledKey;
        }

        string _currentHandledKey;

        public void ClearEvents()
        {
            _eventQue.Clear();
        }

        public void EnqueueNavigationCommand(EventDelegate ed)
        {
            _eventQue.EnqueueNavigationCommand(ed);
        }

        public void SendKeys(Keys keys)
        {
            _mainThread.SendKeys(keys);
        }

        internal void ResetEvents()
        {
            _eventsCallStack.Clear();
            _globalHandlers.Clear();
        }

        Exception _uiException;
        void HandleUIException()
        {
            if (_uiException != null)
            {
                var e = _uiException;
                _uiException = null;
                if (!(e is RollbackException) && !(e is AbortAllTasksException) && !(e is AbortTaskException) && !(e is FlowAbortException))
                    throw new InUIException(e);
                else
                    throw e;
            }
        }

        public void UserInputForTesting(Action action)
        {
            Func<bool> currentTaskCanHandleEvents =
                () =>
                {
                    var b = false;
                    _currentTask.ExecuteEvent(delegate { b = true; });
                    return b;
                };
            _currentTask.ForTestingOnlyWrapEventProcessing(
                delegate ()
                {
                    action();
                    do
                    {
                        HandleUIException();
                        Context.Current.CallStack.ProcessEvents(() => false);
                        if (currentTaskCanHandleEvents())
                            Context.Current.UICommands.Flush(false);
                    } while (currentTaskCanHandleEvents() && _eventQue.Count > 0);
                });
        }

        public T GetCachedTaskInstanceForCurrentContext<T>(Func<T> create, Func<T, Task> getTask, object uniqueIdentifier, object groupIdentifier, bool forKeepViewVisibleAfterExitOnly)
        {
            return _currentContextTreeNode.GetCachedTaskInstance<T>(create, getTask, uniqueIdentifier, groupIdentifier, forKeepViewVisibleAfterExitOnly);
        }

        public void SetNonUIThread()
        {
            _isUIThread = false;
        }


        public FormForTask GetFormForTask(FormForTask form)
        {
            return _mainThread.GetFormForTask(form, this);
        }

        public void Dispose()
        {
            while (_eventQue.Count != 0)
                _eventQue.Dequeue()(new ContainerEventHandler());

            Application.ThreadException -= ApplicationOnThreadException;
            System.Windows.Forms.Application.EnterThreadModal -= EnterThreadModal;
            _mainThread.RemoveContext(this);
            if (_mainContext != null)
            {
                lock (_mainContext._ownedContextsSync)
                    _mainContext._ownedContexts.Remove(this);
            }

            _contextsZOrder.Remove(this);
        }

        internal void DisableSuspendingOfUICommandsForTests()
        {
            _uiCommands = DummySuspendManager.Instance;
        }

        internal void ResetUICommandsForTests()
        {
            _uiCommands = new SuspendManagerClass(this);
        }

        class SuspendManagerClass : SuspendManager
        {
            bool _isSuspended = false;

            CallStackClass _parent;

            public SuspendManagerClass(CallStackClass parent)
            {
                _parent = parent;
            }

            public bool isSuspended
            {
                get { return _isSuspended; }
            }

            public void AddCommandForResume(Action command)
            {
                AddCommandForResume(command, () => true, false);
            }

            bool CheckSuspended(Action andRunThisIfNot)
            {
                if (_isSuspended) return true;
                _parent._mainThread.InvokeOnUIThread(andRunThisIfNot, Context.Current.CallStack);
                return false;
            }

            public void AddCommandForResume(Action command, SuspendedCommandStillValid commandStillValid, bool ignoreInForcePaint)
            {
                if (!CheckSuspended(command)) return;
                _commandsForResume.Enqueue(new myAction(() =>
                {
                    if (commandStillValid())
                        command();
                })
                { IgnoreInForcePaint = ignoreInForcePaint, StillValid = commandStillValid });
            }

            class myAction
            {
                public bool IgnoreInForcePaint;
                public Action Action;
                public SuspendedCommandStillValid StillValid = () => true;

                public myAction(Action action)
                {
                    Action = action;
                }
            }

            Queue<myAction> _commandsForResume = new Queue<myAction>();
            Queue<myAction> _commandsForAfterResume = new Queue<myAction>();
            LayoutManager _layout;

            class DeferredLayoutManager : LayoutManager
            {
                delegate void CollectCommand(System.Windows.Forms.Control control, LayoutCommand command);
                delegate void WaitingCommand(CollectCommand collect);

                List<WaitingCommand> _waiting = new List<WaitingCommand>();
                public void SetVisible(System.Windows.Forms.Control control, bool visible)
                {
                    control.Visible = visible;
                }

                public void SetBounds(System.Windows.Forms.Control control, int x, int y, int width, int height, Action doDefault)
                {
                    _waiting.Add(
                        delegate (CollectCommand collect)
                        {
                            collect(control,
                                delegate (LayoutManager manager)
                                {
                                    manager.SetBounds(control, x, y, width, height, doDefault);
                                });
                        });
                }

                public void SetBounds(System.Windows.Forms.Control control, int x, int y, int width, int height, BoundsSpecified specified, Action doDefault)
                {
                    ControlBounds controlBounds;
                    if (!_controlBounds.TryGetValue(control, out controlBounds))
                    {
                        controlBounds = new ControlBoundsClass(control);
                        _controlBounds.Add(control, controlBounds);
                    }
                    controlBounds.Update(x, y, width, height, specified);
                }

                List<Action> _updateCommands = new List<Action>();
                public void DoUpdate(ControlBase controlBase)
                {
                    _updateCommands.Add(controlBase.DoUpdate);
                }

                class ControlBoundsClass : ControlBounds
                {
                    System.Windows.Forms.Control _control;
                    System.Drawing.Rectangle _bounds;

                    public ControlBoundsClass(System.Windows.Forms.Control control)
                    {
                        _control = control;
                        _bounds = control.Bounds;
                    }

                    public void Update(int x, int y, int width, int height, BoundsSpecified specified)
                    {
                        if ((specified & BoundsSpecified.X) == BoundsSpecified.X)
                            _bounds.X = x;
                        if ((specified & BoundsSpecified.Y) == BoundsSpecified.Y)
                            _bounds.Y = y;
                        if ((specified & BoundsSpecified.Width) == BoundsSpecified.Width)
                            _bounds.Width = width;
                        if ((specified & BoundsSpecified.Height) == BoundsSpecified.Height)
                            _bounds.Height = height;
                    }

                    public void Collect(CollectCommand collector)
                    {
                        collector(_control,
                            delegate (LayoutManager manager)
                            {
                                manager.SetBounds(_control, _bounds.X, _bounds.Y, _bounds.Width,
                                                  _bounds.Height,
                                                  delegate
                                                  {
                                                      var cb = _control as ControlBase;
                                                      if (cb != null)
                                                          cb.UpdateBounds(_bounds);
                                                      else
                                                          _control.Bounds = _bounds;
                                                  });
                            });
                    }
                }

                Dictionary<System.Windows.Forms.Control, ControlBounds> _controlBounds =
                    new Dictionary<System.Windows.Forms.Control, ControlBounds>();
                interface ControlBounds
                {
                    void Update(int x, int y, int width, int height,
                                BoundsSpecified specified);

                    void Collect(CollectCommand collector);
                }

                public void Commit()
                {
                    Dictionary<System.Windows.Forms.Control, List<LayoutCommand>> _commands =
                        new Dictionary<System.Windows.Forms.Control, List<LayoutCommand>>();
                    CollectCommand collector =
                        delegate (System.Windows.Forms.Control theControl, LayoutCommand command)
                        {
                            if (!theControl.IsDisposed)
                            {
                                System.Windows.Forms.Control parent = theControl.Parent ?? theControl;
                                List<LayoutCommand> commands;
                                if (!_commands.TryGetValue(parent, out commands))
                                {
                                    commands = new List<LayoutCommand>();
                                    _commands.Add(parent, commands);
                                }
                                commands.Add(command);
                            }
                        };
                    foreach (WaitingCommand waitingCommand in _waiting)
                    {
                        waitingCommand(collector);
                    }
                    foreach (KeyValuePair<System.Windows.Forms.Control, ControlBounds> pair in _controlBounds)
                        pair.Value.Collect(collector);

                    foreach (KeyValuePair<System.Windows.Forms.Control, List<LayoutCommand>> pair in _commands)
                    {
                        pair.Key.SuspendLayout();
                        new LayoutTransaction().RunWithin(delegate (LayoutManager manager)
                        {
                            foreach (LayoutCommand command in pair.Value)
                            {
                                command(manager);
                            }
                        }, pair.Value.Count);
                        pair.Key.ResumeLayout(true);
                    }

                    _updateCommands.ForEach(action => action());
                }
            }

            public LayoutManager Layout
            {
                get { return _layout ?? DummyLayoutManager.Instance; }
            }

            public void Suspend()
            {
                _isSuspended = true;
            }

            bool _runningCommandsForAfterResume = false;

            public void Resume()
            {
                Resume(false);
            }

            public void Resume(bool forForcePaint)
            {
                _parent.InvokeInUIThread(
                    () =>
                    {
                        _beforeResume();
                        if (_isSuspended)
                        {
                            _isSuspended = false;
                            var deferred = new DeferredLayoutManager();
                            _layout = deferred;
                            var x = new List<myAction>();
                            var y = new List<myAction>();
                            try
                            {
                                try
                                {
                                    while (_commandsForResume.Count > 0)
                                    {
                                        var a = _commandsForResume.Dequeue();
                                        if (forForcePaint && a.IgnoreInForcePaint)
                                        {
                                            if (a.StillValid())
                                                x.Add(a);
                                        }
                                        else
                                            a.Action();
                                    }
                                    _commandsForResume = new Queue<myAction>(1024);
                                }
                                finally
                                {
                                    _layout = null;
                                    deferred.Commit();
                                }
                                _runningCommandsForAfterResume = true;
                                try
                                {
                                    while (_commandsForAfterResume.Count > 0)
                                    {
                                        var a = _commandsForAfterResume.Dequeue();
                                        if (forForcePaint && a.IgnoreInForcePaint)
                                        {
                                            if (a.StillValid())
                                                y.Add(a);
                                        }
                                        else
                                            a.Action();
                                    }
                                }
                                finally
                                {
                                    _runningCommandsForAfterResume = false;
                                }
                                _commandsForResume = new Queue<myAction>(1024);
                            }
                            finally
                            {
                                x.ForEach(action => _commandsForResume.Enqueue(action));
                                y.ForEach(action => _commandsForAfterResume.Enqueue(action));
                            }
                        }
                    });
                _parent.RunIfFocused(() => Command.ForEach(command => command.OnUIFlushed()));
                _parent.OnResume();
            }

            static Action _beforeResume = () => { };
            public void AssertOnResumeIfOver10Commands(Action whileRunningThis)
            {
                _beforeResume =
                    () =>
                    {
                        if (_commandsForResume.Count > 10)
                            throw new Exception("Too many commands for resume");
                    };
                try
                {
                    whileRunningThis();
                }
                finally
                {
                    _beforeResume = () => { };
                }
            }

            public void AddCommandForAfterResume(Action command)
            {
                AddCommandForAfterResume(command, false);
            }

            public void AddCommandForAfterResume(Action command, bool ignoreInForcePaint)
            {
                if (!_runningCommandsForAfterResume)
                    _commandsForAfterResume.Enqueue(new myAction(command) { IgnoreInForcePaint = ignoreInForcePaint });
                else
                    _parent._mainThread.InvokeOnUIThread(command, Context.Current.CallStack);
            }


            System.Collections.Generic.Dictionary<IComparable, Action> _suspendedCommandsWithId =
                new Dictionary<IComparable, Action>(new EqualityComparer());

            class EqualityComparer : IEqualityComparer<IComparable>
            {
                public bool Equals(IComparable x, IComparable y)
                {
                    return x.CompareTo(y) == 0;
                }

                public int GetHashCode(IComparable obj)
                {
                    return obj.GetHashCode();
                }
            }

            public void AddSuspendedCommandWithId(IComparable id, Action action, SuspendedCommandStillValid suspendedCommandValid)
            {
                AddSuspendedCommandWithId(id, action, suspendedCommandValid, false);
            }

            public void AddSuspendedCommandWithId(IComparable id, Action action, SuspendedCommandStillValid suspendedCommandValid, bool ignoreInForcePaint)
            {
                if (!CheckSuspended(action)) return;
                _commandsForResume.Enqueue(new myAction(
                    delegate
                    {
                        if (_suspendedCommandsWithId.ContainsKey(id) && _suspendedCommandsWithId[id] == action)
                        {
                            if (suspendedCommandValid())
                                action();
                            _suspendedCommandsWithId.Remove(id);
                        }
                    })
                {
                    IgnoreInForcePaint = ignoreInForcePaint,
                    StillValid =
                            () =>
                            {
                                if (_suspendedCommandsWithId.ContainsKey(id) && _suspendedCommandsWithId[id] == action)
                                {
                                    if (suspendedCommandValid()) return true;
                                    _suspendedCommandsWithId.Remove(id);
                                }
                                return false;
                            }
                });
                _suspendedCommandsWithId[id] = action;
            }
            public void AddSuspendedCommandWithId(IComparable id, Action action)
            {
                AddSuspendedCommandWithId(id, action, delegate { return true; });
            }

            public void WithdrawSuspendedCommand(IComparable commandId)
            {
                _suspendedCommandsWithId.Remove(commandId);
            }

            public void Flush(bool whileBusy)
            {
                Resume(whileBusy);
                Suspend();
            }

            public void AssertLessThan(int thisManySuspendedCommands)
            {
                Should.BeLessThan(_commandsForResume.Count + _commandsForAfterResume.Count, thisManySuspendedCommands);
            }
        }

        void InvokeInUIThread(Action command)
        {
            _mainThread.InvokeOnUIThread(command, this);
        }

        void InvokeOnLogicThread(Action action)
        {
            if (Context.Current.CallStack == this)
                action();
            else
                _mainThread.InvokeOnLogicThread(action, this);
        }

        public void AttachToUIContext(CallStackClass callStack)
        {
            callStack._mainThread.AddContext(this);
            _mainThread = callStack._mainThread;
            _messageLoop = _mainThread.GetMessageLoopFor(this);
            if (_mainContext != null)
            {
                lock (_mainContext._ownedContextsSync)
                    _mainContext._ownedContexts.Remove(this);
            }
            _mainContext = callStack;
            lock (callStack._ownedContextsSync)
                callStack._ownedContexts.Add(this);
        }

        public void DetachFromUIContext()
        {
            _mainThread.RemoveContext(this);
            _mainThread = new MainThread(this);
            _messageLoop = _mainThread.GetMessageLoopFor(this);
            if (_mainContext != null)
            {
                var mc = _mainContext;
                while (mc._mainContext != null)
                    mc = mc._mainContext;
                lock (mc._ownedContextsSync)
                    mc._ownedContexts.Add(this);
                lock (_mainContext._ownedContextsSync)
                    _mainContext._ownedContexts.Remove(this);
                _mainContext = mc;
            }
        }

        public void InvokeUICommand(Action command)
        {
            InvokeInUIThread(command);
        }

        public void RunActionWithModuleController(ModuleController moduleController, Action action)
        {
            if (moduleController != null && !_loadedModules.Contains(moduleController))
                moduleController.ActivateAsAComponentOfAnApplication(action);
            else if (moduleController != null && !_eventsCallStack.Contains(moduleController.GetTask()))
            {
                _eventsCallStack.Push(moduleController.GetTask());
                try
                {
                    action();
                }
                finally
                {
                    _eventsCallStack.Pop();
                }
            }
            else
                action();
        }

        CallStackClass _mainContext;
        object _ownedContextsSync = new object();
        List<CallStackClass> _ownedContexts = new List<CallStackClass>();

        public void BeginInvoke(EventDelegate e)
        {
            _eventQue.EnqueueUnclearableCommand(e);
        }

        public void BeginInvokeDelayed(Action action)
        {
            _eventQue.EnqueueDelayedUnclearableCommand(action);
        }
    }

    delegate void EventDelegate(EventHandler eventHandler);

    class TaskRunContextNoUIWrapper : TaskRunContext
    {
        TaskRunContext _wrapped;

        public TaskRunContextNoUIWrapper(TaskRunContext wrapped)
        {
            _wrapped = wrapped;
        }

        public void DisplayForm(Action<FormContainer, FormsManager> display)
        {
        }

        public void SendCurrentForm(Action<Form> doOnForm)
        {
        }

        public void RunInContext(Action command)
        {
            command();
        }

        public void ExitApplication()
        {
            _wrapped.ExitApplication();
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
            _wrapped.ProcessSingleEvent(delegate { return handler; });
        }

        public void ForcePaint()
        {
        }

        public void RunWhileYouAreTheParentView(Action action)
        {
            action();
        }

        public void PushEventManager(Task currentEventManager)
        {
            _wrapped.PushEventManager(currentEventManager);
        }

        public Task PopEventManager()
        {
            return _wrapped.PopEventManager();
        }

        public void PushEventStack(Task currentEventManager)
        {
            _wrapped.PushEventStack(currentEventManager);
        }

        public void PopEventStack()
        {
            _wrapped.PopEventStack();
        }

        public object GetContext()
        {
            return _wrapped.GetContext();
        }

        public void InvokeOnUIThread(Action action)
        {
        }

        public void InvokeOnLogicThread(Action action)
        {
            action();
        }

        public void DoOnParentEventManagers(Action<ParentEventManagers> doThis)
        {
            _wrapped.DoOnParentEventManagers(doThis);
        }

        public void CallMeIfYouHaveATransactionalEntitiy(EntityTransactionInfo andTellMeIfLocksAreOn)
        {
            _wrapped.CallMeIfYouHaveATransactionalEntitiy(andTellMeIfLocksAreOn);
        }

        public void AddTransactionProvider(TransactionProvider provider, MonitoredDatabaseClient monitorClient)
        {
            _wrapped.AddTransactionProvider(provider, monitorClient);
        }

        public void StartTransaction(TransactionTypeStrategy transactionTypeStrategy, MonitoredDatabaseClient monitorClient)
        {
            _wrapped.StartTransaction(transactionTypeStrategy, monitorClient);
        }

        public void Commit(MonitoredDatabaseClient monitorClient)
        {
            _wrapped.Commit(monitorClient);
        }

        public void RunMonitoredCommand(Action command, TransactionRollbackDelegate callMeIfYouRollbacked)
        {
            _wrapped.RunMonitoredCommand(command, callMeIfYouRollbacked);
        }

        public void RollbackIfYouAreARootTransaction()
        {
            _wrapped.RollbackIfYouAreARootTransaction();
        }

        public void RunRecoverableMonitoredCommand(Action command, Action callMeIfYouRollbacked, bool throwExceptionIfNotRecover)
        {
            _wrapped.RunRecoverableMonitoredCommand(command, callMeIfYouRollbacked, throwExceptionIfNotRecover);
        }

        public bool InTransaction
        {
            get { return _wrapped.InTransaction; }
        }

        public IRowsSource WrapRowsSource(IRowsSource wrapMe)
        {
            return _wrapped.WrapRowsSource(wrapMe);
        }

        public void ProcessSingleEvent(EventHandlerWrapperForProcessSingleEvent eventHandlerWrapper)
        {
            _wrapped.ProcessSingleEvent(eventHandlerWrapper);
        }

        public bool IsCurrentInCallStack()
        {
            return _wrapped.IsCurrentInCallStack();
        }

        public bool IsOptimisticConcurrencyRequired()
        {
            return _wrapped.IsOptimisticConcurrencyRequired();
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

        public bool CloseForm()
        {
            return _wrapped.CloseForm();
        }

        public void RunOnCurrentTask(Action<Task> runThis)
        {
            _wrapped.RunOnCurrentTask(runThis);
        }
    }
}
