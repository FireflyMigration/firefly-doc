using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing.Design;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Printing.Advanced;
using Firefly.Box.Testing;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.Designer;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Printing;
using System.Drawing;
using WizardOfOz.Witch.UI;
using WizardOfOz.Witch.UI.Designer;
using ContentAlignment = System.Drawing.ContentAlignment;
using Control = System.Windows.Forms.Control;
using Cursor = System.Windows.Forms.Cursor;

namespace Firefly.Box.UI
{
    /// <summary>
    /// Represents a column in a <see cref="Grid"/>
    /// </summary>
#if NET6_0_OR_GREATER
    [System.ComponentModel.Designer(nameof(GridColumn.GridColumnDesigner))]
#else
    [System.ComponentModel.Designer(typeof(GridColumn.GridColumnDesigner))]
#endif
    [System.ComponentModel.ToolboxItem(true)]
    [ToolboxBitmap(typeof(GridColumn), "Control_GridColumn.bmp")]
    public class GridColumn : ControlBase, GridMouseActionsListener
    {
        public GridColumn()
        {
            _bindingWhichDoesNotAffectGridRows = new Binding(this);
            _getVisibleForPainting = () => Visible;

            _rowSeparator = new Property<bool>(delegate (bool value)
                                                   {
                                                       RefreshParent();
                                                   }, true);
            _columnSeparator = new Property<bool>(delegate (bool value)
                                                      {
                                                          RefreshParent();
                                                      }, true);
            _alignment = new Property<System.Drawing.ContentAlignment>(delegate (System.Drawing.ContentAlignment value)
                                                                           {
                                                                               RefreshParent();
                                                                           }, System.Drawing.ContentAlignment.MiddleLeft);
            _multiline = new Property<bool>(delegate (bool value)
                                                {
                                                    RefreshParent();
                                                }, false);
            _allowSorting = new Property<bool>(delegate (bool value)
                                                {
                                                    RefreshParent();
                                                }, true);
            _font = new Property<System.Drawing.Font>(delegate (System.Drawing.Font value)
                                                          {
                                                              base.Font = value;
                                                              RefreshParent();
                                                          }, _GetDefaultFont);
            _fontScheme = UI.FontScheme.Create(_font, _textAngle);
            _text = new Property<string>(delegate (string value)
                                             {
                                                 RefreshParent();
                                             }, string.Empty);

            _headerButton = new GridColumnHeaderButton(new HeaderButtonContainer(this));

            _zOrder = new ZOrder(this, _IsAutoZOrder, () => DesignMode, () => false);
            _zOrder.Init();
        }

        ZOrder _zOrder;
        internal override void InternalForceRecalculationAndUpdateYourState()
        {
            _bindingWhichDoesNotAffectGridRows.Apply();
            base.InternalForceRecalculationAndUpdateYourState();
        }
        internal override void AddProperties(PropertiesCollector collector)
        {
            base.AddProperties(collector);
            collector.AddProperties(_columnSeparator, _font, _alignment, _rowSeparator, _multiline, _text, _allowSorting);
        }

        bool _lastVisible = true;
        internal override void _OnVisibleChanged(bool visible)
        {
            _DoUnlessInGridPaintingState(
                () =>
                {
                    if (_lastVisible == visible) return;
                    _actionsForControls.DoOnUIThread(() =>
                    {
                        base._OnVisibleChanged(visible);
                        if (!DesignMode && _grid != null)
                        {
                            _grid.ReflectChangeInColumnVisibleWidth(this, visible ? DeferredWidth : -DeferredWidth, i => { });
                            _grid.DoLayout();
                            _grid.RefreshGrid();
                        }
                    });
                    _lastVisible = visible;
                });
        }

        internal override void _NotifyVisibleChangedToAttachableControl(bool visible)
        {
            base._NotifyVisibleChangedToAttachableControl(visible && (_grid == null || _grid.Visible));
        }

        internal override void _ApplySpecialAnchor()
        {
            _lastWidthFromBindWidth = DeferredWidth;
        }

        Func<int> _widthForResetWidth = null;
        internal void ResetWidth()
        {
            if (_widthForResetWidth == null)
            {
                var w = DeferredWidth;
                _widthForResetWidth = () => w;
            }
            else
            {
                var x = _widthForResetWidth();
                if (x != DeferredWidth)
                    DeferredWidth = x;
            }
        }

        internal override void _InternalAddItemTo(AdvancedPrinter p, Rectangle a, PaintingHelper paintingHelper)
        {
        }

        internal override bool _SendBoundControlsToFrontOfZOrder()
        {
            return _grid != null && _grid._SendColumnBoundControlsToFrontOfZOrder();
        }

        internal override void _ApplySpecialAnchorOnAttached(SpecialAnchorManager specialAnchorManager, Rectangle boundControlBounds, Action doDefault)
        {
            if (_grid != null)
                specialAnchorManager.ApplySpecialAnchor(this, true, false);
            else
                doDefault();
        }

        internal override void InternalPaint(IPrinterWriter printerWriter, AdvancedPrinter advancedPrinter, Rectangle area, StringMeasurer measurer)
        {
        }

        internal delegate void Apply(WizardOfOz.Witch.UI.IControl toMe);
        internal void ApplyToControls(Apply command)
        {
            foreach (System.Windows.Forms.Control control in _controls)
            {
                WizardOfOz.Witch.UI.IControl c = control as WizardOfOz.Witch.UI.IControl;
                if (c != null)
                    command(c);
            }
        }
        System.Collections.Generic.List<System.Windows.Forms.Control> _controls =
            new List<System.Windows.Forms.Control>();

        void RefreshParent()
        {
            if (_grid != null)
            {
                _grid.DoLayout();
                _grid.RefreshGrid();
            }
        }

        #region Properties
        Property<bool> _rowSeparator;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        [Doc.PropertyShouldDisplay]
        public bool RowSeparator { get { return _rowSeparator.Value; } set { _rowSeparator.Value = value; } }

        Property<bool> _columnSeparator;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        [Doc.PropertyShouldDisplay]
        public bool ColumnSeparator { get { return _columnSeparator.Value; } set { _columnSeparator.Value = value; } }

        Property<System.Drawing.ContentAlignment> _alignment;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public System.Drawing.ContentAlignment Alignment { get { return _alignment.Value; } set { _alignment.Value = value; } }

        Property<bool> _multiline;
        [Doc.PropertyDocumentation("if the column title will be displayed in multiple lines")]

        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        public bool Multiline { get { return _multiline.Value; } set { _multiline.Value = value; } }

