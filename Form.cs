using System;
using System.CodeDom;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing;
using System.Drawing.Design;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Windows.Forms.Design;
using EnvDTE;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Doc;
using Firefly.Box.Flow;
using Firefly.Box.Interop.UI;
using Firefly.Box.Testing;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.Designer;
using Firefly.Box.UI.GDI;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;
using WizardOfOz.Witch.UI.Designer;
using Font = System.Drawing.Font;
using Graphics = Firefly.Box.UI.GDI.Graphics;


namespace Firefly.Box.UI
{
    interface FormForExpandingTextBox
    {
        void ShowPanel(System.Windows.Forms.Control withThisControl, System.Drawing.Rectangle requestedArea);
        void HidePanel();
    }

    class DummyFormForExpandingTextBox : FormForExpandingTextBox
    {
        public void ShowPanel(System.Windows.Forms.Control withThisControl, System.Drawing.Rectangle requestedArea)
        {
        }

        public void HidePanel()
        {
        }
    }

    /// <summary>
    /// Represents the deferent supported window start positions
    /// </summary>
    public enum WindowStartPosition
    {
        /// <summary>
        /// The position will be determined according to it's Left and Top properties
        /// </summary>
        Custom,
        /// <summary>
        /// The position will be determined according to windows default position settings
        /// </summary>
        Default,
        /// <summary>
        /// The windows will be positioned at the center of it's parent window
        /// </summary>
        CenterParent,
        /// <summary>
        /// The window will be positioned at the center of the containing MDI
        /// </summary>
        CenterMDI,
        /// <summary>
        /// The windows will be position at the center of the screen on which it is displayed
        /// </summary>
        CenterScreen,
        /// <summary>
        /// The windows will be positioned at the center of it's first parent window which is not a child window
        /// </summary>
        CenterParentNonChildWindow
    }
    /// <summary>
    /// Represents a window that makes up an application's user interface. 
    /// </summary>
    /// <MYEXAMPLE code="UITools" pubs="N" uiTools="N">Tools for dynamically generation UI controls</MYEXAMPLE>
#if NET6_0_OR_GREATER
    [System.ComponentModel.Design.Serialization.DesignerSerializer(
        nameof(FormSerializer),
        typeof(System.ComponentModel.Design.Serialization.TypeCodeDomSerializer))]
    [System.ComponentModel.Designer(nameof(Form.FormDesigner), typeof(IRootDesigner))]
#else
    [System.ComponentModel.Design.Serialization.DesignerSerializer(
        typeof(WizardOfOz.Witch.UI.Designer.FormSerializer),
        typeof(System.ComponentModel.Design.Serialization.TypeCodeDomSerializer))]
    [System.ComponentModel.Designer(typeof(Form.FormDesigner), typeof(IRootDesigner))]
#endif
    [TypeDescriptionProvider(typeof(ValueInheritanceTypeDescriptionProvider))]
    [Doc.BindDocumentation]
    public class Form : System.Windows.Forms.Form, FormForUIController,
                        TransparencySupportingControl, WizardOfOz.Witch.UI.Designer.FormForDesignerSerialization, PropertyDecorator,
                        ParentOfTransparentControls, CanPaintChildControls, HasDisplaySize
    {


        public interface IFormDesignerHelper
        {
            object GetService(Type type);
            void AddDesignerCommand(string name, Action what);
        }
        bool WizardOfOz.Witch.UI.Designer.FormForDesignerSerialization._FilterTypesForChangeControlTypes(Type controlType)
        {
            return FilterTypesForChangeControlTypes(controlType);
        }
        protected virtual bool FilterTypesForChangeControlTypes(Type controlType)
        {
            return true;
        }
        public class FormDesigner : Firefly.Box.UI.Designer.DocumentDesigner<Form>, FormDesignerImpl.Client
        {
            FormDesignerImpl _impl;
            public FormDesigner()
            {
            }


            public override void BuildDesigner(IDesignerBuilder builder)
            {
                _impl = new FormDesignerImpl(this);
                _impl.BuildDesigner(builder);
            }


            public Control Instance { get { return base.Instance; } }
            public bool RightToLeftLayout { get { return base.Instance.RightToLeftLayout; } }
            public Type DefaultLabelType { get { return base.Instance.DefaultLabelType; } }
            public Type DefaultTextBoxType { get { return base.Instance.DefaultTextBoxType; } }

            static bool _windowsFormsDesignMode;
            public static bool WindowsFormsDesignMode
            {
                get
                {
                    return _windowsFormsDesignMode || System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime;
                }
                internal set
                {
                    _windowsFormsDesignMode = value;
                }
            }
            public object GetService(Type type)
            {
                return base.GetService(type);
            }

            protected override IComponent[] CreateToolCore(ToolboxItem tool, int x, int y, int width, int height, bool hasLocation, bool hasSize)
            {
                var c = base.CreateToolCore(tool, x, y, width, height, hasLocation, hasSize);
                _impl.AfterCreateToolCore(c);
                return c;
            }

            IComponent[] FormControlWizard.Client.CreateTool(Type controlType)
            {
                return base.CreateToolCore(new ToolboxItem(controlType), 0, 0, 0, 0, false, false);
            }

            public Type GetControlTypeForWizard(ColumnBase col)
            {
                return base.Instance.GetControlTypeForWizard(col);
            }

            public void AfterWizardAddedControl(Label l, InputControlBase tb, ColumnBase col)
            {
                base.Instance.AfterWizardAddedControl(l, tb, col);
            }

            void FormControlWizard.Client.ShowScreenWizard(DataChooserManager.Client client, DataChooserManager.TreeFiller treeFiller, Action<object, string> setValue, Action doAfter)
            {
                var screenWizard = new ScreenWizard(client, treeFiller);
                screenWizard.ShowDialog(setValue);
                doAfter();
            }

            public void ShowFindControlOnForm()
            {
                new FindControlOnForm(Instance).ShowDialog(GetService);
            }

            public void AddControlsToToolbox()
            {
                ToolboxControlsDialog.Show(GetService, CreateTool, ToolboxControlsDialog.GetAssemblyData);
            }
            public void SetupToolbox(string uiNamespace, Assembly ss)
            {
                var getToolBoxItemFor = new Func<string, ToolboxItem>(typeName => new ToolboxItem(ss.GetType(typeName)));
                var getToolBoxItemForControlExtender = new Func<ToolboxItem>(() => new ToolboxItem(typeof(Firefly.Box.UI.Advanced.ControlExtender)));

                ToolboxControlsDialog.SetupToolbox(GetService, uiNamespace, getToolBoxItemFor, getToolBoxItemForControlExtender);
            }
        }

        internal class FormDesignerImpl
        {
            internal interface Client : FormControlWizard.Client
            {
                void ShowFindControlOnForm();
                void AddControlsToToolbox();
                void SetupToolbox(string uiNamespace, Assembly ss);
            }
            Client _client;
            public FormDesignerImpl(Client client)
            {
                _client = client;
            }

            internal void BuildDesigner(IDesignerBuilder builder)
            {
                builder.AddAction("Find Control...", () => _client.ShowFindControlOnForm());
                builder.AddAction("Column Wizard", () => new FormControlWizard(_client).ColumnWizard());

                builder.AddAction("Add Controls to Toolbox...", () => _client.AddControlsToToolbox());
                builder.AddAction("Setup Toolbox", () =>
                {
                    var t = _client.Instance.GetType();
                    while (t.BaseType.BaseType.FullName != typeof(Firefly.Box.UI.Form).FullName)
                    {
                        t = t.BaseType;
                    }
                    var ss = t.Assembly;
                    var uiNamespace = t.Namespace;

                    _client.SetupToolbox(uiNamespace, ss);
                });
            }

            internal void AfterCreateToolCore(IComponent[] c)
            {
                if (c.Length > 0 && c[0] is ControlBase)
                {
                    var addedControlBase = c[0] as ControlBase;
                    foreach (var childControl in _client.Instance.Controls)
                    {
                        if (object.ReferenceEquals(childControl, addedControlBase)) continue;
                        var childControlBase = childControl as ControlBase;
                        if (childControlBase != null && childControlBase.Bounds.Contains(addedControlBase.Location))
                        {
                            if (childControlBase is GroupBox)
                            {
                                addedControlBase.BoundTo = new ControlBinding(childControlBase);
                                break;
                            }
                            if (childControlBase is TabControl)
                            {
                                addedControlBase.BoundTo = new ControlBinding(childControlBase, ((TabControl)childControlBase).SelectedIndex);
                                break;
                            }
                        }
                    }
                }
            }
        }
        public virtual Type GetControlTypeForWizard(ColumnBase column)
        {
            return DefaultTextBoxType;
        }

        public virtual void AfterWizardAddedControl(Label label, InputControlBase control, ColumnBase column)
        {

        }

        protected virtual void AddDesignerCommand(ComponentDesigner componentDesigner, Action<string, Action> registerDesignerCommand)
        {

        }

        Type _defaultLabelType = typeof(Firefly.Box.UI.Label), _defaultTextBoxType = typeof(Firefly.Box.UI.TextBox);
        protected Type DefaultLabelType
        {
            get { return _defaultLabelType; }
            set { _defaultLabelType = value; }
        }
        internal Type _DefaultLabelType { get { return DefaultLabelType; } }
        internal protected Type DefaultTextBoxType
        {
            get { return _defaultTextBoxType; }
            set { _defaultTextBoxType = value; }
        }
        internal Type _DefaultTextBoxType { get { return DefaultTextBoxType; } }
        Binding _binding;

        TaskForForm _task = new DummyTaskForForm();
        SuspendManager _suspendManager = DummySuspendManager.Instance;
        GridForTask _multipleRowsControl = null;

        class myDataViewElementsCollector : DataViewElementsCollector
        {
            Form _parent;

            public myDataViewElementsCollector(Form parent)
            {
                _parent = parent;
            }

            public void AddColumnControl(ColumnBase column, ColumnControl control)
            {
                if (_parent._task.Has(column))
                {
                    if (_parent._columnsToControls.ContainsKey(column))
                        _parent._columnsToControls[column] = control;
                    else
                        _parent._columnsToControls.Add(column, control);
                    _parent._columnControls.Add(control);
                    column.Register(control);
                    control.Notify(_parent._task.IncrementalSearch, () => _parent._task.UserStartedEditing());
                }

            }

            public void AddMultipleRowsControl(GridForTask control)
            {
                if (_parent._multipleRowsControl != null)
                    throw new Exception("Only one multiple rows control allowed on a form.");
                _parent._multipleRowsControl = control;
            }
        }

        protected virtual void OnBeforeBinding()
        {

        }

        Dictionary<Control, ControlExtender> _controlExtensions = new Dictionary<Control, ControlExtender>();
        internal void AddControlExtensions(Control control, ControlExtender controlExtender)
        {
            _controlExtensions[control] = controlExtender;
        }
        internal void RemoveControlExtensions(Control control)
        {
            _controlExtensions.Remove(control);
        }
        public bool ReevaluateControlExpressionsOnRelevantValueChangeOnly { get; set; }

        [Browsable(false)]
        [DefaultValue(false)]
        public bool ReevaluateBoundPropertiesWhenEmpty { get; set; }
        protected IEnumerable<ControlExtender> ControlExtenders()
        {
            return _controlExtensions.Values;
        }
        void FormForTask.Load(TaskForForm task, RecomputeManager recomputeManager, SubFormRunningState subFormRunningState)
        {

            _task = task;
            if (!_loaded)
            {

                recomputeManager.ReevaluateControlExpressionsOnRelevantValueChangeOnly = ReevaluateControlExpressionsOnRelevantValueChangeOnly;
                _loaded = true;

                task.InvokeOnUIThread(OnBeforeBinding);

                _suspendManager = Context.Current.UICommands;
                _refreshAutoScroll = new SuspendedCommandClass(() => _suspendManager,
                    () => _suspendManager.AddCommandForAfterResume(() => RefreshAutoScroll(GetDisplaySize())));
                _scrollGridContainedControlIntoView = new SuspendedCommandClass(() => _suspendManager,
                    () => Grid.ScrollControlIntoView(ActiveControl));


                var dataViewElementsCollector = new myDataViewElementsCollector(this);
                _bindingConsumers.Add(
                    delegate (PropertyBinder binder)
                    {
                        System.Collections.Generic.List<IControl> controls = new List<IControl>();
                        var forms = new List<Form>();
                        forms.Add(this);
                        DoOnControls(this,
                            delegate (System.Windows.Forms.Control control, Action<Action<IControl, System.Windows.Forms.Control.ControlCollection>> doOnChildren)
                            {
                                doOnChildren(
                                    delegate (IControl control1, System.Windows.Forms.Control.ControlCollection controls1)
                                    {
                                        if (!controls.Contains(control1))
                                            controls.Add(control1);
                                    });
                            }, f => forms.Add(f));

                        if (ReevaluateBoundPropertiesWhenEmpty || controls.Count > 0)
                            _binding.Bind(binder);
                        foreach (var p in new UntypedProperty[] { _text, _titleBar, _systemMenu, _minimizeBox, _maximizeBox, _foreColor, _font })
                            p.SetSuspendManager(() => _suspendManager, () => !IsDisposed);

                        foreach (IControl control in controls)
                        {
                            control.Init(new myActionsForControls(this), _suspendManager);
                            control.AddDataViewElements(dataViewElementsCollector);
                            control.BindProperties(binder);
                        }
                        foreach (IControl control in controls)
                            control.ActivateUI();
                        foreach (var form in forms)
                        {
                            foreach (var ce in form._controlExtensions.Values)
                                ce.Load(binder, new myActionsForControls(this));
                        }
                    });

                Action loadControls =
                    () =>
                    {
                        Context.Current.UICommands.Suspend();

                        _lastDisplaySize = ((HasDisplaySize)this).DisplaySize;

                        ((System.Windows.Forms.Form)this).SuspendLayout();
                        PropertyBinderClass propertyBinder = new PropertyBinderClass(recomputeManager);
                        ForEachControlInTabOrder(
                            control =>
                            {
                                var f = control as Form;
                                if (f != null && f._isSameLevelForm)
                                {
                                    f._task = task;
                                    f.AddDummyControl();
                                }
                            });

                        foreach (Action<PropertyBinder> consumer in _bindingConsumers)
                        {
                            consumer(propertyBinder);
                        }
                ((System.Windows.Forms.Form)this).ResumeLayout(true);

                        CollectFireflyControls(this, control => control.ResetDeferredBounds());

                        AddDummyControl();
                    };

                _containerFormBehavior.Load(this, task, subFormRunningState, loadControls,
                    () =>
                    {
                        subFormRunningState.InitForm(sf => ((FormForTask)this).InitializeAsSubForm(sf));
                        loadControls();
                    });

            }
            if (_multipleRowsControl != null)
                task.AddMultipleRowsControl(_multipleRowsControl);
            CollectFireflyControls(this, control => control.ApplyLoadingTimeOnlyBindings());
            _loadingSubForms = true;
        }

        void AddDummyControl()
        {
            _dummyControl = AccessibilityEnabled ? new dummyControl() : new myDummyControlForDisablingAccessibility();
            _dummyControl.Size = new Size(0, 0);
            _dummyControl.Margin = new Padding(0);
            _task.InvokeOnUIThread(() => Controls.Add(_dummyControl));
        }

        protected virtual void OnAdvancedAnchorLayoutInitialized()
        {
            if (AdvancedAnchorLayoutInitialized != null)
                AdvancedAnchorLayoutInitialized();
        }

        public event Action AdvancedAnchorLayoutInitialized;

        void SetNoActiveControl()
        {
            _task.InvokeOnLogicThread(() => __SetActiveControl(new DummyControlBeingActivated(this)));

            _suspendManager.AddCommandForResume(
                () =>
                {
                    if (ActiveControl == _dummyControl)
                        RequestFocusedControlChange(_dummyControl.Select);
                }, () => !IsDisposed, true);
        }

        class DummyControlBeingActivated : ControlBeingActivated
        {
            Form _parent;

            public DummyControlBeingActivated(Form parent)
            {
                _parent = parent;
            }

            public void DoOnColumnControl(Action<ColumnControl> what)
            {
                what(new DummyColumnControl());
            }

            public Control GetWinformsControlToSetAsActiveControl()
            {
                return _parent._dummyControl;
            }
        }

        class myDataBind : IDataBinder
        {
            public IControl _theControl;

            public void Bind<T>(DataControlBinding<T> control)
            {
                _theControl = control.GetIControl();
            }

            public void BindExtender(ControlExtender controlExtender)
            {
            }
        }

        delegate void DoOnAControl(
            System.Windows.Forms.Control parentControl, Action<Action<IControl, System.Windows.Forms.Control.ControlCollection>> doOnChildren);
        void DoOnControls(System.Windows.Forms.Control parentControl, DoOnAControl doOnEach, Action<Form> doOnSameLevelForm)
        {
            doOnEach(parentControl,
                delegate (Action<IControl, System.Windows.Forms.Control.ControlCollection> action)
                {
                    var controlsArray = new System.Windows.Forms.Control[parentControl.Controls.Count];
                    parentControl.Controls.CopyTo(controlsArray, 0);
                    Array.Sort(controlsArray, (control, control1) => control.TabIndex.CompareTo(control1.TabIndex));
                    foreach (System.Windows.Forms.Control control in controlsArray)
                    {
                        DoOnIControl(control, iControl => action(iControl, parentControl.Controls));
                        var f = control as Form;
                        if (f != null && f._isSameLevelForm) doOnSameLevelForm(f);
                        if (f == null || f._isSameLevelForm)
                            DoOnControls(control, doOnEach, doOnSameLevelForm);
                    }
                });
        }

        void DoOnIControl(Control c, Action<IControl> doThis)
        {
            var ic = c as IControl;
            if (ic != null)
            {
                doThis(ic);
                return;
            }
            var idbc = c as IDataBoundControl;
            if (idbc != null)
            {
                var x = new myDataBind();
                idbc.DoBinding(x);
                doThis(x._theControl);
            }
        }

        bool _hasControls;
        void CollectFireflyControls(System.Windows.Forms.Control parentControl, Action<IControl> collect)
        {
            DoOnControls(parentControl,
                delegate (System.Windows.Forms.Control parentControl1, Action<Action<IControl, System.Windows.Forms.Control.ControlCollection>> doOnChildren)
                {
                    doOnChildren(delegate (IControl child, System.Windows.Forms.Control.ControlCollection grandChildren)
                                     {
                                         if (!_hasControls)
                                             _hasControls = true;
                                         collect((IControl)child);
                                     });
                }, delegate { });
        }

        public static void CompleteUIChanges()
        {
            Context.Current.UICommands.Flush(true);
        }

        [DllImport("user32.dll")]
        static extern int ToAsciiEx(uint uVirtKey, uint uScanCode, byte[] lpKeyState, [Out] System.Text.StringBuilder lpChar, uint uFlags, IntPtr hkl);

        const byte HighBit = 0x80;
        static byte[] GetKeyState(Keys modifiers)
        {
            var keyState = new byte[256];
            foreach (Keys key in Enum.GetValues(typeof(Keys)))
            {
                if ((modifiers & key) == key)
                {
                    keyState[(int)key] = HighBit;
                }
            }
            return keyState;
        }

        [DllImport("user32.dll")]
        static extern short VkKeyScan(char ch);

        protected override bool ProcessMnemonic(char charCode)
        {
            if (_dockedWithinNonMDIForm && !ContainsFocus)
                return false;
            return base.ProcessMnemonic(charCode);
        }

        protected override bool ProcessDialogChar(char charCode)
        {
            if (base.ProcessDialogChar(charCode)) return true;
            try
            {
                var c = VkKeyScan(charCode);
                foreach (InputLanguage l in System.Windows.Forms.InputLanguage.InstalledInputLanguages)
                {
                    if (l.LayoutName != System.Windows.Forms.InputLanguage.CurrentInputLanguage.LayoutName)
                    {
                        var sb = new System.Text.StringBuilder();
                        if (ToAsciiEx((uint)c, 0, GetKeyState(Keys.None), sb, 0, l.Handle) == 1 &&
                            base.ProcessDialogChar(sb.ToString()[0]))
                        {
                            return true;
                        }
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        internal static bool IsFormMinimized(System.Windows.Forms.Form form)
        {
            var f = form;
            while (f != null)
            {
                if (f.WindowState == FormWindowState.Minimized)
                    return true;
                f = f.Parent != null ? f.Parent.FindForm() : null;
            }
            return false;
        }

        protected override void OnClientSizeChanged(EventArgs e)
        {
        }

        Size _lastClientSize = Size.Empty;
        Size _lastClientSizeInsideScrollbars = Size.Empty;
        bool _lastClientSizeSet;
        Size _lastDisplaySize = Size.Empty;
        bool _doingAdvancedAnchorLayout = false;

        void ClientSizeChanged()
        {
            _task.InvokeOnUIThread(() => _containerFormBehavior.ContainedClientSizeChanged(ClientSize));

            if (!_lastClientSizeSet) _lastClientSizeInsideScrollbars = _lastClientSize = _originalClientSize;
            _lastClientSizeSet = true;

            if (_creatingWindowHandle || IsFormMinimized(this)) return;

            Func<int> getSmallestLeft =
                () =>
                {
                    if (DesignMode || !_displayed || base.RightToLeft != RightToLeft.Yes || IsFormMinimized(this))
                        return 0;

                    var result = ClientRectangle.Width;
                    foreach (System.Windows.Forms.Control control in this.Controls)
                    {
                        if (control != _dummyControl)
                            result = Math.Min(control.Left, result);
                    }
                    return result;
                };

            var smallestLeftBefore = getSmallestLeft();

            var displaySizeAccordingToLastClientSize = GetDisplaySize(_lastClientSize, _lastClientSize);
            if (displaySizeAccordingToLastClientSize != _lastDisplaySize && _displaySizeChanged != null)
                _DisplaySizeChangedDueToChangesInControlBounds(displaySizeAccordingToLastClientSize);
            var currentDisplaySize = GetDisplaySize(GetClientSize(true), _lastClientSizeInsideScrollbars);

            if (currentDisplaySize.Width < displaySizeAccordingToLastClientSize.Width && _displaySizeChanged != null)
            {
                var widthReduction = displaySizeAccordingToLastClientSize.Width - currentDisplaySize.Width;
                var maxToleratedWidthReduction = widthReduction;
                CollectFireflyControls(this,
                    control => control.ProvideMaxToleratedFormWidthReduction(x => maxToleratedWidthReduction = x));
                if (maxToleratedWidthReduction < widthReduction)
                {
                    displaySizeAccordingToLastClientSize.Width -= (widthReduction - maxToleratedWidthReduction);
                    _DisplaySizeChangedDueToChangesInControlBounds(displaySizeAccordingToLastClientSize);
                }
            }

            _lastClientSize = GetClientSize(true);
            _lastClientSizeInsideScrollbars = GetClientSize(false);
            _lastDisplaySize = currentDisplaySize;
            if (_displaySizeChanged != null)
            {
                _doingAdvancedAnchorLayout = true;
                try
                {
                    _zOrder.RunWhileSuspended(() => _displaySizeChanged(currentDisplaySize, false));
                    var smallestLeftAfter = getSmallestLeft();

                    if (smallestLeftBefore >= 0 && smallestLeftAfter < 0)
                    {
                        foreach (System.Windows.Forms.Control control in this.Controls)
                            control.Left += -smallestLeftAfter;

                        currentDisplaySize = GetDisplaySize(_lastClientSize, _lastClientSize);
                        if (currentDisplaySize != _lastDisplaySize)
                        {
                            _DisplaySizeChangedDueToChangesInControlBounds(currentDisplaySize);
                            _lastDisplaySize = currentDisplaySize;
                        }
                    }
                }
                finally
                {
                    _doingAdvancedAnchorLayout = false;
                }
            }
            _refreshAutoScroll.SetToRunOnResume();
        }

        void _DisplaySizeChangedDueToChangesInControlBounds(Size newDisplaySize)
        {
            _displaySizeChanged(newDisplaySize, true);
            _originalDisplaySize = newDisplaySize;
        }

        SuspendedCommandClass _refreshAutoScroll = new SuspendedCommandClass(() => new DisablingSuspendManager(), () => { }, true);

        void RefreshAutoScroll(Size currentDisplaySize)
        {
            if (!_autoScroll) return;
            if (IsDisposed) return;
            if (!DesignMode)
                base.AutoScroll = currentDisplaySize.Width > ClientSize.Width + (TitleBar ? 1 : 2) || currentDisplaySize.Height > ClientSize.Height + (TitleBar ? 1 : 2);
            AdjustFormScrollbars(base.AutoScroll);
        }

        bool _autoScroll = true;
        [BehaviorCategory]
        public new bool AutoScroll
        {
            get { return _autoScroll; }
            set
            {
                _autoScroll = value;
                if (DesignMode)
                    base.AutoScroll = _autoScroll;
            }
        }

        internal bool BaseAutoScrollForTesting
        {
            get
            {
                Context.Current.UICommands.Flush(false);
                return base.AutoScroll;
            }
        }

        protected override void AdjustFormScrollbars(bool displayScrollbars)
        {
            // Not Tested !
            if (_doingAdvancedAnchorLayout) return;
            base.AdjustFormScrollbars(displayScrollbars);
        }
        protected override void SetClientSizeCore(int x, int y)
        {
            base.SetClientSizeCore(x, y);
            ClientSizeChanged();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            ClientSizeChanged();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (_originalClientSize.IsEmpty) return;
            if (!_doingAdvancedAnchorLayout && levent.AffectedControl != this &&
                (levent.AffectedProperty == "Location" || levent.AffectedProperty == "Bounds") &&
                _displaySizeChanged != null)
            {
                _refreshAutoScroll.SetToRunOnResume();
            }
        }

        class myActionsForControls : ActionsForControls
        {
            Form _parent;

            public myActionsForControls(Form parent)
            {
                _parent = parent;
            }

            public void AutoSkipToNextControl(char lastChar)
            {
                _parent._task.AutoSkipToNextColumn(lastChar);
            }

            public void SetNoActiveControl()
            {
                _parent.SetNoActiveControl();
            }

            public void NotifyActiveControlChanged(InputControlBase activeControlBase, Action enableRelevantCommands)
            {
                _parent.__SetActiveControl(new InputControlBaseToControlBeingActivated(activeControlBase));
                enableRelevantCommands();
            }

            class InputControlBaseToControlBeingActivated : ControlBeingActivated
            {
                InputControlBase _control;

                public InputControlBaseToControlBeingActivated(InputControlBase control)
                {
                    _control = control;
                }

                public void DoOnColumnControl(Action<ColumnControl> what)
                {
                    ((IControl)_control).DoOnColumnControl(what);
                }

                public Control GetWinformsControlToSetAsActiveControl()
                {
                    return _control;
                }
            }

            public void EnableCommand(Command cmd, bool enable)
            {
                _parent._enableFocusedControlCommand(cmd, enable);
            }

            public void HandleCommand(Command command, object[] args, ControlBase sender, Action<CommandHandling> handle)
            {
                _parent._task.HandleCommand(command, args, sender, handle);
            }

            public void HandleMouseDownOnControl(GoToControl goToControl, ControlBase controlBase, System.Windows.Forms.Control controlClicked, bool leftButtonWasUsed, MouseButtons originalMouseButtons, Action sendMouseDown, Action sendMouseUp)
            {
                _parent.HandleMouseDownOnControl(
                    (action, @base, before) => action(goToControl),
                    controlBase, controlClicked, Point.Empty,
                    () => _parent._suspendManager.AddCommandForAfterResume(() => _parent.SendMouseMessageToWindows(controlClicked, originalMouseButtons, sendMouseDown, sendMouseUp), true), false);
            }

            public void OnMouseWheel(MouseEventArgs args)
            {
                _parent.OnMouseWheel(args);
            }

            public void RequestFocusedControlChange(Action focus)
            {
                _parent.RequestFocusedControlChange(focus);
                _parent._lastActiveControl = _parent.ActiveControl;
            }

            public void SetHoveredControl(ControlBase controlBase)
            {
                _parent.SetHoveredControl(controlBase);
            }

            public void ControlDisabled(ControlBase controlBase)
            {
                if (_parent._hoveredControl == controlBase)
                    _parent.SetHoveredControl(null);
            }

            public bool IsExpandable(IControl control)
            {
                return _parent._task.IsExpandable(control);
            }

            public void ControlEditingEndedWithoutLeave()
            {
                _parent._task.ControlEditingEndedWithoutLeave();
            }

            public void RunActionWhichMayCauseAFocusChange(Action<FocusForm> action, ControlBase requestingControl, bool actionNotCausedByUserInteraction)
            {
                _parent.RunActionWhichMayCauseAFocusChange(
                    focusThisForm =>
                    {
                        action(doWhenFormIsFocused =>
                                   {
                                       focusThisForm(
                                           obj => doWhenFormIsFocused(succeeded => obj(requestingControl, succeeded)),
                                           (isWithinActiveTask, raiseCommand, runWithoutCommand) => raiseCommand(Command.BeforeControlClick, isWithinActiveTask ? requestingControl : null));
                                   });

                    }, requestingControl, actionNotCausedByUserInteraction);
            }

            public bool IsHovered(ControlBase control)
            {
                return _parent._hoveredControl == control;
            }

            public void CommitEditingOfFocusedControl()
            {
                _parent._focusedControl.EndEditing((restartEditing, stayFocused) => restartEditing(), false, false);
            }

            public void ClearBeforeControlClickCommand()
            {
                _parent._task.ClearBeforeControlClickCommand();
            }

            public SelectedRowsData GetSelectedRowsData()
            {
                return _parent._task.GetSelectedRowsData();
            }

            public SelectedRows GetSelectedRows()
            {
                return _parent._task.GetSelectedRows();
            }

            public void RowWasChanged()
            {
                _parent._task.RowWasChanged();
            }

            public void DoOnUIThread(Action action)
            {
                _parent._task.InvokeOnUIThread(action);
            }

            public void DoOnNonUIThread(Action action)
            {
                _parent._task.InvokeOnLogicThread(action);
            }

            public FormForExpandingTextBox GetFormForExpandedTextBox()
            {
                return new FormForExpandingTextBoxClass(_parent);
            }

            public InputControlBase GetPreviousControlWithSameData(InputControlBase controlBase, ColumnBase columnBase)
            {
                var previousControl = (InputControlBase)null;
                Action<InputControlBase> setResult = c => previousControl = c;
                _parent.ForEachControlInTabOrder(
                    control =>
                    {
                        var cb = control as InputControlBase;
                        if (cb != null)
                        {
                            if (cb == controlBase)
                            {
                                setResult = @base => { };
                                return;
                            }
                            ((IControl)cb).DoOnColumnControl(columnControl => columnControl.DoOnColumn(
                                columnBase1 =>
                                {
                                    if (columnBase == columnBase1)
                                        setResult(cb);
                                }));
                        }
                    });
                return previousControl;
            }

            public InputControlBase GetNextControlWithSameData(InputControlBase controlBase, ColumnBase columnBase)
            {
                var nextControl = (InputControlBase)null;
                Action<InputControlBase> setResult = base1 => { };
                _parent.ForEachControlInTabOrder(
                    control =>
                    {
                        var cb = control as InputControlBase;
                        if (cb != null)
                        {
                            if (cb == controlBase)
                            {
                                setResult = c =>
                                                {
                                                    nextControl = c;
                                                    setResult = @base => { };
                                                };
                                return;
                            }
                            ((IControl)cb).DoOnColumnControl(columnControl => columnControl.DoOnColumn(
                                columnBase1 =>
                                {
                                    if (columnBase == columnBase1)
                                        setResult(cb);
                                }));
                        }
                    });
                return nextControl;
            }

            public void Enqueue(Action action)
            {
                _parent._task.Enqueue(action);
            }

            public void GridResized(Action populateGrid)
            {
                _parent._task.RefreshPartialView(populateGrid);
            }

            public bool FocusIsAllowedForAllControls()
            {
                return _parent._task.FocusIsAllowedForAllControls();
            }

            public void InnerTextBoxClicked()
            {
                _parent._task.InnerTextBoxClicked();
            }

            public void SendCurrentRowTo(Action<DataProviderRow> action)
            {
                _parent._task.SendCurrentRowTo(action);
            }

            public bool IsFormInFocus()
            {
                return _parent._IsInFocus();
            }

            public void BeginInvoke(Action action)
            {
                _parent._task.BeginInvoke(action);
            }

            public void RunInFlowContext(Action action, FlowActionVisitor flowActionVisitor)
            {
                _parent._task.RunInFlowContext(action, flowActionVisitor);
            }

            public void ReloadSubFormInActiveTask(SubForm subForm)
            {
                _parent._task.ReloadSubFormInActiveTask(subForm);
            }

            public void EnqueueAsFirst(Action action)
            {
                _parent._task.EnqueueAsFirst(action);
            }

            public void ControlTabIndexChanged()
            {
                if (_parent._tabOrderMode != TabOrderMode.Auto)
                    _parent._task.TabOrderChanged();
            }

            public void GridColumnsOrderChanged()
            {
                if (_parent._tabOrderMode == TabOrderMode.Auto)
                    _parent._task.TabOrderChanged();
            }

            public void DoWhileCurrentHandledKeyIs(string key, Action action)
            {
                _parent._task.DoWhileCurrentHandledKeyIs(key, action);
            }

            public bool LoadingSubForms()
            {
                return _parent._loadingSubForms;
            }

            public bool InitialFormSizeComputed()
            {
                return _parent._initialSizeComputed;
            }
        }

        void RequestFocusedControlChange(Action focus)
        {
            if (!IsMdiChild)
                focus();
            else
            {
                var f = MdiParent.ActiveMdiChild as Form;
                if (f == null)
                    focus();
                else
                {
                    if (f.GetContext() == GetContext())
                        focus();
                }
            }
        }

        bool _enableScrollToControl;

        internal void _SetActiveControl(ControlBeingActivated controlBeingActivated)
        {
            if (_isSameLevelForm && Parent != null)
            {
                var p = Parent as Form;
                if (p != null)
                {
                    p.__SetActiveControl(controlBeingActivated);
                    return;
                }
            }
            __SetActiveControl(controlBeingActivated);
        }

        SuspendedCommandClass _scrollGridContainedControlIntoView = new SuspendedCommandClass(() => new DisablingSuspendManager(), () => { }, true);

        void __SetActiveControl(ControlBeingActivated controlBeingActivated)
        {
            var scrollGridContainedControlIntoView = false;
            _disableFocusedControlCommands();
            controlBeingActivated.DoOnColumnControl(control =>
                {
                    _focusedControl = control;
                    if (control.GetControlBase() != null)
                    {
                        if (control.GetControlBase() != _lastFocusedControl.GetControlBase())
                            scrollGridContainedControlIntoView = true;
                        _lastFocusedControl = control;
                    }
                });

            var c = controlBeingActivated.GetWinformsControlToSetAsActiveControl();
            if (c != _dummyControl) Context.Current.UICommands.Flush(true);
            _task.InvokeOnUIThread(
                () =>
                {
                    if (this.IsHandleCreated)
                        SendMessage(new HandleRef(this, this.Handle), 0x127, (IntPtr)((1 << 16) | 2), IntPtr.Zero); // WM_CHANGEUISTATE: UIS_CLEAR + UISF_HIDEFOCUS

                    _enableScrollToControl = true;
                    try
                    {
                        if (c is ContainerControl)
                            ActiveControl = c;
                        else
                            ((IContainerControl)this).ActivateControl(c);
                    }
                    finally
                    {
                        _enableScrollToControl = false;
                    }
                });
            if (scrollGridContainedControlIntoView)
                _scrollGridContainedControlIntoView.SetToRunOnResume();

            _lastActiveControl = ActiveControl;
            _task.ReevaluateExpand();
        }

        ColumnControl _focusedControl = new DummyColumnControl();
        ColumnControl _lastFocusedControl = new DummyColumnControl();

        private Action<Command, bool> _enableFocusedControlCommand = (command, b) => { };
        System.Windows.Forms.Control _lastActiveControl;

        ControlBase _hoveredControl;

        void SetHoveredControl(ControlBase hovered)
        {
            if (_hoveredControl != hovered)
            {
                var old = _hoveredControl;
                _hoveredControl = hovered;

                if (old != null)
                {
                    old._HoveredChanged();
                    _task.HandleCommand(Command.MouseLeave, new object[0], old, handling => handling.OnCurrentlyActiveTask(invoking => invoking.Invoke(() => { })));
                }
                if (_hoveredControl != null)
                {
                    var x = _hoveredControl;
                    _task.HandleCommand(Command.MouseEnter, new object[0], x, handling => handling.OnCurrentlyActiveTask(invoking => invoking.Invoke(() => { })));
                    x._HoveredChanged();
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            SetHoveredControl(null);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            SetHoveredControl(null);
        }

        internal void InvokeMouseMoveForTesting()
        {
            OnMouseMove(new MouseEventArgs(MouseButtons.None, 0, 0, 0, 0));
        }

        System.Collections.Generic.List<Action<PropertyBinder>> _bindingConsumers =
            new List<Action<PropertyBinder>>();

        System.Windows.Forms.Panel _expandedPanel = null;

        bool _ignoreZOrderChanges = false;

        [StructLayout(LayoutKind.Sequential)]
        class MINMAXINFO
        {
            public POINT ptReserved;
            public POINT ptMaxSize;
            public POINT ptMaxPosition;
            public POINT ptMinTrackSize;
            public POINT ptMaxTrackSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        class POINT
        {
            public int x;
            public int y;
        }

        static Form()
        {
            AccessibilityEnabled = true;
        }

        public static bool AccessibilityEnabled { get; set; }
        public static bool StealKeyboardFocusFromForeignWindows { get; set; }

        bool _inWMPaint = false;

        protected override void WndProc(ref Message m)
        {
            if (this.DesignMode)
            {
                base.WndProc(ref m);
                return;
            }

            if (m.Msg == 276 && m.WParam.ToInt32() == 7 && RightToLeft == RightToLeft.Yes)
            {
                m.Result = IntPtr.Zero;
                return;
            }
            if (m.Msg == 61 && !AccessibilityEnabled)
            {
                DefWndProc(ref m);
                return;
            }
            if (m.Msg == 0x46)
            {
                WINDOWPOS windowpos =
                    (WINDOWPOS)System.Runtime.InteropServices.Marshal.PtrToStructure(
                                    m.LParam, typeof(WINDOWPOS));
                if (((windowpos.flags & 0x4) == 0))
                {
                    if (_ignoreZOrderChanges && !base.TopLevel)
                    {
                        windowpos.flags |= 0x0004;
                        System.Runtime.InteropServices.Marshal.StructureToPtr(windowpos, m.LParam, false);
                        return;
                    }
                }
            }
            if (_displayed && m.Msg == 0x10) //WM_CLOSE
            {
                CloseByClickingXForTesting();
                return;
            }
            if (m.Msg == 1)
            {
                CreateMyControls();
            }
            if (m.Msg == 0x24) // WM_GETMINMAXINFO
            {
                base.WndProc(ref m);
                var mmi = (MINMAXINFO)Marshal.PtrToStructure(m.LParam, typeof(MINMAXINFO));
                if (!_titleBar.Value || _creatingWindowHandle)
                {
                    mmi.ptMinTrackSize.x = 0;
                    mmi.ptMinTrackSize.y = 0;
                }
                if ((!MinimumSize.IsEmpty || !MinimumTrackSize.IsEmpty) && WindowState != FormWindowState.Maximized)
                {
                    var mts = MinimumTrackSize;
                    mts = SizeFromClientSize(mts);
                    mmi.ptMinTrackSize.x = Math.Min(Size.Width, Math.Max(MinimumSize.Width, mts.Width));
                    mmi.ptMinTrackSize.y = Math.Min(Size.Height, Math.Max(MinimumSize.Height, mts.Height));
                }
                mmi.ptMaxTrackSize.x = Int16.MaxValue;
                mmi.ptMaxTrackSize.y = Int16.MaxValue;
                Marshal.StructureToPtr(mmi, m.LParam, false);
                m.Result = IntPtr.Zero;
                return;
            }

            if (_displayed && m.Msg == 0x112 /* WM_SYSCOMMAND */ && Dock == DockStyle.Fill &&
                ((int)m.WParam & 0xfff0) == 0xF010 /* SC_MOVE */)
            {
                return;
            }

            if (_displayed && m.Msg == 0x112 /* WM_SYSCOMMAND */ &&
                (((int)m.WParam & 0xfff0) == 0xF040 || ((int)m.WParam & 0xfff0) == 0xF050) /* SC_NEXTWINDOW | SC_PREVWINDOW */)
            {
                return;
            }

            if (m.Msg == 0x86 && (int)m.WParam == 1 && !TitleBar && Border == ControlBorderStyle.Thick) return;

            if (m.Msg == 0x7b) // WM_CONTEXTMENU
            {
                var c = Control.FromHandle(m.WParam);
                if (c != null && c != this && c != _dummyControl && GetControlBase(c) == null) return;
            }

            if (m.Msg == 0x0210) // WM_PARENTNOTIFY
            {
                var type = (int)(0xFFFF & (long)m.WParam);
                if (type == 0x0201 || type == 0x0207 || type == 0x0204 || type == 0x020B || type == 0x0246) // Mouse button down
                {
                    if (TopLevel && !this.ContainsFocus && GetChildAtPoint(new Point((int)m.LParam & 0xffff, (int)m.LParam >> 16)) is ToolStrip)
                        this.Activate();
                }
            }

            if (m.Msg == 0xF) // WM_PAINT
            {
                _inWMPaint = true;
                try
                {
                    base.WndProc(ref m);
                }
                finally
                {
                    _inWMPaint = false;
                }
            }
            else
                base.WndProc(ref m);

            if (_displayed && m.Msg == 0x112 /* WM_SYSCOMMAND */)
            {
                var scCommand = ((int)m.WParam & 0xfff0);
                if (Dock == DockStyle.Fill && scCommand == 0xF010 /* SC_MOVE */)
                    return;
                var bringFocus = _lastActiveForm != this; // Not Tested
                switch (scCommand)
                {
                    case 0xf060: /* SC_CLOSE */
                    case 0xF070: /* SC_VSCROLL */
                    case 0xF080: /* SC_HSCROLL */
                    case 0xF100: /* SC_KEYMENU */
                        bringFocus = false;
                        break;
                    case 0xF020: /* SC_MINIMIZE */
                        bringFocus = true;
                        break;
                }
                if (bringFocus)
                {
                    if (_forceTopLevel || ((Parent == null && Owner != null) && scCommand == 0xF010 /* SC_MOVE */))
                        _task.InvokeOnLogicThread(() => _formsManager.ReturnFocusToActiveForm());
                    else
                        BringFocusToForm(() => { }, true);
                }
                if (!ChildWindow)
                {
                    if (scCommand == 0xF030 || scCommand == 0xF120 || scCommand == 0xF020 || scCommand == 0xF000)
                        _task.Raise(Command.WindowResize, null, () => { });
                    if (scCommand == 0xF010)
                        _task.Raise(Command.WindowMove, null, () => { });
                }
            }
        }

        Size _minimumSize;
        public Size MinimumTrackSize
        {
            get
            {
                return _minimumSize;
            }
            set
            {
                _minimumSize = value;
            }
        }

        protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
        {
            base.ScaleControl(factor, specified);
            _minimumSize = new Size((int)(_minimumSize.Width * factor.Width), (int)(_minimumSize.Height * factor.Height));
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            _Activated();
            if (TopLevel && _lastActiveForm != this)
                _task.InvokeOnLogicThread(() => _formsManager.ReturnFocusToActiveForm());
        }

        void BringFocusToForm(Action andDo, bool causedByMouse)
        {
            if (causedByMouse && !SetFocusOnMouseClickWhileSubFormIsRunning && HasRunningSubForm())
            {
                andDo();
                return;
            }
            BringFocusToForm((isWithinActiveTask, raiseCommand, runWithoutCommand) => raiseCommand(Command.BeforeWindowClick, null), andDo);
        }

        void BringFocusToFormWithoutRaisingBeforeWindowClickCommand(Action andDo)
        {
            BringFocusToForm((task, command, withoutCommand) => withoutCommand(), andDo);
        }

        void BringFocusToForm(AllowUserToHandleEventBefore a, Action andDo)
        {
            RunActionWhichMayCauseAFocusChange(focusForm => focusForm(control => andDo(), a), null, false);
        }

        delegate void BringFocusDelegate(Action<GoToControl> andDo, ControlBase controlBase, AllowUserToHandleEventBefore a);
        void BringFocus(Action<GoToControl> andDo, ControlBase controlBase, AllowUserToHandleEventBefore a)
        {
            RunActionWhichMayCauseAFocusChange(focusForm => focusForm(andDo, a), controlBase, true);
        }

        void RunActionWhichMayCauseAFocusChange(Action<FocusThisForm> action, ControlBase controlWhichMayRequireFocus, bool preserveLastClickedControl)
        {
            if (!preserveLastClickedControl)
                SetLastClickedControl(controlWhichMayRequireFocus);
            action((andDo, allowUserToHandleEventBefore) => _formsManager.GoTo(andDo, allowUserToHandleEventBefore, controlWhichMayRequireFocus));
        }

        protected override Point ScrollToControl(System.Windows.Forms.Control activeControl)
        {
            // This is not tested - sorry

            if ((!_enableScrollToControl && activeControl == ActiveControl) ||
                activeControl is dummyControl || activeControl is System.Windows.Forms.Form ||
                activeControl.FindForm() != this)
                return DisplayRectangle.Location;

            var cb = activeControl as ControlBase;
            if (cb != null && !cb._ScrollIntoViewWhenFocused())
                return DisplayRectangle.Location;

            var width = ClientRectangle.Width;
            var height = ClientRectangle.Height;
            var bounds = activeControl.Bounds;
            if (activeControl.Parent != this)
            {
                bounds = RectangleToClient(activeControl.Parent.RectangleToScreen(bounds));
            }

            if (ClientRectangle.Contains(bounds)) return new Point(DisplayRectangle.X, DisplayRectangle.Y);

            var targetX = bounds.Width >= width ? (RightToLeft == RightToLeft.Yes ? width - bounds.Width : 0) : (width - bounds.Width) / 2;
            var targetY = bounds.Height > ClientRectangle.Height ? bounds.Y : Math.Max(2, (height - bounds.Height) / 2);

            var x = DisplayRectangle.X + (targetX - bounds.X);
            var y = DisplayRectangle.Y + (targetY - bounds.Y);

            if (x < ClientRectangle.Width - DisplayRectangle.Width) x = ClientRectangle.Width - DisplayRectangle.Width;
            if (y < ClientRectangle.Height - DisplayRectangle.Height) y = ClientRectangle.Height - DisplayRectangle.Height;

            return new Point(x, y);
        }

        protected override void OnInvalidated(InvalidateEventArgs e)
        {
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct WINDOWPOS
        {
            public System.IntPtr hwnd;
            public System.IntPtr hwndInsertAfter;
            public int x;
            public int y;
            public int cx;
            public int cy;
            public int flags;
        }

        ChildControlPaintingHelper _childControlPaintHelper;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int left;
            public int top;
            public int right;
            public int bottom;

            public RECT(int left, int top, int right, int bottom)
            {
                this.left = left;
                this.top = top;
                this.right = right;
                this.bottom = bottom;
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, ExactSpelling = true)]
        static extern bool AdjustWindowRectEx(ref RECT lpRect, int dwStyle, bool bMenu, int dwExStyle);

        Action<CreateParams> _createParamsModifier = delegate { };
        protected override CreateParams CreateParams
        {
            get
            {
                System.Windows.Forms.CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000004;
                _createParamsModifier(cp);

                if (string.IsNullOrEmpty(base.Text) && !base.ControlBox && FormBorderStyle == FormBorderStyle.Sizable)
                    cp.Style &= ~0x00800000;

                if (_maximizeBox != null && !_maximizeBox.Value)
                    cp.Style &= ~0x10000;

                var style = cp.Style & -553648129;
                var lpRect = new RECT(0, 0, base.ClientSize.Width, base.ClientSize.Height);
                AdjustWindowRectEx(ref lpRect, style, false, cp.ExStyle);
                cp.Width = lpRect.right - lpRect.left;
                cp.Height = lpRect.bottom - lpRect.top;
                return cp;
            }
        }

        void FormForUIController.SetBrowseState(bool on)
        {
            _task.InvokeOnUIThread(
                () =>
                {
                    foreach (var cc in _columnControls)
                    {
                        cc.SetBrowseState(on);
                    }
                });
        }

        class myChildControlPaintingHelperClient : ChildControlPaintingHelperClient
        {
            Form _parent;

            public myChildControlPaintingHelperClient(Form parent)
            {
                _parent = parent;
            }

            public void RecreateHandle()
            {
                _parent.RecreateHandle();
            }

            public void Invalidate(Rectangle invalidRect)
            {
                _parent.Invalidate(invalidRect, false);
            }

            public void RegisterCreateHandleListener(CreateHandleListener listener)
            {
                _parent._createHandleListener = listener;
            }

            public void RegisterCreateParamsModifier(Action<CreateParams> modifier)
            {
                _parent._createParamsModifier = modifier;
            }

            public void RegisterInvalidateByChildListener(Action<Rectangle> listener)
            {
                _parent._invalidateByChildListener = listener;
            }
        }
        protected virtual string Translate(string term)
        {
            return term;
        }

        ZOrder _zOrder;
        public Form()
        {
            SetFocusOnMouseClickWhileSubFormIsRunning = true;
            _binding = new Binding(this);
            _transparentPainter = new TransparentPainter(this);
            _childControlPaintHelper = new ChildControlPaintingHelper(new myChildControlPaintingHelperClient(this));
            _zOrder = new ZOrder(this, () => _autoZOrder, () => DesignMode, () => true);
            _zOrder.Init();
            InitColorAndFont();

            this.SetStyle(System.Windows.Forms.ControlStyles.SupportsTransparentBackColor, true);
            this.SetStyle(System.Windows.Forms.ControlStyles.UserPaint, true);
            this.SetStyle(System.Windows.Forms.ControlStyles.AllPaintingInWmPaint | System.Windows.Forms.ControlStyles.Opaque, true);
            SetStyle(System.Windows.Forms.ControlStyles.ResizeRedraw, true);


            _text = new Property<string>(delegate { }, () => " ", true, false,
                                             value =>
                                             {
                                                 var x = (Translate(value) ?? "").TrimEnd(' ');
                                                 if (x.Length == 0)
                                                     x = " ";
                                                 _task.InvokeOnUIThread(
                                                     () =>
                                                     {
                                                         if (((System.Windows.Forms.Form)this).ControlBox || base.Text != string.Empty)
                                                             ChangeFormText(x);
                                                         _containerFormBehavior.UpdateTitleText(x);
                                                         if (_textChanged != null)
                                                             _textChanged(this, new EventArgs());
                                                     });
                                             });
            ChangeFormText(" ");


            _titleBar = new Property<bool>(delegate (bool value)
                                               {
                                                   var cs = ClientSize;
                                                   if (value)
                                                   {
                                                       ((System.Windows.Forms.Form)this).ControlBox = true;
                                                       _text.ReApply();
                                                       _systemMenu.ReApply();
                                                       _minimizeBox.ReApply();
                                                       _maximizeBox.ReApply();
                                                   }
                                                   else
                                                   {
                                                       ChangeFormText(string.Empty);
                                                       ((System.Windows.Forms.Form)this).ControlBox = false;
                                                       ((System.Windows.Forms.Form)this).MinimizeBox = false;
                                                       ((System.Windows.Forms.Form)this).MaximizeBox = false;
                                                   }
                                                   ClientSize = cs;
                                                   ResetTheBorder();
                                               }, true);

            _systemMenu = new Property<bool>(delegate (bool value)
                                                 {
                                                     if (_titleBar.Value)
                                                         ((System.Windows.Forms.Form)this).ControlBox = value;
                                                 }, true);

            _minimizeBox = new Property<bool>(delegate (bool value)
                                                  {
                                                      if (_titleBar.Value)
                                                          ((System.Windows.Forms.Form)this).MinimizeBox = value;
                                                  }, true);


            _maximizeBox = new Property<bool>(delegate (bool value)
                                                  {
                                                      if (_titleBar.Value)
                                                          ((System.Windows.Forms.Form)this).MaximizeBox = value;
                                                  }, true);

            _allowDrop = new Property<bool>(delegate
                                                {
                                                    Error.NotYetImplemented();
                                                }, true);

            _backgroundImage = new Property<string>(delegate (string value)
                                                        {

                                                            _backImage = GetImage(value);
                                                        }, "");

            _fitToMDI = new Property<bool>(false);

            _startPosition = new Property<WindowStartPosition>(
                delegate (WindowStartPosition value)
                {
                    switch (value)
                    {
                        case WindowStartPosition.Custom:
                            base.StartPosition = FormStartPosition.Manual;
                            break;
                        case WindowStartPosition.CenterScreen:
                            base.StartPosition = FormStartPosition.CenterScreen;
                            break;
                        case WindowStartPosition.Default:
                            base.StartPosition = FormStartPosition.WindowsDefaultLocation;
                            break;
                        case WindowStartPosition.CenterParent:
                        case WindowStartPosition.CenterMDI:
                            base.StartPosition = FormStartPosition.CenterScreen;
                            break;
                    }
                    if (IsHandleCreated) AdjustPositionAccordingToStartPosition();
                }, WindowStartPosition.Default, false);
            base.StartPosition = FormStartPosition.WindowsDefaultLocation;
            _rightToLeft = new Property<System.Windows.Forms.RightToLeft>(delegate (System.Windows.Forms.RightToLeft value)
                                                                              {
                                                                                  base.RightToLeft = value;
                                                                              }, System.Windows.Forms.RightToLeft.Inherit);
            _rightToLeft.ReApply();

            base.AutoScaleMode = AutoScaleMode.None;
            DisableMDIChildZOrdering = true;
            MouseWheelScrollsSingleRow = true;
        }

        void ChangeFormText(string text)
        {
            if (!IsHandleCreated || ((System.Windows.Forms.Form)this).ControlBox)
                ((System.Windows.Forms.Form)this).Text = text;
            else
            {
                ((System.Windows.Forms.Form)this).ControlBox = true;
                ((System.Windows.Forms.Form)this).Text = text;
                ((System.Windows.Forms.Form)this).ControlBox = false;
            }
        }

        public void EvaluateFormCreationBindings()
        {
            _binding.Apply();
        }

        class myControlForAdvancedAnchor : ControlForSpecialAnchorManager
        {
            Control _parent;

            public myControlForAdvancedAnchor(Control parent)
            {
                _parent = parent;
            }

            public Control Parent
            {
                get { return _parent.Parent; }
            }

            public void SetBounds(int left, int top, int width, int height, int clippedWidth)
            {
                _parent.SetBounds(left, top, width, height);
            }

            public void SetAnchor(AnchorStyles anchorStyles)
            {
                _parent.Anchor = anchorStyles;
            }

            public Rectangle GetCurrentBounds()
            {
                return _parent.Bounds;
            }
        }

        protected virtual Image GetImage(string imageLocation)
        {
            return Image.FromFile(imageLocation);
        }


        internal Form(Action<PropertyBinder> additionalBindingConsumer)
            : this()
        {
            _bindingConsumers.Add(additionalBindingConsumer);
        }

        System.Drawing.Point CenterToSize(System.Drawing.Size size)
        {
            System.Drawing.Size formSize = SizeFromClientSize(IgnoreBoundClientSizeInCenteredStartPosition ? _originalClientSize : ClientSize);
            return new Point((size.Width - formSize.Width) / 2, (size.Height - formSize.Height) / 2);
        }

        [Browsable(false)]
        [DefaultValue(false)]
        public bool IgnoreBoundClientSizeInCenteredStartPosition { get; set; }

        System.Windows.Forms.Control GetParentWithCondition(System.Windows.Forms.Control child, Predicate<System.Windows.Forms.Control> condition)
        {
            if (child == null) return null;
            if (child != this && condition(child)) return child;
            var x = GetParentWithCondition(child.Parent, condition);
            if (x != null) return x;
            var f = child as System.Windows.Forms.Form;
            if (f != null) return GetParentWithCondition(f.Owner, condition);
            return null;
        }

        System.Drawing.Image _backImage = null;

        protected override void OnPaint(PaintEventArgs e)
        {
            PrivatePaint(e, _inWMPaint, !_inWMPaint);
        }

        protected override void OnPrint(PaintEventArgs e)
        {
            PrivatePaint(e, false, true);
        }


        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (ContextMenuStrip == null && ChildWindow)
            {
                var x = ParentForm;
                while (x != null)
                {
                    if (x.MdiParent != null)
                    {
                        ContextMenuStrip = x.MdiParent.ContextMenuStrip;
                        break;
                    }
                    x = x.ParentForm;
                }
            }
            if (DesignMode)
                base.AutoScroll = _autoScroll;
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            PaintMyBackground(e.Graphics);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_backImage != null)
                {
                    _backImage.Dispose();
                    _backImage = null;
                }
                if (_cachedBackImage != null)
                {
                    _cachedBackImage.Dispose();
                    _cachedBackImage = null;
                }
                _lastBackImagePainted = null;
                ContextMenuStrip = null;
                if (_expandedPanel != null)
                    _expandedPanel.Dispose();
                _specialAnchorManager.Dispose();
                if (_lastActiveForm == this)
                    __lastActiveForm = null;
                _subFormState.CleanUp();
            }

            base.Dispose(disposing);
        }

        #region Properties
        Property<System.Windows.Forms.RightToLeft> _rightToLeft;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public new System.Windows.Forms.RightToLeft RightToLeft { get { return _rightToLeft.Value; } set { _rightToLeft.Value = value; } }

        [System.Reflection.Obfuscation(Exclude = true)]
        static bool ShouldSerializeRightToLeft()
        {
            return true;
        }
        bool ShouldSerializeShowInTaskbar()
        {
            return true;
        }

        Property<string> _backgroundImage;
        ///<summary>
        /// The path to the filename containing this <This/>'s background image
        ///</summary>
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public string BackgroundImageLocation { get { return _backgroundImage.Value; } set { _backgroundImage.Value = value; } }
        ImageLayout _bgImageLayout = ImageLayout.Tile;
        public ImageLayout BackgroundImageLayout
        {
            get { return _bgImageLayout; }
            set
            {
                _bgImageLayout = value;
                Invalidate();
            }
        }

        Property<string> _text = new Property<string>(" ");
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        [System.ComponentModel.DefaultValue("")]
        public new string Text { get { return _text.Value; } set { _text.Value = value; } }

        System.EventHandler _textChanged;
        public new event System.EventHandler TextChanged { add { _textChanged += value; } remove { _textChanged -= value; } }

        ControlBorderStyle _border = ControlBorderStyle.Thick;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public ControlBorderStyle Border
        {
            get { return _border; }
            set
            {
                if (_border != value)
                {
                    _border = value;
                    ResetTheBorder();
                }
            }
        }

        void ResetTheBorder()
        {
            var cs = ClientSize;
            switch (_border)
            {
                case ControlBorderStyle.None:
                    if (_titleBar.Value)
                        base.FormBorderStyle = FormBorderStyle.FixedSingle;
                    else
                        base.FormBorderStyle = FormBorderStyle.None;
                    break;
                case ControlBorderStyle.Thin:
                    if (_toolWindow)
                        base.FormBorderStyle = FormBorderStyle.FixedToolWindow;
                    else
                        base.FormBorderStyle = FormBorderStyle.FixedSingle;
                    break;
                case ControlBorderStyle.Thick:
                    if (_toolWindow)
                        base.FormBorderStyle = FormBorderStyle.SizableToolWindow;
                    else
                        base.FormBorderStyle = FormBorderStyle.Sizable;
                    break;
                default:
                    throw new Error.DidNotAnticipateThis();
            }
            SetSizeAccordingToClientSize(cs);
        }

        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new FormBorderStyle FormBorderStyle
        {
            get { return base.FormBorderStyle; }
            set { }
        }

        CreateHandleListener _createHandleListener = delegate { };

        void AdjustPositionAccordingToStartPosition()
        {
            Action<Point> setNewLocation =
                location =>
                {
                    base.StartPosition = FormStartPosition.Manual;
                    if (_binding.HasIntEvent("Top"))
                        location.Y = Location.Y;
                    if (_binding.HasIntEvent("Left"))
                        location.X = Location.X;
                    Location = location;
                };

            if (((_startPosition.Value == WindowStartPosition.CenterParent || _startPosition.Value == WindowStartPosition.CenterParentNonChildWindow) ||
                ChildWindow && _startPosition.Value == WindowStartPosition.CenterMDI) && _parentForm != null)
            {
                var pf = _parentForm;
                while (_startPosition.Value == WindowStartPosition.CenterParentNonChildWindow && pf.ChildWindow && pf._parentForm != null)
                    pf = pf._parentForm;
                if (ChildWindow)
                    setNewLocation(CenterToSize(pf.ClientSize));
                else
                    pf.CenterNextForm(this, setNewLocation);
            }
            else if (_startPosition.Value == WindowStartPosition.CenterMDI ||
                _startPosition.Value == WindowStartPosition.CenterParent && _parentForm == null ||
                _startPosition.Value == WindowStartPosition.CenterScreen && !ChildWindow && !TopLevel)
            {
                System.Windows.Forms.Control container = GetParentWithCondition(
                    this, delegate (System.Windows.Forms.Control obj) { return obj is MdiClient; });
                if (container != null)
                {
                    System.Drawing.Point location = CenterToSize(container.ClientSize);
                    System.Windows.Forms.Control c = Parent;
                    while (!(c is MdiClient))
                    {
                        location.Offset(-c.Location.X, -c.Location.Y);
                        c = c.Parent;
                    }
                    setNewLocation(location);
                }
                else
                {
                    var owner = GetParentWithCondition(this,
                        control =>
                        {
                            var f = control as System.Windows.Forms.Form;
                            if (f != null)
                            {
                                if (f.IsMdiContainer) return true;
                                var ff = f as Form;
                                if (ff != null && ff.ForceTopLevel) return true;
                            }
                            return false;
                        }) as System.Windows.Forms.Form;
                    if (owner != null)
                    {
                        if (owner.IsMdiContainer)
                        {
                            foreach (Control c in owner.Controls)
                            {
                                if (c is MdiClient)
                                {
                                    var l = CenterToSize(c.ClientSize);
                                    l.Offset(c.Location);
                                    setNewLocation(owner.PointToScreen(l));
                                }
                            }
                        }
                        else if (owner.TopLevel)
                        {
                            //W8783 - center to mdi of minimized parent sdi window
                            var x = owner.PointToScreen(CenterToSize(owner.ClientSize));
                            if (x.X < 0)
                                x = new Point(0, x.Y);
                            if (x.Y < 0)
                                x = new Point(x.X, 0);
                            setNewLocation(x);
                        }
                    }
                }
            }
            else if (_startPosition.Value == WindowStartPosition.CenterScreen && TopLevel && WindowState != FormWindowState.Maximized)
            {
                var workingArea = (Owner != null ? Screen.FromControl(Owner) : Screen.FromPoint(Control.MousePosition)).WorkingArea;
                var l = CenterToSize(workingArea.Size);
                l.Offset(workingArea.Location);
                setNewLocation(l);
            }

            if (!DesignMode && IsHandleCreated && _startPosition.Value == WindowStartPosition.CenterScreen)
                base.CenterToScreen();
        }

        void CenterNextForm(Form nextForm, Action<Point> setNewLocation)
        {
            Action<Form> center =
                form =>
                {
                    var location = nextForm.CenterToSize(form.Size);
                    location.Offset(form.Parent != null ? form.Parent.PointToScreen(form.Location) : form.Location);
                    setNewLocation(nextForm.Parent != null ? nextForm.Parent.PointToClient(location) : location);
                };
            _containerFormBehavior.ProvideFormToCenterNextFormTo(center, () => center(this));
        }

        protected override void CreateHandle()
        {

            _createHandleListener(this.DesignMode, this.RightToLeftLayout, TransparentForm());

            AdjustPositionAccordingToStartPosition();
            _creatingWindowHandle = true;
            var cs = ClientSize;
            try
            {
                base.CreateHandle();
                if (cs != ClientSize && (cs.Width <= 0 || cs.Height <= 0))
                    ClientSize = cs;
            }
            finally
            {
                _creatingWindowHandle = false;
                if (cs != ClientSize) ClientSizeChanged();
            }
            if (!TopLevel)
            {
                if (Left < 0)
                    Left = 0;
                if (Top < 0)
                    Top = 0;
            }
        }

        protected override void OnCreateControl()
        {
            if (_titleBar.Value == false)
            {
                // Fix glimps of title bar
                UpdateStyles();
            }
            _subFormState.OnLoadSendToBack(_childWindow,
                () =>
                {
                    _containerFormBehavior.OnLoadSendToBack(
                        () =>
                        {
                            if (_OnLoadSendToBack())
                                ChangeFormZOrder(() => SetWindowPos(new HandleRef(this, this.Handle), new HandleRef(null, new IntPtr(1)), 0, 0, 0, 0, 0x13));
                        });
                });
            base.OnCreateControl();
        }
        private bool _creatingWindowHandle = false;

        Property<bool> _titleBar;
        [Doc.PropertyShouldDisplay]
        [WizardOfOz.Witch.UI.Designer.WindowStyleCategory]
        public bool TitleBar
        {
            get { return _titleBar.Value; }
            set
            {
                _subFormState.SetTitleBar(() => _titleBar.Value = value);
            }
        }

        Property<bool> _systemMenu;
        [Doc.PropertyShouldDisplay]
        [WizardOfOz.Witch.UI.Designer.WindowStyleCategory]
        public bool SystemMenu { get { return _systemMenu.Value; } set { _systemMenu.Value = value; } }

        Property<bool> _minimizeBox;
        [Doc.PropertyShouldDisplay]
        [WizardOfOz.Witch.UI.Designer.WindowStyleCategory]
        public new bool MinimizeBox { get { return _minimizeBox.Value; } set { _minimizeBox.Value = value; } }

        Property<bool> _maximizeBox;
        [Doc.PropertyShouldDisplay]
        [WizardOfOz.Witch.UI.Designer.WindowStyleCategory]
        public new bool MaximizeBox { get { return _maximizeBox.Value; } set { _maximizeBox.Value = value; } }

        bool _floatingWindow;
        [Doc.PropertyDocumentation("if this is a floating window")]
        [WizardOfOz.Witch.UI.Designer.WindowStyleCategory]
        [DefaultValue(false)]
        [Browsable(true)]
        public bool FloatingWindow { get { return _floatingWindow; } set { _floatingWindow = value; } }

        bool _modal = false;
        [WizardOfOz.Witch.UI.Designer.WindowStyleCategory]
        [DefaultValue(false)]
        [Browsable(true)]
        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public new bool Modal { get { return _modal; } set { _modal = value; } }

        bool _forceTopLevel = false;
        [WizardOfOz.Witch.UI.Designer.WindowStyleCategory]
        [DefaultValue(false)]
        [Browsable(true)]
        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public bool ForceTopLevel { get { return _forceTopLevel; } set { _forceTopLevel = value; } }

        bool _toolWindow = false;
        [WizardOfOz.Witch.UI.Designer.WindowStyleCategory]
        [DefaultValue(false)]
        public bool ToolWindow
        {
            get { return _toolWindow; }
            set
            {
                if (_toolWindow != value)
                {
                    _toolWindow = value;
                    ResetTheBorder();
                }
            }
        }

        Property<bool> _fitToMDI;
        [Doc.PropertyDocumentation("if this <This/>'s size will be bound to the size of it's containing MDI.")]
        [WizardOfOz.Witch.UI.Designer.WindowStyleCategory]
        public bool FitToMDI { get { return _fitToMDI.Value; } set { _fitToMDI.Value = value; } }

        Property<bool> _allowDrop;
        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        new bool AllowDrop { get { return _allowDrop.Value; } set { _allowDrop.Value = value; } }

        public bool OnLoadSendToBack { get; set; }

        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        [System.ComponentModel.Browsable(true)]
        public new Size ClientSize
        {
            get { return GetClientSize(true); }
            set
            {
                SetSizeAccordingToClientSize(value);
            }
        }

        void SetSizeAccordingToClientSize(Size clientSize)
        {
            base.Size = SizeFromClientSize(clientSize);
        }

        [Browsable(false)]
        [DefaultValue(false)]
        public new bool ControlBox { get { return false; } set { } }
        private bool ShouldSerializeControlBox() { return false; }

        Property<WindowStartPosition> _startPosition;
        [WizardOfOz.Witch.UI.Designer.WindowStyleCategory]
        public new WindowStartPosition StartPosition { get { return _startPosition.Value; } set { _startPosition.Value = value; } }

        #endregion


        System.Collections.Generic.Dictionary<ColumnBase, ColumnControl> _columnsToControls =
            new Dictionary<ColumnBase, ColumnControl>();
        List<ColumnControl> _columnControls = new List<ColumnControl>();

        internal InputControlBase GetControlOf(ColumnBase column)
        {
            InputControlBase result = null;
            CollectFireflyControls(this,
                delegate (IControl control)
                {
                    if (result == null)
                    {
                        control.DoOnColumnControl(
                            delegate (ColumnControl columnControl)
                            {
                                columnControl.DoOnColumn(
                                    delegate (ColumnBase columnBase)
                                    {
                                        if (columnBase == column)
                                            result = control as InputControlBase;
                                    });
                            });
                    }
                });
            return result;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = false)]
        static extern IntPtr SendMessage(HandleRef hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        bool ShouldNcActivate()
        {
            return IsHandleCreated && (_childWindow || (_fitToMDI.Value && !IsMdiChild));
        }

        void NcActivateChildWindow()
        {
            if (ShouldNcActivate())
            {
                SendMessage(new HandleRef(this, this.Handle), 0x86, new IntPtr(1), new IntPtr(0));
                if (Parent != null)
                {
                    var f = Parent.FindForm() as Form;
                    if (f != null)
                        f.NcActivateChildWindow();
                }
            }
        }

        void NcDeactivateChildWindow()
        {
            if (ShouldNcActivate())
            {
                SendMessage(new HandleRef(this, this.Handle), 0x86, new IntPtr(0), new IntPtr(0));
                if (Parent != null)
                {
                    var f = Parent.FindForm() as Form;
                    if (f != null)
                        f.NcDeactivateChildWindow();
                }
            }
        }

        static Guid _activationCommandGuid = Guid.NewGuid();
        static Form _lastActiveForm
        {
            get
            {
                if (__lastActiveForm != null && __lastActiveForm.IsAlive)
                    return (Form)__lastActiveForm.Target;
                return null;
            }
        }
        static WeakReference __lastActiveForm;

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool SendMessage(IntPtr hWnd, Int32 msg, Int32 wParam, Int32 lParam);
        [DllImport("user32.dll", CharSet = CharSet.Auto, ExactSpelling = true)]
        static extern IntPtr GetCapture();
        [DllImport("user32.dll", CharSet = CharSet.Auto, ExactSpelling = true)]
        static extern bool ReleaseCapture();

        [DllImport("user32.dll", CharSet = CharSet.Auto, ExactSpelling = true)]
        static extern bool SetWindowPos(HandleRef hWnd, HandleRef hWndInsertAfter, int x, int y, int cx, int cy, int flags);

        class dummyControl : Control
        {
            protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
            {
                base.SetBoundsCore(0, 0, 0, 0, specified);
            }
        }
        Control _dummyControl;

        class myDummyControlForDisablingAccessibility : dummyControl
        {
            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 61)
                {
                    base.DefWndProc(ref m);
                    return;
                }
                base.WndProc(ref m);
            }
        }

        public bool DisableMDIChildZOrdering { get; set; }

        void FormForTask.Display(FormContainer formContainer, FormsManager formsManager)
        {
            InternalTestableDisplay(formContainer, formsManager, DisplayShowAction);
        }

        static void DisplayShowAction(Form f)
        {
            if (!f.Visible)
            {
                f._containerFormBehavior.Show();
                f.Visible = true;
                if (!f._maximizeBox.Value && f.WindowState == FormWindowState.Maximized && f.IsMdiChild)
                    f.WindowState = FormWindowState.Normal;

                if (f.UpdateOnShow)
                {
                    f._suspendManager.Flush(true);
                    f.Refresh();
                    f.RedrawMdiClient();
                }
            }
        }
        public bool UpdateOnShow { get; set; }

        bool _OnLoadSendToBack()
        {
            return OnLoadSendToBack && !_isActualyModal;
        }

        void ChangeFormZOrder(Action change)
        {
            var old = _ignoreZOrderChanges;
            _ignoreZOrderChanges = false;
            try
            {
                change();
            }
            finally
            {
                _ignoreZOrderChanges = old;
            }
        }

        void CreateMyControls()
        {
            System.Windows.Forms.Control[] controlArray1 = new System.Windows.Forms.Control[Controls.Count];
            Controls.CopyTo(controlArray1, 0);
            foreach (System.Windows.Forms.Control control1 in controlArray1)
            {
                ControlBase controlBase = control1 as ControlBase;
                if (controlBase != null)
                    controlBase.CreateTheControl();
            }
        }

        bool _initialSizeComputed;

        internal void InternalTestableDisplay(FormContainer container, FormsManager formsManager, Action<Form> showAction)
        {
            _displayed = true;
            _formsManager = formsManager;
            if (_originalClientSize == Size.Empty)
            {
                _originalClientSize = ClientSize;
                _originalDisplaySize = GetDisplaySize();
                OnAdvancedAnchorLayoutInitialized();
                _task.InvokeOnLogicThread(_binding.Apply);
                _initialSizeComputed = true;
                _subFormState.ChangeBoundsAfterLoading();
                OnLoadingBindingsApplied();
                _refreshAutoScroll.SetToRunOnResume();
                if (RightToLeft.Yes == RightToLeft && !RightToLeftLayout)
                    _suspendManager.AddCommandForResume(() => _suspendManager.AddCommandForAfterResume(() => { if (HScroll) HorizontalScroll.Value = HorizontalScroll.Maximum; }));
            }
            _containerFormBehavior.DisplayForm(this, _task, container, formsManager, _parentForm,
                () =>
                {
                    if (SplittedChild && _parentForm != null)
                    {
                        if (_parentForm.CanHostSplittedChildren())
                        {
                            _parentForm.AddSplittedChild(this);
                            return;
                        }
                        if (!SplittedChildOnlyIfParentFormHasSplitter && !_childWindow)
                        {
                            var p = _parentForm._parentForm;
                            while (p != null)
                            {
                                if (p.CanHostSplittedChildren())
                                {
                                    p.AddSplittedChild(this);
                                    return;
                                }
                                p = p._parentForm;
                            }
                        }
                    }

                    if (_childWindow && _parent != null)
                    {
                        if (MdiParent != null) MdiParent = null;
                        base.TopLevel = false;
                        if (!_parent.Controls.Contains(this) || !_specialAnchorApplied)
                        {
                            _specialAnchorManager = new SpecialAnchorManagerClass(new myControlForAdvancedAnchor(this), _specialAnchor.Value);
                            _specialAnchorManager.ApplySpecialAnchor(_parent, false, false);
                            _specialAnchorApplied = true;
                            if (!_parent.Controls.Contains(this))
                                _parent.Controls.Add(this);
                            _subFormState.BringChildWindowToFront(this);

                            __lastActiveForm = null;

                            if (_parentForm != null)
                            {
                                var childBoundsMinusOnePixel = Bounds;
                                childBoundsMinusOnePixel.Inflate(-1, -1);
                                if (!_parentForm.DisplayRectangle.Contains(childBoundsMinusOnePixel))
                                    _suspendManager.AddCommandForResume(() => _parentForm.ClientSizeChanged());
                            }
                        }
                    }
                    else
                        container.AddChildForm(this, _parentForm, _fitToMDI.Value, _floatingWindow, _modal, _forceTopLevel);
                });

            if (MdiParent != null)
            {
                _previousActiveMdiSibling = MdiParent.ActiveMdiChild;
            }

            _task.ActivateOnDisplay(
                () =>
                {
                    _task.InvokeOnLogicThread(() => ActivateOnResume());
                    if (!Visible)
                        SetNoActiveControl();
                });
            _ignoreZOrderChanges = !_childWindow && DisableMDIChildZOrdering;

            _subFormState.ShowForm(
                () =>
                {
                    SetVisible(true, true);
                    showAction(this);

                    OnLoadBringToFront();
                });

            ForEachControlInTabOrder(
                control =>
                {
                    var f = control as Form;
                    if (f != null && f._isSameLevelForm)
                        f.InternalTestableDisplay(container, formsManager, showAction);
                });
        }

        protected virtual void OnLoadingBindingsApplied()
        {
            if (LoadingBindingsApplied != null)
                LoadingBindingsApplied();
        }

        public event Action LoadingBindingsApplied;

        void OnLoadBringToFront()
        {
            _subFormState.OnLoadBringToFront(
                () =>
                {
                    if (!_OnLoadSendToBack())
                    {
                        ChangeFormZOrder(
                            () =>
                            {
                                if (Parent != null)
                                    Parent.Controls.SetChildIndex(this, 0);
                                else if (IsHandleCreated)
                                    SetWindowPos(new HandleRef(this, this.Handle), new HandleRef(null, IntPtr.Zero), 0, 0, 0, 0, 0x13);
                            });
                    }
                });
        }

        private bool CanHostSplittedChildren()
        {
            return _containerFormBehavior.CanHostSplittedChildren();
        }

        ContainerFormBehavior _containerFormBehavior = new NoContainerForm();

        private void AddSplittedChild(Form child)
        {
            _containerFormBehavior.AddSplittedChild(child);
        }

        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            // this is Control.SetBoundsCore code - bypassing Form.SetBoundsCore

            if (this.Parent != null)
            {
                this.Parent.SuspendLayout();
            }
            try
            {
                if (((this.Left != x) || (this.Top != y)) || ((this.Width != width) || (this.Height != height)))
                {
                    if (!this.IsHandleCreated)
                    {
                        this.UpdateBounds(x, y, width, height);
                    }
                    else if (WindowState == FormWindowState.Normal)
                    {
                        int flags = 20;
                        if ((this.Left == x) && (this.Top == y))
                        {
                            flags |= 2;
                        }
                        if ((this.Width == width) && (this.Height == height))
                        {
                            flags |= 1;
                        }
                        SetWindowPos(new HandleRef(this, this.Handle), new HandleRef(null, IntPtr.Zero), x, y, width, height, flags);
                    }
                }
            }
            finally
            {
                if (this.Parent != null)
                {
                    this.Parent.LayoutEngine.InitLayout(this, specified);
                    this.Parent.ResumeLayout(true);
                }
            }
            _specialAnchorManager.BoundsChanged(false);
        }

        Size _originalClientSize = Size.Empty;
        Size _originalDisplaySize = Size.Empty;

        System.Windows.Forms.Control _parent;
        bool _parentControlSet;
        Form _parentForm;
        void FormForTask.SetParent(Form parent, bool lockParent)
        {
            if (_parentControlSet) return;
            _parent = parent;
            _parentForm = parent;
            if (lockParent) _parentControlSet = true;
        }
        /// <summary>
        /// Use when you want the form to be a child a control, instead of the <see cref="ChildWindow"/> default behavior where it is the child of the calling form.
        /// </summary>
        /// <param name="parent"></param>
        public void SetParentControl(System.Windows.Forms.Control parent)
        {
            ChildWindow = true;
            _parent = parent;
            _parentControlSet = true;
        }

        [Doc.PropertyDocumentation("The current focused control")]
        public System.Windows.Forms.Control FocusedControl
        {
            get
            {
                return _focusedControl.GetControlBase() ?? (ActiveControl == _dummyControl ? null : ActiveControl);
            }
        }

        public InputControlBase LastFocusedControl
        {
            get
            {
                return _lastFocusedControl.GetControlBase() as InputControlBase;
            }
        }

        internal bool Closing { get; private set; }

        bool _displayed = false;

        [Browsable(false)]
        public bool RestoreMaximizedMdiChildOnClosing { get; set; }

        public virtual void OnBeforeClosing()
        {
            Action<Control> doForChildControl = x => { };
            doForChildControl =
                c =>
                {
                    foreach (Control control in c.Controls)
                    {
                        var f = control as Form;
                        if (f != null)
                            f.OnBeforeClosing();
                        doForChildControl(control);
                    }
                };
            doForChildControl(this);
        }

        bool FormForTask.Deactivate(bool close)
        {
            _disableFocusedControlCommands();
            if (RestoreMaximizedMdiChildOnClosing && IsMdiChild && WindowState == FormWindowState.Maximized)
                WindowState = FormWindowState.Normal;
            if (close)
            {
                OnBeforeClosing();
                Closing = true;
                try
                {
                    _displayed = false;
                    if (_lastActiveForm == this)
                        __lastActiveForm = null;
                    if (IsHandleCreated)
                    {
                        var mdi = this.MdiParent != null ? this.MdiParent : this.Owner;
                        if (mdi != null && !mdi.IsMdiContainer) mdi = null;

                        if (MdiParent != null && _previousActiveMdiSibling != null
                            && !_previousActiveMdiSibling.IsDisposed && _previousActiveMdiSibling.CanSelect)
                        {
                            ActivateMdiChild(_previousActiveMdiSibling);
                        }
                        else
                        {
                            if (ChildWindow)
                                _suspendManager.AddCommandForResume(() => this.Close());
                            _suspendManager.Flush(false);
                        }
                        _previousActiveMdiSibling = null;

                        if (!IsDisposed)
                            this.Close();
                        _containerFormBehavior.Close();

                        RedrawMdiClient();
                    }
                }
                finally
                {
                    Closing = false;
                }
            }
            else
            {
                NcDeactivateChildWindow();
                if (FitToMDI && !IsMdiChild && !ChildWindow) SendToBack();
                if (UpdateOnShow && !ChildWindow && !_deactivatedWithoutClosing)
                {
                    _suspendManager.Flush(true);
                    Refresh();
                }
                _deactivatedWithoutClosing = true;
            }
            return true;
        }

        void RedrawMdiClient()
        {
            var mdi = this.MdiParent != null ? this.MdiParent : this.Owner;
            if (mdi == null || !mdi.IsMdiContainer) return;
            if (mdi != null)
            {
                foreach (Control c in mdi.Controls)
                {
                    var mdiClient = c as MdiClient;
                    if (mdiClient != null)
                        RedrawWindow(new HandleRef(mdiClient, mdiClient.Handle), IntPtr.Zero, new HandleRef(null, IntPtr.Zero), UpdateOnShow ? 0x180 : 0x140);
                }
            }
        }

        bool _deactivatedWithoutClosing;

        [DllImport("user32.dll", CharSet = CharSet.Auto, ExactSpelling = true)]
        static extern bool RedrawWindow(HandleRef hwnd, IntPtr rcUpdate, HandleRef hrgnUpdate, int flags);

        protected SizeF GetAverageCharSize(Font font)
        {
            return Firefly.Box.UI.GDI.Font.GetFontWithCaching(font).AverageCharSize;
        }

        class PropertyBinderClass : PropertyBinder
        {
            WizardOfOz.Witch.Engine.RecomputeManager _recomputeManager;

            public PropertyBinderClass(RecomputeManager recomputeManager)
            {
                _recomputeManager = recomputeManager;
            }

            public void BindProperties(params WizardOfOz.Witch.Engine.LateBoundRecomputeItem[] properties)
            {
                foreach (WizardOfOz.Witch.Engine.LateBoundRecomputeItem property in properties)
                {
                    property.AttachToRecomputeManager(_recomputeManager);
                }
            }
        }

        internal FormForUIController GetInternalForm()
        {
            return this;
        }

        #region Font and Color Definitions
        void InitColorAndFont()
        {

            _foreColor = new PropertyWithPreviewChange<Color>(
                delegate () { return base.ForeColor; },
                delegate (Color obj) { base.ForeColor = obj; });


            _font = new PropertyWithPreviewChange<System.Drawing.Font>(
                delegate () { return base.Font; },
                delegate (Font obj) { base.Font = obj; });
            _fontScheme = UI.FontScheme.Create(_font, null);
            _colorScheme = UI.ColorScheme.Create(_foreColor, new BackColorMSchemaMonitor(this), "ForeColor", "BackColor");
        }



        SchemeHelper<FontScheme> _fontScheme;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public FontScheme FontScheme { get { return _fontScheme.Value; } set { _fontScheme.Value = value; } }

        SchemeHelper<ColorScheme> _colorScheme;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public virtual ColorScheme ColorScheme { get { return _colorScheme.Value; } set { _colorScheme.Value = value; } }
        PropertyWithPreviewChange<System.Drawing.Font> _font;
        public override System.Drawing.Font Font
        {
            get
            {
                return _font.Value;
            }
            set
            {
                _font.Value = value;
            }
        }
        public override System.Drawing.Color ForeColor
        {
            get
            {
                return _foreColor.Value;
            }
            set
            {
                _foreColor.Value = value;
            }
        }

        private PropertyWithPreviewChange<System.Drawing.Color> _foreColor;


        #endregion

        bool _childWindow = false;
        [Doc.PropertyDocumentation("if this is a Child window. A child window is treated as a child of it's container form, it will move with it, and it's positions will be relative to the client area of it's parent form.")]
        public bool ChildWindow
        {
            get
            {
                return _childWindow;
            }
            set
            {
                _subFormState.SetChildWindow(
                    () =>
                    {
                        if (_childWindow != value)
                        {
                            _childWindow = value;
                            if (!_loaded)
                                RefreshContainerFormBehavior();
                        }
                    });
            }
        }



        Property<AdvancedAnchor> _specialAnchor = new Property<AdvancedAnchor>(new AdvancedAnchor(0, 0, 0, 0, false));
        [WizardOfOz.Witch.UI.Designer.LayoutCategory]
        public AdvancedAnchor AdvancedAnchor { get { return _specialAnchor.Value; } set { _specialAnchor.Value = value; } }
        void FormForTask.DoOnColumns(Action<ColumnBase> selectColumn)
        {
            ForEachControlInTabOrder(
                control => DoOnIControl(control,
                    icontrol => icontrol.DoOnColumnControl(columnControl => columnControl.DoOnColumn(selectColumn))));
        }

        void FormForUIController.UndoLastEdit()
        {
            if (_focusedControl != null)
                _focusedControl.UndoEditing();
        }

        WizardOfOz.Witch.Engine.ControlForFlow FormForUIController.GetFlowChecker(ColumnBase column)
        {
            ColumnControl control;
            if (!_columnsToControls.TryGetValue(column, out control))
            {
                return new dummyFlowChecker();
            }
            return control.GetFlowChecker();
        }

        void FormForUIController.PopulateFlow(FlowBuilderForForm flowBuilder)
        {
            flowBuilder.Clear();
            ForEachControlInTabOrder(
                control =>
                {
                    var controlBase = control as ControlBase;
                    if (controlBase != null)
                        controlBase.AddToFlow(flowBuilder);
                    else if (!(control is Form))
                        flowBuilder.AddControl(GetWinFormsControlForFlowWrapper(control));
                });
        }

        WinFormsControlForFlowWrapper GetWinFormsControlForFlowWrapper(Control control)
        {
            PropertiesForWinFormsControlForFlowWrapper p = new PropertiesForWinFormsControlForFlowWrapperClass(control);
            ControlExtender ce;
            if (_controlExtensions.TryGetValue(control, out ce))
                p = ce;
            return new WinFormsControlForFlowWrapper(control, p);
        }

        public void ForEachControlInTabOrder(Action<System.Windows.Forms.Control> doThis)
        {
            CollectFireflyControls(this, c => c.ReevaluateTabIndex());
            if (!_loaded && TabOrderMode == UI.TabOrderMode.Auto && !(_isSameLevelForm && Parent is Form && ((Form)Parent)._loaded))
            {
                var i = 0;
                SetTabOrderAcordingToPosition(Controls, RightToLeft == RightToLeft.Yes && !RightToLeftLayout, false, () => i++);
            }

            Action<Control> addChildren = x => { };
            addChildren = c =>
            {
                foreach (Control child in c.Controls)
                {
                    doThis(child);
                    addChildren(child);
                }
            };
            var controlList = new List<ControlWithAddChildrenFlag>();

            PopulateFlowAcordingTo(Controls,
                (control2, addChildrenAfterControl) =>
                {
                    if (TabOrderMode != TabOrderMode.Manual)
                        controlList.Add(new ControlWithAddChildrenFlag { c = control2, AddChildren = addChildrenAfterControl });
                    else
                    {
                        doThis(control2);
                        if (addChildrenAfterControl)
                            addChildren(control2);
                    }
                }, control => control != _dummyControl);

            if (controlList.Count > 0)
            {
                controlList.Sort((a, b) =>
                                     {
                                         var r = a.c.TabIndex.CompareTo(b.c.TabIndex);
                                         if (r != 0)
                                             return r;
                                         r = a.c.Top.CompareTo(b.c.Top);
                                         if (r != 0)
                                             return r;
                                         if (RightToLeft == RightToLeft.Yes && !RightToLeftLayout)
                                             return b.c.Left.CompareTo(a.c.Left);
                                         else
                                             return a.c.Left.CompareTo(b.c.Left);
                                     });
                controlList.ForEach(cwc =>
                {
                    doThis(cwc.c);
                    if (cwc.AddChildren)
                        addChildren(cwc.c);
                });
            }
        }

        class ControlWithAddChildrenFlag
        {
            public Control c;
            public bool AddChildren;
        }

        internal static void PopulateFlowAcordingTo(System.Windows.Forms.Control.ControlCollection theControls, Action<Control, bool> addControl,
            Predicate<System.Windows.Forms.Control> checkControl)
        {
            var controls = new List<System.Windows.Forms.Control>();
            foreach (System.Windows.Forms.Control o in theControls)
            {
                if (!checkControl(o)) continue;
                var f = o as Form;
                if (f == null && !(o is System.Windows.Forms.Form) || f._isSameLevelForm)
                    controls.Add(o);
            }
            controls.Sort((a, b) => a.TabIndex.CompareTo(b.TabIndex));
            foreach (var control in controls)
            {
                var controlBase = control as ControlBase;
                if (controlBase != null)
                {
                    addControl(control, false);
                    PopulateFlowAcordingTo(control.Controls, addControl, control1 => control1 is ControlBase && !((ControlBase)control1)._IgnoreWhenPopulatingFlow());
                }
                else
                {
                    var f = control as Form;
                    if (f != null && f._isSameLevelForm)
                    {
                        addControl(control, false);
                        f.ForEachControlInTabOrder(c => addControl(c, false));
                    }
                    else
                    {
                        var hasFireflyControls = false;
                        Action<Control> check = x => { };
                        check = c =>
                        {
                            foreach (Control c1 in c.Controls)
                            {
                                if (c1 is ControlBase)
                                    hasFireflyControls = true;
                                else
                                    check(c1);
                            }
                        };
                        check(control);
                        if (hasFireflyControls)
                        {
                            addControl(control, false);
                            PopulateFlowAcordingTo(control.Controls, addControl, control1 => true);
                        }
                        else addControl(control, false);
                    }
                }
            }
        }

        void ForEachSubForm(Action<ISubForm> action)
        {
            ForEachControlInZOrder(control =>
            {
                var done = false;
                DoOnIControl(control, ic =>
                {
                    done = true;
                    ic.VisitSubForm(action);
                });
                if (!done)
                    CollectFireflyControls(control, ic => ic.VisitSubForm(action));
            });
        }

        bool _loadingSubForms;
        void FormForTask.DisplaySubForms(RecomputeManager recomputeManager, bool refresh)
        {
            _loadingSubForms = false;
            _containerFormBehavior.DisplaySubForms(recomputeManager, refresh);
            ForEachSubForm(sf => sf.DisplaySubForm(recomputeManager, refresh));
        }

        void FormForTask.InitializeAsSubForm(SubForm subFormControl)
        {
            TitleBar = false;
            ChildWindow = true;
            base.TopLevel = false;
            StartPosition = WindowStartPosition.Custom;
            var x = new SubFormStateClass(this, subFormControl);
            _subFormState = x;
            x.Init();
        }

        protected void AttachToSubForm(SubForm subFormControl)
        {
            ((FormForTask)this).InitializeAsSubForm(subFormControl);
        }

        SubFormState _subFormState = new NotSubForm();
        interface SubFormState
        {
            void SetTitleBar(Action a);
            void SetChildWindow(Action set);
            void AddBindLeft(Action addAction);
            void AddBindTop(Action action);
            bool IgnoreWhenCalculatingParentFormDisplaySize();
            void OnLoadSendToBack(bool childWindow, Action action);
            void OnLoadBringToFront(Action action);
            void BringChildWindowToFront(Form childForm);
            void ChangeBoundsAfterLoading();
            void CleanUp();
            void ShowForm(Action show);
        }

        class NotSubForm : SubFormState
        {
            public void SetTitleBar(Action a)
            {
                a();
            }

            public void SetChildWindow(Action set)
            {
                set();
            }

            public void AddBindLeft(Action addAction)
            {
                addAction();
            }

            public void AddBindTop(Action action)
            {
                action();
            }

            public bool IgnoreWhenCalculatingParentFormDisplaySize()
            {
                return false;
            }

            public void OnLoadSendToBack(bool childWindow, Action action)
            {
                if (!childWindow)
                    action();
            }

            public void OnLoadBringToFront(Action action)
            {
                action();
            }

            public void BringChildWindowToFront(Form childForm)
            {
                childForm.BringToFront();
            }

            public void ChangeBoundsAfterLoading()
            {
            }

            public void CleanUp()
            {
            }

            public void ShowForm(Action show)
            {
                show();
            }
        }

        class SubFormStateClass : SubFormState
        {
            Form _form;
            SubForm _subFormControl;

            public SubFormStateClass(Form form, SubForm subFormControl)
            {
                _form = form;
                _subFormControl = subFormControl;
            }

            public void SetTitleBar(Action a)
            {
            }

            public void SetChildWindow(Action set)
            {
            }

            public void AddBindLeft(Action addAction)
            {
            }

            public void AddBindTop(Action action)
            {
            }

            public bool IgnoreWhenCalculatingParentFormDisplaySize()
            {
                return true;
            }

            public void OnLoadSendToBack(bool childWindow, Action action)
            {
            }

            public void OnLoadBringToFront(Action action)
            {
                if (_subFormControl.OnLoadBringToFront) action();
            }

            public void BringChildWindowToFront(Form childForm)
            {
                if (_subFormControl.OnLoadBringToFront || _subFormControl.Parent != _form.Parent)
                    _form.BringToFront();
                else
                {
                    if (_form._parentForm != null)
                    {
                        _form.ParticipateInZOrder = true;
                        _form._parentForm._zOrder.SetChildIndex(_form, _subFormControl);
                    }
                }
            }

            void SetFormBounds(bool isResize, bool isInitial)
            {
                _subFormControl.SetFormBounds(_form.SizeFromClientSize(_form.ClientSize), rectangle => _form.Bounds = rectangle, isResize, isInitial);
            }

            List<Action> _cleanUp = new List<Action>();
            public void ChangeBoundsAfterLoading()
            {
                Action<bool> setFormBoundsDueToSubformBoundsChange =
                    b =>
                    {
                        if (_form._suspendManager.isSuspended)
                            SetFormBounds(b, false);
                        else
                            _form._suspendManager.AddCommandForAfterResume(() => SetFormBounds(b, false));
                    };
                System.EventHandler resize = (sender, args) => setFormBoundsDueToSubformBoundsChange(true);
                System.EventHandler sfMove = (sender, args) => setFormBoundsDueToSubformBoundsChange(false);
                _subFormControl.Move += sfMove;
                _subFormControl.Resize += resize;
                _cleanUp.Add(
                    () =>
                    {
                        _subFormControl.Move -= sfMove;
                        _subFormControl.Resize -= resize;
                    });
                SetFormBounds(false, false);
                if (_subFormControl.FormLayout == SubFormLayout.AsForm && !_subFormControl.AlwaysIgnoreAdvancedAnchorOfCalledForm)
                {
                    System.EventHandler fMove = (sender, args) => _subFormControl.Location = _form.Location;
                    _form.Move += fMove;
                    _form.Resize += resize;
                    _cleanUp.Add(
                        () =>
                        {
                            _form.Move -= fMove;
                            _form.Resize -= resize;
                        });
                }
            }

            public void CleanUp()
            {
                var x = new List<Action>(_cleanUp);
                _cleanUp = new List<Action>();
                x.ForEach(y => y());
            }

            public void Init()
            {
                _form.Border = _subFormControl.Border;
                if (_subFormControl.FormLayout != SubFormLayout.AsForm || _subFormControl.AlwaysIgnoreAdvancedAnchorOfCalledForm)
                    _form.AdvancedAnchor.Enabled = false;
                if (_subFormControl.FormLayout == SubFormLayout.WithinControl)
                    SetFormBounds(false, true);
                var f = _subFormControl.FindForm() as Form;
                if (f != null)
                {
                    ((FormForTask)_form).SetParent(f, true);
                    _form.RightToLeft = f.RightToLeft;
                }
                _form.TabIndex = _subFormControl.TabIndex;
            }

            public void ShowForm(Action show)
            {
                if (_subFormControl.Visible) show();
            }
        }

        internal bool ParticipateInZOrder;

        Form FormForTask.GetForm()
        {
            return this;
        }

        void FormForUIController.HandleExitCommand(Action doDefault)
        {
            _focusedControl.HandleExitCommand(() =>
            {
                if (CloseParentFormOnExitCommand && ChildWindow)
                {
                    var p = _parentForm;
                    while (p != null && p.ChildWindow)
                        p = p._parentForm;
                    if (p != null)
                        p.CloseByClickingXForTesting();
                    else
                        doDefault();
                }
                else
                    doDefault();
            });
        }

        void FormForUIController.SetTemplateMode(bool on)
        {
            _enabledAcceptButtonClick(!on);
            _task.InvokeOnUIThread(
                () =>
                {
                    foreach (var cc in _columnControls)
                    {
                        cc.SetTemplateMode(on);
                    }
                });
        }

        void FormForTask.BeforeBindingFormToTask()
        {
            ForEachControlInTabOrder(control => DoOnIControl(control, ic => ic.VisitSubForm(sf => sf.BeforeBindingFormToTask())));
        }

        bool _isSameLevelForm;

        public void SetAsSameLevelForm()
        {
            _isSameLevelForm = true;
        }

        public void ReturnFocusToActiveForm()
        {
            _formsManager.ReturnFocusToActiveForm();
        }

        static ControlBase GetControlBaseStatic(System.Windows.Forms.Control control)
        {
            System.Windows.Forms.Control c = control;
            while (c != null && !(c is ControlBase) && !(c is Form))
                c = c.Parent;
            return c as ControlBase;
        }

        ControlBase GetControlBase(System.Windows.Forms.Control control)
        {
            System.Windows.Forms.Control c = control;
            while (c != null && !(c is ControlBase) && !(c is Form))
            {
                if (c == _expandedPanel) return _focusedControl.GetControlBase();
                c = c.Parent;
            }
            return c as ControlBase;
        }

        void FormForTask.HandleDoubleClick(System.Windows.Forms.Control controlClicked, Point location, Action dispatchToWindows)
        {
            var controlBase = GetControlBase(controlClicked);

            Action raiseDoubleClickCommand =
                () =>
                    _task.HandleCommand(Command.DoubleClick, new object[0], controlBase,
                        handling => handling.OnCurrentlyActiveTask(invoking => invoking.Raise(true)));

            if (controlBase != null && controlBase.HandlesMouseDoubleClickFocusing())
            {
                raiseDoubleClickCommand();
                dispatchToWindows();
                return;
            }

            if (FindForm(controlClicked) != this) return;

            if (controlBase == null)
            {
                dispatchToWindows();
                return;
            }

            if (Command.Select.Enabled)
                controlBase.RaiseSelectOnDoubleClick(() => _task.Raise(Command.Select, controlBase, () => { }));
            else
                controlBase.ExpandOnDoubleClick(
                    focusAllowed =>
                    {
                        if (focusAllowed)
                            _task.Raise(Command.Expand, controlBase, delegate { });
                        else
                            _task.ExpandAttemptedOnNonFocusableControl();
                    });


            if (!controlBase.IgnoreDoubleClick(controlClicked))
                raiseDoubleClickCommand();

            HandleMouseDownOnControl(BringFocus, controlBase, controlClicked, location, dispatchToWindows, false);
        }

        static Form FindForm(System.Windows.Forms.Control c)
        {
            var f = c.FindForm() as Form;
            while (f != null && f._isSameLevelForm && f.Parent != null)
                f = f.Parent.FindForm() as Form;
            return f;
        }

        [Serializable, System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct MSG
        {
            public IntPtr hwnd;
            public int message;
            public IntPtr wParam;
            public IntPtr lParam;
            public int time;
            public int pt_x;
            public int pt_y;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
        static extern bool PeekMessage([System.Runtime.InteropServices.In, System.Runtime.InteropServices.Out] ref MSG msg, System.Runtime.InteropServices.HandleRef hwnd, int msgMin, int msgMax, int remove);

        public bool MouseWheelScrollsSingleRow { get; set; }

        bool HasAncestorInFocus()
        {
            return _parentForm != null && (_parentForm._IsInFocus() || _parentForm.HasAncestorInFocus());
        }

        [Browsable(false)]
        public bool MouseWheelScrollsRowsOnlyIfFormContainsGrid { get; set; }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (DesignMode)
            {
                base.OnMouseWheel(e);
                return;
            }

            if (_multipleRowsControl == null && MouseWheelScrollsRowsOnlyIfFormContainsGrid ||
                _multipleRowsControl != null && !_multipleRowsControl.ScrollRowsOnMouseWheel(MouseWheelScrollsRowsOnlyIfFormContainsGrid))
                return;

            if (MouseWheelScrollsRowsOnlyIfFormContainsGrid && !_IsInFocus() && HasAncestorInFocus())
                BringFocusToForm(() => { }, false);

            var e1 = e as HandledMouseEventArgs;
            e1.Handled = true;
            for (int i = 0; i < (Math.Max(1, Math.Abs(e.Delta) / SystemInformation.MouseWheelScrollDelta) * (MouseWheelScrollsSingleRow ? 1 : SystemInformation.MouseWheelScrollLines)); i++)
            {
                if (i > 0) _task.Enqueue(() => Context.Current.UICommands.Flush(true));
                var m = new MSG();
                _task.HandleCommand(e.Delta > 0 ? Command.GoToPreviousRow : Command.GoToNextRow, new object[0], null, handling => handling.OnThisTask(invoking => invoking.Raise(handler => PeekMessage(ref m, new System.Runtime.InteropServices.HandleRef(null, IntPtr.Zero), 0x201, 0x201, 0), true)));
            }
        }

        void FormForTask.RefreshListSources()
        {
            CollectFireflyControls(this, control =>
                                             {
                                                 var l = control as ListControlBase;
                                                 if (l != null)
                                                     l.RefreshListSources();
                                             });
        }

        bool FormForTask.ParkedControlIs(ControlBase controlBase)
        {
            return _focusedControl.GetControlBase() == controlBase;
        }

        public void BlockUIChangesWhile(Action runningThis)
        {
            CollectFireflyControls(this, control => control.BlockUIChanges());
            try
            {
                runningThis();
            }
            finally
            {
                CollectFireflyControls(this, control => control.UnblockUIChanges());
            }
        }

        public void PaintImmediate()
        {
            if (_hasControls) // not tested
                Refresh();
        }

        class dummyFlowChecker : WizardOfOz.Witch.Engine.ControlForFlow
        {
            public bool CheckEnabled()
            {
                return false;
            }

            public void DoValidating()
            {
            }

            public void ActivateTemplateMode(Action selectionSucceeded)
            {
            }

            public bool AreYou(IControl thisControl)
            {
                return false;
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
            }

            public void Leave(bool stopOnInvalidInput, bool forceInputValidation, bool performControlLeave, bool forceDuplicateIndexCheck,
                Action performDupIndexCheckAndThrowExceptionIfFailed, Action andDo)
            {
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
                return false;
            }
        }

        bool _loaded = false;

        void FormForTask.MakeParentOf(Action<Form> me, Action delegateUpCallStack)
        {
            me(this);
        }


        ContainerSerializationHelper WizardOfOz.Witch.UI.Designer.FormForDesignerSerialization.Helper
        {
            get { return _helper; }
            set { _helper = value; }
        }

        public bool PaintChildControls
        {
            get { return _childControlPaintHelper.PaintChildControls; }
            set { _childControlPaintHelper.PaintChildControls = value; }
        }
        internal bool WasNotYetDeserialized
        {
            get { return _helper == null; }
        }

        private Action _disableFocusedControlCommands = () => { };

        bool _allowHelpRequested;

        void SetAllowHelpRequested(bool value)
        {
            _allowHelpRequested = value;
            if (Parent == null) return;
            var f = Parent.FindForm() as Form;
            if (f != null)
                f.SetAllowHelpRequested(value);
        }

        protected override void OnHelpRequested(HelpEventArgs hevent)
        {
            if (!_allowHelpRequested)
            {
                hevent.Handled = true;
                return;
            }
            base.OnHelpRequested(hevent);
        }

        void FormForTask.AddActionsTo(EventHandlerBuilder builder)
        {
            var focusedControlCommands = new Dictionary<Command, Action<bool>>();
            _enableFocusedControlCommand =
                (command, b) =>
                {
                    Action<bool> r;
                    if (focusedControlCommands.TryGetValue(command, out r))
                        r(b);
                };
            _disableFocusedControlCommands =
                () =>
                {
                    foreach (var pair in focusedControlCommands)
                    {
                        pair.Value(false);
                    }
                };

            TextBox.TextBoxActions.AddAction addTextBoxAction =
                (command, box, isCursorMovementCommand) =>
                {
                    builder.Add(command, (ctrl, args) =>
                        {
                            Action a = () => _focusedControl.VisitTextBox(
                                tb =>
                                {
                                    Context.Current.UICommands.Flush(false);
                                    _task.InvokeOnUIThread(() => box(tb));
                                    Context.Current.UICommands.Flush(false);
                                });
                            if (isCursorMovementCommand)
                                _task.WrapTextBoxCursorMovementCommnad(a);
                            else
                                a();
                        }, action => focusedControlCommands.Add(command, action));
                };

            TextBox.TextBoxActions.AddActions(addTextBoxAction);
            addTextBoxAction(Command.ExpandTextBox,
                             delegate
                             {
                                 _focusedControl.ToggleExpand();
                             }, false);
            addTextBoxAction(Command.UndoEditing,
                             tb =>
                             {
                                 ((FormForUIController)this).UndoLastEdit();
                             }, false);

            TreeView.AddActions(
                delegate (Command command, Action<TreeView> action)
                {
                    builder.Add(command,
                                delegate
                                {
                                    _focusedControl.VisitTreeView(action);
                                }, action1 => focusedControlCommands.Add(command, action1));
                });
            Button.AddActions(
                (command, action) =>
                builder.Add(command, (ctrl, args) => action(_focusedControl),
                            action1 => focusedControlCommands.Add(command, action1)));

            builder.Add(Command.RepaintForm,
                        delegate
                        {
                            Invalidate(true);
                        });

            builder.Add(Command.Help,
                        delegate
                        {
                            SetAllowHelpRequested(true);
                            try
                            {
                                _focusedControl.InvokeHelpRequested(() => _task.InvokeOnUIThread(() => this.OnHelpRequested(new HelpEventArgs(MousePosition))));
                            }
                            catch (Exception ex)
                            {
                                HelpRequestFailed(ex);
                            }
                            finally
                            {
                                SetAllowHelpRequested(false);
                            }
                        });

            builder.Add(Command.ShowContextMenu,
                    delegate
                    {
                        _task.InvokeOnUIThread(() => this.ContextMenuStrip.Show());
                    });

            FindControlByType<TabControl>(
                delegate (TabControl tabControl)
                {
                    builder.Add(Command.SelectNextTabPage,
                                delegate
                                {
                                    tabControl.FocusAndSelectNextTab();
                                });
                    builder.Add(Command.SelectPreviousTabPage,
                                delegate
                                {
                                    tabControl.FocusAndSelectPreviousTab();
                                });
                }, delegate { });

            FindControlByType<TreeView>(
                delegate (TreeView treeView)
                {
                    builder.Add(Command.InsertChildNode,
                                delegate
                                {
                                    treeView.InsertChildNode();
                                });
                },
                delegate
                {
                    builder.Add(Command.InsertChildNode, delegate { });
                });

            builder.Add(Command.RefreshSubForm, (ctrl, args) => _formsManager.RefreshSubForm(control => SubForm.DoesControlMatchSubformRefreshCommandArgs(control, args)));

            builder.Add(Command.ChangeColor,
                (ctrl, args) =>
                {
                    _focusedControl.VisitRichTextBox(
                        box =>
                        {
                            var cd = new ColorDialog { Color = box.SelectionColor, FullOpen = true };
                            if (cd.ShowDialog() == DialogResult.OK)
                                box.SelectionColor = cd.Color;
                        });
                });

            builder.Add(Command.ChangeFont,
                (ctrl, args) =>
                {
                    _focusedControl.VisitRichTextBox(
                        box =>
                        {
                            var fd = new FontDialog { Font = box.SelectionFont };
                            if (fd.ShowDialog() == DialogResult.OK)
                                box.SelectionFont = fd.Font;
                        });
                });

            builder.Add(Command.Indent,
                (ctrl, args) =>
                    _focusedControl.VisitRichTextBox(
                        box => box.SelectionIndent += 20));

            builder.Add(Command.AlignRichTextBoxLeft,
                (ctrl, args) =>
                {
                    _focusedControl.VisitRichTextBox(
                        box =>
                        {
                            box.SelectionAlignment = HorizontalAlignment.Left;
                        });
                });

            builder.Add(Command.AlignRichTextBoxRight,
                (ctrl, args) =>
                {
                    _focusedControl.VisitRichTextBox(
                        box =>
                        {
                            box.SelectionAlignment = HorizontalAlignment.Right;
                        });
                });
            builder.Add(Command.AlignRichTextBoxCenter,
                (ctrl, args) =>
                {
                    _focusedControl.VisitRichTextBox(
                        box =>
                        {
                            box.SelectionAlignment = HorizontalAlignment.Center;
                        });
                });

            builder.Add(Command.ToggleRichTextBoxBullet,
                (ctrl, args) =>
                {
                    _focusedControl.VisitRichTextBox(
                        box =>
                        {
                            box.SelectionBullet = !box.SelectionBullet;
                        });
                });

            builder.Add(Command.AcceptButtonClick,
                (control, objects) =>
                {
                    if (AcceptButton != null)
                        AcceptButton.PerformClick();
                }, obj => _enabledAcceptButtonClick = obj);
        }

        Action<bool> _enabledAcceptButtonClick = x => { };

        protected virtual void HelpRequestFailed(Exception exception)
        {

        }

        void FindControlByType<controlType>(Action<controlType> doIfFound, Action doIfNotFound) where controlType : class
        {
            CollectFireflyControls(this,
                delegate (IControl control)
                {
                    var c = control as controlType;
                    if (c != null)
                    {
                        doIfFound(c);
                        doIfFound = type => { };
                        doIfNotFound = () => { };
                    }
                });
            doIfNotFound();
        }

        class FormForExpandingTextBoxClass : FormForExpandingTextBox
        {
            Form _parent;
            public FormForExpandingTextBoxClass(Form parent)
            {
                _parent = parent;
            }

            public void ShowPanel(System.Windows.Forms.Control withThisControl, System.Drawing.Rectangle requestedArea)
            {
                if (_parent._expandedPanel == null)
                {
                    _parent._expandedPanel = new Panel();
                    _parent._expandedPanel.Visible = false;
                    _parent._expandedPanel.BackColor = System.Drawing.Color.White;
                    _parent._expandedPanel.BorderStyle = BorderStyle.FixedSingle;
                    _parent.Controls.Add(_parent._expandedPanel);
                }

                _parent._expandedPanel.Controls.Clear();
                _parent._expandedPanel.Controls.Add(withThisControl);
                _parent._expandedPanel.SetBounds(requestedArea.X, requestedArea.Y, requestedArea.Width, requestedArea.Height);
                _parent._expandedPanel.BringToFront();
                _parent._expandedPanel.Visible = true;
            }

            public void HidePanel()
            {
                _parent._expandedPanel.Visible = false;
            }
        }

        void TransparencySupportingControl.Paint(System.Windows.Forms.PaintEventArgs e)
        {
            if (TransparentChildForm())
            {
                var abortPaint = true;
                foreach (Control control in Controls)
                {
                    if (control != _dummyControl && control is CanBePaintedByParent && control.Visible)
                    {
                        abortPaint = false;
                        break;
                    }
                }
                if (abortPaint) return;
            }
            PrivatePaint(e, false, true);
        }

        void PaintMyBackground(System.Drawing.Graphics g)
        {
            if (TransparentForm()) return;

            var fullDisplayRectangle = DisplayRectangle;
            if (Padding != Padding.Empty)
            {
                fullDisplayRectangle.Offset(-Padding.Left, -Padding.Top);
                fullDisplayRectangle.Inflate(Padding.Horizontal, Padding.Vertical);
            }

            if (TransparentChildForm())
            {
                _transparentPainter.PaintWithBackground(new GraphicsWrapperClass(new PaintEventArgs(g, fullDisplayRectangle),
                    fullDisplayRectangle.Size), true);
                return;
            }

            var bc = GetBackColorThatIsNotTransparent(BackColor);

            _bgPainter.Paint(g, bc, fullDisplayRectangle, GetBackColorThatIsNotTransparent);

            if (_backImage != null)
            {
                if (_lastBackImagePainted == null || _lastBackImagePainted != _backImage || _cachedBackImage.Size != fullDisplayRectangle.Size)
                {
                    if (_cachedBackImage != null) _cachedBackImage.Dispose();
                    _cachedBackImage = new System.Drawing.Bitmap(fullDisplayRectangle.Width, fullDisplayRectangle.Height);
                    var bmpGraphics = (System.Drawing.Graphics)null;
                    try
                    {
                        bmpGraphics = System.Drawing.Graphics.FromImage(_cachedBackImage);
                        using (Graphics wg1 = Graphics.FromGraphics(bmpGraphics))
                        {
                            using (var y = new GUIDrawer(wg1))
                            {
                                _bgPainter.Paint(y, bc, fullDisplayRectangle, GetBackColorThatIsNotTransparent);
                                new ImagePainterWithLayout(_backImage, _bgImageLayout, new Rectangle(Point.Empty, _cachedBackImage.Size), false, y, false, false).Paint();
                            }
                        }
                    }
                    finally
                    {
                        if (bmpGraphics != null)
                            bmpGraphics.Dispose();
                    }
                }
                g.DrawImageUnscaled(_cachedBackImage, fullDisplayRectangle);
                _lastBackImagePainted = _backImage;
            }
        }

        Image _lastBackImagePainted;
        Image _cachedBackImage;

        Color GetBackColorThatIsNotTransparent(Color bc)
        {
            if (bc == Color.Transparent)
            {
                if (DesignMode)
                    bc = Color.White;
                else
                {
                    var f = this;
                    while (bc == Color.Transparent && f != null && f._childWindow && f.Parent != null)
                    {
                        var x = f.Parent.FindForm();
                        bc = x == null ? ColorScheme.GetBackThatIsNotTransparent() : x.BackColor;
                        f = x as Form;
                    }
                    if (bc == Color.Transparent) bc = ColorScheme.GetBackThatIsNotTransparent();
                }
            }
            return bc;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            if (TransparentChildForm())
            {
                var parent = Parent as ParentOfTransparentControls;
                if (parent != null)
                    parent.AddTransparentChildControl(this);
            }
        }

        bool TransparentChildForm()
        {
            return BackColor == Color.Transparent && BackGradientStyle == GradientStyle.None && _backImage == null && ChildWindow && !DesignMode && (Parent is Form);
        }

        BackgroundPaintManager _bgPainter = new BackgroundPaintManager();
        public GradientStyle BackGradientStyle
        {
            get { return _bgPainter.BackGradientStyle; }
            set { _bgPainter.BackGradientStyle = value; }
        }

        public ColorScheme BackGradientColorScheme
        {
            get { return _bgPainter.BackGradientColorScheme; }
            set { _bgPainter.BackGradientColorScheme = value; Invalidate(); }
        }

        public Color BackGradientColor1
        {
            get { return _bgPainter.BackGradientColor1; }
            set { _bgPainter.BackGradientColor1 = value; Invalidate(); }
        }

        public Color BackGradientColor2
        {
            get { return _bgPainter.BackGradientColor2; }
            set { _bgPainter.BackGradientColor2 = value; Invalidate(); }
        }

        bool TransparentForm()
        {
            return _allowTransparentBackColor && !_childWindow && _backImage == null && !DesignMode && BackColor == System.Drawing.Color.Transparent && BackGradientStyle == GradientStyle.None; ;
        }

        void PrivatePaint(System.Windows.Forms.PaintEventArgs e, bool calledFromOnPaint, bool doNotClip)
        {
            _childControlPaintHelper.Paint(this, e, (graphics, rectangle) => PaintMyBackground(graphics),
                RightToLeftLayout && RightToLeft.Yes == RightToLeft, calledFromOnPaint, doNotClip);
        }

        bool CanPaintChildControls.PaintsChildControls()
        {
            return _childControlPaintHelper.PaintsChildControls();
        }

        void CanPaintChildControls.InvalidateByChild(Rectangle invalidRect)
        {
            _invalidateByChildListener(invalidRect);
        }

        void CanPaintChildControls.UpdateByChild()
        {
            Update();
        }

        void ParentOfTransparentControls.PaintAsBackground(System.Windows.Forms.PaintEventArgs e)
        {
            PaintMyBackground(e.Graphics);
        }

        IControl FormForTask.GetCurrentControl()
        {
            return _focusedControl.GetIControl();
        }

        void FormForTask.RemoveDisplayedDataFromControls(bool entityColumnsOnly = false)
        {
            foreach (System.Windows.Forms.Control control in Controls)
            {
                ControlBase myControl = control as ControlBase;
                if (myControl != null)
                    myControl.RemoveDisplayedDataFromControls(entityColumnsOnly);
            }
        }

        void FormForTask.ClearDefaultDataFromControls()
        {
            foreach (var cc in _columnControls)
                cc.ClearDefaultData();
        }

        void FormForTask.UserAskedToPutString(string stringToPut, Action defaultAction)
        {
            foreach (var c in stringToPut)
            {
                Context.Current.UICommands.Flush(false);
                var x = FocusedControl as ControlBase;
                if (x == null) return;
                _task.InvokeOnUIThread(() => x.InputCharByCommand(c));
            }
        }

        void FormForTask.HandleKey(Keys keyData, Action dispatchToWindows, LetFrameworkHandleKey letFrameworkHandle)
        {
            if (_loaded)
            {
                if (!KeyMap.InternallyHandledKey(new KeyCombination(keyData)))
                    dispatchToWindows();
                else if (_focusedControl != null)
                {
                    _focusedControl.HandleKey(keyData, dispatchToWindows,
                        () => letFrameworkHandle(dispatchToWindows),
                        () => _task.RunHandlers(new KeyCombination(keyData, false, true), _focusedControl.GetControlBase(), dispatchToWindows));
                }
                else
                    letFrameworkHandle(null);
            }
            else
                dispatchToWindows();
        }

        void FormForTask.HandleChar(char c, Action dispatchToWindows)
        {
            if (_loaded && _focusedControl != null)
                _focusedControl.HandleChar(c, dispatchToWindows);
            else
                dispatchToWindows();
        }


        void FormForTask.CheckKeyContext(KeyContextResult result)
        {
            if (_multipleRowsControl != null)
                _multipleRowsControl.CheckKeyContext(result);
            _focusedControl.CheckKeyContext(result);
            if (RightToLeft == RightToLeft.Yes)
                result.RightToLeftForm();
            if (AcceptButton != null)
                result.HasAcceptButton();
        }

        static void ActivateMdiChild(System.Windows.Forms.Form form)
        {
            if (form.MdiParent.ActiveMdiChild != form)
            {
                if (form.ActiveControl != null && !form.ActiveControl.CanFocus && form is Form)
                    ((IContainerControl)form).ActivateControl(((Form)form)._dummyControl);
                form.Activate();
            }
        }

        void ActivateOnResume()
        {
            //Error.Debug("ActivateOnResume of {0}", this.GetType());
            var x = new WeakReference(this);
            ActivateOnResume(() => x.Target as Form);
        }
        static void ActivateOnResume(Func<Form> form)
        {
            Context.Current.UICommands.AddSuspendedCommandWithId(_activationCommandGuid,
                delegate
                {
                    var me = form();
                    if (me == null) return;
                    var af = ActiveForm;
                    var bringTopLevelToFront = me.BringTopLevelToFrontOnActivation;
                    if (_lastActiveForm != me)
                    {
                        IntPtr capture = GetCapture();
                        if (capture != IntPtr.Zero)
                        {
                            var c = System.Windows.Forms.Control.FromHandle(capture);
                            if (c == null || FindForm(c) != me)
                            {
                                SendMessage(capture, 0x1f, 0, 0);
                                ReleaseCapture();
                            }
                        }
                        if (me.ActiveControl != me._lastActiveControl)
                            me.ActiveControl = me._lastActiveControl;
                        __lastActiveForm = new WeakReference(me);
                    }
                    if (me.ActiveControl == null && me._lastActiveControl != null)
                        me.ActiveControl = me._lastActiveControl;

                    var activeTopMostForm = af;
                    if (activeTopMostForm != null)
                        activeTopMostForm = GetTopMostForm(activeTopMostForm);

                    if (bringTopLevelToFront && ((activeTopMostForm == null) || !(af is Form) && !Context.IsMdiContainer(activeTopMostForm)))
                        bringTopLevelToFront = false;

                    var f = (System.Windows.Forms.Form)me;
                    while (f != null)
                    {
                        if (f.IsMdiChild)
                        {
                            if (af != f.MdiParent && (bringTopLevelToFront || activeTopMostForm == f.MdiParent))
                                f.MdiParent.Activate();
                            ActivateMdiChild(f);
                        }
                        else if (f.TopLevel)
                        {
                            if (af != f && (bringTopLevelToFront || activeTopMostForm == GetTopMostForm(f)))
                                f.Activate();
                        }
                        else if (f.Parent != null)
                        {
                            f = f.Parent.FindForm();
                            continue;
                        }
                        break;
                    }
                    me.NcActivateChildWindow();
                },
                () =>
                {
                    var me = form();
                    return me != null && !me.IsDisposed;
                }, true);
        }

        static System.Windows.Forms.Form GetTopMostForm(System.Windows.Forms.Form f)
        {
            var topMostForm = f;
            while (topMostForm.Parent != null || topMostForm.Owner != null)
            {
                var f1 = topMostForm.Parent != null ? topMostForm.Parent.FindForm() : topMostForm.Owner;
                if (f1.InvokeRequired) break;
                topMostForm = f1;
            }
            return topMostForm;
        }

        [BehaviorCategory]
        public bool BringTopLevelToFrontOnActivation { get; set; }

        System.Windows.Forms.Form _previousActiveMdiSibling;
        bool _previousActiveMdiSiblingWasMaximized;

        void FormForTask.Reactivate(Action activateFormInParentTask)
        {
            if (IsDisposed) return;

            _formsManager.RequestReactivation(this, () => ((FormForTask)this).Activate(activateFormInParentTask));
        }

        void FormForTask.Activate(Action activateFormInParent)
        {
            if (IsDisposed) return;

            ActivateOnResume();
            _focusedControl.Reactivate();
        }

        void FormForTask.AlwaysForcePaintWhileBusyProcessing(Action paint)
        {
            paint();
        }


        FormsManager _formsManager = new dummyFormsManager();
        class dummyFormsManager : FormsManager
        {
            public void GoTo(Action<GoToControl> cmd, AllowUserToHandleEventBefore allowUserToHandleEventBefore, ControlBase controlWhichMayRequireFocus)
            {
                cmd((control, reached) => reached());
            }

            public void RefreshSubForm(Func<IControl, bool> isThisTheSubformToRefresh)
            {
            }

            public void ReturnFocusToActiveForm()
            {
            }

            public void RequestReactivation(Form form, Action reactivate)
            {
                reactivate();
            }
        }

        void ParentOfTransparentControls.AddTransparentChildControl(System.Windows.Forms.Control childControl)
        {
            _transparentPainter.AddTransparentChildControl(childControl);
        }
        TransparentPainter _transparentPainter;
        ContainerSerializationHelper _helper;

        void HandleMouseDownOnControl(BringFocusDelegate bringFocus, ControlBase controlBase, System.Windows.Forms.Control controlClicked, Point location, Action sendToWindows, bool raiseClick)
        {
            SetLastClickedControl(controlBase.GetInnerControlBase(controlClicked, location));
            if (controlBase.HandlesMouseFocusing(controlClicked, location))
            {
                sendToWindows();
                return;
            }
            if (_useClickCommand && raiseClick)
                controlBase.RaiseClickCommand(controlClicked, location, c => _task.Raise(Command.Click, c, () => { }));

            var x = controlBase.BlockMouseDown(controlClicked, location);

            bringFocus(
                goToControl =>
                {
                    if (!x && !controlBase.HandleMouseDownAndReturnTrueToCancelMouseMessage(
                        succeeded => goToControl(controlBase, succeeded), controlClicked, location))
                    {
                        sendToWindows();
                        _task.MouseDownOnControlSentToWindows();
                    }
                }, controlBase,
                (isWithinActiveTask, raiseCommand, runWithoutCommand) => controlBase.RaiseBeforeControlClick(c => raiseCommand(Command.BeforeControlClick, c), location, isWithinActiveTask));
        }

        void SendMouseMessageToWindows(System.Windows.Forms.Control controlClicked, MouseButtons originalButtons, Action sendMouseDown,
            Action sendMouseUp)
        {
            if (controlClicked.IsDisposed) return;
            if (IsHandleCreated && (originalButtons != System.Windows.Forms.Control.MouseButtons ||
                !controlClicked.ClientRectangle.Contains(controlClicked.PointToClient(System.Windows.Forms.Control.MousePosition))))
            {
                sendMouseDown();
                sendMouseUp();
            }
            else
                sendMouseDown();
        }

        bool _IsInFocus()
        {
            return _task.IsCurrentInCallStack();
        }

        void FormForTask.HandleMouseDown(Control controlClicked, bool leftButtonWasUsed, Point location, Action dispatchToWindows, Action sendMouseUp)
        {
            MouseButtons mouseButtonsBefore = System.Windows.Forms.Control.MouseButtons;
            Action sendToWindows = () => { };
            sendToWindows =
                () =>
                {
                    sendToWindows = () => { };
                    _task.InvokeOnUIThread(() => SendMouseMessageToWindows(controlClicked, mouseButtonsBefore, dispatchToWindows, sendMouseUp));
                };

            if (!leftButtonWasUsed && !_allowRightMouseButtonActivation && !_IsInFocus()) return;

            var controlBase = GetControlBase(controlClicked);

            if (controlBase != null)
            {
                HandleMouseDownOnControl(BringFocus, controlBase, controlClicked, location, sendToWindows, leftButtonWasUsed);
            }
            else if (controlClicked == this)
                BringFocusToForm(sendToWindows, true);
            else
            {
                SetLastClickedControl(controlClicked);
                if (_useClickCommand && leftButtonWasUsed && controlClicked != null && controlClicked.Enabled)
                    _task.Raise(Command.Click, new WinFormsControlWrapper(controlClicked), () => { });
                if (ShouldBringFocusToControlWhenMouseDown(controlClicked))
                    BringFocus(goToControl => goToControl(new WinFormsControlWrapper(controlClicked), () => sendToWindows()), null, (isWithinActiveTask, raiseCommand, runWithoutCommand) => runWithoutCommand());
                else if (!_IsActiveFormOrContainsActiveForm())
                    BringFocusToForm(() => sendToWindows(), true);
                _task.EnqueueAsFirst(() => sendToWindows());
            }
        }

        bool _IsActiveFormOrContainsActiveForm()
        {
            var af = _lastActiveForm as System.Windows.Forms.Form;
            while (af != this && af != null && af.Parent != null)
                af = af.Parent.FindForm();
            return af == this;
        }

        void FormForTask.HandleLeftMouseUp(Control controlClicked)
        {
            if (_specialDoubleClickFlag)
                ((FormForTask)this).HandleDoubleClick(controlClicked, _lastClickedLocationInControl, () => { });
        }

        bool ShouldBringFocusToControlWhenMouseDown(Control onThisControl)
        {
            if (onThisControl == null || onThisControl is System.Windows.Forms.Form) return false;
            return (GetWinFormsControlForFlowWrapper(onThisControl).CheckEnabled() || ShouldBringFocusToControlWhenMouseDown(onThisControl.Parent));
        }

        public void EndEditingDueToChangingFocus(ControlBase controlWhichMayRequireFocus, Action andDo)
        {
            if (controlWhichMayRequireFocus == _focusedControl.GetControlBase() || controlWhichMayRequireFocus != null && controlWhichMayRequireFocus.AvoidEndEditingOfFocusedControlWhenRequestingFocus())
                andDo();
            else
            {
                _focusedControl.EndEditing(
                    (restartEditing, stayFocused) =>
                    {
                        if (controlWhichMayRequireFocus == null)
                            restartEditing();
                        else
                            stayFocused();
                        andDo();
                    }, false, false);
            }
        }

        public void SendKeys(Keys keys, Action sendToContainer)
        {
            _suspendManager.AddCommandForResume(
                () =>
                {
                    if (IsDisposed || !IsHandleCreated) return;
                    var m = new Message() { HWnd = ActiveControl != null && ActiveControl.IsHandleCreated ? ActiveControl.Handle : Handle, Msg = 256 };
                    ProcessCmdKey(ref m, keys);
                });
        }

        void FormForTask.ShowOrHide(bool show, Action showAction)
        {
            InternalShowOrHide(show, showAction, false);
        }

        internal void InternalShowOrHide(bool show, Action showAction, bool forTesting)
        {
            if (show && !_visible)
            {
                if (_displayed)
                {
                    SetVisible(true, forTesting);
                    OnLoadBringToFront();
                }
                showAction();
            }
            if (!show && _visible)
                SetVisible(false, forTesting);
        }

        bool _visible;

        void SetVisible(bool value, bool forTestingOnly)
        {
            _visible = value;
            if (forTestingOnly) return;
            Visible = value;
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);

            if (ChildWindow && Parent != null)
            {
                var r = ClientRectangle;
                r.Offset(Location);
                Parent.Invalidate(r);
            }
        }

        public void CloseSemiModal(Action close, bool closingAll)
        {
            if (closingAll || !_isActualyModal) close();
        }

        void FormForTask.RefreshSubForm(Func<IControl, bool> isThisTheSubformToRefresh, Action noSubformToRefresh)
        {
            var stop = false;
            CollectFireflyControls(this,
                control =>
                {
                    if (stop || !isThisTheSubformToRefresh(control)) return;
                    stop = true;
                    control.VisitSubForm(sf => sf.RefreshSubForm());
                });
            if (!stop) noSubformToRefresh();
        }

        internal void AssertBounds(int left, int top, int width, int height)
        {
            ControlBase.AssertBounds(this, left, top, width, height);
        }
        SpecialAnchorManager _specialAnchorManager = new SpecialAnchorManagerDummy();
        bool _specialAnchorApplied;
        Action<Rectangle> _invalidateByChildListener = delegate { };

        PropertyDescriptor PropertyDecorator.DecorateProperty(PropertyDescriptor prop)
        {
            return _bgPainter.DecorateProperty(_fontScheme.DecorateProperty(_colorScheme.DecorateProperty(prop)));
        }

        internal void AssertText(string s)
        {
            Should.Equal(s, Text);
        }

        internal void AssertSize(Size size)
        {
            Should.Equal(size, Bounds.Size);
        }

        bool _useClickCommand = true;
        public bool UseClickCommand { get { return _useClickCommand; } set { _useClickCommand = value; } }

        public event BindingEventHandler<StringBindingEventArgs> BindBackgroundImageLocation
        {
            add { _binding.Add("BackgroundImageLocation", () => BackgroundImageLocation, x => BackgroundImageLocation = x, value, false); }
            remove { _binding.Remove("BackgroundImageLocation", value); }
        }

        public virtual event BindingEventHandler<StringBindingEventArgs> BindText
        {
            add { _binding.Add("Text", () => Text, x => Text = x, value, false); }
            remove { _binding.Remove("Text", value); }
        }
        public void AddCustomBind<T>(Func<T> evalutateValue, Action<T> setPropertiesAcordingToValues)
        {
            _binding.CustomBind(evalutateValue, setPropertiesAcordingToValues);
        }

        public event BindingEventHandler<BooleanBindingEventArgs> BindFitToMDI
        {
            add { _binding.Add("FitToMDI", () => FitToMDI, x => FitToMDI = x, value); }
            remove { _binding.Remove("FitToMDI", value); }
        }
        public event BindingEventHandler<BooleanBindingEventArgs> BindSplittedChild
        {
            add { _binding.Add("SplittedChild", () => SplittedChild, x => SplittedChild = x, value); }
            remove { _binding.Remove("SplittedChild", value); }
        }
        public event BindingEventHandler<BooleanBindingEventArgs> BindModal
        {
            add { _binding.Add("Modal", () => Modal, x => Modal = x, value); }
            remove { _binding.Remove("Modal", value); }
        }

        public event BindingEventHandler<ContextMenuStripBindingEventArgs> BindContextMenuStrip
        {
            add { _binding.Add("ContextMenuStrip", () => ContextMenuStrip, x => ContextMenuStrip = x, value); }
            remove { _binding.Remove("ContextMenuStrip", value); }
        }
        public event BindingEventHandler<IButtonControlBindingEventArgs> BindAcceptButton
        {
            add { _binding.Add("AcceptButton", () => AcceptButton, x => AcceptButton = x, value); }
            remove { _binding.Remove("AcceptButton", value); }
        }
        public virtual event BindingEventHandler<BooleanBindingEventArgs> BindChildWindow
        {
            add { _binding.Add("ChildWindow", () => ChildWindow, x => ChildWindow = x, value); }
            remove { _binding.Remove("ChildWindow", value); }
        }

        public event BindingEventHandler<BooleanBindingEventArgs> BindAllowDrop
        {
            add { _binding.Add("AllowDrop", () => AllowDrop, x => AllowDrop = x, value); }
            remove { _binding.Remove("AllowDrop", value); }
        }
        public event BindingEventHandler<BooleanBindingEventArgs> BindFloatingWindow
        {
            add { _binding.Add("FloatingWindow", () => FloatingWindow, x => FloatingWindow = x, value); }
            remove { _binding.Remove("FloatingWindow", value); }
        }

        public event BindingEventHandler<BooleanBindingEventArgs> BindForceTopLevel
        {
            add { _binding.Add("ForceTopLevel", () => ForceTopLevel, x => ForceTopLevel = x, value); }
            remove { _binding.Remove("ForceTopLevel", value); }
        }

        public virtual event BindingEventHandler<IntBindingEventArgs> BindClientWidth
        {
            add
            {
                _binding.Add("Width", () => GetFromUIThread(() =>
                    ClientSize.Width), x => DoClientSizeBinding(() => Context.Current.InvokeUICommand(() => _specialAnchor.Value.ApplyFormWidthBinding(
                    () => ClientSize = new System.Drawing.Size(x, ClientSize.Height)))), value);
            }
            remove { _binding.Remove("Width", value); }
        }

        public void RemoveAllLocationAndSizeBindings()
        {
            _binding.RemoveAllIntBinding("Top");
            _binding.RemoveAllIntBinding("Left");
            _binding.RemoveAllIntBinding("Width");
            _binding.RemoveAllIntBinding("Height");
        }

        int GetFromUIThread(Func<int> what)
        {
            int result = 0;
            Context.Current.InvokeUICommand(() => result = what());
            return result;
        }

        public virtual event BindingEventHandler<IntBindingEventArgs> BindLeft
        {
            add
            {
                _binding.Add("Left", () => Left, x => _subFormState.AddBindLeft(
                    () => Context.Current.InvokeUICommand(() => _specialAnchor.Value.ApplyFormLeftBinding(() => Left = x))), value);
            }
            remove { _binding.Remove("Left", value); }
        }

        public virtual event BindingEventHandler<IntBindingEventArgs> BindTop
        {
            add
            {
                _binding.Add("Top", () => Top, x => _subFormState.AddBindTop(
                    () => Context.Current.InvokeUICommand(() => _specialAnchor.Value.ApplyFormTopBinding(() => Top = x))), value);
            }
            remove { _binding.Remove("Top", value); }
        }

        void DoClientSizeBinding(Action doThis)
        {
            if (!(SplittedChild && _parentForm != null && _parentForm.CanHostSplittedChildren()))
            {
                doThis();
                if (_visible)
                    _task.Raise(Command.WindowResize, null, () => { });
            }
        }

        public virtual event BindingEventHandler<IntBindingEventArgs> BindClientHeight
        {
            add
            {
                _binding.Add("Height", () => GetFromUIThread(() => ClientSize.Height),
                    x => DoClientSizeBinding(() => Context.Current.InvokeUICommand(() => _specialAnchor.Value.ApplyFormHeightBinding(
                  () => ClientSize = new System.Drawing.Size(ClientSize.Width, x)))), value);
            }
            remove { _binding.Remove("Height", value); }
        }

        public event BindingEventHandler<IntBindingEventArgs> BindMinimumHeight
        {
            add { _binding.Add("MinimumHeight", () => MinimumTrackSize.Height, x => Context.Current.InvokeUICommand(() => MinimumSize = new System.Drawing.Size(MinimumTrackSize.Width, x)), value); }
            remove { _binding.Remove("MinimumHeight", value); }
        }
        public event BindingEventHandler<IntBindingEventArgs> BindMinimumWidth
        {
            add { _binding.Add("MinimumWidth", () => MinimumTrackSize.Width, x => Context.Current.InvokeUICommand(() => MinimumSize = new System.Drawing.Size(x, MinimumTrackSize.Height)), value); }
            remove { _binding.Remove("MinimumWidth", value); }
        }
        public event BindingEventHandler<FloatBindingEventArgs> BindSplitterPosition
        {
            add { _binding.Add("SplitterPosition", () => SplitterPosition, x => SplitterPosition = x, value); }
            remove { _binding.Remove("SplitterPosition", value); }
        }

        public event BindingEventHandler<BooleanBindingEventArgs> BindOnLoadSendToBack
        {
            add { _binding.Add("OnLoadSendToBack", () => OnLoadSendToBack, x => OnLoadSendToBack = x, value); }
            remove { _binding.Remove("OnLoadSendToBack", value); }
        }

        public virtual event BindingEventHandler<BooleanBindingEventArgs> BindTitleBar
        {
            add { _binding.Add("TitleBar", () => TitleBar, x => TitleBar = x, value); }
            remove { _binding.Remove("TitleBar", value); }
        }
        public event BindingEventHandler<ColorSchemeBindingEventArgs> BindColorScheme
        {
            add { _binding.Add("ColorScheme", () => ColorScheme, x => ColorScheme = x, value); }
            remove { _binding.Remove("ColorScheme", value); }
        }
        public event BindingEventHandler<ColorSchemeBindingEventArgs> BindBackGradientColorScheme
        {
            add { _binding.Add("BackGradientColorScheme", () => ColorScheme, x => BackGradientColorScheme = x, value); }
            remove { _binding.Remove("BackGradientColorScheme", value); }
        }
        public event BindingEventHandler<FontSchemeBindingEventArgs> BindFontScheme
        {
            add { _binding.Add("FontScheme", () => FontScheme, x => FontScheme = x, value); }
            remove { _binding.Remove("FontScheme", value); }
        }

        internal static void SetTabOrderAcordingToPosition(Control.ControlCollection pControls, bool rightToLeft)
        {
            var i = 0;
            SetTabOrderAcordingToPosition(pControls, rightToLeft, false, () => i++);
        }

        internal static void SetTabOrderAcordingToPosition(System.Windows.Forms.Control.ControlCollection pControls, bool rightToLeft, bool setByBoundToControl, Func<int> nextTabIndex)
        {
            var l = new List<Control>();
            foreach (Control c in pControls) l.Add(c);
            SetTabOrderAcordingToPosition(l, rightToLeft, setByBoundToControl, nextTabIndex);
        }
        internal static void SetTabOrderAcordingToPosition(List<Control> pControls, bool rightToLeft, bool setByBoundToControl, Func<int> nextTabIndex)
        {
            var controls = new List<System.Windows.Forms.Control>();
            foreach (System.Windows.Forms.Control c in pControls)
            {
                var f = c as Form;
                if (f == null && !(c is System.Windows.Forms.Form) || f._isSameLevelForm)
                    controls.Add(c);
            }
            Func<System.Windows.Forms.Control, System.Windows.Forms.Control, int> horizontalComparer =
                (a, b) => a.Left.CompareTo(b.Left);
            if (rightToLeft)
                horizontalComparer = (a, b) => b.Right.CompareTo(a.Right);

            controls.Sort(
                delegate (System.Windows.Forms.Control x, System.Windows.Forms.Control y)
                {
                    int result = x.Top.CompareTo(y.Top);
                    if (result != 0) return result;
                    result = horizontalComparer(x, y);
                    if (result != 0) return result;
                    result = y.Width.CompareTo(x.Width);
                    if (result != 0) return result;
                    result = y.Height.CompareTo(x.Height);
                    if (result != 0) return result;
                    return pControls.IndexOf(x).CompareTo(pControls.IndexOf(y));
                });

            foreach (var c in controls)
            {
                var cb = c as ControlBase;
                if (cb != null)
                    cb._SetAutoTabIndex(nextTabIndex, rightToLeft, setByBoundToControl);
                else
                {
                    if (c.Parent is ControlBase || c.Parent is Form)
                        c.TabIndex = nextTabIndex();
                    SetTabOrderAcordingToPosition(c.Controls, (c.RightToLeft == RightToLeft.Yes || c.RightToLeft == RightToLeft.Inherit && rightToLeft), false, nextTabIndex);
                }
            }
        }

        static ContextStatic<WeakReference> _lastClickedControl = new ContextStatic<WeakReference>(() => null);
        static WeakReference _lastClickedForm;
        static System.Drawing.Point _lastClickedLocationInControl;
        static System.Drawing.Point _lastClickedLocationInForm;
        static System.Drawing.Point _lastClickedLocationInForm2;

        internal static void SetLastClicked(System.Windows.Forms.Control control, System.Drawing.Point point, bool isMouseDownWindowsMessage)
        {
            var controlBase = GetControlBaseStatic(control);

            if (control != null)
            {
                _lastClickedLocationInControl = controlBase != null ? controlBase.PointToClient(control.PointToScreen(point)) : point;
                var f = control.FindForm();
                var l = f != null ? f.PointToClient(control.PointToScreen(point)) : Point.Empty;

                if (isMouseDownWindowsMessage)
                {
                    var tickCount = Environment.TickCount;
                    var doubleClickSize = SystemInformation.DoubleClickSize;
                    _specialDoubleClickFlag =
                        f == LastClickedForm && control != (_lastClickedControl2 != null && _lastClickedControl2.IsAlive ? (System.Windows.Forms.Control)_lastClickedControl2.Target : null) &&
                         tickCount - _lastClickTickCount <= SystemInformation.DoubleClickTime &&
                         (l.X >= (_lastClickedLocationInForm2.X - doubleClickSize.Width)) &&
                         (l.X <= (_lastClickedLocationInForm2.X + doubleClickSize.Width)) &&
                         (l.Y >= (_lastClickedLocationInForm2.Y - doubleClickSize.Height)) &&
                         (l.Y <= (_lastClickedLocationInForm2.Y + doubleClickSize.Height));

                    _lastClickedControl2 = new WeakReference(control);
                    _lastClickTickCount = tickCount;
                    _lastClickedLocationInForm2 = l;
                }
                _lastClickedForm = new WeakReference(f);
                _lastClickedLocationInForm = l;
            }
        }

        static int _lastClickTickCount = 0;
        static bool _specialDoubleClickFlag = false;
        static WeakReference _lastClickedControl2 = null;

        public static System.Windows.Forms.Control LastClickedControl
        {
            get
            {
                if (_lastClickedControl.Value != null && _lastClickedControl.Value.IsAlive)
                    return (System.Windows.Forms.Control)_lastClickedControl.Value.Target;
                return null;
            }
            set
            {
                _lastClickedControl.Value = new WeakReference(value);
            }
        }

        public static System.Windows.Forms.Form LastClickedForm
        {
            get
            {
                if (_lastClickedForm != null && _lastClickedForm.IsAlive)
                    return (System.Windows.Forms.Form)_lastClickedForm.Target;
                return null;
            }
        }
        internal static void InvokeUserInput()
        {
            if (UserInput != null)
                Context.Current.InvokeUICommand(UserInput);
        }

        public static event Action UserInput;

        public static Point LastClickedLocationInControl
        {
            get { return _lastClickedLocationInControl; }
        }

        public static Point LastClickedLocationInForm
        {
            get { return _lastClickedLocationInForm; }
        }

        internal void SetLastClickedControl(System.Windows.Forms.Control control)
        {
            _task.InvokeOnLogicThread(() => _lastClickedControl.Value = new WeakReference(control));
        }

        internal void AssertNoActiveControl()
        {
            this.ActiveControl.ShouldBe(_dummyControl);
        }

        internal void AssertControls(params System.Windows.Forms.Control[] controls)
        {
            List<System.Windows.Forms.Control> childControls = new List<System.Windows.Forms.Control>();
            foreach (System.Windows.Forms.Control control in this.Controls)
            {
                if (control != _dummyControl)
                    childControls.Add(control);
            }
            Should.Equal(controls, childControls.ToArray());
        }

        bool _autoZOrder = false;

        [BehaviorCategory]
        public bool AutoZOrder
        {
            get { return _autoZOrder; }
            set
            {
                _autoZOrder = value;
                PerformLayout(this, ZOrder.CausesZOrderChange);
            }
        }

        TabOrderMode _tabOrderMode = TabOrderMode.Auto;
        public TabOrderMode TabOrderMode
        {
            get { return _tabOrderMode; }
            set { _tabOrderMode = value; }
        }

        delegate void FocusThisForm(Action<GoToControl> andDo, AllowUserToHandleEventBefore a);

        bool _raiseDialogKeys = false;
        Keys[] _allowWinFormsControlsToBlockTheseKeys = new[] { Keys.Up, Keys.Down, Keys.Left, Keys.Right, Keys.PageUp, Keys.PageDown, Keys.Tab, Keys.Shift | Keys.Tab, Keys.Home, Keys.End, Keys.Enter };
        internal void HandleKeysOnWinFormsControl(Keys keyData, Action action)
        {
            if (Array.IndexOf(_allowWinFormsControlsToBlockTheseKeys, keyData) != -1)
            {
                if (_raiseDialogKeys) action();
                else
                {
                    _raiseDialogKeys = true;
                    try { action(); }
                    finally { _raiseDialogKeys = false; }
                }
            }
            else
            {
                _task.Raise(new KeyCombination(keyData), null, () => { });
                action();
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (base.ProcessCmdKey(ref msg, keyData)) return true;
            if (Parent == null && (Owner as Form) != null && ToolStripManager.IsShortcutDefined(keyData))
            {
                var msg1 = new Message { HWnd = Owner.Handle, WParam = msg.WParam, LParam = msg.LParam, Result = msg.Result };
                return (Owner as Form).ProcessCmdKey(ref msg1, keyData);
            }
            return false;
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData == Keys.Up || keyData == Keys.Down) return true;

            Action raise =
                () =>
                {
                    if (_raiseDialogKeys)
                        _task.Raise(new KeyCombination(keyData), null, () => { });
                };

            if (keyData == Keys.Tab || keyData == (Keys.Shift | Keys.Tab))
            {
                raise();
                return true;
            }
            if (_raiseDialogKeys && keyData == Keys.Enter)
            {
                raise();
                return false;
            }
            if (keyData == (Keys.Shift | Keys.Enter))
            {
                raise();
                return false;
            }
            var x = base.ProcessDialogKey(keyData);
            if (!x)
                raise();
            return x;
        }

        public void TryFocus(Action runAfterFocused)
        {
            _task.InvokeOnLogicThread(
                () => BringFocusToForm(() =>
                                       {
                                           ActivateOnResume();
                                           _suspendManager.AddCommandForResume(() => Activate(), () => !IsDisposed, true);
                                           _task.InvokeOnUIThread(runAfterFocused);
                                       }, false));
        }

        public void TryFocusControl(System.Windows.Forms.Control control)
        {
            var cb = control as ControlBase;
            if (cb != null)
                cb.TryFocus();
            else
                _task.Enqueue(() => BringFocus(goToControl => goToControl(new WinFormsControlWrapper(control), () => { }), null, (isWithinActiveTask, raiseCommand, runWithoutCommand) => runWithoutCommand()));
        }

        public object GetContext()
        {
            return _task.GetContext();
        }
        private DockStyle _splittedChildDockStyle;

        [BehaviorCategory]
        public DockStyle SplittedChildDockStyle
        {
            get { return _splittedChildDockStyle; }
            set { _splittedChildDockStyle = value; RefreshContainerFormBehavior(); }
        }

        private float _splitterPosition = 50f;

        [BehaviorCategory]
        public float SplitterPosition
        {
            get
            {
                var result = _splitterPosition;
                _containerFormBehavior.SendSplitterPosition(x => result = x);
                return result;
            }
            set { _splitterPosition = value; _containerFormBehavior.Reposition(_splitterPosition); }
        }

        int _splitterAdvancedAnchor;
        [BehaviorCategory]
        public int SplitterAdvancedAnchor
        {
            get { return _splitterAdvancedAnchor; }
            set { _splitterAdvancedAnchor = value; RefreshContainerFormBehavior(); }
        }

        private ControlStyle _splitterStyle;

        [BehaviorCategory]
        public ControlStyle SplitterStyle
        {
            get { return _splitterStyle; }
            set { _splitterStyle = value; RefreshContainerFormBehavior(); }
        }


        [BehaviorCategory]
        public bool SplittedChild { get; set; }

        bool _splittedChildOnlyIfParentFormHasSplitter = true;

        [BehaviorCategory]
        public bool SplittedChildOnlyIfParentFormHasSplitter
        {
            get { return _splittedChildOnlyIfParentFormHasSplitter; }
            set { _splittedChildOnlyIfParentFormHasSplitter = value; }
        }

        public void RunInLogicContext(Action whatToRun)
        {
            _task.InvokeOnLogicThread(whatToRun);
        }

        public static void RunInActiveLogicContext(Action whatToRun)
        {
            if (_lastActiveForm != null)
            {
                Action a = () => _lastActiveForm.RunInLogicContext(whatToRun);
                if (_lastActiveForm.InvokeRequired)
                    _lastActiveForm.Invoke(a);
                else a();
            }
            else whatToRun();
        }

        public void ForEachControlInZOrder(Action<Control> doThis)
        {
            if (_dummyControl != null)
                doThis(_dummyControl);
            _zOrder.ForEach(control =>
                                {
                                    if (control == _dummyControl) return;
                                    var f = control as Form;
                                    if (f != null && f._isSameLevelForm)
                                        f.ForEachControlInZOrder(doThis);
                                    else if (f == null || f._isSameLevelForm)
                                        doThis(control);
                                });
        }
        Size GetClientSize(bool includingScrollbars)
        {
            Size result = Size.Empty;
            _task.InvokeOnUIThread(() =>
                                   {
                                       var nonClientSize = SizeFromClientSize(Size.Empty);
                                       result = new Size(Width - nonClientSize.Width, Height - nonClientSize.Height);
                                       if (!includingScrollbars)
                                       {
                                           result.Width -= (this.VScroll ? SystemInformation.VerticalScrollBarWidth : 0);
                                           result.Height -= (this.HScroll ? SystemInformation.HorizontalScrollBarHeight : 0);
                                       }
                                   });

            return result;
        }
        Size GetDisplaySize()
        {
            var cs = GetClientSize(false);
            return GetDisplaySize(cs, cs);
        }
        Size GetDisplaySize(Size clientSize, Size oldMinDisplaySize)
        {
            var displaySize = clientSize;

            foreach (Control c in Controls)
            {
                if ((_visible && !ControlBase.IsReallyVisible(c)) || c.Dock != DockStyle.None) continue;
                var bottomRight = new System.Drawing.Point(c.Right - AutoScrollPosition.X, c.Bottom - AutoScrollPosition.Y);
                var minBottomRight = bottomRight;
                if ((c.Anchor | AnchorStyles.Right) == AnchorStyles.Right) minBottomRight.X = 0;
                if ((c.Anchor | AnchorStyles.Bottom) == AnchorStyles.Bottom) minBottomRight.Y = 0;
                var f = c as Form;
                if (f != null)
                {
                    if (f._subFormState.IgnoreWhenCalculatingParentFormDisplaySize()) continue;
                    f._specialAnchor.Value.SendMinimalBottomRight(x => minBottomRight = x);
                }
                else
                {
                    var cb = c as ControlBase;
                    if (cb != null && cb.BoundTo != null && cb.BoundTo.Control != null &&
                        cb.BoundTo.Control._IgnoreBoundControlsWhenCalculatingContainerDisplaySize()) continue;
                    AdvancedAnchor advancedAnchor = null;
                    if (cb != null)
                        advancedAnchor = cb.AdvancedAnchor;
                    else
                    {
                        ControlExtender ce;
                        if (_controlExtensions.TryGetValue(c, out ce))
                            advancedAnchor = ce.AdvancedAnchor;
                    }
                    if (advancedAnchor != null)
                        advancedAnchor.SendMinimalBottomRight(x => minBottomRight = x);
                    if (cb != null)
                    {
                        var toleratedOverflow = cb.ToleratedContainerOverflowInternal;
                        minBottomRight.Offset(-toleratedOverflow.Width, -toleratedOverflow.Height);
                        bottomRight.Offset(-toleratedOverflow.Width, -toleratedOverflow.Height);
                    }
                }
                if (c.Width > 0)
                {
                    if (displaySize.Width < minBottomRight.X) displaySize.Width = minBottomRight.X;
                    if (bottomRight.X > oldMinDisplaySize.Width + 1 && bottomRight.X > displaySize.Width) displaySize.Width = bottomRight.X;
                }
                if (c.Height > 0)
                {
                    if (displaySize.Height < minBottomRight.Y) displaySize.Height = minBottomRight.Y;
                    if (bottomRight.Y > oldMinDisplaySize.Height + 2 && bottomRight.Y > displaySize.Height)
                        displaySize.Height = bottomRight.Y;
                }
            }

            return displaySize;
        }


        Size HasDisplaySize.DisplaySize
        {
            get
            {
                return GetDisplaySize();
            }
        }

        Size HasDisplaySize.OriginalDisplaySize
        {
            get
            {
                return _originalDisplaySize == Size.Empty ? GetDisplaySize() : _originalDisplaySize;
            }
        }

        Size HasDisplaySize.FastDisplaySize
        {
            get { return _lastDisplaySize == System.Drawing.Size.Empty ? ((HasDisplaySize)this).DisplaySize : _lastDisplaySize; }
        }

        Size HasDisplaySize.ClientSize
        {
            get { return ClientSize; }
        }

        Size HasDisplaySize.OriginalClientSize
        {
            get { return _originalClientSize == System.Drawing.Size.Empty ? ClientSize : _originalClientSize; }
        }

        Size HasDisplaySize.Padding
        {
            get { return Size.Empty; }
        }

        bool _allowRightMouseButtonActivation = true;
        [BehaviorCategory, DefaultValue(true)]
        public bool AllowRightMouseButtonActivation
        {
            get { return _allowRightMouseButtonActivation; }
            set { _allowRightMouseButtonActivation = value; }
        }

        bool _allowTransparentBackColor = true;
        [BehaviorCategory, DefaultValue(true)]
        public bool AllowTransparentBackColor
        {
            get { return _allowTransparentBackColor; }
            set { _allowTransparentBackColor = value; }
        }

        [Browsable(false)]
        public Form ContainerForm
        {
            get { return _containerFormBehavior.GetContainerForm() ?? _containerForm; }
            set
            {
                if (_loaded) throw new InvalidOperationException("Changing ContainerForm after Form loading is not allowed.");
                _containerForm = value;
                RefreshContainerFormBehavior();
            }
        }

        void RefreshContainerFormBehavior()
        {
            if (_displayed)
                throw new InvalidOperationException("Operation is not allowed after form is shown");

            var containerForm = _childWindow ? null : _containerForm;

            _containerFormBehavior = SplittedChildDockStyle != DockStyle.None ?
                (ContainerFormBehavior)new ContainerForm(new SplitterContainer(
                    SplittedChildDockStyle, SplitterPosition, _splitterStyle, _splitterAdvancedAnchor,
                    () => containerForm ?? new Form())) :
                    (containerForm != null ? (ContainerFormBehavior)new ContainerForm(new FormToContainerFormType(containerForm)) :
                    new NoContainerForm());

        }

        event DisplaySizeChanged _displaySizeChanged;
        event DisplaySizeChanged HasDisplaySize.DisplaySizeChanged
        {
            add { _displaySizeChanged += value; }
            remove { _displaySizeChanged -= value; }
        }

        bool _isActualyModal;
        Form _containerForm;

        internal void BeginModalLoop(Action beginModalLoop)
        {
            if (_isActualyModal || Visible) return;
            beginModalLoop();
            _isActualyModal = true;
        }

        internal void CloseByClickingXForTesting()
        {
            if (_task.IsCurrentInCallStack())
            {
                _task.Raise(Firefly.Box.Command.CloseForm, null, delegate { });
                return;
            }

            var h = false;
            _task.HandleCloseFormByUser(() => h = true);
            if (h) return;

            BringFocusToForm(() => { }, false);
            _task.Raise(Firefly.Box.Command.CloseForm, null, delegate { });
        }

        internal void _Activated()
        {
            _task.SetAsFocusedContext();
        }

        internal void InvokeMouseWheelForTesting(MouseEventArgs mouseEventArgs)
        {
            OnMouseWheel(mouseEventArgs);
        }

        internal protected virtual ContextMenuStrip GetContainerContextMenuStrip()
        {
            return null;
        }

        internal void TryFocusSubform()
        {
            RunActionWhichMayCauseAFocusChange(focusForm => focusForm(control => { },
                (isWithinActiveTask, raiseCommand, runWithoutCommand) => raiseCommand(Command.BeforeControlClick, null)), null, true);
        }

        Dictionary<Control, myControlBindingStuff> _boundControls = new Dictionary<Control, myControlBindingStuff>();

        class myControlBindingStuff
        {
            public ControlToAttachedControl ControlToAttachedControl;
            public ControlBinding ControlBinding;
        }

        class ControlToAttachedControl : AttachedControl
        {
            Form _parent;
            Control _c;

            public ControlToAttachedControl(Form parent, Control c)
            {
                _parent = parent;
                _c = c;
            }

            public void SetVisible(bool value)
            {
                if (_parent._controlExtensions.ContainsKey(_c))
                    _parent._controlExtensions[_c].SetVisibleDueToBoundControl(value);
                else
                    _c.Visible = value;
            }

            public void SetEnabled(bool value)
            {
                _c.Enabled = value;
            }

            public void MoveLeft(int delta)
            {
                _c.Left += delta;
            }

            public void SetTabIndex(int tabIndex)
            {
                _c.TabIndex = tabIndex;
            }

            public void MoveTop(int delta)
            {
                _c.Top += delta;
            }

            public bool BoundsIntersectWith(Rectangle bounds)
            {
                return _c.Bounds.IntersectsWith(bounds);
            }

            public void VisitControl(Action<Control> visitor)
            {
                visitor(_c);
            }
        }
        internal protected void BindControls(Control control, ControlBinding binding)
        {
            myControlBindingStuff cbs;
            if (_boundControls.TryGetValue(control, out cbs))
                cbs.ControlBinding.Detach(cbs.ControlToAttachedControl);
            cbs = new myControlBindingStuff()
            {
                ControlToAttachedControl = new ControlToAttachedControl(this, control),
                ControlBinding = binding ?? ControlBinding.Default
            };
            cbs.ControlBinding.Attach(cbs.ControlToAttachedControl);
            _boundControls[control] = cbs;
        }

        internal void _InvokeOnActivateForTesting()
        {
            OnActivated(new EventArgs());
        }

        protected override void OnMove(EventArgs e)
        {
            base.OnMove(e);

            if (this.IsMdiChild && this.Dock == DockStyle.Fill && this.Location != Point.Empty)
                this.Location = Point.Empty;
        }

        bool _dockedWithinNonMDIForm;

        internal void DockWithinNonMDIForm(System.Windows.Forms.Form topMostForm)
        {
            if (topMostForm.OwnedForms.Length != 0) return;
            TopLevel = false;
            Parent = topMostForm;
            Dock = System.Windows.Forms.DockStyle.Fill;
            _dockedWithinNonMDIForm = true;
        }

        void FormForUIController.HandleCloseFormByUser(Action handled, Action forceFormClose)
        {
            if (HasRunningSubForm())
            {
                BringFocusToFormWithoutRaisingBeforeWindowClickCommand(() => forceFormClose());
                handled();
            }
        }

        bool HasRunningSubForm()
        {
            var hasRunningSubForm = false;
            CollectFireflyControls(this,
                c =>
                {
                    var sf = c as SubForm;
                    if (!hasRunningSubForm && sf != null && sf.IsRunning)
                        hasRunningSubForm = true;
                });
            return hasRunningSubForm;
        }

        public void EndEditingDueToUndo(Action andDo)
        {
            _focusedControl.EndEditing((restartEditing, stayFocused) => andDo(), false, true);
        }

        void FormForTask.NotifySubformsOfActivitySwitch()
        {
            ForEachSubForm(sf => sf.ParentTaskActivityChanged());
        }

        void FormForTask.ForceRefreshOfSubformsOnDoCompute()
        {
            ForEachSubForm(sf => sf.ForceRefreshOnDoCompute());
        }

        void FormForTask.NotifySubformsOfEnteringRow()
        {
            ForEachSubForm(sf => sf.ParentTaskRowEntered());
        }

        [Browsable(false)]
        [DefaultValue(true)]
        public bool SetFocusOnMouseClickWhileSubFormIsRunning { get; set; }

        [Browsable(false)]
        public bool CloseParentFormOnExitCommand { get; set; }
    }

    delegate void FocusForm(DoWhenFormIsFocused andDo);

    class BackColorMSchemaMonitor : SchemaHelperProperty<Color>
    {
        System.Windows.Forms.Control _parent;

        public BackColorMSchemaMonitor(System.Windows.Forms.Control parent)
        {
            _parent = parent;
            parent.BackColorChanged +=
                delegate (object sender, EventArgs e)
                {
                    _valueChanged.ValueWasChanged(_parent.BackColor);
                };
        }

        public Color Value
        {
            get { return _parent.BackColor; }
            set { _parent.BackColor = value; }
        }

        public void SetValueChangedObserver(PropertyValueChangedMonitor<Color> observer)
        {
            _valueChanged = observer;
        }

        PropertyValueChangedMonitor<Color> _valueChanged = DummyPropertyValueChangeMonitor<Color>.Instance;

    }

    public enum TabOrderMode
    {
        Auto,
        Manual,
        ManualIgnoringContainerHeirarchy
    }
    class FormControlWizard
    {
        public FormControlWizard(Client client)
        {
            _client = client;
        }

        public interface Client : IServiceProvider
        {
            System.Windows.Forms.Control Instance { get; }
            bool RightToLeftLayout { get; }
            Type DefaultLabelType { get; }
            Type DefaultTextBoxType { get; }
            object GetService(System.Type type);

            IComponent[] CreateTool(Type controlType);
            Type GetControlTypeForWizard(ColumnBase col);
            void AfterWizardAddedControl(Label l, InputControlBase tb, ColumnBase col);
            void ShowScreenWizard(DataChooserManager.Client client, DataChooserManager.TreeFiller treeFiller, Action<object, string> setValue, Action doAfter);
        }

        Client _client;
        Type GetTypeByName(string name)
        {
            return ((System.ComponentModel.Design.ITypeResolutionService)_client.GetService(typeof
                (System.ComponentModel.Design.ITypeResolutionService))).GetType(name);
        }

        internal static void SetControlName(IDesignerHost designerHost, string s, System.Windows.Forms.Control tb)
        {
            s = s.Replace("(", "").Replace(")", "");
            var ns =
                designerHost.GetService(
                    typeof(System.ComponentModel.Design.Serialization.INameCreationService))
                    as System.ComponentModel.Design.Serialization.INameCreationService;

            if (ns != null)
            {
                var originalName = s;
                if (tb is Firefly.Box.UI.TextBox)
                    originalName = "txt" + s;
                else if (tb is Firefly.Box.UI.Label)
                    originalName = "lbl" + s;
                else if (tb is Firefly.Box.UI.GridColumn)
                    originalName = "gc" + s;
                var controlName = originalName;
                var i = 0;
                while (!ns.IsValidName(controlName))
                    controlName = originalName + (++i).ToString();
                TypeDescriptor.GetProperties(tb)["Name"].SetValue(tb, controlName);
            }
        }


        public void ColumnWizard()
        {


            var f = new ControlDataUITypeEditorImplClient().FindFormForDesigner(_client.Instance);
            if (f == null)
                return;
            var h = new TypeHelper(f.Helper, GetTypeByName, _client);
            var tbs = new List<System.Windows.Forms.Control>();
            ;

            int buffer = 6;
            int left = buffer;
            int lastTop = buffer;
            bool rightToLeft = _client.Instance.RightToLeft == RightToLeft.Yes && !_client.RightToLeftLayout;
            if (rightToLeft)
                left = _client.Instance.ClientSize.Width - buffer;
            var addedItems = new List<IComponent>();
            _client.ShowScreenWizard(new ControlDataUITypeEditorImplClient(), new ControlDataUITypeEditorImplClient().GetTreeFiller(_client.Instance, new string[] { }, GetTypeByName),
                (expression, s) =>
                {
                    {
                        var designerHost = _client.GetService(typeof(System.ComponentModel.Design.IDesignerHost)) as System.ComponentModel.Design.IDesignerHost;
                        var t = _client.CreateTool(_client.DefaultLabelType);

                        if (t.Length > 0)
                        {
                            var l = t[0] as Label;
                            if (l != null)
                            {
                                l.Top = lastTop;

                                l.Text = s;
                                FormControlWizard.SetControlName(designerHost, s, l);
                                int size = 20;
                                string caption = s;
                                ColumnBase col = null;
                                h.ProvideInfoFor(DesignerValueHelper.ExpressionToString(expression as CodeExpression),
                                    column =>
                                    {
                                        size = column.FormatInfo.MaxLength;
                                        if (size > 25)
                                            size = 25;
                                        else if (size <= 0)
                                            size = 8;
                                        if (!string.IsNullOrEmpty(column.Caption))
                                            caption = column.Caption;
                                        col = column;
                                    },
                                        name =>
                                        {

                                        });
                                t = _client.CreateTool(_client.GetControlTypeForWizard(col));
                                if (t.Length > 0)
                                {
                                    var tb = t[0] as InputControlBase;
                                    if (tb != null)
                                    {
                                        SetDataToControl(expression as CodeExpression, tb);
                                        tb.Left = 2;
                                        tb.Top = lastTop;
                                        FormControlWizard.SetControlName(designerHost, s, tb);
                                        var x = tb as TextBox;
                                        if (x != null)
                                            x.ResizeToFit(size);
                                        l.Text = caption;
                                        l.ResizeToFitContent();
                                        if (l.Height < tb.Height)
                                            l.Height = tb.Height;
                                        lastTop = l.Bottom + buffer;
                                        if (rightToLeft)
                                        {
                                            l.Left = _client.Instance.ClientSize.Width - buffer - l.Width;
                                            if (left > l.Left - buffer)
                                            {
                                                left = l.Left - buffer;
                                                foreach (var control in tbs)
                                                {
                                                    control.Left = left - control.Width;
                                                }
                                            }
                                            tb.Left = left - tb.Width;
                                        }
                                        else
                                        {
                                            l.Left = buffer;
                                            if (left < l.Right + buffer)
                                            {
                                                left = l.Right + buffer;
                                                foreach (var control in tbs)
                                                {
                                                    control.Left = left;
                                                }
                                            }
                                            tb.Left = left;
                                        }
                                        tbs.Add(tb);
                                        _client.AfterWizardAddedControl(l, tb, col);
                                        addedItems.Add(l);
                                        addedItems.Add(tb);
                                    }

                                }
                            }
                        }
                    }

                }, () =>
                {
                    h.ShowErrorsIfYouGotThem();
                    var selectionService =
                        (System.ComponentModel.Design.ISelectionService)this._client.GetService(
                        typeof(System.ComponentModel.Design.ISelectionService));
                    selectionService.SetSelectedComponents(addedItems.ToArray());
                });
        }

        public static void SetDataToControl(System.CodeDom.CodeExpression expression, InputControlBase tb)
        {
            {
                var b = tb as Button;
                if (b != null)
                {
                    b.Data = Activator.CreateInstance(typeof(ButtonData.ControlDataForDesigner), new object[] { expression }) as ButtonData;
                    return;
                }
            }
            {
                var b = tb as CheckBox;
                if (b != null)
                {
                    b.Data = Activator.CreateInstance(typeof(CheckBoxData.BoolControlDataForDesigner), new object[] { expression }) as CheckBoxData;
                    return;
                }
            }


            var currentControlData =
                Activator.CreateInstance(typeof(ControlData.ControlDataForDesigner), new object[] { expression }) as
                ControlData;
            tb.GetType().GetProperty("Data").SetValue(tb, currentControlData, new object[0]);
        }

    }



    public interface IDataBoundControl
    {
        void DoBinding(IDataBinder binder);
    }

    public interface IDataBinder
    {
        void Bind<T>(DataControlBinding<T> control);
    }




}


namespace Firefly.Box.UI.Advanced
{
    delegate void DoOnTextBox(System.Windows.Forms.TextBoxBase tb);
}

