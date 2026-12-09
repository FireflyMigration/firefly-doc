using System;
using System.CodeDom;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing;
using System.Drawing.Design;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Engine;
using Firefly.Box.Testing;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.Designer;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;
using WizardOfOz.Witch.UI.Designer;

namespace Firefly.Box.UI
{
    /// <summary>
    /// Represents a grid display of rows.
    /// </summary>
    /// <remarks>
    /// This grid can be displayed on a user interface or as part of a report, using the <see cref="Firefly.Box.Printing.ReportSection"/>
    /// This grid allows for columns to be dragged on it, and control to be dragged into those columns.
    /// </remarks>
    [System.ComponentModel.ToolboxItem(true)]
#if NET6_0_OR_GREATER
    [System.ComponentModel.Designer(nameof(Grid.GridDesigner))]
#else
    [System.ComponentModel.Designer(typeof(Grid.GridDesigner))]
    [ToolboxBitmap(typeof(System.Windows.Forms.DataGrid))]
#endif
    public partial class Grid : ControlBase
    {
        public Grid()
        {
            _bindingWhichDoesNotAffectGridRows = new Binding(this);
            _rowHeight = new Property<int>(delegate (int value)
                                               {
                                                   DoLayout();
                                                   RefreshGrid();
                                               }, 25);
            _headerHeight = new Property<int>(delegate (int value)
                                                  {
                                                      DoLayout();
                                                      RefreshGrid();
                                                  }, 20);
            _rowSeparators = new Property<bool>(delegate
                                                    {
                                                        DoLayout();
                                                        RefreshGrid();
                                                    }, true);

            _columnSeparators = new Property<bool>(delegate
                                                       {
                                                           DoLayout();
                                                           RefreshGrid();
                                                       }, true);
            _doubleColumnSeparatorInFlatStyle = new Property<bool>(delegate
                                                       {
                                                           DoLayout();
                                                           RefreshGrid();
                                                       }, false);

            _showScrollbar = new Property<bool>(delegate (bool value)
                                                    {
                                                        DoLayout();
                                                        RefreshGrid();
                                                    }, true);
            _activeRowForeColor = new Property<Color>(
                delegate (Color value)
                {
                    RefreshGrid();
                    MakeChildControlsColorFitCurrentState();
                }, () =>
                {
                    if (ActiveRowStyle == GridActiveRowStyle.Border)
                        return SystemColors.ControlText;
                    else
                        return SystemColors.ActiveCaptionText;
                });

            _activeRowBackColor = new Property<Color>(
                delegate (Color value)
                {
                    RefreshGrid();
                    MakeChildControlsColorFitCurrentState();
                }, SystemColors.ActiveCaption);


            _alternatingBackColor = new Property<Color>(
                delegate (Color value)
                {
                    RefreshGrid();
                    MakeChildControlsColorFitCurrentState();
                }, _GetDefaultBackColor);
            _alternatingForeColor = new Property<Color>(
                delegate (Color value)
                {
                    RefreshGrid();
                    MakeChildControlsColorFitCurrentState();
                }, _GetDefaultForeColor);

            _columnHeadersBackColor = new Property<Color>(delegate { RefreshGrid(); }, Color.Empty);
            _columnHeadersForeColor = new Property<Color>(delegate { RefreshGrid(); }, Color.Empty);
            _separatorsBackColor = new Property<Color>(delegate { RefreshGrid(); }, Color.Empty);
            _separatorsForeColor = new Property<Color>(delegate { RefreshGrid(); }, Color.Empty);

            ParentChanged += delegate
                                 {
                                     if (Parent != null)
                                         foreach (object o in Parent.Controls)
                                         {
                                             Grid g = o as Grid;
                                             if (g != null && g != this)
                                                 throw new NotSupportedException(
                                                     "Only one grid is supported for each Form/Report Section");
                                         }
                                 };


            _fixedSize = new Property<bool>(false);
            _border = new Property<ControlBorderStyle>(delegate (ControlBorderStyle value)
                                                           {
                                                               DoLayout();
                                                               RefreshGrid();
                                                           }, ControlBorderStyle.Thin);

            _activeRowColorScheme = ColorScheme.Create(_activeRowForeColor, _activeRowBackColor,
                "ActiveRowForeColor", "ActiveRowBackColor", "ActiveRowColorScheme");
            _columnHeadersColorScheme = ColorScheme.Create(_columnHeadersForeColor, _columnHeadersBackColor, "ColumnHeadersForeColor", "ColumnHeadersBackColor", "ColumnHeadersColorScheme");
            _separatorsColorScheme = ColorScheme.Create(_separatorsForeColor, _separatorsBackColor, "SeparatorsForeColor", "SeparatorsBackColor", "SeparatorsColorScheme");
            _alternatingColorScheme = ColorScheme.Create(_alternatingForeColor, _alternatingBackColor, nameof(AlternatingForeColor), "AlternatingBackColor", "AlternatingColorScheme");

            _rowBackColor = new Property<Color>(
                delegate (Color value)
                {
                    RefreshGrid();
                    MakeChildControlsColorFitCurrentState();
                }, _GetDefaultBackColor);
            _rowForeColor = new Property<Color>(
                delegate (Color value)
                {
                    RefreshGrid();
                    MakeChildControlsColorFitCurrentState();
                }, _GetDefaultForeColor);
            _rowColorScheme = ColorScheme.Create(_rowForeColor, _rowBackColor, nameof(RowForeColor), nameof(RowBackColor), nameof(RowColorScheme));

            _toolTip = new ToolTip();

            _scrollBar = CreateGridScrollBar();
            _scrollBar.SetScrollingHandler(new mySBHandler(this));
            Controls.Add(_scrollBar);
            _hScrollBar = new HScrollBar();
            Controls.Add(_hScrollBar);
            Controls.Add(_littleSquareNextToHScrollBar);
            _littleSquareNextToHScrollBar.BackColor = SystemColors.Control;
            _hScrollBar.ValueChanged +=
                (sender, args) =>
                {
                    DoLayout();
                    RefreshGrid();
                };
            ResizeRedraw = true;
            StandardPaging = true;
            AllowVisibleEmptyRowWhenNoRows = true;
        }

        Binding _bindingWhichDoesNotAffectGridRows;

        internal override void InternalForceRecalculationAndUpdateYourState()
        {
            _bindingWhichDoesNotAffectGridRows.Apply();
            base.InternalForceRecalculationAndUpdateYourState();
        }

        protected virtual GridScrollBarBase CreateGridScrollBar()
        {
            return new GridScrollBar();
        }

        class mySBHandler : IGridScrollBarScrollingHandler
        {
            Grid _parent;

            public mySBHandler(Grid parent)
            {
                _parent = parent;
            }

            void Raise(Command commandToRaise, Command commandToRaiseIfControlKeyIsDown)
            {
                _parent._Raise(ModifierKeys == Keys.Control ? commandToRaiseIfControlKeyIsDown : commandToRaise);
            }

            public void SmallDecrement()
            {
                Raise(Command.GoToPreviousRow, Command.GoToPreviousRowWhileMultiSelecting);
            }

            public void SmallIncrement()
            {
                Raise(Command.GoToNextRow, Command.GoToNextRowWhileMultiSelecting);
            }

            public void LargeDecrement()
            {
                Raise(Command.GoToPreviousPage, Command.GoToPreviousPageWhileMultiSelecting);
            }

            public void LargeIncrement()
            {
                Raise(Command.GoToNextPage, Command.GoToNextPageWhileMultiSelecting);
            }

            public void Start()
            {
                Raise(Command.GoToFirstRow, Command.GoToFirstRowWhileMultiSelecting);
            }

            public void End()
            {
                Raise(Command.GoToLastRow, Command.GoToLastRowWhileMultiSelecting);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            HideToolTip();
            foreach (var tip in _toolTips)
            {
                if (tip.Active)
                    tip.Active = false;
            }
            base.OnMouseLeave(e);

            this.Cursor = null;

            foreach (GridMouseActionsListener listenersClass in _columns)
            {
                listenersClass.MouseLeave();
            }

            _hoveredRowIndex = -1;
            if (_hovered != null && _hovered.GetControlBase()._InvalidateOnHover())
                DoInvalidate();
            _hovered = null;
        }

        Firefly.Box.UI.ToolTip _toolTip;
        System.Windows.Forms.Timer _toolTipTimer;
        string _currentToolTipText;
        void ShowToolTip(string text)
        {
            if (_currentToolTipText == text) return;
            HideToolTip();

            _currentToolTipText = text;
            if (!IsHandleCreated) return;

            _toolTipTimer = new System.Windows.Forms.Timer();
            _toolTipTimer.Interval = 500;
            _toolTipTimer.Tick +=
                (sender, e) =>
                {
                    _toolTipTimer.Stop();
                    _toolTipTimer.Dispose();
                    _toolTipTimer = null;
                    Point pos = PointToClient(System.Windows.Forms.Control.MousePosition);
                    pos.Offset(0, 20);
                    _toolTip.Show(text, this, pos, _toolTip.AutoPopDelay);
                };
            _toolTipTimer.Start();
        }

        void HideToolTip()
        {
            _currentToolTipText = "";
            if (!IsHandleCreated) return;

            if (_toolTipTimer != null)
            {
                _toolTipTimer.Stop();
                _toolTipTimer.Dispose();
            }
            Firefly.Box.Context.Current.InvokeUICommand(() =>
                _toolTip.Hide(this));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_toolTipTimer != null)
                {
                    _toolTipTimer.Stop();
                    _toolTipTimer.Dispose();
                }
                _toolTip.Dispose();
            }
            base.Dispose(disposing);
        }

        internal override void InternalVirtualOnMouseMove(MouseEventArgs e)
        {
            GridHotSpot newHovered = null;

            _dragState.MouseMove(e,
                delegate
                {
                    System.Windows.Forms.Cursor c = null;
                    foreach (GridMouseActionsListener listener in _columns)
                    {
                        listener.MouseOver(e.Location,
                            delegate (System.Windows.Forms.Cursor newCursor)
                            {
                                c = newCursor;
                            });
                        if (c != null)
                            break;
                    }
                    bool toolTipFound = false;
                    foreach (var tip in _toolTips)
                    {
                        if (!toolTipFound && tip.Area.Contains(e.Location))
                        {
                            if (!tip.Active)
                            {
                                ShowToolTip(tip.Text);
                                tip.Active = true;
                            }
                            toolTipFound = true;
                        }
                        else if (tip.Active)
                        {
                            tip.Active = false;
                        }
                    }
                    if (!toolTipFound)
                        HideToolTip();

                    DoOnGridHotSpotAndReturnTrueIfFound(e.Location, true,
                        spot =>
                        {
                            newHovered = spot;
                            _actionsForControls.SetHoveredControl(newHovered.GetControlBase());
                            c = newHovered.GetControlBase()._GetHoveringCursor() ?? c;
                        });

                    if (c != null)
                    {
                        if (c != this.Cursor)
                            this.Cursor = c;
                    }
                    else
                    {
                        this.Cursor = null;
                    }

                    DoOnRowAtLocation(e.Location.Y, i => _hoveredRowIndex = i, () => _hoveredRowIndex = -1);
                });
            if (newHovered != _hovered)
            {
                if (_hovered != null && _hovered.GetControlBase()._InvalidateOnHover() ||
                    newHovered != null && newHovered.GetControlBase()._InvalidateOnHover())
                    DoInvalidate();
                _hovered = newHovered;
            }
            if (newHovered == null)
                base.InternalVirtualOnMouseMove(e);
        }

        GridHotSpot _hovered;
        int _hoveredRowIndex = -1;
        bool _boundsModifiedDueToAdvancedAnchor;

        internal override void _BoundsModifiedDueToAdvancedAnchor()
        {
            _boundsModifiedDueToAdvancedAnchor = true;
        }

        internal override void _DoDragDrop(Action<IDataObject> doOnDataObject)
        {
            _dragState.DoDragDrop(() => base._DoDragDrop(doOnDataObject));
        }

        internal override bool _AlwaysPaintChildControls()
        {
            return true;
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            int width = 0;
            foreach (System.Windows.Forms.Control control in Controls)
            {
                GridColumn gc = control as GridColumn;
                if (gc != null)
                    width += gc.Width;
            }

            return
                new Size(width + (Scrollbar ? _scrollBar.Width : 0) + GetGridStyle().GetBorderLeftPadding() +
                         GetGridStyle().GetBorderRightPadding(), Height);
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            DoLayout();
        }

        protected override void OnParentRightToLeftChanged(EventArgs e)
        {
            base.OnParentRightToLeftChanged(e);
            _RightToLeftChanged();
        }

        internal override void _ProvideMaxToleratedFormWidthReduction(Action<int> provide)
        {
            if (!IgnoreAdvancedAnchorWidthWhenNoVisibleAutoResizeColumns ||
                !AdvancedAnchor.Enabled || AdvancedAnchor.RightPercentage == 0) return;

            var hasAutoResizeColumns = false;
            var totalAutoResizeColumnsWidth = 0;
            _columns.ForEach(
                column =>
                {
                    if (column._IsVisibleIncludingBindVisible() && column.AutoResize)
                    {
                        hasAutoResizeColumns = true;
                        totalAutoResizeColumnsWidth += column.Width;
                    }
                });
            if (hasAutoResizeColumns)
            {
                var maxToleratedFormWidthReduction = totalAutoResizeColumnsWidth;
                var c = (ControlBase)this;
                while (c != null)
                {
                    if (!c.AdvancedAnchor.Enabled || c.AdvancedAnchor.RightPercentage == 0) return;
                    maxToleratedFormWidthReduction = c.DeferredLeft * c.AdvancedAnchor.LeftPercentage / 100 + maxToleratedFormWidthReduction * 100 / c.AdvancedAnchor.RightPercentage;
                    c = c._GetPseudoContainer();
                }
                provide(maxToleratedFormWidthReduction);
            }
        }

        internal override void _RightToLeftChanged()
        {
            _toolTip.RightToLeft = GetRightToLeft();
            _hScrollBar.RightToLeft = GetRightToLeft() ? RightToLeft.Yes : RightToLeft.No;
            DoLayout();
            RefreshGrid();
            Refresh();
        }

        internal void IterateRows(Action runForEachRow, Action runWhenDone)
        {
            DoWhileControlsAreInTheGridPaintingState(
                () =>
                {
                    _state.IterateRows(delegate (bool marked) { runForEachRow(); });
                    runWhenDone();
                });
        }

        bool _layoutInitialized = false;
        bool _layoutSuspended = false;
        static int _scrollBarWidth = SystemInformation.VerticalScrollBarWidth;
        int _gridWidthAtLastLayout = 0;
        GridColumn[] _columnsOrderAtLastLayout;

        System.Drawing.Rectangle TranslateRTL(System.Drawing.Rectangle source)
        {
            PositionTranslator rectConverter = GetRightToLeft()
                                                   ? (PositionTranslator)new RightToLeftAdapter(ClientRectangle)
                                                   : (PositionTranslator)SimplePositionTranslator.Instance;
            return rectConverter.Translate(source);
        }

        internal void DoLayout()
        {
            if (!_layoutInitialized || _layoutSuspended || _creatingControl || _controlsAreInGridPaintingState ||
                Parent == null || (FindForm() != null && Form.IsFormMinimized(FindForm()))) return;

            if (_IsPrinting())
            {
                LayoutColumnsAndReturnTotalColumnWidth((col, left) => col.DeferredLeft = left);
                return;
            }
            ForTestingDoLayout();
        }

        internal void FitHeightToRows(double rowCount)
        {
            this.Height = (int)(rowCount * RowHeight) + HeaderHeight + 2 * GetGridStyle().GetBorderVerticalPadding() - 2;
        }

        internal override void ControlHasBeenInvalidated()
        {
            _gridIsLogicallyPainted = false;
        }

        internal override bool _ContainsTransparentParts()
        {
            return base._ContainsTransparentParts() || !_drawPartialRow;
        }

        bool _printingMode = false;

        internal override void AddProperties(ControlBase.PropertiesCollector collector)
        {
            base.AddProperties(collector);

            collector.AddProperties(_border, _columnSeparators, _fixedSize,
                                    _rowSeparators, _rowHeight, _showScrollbar, _headerHeight, _headerOnEveryPage);
        }

        internal override void _StyleChanged()
        {
            base._StyleChanged();
            DoLayout();
            RefreshGrid();
        }
        internal override void _ColorsChanged()
        {
            base._ColorsChanged();
            RefreshGrid();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            DoLayout();
        }

        GridScrollBarBase _scrollBar;

        GridPrintableControl _currentPrintedGrid;

        internal void PrintRow(FormPrinter p, CreateFormPrintingCommand generator, Action<Action<PrintableControl>> printControls, bool splitForPageBreak, bool allowControlExpention, Action newPageDueToLackOfHeight, int height, bool autoZOrder)
        {
            Func<bool, bool, PrintableGrid> createNewGridForm =
                delegate (bool isFirstWriteToTable, bool newPage)
                {
                    if (p.AutoNewPage && height > p.HeightUntilEndOfPage || newPage)
                        newPageDueToLackOfHeight();

                    _currentPrintedGrid = new GridPrintableControl(Bounds, this, splitForPageBreak, _headerOnEveryPage.Value || isFirstWriteToTable ? _headerHeight.Value : 0,
                        command => new GridWriterClass(command), 0, allowControlExpention);

                    var myPrintCommand = generator();
                    var printer = new AdvancedPrinterClass(p.GetStringMeasurer(), p.HeightUntilEndOfPage, allowControlExpention, false, myPrintCommand.Add);
                    var gridPrinted = false;
                    Action printGrid =
                        delegate
                        {
                            gridPrinted = true;
                            _currentPrintedGrid.AddItemTo(printer);
                            printGrid = delegate { };
                        };
                    printControls(
                        delegate (PrintableControl control)
                        {
                            if (control == this)
                            {
                                printGrid();
                            }
                            else if (!autoZOrder && gridPrinted && control.BoundsIntersectWith(Bounds))
                                _currentPrintedGrid.AddPrintableControl(control);
                            else
                                control.AddItemTo(printer);
                        });
                    printGrid();
                    int resultHeight = height + printer.HeightOfSet;
                    myPrintCommand.SetFormHeight(resultHeight);
                    p.Print(myPrintCommand);

                    if (!DrawFixedSize && resultHeight > height)
                    {
                        var offsetHeight = printer.GetOfsetFor(Bottom) - printer.GetOfsetFor(Top);
                        if (offsetHeight > 0)
                            _currentPrintedGrid.AdjustOriginalHeight(Height + offsetHeight);
                    }

                    return _currentPrintedGrid;
                };

            CreatePrintableGridForm c = (newPage) => createNewGridForm(false, newPage);

            p.PrintGridRow(this, currentGridState =>
                                     {
                                         var x = currentGridState as GridPrintableControl;
                                         if (x != null)
                                             _currentPrintedGrid = x;
                                         if (!_firstRowOfGridPrinted || x == null)
                                             createNewGridForm(true, false);

                                         _currentPrintedGrid.PrintRow(p, c, (rectangle, spot) => { }, false, false, false);
                                         _firstRowOfGridPrinted = true;
                                         return _currentPrintedGrid;
                                     });
        }

        bool _firstRowOfGridPrinted = false;

        class GridRowPaintingHoverDecorator : GridRowPainting
        {
            GridRowPainting _decorated;

            public GridRowPaintingHoverDecorator(GridRowPainting decorated)
            {
                _decorated = decorated;
            }

            public bool IncludeUICues()
            {
                return _decorated.IncludeUICues();
            }

            public bool UseOriginalControlColors()
            {
                return _decorated.UseOriginalControlColors();
            }

            public void AdjustForeColorForControls(Action<Color> adjust)
            {
                _decorated.AdjustForeColorForControls(adjust);
            }

