#if NET6_0_OR_GREATER
#if WINDOWS
#else
using System;
using System.Collections.Generic;
using System.Text;
using System.Drawing;
using Firefly.Box.UI.Advanced;
using System.ComponentModel;
using System.Collections;
using System.Globalization;
using System.ComponentModel.Design;
using System.Drawing.Design;
using Firefly.Box.Printing;
using System.CodeDom;
using System.Windows.Forms.VisualStyles;
using System.Threading;
using System.Drawing.Printing;
using System.Reflection;
using System.IO;

namespace System.Windows.Media.Imaging
{
    public class BmpBitmapEncoder
    {
        public List<BitmapFrame> Frames;
        public void Save(MemoryStream ms)
        {
            throw new NotImplementedException();
        }
    }
    public class BitmapFrame
    {
        public static BitmapFrame Create(object memoryStream)
        {
            throw new NotImplementedException();
        }
    }
} 

namespace System.Windows.Forms
{
    public enum TextDataFormat
    {
        Html
    }

    public enum MessageBoxOptions { RtlReading, RightAlign }


    public enum MessageBoxDefaultButton
    {
        Button1,
        Button2,
        Button3
    }
    public class Label : Control
    {
    }
    public class PictureBox : Control
    {
        public PictureBoxSizeMode SizeMode { get; set; }
    }
    public class RadioButton { }
    public enum SelectionMode
    {
        None = 0,
        One = 1,
        MultiSimple = 2,
        MultiExtended = 3
    }
    public class WebBrowser : Control
    {
        public bool IsWebBrowserContextMenuEnabled { get; set; }
        public bool WebBrowserShortcutsEnabled { get; set; }
        public string DocumentText { get; set; }
        public void Navigate(string text)
        {
        }
    }
    public class SplitContainer : Control
    {
        public Control Panel1, Panel2;

        public Orientation Orientation { get; set; }
        public int SplitterDistance { get; set; }
    }
    public enum Border3DStyle
    {
        RaisedOuter = 1,
        SunkenOuter = 2,
        RaisedInner = 4,
        Raised = 5,
        Etched = 6,
        SunkenInner = 8,
        Bump = 9,
        Sunken = 10,
        Adjust = 8192,
        Flat = 16394
    }
    //

    public enum Orientation
    {

        Horizontal = 0,

        Vertical = 1
    }
    public class CheckBox : Control
    {
        public CheckState CheckState;
        public event EventHandler CheckedChanged;
        public bool Checked;
    }
    public class ColumnStyle
    {
        private SizeType percent;
        private float v;

        public ColumnStyle(SizeType percent, float v)
        {
            this.percent = percent;
            this.v = v;
        }
    }
    public class RowStyle
    {
        private SizeType absolute;
        private float v;

        public RowStyle(SizeType absolute, float v)
        {
            this.absolute = absolute;
            this.v = v;
        }
    }
    public class TableLayoutRowStyleCollection
    {
        public void Add(RowStyle rowStyle)
        {
            throw new NotImplementedException();
        }
    }
    public enum SizeType
    {
        AutoSize = 0,
        Absolute = 1,
        Percent = 2
    }
    public class TableLayoutColumnStyleCollection
    {
        public void Add(ColumnStyle columnStyle)
        {
            throw new NotImplementedException();
        }
    }
    public class TableLayoutPanel : Control
    {
        public TableLayoutColumnStyleCollection ColumnStyles;
        public TableLayoutRowStyleCollection RowStyles;
        public int ColumnCount { get; set; }
        public int RowCount { get; set; }

        public void SetRowSpan(Control selectedListBox, int v)
        {
            throw new NotImplementedException();
        }

        public void SetColumnSpan(TableLayoutPanel tableLayoutBottomButtons, int v)
        {
            throw new NotImplementedException();
        }
    }
    public enum View
    {
        List,
        Details
    }
    public class ControlEventArgs
    {
        public Control Control { get; set; }
    }
    public class ImageList
    {

        public ImageListStreamer ImageStream;
        public Imagesc Images;
        private IContainer components;

        public ImageList(IContainer components = null)
        {
            this.components = components;
        }

        public class Imagesc
        {
            public void AddStrip(Bitmap bmp)
            {
                throw new NotImplementedException();
            }
            public void AddRange(params object[] args) { }

            public void SetKeyName(int v1, string v2)
            {
                throw new NotImplementedException();
            }
            public int Count;
            public void Add(object @class)
            {
                throw new NotImplementedException();
            }
        }

        public Size ImageSize { get; set; }
        public Color TransparentColor { get; set; }
        public ColorDepth ColorDepth { get; set; }
    }

    public enum RichTextBoxScrollBars
    {
        None = 0,
        Horizontal = 1,
        Vertical = 2,
        Both = 3,
        ForcedHorizontal = 17,
        ForcedVertical = 18,
        ForcedBoth = 19
    }
    public enum CheckState
    {
        Unchecked = 0,
        Checked = 1,
        Indeterminate = 2
    }
    public enum ColorDepth
    {
        Depth4Bit = 4,
        Depth8Bit = 8,
        Depth16Bit = 16,
        Depth24Bit = 24,
        Depth32Bit = 32
    }
    public class HelpProvider
    {
        public string HelpNamespace { get; set; }

        public void SetHelpNavigator(Form mdi, object tableOfContents)
        {
            throw new NotImplementedException();
        }
    }
    public class DataGridViewTextBoxColumn : DataGridViewColumn
    {
    }
    public class DataGridViewColumn : Control
    {
        public DataGridViewTextBoxCell CellTemplate { get; set; }
        public string DataPropertyName { get; set; }
    }
    public class DataGridViewTextBoxCell : Control
    {
    }
    public class Binding { }
    public class ControlBindingsCollection : ICollection<Binding>
    {
        public Binding this[int index] { get => null; set { } }
        public int Count => throw new NotImplementedException();

        public bool IsReadOnly => throw new NotImplementedException();

        public void Add(string v1, BindingSource logDataBindingSource, string v2, bool v3)
        {
            throw new NotImplementedException();
        }

        public void Add(Binding item)
        {
            throw new NotImplementedException();
        }

        public void Clear()
        {
            throw new NotImplementedException();
        }

        public bool Contains(Binding item)
        {
            throw new NotImplementedException();
        }

        public void CopyTo(Binding[] array, int arrayIndex)
        {
            throw new NotImplementedException();
        }

        public IEnumerator<Binding> GetEnumerator()
        {
            throw new NotImplementedException();
        }

        public bool Remove(Binding item)
        {
            throw new NotImplementedException();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            throw new NotImplementedException();
        }
    }
    public class Help
    {
        public static void ShowHelp(Form value, string fn, HelpNavigator helpNavigator, string helpKeyword)
        {
            throw new NotImplementedException();
        }
    }

    public class DataGridView : Control
    {
        public DataGridViewColumnHeadersHeightSizeMode ColumnHeadersHeightSizeMode;
        public bool AllowUserToResizeRows, AllowUserToAddRows, AllowUserToDeleteRows, AllowUserToOrderColumns, AllowUserToResizeColumns, CausesValidation, MultiSelect, ShowEditingIcon, ShowCellErrors, ShowRowErrors;
        public DataGridViewSelectionMode SelectionMode;

        public bool AutoGenerateColumns { get; set; }
        public object DataSource { get; set; }
        public List<object> Columns;
    }
    public enum DataGridViewColumnHeadersHeightSizeMode
    {
        AutoSize
    }
    public enum DataGridViewSelectionMode
    {
        FullRowSelect
    }

    public class Form : ContainerControl
    {

        protected virtual void OnClosed(EventArgs e) { }
        public Size MaximumSize;
        public event EventHandler FormClosed;
        public Rectangle RestoreBounds;
        public void Scale(SizeF s) { }
        public bool GetTopLevel() => false;
        protected virtual Rectangle GetScaledBounds(Rectangle bounds, SizeF factor, BoundsSpecified specified) => Rectangle.Empty;
        public bool ShowIcon, TopMost;
        public SizeGripStyle SizeGripStyle;
        public Size PreferredSize { get; set; }
        public bool ShowInTaskbar { get; set; }
        public Image BackgroundImage { get; set; }
        public DialogResult DialogResult;
        public event EventHandler Load;
        public SizeF AutoScaleDimensions;
        public event EventHandler Shown;
        public event EventHandler Activated;
        public DialogResult ShowDialog(params object[] x)
        {
            throw new NotImplementedException();
        }
        public FormWindowState WindowState;
        public FormBorderStyle FormBorderStyle { get; set; }
        public MenuStrip MainMenuStrip { get; set; }
        public Icon Icon { get; set; }
        public IEnumerable<Control> MdiChildren { get; set; }

        public FormStartPosition StartPosition;
        protected void CenterToParent() { }
        protected void CenterToScreen() { }

        public Form[] OwnedForms;

        public void PreProcessControlMessage(ref Message m)
        {
            throw new NotImplementedException();
        }
    }
    public class ColumnHeader : Control { }

    public class TreeViewEventArgs : EventArgs
    {

        public TreeNode Node { get; }
        public TreeViewAction Action { get; }
    }
    public enum TreeViewAction
    {
        Unknown = 0,
        ByKeyboard = 1,
        ByMouse = 2,
        Collapse = 3,
        Expand = 4
    }
    public class TreeNode
    {
        public string Name;
        public bool Checked;
        public int Level;
        public IntPtr Handle;
        public Color ForeColor;
        public TreeNodeCollection Nodes;
        public object Tag;
        public string Text, ToolTipText;

        public TreeNode(string key)
        {
        }
        public TreeNode()
        {
        }

        public TreeView TreeView { get; set; }
        public int ImageIndex { get; set; }
        public int SelectedImageIndex { get; set; }
        public TreeNode NextVisibleNode { get; set; }
        public TreeNode PrevVisibleNode { get; set; }
        public bool IsExpanded { get; set; }
        public TreeNode Parent { get; set; }
        public bool IsSelected { get; set; }
        public bool IsEditing { get; set; }

        public void Expand()
        {
            throw new NotImplementedException();
        }

        public void Collapse()
        {
            throw new NotImplementedException();
        }

        public void EnsureVisible()
        {
            throw new NotImplementedException();
        }

        public void EndEdit(bool v)
        {
            throw new NotImplementedException();
        }

        public void BeginEdit()
        {
            throw new NotImplementedException();
        }
    }
    public class TreeNodeCollection : IEnumerable, ICollection
    {
        public TreeNode this[int i] { get => null; set { } }
        public int Count;

        int ICollection.Count => throw new NotImplementedException();

        public bool IsSynchronized => throw new NotImplementedException();

        public object SyncRoot => throw new NotImplementedException();

        public bool Contains(object o) => false;
        public TreeNode Add(object text)
        {
            throw new NotImplementedException();
        }

        public void Remove(object node)
        {
            throw new NotImplementedException();
        }

