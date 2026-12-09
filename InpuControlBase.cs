using System;
using System.CodeDom;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Engine;
using Firefly.Box.Flow;
using Firefly.Box.Testing;
using Firefly.Box.UI.Designer;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.UI;
using WizardOfOz.Witch.UI.Designer;
using Control = System.Windows.Forms.Control;
using Text = Firefly.Box.Text;
using TreeView = Firefly.Box.UI.TreeView;

namespace Firefly.Box.UI
{
    namespace Advanced
    {
        /// <summary>
        /// Represents the base class for all the control that can be bidirectionally bound to columns.
        /// </summary>
        [System.ComponentModel.ToolboxItem(false)]
#if NET6_0_OR_GREATER
    [System.ComponentModel.Design.Serialization.DesignerSerializer(
        "Firefly.Box.UI.Designer.Server.ControlWithDataSerializer, Firefly.Box.UI.Designer.Server",
        typeof(System.ComponentModel.Design.Serialization.CodeDomSerializer))]
#else
        [System.ComponentModel.Design.Serialization.DesignerSerializer(typeof(ControlWithDataSerializer),
            typeof(System.ComponentModel.Design.Serialization.CodeDomSerializer))]
#endif

        public abstract class InputControlBase : TextControlBase
        {
            public InputControlBase()
            {
                _readOnly = new Property<bool>(value => _ReadOnlyChanged(), false, false);
                
            }

            internal override void AddProperties(PropertiesCollector collector)
            {
                base.AddProperties(collector);

                collector.AddProperties(_readOnly);
            }

            internal override void _DoOnColumn(Action<ColumnControl> doOnColumnControl)
            {
                doOnColumnControl(new ColumnControlClass(this));
            }

            internal override void AddToFlow(FlowBuilderForForm flowBuilder)
            {
                _data.DoOnColumn(col => flowBuilder.AddColumn(col, new myControlForFlow(this)),
                    () =>
                    {
                        if (_AllowFocusWithoutBoundColumn())
                            flowBuilder.AddControl(new myControlForFlow(this));
                    });
            }

            internal virtual bool _AllowFocusWithoutBoundColumn()
            {
                return false;
            }

            internal sealed override void ExpandOnDoubleClick(Action<bool> expand)
            {
                if (_ShouldExpandOnDoubleClick())
                    expand(_isActiveControl || AllowFocus);
            }

            internal virtual bool _ShouldExpandOnDoubleClick()
            {
                return false;
            }

            internal override void _OnVisibleChanged(bool visible)
            {
                _DoUnlessInGridPaintingState(
                    () =>
                    {
                        if (!visible && _isActiveControl)
                            _actionsForControls.AutoSkipToNextControl(' ');
                    });
                base._OnVisibleChanged(visible);
            }
            internal override void _OnEnabledChanged(bool enabled)
            {
                _DoUnlessInGridPaintingState(
                    () =>
                    {
                        if (!enabled && _isActiveControl)
                            _actionsForControls.AutoSkipToNextControl(' ');
                    });
                base._OnEnabledChanged(enabled);
            }

            Property<bool> _readOnly;
            [Doc.PropertyDocumentation("if the control's data can be changed")]