            public void AdjustBackColorForControls(Color originalColor, Action<Color> adjust)
            {
                _decorated.AdjustBackColorForControls(originalColor, adjust);
            }

            public void AdjustForeColorForColumns(Action<Color> adjust)
            {
                _decorated.AdjustForeColorForColumns(adjust);
            }

            public void AdjustBackColorForColumns(Action<Color> adjust)
            {
                _decorated.AdjustBackColorForColumns(adjust);
            }

            public bool IsHovered(ControlBase controlBase)
            {
                return controlBase._IsHovered();
            }
        }

        class GridRowPaintingForActiveRow : GridRowPainting
        {
            Grid _parent;
            GridRowPainting _decorated;
            GridActiveRowStyleStrategy _activeRowStyle;

            public GridRowPaintingForActiveRow(Grid parent, GridRowPainting decorated, GridActiveRowStyleStrategy activeRowStyle)
            {
                _decorated = decorated;
                _parent = parent;
                _activeRowStyle = activeRowStyle;
            }

            public bool IncludeUICues()
            {
                return true;
            }

            public bool UseOriginalControlColors()
            {
                return _decorated.UseOriginalControlColors();
            }

            public void AdjustForeColorForControls(Action<Color> adjust)
            {
                if (_activeRowStyle.AdjustControlsForeColor() && _parent.GetRowCount() > 1)
                    AdjustForeColorForColumns(adjust);
                else
                    _decorated.AdjustForeColorForControls(adjust);
            }

            public void AdjustBackColorForControls(Color originalColor, Action<Color> adjust)
            {
                if (_activeRowStyle.AdjustControlsBackColor() && _parent.GetRowCount() > 1)
                    AdjustBackColorForColumns(adjust);
                else
                    _decorated.AdjustBackColorForControls(originalColor, adjust);
            }

            public void AdjustForeColorForColumns(Action<Color> adjust)
            {
                _activeRowStyle.PaintRowBackground(() =>
                    adjust(_parent._paintActiveRowAsDimmed ? SystemColors.GrayText : _parent.ActiveRowForeColor), () => _decorated.AdjustForeColorForColumns(adjust));
            }

            public void AdjustBackColorForColumns(Action<Color> adjust)
            {
                _activeRowStyle.PaintRowBackground(() =>
                    adjust(_parent._paintActiveRowAsDimmed ? SystemColors.ControlLight : _parent.ActiveRowBackColor), () => _decorated.AdjustBackColorForColumns(adjust));
            }

            public bool IsHovered(ControlBase controlBase)
            {
                return _decorated.IsHovered(controlBase);
            }
        }

        class GridRowPaintingForBackColor : GridRowPainting
        {
            Func<Color> _getBackColor;
            bool _alwaysForceControlBackColor;

            public GridRowPaintingForBackColor(Func<Color> getBackColor, bool alwaysForceControlBackColor)
            {
                _getBackColor = getBackColor;
                _alwaysForceControlBackColor = alwaysForceControlBackColor;
            }

            public bool IncludeUICues()
            {
                return false;
            }

            public bool UseOriginalControlColors()
            {
                return true;
            }

            public void AdjustForeColorForControls(Action<Color> adjust)
            {
            }

            public void AdjustBackColorForControls(Color originalColor, Action<Color> adjust)
            {
                if (_alwaysForceControlBackColor || originalColor == Color.Transparent)
                    adjust(_getBackColor());
            }

            public void AdjustForeColorForColumns(Action<Color> adjust)
            {
            }

            public void AdjustBackColorForColumns(Action<Color> adjust)
            {
                adjust(_getBackColor());
            }

            public bool IsHovered(ControlBase controlBase)
            {
                return false;
            }
        }

        delegate PrintableGrid CreatePrintableGridForm(bool newPage);
        delegate void PrintToDelegate(AdvancedPrinter p);

        interface PrintableGrid
        {
            void PrintRow(FormPrinter p, CreatePrintableGridForm createPrintableGridForm, Action<Rectangle, GridHotSpot> collectHotSpots, bool markedRow, bool hideColumnData, bool thereAreMultiSelectedRows);
            void PrintSplittableRow(FormPrinter p, CreatePrintableGridForm createNewGridForm, int originalRowHeight, PrintToDelegate whatToPrintToThatRow, GridRowPainting gridRowPainting, bool markedRow, bool hideColumnData, bool thereAreMultiSelectedRows);
        }
        class DummyPrintableGrid : PrintableGrid
        {
            public void PrintRow(FormPrinter p, CreatePrintableGridForm createPrintableGridForm, Action<Rectangle, GridHotSpot> collectHotSpots, bool markedRow, bool hideColumnData, bool thereAreMultiSelectedRows)
            {
            }

            public void PrintSplittableRow(FormPrinter p, CreatePrintableGridForm createNewGridForm, int originalRowHeight, PrintToDelegate whatToPrintToThatRow, GridRowPainting gridRowPainting, bool markedRow, bool hideColumnData, bool thereAreMultiSelectedRows)
            {
            }
        }

        bool _blockGridLogicalPainting = false;
        bool _gridIsLogicallyPainted = false;
        FormPrintingCommand _formPrintingCommand;

        class ToolTipInfo
        {
            Rectangle _area;
            string _text;
            public bool Active;

            public ToolTipInfo(Rectangle area, string text)
            {
                _area = area;
                _text = text;
            }

            public Rectangle Area
            {
                get { return _area; }
            }

            public string Text
            {
                get { return _text; }
            }
        }

        List<HotSpot> _hotSpots = new List<HotSpot>();
        class HotSpot
        {
            Rectangle _area;
            GridHotSpot _gridHotSpot;

            public HotSpot(Rectangle area, GridHotSpot gridHotSpot)
            {
                _area = area;
                _gridHotSpot = gridHotSpot;
            }

            public Rectangle Area
            {
                get { return _area; }
            }

            public GridHotSpot GridHotSpot
            {
                get { return _gridHotSpot; }
            }
        }

        protected override void OnDragOver(DragEventArgs drgevent)
        {
            base.OnDragOver(drgevent);

            HandleDragDropEvent(drgevent, (controlBase, args) => controlBase._OnDragEnter(drgevent),
                () =>
                {
                    var p = PointToClient(new Point(drgevent.X, drgevent.Y));
                    if (DoOnGridHotSpotAndReturnTrueIfFound(p, true,
                        spot => spot.GetControlBase()._OnDragEnter(drgevent))) return;
                    drgevent.Effect = AllowDrop ? drgevent.AllowedEffect : DragDropEffects.None;
                });
        }

        public new bool AllowDrop { get; set; }

        protected override void OnDragDrop(DragEventArgs drgevent)
        {
            base.OnDragDrop(drgevent);

            HandleDragDropEvent(drgevent, (controlBase, args) => controlBase._OnDragDrop(drgevent),
                () => _Drop(drgevent, () => { }));
        }

        internal override void _DoDrop(DragEventArgs args)
        {
            if (!_actionsForControls.IsFormInFocus() && AllowDrop)
            {
                _InvokeDragDropCommandAndReturnTrueIfHandled();
                return;
            }
            _InvokeUIPlatformCommand(
                () =>
                {
                    var location = this.PointToClient(new Point(args.X, args.Y));
                    if (DoOnGridHotSpotAndReturnTrueIfFound(location, true, spot => { }))
                    {
                        GotoControlOnDifferentRow(
                            location,
                            (controlBase, controlClicked, clickControlOnGrid) =>
                            {
                                clickControlOnGrid(controlBase, controlClicked, false,
                                    MouseButtons, () => { }, () => { });
                                controlBase.InternalOnDragDrop(args);
                            });
                    }
                    else if (AllowDrop)
                        _InvokeDragDropCommandAndReturnTrueIfHandled();
                });
        }

        void HandleDragDropEvent(DragEventArgs e, Action<ControlBase, DragEventArgs> action, Action doDefault)
        {
            System.Windows.Forms.Control parent = this.Parent;
            if (_GetLayer().IsBackground() || parent == null)
            {
                doDefault();
                return;
            }
            var parentPoint = parent.PointToClient(new Point(e.X, e.Y));
            for (var i = parent.Controls.GetChildIndex(this) + 1; i < parent.Controls.Count; i++)
            {
                var controlBase = parent.Controls[i] as ControlBase;
                if (controlBase != null && controlBase.Bounds.Contains(parentPoint) && controlBase.Visible && controlBase.Enabled)
                {
                    action(controlBase, e);
                    return;
                }
            }
            doDefault();
        }

        List<ToolTipInfo> _toolTips = new List<ToolTipInfo>();
        bool _controlsAreInGridPaintingState = false;
        void DoWhileControlsAreInTheGridPaintingState(Action doThis)
        {
            if (_controlsAreInGridPaintingState)
            {
                doThis();
                return;
            }
            ((PrintableControl)this).BeginGridPaintingState();
            _columns.ForEach(column => column.BeginGridPainting());
            _controlsAreInGridPaintingState = true;
            try
            {
                doThis();
            }
            finally
            {
                ((PrintableControl)this).EndGridPaintingState();
                _columns.ForEach(column => column.EndGridPainting());
                _controlsAreInGridPaintingState = false;
            }
        }

        internal void PaintGridPartToWriter(IPrinterWriter writer, Point paintingOrigin, Rectangle partBounds, StringMeasurer measurer,
            Func<GridWriterClassWriteCommand, GridWriter> createGridWriter)
        {
            if (!_gridIsLogicallyPainted && !(_blockGridLogicalPainting && _formPrintingCommand != null))
            {
                _formPrintingCommand = new myGridPainter();
                var thereAreMultiSelectedRows = MultiSelectRowsCount > 0;

                var formPrinter = new myDummyFormPrinter(this, measurer);
                _toolTips.Clear();
                _hotSpots.Clear();
                DoWhileControlsAreInTheGridPaintingState(
                    delegate
                    {
                        var atLeastOneRowWasPainted = false;
                        _currentPrintedGrid = new GridPrintableControl(ClientRectangle, this, false, _headerHeight.Value, createGridWriter, -_hScrollBar.Value, false);
                        _currentPrintedGrid.AddItemTo(new AdvancedPrinterClass(measurer, Height + 10, false, false, _formPrintingCommand.Add));

                        _state.IterateRows(
                            delegate (bool markedRow)
                            {
                                _currentPrintedGrid.PrintRow(formPrinter, page => new DummyPrintableGrid(),
                                    (rectangle, s) =>
                                    {
                                        if (!string.IsNullOrEmpty(s.GetToolTipText()))
                                            _toolTips.Add(new ToolTipInfo(rectangle, s.GetToolTipText()));
                                        _hotSpots.Insert(0, new HotSpot(rectangle, s));
                                    }, markedRow, false, thereAreMultiSelectedRows);
                                atLeastOneRowWasPainted = true;
                            });
                        if (!atLeastOneRowWasPainted)
                            _currentPrintedGrid.PrintRow(formPrinter, page => new DummyPrintableGrid(), delegate { }, false, true, false);

                        _gridIsLogicallyPainted = true;
                    });
            }
            Rectangle partBoundsAdjusted = partBounds;
            partBoundsAdjusted.Inflate(1, 1);
            partBoundsAdjusted.Offset(-1, -1);
            _formPrintingCommand.PrintTo(new MyPrinterWriter(writer,
                delegate (Rectangle areaAboutToBePainted, Action<Rectangle> paintToThisArea)
                {
                    if (!areaAboutToBePainted.IntersectsWith(partBoundsAdjusted)) return;
                    Rectangle adjustedArea = areaAboutToBePainted;
                    adjustedArea.Offset(paintingOrigin);
                    paintToThisArea(adjustedArea);
                }));
        }

        GridRowPainting WrapGridRowPainting(GridRowPainting wrapMe, int rowIndex, bool markedRow, bool thereAreMultiSelectedRows)
        {
            var r = wrapMe;
            if (rowIndex == _hoveredRowIndex)
                r = new GridRowPaintingHoverDecorator(wrapMe);
            var activeRowStyle = _activeRowStyle;
            _multiSelectRowStyle.SetStyleForRow(_activeRowIndex >= 0 && rowIndex == _activeRowIndex, markedRow, thereAreMultiSelectedRows,
                () => r = new GridRowPaintingForActiveRow(this, r, _activeRowStyle),
                () => r = new GridRowPaintingForActiveRow(this, r, GridActiveRowStyleStrategy.FromEnum(GridActiveRowStyle.RowAndControlsColor)));
            return r;
        }
        GridRowPainting GetGridRowPaintingForColumns(int index, bool markedRow, bool thereAreMultiSelectedRows)
        {
            GridRowPainting result = new NormalGridRowPainting();
            if (_gridRowColorStyle == GridRowColorStyle.BackColorByGridAndControls)
                result = new GridRowPaintingForBackColor(() => BackColor, true);
            else if (_gridRowColorStyle == GridRowColorStyle.AlternatingRowBackColorAndControls ||
                _gridRowColorStyle == GridRowColorStyle.AlternatingRowBackColor)
                result = GetGridRowPaintingWithAlternatingRowBackColor(index, true);
            else if (_gridRowColorStyle == GridRowColorStyle.BackColorByRowAndControls)
                result = new GridRowPaintingForBackColor(() => RowBackColor, true);
            return WrapGridRowPainting(result, index, markedRow, thereAreMultiSelectedRows);
        }

        GridRowPainting GetGridRowPaintingWithAlternatingRowBackColor(int rowIndex, bool alwaysForceControlBackColor)
        {
            if (rowIndex % 2 == 0 ? _firstRowShownInAlternatingBackColor : !_firstRowShownInAlternatingBackColor)
                return new GridRowPaintingForBackColor(() => AlternatingBackColor, alwaysForceControlBackColor);
            if (_gridRowColorStyle == GridRowColorStyle.BackColorByRowAndControls)
                return new GridRowPaintingForBackColor(() => RowBackColor == Color.Transparent && RowColorScheme != null ? RowColorScheme.GetBackColorIgnoreTransparentBackground() : RowBackColor, alwaysForceControlBackColor);
            return new GridRowPaintingForBackColor(() => BackColor == Color.Transparent && ColorScheme != null ? ColorScheme.GetBackColorIgnoreTransparentBackground() : BackColor, alwaysForceControlBackColor);
        }

        GridRowPaintingProvider GetGridRowPaintingProviderForControls(int rowIndex, bool markedRow, bool thereAreMultiSelectedRows)
        {
            GridRowPainting result = new NormalGridRowPainting();
            if (_gridRowColorStyle == GridRowColorStyle.AlternatingRowBackColorAndControls ||
                _gridRowColorStyle == GridRowColorStyle.AlternatingRowBackColor)
                result = GetGridRowPaintingWithAlternatingRowBackColor(rowIndex,
                    _gridRowColorStyle == GridRowColorStyle.AlternatingRowBackColor);
            return wrapper => WrapGridRowPainting(wrapper(result), rowIndex, markedRow, thereAreMultiSelectedRows);
        }

        internal delegate GridRowPainting GridRowPaintingProvider(Func<GridRowPainting, GridRowPainting> wrapper);

        class myGridPainter : FormPrintingCommand
        {
            Action<IPrinterWriter> _paint = writer => { };
            public ItemInPrintCommand Add(Rectangle area, PrintableItemDelegate item, bool resizeToFitInContainer)
            {
                _paint = w => item(w, area);
                return new myItemInPrintCommand(area);
            }

            class myItemInPrintCommand : ItemInPrintCommand
            {
                Rectangle _area;

                public myItemInPrintCommand(Rectangle area)
                {
                    _area = area;
                }

                public void SetHeight(int height)
                {
                    _area = new Rectangle(_area.Left, _area.Top, _area.Width, height);
                }

                public Rectangle Area
                {
                    get { return _area; }
                }

                public void OffsetTop(int offest)
                {
                    _area.Offset(0, offest);
                }
            }

            public void SetFormHeight(double height)
            {
            }

            public void PrintTo(IPrinterWriter w)
            {
                _paint(w);
            }

            public double Height
            {
                get { return 0; }
            }
        }

        internal void PaintGridForTesting(IPrinterWriter writer)
        {
            PaintGridPartToWriter(writer, Point.Empty, ClientRectangle, (StringMeasurer)writer, command => new GridWriterClass(command));
        }

