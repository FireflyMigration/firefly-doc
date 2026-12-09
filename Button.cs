using System.Reflection;
using System.Windows.Forms.VisualStyles;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Testing;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Testing;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.Designer;
using Firefly.Box.UI.GDI;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;
using WizardOfOz.Witch.UI.Designer;
using Button = Firefly.Box.UI.Button;
using ContentAlignment = System.Drawing.ContentAlignment;
using Control = System.Windows.Forms.Control;
using ControlBase = Firefly.Box.UI.Advanced.ControlBase;
using Cursor = System.Windows.Forms.Cursor;
using EventHandler = System.EventHandler;
using Font = System.Drawing.Font;
using Text = Firefly.Box.Text;
using Printing = WizardOfOz.Witch.Printing;
using RadioButton = Firefly.Box.UI.RadioButton;
using TextBox = Firefly.Box.UI.TextBox;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Versioning;

namespace Firefly.Box.UI.Advanced
{
    public class ButtonClickEventArgs
    {
        Action<Command, object[]> _raise;
        Action<Command, object[]> _raiseCustomCommand;

        internal ButtonClickEventArgs(Action<Command, object[]> raise, Action<Command, object[]> raiseCustomCommand)
        {
            _raise = raise;
            _raiseCustomCommand = raiseCustomCommand;
        }

        public void Raise(Command command, params object[] args)
        {
            _raise(command, args);
        }

        public void Raise(CustomCommand command, params object[] args)
        {
            _raiseCustomCommand(command, args);
        }

        public void Raise(CommandWithArgs command)
        {
            _raiseCustomCommand(command._trigger, command._args);
        }

        public void Raise(Keys keys)
        {
            _raiseCustomCommand(new KeyCombination(keys, true), new object[0]);
        }
    }

    public delegate void ButtonClickEventHandler(object sender, ButtonClickEventArgs e);

    public class BindingEventArgs<T>
    {
        public BindingEventArgs(T value)
        {
            Value = value;
        }
        public T Value { get; set; }
    }
}

namespace Firefly.Box.UI
{
    /// <summary>
    /// Determines the style in which the button is displayed
    /// </summary>
    public enum ButtonStyle
    {
        /// <summary>
        /// A normal windows button
        /// </summary>
        Normal,
        /// <summary>
        /// An image based button
        /// </summary>
        Image,
        /// <summary>
        /// An image button with text written above the image. The image source will be extracted from the Data, and the text will be from the Format or Text
        /// </summary>
        ImageAndText,
        /// <summary>
        /// An image button with text written above the image. The image source will be extracted from the ImageLocation, and the text will be from the Data
        /// </summary>
        TextWithImage,
        /// <summary>
        /// The button will apear as a HyperLink
        /// </summary>
        HyperLink,

    }


    /// <summary>
    /// Represents a Windows button control. 
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]
    [ToolboxBitmap(typeof(System.Windows.Forms.Button))]
#if NET6_0_OR_GREATER
    [System.ComponentModel.Designer(nameof(Button.ButtonDesigner))]
#else
    [System.ComponentModel.Designer(typeof(Button.ButtonDesigner))]