        public void Clear()
        {
            throw new NotImplementedException();
        }

        public IEnumerator GetEnumerator()
        {
            throw new NotImplementedException();
        }

        public void Insert(int index, TreeNode uiNode)
        {
            throw new NotImplementedException();
        }

        public void CopyTo(Array array, int index)
        {
            throw new NotImplementedException();
        }

        public void AddRange(object treeNodeBridgeToTreeItems)
        {
            throw new NotImplementedException();
        }
    }
    public class ItemDragEventArgs : EventArgs
    {
        public ItemDragEventArgs(MouseButtons button) { }
        public ItemDragEventArgs(MouseButtons button, object item) { }

        public MouseButtons Button { get; }
        public object Item { get; }
    }
    public delegate void ItemDragEventHandler(object sender, ItemDragEventArgs e);
    public delegate void TreeViewCancelEventHandler(object sender, TreeViewCancelEventArgs e);
    public delegate void TreeViewEventHandler(object sender, TreeViewEventArgs e);
    public delegate void NodeLabelEditEventHandler(object sender, NodeLabelEditEventArgs e);
    public class NodeLabelEditEventArgs : EventArgs
    {
        public NodeLabelEditEventArgs(TreeNode node) { }
        public NodeLabelEditEventArgs(TreeNode node, string label) { }

        public bool CancelEdit { get; set; }
        public string Label { get; }
        public TreeNode Node { get; }
    }
    public class TreeView : Control
    {
        public bool FullRowSelect, HotTracking, ShowLines, ShowPlusMinus, ShowRootLines;
        public bool LabelEdit;
        public event NodeLabelEditEventHandler AfterLabelEdit;
        public event TreeViewEventHandler AfterExpand;
        public event TreeViewEventHandler AfterCollapse;
        public event TreeViewCancelEventHandler BeforeCollapse;
        public event TreeViewCancelEventHandler BeforeExpand;
        public event ItemDragEventHandler ItemDrag;
        public event TreeViewCancelEventHandler BeforeSelect;
        public event TreeNodeMouseClickEventHandler NodeMouseClick;
        protected virtual void OnBeforeExpand(TreeViewCancelEventArgs e) { }
        protected virtual void OnBeforeCollapse(TreeViewCancelEventArgs e) { }
        protected virtual void OnBeforeSelect(TreeViewCancelEventArgs e) { }
        public event TreeNodeMouseClickEventHandler NodeMouseDoubleClick;
        public TreeNodeCollection Nodes;
        public event TreeViewEventHandler AfterSelect;
        public TreeNode SelectedNode;
        public ImageList ImageList { get; set; }
        public bool HideSelection { get; set; }
        public int TabIndex { get; set; }

        public int ImageIndex { get; set; }
        public int SelectedImageIndex { get; set; }
        public bool ShowNodeToolTips { get; set; }
        public IComparer TreeViewNodeSorter { get; set; }

        public TreeNode GetNodeAt(Point p) => null;
        public TreeNode GetNodeAt(int x, int y)
        {
            throw new NotImplementedException();
        }

        public void Sort()
        {
            throw new NotImplementedException();
        }
    }
    public enum ToolStripItemAlignment
    {
        Right
    }
    public enum InsertKeyMode
    {
        Default = 0,
        Insert = 1,
        Overwrite = 2
    }
    public enum AutoScaleMode
    {
        None = 0,
        Font = 1,
        Dpi = 2,
        Inherit = 3
    }
    public enum Keys
    {
        Modifiers = -65536,
        None = 0,
        LButton = 1,
        RButton = 2,
        Cancel = 3,
        MButton = 4,
        XButton1 = 5,
        XButton2 = 6,
        Back = 8,
        Tab = 9,
        LineFeed = 10,
        Clear = 12,
        Return = 13,
        Enter = 13,
        ShiftKey = 16,
        ControlKey = 17,
        Menu = 18,
        Pause = 19,
        Capital = 20,
        CapsLock = 20,
        KanaMode = 21,
        HanguelMode = 21,
        HangulMode = 21,
        JunjaMode = 23,
        FinalMode = 24,
        HanjaMode = 25,
        KanjiMode = 25,
        Escape = 27,
        IMEConvert = 28,
        IMENonconvert = 29,
        IMEAccept = 30,
        IMEAceept = 30,
        IMEModeChange = 31,
        Space = 32,
        Prior = 33,
        PageUp = 33,
        Next = 34,
        PageDown = 34,
        End = 35,
        Home = 36,
        Left = 37,
        Up = 38,
        Right = 39,
        Down = 40,
        Select = 41,
        Print = 42,
        Execute = 43,
        Snapshot = 44,
        PrintScreen = 44,
        Insert = 45,
        Delete = 46,
        Help = 47,
        D0 = 48,
        D1 = 49,
        D2 = 50,
        D3 = 51,
        D4 = 52,
        D5 = 53,
        D6 = 54,
        D7 = 55,
        D8 = 56,
        D9 = 57,
        A = 65,
        B = 66,
        C = 67,
        D = 68,
        E = 69,
        F = 70,
        G = 71,
        H = 72,
        I = 73,
        J = 74,
        K = 75,
        L = 76,
        M = 77,
        N = 78,
        O = 79,
        P = 80,
        Q = 81,
        R = 82,
        S = 83,
        T = 84,
        U = 85,
        V = 86,
        W = 87,
        X = 88,
        Y = 89,
        Z = 90,
        LWin = 91,
        RWin = 92,
        Apps = 93,
        Sleep = 95,
        NumPad0 = 96,
        NumPad1 = 97,
        NumPad2 = 98,
        NumPad3 = 99,
        NumPad4 = 100,
        NumPad5 = 101,
        NumPad6 = 102,
        NumPad7 = 103,
        NumPad8 = 104,
        NumPad9 = 105,
        Multiply = 106,
        Add = 107,
        Separator = 108,
        Subtract = 109,
        Decimal = 110,
        Divide = 111,
        F1 = 112,
        F2 = 113,
        F3 = 114,
        F4 = 115,
        F5 = 116,
        F6 = 117,
        F7 = 118,
        F8 = 119,
        F9 = 120,
        F10 = 121,
        F11 = 122,
        F12 = 123,
        F13 = 124,
        F14 = 125,
        F15 = 126,
        F16 = 127,
        F17 = 128,
        F18 = 129,
        F19 = 130,
        F20 = 131,
        F21 = 132,
        F22 = 133,
        F23 = 134,
        F24 = 135,
        NumLock = 144,
        Scroll = 145,
        LShiftKey = 160,
        RShiftKey = 161,
        LControlKey = 162,
        RControlKey = 163,
        LMenu = 164,
        RMenu = 165,
        BrowserBack = 166,
        BrowserForward = 167,
        BrowserRefresh = 168,
        BrowserStop = 169,
        BrowserSearch = 170,
        BrowserFavorites = 171,
        BrowserHome = 172,
        VolumeMute = 173,
        VolumeDown = 174,
        VolumeUp = 175,
        MediaNextTrack = 176,
        MediaPreviousTrack = 177,
        MediaStop = 178,
        MediaPlayPause = 179,
        LaunchMail = 180,
        SelectMedia = 181,
        LaunchApplication1 = 182,
        LaunchApplication2 = 183,
        OemSemicolon = 186,
        Oem1 = 186,
        Oemplus = 187,
        Oemcomma = 188,
        OemMinus = 189,
        OemPeriod = 190,
        OemQuestion = 191,
        Oem2 = 191,
        Oemtilde = 192,
        Oem3 = 192,
        OemOpenBrackets = 219,
        Oem4 = 219,
        OemPipe = 220,
        Oem5 = 220,
        OemCloseBrackets = 221,
        Oem6 = 221,
        OemQuotes = 222,
        Oem7 = 222,
        Oem8 = 223,
        OemBackslash = 226,
        Oem102 = 226,
        ProcessKey = 229,
        Packet = 231,
        Attn = 246,
        Crsel = 247,
        Exsel = 248,
        EraseEof = 249,
        Play = 250,
        Zoom = 251,
        NoName = 252,
        Pa1 = 253,
        OemClear = 254,
        KeyCode = 65535,
        Shift = 65536,
        Control = 131072,
        Alt = 262144
    }
    public enum ControlStyles
    {
        SupportsTransparentBackColor,
        UserPaint,
        AllPaintingInWmPaint,
        Opaque,
        ResizeRedraw,
        Selectable,
        CacheText,
        OptimizedDoubleBuffer
    }
    public class ApplicationContext : IDisposable
    {
        public void Dispose()
        {
            throw new NotImplementedException();
        }

        public void ExitThread()
        {
            throw new NotImplementedException();
        }
    }
    public interface IWindowTarget
    {
        void OnHandleChange(IntPtr newHandle);
        void OnMessage(ref Message m);
    }
    public class Message
    {
        public IntPtr HWnd { get; set; }
        public int Msg { get; set; }
        public IntPtr WParam { get; set; }
        public IntPtr LParam { get; set; }
        public IntPtr Result { get; set; }

        public static Message Create(IntPtr hWnd, int msg, IntPtr wparam, IntPtr lparam) => null;



        public object GetLParam(Type cls) => null;


    }
    public class FlatButtonAppearance
    {

        public int BorderSize { get; set; }

        public Color BorderColor { get; set; }

        public Color CheckedBackColor { get; set; }

        public Color MouseDownBackColor { get; set; }

        public Color MouseOverBackColor { get; set; }
    }
    public enum FlatStyle
    {
        Standard,
        Flat
    }
    public class RadioButtonRenderer
    {
        public static void DrawRadioButton(Graphics obj, Point location, RadioButtonState radioButtonState)
        {
            throw new NotImplementedException();
        }
    }
    public class TabRenderer
    {
        public static void DrawTabItem(Graphics obj, Rectangle area1, Image image, Rectangle rectangle, bool v, TabItemState tabItemState)
        {
            throw new NotImplementedException();
        }

        public static void DrawTabItem(Graphics obj, Rectangle area1, TabItemState tabItemState)
        {
            throw new NotImplementedException();
        }

        public static void DrawTabPage(Graphics obj, Rectangle area)
        {
            throw new NotImplementedException();
        }
    }
    public class Cursors
    {
        public static Cursor Hand, Current, Default, AppStarting, Cross, Help, IBeam, No, SizeAll, SizeNESW, SizeNWSE, Arrow;

        public static Cursor SizeWE { get; set; }
        public static Cursor VSplit { get; set; }
        public static Cursor SizeNS { get; set; }
        public static Cursor WaitCursor { get; set; }
    }
    namespace VisualStyles
    {
        public class VisualStyleElement
        {
            public static class Header
            {
                public static class Item
                {
                    public static VisualStyleElement Normal { get; }
                    public static VisualStyleElement Hot { get; }
                    public static VisualStyleElement Pressed { get; }
                }
            }
            public static class Tab
            {
                public static class TabItem
                {
                    public static VisualStyleElement Normal { get; }
                }
            }