            [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
            [DefaultValue(false)]
            public virtual bool ReadOnly { get { return _readOnly.Value; } set { _readOnly.Value = value; } }
            [AllowChangeInBrowseDoc]
            internal class AllowChangeInBrowseDoc : Doc.PropertyDocumentationAttribute
            {
                public AllowChangeInBrowseDoc()
                    : base("if changes to the data can be made even if the {0}'s {1} is set to {2}",
                        typeof(UIController), new object[] { typeof(UIController), "Activity" }, Activities.Browse)
                {
                }
            }
            [DefaultValue(false)]
            [WizardOfOz.Witch.UI.Designer.DataCategory]
            bool _allowChangeInBrowse = false;
            public virtual bool AllowChangeInBrowse
            {
                get { return _allowChangeInBrowse; }
                set
                {
                    _allowChangeInBrowse = value;
                }
            }

            bool GetAllowFocus(bool noData)
            {
                if (_actionsForControls.FocusIsAllowedForAllControls()) return true;
                return _controlExtender.GetAllowFocus(noData);
            }

            [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
            [DefaultValue(false)]
            public bool AllowFocusWhenNoRows
            {
                get { return _controlExtender.AllowFocusWhenNoRows; }
                set { _controlExtender.AllowFocusWhenNoRows = value; }
            }

            [Doc.PropertyDocumentation("if the control is allowed to receive focus")]
            [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
            [DefaultValue(true)]
            public bool AllowFocus
            {
                get { return GetAllowFocus(false); }
                set
                {
                    _controlExtender.AllowFocus = value;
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

            
            /// <summary>
            /// Occurs when the value in the control changes.
            /// </summary>
            public virtual event Action Change { add { _change.e += value; } remove { _change.e -= value; } }

            FlowEvent _change = new FlowEvent();
            FlowEvent _enter = new FlowEvent();
            FlowEvent _leave = new FlowEvent();
            FlowEvent _inputValidation = new FlowEvent();

            internal override void _DoDrop(DragEventArgs args)
            {
                if (!_InvokeDragDropCommandAndReturnTrueIfHandled() && _isActiveControl)
                    _InvokeUIPlatformCommand(() => InternalVirtualOnDragDrop(args));
            }

            internal virtual void InternalVirtualOnDragDrop(DragEventArgs drgevent)
            {
            }

            [Doc.DontKnowHowToDocument]
            public new virtual event Action Enter { add { _enter.e += value; } remove { _enter.e -= value; } }
            public new virtual event Action Leave { add { _leave.e += value; } remove { _leave.e -= value; } }
            public virtual event Action InputValidation { add { _inputValidation.e += value; } remove { _inputValidation.e -= value; } }

            ControlData _data = ControlData.Null;

            internal void SetData(ControlData data)
            {
                _data = data ?? ControlData.Null;
                DoInvalidate();
            }
            internal ControlData GetData()
            {
                return _data;
            }

            internal sealed override void RemoveDisplayedDataFromControls(bool entityColumnsOnly = false)
            {
                if (_data != ControlData.Null && (!entityColumnsOnly || (_data.Column != null && _data.Column.Entity != null)))
                    YouHaveDataAndRemoveDisplayedDataFromYourControl();
            }
            internal virtual void YouHaveDataAndRemoveDisplayedDataFromYourControl()
            {

            }

            internal class mySerializationHelper : WizardOfOz.Witch.UI.Designer.ContainerSerializationHelper
            {
                InputControlBase _parent;

                public mySerializationHelper(InputControlBase parent)
                {
                    _parent = parent;
                }

                public void FillTree(DataDesignerTreeNode treeView, string[] currentValue, GetTypeByTypeName getTypeByName, Action<SelectTypeHelper> selectType)
                {
                    System.Windows.Forms.Control c = _parent;
                    WizardOfOz.Witch.UI.Designer.FormForDesignerSerialization form = null;
                    while (c != null && ((form = c as WizardOfOz.Witch.UI.Designer.FormForDesignerSerialization)) == null)
                    {
                        c = c.Parent;
                    }
                    if (form != null)
                        form.Helper.FillTree(treeView, currentValue, getTypeByName, selectType);
                }

                public void DoOnField(string memberName, GetTypeByTypeName getTypeByName, Action<Type> doOnField)
                {

                }

                public void AddControlTypeChange(string controlName, Type targetType)
                {
                }

                public void PerformControlTypeChange(CodeTypeDeclaration declaration, System.ComponentModel.Design.Serialization.IDesignerSerializationManager manager)
                {
                }
            }

            internal override string _VirtualGetText()
            {
                if (DesignMode)
                    return _data == ControlData.Null ? _GetTextPropertyValue() : _data.StringToDisplay();
                return GetCurrentText();
            }

            internal virtual string GetCurrentText()
            {
                return _GetTextPropertyValue();
            }

            internal bool _valueWasChanged = false;

            void EndEditing(DoAfterEditingEnded andDo, bool stopOnInvalidInput, bool delayValueChange)
            {
                ExitEditing();
                try
                {
                    _EndEditing(delayValueChange);
                }
                catch (InvalidInputException)
                {
                    _UndoEditing();
                    if (stopOnInvalidInput)
                    {
                        BeginEditing(false);
                        return;
                    }
                    else
                        Context.Current.CallStack.ClearEvents();
                }
                catch (FlowAbortException e)
                {
                    e.DoYourStuff();
                    BeginEditing(true);
                    return;
                }
                finally
                {
                    _InvokeUIPlatformCommand(DoInvalidate);
                }
                try
                {
                    andDo(() => BeginEditing(false), MakeActive);
                }
                catch (FlowAbortException e)
                {
                    BeginEditing(true);
                    throw;
                }
            }

            internal virtual void _EndEditing(bool delayValueChange)
            {
            }

            Action _invokeExpand = delegate { };
            public void InvokeExpand()
            {
                try
                {
                    InitExpand();
                    
                        _invokeExpand();
                }
                catch (FlowAbortException e)
                {
                    e.DoYourStuff();
                    return;
                }
            }

            bool _wasBound;
            bool _expandInit = false;
            internal override void _AddDataViewElements(DataViewElementsCollector toMe)
            {
                base._AddDataViewElements(toMe);

                if (_data != null)
                    _data.DoOnColumn(
                        delegate(ColumnBase dataAsColumn)
                        {
                            toMe.AddColumnControl(dataAsColumn, new ColumnControlClass(this));
                            if (_wasBound)
                                return;
                            _wasBound = true;
                            internalInitExpand(dataAsColumn);
                        }, delegate
                        {

                        });
            }

            void InitExpand()
            {
                if (_expandInit)
                    return;
                if (_data != null)
                    _data.DoOnColumn(c=> internalInitExpand(c),delegate { });
            }
            private void internalInitExpand(ColumnBase dataAsColumn)
            {
                if (_expandInit)
                    return;
                _expandInit = true;
                if (Expand != null)
                    dataAsColumn.Expand += Expand;
                _invokeExpand = delegate { dataAsColumn.DoExpand(delegate { }, () => { }); };
            }

            class ColumnControlClass : ColumnControl
            {
                InputControlBase _parent;

                public ColumnControlClass(InputControlBase parent)
                {
                    _parent = parent;
                }

                public void EndEditing(DoAfterEditingEnded andDo, bool beforeExpand, bool beforeUndo)
                {
                    _parent.EndEditing(
                        (restartEditing, stayFocused) =>
                        {
                            if (!beforeUndo)
                                _parent._EditingEndedWithoutLeave();
                            andDo(restartEditing, stayFocused);
                        }, true, beforeExpand || beforeUndo);
                }

                public void Notify(Browse browse, Action UserStartedEditing)
                {
                    _parent._browse = browse;
                    _parent._userStartedEditing = UserStartedEditing;
                }

                public void SetBrowseState(bool on)
                {
                    _parent._SetBrowseState(on);
                }

                public void VisitTextBox(Firefly.Box.UI.Advanced.DoOnTextBox doOnTextBox)
                {
                    _parent.VisitTextBox(doOnTextBox);
                }

                public void ToggleExpand()
                {
                    _parent.ToggleExpand();
                }


                public void DoColumnChange()
                {
                    if (!_parent._templateMode)
                        _parent._change.Do();
                }

                public ControlBase GetControlBase()
                {
                    return _parent;
                }

                public void HandleKey(Keys keys, Action dispatchToWindows, Action raiseKey, Action invokeKey)
                {
                    if (_parent._ConsumeKey(keys))
                    {
                        dispatchToWindows();
                        return;
                    }
                    _parent._PerformActionBeforeKeyIsHandled(keys);
                    KeyStrategy strategy;
                    if (!_parent._IgnoreUserInput() &&
                        _parent._keyListeners.TryGetValue(_parent.MatchRightToLeft(keys), out strategy) && strategy.HasSomethingToDo())
                        strategy.Do(invokeKey, raiseKey);
                    else if (_parent.SkipControllerHandlersForKey(keys))
                        dispatchToWindows();
                    else
                        raiseKey();
                }

                public void CheckKeyContext(KeyContextResult result)
                {
                    if (_parent.IsTextBox())
                        result.TextBoxEditing();
                }

                public void UndoEditing()
                {
                    _parent._UndoEditing();
                }

                public WizardOfOz.Witch.Engine.ControlForFlow GetFlowChecker()
                {
                    return new myControlForFlow(_parent);
                }

                public void HandleExitCommand(Action doDefault)
                {
                    _parent._HandleExitCommand(doDefault);
                }

                public void DoOnColumn(Action<ColumnBase> action)
                {
                    _parent._data.DoOnColumn(action, delegate { });
                }

                public void VisitTreeView(Action<TreeView> action)
                {
                    _parent.VisitTreeView(action);
                }

                public void RefreshData()
                {
                    _parent.RefreshData();
                }

                public void SetTemplateMode(bool on)
                {
                    _parent._templateMode = on;
                    _parent._ReadOnlyChanged();
                }

                public void Reactivate()
                {
                    _parent._Reactivate();
                }

                public void VisitButton(Action<Button> doOnButton)
                {
                    _parent._VisitButton(doOnButton);
                }

                public void VisitRichTextBox(Action<System.Windows.Forms.RichTextBox> doOnTextBox)
                {
                    _parent._VisitRichTextBox(doOnTextBox);
                }

                public void HandleChar(char c, Action dispatchToWindows)
                {
                    _parent._HandleChar(c, dispatchToWindows);
                }

                public void ClearDefaultData()
                {
                    _parent.ClearDefaultData();
                }

                public void InvokeHelpRequested(Action invokeOnForm)
                {
                    _parent._InvokeUIPlatformCommand(() => _parent.OnHelpRequested(new HelpEventArgs(MousePosition)));
                }

                public void ValueChangedFromExpand()
                {
                    _parent._ValueChangedWithoutCommitting();
                    _parent._ValueChangedFromExpand();
                }

                public IControl GetIControl()
                {
                    return _parent;
                }
            }

            internal virtual void _ValueChangedFromExpand()
            {

            }

            internal virtual void ClearDefaultData()
            {
            }


            protected virtual bool SkipControllerHandlersForKey(Keys keys)
            {
                return false;
            }

            bool _checkingLock = false;

            internal void _HandleChar(char c, Action dispatchToWindows)
            {
                if (_ModifyOnKeyPress(c))
                {
                    if (_checkingLock) return;
                    _checkingLock = true;
                    try
                    {
                        _RunBeforeUserStartsEditing();
                    }
                    finally
                    {
                        _checkingLock = false;
                    }
                }
                dispatchToWindows();
            }

            internal virtual bool _ModifyOnKeyPress(char c)
            {
                return false;
            }

            internal virtual void _PerformActionBeforeKeyIsHandled(Keys keys)
            {
            }

            internal virtual void _VisitRichTextBox(Action<System.Windows.Forms.RichTextBox> doOnTextBox)
            {
            }

            internal virtual void _VisitButton(Action<Button> doOnButton)
            {
            }

            internal virtual bool _ForceAsParkedControl()
            {
                return false;
            }

            internal abstract void RefreshData();

            class myControlForFlow : ControlForFlow
            {
                InputControlBase _parent;

                public myControlForFlow(InputControlBase parent)
                {
                    _parent = parent;
                }

                public bool CheckEnabled()
                {
                    return _parent.GetAllowFocus(false);
                }

                public void DoValidating()
                {
                    if (!_parent._templateMode)
                        _parent._inputValidation.Do();
                }

                public void ActivateTemplateMode(Action selectionSucceeded)
                {
                    if (!_parent.IsVisibleAndEnabled() || !_parent._AllowFocusInTemplateMode()) return;

                    selectionSucceeded();
                    StartEditing();
                }

                public bool AreYou(WizardOfOz.Witch.UI.IControl thisControl)
                {
                    return thisControl.AreYou(_parent);
                }

                public void ExitEditing()
                {
                    _parent.ExitEditing();
                }

                public void SaveYourDataAndDo(Action what, Action gotoNextControl)
                {
                    _parent.EndEditing(
                        (restartEditing, stayFocused) =>
                        {
                            what();
                            if (_parent._IsTabStop())
                                restartEditing();
                            else
                                gotoNextControl();
                        }, false, false);
                }

                void StartEditing()
                {
                    _parent._valueWasChanged = false;
                    _parent.BeginEditing(false);
                    _parent._Enter();
                    _parent.DoInvalidate();
                }

                FlowClass GetFlowClass(bool noData)
                {
                    return new FlowClass(() => _parent.GetAllowFocus(noData), _parent._flowMode, _parent._allowedDirection);
                }

                public void Activate(FlowMode mode, Direction direction, bool requiresTabStop, bool noData, Action duplicateIndexCheck, Action activationSucceeded, Action<Action> runInputValidation, Action<Action, FlowActionVisitor> runInFlowContext)
                {
                    Action park =
                        delegate
                        {
                            _parent._enter.Do();
                            activationSucceeded();
                            StartEditing();
                        };

                    var fc = GetFlowClass(noData);

                    Func<FlowMode, Direction, bool> canActivate = (flowMode, flowDirection) =>
                        _parent.IsVisibleAndEnabled() && fc.CheckEntireCondition(flowMode, flowDirection, requiresTabStop) && (_parent._IsTabStop() || !requiresTabStop);

                    if (canActivate(mode, direction))
                        park();
                    else if (!noData)
                        try
                        {
                            runInputValidation(DoValidating);
                            duplicateIndexCheck();
                        }
                        catch (FlowAbortException e)
                        {
                            e.DoYourStuff();
                            var doThrow = true;
                            runInFlowContext(
                                () =>
                                {
                                    if (canActivate(FlowMode.Tab, Direction.Any))
                                    {
                                        doThrow = false;
                                        park();
                                    }
                                }, new FlowSectionBrideToAction(v => { if (direction == Direction.Forward) v.TabBackward(); else v.TabForward(); }));
                            if (doThrow)
                                throw;
                        }
                }

                public void Leave(bool stopOnInvalidInput, bool forceInputValidation, bool performControlLeave, bool forceDuplicateIndexCheck,
                    Action performDupIndexCheckAndThrowExceptionIfFailed, Action andDo)
                {
                    var valueWasChanged = _parent._valueWasChanged;
                    _parent.EndEditing(
                        (restartEditing, stayFocused) =>
                        {
                            if (!_parent._templateMode)
                            {
                                if (forceInputValidation || valueWasChanged)
                                    DoValidating();
                                if (performControlLeave)
                                    _parent._leave.Do();
                                if (forceDuplicateIndexCheck || valueWasChanged)
                                {
                                    try
                                    {
                                        performDupIndexCheckAndThrowExceptionIfFailed();
                                    }
                                    catch (FlowAbortException e)
                                    {
                                        e.DoYourStuff();
                                        _parent._enter.Do();
                                        StartEditing();
                                        return;
                                    }
                                }
                            }
                            andDo();
                        }, stopOnInvalidInput, false);
                }

                public bool LeaveColumnWithFlowBackwardInExpand()
                {
                    return _parent._restartedEditingDueToFlowAbortException;
                }

                public bool CanYouExpandBefore()
                {
                    return !_parent._templateMode && GetFlowClass(false).CanYouExpandBefore();
                }

                public bool CanYouExpandAfter()
                {
                    return !_parent._templateMode && GetFlowClass(false).CanYouExpandAfter();
                }

                public bool IsEditable()
                {
                    return !_parent._GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode();
                }
            }

            internal virtual bool _AllowFocusInTemplateMode()
            {
                return true;
            }

            bool IsVisibleAndEnabled()
            {
                if (!Visible) return false;

                var parent = Parent;
                while (parent != null)
                {
                    var parentAsControlBase = parent as ControlBase;
                    if (parentAsControlBase != null && !parentAsControlBase.Visible) return false;
                    parent = parent.Parent;
                }
                return Enabled;
            }

            internal virtual bool _IsTabStop()
            {
                if (BindTabStop == null)
                    return _TabStop();

                var x = new BooleanBindingEventArgs(_TabStop());
                BindTabStop(this, x);
                return x.Value;
            }

            internal virtual bool _TabStop()
            {
                return TabStop;
            }

            void ExitEditing()
            {
                _restartedEditingDueToFlowAbortException = false;
                _suspendManager.AddCommandForResume(
                    () =>
                    {
                        if (IsDisposed) return;
                        _UnFocus();
                    }, () => !IsDisposed, true);
                _actionsForControls.SetNoActiveControl();
                _InvokeUIPlatformCommand(DoInvalidate);
                _isActiveControl = false;
                _Leave();
            }

            bool _restartedEditingDueToFlowAbortException;
            void BeginEditing(bool restartEditingDueToFlowAbortException)
            {
                if (!IsVisibleAndEnabled())
                {
                    _actionsForControls.AutoSkipToNextControl(' ');
                    return;
                }

                _restartedEditingDueToFlowAbortException = restartEditingDueToFlowAbortException;
                MakeActive();
            }

            void MakeActive()
            {
                _isActiveControl = true;
                _NotifyUIObserver(() => _NotifyContainerIAmTheActiveControl());

                ReadOnly = _binding.EvaluateBoolBinding("ReadOnly", ReadOnly);
                _EvaluateFormat();

                _suspendManager.AddCommandForResume(
                    () =>
                    {
                        if (!_isActiveControl || IsDisposed) return;
                        _ActivateBeforeFocus();
                        _actionsForControls.RequestFocusedControlChange(_Focus);
                    }, () => !IsDisposed, true);
            }

            internal virtual void _EvaluateFormat()
            {
            }

            internal virtual void _Leave()
            {
            }

            internal virtual void _Enter()
            {
            }

            internal void _NotifyContainerIAmTheActiveControl()
            {
                _actionsForControls.NotifyActiveControlChanged(this, _EnableControlCommands);
            }

            internal virtual bool _IgnoreUserInput()
            {
                return false;
            }

            internal bool CheckIgnoreUserInput()
            {
                return !_templateMode && !DesignMode && (ReadOnly || (_browseState && !_allowChangeInBrowse));
            }

            internal void AssertIgnoreUserInput(bool b)
            {
                _IgnoreUserInput().ShouldBe(b);
            }

            internal virtual void ToggleExpand()
            {
            }
            internal virtual void VisitTextBox(Firefly.Box.UI.Advanced.DoOnTextBox doOnTextBox)
            {
            }

            internal Browse _browse = delegate { throw new Error.DidNotAnticipateThis(); };

            internal override void _RequestFocus(Action runIfSucceeded)
            {
                _BringFocusToForm(bringFocusToControl => bringFocusToControl(runIfSucceeded));
            }

            internal override void _RequestFocusAndDoWhenFormIsActive(Action doThis)
            {
                _BringFocusToForm(bringFocusToControl => { bringFocusToControl(delegate { }); doThis(); });
            }

            internal override void _TryFocus()
            {
                _actionsForControls.RunActionWhichMayCauseAFocusChange(focusForm => focusForm(bringFocusToControl => bringFocusToControl(() => { })), this, true);
            }

            public void TryFocus(Action runAfterFocused)
            {
                _RequestFocus(runAfterFocused);
            }

            internal virtual string _GetInputValue()
            {
                throw new Error.DidNotAnticipateThis();
            }

            bool _browseState;
            internal bool _GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode()
            {
                return !_templateMode && (ReadOnly || _browseState && !_allowChangeInBrowse);
            }

            internal bool _RaiseControlValueChangedWhenReadOnly() { return _browseState && _allowChangeInBrowse; }

            internal virtual bool _GetBrowseState()
            {
                return _browseState && _GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode();
            }
            void _SetBrowseState(bool on)
            {
                _browseState = on;
                _ReadOnlyChanged();
            }

            internal virtual void _ReadOnlyChanged()
            {
            }

            internal void _ValueChangedWithoutCommitting()
            {
                _InvokeActionAndReturnTrueIfHandled(Command.ControlValueChanged);
                _valueWasChanged = true;
            }

            internal void _ValueChangedAndCommitted()
            {
                _InvokeActionAndReturnTrueIfHandled(Command.ControlValueChanged);
                _actionsForControls.ControlEditingEndedWithoutLeave();
                if (!GetAllowFocus(false))
                    _Raise(Command.GoToNextControl);
            }

            internal void _RunBeforeUserStartsEditing()
            {
                _data.DoOnColumn(delegate(ColumnBase columnBase)
                                     {
                                         if (columnBase.OnChangeMarkRowAsChanged)
                                             _NotifyUIObserver(_userStartedEditing);
                                     }, delegate { });
            }
            internal virtual void _ActivateBeforeFocus()
            {
            }

            internal virtual void _Focus()
            {
                Select();
            }

            Keys MatchRightToLeft(Keys k)
            {
                if (!GetRightToLeft())
                    return k;
                switch (k)
                {
                    case Keys.Right:
                        return Keys.Left;
                    case Keys.Left:
                        return Keys.Right;
                }
                return k;
            }
            internal delegate bool ConditionDelegate();
            Dictionary<Keys, KeyStrategy> _keyListeners = new Dictionary<Keys, KeyStrategy>();
            internal void AddKeyListener(Keys keys, Action whatToDo, ConditionDelegate condition)
            {
                KeyStrategy strategy;
                if (!_keyListeners.TryGetValue(keys, out strategy))
                {
                    strategy = new KeyStrategy();
                    _keyListeners.Add(keys, strategy);
                }
                strategy.AddAction(whatToDo, condition);
            }
            internal void AddKeyListener(Keys keys, Action whatToDo)
            {
                AddKeyListener(keys, whatToDo, delegate()
                                                   {
                                                       return true;
                                                   });
            }
            internal void AddKeyListener(Keys keys)
            {
                AddKeyListener(keys, (Action)null);
            }
            internal void AddKeyListener(Keys keys, ConditionDelegate condition)
            {
                AddKeyListener(keys, (Action)null, condition);
            }

            class KeyStrategy
            {
                List<KeyActions> _actions = new List<KeyActions>();
                public void AddAction(Action whatToDo, ConditionDelegate condition)
                {
                    _actions.Add(new KeyActions(whatToDo, condition));
                }
                class KeyActions
                {
                    Action _whatToDo;
                    ConditionDelegate _condition;
                    public KeyActions(Action whatToDo, ConditionDelegate condition)
                    {
                        _whatToDo = whatToDo;
                        _condition = condition;
                    }

                    public bool IsEnabled()
                    {
                        return _condition();
                    }

                    public void Do(Action doDefaultWindowsAction, Action letFrameworkHandle)
                    {
                        if (IsEnabled())
                        {
                            if (_whatToDo != null)
                                _whatToDo();
                            else
                                doDefaultWindowsAction();
                        }
                        else
                            letFrameworkHandle();
                    }
                }

                public bool HasSomethingToDo()
                {
                    foreach (KeyActions action in _actions)
                    {
                        if (action.IsEnabled())
                            return true;
                    }
                    return false;
                }

                public void Do(Action doDefaultWindowsAction, Action letFrameworkHandle)
                {
                    bool doWindowsDefault = false;
                    bool letFramework;

                    foreach (KeyActions action in _actions)
                    {
                        letFramework = false;
                        action.Do(
                            delegate
                            {
                                doWindowsDefault = true;
                            },
                            delegate
                            {
                                letFramework = true;
                            });
                        if (doWindowsDefault)
                        {
                            doDefaultWindowsAction();
                            return;
                        }
                        if (!letFramework)
                            return;
                    }
                    letFrameworkHandle();
                }
            }

            internal override bool HandleMouseDownAndReturnTrueToCancelMouseMessage(BringFocusToControl bringFocusToControl, Control clickedControl, Point location)
            {
                if (base.HandleMouseDownAndReturnTrueToCancelMouseMessage(bringFocusToControl, clickedControl, location))
                    return true;
                var controlReceivedFocus = false;
                if (_data != null && !(IgnoreMouseActivationWhileDisabled && !Enabled))
                    _data.DoOnColumn(obj => bringFocusToControl(() => controlReceivedFocus = true), () => { });
                var cancel = _IgnoreUserMouseInput() || (!controlReceivedFocus && (clickedControl != this || _IsSelectable()));
                if (cancel)
                    _MouseDownForDrag(location);
                return cancel;
            }

            internal virtual bool _IgnoreUserMouseInput()
            {
                return _IgnoreUserInput();
            }

            Action _userStartedEditing = delegate { };

            /// <summary>
            /// Occurs when the user parks on this control and invokes the <see cref="Command.Expand"/> <see cref="Command"/>
            /// </summary>
            public event Action Expand;

            internal virtual bool IsTextBox()
            {
                return false;
            }

            public event BindingEventHandler<BooleanBindingEventArgs> BindAllowFocus
            {
                add { _controlExtender.BindAllowFocus += value; }
                remove { _controlExtender.BindAllowFocus -= value; }
            }

            public event BindingEventHandler<BooleanBindingEventArgs> BindReadOnly
            {
                add { _binding.Add("ReadOnly", () => ReadOnly, x => ReadOnly = x, value); }
                remove { _binding.Remove("ReadOnly", value); }
            }


            public event BindingEventHandler<BooleanBindingEventArgs> BindTabStop;

            internal virtual void _UndoEditing()
            {
            }

            internal virtual bool _ConsumeKey(Keys keys)
            {
                return false;
            }

            internal virtual void _HandleExitCommand(Action doDefault)
            {
                doDefault();
            }

            internal virtual void _UnFocus()
            {
            }

            internal bool _isActiveControl = false;
            bool _templateMode;

            internal virtual void VisitTreeView(Action<TreeView> action)
            {
            }


            internal virtual void _EnableControlCommands()
            {
            }

            internal void _EnableCommand(Command cmd, bool enable)
            {
                if (_isActiveControl)
                    _actionsForControls.EnableCommand(cmd, enable);
            }

            internal string DoTranslate(string term)
            {
                return Translate(term);
            }

            internal void AssertCurrentlyReadOnly(bool b)
            {
                _GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode().ShouldBe(b);
            }

            internal virtual void _Reactivate()
            {
            }

            public bool IgnoreMouseActivationWhileDisabled { get; set; }

            internal override bool _IgnoreMouseActivationWhileDisabled()
            {
                return IgnoreMouseActivationWhileDisabled;
            }

            internal void _WrapValueChange(Action changeValue)
            {
                try
                {
                    _actionsForControls.RunInFlowContext(changeValue,
                        myFlowActionVisitorForImmdiateValueChange.Instance);
                }
                catch (FlowAbortException e)
                {
                    e.DoYourStuff();
                }
            }

            class myFlowActionVisitorForImmdiateValueChange : FlowActionVisitor
            {
                public static FlowActionVisitor Instance = new myFlowActionVisitorForImmdiateValueChange();
                public void Visit(IFlowVisitor what)
                {
                    what.TabForward();
                }
            }
        }
    }
    class dummyPropertyBinder : PropertyBinder
    {
        public void BindProperties(params LateBoundRecomputeItem[] properties)
        {

        }
    }
}