#endif
    [DefaultProperty("Text")]
    public class Button : InputControlBase, IButtonControl
    {
        class ButtonDesigner : ControlDesigner<Button>
        {
            public override void BuildDesigner(IDesignerBuilder builder)
            {
                Button.BuildDesigner(builder);
            }
        }

        internal static void BuildDesigner(IDesignerBuilder builder)
        {
            builder.AddDataProperty();
            builder.AddProperty("Text", "Text");
            builder.AddProperty("Format", "Format");
            builder.AddProperty("ImageLocation", "ImageLocation");
        }

        protected virtual Image GetImage(string imageLocation)
        {
            return string.IsNullOrEmpty(imageLocation) ? null : Image.FromFile(imageLocation);
        }
        bool _everGotData = false;
        internal override void _ColorsChanged()
        {
            Reset();
            base._ColorsChanged();
        }

        internal override void _FontChanged()
        {
            Reset();
            base._FontChanged();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            // Bypass System.Windows.Form.Control calling Update from OnEnabledChanged
            SetStyle(ControlStyles.UserPaint, false);
            try
            {
                base.OnEnabledChanged(e);
            }
            finally
            {
                SetStyle(ControlStyles.UserPaint, true);
            }
            Reset();
            InvalidateInnerButton();
        }
        public Button()
        {
            this.BackColor = Button.DefaultBackColor;
            this.ForeColor = Button.DefaultForeColor;

            _imageSeparator = new ImageSeparator(GetImage);
            _button = new WFButton(this);
            _formatBinding = new Binding(this);
            AddInnerControl(new myWinformsControlForInnerButton(this));
            _ColorsChanged();

            UseMnemonic = true;

            _button.RightToLeft = System.Windows.Forms.RightToLeft.No;

            _buttonStyle = new Property<ButtonStyle>(
                delegate (ButtonStyle value)
                {
                    SetHyperLinkColors();
                    Reset();
                }, ButtonStyle.Normal, false);
            _imageFileName = new Property<string>(
                delegate (string value)
                {
                    Reset();
                }, string.Empty);

            _button.FlatStyle = FlatStyle.Standard;
            _format = new Property<string>(
                delegate
                {

                }, "");
            _button.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            _button.MouseDown += delegate
                                     {
                                         _clicked = true;
                                         SetImageToControl();
                                     };
            _button.MouseUp += delegate
                                   {
                                       _clicked = false;
                                       SetImageToControl();
                                   };
            _button.Enter += delegate
                                 {
                                     _focused = true;
                                     SetImageToControl();
                                 };
            _button.Leave += delegate
                                 {
                                     _focused = false;
                                     SetImageToControl();
                                 };
            _button.MouseEnter += delegate
                                      {
                                          if (!HyperLinkAllowClickOnTextOnly)
                                              SetHyperLinkActive(true);
                                      };
            _button.MouseLeave += delegate
                                      {
                                          SetHyperLinkActive(false);
                                      };
            _button.MouseMove += (s, a) =>
                {
                    if (Style == ButtonStyle.HyperLink && HyperLinkAllowClickOnTextOnly)
                        SetHyperLinkActive(GetCurrentHyperLinkTextRectangle(_button.ClientRectangle).Contains(a.Location));
                };
            _dataMonitor =
                new DataRecomputeMonitor<ButtonSource>(
                    delegate (ButtonSource obj)
                    {
                        _everGotData = true;
                        _buttonSource = obj;
                        Reset();
                    }, _buttonSource);

            _setImageSuspendedCommand = new SuspendedCommandClass(() => _suspendManager,
                delegate
                {
                    if (IsDisposed) return;

                    if (_newImageLocation == _lastImageLocation && !DesignMode)
                    {
                        SetImageToControl();
                        return;
                    }
                    _lastImageLocation = _newImageLocation;
                    _currentImageFileName = _newImageLocation ?? string.Empty.Trim();
                    try
                    {
                        Action whatToDoIfImageNotFound =
                            delegate
                            {
                                _currentImageFileName = null;
                                if (DesignMode)
                                {
                                    _button.FlatStyle = FlatStyle.Standard;

                                    if (_buttonStyle.Value == ButtonStyle.Image || _buttonStyle.Value == ButtonStyle.TextWithImage)
                                    {
                                        string alternateText = string.Format("Image ({0})",
                                                                             Data == ButtonData.Null || _buttonStyle.Value == ButtonStyle.TextWithImage
                                                                                 ? _imageFileName.Value
                                                                                 : Data.ToString());

                                        _getPaintText =
                                            helper =>
                                            {
                                                var td = GetTextDrawer(alternateText, Font, ForeColor, Alignment);
                                                return ((w, area) => td.DrawText(w, area));
                                            };
                                    }
                                }
                                else
                                {
                                    SetImageToControl();
                                }
                            };


                        try
                        {
                            if (_imageSeparator.LoadButtonImageAndReturnTrueIfSucceeded(_currentImageFileName, ClientSize))
                                SetImageToControl();
                            else
                                whatToDoIfImageNotFound();
                        }
                        catch
                        {
                            whatToDoIfImageNotFound();
                        }
                    }
                    catch
                    {
                    }
                });
            _hyperLinkForeColor = new Property<Color>(delegate (Color value) { SetHyperLinkColors(); }, () => Color.Blue);
            _hyperLinkBackColor = new Property<Color>(delegate (Color value) { SetHyperLinkColors(); }, delegate { return SystemColors.Window; ; });
            _hyperLinkMouseEnterForeColor = new Property<Color>(delegate (Color value) { SetHyperLinkColors(); }, () => _hyperLinkForeColor.Value);
            _hyperLinkMouseEnterBackColor = new Property<Color>(delegate (Color value) { SetHyperLinkColors(); }, () => _hyperLinkBackColor.Value);
            _hyperLinkPressedForeColor = new Property<Color>(delegate (Color value) { SetHyperLinkColors(); }, () => _hyperLinkForeColor.Value);
            _hyperLinkPressedBackColor = new Property<Color>(delegate (Color value) { SetHyperLinkColors(); }, () => _hyperLinkBackColor.Value);
            _hyperLinkMouseEnter = UI.ColorScheme.Create(_hyperLinkMouseEnterForeColor, _hyperLinkMouseEnterBackColor,
                                                         "HyperLinkMouseEnterForeColor", "HyperLinkMouseEnterBackColor", "HyperLinkMouseEnterColorScheme");
            _hyperLinkPressed = UI.ColorScheme.Create(_hyperLinkPressedForeColor, _hyperLinkPressedBackColor,
                                                         "HyperLinkPressedForeColor", "HyperLinkPressedBackColor", "HyperLinkPressedColorScheme");
            _hyperLink = UI.ColorScheme.Create(_hyperLinkForeColor, _hyperLinkBackColor,
                                                         "HyperLinkForeColor", "HyperLinkBackColor", "HyperLinkColorScheme");

            SetCursorConst = delegate
                            {
                                _cursor = _button.Cursor;
                                SetCursor = delegate { };
                            };
            SetCursor = SetCursorConst;

            _hyperlinkVisitedBinding.Add("_hyperlinkVisited", () => _hyperlinkVisited, x => _hyperlinkVisited = x,
                (sender, args) => args.Value = _hyperlinkVisitedState.IsVisited());
        }

        void SetHyperLinkActive(bool active)
        {
            if (_hyperLinkIsActive == active) return;
            _hyperLinkIsActive = active;
            SetHyperLinkColors();
        }

        bool _hyperlinkVisited;
        Binding _hyperlinkVisitedBinding = new Binding(null);

        class myWinformsControlForInnerButton : WinformsControl
        {
            Button _parent;
            public myWinformsControlForInnerButton(Button parent)
            {
                _parent = parent;
            }

            public void Apply(WinformsControlAction action)
            {
                action(_parent._button);
            }

            public void SetMultiline(bool value)
            {
            }

            public bool ColorsAsOuterControl
            {
                get { return false; }
            }
        }
        internal override void UpdateAfterTextChanged()
        {
        }

        internal override bool HandlesMouseFocusing(Control clickedControl, Point location)
        {
            return true;
        }

        internal override void RepositionChildControls()
        {
            if (_button == null) return;
            _button.SetBounds(0, 0, Width, Height);
        }

        internal override bool _ContainsTransparentParts()
        {
            return true;
        }

        internal override void _InitDesignMode()
        {
            base._InitDesignMode();
            Controls.Add(_button);
        }

        bool _raiseChangeOnClick = false;

        /// <summary>
        /// When set to true, the <see cref="InputControlBase.Change"/> event will be raised whenever this <This/> button is clicked.
        /// </summary>
        public bool RaiseChangeOnClick
        {
            get { return _raiseChangeOnClick; }
            set { _raiseChangeOnClick = value; }
        }

        internal override ContentAlignment _GetDefaultAlignment()
        {
            return ContentAlignment.MiddleCenter;
        }

        internal override void SetText(string text)
        {
            Reset();
        }
        protected virtual void OnClick(ButtonClickEventArgs e)
        {
            foreach (ButtonClickEventHandler handler in _clickEvents)
                handler(this, e);
        }

        [System.ComponentModel.DefaultValue(false)]
        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        public bool SuppressExpandCommandInMultiSelect { get; set; }
        void _RaiseBeforeAllOtherCommands(Command command, object[] args)
        {
            if (SuppressExpandCommandInMultiSelect && command == Command.Expand && _actionsForControls.GetSelectedRows().GetCount() > 0) return;

            _actionsForControls.HandleCommand(command, args, this,
                handling => handling.OnThisTask(invoking => invoking.RaiseCommandToBeHandledBeforeAllOtherCommandsEvenIfNotEnabled(false, !_internalDoNotReplaceColumnsWithValuesOnRaise())));
        }
        protected virtual bool _internalDoNotReplaceColumnsWithValuesOnRaise()
        {
            return false;
        }
        protected virtual void OnRaise(Command command)
        {
        }

        void UserClicked()
        {
            _actionsForControls.DoOnNonUIThread(
                () =>
                {
                    try
                    {
                        _RunActionWhichMayCauseAFocusChange(
                            focusForm =>
                            {
                                FocusForm focusForm1 =
                                    ad => focusForm(
                                        ad1 =>
                                        {
                                            _actionsForControls.CommitEditingOfFocusedControl();
                                            ad(ad1);
                                        });

                                var activateFormOnClick = _activateFormOnClick || _actionsForControls.IsFormInFocus();
                                if (_hyperlinkVisitedState is HyperlinkVisitedStateOutsideGrid)
                                {
                                    var p = (System.Windows.Forms.Control)this;
                                    while (p != null && !(p is System.Windows.Forms.ContainerControl))
                                    {
                                        if (p is Grid)
                                        {
                                            _hyperlinkVisitedState = new HyperlinkVisitedStateInGrid(this);
                                            break;
                                        }
                                        p = p.Parent;
                                    }
                                }
                                _hyperlinkVisitedState.Clicked();
                                _hyperlinkVisitedBinding.Apply();
                                Action<bool> click =
                                whileAnotherControlMayHaveFocus =>
                                {
                                    if (activateFormOnClick)
                                        _data.NotifyChangeToUserControls();
                                    OnClick(new ButtonClickEventArgs((c, args) =>
                                    {
                                        OnRaise(c);
                                        if (c.Enabled)
                                            _RaiseBeforeAllOtherCommands(c, args);
                                        else
                                        {
                                            if (c == Command.Expand && !whileAnotherControlMayHaveFocus)
                                            {
                                                Array.Resize(ref args, args.Length + 1);
                                                args[args.Length - 1] = this;
                                            }
                                            _actionsForControls.HandleCommand(c, args, null, handling => handling.OnThisTask(invoking =>
                                            {
                                                if (whileAnotherControlMayHaveFocus)
                                                {
                                                    if (c != Command.Expand)
                                                        invoking.Raise(!_internalDoNotReplaceColumnsWithValuesOnRaise());
                                                }
                                                else
                                                    invoking.RaiseEvenIfNotEnabled(!_internalDoNotReplaceColumnsWithValuesOnRaise());
                                            }));
                                        }

                                    },
                                        (command, objects) =>
                                        {
                                            OnRaise(command);
                                            if (whileAnotherControlMayHaveFocus)
                                                _RaiseBeforeAllOtherCommands(command, objects);
                                            else
                                                _actionsForControls.HandleCommand(command, objects, null, handling => handling.OnThisTask(invoking => invoking.Raise(!_internalDoNotReplaceColumnsWithValuesOnRaise())));
                                        }));
                                };

                                _actionsForControls.HandleCommand(Command.Click, new object[0], this,
                                                        handling => handling.OnThisTask(invoking => invoking.RaiseCommandToBeHandledBeforeAllOtherCommandsEvenIfNotEnabled(true, !_internalDoNotReplaceColumnsWithValuesOnRaise())));
                                _data.DoOnColumn(
                            delegate
                            {
                                        if (!activateFormOnClick && !AllowFocus)
                                        {
                                            _actionsForControls.CommitEditingOfFocusedControl();
                                            click(true);
                                            _RaiseBeforeAllOtherCommands(Command.BeforeControlClick, new object[0]);
                                        }
                                        else if (_parkOnClick && _actionsForControls.GetSelectedRows().GetCount() == 0)
                                            focusForm1(bringFocusToControl => bringFocusToControl(() => click(false)));
                                        else
                                        {
                                            click(true);
                                            focusForm1(control => { });
                                        }
                                    },
                            () =>
                            {
                                        if (!activateFormOnClick)
                                        {
                                            _actionsForControls.CommitEditingOfFocusedControl();
                                            click(true);
                                            _RaiseBeforeAllOtherCommands(Command.BeforeControlClick, new object[0]);
                                        }
                                        else if (RaiseClickBeforeFocusChange)
                                        {
                                            if (_actionsForControls.IsFormInFocus())
                                            {
                                                click(true);
                                                focusForm1(delegate { });
                                            }
                                            else
                                            {
                                                _actionsForControls.EnqueueAsFirst(() => click(true));
                                                focusForm1(delegate { });
                                            }
                                        }
                                        else
                                            focusForm1(delegate { click(true); });
                                    });
                            });
                    }
                    catch (FlowAbortException e)
                    {
                        e.DoYourStuff();
                        return;
                    }
                });
        }

        List<ButtonClickEventHandler> _clickEvents = new List<ButtonClickEventHandler>();
        public new event ButtonClickEventHandler Click
        {
            add
            {
                if (_clickEventRegistrationErasesPreviouslyRegisteredClickHandlers)
                    _clickEvents.Clear();
                _clickEvents.Add(value);
            }
            remove { _clickEvents.Remove(value); }
        }

        /// <summary>
        /// When set to true, Whenever a new handler is registered to the <see cref="Click"/> event, all previous handlers are removed.
        /// </summary>
        [System.ComponentModel.DefaultValue(false)]
        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        public bool ClickEventRegistrationErasesPreviouslyRegisteredClickHandlers
        {
            get { return _clickEventRegistrationErasesPreviouslyRegisteredClickHandlers; }
            set { _clickEventRegistrationErasesPreviouslyRegisteredClickHandlers = value; }
        }

        bool _clickEventRegistrationErasesPreviouslyRegisteredClickHandlers = false;

        internal override void AddProperties(PropertiesCollector collector)
        {
            base.AddProperties(collector);
            collector.AddProperties(_buttonStyle, _imageFileName, _format, _hyperLinkBackColor, _hyperLinkForeColor, _hyperLinkMouseEnterBackColor, _hyperLinkMouseEnterForeColor, _hyperLinkPressedBackColor, _hyperLinkPressedForeColor);
        }

        internal override bool _AllowFocusWithoutBoundColumn()
        {
            return AllowFocusWithoutBoundColumn;
        }

        internal override void _BindProperties(PropertyBinder binder)
        {
            binder.BindProperties(_dataMonitor);
            _formatBinding.Bind(binder);
            _hyperlinkVisitedBinding.Bind(binder);
            base._BindProperties(binder);
        }

        internal override void RefreshData()
        {
            _dataMonitor.ForceRecalculationAndUpdate();
        }

        internal override bool _AllowFocusInTemplateMode()
        {
            return false;
        }

        internal override void _EvaluateFormat()
        {
            _formatBinding.Apply();
        }

        SuspendedCommandClass _addWinformsButtonToControls;
        internal override void _InitRuntime()
        {
            base._InitRuntime();
            _addWinformsButtonToControls = new SuspendedCommandClass(() => _suspendManager,
                delegate ()
                {
                    Controls.Add(_button);
                    _button.SetBounds(0, 0, Width, Height);
                });
            _addWinformsButtonToControls.SetToRunOnResume();
            _Animate();
        }

        internal override void _InternalAddItemTo(AdvancedPrinter p, Rectangle a, PaintingHelper paintingHelper)
        {
            _setImageSuspendedCommand.RunIfSetToRunOnResume();
            PrintableItemDelegate pText = _getPaintText(paintingHelper), pImage = _getPrintBackground(paintingHelper);
            p.Add(a, delegate (IPrinterWriter w, Rectangle area)
                         {
                             pImage(w, area);
                             pText(w, area);
                         });
        }

        Func<PaintingHelper, WizardOfOz.Witch.Printing.PrintableItemDelegate> _paintBackground = arg => delegate { };
        Func<PaintingHelper, WizardOfOz.Witch.Printing.PrintableItemDelegate> _getPaintText = arg => (writer, rectangle) => { };

        Func<PaintingHelper, WizardOfOz.Witch.Printing.PrintableItemDelegate> _getPrintBackground =
            s => { return (writer, rectangle) => { }; };

        internal override void _ActivateBeforeFocus()
        {
            if (_addWinformsButtonToControls != null) _addWinformsButtonToControls.RunIfSetToRunOnResume();
        }
        internal override void _Focus()
        {
            if (Controls.Contains(_button))
                _button.Select();
            else
                base._Focus();
        }

        WFButton _button;
        [Obfuscation(Exclude = true)]
        class WFButton : System.Windows.Forms.Button
        {
            Button _parent;

            public WFButton(Button parent)
            {
                _parent = parent;
                SetStyle(System.Windows.Forms.ControlStyles.Selectable, false);
                this.BackColor = Button.DefaultBackColor;
                this.ForeColor = Button.DefaultForeColor;
                UseVisualStyleBackColor = true;
            }

            protected override void OnKeyDown(KeyEventArgs kevent)
            {
                _parent.OnKeyDown(kevent);
                base.OnKeyDown(kevent);
                if (kevent.KeyCode == Keys.Space && kevent.Modifiers == Keys.None)
                    OnClick(EventArgs.Empty);
            }
            protected override void OnKeyPress(KeyPressEventArgs e)
            {
                _parent.OnKeyPress(e);
                base.OnKeyPress(e);
            }
            protected override void OnKeyUp(KeyEventArgs kevent)
            {
                _parent.OnKeyUp(kevent);
                if (kevent.KeyCode == Keys.Space)
                {
                    _suppressClick = true;
                    try
                    {
                        base.OnKeyUp(kevent);
                    }
                    finally
                    {
                        _suppressClick = false;
                    }
                    return;
                }
                base.OnKeyUp(kevent);
            }
            bool _suppressClick;
            protected override void OnClick(EventArgs e)
            {
                if (_suppressClick) return;
                base.OnClick(e);
                _parent.UserClicked();
            }

            protected override void OnMouseDown(MouseEventArgs mevent)
            {
                if (_parent.Style == ButtonStyle.HyperLink && _parent.HyperLinkAllowClickOnTextOnly && !_parent.GetCurrentHyperLinkTextRectangle(ClientRectangle).Contains(mevent.Location)) return;
                base.OnMouseDown(mevent);
            }
            protected override void OnMouseUp(MouseEventArgs mevent)
            {
                if (mevent.Button == MouseButtons.Left && _parent._clicked)
                {
                    _parent._virtualParent.ButtonClickOnNonVisibleArea(() =>
                    {
                        Point point = PointToScreen(new Point(mevent.X, mevent.Y));
                        if (WindowFromPoint(point.X, point.Y) != base.Handle)
                        {
                            if (GetStyle(ControlStyles.UserPaint))
                            {
                                OnClick(mevent);
                            }
                            OnMouseClick(mevent);
                        }
                    });
                }
                base.OnMouseUp(mevent);
            }

            struct POINTSTRUCT
            {
                public int x;
                public int y;

                public POINTSTRUCT(int x, int y)
                {
                    this.x = x;
                    this.y = y;
                }
            }

            [SuppressMessage("Microsoft.Security", "CA2118:ReviewSuppressUnmanagedCodeSecurityUsage")]
            [DllImport("user32.dll", EntryPoint = "WindowFromPoint", ExactSpelling = true, CharSet = CharSet.Auto)]
            [ResourceExposure(ResourceScope.Process)]
            private static extern IntPtr _WindowFromPoint(POINTSTRUCT pt);
            [ResourceExposure(ResourceScope.Process)]
            [ResourceConsumption(ResourceScope.Process)]
            public static IntPtr WindowFromPoint(int x, int y)
            {
                POINTSTRUCT ps = new POINTSTRUCT(x, y);
                return _WindowFromPoint(ps);
            }

            public override ContextMenuStrip ContextMenuStrip
            {
                get
                {
                    if (DesignMode)
                        return base.ContextMenuStrip;
                    return _parent.ContextMenuStrip ?? base.ContextMenuStrip;
                }
                set
                {
                    base.ContextMenuStrip = value;
                }
            }

            protected override void OnEnabledChanged(EventArgs e)
            {
                // Bypass System.Windows.Form.Control calling Update from OnEnabledChanged
                SetStyle(ControlStyles.UserPaint, false);
                try
                {
                    base.OnEnabledChanged(e);
                }
                finally
                {
                    SetStyle(ControlStyles.UserPaint, true);
                }
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams p = base.CreateParams;
                    p.ExStyle |= 0x00000004;
                    return p;
                }
            }

            protected override void OnBackColorChanged(EventArgs e)
            {
                base.OnBackColorChanged(e);
                UseVisualStyleBackColor = true;
            }

            protected override bool ShowFocusCues
            {
                get { return base.ShowFocusCues || _parent._focused; }
            }

            protected override void OnPaint(PaintEventArgs pevent)
            {
                if (this.FlatStyle == FlatStyle.Standard)
                {
                    base.OnPaint(pevent);
                }
                var helper = new DummyPaintingHelper(_parent);
                if (_parent.Style == ButtonStyle.HyperLink && _parent.GetBackColorForHyperlink(helper) == Color.Transparent ||
                    (_parent.Style == ButtonStyle.Image || _parent.Style == ButtonStyle.ImageAndText) && _parent.BackColor == Color.Transparent)
                    _parent.PaintOnlyMyBackground(pevent);
                _parent._suspendInnerButtonInvalidate = true;
                try
                {
                    _parent._setImageSuspendedCommand.RunIfSetToRunOnResume();
                    UseAdvancedPrinter(pevent,
                                       delegate (AdvancedPrinter ap)
                                       {
                                           ap.Add(Bounds,
                                                  delegate (IPrinterWriter w, Rectangle area)
                                                  {
                                                      _parent._paintBackground(helper)(w, area);
                                                      _parent._getPaintText(helper)(w, area);
                                                  });
                                       });
                }
                finally
                {
                    _parent._suspendInnerButtonInvalidate = false;
                }
            }
        }

        bool _animated = false;

        ButtonData _data = ButtonData.Null;
        ButtonSource _buttonSource = new myButtonSource();
        class myButtonSource : ButtonSource
        {
            public void DisplayImageOn(ImageUser user)
            {
                user.NoImageToDisplay();
            }

            public void DisplayOn(DataDisplayer display, string usingThisFormat)
            {
            }
        }

        DataRecomputeMonitor<ButtonSource> _dataMonitor;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ButtonData Data
        {
            get
            {
                if (_data == ButtonData.Null)
                    return null;
                return _data;
            }
            set
            {
                _data = value ?? ButtonData.Null;
                SetData(_data);
                _dataMonitor.SetValue(_data, delegate { return _data.GetButtonSource(); });
                Reset();
            }
        }

        Property<string> _format;
        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        public virtual string Format
        {
            get { return _format.Value; }
            set
            {
                _format.Value = value;
                Reset();
            }
        }

        protected virtual Color GetTextColor(Color foreColor, ButtonState state)
        {
            return foreColor;
        }

        string _currentImageFileName = null;

        Color GetColorForHyperlink(PaintingHelper h, Color normal, Color visited, Color hover)
        {
            return hover != Color.Transparent && h.IsHovered() ? hover : (visited != Color.Transparent && _hyperlinkVisited ? visited : normal);
        }

        Color GetBackColorForHyperlink(PaintingHelper h)
        {
            return h.AdjustBackColor(GetColorForHyperlink(h, _hyperLinkBackColor.Value, _hyperLinkPressedBackColor.Value, _hyperLinkMouseEnterBackColor.Value));
        }

        class myDataDisplayer : DataDisplayer
        {
            Button _parent;

            public myDataDisplayer(Button parent)
            {
                _parent = parent;
            }

            public void SetRight2Left(bool value)
            {
            }

            public void SetDataText(string data, bool autoSkip)
            {
                if (_parent.IsDisposed) return;
                if (data == null)
                    data = "";
                _parent._currentTextForTesting = _parent.TranslateText(data).TrimEnd(' ');
                if (!(_parent.Style == ButtonStyle.ImageAndText))
                    _parent._currentTextForTesting = _parent._currentTextForTesting.Trim(' ');

                _parent._getPaintText =
                    paintingHelper =>
                    {
                        System.Drawing.Font fontForPaint = _parent.Font;
                        WizardOfOz.Witch.Printing.TextDrawer td;
                        var showFocus = _parent._button.Focused && paintingHelper.IncludeUICues();

                        var font = _parent.Font;
                        var foreColor = _parent._buttonStyle.Value != ButtonStyle.Normal ? paintingHelper.GetForeColor() : _parent.ForeColor;
                        var backColorForHyperLink = _parent.BackColor;

                        if (_parent._buttonStyle.Value == ButtonStyle.HyperLink)
                        {
                            font = _parent._hyperLinkUnderline ? new Font(fontForPaint.OriginalFontName, fontForPaint.Size, (fontForPaint.Style | FontStyle.Underline), fontForPaint.Unit, fontForPaint.GdiCharSet, fontForPaint.GdiVerticalFont) : fontForPaint;
                            foreColor = _parent.GetColorForHyperlink(paintingHelper, _parent._hyperLinkForeColor.Value, _parent._hyperLinkPressedForeColor.Value, _parent._hyperLinkMouseEnterForeColor.Value);
                            backColorForHyperLink = _parent.GetBackColorForHyperlink(paintingHelper);
                        }
                        td = _parent.GetTextDrawer(_parent._currentTextForTesting, font, _parent.GetTextColor(foreColor, _parent.GetButtonState(paintingHelper)), _parent.Alignment);

                        return ((w, area) =>
                             {
                                 if (_parent._buttonStyle.Value == ButtonStyle.HyperLink)
                                 {
                                     if (backColorForHyperLink != Color.Transparent)
                                         w.FillRectangle(backColorForHyperLink, area);
                                     td.DrawTextWithSelection(w, area, showFocus, _parent.GetHyperLinkTextRectangle(Size.Ceiling(td.MeasureString(w, 0)), area));
                                 }
                                 else
                                 {
                                     System.Drawing.Rectangle rectForText = new Rectangle(area.X + _parent.TextPadding.Left,
                                         area.Y + _parent.TextPadding.Top, area.Width - _parent.TextPadding.Horizontal,
                                         area.Height - _parent.TextPadding.Vertical);

                                     if (_parent.Style == ButtonStyle.Normal)
                                     {
                                         if (!System.Windows.Forms.Application.RenderWithVisualStyles)
                                             rectForText.Inflate(-2, -2);
                                         else
                                             rectForText.Inflate(-3, -3);
                                     }
                                     td.DrawText(w, rectForText);
                                 }
                             });
                    };

                _parent._button.Invalidate();
            }

            public void SetNumberText(string data, bool autoSkip, bool emptyValue)
            {
                SetDataText(data, autoSkip);
            }

            public void SetMaskProvider(MaskProvider provider)
            {
            }

            public void SetImeMode(ImeMode imeMode)
            {

            }
        }

        Rectangle GetHyperLinkTextRectangle(Size textSize, Rectangle relativeToThisArea)
        {
            int x = 0;
            int y = 0;

            var area = relativeToThisArea;

            switch (Alignment)
            {
                case ContentAlignment.MiddleCenter:
                case ContentAlignment.BottomCenter:
                case ContentAlignment.TopCenter:
                    x = area.Left + (area.Width - textSize.Width) / 2 - 1;
                    break;
                case ContentAlignment.BottomLeft:
                case ContentAlignment.MiddleLeft:
                case ContentAlignment.TopLeft:
                    x = area.Left;
                    break;

                case ContentAlignment.BottomRight:
                case ContentAlignment.MiddleRight:
                case ContentAlignment.TopRight:
                    x = area.Width - textSize.Width;
                    break;

            }
            switch (Alignment)
            {
                case ContentAlignment.MiddleCenter:
                case ContentAlignment.MiddleLeft:
                case ContentAlignment.MiddleRight:
                    y = area.Top + (area.Height - textSize.Height) / 2 - 1;
                    break;
                case ContentAlignment.BottomCenter:
                case ContentAlignment.BottomLeft:
                case ContentAlignment.BottomRight:
                    y = area.Top - textSize.Height;
                    break;
                case ContentAlignment.TopCenter:
                case ContentAlignment.TopLeft:
                case ContentAlignment.TopRight:
                    y = area.Top;
                    break;

            }
            return new Rectangle(x, y, textSize.Width + 2, textSize.Height + 2);
        }

        string _lastTextForMeasureHyperLinkString;
        Size _lastMeasureHyperLinkString;
        Rectangle GetCurrentHyperLinkTextRectangle(Rectangle relativeToThisArea)
        {
            if (string.IsNullOrEmpty(_currentTextForTesting)) return Rectangle.Empty;
            if (_currentTextForTesting != _lastTextForMeasureHyperLinkString)
            {
                _lastTextForMeasureHyperLinkString = _currentTextForTesting;
                _lastMeasureHyperLinkString = MeasureString(_currentTextForTesting);
            }
            return GetHyperLinkTextRectangle(_lastMeasureHyperLinkString, relativeToThisArea);
        }

        protected virtual string TranslateText(string text)
        {
            return Translate(text);
        }

        [AppearanceCategory]
        public Padding TextPadding { get; set; }

        string _currentTextForTesting = string.Empty;
        internal override string _VirtualGetText()
        {
            if (DesignMode)
                return base._VirtualGetText();
            return _currentTextForTesting;
        }
        SuspendedCommandClass _setImageSuspendedCommand;

        class myImageUser : ImageUser
        {
            Button _parent;
            Action _whatToDoIfNoImageToDisplay;
            public myImageUser(Button parent, Action whatToDoIfNoImageToDisplay)
            {
                _parent = parent;
                _whatToDoIfNoImageToDisplay = whatToDoIfNoImageToDisplay;
            }

            public void SetImagePath(string path)
            {
                _parent._newImageLocation = path;
                _parent._setImageSuspendedCommand.SetToRunOnResume();
            }

            public void NoImageToDisplay()
            {
                _whatToDoIfNoImageToDisplay();
            }

            public void SetImageBytes(byte[] image)
            {
                throw new NotImplementedException();
            }
        }

        internal void _Animate()
        {
            if (_animated)
                return;
            _animated = true;
            Reset();
        }



        string _newImageLocation;

        void Reset()
        {
            if (!DesignMode && !_animated) return;

            _paintBackground = x => delegate { };
            _getPaintText = x => (w, area) => { };
            _getPrintBackground = _paintBackground;

            if (_button.Text != "")
                _button.Text = "";

            _lastTextForMeasureHyperLinkString = string.Empty;

            Action setText =
                delegate
                {
                    var displayer = new myDataDisplayer(this);

                    _getPaintText = null;
                    try
                    {

                        if (_buttonStyle.Value != ButtonStyle.ImageAndText && _data != ButtonData.Null)
                        {
                            if (DesignMode)
                                displayer.SetDataText(_data.ToString(), false);
                            else if (_everGotData)
                            {
                                var f = Translate(Format);
                                if (string.IsNullOrEmpty(f) && _hasEvaluatedFormat)
                                    f = " ";
                                _buttonSource.DisplayOn(displayer, f);
                            }
                            else
                                displayer.SetDataText(!string.IsNullOrEmpty(Format) ? Format : _GetTextPropertyValue(), false);
                    /*
                        displayer.SetDataText(!string.IsNullOrEmpty(Format)
                            ? TextFormat.Create(Format).ToText("").ToString()
                            : _GetTextPropertyValue(), false);*/
                        }
                        else
                            displayer.SetDataText(!string.IsNullOrEmpty(Format) ? Format : _GetTextPropertyValue(), false);
                    }
                    finally
                    {
                        if (_getPaintText == null)
                            displayer.SetDataText("", false);
                    }
                };

            if (_buttonStyle.Value == ButtonStyle.Normal)
            {
                if (_button.FlatStyle != FlatStyle.Standard)
                    _button.FlatStyle = FlatStyle.Standard;
                _paintBackground =
                   arg =>
                   {
                       var bc = BackColor;
                       return delegate (IPrinterWriter w, Rectangle area)
                       {
                           if (bc == _GetDefaultBackColor()) return;
                           area.Inflate(-3, -3);
                           w.FillRectangle(bc, area);
                       };
                   };
                _getPrintBackground =
                    arg =>
                    {
                        var parentBackColor = this.Parent.BackColor;
                        var bc = BackColor;
                        var enabled = Enabled;
                        return
                            delegate (IPrinterWriter w, Rectangle area)
                            {
                                if (OpaqueBackgroundInVisualStyle && System.Windows.Forms.Application.RenderWithVisualStyles)
                                    w.FillRectangle(parentBackColor, area);
                                w.ProvideAdvancedGUIItems(x => x.DrawButton(area, enabled ? PushButtonState.Normal : PushButtonState.Disabled, false));
                                if (bc == _GetDefaultBackColor()) return;
                                area.Inflate(-3, -3);
                                w.FillRectangle(bc, area);
                            };
                    };
                setText();
            }
            else
            {
                if (_button.FlatStyle != FlatStyle.Flat)
                    _button.FlatStyle = FlatStyle.Flat;
                if (_button.FlatAppearance.BorderSize != 0)
                    _button.FlatAppearance.BorderSize = 0;

                if (_buttonStyle.Value != ButtonStyle.Image)
                    setText();

                if (_buttonStyle.Value == ButtonStyle.Image || _buttonStyle.Value == ButtonStyle.ImageAndText || _buttonStyle.Value == ButtonStyle.TextWithImage)
                {
                    Action ifThereIsNoImageData =
                        delegate
                        {
                            TextButtonSource imageFileName = new TextButtonSource(_imageFileName.Value);
                            imageFileName.DisplayImageOn(new myImageUser(this, delegate { }));
                        };

                    if (_data != ButtonData.Null && !DesignMode && _buttonStyle.Value != ButtonStyle.TextWithImage)
                        _buttonSource.DisplayImageOn(new myImageUser(this, ifThereIsNoImageData));
                    else
                        ifThereIsNoImageData();
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _imageSeparator.Dispose();
                _button.Dispose();
            }
        }

        internal override void _TextPropertyChanged()
        {
            Reset();
        }

        ImageSeparator _imageSeparator;

        bool _clicked = false;
        bool _focused = false;

        void SetImageToControl()
        {
            if (_buttonStyle.Value == ButtonStyle.HyperLink || _buttonStyle.Value == ButtonStyle.Normal) return;

            if (_currentImageFileName == null)
            {
                _paintBackground =
                    arg =>
                    {
                        var bc = arg.AdjustBackColor(BackColor);
                        return delegate (IPrinterWriter w, Rectangle area)
                               {
                                   w.FillRectangle(bc, area);
                               };
                    };
                _getPrintBackground = _paintBackground;
                return;
            }

            _paintBackground = arg =>
                delegate (IPrinterWriter w, Rectangle area)
                {

                    var s = GetButtonState(arg);
                    PaintImage(w, area, _currentImageFileName, s, arg);
                };
            _getPrintBackground =
                arg =>
                {
                    var imagePath = _currentImageFileName;
                    var imageIndex = Enabled ? arg.IsHovered() ? ButtonState.Hovered : ButtonState.Normal : ButtonState.Disabled;
                    return (w, area) => PaintImage(w, area, imagePath, imageIndex, arg);
                };
            InvalidateInnerButton();
        }

        ButtonState GetButtonState(PaintingHelper arg)
        {
            ButtonState imagePosition = ButtonState.Normal;

            if (Enabled)
            {
                if (_clicked)
                    imagePosition = ButtonState.Clicked;
                else if (arg.IsHovered() && ImageButtonImageStructure != UI.ImageButtonImageStructure.Basic)
                    imagePosition = ButtonState.Hovered;
                else
                    if (_focused)
                    imagePosition = ButtonState.Focused;
                else if (_isDefaultButton)
                    imagePosition = ButtonState.FormsDefaultButton;
                else
                    imagePosition = ButtonState.Normal;
            }
            else
                imagePosition = ButtonState.Disabled;
            return imagePosition;
        }

        void PaintImage(IPrinterWriter w, Rectangle area, string imagePath, ButtonState imageIndex, PaintingHelper paintingHelper)
        {
            Image img = _imageSeparator.GetButtonImage(imagePath, imageIndex, area.Size);
            w.FillRectangle(paintingHelper.AdjustBackColor(_GetBackColor(true)), area); 
            if (img != null)
                w.DrawImage(img, new Rectangle(Point.Empty, img.Size), area);
        }

        bool _suspendInnerButtonInvalidate = false;
        void InvalidateInnerButton()
        {
            if (!_suspendInnerButtonInvalidate)
                _button.Invalidate();
        }

        internal override Cursor _GetHoveringCursor()
        {
            return _buttonStyle.Value == ButtonStyle.HyperLink ? Cursors.Hand : base._GetHoveringCursor();
        }

        internal override bool _InvalidateOnHover()
        {
            return true;
        }

        Action SetCursorConst;
        Action SetCursor;
        void SetHyperLinkColors()
        {
            if (_buttonStyle.Value != ButtonStyle.HyperLink) return;

            Firefly.Box.Context.Current.InvokeUICommand(() =>
            {
                if (_hyperLinkIsActive)
                {
                    SetCursor();
                    _button.Cursor = Cursors.Hand;
                }
                else
                {
                    SetCursor = SetCursorConst;
                    _button.Cursor = _cursor;
                }
                Reset();
                Refresh();
            });
        }


        internal override bool BlockPaintByParent()
        {
            return true;
        }

        public bool OpaqueBackgroundInVisualStyle { get; set; }

        internal override Color _GetDefaultBackColor()
        {
            return SystemColors.Control;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Style == ButtonStyle.Normal && Application.RenderWithVisualStyles || DesignMode)
                if (OpaqueBackgroundInVisualStyle)
                    e.Graphics.FillRectangle(SystemBrushes.Control, e.ClipRectangle);
                else
                    PaintOnlyMyBackground(e);
        }

        Property<ButtonStyle> _buttonStyle;
        Property<string> _imageFileName;
        ///<summary>
        /// The path to the filename containing this <This/>'s image
        ///</summary>
        [System.ComponentModel.DefaultValue("")]
        [System.ComponentModel.Editor(typeof(System.Windows.Forms.Design.FileNameEditor), typeof(System.Drawing.Design.UITypeEditor))]

        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public string ImageLocation { get { return _imageFileName.Value; } set { _imageFileName.Value = value; Reset(); } }
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public new ButtonStyle Style { get { return _buttonStyle.Value; } set { _buttonStyle.Value = value; } }

        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public ImageButtonImageStructure ImageButtonImageStructure
        {
            get { return _imageSeparator.ImageButtonImageStructure; }
            set
            {
                _imageSeparator.ImageButtonImageStructure = value;
            }
        }
        void AssertButtonText(string buttonText, FlatStyle flatStyle)
        {
            _Animate();
            _currentTextForTesting.ShouldBe(buttonText);
            Should.Equal(flatStyle, _button.FlatStyle);
        }

        internal void AssertRegularButton(string buttonText)
        {
            AssertButtonText(buttonText, FlatStyle.Standard);
        }

        internal void AssertImageButtonText(string buttonText)
        {
            AssertButtonText(buttonText, FlatStyle.Flat);
        }

        internal void AssertLinkButton(string buttonText)
        {
            _Animate();
            _currentTextForTesting.ShouldBe(buttonText);
        }

        internal void AssertDoAnimate()
        {
            _Animate();
        }

        internal void AssertImageButton(string imageFileName)
        {
            _Animate();
            _setImageSuspendedCommand.RunIfSetToRunOnResume();
            Should.Equal(FlatStyle.Flat, _button.FlatStyle);
            Should.Equal(imageFileName, _lastImageLocation);
        }

        void DoOnForm(Action<Form> whatToDo)
        {
            System.Windows.Forms.Control c = Parent;

            while (c != null)
            {
                Form f = c as Form;
                if (f != null)
                {
                    whatToDo(f);
                    return;
                }
                c = c.Parent;
            }
        }


        [Doc.AutoSize]
        public void ResizeToFit(string text)
        {
            Size s = MeasureString(text);
            Size = new Size(s.Width + 4, s.Height + 4);
        }
        static Button()
        {
            using (System.Windows.Forms.Button b = new System.Windows.Forms.Button())
            {
                _defaultSize = b.Size;
            }
        }

        static Size _defaultSize;
        protected override System.Drawing.Size DefaultSize
        {
            get
            {
                return _defaultSize;
            }
        }
        bool _isDefaultButton = false;
        public void NotifyDefault(bool value)
        {
            _button.NotifyDefault(value);
            _isDefaultButton = value;
        }

        public void PerformClick()
        {
            UserClicked();
        }

        public DialogResult DialogResult
        {
            get { return _button.DialogResult; }
            set { _button.DialogResult = value; }
        }
        bool _hasEvaluatedFormat = false;
        Binding _formatBinding;
        public event BindingEventHandler<StringBindingEventArgs> BindFormat
        {
            add
            {
                _formatBinding.Add("Format", () => Format,
                    x =>
                    {
                        Format = x;
                        _hasEvaluatedFormat = true;
                        _DoUnlessInGridPaintingState(_dataMonitor.ForceRecalculationAndUpdate);
                    }, value, false);
            }
            remove { _formatBinding.Remove("Format", value); }
        }
        public event BindingEventHandler<BooleanBindingEventArgs> BindParkOnClick
        {
            add { _binding.Add("ParkOnClick", () => ParkOnClick, x => ParkOnClick = x, value); }
            remove { _binding.Remove("ParkOnClick", value); }
        }

        internal void AssertForeColor(Color color)
        {
            Should.Equal(color, _button.ForeColor);
        }

        internal void AssertAlignment(ContentAlignment alignment, string message)
        {
            Should.Equal(alignment, _button.TextAlign, message);
        }


        internal override void AlignmentChanged()
        {
            base.AlignmentChanged();
            Reset();
        }

        bool _hyperLinkIsActive = false;
        Cursor _cursor = Cursors.Default;

        Property<System.Drawing.Color> _hyperLinkBackColor;
        Property<System.Drawing.Color> _hyperLinkForeColor;

        class HyperLink : Doc.PropertyDocumentationAttribute
        {
            protected override void SendPropertyDescriptionTo(Firefly.Box.Doc.DocumentItem item, System.Reflection.PropertyInfo p, WriteSummaryForProperty to)
            {
                to(p.Name + " value when the style is set to {0}", ButtonStyle.HyperLink);
            }
        }
        [HyperLink]
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public System.Drawing.Color HyperLinkForeColor
        {
            get { return _hyperLinkForeColor.Value; }
            set
            {
                _hyperLinkForeColor.Value = value;
                DoInvalidate();
            }
        }
        [HyperLink]
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public System.Drawing.Color HyperLinkBackColor
        {
            get
            {
                return _hyperLinkBackColor.Value;
            }
            set
            {
                _hyperLinkBackColor.Value = value;
                DoInvalidate();
            }
        }
        SchemeHelper<ColorScheme> _hyperLinkMouseEnter;
        SchemeHelper<ColorScheme> _hyperLinkPressed;
        SchemeHelper<ColorScheme> _hyperLink;
        Property<System.Drawing.Color> _hyperLinkMouseEnterBackColor;
        Property<System.Drawing.Color> _hyperLinkMouseEnterForeColor;

        internal override PropertyDescriptor _DecorateProperty(PropertyDescriptor prop)
        {
            return _hyperLink.DecorateProperty(_hyperLinkMouseEnter.DecorateProperty(_hyperLinkPressed.DecorateProperty(base._DecorateProperty(prop))));
        }
        [HyperLink]
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public System.Drawing.Color HyperLinkMouseEnterForeColor
        {
            get { return _hyperLinkMouseEnterForeColor.Value; }
            set
            {
                _hyperLinkMouseEnterForeColor.Value = value;
                DoInvalidate();
            }
        }
        [HyperLink]
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public System.Drawing.Color HyperLinkMouseEnterBackColor
        {
            get { return _hyperLinkMouseEnterBackColor.Value; }
            set
            {
                _hyperLinkMouseEnterBackColor.Value = value;
                DoInvalidate();
            }
        }

        Property<System.Drawing.Color> _hyperLinkPressedBackColor;
        Property<System.Drawing.Color> _hyperLinkPressedForeColor;
        string _lastImageLocation;
        bool _parkOnClick = true;
        [HyperLink]
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public System.Drawing.Color HyperLinkPressedForeColor
        {
            get { return _hyperLinkPressedForeColor.Value; }
            set
            {
                _hyperLinkPressedForeColor.Value = value;
                DoInvalidate();
            }
        }
        [HyperLink]
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public System.Drawing.Color HyperLinkPressedBackColor
        {
            get { return _hyperLinkPressedBackColor.Value; }
            set
            {
                _hyperLinkPressedBackColor.Value = value;
                DoInvalidate();
            }
        }
        /// <summary>
        /// Gets or sets the value that determines if when clicked, focus should be recieved first.
        /// </summary>
        /// <remarks>
        /// When set to true, and the button is clicked, first focus will be reached and then the click will be processed.
        /// If set to false, the click will be performed without recieving focus.
        /// </remarks>
        public bool ParkOnClick
        {
            get { return _parkOnClick; }
            set { _parkOnClick = value; }
        }

        bool _activateFormOnClick = true;

        [DefaultValue(true)]
        public bool ActivateFormOnClick
        {
            get { return _activateFormOnClick; }
            set { _activateFormOnClick = value; }
        }

        public bool SuppressFocusedControlInputValidation { get; set; }

        internal override bool _SuppressFocusedControlValidationInNavigation
        {
            get { return SuppressFocusedControlInputValidation; }
        }

        public ColorScheme HyperLinkMouseEnterColorScheme
        {
            get { return _hyperLinkMouseEnter.Value; }
            set { _hyperLinkMouseEnter.Value = value; }
        }
        public event BindingEventHandler<ColorSchemeBindingEventArgs> BindHyperLinkPressedColorScheme
        {
            add { _binding.Add("HyperLinkPressedColorScheme", () => HyperLinkPressedColorScheme, x => HyperLinkPressedColorScheme = x, value); }
            remove { _binding.Remove("HyperLinkPressedColorScheme", value); }
        }
        public event BindingEventHandler<ColorSchemeBindingEventArgs> BindHyperLinkColorScheme
        {
            add { _binding.Add("HyperLinkColorScheme", () => HyperLinkColorScheme, x => HyperLinkColorScheme = x, value); }
            remove { _binding.Remove("HyperLinkColorScheme", value); }
        }
        public event BindingEventHandler<ColorSchemeBindingEventArgs> BindHyperLinkMouseEnterColorScheme
        {
            add { _binding.Add("HyperLinkMouseEnterColorScheme", () => HyperLinkMouseEnterColorScheme, x => HyperLinkMouseEnterColorScheme = x, value); }
            remove { _binding.Remove("HyperLinkMouseEnterColorScheme", value); }
        }

        public ColorScheme HyperLinkPressedColorScheme
        {
            get { return _hyperLinkPressed.Value; }
            set { _hyperLinkPressed.Value = value; }
        }
        public ColorScheme HyperLinkColorScheme
        {
            get { return _hyperLink.Value; }
            set { _hyperLink.Value = value; }
        }

        public bool RaiseClickBeforeFocusChange { get; set; }

        internal void AssertButtonIsFocused()
        {
            _button.Focused.ShouldBe(true);
        }

        internal override Func<char, bool> _GetCheckMnemonic()
        {
            var text = _currentTextForTesting;
            var imageLocation = _newImageLocation;
            return c => CheckMnemonic(c, text, imageLocation);
        }

        internal override void _HandleMnemonic()
        {
            UserClicked();
        }

        static bool CheckMnemonic(char c, string text, string imageLocation)
        {
            return (Control.IsMnemonic(c, text) || Control.IsMnemonic(c, imageLocation));
        }

        internal override ControlLayer _GetLayer()
        {
            return NormalControlLayer.Instance;
        }

        internal Control GetWFButtonForTesting()
        {
            return _button;
        }

        internal static void AddActions(Action<Command, Action<ColumnControl>> addAction)
        {
            addAction(Command.ButtonClick, control => control.VisitButton(button => button.UserClicked()));
        }

        internal override void _EnableControlCommands()
        {
            _EnableCommand(Command.ButtonClick, true);
        }

        internal override void _VisitButton(Action<Button> doOnButton)
        {
            doOnButton(this);
        }

        internal override bool _AllowedToCauseExpandOfOtherControls()
        {
            return true;
        }

        protected override Size ToleratedContainerOverflow
        {
            get
            {
                return Style == ButtonStyle.Normal && Application.RenderWithVisualStyles ? new Size(1, 1) :
                    base.ToleratedContainerOverflow;
            }
        }

        internal override bool HandlesMouseDoubleClickFocusing()
        {
            return true;
        }

        internal override void YouHaveDataAndRemoveDisplayedDataFromYourControl()
        {
            if (Style != ButtonStyle.ImageAndText)
                new myDataDisplayer(this).SetDataText("", false);
            new myImageUser(this, delegate { }).SetImagePath("");
            _dataMonitor.Reset();
            _everGotData = true;
        }

        public bool AllowFocusWithoutBoundColumn { get; set; }

        interface HyperlinkVisitedState
        {
            bool IsVisited();
            void Clicked();
        }

        HyperlinkVisitedState _hyperlinkVisitedState = new HyperlinkVisitedStateOutsideGrid();

        class HyperlinkVisitedStateOutsideGrid : HyperlinkVisitedState
        {
            bool _visited;

            public bool IsVisited()
            {
                return _visited;
            }

            public void Clicked()
            {
                _visited = true;
            }
        }

        class HyperlinkVisitedStateInGrid : HyperlinkVisitedState
        {
            Button _parent;
            HashSet<DataProviderRow> _visitedInRows = new HashSet<DataProviderRow>();

            public HyperlinkVisitedStateInGrid(Button parent)
            {
                _parent = parent;
            }

            public bool IsVisited()
            {
                var result = false;
                _parent._actionsForControls.SendCurrentRowTo(
                    row =>
                    {
                        if (_visitedInRows.Contains(row))
                            result = true;
                    });
                return result;
            }

            public void Clicked()
            {
                _parent._actionsForControls.SendCurrentRowTo(
                    row =>
                    {
                        if (!_visitedInRows.Contains(row))
                            _visitedInRows.Add(row);
                    });
            }
        }

        internal void AssertHyperLinkVisited(bool b)
        {
            _hyperlinkVisited.ShouldBe(b);
        }

        bool _hyperLinkUnderline = true;
        [Browsable(false)]
        public bool HyperLinkUnderline
        {
            get { return _hyperLinkUnderline; }
            set { _hyperLinkUnderline = value; }
        }

        [Browsable(false)]
        public bool HyperLinkAllowClickOnTextOnly { get; set; }

        Func<Point, bool> _checkHyperLinkClickAllowedAtThisPoint = p => true;
    }
}

