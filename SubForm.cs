using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using EnvDTE;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Flow;
using Firefly.Box.Printing.Advanced;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.UI
{
    [System.ComponentModel.ToolboxItem(true)]
    [ToolboxBitmap(typeof(System.Windows.Forms.UserControl))]
    public class SubForm : ControlBase, ISubForm
    {
        Contents _contents = new EmptyContents();
        interface Contents
        {
            void RefreshSubForm();
            void RunTask(Action<Task, Action<SubFormActivationTrigger>> runUsingThis);
            void TryFocus();
            void ShowOrHideForm(bool show, Action<bool> showAction);
            Task GetTask();
            void RefreshPartial(Action refreshOnlyRelevantStuff);
            void BeforeBindingFormToTask();
            void Close();
            void ParentTaskActivityChanged(Action reloadSubForm);
            bool CanBeParkedOnWhenIdle();
            bool ParkOnTask();
            void AddToFlow(Action add);
        }

        class EmptyContents : Contents
        {
            public void RefreshSubForm()
            {
            }

            public void RunTask(Action<Task, Action<SubFormActivationTrigger>> runUsingThis)
            {
            }

            public void TryFocus()
            {
            }

            public void ShowOrHideForm(bool show, Action<bool> showAction)
            {
            }

            public Task GetTask()
            {
                return null;
            }

            public void RefreshPartial(Action refreshOnlyRelevantStuff)
            {
            }

            public void BeforeBindingFormToTask()
            {
            }

            public void Close()
            {
            }

            public void ParentTaskActivityChanged(Action reloadSubForm)
            {
            }

            public bool CanBeParkedOnWhenIdle()
            {
                return true;
            }

            public bool ParkOnTask()
            {
                return false;
            }

            public void AddToFlow(Action add)
            {
                add();
            }
        }

        class TaskContents : Contents
        {
            SubForm _parent;
            Task _task;
            Action<SubFormActivationTrigger> _runCommand;
            Action _reloadTask;

            public TaskContents(SubForm parent, Task task, Action<SubFormActivationTrigger> runCommand, Action reloadTask)
            {
                _parent = parent;
                _task = task;
                _runCommand = runCommand;
                _reloadTask = reloadTask;
            }

            public void RefreshSubForm()
            {
                _task.RefreshSubForm(new MyTaskStateInCallStackVisitor(this));
            }

            bool _taskRunned;
            public void RunTask(Action<Task, Action<SubFormActivationTrigger>> runUsingThis)
            {
                _taskRunned = true;
                runUsingThis(_task, _runCommand);
            }

            public void TryFocus()
            {
                if (_task.View != null) _task.View.TryFocusSubform();
            }

            public void ShowOrHideForm(bool show, Action<bool> showAction)
            {
                _task.ShowOrHideForm(show, () => showAction(_taskRunned));
            }

            public Task GetTask()
            {
                return _task;
            }

            public void RefreshPartial(Action refreshOnlyRelevantStuff)
            {
                _task.RefreshSubForm(new MyTaskStateInCallStackVisitorForPartial(this, refreshOnlyRelevantStuff));
            }

            public void BeforeBindingFormToTask()
            {
            }

            public void Close()
            {
                _task.EndSubForm();
            }

            public void ParentTaskActivityChanged(Action reloadSubForm)
            {
                _task.ParentTaskOfSubFormActivityChanged(reloadSubForm);
            }

            public bool CanBeParkedOnWhenIdle()
            {
                return false;
            }

            public bool ParkOnTask()
            {
                return true;
            }

            public void AddToFlow(Action add)
            {
                add();
            }

            class MyTaskStateInCallStackVisitor : TaskStateInCallStackVisitor
            {
                TaskContents _parent;

                public MyTaskStateInCallStackVisitor(TaskContents parent)
                {
                    _parent = parent;
                }

                public void NotInCallStack()
                {
                    _parent._parent.ReloadData(false);
                }

                public void TheCurrentTask()
                {
                    if (!_parent._parent.ForceReloadDataOnRefreshSubForm && !_parent._parent._rm.HasMonitoredItems()) return;
                    _parent._task.DoWhileRecomputeIsSuspended(() => _parent._parent._rm.Do(action => _parent._reloadTask()));
                    _parent._parent._actionsForControls.HandleCommand(Command.ReloadData, new object[] { 1 }, null, handling => handling.OnThisTask(invoking => invoking.RaiseCommandToBeHandledBeforeAllOtherCommandsEvenIfNotEnabled(false, true)));
                }
            }

            class MyTaskStateInCallStackVisitorForPartial : TaskStateInCallStackVisitor
            {
                TaskContents _parent;
                Action _refreshOnlyRelevantStuff;

                public MyTaskStateInCallStackVisitorForPartial(TaskContents parent, Action refreshOnlyRelevantStuff)
                {
                    _parent = parent;
                    _refreshOnlyRelevantStuff = refreshOnlyRelevantStuff;
                }

                public void NotInCallStack()
                {
                    _parent._parent._actionsForControls.ReloadSubFormInActiveTask(_parent._parent);
                }

                public void TheCurrentTask()
                {
                    _refreshOnlyRelevantStuff();
                }
            }

        }

        [Browsable(false)]
        public bool ForceReloadDataOnRefreshSubForm { get; set; }

        public void SetTask(UIController task, Action<SubFormActivationTrigger> runTask)
        {
            SetController(task, runTask);
        }

        public void SetController(UIController task, Action<SubFormActivationTrigger> runTask)
        {
            SetController(task, runTask, () => { });
        }
        public void SetTask(UIController task, Action<SubFormActivationTrigger> runTask, Action reloadTask)
        {
            SetController(task, runTask, reloadTask);
        }

        bool _reloading;

        public void Clear()
        {
            if (_running) return;
            if (_loaded)
                _contents.Close();
            _contents = new EmptyContents();
            _trigger = SubFormActivationTrigger.Shown;
        }
        public void SetController(UIController task, Action<SubFormActivationTrigger> runTask, Action reloadTask)
        {
            if (_running)
                RaiseSubformRefresh();
            else
            {
                if (_loaded)
                    _contents.Close();
                _contents = new TaskContents(this, task.GetEngine(),
                    t =>
                    {
                        _actionsForControls.RunInFlowContext(() => runTask(t), new FlowSectionBrideToAction(f => f.SkipForward()));
                    },
                    () =>
                    {
                        _reloading = true;
                        try
                        {
                            reloadTask();
                        }
                        finally
                        {
                            _reloading = false;
                        }
                    });
            }
            if (_loaded)
            {
                _contents.ShowOrHideForm(true, taskRunned => _NotifyUIObserver(() => ReloadData(false, TryFocusOnControllerChanged && RunOnControllerChanged && GetAllowFocus())));
                if (TryFocusOnControllerChanged && !RunOnControllerChanged)
                    _TryFocus();
            }
        }

        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        [DefaultValue(ControlBorderStyle.None)]
        ControlBorderStyle _border = ControlBorderStyle.None;
        public ControlBorderStyle Border { get { return _border; } set { _border = value; } }
        myExpressionRecomputeMonitor _rm;
        bool _loaded = false;
        bool _running = false;

        void ISubForm.RefreshSubForm()
        {
            _subformRefreshRaised = false;
            _contents.RefreshSubForm();
        }

        void ISubForm.DisplaySubForm(RecomputeManager recomputeManager, bool refresh)
        {
            if (!_loaded || refresh)
                if (SubFormLoad != null) SubFormLoad(this, new EventArgs());
            if (recomputeManager != null && !_loaded)
            {
                _loaded = true;
                _rm = new myExpressionRecomputeMonitor(this);
                _rm.AttachToRecomputeManager(recomputeManager);
            }
            if (_runned && !refresh) return;
            ReloadData(false);
        }

        void ISubForm.BeforeBindingFormToTask()
        {
            _contents.BeforeBindingFormToTask();
            _trigger = SubFormActivationTrigger.Shown;
        }

        bool _subformRefreshRaised = false;
        bool _raiseSubFormRefreshWhenEnteringRow = false;
        bool _partialRefreshRaised = false;

        string ISubForm.Tag
        {
            get { return Tag == null ? null : Tag.ToString(); }
        }

        internal override void VisitSubForm(Action<ISubForm> visit)
        {
            visit(this);
        }

        public event System.EventHandler SubFormLoad;
        bool _afterRefresh;
        bool _runned;
        SubFormActivationTrigger _trigger = SubFormActivationTrigger.Shown;
        void ReloadData(bool isUserActivation, bool forceActivation = false)
        {
            if (IsDisposed || _BlockRefresh() || (isUserActivation && !Visible) || _rm == null || _running) return;

            var afterRefresh = _afterRefresh;
            _afterRefresh = false;

            _runned = true;
            _running = true;
            try
            {
                _rm.Do(callMeToStopMonitoring => _contents.RunTask((task, runCommand) =>
                    task.RunAsSubFormDisplay(() => runCommand(forceActivation ? SubFormActivationTrigger.ShownAndActivated : (isUserActivation ? SubFormActivationTrigger.UserActivation : _trigger)),
                        callMeToStopMonitoring, new mySubFormRunningState(this, forceActivation ? false : !isUserActivation, afterRefresh))));
            }
            finally
            {
                _running = false;
                _trigger = SubFormActivationTrigger.Recompute;
                if (!isUserActivation && !Visible)
                    _contents.ShowOrHideForm(false, x => { });
            }
        }

        bool _BlockRefresh()
        {
            var x = _refreshHidden;
            switch (x)
            {
                case RefreshHiddenSubform.No:
                    return !Visible;
                case RefreshHiddenSubform.Yes:
                    return false;
            }
            return _IsHiddenButNotDueToBoundToControlLayer();
        }

        public void ReloadData()
        {
            ReloadData(false);
        }

        class mySubFormRunningState : SubFormRunningState
        {
            SubForm _subformControl;
            bool _endTaskAfterEnterRow;
            bool _afterRefresh;

            public mySubFormRunningState(SubForm subformControl, bool endTaskAfterEnterRow, bool afterRefresh)
            {
                _subformControl = subformControl;
                _endTaskAfterEnterRow = endTaskAfterEnterRow;
                _afterRefresh = afterRefresh;
            }

            public bool EndTaskAfterEnterRow()
            {
                return _endTaskAfterEnterRow;
            }

            public void InitForm(Action<SubForm> init)
            {
                init(_subformControl);
            }

            public void InvokeNoData(Action invoke)
            {
                if (!_endTaskAfterEnterRow) invoke();
            }

            public bool AlwaysKeepFormVisibleAfterExit()
            {
                return true;
            }

            public void SaveDataViewForRerun(Action save)
            {
                if (!_subformControl.HideSelection)
                    save();
            }

            public void RefreshPartial(Action refreshOnlyRelevantStuff)
            {
                if (_subformControl._partialRefreshRaised) return;
                _subformControl._partialRefreshRaised = true;
                Context.Current.BeginInvoke(
                    () =>
                    {
                        _subformControl._partialRefreshRaised = false;
                        _subformControl._contents.RefreshPartial(refreshOnlyRelevantStuff);
                    });
            }

            public void ClearSavedDataViewBeforeRerun(Action clear)
            {
                if (_endTaskAfterEnterRow || _afterRefresh) clear();
            }

            public bool Reloading()
            {
                return _subformControl._reloading;
            }

            public void DisplaySubFormsBeforeEnteringRow(Action<bool> displaySubForms)
            {
                displaySubForms(_endTaskAfterEnterRow);
            }

            public Action<Action> GetCommandHandler(Command command, object[] args, Func<bool> isTaskRunning)
            {
                return doDefault =>
                {
                    if (isTaskRunning() || command != Command.RefreshSubForm || !DoesControlMatchSubformRefreshCommandArgs(_subformControl, args))
                        doDefault();
                };
            }
        }

        internal override bool _AllowTryFocus()
        {
            return _loaded;
        }

        internal override void _TryFocus()
        {
            _contents.TryFocus();
        }

        internal override void _OnVisibleChanged(bool visible)
        {
            base._OnVisibleChanged(visible);
            if (!_loaded || (visible && _actionsForControls.LoadingSubForms())) return;
            _contents.ShowOrHideForm(Visible,
                taskRunned =>
                {
                    if (!taskRunned || _isVisibleBound && _refreshHidden != RefreshHiddenSubform.Yes || _refreshHidden == RefreshHiddenSubform.No)
                        _NotifyUIObserver(() =>
                        {
                            _controlExtender.ApplyBinding();
                            ReloadData(false);
                        });
                });
        }

        void RaiseSubformRefresh()
        {
            _afterRefresh = true;
            _Raise(Command.RefreshSubForm, Tag != null ? Tag.ToString() : "", this);
        }


        class myExpressionRecomputeMonitor
        {
            RecomputeManager _manager = null;
            List<RecomputeItem> _monitoredItems = new List<WizardOfOz.Witch.Engine.RecomputeItem>();
            List<ReomputeItemChangedChecker> _monitoredItemStates = new List<WizardOfOz.Witch.Engine.ReomputeItemChangedChecker>();
            RecomputeItemClass _recomputeItem;
            ControlExpression _controlExpression;
            SubForm _parent;

            public myExpressionRecomputeMonitor(SubForm parent)
            {
                _parent = parent;
                _recomputeItem = new RecomputeItemClass(this);
                _controlExpression = new ControlExpression(this);
            }

            public bool HasMonitoredItems() { return _monitoredItems.Count > 0; }

            public void Do(Action<Action> command)
            {
                _manager.RunInContext(
                    () =>
                    {
                        _monitoredItems.Clear();
                        _monitoredItemStates.Clear();
                        if (_manager != null)
                        {
                            _manager.DoWhileMonitoringColumnQuery(new subFormMonitorItems(this),
                                x =>
                                {
                                    if (_parent._autoRefreshOnChangeOf.Count > 0)
                                    {
                                        foreach (var c in _parent._autoRefreshOnChangeOf)
                                        {
                                            var y = c.Value;
                                        }
                                        x();
                                        x = () => { };
                                    }

                                    command(x);
                                });
                        }
                        else
                            command(() => { });
                    });
            }

            class subFormMonitorItems : RecomputeListener
            {
                myExpressionRecomputeMonitor _parent;

                public subFormMonitorItems(myExpressionRecomputeMonitor parent)
                {
                    _parent = parent;
                }

                public void Do(RecomputeItem i)
                {
                    if (!_parent._monitoredItems.Contains(i))
                        _parent._monitoredItems.Add(i);
                    var s = i.GetState();
                    if (!_parent._monitoredItemStates.Contains(s))
                        _parent._monitoredItemStates.Add(s);
                }
                public void RelationRowFoundWasQueried()
                {

                }
            }

            List<Action> _disposeRMCommands = new List<Action>();
            public void AttachToRecomputeManager(RecomputeManager manager)
            {
                _disposeRMCommands.ForEach(action => action());
                if (_manager != null) _manager.RemoveControlExpression(_controlExpression);
                _manager = manager;
                _manager.AddItemToRecomputeFlow(_recomputeItem, _disposeRMCommands.Add);
                _manager.AddControlExpression(_controlExpression);
            }

            class ControlExpression : RecomputeItem
            {
                myExpressionRecomputeMonitor _parent;

                public ControlExpression(myExpressionRecomputeMonitor parent)
                {
                    _parent = parent;
                }

                public void AddStateTo(StateCollector stateCollector)
                {
                }

                public void DoCompute(bool isNewRow, bool updateOriginalValues, ContextUser contextUser)
                {
                }

                public void ExtractRecumputePathButDoNotDoCompute(bool inNoRowsState, ContextUser contextUser)
                {
                }

                bool _raiseRefreshSubFormAfterValueChangedEvents;
                public void ReComputeBecause(RecomputeItem itemChanged, ContextUser contextUser)
                {
                    if (_parent._monitoredItems.Contains(itemChanged) && _parent._parent.GetAutoRefresh(_parent._manager.RunInContext))
                        _raiseRefreshSubFormAfterValueChangedEvents = true;
                }

                public void SetOriginalValue(bool useDefaultValue, bool startOfRow)
                {
                }
                public void RestoreToStartOfRow()
                {
                }

                public bool AreYou(ColumnBase column)
                {
                    return false;
                }

                public void ReevaulateControlExpressions(ContextUser contextUser)
                {
                }

                public ReomputeItemChangedChecker GetState()
                {
                    return new DummyReomputeItemChangedChecker();
                }

                public RecomputeInfo Info { get; set; }
                public void AddToQueryRecomputePathArray(Action<ColumnBase> add)
                {

                }

                public bool AreYouFrom(IdentifierProvider identifier)
                {
                    return false;
                }

                public void ComputeControlExpressionsForNonCurrentRow(ContextUser contextUser)
                {
                }

                public void RecomputeAfterValueChangedEvents(ContextInstance ctx)
                {
                    if (!_raiseRefreshSubFormAfterValueChangedEvents) return;
                    _parent._parent.RaiseSubformRefresh();
                    _raiseRefreshSubFormAfterValueChangedEvents = false;
                }
            }
            class RecomputeItemClass : RecomputeItem
            {
                myExpressionRecomputeMonitor _parent;

                public RecomputeItemClass(myExpressionRecomputeMonitor parent)
                {
                    _parent = parent;
                }

                public void DoCompute(bool isNewRow, bool updateOriginalValues, ContextUser contextUser)
                {
                    if (!updateOriginalValues || !_parent._parent.GetAutoRefresh(_parent._manager.RunInContext)) return;
                    _parent._parent._raiseSubFormRefreshWhenEnteringRow = false;
                    foreach (var state in _parent._monitoredItemStates)
                    {
                        if (state.HasChanged())
                        {
                            _parent._parent._raiseSubFormRefreshWhenEnteringRow = true;
                            break;
                        }
                    }
                }

                public void ExtractRecumputePathButDoNotDoCompute(bool inNoRowsState, ContextUser contextUser)
                {
                }

                public void ReComputeBecause(RecomputeItem itemChanged, ContextUser contextUser)
                {
                }
                public void RestoreToStartOfRow()
                {
                }
                public void SetOriginalValue(bool useDefaultValue, bool startOfRow)
                {
                }

                public bool AreYou(ColumnBase column)
                {
                    return false;
                }

                public void ReevaulateControlExpressions(ContextUser contextUser)
                {
                }

                public ReomputeItemChangedChecker GetState()
                {
                    return new DummyReomputeItemChangedChecker();
                }

                public RecomputeInfo Info { get; set; }
                public void AddToQueryRecomputePathArray(Action<ColumnBase> add)
                {

                }

                public bool AreYouFrom(IdentifierProvider identifier)
                {
                    return false;
                }

                public void ComputeControlExpressionsForNonCurrentRow(ContextUser contextUser)
                {
                }

                public void AddStateTo(StateCollector stateCollector)
                {
                }

                public void RecomputeAfterValueChangedEvents(ContextInstance ctx)
                {
                }
            }

            internal void ForceRefreshOnDoCompute()
            {
                if (_monitoredItemStates.Count == 0) return;
                _monitoredItemStates.Clear();
                _monitoredItemStates.Add(new myChangedItemState());
            }

            class myChangedItemState : ReomputeItemChangedChecker
            {
                public bool HasChanged()
                {
                    return true;
                }
            }

        }

        internal override void AddToFlow(WizardOfOz.Witch.Engine.FlowBuilderForForm flowBuilder)
        {
            _contents.AddToFlow(() => flowBuilder.AddTask(() => _contents.GetTask(), new myFlowForRunTask(this), () => ReloadData(true)));
        }

        class myFlowForRunTask : FlowForRunTask
        {
            SubForm _parent;

            public myFlowForRunTask(SubForm parent)
            {
                _parent = parent;
            }

            public bool CheckEntireCondition(FlowMode mode, Direction direction, bool requiresTabStop)
            {
                return _parent.Visible &&
                    new FlowClass(() => _parent.GetAllowFocus(), _parent._flowMode, _parent._allowedDirection).
                        CheckEntireCondition(mode, direction, requiresTabStop) && (_parent._IsTabStop() || !requiresTabStop);
            }

            public bool CheckEnabled()
            {
                return true;
            }

            public bool ParkOnTask()
            {
                return _parent._contents.ParkOnTask();
            }

            public bool IsSameAs(FlowForRunTask flow)
            {
                var x = flow as myFlowForRunTask;
                if (x == null) return false;
                return x._parent == _parent;
            }

            public bool CanBeParkedOnWhenIdle()
            {
                return _parent._contents.CanBeParkedOnWhenIdle();
            }
        }

        FlowMode _flowMode = FlowMode.Tab;
        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        [DefaultValue(FlowMode.Tab)]
        public FlowMode FlowMode { get { return _flowMode; } set { _flowMode = value; } }

        Direction _allowedDirection = Direction.Any;
        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        [DefaultValue(Direction.Any)]
        public Direction AllowedDirection { get { return _allowedDirection; } set { _allowedDirection = value; } }

        internal virtual bool _IsTabStop()
        {
            if (BindTabStop == null)
                return TabStop;

            var x = new BooleanBindingEventArgs(TabStop);
            BindTabStop(this, x);
            return x.Value;
        }

        public event BindingEventHandler<BooleanBindingEventArgs> BindTabStop;
        public virtual event BindingEventHandler<BooleanBindingEventArgs> BindAutoRefresh;

        public event BindingEventHandler<RefreshHiddenSubformBindingEventArgs> BindRefreshHidden
        {
            add { _binding.Add("RefreshHidden", () => RefreshHidden, x => RefreshHidden = x, value); }
            remove { _binding.Remove("RefreshHidden", value); }
        }


        [Doc.PropertyDocumentation("if the control is allowed to receive focus")]
        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        [DefaultValue(true)]
        public bool AllowFocus
        {
            get { return GetAllowFocus(); }
            set
            {
                _allowFocus = value;
            }
        }

        SubFormLayout _formLayout = SubFormLayout.FitToControl;
        public SubFormLayout FormLayout
        {
            get { return _formLayout; }
            set { _formLayout = value; }
        }

        public virtual bool AutoRefresh
        {
            get { return _autoRefresh; }
            set { _autoRefresh = value; }
        }

        bool GetAutoRefresh(Action<Action> runInContext)
        {
            if (BindAutoRefresh != null)
            {
                var x = new BooleanBindingEventArgs(_autoRefresh);
                runInContext(() => BindAutoRefresh(this, x));
                _autoRefresh = x.Value;
            }
            return _autoRefresh;

        }

        bool _allowFocus = true;
        bool _autoRefresh = true;
        bool _onLoadBringToFront = true;

        bool GetAllowFocus()
        {
            if (BindAllowFocus != null)
            {
                var x = new BooleanBindingEventArgs(_allowFocus);
                BindAllowFocus(this, x);
                _allowFocus = x.Value;
            }
            return _allowFocus;
        }
        public event BindingEventHandler<BooleanBindingEventArgs> BindAllowFocus;


        internal override bool _ContainsTransparentParts()
        {
            return true;
        }

        internal override void _ApplySpecialAnchor()
        {
            if (FormLayout != SubFormLayout.AsForm || AlwaysIgnoreAdvancedAnchorOfCalledForm)
                base._ApplySpecialAnchor();

            var s = Size;
            _wasResized = () => Size != s;
        }

        bool _boundsModifiedDueToAdvancedAnchor;

        internal override void _BoundsModifiedDueToAdvancedAnchor()
        {
            _boundsModifiedDueToAdvancedAnchor = true;
        }


        Func<bool> _wasResized = () => false;
        internal override void _InternalAddItemTo(WizardOfOz.Witch.Printing.AdvancedPrinter p, Rectangle a, PaintingHelper paintingHelper)
        {
            if (DesignMode)
                p.Add(a,
                    (w, area) =>
                    {
                        w.FillRectangle(BackColor, area);
                        area.Inflate(-1, -1);
                        w.DrawRectangle(DefaultForeColor, 1, area);
                        var s = Name;
                        if (string.IsNullOrEmpty(s))
                            s = "SubForm";
                        w.DrawString(s, DefaultFont, DefaultForeColor, area,
                                     new StringDrawingProperties(ContentAlignment.MiddleCenter, false, false, false, 0, false, false, false, false));
                    });
        }

        bool _setFormBoundsAvoidRecursion;
        internal void SetFormBounds(Size formSize, Action<Rectangle> setBounds, bool isResize, bool isInitial)
        {
            if (_setFormBoundsAvoidRecursion) return;

            switch (FormLayout)
            {
                case SubFormLayout.WithinControl:
                    if (isResize || _wasResized())
                    {
                        if (isInitial)
                        {
                            var b = new Rectangle(Location, formSize);
                            b.Intersect(new Rectangle(Location, _controlExtender.GetOriginalSize()));
                            setBounds(b);
                        }
                        else
                            setBounds(Bounds);
                    }
                    else
                    {
                        var b = new Rectangle(Location, formSize);
                        b.Intersect(Bounds);
                        setBounds(b);
                    }
                    break;
                case SubFormLayout.AsForm:
                    if (AlwaysIgnoreAdvancedAnchorOfCalledForm && (isResize || _boundsModifiedDueToAdvancedAnchor))
                        setBounds(Bounds);
                    else
                    {
                        setBounds(new Rectangle(Bounds.Location, formSize));
                        SetSizeAvoidRecursion(formSize);
                    }
                    break;
                default:
                    var b1 = Bounds;
                    if (Dock == DockStyle.Left || Dock == DockStyle.Right) b1.Width--;
                    if (Dock == DockStyle.Right) b1.X++;
                    if (Dock == DockStyle.Top || Dock == DockStyle.Bottom) b1.Height--;
                    if (Dock == DockStyle.Bottom) b1.Y++;
                    setBounds(b1);
                    break;
            }
        }

        internal void SetSizeAvoidRecursion(Size newSize)
        {
            _setFormBoundsAvoidRecursion = true;
            try
            {
                Size = newSize;
            }
            finally
            {
                _setFormBoundsAvoidRecursion = false;
            }
        }

        internal static bool DoesControlMatchSubformRefreshCommandArgs(IControl control, object[] args)
        {
            if (args.Length == 0) return false;
            if (args.Length > 1) return args[1] == control;
            var result = false;
            control.VisitSubForm(
                sf =>
                {
                    var arg1 = args[0].ToString().Trim();
                    result = arg1 != "" && string.Equals(sf.Tag, arg1, StringComparison.InvariantCultureIgnoreCase);
                });
            return result;
        }

        public bool HideSelection { get; set; }

        internal bool IsRunning
        {
            get { return _running; }
        }

        public bool OnLoadBringToFront
        {
            get { return _onLoadBringToFront; }
            set { _onLoadBringToFront = value; }
        }

        List<ColumnBase> _autoRefreshOnChangeOf = new List<ColumnBase>();
        public void BindRefreshToColumnChange(params ColumnBase[] cols)
        {
            _autoRefreshOnChangeOf = new List<ColumnBase>(cols);
        }

        internal override ControlLayer _GetLayer()
        {
            return ContainerControlLayer.Instance;
        }

        RefreshHiddenSubform _refreshHidden = RefreshHiddenSubform.YesIfAttachedToHiddenControl;

        public RefreshHiddenSubform RefreshHidden
        {
            get { return _refreshHidden; }
            set
            {
                _refreshHidden = value;
                if (_loaded && _isVisibleBound && !Visible && _refreshHidden == RefreshHiddenSubform.Yes)
                    _NotifyUIObserver(() => ReloadData(false));
            }
        }


        public SubForm()
        {
            TryFocusOnControllerChanged = true;
        }

        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        [DefaultValue(true)]

        public bool TryFocusOnControllerChanged { get; set; }


        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        [DefaultValue(false)]

        public bool RunOnControllerChanged { get; set; }

        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        [DefaultValue(false)]
        public bool AlwaysIgnoreAdvancedAnchorOfCalledForm { get; set; }

        internal void SetMockForm(FormForUIController mockUiForm)
        {
            _contents = new FormContents(this, mockUiForm);
        }

        class FormContents : Contents
        {
            SubForm _parent;
            FormForUIController _form;

            public FormContents(SubForm parent, FormForUIController form)
            {
                _parent = parent;
                _form = form;
            }

            public void RefreshSubForm()
            {
            }

            public void RunTask(Action<Task, Action<SubFormActivationTrigger>> runUsingThis)
            {
            }

            public void TryFocus()
            {
            }

            public void ShowOrHideForm(bool show, Action<bool> showAction)
            {
            }

            public Task GetTask()
            {
                return null;
            }

            public void RefreshPartial(Action refreshOnlyRelevantStuff)
            {
            }

            public void BeforeBindingFormToTask()
            {
                _form.InitializeAsSubForm(_parent);
                var f = _parent.FindForm();
                if (f != null)
                    f.Controls.Add(_form.GetForm());
                _form.GetForm().BringToFront();
                _form.GetForm().Location = _parent.Location;
                _form.SetAsSameLevelForm();
                _form.BeforeBindingFormToTask();
            }

            public void Close()
            {
            }

            public void ParentTaskActivityChanged(Action reloadSubForm)
            {
            }

            public bool CanBeParkedOnWhenIdle()
            {
                return false;
            }

            public bool ParkOnTask()
            {
                return true;
            }

            public void AddToFlow(Action add)
            {
            }
        }

        public virtual void SetForm(Form form)
        {
            SetMockForm(form);
        }

        void ISubForm.ParentTaskActivityChanged()
        {
            _contents.ParentTaskActivityChanged(() => ReloadData(false));
        }

        void ISubForm.ForceRefreshOnDoCompute()
        {
            if (_rm == null) return;
            _rm.ForceRefreshOnDoCompute();
        }

        void ISubForm.ParentTaskRowEntered()
        {
            if (_raiseSubFormRefreshWhenEnteringRow)
            {
                if (_subformRefreshRaised) return;
                _subformRefreshRaised = true;
                Context.Current.BeginInvoke(
                    () =>
                    {
                        _subformRefreshRaised = false;
                        RaiseSubformRefresh();
                    });
            }
            _raiseSubFormRefreshWhenEnteringRow = false;
        }
    }

    public enum SubFormLayout
    {
        FitToControl,
        WithinControl,
        AsForm
    }

    interface SubFormRunningState
    {
        bool EndTaskAfterEnterRow();
        void InitForm(Action<SubForm> init);
        void InvokeNoData(Action invoke);
        bool AlwaysKeepFormVisibleAfterExit();
        void SaveDataViewForRerun(Action save);
        void RefreshPartial(Action refreshOnlyRelevantStuff);
        void ClearSavedDataViewBeforeRerun(Action clear);
        bool Reloading();
        void DisplaySubFormsBeforeEnteringRow(Action<bool> displaySubForms);
        Action<Action> GetCommandHandler(Command command, object[] args, Func<bool> isTaskRunning);
    }

    class NotSubFormState : SubFormRunningState
    {
        public static SubFormRunningState Instance = new NotSubFormState();

        NotSubFormState()
        {

        }
        public bool EndTaskAfterEnterRow()
        {
            return false;
        }

        public void InitForm(Action<SubForm> init)
        {
        }

        public void InvokeNoData(Action invoke)
        {
            invoke();
        }

        public bool AlwaysKeepFormVisibleAfterExit()
        {
            return false;
        }

        public void SaveDataViewForRerun(Action save)
        {
        }

        public void RefreshPartial(Action refreshOnlyRelevantStuff)
        {
        }

        public void ClearSavedDataViewBeforeRerun(Action clear)
        {
        }

        public bool Reloading()
        {
            return false;
        }

        public void DisplaySubFormsBeforeEnteringRow(Action<bool> displaySubForms)
        {
            displaySubForms(true);
        }

        public Action<Action> GetCommandHandler(Command command, object[] args, Func<bool> isTaskRunning)
        {
            return doDefault => doDefault();
        }
    }

    public enum SubFormActivationTrigger
    {
        Shown,
        UserActivation,
        Recompute,
        ShownAndActivated
    }

    interface TaskStateInCallStackVisitor
    {
        void NotInCallStack();
        void TheCurrentTask();
    }

    public enum RefreshHiddenSubform
    {
        No,
        YesIfAttachedToHiddenControl,
        Yes
    }
}
