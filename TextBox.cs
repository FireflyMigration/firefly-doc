using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Testing;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.Designer;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;
using Control = System.Windows.Forms.Control;
using Font = Firefly.Box.UI.GDI.Font;
using Firefly.Box.Data;

namespace Firefly.Box.UI
{
    /// <summary>
    /// Represents a standard windows TextBox
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]
    [System.ComponentModel.DefaultEvent("Change")]
    [ToolboxBitmap(typeof(System.Windows.Forms.TextBox))]
#if NET6_0_OR_GREATER
    [System.ComponentModel.Designer(nameof(TextBox.TextBoxDesigner))]
#else
    [System.ComponentModel.Designer(typeof(TextBox.TextBoxDesigner))]
#endif
    public class TextBox : InputControlBase, Mask.MaskHelper
    {
        class TextBoxDesigner : TextFormatAndDataDesigner
        {
            public override void InitializeNewComponent(System.Collections.IDictionary defaultValues)
            {
                base.InitializeNewComponent(defaultValues);
                SetDefaultValue("Text", string.Empty);
            }
        }
        internal override void __TextJustChanged()
        {
            _DoUnlessInGridPaintingState(
                () =>
                {
                    if (_isActiveControl && OverrideEditedValueOnColumnChange)
                    {
                        var toWhat = _currentText();
                        if (toWhat != Text)
                            SetText(toWhat);
                    }
                });
        }
        class myWinFormsControl : WinformsControl
        {
            TextBox _parent;

            public myWinFormsControl(TextBox parent)
            {
                _parent = parent;
            }

            public void Apply(WinformsControlAction action)
            {
                _parent._textBox.Apply(action);
            }

            public void SetMultiline(bool value)
            {
                _parent._textBox.SetMultiline(value);
            }

            public bool ColorsAsOuterControl
            {
                get { return true; }
            }
        }

        DataDisplayer _dataDisplayer;
        internal void setDataDisplayer(DataDisplayer d)
        {
            _dataDisplayer = d;
            _format = new Property<string>(
                delegate
                {
                    if (!_IsPrinting())
                        _dataPresenter.DisplayOn(_dataDisplayer);
                }, "");
            _dataPresenter = new WizardOfOz.Witch.Types.DataPresenter(
                delegate
                {
                    if (_hasEvaluatedFormat && _format.Value == "")
                        return " ";
                    return _format.Value;
                }, _dataDisplayer);
        }

        class myTextBox : System.Windows.Forms.TextBox, WFTextEditingControl
        {
            TextBox _parent;

            public bool TextChangedFlag { get; internal set; }

            protected override void OnTextChanged(EventArgs e)
            {
                base.OnTextChanged(e);
                TextChangedFlag = true;
            }

            public myTextBox(TextBox parent)
            {
                _parent = parent;
                base.SetStyle(System.Windows.Forms.ControlStyles.SupportsTransparentBackColor, true);
            }

            protected override void OnKeyPress(KeyPressEventArgs e)
            {
                _parent.OnKeyPress(e);
                if (e.Handled)
                    return;
                base.OnKeyPress(e);
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x302) // WM_PASTE
                {
                    if (Clipboard.ContainsText())
                        Paste(_parent.TranslatePaste(Clipboard.GetText()));
                    return;
                }
                base.WndProc(ref m);
            }

            internal void UserTypedForTesting(char c)
            {
                Context.Current.UICommands.Flush(false);
                var x = new System.Windows.Forms.KeyPressEventArgs(c);
                OnKeyPress(x);
                if (!char.IsControl(c) && !x.Handled)
                    base.Paste(c.ToString());
            }

            public void SendKey(Keys key, bool ctrlKey, bool shiftKey)
            {
                TextBox.SendKey(Handle, key, ctrlKey, shiftKey,
                    m =>
                    {
                        if (key == Keys.Return)
                        {
                            m.Msg = 0x102;
                            m.LParam = new IntPtr(0x001C0000);
                        }
                        DefWndProc(ref m);
                    });
            }
        }

        public TextBox()
        {
            _maskForBrowseString = new Mask(new Mask.Builder(this));
            _expandedTextBox = () =>
            {
                var x = new myTextBox(this);
                _expandedTextBox = () => x;
                return x;
            };
            setDataDisplayer(WrapDataDisplayer(new myDataDisplayer(this)));

            _textBox = new DummyInnerTextBox(this);
            _formatBinding = new Binding(this);

            AddInnerControl(new myWinFormsControl(this));


            InitTextBox();
            InitScrollBars();

            _textBox.Visible = false;

            AddKeyListener(Keys.Up, () => IsMultiline && (!AllowLeaveUsingArrowsKeysInMultiline || !(_expanded ? IsCaretInFirstTextLine(_expandedTextBox()) : _textBox.IsCaretInFirstTextLine())));
            AddKeyListener(Keys.Down, () => IsMultiline && (!AllowLeaveUsingArrowsKeysInMultiline || !(_expanded ? IsCaretInLastTextLine(_expandedTextBox()) : _textBox.IsCaretInLastTextLine())));
            AddKeyListener(Keys.PageUp, () => IsMultiline && !AllowLeaveUsingPageKeysInMultiline);
            AddKeyListener(Keys.PageDown, () => IsMultiline && !AllowLeaveUsingPageKeysInMultiline);
            AddKeyListener(Keys.Control | Keys.Home, () => IsMultiline);
            AddKeyListener(Keys.Control | Keys.End, () => IsMultiline);
            AddKeyListener(Keys.Control | Keys.Up, () => IsMultiline);
            AddKeyListener(Keys.Control | Keys.Down, () => IsMultiline);
            AddKeyListener(Keys.Control | Keys.PageUp, () => IsMultiline);
            AddKeyListener(Keys.Control | Keys.PageDown, () => IsMultiline);
            AddKeyListener(Keys.Shift | Keys.Home, () => IsMultiline);
            AddKeyListener(Keys.Shift | Keys.End, () => IsMultiline);
            AddKeyListener(Keys.Shift | Keys.Up, () => IsMultiline);
            AddKeyListener(Keys.Shift | Keys.Down, () => IsMultiline);
            AddKeyListener(Keys.Shift | Keys.PageUp, () => IsMultiline);
            AddKeyListener(Keys.Shift | Keys.PageDown, () => IsMultiline);
            AddKeyListener(Keys.Delete, () => Multiline);
            AddKeyListener(Keys.Enter, () => AcceptsReturn && Multiline || Multiline && !AllowLeaveUsingEnterKeysInMultiline);
            AddKeyListener(Keys.Back);
            Text = "";
            UseDataFormatInAutoSkip = true;

            _focusedBackColor = new Property<Color>(delegate (Color value) { _ColorsChanged(); }, () => Color.Empty);
            _focusedForeColor = new Property<Color>(delegate (Color value) { _ColorsChanged(); }, () => Color.Empty);
            _focusedColorScheme = UI.ColorScheme.Create(_focusedForeColor, _focusedBackColor, "FocusedForeColor", "FocusedBackColor", "FocusedColorScheme");

            _placeholderForeColor = new Property<Color>(delegate (Color value) { _ColorsChanged(); }, () => SystemColors.GrayText);
            _placeholderColorScheme = UI.ColorScheme.Create(_focusedForeColor, null, "PlaceholderForeColor", "", "PlaceholderColorScheme");

            _disabledBackColor = new Property<Color>(delegate (Color value) { _ColorsChanged(); }, () => Color.Empty);
            _disabledForeColor = new Property<Color>(delegate (Color value) { _ColorsChanged(); }, () => Color.Empty);
            _disabledColorScheme = UI.ColorScheme.Create(_disabledForeColor, _disabledBackColor, "DisabledForeColor", "DisabledBackColor", "DisabledColorScheme");
        }

        bool IsMultiline
        {
            get { return Multiline || _expanded; }
        }

        static bool IsCaretInFirstTextLine(System.Windows.Forms.TextBox tb)
        {
            return tb.GetLineFromCharIndex(tb.SelectionStart + tb.SelectionLength) == 0;
        }

        static bool IsCaretInLastTextLine(System.Windows.Forms.TextBox tb)
        {
            return tb.GetLineFromCharIndex(tb.SelectionStart + tb.SelectionLength) >= tb.GetLineFromCharIndex(tb.Text.Length - 1);
        }

        bool _ignoreMask;
        protected bool IgnoreInputMask
        {
            get { return _ignoreMask; }
            set
            {
                _ignoreMask = value;
                _textBox.SetIgnoreMask(value);
            }
        }

        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        [System.ComponentModel.Browsable(true)]
        //[System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Visible)]
        [Editor(typeof(System.ComponentModel.Design.MultilineStringEditor), typeof(UITypeEditor))]
        public override string Text
        {
            get
            {
                var result = _GetTextPropertyValue();
                if (_expanded)
                    _InvokeUIPlatformCommand(() => result = _expandedTextBox().Text);
                else if (_innerTextBoxVisible)
                    _DoUnlessInGridPaintingState(() => result = _textBox.Text);
                result = TrimEndOfTextForDisplay(result);
                return result;

            }
            set
            {
                _emptyValue = false;
                _textSetFromData = false;
                base.Text = value;
                if (_innerTextBoxVisible)
                    setInnerText();
                if (_isActiveControl)
                    _valueWasChanged = true;
            }
        }


        internal override void _ClickedOnGrid(Action doNotSendMouseMessage)
        {
            if (_expandButtonState.DoNotSendMouseMessageWhenClickedOnGrid())
            {
                doNotSendMouseMessage();
                _InvokeUIPlatformCommand(
                    () =>
                    {
                        var p = new Point(MousePosition.X, MousePosition.Y);
                        p = PointToClient(p);
                        p = OffsetByDeferredLocation(p);
                        _textBox.InitializeDrag(new MouseEventArgs(MouseButtons, 1, p.X, p.Y, 0), true);
                    });
            }
        }

        internal override string _GetTextPropertyValue()
        {
            var x = base._GetTextPropertyValue();
            if ((Data == null || Data == ControlData.Null) && !DesignMode && string.IsNullOrEmpty(x))
                x = Format;

            if (_numberValueSet)
                return x.Trim();
            return x;
        }

        [System.Reflection.Obfuscation(Exclude = true)]
        bool ShouldSerializeText()
        {
            return _GetTextPropertyValue() != string.Empty;
        }

        bool ApplyColorsToInnerTextBox()
        {
            return _style.Value == ControlStyle.Standard && !FixedBackColorInNonFlatStyles || _GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode();
        }

        bool _fixedColorsWhenEditing = true;

        [Browsable(false)]
        [DefaultValue(true)]
        public bool FixedColorsWhenEditing
        {
            get { return _fixedColorsWhenEditing; }
            set { _fixedColorsWhenEditing = value; }
        }


        [Browsable(false)]
        [DefaultValue(false)]
        public bool UseBlackForTransparentFocusBackColor { get; set; }


        Color _GetBackgroundColorForTextBox(Color value)
        {
            var c = GetFocusedBackColor(_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode());
            if (c != Color.Empty) return c;
            if (FocusedBackColor != Color.Empty) return FocusedBackColor;
            if (_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode())
            {
                if (UseDefaultColors())
                    if (UseBlackForTransparentFocusBackColor)
                        c = Color.Black;
                    else
                        c = SystemColors.Control;
                else if (value == Color.Transparent && _fixedColorsWhenEditing)
                    c = ColorScheme != null ? ColorScheme.GetBackColorIgnoreTransparentBackground() : SystemColors.Control;
                else
                    c = value;
            }
            else if (!_fixedColorsWhenEditing)
            {
                c = _GetBackColor(true);
                if (c == Color.Transparent && UseBlackForTransparentFocusBackColor)
                    c = Color.Black;

            }
            else
                c = SystemColors.Window;
            return c;
        }

        protected virtual Color GetFocusedBackColor(bool readOnly)
        {
            return Color.Empty;
        }

        Color GetForeGroundColorForTextBox(Color value)
        {
            if (FocusedForeColor != Color.Empty) return FocusedForeColor;
            Color c;
            if (_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode())
            {
                if (UseDefaultColors())
                    if (UseBlackForTransparentFocusBackColor)
                    {
                        c = value;
                    }
                    else
                        c = SystemColors.ControlText;
                else
                    c = value;
            }
            else if (!_fixedColorsWhenEditing)
                c = _GetForeColor(true);
            else
                c = SystemColors.ControlText;
            return c;
        }

        bool UseDefaultColors()
        {
            return GetBackColorForInnerControls() == Color.Transparent && ColorScheme != null && ColorScheme.GetBackColorIgnoreTransparentBackground() == Color.Transparent;
        }

        internal override Color GetBackColorForInnerControls()
        {
            Color color = BackColor;
            _changeBackColor(x => color = x);
            return color;
        }
        internal override Color GetForeColorForInnerControls()
        {
            Color color = ForeColor;
            _changeForeColor(x => color = x);
            return color;
        }

        internal override void InternalForceRecalculationAndUpdateYourState()
        {
            _formatBinding.Apply();
            base.InternalForceRecalculationAndUpdateYourState();
            _dataPresenter.ForceRecalculationAndUpdate();
        }

        internal override void InternalYouAreBeingPrinted()
        {
            _dataPresenter.DisableAutoDisplayOn();
        }

        internal override void InternalForceDisplayData()
        {
            _dataPresenter.DisplayOn(_dataDisplayer);
        }

        internal override void _EndEditing(bool delayValueChange)
        {
            HideExpandedTextBox();
            try
            {
                if (_valueWasChanged)
                {
                    _valueWasChanged = false;
                    var inputValue = _GetInputValue();
                    try
                    {
                        _dataPresenter.SetYourValue(inputValue, Multiline, delayValueChange);
                    }
                    catch (InvalidInputException)
                    {
                        if (this.InvalidInput != null)
                            this.InvalidInput(inputValue);

                        _dataPresenter.DisplayOn(_dataDisplayer);
                        _InvokeUIPlatformCommand(setInnerText);
                        throw;
                    }
                }
            }
            finally
            {
                _suspendManager.AddCommandForResume(SetTextSelection, () => !IsDisposed, true);
            }
        }

        internal override void InternalVirtualOnDragDrop(DragEventArgs drgevent)
        {
            if (drgevent.Data.GetDataPresent(DataFormats.Text))
                Paste((string)drgevent.Data.GetData(DataFormats.Text));
            if (drgevent.Data.GetDataPresent(DataFormats.FileDrop))
                Paste(string.Join(FilesSeparator, (string[])drgevent.Data.GetData(DataFormats.FileDrop)));
        }

        public virtual string FilesSeparator
        {
            get { return FilesSeperator; }
        }
        [Obsolete("Had spelling mistake, use FilesSeparator instead")]
        public virtual string FilesSeperator
        {
            get { return "|"; }
        }


        internal DataPresenter _dataPresenter;

        internal override void _ActivateBeforeFocus()
        {
            setInnerText();
            _textBox.Visible = true;
            _innerTextBoxVisible = true;

            RefreshExpandButtonState();
            ParentPerformLayout();

            SetTextSelection();
        }
        internal override void _Focus()
        {
            ResetInputLanguage();
            _textBox.Focus();
        }

        void ParentPerformLayout()
        {
            if (Parent != null)
                Parent.PerformLayout(this, UI.ZOrder.CausesZOrderChange);
        }

        void ResetInputLanguage()
        {
            if (_inputLanguageByRightToLeft && Application.CurrentInputLanguage.Culture.TextInfo.IsRightToLeft != GetRightToLeft())
                Application.CurrentInputLanguage = GetRightToLeft() ? InputLanguage.FromCulture(_hebrew) : InputLanguage.FromCulture(_notHebrew);
        }

        internal override void _Enter()
        {
            base._Enter();
            ResetLocateString();
        }
        internal override void _Leave()
        {
            base._Leave();
            ResetLocateString();
        }

        void ResetLocateString()
        {
            if (!_suspendLocateStringReset)
            {
                _maskForBrowseString.ResetTo("");
                _maskForBrowseString.SelectData((s, l) => _selectionStartForBrowseString = s);
            }
        }

        void setInnerText()
        {
            SetInnerTextBoxText(!_hasConstant && _numberValueSet && (_trimReadOnlyNumberData || !_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode()) ? _text.Value.Trim() : _text.Value);
        }

        Property<string> _format;
        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        public virtual string Format
        {
            get { return _format.Value; }
            set
            {
                var _setFormat = value == null ? null : value.TrimEnd(' ');
                _format.Value = _setFormat;
            }
        }

        internal override int _GetPreferedWidth(AdvancedPrinter p)
        {
            return GetTextDrawerForMeasurements().MeasureString(p, int.MaxValue).Width;
        }

        ControlData _data = ControlData.Null;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ControlData Data
        {
            set
            {
                SetData(value);
                _data = value ?? ControlData.Null;
                _dataPresenter.Data = _data;

                RefreshExpandButtonState();
                DoInvalidate();
            }
            get
            {
                return _data;
            }

        }
        internal void ActiveForUI()
        {
            _textBox = _textBox.ActivateForUI();
        }

        internal override void _ActivateUI()
        {
            base._ActivateUI();
            RefreshExpandButtonState();
        }

        internal override void _BindProperties(WizardOfOz.Witch.UI.PropertyBinder binder)
        {
            ActiveForUI();
            _dataPresenter.Bind(binder);
            _formatBinding.Bind(binder);
            base._BindProperties(binder);
        }

        internal override void _EvaluateFormat()
        {
            _formatBinding.Apply();
        }

        internal override void RefreshData()
        {
            _dataPresenter.ForceRecalculationAndUpdate();
        }

        bool _rightToLeftByFormat = false;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public bool RightToLeftByFormat
        {
            get { return _rightToLeftByFormat; }
            set { _rightToLeftByFormat = value; }
        }
        protected virtual string TranslateData(string text)
        {
            return text;
        }
        protected virtual string TranslateUserInput(string text)
        {
            return text;
        }
        bool _emptyValue = false;
        bool _numberValueSet = false;
        protected bool IsNumericValue()
        {
            return _numberValueSet;
        }
        class myDataDisplayer : WizardOfOz.Witch.Types.DataDisplayer
        {
            TextBox _parent;

            public myDataDisplayer(TextBox parent)
            {
                _parent = parent;

            }

            public void SetRight2Left(bool value)
            {
                if (_parent._rightToLeftByFormat)
                    _parent._rightToLeft.Value = value ? System.Windows.Forms.RightToLeft.Yes : System.Windows.Forms.RightToLeft.No;
            }

            public void SetDataText(string data, bool autoSkip)
            {
                _parent._emptyValue = false;
                _parent._autoSkip = autoSkip;
                _parent._textSetFromData = true;
                _parent._text.Value = _parent.TranslateData(data.TrimEnd(' '));
                _parent._numberValueSet = false;
            }

            public void SetNumberText(string data, bool autoSkip, bool emptyValue)
            {
                _parent._autoSkip = autoSkip;
                _parent._textSetFromData = true;
                _parent._text.Value = _parent.TranslateData(data);
                _parent._emptyValue = emptyValue;
                _parent._numberValueSet = true;

            }


            public void SetMaskProvider(MaskProvider provider)
            {
                _parent._DoUnlessInGridPaintingState(
                    () =>
                    {
                        if (_parent._maskProvider == provider) return;
                        _parent._maskProvider = provider;
                        _parent._textBox.SetMaskProvider(provider);
                        if (_parent._selectionStartForBrowseString == 0)
                        {
                            var builder = new Mask.Builder(_parent);
                            if (provider != null)
                                provider.ProvideMaskTo(builder);
                            _parent._hasConstant = builder.HasConstant;

                            var m = new Mask(builder);
                            _parent._maskForBrowseString = m.Complex ? m : new Mask(new Mask.Builder(_parent));
                        }
                    });
            }

            public void SetImeMode(ImeMode imeMode)
            {
                _parent.ImeMode = imeMode;
            }
        }

        [Doc.AutoSize]
        public void ResizeToFit(int maxNumOfChars)
        {
            Size = MeasureString(maxNumOfChars);
        }
        public event BindingEventHandler<ColorSchemeBindingEventArgs> BindFocusedColorScheme
        {
            add { _binding.Add("FocusedColorScheme", () => FocusedColorScheme, x => FocusedColorScheme = x, value); }
            remove { _binding.Remove("FocusedColorScheme", value); }
        }
        Binding _formatBinding;

        public event BindingEventHandler<StringBindingEventArgs> BindFormat
        {
            add
            {
                _formatBinding.Add("Format", () => Format, SetEvaluatedFormat, value, false);
            }
            remove { _formatBinding.Remove("Format", value); }
        }
        public event BindingEventHandler<ImeModeBindingEventArgs> BindImeMode
        {
            add
            {
                _binding.Add("ImeMode", () => ImeMode, y => ImeMode = y, value);
            }
            remove { _binding.Remove("ImeMode", value); }
        }

        void SetEvaluatedFormat(string obj)
        {
            /*     var x = obj == null ? null : obj.TrimEnd(' ');
                 if (x != null && x.Length == 0 && Data != null && Data.Column != null)
                     _format.Value = _setFormat;
                 else*/
            _hasEvaluatedFormat = true;
            Format = obj;
            if (RightToLeftByFormat&&Data.Column is TextColumn)
            {
                var right = Format.Contains("H");
                switch (Alignment)
                {
                    case ContentAlignment.TopLeft:
                    case ContentAlignment.TopCenter:
                    case ContentAlignment.TopRight:
                        Alignment = right ? ContentAlignment.TopRight : ContentAlignment.TopLeft;
                        break;
                    case ContentAlignment.MiddleLeft:
                    case ContentAlignment.MiddleCenter:
                    case ContentAlignment.MiddleRight:
                        Alignment = right ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft;
                        break;
                    case ContentAlignment.BottomLeft:
                    case ContentAlignment.BottomCenter:
                    case ContentAlignment.BottomRight:
                        Alignment = right ? ContentAlignment.BottomRight : ContentAlignment.BottomLeft;
                        break;
                    default:
                        break;
                }

            }

        }
        bool _hasEvaluatedFormat = false;
        bool _autoSkip = false;
        internal void ShouldBeAutoSkip(bool expected)
        {
            Should.Equal(expected, _autoSkip);
        }
        internal override void UpdateAfterTextChanged()
        {
            if (!_valueWasChanged)
                base.UpdateAfterTextChanged();
        }

        internal override void AddProperties(PropertiesCollector collector)
        {
            base.AddProperties(collector);
            collector.AddProperties(_acceptsReturn, _allowHorizontalScroll, _allowVerticalScroll, _password, _showScrollBar, _wordWrap, _focusedBackColor, _focusedForeColor, _placeholderText, _placeholderForeColor);
        }


        internal override void VisitTextBox(DoOnTextBox doOnTextBox)
        {
            if (_expanded) doOnTextBox(_expandedTextBox());
            else _textBox.VisitTextBox(doOnTextBox);
        }

        internal override bool HandleMouseDownAndReturnTrueToCancelMouseMessage(BringFocusToControl bringFocusToControl, Control clickedControl, Point location)
        {
            if (_expanded && clickedControl != _expandedTextBox()) HideExpandedTextBox();
            if (location != Point.Empty && _textBox.AreYou(clickedControl)) _actionsForControls.InnerTextBoxClicked();
            return base.HandleMouseDownAndReturnTrueToCancelMouseMessage(bringFocusToControl, clickedControl, location);
        }

        internal override bool IsTextBox()
        {
            return true;
        }

        internal override void _UndoEditing()
        {
            _valueWasChanged = false;
            InternalForceRecalculationAndUpdateYourState();
            _InvokeUIPlatformCommand(setInnerText);
            _suspendManager.AddCommandForResume(SetTextSelection);

            base._UndoEditing();
        }



        internal static Size _defaultSize;

        static TextBox()
        {
            using (System.Windows.Forms.TextBox tb = new System.Windows.Forms.TextBox())
            {
                _defaultSize = tb.Size;
            }
        }

        protected override System.Drawing.Size DefaultSize
        {
            get
            {
                return _defaultSize;
            }
        }


        internal override ControlStyle _GetDefaultControlStyle()
        {
            return ControlStyle.Standard;
        }

        internal override Color _GetDefaultBackColor()
        {
            return System.Drawing.SystemColors.Window;
        }
        internal override Color _GetDefaultForeColor()
        {
            return System.Drawing.SystemColors.WindowText;
        }
        #region Expand
        bool _expanded = false;
        FormForExpandingTextBox _formForExpand = new DummyFormForExpandingTextBox();

        void HideExpandedTextBox()
        {
            if (_expanded)
            {
                _InvokeUIPlatformCommand(
                    () =>
                    {
                        Action selection = () => _textBox.Select(0, 0);
                        if (!_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode())
                        {
                            SetInnerTextBoxText(_expandedTextBox().Text);
                            if (_expandedTextBox().TextChangedFlag)
                                _valueWasChanged = true;
                            var ss = _expandedTextBox().SelectionStart;
                            var sl = _expandedTextBox().SelectionLength;
                            selection = () => _textBox.Select(ss, sl);
                        }
                        _formForExpand.HidePanel();
                        _expanded = false;
                        selection();
                        _NotifyUIObserver(() => _NotifyContainerIAmTheActiveControl());
                        _textBox.Focus();
                    });
            }
        }

        internal bool IsExpandedForTesting()
        {
            return _expanded;
        }


        Func<myTextBox> _expandedTextBox;
        internal override void ToggleExpand()
        {
            ToggleExpand(KeepSelectionWhenOpeningExpandedTextBox);
        }

        void ToggleExpand(bool keepSelection)
        {
            if (ExpandedTextBoxContainer != null)
                ToggleExpand(new ExpandedTextBoxContainerFormForExpand(this), keepSelection);
            else
                ToggleExpand(_actionsForControls.GetFormForExpandedTextBox(), keepSelection);
        }

        void ToggleExpand(FormForExpandingTextBox formForExpandingTextBox, bool keepSelection)
        {
            _formForExpand = formForExpandingTextBox;

            if (_expanded)
            {
                HideExpandedTextBox();
            }
            else
            {
                _expandedTextBox().Font = Font;
                _expandedTextBox().Text = _textBox.Text;
                _textBox.ToggleExpand(
                    x =>
                    {
                        var s = MeasureString(Math.Min((int)(Math.Min(x.Mask.MaxLength, 60) * 1.1 + 1), 60));
                        var rect = new Rectangle(Left, Bottom, Math.Min(s.Width + 1, 600),
                                                 Math.Min(s.Height * ((x.Mask.MaxLength / 60) + 1), 175));

                        if ((GetRightToLeft() && x.TextAlign == HorizontalAlignment.Left) ||
                            !GetRightToLeft() && x.TextAlign == HorizontalAlignment.Right)
                            rect.Offset(-(rect.Width - Width), 0);

                        System.Windows.Forms.Control c = this.Parent;
                        var r = new Rectangle();
                        while (c != null && c != this.FindForm())
                        {
                            r.Offset(c.Location);
                            rect.Offset(c.Location);
                            c = c.Parent;
                        }

                        _expandedTextBox().Location = new Point(0, 0);

                        _expandedTextBox().ReadOnly = x.ReadOnly;
                        _expandedTextBox().ImeMode = x.ImeMode;
                        _expandedTextBox().Multiline = true;
                        _expandedTextBox().AcceptsReturn = false;
                        _expandedTextBox().AcceptsTab = false;
                        _expandedTextBox().MaxLength = x.Mask.MaxLength;
                        _expandedTextBox().TextAlign = x.TextAlign;
                        _expandedTextBox().RightToLeft = x.RightToLeft;
                        _expandedTextBox().BackColor = _GetBackgroundColorForTextBox(BackColor);
                        _expandedTextBox().ForeColor = GetForeGroundColorForTextBox(ForeColor);
                        _expandedTextBox().TextChangedFlag = false;
                        if (rect.Width > c.ClientSize.Width)
                        {
                            rect.Width = c.ClientSize.Width;
                            rect.X = 0;
                        }
                        if (rect.Height > c.ClientSize.Height)
                        {
                            rect.Height = c.ClientSize.Height;
                            rect.Y = 0;
                        }
                        if (rect.Left < 0)
                            rect.X = 0;
                        if (rect.Top < 0)
                            rect.Y = 0;
                        if (rect.Right > c.ClientSize.Width)
                            rect.Offset(c.ClientSize.Width - rect.Right, 0);
                        if (rect.Bottom > c.ClientSize.Height)
                            rect.Offset(0, c.ClientSize.Height - rect.Bottom);
                        _expandedTextBox().Size = rect.Size;
                        _formForExpand.ShowPanel(_expandedTextBox(), rect);
                        _expandedTextBox().Focus();

                        if (keepSelection)
                            _expandedTextBox().Select(_textBox.SelectionStart, _textBox.SelectionLength);
                        else if (_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode())
                            _expandedTextBox().Select(0, 0);
                        else
                            _expandedTextBox().SelectAll();

                        _expanded = true;

                    });
                _NotifyUIObserver(() => _NotifyContainerIAmTheActiveControl());
            }
        }

        internal System.Windows.Forms.TextBox GetExpandedTextBoxControlForTesting()
        {
            return _expandedTextBox();
        }

        #endregion

        internal override string GetCurrentText()
        {
            var result = base.GetCurrentText();
            if (_innerTextBoxVisible)
                _DoUnlessInGridPaintingState(() => result = _textBox.Text);
            return UseSystemPasswordChar ? new string(System.Windows.Forms.Application.RenderWithVisualStyles ? _passwordChar : '*', result.Length) : result;
        }

        static char _passwordChar = (char)9679;

        internal override void RepositionChildControls()
        {
            if (Bounds.IsEmpty) return;

            _expandButtonState.Layout(_GetAreaInsideBorder(), TextAlignedRight(), _expandButtonAlignedBeforeText,
                (options, remainingArea) =>
                {
                    options.RepositionControl();
                    _textBox.RepositionChildControls(remainingArea);
                });

            _expanded = false;
            if (DesignMode)
                _textBox.Visible = false;
        }


        internal override void _RightToLeftChanged()
        {
            _textBox.RightToLeft = ForceLeftToRightEditing ? RightToLeft.No : _rightToLeft.Value;
            SetHorizontalAlignmentAcordingToRight2Left();
            RepositionChildControls();
        }

        bool _textSetFromData;
        internal override void SetText(string text)
        {
            if (!_isActiveControl)
                SetInnerTextBoxText(text);
            else if (_textSetFromData && OverrideEditedValueOnColumnChange && text != Text)
            {
                SetInnerTextBoxText(text);
                Select(0, 0);
            }
            _textSetFromData = false;
            base.SetText(text);
        }
        /// <summary>
        /// When Set to false, when you focus on a DateColumn with Empty Date, it'll display as blanks, when set to true it'll display as 00/00/0000
        /// </summary>
        public bool DisplayEmptyValuesAsValues { get; set; }
        void SetInnerTextBoxText(string text)
        {
            if (text.Contains("\0"))
                text = text.Remove(text.IndexOf('\0'));
            _textBox.SetInText(_emptyValue && !_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode() && !DisplayEmptyValuesAsValues ? "" : text);
        }

        internal override string _GetInputValue()
        {
            return TranslateUserInput(_textBox.GetResultText());
        }
        bool _inputLanguageByRightToLeft = false;
        [Doc.PropertyDocumentation("if when set to true, the input language will automatically be set to Hebrew if the Format contains 'H', or the input language be set to English if it doesn't contain 'H'.")]
        public bool InputLanguageByRightToLeft
        {
            get { return _inputLanguageByRightToLeft; }
            set { _inputLanguageByRightToLeft = value; }
        }

        static System.Globalization.CultureInfo _hebrew = new System.Globalization.CultureInfo("HE-IL");
        static System.Globalization.CultureInfo _notHebrew = new System.Globalization.CultureInfo("EN-US");

        void SetTextSelection()
        {
            if (!_innerTextBoxVisible) return;

            _textBox.ReleaseMouseCapture();
            if (_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode())
            {
                _textBox.Select(_numberValueSet ? 0 : _selectionStartForBrowseString, 0);
            }
            else
                _textBox.SelectOnEnter();
        }

        internal override void _HandleExitCommand(Action doDefault)
        {
            if (_expanded)
                HideExpandedTextBox();
            else
                base._HandleExitCommand(doDefault);
        }

        internal override bool _ModifyOnKeyPress(char c)
        {
            return !_GetBrowseState() && !char.IsControl(c);
        }

        internal override bool _ForceAsParkedControl()
        {
            return _expanded;
        }

        internal override ControlLayer _GetLayer()
        {
            var r = base._GetLayer();
            _DoUnlessInGridPaintingState(() =>  r = _innerTextBoxVisible && r.IsBackground() ? (AllowFrontZOrder ? (ControlLayer)NormalControlLayer.Instance : (ControlLayer)ActiveTextBoxLayer.Instance) : r);
            return r;
        }
        internal override void _UnFocus()
        {
            HideExpandedTextBox();
            if (!_innerTextBoxVisible) return;
            _innerTextBoxVisible = false;
            RefreshExpandButtonState();
            _textBox.HideTextBox();

            ParentPerformLayout();
        }

        internal override void _EnableControlCommands()
        {
            _EnableCommand(Command.UndoEditing, true);
            _EnableCommand(Command.ExpandTextBox, !Multiline && !_numberValueSet && !UseSystemPasswordChar);

            _EnableCommand(Command.SelectAll, true);
            _EnableCommand(Command.PlaceCursorAtStartOfTextBox, true);
            _EnableCommand(Command.PlaceCursorAtStartOfLine, Multiline);
            _EnableCommand(Command.PlaceCursorAtEndOfTextBox, true);
            _EnableCommand(Command.PlaceCursorAtEndOfLine, Multiline);
            _EnableCommand(Command.PlaceCursorAfterNextCharacter, true);
            _EnableCommand(Command.PlaceCursorBeforePreviousCharacter, true);
            _EnableCommand(Command.SelectNextCharacter, true);
            _EnableCommand(Command.SelectPreviousCharacter, true);
            _EnableCommand(Command.SelectToFirstCharacter, true);
            _EnableCommand(Command.SelectToLastCharacter, true);
            _EnableCommand(Command.DeleteNextCharacter, true);
            _EnableCommand(Command.DeletePreviousCharacter, true);
            _EnableCommand(Command.PlaceCursorBeforeNextWord, true);
            _EnableCommand(Command.PlaceCursorBeforeWord, true);

            _EnableCommand(Command.PlaceCursorAtNextLineInMultiline, Multiline);
            _EnableCommand(Command.PlaceCursorAtPreviousLineInMultiline, Multiline);
            _EnableCommand(Command.InsertNewLineInMultiline, AcceptsReturn && Multiline);

            _EnableCommand(Command.Copy, true);
            _EnableCommand(Command.Paste, !_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode());
            _EnableCommand(Command.Cut, !_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode());
            _SetCutCopyEnabledOrDisabled();
        }

        internal override void _Reactivate()
        {
            _suspendManager.AddCommandForResume(
                () =>
                {
                    if (!IsDisposed)
                        ResetInputLanguage();
                });
        }

        internal void _SetCutCopyEnabledOrDisabled()
        {
            _suspendManager.AddCommandForAfterResume(
                () =>
                {
                    if (IsDisposed) return;
                    var enableCopy = _textBox.SelectionLength > 0;
                    var enableCut = _textBox.SelectionLength > 0 && !_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode();
                    _NotifyUIObserver(
                        () =>
                        {
                            _EnableCommand(Command.Copy, enableCopy);
                            _EnableCommand(Command.Cut, enableCut);
                        });
                });
        }

        void CheckAutoExpandTextBox()
        {
            if (AutoExpandTextBox && !IsDisposed && _isActiveControl && !IsMultiline && !_expanded && _textBox.TextOverflow)
                _suspendManager.AddCommandForAfterResume(
                () =>
                {
                    if (AutoExpandTextBox && !IsDisposed && _isActiveControl && !IsMultiline && !_expanded && _textBox.TextOverflow)
                        ToggleExpand(true);
                });
        }

        bool _innerTextBoxVisible = false;

        bool _lastReadOnly;
        internal override void _ReadOnlyChanged()
        {
            if (_lastReadOnly != _GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode())
            {
                _textBox.ReadOnly = _GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode();
                SetTextSelection();
                if (PlaceholderActive())
                    DoInvalidate();
            }
            _lastReadOnly = _GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode();
        }
        interface innerTextBox : WinformsControl
        {
            innerTextBox ActivateForUI();
            bool Visible { set; }
            string Text { get; }
            RightToLeft RightToLeft { set; }
            bool CursorIsAfterLastCharacter { get; }
            ScrollBars ScrollBars { set; }
            int SelectionLength { get; set; }
            bool ReadOnly { set; }
            HorizontalAlignment TextAlign { set; }
            bool UseSystemPasswordChar { set; }
            bool AcceptsReturn { set; }
            bool WordWrap { set; }
            AutoCompleteStringCollection AutoCompleteCustomSource { get; set; }
            AutoCompleteMode AutoCompleteMode { get; set; }
            AutoCompleteSource AutoCompleteSource { get; set; }
            string SelectedText { get; set; }
            int SelectionStart { get; set; }
            void SetInText(string value);
            void SelectAll();
            void SelectOnEnter();
            void SetMaskProvider(MaskProvider provider);
            string GetResultText();
            void VisitTextBox(DoOnTextBox box);
            void Focus();
            void Select(int start, int length);
            void ToggleExpand(Action<WFTextBox> action);
            void RepositionChildControls(Rectangle rectangle);
            void AssertColors(Color color, Color foreColor, string message);
            void UserTypedForTesting(char c);
            void DoSelect(int position, int length);
            void BackSpace();
            void Paste(string yy);
            void DeleteKey();
            void Dispose();
            void VisibleShouldBe(bool value);
            void HideTextBox();
            void AssertReadOnly(bool b);
            void AssertCursor(Cursor cursor);
            bool IsCaretInFirstTextLine();
            bool IsCaretInLastTextLine();
            bool IsFirstCharPositionedOutsideBox();
            void InitializeDrag(MouseEventArgs e, bool dragEvenIfNoTextIsSelected);
            bool CursorIsAfterLastCharacterOfColumn(FormatInfo formatInfo);
            void SetImeMode(ImeMode imeMode);
            bool AreYou(Control c);
            void SetIgnoreMask(bool value);
            void SetTrimReadOnlyNumberData(bool value);
            void ReleaseMouseCapture();
            bool TextOverflow { get; }
        }
        class DummyInnerTextBox : innerTextBox
        {
            TextBox _parent;

            Queue<Action<WFTextBox>> _l = new Queue<Action<WFTextBox>>();
            public DummyInnerTextBox(TextBox parent)
            {
                _parent = parent;
            }

            public innerTextBox ActivateForUI()
            {
                var x = new WFTextBox(_parent);

                while (_l.Count > 0)
                    _l.Dequeue()(x);

                x.Text = _text;

                _visible(x);
                _rightToLeft(x);
                _scrollbars(x);
                _readonly(x);
                _textalign(x);
                _useSystemPasswordChar(x);
                _acceptReturn(x);
                _wordWrap(x);
                _autoComplete(x);
                _autoCompleteModeAction(x);
                _autoCompleteSourceAction(x);
                _setMaskProvider(x);
                _multiLine(x);
                _setImeMode(x);
                _trimReadOnlyNumberData(x);
                _parent.Controls.Add(x);
                return x;
            }

            static readonly Action<WFTextBox> _none = x => { };

            Action<WFTextBox>
                _visible = _none,
                _rightToLeft = _none,
                _scrollbars = _none,
                _readonly = _none,
                _textalign = _none,
                _useSystemPasswordChar = _none,
                _acceptReturn = _none,
                _wordWrap = _none,
                _autoComplete = _none,
                _autoCompleteModeAction = _none,
                _autoCompleteSourceAction = _none,
                _setMaskProvider = _none,
                _multiLine = _none,
                _allowDrag = _none,
                _setImeMode = _none,
                _ignoreMask = _none,
                _trimReadOnlyNumberData = _none;
            public bool Visible
            {
                set { _visible = x => x.Visible = value; }
            }

            string _text = "";
            public string Text
            {
                get { return _text; }
                set { _text = Text; }
            }

            public RightToLeft RightToLeft
            {
                set { _rightToLeft = x => x.RightToLeft = value; }
            }

            public bool CursorIsAfterLastCharacter
            {
                get { return false; }
            }

            public ScrollBars ScrollBars
            {
                set { _scrollbars = x => x.ScrollBars = value; }
            }

            int _selectionLength = 0;
            public int SelectionLength
            {
                get { return _selectionLength; }
                set { _selectionLength = value; }
            }

            public bool ReadOnly
            {
                set { _readonly = x => x.ReadOnly = value; }
            }

            public HorizontalAlignment TextAlign
            {
                set { _textalign = x => x.TextAlign = value; }
            }

            public bool UseSystemPasswordChar
            {
                set { _useSystemPasswordChar = x => x.UseSystemPasswordChar = value; }
            }

            public bool AcceptsReturn
            {
                set { _acceptReturn = x => x.AcceptsReturn = value; }
            }

            public bool WordWrap
            {
                set { _wordWrap = x => x.WordWrap = value; }
            }

            AutoCompleteStringCollection _autoCompete;
            public AutoCompleteStringCollection AutoCompleteCustomSource
            {
                get { return _autoCompete; }
                set
                {
                    _autoCompete = value;
                    _autoComplete = x => x.AutoCompleteCustomSource = value;
                }
            }

            AutoCompleteMode _autoCompleteMode;
            public AutoCompleteMode AutoCompleteMode
            {
                get { return _autoCompleteMode; }
                set
                {
                    _autoCompleteMode = value;
                    _autoCompleteModeAction = x => x.AutoCompleteMode = value;
                }
            }

            AutoCompleteSource _autoCompleteSource;
            public AutoCompleteSource AutoCompleteSource
            {
                get { return _autoCompleteSource; }
                set
                {
                    _autoCompleteSource = value;
                    _autoCompleteSourceAction = x => x.AutoCompleteSource = value;
                }
            }

            string _selectedText;
            public string SelectedText
            {
                get { return _selectedText; }
                set { _selectedText = value; }
            }

            int _selectionStart = 0;
            public int SelectionStart
            {
                get { return _selectionStart; ; }
                set { _selectionStart = value; }
            }

            public void SetInText(string value)
            {
                _text = value;
            }

            MaskProvider _mp;
            public void SetMaskProvider(MaskProvider provider)
            {
                if (_mp == null)
                {
                    _l.Enqueue(x => x.SetMaskProvider(_mp));
                }
                _mp = provider;
            }

            public string GetResultText()
            {
                return _text;
            }

            public void VisitTextBox(DoOnTextBox box)
            {
                _l.Enqueue(x => box(x));
            }

            public void Focus()
            {

            }
            public void Select(int x, int b)
            {

            }

            public void ToggleExpand(Action<WFTextBox> action)
            {
                throw new NotImplementedException();
            }

            public void RepositionChildControls(Rectangle rectangle)
            {

            }

            public void AssertColors(Color color, Color foreColor, string message)
            {
                throw new NotImplementedException();
            }

            public void UserTypedForTesting(char c)
            {
                throw new NotImplementedException();
            }

            public void DoSelect(int position, int length)
            {
                throw new NotImplementedException();
            }

            public void BackSpace()
            {
                throw new NotImplementedException();
            }

            public void Paste(string yy)
            {
                throw new NotImplementedException();
            }

            public void DeleteKey()
            {
                throw new NotImplementedException();
            }

            public void Dispose()
            {

            }

            public void VisibleShouldBe(bool value)
            {
                throw new NotImplementedException();
            }

            public void HideTextBox()
            {
                throw new NotImplementedException();
            }

            public void AssertReadOnly(bool b)
            {
                throw new NotImplementedException();
            }

            public void AssertCursor(Cursor cursor)
            {
                throw new NotImplementedException();
            }

            public bool IsCaretInFirstTextLine()
            {
                return true;
            }

            public bool IsCaretInLastTextLine()
            {
                return true;
            }

            public bool IsFirstCharPositionedOutsideBox()
            {
                return false;
            }

            public void InitializeDrag(MouseEventArgs e, bool dragEvenIfNoTextIsSelected)
            {
            }

            public bool CursorIsAfterLastCharacterOfColumn(FormatInfo formatInfo)
            {
                return false;
            }


            public void SetImeMode(ImeMode imeMode)
            {
                _setImeMode = t => t.ImeMode = imeMode;
            }

            public bool AreYou(Control c)
            {
                return false;
            }

            public void SetIgnoreMask(bool value)
            {
                _ignoreMask = box => box.IgnoreMask = value;
            }

            public void SelectAll()
            {

            }

            public void Apply(WinformsControlAction action)
            {
                _l.Enqueue(x => action(x));
            }

            public void SetMultiline(bool value)
            {
                _multiLine = x => x.Multiline = value;
            }

            public bool ColorsAsOuterControl
            {
                get { return true; }
            }

            public bool TextOverflow
            {
                get
                {
                    return false;
                }
            }

            public void SelectOnEnter()
            {

            }

            public void SetTrimReadOnlyNumberData(bool value)
            {
                _trimReadOnlyNumberData = x => x.TrimReadOnlyNumberData = value;
            }

            public void ReleaseMouseCapture()
            {
            }
        }

        protected override ImeMode ImeModeBase
        {
            get
            {
                return base.ImeModeBase;
            }
            set
            {

                base.ImeModeBase = value;
                _textBox.SetImeMode(value);
            }
        }

        internal override void InternalVirtualOnMouseDown(MouseEventArgs e)
        {
            if (!_isActiveControl)
                base.InternalVirtualOnMouseDown(e);
            _textBox.InitializeDrag(e, true);
        }

        MaskProvider _maskProvider;
        Mask _maskForBrowseString;
        int _selectionStartForBrowseString = 0;

        innerTextBox _textBox;
        [Obfuscation(Exclude = true)]
        class WFTextBox : MyMaskedTextBox, innerTextBox, WFTextEditingControl
        {
            protected override bool AlwaysIgnoreMask()
            {
                return base.Multiline && !(_parent.MaskInMultiline && Mask.Complex);
            }
            protected override bool UserAboutToEditReturnTrueToStopHip()
            {
                _parent._RunBeforeUserStartsEditing();
                return false;
            }
            internal override void _textChangedInMask()
            {
                _parent._valueWasChanged = true;
            }
            public override char CharToLower(char c)
            {
                return _parent.CharToLower(c);
            }
            public override char CharToUpper(char c)
            {
                return _parent.CharToUpper(c);
            }

            NonTrueTypeFontHelper _fontHelper;
            TextBox _parent;
            public WFTextBox(TextBox parent)
            {
                _parent = parent;
                base.AutoSize = false;
                base.Visible = false;
                base.SetStyle(System.Windows.Forms.ControlStyles.SupportsTransparentBackColor, true);
                BorderStyle = BorderStyle.None;
                TextChanged += _activeTextBox_TextChanged;
                InvalidChar += c =>
                                   {
                                       _parent._InvokeActionAndReturnTrueIfHandled(Command.ControlValueChanged);
                                       if (_parent.InvalidChar != null)
                                           _parent.InvalidChar(c);
                                   };
                LengthExceeded += () =>
                                  {
                                      if (_parent.LengthExceeded != null)
                                          _parent.LengthExceeded();
                                  };
                _fontHelper = new NonTrueTypeFontHelper(this, b => { if (!_overridePaint) SetStyle(ControlStyles.UserPaint, b); });
            }

            bool _overridePaint;

            protected override void OnGotFocus(EventArgs e)
            {
                base.OnGotFocus(e);
                EnablePlaceholder(_parent.PlaceholderEnabled());
            }

            protected override void OnTextChanged(EventArgs e)
            {
                base.OnTextChanged(e);
                EnablePlaceholder(false);
            }

            protected override void OnClick(EventArgs e)
            {
                base.OnClick(e);
                EnablePlaceholder(false);
            }

            void EnablePlaceholder(bool enable)
            {
                if (enable != _overridePaint)
                {
                    _overridePaint = enable;
                    SetStyle(ControlStyles.UserPaint, enable);
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                if (_parent.PlaceholderEnabled() && Text == "" && !_parent._valueWasChanged)
                {
                    UseAdvancedPrinter(e, ap => ap.Add(ClientRectangle,
                        (w, a) =>
                        {
                            w.FillRectangle(BackColor, a);
                            _parent.GetTextDrawer(_parent._placeholderText.Value, Font, _parent.PlaceholderForeColor, _parent.Alignment).DrawText(w, a);
                        }));
                }
            }

            Rectangle _doDragDropWhenLeavingThisArea = Rectangle.Empty;
            int _selectionStartAfterLastLeftMouseButtonDown = -1;
            int _selectionLengthAfterLastLeftMouseButtonDown;
            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                InitializeDrag(e, false);
            }

            public void InitializeDrag(MouseEventArgs e, bool dragEvenIfNoTextIsSelected)
            {
                _selectionStartAfterLastLeftMouseButtonDown = -1;
                if (_parent.AllowDrag && e.Button == MouseButtons.Left && (dragEvenIfNoTextIsSelected || GetSelectionLengthBeforeDragStarted() > 0))
                {
                    if (!dragEvenIfNoTextIsSelected)
                    {
                        _selectionStartAfterLastLeftMouseButtonDown = SelectionStart;
                        _selectionLengthAfterLastLeftMouseButtonDown = SelectionLength;
                        Select(_selectionStartBeforeLastLeftMouseButtonDown, GetSelectionLengthBeforeDragStarted());
                    }
                    var dragSize = SystemInformation.DragSize;
                    _doDragDropWhenLeavingThisArea = new Rectangle(new Point(e.X - (dragSize.Width / 2), e.Y - (dragSize.Height / 2)), dragSize);
                    if (!Capture)
                        Capture = true;
                }
            }

            public bool CursorIsAfterLastCharacterOfColumn(FormatInfo formatInfo)
            {
                return SelectionStart == formatInfo.MaxLength + Mask.MaxLength - Mask.MaxInputCharsLength;
            }

            public void SetImeMode(ImeMode imeMode)
            {
                base.ImeMode = imeMode;
            }

            public bool AreYou(Control c)
            {
                return Equals(c);
            }

            public void SetIgnoreMask(bool value)
            {
                IgnoreMask = value;
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                if (e.Button == MouseButtons.Left)
                {
                    _parent._SetCutCopyEnabledOrDisabled();

                    if (_doDragDropWhenLeavingThisArea != Rectangle.Empty)
                    {
                        Select(_selectionStartBeforeLastLeftMouseButtonDown, GetSelectionLengthBeforeDragStarted());
                        var p = new Point(e.X, e.Y);
                        p = _parent.OffsetByDeferredLocation(p);
                        if (!_doDragDropWhenLeavingThisArea.Contains(p.X, p.Y))
                        {
                            try
                            {
                                _parent._DoDragDrop(x => x.SetData(SelectedText));
                            }
                            finally
                            {
                                _doDragDropWhenLeavingThisArea = Rectangle.Empty;
                            }
                        }
                    }
                }
            }

            protected override void OnMouseCaptureChanged(EventArgs e)
            {
                base.OnMouseCaptureChanged(e);
                if (!Capture)
                {
                    _selectionStartBeforeLastLeftMouseButtonDown = 0;
                    _selectionLengthBeforeLastLeftMouseButtonDown = 0;
                }
            }

            protected override void OnMouseUp(MouseEventArgs mevent)
            {
                base.OnMouseUp(mevent);
                _parent._SetCutCopyEnabledOrDisabled();
                _doDragDropWhenLeavingThisArea = Rectangle.Empty;
                if (_selectionStartAfterLastLeftMouseButtonDown != -1)
                {
                    Select(_selectionStartAfterLastLeftMouseButtonDown, _selectionLengthAfterLastLeftMouseButtonDown);
                    _selectionStartAfterLastLeftMouseButtonDown = -1;
                }
            }

            public bool CursorIsAfterLastCharacter
            {
                get { return SelectionStart == Mask.MaxLength; }
            }
            public void AssertColors(Color backColor, Color foreColor, string message)
            {
                Should.Equal(backColor, BackColor, message);
                Should.Equal(foreColor, ForeColor, message);
            }

            void innerTextBox.UserTypedForTesting(char c)
            {
                UserTypedForTesting(c);
            }

            public override void SelectPrevious()
            {
                _parent.SelectPrevious(base.SelectPrevious);
            }

            public void DoSelect(int position, int length)
            {
                DoSelect(position, length, false);
            }

            public new string Text
            {
                get { return base.GetResultText(); }
                set
                {
                    _suspendTextChange = true;
                    base.Text = value;
                    _suspendTextChange = false;
                }
            }


            bool _suspendTextChange = false;
            void _activeTextBox_TextChanged(object sender, EventArgs e)
            {
                if (_suspendTextChange)
                    return;

                _parent.Text = base.GetResultText();
                if (_parent._isActiveControl)
                    _parent._ValueChangedWithoutCommitting();
            }

            bool _lastVisibleValue = false;
            public new bool Visible
            {
                set
                {
                    base.Visible = value; _lastVisibleValue = value;
                    _parent.DoInvalidate();
                }
                get { return _lastVisibleValue; }
            }

            public void SetMaskProvider(MaskProvider provider)
            {
                if (provider != null)
                {
                    var builder = new Mask.Builder(this);
                    provider.ProvideMaskTo(builder);
                    Mask = new Mask(builder);
                }
                else
                    Mask = new Mask(new Mask.Builder(this));
            }

            public override Cursor Cursor
            {
                get
                {
                    if (this.Parent != null && this.Parent.Cursor != Cursors.Default)
                        return this.Parent.Cursor;
                    return base.Cursor;
                }
                set
                {
                    base.Cursor = value;
                }
            }

            string innerTextBox.GetResultText()
            {
                return GetResultText();
            }

            public void VisitTextBox(DoOnTextBox box)
            {
                box(this);
            }

            void innerTextBox.Focus()
            {
                Select();
            }

            public void ToggleExpand(Action<WFTextBox> action)
            {
                action(this);
            }

            public void RepositionChildControls(Rectangle rect)
            {
                SetBounds(rect.Left, rect.Top, rect.Width, rect.Height);
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams cp = base.CreateParams;
                    cp.Style &= ~0x02000000;
                    cp.Style &= ~0x00010000;
                    //cp.ExStyle |= 0x00000004;
                    return cp;
                }
            }

            protected override string TranslatePaste(string text)
            {
                return _parent.TranslatePaste(text);
            }

            protected override void OnKeyPress(KeyPressEventArgs e)
            {
                _parent.OnChildControlKeyPress(e);

                if (InsertKeyMode == System.Windows.Forms.InsertKeyMode.Overwrite && !char.IsControl(e.KeyChar) && !ReadOnly && SelectionLength == 0)
                {
                    SelectionLength = 1;
                    if (Multiline && SelectedText == "\r")
                        SelectionLength++;
                }

                if (!e.Handled)
                {
                    _parent.OnKeyPress(e);
                    if (!e.Handled)
                        base.OnKeyPress(e);
                }
                _parent._SetCutCopyEnabledOrDisabled();
                _parent.CheckAutoExpandTextBox();
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                if (!e.Control && !e.Alt && !e.Shift)
                {
                    var rightCommand =
                        RightToLeft == RightToLeft.Yes
                            ? Command.PlaceCursorBeforePreviousCharacter
                            : Command.PlaceCursorAfterNextCharacter;
                    var leftCommand =
                        RightToLeft == RightToLeft.Yes
                            ? Command.PlaceCursorAfterNextCharacter
                            : Command.PlaceCursorBeforePreviousCharacter;
                    switch (e.KeyCode)
                    {
                        case System.Windows.Forms.Keys.Right:
                            _parent._Raise(rightCommand);
                            e.Handled = true;
                            break;
                        case System.Windows.Forms.Keys.Left:
                            _parent._Raise(leftCommand);
                            e.Handled = true;
                            break;
                        case Keys.Down:
                            if (Multiline)
                                _parent._Raise(Command.PlaceCursorAtNextLineInMultiline);
                            e.Handled = true;
                            break;
                        case Keys.Up:
                            if (Multiline)
                                _parent._Raise(Command.PlaceCursorAtPreviousLineInMultiline);
                            e.Handled = true;
                            break;
                    }
                }
                if (!e.Handled)
                {
                    base.OnKeyDown(e);
                    _parent.OnKeyDown(e);
                    _parent._SetCutCopyEnabledOrDisabled();
                    if ((e.KeyCode & Keys.Right) == Keys.Right || (e.KeyCode & Keys.Left) == Keys.Left)
                        _parent.CheckAutoExpandTextBox();
                }
            }

            internal override void MarkingChanged()
            {
                _parent._SetCutCopyEnabledOrDisabled();
                _parent.CheckAutoExpandTextBox();
            }

            protected override void OnKeyUp(KeyEventArgs e)
            {
                base.OnKeyUp(e);
                _parent.OnKeyUp(e);
                _parent._SetCutCopyEnabledOrDisabled();
            }

            void innerTextBox.Paste(string yy)
            {
                PasteForTesting(() => yy, () => base.Paste(yy));
            }

            public override System.Drawing.Color BackColor
            {
                get
                {
                    return base.BackColor;
                }
                set
                {
                    base.BackColor = _parent._GetBackgroundColorForTextBox(value);
                }
            }
            public override Color ForeColor
            {
                get
                {
                    return base.ForeColor;
                }
                set
                {
                    base.ForeColor = _parent.GetForeGroundColorForTextBox(value);
                }
            }
            protected override void OnReadOnlyChanged(EventArgs e)
            {
                base.BackColor = _parent._GetBackgroundColorForTextBox(_parent.GetBackColorForInnerControls());
                base.ForeColor = _parent.GetForeGroundColorForTextBox(_parent.GetForeColorForInnerControls());
                base.OnReadOnlyChanged(e);
            }

            protected override void OnLostFocus(EventArgs e)
            {
                base.OnLostFocus(e);

                if (!_parent._innerTextBoxVisible)
                    this.Visible = false;
            }

            int _selectionStartBeforeLastLeftMouseButtonDown;
            int _selectionLengthBeforeLastLeftMouseButtonDown;

            int GetSelectionLengthBeforeDragStarted()
            {
                return _selectionLengthBeforeLastLeftMouseButtonDown > 0 ? _selectionLengthBeforeLastLeftMouseButtonDown : SelectionLength;
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x302) // WM_PASTE
                {
                    var e = new HandledEventArgs();
                    _parent.OnPaste(e);
                    if (e.Handled)
                        return;
                }

                if (m.Msg == 0x201) // WM_LBUTTONDOWN 
                {
                    _selectionStartBeforeLastLeftMouseButtonDown = SelectionStart;
                    _selectionLengthBeforeLastLeftMouseButtonDown = SelectionLength;

                }

                if (m.Msg == 0x7b && ContextMenuStrip != null)
                {
                    var old = this.ShortcutsEnabled;
                    this.ShortcutsEnabled = false;
                    try
                    {
                        base.WndProc(ref m);
                    }
                    finally
                    {
                        this.ShortcutsEnabled = old;
                    }
                }
                else
                    base.WndProc(ref m);
            }

            public override ContextMenuStrip ContextMenuStrip
            {
                get
                {
                    return _parent.ContextMenuStrip ?? base.ContextMenuStrip;
                }
                set
                {
                    base.ContextMenuStrip = value;
                }
            }

            public override void SelectAll()
            {
                base.SelectAll();
                _parent._SetCutCopyEnabledOrDisabled();
            }
            public override void DoSelect(int start, int length, bool selectingBackward)
            {
                base.DoSelect(start, length, selectingBackward);
                _parent._SetCutCopyEnabledOrDisabled();
            }

            public void VisibleShouldBe(bool value)
            {
                Visible.ShouldBe(value);
            }

            public void HideTextBox()
            {
                if (!Focused)
                    Visible = false;
            }

            public void AssertReadOnly(bool b)
            {
                ReadOnly.ShouldBe(b);
            }

            public void AssertCursor(Cursor cursor)
            {
                Cursor.ShouldBe(cursor);
            }

            public bool IsCaretInFirstTextLine()
            {
                return TextBox.IsCaretInFirstTextLine(this);
            }

            public bool IsCaretInLastTextLine()
            {
                return TextBox.IsCaretInLastTextLine(this);
            }

            public bool IsFirstCharPositionedOutsideBox()
            {
                return GetCharIndexFromPosition(new Point(0, 0)) > 0;
            }

            public innerTextBox ActivateForUI()
            {
                return this;
            }

            public void Apply(WinformsControlAction action)
            {
                action(this);
            }

            public void SetMultiline(bool value)
            {
                Multiline = value;
            }

            public bool ColorsAsOuterControl
            {
                get { return true; }
            }


            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _fontHelper.Dispose();
                }
                base.Dispose(disposing);
            }

            [DllImport("user32.dll", CharSet = CharSet.Auto)]
            static extern IntPtr SendMessage(HandleRef hWnd, int msg, IntPtr wParam, IntPtr lParam);


            public override System.Drawing.Font Font
            {
                get
                {
                    return base.Font;
                }
                set
                {
                    if (base.Font == value) return;
                    _fontHelper.FontPropertySet(value, () => base.Font = value);
                }
            }

            public bool TextOverflow
            {
                get
                {
                    return _parent.MeasureString(Text).Width > Width;
                }
            }

            protected override void OnResize(EventArgs e)
            {
                base.OnResize(e);
                _fontHelper.OnFontChanged(() => { });
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                _fontHelper.OnHandleCreated(() => base.OnHandleCreated(e));
                if (!Multiline)
                {
                    // Send EM_SETMARGINS to solve caret bug on Vista and Win7
                    SendMessage(new HandleRef(this, this.Handle), 0xd3, (IntPtr)2, (IntPtr)(1 << 16));
                }
            }

            protected override void OnFontChanged(EventArgs e)
            {
                _fontHelper.OnFontChanged(() => base.OnFontChanged(e));
            }

            public void SendKey(Keys key, bool ctrlKey, bool shiftKey)
            {
                TextBox.SendKey(Handle, key, ctrlKey, shiftKey,
                    m =>
                    {
                        if (key == Keys.Return)
                        {
                            m.Msg = 0x102;
                            m.LParam = new IntPtr(0x001C0000);
                        }
                        DefWndProc(ref m);
                    });
            }

            public void SetTrimReadOnlyNumberData(bool value)
            {
                TrimReadOnlyNumberData = value;
            }

            public void ReleaseMouseCapture()
            {
                Capture = false;
            }

            internal override bool AllowNewLineWithoutCR()
            {
                return _parent.AllowNewLineWithoutCR;
            }
        }
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        static extern int GetKeyboardState(byte[] keystate);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        static extern int SetKeyboardState(byte[] keystate);

        internal static void SendKey(IntPtr handle, Keys key, bool ctrlKey, bool shiftKey, Action<Message> sendMessageToTextBox)
        {
            var m = new Message()
            {
                HWnd = handle,
                Msg = 256,
                WParam = new IntPtr((int)key)
            };

            var oldState = new byte[256];
            GetKeyboardState(oldState);
            try
            {
                var keyboardState = new byte[256];
                Array.Copy(oldState, keyboardState, 256);
                if (ctrlKey)
                    keyboardState[(int)Keys.ControlKey] |= 128;
                else
                    keyboardState[(int)Keys.ControlKey] &= 127;
                if (shiftKey)
                    keyboardState[(int)Keys.ShiftKey] |= 128;
                else
                    keyboardState[(int)Keys.ShiftKey] &= 127;
                SetKeyboardState(keyboardState);
                sendMessageToTextBox(m);
            }
            finally
            {
                SetKeyboardState(oldState);
            }
        }

        internal class TextBoxActions
        {
            public delegate void AddAction(Command command, DoOnTextBox cmd, bool isCursorMovementCommand);
            public static void AddActions(AddAction addAction)
            {
                addAction(Command.Copy, tb => tb.Copy(), false);
                addAction(Command.Cut, tb => tb.Cut(), false);
                addAction(Command.Paste, tb => tb.Paste(), false);
                addAction(Command.SelectAll,
                    tb =>
                    {
                        var mtb = tb as MyMaskedTextBox;
                        if (mtb != null)
                            mtb.SelectAll();
                        else
                            tb.SelectAll();
                    }, true);
                addAction(Command.PlaceCursorAtEndOfTextBox,
                          tb =>
                          {
                              tb.Select(tb.Text.Length, 0);
                              SelectionChanged(tb);
                          }, true);
                addAction(Command.PlaceCursorAtStartOfTextBox,
                    tb =>
                    {
                        tb.Select(0, 0);
                        SelectionChanged(tb);
                    }, true);

                addAction(Command.PlaceCursorAtStartOfLine,
                    tb =>
                    {
                        tb.Select(tb.GetFirstCharIndexOfCurrentLine(), 0);
                        SelectionChanged(tb);
                    }, true);
                addAction(Command.PlaceCursorAtEndOfLine,
                    tb =>
                    {
                        var tb1 = tb as WFTextEditingControl;
                        if (tb1 == null) return;

                        tb1.SendKey(Keys.End, false, false);
                    }, true);
                addAction(Command.PlaceCursorAfterNextCharacter,
                    tb =>
                    {
                        var mtb = tb as MyMaskedTextBox;
                        if (mtb != null)
                            mtb.SelectNext();
                        else if (tb.SelectionStart < tb.Text.Length)
                            tb.Select(tb.SelectionStart + 1, 0);
                        tb.ScrollToCaret();
                    }, true);
                addAction(Command.PlaceCursorBeforePreviousCharacter,
                    tb =>
                    {
                        var mtb = tb as MyMaskedTextBox;
                        if (mtb != null)
                            mtb.SelectPrevious();
                        else if (tb.SelectionStart > 0)
                            tb.Select(tb.SelectionStart - 1, 0);
                        tb.ScrollToCaret();
                    }, true);
                addAction(Command.SelectNextCharacter,
                    tb =>
                    {
                        var tb1 = tb as WFTextEditingControl;
                        if (tb1 == null) return;

                        tb1.SendKey(Keys.Right, false, true);

                        SelectionChanged(tb);
                    }, true);
                addAction(Command.SelectPreviousCharacter,
                    tb =>
                    {
                        var tb1 = tb as WFTextEditingControl;
                        if (tb1 == null) return;

                        tb1.SendKey(Keys.Left, false, true);

                        SelectionChanged(tb);
                    }, true);

                addAction(Command.SelectToFirstCharacter,
                    tb =>
                    {
                        var start = tb.SelectionStart;
                        tb.Select(0, start + tb.SelectionLength);
                        SelectionChanged(tb);
                    }, true);

                addAction(Command.SelectToLastCharacter,
                    tb =>
                    {
                        var start = tb.SelectionStart;
                        tb.Select(start, tb.Text.Length - start);
                        SelectionChanged(tb);
                    }, true);

                addAction(Command.DeleteNextCharacter,
                    tb =>
                    {
                        var mtb = tb as MyMaskedTextBox;
                        if (mtb != null && !mtb.IgnoreMask)
                            mtb.DeleteKey();
                        else
                        {
                            if (tb.SelectionStart == tb.TextLength) return;
                            var t = tb.Text;
                            var pos = tb.SelectionStart;
                            tb.Text = t.Remove(tb.SelectionStart, tb.SelectionLength < 1 ? 1 : tb.SelectionLength);
                            tb.Select(pos, 0);
                        }
                    }, true);
                addAction(Command.DeletePreviousCharacter,
                    tb =>
                    {
                        var mtb = tb as MyMaskedTextBox;
                        if (mtb != null && !mtb.IgnoreMask)
                            mtb.BackSpace();
                        else
                        {
                            var t = tb.Text;
                            var pos = tb.SelectionStart;
                            if (tb.SelectionLength == 0)
                            {
                                if (pos == 0) return;
                                var j = pos > 1 && t[pos - 1] == '\n' && t[pos - 2] == '\r' ? 2 : 1;
                                tb.Text = t.Remove(pos - j, j);
                                tb.Select(pos - j, 0);
                            }
                            else
                            {
                                tb.Text = t.Remove(tb.SelectionStart, tb.SelectionLength);
                                tb.Select(pos, 0);
                            }
                        }
                    }, true);
                addAction(Command.PlaceCursorBeforeNextWord,
                    tb =>
                    {
                        int i;
                        for (i = tb.SelectionStart; i < tb.Text.Length; i++)
                        {
                            if (char.IsWhiteSpace(tb.Text[i]))
                                break;
                        }
                        tb.Select(i + 1, 0);
                        SelectionChanged(tb);
                    }, true);
                addAction(Command.PlaceCursorBeforeWord,
                    tb =>
                    {
                        if (tb.SelectionStart == 0) return;
                        int i;
                        for (i = tb.SelectionStart - 2; i >= 0; i--)
                        {
                            if (char.IsWhiteSpace(tb.Text[i]))
                                break;
                        }
                        tb.Select(i + 1, 0);
                        SelectionChanged(tb);
                    }, true);

                addAction(Command.PlaceCursorAtNextLineInMultiline,
                    tb =>
                    {
                        var tb1 = tb as WFTextEditingControl;
                        if (tb1 == null) return;

                        tb1.SendKey(Keys.Down, false, false);
                    }, true);

                addAction(Command.PlaceCursorAtPreviousLineInMultiline,
                    tb =>
                    {
                        var tb1 = tb as WFTextEditingControl;
                        if (tb1 == null) return;

                        tb1.SendKey(Keys.Up, false, false);
                    }, true);

                addAction(Command.InsertNewLineInMultiline,
                    tb =>
                    {
                        var tb1 = tb as WFTextEditingControl;
                        if (tb1 == null) return;

                        tb1.SendKey(Keys.Return, false, false);
                    }, true);
            }

            static void SelectionChanged(TextBoxBase tb)
            {
                tb.ScrollToCaret();
                var mtb = tb as MyMaskedTextBox;
                if (mtb != null)
                    mtb.MarkingChanged();
            }
        }

        internal interface WFTextEditingControl
        {
            void SendKey(Keys key, bool ctrlKey, bool shiftKey);
        }

        protected virtual void OnPaste(HandledEventArgs e)
        {
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);

            if (_innerTextBoxVisible)
                _textBox.Focus();
        }

        bool _suspendLocateStringReset = false;

        void DoBrowse(string browseString, Action failed, bool forceBrowse)
        {
            _suspendLocateStringReset = true;
            var browseSucceeded = false;
            _NotifyUIObserver(
                () =>
                {
                    if (_valueWasChanged)
                        _dataPresenter.SetYourValue(_textBox.GetResultText(), Multiline, false);

                    _dataPresenter.BrowseAcordingTo(browseString, _maskForBrowseString.Complex ? _format.Value : "",
                        (f, c, currentValueFits) =>
                        {
                            if (forceBrowse || browseString.Length == 1 || !currentValueFits())
                                _browse(f, c);
                        }, () => browseSucceeded = true);
                });
            _suspendLocateStringReset = false;

            if (!browseSucceeded)
                failed();
            SetInnerTextBoxText(_GetTextPropertyValue());
        }

        void SelectPrevious(Action selectPrevious)
        {
            if (_GetBrowseState() && _selectionStartForBrowseString > 0)
            {
                var browseString = "";
                _maskForBrowseString.SelectNextChar(_selectionStartForBrowseString, true, i =>
                {
                    _maskForBrowseString.DeleteKey(i, a => browseString = a);
                    _selectionStartForBrowseString = i;
                    browseString = browseString.Substring(0, i);
                });
                if (_selectionStartForBrowseString > 0)
                    DoBrowse(browseString, () => { }, true);
                _suspendManager.AddCommandForResume(SetTextSelection);
            }
            else selectPrevious();
        }
        internal override bool _GetBrowseState()
        {
            return base._GetBrowseState() && !(DisableIncrementalSearchInMultiLine && Multiline);
        }
        public bool DisableIncrementalSearchInMultiLine { get; set; }

        void OnChildControlKeyPress(KeyPressEventArgs e)
        {
            e.Handled = true;

            OnTextBoxKeyPress(e);

            char c = e.KeyChar;

            _actionsForControls.DoWhileCurrentHandledKeyIs(c.ToString(),
                () =>
                {
                    if (_GetBrowseState())
                    {
                        var previousBrowseString = "";
                        var prevSelectionStart = _selectionStartForBrowseString;
                        _maskForBrowseString.SendContentTo(_selectionStartForBrowseString, s => previousBrowseString = s);

                        var doBrowse = false;
                        var browseString = "";
                        if (!char.IsControl(c))
                        {
                            doBrowse = true;
                            _maskForBrowseString.ProcessChar(_selectionStartForBrowseString, 0, c,
                                (i, s) =>
                                {
                                    _selectionStartForBrowseString = i;
                                    browseString = s.Substring(0, i);
                                }, () => doBrowse = false);

                            if (doBrowse)
                            {
                                DoBrowse(browseString,
                                    () =>
                                    {
                                        _maskForBrowseString.ResetTo(previousBrowseString);
                                        _selectionStartForBrowseString = prevSelectionStart;
                                    }, false);
                            }
                        }
                        else if (((int)c) == (int)System.Windows.Forms.Keys.Back)
                            SelectPrevious(() => { });

                        _suspendManager.AddCommandForResume(SetTextSelection);

                        if (_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode() && _RaiseControlValueChangedWhenReadOnly())
                            _InvokeActionAndReturnTrueIfHandled(Command.ControlValueChanged);
                    }
                    else
                    {
                        e.Handled = false;
                        if (_autoSkip && !char.IsControl(c))
                        {
                            _suspendManager.AddCommandForResume(
                                () =>
                                {
                                    if (_textBox.CursorIsAfterLastCharacter)
                                    {
                                        AutoSkipToNextControl(c);
                                    }
                                    else
                                    {
                                        _data.DoOnColumn(
                                            col =>
                                            {
                                                if (col is Firefly.Box.Data.BoolColumn)
                                                    AutoSkipToNextControl(c);
                                                else if (col is Firefly.Box.Data.TextColumn && UseDataFormatInAutoSkip && _textBox.CursorIsAfterLastCharacterOfColumn(col.FormatInfo))
                                                {
                                                    AutoSkipToNextControl(c);
                                                }
                                                else if (col is Firefly.Box.Data.NumberColumn)
                                                {
                                                    var fi = col.FormatInfo as NumberFormatInfo;
                                                    if (!string.IsNullOrEmpty(Format))
                                                        fi = new NumberFormatInfo(Format);
                                                    if (fi.DecimalDigits > 0)
                                                    {
                                                        int decimalDigit = Text.IndexOf(Number.DecimalSeparator.Value);
                                                        if (decimalDigit >= 0)
                                                        {
                                                            if (SelectionStart - decimalDigit == fi.DecimalDigits + 1)
                                                                AutoSkipToNextControl(c);
                                                        }
                                                    }
                                                }

                                            }, () => { });
                                    }
                                });
                        }
                        else if (_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode() && _RaiseControlValueChangedWhenReadOnly())
                            _InvokeActionAndReturnTrueIfHandled(Command.ControlValueChanged);
                    }
                });
            _afterKeyPressForTesting(e);

        }

        [Browsable(false)]
        public bool UseDataFormatInAutoSkip { get; set; }


        protected virtual void OnTextBoxKeyPress(KeyPressEventArgs e)
        {
        }

        internal Action<KeyPressEventArgs> _afterKeyPressForTesting = delegate { };
        internal override bool GetRightToLeftText()
        {
            return !ForceLeftToRightEditing && GetRightToLeft();
        }


        internal override bool _canBeExpandedDuringPrinting()
        {
            return Multiline;
        }

        internal override bool _KeepTrackingSpaces()
        {
            return KeepTrackingSpaces;
        }

        protected virtual bool KeepTrackingSpaces { get { return false; } }

        #region Scroll Bars

        void InitScrollBars()
        {
            _showScrollBar = new Property<bool>(delegate
                                                    {
                                                        RedoScrollBars();
                                                    }, false);
            _allowVerticalScroll = new Property<bool>(delegate
                                                          {
                                                              RedoScrollBars();
                                                          }, false);
            _allowHorizontalScroll = new Property<bool>(delegate
                                                            {
                                                                RedoScrollBars();
                                                            }, false);
        }

        void RedoScrollBars()
        {
            if (_showScrollBar.Value)
            {
                if (_allowHorizontalScroll.Value && !_allowVerticalScroll.Value)
                {
                    _textBox.ScrollBars = System.Windows.Forms.ScrollBars.Horizontal;
                }
                if (!_allowHorizontalScroll.Value && _allowVerticalScroll.Value)
                {
                    _textBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
                }
                if (_allowHorizontalScroll.Value && _allowVerticalScroll.Value)
                {
                    _textBox.ScrollBars = System.Windows.Forms.ScrollBars.Both;
                }
            }
            else
                _textBox.ScrollBars = System.Windows.Forms.ScrollBars.None;
        }

        Property<bool> _showScrollBar;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public bool ScrollBars { get { return _showScrollBar.Value; } set { _showScrollBar.Value = value; } }

        Property<bool> _allowVerticalScroll;

        class AllowScroll : Doc.PropertyDocumentationAttribute
        {
            protected override void SendPropertyDescriptionTo(Firefly.Box.Doc.DocumentItem item, System.Reflection.PropertyInfo p, WriteSummaryForProperty to)
            {
                to(string.Format("if {0} is allowed. Applies only if {1} are enabled",
                   ExtractReadableStringFromMethodName(p.Name.Substring(5)),
                   item.CreateSee(p.DeclaringType, "ScrollBars")));
            }
        }
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        [AllowScroll]
        public bool AllowVerticalScroll { get { return _allowVerticalScroll.Value; } set { _allowVerticalScroll.Value = value; } }
        Property<bool> _allowHorizontalScroll;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        [AllowScroll]
        public bool AllowHorizontalScroll { get { return _allowHorizontalScroll.Value; } set { _allowHorizontalScroll.Value = value; } }
        #endregion

        bool TextAlignedRight()
        {
            var r = false;
            GetTextDrawerForMeasurements().DoOnHorizontal(
                delegate { }, delegate { }, delegate { r = true; }, false);
            return r;
        }

        public bool ForceLeftAlignOnEditing { get; set; }

        void SetHorizontalAlignmentAcordingToRight2Left()
        {
            if (ForceLeftAlignOnEditing && Data != null)
            {
                _textBox.TextAlign = HorizontalAlignment.Left;
                return;
            }
            new TextDrawer("", GetRightToLeftText(), RightToLeftLayout, Multiline, Font, ForeColor,
                Alignment, true, true, System.Windows.Forms.Application.RenderWithVisualStyles).DoOnHorizontal(
                delegate { _textBox.TextAlign = HorizontalAlignment.Left; },
                delegate { _textBox.TextAlign = HorizontalAlignment.Center; },
                delegate { _textBox.TextAlign = HorizontalAlignment.Right; }, true);

        }
        internal override void AlignmentChanged()
        {
            SetHorizontalAlignmentAcordingToRight2Left();
        }

        #region TextBox

        void InitTextBox()
        {
            _password = new Property<bool>(delegate (bool value)
                                               {
                                                   _textBox.UseSystemPasswordChar = value;
                                               }, false);
            _acceptsReturn = new Property<bool>(delegate (bool value)
                                                    {
                                                        _textBox.AcceptsReturn = value;
                                                    }, false);
            _wordWrap = new Property<bool>(delegate (bool value)
                                               {
                                                   _textBox.WordWrap = value;
                                               }, true);
        }
        Property<bool> _acceptsReturn;
        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        [Doc.PropertyDocumentation("if this <This/>'s input can contain the enter character ")]
        public bool AcceptsReturn { get { return _acceptsReturn.Value; } set { _acceptsReturn.Value = value; } }
        Property<bool> _password;
        [Doc.PropertyDocumentation("if the input is a password and should be displays as one by the system")]
        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        public bool UseSystemPasswordChar
        {
            get { return _password.Value; }
            set
            {
                _password.Value = value;
                DoInvalidate();
            }
        }

        Property<bool> _wordWrap;

        internal override bool _GetNoWrap()
        {
            return !_wordWrap.Value;
        }

        [Doc.PropertyDocumentation("that this is a multiline text box control that automatically wraps words to the beginning of the next line when necessary.")]
        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        public bool WordWrap { get { return _wordWrap.Value; } set { _wordWrap.Value = value; } }
        #endregion

        internal void InternalForTestingCommitData()
        {
            _EndEditing(false);
        }

        internal void AssertInnerText(string expected)
        {
            Should.Equal(expected, _textBox.Text);
        }
        internal override void YouHaveDataAndRemoveDisplayedDataFromYourControl()
        {
            Text = "";
            _dataPresenter.Reset();
        }
        public override void InputCharByCommand(char c)
        {
            UserTypedForTesting(c);
        }


        internal void UserSetTextTo(string value)
        {
            SetInnerTextBoxText("");

            foreach (var c in value)
            {
                InputCharByCommand(c);
            }
            _valueWasChanged = true;

            Context.Current.UICommands.Flush(false);
        }
        /// <summary>
        /// supported only for simple formats
        /// </summary>
        /// 
        [Browsable(true), EditorBrowsable(EditorBrowsableState.Always), Editor("System.Windows.Forms.Design.ListControlStringCollectionEditor, System.Design, Version=2.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a", typeof(UITypeEditor)), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public System.Windows.Forms.AutoCompleteStringCollection AutoCompleteCustomSource
        {
            set
            {
                _textBox.AutoCompleteCustomSource = value;
            }
            get { return _textBox.AutoCompleteCustomSource; }
        }
        /// <summary>
        /// supported only for simple formats
        /// </summary>
        public System.Windows.Forms.AutoCompleteMode AutoCompleteMode
        {
            set
            {
                _textBox.AutoCompleteMode = value;
            }

            get { return _textBox.AutoCompleteMode; }
        }
        /// <summary>
        /// supported only for simple formats
        /// </summary>
        public System.Windows.Forms.AutoCompleteSource AutoCompleteSource
        {
            set
            {
                _textBox.AutoCompleteSource = value;
            }
            get { return _textBox.AutoCompleteSource; }
        }

        internal void AssertInnerTextboxColors(Color backColor, Color foreColor, string message)
        {
            _textBox.AssertColors(backColor, foreColor, message);
        }

        internal void AssertInnerTextboxColors(Color backColor, Color forecolor)
        {
            AssertInnerTextboxColors(backColor, forecolor, "");
        }

        internal void UserTypedForTesting(char c)
        {
            _HandleChar(c,
                () =>
                {
                    if (_expanded)
                        _expandedTextBox().UserTypedForTesting(c);
                    else
                        _textBox.UserTypedForTesting(c);
                });
        }
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _textBox.Dispose();
                if (ExpandedTextBoxContainer != null)
                    ExpandedTextBoxContainer.Dispose();
            }
        }

        public void Select(int startPosition, int length)
        {
            _textBox.DoSelect(startPosition, length);
        }

        public void SelectAll()
        {
            _textBox.SelectAll();
        }

        public string SelectedText
        {
            get
            {
                if (_expanded)
                    return _expandedTextBox().SelectedText;
                return _textBox.SelectedText;
            }
            set
            {
                if (_expanded)
                    _expandedTextBox().SelectedText = value;
                else
                    _textBox.SelectedText = value;
            }
        }

        public int SelectionLength
        {
            get
            {
                if (_expanded)
                    return _expandedTextBox().SelectionLength;
                return _textBox.SelectionLength;
            }
            set
            {
                if (_expanded)
                    _expandedTextBox().SelectionLength = value;
                else _textBox.SelectionLength = value;
            }
        }

        public int SelectionStart
        {
            get
            {
                if (_expanded)
                    return _expandedTextBox().SelectionStart;
                return _textBox.SelectionStart;
            }
            set
            {
                if (_expanded)
                    _expandedTextBox().SelectionStart = value;
                else _textBox.SelectionStart = value;
            }
        }
        internal void AssertInnerVisible(bool value)
        {
            if (IsHandleCreated)
                _textBox.VisibleShouldBe(value);
            else
                _innerTextBoxVisible.ShouldBe(value);
        }

        public event Action<char> InvalidChar;
        public event Action<string> InvalidInput;
        public event Action LengthExceeded;

        internal void DeleteKey()
        {
            _textBox.DeleteKey();
        }

        internal void AssertInnerTextBoxSelectionLength(int expected)
        {
            _textBox.SelectionLength.ShouldBe(expected);
        }

        internal void AssertSelection(int selectionStart, int selectionLength)
        {
            _textBox.SelectionStart.ShouldBe(selectionStart);
            _textBox.SelectionLength.ShouldBe(selectionLength);
        }

        internal void BackSpace()
        {
            _textBox.BackSpace();
        }

        internal protected void Paste(string text)
        {
            _textBox.Paste(text);
        }

        protected virtual string TranslatePaste(string text)
        {
            return text;
        }

        internal void AssertInnerReadOnly(bool b)
        {
            _textBox.AssertReadOnly(b);
        }

        internal void AssertInnerCursor(Cursor cursor)
        {
            _textBox.AssertCursor(cursor);
        }

        bool _showExpandButton = false;
        public bool ShowExpandButton
        {
            get { return _showExpandButton; }
            set
            {
                _showExpandButton = value;
                RefreshExpandButtonState();
            }
        }

        bool _expandButtonAlignedBeforeText = false;
        public bool ExpandButtonAlignedBeforeText
        {
            get { return _expandButtonAlignedBeforeText; }
            set
            {
                _expandButtonAlignedBeforeText = value;
                RepositionChildControls();
            }
        }

        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        public bool AllowLeaveUsingArrowsKeysInMultiline { get; set; }

        bool _allowLeaveUsingEnterKeysInMultiline = true;

        [Browsable(false)]
        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        public bool AllowLeaveUsingPageKeysInMultiline { get; set; }

        [Browsable(false)]
        [DefaultValue(true)]
        public bool AllowLeaveUsingEnterKeysInMultiline
        {
            get { return _allowLeaveUsingEnterKeysInMultiline; }
            set { _allowLeaveUsingEnterKeysInMultiline = value; }
        }

        TextBoxExpandButtonState _expandButtonState = new DummyTextBoxExpandButtonState();
        bool _hasConstant;
        bool _forceLeftToRightEditing;

        bool ExpandButtonShouldAppear()
        {
            if (_showExpandButton && (ExpandButtonVisibility == TextBoxExpandButtonVisibility.Always || _innerTextBoxVisible))
            {
                var expandButtonShouldAppear = false;
                expandButtonShouldAppear = DesignMode;
                _data.DoOnColumn(
                    c =>
                    {
                        if (c.CanYouExpand() || _actionsForControls.IsExpandable(this))
                            expandButtonShouldAppear = true;
                    }, () => { });
                return expandButtonShouldAppear;
            }
            return false;
        }

        [Browsable(false)]
        public TextBoxExpandButtonVisibility ExpandButtonVisibility { get; set; }

        void RefreshExpandButtonState()
        {
            var controlAddedOrRemoved = false;
            if (ExpandButtonShouldAppear())
            {
                _expandButtonState = _expandButtonState.ShowButton(
                    control =>
                    {
                        Controls.Add(control);
                        controlAddedOrRemoved = true;
                    }, () => _Raise(Command.Expand));
            }
            else
            {
                _expandButtonState = _expandButtonState.HideButton(
                    control =>
                    {
                        Controls.Remove(control);
                        controlAddedOrRemoved = true;
                    });
            }
            if (controlAddedOrRemoved)
                RepositionChildControls();
        }

        internal override bool BlockPaintByParent()
        {
            return _expandButtonState.BlockPaintByParent();
        }

        internal void AssertExpandButton(bool shown)
        {
            ExpandButtonShouldAppear().ShouldBe(shown);
        }

        public static InsertKeyMode InsertKeyMode { get; set; }

        internal override bool _ClearBeforeControlClickCommandAfterLeavingRow()
        {
            return true;
        }

        internal override bool _ShouldExpandOnDoubleClick()
        {
            return true;
        }

        internal override void RaiseSelectOnDoubleClick(Action raise)
        {
            raise();
        }

        public Form ExpandedTextBoxContainer { get; set; }

        public bool AutoExpandTextBox { get; set; }

        class ExpandedTextBoxContainerFormForExpand : FormForExpandingTextBox
        {
            TextBox _parent;

            public ExpandedTextBoxContainerFormForExpand(TextBox parent)
            {
                _parent = parent;
            }

            public void ShowPanel(Control withThisControl, Rectangle requestedArea)
            {
                if (_parent.ExpandedTextBoxContainer.MdiParent == null)
                {
                    var f = _parent.FindForm();
                    while (f != null && f.Parent != null && f.MdiParent == null)
                        f = f.Parent.FindForm();
                    if (f.MdiParent != null)
                        _parent.ExpandedTextBoxContainer.MdiParent = f.MdiParent;
                }
                _parent.ExpandedTextBoxContainer.MdiParent = _parent.FindForm().MdiParent;
                _parent.ExpandedTextBoxContainer.Controls.Clear();
                _parent.ExpandedTextBoxContainer.Controls.Add(withThisControl);
                withThisControl.Dock = DockStyle.Fill;
                _parent.ExpandedTextBoxContainer.FormClosing += ExpandedTextBoxContainer_FormClosing;
                _parent.ExpandedTextBoxContainer.Show();
            }

            void ExpandedTextBoxContainer_FormClosing(object sender, FormClosingEventArgs e)
            {
                e.Cancel = true;
                _parent.HideExpandedTextBox();
            }

            public void HidePanel()
            {
                _parent.ExpandedTextBoxContainer.Hide();
                _parent.ExpandedTextBoxContainer.FormClosing -= ExpandedTextBoxContainer_FormClosing;
            }
        }

        internal void ToggleExpandForTesting(FormForExpandingTextBox form)
        {
            ToggleExpand(form, false);
        }

        protected virtual char CharToLower(char c)
        {
            return Char.ToLowerInvariant(c);
        }
        protected virtual char CharToUpper(char c)
        {
            return Char.ToUpperInvariant(c);
        }

        char Mask.MaskHelper.CharToLower(char c)
        {
            return CharToLower(c);
        }

        char Mask.MaskHelper.CharToUpper(char c)
        {
            return CharToUpper(c);
        }

        [Browsable(false)]
        public bool ForceLeftToRightEditing
        {
            get { return _forceLeftToRightEditing; }
            set
            {
                _forceLeftToRightEditing = value;
                _RightToLeftChanged();
            }
        }

        public bool OverrideEditedValueOnColumnChange { get; set; }

        bool _trimReadOnlyNumberData = true;

        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        [DefaultValue(true)]
        public bool TrimReadOnlyNumberData
        {
            get { return _trimReadOnlyNumberData; }
            set
            {
                _trimReadOnlyNumberData = value;
                _textBox.SetTrimReadOnlyNumberData(value);
            }
        }

        public bool MaskInMultiline { get; set; }

        Property<Color> _focusedBackColor;
        Property<Color> _focusedForeColor;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public Color FocusedBackColor { get { return _focusedBackColor.Value; } set { _focusedBackColor.Value = value; } }

        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public Color FocusedForeColor { get { return _focusedForeColor.Value; } set { _focusedForeColor.Value = value; } }

        SchemeHelper<ColorScheme> _focusedColorScheme;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public ColorScheme FocusedColorScheme { get { return _focusedColorScheme.Value; } set { _focusedColorScheme.Value = value; } }

        Property<Color> _disabledBackColor;
        Property<Color> _disabledForeColor;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public Color DisabledBackColor { get { return _disabledBackColor.Value; } set { _disabledBackColor.Value = value; } }

        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public Color DisabledForeColor { get { return _disabledForeColor.Value; } set { _disabledForeColor.Value = value; } }

        SchemeHelper<ColorScheme> _disabledColorScheme;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public ColorScheme DisabledColorScheme { get { return _disabledColorScheme.Value; } set { _disabledColorScheme.Value = value; } }

        internal override PropertyDescriptor _DecorateProperty(PropertyDescriptor prop)
        {
            return _disabledColorScheme.DecorateProperty(_placeholderColorScheme.DecorateProperty(_focusedColorScheme.DecorateProperty(base._DecorateProperty(prop))));
        }

        internal override Color _GetBackColor(bool getOriginal)
        {
            return !Enabled && _disabledBackColor.Value != Color.Empty ? _disabledBackColor.Value : base._GetBackColor(getOriginal);
        }

        Property<string> _placeholderText = new Property<string>("");
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public string PlaceholderText { get { return _placeholderText.Value; } set { _placeholderText.Value = value; } }

        public event BindingEventHandler<StringBindingEventArgs> BindPlaceholderText
        {
            add { _binding.Add("PlaceholderText", () => PlaceholderText, x => PlaceholderText = x, value, false); }
            remove { _binding.Remove("PlaceholderText", value); }
        }

        internal override string _VirtualGetText()
        {
            var x = base._VirtualGetText();
            if (PlaceholderEnabled()) return _placeholderText.Value;
            return x;
        }

        Property<Color> _placeholderForeColor;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public Color PlaceholderForeColor { get { return _placeholderForeColor.Value; } set { _placeholderForeColor.Value = value; } }

        SchemeHelper<ColorScheme> _placeholderColorScheme;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public ColorScheme PlaceholderColorScheme { get { return _placeholderColorScheme.Value; } set { _placeholderColorScheme.Value = value; } }

        public event BindingEventHandler<ColorSchemeBindingEventArgs> BindPlaceholderColorScheme
        {
            add { _binding.Add("PlaceholderColorScheme", () => PlaceholderColorScheme, x => PlaceholderColorScheme = x, value); }
            remove { _binding.Remove("PlaceholderColorScheme", value); }
        }

        internal override Color _GetForeColor(bool getOriginal)
        {
            if (!Enabled && _disabledForeColor.Value != Color.Empty) return _disabledForeColor.Value;
            return !getOriginal && PlaceholderEnabled() ? _placeholderForeColor.Value : base._GetForeColor(getOriginal);
        }

        bool PlaceholderActive() { return _virtualParent.AllowPlaceholderTextForTextBox && _placeholderText.Value != ""; }
        bool PlaceholderEnabled() { return !_IsPrinting() && PlaceholderActive() && !_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode() && string.IsNullOrEmpty(base._VirtualGetText()); }

        internal override void _ValueChangedFromExpand()
        {
            _InvokeUIPlatformCommand(setInnerText);
        }

        [Browsable(false)]
        public bool AllowNewLineWithoutCR { get; set; }

        [Browsable(false)]
        public bool KeepSelectionWhenOpeningExpandedTextBox { get; set; }
        
        [Browsable(false)]
        public bool AllowFrontZOrder { get; set; }
    }

    public enum TextBoxExpandButtonVisibility
    {
        OnlyWhileFocused,
        Always
    }
}
