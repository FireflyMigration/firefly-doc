using System;
using System.Drawing;
using System.Windows.Forms;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.UI
{
    interface ContainerFormBehavior
    {
        void DisplayForm(Form form, TaskForForm task, FormContainer container, FormsManager formsManager, Form parentForm, Action defaultDisplay);
        void Show();
        void Close();
        void AddSplittedChild(Form child);
        bool CanHostSplittedChildren();
        void UpdateTitleText(string titleText);
        void Load(Form form, TaskForForm task, SubFormRunningState subFormRunningState, Action loadControls, Action doDefaultLoad);
        void Reposition(float splitterPosition);
        void ContainedClientSizeChanged(Size clientSize);
        void ProvideFormToCenterNextFormTo(Action<Form> toMe, Action noFormToProvide);
        void DisplaySubForms(RecomputeManager recomputeManager, bool refresh);
        void OnLoadSendToBack(Action action);
        void SendSplitterPosition(Action<float> toMe);
        Form GetContainerForm();
    }

    interface ContainerFormType
    {
        Form CreateForm();
        void AddInnerForm(Form form);
        void Reposition(float splitterPosition);
        void AddSplittedChild(Form child);
        bool CanHostSplittedChildren();
        void ContainedClientSizeChanged(Action fitContainer);
        void SendSplitterPosition(Action<float> toMe);
    }

    class SplitterContainer : ContainerFormType
    {
        DockStyle _splittedChildDockStyle;
        float _splitterPosition;
        ControlStyle _splitterStyle;
        int _splitterAdvancedAnchor;
        Func<Form> _createContainerForm;

        public SplitterContainer(DockStyle splittedChildDockStyle, float splitterPosition, ControlStyle splitterStyle, int splitterAdvancedAnchor, Func<Form> createContainerForm)
        {
            _splittedChildDockStyle = splittedChildDockStyle;
            _splitterPosition = splitterPosition;
            _splitterStyle = splitterStyle;
            _splitterAdvancedAnchor = splitterAdvancedAnchor;
            _createContainerForm = createContainerForm;
        }

        public Form CreateForm()
        {
            _splitterForm = _createContainerForm();
            return _splitterForm;
        }

        Form _splitterForm;
        Splitter _splitter;
        Panel _main, _child;
        Panel _splitterFormFillPanel;

        class mySplitter : Splitter
        {
            public bool Border3D;

            protected override void OnPaint(PaintEventArgs e)
            {
                if (!Border3D)
                {
                    base.OnPaint(e);
                    return;
                }

                e.Graphics.FillRectangle(SystemBrushes.Control, ClientRectangle);
                ControlPaint.DrawBorder3D(e.Graphics, ClientRectangle, Border3DStyle.Raised);
            }

            protected override Cursor DefaultCursor
            {
                get
                {
                    switch (this.Dock)
                    {
                        case DockStyle.Top:
                        case DockStyle.Bottom:
                            return Cursors.SizeNS;
                        case DockStyle.Left:
                        case DockStyle.Right:
                            return Cursors.SizeWE;
                        default:
                            return base.DefaultCursor;
                    }
                }
            }
        }

        public void AddInnerForm(Form form)
        {
            var splittedParentDockStyle = _splittedChildDockStyle == DockStyle.Bottom ? DockStyle.Top : _splittedChildDockStyle == DockStyle.Top ?
                DockStyle.Bottom : _splittedChildDockStyle == DockStyle.Right ? DockStyle.Left : DockStyle.Right;

            _splitter = new mySplitter()
            {
                BorderStyle = BorderStyle.None,
                Border3D = _splitterStyle != ControlStyle.Flat,
                TabStop = false,
                Dock = splittedParentDockStyle,
                Size = _splitterStyle == ControlStyle.Flat ? new Size(3, 3) : new Size(6, 6)
            };

            _splitterFormFillPanel = new Panel { Dock = DockStyle.Fill };

            _main = new Panel() { Dock = splittedParentDockStyle };
            _child = new Panel() { Dock = DockStyle.Fill };

            _splitterFormFillPanel.Controls.AddRange(new Control[] { _child, _splitter, _main });
            _splitterForm.Controls.Add(_splitterFormFillPanel);
            _splitterFormFillPanel.BringToFront();

            _main.BringToFront();
            _splitter.BringToFront();
            _child.BringToFront();
            PositionSplitter();

            _main.Controls.Add(form);
            form.Bounds = _main.Bounds;
            if (_splitterAdvancedAnchor != 0)
            {
                var formSize = _splitterForm.ClientSize;
                _splitterForm.Resize +=
                    (sender, args) =>
                    {
                        if (_splittedChildDockStyle == DockStyle.Left || _splittedChildDockStyle == DockStyle.Right)
                        {
                            if (_splitter.RightToLeft != RightToLeft.Yes)
                                _splitter.SplitPosition += (_splitterForm.ClientSize.Width - formSize.Width) * _splitterAdvancedAnchor / 100;
                        }
                        else
                            _splitter.SplitPosition += (_splitterForm.ClientSize.Height - formSize.Height) * _splitterAdvancedAnchor / 100;
                        formSize = _splitterForm.ClientSize;
                    };
            }
        }

        public void Reposition(float splitterPosition)
        {
            _splitterPosition = splitterPosition;
            PositionSplitter();
        }

        public void AddSplittedChild(Form child)
        {
            _child.Controls.Add(child);
            child.Bounds = _child.ClientRectangle;
        }

        public bool CanHostSplittedChildren()
        {
            return true;
        }

        void PositionSplitter()
        {
            if (_splitter == null) return;
            _splitter.MinExtra = 0;
            _splitter.MinSize = 0;
            var clientSize = _main.Size;
            if (_splittedChildDockStyle == DockStyle.Left || _splittedChildDockStyle == DockStyle.Right)
                clientSize.Width += _child.Width;
            else
                clientSize.Height += _child.Height;
            var splitPosition =
                (int)Math.Round(_splittedChildDockStyle == DockStyle.Left ? clientSize.Width * (100 - _splitterPosition) / 100 :
                _splittedChildDockStyle == DockStyle.Right ? clientSize.Width * _splitterPosition / 100 :
                _splittedChildDockStyle == DockStyle.Bottom ? clientSize.Height * _splitterPosition / 100 :
                clientSize.Height * (100 - _splitterPosition) / 100);

            _splitter.SplitPosition = splitPosition;
        }

        public void ContainedClientSizeChanged(Action fitContainer)
        {
        }

        public void SendSplitterPosition(Action<float> toMe)
        {
            if (_splitter == null) return;
            var splitPosition = _splitter.SplitPosition;

            var clientSize = _main.Size;
            if (_splittedChildDockStyle == DockStyle.Left || _splittedChildDockStyle == DockStyle.Right)
                clientSize.Width += _child.Width;
            else
                clientSize.Height += _child.Height;
            toMe(_splittedChildDockStyle == DockStyle.Left ? (clientSize.Width - splitPosition) * 100f / clientSize.Width :
                _splittedChildDockStyle == DockStyle.Right ? splitPosition * 100f / clientSize.Width :
                _splittedChildDockStyle == DockStyle.Bottom ? splitPosition * 100f / clientSize.Height :
                (clientSize.Height - splitPosition) * 100f / clientSize.Width);
        }
    }

    class FormToContainerFormType : ContainerFormType
    {
        Form _form;

        public FormToContainerFormType(Form form)
        {
            _form = form;
        }

        public Form CreateForm()
        {
            return _form;
        }

        public void AddInnerForm(Form form)
        {
            _form.Controls.Add(form);
            form.BringToFront();
        }

        public void Reposition(float splitterPosition)
        {
        }

        public void AddSplittedChild(Form child)
        {
        }

        public bool CanHostSplittedChildren()
        {
            return false;
        }

        public void ContainedClientSizeChanged(Action fitContainer)
        {
            fitContainer();
        }

        public void SendSplitterPosition(Action<float> toMe)
        {
        }
    }

    class ContainerForm : ContainerFormBehavior
    {
        ContainerFormType _containerFormType;

        public ContainerForm(ContainerFormType containerFormType)
        {
            _containerFormType = containerFormType;
        }

        Form _containerForm;

        public void DisplayForm(Form form, TaskForForm task, FormContainer container, FormsManager formsManager, Form parentForm, Action defaultDisplay)
        {
            _doOnDisplay();
            if (parentForm != null)
                ((FormForTask)_containerForm).SetParent(parentForm, false);
            ((FormForTask)_containerForm).Display(container, new FormsManagerForSplitContainerForm(formsManager));
            _doOnDisplay();
            _doOnDisplay = () => { };
        }

        Action _doOnDisplay = () => { };

        public void Show()
        {
            _containerForm.Visible = true;
        }

        public void Close()
        {
            ((FormForTask)_containerForm).Deactivate(true);
        }

        public void AddSplittedChild(Form child)
        {
            MakeSplittedChildWindow(child);
            _containerFormType.AddSplittedChild(child);
        }

        public bool CanHostSplittedChildren()
        {
            return _containerFormType.CanHostSplittedChildren();
        }

        public void UpdateTitleText(string titleText)
        {
            if (_containerForm != null && _containerForm.TitleBar)
                _containerForm.Text = titleText;
        }

        public void Load(Form form, TaskForForm task, SubFormRunningState subFormRunningState, Action loadControls, Action doDefaultLoad)
        {
            var splitterPositionBeforeBinding = form.SplitterPosition;
            var oldClientSize = form.ClientSize;
            form.EvaluateFormCreationBindings();
            var clientSize = form.ClientSize;
            var splitterPositionAfterBinding = form.SplitterPosition;
            if (splitterPositionAfterBinding != splitterPositionBeforeBinding)
            {
                _doOnDisplay =
                    () =>
                    {
                        form.SplitterPosition = splitterPositionAfterBinding;
                    };
                form.SplitterPosition = splitterPositionBeforeBinding;
            }

            _containerForm = _containerFormType.CreateForm();

            task.InvokeOnUIThread(
                () =>
                {
                    SetClientSize(oldClientSize);
                    if (form.MinimumTrackSize != Size.Empty)
                        _containerForm.MinimumTrackSize = form.MinimumTrackSize + _containerForm.PreferredSize;
                    _containerForm.Location = form.Location;
                    _containerForm.Border = form.Border;
                    _containerForm.TitleBar = form.TitleBar;
                    _containerForm.MinimizeBox = form.MinimizeBox;
                    _containerForm.MaximizeBox = form.MaximizeBox;
                    _containerForm.SystemMenu = form.SystemMenu;
                    _containerForm.StartPosition = form.StartPosition;
                    _containerForm.AdvancedAnchor = form.AdvancedAnchor;
                    _containerForm.FitToMDI = form.FitToMDI;
                    _containerForm.Text = form.Text;
                    _containerForm.BackColor = form.BackColor;
                    _containerForm.ForceTopLevel = form.ForceTopLevel;
                    _containerForm.ChildWindow = form.ChildWindow;
                    _containerForm.SplittedChild = form.SplittedChild;
                    _containerForm.DisableMDIChildZOrdering = false;
                });

            ((FormForTask)_containerForm).Load(task, new RecomputeManager(), subFormRunningState);
            MakeSplittedChildWindow(form);

            task.InvokeOnUIThread(() => _containerFormType.AddInnerForm(form));
            loadControls();
            if (clientSize != oldClientSize)
                task.InvokeOnUIThread(() => SetClientSize(clientSize));
        }

        public void Reposition(float splitterPosition)
        {
            _containerFormType.Reposition(splitterPosition);
        }

        public void ContainedClientSizeChanged(Size clientSize)
        {
            if (_containerForm == null) return;
            _containerFormType.ContainedClientSizeChanged(() => SetClientSize(clientSize));
        }

        void SetClientSize(Size clientSize)
        {
            _containerForm.ClientSize = clientSize + _containerForm.PreferredSize - (_containerForm.Size - _containerForm.ClientSize);
        }

        public void ProvideFormToCenterNextFormTo(Action<Form> toMe, Action noFormToProvide)
        {
            toMe(_containerForm);
        }

        public void DisplaySubForms(RecomputeManager recomputeManager, bool refresh)
        {
            ((FormForTask)_containerForm).DisplaySubForms(recomputeManager, refresh);
        }

        public void OnLoadSendToBack(Action action)
        {
        }

        class FormsManagerForSplitContainerForm : FormsManager
        {
            private FormsManager _manager;

            public FormsManagerForSplitContainerForm(FormsManager manager)
            {
                _manager = manager;
            }

            public void GoTo(Action<GoToControl> cmd, AllowUserToHandleEventBefore allowUserToHandleEventBefore, ControlBase controlWhichMayRequireFocus)
            {
                _manager.GoTo(control => cmd((control1, reached) => reached()), allowUserToHandleEventBefore, controlWhichMayRequireFocus);
            }

            public void RefreshSubForm(Func<IControl, bool> isThisTheSubformToRefresh)
            {
                _manager.RefreshSubForm(isThisTheSubformToRefresh);
            }

            public void ReturnFocusToActiveForm()
            {
                _manager.ReturnFocusToActiveForm();
            }

            public void RequestReactivation(Form form, Action reactivate)
            {
                _manager.RequestReactivation(form, reactivate);
            }
        }

        static void MakeSplittedChildWindow(Form f)
        {
            f.TitleBar = false;
            f.Border = ControlBorderStyle.None;
            if (f.MdiParent != null) f.MdiParent = null;
            f.TopLevel = false;
            f.Dock = DockStyle.Fill;
            Context.Current.UICommands.Flush(true);
        }

        public void SendSplitterPosition(Action<float> toMe)
        {
            _containerFormType.SendSplitterPosition(toMe);
        }

        public Form GetContainerForm()
        {
            return _containerForm;
        }
    }

    class NoContainerForm : ContainerFormBehavior
    {
        public void DisplayForm(Form form, TaskForForm task, FormContainer container, FormsManager formsManager, Form parentForm, Action defaultDisplay)
        {
            defaultDisplay();
        }

        public void Show()
        {
        }

        public void Close()
        {
        }

        public void AddSplittedChild(Form child)
        {
        }

        public bool CanHostSplittedChildren()
        {
            return false;
        }

        public void UpdateTitleText(string titleText)
        {
        }

        public void Load(Form form, TaskForForm task, SubFormRunningState subFormRunningState, Action loadControls, Action doDefaultLoad)
        {
            doDefaultLoad();
        }

        public void Reposition(float splitterPosition)
        {
        }

        public void ContainedClientSizeChanged(Size clientSize)
        {
        }

        public void ProvideFormToCenterNextFormTo(Action<Form> toMe, Action noFormToProvide)
        {
            noFormToProvide();
        }

        public void DisplaySubForms(RecomputeManager recomputeManager, bool refresh)
        {
        }

        public void OnLoadSendToBack(Action action)
        {
            action();
        }

        public void SendSplitterPosition(Action<float> toMe)
        {
        }

        public Form GetContainerForm()
        {
            return null;
        }
    }
}