            public static class TextBox
            {
                public static class TextEdit
                {
                    public static VisualStyleElement Normal { get; }
                }
            }
            public static class Button
            {
                public static class GroupBox
                {
                    public static VisualStyleElement Normal { get; }
                }
                public static class CheckBox
                {
                    public static VisualStyleElement UncheckedNormal { get; }
                }
            }
            public string ClassName { get; }
            public int Part { get; }
            public int State { get; }
        }

        public class VisualStyleRenderer
        {
            private VisualStyleElement normal;

            public VisualStyleRenderer(params object[] x)
            {
                this.normal = normal;
            }

            public void DrawBackground(Graphics g, Rectangle a)
            {
                throw new NotImplementedException();
            }

            public Color GetColor(ColorProperty fillColor)
            {
                throw new NotImplementedException();
            }
        }
        public enum ColorProperty
        {
            BorderColor = 3801,
            FillColor = 3802,
            TextColor = 3803,
            EdgeLightColor = 3804,
            EdgeHighlightColor = 3805,
            EdgeShadowColor = 3806,
            EdgeDarkShadowColor = 3807,
            EdgeFillColor = 3808,
            TransparentColor = 3809,
            GradientColor1 = 3810,
            GradientColor2 = 3811,
            GradientColor3 = 3812,
            GradientColor4 = 3813,
            GradientColor5 = 3814,
            ShadowColor = 3815,
            GlowColor = 3816,
            TextBorderColor = 3817,
            TextShadowColor = 3818,
            GlyphTextColor = 3819,
            GlyphTransparentColor = 3820,
            FillColorHint = 3821,
            BorderColorHint = 3822,
            AccentColorHint = 3823
        }
    }

    public class Button : Control, IButtonControl
    {



        public ContentAlignment ImageAlign;
        public DialogResult DialogResult { get; set; }
        public FlatButtonAppearance FlatAppearance { get; set; }


        public void PerformClick() { }
        public virtual void NotifyDefault(bool value) { }
    }
    public interface IButtonControl
    {
        void PerformClick();
    }
    public class Cursor
    {
        public static Cursor Current, Default;
    }
    public enum AnchorStyles
    {
        Right, Bottom,
        Top,
        Left,
        None
    }
    public enum BorderStyle
    {
        None = 0,
        FixedSingle = 1,
        Fixed3D = 2
    }
    public enum ButtonState
    {
        Normal,
        Pushed,
        Inactive,
        Checked
    }
    public interface IDataObject
    {
        object GetData(string format, bool autoConvert);
        object GetData(string format);
        object GetData(Type format);
        bool GetDataPresent(string format, bool autoConvert);
        bool GetDataPresent(string format);
        bool GetDataPresent(Type format);
        string[] GetFormats(bool autoConvert);
        string[] GetFormats();
        void SetData(string format, bool autoConvert, object data);
        void SetData(string format, object data);
        void SetData(Type format, object data);
        void SetData(object data);
    }
    public class DataObject : IDataObject
    {
        public object GetData(string format, bool autoConvert)
        {
            throw new NotImplementedException();
        }

        public object GetData(string format)
        {
            throw new NotImplementedException();
        }

        public object GetData(Type format)
        {
            throw new NotImplementedException();
        }

        public bool GetDataPresent(string format, bool autoConvert)
        {
            throw new NotImplementedException();
        }

        public bool GetDataPresent(string format)
        {
            throw new NotImplementedException();
        }

        public bool GetDataPresent(Type format)
        {
            throw new NotImplementedException();
        }

        public string[] GetFormats(bool autoConvert)
        {
            throw new NotImplementedException();
        }

        public string[] GetFormats()
        {
            throw new NotImplementedException();
        }

        public void SetData(string format, bool autoConvert, object data)
        {
            throw new NotImplementedException();
        }

        public void SetData(string format, object data)
        {
            throw new NotImplementedException();
        }

        public void SetData(Type format, object data)
        {
            throw new NotImplementedException();
        }

        public void SetData(object data)
        {
            throw new NotImplementedException();
        }

        public void SetText(string x, object html = null)
        {
            throw new NotImplementedException();
        }
    }
    public class DragEventArgs : EventArgs
    {
        public DragEventArgs(IDataObject data, int keyState, int x, int y, DragDropEffects allowedEffect, DragDropEffects effect) { }

        public IDataObject Data { get; }
        public int KeyState { get; }
        public int X { get; }
        public int Y { get; }
        public DragDropEffects AllowedEffect { get; }
        public DragDropEffects Effect { get; set; }
    }
    public delegate void MouseEventHandler(object sender, MouseEventArgs e);
    public class PaintEventArgs : EventArgs, IDisposable
    {
        public PaintEventArgs(Graphics graphics, Rectangle clipRect) { }



        public Rectangle ClipRectangle { get; }
        public Graphics Graphics { get; }

        public void Dispose() { }
        protected virtual void Dispose(bool disposing) { }
    }

    public enum FormWindowState
    {
        Normal = 0,
        Minimized = 1,
        Maximized = 2
    }
    public sealed class InputLanguage
    {
        public static InputLanguage CurrentInputLanguage { get; set; }
        public static InputLanguage DefaultInputLanguage { get; }
        public static InputLanguageCollection InstalledInputLanguages { get; }
        public CultureInfo Culture { get; }
        public IntPtr Handle { get; }
        public string LayoutName { get; }

        public static InputLanguage FromCulture(CultureInfo culture) => null;
    }
    public sealed class LayoutEventArgs : EventArgs
    {
        public LayoutEventArgs(IComponent affectedComponent, string affectedProperty) { }
        public LayoutEventArgs(Control affectedControl, string affectedProperty) { }

        public IComponent AffectedComponent { get; }
        public Control AffectedControl { get; }
        public string AffectedProperty { get; }
    }
    public interface IContainerControl
    {
        Control ActiveControl { get; set; }

        bool ActivateControl(Control active);
    }
    public class InputLanguageCollection : ReadOnlyCollectionBase
    {
        public InputLanguage this[int index] { get { return null; } set { } }

        public bool Contains(InputLanguage value) => false;
        public void CopyTo(InputLanguage[] array, int index) { }
        public int IndexOf(InputLanguage value) => 0;
    }
    public enum DockStyle
    {
        None = 0,
        Top = 1,
        Bottom = 2,
        Left = 3,
        Right = 4,
        Fill = 5
    }
    public enum FormStartPosition
    {
        Manual = 0,
        CenterScreen = 1,
        WindowsDefaultLocation = 2,
        WindowsDefaultBounds = 3,
        CenterParent = 4
    }
    public class HelpNavigator
    {

        public static object TableOfContents { get; set; }
        public static HelpNavigator TopicId { get; set; }
    }
    public delegate void PaintEventHandler(object sender, PaintEventArgs e);
    public class MdiClient : Control
    {
    }
    public class HandledMouseEventArgs : MouseEventArgs
    {
        public HandledMouseEventArgs(MouseButtons button, int clicks, int x, int y, int delta) : base(button, clicks, x, y, delta) { }
        public HandledMouseEventArgs(MouseButtons button, int clicks, int x, int y, int delta, bool defaultHandledValue) : base(button, clicks, x, y, delta) { }

        public bool Handled { get; set; }
    }
    public class Screen
    {
        public static Screen PrimaryScreen;
        public static Screen FromControl(Control control) => null;
        public Rectangle WorkingArea { get; }
        public Rectangle Bounds { get; set; }
        public static IEnumerable<Screen> AllScreens { get; set; }

        public static Screen FromPoint(Point point) => null;
    }
    public class HScrollProperties : ScrollProperties
    {
        public HScrollProperties(ScrollableControl container) { }

        public bool Visible { get; set; }
    }
    public class ScrollProperties
    {
        public int Value, Maximum;
    }
    public abstract class LayoutEngine
    {
        protected LayoutEngine() { }

        public virtual void InitLayout(object child, BoundsSpecified specified) { }
        public virtual bool Layout(object container, LayoutEventArgs layoutEventArgs) => false;
    }
    public class CommonDialog : IDisposable
    {
        public DialogResult ShowDialog() => DialogResult.None;
        public virtual void Reset() { }
        protected virtual bool RunDialog(IntPtr hwndOwner) => false;
        protected virtual IntPtr HookProc(IntPtr hWnd, int msg, IntPtr wparam, IntPtr lparam) => IntPtr.Zero;

        public void Dispose()
        {
            throw new NotImplementedException();
        }
    }
    public class ColorDialog : CommonDialog
    {
        public Color Color;
        public bool FullOpen;


    }
    public class DateRangeEventArgs : EventArgs
    {
        public DateTime Start { get; }
        public DateTime End { get; }
    }
    public delegate void DateRangeEventHandler(object sender, DateRangeEventArgs e);
    public class MonthCalendar : Form
    {
        public DateTime SelectionEnd, SelectionStart;
        public SelectionRange1 SelectionRange;
        public class SelectionRange1
        {

            public DateTime Start;
        }
        public void UpdateBoldedDates() { }
        public event DateRangeEventHandler DateSelected;
        public bool ShowWeekNumbers { get; set; }
        public int MaxSelectionCount { get; set; }

        public void AddBoldedDate(DateTime dateTime)
        {
            throw new NotImplementedException();
        }

        public void RemoveBoldedDate(DateTime dateTime)
        {
            throw new NotImplementedException();
        }
    }
    public class FolderBrowserDialog : IDisposable
    {
        public DialogResult ShowDialog(params object[] x) => DialogResult.None;

        public void Dispose()
        {
            throw new NotImplementedException();
        }

        public string Description, SelectedPath;
        public bool ShowNewFolderButton;
    }
    public class OpenFileDialog
    {
        public string Title { get; set; }
        public string FileName { get; set; }
        public string Filter { get; set; }
        public string DefaultExt { get; set; }
        public string OverwritePrompt { get; set; }
        public bool RestoreDirectory { get; set; }
        public bool AddExtension { get; set; }

        public bool Multiselect, CheckFileExists;
        public string InitialDirectory;
        public string[] FileNames;

        public DialogResult ShowDialog() => DialogResult.None;
    }
    public class SaveFileDialog
    {
        public string Title { get; set; }
        public string FileName { get; set; }
        public string Filter { get; set; }
        public string DefaultExt { get; set; }
        public string InitialDirectory { get; set; }
        public bool OverwritePrompt { get; set; }
        public bool AddExtension { get; set; }
        public bool RestoreDirectory { get; set; }

        public DialogResult ShowDialog() => DialogResult.None;
    }
    public enum ToolStripItemDisplayStyle
    {
        Image
    }
    public class ToolStrip : Control