        internal void PaintGridForTesting(IPrinterWriter writer, GridWriter gridWriter)
        {
            PaintGridPartToWriter(writer, Point.Empty, ClientRectangle, (StringMeasurer)writer, command => gridWriter);
        }

        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            _lastBounds = _GetBoundsOffsetByAutoScrollPosition(new Rectangle(x, y, width, height));
            if (!_scaling && !DesignMode && _wasActivatedForUI)
                AffectBoundControls(_GetBoundsOffsetByAutoScrollPosition(Bounds), _lastBounds);
            base.SetBoundsCore(x, y, width, height, specified);
            _gridIsLogicallyPainted = false;
        }

        void AffectBoundControls(Rectangle oldBounds, Rectangle newBounds)
        {
            if (oldBounds.Left != newBounds.Left)
            {
                foreach (var c in _columns)
                    c.MoveBoundControlsLeft(newBounds.Left - oldBounds.Left);
            }
            if (oldBounds.Top != newBounds.Top)
            {
                foreach (var c in _columns)
                    c.MoveBoundControlsDown(newBounds.Top - oldBounds.Top);
            }
        }

        Rectangle _lastBounds = Rectangle.Empty;
        protected override void OnLocationChanged(EventArgs e)
        {
            var b = _GetBoundsOffsetByAutoScrollPosition(Bounds);
            if (b.Location != _lastBounds.Location)
            {
                if (_isHeightBound)
                    AffectBoundControls(_lastBounds, b);
                _lastBounds = b;
            }
            base.OnLocationChanged(e);
        }

        Rectangle _GetBoundsOffsetByAutoScrollPosition(Rectangle bounds)
        {
            var asp = _controlExtender.GetAutoScrollPosition();
            return new Rectangle(bounds.Location - new Size(asp.X, asp.Y), bounds.Size);
        }

        class MyPrinterWriter : PrinterWriterDelegator
        {
            BeforePaint _beforePaint;

            public MyPrinterWriter(IPrinterWriter writer, BeforePaint beforePaint)
                : base(writer)
            {
                _beforePaint = beforePaint;
            }

            public override void Print(System.Drawing.Rectangle area, PrintableItemDelegate item)
            {
                _beforePaint(area, delegate (Rectangle obj) { item(this, obj); });
            }
        }

        internal override void InternalPaint(IPrinterWriter printerWriter, AdvancedPrinter advancedPrinter, Rectangle area, StringMeasurer measurer)
        {
            PaintGridPartToWriter(printerWriter, area.Location, ClientRectangle, measurer, command => new GridWriterClass(command));
        }

        internal override void _PaintOnTopOfOtherControls(IPrinterWriter w, Rectangle area, StringMeasurer measurer)
        {
            if (_currentPrintedGrid != null)
                _currentPrintedGrid.PaintOnTopOfOtherControls(w, area);
        }

        internal override ControlStyle _GetDefaultControlStyle()
        {
            return ControlStyle.Standard;
        }

        internal override Color _GetDefaultBackColor()
        {
            return SystemColors.Window;
        }

        internal override Color _GetDefaultForeColor()
        {
            return SystemColors.ControlText;
        }

        class myDummyFormPrinter : WizardOfOz.Witch.Printing.FormPrinter
        {
            Grid _parent;
            StringMeasurer _measurer;
            public myDummyFormPrinter(Grid parent, StringMeasurer measurer)
            {
                _measurer = measurer;
                _parent = parent;
            }

            public StringMeasurer GetStringMeasurer()
            {
                return _measurer;
            }

            public void Print(PrinterWriterPrintCommand command)
            {
            }

            public double HeightUntilEndOfPage
            {
                get { return _parent.Height + 10; }
            }

            public double HeightFromStartOfPage
            {
                get { throw new NotImplementedException(); }
            }

            public bool AutoNewPage
            {
                get { return true; }
            }

            public void NewPage()
            {
                throw new NotImplementedException();
            }

            bool _firstRowPrinted = false;
            public void PrintGridRow(object gridRowContext, PrintGridRowAndReturnStateToStore printTheRowAndReturnStateToStore)
            {
                printTheRowAndReturnStateToStore(!_firstRowPrinted);
                _firstRowPrinted = true;
            }

            public void EndCurrentPageWithoutStartingANewOne()
            {
            }

            public void AboutToPrint(double sectionHeight, Action newPageStartedDueToLackOfSpace)
            {

            }
        }

        #region Grid

        System.Collections.Generic.List<LateBoundRecomputeItem> _propertiesOfGridControls =
            new System.Collections.Generic.List<WizardOfOz.Witch.Engine.LateBoundRecomputeItem>();
        new class PropertiesCollector : PropertyBinder
        {
            Grid _parent;
            public PropertiesCollector(Grid parent)
            {
                _parent = parent;
            }

            public void BindProperties(params LateBoundRecomputeItem[] properties)
            {
                _parent._propertiesOfGridControls.AddRange(properties);
            }
        }

        class GridBindingClass : GridForTask, GridRows, CollectStateHelper, GridForScroller
        {
            Grid _parent;

            public GridBindingClass(Grid parent)
            {
                _parent = parent;
            }

            bool _repaintWholeGrid = false;
            bool _firstRowShownInAlternatingBackColor = false;

            int _gridRowCount = 1;

            class RowState
            {
                public DataProviderRow Row;
                public SavedState State;

                public RowState(DataProviderRow row, SavedState state)
                {
                    Row = row;
                    State = state;
                }
            }

            System.Collections.Generic.List<RowState> _gridStateList = new System.Collections.Generic.List<RowState>();

            public int ParkedRowIndex
            {
                get
                {
                    DataProviderRow current = _rowNavigatorForControl.GetCurrentRow();
                    for (int i = 0; i < _gridStateList.Count; i++)
                    {
                        if (DataProviderRowComparer.AreRowsSame(_gridStateList[i].Row, current)) return i;
                    }
                    return -1;
                }
            }

            public int VisibleRowCount { get { return _gridRowCount; } }
            public int ParkableRowCount { get { return _lastRowIsPartial ? _gridRowCount - 1 : _gridRowCount; } }
            int VisibleContentRowCount { get { return _parent._drawPartialRowContent ? VisibleRowCount : ParkableRowCount; } }

            public bool AllowMultiSelection
            {
                get { return _parent._allowMultiSelect; }
            }

            public bool ActiveRowConsideredSelected
            {
                get { return false; }
            }

            public bool EnableInsertRowWhileInsertInUpdate
            {
                get
                {
                    return true;
                }
            }

            public void ScrollScreen(Scroller scroller, Action<Action<Navigator, Step>> leaveRowAndDo)
            {
                bool onEdge = scroller.IsOnEdgeOfPage(this);
                leaveRowAndDo(
                    delegate (Navigator obj, Step step)
                    {
                        if (!_parent.StandardPaging)
                        {
                            var previousActiveRowIndex = ParkedRowIndex;
                            var j = scroller.EdgeRowIndex(this);

                            _rowNavigatorForControl.UseTempCursor(
                                cursor =>
                                {
                                    if (j >= 0 && j < _gridStateList.Count)
                                        cursor.SetPositionTo(_gridStateList[j].Row, scroller.AlwaysRecollectState());

                                    if (scroller.StepWithDirection(step) || scroller.AlwaysRecollectState())
                                    {
                                        Clear();
                                        AddCurrentState();
                                        var i = 0;
                                        while (i < ParkableRowCount - 1)
                                        {
                                            var gridParkedRow = GetGridParkedRow();
                                            if (!scroller.StepWithDirection(step))
                                            {
                                                scroller.MoveActiveRow(ParkableRowCount - i - 1,
                                                                       delta => previousActiveRowIndex += delta);
                                                break;
                                            }
                                            scroller.Scroll(gridParkedRow);
                                            i++;
                                        }
                                        if (GetLastRowIndex() >= 0 && GetLastRowIndex() < VisibleContentRowCount - 1)
                                        {
                                            cursor.SetPositionTo(_gridStateList[GetLastRowIndex()].Row);
                                            while (GetLastRowIndex() < VisibleContentRowCount - 1 && cursor.MoveNext())
                                                AddCurrentState();
                                        }
                                    }
                                    else previousActiveRowIndex = j;
                                }, false);
                            j = Math.Max(Math.Min(_gridStateList.Count - 1, previousActiveRowIndex), 0);
                            if (j >= 0 && j < _gridStateList.Count)
                                obj.SetPositionToRow(_gridStateList[j].Row);
                        }
                        else
                        {
                            if (!onEdge)
                            {
                                var j = scroller.EdgeRowIndex(this);
                                if (j >= 0 && j < _gridStateList.Count)
                                    obj.SetPositionToRow(_gridStateList[j].Row);
                            }
                            else
                            {
                                var i = 0;
                                while (i < ParkableRowCount - 1)
                                {
                                    var gridParkedRow = GetGridParkedRow();
                                    if (!scroller.StepWithDirection(step)) break;
                                    scroller.Scroll(gridParkedRow);
                                    i++;
                                }
                                obj.Move(scroller.GetDirectedRows());
                            }
                        }
                    });
            }

            public void ScrollToEdgeRow(Scroller scroller, Action<Action<Navigator, Step>> leaveRowAndDo)
            {
                leaveRowAndDo(
                    delegate (Navigator obj, Step step)
                    {
                        var j = scroller.EdgeRowIndex(this);
                        if (j >= 0 && j < _gridStateList.Count)
                            obj.SetPositionToRow(_gridStateList[j].Row);
                    });
            }

            public void CheckKeyContext(KeyContextResult result)
            {
                if (_parent.UseUpDownArrowKeysForControlNavigationIfThereIsOnlyOneVisibleRow && ParkableRowCount <= 1)
                    return;
                result.HasRowNavigationControl();
            }

            public bool AllowInsertActivity()
            {
                return true;
            }


            public void Remove(DataProviderRow row, Action rowRemovedFromGrid)
            {
                int index = _gridStateList.FindIndex(obj => DataProviderRowComparer.AreRowsSame(obj.Row, row));
                if (index >= 0)
                {
                    _gridStateList.RemoveAt(index);
                    _repaintWholeGrid = true;
                    FillGridToEnd(delegate { });
                    rowRemovedFromGrid();
                }
            }

            bool _fillingGridToEnd;
            void FillGridToEnd(Action<TempCursor> doBeforeFilling)
            {
                if (_fillingGridToEnd || GetLastRowIndex() < 0 || GetLastRowIndex() >= VisibleContentRowCount - 1)
                    return;
                _fillingGridToEnd = true;
                try
                {
                    _rowNavigatorForControl.UseTempCursor(
                        delegate (TempCursor obj)
                        {
                            doBeforeFilling(obj);
                            obj.SetPositionTo(_gridStateList[GetLastRowIndex()].Row);
                            while (GetLastRowIndex() < VisibleContentRowCount - 1 && obj.MoveNext())
                                AddCurrentState();
                        }, true);
                }
                finally
                {
                    _fillingGridToEnd = false;
                }
            }

            SavedState ReplaceWithCurrentState()
            {
                if (ParkedRowIndex < 0) return new NullSavedState();
                if (!_rowNavigatorForControl.IsActive()) return _gridStateList[ParkedRowIndex].State;
                var s = SaveState();
                _gridStateList[ParkedRowIndex].State = s;
                return s;
            }

            public void IterateRows(RunForEachRow runForEachRow)
            {
                if (_gridStateList.Count == 0)
                {
                    if (_dummyRowState != null)
                        runForEachRow(false);
                    return;
                }
                var s = ReplaceWithCurrentState();
                foreach (RowState rowState in _gridStateList.ToArray())
                {
                    _rowNavigatorForControl.SetGridRowStateToControls(rowState.State.Restore);
                    runForEachRow(_rowNavigatorForControl.IsRowSelected(rowState.Row));
                }
                _rowNavigatorForControl.SetGridRowStateToControls(s.Restore);
            }

            public void Repaint()
            {
                _parent._actionsForControls.DoOnUIThread(
                    () =>
                    {
                        _parent._blockGridLogicalPainting = false;

                        if (_rowNavigatorForControl != null && ParkedRowIndex > GetLastParkableRowIndex())
                        {
                            var tooManyRows = ParkedRowIndex - GetLastParkableRowIndex();
                            _gridStateList.RemoveRange(0, tooManyRows);
                            if (tooManyRows % 2 != 0)
                                _firstRowShownInAlternatingBackColor = !_firstRowShownInAlternatingBackColor;
                            _repaintWholeGrid = true;
                            _parent._NotifyUIObserver(() => FillGridToEnd(delegate { }));
                        }

                        var oldIndex = _parent._activeRowIndex;
                        var oldActiveRowControlsVisible = _parent._activeRowControlsVisible;
                        _parent._activeRowIndex = ParkedRowIndex;
                        _parent._paintActiveRowAsDimmed = _parent._dimActiveRowIfNotFocused && !_rowNavigatorForControl.IsActive();
                        _parent._activeRowControlsVisible = _rowNavigatorForControl.IsActive();

                        Func<int, int, Rectangle> getRowAreaRectangleWithTheGivenTopAndHeight =
                            (top, height) => _parent.TranslateRTL(
                                                 new Rectangle(0, top, _parent.ClientRectangle.Width -
                                                                       _parent.GetGridStyle().GetBorderRightPadding() -
                                                                       (_parent._showScrollbar.Value ? _scrollBarWidth : 0), height));

                        var rowAreaTop = _parent.HeaderHeight - 2 + _parent.GetGridStyle().GetBorderVerticalPadding();
                        if (oldIndex != _parent._activeRowIndex || (oldActiveRowControlsVisible != _parent._activeRowControlsVisible))
                        {
                            _parent.DoLayout();
                            if (!_repaintWholeGrid)
                            {
                                Action<int> invalidateRow =
                                    index => _parent.DoInvalidate(getRowAreaRectangleWithTheGivenTopAndHeight(
                                                                      rowAreaTop + index * (_parent.RowHeight), _parent.RowHeight + 4));
                                invalidateRow(oldIndex);
                                invalidateRow(_parent._activeRowIndex);
                            }
                        }
                        if (_repaintWholeGrid)
                        {
                            rowAreaTop = Math.Max(rowAreaTop, 0);
                            _parent.DoInvalidate(getRowAreaRectangleWithTheGivenTopAndHeight(
                                rowAreaTop, _parent.ClientRectangle.Height - Math.Max(rowAreaTop - 1, 0) - _parent.GetGridStyle().GetBorderVerticalPadding()));
                            if (_parent._controlsContainer != null)
                                _parent._controlsContainer.DoInvalidate();
                        }
                        _parent._firstRowShownInAlternatingBackColor = _firstRowShownInAlternatingBackColor;
                        _parent.MakeChildControlsColorFitCurrentState();
                        _parent.RefreshGrid(_repaintWholeGrid);

                        _parent._suspendManager.AddSuspendedCommandWithId(_updateCommandId, () => _parent._suspendManager.Layout.DoUpdate(_parent), () => !_parent.IsDisposed, true);

                        AdjustScrollBar(_parent._scrollBar);

                        _repaintWholeGrid = false;
                    });
            }

            public void ReplaceWithCurrentStateIfParkedOnRow()
            {
                ReplaceWithCurrentState();
            }

            public void AddCurrentStateIfNotParkedOnRow()
            {
                if (ParkedRowIndex < 0)
                    AddCurrentState();
            }

            public void SetRowNavigator(RowNavigatorForControl rowNavigatorForControl)
            {
                Clear();
                _parent._columns.ForEach(column => column.ResetSort());
                _rowNavigatorForControl = rowNavigatorForControl;
                _parent._gridClient = new GridClientWrapperForUIThread(new myGridClient(rowNavigatorForControl, this), _parent._NotifyUIObserver);
                _parent._actionsForControls.DoOnUIThread(_parent.NotifySize);
            }

            public bool AreYouParkedOnLastParkableRow()
            {
                return ParkedRowIndex == ParkableRowCount - 1;
            }

            public int GetLastRowIndex()
            {
                return System.Math.Min(_gridStateList.Count, VisibleContentRowCount) - 1;
            }

            int GridRows.GetLastRowIndex()
            {
                return Math.Max(GetLastRowIndex(), _dummyRowState != null ? 0 : -1);
            }

            public int GetFirstRowIndex()
            {
                return Math.Min(0, _gridStateList.Count - 1);
            }

            public bool AreYouParkedOnFirstVisibleRow()
            {
                return ParkedRowIndex == 0;
            }

            class GridParkedRowClass : GridParkedRow
            {
                GridBindingClass _parent;
                int _parkedIndex;
                public GridParkedRowClass(GridBindingClass parent)
                {
                    _parent = parent;
                    _parkedIndex = _parent.ParkedRowIndex;
                }

                public void MoveDownOne()
                {
                    if (_parkedIndex == _parent._gridStateList.Count - 1)
                        _parent.AddCurrentState();
                }

                public void MoveUpOne()
                {
                    if (_parkedIndex == 0)
                        _parent.InsertCurrentState(0);
                }
            }

            public GridParkedRow GetGridParkedRow()
            {
                return new GridParkedRowClass(this);
            }
            public override string ToString()
            {
                StringBuilder result = new StringBuilder();
                foreach (SavedState state in _gridStateList)
                {
                    if (result.Length > 0)
                        result.Append(", ");
                    result.Append(state.ToString());
                }
                return "{" + result + "}";
            }

            public void InsertCurrentState(DataProviderRow afterThisOne)
            {
                InsertCurrentState(_gridStateList.FindIndex(obj => DataProviderRowComparer.AreRowsSame(obj.Row, afterThisOne)) + 1);
            }

            public void InsertCurrentStateAtTop()
            {
                InsertCurrentState(0);
            }

            public int GetLastParkableRowIndex()
            {
                return System.Math.Min(_gridStateList.Count, ParkableRowCount) - 1;
            }

            void InsertCurrentState(int i)
            {
                InsertState(i);
            }

            void InsertState(int i)
            {
                _removeDummyRow();
                var rs = new RowState(_rowNavigatorForControl.GetCurrentRow(), SaveState());
                if (i >= _gridStateList.Count)
                {
                    _gridStateList.Add(rs);
                    if (_gridStateList.Count > VisibleContentRowCount)
                    {
                        _gridStateList.RemoveAt(0);
                        _firstRowShownInAlternatingBackColor = !_firstRowShownInAlternatingBackColor;
                        _repaintWholeGrid = true;
                    }
                }
                else
                {
                    _gridStateList.Insert(i, rs);
                    if (_gridStateList.Count > VisibleContentRowCount)
                    {
                        _gridStateList.RemoveAt(_gridStateList.Count - 1);
                        if (i == 0)
                            _firstRowShownInAlternatingBackColor = !_firstRowShownInAlternatingBackColor;
                    }
                    _repaintWholeGrid = true;
                }
                _rowNavigatorForControl.RefreshPagingCommandsEnabledState();
            }

            public void AddCurrentState()
            {
                InsertState(_gridStateList.Count);
            }

            RowNavigatorForControl _rowNavigatorForControl = new dummyRowNavigatorForControl();
            bool _suspendAdjustScrollBar = false;

            class myGridClient : GridClient
            {
                RowNavigatorForControl _rowNavigator;
                GridBindingClass _parent;

                public myGridClient(RowNavigatorForControl wrapped, GridBindingClass parent)
                {
                    _rowNavigator = wrapped;
                    _parent = parent;
                }

                public void Move(int targetRowIndex, Action doAfterLeavingRow, Action<GoToControl> provideGotoControl, bool multiSelectAsYouGo)
                {
                    if (targetRowIndex < _parent._gridStateList.Count)
                    {
                        if (targetRowIndex == _parent._parent._activeRowIndex)
                        {
                            provideGotoControl(
                                (control, reached) =>
                                {
                                    _parent._rowNavigatorForControl.NavigateInFlow(navigateInRowFlow => navigateInRowFlow(control, reached));
                                });
                        }
                        else
                        {
                            _parent._rowNavigatorForControl.GotoRow(_parent._gridStateList[targetRowIndex].Row,
                                !multiSelectAsYouGo && !_rowNavigator.IsRowSelected(_parent._gridStateList[targetRowIndex].Row),
                                multiSelectAsYouGo, false, doAfterLeavingRow, provideGotoControl);
                        }
                        _parent.Repaint();
                    }
                }

                public void IHave(int thisNumberOfRows, bool lastRowIsPartial)
                {
                    if (_parent._gridRowCount == thisNumberOfRows &&
                        _parent._lastRowIsPartial == lastRowIsPartial) return;

                    _parent._lastRowIsPartial = lastRowIsPartial;
                    _parent._gridRowCount = System.Math.Max(1, thisNumberOfRows);

                    if (_parent._parent._blockGridLogicalPainting) return;

                    _parent._parent._actionsForControls.GridResized(
                        () =>
                        {
                            _parent.ReplaceWithCurrentState();
                            var indexOfLastRequiredRow = Math.Max(_parent.VisibleContentRowCount - 1, _parent.ParkedRowIndex);
                            if (_parent._gridStateList.Count > indexOfLastRequiredRow + 1)
                                _parent._gridStateList.RemoveRange(indexOfLastRequiredRow + 1, _parent._gridStateList.Count - (indexOfLastRequiredRow + 1));
                            _parent._parent.DoWhileControlsAreInTheGridPaintingState(
                                () =>
                                {
                                    _parent.FillGridToEnd(
                                        c =>
                                        {
                                            /*
                                            foreach (RowState rowState in _parent._gridStateList.ToArray())
                                            {
                                                rowState.State.Restore();
                                                foreach (var x in _parent._parent._propertiesOfGridControls)
                                                    x.ForceRecalculationAndUpdate();
                                                rowState.State = _parent.SaveState();
                                            }*/
                                        });

                                    if (_parent.ParkedRowIndex >= 0)
                                    {
                                        _parent._gridStateList[_parent.ParkedRowIndex].State.Restore();
                                        /*
                                        foreach (var x in _parent._parent._propertiesOfGridControls)
                                            x.ForceRecalculationAndUpdate();
                                        _parent._gridStateList[_parent.ParkedRowIndex].State = _parent.SaveState();*/
                                    }
                                });
                            _parent.Repaint();
                        });
                }


                public void ChangeSortTo(Sort orderByCommand, Action onSuccess, bool gotoFirstRowOnSort)
                {
                    _rowNavigator.ChangeSortTo(orderByCommand, onSuccess, gotoFirstRowOnSort);
                }

                public void SelectRow(int rowIndex, bool clearPreviousSelection, bool selectRange)
                {
                    if (rowIndex < _parent._gridStateList.Count)
                        _rowNavigator.SelectRow(_parent._gridStateList[rowIndex].Row, clearPreviousSelection, selectRange);
                }

                public bool IsRowSelected(int rowIndex)
                {
                    return rowIndex >= 0 && rowIndex < _parent._gridStateList.Count &&
                           _rowNavigator.IsRowSelected(_parent._gridStateList[rowIndex].Row);
                }
            }

            void AdjustScrollBar(GridScrollBarBase scrollBar)
            {
                if (_suspendAdjustScrollBar)
                    return;
                _suspendAdjustScrollBar = true;
                _rowNavigatorForControl.AdjustScrollBar(scrollBar);
                _suspendAdjustScrollBar = false;
            }

            public void RepositionTo(RowOrientedCursor cursor, Action<WhereToParkAfterRefreshingView> where, int oldParkedRowIndex)
            {
                var whereResult = new myWhereToParkAfterRefreshingView(this, oldParkedRowIndex);
                where(whereResult);
                Clear();
                var b = _firstRowShownInAlternatingBackColor;
                AddCurrentState();
                new GridPositioning(ParkableRowCount, cursor, whereResult.Result, whereResult.NeverBelowResult).CalcParkOnIndex(delegate { });
                cursor.RepositionToRow();
                if (_lastRowIsPartial)
                    FillGridToEnd(delegate { });
                _firstRowShownInAlternatingBackColor = b;
            }

            public DataProviderRow GetTopRow()
            {
                if (_gridStateList.Count == 0) return null;
                return _gridStateList[0].Row;
            }

            class myWhereToParkAfterRefreshingView : WhereToParkAfterRefreshingView
            {
                GridBindingClass _parent;
                int _oldParkedRowIndex;
                public int Result;
                public bool NeverBelowResult;

                public myWhereToParkAfterRefreshingView(GridBindingClass parent, int oldParkedRowIndex)
                {
                    _parent = parent;
                    _oldParkedRowIndex = oldParkedRowIndex;
                }

                public void First()
                {
                    Result = 0;
                    NeverBelowResult = true;
                }

                public void Last()
                {
                    Result = _parent.ParkableRowCount - 1;
                }
                public void AsBefore(DataProviderRow previouslyParkedRow)
                {
                    if (_oldParkedRowIndex >= 0)
                    {
                        Result = _oldParkedRowIndex;
                        NeverBelowResult = true;
                    }
                    else
                        Default();
                }

                public void Default()
                {
                    if (_parent._parent.StartOnRowPosition == GridStartOnRowPosition.TopRow)
                        First();
                    else
                    {
                        Result = (int)System.Math.Floor((double)(_parent.VisibleRowCount + 1) / 2) - 1;
                        if (_parent._parent.StartOnRowPosition == GridStartOnRowPosition.MiddleRowNeverBelow)
                            NeverBelowResult = true;
                    }
                }
            }
            bool _lastRowIsPartial;

            public void Deactivate()
            {
                _repaintWholeGrid = true;
                Repaint();
            }

            public void Initialize(SubQueryResultProvider queryResultProvider, Action<Action<RowInitializer>> provideRowInitializer, bool preloadData, Action<RowsNavigator> toMe, Action<RowsOnScreen> useRowsOnScreen)
            {
                useRowsOnScreen(new myRowsOnScreen(this));
            }

            class myRowsOnScreen : RowsOnScreen
            {
                GridBindingClass _parent;

                public myRowsOnScreen(GridBindingClass parent)
                {
                    _parent = parent;
                }

                public bool RowExists(DataProviderRow row)
                {
                    return _parent._gridStateList.Exists(state => state.Row.IsEqualTo(row));
                }

                public int HowManyRowsAreVisible()
                {
                    return _parent.VisibleContentRowCount;
                }
            }

            public int GetParkedRowIndex()
            {
                return ParkedRowIndex;
            }

            public void CollectState(Action<CollectStateHelper> collect)
            {
                _parent._blockGridLogicalPainting = true;
                try
                {
                    collect(this);
                }
                finally
                {
                    _parent._blockGridLogicalPainting = false;
                }
            }

            public void ForcePaintForEveryRowInBusinessProcess(Action forcePaint)
            {
                if (AreYouParkedOnLastParkableRow())
                    forcePaint();
            }

            SavedState _dummyRowState;
            Action _removeDummyRow = () => { };
            public void ShowDummyRow()
            {
                if (_gridStateList.Count == 0 && _parent.AllowVisibleEmptyRowWhenNoRows)
                {
                    _removeDummyRow();
                    _dummyRowState = SaveState();
                    _removeDummyRow =
                        () =>
                        {
                            _dummyRowState = null;
                            _removeDummyRow = () => { };
                        };
                }
            }

            public void OrderByChanged()
            {
                _parent._columns.ForEach(column => column.ResetSort());
            }

            public bool PagingWouldDoNothing(DataProviderRow becauseThisRowIsAlreadyVisible)
            {
                if (_parent.StandardPaging) return false;
                var i = _gridStateList.FindIndex(rowState => rowState.Row.IsEqualTo(becauseThisRowIsAlreadyVisible));
                return i >= 0 && i < ParkableRowCount;
            }

            public void Clear()
            {
                _gridStateList.Clear();
                _repaintWholeGrid = true;
            }

            public DataProviderRow GetRowAtPosition(int i)
            {
                return i < 0 ? _gridStateList[0].Row : i >= _gridStateList.Count ? _gridStateList[_gridStateList.Count - 1].Row : _gridStateList[i].Row;
            }

            public void SelectedRowsChanged()
            {
                _repaintWholeGrid = true;
            }

            Guid _updateCommandId = Guid.NewGuid();

            SavedStateClass _lastSavedState = new SavedStateClass();

            SavedState SaveState()
            {
                _lastSavedState = _lastSavedState.CreateWithSameCapacity();
                //_rowNavigatorForControl.AddStateTo(_lastSavedState);
                foreach (LateBoundRecomputeItem item in _parent._propertiesOfGridControls)
                    item.AddStateTo(_lastSavedState);
                return _lastSavedState;
            }

            public bool Contains(DataProviderRow oldRow)
            {
                return _gridStateList.Exists(x => oldRow.IsEqualTo(x.Row));
            }

            public void GotoNextOrPreviousRow(Action go)
            {
                go();
            }

            public void Idle()
            {
            }

            public bool ScrollRowsOnMouseWheel(bool mouseWheelScrollsRowsOnlyIfFormContainsGrid)
            {
                return true;
            }
        }

        internal override void _BindProperties(PropertyBinder binder)
        {
            base._BindProperties(binder);
            _bindingWhichDoesNotAffectGridRows.Bind(binder);

            var propsCollector = new PropertiesCollector(this);
            base._BindProperties(propsCollector);
            foreach (GridColumn column in _columns)
            {
                column.BindPropertiesWhichAffectGridRows(propsCollector);
                column.ApplyToControls(toMe => toMe.BindProperties(propsCollector));
            }
            binder.BindProperties(new myRecomputeItemForBoundPropertiesOfGridRows(this));

        }

        class myRecomputeItemForBoundPropertiesOfGridRows : RecomputeItem, LateBoundRecomputeItem
        {
            Grid _parent;

            public myRecomputeItemForBoundPropertiesOfGridRows(Grid parent)
            {
                _parent = parent;
            }

            public void AddStateTo(StateCollector stateCollector)
            {
            }

            public void DoCompute(bool isNewRow, bool updateOriginalValues, ContextUser contextUser)
            {
            }

            public void ExtractRecumputePathButDoNotDoCompute(bool inNoRowsState, ContextUser contextUser)
            {
            }

            public void ReComputeBecause(RecomputeItem itemChanged, ContextUser contextUser)
            {
            }

            public void SetOriginalValue(bool useDefaultValue, bool startOfRow)
            {
            }
            public void RestoreToStartOfRow()
            {
            }

            public bool AreYou(ColumnBase column)
            {
                return false;
            }

            public void ReevaulateControlExpressions(ContextUser contextUser)
            {
            }

            public ReomputeItemChangedChecker GetState()
            {
                return new DummyReomputeItemChangedChecker();
            }

            public RecomputeInfo Info { get; set; }
            public void AddToQueryRecomputePathArray(Action<ColumnBase> add)
            {
            }

            public bool AreYouFrom(IdentifierProvider identifier)
            {
                return false;
            }

            public void ComputeControlExpressionsForNonCurrentRow(ContextUser contextUser)
            {
                foreach (var x in _parent._propertiesOfGridControls)
                    x.ForceRecalculationAndUpdate();
            }

            RecomputeManagerForLateBoundRecomputeItem _manager;
            public void AttachToRecomputeManager(RecomputeManagerForLateBoundRecomputeItem manager)
            {
                if (_manager != null) _manager.RemoveControlExpression(this);
                _manager = manager;
                _manager.AddControlExpression(this);
            }

            public void UpdateProperty()
            {
            }

            public void ForceRecalculationAndUpdate()
            {
            }

            public void Reset()
            {
            }

            public void RecomputeAfterValueChangedEvents(ContextInstance ctx)
            {
            }
        }

        bool _firstRowShownInAlternatingBackColor = false;

        GridClient _gridClient = new dummyGridClient();
        class dummyGridClient : GridClient
        {
            public void Move(int targetRowIndex, Action doAfterLeavingRow, Action<GoToControl> provideGotoControl, bool multiSelectAsYouGo)
            {

            }

            public void IHave(int thisNumberOfRows, bool lastRowIsPartial)
            {
            }

            public void ChangeSortTo(Sort orderByCommand, Action onSuccess, bool gotoFirstRowOnSort)
            {
            }

            public void SelectRow(int rowIndex, bool clearPreviousSelection, bool selectRange)
            {
            }

            public bool IsRowSelected(int rowIndex)
            {
                return false;
            }
        }

        System.Collections.Generic.List<GridColumn> _columns
        {
            get
            {
                var columns = new System.Collections.Generic.List<GridColumn>();
                foreach (System.Windows.Forms.Control control in Controls)
                {
                    var gc = control as GridColumn;
                    if (gc != null)
                        columns.Add(gc);
                }
                return columns;
            }
        }
        System.Collections.Generic.List<GridColumn> _columnsOrderedByVisualAlignment
        {
            get
            {
                var cols = _columns;
                if (GetRightToLeft() && !RightToLeftLayout)
                    cols.Reverse();
                return cols;
            }
        }

        protected override void OnControlAdded(System.Windows.Forms.ControlEventArgs e)
        {
            IWindowTarget wt = null;
            if (DesignMode && e.Control == _hScrollBar)
                wt = e.Control.WindowTarget;
            base.OnControlAdded(e);
            if (wt != null)
                e.Control.WindowTarget = wt;
            if (!DesignMode)
            {
                var column = e.Control as GridColumn;
                if (column != null && !column.Visible && WidthByColumns)
                    ReflectChangeInColumnVisibleWidth(column, -column.DeferredWidth, i => { });
            }
            DoLayout();
            RefreshGrid();
        }

        protected override void OnLayout(System.Windows.Forms.LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            DoLayout();
            RefreshGrid();
        }

        protected override void InitLayout()
        {
            base.InitLayout();

            _layoutInitialized = true;
            DoLayout();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            var b = _GetBoundsOffsetByAutoScrollPosition(Bounds);
            if (_lastBounds != b)
            {
                if (_isHeightBound)
                    AffectBoundControls(_lastBounds, b);
                _lastBounds = b;
            }
            base.OnSizeChanged(e);
            if (!Form.IsFormMinimized(FindForm())) // not tested
                NotifySize();
        }

        void NotifySize()
        {
            SplitHeightToRows(_gridClient.IHave);
        }

        bool HScrollbarVisibleAndDrawHScrollBarBelowFullRows()
        {
            return !_drawPartialRow && !_drawPartialRowBehindScrollBar && _forTestingHScrollbarVisible;
        }

        void SplitHeightToRows(Action<int, bool> getRowCountAndIsLastPartial)
        {
            var heightForRows = Height - 2 * GetGridStyle().GetBorderVerticalPadding() - HeaderHeight + 2;
            if (HScrollbarVisibleAndDrawHScrollBarBelowFullRows())
                heightForRows -= _hScrollBar.Height;
            if (!_drawPartialRow)
                heightForRows = (int)Math.Floor(heightForRows / (float)RowHeight) * RowHeight;
            if (_forTestingHScrollbarVisible && !HScrollbarVisibleAndDrawHScrollBarBelowFullRows())
                heightForRows -= _hScrollBar.Height;
            var fullRowsThatFit = Math.Max(1, (int)Math.Floor(heightForRows / (float)RowHeight));
            var extraHeightLeft = heightForRows - fullRowsThatFit * RowHeight;
            getRowCountAndIsLastPartial(fullRowsThatFit + (extraHeightLeft > 0 ? 1 : 0), extraHeightLeft > 0);
        }

        int GetRowCount()
        {
            var c = 0;
            SplitHeightToRows((i, b) => c = i);
            return c;
        }

        int HowManyFullRowsWouldFitInGridHeight()
        {
            return Math.Max(1, (int)Math.Floor((Height - 2 * GetGridStyle().GetBorderVerticalPadding() - HeaderHeight + 2
                - (HScrollbarVisibleAndDrawHScrollBarBelowFullRows() ? SystemInformation.HorizontalScrollBarHeight : 0)) / (float)RowHeight));
        }

        internal override void _ActivateUI()
        {
            if (_wasActivatedForUI)
                return;

            if (Thread.CurrentThread.GetApartmentState() == ApartmentState.STA)
                base.AllowDrop = true;

            _controlsContainer = new ControlsContainer(_ZOrderAccordingToColumns());
            Controls.Add(_controlsContainer);

            _wasActivatedForUI = true;
            _toolTip.RightToLeft = GetRightToLeft();

            DoLayout();

            var f = FindForm();
            Action restoreForm = () => { };
            if (f != null)
            {
                var acceptButton = f.AcceptButton;
                var cancelButton = f.CancelButton;
                restoreForm =
                    () =>
                    {
                        f.AcceptButton = acceptButton;
                        f.CancelButton = cancelButton;
                    };
            }
            try
            {
                var c = _columns;
                for (int i = c.Count - 1; i >= 0; i--)
                    c[i].SetControlsContainer(_controlsContainer);
            }
            finally
            {
                restoreForm();
            }

            RefreshGrid();
        }

        internal override void _AddDataViewElements(DataViewElementsCollector toMe)
        {
            base._AddDataViewElements(toMe);

            var gb = new GridBindingClass(this);
            toMe.AddMultipleRowsControl(gb);
            _state = gb;
        }

        internal override bool UseDoubleBuffering()
        {
            return true;
        }

        internal void RefreshGrid()
        {
            if (_IsPrinting())
                return;
            DoInvalidate();
            _columns.ForEach(delegate (GridColumn obj) { obj.DoInvalidate(); });
            if (_controlsContainer != null)
                _controlsContainer.DoInvalidate();
            RefreshGrid(true);
        }

        void MakeChildControlsColorFitCurrentState()
        {
            GridRowPaintingProvider p = GetGridRowPaintingProviderForControls(_activeRowIndex, _gridClient.IsRowSelected(_activeRowIndex), MultiSelectRowsCount > 0);
            _columns.ForEach(delegate (GridColumn column) { column.SetChildControlsColorByGrid(p); });
        }

        void RefreshGrid(bool invalidate)
        {
            _gridIsLogicallyPainted = false;
        }

        int _activeRowIndex = -2;
        bool _activeRowControlsVisible = true;
        bool _paintActiveRowAsDimmed;
        bool _dimActiveRowIfNotFocused = true;
        public bool DimActiveRowIfNotFocused
        {
            get { return _dimActiveRowIfNotFocused; }
            set { _dimActiveRowIfNotFocused = value; }
        }

        GridRows _state = new NullGridState();
        delegate void LayoutColumnWithMe(int left, int width, bool visible, Action<Rectangle, bool> setRectAndVisibility);

        void SetRightToLeftLayout(System.Collections.Generic.List<GridColumn> columns, System.Action<GridColumn> whatToDo)
        {
            if (GetRightToLeft() && RightToLeftLayout)
                for (int i = columns.Count - 1; i >= 0; i--)
                    whatToDo(columns[i]);
            else
                for (int i = 0; i < columns.Count; i++)
                    whatToDo(columns[i]);
        }

        #endregion

        #region Properties

        Property<ControlBorderStyle> _border;
        [AppearanceCategory]
        public ControlBorderStyle Border { get { return _border.Value; } set { _border.Value = value; } }

        Property<bool> _fixedSize;
        [Doc.PropertyDocumentation("if this <This/> will resize according to it's number of rows, or will remain at it's original height. <printingOnly/>")]
        [AppearanceCategory]
        public bool FixedSize { get { return _fixedSize.Value; } set { _fixedSize.Value = value; } }

        Property<bool> _headerOnEveryPage = new Property<bool>(true);
        [Doc.PropertyDocumentation("the <This/> header will be displayed on every page. <printingOnly/>")]
        [AppearanceCategory]
        public bool HeaderOnEveryPage { get { return _headerOnEveryPage.Value; } set { _headerOnEveryPage.Value = value; } }

        Property<int> _rowHeight;
        [AppearanceCategory]
        public int RowHeight { get { return _rowHeight.Value; } set { _rowHeight.Value = value; } }

        Property<int> _headerHeight;
        [AppearanceCategory]
        public int HeaderHeight { get { return _headerHeight.Value; } set { _headerHeight.Value = value; } }

        Property<bool> _rowSeparators;
        [AppearanceCategory]
        [Doc.PropertyShouldDisplay]
        public bool RowSeparators { get { return _rowSeparators.Value; } set { _rowSeparators.Value = value; } }

        bool _extendLastColumnRowSeparatorsSpace = true;
        [AppearanceCategory]
        public bool ExtendLastColumnRowSeparators
        {
            get { return _extendLastColumnRowSeparatorsSpace; }
            set
            {
                _extendLastColumnRowSeparatorsSpace = value;
                RefreshGrid();
            }
        }

        [AppearanceCategory]
        [Obsolete("Had spelling mistake, use ExtendLastColumnRowSeparators instead")]
        public bool ExtendLastColumnRowSeperators
        {
            get { return ExtendLastColumnRowSeparators; }
            set
            {
                ExtendLastColumnRowSeparators = value;
            }
        }

        Property<bool> _columnSeparators;
        [AppearanceCategory]
        [Doc.PropertyShouldDisplay]
        public bool ColumnSeparators { get { return _columnSeparators.Value; } set { _columnSeparators.Value = value; } }

        Property<bool> _doubleColumnSeparatorInFlatStyle;
        [Doc.PropertyDocumentation("if double column separators will be used for the {0} style",
            FlatStyle.Flat)]
        [AppearanceCategory]
        public bool DoubleColumnSeparatorInFlatStyle { get { return _doubleColumnSeparatorInFlatStyle.Value; } set { _doubleColumnSeparatorInFlatStyle.Value = value; } }

        bool _lastColumnHeaderSeparator = false;
        [AppearanceCategory]
        [Doc.PropertyShouldDisplay]
        public bool LastColumnHeaderSeparator
        {
            get { return _lastColumnHeaderSeparator; }
            set
            {
                _lastColumnHeaderSeparator = value;
                RefreshGrid();
            }
        }

        bool _lastColumnSeparator = false;
        [AppearanceCategory]
        [Doc.PropertyShouldDisplay]
        public bool LastColumnSeparator
        {
            get { return _lastColumnSeparator; }
            set
            {
                _lastColumnSeparator = value;
                RefreshGrid();
            }
        }

        Property<bool> _showScrollbar;
        [AppearanceCategory]
        [Doc.PropertyShouldDisplay]
        public bool Scrollbar { get { return _showScrollbar.Value; } set { _showScrollbar.Value = value; } }

        bool _paintActiveRowBackColorOverGridLines;
        [AppearanceCategory]
        public bool PaintActiveRowBackColorOverGridLines { get { return _paintActiveRowBackColorOverGridLines; } set { _paintActiveRowBackColorOverGridLines = value; } }

        Property<bool> _allowUserToResizeColumns = new Property<bool>(false);
        [BehaviorCategory]
        public bool AllowUserToResizeColumns { get { return _allowUserToResizeColumns.Value; } set { _allowUserToResizeColumns.Value = value; } }

        bool _allowUserToReorderColumns = false;
        [BehaviorCategory, DefaultValue(false)]
        public bool AllowUserToReorderColumns { get { return _allowUserToReorderColumns; } set { _allowUserToReorderColumns = value; } }

        bool _drawPartialRow = true;
        [BehaviorCategory, DefaultValue(true)]
        public bool DrawPartialRow
        {
            get { return _drawPartialRow; }
            set
            {
                _drawPartialRow = value;
                DoLayout();
            }
        }

        bool _drawPartialRowContent = true;
        [BehaviorCategory, DefaultValue(true)]
        public bool DrawPartialRowContent
        {
            get { return _drawPartialRowContent; }
            set
            {
                _drawPartialRowContent = value;
                DoLayout();
            }
        }

        bool _drawPartialRowBehindScrollBar = true;
        [BehaviorCategory]
        public bool DrawPartialRowBehindScrollBar
        {
            get { return _drawPartialRowBehindScrollBar; }
            set
            {
                _drawPartialRowBehindScrollBar = value;
                DoLayout();
            }
        }

        GridActiveRowStyleStrategy _activeRowStyle = GridActiveRowStyleStrategy.GetDefault();
        [AppearanceCategory]
        public GridActiveRowStyle ActiveRowStyle
        {
            get { return _activeRowStyle.GetEnum(); }
            set
            {
                _activeRowStyle = GridActiveRowStyleStrategy.FromEnum(value);
            }
        }

        GridMultiSelectRowStyleStrategy _multiSelectRowStyle = GridMultiSelectRowStyleStrategy.GetDefault();
        [AppearanceCategory]
        public GridMultiSelectRowStyle MultiSelectRowStyle
        {
            get { return _multiSelectRowStyle.GetEnum(); }
            set
            {
                _multiSelectRowStyle = GridMultiSelectRowStyleStrategy.FromEnum(value);
            }
        }

        Property<System.Drawing.Color> _activeRowForeColor;


        [AppearanceCategory]
        public System.Drawing.Color ActiveRowForeColor
        {
            get { return _activeRowForeColor.Value; }
            set
            {
                _activeRowForeColor.Value = value;

            }
        }

        Property<System.Drawing.Color> _activeRowBackColor;
        [AppearanceCategory]
        public virtual System.Drawing.Color ActiveRowBackColor { get { return _activeRowBackColor.Value; } set { _activeRowBackColor.Value = value; } }

        SchemeHelper<ColorScheme> _activeRowColorScheme;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public virtual ColorScheme ActiveRowColorScheme { get { return _activeRowColorScheme.Value; } set { _activeRowColorScheme.Value = value; } }

        public event BindingEventHandler<ColorSchemeBindingEventArgs> BindActiveRowColorScheme
        {
            add { _bindingWhichDoesNotAffectGridRows.Add("ActiveRowColorScheme", () => ActiveRowColorScheme, x => ActiveRowColorScheme = x, value); }
            remove { _bindingWhichDoesNotAffectGridRows.Remove("ActiveRowColorScheme", value); }
        }
        public event BindingEventHandler<ColorBindingEventArgs> BindActiveRowForeColor
        {
            add { _bindingWhichDoesNotAffectGridRows.Add("ActiveRowForeColor", () => ActiveRowForeColor, x => ActiveRowForeColor = x, value); }
            remove { _bindingWhichDoesNotAffectGridRows.Remove("ActiveRowForeColor", value); }
        }
        public event BindingEventHandler<ColorBindingEventArgs> BindActiveRowBackColor
        {
            add { _bindingWhichDoesNotAffectGridRows.Add("ActiveRowBackColor", () => ActiveRowBackColor, x => ActiveRowBackColor = x, value); }
            remove { _bindingWhichDoesNotAffectGridRows.Remove("ActiveRowBackColor", value); }
        }

        SchemeHelper<ColorScheme> _alternatingColorScheme;
        Property<Color> _alternatingBackColor;
        Property<Color> _alternatingForeColor;
        [AppearanceCategory]
        public Color AlternatingBackColor { get { return _alternatingBackColor.Value; } set { _alternatingBackColor.Value = value; } }
        [AppearanceCategory]
        public Color AlternatingForeColor { get { return _alternatingForeColor.Value; } set { _alternatingForeColor.Value = value; } }
        [AppearanceCategory]
        public ColorScheme AlternatingColorScheme { get { return _alternatingColorScheme.Value; } set { _alternatingColorScheme.Value = value; } }

        SchemeHelper<ColorScheme> _rowColorScheme;
        Property<Color> _rowBackColor;
        Property<Color> _rowForeColor;
        [AppearanceCategory]
        public Color RowBackColor { get { return _rowBackColor.Value; } set { _rowBackColor.Value = value; } }
        [AppearanceCategory]
        public Color RowForeColor { get { return _rowForeColor.Value; } set { _rowForeColor.Value = value; } }
        [AppearanceCategory]
        public ColorScheme RowColorScheme { get { return _rowColorScheme.Value; } set { _rowColorScheme.Value = value; } }
        public event BindingEventHandler<ColorSchemeBindingEventArgs> BindRowColorScheme
        {
            add { _binding.Add("RowColorScheme", () => RowColorScheme, x => RowColorScheme = x, value); }
            remove { _binding.Remove("RowColorScheme", value); }
        }
        public event BindingEventHandler<ColorBindingEventArgs> BindRowForeColor
        {
            add { _binding.Add("RowForeColor", () => RowForeColor, x => RowForeColor = x, value); }
            remove { _binding.Remove("RowForeColor", value); }
        }
        public event BindingEventHandler<ColorBindingEventArgs> BindRowBackColor
        {
            add { _binding.Add("RowBackColor", () => RowBackColor, x => RowBackColor = x, value); }
            remove { _binding.Remove("RowBackColor", value); }
        }

        #endregion

        protected override System.Drawing.Size DefaultSize
        {
            get
            {
                return new System.Drawing.Size(240, 150);
            }
        }



        Type _gridColumnType = typeof(GridColumn), _defaultTextBoxType = typeof(Firefly.Box.UI.TextBox);
        protected Type GridColumnType
        {
            get { return _gridColumnType; }
            set { _gridColumnType = value; }
        }

        protected Type DefaultTextBoxType
        {
            get { return _defaultTextBoxType; }
            set { _defaultTextBoxType = value; }
        }

        class GridDesigner : Designer.ParentControlDesigner<Grid>, GridDesignerImpl.Client
        {
            GridDesignerImpl _impl;
            public GridDesigner()
            {
            }

            public override void Initialize(IComponent component)
            {
                base.Initialize(component);
                _impl.Initialize();
            }

            protected override void OnCreateHandle()
            {
                base.OnCreateHandle();
                UnhookChildControls(Control);
            }

            protected override void OnDragDrop(DragEventArgs de)
            {
                _impl.OnDragDrop(() => base.OnDragDrop(de));
            }

            protected override System.ComponentModel.IComponent[] CreateToolCore(System.Drawing.Design.ToolboxItem tool, int x, int y, int width, int height, bool hasLocation, bool hasSize)
            {
                return _impl.CreateToolCore(() => base.CreateToolCore(tool, x, y, width, height, hasLocation, hasSize));
            }

            public override void BuildDesigner(IDesignerBuilder builder)
            {
                _impl = new GridDesignerImpl(this);
                _impl.BuildDesigner(builder);
            }

            void GridDesignerImpl.Client.CreateTool(Type controlType)
            {
                CreateTool(new System.Drawing.Design.ToolboxItem(controlType));
            }

            object GridDesignerImpl.Client.GetService(Type serviceType)
            {
                return GetService(serviceType);
            }

            public void ShowScreenWizard(DataChooserManager.Client client, DataChooserManager.TreeFiller treeFiller, Action<object, string> setValue)
            {
                var screenWizard = new ScreenWizard(client, treeFiller);
                screenWizard.ShowDialog(setValue);
            }
        }

        internal class GridDesignerImpl : IServiceProvider
        {
            internal interface Client
            {
                System.Windows.Forms.Control Control { get; }

                void CreateTool(Type controlType);
                object GetService(Type serviceType);
                void ShowScreenWizard(DataChooserManager.Client client, DataChooserManager.TreeFiller treeFiller, Action<object, string> setValue);
            }
            Client _client;

            public GridDesignerImpl(Client client)
            {
                _client = client;
            }

            Grid TheGrid
            {
                get
                {
                    return (Grid)_client.Control;
                }
            }

            public void Initialize()
            {
                TheGrid.ControlAdded +=
                    (sender, args) =>
                    {
                        if (args.Control is GridColumn) return;

                        _ifDroppingDoAfterDrop(
                            () =>
                            {
                                if (args.Control.Parent != TheGrid || TheGrid.Parent == null) return;
                                args.Control.Parent = TheGrid.Parent;
                                args.Control.Location = TheGrid.Parent.PointToClient(TheGrid.PointToScreen(args.Control.Location));
                            });
                    };
            }


            Action<Action> _ifDroppingDoAfterDrop = action => action();
            public void OnDragDrop(Action doDefault)
            {
                DoWhileDroppingControlOnGrid(doDefault);
            }

            void DoWhileDroppingControlOnGrid(Action doThis)
            {
                Action doAfterDrop = () => { };
                _ifDroppingDoAfterDrop = action1 => doAfterDrop = () => action1();
                doThis();
                doAfterDrop();
                _ifDroppingDoAfterDrop = action => action();
            }

            public System.ComponentModel.IComponent[] CreateToolCore(Func<IComponent[]> doDefault)
            {
                System.ComponentModel.IComponent[] result = null;
                DoWhileDroppingControlOnGrid(
                    () =>
                    {
                        result = doDefault();
                        if (result.Length == 0) return;

                        var column = result[0] as GridColumn;
                        if (column != null)
                        {
                            TheGrid.Controls.SetChildIndex(column, TheGrid.Controls.Count - 1);
                        }
                        else
                        {
                            var c = result[0] as System.Windows.Forms.Control;
                            if (c != null && c.Top > TheGrid.HeaderHeight)
                            {
                                var l = new List<System.Windows.Forms.Control>();
                                foreach (System.Windows.Forms.Control list in TheGrid.Controls)
                                {
                                    l.Add(list);
                                }
                                CreateGridColumn();
                                foreach (System.Windows.Forms.Control list in TheGrid.Controls)
                                {
                                    if (l.Contains(list))
                                        continue;
                                    var gs = list as GridColumn;
                                    gs.Controls.Add(c);
                                    c.Top = 1;
                                    c.Left = 2;
                                    //gs.Width = c.Width + 4;
                                    TheGrid.RowHeight = Math.Max(TheGrid.RowHeight, c.Bottom + 2);
                                    break;
                                }
                            }
                        }
                    });

                TheGrid.DoLayout();
                TheGrid.RefreshGrid();

                System.ComponentModel.Design.ISelectionService selectionService =
                    (System.ComponentModel.Design.ISelectionService)this.GetService(
                    typeof(System.ComponentModel.Design.ISelectionService));
                System.Collections.ICollection selected = selectionService.GetSelectedComponents();
                selectionService.SetSelectedComponents(new IComponent[] { });
                selectionService.SetSelectedComponents(selected);

                return result;
            }

            Type GetTypeByName(string name)
            {
                return ((System.ComponentModel.Design.ITypeResolutionService)GetService(typeof
                    (System.ComponentModel.Design.ITypeResolutionService))).GetType(name);
            }

            void ColumnWizard()
            {
                var gridControls = new List<System.Windows.Forms.Control>();
                foreach (System.Windows.Forms.Control control in TheGrid.Controls)
                {
                    gridControls.Add(control);
                }
                var reverse = TheGrid.RightToLeft == RightToLeft.Yes && !TheGrid.RightToLeftLayout;
                var form = new ControlDataUITypeEditorImplClient().FindFormForDesigner(TheGrid);
                if (form == null)
                    return;

                var typeHelper = new TypeHelper(form.Helper, GetTypeByName, this);

                _client.ShowScreenWizard(new ControlDataUITypeEditorImplClient(), new ControlDataUITypeEditorImplClient().GetTreeFiller(TheGrid, new string[] { }, GetTypeByName),
                    (expression, s) =>
                    {
                        var designerHost = GetService(typeof(System.ComponentModel.Design.IDesignerHost)) as System.ComponentModel.Design.IDesignerHost;
                        if (designerHost != null)
                        {
                            GridColumn gc = null;
                            CreateGridColumn();
                            foreach (System.Windows.Forms.Control c in TheGrid.Controls)
                            {
                                if (gridControls.Contains(c))
                                    continue;
                                gc = c as GridColumn;
                                gc.Text = s;
                                gridControls.Add(gc);
                                FormControlWizard.SetControlName(designerHost, s, gc);


                                var gcDesinger =
                                    designerHost.GetDesigner(gc) as
                                        Firefly.Box.UI.GridColumn.GridColumnDesignerImpl.Client;

                                if (gcDesinger != null)
                                {
                                    int size = 20;
                                    string caption = s;
                                    var type = TheGrid.DefaultTextBoxType;
                                    ColumnBase col = null;
                                    typeHelper.ProvideInfoFor(DesignerValueHelper.ExpressionToString(expression as CodeExpression),
                                        column =>
                                        {
                                            size = column.FormatInfo.MaxLength;
                                            if (size > 25)
                                                size = 25;
                                            else if (size <= 0)
                                                size = 8;
                                            caption = column.Caption;
                                            type = TheGrid.GetControlTypeForWizard(column);
                                            col = column;


                                        },
                                        name =>
                                        {

                                        });

                                    gcDesinger.CreateTool(type);
                                    try
                                    {
                                        var tb = gc.Controls[0] as Firefly.Box.UI.Advanced.InputControlBase;

                                        FormControlWizard.SetControlName(designerHost, s, tb);

                                        tb.Style = ControlStyle.Flat;
                                        FormControlWizard.SetDataToControl(expression as CodeExpression, tb);

                                        tb.Left = 2;
                                        tb.Top = 1;
                                        tb.AdvancedAnchor = new AdvancedAnchor(0, 100, 0, 100);
                                        var x = tb as Firefly.Box.UI.TextBox;
                                        if (x != null)
                                            x.ResizeToFit(size);

                                        gc.Text = caption;
                                        gc.ResizeToFitContent();
                                        if (gc.GetRightToLeft())
                                        {
                                            tb.Left = gc.Width - tb.Width - 2;
                                            tb.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                                        }
                                        TheGrid.AfterWizardAddedControl(gc, tb, col);
                                    }
                                    catch { }
                                }
                                break;
                            }
                            if (gc != null && reverse)
                            {
                                TheGrid.Controls.SetChildIndex(gc, 0);
                            }
                        }
                    });
                typeHelper.ShowErrorsIfYouGotThem();
            }


            object IServiceProvider.GetService(Type serviceType)
            {
                return GetService(serviceType);
            }

            public void BuildDesigner(IDesignerBuilder builder)
            {
                builder.AddAction("Add Column", () => CreateGridColumn());
                builder.AddAction("Column Wizard", () => ColumnWizard());
                builder.AddAction("Dock/Undock", () =>
                {
                    if (TheGrid.Dock != DockStyle.Fill)
                    {
                        TheGrid.Dock = DockStyle.Fill;
                    }
                    else
                    {
                        TheGrid.Dock = DockStyle.None;
                    }
                });
            }

            private void CreateGridColumn()
            {
                _client.CreateTool(TheGrid.GridColumnType);
            }

            private object GetService(Type serviceType)
            {
                return _client.GetService(serviceType);
            }
        }

        internal void SwitchToPrintingMode()
        {
            _showScrollbar.LockValue(false);
            _printingMode = true;
        }
        protected virtual System.Type GetControlTypeForWizard(ColumnBase column)
        {
            return DefaultTextBoxType;
        }
        protected virtual void AfterWizardAddedControl(GridColumn gridColumn, InputControlBase icb, ColumnBase column)
        {
        }

        void DoOnRowAtLocation(int yLocation, Action<int> doOnRowIndex, Action invalidRowLocation)
        {
            if (yLocation < HeaderHeight)
            {
                invalidRowLocation();
                return;
            }
            var i = (yLocation - HeaderHeight) / RowHeight;
            if (i < GetRowCount())
                doOnRowIndex(i);
            else
                invalidRowLocation();
        }

        void GotoControlOnDifferentRow(Point location, Action<ControlBase, System.Windows.Forms.Control, ClickControlOnGrid> doAfterRowChanged)
        {
            GridHotSpot hs = new DummyGridHotSpot();
            DoOnGridHotSpotAndReturnTrueIfFound(location, false, spot => hs = spot);

            if (hs.IgnoreMouseActivation) return;

            Func<GridColumn, int, ControlBase> getClosestControl =
                (column, xLocation) =>
                {
                    ControlBase closest = null;
                    var closestBounds = Rectangle.Empty;
                    foreach (System.Windows.Forms.Control cn in _controlsContainer.Controls)
                    {
                        var controlBase = cn as ControlBase;
                        if (controlBase != null && controlBase.Visible)
                        {
                            var bounds = controlBase.Bounds;
                            bounds.Offset(_controlsContainer.Location);

                            if (bounds.Left >= column.Left && bounds.Left < column.Right)
                            {
                                if (bounds.Left <= xLocation && bounds.Right >= xLocation)
                                    return controlBase;
                                else if (closest == null || Math.Abs(closestBounds.Left - xLocation) > Math.Abs(bounds.Left - xLocation))
                                {
                                    closest = controlBase;
                                    closestBounds = bounds;
                                }
                            }
                        }
                    }
                    return closest;
                };

            DoOnRowAtLocation(location.Y,
                i =>
                {
                    ClickGrid(i,
                        () =>
                        {
                            if (hs.GetControlBase() != null) return hs.GetControlBase();

                            foreach (var c in _columns)
                            {
                                if (location.X > c.Left && location.X <= c.Right)
                                    return getClosestControl(c, location.X);
                            }
                            return null;
                        },
                              clickControlOnGrid =>
                              {
                                  var clickedControl = GetControlAtPoint(location);

                                  System.Windows.Forms.Control c = clickedControl;
                                  while (c != null && !(c is ControlBase))
                                  {
                                      c = c.Parent;
                                  }
                                  var controlBase = c as ControlBase;
                                  var clickedColumn = c as GridColumn;
                                  if (clickedColumn != null)
                                      controlBase = getClosestControl(clickedColumn, location.X) ?? controlBase;

                                  doAfterRowChanged(controlBase, clickedControl, clickControlOnGrid);
                              });
                }, () => { });
        }

        Action _onMouseUp = () => { };

        internal bool IsMultiselecting()
        {
            return SelectRowOnCtrlClick && (_getModifierKeys() == Keys.Control || _getModifierKeys() == Keys.Shift);
        }

        internal override void InternalVirtualOnMouseDown(MouseEventArgs e)
        {
            if (e.Y > HeaderHeight)
            {
                Capture = false;

                if (e.Button == MouseButtons.Left)
                {
                    _onMouseUp = IsMultiselecting() ? (Action)(() => { }) : () => ClearMultiSelect();
                    var clickHandled = false;
                    foreach (var c in _columns)
                    {
                        if (e.Location.X > c.Left && e.Location.X <= c.Right)
                        {
                            c.Clicked(
                                handled =>
                                {
                                    _onMouseUp = () => { };
                                    var mk = System.Windows.Forms.Control.ModifierKeys;
                                    DoOnRowAtLocation(e.Location.Y, i => SelectRowDueToClick(i, mk, RegisterMouseUpAction), () => { });
                                    clickHandled = handled;
                                });
                            break;
                        }
                    }

                    if (clickHandled) return;
                }

                GotoControlOnDifferentRow(e.Location,
                    (controlBase, clickedControl, clickControlOnGrid) =>
                    {
                        var c = clickedControl;
                        _actionsForControls.DoOnUIThread(() =>
                        {
                            var p1 = TranslatePoint(e.Location, this, c);
                            Form.SetLastClicked(c, p1, false);
                        });
                        Func<bool> doNotSendMouseMessage = () => c == null || c == this || IsDisposed || !IsHandleCreated || c == _controlsContainer;

                        var containerLocation = _controlsContainer.Location;
                        Func<Point> getLocation = () => new Point(e.Location.X - containerLocation.X + _controlsContainer.Location.X, e.Location.Y - containerLocation.Y + _controlsContainer.Location.Y);

                        clickControlOnGrid(controlBase, clickedControl, e.Button == MouseButtons.Left, MouseButtons,
                            () =>
                            {
                                c = GetControlAtPoint(getLocation());
                                if (doNotSendMouseMessage()) return;

                                Action<uint, uint> sendMouseDown =
                                    (mouseDownMessage, mouseActivateParam) =>
                                    {
                                        var p = TranslatePoint(getLocation(), this, c);

                                        SendMessage(new System.Runtime.InteropServices.HandleRef(this, c.Handle),
                                            0x21, clickedControl.TopLevelControl.Handle, new IntPtr(mouseActivateParam));
                                        SendMessage(new System.Runtime.InteropServices.HandleRef(this, c.Handle),
                                            mouseDownMessage, new IntPtr(1), new IntPtr(p.Y * 0x10000 + p.X));
                                    };

                                if (e.Button == MouseButtons.Left)
                                    sendMouseDown(0x201, 0x02010001);
                                if (e.Button == MouseButtons.Right)
                                    sendMouseDown(0x204, 0x02040001);
                                if (e.Button == MouseButtons.Middle)
                                    sendMouseDown(0x207, 0x02070001);
                            },
                            () =>
                            {
                                if (doNotSendMouseMessage()) return;

                                Action<uint> sendMouseUp =
                                    mouseDownMessage =>
                                    {
                                        var p = TranslatePoint(getLocation(), this, c);

                                        SendMessage(new System.Runtime.InteropServices.HandleRef(this, c.Handle),
                                            mouseDownMessage, new IntPtr(1), new IntPtr(p.Y * 0x10000 + p.X));
                                    };
                                if (e.Button == MouseButtons.Left)
                                    sendMouseUp(0x202);
                                if (e.Button == MouseButtons.Right)
                                    sendMouseUp(0x205);
                                if (e.Button == MouseButtons.Middle)
                                    sendMouseUp(0x208);
                            });

                    });
            }
            else
            {
                if (e.Button == MouseButtons.Left)
                {
                    DoOnMouseActionListeners(
                        listener =>
                        {
                            var stop = false;
                            listener.LeftButtonDown(e.Location,
                                delegate (Dragging dragging, Action<Point> dragEnded)
                                {
                                    _dragState = new DraggingState(e.X, dragging, dragEnded);
                                    stop = true;
                                });
                            return stop;
                        });
                }
            }
        }

        void DoOnMouseActionListeners(Func<GridMouseActionsListener, bool> doThisAndReturnTrueToStopIteration)
        {
            foreach (GridMouseActionsListener listener in _columns)
                if (doThisAndReturnTrueToStopIteration(listener)) break;
        }

        internal override void InternalVirtualOnMouseDoubleClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
                foreach (GridMouseActionsListener listener in _columns)
                    listener.LeftButtonDoubleClick(e.Location);
        }

        internal override void InternalVirtualOnMouseUp(MouseEventArgs e)
        {
            var ds = _dragState;
            _dragState = new NonDragState();
            ds.MouseUp(e.Location);

            _onMouseUp();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);

            if (!this.Capture)
            {
                var ds = _dragState;
                _dragState = new NonDragState();
                ds.MouseUp(new Point(-1, -1));
            }
        }

        DragState _dragState = new NonDragState();

        interface DragState
        {
            void MouseMove(MouseEventArgs e, Action defaultMouseMove);
            void MouseUp(Point location);
            void DoDragDrop(Action action);
        }

        class NonDragState : DragState
        {
            public void MouseMove(MouseEventArgs e, Action defaultMouseMove)
            {
                defaultMouseMove();
            }

            public void MouseUp(Point location)
            {
            }

            public void DoDragDrop(Action action)
            {
                action();
            }
        }

        class DraggingState : DragState
        {
            int _originalX;
            Dragging _notifyLocation;
            Action<Point> _dragEnded;

            public DraggingState(int originalX, Dragging notifyLocation, Action<Point> dragEnded)
            {
                _originalX = originalX;
                _notifyLocation = notifyLocation;
                _dragEnded = dragEnded;
            }

            public void MouseMove(MouseEventArgs e, Action defaultMouseMove)
            {
                _notifyLocation(e.Location, e.X - _originalX);
            }

            public void MouseUp(Point location)
            {
                _dragEnded(location);
            }

            public void DoDragDrop(Action action)
            {
            }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll",
            CharSet = System.Runtime.InteropServices.CharSet.Auto, SetLastError = false)]
        static extern IntPtr SendMessage(System.Runtime.InteropServices.HandleRef hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        internal void ClickGridForTesting(int targetRowIndex, ControlBase controlBase, Action callMeIfYouSucceed)
        {
            ClickGrid(targetRowIndex, () => controlBase, grid => grid(controlBase, controlBase, true, MouseButtons.Left, callMeIfYouSucceed, () => { }));
        }

        internal void ClickGridForTesting(int targetRowIndex, ControlBase controlBase, System.Windows.Forms.Control clickedControl,
            Action sendMouseDown)
        {
            ClickGrid(targetRowIndex, () => controlBase,
                grid => grid(controlBase, clickedControl, true, MouseButtons.Left, sendMouseDown, () => { }));
        }

        internal void RightClickGridForTesting(int targetRowIndex, ControlBase controlBase, System.Windows.Forms.Control clickedControl,
            Action sendMouseDown)
        {
            ClickGrid(targetRowIndex, () => controlBase,
                grid => grid(controlBase, clickedControl, false, MouseButtons.Right, sendMouseDown, () => { }));
        }

        delegate void ClickControlOnGrid(ControlBase controlBase,
                                         System.Windows.Forms.Control controlClicked,
                                         bool leftButtonWasUsed, MouseButtons originalMouseButtons, Action sendMouseDown,
                                         Action sendMouseUp);

        void ClickGrid(int targetRowIndex, Func<ControlBase> getClickedControlFromClickLocation, Action<ClickControlOnGrid> getClickControlOnGrid)
        {
            var m = IsMultiselecting();
            if (targetRowIndex >= 0 && targetRowIndex < GetRowCount())
                _gridClient.Move(targetRowIndex,
                    () =>
                    {
                        if (m)
                            SelectRowDueToClick(targetRowIndex, _getModifierKeys(), x => x());
                        var c = getClickedControlFromClickLocation();
                        if (c != null && c._ClearBeforeControlClickCommandAfterLeavingRow())
                            _actionsForControls.ClearBeforeControlClickCommand();
                    },
                    goToControl => getClickControlOnGrid(
                        (controlBase, controlClicked, leftButtonWasUsed, originalMouseButtons, sendMouseDown, sendMouseUp) =>
                        {
                            if (controlBase != null)
                            {
                                var sendMouseMessage = true;
                                _actionsForControls.HandleMouseDownOnControl(
                                    (control, reached) => goToControl(control,
                                                                      () =>
                                                                      {
                                                                          if (leftButtonWasUsed)
                                                                              controlBase._ClickedOnGrid(() => sendMouseMessage = false);
                                                                          reached();
                                                                      }),
                                                                        controlBase, controlClicked,
                                                                        leftButtonWasUsed, originalMouseButtons,
                                                                        () =>
                                                                        {
                                                                            if (sendMouseMessage)
                                                                                controlBase.SendMouseDownAfterChangingOfActiveGridRow(sendMouseDown);
                                                                        },
                                                                        () =>
                                                                        {
                                                                            if (sendMouseMessage)
                                                                                sendMouseUp();
                                                                        });
                            }
                            else
                                sendMouseDown();
                        }), m);
        }

        System.Windows.Forms.Control GetControlAtPoint(Point point)
        {
            if (_controlsContainer != null)
            {
                var p = point;
                p.Offset(-_controlsContainer.DeferredLeft, -_controlsContainer.DeferredTop);
                var child = MyGetChildAtPointRecursive(_controlsContainer, p);
                if (child != _controlsContainer) return child;
            }
            return MyGetChildAtPoint(this, point);
        }


        static System.Windows.Forms.Control MyGetChildAtPointRecursive(System.Windows.Forms.Control parent, System.Drawing.Point point)
        {
            System.Drawing.Point localPoint = point;
            System.Windows.Forms.Control child = MyGetChildAtPoint(parent, localPoint);
            if (child == null || child == parent)
                return parent;
            else
            {
                localPoint.Offset(-GetBounds(child).X, -GetBounds(child).Y);
                return MyGetChildAtPointRecursive(child, localPoint);
            }
        }

        static System.Drawing.Point TranslatePoint(System.Drawing.Point origin, System.Windows.Forms.Control parent,
            System.Windows.Forms.Control child)
        {
            var c = child;
            var offset = new Point();
            while (c != parent && c != null)
            {
                offset.Offset(c.Location);
                var cb = c as ControlBase;
                if (cb != null)
                    offset = cb.OffsetByDeferredLocation(offset);
                c = c.Parent;
            }
            return c != null ? new Point(origin.X - offset.X, origin.Y - offset.Y) : Point.Empty;
        }

        static System.Windows.Forms.Control MyGetChildAtPoint(System.Windows.Forms.Control parent, System.Drawing.Point point)
        {
            foreach (System.Windows.Forms.Control control in parent.Controls)
            {
                if (GetBounds(control).Contains(point))
                {
                    var cb = control as ControlBase;
                    if (cb != null && cb.Visible || cb == null && (!parent.IsHandleCreated || control.Visible)) return control;
                }
            }
            return null;
        }

        static Rectangle GetBounds(System.Windows.Forms.Control control)
        {
            var controlBase = control as ControlBase;
            if (controlBase == null) return control.Bounds;
            return new Rectangle(controlBase.GetDeferredLeftAbsoluteInGrid(), controlBase.DeferredTop, controlBase.DeferredWidth, controlBase.DeferredHeight);
        }

        [AppearanceCategory]
        public bool UseVisualStyles
        {
            get { return _useVisualStyle; }
            set
            {
                _useVisualStyle = value;
                _scrollBar.UseVisualStyles = value;
                DoLayout();
                RefreshGrid();
            }
        }

        [Browsable(false)]
        public int ActiveRowIndex
        {
            get { return _state.ParkedRowIndex; }
        }

        GridRowColorStyle _gridRowColorStyle = GridRowColorStyle.ByColumnAndControls;
        [AppearanceCategory]
        public GridRowColorStyle RowColorStyle
        {
            set
            {
                _gridRowColorStyle = value;
                RefreshGrid();
                MakeChildControlsColorFitCurrentState();
            }
            get { return _gridRowColorStyle; }
        }

        [BehaviorCategory]
        public bool AllowMultiSelect { get { return _allowMultiSelect; } set { _allowMultiSelect = value; } }

        [AppearanceCategory]
        public bool WidthByColumns
        {
            get { return _widthByColumns; }
            set { _widthByColumns = value; }
        }
        [Browsable(false)]
        public int MultiSelectRowsCount
        {
            get { return _actionsForControls.GetSelectedRows().GetCount(); }
        }

        [Browsable(false)]
        public int MultiSelectIterationIndex
        {
            get { return _actionsForControls.GetSelectedRowsData().GetCurrentIndex(); }
        }

        GridStartOnRowPosition _startOnRow = GridStartOnRowPosition.MiddleRow;
        public virtual GridStartOnRowPosition StartOnRowPosition
        {
            get { return _startOnRow; }
            set
            {
                _startOnRow = value;
            }
        }

        [Browsable(false)]
        public int RowsCount
        {
            get { return GetRowCount(); }
        }

        bool _useVisualStyle = true;

        public interface IGridPainterUnderConstructionInterfaceWILLCHANGE
        {
            Image DrawColumnTitle
                (Rectangle columnRect, bool showColumnSeparator, bool mouseOver, bool mousePressed);
        }
        protected virtual IGridPainterUnderConstructionInterfaceWILLCHANGE GetGridPainter()
        {
            return null;
        }

        class CustomGridStyle : GridStyle
        {
            GridStyle _originalGridStyle;
            IGridPainterUnderConstructionInterfaceWILLCHANGE _painter;
            public CustomGridStyle(GridStyle originalGridStyle, IGridPainterUnderConstructionInterfaceWILLCHANGE painter)
            {
                _painter = painter;
                _originalGridStyle = originalGridStyle;
            }

            public void DrawGrid(GridWriter writer, Rectangle area, bool rightToLeft, int titleHeight)
            {
                _originalGridStyle.DrawGrid(writer, area, rightToLeft, titleHeight);
            }

            public void DrawGridTitle(GridWriter writer, Rectangle columnRect, ProvideTitleTextPainter provideTitleTextPainter, bool separator, bool rightToLeft, ColorScheme color, PrepareToDrawGridHeaderText prepareToDrawText, bool mouseOver, bool mousePressed, ContentAlignment alignment, int headersDrawn, bool previousSeparatorDrawn)
            {
                Image title = _painter.DrawColumnTitle(columnRect, separator, mouseOver, mousePressed);
                if (title != null)
                {
                    writer.Print(columnRect, (printerWriter, area) =>
                                                 {
                                                     printerWriter.DrawImage(title, new Rectangle(0, 0, title.Width, title.Height), area);
                                                 }, GridWriterClass.BackGroundLayer);
                    prepareToDrawText(new Rectangle(columnRect.Left + 1 + (headersDrawn == 0 ? 1 : 0), columnRect.Top, columnRect.Width - 4 - (headersDrawn == 0 ? 1 : 0), columnRect.Height), rightToLeft,
                        (textRect, drawHeaderTools) =>
                        {
                            provideTitleTextPainter(
                                (theText, lastColumn) => writer.Print(textRect, theText, GridWriterClass.TextLayer));
                            drawHeaderTools(writer, new StandartControlStyle());
                        });

                }
                else
                    _originalGridStyle.DrawGridTitle(writer, columnRect, provideTitleTextPainter, separator, rightToLeft, color, prepareToDrawText, mouseOver, mousePressed, alignment, headersDrawn, previousSeparatorDrawn);
            }

            public void DrawGridCell(GridWriter writer, Rectangle rectangle, bool drawColumnSeparator, bool drawLineSeparator, bool boldSeparators, ColorScheme columnColor, Action<Action> setCommandForWhenAnotherRowIsDrawn, Action<Action> setCommandForWnenNoMoreRowsAreDrawn)
            {
                _originalGridStyle.DrawGridCell(writer, rectangle, drawColumnSeparator, drawLineSeparator, boldSeparators, columnColor, setCommandForWhenAnotherRowIsDrawn, setCommandForWnenNoMoreRowsAreDrawn);
            }

            public int GetBorderLeftPadding()
            {
                return _originalGridStyle.GetBorderLeftPadding();
            }

            public int GetBorderVerticalPadding()
            {
                return _originalGridStyle.GetBorderVerticalPadding();
            }

            public int GetBorderRightPadding()
            {
                return _originalGridStyle.GetBorderRightPadding();
            }

            public int GetActiveRowBorderWidth()
            {
                return _originalGridStyle.GetActiveRowBorderWidth();
            }

            public int GetHorizontalScrollTolerancePixels()
            {
                return _originalGridStyle.GetHorizontalScrollTolerancePixels();
            }

            public bool ZOrderAccordingToColumns()
            {
                return _originalGridStyle.ZOrderAccordingToColumns();
            }

            public bool AlwaysStaysInFrontOfBoundControls()
            {
                return _originalGridStyle.AlwaysStaysInFrontOfBoundControls();
            }

            public bool AllowHighlighitingSelectRowOnClickColumns()
            {
                return _originalGridStyle.AllowHighlighitingSelectRowOnClickColumns();
            }
        }
        internal bool DrawUsingVisualStyles() { return _useVisualStyle && (System.Windows.Forms.Application.RenderWithVisualStyles || _forceVisualStyles); }
        GridStyle GetGridStyle()
        {
            var rightToLeft = GetRightToLeft();

            var border = _border.Value;
            GridStyle result = null;

            switch (Style)
            {
                case ControlStyle.Standard:
                    if (DrawUsingVisualStyles())
                        result = new GridXPStyle(rightToLeft, border, _gridRowColorStyle != GridRowColorStyle.ByColumnAndControls, SeparatorsForeColor, ColumnHeadersBackColor != Color.Empty);
                    else
                        result = new Windows3DGridStyle(rightToLeft, border, SeparatorsForeColor != Color.Empty);
                    break;
                case ControlStyle.Flat:
                    result = new FlatGridStyle(new ColorScheme(ForeColor, BackColor), rightToLeft, border, _doubleColumnSeparatorInFlatStyle.Value);
                    break;
                case ControlStyle.Sunken:
                    result = new Grid3dDrawer(rightToLeft, _controlStyle, ColorScheme);
                    break;
                case ControlStyle.Raised:
                    result = new Grid3dDrawer(rightToLeft, _controlStyle, ColorScheme);
                    break;
                default:
                    throw new Error.DidNotAnticipateThis();
            }
            var p = GetGridPainter();
            if (p == null)
                return result;
            else
                return new CustomGridStyle(result, p);
        }

        public void RaiseForEachSelectedRow(Command command, object[] args)
        {
            _actionsForControls.HandleCommand(command, args, null, h => h.OnThisTask(d => d.RaiseAndRepeatInMultiSelect()));
        }

        public void RaiseForEachSelectedRow(Keys key)
        {
            RaiseForEachSelectedRow(new KeyCombination(key, true), new object[] { });
        }

        interface GridWindowStyle
        {
            bool ScrollBarCoversHeader();
            bool BelongsToBackgroundControlLayer();
            bool IgnoreChangeInColumnVisibleWidth();
        }

        class WithWindow : GridWindowStyle
        {
            public bool ScrollBarCoversHeader()
            {
                return true;
            }

            public bool BelongsToBackgroundControlLayer()
            {
                return false;
            }

            public bool IgnoreChangeInColumnVisibleWidth()
            {
                return true;
            }
        }

        class WithoutWindow : GridWindowStyle
        {
            public bool ScrollBarCoversHeader()
            {
                return false;
            }

            public bool BelongsToBackgroundControlLayer()
            {
                return true;
            }

            public bool IgnoreChangeInColumnVisibleWidth()
            {
                return false;
            }
        }

        GridWindowStyle GetWindowStyle()
        {
            return !_printingMode && _showHorizontalScrollbar ? (GridWindowStyle)new WithWindow() : new WithoutWindow();
        }

        internal override void RemoveDisplayedDataFromControls(bool entityColumnsOnly)
        {
            foreach (System.Windows.Forms.Control control in Controls)
            {
                GridColumn gc = control as GridColumn;
                if (gc != null)
                    gc.RemoveDisplayedDataFromControls(entityColumnsOnly);
            }
            RefreshGrid();
        }

        class NullGridState : GridRows
        {
            public void IterateRows(RunForEachRow runForEachRow)
            {
            }

            public int ParkedRowIndex
            {
                get { return -1; }
            }

            public int GetLastRowIndex()
            {
                return -1;
            }
        }

        internal void ChangeSortTo(Sort orderByCommand, Action whatToDoIfSortSuccees, bool gotoFirstRowOnSort)
        {
            _gridClient.ChangeSortTo(orderByCommand, whatToDoIfSortSuccees, gotoFirstRowOnSort);
        }


        public event BindingEventHandler<BooleanBindingEventArgs> BindRowSeparators
        {
            add { _binding.Add("RowSeparators", () => RowSeparators, x => RowSeparators = x, value); }
            remove { _binding.Remove("RowSeparators", value); }
        }


        public event BindingEventHandler<BooleanBindingEventArgs> BindColumnSeparators
        {
            add { _binding.Add("ColumnSeparators", () => ColumnSeparators, x => ColumnSeparators = x, value); }
            remove { _binding.Remove("ColumnSeparators", value); }
        }
        public event BindingEventHandler<BooleanBindingEventArgs> BindScrollbar
        {
            add { _binding.Add("Scrollbar", () => Scrollbar, x => Scrollbar = x, value); }
            remove { _binding.Remove("Scrollbar", value); }
        }

        public event BindingEventHandler<BooleanBindingEventArgs> BindWidthByColumns
        {
            add { _bindingWhichDoesNotAffectGridRows.Add("WidthByColumns", () => WidthByColumns, x => WidthByColumns = x, value); }
            remove { _bindingWhichDoesNotAffectGridRows.Remove("WidthByColumns", value); }
        }

        internal void MakeSizeForTesting(int rows)
        {
            this.Height = this.HeaderHeight + rows * (this.RowHeight + 2);
        }
        bool _forceVisualStyles = false;
        bool _allowMultiSelect = false;
        bool _widthByColumns = false;

        internal void ForceVisualStyles()
        {
            _forceVisualStyles = true;
        }

        int _autoTabIndex = -1;

        internal override void _SetAutoTabIndex(Func<int> nextTabIndex, bool rightToLeft, bool setByBoundToControl)
        {
            Func<int> next = () => 0;
            next = () =>
            {
                _autoTabIndex = nextTabIndex();
                next = nextTabIndex;
                return _autoTabIndex;
            };
            _columnsOrderedByVisualAlignment.ForEach(gc => gc.SetAutoTabOrder(() => next()));
        }

        internal override System.ComponentModel.PropertyDescriptor _DecorateProperty(System.ComponentModel.PropertyDescriptor prop)
        {
            return base._DecorateProperty(_activeRowColorScheme.DecorateProperty(prop));
        }

        internal Rectangle GetHeaderRectangle(Rectangle columnBounds)
        {
            return new Rectangle(columnBounds.X, GetGridStyle().GetBorderVerticalPadding(),
                                 columnBounds.Width, HeaderHeight);
        }

        internal DraggedColumnTargetLocation GetDraggedColumnTargetLocationFromPoint(Point point)
        {
            DraggedColumnTargetLocation result = new DummyDraggedColumnTargetLocation();
            SetRightToLeftLayout(_columns,
                delegate (GridColumn obj)
                {
                    if (obj.Visible || DesignMode)
                    {
                        if (point.X >= obj.Left && point.X < obj.Right)
                            result = new DraggedColumnTargetLocationClass(this, Controls.GetChildIndex(obj),
                                GetRightToLeft() ^ (point.X - obj.Left > obj.Right - point.X));
                    }
                });
            return result;
        }

        class DraggedColumnTargetLocationClass : DraggedColumnTargetLocation
        {
            Grid _parent;
            int _location;
            bool _insertAfter;

            public DraggedColumnTargetLocationClass(Grid parent, int location, bool insertAfter)
            {
                _parent = parent;
                _location = location;
                _insertAfter = insertAfter;
            }

            public void RelocateColumn(GridColumn column)
            {
                int targetIndex = _location;
                if (_insertAfter)
                    targetIndex++;
                if (_parent.Controls.GetChildIndex(column) < targetIndex)
                    targetIndex--;
                if (_parent.Controls.GetChildIndex(column) != targetIndex)
                {
                    _parent.Controls.SetChildIndex(column, targetIndex);
                    _parent.DoLayout();
                }
                _parent.RefreshGrid();
            }

            public void DrawMarkedSeparator(Action<int> draw)
            {
                System.Windows.Forms.Control col = _parent.Controls[_location];
                draw(_insertAfter ^ _parent.GetRightToLeft() ? col.Right : col.Left);
            }
        }

        internal void AssertScrollBar(Rectangle bounds)
        {
            Should.Equal(bounds, _scrollBar.Bounds);
        }
        public void ResizeToFitContent(int numOfRows)
        {
            var width = GetGridStyle().GetBorderRightPadding() + GetGridStyle().GetBorderLeftPadding();
            foreach (System.Windows.Forms.Control c in Controls)
            {
                if (c is System.Windows.Forms.HScrollBar)
                    continue;
                width += c.Width;
            }
            Width = width;
            FitHeightToRows(numOfRows);
        }

        public void ResizeToFitContent()
        {
            ResizeToFitContent(HowManyFullRowsWouldFitInGridHeight());
        }

        internal void AssertScrollBarState(int minimum, int maximum, int value, bool extraUpper, bool extraLower)
        {
            _scrollBar.Minimum.ShouldBe(minimum);
            _scrollBar.Maximum.ShouldBe(maximum);
            _scrollBar.Value.ShouldBe(value);
            _scrollBar.ExtraUpperTrack.ShouldBe(extraUpper);
            _scrollBar.ExtraLowerTrack.ShouldBe(extraLower);
        }

        bool _widthSetByBindWidth = false;
        internal override void _WidthChangedDueToBindWidth(int newWidth, Action<int> setAction)
        {
            _widthSetByBindWidth = true;
            if (!AutoResizeColumns())
                _gridWidthAtLastLayout = newWidth;
            base._WidthChangedDueToBindWidth(newWidth, setAction);
            _InvokeUIPlatformCommand(DoLayout);
        }

        bool _autoResizeColumnsOnBindWidthWithBindHeight = true;
        [Browsable(false)]
        [DefaultValue(true)]
        public bool AutoResizeColumnsOnBindWidthWithBindHeight
        {
            get { return _autoResizeColumnsOnBindWidthWithBindHeight; }
            set { _autoResizeColumnsOnBindWidthWithBindHeight = value; }
        }

        bool AutoResizeColumns()
        {
            return (_boundsModifiedDueToAdvancedAnchor || _isHeightBound) && _autoResizeColumnsOnBindWidthWithBindHeight || !_widthSetByBindWidth;
        }

        internal void ReflectChangeInColumnVisibleWidth(GridColumn col, int delta, Action<int> commitDelta)
        {
            if (!_firstLayoutDone)
            {
                commitDelta(delta);
                return;
            }

            if (AutoResizeColumnsToFillWidth && !_forTestingHScrollbarVisible && Math.Abs(delta) == col.DeferredWidth)
            {
                commitDelta(delta);
                return;
            }
            else if (GetWindowStyle().IgnoreChangeInColumnVisibleWidth())
            {
                commitDelta(delta);
                return;
            }

            if (WidthByColumns)
            {
                commitDelta(delta);
                if (AutoResizeColumns())
                {
                    _gridWidthAtLastLayout += delta;
                    if (!_widthSetByBindWidth)
                    {
                        DeferredWidth += delta;
                        if (GetRightToLeft())
                            DeferredLeft -= delta;
                    }
                }
            }
            else
            {
                var flag = false;
                GridColumn nextColumn = null;

                _columnsOrderedByVisualAlignment.ForEach(
                    column =>
                    {
                        if (flag && column.IsVisibleAndWidthNotBound())
                        {
                            nextColumn = column;
                            flag = false;
                        }
                        if (column == col)
                            flag = true;
                    });

                if (nextColumn != null)
                {
                    var newDelta = Math.Min(nextColumn.DeferredWidth, delta);
                    commitDelta(newDelta);
                    nextColumn.DeferredWidth -= newDelta;
                }
                else
                    commitDelta(delta);
            }
        }

        public void AbortMultiSelectIteration()
        {
            _actionsForControls.GetSelectedRows().StopIteration();
        }

        public void ClearMultiSelect()
        {
            _actionsForControls.GetSelectedRows().Clear();
        }

        internal void ActiveUIForTesting()
        {
            _ActivateUI();
        }

        public void RestartGridPrinting()
        {
            _firstRowOfGridPrinted = false;
        }

        int LayoutColumnsAndReturnTotalColumnWidth(Action<GridColumn, int> layout)
        {
            var gs = GetGridStyle();
            var totalColumnWidth = 0;
            foreach (GridColumn column in _columns)
                totalColumnWidth += column.Visible || DesignMode ? column.DeferredWidth : 0;

            var columns = _columns;

            var left = GetRightToLeft() && columns.Count > 0
                           ? DeferredWidth - totalColumnWidth - gs.GetBorderRightPadding() + _hScrollBar.Value
                           : gs.GetBorderLeftPadding() - _hScrollBar.Value;


            SetRightToLeftLayout(columns, delegate (GridColumn col)
            {
                layout(col, left);
                if (col.Visible || DesignMode || !_wasActivatedForUI)
                    left += col.DeferredWidth;
            });
            return totalColumnWidth;
        }

        bool _firstLayoutDone = false;
        bool _firstLayoutAfterActivationDone;
        internal void ForTestingDoLayout()
        {
            if (!_firstLayoutDone)
            {
                _firstLayoutDone = true;
                _gridWidthAtLastLayout = DeferredWidth;
                if (WidthByColumns)
                {
                    foreach (var c in _columns)
                    {
                        if (!c.Visible)
                            ReflectChangeInColumnVisibleWidth(c, -c.DeferredWidth, i => { });
                    }
                }
            }
            SuspendLayout();
            _layoutSuspended = true;
            if (IsHandleCreated)
                HideToolTip();
            var gridClientHeightChanged = false;
            try
            {
                var gs = GetGridStyle();
                var areaInsideBorder = new Rectangle(gs.GetBorderLeftPadding(), gs.GetBorderVerticalPadding(),
                    DeferredWidth - gs.GetBorderLeftPadding() - gs.GetBorderRightPadding(),
                    DrawPartialRow ? DeferredHeight - 2 * gs.GetBorderVerticalPadding() : HeaderHeight + RowHeight * HowManyFullRowsWouldFitInGridHeight() - 1);

                var verticalOffset = GetGridStyle().GetBorderVerticalPadding();

                if (_showScrollbar.Value)
                    areaInsideBorder.Width -= _scrollBarWidth;

                var totalColumnWidth = 0;
                Action<LayoutColumnWithMe> layoutColumns =
                    delegate (LayoutColumnWithMe helper)
                    {
                        totalColumnWidth = LayoutColumnsAndReturnTotalColumnWidth(
                            (col, left) =>
                            {
                                helper(left, col.DeferredWidth, col.Visible,
                                    delegate (Rectangle bounds, bool visible)
                                    {
                                        col.Bounds = bounds;
                                        if (((System.Windows.Forms.Control)col).Visible != visible)
                                            ((System.Windows.Forms.Control)col).Visible = visible;
                                    });

                            });

                        _forTestingHScrollbarVisible = _showHorizontalScrollbar && totalColumnWidth > areaInsideBorder.Width + gs.GetHorizontalScrollTolerancePixels() + 2;
                        if (HScrollbarVisibleAndDrawHScrollBarBelowFullRows())
                            areaInsideBorder.Height += _hScrollBar.Height + 1;
                    };


                if (DesignMode || !_wasActivatedForUI)
                {
                    layoutColumns(
                        delegate (int left, int width, bool visible, Action<Rectangle, bool> setRectAndVisibility)
                        {
                            setRectAndVisibility(new Rectangle(left, _headerHeight.Value + verticalOffset,
                                                               width,
                                                               ClientRectangle.Height - verticalOffset * 2 -
                                                               HeaderHeight - (_forTestingHScrollbarVisible ? _scrollBarWidth : 0)), true);
                        });
                }
                else
                {
                    var newWidths = new System.Collections.Generic.Dictionary<GridColumn, int>();
                    var totalColumnWidth1 = 0;
                    var autoResizeColumnsToFillWidth = AutoResizeColumnsToFillWidth && _loadingTimeBindingApplied;
                    var visibleAutoFitColumns =
                        _columns.FindAll(
                            delegate (GridColumn obj)
                            {
                                if (obj.AutoResize && autoResizeColumnsToFillWidth) obj.ResetWidth();
                                if (!obj._IsVisibleIncludingBindVisible()) return false;
                                totalColumnWidth1 += obj.DeferredWidth;
                                if (obj.AutoResize)
                                    newWidths.Add(obj, obj.DeferredWidth);
                                return obj.AutoResize;
                            });

                    var firstLayoutAfterActivation = false;
                    if (!_firstLayoutAfterActivationDone && _loadingTimeBindingApplied)
                    {
                        firstLayoutAfterActivation = true;
                        _firstLayoutAfterActivationDone = true;
                    }

                    if (autoResizeColumnsToFillWidth && visibleAutoFitColumns.Count > 0)
                    {
                        _gridWidthAtLastLayout = Math.Min(DeferredWidth,
                            totalColumnWidth1 + GetGridStyle().GetBorderLeftPadding() + GetGridStyle().GetBorderRightPadding() + (_showScrollbar.Value ? _scrollBarWidth : 0));
                    }

                    var totalDelta = DeferredWidth - _gridWidthAtLastLayout;
                    var lastWidthInsideBorder = areaInsideBorder.Width - totalDelta;
                    if (lastWidthInsideBorder < totalColumnWidth1)
                    {
                        if (totalDelta > 0)
                            totalDelta = Math.Max(0, totalDelta - (totalColumnWidth1 - lastWidthInsideBorder));
                        else if (_showHorizontalScrollbar && totalColumnWidth1 > lastWidthInsideBorder + gs.GetHorizontalScrollTolerancePixels() + 2)
                            totalDelta = 0;
                    }

                    var autoFitColumnsCount = visibleAutoFitColumns.Count;
                    while (visibleAutoFitColumns.Count > 0 && totalDelta != 0)
                    {
                        var delta = (int)(totalDelta / visibleAutoFitColumns.Count);
                        if (delta == 0)
                            delta = totalDelta < 0 ? -1 : 1;
                        foreach (GridColumn column in visibleAutoFitColumns)
                        {
                            if (newWidths[column] + delta < 0)
                            {
                                delta = -newWidths[column];
                            }
                        }
                        foreach (GridColumn column in visibleAutoFitColumns)
                        {
                            newWidths[column] += delta;
                            totalDelta -= delta;
                            if (totalDelta == 0)
                                break;
                        }
                        visibleAutoFitColumns.RemoveAll(obj => newWidths[obj] == 0);
                    }
                    visibleAutoFitColumns.RemoveAll(obj => newWidths[obj] == 0);
                    foreach (KeyValuePair<GridColumn, int> pair in newWidths)
                    {
                        if (autoResizeColumnsToFillWidth && pair.Key.DeferredWidth != pair.Value) pair.Key.DeferredWidth = pair.Value;
                        pair.Key.Width = pair.Value;
                    }
                    if (_actionsForControls.InitialFormSizeComputed() && totalDelta != 0 && IgnoreAdvancedAnchorWidthWhenNoVisibleAutoResizeColumns)
                        DeferredWidth -= totalDelta;

                    var l = int.MaxValue;

                    _controlsContainer.DoWhileAutoZOrderSuspended(
                        () =>
                        {
                            layoutColumns(
                                delegate (int left, int width, bool visible, Action<Rectangle, bool> setRectAndVisibility)
                                {
                                    if (l > left) l = left;
                                    setRectAndVisibility(new Rectangle(left, HeaderHeight + verticalOffset + System.Math.Max(0, _activeRowIndex) * (RowHeight), width, RowHeight), false);
                                });
                        });

                    if (firstLayoutAfterActivation && GetRightToLeft() && l < 0)
                    {
                        foreach (var c in _columns)
                            c.MoveBoundControlsLeft(l - (_showScrollbar.Value ? _scrollBarWidth : 0));
                    }

                    var b = new Rectangle(l, HeaderHeight + verticalOffset + System.Math.Max(0, _activeRowIndex) * (RowHeight),
                        Math.Max(totalColumnWidth, areaInsideBorder.Width), RowHeight);
                    if (_controlsContainer.IsHandleCreated)
                        SetWindowPos(new HandleRef(_controlsContainer, _controlsContainer.Handle), System.IntPtr.Zero, b.X, b.Y, b.Width, b.Height, 0x14 | 0x100);
                    else
                        _controlsContainer.SetBounds(b.X, b.Y, b.Width, b.Height);

                    if (_controlsContainer.Visible != (_activeRowIndex >= 0 && _activeRowControlsVisible))
                        _controlsContainer.Visible = (_activeRowIndex >= 0 && _activeRowControlsVisible);
                }

                if (_forTestingHScrollbarVisible)
                {
                    _hScrollBar.Maximum = totalColumnWidth;
                    _hScrollBar.LargeChange = Math.Max(0, areaInsideBorder.Width);

                    var hScrollBarBounds = new Rectangle(areaInsideBorder.Left, areaInsideBorder.Bottom - _hScrollBar.Height, areaInsideBorder.Width, SystemInformation.HorizontalScrollBarHeight);
                    _hScrollBar.Bounds = TranslateRTL(hScrollBarBounds);
                    _littleSquareNextToHScrollBar.Bounds = TranslateRTL(new Rectangle(hScrollBarBounds.Right, hScrollBarBounds.Top,
                        _showScrollbar.Value ? _scrollBarWidth : 0, _hScrollBar.Height));

                    if (!_hScrollBar.Visible)
                    {
                        _hScrollBar.Visible = true;
                        gridClientHeightChanged = true;
                    }
                    if (!_littleSquareNextToHScrollBar.Visible)
                        _littleSquareNextToHScrollBar.Visible = true;
                }
                else
                {
                    if (_hScrollBar.Visible)
                    {
                        _hScrollBar.Visible = false;
                        gridClientHeightChanged = true;
                    }
                    if (_littleSquareNextToHScrollBar.Visible)
                        _littleSquareNextToHScrollBar.Visible = false;
                    _hScrollBar.Bounds = _littleSquareNextToHScrollBar.Bounds = new Rectangle(0, 0, 0, 0);
                    _hScrollBar.Value = 0;
                }

                System.Drawing.Rectangle scrollBarBounds =
                    TranslateRTL(
                        new Rectangle(DeferredWidth - GetGridStyle().GetBorderRightPadding() - _scrollBarWidth,
                      (GetWindowStyle().ScrollBarCoversHeader() ? 0 : HeaderHeight) + verticalOffset, _showScrollbar.Value ? _scrollBarWidth : 0,
                      (DrawPartialRow ? (ClientRectangle.Height - (GetWindowStyle().ScrollBarCoversHeader() ? 0 : HeaderHeight) - 2 * verticalOffset) - (_forTestingHScrollbarVisible ? _hScrollBar.Height : 0)
                      : RowHeight * HowManyFullRowsWouldFitInGridHeight() - 1 + (GetWindowStyle().ScrollBarCoversHeader() ? HeaderHeight : 0) - (_forTestingHScrollbarVisible && !HScrollbarVisibleAndDrawHScrollBarBelowFullRows() ? _hScrollBar.Height : 0))));

                if (_scrollBar.Visible != _showScrollbar.Value) // for performance
                    _scrollBar.Visible = _showScrollbar.Value;

                _scrollBar.SetBounds(scrollBarBounds.X, scrollBarBounds.Y, scrollBarBounds.Width, scrollBarBounds.Height);
            }
            finally
            {
                try
                {
                    ResumeLayout(false);
                }
                finally
                {
                    _layoutSuspended = false;
                    _gridWidthAtLastLayout = DeferredWidth;
                    var cols = _columns;
                    if (_autoTabIndex != -1 && _columnsOrderAtLastLayout != null && !System.Linq.Enumerable.SequenceEqual(_columnsOrderAtLastLayout, cols.ToArray()))
                    {
                        var i = _autoTabIndex;
                        _columnsOrderedByVisualAlignment.ForEach(gc => gc.SetAutoTabOrder(() => i++));
                        _actionsForControls.GridColumnsOrderChanged();
                    }
                    _columnsOrderAtLastLayout = cols.ToArray();
                    foreach (var column in cols)
                        column.GridLayoutCompleted();
                }
                if (gridClientHeightChanged)
                    _suspendManager.AddCommandForAfterResume(NotifySize);
            }
        }

        [LayoutCategory]
        public bool IgnoreAdvancedAnchorWidthWhenNoVisibleAutoResizeColumns { get; set; }

        [DllImport("user32.dll", CharSet = CharSet.Auto, ExactSpelling = true)]
        static extern bool SetWindowPos(HandleRef hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, int flags);

        ControlsContainer _controlsContainer;

        class ControlsContainer : ControlBase
        {
            ZOrder _zOrder;

            public ControlsContainer(bool zOrderAccordingToColumns)
            {
                _zOrder = new ZOrder(this, _IsAutoZOrder, () => DesignMode, () => zOrderAccordingToColumns);
                _zOrder.Init();
            }

            internal override bool _AlwaysPaintChildControls()
            {
                return true;
            }
            internal override void InternalPaint(IPrinterWriter printerWriter, AdvancedPrinter advancedPrinter, Rectangle area, StringMeasurer measurer)
            {
            }
            internal override bool _ContainsTransparentParts()
            {
                return true;
            }
            internal override void _InternalAddItemTo(AdvancedPrinter p, Rectangle a, PaintingHelper paintingHelper)
            {
            }
            internal override void _ApplySpecialAnchor()
            {
            }

            int _oldLeft;
            protected override void OnMove(EventArgs e)
            {
                base.OnMove(e);

                if (Left != _oldLeft)
                {
                    Action<Control> moveControl = c => c.Left -= Left - _oldLeft;
                    _zOrder.RunWhileSuspended(
                        () =>
                        {
                            foreach (Control control in Controls)
                            {
                                var cb = control as ControlBase;
                                if (cb != null)
                                    cb.DoWhileAdvancedAnchorSuspended(() => moveControl(cb));
                                else moveControl(control);
                            }
                        });
                    _oldLeft = Left;
                }
            }

            internal override bool _IgnoreWhenPopulatingFlow()
            {
                return true;
            }

            public void ForEachControlInZOrder(Action<Control> doThis)
            {
                _zOrder.ForEach(doThis);
            }

            public void DoWhileAutoZOrderSuspended(Action action)
            {
                _zOrder.RunWhileSuspended(action);
            }

            internal override void InternalVirtualOnMouseDown(MouseEventArgs e)
            {
                var g = Parent as Grid;
                if (g == null)
                    base.InternalVirtualOnMouseDown(e);
                else
                {
                    var p = e.Location;
                    p.Offset(Location);
                    g.InternalOnMouseDown(new MouseEventArgs(e.Button, e.Clicks, p.X, p.Y, e.Delta));
                }
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x7B) //WM_CONTEXTMENU
                {
                    var g = Parent as Grid;
                    if (g != null)
                    {
                        var x = PointToClient(new Point((int)m.LParam & ushort.MaxValue, 0)).X;
                        foreach (var c in g._columns)
                        {
                            if (x <= c.Left || x > c.Right) continue;

                            this.ContextMenuStrip = c.ContextMenuStrip;
                            base.WndProc(ref m);
                            this.ContextMenuStrip = null;
                            return;
                        }

                    }

                }
                base.WndProc(ref m);
            }

            internal override void _DoDragDrop(Action<IDataObject> doOnDataObject)
            {
                var g = Parent as Grid;
                if (g != null)
                    g._DoDragDrop(doOnDataObject);
                else
                    base._DoDragDrop(doOnDataObject);
            }
        }

        public void ReadSelectedRows(Action runForEachRow)
        {
            _actionsForControls.GetSelectedRows().Iterate(runForEachRow);
        }

        internal override ControlLayer _GetLayer()
        {
            return GetWindowStyle().BelongsToBackgroundControlLayer() ? (ControlLayer)BackgroundControlLayer.Instance :
                ContainerControlLayer.Instance;
        }

        internal override void RaiseClickCommand(Control clickedControl, Point location, Action<ControlBase> raise)
        {
            if (clickedControl != this) return;
            DoOnGridHotSpotAndReturnTrueIfFound(location, true,
                hs =>
                {
                    if (hs.GetControlBase() != null)
                        hs.GetControlBase().RaiseClickCommand(hs.GetControlBase(), Point.Empty, raise);
                });
        }

        internal override bool IgnoreDoubleClick(Control controlClicked)
        {
            return controlClicked == _scrollBar;
        }

        protected override Size ToleratedContainerOverflow
        {
            get
            {
                var x = base.ToleratedContainerOverflow;
                if (!_drawPartialRow)
                {
                    var heightAvailable = Height - 2 * GetGridStyle().GetBorderVerticalPadding() - HeaderHeight + 2;
                    x.Height += heightAvailable - (int)Math.Floor(heightAvailable / (float)RowHeight) * RowHeight;
                }
                return x;
            }
        }

        bool DoOnGridHotSpotAndReturnTrueIfFound(Point location, bool enabledOnly, Action<GridHotSpot> doThis)
        {
            foreach (var spot in _hotSpots)
            {
                if (spot.Area.Contains(location) && (!enabledOnly || spot.GridHotSpot.Enabled))
                {
                    doThis(spot.GridHotSpot);
                    return true;
                }
            }
            return false;
        }

        internal override void RaiseBeforeControlClick(Action<ControlBase> raise, Point location, bool isWithinActiveTask)
        {
            if (isWithinActiveTask)
            {
                if (DoOnGridHotSpotAndReturnTrueIfFound(location, false, spot => raise(spot.GetControlBase())))
                    return;
            }
            base.RaiseBeforeControlClick(raise, location, isWithinActiveTask);
        }

        internal override bool AvoidEndEditingOfFocusedControlWhenRequestingFocus()
        {
            return _forTestingHScrollbarVisible || base.AvoidEndEditingOfFocusedControlWhenRequestingFocus();
        }

        internal override ControlBase GetInnerControlBase(Control clickedControl, Point location)
        {
            if (clickedControl != this) return this;
            var result = (ControlBase)this;
            DoOnGridHotSpotAndReturnTrueIfFound(location, false, spot => result = spot.GetControlBase() ?? result);
            return result;
        }

        public void ForEachControlInZOrder(Action<Control> doThis)
        {
            if (_controlsContainer != null)
                _controlsContainer.ForEachControlInZOrder(doThis);
        }

        HScrollBar _hScrollBar;
        Control _littleSquareNextToHScrollBar = new Control();
        bool _forTestingHScrollbarVisible;
        internal void AssertHScrollbarVisible(bool b)
        {
            _forTestingHScrollbarVisible.ShouldBe(b);
        }

        internal void AssertHScrollbarState(int maximum, int pageSize, int value)
        {
            _hScrollBar.Maximum.ShouldBe(maximum);
            _hScrollBar.LargeChange.ShouldBe(pageSize);
            _hScrollBar.Value.ShouldBe(value);
        }

        internal void ForTestingMoveHScrollBar(int delta)
        {
            _hScrollBar.Value = Math.Min(_hScrollBar.Value + delta, _hScrollBar.Maximum - _hScrollBar.LargeChange);
        }

        internal static void ScrollControlIntoView(Control activeControl)
        {
            if (activeControl == null) return;
            var c = activeControl.Parent;
            while (c != null && !(c is System.Windows.Forms.Form))
            {
                var g = c as Grid;
                c = c.Parent;
                if (g == null) continue;
                g._ScrollControlIntoView(activeControl);
                break;
            }
        }

        void _ScrollControlIntoView(Control activeControl)
        {
            if (DesignMode || !_forTestingHScrollbarVisible) return;

            if (activeControl.Parent != _controlsContainer) return;

            foreach (var column in _columns)
            {
                if (!column.ContainsControl(activeControl)) continue;

                var rtl = GetRightToLeft();
                var areaInsideBorderAndScrollbar = new Rectangle(
                    GetGridStyle().GetBorderLeftPadding() + (rtl && _showScrollbar.Value ? _scrollBarWidth : 0), 0,
                    DeferredWidth - GetGridStyle().GetBorderRightPadding() - (!rtl && _showScrollbar.Value ? _scrollBarWidth : 0), 0);

                var leftDistanceOutsideView = areaInsideBorderAndScrollbar.Left - column.Left;
                var rightDistanceOutsideView = column.Right - areaInsideBorderAndScrollbar.Right;

                if (leftDistanceOutsideView <= 0 && rightDistanceOutsideView <= 0) return;

                var moveHScrollBarBy = 0;
                if (rtl)
                {
                    if (rightDistanceOutsideView > 0)
                        moveHScrollBarBy = -rightDistanceOutsideView;
                    else
                        moveHScrollBarBy = Math.Min(leftDistanceOutsideView, -rightDistanceOutsideView);
                }
                else
                {
                    if (leftDistanceOutsideView > 0)
                        moveHScrollBarBy = -leftDistanceOutsideView;
                    else
                        moveHScrollBarBy = Math.Min(rightDistanceOutsideView, -leftDistanceOutsideView);
                }
                _hScrollBar.Value = Math.Max(0, Math.Min(_hScrollBar.Maximum, _hScrollBar.Value + moveHScrollBarBy));
                break;
            }
        }

        bool _showHorizontalScrollbar = true;

        public bool HorizontalScrollbar
        {
            get { return _showHorizontalScrollbar; }
            set
            {
                _showHorizontalScrollbar = value;
                DoLayout();
                RefreshGrid();
            }
        }

        internal Control _GetHScrollBarControlForTesting()
        {
            return _hScrollBar;
        }

        internal override bool HandlesMouseFocusing(Control clickedControl, Point location)
        {
            if (clickedControl == _hScrollBar || clickedControl == _littleSquareNextToHScrollBar) return true;
            if (clickedControl == this && Math.Max(0, location.Y - GetGridStyle().GetBorderVerticalPadding()) < HeaderHeight)
            {
                var result = false;
                DoOnMouseActionListeners(
                    listener =>
                    {
                        if (listener.HandlesMouseFocusing(location))
                        {
                            result = true;
                            return true;
                        }
                        return false;
                    });
                return result;
            }
            return false;
        }

        internal override bool BlockMouseDown(Control controlClicked, Point location)
        {
            if (!IgnoreClickOnEmptyRows || controlClicked != this) return false;
            var result = false;
            DoOnRowAtLocation(location.Y, i => result = i > _state.GetLastRowIndex(), () => result = true);
            return result;
        }

        bool _ZOrderAccordingToColumns()
        {
            return !ArrangeControlsZOrderIgnoringColumns && GetGridStyle().ZOrderAccordingToColumns();
        }

        public bool StandardPaging { get; set; }

        bool _scaling;
        protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
        {
            _layoutSuspended = true;
            _scaling = true;
            try
            {
                HeaderHeight = (int)Math.Round(HeaderHeight * factor.Height);
                RowHeight = (int)Math.Round(RowHeight * factor.Height);
                base.ScaleControl(factor, specified);
            }
            finally
            {
                _layoutSuspended = false;
                _scaling = false;
                DoLayout();
            }
        }

        public bool BringControlsBoundToColumnsToFront { get; set; }

        internal bool _SendColumnBoundControlsToFrontOfZOrder()
        {
            return BringControlsBoundToColumnsToFront || !_GetLayer().IsBackground() && !GetGridStyle().AlwaysStaysInFrontOfBoundControls();
        }

        int _rowIndexToActivate = -1;
        public void TryActivatingRowByIndex(int rowIndex)
        {
            _rowIndexToActivate = rowIndex;
            _actionsForControls.Enqueue(() =>
            {
                if (rowIndex != _rowIndexToActivate) return;
                _rowIndexToActivate = -1;
                _actionsForControls.RunActionWhichMayCauseAFocusChange(focusForm => focusForm(
                    control1 => _gridClient.Move(rowIndex, () => { }, control => { }, false)), this, true);
            });
        }

        internal Point ForTestingGetControlLocationForClick(int rowIndex, ControlBase control)
        {
            var l = control == null ? Point.Empty : control.Location;
            l.Offset(GetGridStyle().GetBorderLeftPadding() + 1, GetGridStyle().GetBorderVerticalPadding() + HeaderHeight + rowIndex * RowHeight + 1);
            return l;
        }

        protected virtual double GetExactRowHeight()
        {
            return RowHeight;
        }

        internal bool _AllowHighlighitingSelectRowOnClickColumns()
        {
            return GetGridStyle().AllowHighlighitingSelectRowOnClickColumns();
        }

        void SelectRowDueToClick(int rowIndex, Keys modifiers, Action<Action> registerMouseUpAction)
        {
            Action selectRow = () => _gridClient.SelectRow(rowIndex, modifiers != Keys.Control && modifiers != Keys.Shift, modifiers == Keys.Shift);
            if (!SelectRowOnCtrlClick && _gridClient.IsRowSelected(rowIndex))
                registerMouseUpAction(selectRow);
            else
                selectRow();
        }

        internal void SelectActiveRowDueToClick(Action<Action> registerMouseUpAction)
        {
            SelectRowDueToClick(_activeRowIndex, _getModifierKeys(), registerMouseUpAction);
        }

        internal void AssertHighlightedRowsIndices(params int[] indices)
        {
            var i = 0;
            var highlightedRowsIndices = new List<int>();
            _state.IterateRows(markedRow =>
                               {
                                   if (markedRow)
                                       highlightedRowsIndices.Add(i);
                                   i++;
                               });
            highlightedRowsIndices.ToArray().ShouldBe(indices);
        }

        internal bool _AllowHighlighitingSelectRowOnClickColumnControls()
        {
            return _gridRowColorStyle == GridRowColorStyle.AlternatingRowBackColor || _gridRowColorStyle == GridRowColorStyle.AlternatingRowBackColorAndControls;
        }

        internal GridColumn GetNeighboringHiddenGridColumnToResize(GridColumn gridColumnResizeHandleClicked)
        {
            var result = (GridColumn)null;
            var flag = false;
            _columnsOrderedByVisualAlignment.ForEach(
                column =>
                {
                    if (column == gridColumnResizeHandleClicked)
                        flag = true;
                    else if (flag && column.Visible)
                    {
                        if (column.Width == 0)
                            result = column;
                        else
                            flag = false;
                    }
                });
            return result;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x031A) //WM_THEMECHANGED
                RefreshGrid(true);

            base.WndProc(ref m);
        }

        public bool SelectRowOnCtrlClick { get; set; }
        public bool FixedFocusedTextboxForeColorInAlternatingRowColorStyle { get; set; }

        static Func<Keys> _getModifierKeys = () => System.Windows.Forms.Control.ModifierKeys;

        internal void SetModifierKeysForTesting(Keys mk)
        {
            _getModifierKeys = () => mk;
        }

        internal override void _OnVisibleChanged(bool visible)
        {
            base._OnVisibleChanged(visible);

            if (!_controlsAreInGridPaintingState)
                foreach (GridColumn column in _columns)
                    column.GridVisibleChanged();
        }

        Property<Color> _columnHeadersBackColor;
        [AppearanceCategory]
        public Color ColumnHeadersBackColor { get { return _columnHeadersBackColor.Value; } set { _columnHeadersBackColor.Value = value; } }

        Property<Color> _columnHeadersForeColor;
        [AppearanceCategory]
        public Color ColumnHeadersForeColor { get { return _columnHeadersForeColor.Value; } set { _columnHeadersForeColor.Value = value; } }

        SchemeHelper<ColorScheme> _columnHeadersColorScheme;
        [AppearanceCategory]
        public ColorScheme ColumnHeadersColorScheme { get { return _columnHeadersColorScheme.Value; } set { _columnHeadersColorScheme.Value = value; } }

        public event BindingEventHandler<ColorSchemeBindingEventArgs> BindColumnHeadersColorScheme
        {
            add { _bindingWhichDoesNotAffectGridRows.Add("ColumnHeadersColorScheme", () => ColumnHeadersColorScheme, x => ColumnHeadersColorScheme = x, value); }
            remove { _bindingWhichDoesNotAffectGridRows.Remove("ColumnHeadersColorScheme", value); }
        }

        Property<Color> _separatorsBackColor;
        [AppearanceCategory]
        public Color SeparatorsBackColor { get { return _separatorsBackColor.Value; } set { _separatorsBackColor.Value = value; } }

        Property<Color> _separatorsForeColor;
        [AppearanceCategory]
        public Color SeparatorsForeColor { get { return _separatorsForeColor.Value; } set { _separatorsForeColor.Value = value; } }

        SchemeHelper<ColorScheme> _separatorsColorScheme;
        [AppearanceCategory]
        public ColorScheme SeparatorsColorScheme { get { return _separatorsColorScheme.Value; } set { _separatorsColorScheme.Value = value; } }

        [BehaviorCategory]
        public bool IgnoreClickOnEmptyRows { get; set; }
        public bool AutoResizeControlsToFitInsideColumns { get; set; }

        public event BindingEventHandler<ColorSchemeBindingEventArgs> BindSeparatorsColorScheme
        {
            add { _binding.Add("SeparatorsColorScheme", () => SeparatorsColorScheme, x => SeparatorsColorScheme = x, value); }
            remove { _binding.Remove("SeparatorsColorScheme", value); }
        }

        public int GetIndexOfLastRowOfData() { return _state.GetLastRowIndex(); }

        internal override bool ProcessMnemonicForTesting(char c)
        {
            foreach (var spot in _hotSpots)
            {
                if (spot.GridHotSpot.Enabled)
                    if (spot.GridHotSpot.ProcessMnemonic(c, x => GotoControlOnDifferentRow(spot.Area.Location, delegate { x(); }))) return true;
            }
            return base.ProcessMnemonicForTesting(c);
        }

        [Browsable(false)]
        public bool UseUpDownArrowKeysForControlNavigationIfThereIsOnlyOneVisibleRow { get; set; }
        [BehaviorCategory]
        public bool AutoResizeColumnsToFillWidth { get; set; }

        bool _loadingTimeBindingApplied = false;
        internal override void _LoadingTimeBindingApplied()
        {
            _loadingTimeBindingApplied = true;
            _InvokeUIPlatformCommand(DoLayout);
        }

        [Browsable(false)]
        public bool ArrangeControlsZOrderIgnoringColumns { get; set; }
        [Browsable(false)]
        public bool AllowVisibleEmptyRowWhenNoRows { get; set; }
    }

    interface GridHotSpot
    {
        string GetToolTipText();
        bool Enabled { get; }
        bool IgnoreMouseActivation { get; }
        ControlBase GetControlBase();
        bool ProcessMnemonic(char c, Action<Action> gotoRowAndDo);
    }

    public class DummyGridHotSpot : GridHotSpot
    {
        public string GetToolTipText()
        {
            return "";
        }

        public bool Enabled
        {
            get { return true; }
        }

        public bool IgnoreMouseActivation
        {
            get { return false; }
        }

        public ControlBase GetControlBase()
        {
            return null;
        }

        public bool ProcessMnemonic(char c, Action<Action> gotoRowAndDo)
        {
            return false;
        }
    }

    public enum GridRowColorStyle
    {
        ByColumnAndControls,
        BackColorByGridAndControls,
        AlternatingRowBackColor,
        AlternatingRowBackColorAndControls,
        BackColorByRowAndControls
    }
}

namespace Firefly.Box.UI
{
    public enum GridStartOnRowPosition
    {
        /// <summary>
        /// Will always part on the top row of the grid - if there are no more rows, the rest of the grid will be empty
        /// </summary>
        TopRow,
        /// <summary>
        /// Will try to park on the middle row - if there are no rows after it, it'll park on the last row.
        /// </summary>
        MiddleRow,
        /// <summary>
        /// Will always part on the middle row - if there are no more rows, the rest of the grid will apear empty
        /// </summary>
        MiddleRowNeverBelow
    }
}