namespace WizardOfOz.Witch.UI
{
    interface ActionsForControls
    {
        void AutoSkipToNextControl(char lastChar);
        void SetNoActiveControl();

        void NotifyActiveControlChanged(InputControlBase activeControlBase, Action enableRelevantCommands);
        void EnableCommand(Command cmd, bool enable);
        SelectedRowsData GetSelectedRowsData();
        SelectedRows GetSelectedRows();
        void RowWasChanged();

        void HandleCommand(Command command, object[] args, ControlBase sender, Action<CommandHandling> handle);

        void HandleMouseDownOnControl(GoToControl goToControl, ControlBase controlBase,
                                      System.Windows.Forms.Control controlClicked,
                                      bool leftButtonWasUsed, MouseButtons originalMouseButtons, Action sendMouseDown,
                                      Action sendMouseUp);

        void OnMouseWheel(MouseEventArgs args);
        void RequestFocusedControlChange(Action focus);
        void SetHoveredControl(ControlBase controlBase);
        void ControlDisabled(ControlBase controlBase);
        bool IsExpandable(IControl control);
        void ControlEditingEndedWithoutLeave();
        void RunActionWhichMayCauseAFocusChange(Action<FocusForm> action, ControlBase requestingControl, bool actionNotCausedByUserInteraction);
        bool IsHovered(ControlBase control);
        void CommitEditingOfFocusedControl();
        void ClearBeforeControlClickCommand();