    {
        public ToolStripGripStyle GripStyle;
        protected virtual void OnItemAdded(ToolStripItemEventArgs e) { }
        protected virtual void OnItemRemoved(ToolStripItemEventArgs e) { }
        public ToolStripItemCollection Items { get; set; }
    }
    public class MessageBox
    {
        public static DialogResult Show(params object[] x)
        {
            throw new NotImplementedException();
        }
    }
    public enum PreProcessControlState
    {
        MessageProcessed = 0,
        MessageNeeded = 1,
        MessageNotNeeded = 2
    }
    public class PrintDialog : IDisposable
    {
        public PrinterSettings PrinterSettings { get; set; }
        public System.Drawing.Printing.PrintDocument Document;
        public bool UseEXDialog;

        public bool AllowSelection { get; set; }
        public bool AllowSomePages { get; set; }
        public bool ShowNetwork { get; set; }

        public void Dispose()
        {
            throw new NotImplementedException();
        }

        public DialogResult ShowDialog() => DialogResult.None;

    }
    public class FontDialog
    {
        public Font Font;
        public bool FullOpen;
        public DialogResult ShowDialog() => DialogResult.None;

    }
    public enum DialogResult
    {
        None = 0,
        OK = 1,
        Cancel = 2,
        Abort = 3,
        Retry = 4,
        Ignore = 5,
        Yes = 6,
        No = 7
    }
    public class KeyPressEventArgs : EventArgs
    {
        public KeyPressEventArgs(char keyChar) { }

        public char KeyChar { get; set; }
        public bool Handled { get; set; }
    }
    public enum ItemActivation
    {
        OneClick
    }
    public class TextBoxBase : Control
    {
        public HorizontalAlignment TextAlign { get; set; }
        public bool Multiline { get; set; }
    }
    public class ListBox : Control
    {
        public object SelectedItem;
        protected virtual bool AllowSelection { get; set; }
        public bool FormattingEnabled { get; set; }

        protected virtual void OnDrawItem(DrawItemEventArgs e) { }

        public void RefreshItems()
        {
            throw new NotImplementedException();
        }

        public int ItemHeight, FontHeight;
        public event EventHandler SelectedIndexChanged;
        public SelectionMode SelectionMode;
        public SelectedIndexCollection SelectedIndices;
        public int SelectedIndex;
        public class SelectedIndexCollection : IEnumerable
        {
            public int Count { get; set; }

            public IEnumerator GetEnumerator()
            {
                throw new NotImplementedException();
            }

            public void Add(int i)
            {
                throw new NotImplementedException();
            }

            public void Clear()
            {
                throw new NotImplementedException();
            }

            public bool Contains(int i)
            {
                throw new NotImplementedException();
            }
        }
        public ObjectCollection Items, SelectedItems;
        public class ObjectCollection : IEnumerable, ICollection
        {
            public object this[int i] { get => null; set { } }
            public int Count;

            int ICollection.Count => throw new NotImplementedException();

            public bool IsSynchronized => throw new NotImplementedException();

            public object SyncRoot => throw new NotImplementedException();

            public IEnumerator GetEnumerator()
            {
                throw new NotImplementedException();
            }

            public void Clear()
            {
                throw new NotImplementedException();
            }

            public void AddRange(object[] options)
            {
                throw new NotImplementedException();
            }

            public bool Contains(object item)
            {
                throw new NotImplementedException();
            }

            public void Add(object item)
            {
                throw new NotImplementedException();
            }

            public void CopyTo(Array array, int index)
            {
                throw new NotImplementedException();
            }

            public void RemoveAt(int i)
            {
                throw new NotImplementedException();
            }

            public void Insert(int v, object item)
            {
                throw new NotImplementedException();
            }

            public void Remove(object item)
            {
                throw new NotImplementedException();
            }
        }

    }
    public class Clipboard
    {
        public static string GetText() => "";

        public static bool ContainsText()
        {
            throw new NotImplementedException();
        }

        public static void SetText(string path)
        {
            throw new NotImplementedException();
        }

        public static void SetDataObject(DataObject dataObject)
        {
            throw new NotImplementedException();
        }

        public static void SetImage(Bitmap bp)
        {
            throw new NotImplementedException();
        }
    }
    public class KeyEventArgs : EventArgs
    {
        public KeyEventArgs(Keys keyData) { }

        public virtual bool Alt { get; }
        public bool Control { get; }
        public bool Handled { get; set; }
        public Keys KeyCode { get; }
        public int KeyValue { get; }
        public Keys KeyData { get; }
        public Keys Modifiers { get; }
        public virtual bool Shift { get; }
        public bool SuppressKeyPress { get; set; }
    }
    public class TextBox : TextBoxBase
    {



        public bool Multiline, ReadOnly;
        public void ScrollToCaret() { }
        public void SelectAll() { }

        public int GetLineFromCharIndex(int v)
        {
            throw new NotImplementedException();
        }
    }
    public class TreeViewCancelEventArgs : CancelEventArgs
    {
        private bool v;
        private TreeViewAction byMouse;

        public TreeViewCancelEventArgs(TreeNode node, bool v, TreeViewAction byMouse)
        {
            Node = node;
            this.v = v;
            this.byMouse = byMouse;
        }

        public TreeNode Node { get; }
        public TreeViewAction Action { get; }
    }
    public class RichTextBox : TextBox
    {
        public RichTextBoxScrollBars ScrollBars { get; set; }
        public event ContentsResizedEventHandler ContentsResized;
        public bool DetectUrls;
        public string Rtf;
        public bool RichTextShortcutsEnabled { get; set; }
        public Color SelectionColor { get; set; }
        public Font SelectionFont { get; set; }
        public int SelectionIndent { get; set; }
        public HorizontalAlignment SelectionAlignment { get; set; }
        public bool SelectionBullet { get; set; }
    }
    class PrintPreviewDialog
    {
    }
    public enum PushButtonState
    {
        Normal = 1,
        Hot = 2,
        Pressed = 3,
        Disabled = 4,
        Default = 5
    }
    public enum TabItemState
    {
        Normal = 1,
        Hot = 2,
        Selected = 3,
        Disabled = 4
    }
    public enum RadioButtonState
    {
        UncheckedNormal = 1,
        UncheckedHot = 2,
        UncheckedPressed = 3,
        UncheckedDisabled = 4,
        CheckedNormal = 5,
        CheckedHot = 6,
        CheckedPressed = 7,
        CheckedDisabled = 8
    }
    public enum ScrollBarState
    {
        Normal = 1,
        Hot = 2,
        Pressed = 3,
        Disabled = 4
    }

    public enum DrawItemState
    {
        None = 0,
        Selected = 1,
        Grayed = 2,
        Disabled = 4,
        Checked = 8,
        Focus = 16,
        Default = 32,
        HotLight = 64,
        Inactive = 128,
        NoAccelerator = 256,
        NoFocusRect = 512,
        ComboBoxEdit = 4096
    }
    public class DrawItemEventArgs : EventArgs
    {

        public Color BackColor { get; }
        public Rectangle Bounds { get; }
        public Font Font { get; }
        public Color ForeColor { get; }
        public Graphics Graphics { get; }
        public int Index { get; }
        public DrawItemState State { get; }

        public virtual void DrawBackground() { }
        public virtual void DrawFocusRectangle() { }
    }
    public class MeasureItemEventArgs : EventArgs
    {

        public Graphics Graphics { get; }
        public int Index { get; }
        public int ItemHeight { get; set; }
        public int ItemWidth { get; set; }
    }
    public enum ScrollBars
    {
        None = 0,
        Horizontal = 1,
        Vertical = 2,
        Both = 3
    }
    public class FormClosingEventArgs : CancelEventArgs
    {

        public CloseReason CloseReason { get; }
    }
    public delegate void FormClosingEventHandler(object sender, FormClosingEventArgs e);
    public enum CloseReason
    {
        None = 0,
        WindowsShutDown = 1,
        MdiFormClosing = 2,
        UserClosing = 3,
        TaskManagerClosing = 4,
        FormOwnerClosing = 5,
        ApplicationExitCall = 6
    }
    public enum ImageLayout
    {
        None = 0,
        Tile = 1,
        Center = 2,
        Stretch = 3,
        Zoom = 4
    }
    public class GroupBox
    {
    }
    public class ScrollEventArgs : EventArgs
    {

        public ScrollOrientation ScrollOrientation { get; }

        public int NewValue { get; set; }
        public int OldValue { get; }
    }
    public delegate void ScrollEventHandler(object sender, ScrollEventArgs e);
    public class ScrollBar : Control
    {
        public int SmallChange { get; set; }
        public event ScrollEventHandler Scroll;
        protected virtual CreateParams CreateParams { get; }
        protected virtual Size DefaultSize { get; }
        public event EventHandler ValueChanged;
        public int Value;
        public int Maximum { get; set; }
        public int Minimum { get; set; }
        public int LargeChange { get; set; }
    }
    public class HScrollBar : ScrollBar
    {

    }
    public enum ScrollOrientation
    {
        HorizontalScroll = 0,
        VerticalScroll = 1
    }
    public class TabControl
    {
    }
    public class VScrollBar : ScrollBar { }

    public delegate void ControlEventHandler(object sender, ControlEventArgs e);
    public class AutoCompleteStringCollection { }
    public delegate void KeyEventHandler(object sender, KeyEventArgs e);
    public class Splitter : Control
    {
        public int SplitPosition { get; set; }
        public int MinExtra { get; set; }
        public int MinSize { get; set; }
    }
    public delegate void InvalidateEventHandler(object sender, InvalidateEventArgs e);
    public class ImageListStreamer
    {
    }
    public class InvalidateEventArgs : EventArgs
    {


        public Rectangle InvalidRect { get; }
    }
    public delegate void KeyPressEventHandler(object sender, KeyPressEventArgs e);

    public delegate void DragEventHandler(object sender, DragEventArgs e);
    public delegate void LayoutEventHandler(object sender, LayoutEventArgs e);
    public enum ToolStripStatusLabelBorderSides
    {
        Left,
        Top,
        Right,
        Bottom
    }
    public enum ToolStripGripStyle
    {
        Hidden
    }
    public class Control : IDisposable, IComponent
    {
        public SizeF AutoScaleDimensions;
        public event KeyPressEventHandler KeyPress;
        public event DragEventHandler DragEnter;
        public bool CausesValidation;
        public ControlBindingsCollection DataBindings;
        protected virtual bool ProcessKeyPreview(ref System.Windows.Forms.Message m) => false;
        public bool DoubleBuffered;
        public event EventHandler Load;
        public Image Image { get; set; }
        public event EventHandler ForeColorChanged;
        public event LayoutEventHandler Layout;
        public event ControlEventHandler ControlRemoved;
        public event InvalidateEventHandler Invalidated;
        public event MouseEventHandler MouseWheel;
        public event EventHandler GotFocus;
        public event EventHandler LostFocus;
        protected virtual Cursor DefaultCursor => null;
        public int FontHeight;
        public bool TabStop;
        public virtual void ResetFont() { }
        public void PerformLayout()
        {

        }
        public event PaintEventHandler Paint;
        public event EventHandler Click;
        protected virtual void OnSelectionChanged(EventArgs e) { }
        public DrawMode DrawMode;
        public void ResumeLayout()
        {
        }
        protected virtual System.Windows.Forms.Control GetParentForComponent(System.ComponentModel.IComponent component) => null;
        public string Name;
        protected virtual ControlCollection CreateControlsInstance() => null;
        public event ControlEventHandler ControlAdded;
        public virtual Size GetPreferredSize(Size proposedSize) => Size.Empty;
        protected virtual void OnParentChanged(EventArgs e) { }
        protected virtual void OnDragOver(DragEventArgs drgevent) { }
        public bool ResizeRedraw { get; set; }
        public event EventHandler ParentChanged;

