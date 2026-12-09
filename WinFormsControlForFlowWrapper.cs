
using System;
using System.Windows.Forms;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Flow;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.UI;
using Control = System.Windows.Forms.Control;

namespace Firefly.Box.UI
{
    class WinFormsControlForFlowWrapper : ControlForFlow
    {
        System.Windows.Forms.Control _control;
        PropertiesForWinFormsControlForFlowWrapper _properties;

        public WinFormsControlForFlowWrapper(Control control, PropertiesForWinFormsControlForFlowWrapper properties)
        {
            _control = control;
            _properties = properties;
        }

        public WinFormsControlForFlowWrapper(Control control)
            : this(control, new PropertiesForWinFormsControlForFlowWrapperClass(control))
        { }

        public bool CheckEnabled()
        {
            return _properties.AllowFocus();
        }

        public void DoValidating()
        {
            _properties.PerformInputValidation();
        }

        public void ActivateTemplateMode(Action selectionSucceeded)
        {
            Firefly.Box.Context.Current.InvokeUICommand(() =>
            {
                if (_control.GetContainerControl().ActivateControl(_control))
                {
                    Firefly.Box.Context.Current.UICommands.AddCommandForResume(() => _control.Focus(), () => !_control.IsDisposed && !_control.ContainsFocus, true);
                    selectionSucceeded();

                    var f = _control.FindForm() as Firefly.Box.UI.Form;
                    if (f != null)
                        f.RunInLogicContext(() =>
                        {
                            f._SetActiveControl(new ControlBeingActivatedClass(_control));
                            _properties.PerformEnter();
                        });
                }
            });
        }

        class ControlBeingActivatedClass : ControlBeingActivated
        {
            Control _parent;

            public ControlBeingActivatedClass(Control parent)
            {
                _parent = parent;
            }

            public void DoOnColumnControl(Action<ColumnControl> what)
            {
                what(new myColumnControl(_parent));
            }

            class myColumnControl : ColumnControl
            {
                Control _control;

                public myColumnControl(Control control)
                {
                    _control = control;
                }

                public void EndEditing(DoAfterEditingEnded andDo, bool beforeExpand, bool beforeUndo)
                {
                    andDo(() => { }, () => { });
                }

                public void Notify(Browse browse, Action UserStartedEditing)
                {
                }

                public void SetBrowseState(bool on)
                {
                }

                public void VisitTextBox(DoOnTextBox doOnTextBox)
                {
                }

                public void ToggleExpand()
                {
                }

                public void DoColumnChange()
                {
                }

                public ControlBase GetControlBase()
                {
                    return null;
                }

                public void HandleKey(Keys keys, Action dispatchToWindows, Action raiseKey, Action invokeKey)
                {
                    var form = _control.FindForm() as Firefly.Box.UI.Form;
                    if (form != null)
                        form.HandleKeysOnWinFormsControl(keys, dispatchToWindows);
                    else
                        dispatchToWindows();
                }

                public void CheckKeyContext(KeyContextResult result)
                {
                }

                public void UndoEditing()
                {
                }

                public ControlForFlow GetFlowChecker()
                {
                    throw new NotImplementedException();
                }

                public void HandleExitCommand(Action doDefault)
                {
                    doDefault();
                }

                public void DoOnColumn(Action<ColumnBase> action)
                {
                }

                public void VisitTreeView(Action<TreeView> action)
                {
                }

                public void RefreshData()
                {
                }

                public void SetTemplateMode(bool on)
                {
                }

                public void Reactivate()
                {
                }

                public void VisitButton(Action<Button> doOnButton)
                {

                }

                public void VisitRichTextBox(Action<System.Windows.Forms.RichTextBox> doOnTextBox)
                {

                }

                public void HandleChar(char c, Action dispatchToWindows)
                {
                    dispatchToWindows();
                }

                public void ClearDefaultData()
                {
                }

                public void InvokeHelpRequested(Action invokeOnForm)
                {
                    invokeOnForm();
                }

                public void ValueChangedFromExpand()
                {
                }

