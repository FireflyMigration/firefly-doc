using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using Firefly.Box.Advanced;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.Designer;
using WizardOfOz.Witch.UI;
using Firefly.Box.Testing;

namespace Firefly.Box.UI
{
    /// <summary>
    /// Represents a standard Windows ListBox. 
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]
    [ToolboxBitmap(typeof(System.Windows.Forms.ListBox))]
#if NET6_0_OR_GREATER
    [System.ComponentModel.Designer(nameof(ListBox.ListBoxDesigner))]
#else
    [System.ComponentModel.Designer(typeof(ListBox.ListBoxDesigner))]
#endif
    public class ListBox : ListControlBase
    {
        class ListBoxDesigner : Firefly.Box.UI.Designer.ControlDesigner<ListBox>
        {
            public override void BuildDesigner(IDesignerBuilder builder)
            {
                ListControlBase.BuildDesigner(builder, () => Instance);
            }

        }

        internal override void NextTab()
        {
            UserSelectTab(SelectedIndex + 1);
        }
        internal override void PreviousTab()
        {
            UserSelectTab(SelectedIndex - 1);
        }
        void UserSelectTab(int i)
        {
            if (!ReadOnly)
            {
                if (SelectedIndex == i || _listBox.Items.Count == 0)
                    return;
                if (i < 0)
                    i = _listBox.Items.Count - 1;
                if (i >= _listBox.Items.Count)
                    i = 0;
                _RunBeforeUserStartsEditing();
                SelectedIndex = i;
            }
        }
        public ListBox()
        {
            EvaluateListViewStyle();
        }
        protected override System.Drawing.Size DefaultSize
        {
            get { return new System.Drawing.Size(120, 95); }
        }

        internal override Color _GetDefaultBackColor()
        {
            return SystemColors.Window;
        }

        internal override Color _GetDefaultForeColor()
        {
            return SystemColors.ControlText;
        }

        internal override ControlStyleInterface CreateStyleFrom(ControlStyle style)
        {
            ControlStyleInterface result = base.CreateStyleFrom(style);
            switch (style)
            {
                case ControlStyle.Raised:
                case ControlStyle.Sunken:
                    return new ListControlSunkenStyle(result);
                case ControlStyle.Standard:
                    return new ListControlStandartStyle(result);
                default:
                    return result;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            DoLayout();
            DoInvalidate();
        }
        protected override void OnLayout(System.Windows.Forms.LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            DoLayout();
            DoInvalidate();

        }
        internal override void _StyleChanged()
        {
            EvaluateListViewStyle();
        }
        internal override void _BorderChanged()
        {
            EvaluateListViewStyle();
        }
        void EvaluateListViewStyle()
        {
            switch (Style)
            {
                case ControlStyle.Flat:
                    switch (Border)
                    {
                        case ControlBorderStyle.None:
                            _listBox.BorderStyle = BorderStyle.None;
                            break;
                        default:
                            _listBox.BorderStyle = BorderStyle.FixedSingle;
                            break;
                    }
                    break;
                default:
                    _listBox.BorderStyle = BorderStyle.Fixed3D;
                    break;
            }
        }

        protected override void InitLayout()
        {
            base.InitLayout();

            _layoutInitialized = true;
            OnLayout(new System.Windows.Forms.LayoutEventArgs(this, null));
        }
        bool _layoutInitialized = false;
        void DoLayout()
        {
            if (!_layoutInitialized) return;
            SuspendLayout();
            _listBox.Width = this.Width;
            _listBox.Height = this.Height;
            this.Height = _listBox.Height;
            ResumeLayout();
        }
        [System.ComponentModel.DefaultValue(-1)]
        [WizardOfOz.Witch.UI.Designer.DataCategory]
        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SelectedIndex
        {
            get
            {
                return _listBox.SelectedIndex;
            }
            set
            {
                _listBox.SelectedIndex = value;
            }
        }
        internal void AssertList(params string[] values)
        {
            List<string> items = new List<string>();
            foreach (object o in _listBox.Items)
            {
                items.Add((string)o);
            }
            items.ShouldBeArray(values);

        }

        public SelectionMode SelectionMode
        {
            get { return _listBox.SelectionMode; }
            set
            {
                _listBox.SelectionMode = value;
                _source.MultiSelect = value == SelectionMode.MultiExtended || value == SelectionMode.MultiSimple;
            }
        }

        public System.Windows.Forms.ListBox.SelectedIndexCollection SelectedIndices
        {
            get { return _listBox.SelectedIndices; }
        }
        [Obfuscation(Exclude = true)]
        class WFListBox : System.Windows.Forms.ListBox, ListControlInterface
        {

            ListBox _parent;
            NonTrueTypeFontHelper _fontHelper;
            public WFListBox(ListBox parent)
            {

                _parent = parent;
                SetStyle(System.Windows.Forms.ControlStyles.SupportsTransparentBackColor, true);
                BorderStyle = BorderStyle.FixedSingle;
                //Dock = DockStyle.Fill;
                //Resize += delegate(object sender, EventArgs e) { _parent.Height = this.Height; };
                SelectedIndexChanged +=
                    delegate (object sender, EventArgs e)
                    {
                        _selectedIndexChangedRunner(UserChangedSelection);
                    };
                base.AutoSize = false;
                _fontHelper = new NonTrueTypeFontHelper(this, b => SetStyle(ControlStyles.UserPaint, b));

                this.DrawMode = DrawMode.OwnerDrawFixed;
                SetItemHeight();
                AllowDrop = true;
            }

            void SetItemHeight()
            {
                ItemHeight = FontHeight;
            }

            protected override void OnDrawItem(DrawItemEventArgs e)
            {
                base.OnDrawItem(e);

                e.DrawBackground();
                using (var wg = Firefly.Box.UI.GDI.Graphics.FromGraphics(e.Graphics))
                {
                    using (var drawer = new GUIDrawer(wg))
                    {
                        var bounds = e.Bounds;
                        bounds.Inflate(-2, 0);

                        if (BorderStyle == BorderStyle.Fixed3D)
                        {
                            if (_parent.Border == ControlBorderStyle.Thin)
                                bounds.Inflate(-1, 0);
                            else if (_parent.Border == ControlBorderStyle.Thick)
                                bounds.Inflate(-2, 0);
                        }

                        if (_parent.DesignMode)
                        {
                            var data = string.Empty;
                            if (_parent.Data != null)
                                data = _parent.Data.ToString().Trim();
                            if (e.Index >= 0)
                                data = string.Format("{0} (Context {1})", data, e.Index);
                            drawer.DrawString(data, e.Font, ForeColor, bounds, _parent._GetStandardStringDrawingProperties(false));
                        }
                        else if (e.Index >= 0)
                        {
                            Color foreColor;
                            if ((e.State & DrawItemState.Disabled).Equals(DrawItemState.Disabled))
                                foreColor = SystemColors.GrayText;
                            else if ((e.State & DrawItemState.Selected).Equals(DrawItemState.Selected))
                                foreColor = System.Drawing.SystemColors.HighlightText;
                            else
                                foreColor = ForeColor;

                            drawer.DrawString(((string)Items[e.Index]), e.Font, foreColor, bounds, _parent._GetStandardStringDrawingProperties(false));
                        }
                    }
                }
                e.DrawFocusRectangle();
            }

            void UserChangedSelection()
            {
                _parent._RunBeforeUserStartsEditing();
                _selecedIndexChanged();
            }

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

            protected override void OnHandleCreated(EventArgs e)
            {
                _fontHelper.OnHandleCreated(() => base.OnHandleCreated(e));
            }

            protected override void OnFontChanged(EventArgs e)
            {
                _fontHelper.OnFontChanged(() => base.OnFontChanged(e));
                SetItemHeight();
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) _fontHelper.Dispose();
                base.Dispose(disposing);
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams cp = base.CreateParams;
                    cp.ExStyle |= 0x00000004;
                    return cp;
                }
            }

            bool _readOnly = false;

            protected override bool AllowSelection
            {
                get
                {
                    return !_readOnly;
                }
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

            int[] ListControlInterface.GetSelectedInices()
            {
                var result = new List<int>();
                _parent._InvokeUIPlatformCommand(
                    () =>
                    {
                        foreach (int index in SelectedIndices)
                            result.Add(index);
                    });
                if (result.Count == 0)
                    result.Add(-1);
                return result.ToArray();
            }
            Action<Action> _selectedIndexChangedRunner = delegate (Action obj) { obj(); };
            void ListControlInterface.SetSelectedIndices(int[] values)
            {
                if (IsDisposed) return;
                if (values.Length == SelectedIndices.Count && Array.TrueForAll(values, i => SelectedIndices.Contains(i))) return;
                _selectedIndexChangedRunner = delegate (Action obj) { };
                try
                {
                    BeginUpdate();
                    SelectedIndices.Clear();
                    foreach (var i in values)
                    {
                        SelectedIndices.Add(i);
                    }
                    EndUpdate();

                }
                finally
                {
                    _selectedIndexChangedRunner = delegate (Action obj) { obj(); };
                }
            }

            bool _leftMouseDown;
            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);

                if (e.Button == System.Windows.Forms.MouseButtons.Left)
                {
                    _leftMouseDown = true;
                    UserChangedSelection();
                }
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                _leftMouseDown = false;
                base.OnMouseUp(e);
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);

                if (_leftMouseDown && e.Button == System.Windows.Forms.MouseButtons.Left && SelectedIndex >= 0)
                    _parent._DoDragDrop(o => o.SetData(SelectedItem));
                _leftMouseDown = false;
            }

            void ListControlInterface.Focus()
            {
                Select();
            }

            void ListControlInterface.SetReadOnly(bool value)
            {
                _readOnly = value;
            }

            protected override bool ProcessKeyEventArgs(ref Message m)
            {
                if (_readOnly) return true;
                return base.ProcessKeyEventArgs(ref m);
            }

            public void ResetOptions(string[] options)
            {
                if (IsDisposed) return;

                Items.Clear();
                Items.AddRange(options);
            }

            bool ListControlInterface.IsInputKey(Keys keys)
            {
                return IsInputKey(keys);
            }

            public int GetItemsCount()
            {
                return Items.Count;
            }

            event Action _selecedIndexChanged;

            void ListControlInterface.RegisterSelectedIndexObserver(Action observer)
            {
                _selecedIndexChanged += observer;
            }

            public void InvokeMouseWheel(HandledMouseEventArgs args)
            {
                OnMouseWheel(args);
            }

            protected override void OnDragEnter(DragEventArgs drgevent)
            {
                base.OnDragEnter(drgevent);
                _parent._OnDragEnter(drgevent);
            }

            protected override void OnDragDrop(DragEventArgs drgevent)
            {
                base.OnDragDrop(drgevent);
                _parent._Drop(drgevent, () => { });
            }
        }
        WFListBox _listBox;

        internal override ListControlInterface _control
        {
            get
            {
                if (_listBox != null)
                    return _listBox;
                _listBox = new WFListBox(this);
                AddInnerControl(_listBox);
                Controls.Add(_listBox);
                DoLayout();
                return _listBox;

            }
        }

        internal override bool _ConsumeListKeys()
        {
            return true;
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
                _listBox.Dispose();
        }

        internal void AssertFont(Font font)
        {

            Should.Equal(font.Name, _listBox.Font.Name);
            Should.Equal(font.Size, _listBox.Font.Size);
        }

        internal void AssertItems(params string[] args)
        {
            List<string> r = new List<string>();
            foreach (var item in _listBox.Items)
            {
                r.Add(item.ToString());
            }

            Should.Equal(args, r.ToArray());
        }

        internal override ControlLayer _GetLayer()
        {
            return NormalControlLayer.Instance;
        }


        internal void InvokeMouseWheelOnInnerControl(HandledMouseEventArgs args)
        {
            _listBox.InvokeMouseWheel(args);
        }

        internal override bool _ShowAttachedControls()
        {
            return base._ShowAttachedControls() || !_wasEverVisible;
        }

        bool _wasEverVisible;

        internal override void _OnVisibleChanged(bool visible)
        {
            base._OnVisibleChanged(visible);
            if (visible)
                _wasEverVisible = true;
        }

        [DefaultValue(false)]
        [WizardOfOz.Witch.UI.Designer.DataCategory]
        public bool TrimStartOfValues { get { return _source.TrimStartOfValues; } set { _source.TrimStartOfValues = value; } }
    }
}
