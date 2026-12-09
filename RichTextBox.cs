using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using Firefly.Box.Data.Advanced;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.Engine;
using System.ComponentModel;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;
using Firefly.Box.Testing;

namespace Firefly.Box.UI
{
    /// <summary>
    /// Represents a Windows rich text box control. 
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]

    [ToolboxBitmap(typeof(System.Windows.Forms.RichTextBox))]
    public class RichTextBox : InputControlBase
    {
        WFRichTextBox _textBox;
        DataRecomputeMonitor<string> _dataMonitor;

        Action _updateControl = delegate { };
        bool _suspendValueChange = false;

        public RichTextBox()
        {
            _textBox = new WFRichTextBox(this);
            _textBox.BorderStyle = BorderStyle.None;
            _textBox.RichTextShortcutsEnabled = true;
            this.Controls.Add(_textBox);
            _textBox.TextChanged += (a, b) =>
            {
                if (_suspendValueChange)
                    return;
                _ValueChangedWithoutCommitting();
            };
            _dataMonitor = new DataRecomputeMonitor<string>(SetInnerRtf, string.Empty);
            _rtf = new Property<string>(delegate (string value)
            {

            }, string.Empty);

            AddInnerControl(_textBox);
            AddKeyListener(Keys.Enter);
            AddKeyListener(Keys.Down);
            AddKeyListener(Keys.Up);
            AddKeyListener(Keys.Back);
        }
        public override void InputCharByCommand(char c)
        {
            _textBox.UserTypedForTesting(c);
        }

        internal override void _ReadOnlyChanged()
        {
            _textBox.ReadOnly = _GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode();
        }

        public int SelectionStart { get { return _textBox.SelectionStart; } set { _textBox.SelectionStart = value; } }
        public string SelectedText { get { return _textBox.SelectedText; } set { _textBox.SelectedText = value; } }

        public int SelectionLength { get { return _textBox.SelectionLength; } set { _textBox.SelectionLength = value; } }

        public void Select(int start, int length)
        {
            _textBox.Select(start, length);
        }

        public Font SelectionFont { get { return _textBox.SelectionFont; } set { _textBox.SelectionFont = value; } }
        public Color SelectionColor { get { return _textBox.SelectionColor; } set { _textBox.SelectionColor = value; } }

        class WFRichTextBox : RichTextBoxV5, TextBox.WFTextEditingControl
        {
            RichTextBox _parent;

            public WFRichTextBox(RichTextBox parent)
            {
                _parent = parent;
            }

            protected override void CreateHandle()
            {
                UseVersion41 = _parent.UseVersion41;
                base.CreateHandle();
            }

            public override Cursor Cursor
            {
                get
                {
                    if (this.Parent != null && this.Parent.Cursor != Cursors.Default)
                        return this.Parent.Cursor;
                    return ContainsFocus ? base.Cursor : Cursors.Default;
                }
                set
                {
                    base.Cursor = value;
                }
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x114 /* WM_HSCROLL */ && WordWrap && RightToLeft == RightToLeft.Yes) return;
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

            protected override void OnSelectionChanged(EventArgs e)
            {
                _parent._SetCutCopyEnabledOrDisabled();
            }

            bool _lockWhiteBackgroundForEditing;
            Color _backColor;
            protected override void OnGotFocus(EventArgs e)
            {
                base.OnGotFocus(e);

                if (!_parent._GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode())
                {
                    base.BackColor = SystemColors.Window;
                    _lockWhiteBackgroundForEditing = true;
                }
            }

            protected override void OnLostFocus(EventArgs e)
            {
                base.OnLostFocus(e);

                if (_lockWhiteBackgroundForEditing)
                {
                    base.BackColor = _backColor;
                    _lockWhiteBackgroundForEditing = false;
                }
            }

            public override System.Drawing.Color BackColor
            {
                get
                {
                    return base.BackColor;
                }
                set
                {
                    _backColor = value;
                    if (_lockWhiteBackgroundForEditing) return;
                    base.BackColor = value;
                }
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {

                if (!e.Control && !e.Alt && !e.Shift)
                {
                    switch (e.KeyCode)
                    {
                        case Keys.Down:
                            _parent._Raise(Command.PlaceCursorAtNextLineInMultiline);
                            e.Handled = true;
                            break;
                        case Keys.Up:
                            _parent._Raise(Command.PlaceCursorAtPreviousLineInMultiline);
                            e.Handled = true;
                            break;
                    }
                }
                if (!e.Handled)
                    base.OnKeyDown(e);
            }

            public void SendKey(Keys key, bool ctrlKey, bool shiftKey)
            {
                TextBox.SendKey(Handle, key, ctrlKey, shiftKey,
                    m =>
                    {
                        if (key == Keys.Return)
                        {
                            m.LParam = new IntPtr(0x001C0001);
                            DefWndProc(ref m);
                            m.Msg = 0x102;
                        }
                        DefWndProc(ref m);
                    });
            }
            internal void UserTypedForTesting(char c)
            {
                Context.Current.UICommands.Flush(false);
                var x = new System.Windows.Forms.KeyPressEventArgs(c);
                OnKeyPress(x);
                if (!char.IsControl(c) && !x.Handled)
                {
                    var t = Text;
                    var ss = SelectionStart;
                    t = t.Remove(ss, SelectionLength);
                    t = t.Insert(ss, c.ToString());
                    Text = t;
                    Select(ss + 1, 0);
                }
            }

            protected override bool IsInputKey(Keys keyData)
            {
                if ((keyData & Keys.KeyCode) == Keys.Enter) return true;
                return base.IsInputKey(keyData);
            }
        }


        internal override bool _ResizeToFitRtf()
        {
            return true;
        }

        void SetInnerRtf(string value)
        {
            if (value == null)
                _rtf.Value = string.Empty;
            else
                _rtf.Value = value.TrimEnd(' ');

            if (_IsPrinting()) return;
            _updateControl =
                delegate
                {
                    _suspendValueChange = true;
                    try
                    {
                        _textBox.Rtf = _rtf.Value;
                    }
                    catch
                    {
                        _textBox.Text = _rtf.Value;
                    }
                    _suspendValueChange = false;
                    _updateControl = delegate { };
                };
            _suspendManager.AddCommandForResume(() => _updateControl());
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

        protected override void CreateHandle()
        {
            _modifyCreateParams = cp =>
            {
                if (GetBackColorForInnerControls() == Color.Transparent)
                    cp.Style = cp.Style & ~0x02000000;
            };
            base.CreateHandle();
        }

        Action<CreateParams> _modifyCreateParams = delegate { };

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                _modifyCreateParams(cp);
                return cp;
            }
        }

        internal override bool BlockPaintByParent()
        {
            return GetBackColorForInnerControls() == Color.Transparent;
        }

        internal override bool _PaintRtfContent(PaintingHelper paintingHelper)
        {
            return _IsPrinting() || !paintingHelper.IncludeUICues() || GetBackColorForInnerControls() != Color.Transparent;
        }

        internal override void YouHaveDataAndRemoveDisplayedDataFromYourControl()
        {
            SetInnerRtf("");
        }

        public string Rtf
        {
            get
            {
                if (_isActiveControl)
                    return _textBox.Rtf;
                return _rtf.Value;
            }
        }
        internal string RtfForTesting { get { return _rtf.Value; } }
        internal Property<string> _rtf;
        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _textBox.Dispose();
            base.Dispose(disposing);
        }

        RichTextBoxData _data = RichTextBoxData.Null;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public RichTextBoxData Data
        {
            get
            {
                return _data;
            }
            set
            {
                _data = value ?? RichTextBoxData.Null;
                base.SetData(value);
                _dataMonitor.SetValue(_data, _data.GetRichData);
            }
        }

        internal override ControlLayer _GetLayer()
        {
            return NormalControlLayer.Instance;
        }

        internal override void _ClickedOnGrid(Action doNotSendMouseMessage)
        {
            doNotSendMouseMessage();
        }

        internal override void _BindProperties(WizardOfOz.Witch.UI.PropertyBinder binder)
        {
            binder.BindProperties(_dataMonitor);
            base._BindProperties(binder);
        }
        internal override void AddProperties(ControlBase.PropertiesCollector collector)
        {
            base.AddProperties(collector);
            collector.AddProperties(_rtf);
        }

        internal override void _VisitRichTextBox(Action<System.Windows.Forms.RichTextBox> doOnTextBox)
        {
            doOnTextBox(_textBox);
        }

        internal override void RefreshData()
        {
            _dataMonitor.ForceRecalculationAndUpdate();
        }

        internal override void InternalForceRecalculationAndUpdateYourState()
        {
            base.InternalForceRecalculationAndUpdateYourState();
            _dataMonitor.ForceRecalculationAndUpdate();
        }
        internal override void UpdateAfterTextChanged()
        {
            if (!_valueWasChanged)
                base.UpdateAfterTextChanged();
        }
        internal override void _UndoEditing()
        {
            _valueWasChanged = false;
            InternalForceRecalculationAndUpdateYourState();
            base._UndoEditing();
        }
        internal override void _EndEditing(bool delayValueChange)
        {
            if (_valueWasChanged)
            {
                var rtf = _InvokeUIPlatformFunc(() => _textBox.Rtf);
                _data.UserChangedValueTo(rtf);

                _valueWasChanged = false;
            }


        }

        internal override void RepositionChildControls()
        {
            System.Drawing.Rectangle rect = _GetAreaInsideBorder();
            _textBox.SetBounds(rect.Left, rect.Top, rect.Width, rect.Height);
        }

        internal override bool IsTextBox()
        {
            return true;
        }

        internal override bool _UseRtf()
        {
            return true;
        }

        internal override string _GetRtf()
        {
            return _rtf.Value;
        }

        internal override ControlStyle _GetDefaultControlStyle()
        {
            return ControlStyle.Standard;
        }

        protected override Size DefaultSize
        {
            get
            {
                return new System.Windows.Forms.RichTextBox().Size;
            }
        }

        internal override void _ActivateBeforeFocus()
        {
            if (OnEnterEditingSelectAllText && !_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode())
                _textBox.SelectAll();
        }

        internal override void _Focus()
        {
            _textBox.Select();
        }

        internal override bool _ShouldExpandOnDoubleClick()
        {
            return true;
        }

        internal override void VisitTextBox(DoOnTextBox doOnTextBox)
        {
            doOnTextBox(_textBox);
        }

        internal override void _EnableControlCommands()
        {
            base._EnableControlCommands();

            _EnableCommand(Command.UndoEditing, true);

            _EnableCommand(Command.Paste, !_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode());

            _EnableCommand(Command.PlaceCursorAtStartOfTextBox, true);
            _EnableCommand(Command.PlaceCursorAtEndOfTextBox, true);

            _EnableCommand(Command.PlaceCursorAtNextLineInMultiline, true);
            _EnableCommand(Command.PlaceCursorAtPreviousLineInMultiline, true);

            _EnableCommand(Command.InsertNewLineInMultiline, true);

            _SetCutCopyEnabledOrDisabled();
        }

        internal void _SetCutCopyEnabledOrDisabled()
        {
            _suspendManager.AddCommandForResume(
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

        internal override bool _ConsumeKey(Keys keys)
        {
            return false;
            return Array.IndexOf(new[] { Keys.Up, Keys.Down }, keys) != -1;
        }
        internal void TextShouldBe(string what)
        {
            _textBox.Text.ShouldBe(what);
        }
        public bool OnEnterEditingSelectAllText { get; set; }

        internal override void AlignmentChanged()
        {
            if (!IsHandleCreated) return;
            var x = _suspendValueChange;
            _suspendValueChange = true;
            try
            {
                GetTextDrawerForMeasurements().DoOnHorizontal(
                    () => _textBox.SelectionAlignment = HorizontalAlignment.Left,
                    () => _textBox.SelectionAlignment = HorizontalAlignment.Center,
                    () => _textBox.SelectionAlignment = HorizontalAlignment.Right, false);
            }
            finally
            {
                _suspendValueChange = x;
            }
        }

        bool _useVersion41 = true;
        public bool UseVersion41 { get { return _useVersion41; } set { _useVersion41 = value; } }

        internal override bool _UseRichTextVersion41()
        {
            return _useVersion41;
        }
    }
}