        Property<bool> _allowSorting;
        class AllowSortDoc : Doc.PropertyDocumentationAttribute
        {
            protected override void SendPropertyDescriptionTo(Firefly.Box.Doc.DocumentItem item, System.Reflection.PropertyInfo p, WriteSummaryForProperty to)
            {
                to("if this <This/> will allow sorting.");
                item.AddRemark(
                    "When set to true, whenever the user clicks on the column header, the data will be sorted according to it's content." +
                    "\nIf a <m_CustomSort/> was provided, the data will be sorted according to it.");
            }
        }

        [AllowSortDoc]
        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        public bool AllowSort { get { return _allowSorting.Value; } set { _allowSorting.Value = value; } }

        public bool ParkOnFirstRowOnSort { get; set; }

        Property<bool> _autoFitWidth = new Property<bool>(true);
        [Doc.PropertyDocumentation("if the column should resize when the grid resizes")]
        [WizardOfOz.Witch.UI.Designer.LayoutCategoryAttribute]
        [DefaultValue(true)]
        public bool AutoResize { get { return _autoFitWidth.Value; } set { _autoFitWidth.Value = value; } }


        internal override PropertyDescriptor _DecorateProperty(PropertyDescriptor prop)
        {
            return _fontScheme.DecorateProperty(prop);
        }
        SchemeHelper<FontScheme> _fontScheme;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public virtual FontScheme FontScheme { get { return _fontScheme.Value; } set { _fontScheme.Value = value; } }

        Property<System.Drawing.Font> _font;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public new System.Drawing.Font Font
        {
            get
            {
                return _font.Value;
            }
            set
            {
                if (value == null)
                    _font.ResetToDefaultValue(_GetDefaultFont);
                else
                    _font.Value = value;
            }
        }
        Sort _customSort;

        [Doc.PropertyDocumentation("a custom sort that will be used when the <m_AllowSort/> is enabled")]
        [Browsable(false)]
        public Sort CustomSort
        {
            get { return _customSort; }
            set { _customSort = value; }
        }

        Color _headerBackColor = Color.Empty;

        [AppearanceCategory]
        internal Color HeaderBackColor // Under Construction
        {
            get { return _headerBackColor; }
            set
            {
                _headerBackColor = value;
                RefreshParent();
            }
        }