        public event KeyEventHandler KeyDown;
        protected virtual bool ShowFocusCues { get; set; }
        protected virtual void OnBackColorChanged(EventArgs e) { }
        protected virtual void OnClick(EventArgs e) { }
        public bool UseVisualStyleBackColor { get; set; }
        public virtual ImageLayout BackgroundImageLayout { get; set; }
        public event EventHandler MouseEnter;
        public event EventHandler Enter;
        public event EventHandler Leave;
        protected virtual void OnEnabledChanged(EventArgs e) { }
        public event FormClosingEventHandler FormClosing;
        protected virtual void OnControlAdded(System.Windows.Forms.ControlEventArgs e) { }
        protected virtual void OnControlRemoved(System.Windows.Forms.ControlEventArgs e) { }
        public void Show() { }
        public void Hide() { }
        protected virtual void OnGotFocus(EventArgs e) { }

        public int TextLength { get; set; }
        public void ScrollToCaret() { }
        public int GetFirstCharIndexOfCurrentLine() => 0;
        public void Copy() { }
        public void Paste() { }
        public void Cut() { }
        public void SelectAll() { }
        public virtual int GetCharIndexFromPosition(Point pt) => 0;
        public bool ShortcutsEnabled { get; set; }
        protected virtual void OnKeyUp(KeyEventArgs e) { }
        protected virtual void OnReadOnlyChanged(EventArgs e) { }
        public bool ReadOnly { get; set; }
        public bool AutoSize { get; set; }
        public bool UseSystemPasswordChar { get; set; }
        public bool WordWrap { get; set; }
        public bool AcceptsTab { get; set; }
        public bool Focused { get; set; }
        public bool AcceptsReturn { get; set; }
        public bool InvokeRequired { get; set; }
        public bool CanSelect { get; set; }
        public bool VScroll { get; set; }
        public bool HScroll { get; set; }
        public bool IsMdiContainer { get; set; }
        public bool MinimizeBox { get; set; }
        public bool MaximizeBox { get; set; }
        public bool Capture { get; set; }
        public bool DesignMode { get; set; }
        public bool Enabled { get; set; }
        public bool RightToLeftLayout { get; set; }
        public bool CanFocus { get; set; }
        public bool ContainsFocus { get; set; }
        public bool AutoScroll { get; set; }
        public bool IsMdiChild { get; set; }
        public bool TopLevel { get; set; }

        public int SelectionStart { get; set; }
        public int MaxLength { get; set; }
        public int SelectionLength { get; set; }
        public string SelectedText { get; set; }


        protected virtual ImeMode ImeModeBase { get; set; }
        public AutoCompleteMode AutoCompleteMode { get; set; }
        public AutoCompleteSource AutoCompleteSource { get; set; }
        public ScrollBars ScrollBars { get; set; }
        public AutoCompleteStringCollection AutoCompleteCustomSource { get; set; }
        public ContentAlignment TextAlign { get; set; }
        public ImeMode ImeMode;
        protected virtual void OnLostFocus(EventArgs e) { }
        protected virtual void OnMeasureItem(MeasureItemEventArgs e) { }
        public void Select(int a, int b) { }
        protected virtual void OnTextUpdate(EventArgs e) { }
        protected virtual bool ProcessKeyEventArgs(ref Message m) => false;
        public void BeginUpdate() { }
        public void EndUpdate() { }
        protected virtual void OnFontChanged(EventArgs e) { }

        public Graphics CreateGraphics() => null;
        public EventHandlerList Events;
        public event EventHandler TextChanged;
        protected virtual void OnTextChanged(EventArgs e) { }
        public void Paste(string s) { }
        protected virtual bool IsInputKey(Keys i) => false;
        protected virtual void OnKeyDown(System.Windows.Forms.KeyEventArgs e) { }
        protected virtual void OnKeyPress(System.Windows.Forms.KeyPressEventArgs e) { }
        public event EventHandler BackColorChanged;
        public Point AutoScrollPosition;
        public IButtonControl AcceptButton, CancelButton;
        public BorderStyle BorderStyle;
        public IAsyncResult BeginInvoke(Delegate method) => null;
        public object Invoke(Delegate method, params object[] args) => null;
        protected virtual void OnHelpRequested(HelpEventArgs hevent) { }
        public virtual Font Font { get; set; }
        public void Close()
        {
        }
        public void SendToBack() { }

        public HScrollProperties HorizontalScroll;
        public virtual LayoutEngine LayoutEngine { get; }
        protected virtual void OnCreateControl() { }
        public void SuspendLayout()
        {
        }
        public void ResumeLayout(bool x)
        {
        }
        public void UpdateStyles()
        {
        }
        protected virtual void OnPaintBackground(PaintEventArgs e) { }
        protected virtual void OnPrint(PaintEventArgs e) { }
        public virtual DockStyle Dock { get; set; }
        protected virtual void OnMouseLeave(EventArgs e) { }
        protected virtual void AdjustFormScrollbars(bool displayScrollbars) { }
        protected virtual void SetClientSizeCore(int x, int y) { }
        protected virtual void OnSizeChanged(EventArgs e) { }
        protected virtual void OnLayout(LayoutEventArgs levent) { }
        protected virtual void OnLoad(EventArgs e) { }

        protected virtual void OnClientSizeChanged(EventArgs e) { }

        protected virtual bool ProcessDialogChar(char charCode) => false;
        public void Select() { }
        public Control ActiveControl;
        public Padding Margin, Padding;
        protected virtual void OnPaint(System.Windows.Forms.PaintEventArgs e) { }
        protected virtual void OnMouseDown(MouseEventArgs e) { }
        protected virtual void OnMouseUp(MouseEventArgs e) { }
        public event EventHandler MouseCaptureChanged;
        protected virtual void OnMouseMove(MouseEventArgs e) { }
        protected virtual void OnHandleCreated(EventArgs e) { }
        public event MouseEventHandler MouseMove;
        public event EventHandler DoubleClick;
        public event MouseEventHandler MouseClick;
        protected virtual void OnResize(EventArgs e) { }
        protected virtual void OnMove(EventArgs e) { }
        public virtual void ResetForeColor() { }
        public virtual void ResetBackColor() { }
        protected virtual void OnParentRightToLeftChanged(EventArgs e) { }
        public object Tag;
        protected virtual void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified) { }
        public static Point MousePosition;
        public event MouseEventHandler MouseUp;
        public Point PointToClient(Point mousePosition)
        {
            throw new NotImplementedException();
        }
        public Point PointToScreen(Point p) => Point.Empty;
        public void OnDoubleClick(EventArgs eventArgs)
        {
            throw new NotImplementedException();
        }
        public event MouseEventHandler MouseDown;
        protected virtual void OnMouseClick(MouseEventArgs e) { }


        public void SetBounds(int v, int top, int width, int height)
        {
            throw new NotImplementedException();
        }
        public void SetStyle(params object[] args)
        {
        }
        public AnchorStyles Anchor;

        public FlatStyle FlatStyle;
        protected virtual void OnLocationChanged(EventArgs e) { }

        public static Color DefaultBackColor, DefaultForeColor;
        protected virtual bool ProcessCmdKey(ref Message msg, Keys keyData) { return false; }
        protected virtual void WndProc(ref Message m) { }
        public void Refresh() { }
        public virtual bool AllowDrop { get; set; }
        public bool ControlBox;

        protected virtual System.Drawing.Size DefaultSize
        {
            get; set;
        }
        public void DoDragDrop(IDataObject dragDropData, DragDropEffects all)
        {
            throw new NotImplementedException();
        }

        public virtual string Text { get; set; }
        public Rectangle RectangleToClient(Rectangle r) => Rectangle.Empty;
        public Rectangle RectangleToScreen(Rectangle r) => Rectangle.Empty;
        protected virtual void ScaleControl(SizeF factor, BoundsSpecified specified) { }
        protected virtual void OnActivated(EventArgs e) { }
        protected virtual Point ScrollToControl(System.Windows.Forms.Control activeControl) => Point.Empty;
        protected virtual Size SizeFromClientSize(Size clientSize) { return Size.Empty; }
        public virtual RightToLeft RightToLeft { get; set; }
        public Size ClientSize;
        public virtual Size MinimumSize { get; set; }
        public bool IsDisposed { get; set; }
        public Rectangle ClientRectangle, DisplayRectangle, Bounds;
        public bool IsHandleCreated { get; set; }
        public Control Parent;
        public Form Owner;
        public static MouseButtons MouseButtons;
        public bool Visible { get; set; }
        public event EventHandler VisibleChanged;
        protected virtual void OnVisibleChanged(EventArgs e) { }

        public event EventHandler MouseLeave;
        protected virtual void CreateHandle() { }

        public IntPtr Handle { get; set; }
        protected virtual bool ProcessDialogKey(Keys keyData)
        {
            return false;
        }
        public virtual ContextMenuStrip ContextMenuStrip { get; set; }
        public ControlCollection Controls;
        public class ControlCollection : IEnumerable, IList
        {
            private Firefly.Box.UI.GridColumn owner;

            public ControlCollection(Firefly.Box.UI.GridColumn owner)
            {
                this.owner = owner;
            }

            public int IndexOf(object o) => 0;
            public int Count { get; set; }

            public bool IsFixedSize => throw new NotImplementedException();

            public bool IsReadOnly => throw new NotImplementedException();

            public bool IsSynchronized => throw new NotImplementedException();

            public object SyncRoot => throw new NotImplementedException();

            object IList.this[int index] { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

            public int GetChildIndex(Control controlBase)
            {
                throw new NotImplementedException();
            }
            public Control this[int index] { get { return null; } }

            public void CopyTo(Control[] controlArray1, int v)
            {
                throw new NotImplementedException();
            }

            public virtual IEnumerator GetEnumerator()
            {
                throw new NotImplementedException();
            }

            public void Add(Control dummyControl, int v = 0)
            {
                throw new NotImplementedException();
            }

            public bool Contains(Control form)
            {
                throw new NotImplementedException();
            }

            public void SetChildIndex(Control form, int v)
            {
                throw new NotImplementedException();
            }

            public virtual bool ContainsKey(string key) => false;

            public void Clear()
            {
                throw new NotImplementedException();
            }