                public IControl GetIControl()
                {
                    return new WinFormsControlWrapper(_control);
                }
            }

            public Control GetWinformsControlToSetAsActiveControl()
            {
                return _parent;
            }
        }

        public bool AreYou(WizardOfOz.Witch.UI.IControl thisControl)
        {
            return thisControl.AreYou(_control);
        }

        public void ExitEditing()
        {
        }

        public void SaveYourDataAndDo(Action what, Action gotoNextControl)
        {
            what();
        }

        public void Activate(FlowMode mode, Direction direction, bool requiresTabStop, bool noData, Action duplicateIndexCheck, Action activationSucceeded, Action<Action> runInputValidation, Action<Action, FlowActionVisitor> runInFlowContext)
        {
            if (_properties.AllowFocus() && (mode == FlowMode.Tab || mode == FlowMode.TabOrSkip) && (!requiresTabStop || _control.TabStop))
                ActivateTemplateMode(activationSucceeded);
        }

        public void Leave(bool stopOnInvalidInput, bool forceInputValidation, bool performControlLeave, bool forceDuplicateIndexCheck,
            Action performDupIndexCheckAndThrowExceptionIfFailed, Action andDo)
        {
            _properties.PerformInputValidation();
            _properties.PerformLeave();

            andDo();
        }

        public bool LeaveColumnWithFlowBackwardInExpand()
        {
            return false;
        }

        public bool CanYouExpandBefore()
        {
            return false;
        }

        public bool CanYouExpandAfter()
        {
            return false;
        }

        public bool IsEditable()
        {
            return true;
        }
    }

    class WinFormsControlWrapper : IControl
    {
        System.Windows.Forms.Control _control;

        public WinFormsControlWrapper(Control control)
        {
            _control = control;
        }

        public bool AreYou(Control control)
        {
            return control == _control || (control.Contains(_control) && (_control.IsHandleCreated ? _control.CanSelect : _control.Enabled));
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

        public object Tag
        {
            get
            {
                var c = _control;
                while (c.Parent != null && !(c.Parent is System.Windows.Forms.Form))
                    c = c.Parent;
                return c.Tag;
            }
        }

        bool IControl.TagEquals(string controlTag)
        {
            var c = _control;
            var r = false;
            while (!(r = controlTag.Equals(c.Tag as string, StringComparison.InvariantCultureIgnoreCase))
                && c.Parent != null && !(c.Parent is System.Windows.Forms.Form))
                c = c.Parent;

            return r;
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
            return checkMe.AreYou(_control);
        }

        public bool Matches(Predicate<ControlBase> ifControlMatches)
        {
            return false;
        }
    }

    interface PropertiesForWinFormsControlForFlowWrapper
    {
        bool AllowFocus();
        void PerformEnter();
        void PerformInputValidation();
        void PerformLeave();
    }

    class PropertiesForWinFormsControlForFlowWrapperClass : PropertiesForWinFormsControlForFlowWrapper
    {
        Control _control;

        public PropertiesForWinFormsControlForFlowWrapperClass(Control control)
        {
            _control = control;
        }

        bool CanSelect { get { return _control.IsHandleCreated ? _control.CanSelect || ControlHasNoControlBaseInsideButHasSelectableControlsInside() : _control.Enabled; } }

        bool ControlHasNoControlBaseInsideButHasSelectableControlsInside()
        {
            Action<Control> check = null;
            var hasControlBase = false;
            var hasSelectableControl = false;

            check = c =>
            {
                if (c is ControlBase)
                    hasControlBase = true;
                if (c.CanSelect)
                    hasSelectableControl = true;
                if (hasControlBase)
                    return;
                if (c.Controls.Count == 0)
                    return;
                foreach (Control cc in c.Controls)
                    check(cc);
            };

            check(_control);
            return !hasControlBase && hasSelectableControl;
        }

        public bool AllowFocus()
        {
            return CanSelect;
        }

        public void PerformEnter()
        {
        }

        public void PerformInputValidation()
        {
        }

        public void PerformLeave()
        {
        }
    }


}