        Property<string> _text;

        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        [System.ComponentModel.Browsable(true)]
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Visible)]
        [Editor(typeof(System.ComponentModel.Design.MultilineStringEditor), typeof(UITypeEditor))]
        public override string Text { get { return _text.Value; } set { _text.Value = (value ?? "").TrimEnd(' '); } }
        #endregion

        #region TextAngle
        Property<int> _textAngle = new Property<int>(0);
        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        public int TextAngle { get { return _textAngle.Value; } set { _textAngle.Value = value; } }
        #endregion

        protected override void CreateHandle()
        {
            if (_controlsContainer == null) base.CreateHandle();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            RefreshParent();
        }

        internal override Color _GetDefaultBackColor()
        {
            return SystemColors.Window;
        }

        internal virtual Font _GetDefaultFont()
        {
            ControlBase cBase = Parent as ControlBase;
            if (cBase != null)
                return cBase.Font;
            Form f = Parent as Form;
            if (f != null)
                return f.Font;
            return base.Font;
        }

        internal override void _RightToLeftChanged()
        {
            base._RightToLeftChanged();
            if (_grid != null)
                _grid._RightToLeftChanged();
        }

        int _widthWhenResizingStarted = 0;
        int _columnResizingDelta = 0;
        int _lastWidthFromBindWidth = -1;
        internal override void _WidthChangedDueToBindWidth(int newWidth, Action<int> setAction)
        {
            if (AbsoluteBindWidth && _lastWidthFromBindWidth == newWidth) return;
            var oldWidth = DeferredWidth - _columnResizingDelta;
            var x = newWidth;
            if (_lastWidthFromBindWidth != -1 && !AbsoluteBindWidth)
            {
                newWidth = oldWidth + newWidth - _lastWidthFromBindWidth;
            }
            _lastWidthFromBindWidth = x;
            if (!Visible)
            {
                base._WidthChangedDueToBindWidth(newWidth, setAction);
                return;
            }
            _DoUnlessInGridPaintingState(
                () =>
                {
                    _InvokeUIPlatformCommand(
                        () =>
                        {
                            _grid.ReflectChangeInColumnVisibleWidth(this, newWidth - oldWidth, i => base._WidthChangedDueToBindWidth(oldWidth + i, setAction));
                            _columnResizingDelta = 0;
                            _grid.DoLayout();
                            _grid.RefreshGrid();
                        });
                });
            OnWidthChangedDueToBindWidth();
        }

        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        [Browsable(false)]
        public bool AbsoluteBindWidth { get; set; }


        protected virtual void OnWidthChangedDueToBindWidth()
        {
        }

        internal override bool _IsResponsibleForTabIndexOfAttachedControls()
        {
            return true;
        }

        internal override bool _IgnoreBoundControlsWhenCalculatingContainerDisplaySize()
        {
            return true;
        }

        class ResizableColumnClass : ResizableColumn
        {
            GridColumn _parent;

            public ResizableColumnClass(GridColumn parent)
            {
                _parent = parent;
            }

            public void ResizingStarted()
            {
                _parent._widthWhenResizingStarted = _parent.Width;
            }

            public void Resizing(int delta)
            {
                _parent.ResizeColumn(delta);
            }
        }

        class RTLResizableColumn : ResizableColumn
        {
            ResizableColumn _rc;

            public RTLResizableColumn(ResizableColumn rc)
            {
                _rc = rc;
            }

            public void ResizingStarted()
            {
                _rc.ResizingStarted();
            }

            public void Resizing(int delta)
            {
                _rc.Resizing(-delta);
            }
        }

        internal void PrintData(PrintableControl printable, AdvancedPrinter p, Grid.GridRowPaintingProvider gridRowPainting, Action<Rectangle, GridHotSpot> collectHotSpots)
        {
            printable.AddItemTo(p, GetGridRowPainting(gridRowPainting, true), collectHotSpots);
            AdjustBestFitWidth(() => printable.GetPreferedColumnWidth(p));
        }

        protected override ControlCollection CreateControlsInstance()
        {
            return new myControlsCollection(this);
        }

        class myControlsCollection : System.Windows.Forms.Control.ControlCollection
        {
            GridColumn _owner;
            public myControlsCollection(GridColumn owner)
                : base(owner)
            {
                _owner = owner;
            }

            public override System.Collections.IEnumerator GetEnumerator()
            {
                if (_owner._controlsContainer != null)
                    return _owner._controls.GetEnumerator();
                return base.GetEnumerator();
            }

            public override bool ContainsKey(string key)
            {
                if (_owner._controlsContainer != null)
                    return _owner._controls.Exists(control => string.Equals(control.Name, key, StringComparison.InvariantCultureIgnoreCase));
                return base.ContainsKey(key);
            }
        }

        protected override void OnControlAdded(System.Windows.Forms.ControlEventArgs e)
        {
            bool addControl = matchTypesAndBaseTypes(e.Control.GetType(), typeof(ControlBase));
            if (addControl)
            {
                if (e.Control.GetType() == typeof(Grid) || e.Control.GetType() == typeof(GridColumn))
                {
                    base.Controls.Remove(e.Control);
                    return;
                }

                base.OnControlAdded(e);
                _controls.Add(e.Control);
            }
            else
            {
                base.Controls.Remove(e.Control);
            }
        }

        static internal bool matchTypesAndBaseTypes(Type sourceType, Type matchType)
        {
            if (sourceType == matchType)
                return true;
            if (sourceType.BaseType != null)
                return matchTypesAndBaseTypes(sourceType.BaseType, matchType);
            return false;
        }
        protected override void OnControlRemoved(System.Windows.Forms.ControlEventArgs e)
        {
            if (_controlsContainer == null)
                _controls.Remove(e.Control);
            base.OnControlRemoved(e);
        }

        Control _controlsContainer;
        internal void SetControlsContainer(Control container)
        {
            _controlsContainer = container;
            _zOrder.Dispose();
            foreach (var c in _controls)
            {
                _controlsContainer.Controls.Add(c);
                var l = c.Location;
                var bc = c as ControlBase;
                if (bc != null)
                {
                    if (bc.AdvancedAnchor.Enabled == false)
                    {
                        var aLeft = (bc.Anchor & AnchorStyles.Left) == AnchorStyles.Left;
                        var aRight = (bc.Anchor & AnchorStyles.Right) == AnchorStyles.Right;
                        var aTop = (bc.Anchor & AnchorStyles.Top) == AnchorStyles.Top;
                        var aBottom = (bc.Anchor & AnchorStyles.Bottom) == AnchorStyles.Bottom;
                        bc.AdvancedAnchor = new AdvancedAnchor(aRight && !aLeft ? 100 : 0, aRight && aLeft ? 100 : 0,
                            aBottom && !aTop ? 100 : 0, aTop && aBottom ? 100 : 0);
                        bc.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                    }
                    bc._SetVirtualParent(new myVirtualControlParent(this));
                    _attachableControl.Attach(new myAttachedControlWrapper(bc), -1);
                }
                c.Left = c.Left + Left - _controlsContainer.Left;
            }
        }

        class myAttachedControlWrapper : AttachedControl
        {
            AttachedControl _wrapped;

            public myAttachedControlWrapper(AttachedControl wrapped)
            {
                _wrapped = wrapped;
            }

            public void SetVisible(bool value)
            {
                _wrapped.SetVisible(value);
            }

            public void SetEnabled(bool value)
            {
                _wrapped.SetEnabled(value);
            }

            public void MoveLeft(int delta)
            {
            }

            public void SetTabIndex(int tabIndex)
            {
                _wrapped.SetTabIndex(tabIndex);
            }

            public void MoveTop(int delta)
            {
            }

            public bool BoundsIntersectWith(Rectangle bounds)
            {
                return _wrapped.BoundsIntersectWith(bounds);
            }

            public void VisitControl(Action<Control> visitor)
            {
                _wrapped.VisitControl(visitor);
            }
        }

        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            var oldLeft = Left;
            if (_controlsContainer != null && (specified & BoundsSpecified.X) == BoundsSpecified.X)
            {
                Action<Control> moveControl = control => control.Left += x - oldLeft;
                _controls.ForEach(
                    control1 =>
                    {
                        var cb = control1 as ControlBase;
                        if (cb != null) cb.DoWhileAdvancedAnchorSuspended(() => moveControl(cb));
                        else moveControl(control1);
                    });
            }
            base.SetBoundsCore(x, y, width, height, specified);
        }

        class myVirtualControlParent : VirtualControlParent
        {
            GridColumn _parent;

            public bool AllowPlaceholderTextForTextBox
            {
                get
                {
                    return false;
                }
            }

            public bool AllowFixedBackColorForDisabledControl
            {
                get
                {
                    return false;
                }
            }

            public bool Available
            {
                get
                {
                    return _parent.Available;
                }
            }

            public myVirtualControlParent(GridColumn parent)
            {
                _parent = parent;
            }

            public int ToVirtual(int left)
            {
                return left + _parent._controlsContainer.Left - _parent.Left;
            }

            public int ToReal(int left)
            {
                return left + _parent.Left - _parent._controlsContainer.Left;
            }

            public void ApplySpecialAnchor(Control realParent, SpecialAnchorManager specialAnchorManager)
            {
                specialAnchorManager.ApplySpecialAnchor(_parent, false, _parent._grid != null && _parent._grid.AutoResizeControlsToFitInsideColumns);
            }

            public void NotifyMouseDown(Action<Action> registerMouseUpAction)
            {
                if (_parent.SelectRowOnClick || _parent._grid.IsMultiselecting())
                    _parent._grid.SelectActiveRowDueToClick(registerMouseUpAction);
            }

            public ContextMenuStrip GetContextMenuStrip(System.Windows.Forms.Control parent)
            {
                return _parent.ContextMenuStrip ?? (_parent._grid != null ? _parent._grid.ContextMenuStrip : null);
            }

            public void AdjustChildHorizontalBounds(int x, int margin, Action<int> adjust)
            {
                if (_parent._grid != null && _parent._grid.AutoResizeControlsToFitInsideColumns)
                    adjust(Math.Max(Math.Min(x, _parent.DeferredWidth - margin), margin));
            }

            public void ButtonClickOnNonVisibleArea(Action raiseClick)
            {
                raiseClick();
            }
        }

        internal string _GetText()
        {
            return Translate(Text);
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public new System.Windows.Forms.DockStyle Dock
        {
            get { return base.Dock; }
            set { base.Dock = value; }
        }

        protected override Size DefaultSize
        {
            get
            {
                return new Size(120, 10);
            }
        }

        Grid _grid;
        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            _grid = (Grid)this.Parent;
            RefreshParent();
        }
        internal class GridColumnDesigner : ParentControlDesigner<GridColumn>, GridColumnDesignerImpl.Client
        {
            GridColumnDesignerImpl _impl;

            public override void BuildDesigner(IDesignerBuilder builder)
            {
                _impl = new GridColumnDesignerImpl(this);
                _impl.BuildDesigner(builder);
            }
            public override System.Windows.Forms.Design.SelectionRules SelectionRules
            {
                get
                {
                    return Instance.GetRightToLeft() ? System.Windows.Forms.Design.SelectionRules.LeftSizeable :
                           System.Windows.Forms.Design.SelectionRules.RightSizeable;
                }
            }

            protected override System.Windows.Forms.Control GetParentForComponent(System.ComponentModel.IComponent component)
            {
                return _impl.GetParentForComponent(component, () => base.GetParentForComponent(component));
            }

            public void Refresh()
            {
                RaiseComponentChanged(TypeDescriptor.GetProperties(base.Component)["Text"], null, null);
            }

            public void CreateTool(Type controlType)
            {
                CreateTool(new ToolboxItem(controlType));
            }
        }
        internal class GridColumnDesignerImpl
        {
            internal interface Client
            {
                GridColumn Instance { get; }
                void Refresh();
                void CreateTool(Type controlType);
            }
            Client _client;

            public GridColumnDesignerImpl(Client client)
            {
                _client = client;
            }

            GridColumn Instance => _client.Instance;


            public void BuildDesigner(IDesignerBuilder builder)
            {
                builder.AddProperty("Text", "Text");
                builder.AddAction("Move Left", delegate ()
                                                   {
                                                       Instance.MoveColumn(Instance._grid.GetRightToLeft() && Instance._grid.RightToLeftLayout ? 1 : -1);
                                                       Refresh();
                                                   });
                builder.AddAction("Move Right", delegate ()
                                                    {
                                                        Instance.MoveColumn(Instance._grid.GetRightToLeft() && Instance._grid.RightToLeftLayout ? -1 : 1);
                                                        Refresh();
                                                    });
            }
            internal System.Windows.Forms.Control GetParentForComponent(System.ComponentModel.IComponent component, Func<Control> doDefault)
            {
                if (component is GridColumn) return Instance.Parent;
                return doDefault();
            }

            public void Refresh()
            {
                _client.Refresh();
            }
        }

        internal override bool _ContainsTransparentParts()
        {
            if (_grid == null) return false;
            return true;
        }

        void MoveColumn(int ofset)
        {
            int newIndex = Parent.Controls.IndexOf(this) + ofset;
            if (newIndex > 0 && newIndex < Parent.Controls.Count)
            {
                Parent.Controls.SetChildIndex(this, newIndex);
                this.Focus();
            }
        }

        internal override void RemoveDisplayedDataFromControls(bool entityColumnsOnly = false)
        {
            foreach (System.Windows.Forms.Control control in Controls)
            {
                ControlBase myControl = control as ControlBase;
                if (myControl != null)
                    myControl.RemoveDisplayedDataFromControls(entityColumnsOnly);
            }
        }
        [Doc.AutoSize]
        public void ResizeToFitContent()
        {
            Size s = TextControlBase.MeasureString(_GetText(), Font, Alignment, RightToLeft == RightToLeft.Yes, Multiline, 0, false, RightToLeftLayout);
            int width = s.Width + 4;
            int bottom = 0;

            foreach (Control control in _controls)
            {
                width = Math.Max(control.Right + Padding.Right, width);
                bottom = Math.Max(control.Bottom + Padding.Bottom, bottom);
            }
            Width = width + 4;
            Grid g = Parent as Grid;
            if (g != null)
                g.RowHeight = Math.Max(bottom, g.RowHeight);
        }

        internal void WidthShouldBe(int width)
        {
            Should.Equal(width, Width, "Width");
        }

        internal delegate void HeaderTextAndSortRectangles(Rectangle textRect, Rectangle sortIconRect);
        SortState _sortState = new ClearSort();
        bool _isMouseOver;

        interface SortState
        {
            void Draw(GridWriter writer, Rectangle area, ControlStyleInterface style);
            void DrawHeaderTextAndSortIcon(Rectangle area, bool rigthToLeft, HeaderTextAndSortRectangles headerTextAndSortRectangles);
            void YouWereClicked(Action<SortState> newState);
            void SendSortTo(Sort customSort, Action<Sort> whatToDoIfSortChangeSuccess);
            void Reset(Action reset);
        }

        class DescendingSort : SortState
        {
            public void Draw(GridWriter writer, Rectangle area, ControlStyleInterface style)
            {
                writer.DrawLinesOnTopLayerEvenOverOtherControls(area, style.Bottom3dColor(),
                    new Point(area.Left, area.Top),
                    new Point(area.Right, area.Top),
                    new Point(area.Left + area.Width / 2, area.Bottom));

                writer.DrawLinesOnTopLayerEvenOverOtherControls(area, style.Top3dColor(),
                    new Point(area.Left, area.Top),
                    new Point(area.Left + area.Width / 2, area.Bottom));
            }

            public void DrawHeaderTextAndSortIcon(Rectangle area, bool rigthToLeft, HeaderTextAndSortRectangles headerTextAndSortRectangles)
            {
                headerTextAndSortRectangles(
                    new Rectangle(rigthToLeft ? area.Left + 13 : area.Left, area.Top, area.Width - 15, area.Height),
                    new Rectangle(rigthToLeft ? area.Left + 2 : area.Right - 13, area.Top + (area.Height - 5) / 2, 9, 5));
            }

            public void YouWereClicked(Action<SortState> newState)
            {
                newState(new AscendingSort(true));
            }

            public void SendSortTo(Sort customSort, Action<Sort> whatToDoIfSortChangeSuccess)
            {
                if (customSort.Segments.Count == 1 && !customSort.Reversed &&
                    customSort.Segments[0].Direction == SortDirection.Ascending)
                {
                    var x = new Sort();
                    x.Add(customSort.Segments[0].Column, SortDirection.Descending);
                    customSort = x;
                }
                else
                    customSort.Reversed = !customSort.Reversed;
                whatToDoIfSortChangeSuccess(customSort);
            }

            public void Reset(Action reset)
            {
                reset();
            }
        }
        class AscendingSort : SortState
        {
            bool _reverseOnClick;
            public AscendingSort(bool reverseOnClick = false)
            {
                _reverseOnClick = reverseOnClick;
            }
            public void Draw(GridWriter writer, Rectangle area, ControlStyleInterface style)
            {
                writer.DrawLinesOnTopLayerEvenOverOtherControls(area, style.Bottom3dColor(),
                    new Point(area.Left, area.Bottom),
                    new Point(area.Right, area.Bottom),
                    new Point(area.Left + area.Width / 2, area.Top));

                writer.DrawLinesOnTopLayerEvenOverOtherControls(area, style.Top3dColor(),
                    new Point(area.Left, area.Bottom),
                    new Point(area.Left + area.Width / 2, area.Top));
            }

            public void DrawHeaderTextAndSortIcon(Rectangle area, bool rigthToLeft, HeaderTextAndSortRectangles headerTextAndSortRectangles)
            {
                headerTextAndSortRectangles(
                    new Rectangle(rigthToLeft ? area.Left + 13 : area.Left, area.Top, area.Width - 15, area.Height),
                    new Rectangle(rigthToLeft ? area.Left + 2 : area.Right - 13, area.Top + (area.Height - 5) / 2, 9, 5));
            }

            public void YouWereClicked(Action<SortState> newState)
            {
                newState(new DescendingSort());
            }

            public void SendSortTo(Sort customSort, Action<Sort> whatToDoIfSortChangeSuccess)
            {
                if (customSort.Segments.Count > 1 && _reverseOnClick)
                    customSort.Reversed = !customSort.Reversed;
                whatToDoIfSortChangeSuccess(customSort);
            }

            public void Reset(Action reset)
            {
                reset();
            }
        }
        class ClearSort : SortState
        {
            public void Draw(GridWriter writer, Rectangle area, ControlStyleInterface style)
            {
            }

            public void DrawHeaderTextAndSortIcon(Rectangle area, bool rigthToLeft, HeaderTextAndSortRectangles headerTextAndSortRectangles)
            {
                headerTextAndSortRectangles(area, new Rectangle());
                //                headerTextAndSortRectangles(rigthToLeft ? RectangleTools.Size(area, -2, 0) : RectangleTools.Move(area, 2, 0), new Rectangle());
            }

            public void YouWereClicked(Action<SortState> newState)
            {
                newState(new AscendingSort());
            }

            public void SendSortTo(Sort customSort, Action<Sort> whatToDoIfSortChangeSuccess)
            {
                throw new NotImplementedException();
            }

            public void Reset(Action reset)
            {
            }
        }

        internal override bool _AlwaysPaintChildControls()
        {
            return true;
        }

        internal void DoClickForTesting()
        {
            _actionsForControls.HandleCommand(Command.GridColumnClick, new[] { Translate(Text) }, this,
                handling => handling.OnThisTask(invoking => invoking.Invoke(
                    () =>
                    {
                        if (!_allowSorting.Value) return;
                        Sort orderBy = _customSort;
                        if (orderBy == null)
                        {
                            var cols = new List<ColumnBase>();
                            foreach (System.Windows.Forms.Control control in _controls)
                            {
                                InputControlBase i = control as InputControlBase;
                                if (i != null)
                                    i.GetData().DoOnColumn(delegate (ColumnBase obj)
                                    {
                                        cols.Add(obj);

                                    }, delegate { });
                            }
                            if (cols.Count > 0)
                            {
                                orderBy = new Sort();
                                cols.Reverse();
                                orderBy.Segments.Add(cols[0]);
                            }
                        }
                        if (orderBy != null)
                            _sortState.YouWereClicked(
                                delegate (SortState newState)
                                {
                                    newState.SendSortTo(orderBy,
                                        delegate (Sort s)
                                        {
                                            _grid.ChangeSortTo(s,
                                                delegate
                                                {
                                                    Context.Current.UICommands.Flush(true);
                                                    _InvokeUIPlatformCommand(
                                                        () =>
                                                        {
                                                            foreach (Control c in Parent.Controls)
                                                            {
                                                                GridColumn gc = c as GridColumn;
                                                                if (gc != null && gc != this)
                                                                    gc._sortState = new ClearSort();
                                                            }

                                                            _sortState = newState;
                                                            RefreshParent();
                                                            if (_grid != null)
                                                                _grid.DoUpdate();
                                                        });
                                                }, ParkOnFirstRowOnSort);
                                        });
                                });
                    })));
        }

        internal void ShouldBeAscending()
        {
            Should.Equal(typeof(AscendingSort), _sortState.GetType());
        }

        internal void ShouldBeClearSort()
        {
            Should.Equal(typeof(ClearSort), _sortState.GetType());

        }

        internal void ShouldBeDescendingSort()
        {
            Should.Equal(typeof(DescendingSort), _sortState.GetType());

        }

        Binding _bindingWhichDoesNotAffectGridRows;

        public event BindingEventHandler<BooleanBindingEventArgs> BindAllowSort
        {
            add { _bindingWhichDoesNotAffectGridRows.Add("AllowSort", () => AllowSort, x => AllowSort = x, value); }
            remove { _bindingWhichDoesNotAffectGridRows.Remove("AllowSort", value); }
        }
        public event BindingEventHandler<BooleanBindingEventArgs> BindAutoResize
        {
            add { _bindingWhichDoesNotAffectGridRows.Add("AutoResize", () => AutoResize, x => AutoResize = x, value); }
            remove { _bindingWhichDoesNotAffectGridRows.Remove("AutoResize", value); }
        }
        public event BindingEventHandler<BooleanBindingEventArgs> BindSelectRowOnClick
        {
            add { _bindingWhichDoesNotAffectGridRows.Add("SelectRowOnClick", () => SelectRowOnClick, x => SelectRowOnClick = x, value); }
            remove { _bindingWhichDoesNotAffectGridRows.Remove("SelectRowOnClick", value); }
        }
        public event BindingEventHandler<FontSchemeBindingEventArgs> BindFontScheme
        {
            add { _binding.Add("FontScheme", () => FontScheme, x => FontScheme = x, value); }
            remove { _binding.Remove("FontScheme", value); }
        }
        public event BindingEventHandler<StringBindingEventArgs> BindText
        {
            add { _bindingWhichDoesNotAffectGridRows.Add("Text", () => Text, x => Text = x, value, false); }
            remove { _bindingWhichDoesNotAffectGridRows.Remove("Text", value); }
        }
        public event BindingEventHandler<BooleanBindingEventArgs> BindColumnSeparator
        {
            add { _binding.Add("ColumnSeparator", () => ColumnSeparator, x => ColumnSeparator = x, value); }
            remove { _binding.Remove("ColumnSeparator", value); }
        }
        public event BindingEventHandler<BooleanBindingEventArgs> BindRowSeparator
        {
            add { _binding.Add("RowSeparator", () => RowSeparator, x => RowSeparator = x, value); }
            remove { _binding.Remove("RowSeparator", value); }
        }

        internal void SetChildControlsColorByGrid(Grid.GridRowPaintingProvider gridRowPaintingProvider)
        {
            var gridRowPainting = GetGridRowPainting(gridRowPaintingProvider, true);
            foreach (Control control in Controls)
            {
                ControlBase controlBase = control as ControlBase;
                if (controlBase != null)
                    controlBase.SetColorByGrid(gridRowPainting);
            }
        }

        [System.ComponentModel.Browsable(false)]
        [System.ComponentModel.EditorBrowsable(EditorBrowsableState.Never)]

        public new Color BorderColor
        {
            get { return Color.Empty; }
            set {; }
        }

        public GridColumnHeaderButton HeaderButton
        {
            get { return _headerButton; }
        }

        bool _isMouseDown = false;

        Rectangle GetHeaderRectangle()
        {
            return _grid.GetHeaderRectangle(this.Bounds);
        }

        Rectangle TranslateRectangle(Rectangle border, Rectangle rect)
        {
            if (_grid.GetRightToLeft())
                return new RightToLeftAdapter(border).Translate(rect);
            return rect;
        }

        Rectangle GetResizeSection()
        {
            Rectangle header = GetHeaderRectangle();
            return TranslateRectangle(header, new Rectangle(header.Right - 8, header.Y, 8, header.Height));
        }

        Rectangle GetPartOfResizeSecionForHiddenColumns()
        {
            var header = GetHeaderRectangle();
            return TranslateRectangle(header, new Rectangle(header.Right - 4, header.Y, 4, header.Height));
        }

        Rectangle GetClickSection()
        {
            return GetClickSection(GetHeaderRectangle());
        }

        Rectangle GetClickSection(Rectangle header)
        {
            return TranslateRectangle(header, new Rectangle(header.X, header.Y, header.Width - 8, header.Height));
        }

        void GridMouseActionsListener.LeftButtonDown(Point location, StartDragOperation startDragOperation)
        {
            if (!Visible) return;
            if (GetResizeSection().Contains(location) && _grid.AllowUserToResizeColumns)
            {
                ResizableColumn r = new ResizableColumnClass(
                    GetPartOfResizeSecionForHiddenColumns().Contains(location) ?
                    (_grid.GetNeighboringHiddenGridColumnToResize(this) ?? this) : this);
                if (_grid.GetRightToLeft())
                    r = new RTLResizableColumn(r);
                r.ResizingStarted();
                startDragOperation(
                    delegate (Point currentLocation, int leftDeltaFromDragStart) { r.Resizing(leftDeltaFromDragStart); },
                    delegate { });
            }
            if (GetClickSection().Contains(location))
            {
                if (GetHeaderButtonRectangle().Contains(location) && _headerButton.Enabled)
                {
                    EnsureFocus(() => _InvokeUIPlatformCommand(_headerButton.LeftMouseDown));
                }
                else if (IsHeaderClickable())
                {
                    _isMouseDown = true;
                    startDragOperation(
                        delegate (Point currentLocation, int leftDeltaFromDragStart)
                        {
                            if (_grid.AllowUserToReorderColumns)
                            {
                                _columnDraggingOffset = leftDeltaFromDragStart;
                                _currentDraggedColumnTarget =
                                    _grid.GetDraggedColumnTargetLocationFromPoint(currentLocation);
                                RefreshParent();
                            }
                        },
                        delegate (Point obj)
                        {
                            if (_grid.AllowUserToReorderColumns)
                            {
                                _grid.GetDraggedColumnTargetLocationFromPoint(obj).RelocateColumn(this);
                                _currentDraggedColumnTarget = new DummyDraggedColumnTargetLocation();
                                _columnDraggingOffset = 0;
                            }
                            if (Math.Abs(obj.X - location.X) < 5 && Math.Abs(obj.Y - location.Y) < 5)
                                DoClick();
                            _isMouseDown = false;
                        });
                    RefreshParent();
                }
                else
                    DoClick();
            }
        }

        void DoClick()
        {
            if (IsHeaderClickable())
                EnsureFocus(delegate { DoClickForTesting(); });
            else
                DoClickForTesting();
        }

        void EnsureFocus(Action andDo)
        {
            if (_actionsForControls.IsFormInFocus())
                andDo();
            else
                _BringFocusToForm(delegate { andDo(); });
        }

        int _columnDraggingOffset = 0;
        DraggedColumnTargetLocation _currentDraggedColumnTarget = new DummyDraggedColumnTargetLocation();

        void CurrentMouseHoverState(bool isHovering)
        {
            if (_isMouseOver != isHovering)
            {
                _isMouseOver = isHovering;
                if (!_isMouseOver)
                    _headerButton.CurrentMouseHoverState(false);
                RefreshParent();
            }
        }

        void GridMouseActionsListener.MouseLeave()
        {
            CurrentMouseHoverState(false);
        }

        void GridMouseActionsListener.MouseOver(Point location, Action<Cursor> changeCursor)
        {
            CurrentMouseHoverState(GetHeaderRectangle().Contains(location));

            if (GetResizeSection().Contains(location) && _grid.AllowUserToResizeColumns)
            {
                if (GetPartOfResizeSecionForHiddenColumns().Contains(location) &&
                    _grid.GetNeighboringHiddenGridColumnToResize(this) != null)
                    changeCursor(Cursors.SizeWE);
                else
                    changeCursor(Cursors.VSplit);
            }

            _headerButton.CurrentMouseHoverState(GetHeaderButtonRectangle().Contains(location));
        }

        void GridMouseActionsListener.LeftButtonDoubleClick(Point location)
        {
            if (GetResizeSection().Contains(location) && _grid.AllowUserToResizeColumns &&
                !(GetPartOfResizeSecionForHiddenColumns().Contains(location) && _grid.GetNeighboringHiddenGridColumnToResize(this) != null))
            {
                var bestFitWidth = 0;
                _adjustBestFitWidth = measureWidth => bestFitWidth = Math.Max(bestFitWidth, measureWidth() + 5);
                try
                {
                    _grid.RefreshGrid();
                    using (var g = new System.Windows.Forms.Control().CreateGraphics())
                    {
                        using (var wg = Firefly.Box.UI.GDI.Graphics.FromGraphics(g))
                        {
                            using (var d = new GUIDrawer(wg))
                                _grid.PaintGridPartToWriter(new PrinterWriterDummy(), Point.Empty, _grid.ClientRectangle, d, command => new GridWriterClass(command));
                        }
                    }
                }
                finally
                {
                    _adjustBestFitWidth = func => { };
                }
                if (bestFitWidth > 0)
                    this.Width = bestFitWidth;
            }
        }

        public bool HandlesMouseFocusing(Point location)
        {
            return GetResizeSection().Contains(location) || IsHeaderClickable() && GetClickSection().Contains(location);
        }

        bool IsHeaderClickable() { return _allowSorting.Value || _grid.AllowUserToReorderColumns; }

        bool _useTextEndEllipsis;
        public bool UseTextEndEllipsis
        {
            get { return _useTextEndEllipsis; }
            set
            {
                _useTextEndEllipsis = value;
                RefreshParent();
            }
        }
        bool _drawDisabledWhiteContour = TextControlBase.DefaultDrawDisabledWhiteContour;
        public bool DrawDisabledWhiteContour { get { return _drawDisabledWhiteContour; } set { _drawDisabledWhiteContour = value; } }
        internal void DrawHeader(HeaderDrawer drawer, AdvancedPrinter p, Action<PrintableItemDelegate> drawExtra)
        {
            var textDrawer = new TextDrawer(_GetText(), GetRightToLeft(), _rightToLeftLayout.Value, Multiline, Font,
                                            _GetForeColor(), Alignment, null, false, Enabled, false, _textAngle.Value, UseTextEndEllipsis, true, false, DrawDisabledWhiteContour);
            AdjustBestFitWidth(() => textDrawer.MeasureString(p, int.MaxValue).Width + 10);
            var isMouseOver = _isMouseOver;
            drawer(new ColorScheme(ForeColor, _headerBackColor == Color.Empty ? BackColor : _headerBackColor),
                (writer, rectangle) =>
                {
                    var r = rectangle;
                    r.Y += 3;
                    r.Height -= 2;
                    if (!(_IsPrinting() && Multiline))
                        r.Height -= 2;
                    textDrawer.DrawText(writer, r);
                },
                (area, rightToLeft, draw) => _sortState.DrawHeaderTextAndSortIcon(area, rightToLeft,
                (textRect, sortIconRect) =>
                {
                    _headerButton.Draw(isMouseOver, rightToLeft,
                        delegate
                        {
                            var headerButtonArea = GetHeaderButtonRectangle(area, rightToLeft);
                            if (rightToLeft && headerButtonArea.Right > textRect.Left)
                            {
                                textRect.Width -= headerButtonArea.Right - textRect.Left;
                                textRect.X = headerButtonArea.Right;
                            }
                            if (!rightToLeft && textRect.Right > headerButtonArea.Left)
                                textRect.Width -= textRect.Right - headerButtonArea.Left;
                        });
                    draw(textRect, (writer, style) => _sortState.Draw(writer, sortIconRect, style));
                })
                , _isMouseOver && !_isMouseDown, _isMouseDown,

                             delegate (DrawHeaderAgainAndMarkSeparator drawHeaderAgainAndMarkSeparator)
                             {
                                 if (_columnDraggingOffset != 0)
                                 {
                                     drawHeaderAgainAndMarkSeparator(
                                         _columnDraggingOffset,
                                         _currentDraggedColumnTarget.DrawMarkedSeparator);
                                 }
                             }, _alignment.Value);
            _headerButton.Draw(_isMouseOver, _grid.GetRightToLeft(), draw => drawExtra((writer, area) => draw(writer, GetHeaderButtonRectangle(area, _grid.GetRightToLeft()))));
        }

        Action<Func<int>> _adjustBestFitWidth = func => { };
        void AdjustBestFitWidth(Func<int> measureWidth)
        {
            _adjustBestFitWidth(measureWidth);
        }

        internal override void _ColorsChanged()
        {
            base._ColorsChanged();

            RefreshParent();
        }

        internal delegate void HeaderDrawer(
            ColorScheme color, PrintableItemDelegate text, PrepareToDrawGridHeaderText prepareToDrawText,
            bool mouseOver, bool mousePressed, DrawDraggedColumn drawDraggedColumn, ContentAlignment alignment);

        GridRowPainting GetGridRowPainting(Grid.GridRowPaintingProvider provider, bool forControls)
        {
            return provider(original =>
                            {
                                if (SelectRowOnClick && (_grid == null || _grid._AllowHighlighitingSelectRowOnClickColumns()) &&
                                    (!forControls || (_grid != null && _grid._AllowHighlighitingSelectRowOnClickColumnControls())))
                                    return new myGridRowPaintingForSelectionColumn(original);
                                return original;
                            });
        }

        class myGridRowPaintingForSelectionColumn : GridRowPainting
        {
            GridRowPainting _original;

            public myGridRowPaintingForSelectionColumn(GridRowPainting original)
            {
                _original = original;
            }

            public bool IncludeUICues()
            {
                return _original.IncludeUICues();
            }

            public bool UseOriginalControlColors()
            {
                return _original.UseOriginalControlColors();
            }

            public void AdjustForeColorForControls(Action<Color> adjust)
            {
                adjust(SystemColors.ControlText);
            }

            public void AdjustBackColorForControls(Color originalColor, Action<Color> adjust)
            {
                AdjustBackColorForColumns(adjust);
            }

            public void AdjustForeColorForColumns(Action<Color> adjust)
            {
                AdjustForeColorForControls(adjust);
            }

            public void AdjustBackColorForColumns(Action<Color> adjust)
            {
                adjust(SystemColors.ButtonFace);
            }

            public bool IsHovered(ControlBase controlBase)
            {
                return _original.IsHovered(controlBase);
            }
        }

        internal void DrawCell(CellDrawer drawer, GridRowPainting gridRowPainting)
        {
            Color resultForeColor = ForeColor, resultBackColor = BackColor;
            if (!_allowTransparentBackColor || DesignMode)
            {
                if (resultBackColor == Color.Transparent && ColorScheme != null)
                    resultBackColor = ColorScheme.GetBackColorIgnoreTransparentBackground();
                if (resultBackColor == Color.Transparent)
                    resultBackColor = _GetDefaultBackColor();
            }
            gridRowPainting = GetGridRowPainting(wrapper => wrapper(gridRowPainting), false);
            gridRowPainting.AdjustBackColorForControls(resultBackColor, delegate (Color color) { resultBackColor = color; });
            gridRowPainting.AdjustForeColorForControls(delegate (Color color) { resultForeColor = color; });

            drawer(resultForeColor, resultBackColor, RowSeparator, ColumnSeparator,
                SelectRowOnClick && (_grid == null || _grid._AllowHighlighitingSelectRowOnClickColumns()));
        }

        bool _allowTransparentBackColor = true;
        [BehaviorCategory, DefaultValue(true)]
        public bool AllowTransparentBackColor
        {
            get { return _allowTransparentBackColor; }
            set { _allowTransparentBackColor = value; }
        }

        internal delegate void CellDrawer(Color foreColor, Color backColor, bool drawLineSeparator, bool drawColumnSeparator, bool boldSeparators);

        Func<bool> _getVisibleForPainting;
        internal void BeginGridPainting()
        {
            var visible = Visible;
            _getVisibleForPainting = () => visible;
            ((PrintableControl)this).BeginGridPaintingState();
            DoOnPrintableControls(control => control.BeginGridPaintingState());
        }

        void DoOnPrintableControls(Action<PrintableControl> action)
        {
            for (var i = 0; i < _controls.Count; i++)
            {
                var pc = _controls[i] as PrintableControl;
                if (pc != null)
                    action(pc);
            }
        }

        internal void EndGridPainting()
        {
            DoOnPrintableControls(control => control.EndGridPaintingState());
            _getVisibleForPainting = () => Visible;
            ((PrintableControl)this).EndGridPaintingState();
        }

        internal void ResizeColumnForTesting(int delta)
        {
            _widthWhenResizingStarted = Width;
            ResizeColumn(delta);
        }

        void ResizeColumn(int delta)
        {
            var newWidth = Math.Max(0, _widthWhenResizingStarted + delta);
            var newWidthForResetWidth = Math.Max(0, (_widthForResetWidth == null ? Width : _widthForResetWidth()) + newWidth - Width);
            _widthForResetWidth = () => newWidthForResetWidth;
            Width = newWidth;
            _columnResizingDelta = Width - _widthWhenResizingStarted;
            RefreshParent();
            _grid.DoUpdate();
            OnResizedByUser();
        }

        public event System.EventHandler ResizedByUser;

        protected virtual void OnResizedByUser()
        {
            EventHandler handler = ResizedByUser;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        internal bool IsVisibleAndWidthNotBound()
        {
            return Visible && !_controlExtender.IsWidthBound();
        }

        int HorzLocation { get { return GetRightToLeft() ? Right : Left; } }

        int _previousHorzLocation;
        Action _gridLayoutCompleted = () => { };
        internal void GridLayoutCompleted()
        {
            _gridLayoutCompleted();
            _previousHorzLocation = HorzLocation;
        }

        protected override void OnLoad()
        {
            base.OnLoad();

            _gridLayoutCompleted =
                () =>
                {
                    if (HorzLocation != _previousHorzLocation)
                        _attachableControl.LeftChanged(HorzLocation - _previousHorzLocation);
                };
        }

        internal void MoveBoundControlsLeft(int delta)
        {
            _attachableControl.LeftChanged(delta);
        }

        internal void MoveBoundControlsDown(int delta)
        {
            _attachableControl.TopChanged(delta);
        }

        internal void DrawIfVisible(Action draw)
        {
            if (_getVisibleForPainting()) draw();
        }

        GridColumnHeaderButton _headerButton;
        bool _selectRowOnClick;

        Rectangle GetHeaderButtonRectangle()
        {
            return GetHeaderButtonRectangle(GetHeaderRectangle(), _grid.GetRightToLeft());
        }

        Rectangle GetHeaderButtonRectangle(Rectangle headerRectangle, bool rightToLeft)
        {
            var result = Rectangle.Empty;
            var size = _headerButton.GetPreferredSize();
            if (_headerButton.HideSortStateIndicator)
            {
                headerRectangle.Width -= 2;
                if (rightToLeft) headerRectangle.X += 2;
            }
            else
            {
                headerRectangle = GetClickSection(headerRectangle);
                _sortState.DrawHeaderTextAndSortIcon(headerRectangle, rightToLeft, (rect, iconRect) => headerRectangle = rect);
            }
            result = new Rectangle(headerRectangle.Right - size.Width + 1, headerRectangle.Top + (headerRectangle.Height - size.Height) / 2, size.Width, size.Height);
            if (result.Top - headerRectangle.Top > 0)
                result.Y--;
            if (rightToLeft)
                result = new RightToLeftAdapter(headerRectangle).Translate(result);
            return result;
        }


        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new System.Drawing.Point Location { get { return base.Location; } set { base.Location = value; } }

        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        [System.ComponentModel.Browsable(true)]
        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new System.Drawing.Size Size { get { return base.Size; } set { base.Size = value; } }
        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public new int Width
        {
            get { return base.Width; }
            set { base.Width = Math.Max(0, value); }
        }

        public bool SelectRowOnClick
        {
            get { return _selectRowOnClick; }
            set
            {
                _selectRowOnClick = value;
                RefreshParent();
            }
        }

        class HeaderButtonContainer : GridColumnHeaderButtonContainer
        {
            GridColumn _parent;

            public HeaderButtonContainer(GridColumn parent)
            {
                _parent = parent;
            }

            public Rectangle Bounds
            {
                get
                {
                    return _parent.GetHeaderButtonRectangle(_parent.GetHeaderRectangle(), _parent._grid.GetRightToLeft());
                }
            }

            public void UpdateUI()
            {
                _parent.RefreshParent();
            }
        }

        internal void Clicked(Action<bool> selectClickedRow)
        {
            if (SelectRowOnClick)
                selectClickedRow(_controls.Count == 0);
        }

        internal void ResetSort()
        {
            _sortState.Reset(
                () =>
                {
                    _sortState = new ClearSort();
                    _InvokeUIPlatformCommand(RefreshParent);
                });
        }

        internal void SendControlsForPrinting(Action<IEnumerable<Control>> sendToMe)
        {
            sendToMe(_controls);
        }

        internal void SetAutoTabOrder(Func<int> nextTabIndex)
        {
            this.TabIndex = nextTabIndex();
            _attachableControl.SetAutoTabOrder(nextTabIndex);
            if (_controlsContainer == null)
                Form.SetTabOrderAcordingToPosition(Controls, GetRightToLeft(), false, nextTabIndex);
        }

        internal bool ContainsControl(Control control)
        {
            return _controlsContainer != null ? _controls.Contains(control) : Controls.Contains(control);
        }

        internal void BindPropertiesWhichAffectGridRows(PropertyBinder binder)
        {
            _binding.Bind(binder);
            _controlExtender._BindProperties(binder);
        }

        internal override void _BindProperties(PropertyBinder binder)
        {
            base._BindProperties(binder);
            _bindingWhichDoesNotAffectGridRows.Bind(binder);
        }

        internal void GridVisibleChanged()
        {
            _NotifyVisibleChangedToAttachableControl(Visible);
        }

        internal override Point _GetLocationForAdvancedAnchorOfAttachedControls()
        {
            return Point.Empty;
        }
    }
}