            public void Remove(Control control)
            {
                throw new NotImplementedException();
            }

            public void Add(Control selectedListBox, int v1, int v2)
            {
                throw new NotImplementedException();
            }

            public void AddRange(Control[] controls)
            {
                throw new NotImplementedException();
            }

            public void Add(object toolStrip1)
            {
                throw new NotImplementedException();
            }

            public void Remove(ToolStrip menuControl)
            {
                throw new NotImplementedException();
            }

            int IList.Add(object value)
            {
                throw new NotImplementedException();
            }

            public bool Contains(object value)
            {
                throw new NotImplementedException();
            }

            public void Insert(int index, object value)
            {
                throw new NotImplementedException();
            }

            public void Remove(object value)
            {
                throw new NotImplementedException();
            }

            public void RemoveAt(int index)
            {
                throw new NotImplementedException();
            }

            public void CopyTo(Array array, int index)
            {
                throw new NotImplementedException();
            }
        }
        public event EventHandler LocationChanged;
        public event EventHandler SizeChanged;
        public event EventHandler Disposed;

        protected void UpdateBounds(int x, int y, int width, int height, int clientWidth, int clientHeight) { }

        protected void UpdateBounds(int x, int y, int width, int height) { }
        public virtual Cursor Cursor { get; set; }
        public Form FindForm() { return null; }
        public void Update() { }
        public Point Location { get; set; }
        protected virtual void Dispose(bool disposing) { }
        public Size Size;
        public static Form ActiveForm;
        public void Activate() { }
        public static Control FromHandle(IntPtr handle) { return null; }

        public void Focus()
        {
            throw new NotImplementedException();
        }
        public static Font DefaultFont;
        public void Invalidate(params object[] args) { }
        protected virtual void DefWndProc(ref Message m) { }
        protected virtual void OnMouseWheel(MouseEventArgs e) { }
        public event EventHandler Move;
        public event EventHandler Resize;
        public Control MdiParent;
        public Form ActiveMdiChild;
        public void BringToFront() { }
        public virtual Color BackColor { get; set; }
        public virtual Color ForeColor { get; set; }
        public int Height, Width, Left, Top, TabIndex, Right, Bottom;

        public IWindowTarget WindowTarget;
        protected virtual void InitLayout() { }

        protected virtual void OnMouseCaptureChanged(EventArgs e) { }
        protected virtual void OnInvalidated(InvalidateEventArgs e)
        {
        }
        public static Keys ModifierKeys;

        protected virtual bool ProcessMnemonic(char charCode) { return false; }
        protected virtual void OnDragDrop(DragEventArgs drgevent) { }
        protected virtual void OnDragEnter(DragEventArgs drgevent) { }

        public void PerformLayout(Control controlBase, string v)
        {
            throw new NotImplementedException();
        }
        public void RecreateHandle() { }

        public void Dispose()
        {
            
        }

        protected virtual CreateParams CreateParams { get; }
        public ISite Site { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
        public Control TopLevelControl { get; set; }

        protected static bool IsMnemonic(char c, string text)
        {
            throw new NotImplementedException();
        }

        public bool Contains(Control control)
        {
            throw new NotImplementedException();
        }

        public Control GetContainerControl()
        {
            throw new NotImplementedException();
        }

        public static Control FromChildHandle(IntPtr hwnd)
        {
            throw new NotImplementedException();
        }

        public PreProcessControlState PreProcessControlMessage(ref Message message1)
        {
            throw new NotImplementedException();
        }

        public bool ActivateControl(Control control)
        {
            throw new NotImplementedException();
        }

        public Control GetChildAtPoint(Point point)
        {
            throw new NotImplementedException();
        }
    }
    public class KeysConverter
    {
        public Keys ConvertFromString(string hotkey)
        {
            throw new NotImplementedException();
        }

        public string ConvertToString(Keys k)
        {
            throw new NotImplementedException();
        }
    }
    public class ToolStripSeparator : ToolStripItem
    {
    }
    public class ToolStripLabel : ToolStripItem { }
    public class NumericUpDown : ToolStripItem
    {
        public int Minimum;
        public int Maximum;
        public int Value;
        public event EventHandler ValueChanged;
    }
    public enum FormBorderStyle
    {
        None = 0,
        FixedSingle = 1,
        Fixed3D = 2,
        FixedDialog = 3,
        Sizable = 4,
        FixedToolWindow = 5,
        SizableToolWindow = 6
    }
    public class Padding
    {
        public static Padding Empty;
        public Padding(params object[] a) { }
        public int Left, Top, Horizontal, Vertical;

        public int Right { get; set; }
        public int Bottom { get; set; }
    }
    public class ContainerControl : Control
    {
        public AutoScaleMode AutoScaleMode;
    }
    public class ScrollableControl : Control
    {
        public Point AutoScrollPosition;

    }
    public class HelpEventArgs : EventArgs
    {
        public HelpEventArgs(Point mousePos) { }

        public Point MousePos { get; }
        public bool Handled { get; set; }
    }
    public class ToolStripManager
    {
        internal static bool IsShortcutDefined(Keys keyData) => false;

    }
    public class SystemInformation
    {
        public static int MouseWheelScrollDelta, MouseWheelScrollLines, DoubleClickTime, HorizontalScrollBarHeight, VerticalScrollBarWidth;
        public static Size DoubleClickSize;
        public static Size DragSize { get; }
        public static int VerticalScrollBarThumbHeight { get; set; }
        public static Size FrameBorderSize { get; set; }
        public static int CaptionHeight { get; set; }
    }


    public class MouseEventArgs : EventArgs
    {
        public MouseEventArgs(MouseButtons button, int clicks, int x, int y, int delta) { }

        public MouseButtons Button { get; }
        public int Clicks { get; }
        public int X { get; }
        public int Y { get; }
        public int Delta { get; }
        public Point Location { get; }
    }
    public class Panel : Control
    {
    }
    public class CreateParams
    {
        public CreateParams() { }

        public string ClassName { get; set; }
        public string Caption { get; set; }
        public int Style { get; set; }
        public int ExStyle { get; set; }
        public int ClassStyle { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public IntPtr Parent { get; set; }
        public object Param { get; set; }


    }



    public enum AutoCompleteMode
    {
        Append,
        Suggest
    }
    public enum AutoCompleteSource
    {
        ListItems,
        FileSystem
    }
    public class AutocOmpleteStringCollection { }


    public enum MouseButtons
    {
        Left, Right, None, Middle
    }
    public enum DragDropEffects
    {
        All,
        None,
        Link
    }
    public class ToolTip
    {
        public void Show(string text, Control grid, Point pos, int autoPopDelay)
        {
            throw new NotImplementedException();
        }
        public ToolTip(object x = null)
        {
        }
        public int AutoPopDelay;
        public bool OwnerDraw;
        public event Action<Object, DrawTooltipEventArgs> Draw;
        public void SetToolTip(Control control, string? caption) { }
        public string GetToolTip(Control control) { return ""; }
        public void Hide(object win) { }
        public void Dispose() { }
    }
    public delegate void TreeNodeMouseClickEventHandler(object sender, TreeNodeMouseClickEventArgs e);
    public class TreeNodeMouseClickEventArgs : MouseEventArgs
    {
        public TreeNodeMouseClickEventArgs(MouseButtons button, int clicks, int x, int y, int delta) : base(button, clicks, x, y, delta)
        {
        }

        public TreeNode Node { get; }
    }

    public enum CheckBoxState
    {
        MixedNormal,
        MixedDisabled,
        CheckedDisabled,
        CheckedNormal,
        UncheckedNormal,
        UncheckedDisabled,
        UncheckedPressed,
        CheckedHot,
        CheckedPressed,
        MixedHot,
        MixedPressed
    }
    public class DataFormats
    {
        public static readonly string Text;
        public static readonly string Serializable;
        public static readonly string StringFormat;
        public static readonly string CommaSeparatedValue;
        public static readonly string Rtf;
        public static readonly string Html;
        public static readonly string Locale;
        public static readonly string FileDrop;
        public static readonly string WaveAudio;
        public static readonly string Riff;
        public static readonly string PenData;
        public static readonly string OemText;
        public static readonly string Tiff;
        public static readonly string Dif;
        public static readonly string SymbolicLink;
        public static readonly string MetafilePict;
        public static readonly string EnhancedMetafile;
        public static readonly string Bitmap;
        public static readonly string Dib;
        public static readonly string UnicodeText;
        public static readonly string Palette;

        public static Format GetFormat(int id) { return null; }
        public static Format GetFormat(string format) { return null; }

        public class Format
        {
            public Format(string name, int id) { }

            public string Name { get; }
            public int Id { get; }
        }
    }

    public class TextRenderer
    {
        public static void DrawText(params object[] data) { }
    }
    public enum TextFormatFlags
    {
        Default = 0,
        Left = 0,
        Top = 0,
        GlyphOverhangPadding = 0,
        HorizontalCenter = 1,
        Right = 2,
        VerticalCenter = 4,
        Bottom = 8,
        WordBreak = 16,
        SingleLine = 32,
        ExpandTabs = 64,
        NoClipping = 256,
        ExternalLeading = 512,
        NoPrefix = 2048,
        Internal = 4096,
        TextBoxControl = 8192,
        PathEllipsis = 16384,
        EndEllipsis = 32768,
        ModifyString = 65536,
        RightToLeft = 131072,
        WordEllipsis = 262144,
        NoFullWidthCharacterBreak = 524288,
        HidePrefix = 1048576,
        PrefixOnly = 2097152,
        PreserveGraphicsClipping = 16777216,
        PreserveGraphicsTranslateTransform = 33554432,
        NoPadding = 268435456,
        LeftAndRightPadding = 536870912
    }
    public enum MessageBoxButtons
    {
        OK = 0,
        OKCancel = 1,
        AbortRetryIgnore = 2,
        YesNoCancel = 3,
        YesNo = 4,
        RetryCancel = 5
    }
    public enum MessageBoxIcon
    {
        None = 0,
        Hand = 16,
        Stop = 16,
        Error = 16,
        Question = 32,
        Exclamation = 48,
        Warning = 48,
        Asterisk = 64,
        Information = 64
    }
    public class StatusStrip : ToolStrip
    {
        public bool SizingGrip { get; set; }
    }
    public class ContextMenuStrip : ToolStrip
    {
        public event EventHandler Opened;
        public Control SourceControl;
        public void Dispose()
        {
            throw new NotImplementedException();
        }
        public ToolStripItemCollection Items;
        public ToolStripItemCollection DisplayedItems;
        public void SetDisplayedItems() { }
        private IContainer container;

        public ContextMenuStrip(IContainer container)
        {
            this.container = container;
        }
        public event CancelEventHandler Opening;
        protected virtual void OnOpening(System.ComponentModel.CancelEventArgs e) { }

        public void Show(Point point)
        {
            throw new NotImplementedException();
        }