        void DoOnUIThread(Action action);
        void DoOnNonUIThread(Action action);
        FormForExpandingTextBox GetFormForExpandedTextBox();
        InputControlBase GetPreviousControlWithSameData(InputControlBase controlBase, ColumnBase columnBase);
        InputControlBase GetNextControlWithSameData(InputControlBase controlBase, ColumnBase columnBase);
        void Enqueue(Action action);
        void GridResized(Action populateGrid);
        bool FocusIsAllowedForAllControls();
        void InnerTextBoxClicked();
        void SendCurrentRowTo(Action<DataProviderRow> action);
        bool IsFormInFocus();
        void BeginInvoke(Action action);
        void RunInFlowContext(Action action, FlowActionVisitor flowActionVisitor);
        void ReloadSubFormInActiveTask(SubForm subForm);
        void EnqueueAsFirst(Action action);
        void ControlTabIndexChanged();
        void GridColumnsOrderChanged();
        void DoWhileCurrentHandledKeyIs(string key, Action action);
        bool LoadingSubForms();
        bool InitialFormSizeComputed();
    }

    delegate void DoWhenFormIsFocused(BringFocusToControl bringFocusToControl);

    delegate void BringFocusToControl(Action runIfSucceeded);

    class NullActionsForControls : ActionsForControls
    {
        public void AutoSkipToNextControl(char lastChar)
        {
        }

