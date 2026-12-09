using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Firefly.Box.Advanced;
using Firefly.Box.Testing;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.UI
{
    partial class Grid
    {

        class GridPrintableControl : PrintableGrid
        {
            System.Drawing.Rectangle _gridArea;
            Grid _parent;
            bool _allowRowHeightChange;
            GridStyle _style;
            int _columnTotalWidth = 0;
            int _rowNum = 0;
            Predicate<GridColumn> _drawColumnSeparator;
            int _xOffset;
            bool _allowControlExpansion;
            public GridPrintableControl(Rectangle area, Grid parent, bool allowRowHeightChange, int titleHeight,
                Func<GridWriterClassWriteCommand, GridWriter> createGridWriter, int xOffset, bool allowControlExpansion)
            {
                _drawColumnSeparator = a => parent._columnsOrderedByVisualAlignment.FindLast(obj => obj.Visible) != a;
                _columnTotalWidth = 0;
                _parent = parent;
                _gridArea = area;
                _allowRowHeightChange = allowRowHeightChange;
                _xOffset = xOffset;
                _allowControlExpansion = allowControlExpansion;
                _style = _parent.GetGridStyle();
                if (_parent.DrawFixedSize)
                    _allowRowHeightChange = false;

                _parent.SetRightToLeftLayout(_parent._columns,
                    delegate (GridColumn c)
                    {
                        if (c.Visible)
                        {
                            _columnTotalWidth += c.Width;
                            _extendRowSeparators = _parent.RowSeparators && _parent._extendLastColumnRowSeparatorsSpace &&
                                                   c.RowSeparator;
                        }
                    });

                _titleHeight = titleHeight;
                _yOfset = _titleHeight + GetBorderVeticalOfset();
                _extraHeightAfterLastRow = Math.Max(0, (_parent.Height - 2 * _parent.GetGridStyle().GetBorderVerticalPadding() - _parent.HeaderHeight + 2 - _parent.RowHeight) %
                    (_parent.RowHeight != 0 ? _parent.RowHeight : int.MaxValue) - 1);

                _linesAndTableDrawer = new DeferredGridWriterClassWriteCommand();
                _writer = createGridWriter(_linesAndTableDrawer);
            }

            ItemInPrintCommand _tableItemInPrintCommand;

            public void AddItemTo(AdvancedPrinter p)
            {
                bool firstTime = true;
                _tableItemInPrintCommand =
                    p.Add(_gridArea,
                    delegate (IPrinterWriter w, Rectangle area)
                    {
                        if (firstTime)
                        {
                            if (_parent.DrawFixedSize)
                            {
                                int heightRemaining;
                                while ((heightRemaining = _gridArea.Height - GetTableHeight()) > 0)
                                {
                                    var lineHeight = GetHeightForNextRow();
                                    if (lineHeight <= 0 || !_parent._drawPartialRow && heightRemaining < (lineHeight - 1))
                                        break;
                                    PrintRowBordersAndResizeTable(Math.Min(lineHeight, heightRemaining), _parent.GetGridRowPaintingForColumns(_rowNum, false, false), false, false);
                                    _rowNum++;
                                }
                            }
                            _whatToDoWhenNoMoreRowsAreDrawn();

                            var gridPaintedArea = _tableItemInPrintCommand.Area;
                            gridPaintedArea.Height = GetTableHeight();
                            _style.DrawGrid(_writer, gridPaintedArea, _parent.GetRightToLeft(), _titleHeight);

                            firstTime = false;
                        }
                        _linesAndTableDrawer.Write(w.Print);
                    });

                if (_titleHeight > 0)
                {
                    Action drawExtraHeader = delegate { };
                    Action<bool> drawPreviousColumnText = delegate { };
                    var headersDrawn = 0;
                    DrawColumns(_tableItemInPrintCommand.Area.Top, _parent.HeaderHeight,
                        delegate (GridColumn col, Rectangle headerRectangle)
                        {
                            if (headerRectangle.Width > 0 && headerRectangle.Height > 0)
                                col.DrawHeader(
                                    delegate (ColorScheme color, PrintableItemDelegate text, PrepareToDrawGridHeaderText prepareToDrawText, bool mouseOver, bool mousePressed, DrawDraggedColumn drawDraggedColumn, ContentAlignment alignment)
                                    {
                                        if (_parent.ColumnHeadersBackColor != Color.Empty)
                                            color.BackColor = _parent.ColumnHeadersBackColor;
                                        if (_parent.SeparatorsForeColor != Color.Empty)
                                            color.ForeColor = _parent.SeparatorsForeColor;
                                        bool drawSeparator = _parent.LastColumnHeaderSeparator || _drawColumnSeparator(col);

                                        drawPreviousColumnText(false);
                                        _style.DrawGridTitle(_writer, headerRectangle,
                                            toMe => drawPreviousColumnText =
                                                delegate (bool last)
                                                {
                                                    drawPreviousColumnText = delegate { };
                                                    toMe(text, last);
                                                }, drawSeparator, _parent.GetRightToLeft(), color, prepareToDrawText, mouseOver, mousePressed, alignment, headersDrawn, false);
                                        headersDrawn++;

                                        drawDraggedColumn(
                                            delegate (int headerOffset, Action<Action<int>> drawMarkLocation)
                                            {
                                                Rectangle secondHeader = headerRectangle;
                                                secondHeader.Offset(headerOffset, 0);
                                                drawExtraHeader =
                                                    delegate
                                                    {
                                                        _style.DrawGridTitle(_writer, secondHeader, action => action(text, false),
                                                                             drawSeparator, _parent.GetRightToLeft(), color, (area, rtl, draw) => draw(area, delegate { }), mouseOver,
                                                                             mousePressed, alignment, -1, false);
                                                        drawMarkLocation(
                                                            delegate (int markLocation)
                                                            {
                                                                _writer.FillBackground(markLocation, _style.GetBorderVerticalPadding(), 2, _parent.HeaderHeight, Color.DarkBlue,
                                                                                       GridWriterClass.TextLayer);
                                                            });
                                                    };
                                            });
                                    }, p, draw => _writer.Print(new Rectangle(headerRectangle.X, headerRectangle.Y + _parent.GetGridStyle().GetBorderVerticalPadding(),
                                        headerRectangle.Width, headerRectangle.Height), draw, GridWriterClass.TopLayerEvenOverOtherControls));
                        },
                        delegate (Rectangle headerRectangle)
                        {
                            if (headerRectangle.Width > 0 && headerRectangle.Height > 0)
                            {
                                drawPreviousColumnText(false);
                                _style.DrawGridTitle(_writer, headerRectangle, delegate { },
                                                     false, _parent.GetRightToLeft(),
                                                     new ColorScheme(_parent.SeparatorsForeColor != Color.Empty ? _parent.SeparatorsForeColor : _parent.ForeColor, 
                                                     _parent.ColumnHeadersBackColor != Color.Empty ? _parent.ColumnHeadersBackColor : _parent.BackColor),
                                                     (area, rtl, draw) => draw(area, delegate { }), false, false,
                                                     ContentAlignment.MiddleLeft, -1, _parent.LastColumnHeaderSeparator);
                            }
                        }, !_parent._showHorizontalScrollbar);
                    drawPreviousColumnText(true);
                    drawExtraHeader();
                }

                _linesAndTableDrawer.Write(_tableItemInPrintCommand.Area,
                    delegate (IPrinterWriter w1, Rectangle area1)
                    {
                        foreach (Item item in _itemsInColumns)
                            item.PrintTo(w1);
                    }, GridWriterClass.ControlsLayer);
            }

            System.Collections.Generic.List<Item> _itemsInColumns = new System.Collections.Generic.List<Item>();

            class Item : ItemInPrintCommand
            {
                System.Drawing.Rectangle _area;
                PrintableItemDelegate _item;

                public Item(System.Drawing.Rectangle area, PrintableItemDelegate item)
                {
                    _area = area;
                    _item = item;
                }

                public void PrintTo(IPrinterWriter w)
                {
                    w.Print(_area, _item);
                }

                public void SetHeight(int height)
                {
                    throw new InvalidOperationException("resize a control withing a table");
                }

                public System.Drawing.Rectangle Area
                {
                    get { return _area; }
                }

                public void OffsetTop(int offest)
                {
                    _area.Offset(0, offest);
                }
            }

            int _yOfset;

            class ControlForPrinting 
            {
                public ControlBase Control;
                public int Left;
                public Action Print;

                public ControlForPrinting(ControlBase control, int left, Action print)
                {
                    Control = control;
                    Left = left;
                    Print = print;
                }
            }

            double _exactYOffset;
            int GetHeightForNextRow()
            {
                var result = (int)(Math.Round(_exactYOffset + _parent.GetExactRowHeight()) - Math.Round(_exactYOffset));
                _exactYOffset += _parent.GetExactRowHeight();
                return result;
            }
            public void PrintRow(FormPrinter p, CreatePrintableGridForm createNewGridForm, Action<Rectangle, GridHotSpot> collectHotSpots, bool markedRow, bool hideColumnData, bool thereAreMultiSelectedRows)
            {
                GridRowPaintingProvider gridRowPaintingForControl = _parent.GetGridRowPaintingProviderForControls(_rowNum, markedRow, thereAreMultiSelectedRows);
                PrintSplittableRow(p, createNewGridForm, GetHeightForNextRow(),
                    delegate (AdvancedPrinter printer)
                    {
                        var controlsForPrinting = new List<ControlForPrinting>();
                        DrawColumns(0, 1,
                                    delegate (GridColumn col, Rectangle area)
                                    {
                                        if (hideColumnData || _parent.DesignMode) return;

                                        col.SendControlsForPrinting(
                                            controls =>
                                            {
                                                var i = 0;
                                                foreach (var control in controls)
                                                {
                                                    var cb = control as ControlBase;
                                                    var left = area.Left;
                                                    if (cb != null)
                                                        controlsForPrinting.Insert(i++, new ControlForPrinting(cb, left,
                                                            () =>
                                                            {
                                                                col.PrintData(cb,
                                                                    new OfsettedAdvancedPrinter(printer, left, cb._TreatTopAsAbsoluteInGridPainting() ? -_yOfset : 0),
                                                                              gridRowPaintingForControl,
                                                                              delegate (Rectangle rectangle, GridHotSpot s)
                                                                              {
                                                                                  rectangle.Offset(left, _yOfset);
                                                                                  collectHotSpots(rectangle, s);
                                                                              });
                                                            }));
                                                }
                                            });
                                    }, delegate { }, false);
                        var autoZOrder = _parent._IsAutoZOrder();
                        if (_additionalPrintableControls.Count > 0)
                        {
                            var dummyControlBase = new ControlBase { ZOrder = 9999 };
                            var printerForAdditionalControls = new AdvancedPrinterClass(p.GetStringMeasurer(), p.HeightUntilEndOfPage, _allowControlExpansion, false, addToTableControlsAndReturnItemPrintCommand);
                            for (var i = _additionalPrintableControls.Count - 1; i >= 0; i--)
                            {
                                var c = _additionalPrintableControls[i];
                                controlsForPrinting.Add(new ControlForPrinting(c.GetControlBase() ?? dummyControlBase, 0, () => c.AddItemTo(printerForAdditionalControls)));
                            }
                            _additionalPrintableControls.Clear();
                        }
                        var controlsForPrintingOriginalOrder = new List<ControlForPrinting>(controlsForPrinting);
                        var zOrderAccordingToColumns = _parent._ZOrderAccordingToColumns();
                        controlsForPrinting.Sort((x, y) =>
                                                     {
                                                         var r = UI.ZOrder.Compare(x.Control, x.Left, y.Control, y.Left, autoZOrder, zOrderAccordingToColumns);
                                                         return r != 0 ? r : controlsForPrintingOriginalOrder.IndexOf(y).CompareTo(controlsForPrintingOriginalOrder.IndexOf(x));
                                                     });
                        foreach (var controlForPrinting in controlsForPrinting)
                            controlForPrinting.Print();

                    }, _parent.GetGridRowPaintingForColumns(_rowNum, markedRow, thereAreMultiSelectedRows), markedRow, hideColumnData, thereAreMultiSelectedRows);
                _rowNum++;
            }


            ItemInPrintCommand addToTableControlsAndReturnItemPrintCommand(Rectangle area, PrintableItemDelegate item, bool resizeToFitInContainer)
            {
                Item result = new Item(area, item);
                _itemsInColumns.Add(result);
                return result;
            }

            DeferredGridWriterClassWriteCommand _linesAndTableDrawer;
            GridWriter _writer;


            int GetTableHeight()
            {
                return _yOfset + GetBorderVeticalOfset() - 1 + 
                    (!_parent._drawPartialRow && !_parent._drawPartialRowBehindScrollBar && _parent._forTestingHScrollbarVisible 
                    ? _parent._hScrollBar.Height + 1 : 0);
            }

            int _extraHeightAfterLastRow;
            Action _firstThingToDoWhenYouPrintARow = delegate { }
            ,
                   _whatToDoWhenNoMoreRowsAreDrawn = delegate { };

            public void PrintSplittableRow(FormPrinter p, CreatePrintableGridForm createNewGridForm, int originalRowHeight, PrintToDelegate whatToPrintToThatRow, GridRowPainting gridRowPainting, bool markedRow, bool hideColumnData, bool thereAreMultiSelectedRows)
            {
                int heightLeftForRow =
                    (_parent.DrawFixedSize ? 0 : (int)p.HeightUntilEndOfPage) + System.Math.Max(_gridArea.Height - GetTableHeight(), 0) + _additionalHeightRows;
                int maximumExpandPrintHightInRow = heightLeftForRow - 1;

                if (_rowNum > 0 && _parent._printingMode && !_parent.DesignMode && heightLeftForRow + 1 < _parent.RowHeight)
                {
                    createNewGridForm(!_parent.DrawFixedSize).PrintRow(p, createNewGridForm, delegate { }, markedRow, hideColumnData, thereAreMultiSelectedRows);
                    return;
                }

                int topOfCurrentLineRelativeToTheForm = _tableItemInPrintCommand.Area.Top + _yOfset;
                AdvancedPrinterClass printer =
                    new AdvancedPrinterClass(p.GetStringMeasurer()
                                             , maximumExpandPrintHightInRow
                                             , _allowRowHeightChange
                                             , _allowRowHeightChange
                                             , topOfCurrentLineRelativeToTheForm
                                             , addToTableControlsAndReturnItemPrintCommand);
                whatToPrintToThatRow(printer);

                var lineHeight = originalRowHeight + printer.HeightOfSet - topOfCurrentLineRelativeToTheForm;
                Action printRestOfLineOnNewPage = () => { };

                if (lineHeight > heightLeftForRow && p.AutoNewPage)
                {
                    if (_allowRowHeightChange || _parent._drawPartialRow)
                    {
                        var heightOfRestOfLine = lineHeight - maximumExpandPrintHightInRow;
                        printRestOfLineOnNewPage =
                            () => createNewGridForm(true).PrintSplittableRow(p, createNewGridForm, heightOfRestOfLine
                                , delegate (AdvancedPrinter pr)
                                  {
                                      foreach (PrintableControl control in printer.NextPageControls)
                                          control.AddItemTo(pr);
                                  }, gridRowPainting, markedRow, hideColumnData, thereAreMultiSelectedRows);
                    }
                    lineHeight = heightLeftForRow;
                }
                if (_rowNum == _parent._activeRowIndex && _parent.GetRowCount() > 1)
                {
                    var scrollBarWidth = (_parent._showScrollbar.Value ? Grid._scrollBarWidth : 0);
                    Func<int, Rectangle> getBorderRectangle =
                        borderLineWidth => new Rectangle(_tableItemInPrintCommand.Area.Left +
                                (_parent.GetRightToLeft() ? scrollBarWidth : 0) + _style.GetBorderLeftPadding(),
                                topOfCurrentLineRelativeToTheForm - borderLineWidth + Math.Max(0, borderLineWidth - _parent.HeaderHeight - _style.GetBorderVerticalPadding()) + (borderLineWidth == 1 ? 1 : 0),
                                _tableItemInPrintCommand.Area.Width - scrollBarWidth - _style.GetBorderLeftPadding() -
                                _style.GetBorderRightPadding(), lineHeight + borderLineWidth - (borderLineWidth == 1 ? 2 : 0));

                    _parent._multiSelectRowStyle.PaintBorderAroundActiveRow(thereAreMultiSelectedRows, () => _writer.DrawFocusBorder(getBorderRectangle(1), GridWriterClass.TopLayer),
                        () =>
                        {
                            _parent._activeRowStyle.PaintBorderAroundRow(
                              () =>
                              {
                                  var borderLineWidth = _style.GetActiveRowBorderWidth();
                                  _writer.DrawBorder(getBorderRectangle(borderLineWidth), _parent._paintActiveRowAsDimmed || (_parent.ActiveRowForeColor == SystemColors.HighlightText && _parent.ActiveRowBackColor == SystemColors.Highlight) ? SystemColors.ControlText : _parent.ActiveRowForeColor, borderLineWidth, 0, GridWriterClass.TopLayer);
                              });
                        });
                }
                PrintRowBordersAndResizeTable(lineHeight, gridRowPainting, markedRow, thereAreMultiSelectedRows);

                printRestOfLineOnNewPage();
            }
            void PrintRowBordersAndResizeTable(int lineHeight, GridRowPainting gridRowPainting, bool markedRow, bool thereAreMultiSelectedRows)
            {
                _firstThingToDoWhenYouPrintARow();
                var thingsToDoOnNextRow = new List<Action>();
                var thingsToDoWhenNoMoreRows = new List<Action>();

                DrawColumns(_yOfset + _tableItemInPrintCommand.Area.Top, lineHeight,
                            delegate (GridColumn col, Rectangle area)
                            {
                                col.DrawCell(
                                    delegate (Color foreColor, Color backColor, bool drawLineSeparator, bool drawColumnSeparator, bool boldSeparators)
                                    {
                                        _style.DrawGridCell(_writer, area,
                                                            drawColumnSeparator && _parent.ColumnSeparators &&
                                                            (_parent.LastColumnHeaderSeparator || _drawColumnSeparator(col)),
                                                            drawLineSeparator && _parent.RowSeparators, boldSeparators,
                                                            new ColorScheme(_parent.SeparatorsForeColor != Color.Empty ? _parent.SeparatorsForeColor : foreColor, backColor),
                                                            thingsToDoOnNextRow.Add, thingsToDoWhenNoMoreRows.Add);
                                    }, gridRowPainting);

                            },
                            delegate (Rectangle area)
                            {
                                Color resultForeColor = _parent.ForeColor, resultBackColor = _parent.BackColor;
                                gridRowPainting.AdjustBackColorForColumns(delegate (Color color) { resultBackColor = color; });
                                gridRowPainting.AdjustForeColorForColumns(delegate (Color color) { resultForeColor = color; });

                                _style.DrawGridCell(_writer, area, false, _extendRowSeparators, false,
                                    new ColorScheme(_parent.SeparatorsForeColor != Color.Empty ? _parent.SeparatorsForeColor : resultForeColor, resultBackColor),
                                    thingsToDoOnNextRow.Add, thingsToDoWhenNoMoreRows.Add);
                            }, true);

                var entireRowRectangle = new Rectangle(_gridArea.Left + _style.GetBorderLeftPadding(), _yOfset, _gridArea.Width, lineHeight);

                if (_rowNum == _parent._activeRowIndex && _parent.GetRowCount() > 1)
                {
                    Action<GridActiveRowStyleStrategy> paintRowBackground =
                        activeRowStyle =>
                        {
                            activeRowStyle.PaintRowBackground(
                                () =>
                                {
                                    var c = _parent._activeRowBackColor.Value;
                                    gridRowPainting.AdjustBackColorForColumns(color => c = color);
                                    _writer.FillBackground(entireRowRectangle, c,
                                                           _parent._paintActiveRowBackColorOverGridLines
                                                               ? GridWriterClass.BackgroundOverLinesLayer
                                                               : GridWriterClass.BackgroundUnderLinesLayer);
                                }, () => { });
                        };
                    _parent._multiSelectRowStyle.SetStyleForRow(true, markedRow, thereAreMultiSelectedRows, () => paintRowBackground(_parent._activeRowStyle), 
                        () => paintRowBackground(GridActiveRowStyleStrategy.FromEnum(GridActiveRowStyle.RowAndControlsColor)));
                }

                if (markedRow)
                {
                    _parent._multiSelectRowStyle.InvertMarkedRowColors(() => _writer.InvertRect(entireRowRectangle, GridWriterClass.TopLayer));
                }
                _firstThingToDoWhenYouPrintARow =
                    delegate
                    {
                        foreach (Action thing in thingsToDoOnNextRow)
                        {
                            thing();
                        }
                    };
                _whatToDoWhenNoMoreRowsAreDrawn =
                    delegate
                    {
                        foreach (Action thing in thingsToDoWhenNoMoreRows)
                        {
                            thing();
                        }
                    };


                _yOfset += lineHeight;

                if (!_parent.DrawFixedSize)
                {
                    var tableHeight = GetTableHeight() + _extraHeightAfterLastRow;
                    if (!_firstRow || tableHeight - lineHeight < _tableItemInPrintCommand.Area.Height)
                        _tableItemInPrintCommand.SetHeight(tableHeight);
                }
                _firstRow = false;
            }

            internal void AdjustOriginalHeight(int newHeight)
            {
                _additionalHeightRows = newHeight - _gridArea.Height;
            }

            int _additionalHeightRows;

            List<PrintableControl> _additionalPrintableControls = new List<PrintableControl>();
            internal void AddPrintableControl(PrintableControl control)
            {
                _additionalPrintableControls.Add(control);
            }

            bool _firstRow = true;

            void DrawColumns(int top, int height, Action<GridColumn, Rectangle> draw, Action<Rectangle> drawAreaOutsideColumns, bool trimColumnsToFitInsideGrid)
            {
                int left = _tableItemInPrintCommand.Area.Left +
                    (_parent.GetRightToLeft() ? _style.GetBorderRightPadding() : _style.GetBorderLeftPadding()) + _xOffset;
                int widthForColumns = _tableItemInPrintCommand.Area.Width - _style.GetBorderRightPadding() - _style.GetBorderLeftPadding();
                int widthDrawn = 0;
                PositionTranslator t = _parent.GetRightToLeft()
                                           ? new RightToLeftAdapter(_tableItemInPrintCommand.Area)
                                           : SimplePositionTranslator.Instance;

                foreach (GridColumn col in _parent._columnsOrderedByVisualAlignment)
                {
                    col.DrawIfVisible(
                        () =>
                        {
                            Rectangle cellRectangle = t.Translate(new Rectangle(left + widthDrawn, top,
                                trimColumnsToFitInsideGrid && _xOffset == 0 ? Math.Min(widthForColumns - widthDrawn, col.Width)
                                : col.Width, height));
                            draw(col, cellRectangle);

                            widthDrawn += cellRectangle.Width;
                        });
                }

                if (widthDrawn < widthForColumns)
                {
                    drawAreaOutsideColumns(t.Translate(new Rectangle(left + widthDrawn, top,
                        widthForColumns - widthDrawn, height)));
                }
            }

            int GetBorderVeticalOfset()
            {
                return _style.GetBorderVerticalPadding();
            }

            int _titleHeight;
            bool _extendRowSeparators;

            public void PaintOnTopOfOtherControls(IPrinterWriter writer, Rectangle area)
            {
                _linesAndTableDrawer.PaintOnTopOfEverything(writer, area);
            }
        }

        internal bool DrawFixedSize
        {
            get { return this.DesignMode || !this._printingMode || _fixedSize.Value; }
        }

        internal void AssertParkedRowIndex(int parkedRow)
        {
            if (parkedRow < 0 && _activeRowIndex < 0) return;
            Should.Equal(parkedRow, _activeRowIndex, "Parked Row");
        }
    }
}