        public ContextMenuStrip()
        {
        }
    }
    public class ToolStripItemCollection : IEnumerable, ICollection
    {
        public int IndexOf(object item) => 0;
        public int Count;
        public ToolStripItem this[int x] { get => null; set { } }

        public bool IsSynchronized => throw new NotImplementedException();

        public object SyncRoot => throw new NotImplementedException();

        int ICollection.Count => throw new NotImplementedException();

        public ToolStripItem Add(params object[] args) => null;
        public ToolStripItem Add(string x, Image y, EventHandler e) => null;
        public void AddRange(ToolStripItem[] args)
        {
        }

        public void Clear()
        {
            throw new NotImplementedException();
        }

        public void CopyTo(Array array, int index)
        {
            throw new NotImplementedException();
        }

        public IEnumerator GetEnumerator()
        {
            throw new NotImplementedException();
        }

        public void Insert(int v, ToolStripItem x)
        {
            throw new NotImplementedException();
        }

        public void Remove(ToolStripItem i)
        {
            throw new NotImplementedException();
        }
    }

    public enum ImeMode
    {
        Off,
        Hiragana,
        Katakana,
        KatakanaHalf,
        AlphaFull,
        Alpha,
        NoControl
    }
    public class Timer : IDisposable
    {
        public long interval;
        private IContainer components;

        public Timer(IContainer components)
        {
            this.components = components;
        }
        public Timer()
        {
        }

        public void Dispose()
        {
            throw new NotImplementedException();
        }
        public object Tag { get; set; }
        public virtual bool Enabled { get; set; }
        public int Interval { get; set; }

        public event EventHandler Tick;

        public void Start() { }
        public void Stop() { }

    }

    public enum DrawMode
    {
        Normal = 0,
        OwnerDrawFixed = 1,
        OwnerDrawVariable = 2
    }
    public enum ComboBoxStyle
    {
        Simple = 0,
        DropDown = 1,
        DropDownList = 2
    }
    public class ComboBox : Control
    {
        public object SelectedItem;


        public event EventHandler DropDown, DropDownClosed, SelectedValueChanged;
        public bool DroppedDown, IntegralHeight, Created;
        public DrawMode DrawMode;
        public int PreferredHeight, MaxDropDownItems, SelectedIndex, DropDownHeight, ItemHeight;
        public ComboBoxStyle DropDownStyle;
        protected virtual void OnDrawItem(DrawItemEventArgs e) { }
        protected virtual void OnSelectedIndexChanged(EventArgs e) { }
        protected virtual void OnDropDown(EventArgs e) { }

        public ObjectCollection Items, SelectedItems;

        public bool FormattingEnabled { get; set; }


        public class ObjectCollection
        {
            public int Count;
            public object this[int i] { get => null; set { } }

            public void Add(object delimiterListItem)
            {
                throw new NotImplementedException();
            }

            public void AddRange(object[] itemsToAdd1)
            {
                throw new NotImplementedException();
            }

            public void Clear()
            {
                throw new NotImplementedException();
            }
        }

    }
    public class ControlPaint
    {
        public static void DrawButton(Graphics g, Rectangle rect, ButtonState buttonState)
        {
            throw new NotImplementedException();
        }

        public static void DrawFocusRectangle(Graphics g, Rectangle r)
        {
            throw new NotImplementedException();
        }

        public static void DrawImageDisabled(Graphics g, Image image1, int v1, int v2, Color buttonFace)
        {
            throw new NotImplementedException();
        }

        public static void DrawBorder3D(Graphics graphics, Rectangle clientRectangle, Border3DStyle raised)
        {
            throw new NotImplementedException();
        }



        public static void DrawCheckBox(Graphics g, Rectangle a, ButtonState buttonState)
        {
            throw new NotImplementedException();
        }



        public static void DrawMixedCheckBox(Graphics g, Rectangle a, ButtonState buttonState)
        {
            throw new NotImplementedException();
        }

        public static void DrawScrollButton(Graphics g, Rectangle rect, object up, ButtonState buttonState)
        {
            throw new NotImplementedException();
        }

        public static void DrawScrollButton(Graphics g, Rectangle rectangle, ScrollButton scrollButton, ButtonState buttonState)
        {
            throw new NotImplementedException();
        }
    }
    public enum ScrollButton
    {
        Up = 0,
        Min = 0,
        Down = 1,
        Left = 2,
        Right = 3,
        Max = 3
    }
    public enum ScrollBarArrowButtonState
    {
        UpNormal = 1,
        UpHot = 2,
        UpPressed = 3,
        UpDisabled = 4,
        DownNormal = 5,
        DownHot = 6,
        DownPressed = 7,
        DownDisabled = 8,
        LeftNormal = 9,
        LeftHot = 10,
        LeftPressed = 11,
        LeftDisabled = 12,
        RightNormal = 13,
        RightHot = 14,
        RightPressed = 15,
        RightDisabled = 16
    }
    public class UserControl : Control { }
    public class ScrollBarRenderer
    {
        public static void DrawArrowButton(Graphics g, Rectangle rect, ScrollBarArrowButtonState scrollBarArrowButtonState)
        {
            throw new NotImplementedException();
        }

        public static void DrawLowerVerticalTrack(Graphics g, Rectangle rect, ScrollBarState state)
        {
            throw new NotImplementedException();
        }

        public static void DrawUpperVerticalTrack(Graphics g, Rectangle rect, ScrollBarState state)
        {
            throw new NotImplementedException();
        }

        public static void DrawVerticalThumb(Graphics g, Rectangle rect, ScrollBarState state)
        {
            throw new NotImplementedException();
        }

        public static void DrawVerticalThumbGrip(Graphics g, Rectangle rect, ScrollBarState state)
        {
            throw new NotImplementedException();
        }
    }


    public class Application
    {
        public static event EventHandler EnterThreadModal;
        public static event ThreadExceptionEventHandler ThreadException;
        public static bool RenderWithVisualStyles;
        public static void DoEvents() { }
        public static InputLanguage CurrentInputLanguage;

        public static string ExecutablePath = System.Environment.CurrentDirectory;
        public static IEnumerable<Form> OpenForms { get; set; }
        public static string StartupPath { get; set; }
        public static string UserAppDataPath { get; set; }

        public static event EventHandler Idle;
        public static void Run(object x) { }

        public static void RaiseIdle(EventArgs eventArgs)
        {
            throw new NotImplementedException();
        }

        public static bool FilterMessage(ref Message message)
        {
            throw new NotImplementedException();
        }

        public static void EnableVisualStyles()
        {
            
        }

        public static void SetCompatibleTextRenderingDefault(bool v)
        {
            
        }
    }


    public class DrawTooltipEventArgs
    {
        public void DrawBackground() { }
        public void DrawBorder() { }
        public Rectangle Bounds;
        public Graphics Graphics;
        public string ToolTipText;
        public Font Font;

    }
    public enum RightToLeft
    {
        Inherit,
        No,
        Yes
    }
    public enum SizeGripStyle
    {
        Show,
        Hide
    }
    public enum ColumnHeaderStyle
    {
        Nonclickable
    }
    public class ListView : Control
    {
        public ColumnHeaderStyle HeaderStyle;
        public bool HotTracking, HoverSelection, GridLines;
        public ItemActivation Activation;
        public event EventHandler SelectedIndexChanged;
        public View View;
        public bool UseCompatibleStateImageBehavior { get; set; }
        public bool FullRowSelect { get; set; }
        public ImageList LargeImageList { get; set; }
        public ImageList SmallImageList { get; set; }
        public ImageList StateImageList { get; set; }

        public List<ColumnHeader> Columns;
        public ListViewItemCollection Items;
        public ListViewItemCollection SelectedItems;

    }
    public class ListViewItem
    {
        private string[] vs;

        public ListViewItem(params string[] vs)
        {
            this.vs = vs;
        }

        public object Tag { get; set; }
        public int ImageIndex { get; set; }
        public class SubItem
        {
            public string Text;
        }
        public SubItemsx SubItems;
        public class SubItemsx
        {
            public SubItem this[int i] { get => null; set { } }

            public void Add(string v)
            {
                throw new NotImplementedException();
            }
        }
    }
    public class ListViewItemCollection : IEnumerable
    {
        public int Count;
        public ListViewItem this[int i] { get => null; set { } }

        public ListViewItem Add(object text)
        {
            throw new NotImplementedException();
        }

        public IEnumerator GetEnumerator()
        {
            throw new NotImplementedException();
        }

        public void Remove(ListViewItem item)
        {
            throw new NotImplementedException();
        }
    }
    public enum PictureBoxSizeMode
    {
        Zoom,
        StretchImage,
        CenterImage
    }

    public class AxHost : Control
    {
        public static object GetIFontFromFont(Font f) => null;
        public static object GetIFontDispFromFont(Font f) => null;
        public static Font GetFontFromIFont(object f) => null;
        public static Font GetFontFromIFontDisp(object f) => null;
        private string clsid;
        private int flags;

        public AxHost(string clsid)
        {
            this.clsid = clsid;
        }

        public AxHost(string clsid, int flags) : this(clsid)
        {
            this.flags = flags;
        }

        public class State
        {
        }
        public State OcxState { get; set; }

        public void DoVerb(int v)
        {
            throw new NotImplementedException();
        }
    }
    public enum BoundsSpecified
    {
        Height,
        Width,
        X,
        Y,
        None
    }

    public class ButtonRenderer
    {
        public static void DrawButton(Graphics obj, Rectangle area, bool focused, PushButtonState buttonState)
        {
            throw new NotImplementedException();
        }

        public static void DrawButton(params object[] a)
        {
            throw new NotImplementedException();
        }


    }

    public class ToolStripDropDownButton : ToolStripItem
    {

        public ToolStripDropDownButton(params object[] args)
        {
        }

        public ToolStripItemCollection DropDownItems { get; set; }
    }
    public class ToolStripControlHost : ToolStripItem
    {
        private NumericUpDown pageSelector;

        public ToolStripControlHost(NumericUpDown pageSelector)
        {
            this.pageSelector = pageSelector;
        }

        public ToolStripControlHost(Control c)
        {
        }
        public ToolStripControlHost()
        {
        }
    }
    public class ToolStripButton : ToolStripItem
    {

        public object DisplayStyle { get; set; }
    }
    public enum ProgressBarStyle
    {
        Blocks = 0,
        Continuous = 1,
        Marquee = 2
    }
    public class ProgressBar : Control
    {
        public int MarqueeAnimationSpeed { get; set; }
        public ProgressBarStyle Style { get; set; }
        public int Maximum { get; set; }
        public int Value { get; set; }
        public int Step { get; set; }
    }
    public class ContentsResizedEventArgs : EventArgs
    {