        public void SetNoActiveControl()
        {

        }

        public void NotifyActiveControlChanged(InputControlBase activeControlBase, Action enableRelevantCommands)
        {
        }

        public void EnableCommand(Command cmd, bool enable)
        {
        }

        public void HandleCommand(Command command, object[] args, ControlBase sender, Action<CommandHandling> handle)
        {
        }

        public void HandleMouseDownOnControl(GoToControl goToControl, ControlBase controlBase, System.Windows.Forms.Control controlClicked, bool leftButtonWasUsed, MouseButtons originalMouseButtons, Action sendMouseDown, Action sendMouseUp)
        {
        }

        public void OnMouseWheel(MouseEventArgs args)
        {
        }

        public void RequestFocusedControlChange(Action focus)
        {
        }

        public void SetHoveredControl(ControlBase controlBase)
        {
        }

        public void ControlDisabled(ControlBase controlBase)
        {
        }

        public bool IsExpandable(IControl control)
        {
            return false;
        }

        public void ControlEditingEndedWithoutLeave()
        {
        }

        public void RunActionWhichMayCauseAFocusChange(Action<FocusForm> action, ControlBase requestingControl, bool actionNotCausedByUserInteraction)
        {
        }

        public bool IsHovered(ControlBase control)
        {
            return false;
        }