        public Rectangle NewRectangle { get; }
    }
    public class SystemSounds
    {
        public class x
        {
            public void Play() { }
        }
        public static x Beep;
    }
    public delegate void ContentsResizedEventHandler(object sender, ContentsResizedEventArgs e);
    public class ToolStripStatusLabel : ToolStripItem
    {
        public bool Spring { get; set; }
    }
    public class ToolStripDropDownMenu : ToolStripDropDown { }
    public enum ToolStripItemOverflow
    {
        Never = 0,
        Always = 1,
        AsNeeded = 2
    }

    public class ToolStripDropDownClosingEventArgs : CancelEventArgs
    {


    }
    public delegate void ToolStripDropDownClosingEventHandler(object sender, ToolStripDropDownClosingEventArgs e);
    public class ToolStripDropDownItem : ToolStripItem { }
    public class ToolStripDropDown : ToolStripItem
    {
        public event ToolStripDropDownClosingEventHandler Closing;

        public void Show(Point location)
        {
            throw new NotImplementedException();
        }
    }
    public class MenuStrip : ToolStrip
    {
        public bool CanOverflow;
        public ToolStripLayoutStyle LayoutStyle;
    }
    public enum ToolStripLayoutStyle
    {
        Flow
    }
    public class BindingSource
    {
        public object DataSource;
        public bool RaiseListChangedEvents;
    }


    public class ToolStripItem : Control
    {
        public ToolStripStatusLabelBorderSides BorderSides;
        public Border3DStyle BorderStyle;
        protected virtual void OnOwnerChanged(EventArgs e) { }
        public event EventHandler DropDownOpening;
        public ToolStripItemDropDown DropDown;
        public class ToolStripItemDropDown
        {
            public bool Visible;
            public bool IsDisposed;
        }
        protected virtual void OnOpened(EventArgs e) { }
        public void ShowDropDown() { }
        public bool CheckOnClick;
        public event EventHandler CheckedChanged;
        public bool Enabled { get; set; }
        public ToolStrip Owner { get; set; }
        public ToolStripItemCollection Items { get; set; }
        public ToolStripItemCollection DropDownItems { get; set; }
        public ToolStripItem OwnerItem;
        public bool HasDropDownItems;
        public Keys ShortcutKeys;
        protected virtual Padding DefaultPadding { get; set; }
        protected virtual ToolStripDropDown CreateDefaultDropDown() => null;
        public ToolStripItemOverflow Overflow;
        public Image Image { get; set; }
        public Color ImageTransparentColor { get; set; }
        public string Name { get; set; }
        public Size Size { get; set; }
        public void PerformClick() { }
        public bool AutoSize;
        public ContentAlignment TextAlign;
        public string ToolTipText;
        public int Width;
        public string Text;

        public event EventHandler Disposed;

        public event EventHandler Click;
        public event MouseEventHandler MouseUp;
        public bool InvokeRequired;
        public IAsyncResult BeginInvoke(Delegate method) => null;
        public string ShortcutKeyDisplayString { get; set; }
        public bool Checked { get; set; }
        public bool Available { get; set; }
        public ToolStripItemAlignment Alignment { get; set; }

        public void Select(bool a, bool b) { }

        public Control GetCurrentParent()
        {
            throw new NotImplementedException();
        }
    }
    public class ToolStripItemEventArgs : EventArgs
    {

        public ToolStripItem Item { get; }
    }
    public class ToolStripMenuItem : ToolStripItem
    {


        public ToolStripMenuItem(params object[] a) { }

    }
    public enum HorizontalAlignment
    {
        Left, Right, Center
    }

}
namespace System.Drawing.Printing
{
}
namespace System.ComponentModel
{
    public sealed class EventHandlerList : IDisposable
    {

        public EventHandlerList() { }


        public Delegate this[object key] { get => null; set { } }


        public void AddHandler(object key, Delegate value) { }

        public void AddHandlers(EventHandlerList listToAddFrom) { }

        public void Dispose() { }

        public void RemoveHandler(object key, Delegate value) { }
    }
}
namespace System.ComponentModel.Design
{
    public class DesignSurface
    {
        public void Flush()
        {
            throw new NotImplementedException();
        }
    }
    public class DesignerActionList
    {

        public DesignerActionList(IComponent component)
        {
            Component = component;
        }

        public virtual bool AutoShow { get; set; }
        public IComponent Component { get; }

        public object GetService(Type serviceType) => null;
        public virtual DesignerActionItemCollection GetSortedActionItems() => null;
    }
    public abstract class DesignerActionItem
    {

        public bool AllowAssociate { get; set; }
        public virtual string Category { get; }
        public virtual string Description { get; }
        public virtual string DisplayName { get; }
        public IDictionary Properties { get; }
    }
    public sealed class DesignerActionPropertyItem : DesignerActionItem
    {
        public DesignerActionPropertyItem(string memberName, string displayName) { }
        public DesignerActionPropertyItem(string memberName, string displayName, string category) { }
        public DesignerActionPropertyItem(string memberName, string displayName, string category, string description) { }

        public string MemberName { get; }
        public IComponent RelatedComponent { get; set; }
    }
    public class DesignerActionItemCollection
    {
        public void Add(DesignerActionItem item)
        {
            throw new NotImplementedException();
        }
    }
    public class MultilineStringEditor { }
    public class DesignerActionListCollection
    {
        public void Add(object l)
        {
            throw new NotImplementedException();
        }
    }
    public class DesignerActionMethodItem : DesignerActionItem
    {
        public DesignerActionMethodItem(DesignerActionList actionList, string memberName, string displayName) { }
        public DesignerActionMethodItem(DesignerActionList actionList, string memberName, string displayName, bool includeAsDesignerVerb) { }
        public DesignerActionMethodItem(DesignerActionList actionList, string memberName, string displayName, string category) { }
        public DesignerActionMethodItem(DesignerActionList actionList, string memberName, string displayName, string category, bool includeAsDesignerVerb) { }
        public DesignerActionMethodItem(DesignerActionList actionList, string memberName, string displayName, string category, string description) { }
        public DesignerActionMethodItem(DesignerActionList actionList, string memberName, string displayName, string category, string description, bool includeAsDesignerVerb) { }

        public virtual string MemberName { get; }
        public IComponent RelatedComponent { get; set; }
        public virtual bool IncludeAsDesignerVerb { get; }

        public virtual void Invoke() { }
    }
    public class ComponentDesigner { }
}

namespace System.Drawing.Drawing2D
{
}

namespace System.Windows.Forms.Design
{
    public interface IUIService
    {
        public void ShowMessage(string message) { }
        public DialogResult ShowDialog(Form form) => DialogResult.None;
        DialogResult ShowMessage(string v1, string v2, MessageBoxButtons yesNo);
    }
    public class FileNameEditor
    {
    }
    public enum SelectionRules
    {
        Locked = int.MinValue,
        None = 0,
        TopSizeable = 1,
        BottomSizeable = 2,
        LeftSizeable = 4,
        RightSizeable = 8,
        AllSizeable = 15,
        Moveable = 268435456,
        Visible = 1073741824
    }
    public class DocumentDesigner : ControlDesigner
    {
        public ViewTechnology[] SupportedTechnologies { get; }

        public object GetView(ViewTechnology technology)
        {
            throw new NotImplementedException();
        }

        public void DoDefaultAction()
        {
            throw new NotImplementedException();
        }

        public void Initialize(IComponent component)
        {
            throw new NotImplementedException();
        }

        public void Dispose()
        {
            throw new NotImplementedException();
        }

    }
    public class ControlDesigner
    {
        protected virtual bool GetHitTest(Point point) => false;
        public void CreateTool(ToolboxItem toolboxItem)
        {
            throw new NotImplementedException();
        }
        public virtual void InitializeNewComponent(System.Collections.IDictionary defaultValues) { }
        protected virtual void PostFilterProperties(IDictionary properties) { }
        protected virtual void PostFilterEvents(IDictionary events) { }
        protected virtual IComponent[] CreateToolCore(System.Drawing.Design.ToolboxItem tool, int x, int y, int width, int height, bool hasLocation, bool hasSize) { return null; }
        public virtual System.ComponentModel.Design.DesignerVerbCollection Verbs { get; set; }
        public object GetService(object x)
        {

            return null;
        }

        public void RaiseComponentChanged(PropertyDescriptor member, string oldValue, string newValue)
        {
            throw new NotImplementedException();
        }

        public virtual DesignerActionListCollection ActionLists { get; set; }
        public IComponent Component { get; set; }
    }
    public class ParentControlDesigner : ControlDesigner
    {
        protected virtual System.Windows.Forms.Control GetParentForComponent(System.ComponentModel.IComponent component) => null;
        public Control Control { get { return null; } }
        public virtual System.Windows.Forms.Design.SelectionRules SelectionRules { get; set; }
        public virtual void Initialize(IComponent component) { }
        protected virtual void OnCreateHandle() { }
        protected void UnhookChildControls(Control firstChild) { }
        protected virtual void OnDragDrop(DragEventArgs de) { }
    }

}
namespace System.Drawing.Design
{
    public interface IToolboxService
    {
        void AddToolboxItem(ToolboxItem tag);
        void AddToolboxItem(ToolboxItem item, string printingNS);
        void Refresh();
        void SetSelectedToolboxItem(object p);
    }
    public enum UITypeEditorEditStyle
    {
        None = 1,
        Modal = 2,
        DropDown = 3
    }

    public interface IToolboxUser
    {
        bool GetToolSupported(ToolboxItem tool);
        void ToolPicked(ToolboxItem tool);
    }


    public class UITypeEditor
    {
        public virtual bool IsDropDownResizable
        {
            get
            {
                return false;
            }
        }

        public virtual object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value) => null;
        public virtual System.Drawing.Design.UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context) => UITypeEditorEditStyle.None;
    }
    public class ToolboxItem
    {
        private Type defaultLabelType;

        public ToolboxItem(Type defaultLabelType)
        {
            this.defaultLabelType = defaultLabelType;
        }

        public string TypeName { get; set; }
        public object Bitmap { get; set; }
        public AssemblyName AssemblyName { get; set; }

        public void Initialize(Type toolType)
        {
            throw new NotImplementedException();
        }
    }
}
namespace System.ComponentModel.Design.Serialization
{
    public class CodeDomSerializer
    {
        public virtual object Serialize(IDesignerSerializationManager manager, object value) => null;
        public virtual object Deserialize(IDesignerSerializationManager manager, object codeObject) => null;
        public object DeserializeStatementToInstance(IDesignerSerializationManager manager, CodeStatement statement) => null;

        internal void DeserializeStatement(IDesignerSerializationManager manager, CodeStatement statement) { }

        internal CodeExpression GetExpression(IDesignerSerializationManager manager, object value) => null;
    }

    public class TypeCodeDomSerializer
    {

        public virtual object Deserialize(System.ComponentModel.Design.Serialization.IDesignerSerializationManager manager, CodeTypeDeclaration declaration) => null;
        public virtual CodeTypeDeclaration Serialize(IDesignerSerializationManager manager, object root, System.Collections.ICollection members) => null;
    }
}
#endif
#endif