        public void CommitEditingOfFocusedControl()
        {
        }

        public void ClearBeforeControlClickCommand()
        {

        }

        public SelectedRowsData GetSelectedRowsData()
        {
            return DummySelectedRowsData.Instance;
        }

        public SelectedRows GetSelectedRows()
        {
            return DummySelectedRowsData.Instance;
        }

        public void RowWasChanged()
        {
        }

        public void DoOnUIThread(Action action)
        {
            action();
        }

        public void DoOnNonUIThread(Action action)
        {
            action();
        }

        public FormForExpandingTextBox GetFormForExpandedTextBox()
        {
            return new DummyFormForExpandingTextBox();
        }

        public InputControlBase GetPreviousControlWithSameData(InputControlBase controlBase, ColumnBase columnBase)
        {
            return null;
        }

        public InputControlBase GetNextControlWithSameData(InputControlBase controlBase, ColumnBase columnBase)
        {
            return null;
        }

        public void Enqueue(Action action)
        {
            action();
        }

        public void GridResized(Action populateGrid)
        {
            populateGrid();
        }

        public bool FocusIsAllowedForAllControls()
        {
            return false;
        }

        public void InnerTextBoxClicked()
        {
        }

        public void SendCurrentRowTo(Action<DataProviderRow> action)
        {
        }

        public bool IsFormInFocus()
        {
            return false;
        }

        public void BeginInvoke(Action action)
        {
            action();
        }

        public void RunInFlowContext(Action action, FlowActionVisitor flowActionVisitor)
        {
            action();
        }

        public void ReloadSubFormInActiveTask(SubForm subForm)
        {
        }

        public void EnqueueAsFirst(Action action)
        {
            action();
        }

        public void ControlTabIndexChanged()
        {
        }

        public void GridColumnsOrderChanged()
        {
        }

        public void DoWhileCurrentHandledKeyIs(string key, Action action)
        {
            action();
        }

        public bool LoadingSubForms()
        {
            return false;
        }

        public bool InitialFormSizeComputed()
        {
            return false ;
        }
    }

}
