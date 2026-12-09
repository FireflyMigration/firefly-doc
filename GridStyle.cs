using System;
using System.Drawing;
using Firefly.Box.UI;
using WizardOfOz.Witch.Printing;
namespace WizardOfOz.Witch.UI
{
    interface GridStyle
    {
        void DrawGrid(GridWriter writer, Rectangle area, bool rightToLeft, int titleHeight);
        void DrawGridTitle(GridWriter writer, Rectangle columnRect, ProvideTitleTextPainter provideTitleTextPainter, bool separator, bool rightToLeft, ColorScheme color, PrepareToDrawGridHeaderText prepareToDrawText, bool mouseOver, bool mousePressed, ContentAlignment alignment, int headersDrawn, bool previousSeparatorDrawn);
        void DrawGridCell(GridWriter writer, Rectangle rectangle, bool drawColumnSeparator, bool drawLineSeparator, bool boldSeparators, ColorScheme columnColor, Action<Action> setCommandForWhenAnotherRowIsDrawn, Action<Action> setCommandForWnenNoMoreRowsAreDrawn);
        int GetBorderLeftPadding();
        int GetBorderVerticalPadding();
        int GetBorderRightPadding();
        int GetActiveRowBorderWidth();
        int GetHorizontalScrollTolerancePixels();
        bool ZOrderAccordingToColumns();
        bool AlwaysStaysInFrontOfBoundControls();
        bool AllowHighlighitingSelectRowOnClickColumns();
    }

    delegate void ProvideTitleTextPainter(PaintTitleText toMe);

    delegate void PaintTitleText(PrintableItemDelegate paintTheText, bool lastColumn);

    delegate void PrepareToDrawGridHeaderText(Rectangle area, bool rightToLeft, DrawGridHeaderText draw);

    delegate void DrawGridHeaderText(Rectangle area, Action<GridWriter, ControlStyleInterface> drawHeaderTools);

    class FlatGridStyle : GridStyle
    {
        ColorScheme _gridColor;
        bool _rightToLeft;

        ControlBorderStyle _border;
        bool _doubleColumnSeparatorInFlatStyle;

        public FlatGridStyle(ColorScheme gridColor, bool rightToLeft, ControlBorderStyle border, bool doubleColumnSeparatorInFlatStyle)
        {
            _gridColor = gridColor;
            _rightToLeft = rightToLeft;

            _border = border;
            _doubleColumnSeparatorInFlatStyle = doubleColumnSeparatorInFlatStyle;
        }

        public void DrawGrid(GridWriter writer, Rectangle area, bool rightToLeft, int titleHeight)
        {
            if (_border != ControlBorderStyle.None)
                writer.DrawBorder(area, _gridColor.ForeColor,
                    _border == ControlBorderStyle.Thick ? 2 : 1,
                                  _border == ControlBorderStyle.Thin ? 1 : 0, GridWriterClass.BorderLayer);

            if (titleHeight > 0)
                writer.DrawHorizontalLine(_gridColor.ForeColor, area.X, area.Top + titleHeight + GetBorderLeftPadding() - 1,
                    area.Width, GridWriterClass.LinesLayer);
        }

        public void DrawGridTitle(GridWriter writer, Rectangle columnRect, ProvideTitleTextPainter provideTitleTextPainter, bool drawSeparator, bool rightToLeft, ColorScheme columnColor, PrepareToDrawGridHeaderText prepareToDrawText, bool mouseOver, bool mousePressed, ContentAlignment alignment, int headersDrawn, bool previousSeparatorDrawn)
        {
            var r = new Rectangle(columnRect.Left, columnRect.Top + GetBorderVerticalPadding(), columnRect.Width, columnRect.Height - 1);

            DrawGridCell(writer, r, drawSeparator, false, false, _gridColor, delegate (Action obj) { obj(); }, delegate (Action obj) { obj(); });
            var areaInsideHeader = new Rectangle(columnRect.Left + 3, columnRect.Top - (_border == ControlBorderStyle.None ? 1 : 0), columnRect.Width - 7 + (rightToLeft ? (headersDrawn > 1 ? 2 : 1) : 0), columnRect.Height);

            prepareToDrawText(areaInsideHeader, rightToLeft,
                  (textRect, drawHeaderTools) =>
                  {
                      provideTitleTextPainter(
                          (theText, lastColumn) =>
                             writer.Print(textRect, theText, GridWriterClass.TextLayer));

                      drawHeaderTools(writer, new FlatControlStyle());
                  });

        }

        public void DrawGridCell(GridWriter writer, Rectangle rectangle, bool drawColumnSeparator, bool drawLineSeparator, bool boldSeparators, ColorScheme columnColor, Action<Action> setCommandForWhenAnotherRowIsDrawn, Action<Action> setCommandForWnenNoMoreRowsAreDrawn)
        {
            if (drawLineSeparator)
            {
                writer.DrawHorizontalLine(_gridColor.ForeColor, rectangle.Left, rectangle.Top - 1, rectangle.Width, GridWriterClass.LinesLayer);
                DrawCellWithColumnSeparator(rectangle, _gridColor.ForeColor, _gridColor.ForeColor, columnColor.BackColor, _rightToLeft, drawColumnSeparator, writer, _doubleColumnSeparatorInFlatStyle);
            }
            else
                DrawCellWithColumnSeparator(rectangle, _gridColor.ForeColor, _gridColor.ForeColor, columnColor.BackColor, _rightToLeft, drawColumnSeparator, writer, _doubleColumnSeparatorInFlatStyle);
        }

        public static void DrawCellWithColumnSeparator(Rectangle rect, Color firstLine, Color secondLine, Color backColor, bool rightToLeft, bool drawColumnSeparator, GridWriter writer, bool doubleColumnSeparatorInFlatStyle)
        {
            int left = rect.Left, width = rect.Width;

            if (drawColumnSeparator)
            {
                width -= 4;
                int nearLineLocation, farLineLocation, separatorLeft;
                Color nearLineColor, farLineColor;
                if (rightToLeft)
                {
                    farLineLocation = rect.Left;
                    nearLineLocation = farLineLocation + 3;
                    left += 4;
                    separatorLeft = rect.Left + 1;
                    nearLineColor = secondLine;
                    farLineColor = firstLine;
                }
                else
                {
                    nearLineLocation = rect.Right - 4;
                    farLineLocation = nearLineLocation + 3;
                    separatorLeft = rect.Right - 3;
                    nearLineColor = firstLine;
                    farLineColor = secondLine;
                }
                writer.DrawVerticalLine(doubleColumnSeparatorInFlatStyle ? nearLineColor : backColor, nearLineLocation, rect.Top, rect.Height, GridWriterClass.ColumnSeparatorLinesLayer);
                writer.DrawVerticalLine(farLineColor, farLineLocation, rect.Top, rect.Height, GridWriterClass.ColumnSeparatorLinesLayer);
                writer.FillBackground(separatorLeft, rect.Top, 2, rect.Height, backColor, GridWriterClass.BackGroundLayer);

            }
            writer.FillBackground(left, rect.Top, width, rect.Height, backColor, GridWriterClass.BackGroundLayer);

        }

        public int GetBorderLeftPadding()
        {
            switch (_border)
            {
                case ControlBorderStyle.Thin:
                    return 1;
                case ControlBorderStyle.Thick:
                    return 2;
                case ControlBorderStyle.None:
                default:
                    return 0;
            }
        }

        public int GetBorderVerticalPadding()
        {
            return GetBorderLeftPadding();
        }

        public int GetBorderRightPadding()
        {
            return GetBorderLeftPadding();
        }

        public int GetActiveRowBorderWidth()
        {
            return 2;
        }

        public int GetHorizontalScrollTolerancePixels()
        {
            return GetBorderRightPadding() + GetBorderLeftPadding();
        }

        public bool ZOrderAccordingToColumns()
        {
            return false;
        }

        public bool AlwaysStaysInFrontOfBoundControls()
        {
            return false;
        }

        public bool AllowHighlighitingSelectRowOnClickColumns()
        {
            return false;
        }
    }

    class Windows3DGridStyle : GridStyle
    {
        bool _rightToLeft;
        ControlBorderStyle _border;
        bool _useCustomSeparatorsColor;

        public Windows3DGridStyle(bool rightToLeft, ControlBorderStyle border, bool useCustomSeparatorsColor)
        {
            _rightToLeft = rightToLeft;
            _border = border;
            _useCustomSeparatorsColor = useCustomSeparatorsColor;
        }

        public void DrawGrid(GridWriter writer, Rectangle rectangle, bool rightToLeft, int titleHeight)
        {
            int left = rectangle.Left, top = rectangle.Top, width = rectangle.Width, height = rectangle.Height;
            var linesDraweer = new Windows3DLinesDrawer(writer, GridWriterClass.BorderLayer);

            if (_border != ControlBorderStyle.None)
            {
                linesDraweer.DrawLeftTop(new Rectangle(left, top, width - 1, height - 2), SystemColors.ControlDark);
                linesDraweer.DrawRightBottom(new Rectangle(left, top, width - 1, height - 1), SystemColors.ControlLightLight);

                if (rightToLeft)
                {
                    linesDraweer.DrawRightTop(new Rectangle(left + 2, top + 1, width - 4, height - 4), SystemColors.ControlText);
                    linesDraweer.DrawLeftBottom(new Rectangle(left + 1, top + 1, width - 2, height - 3), SystemColors.ControlLight);
                }
                else
                {
                    linesDraweer.DrawLeftTop(new Rectangle(left + 1, top + 1, width - 3, height - 4), SystemColors.ControlText);
                    linesDraweer.DrawRightBottom(new Rectangle(left + 1, top + 1, width - 3, height - 3), SystemColors.ControlLight);
                }
            }
            if (titleHeight > 0)
                linesDraweer.DrawBottomLine(new Rectangle(left + 2, top, width - 4, titleHeight), SystemColors.ControlText);
        }

        public void DrawGridTitle(GridWriter writer, Rectangle columnRect, ProvideTitleTextPainter provideTitleTextPainter, bool drawSeparator, bool rightToLeft, ColorScheme color, PrepareToDrawGridHeaderText prepareToDrawText, bool mouseOver, bool mousePressed, ContentAlignment alignment, int headersDrawn, bool previousSeparatorDrawn)
        {

            int left = columnRect.Left, top = columnRect.Top, width = columnRect.Width, height = columnRect.Height;

            var linesDraweer = new Windows3DLinesDrawer(writer, GridWriterClass.LinesLayer);
            if (drawSeparator || previousSeparatorDrawn)
            {
                if (rightToLeft ^ mousePressed)
                {
                    linesDraweer.DrawLeftLine(new Rectangle(left, top + 2, width - 1, height - 3), SystemColors.ControlText);
                    left++;
                }
                else
                    linesDraweer.DrawRightLine(new Rectangle(left, top + 2, width - 1, height - 3), SystemColors.ControlText);


                linesDraweer.DrawLeftTop(new Rectangle(left, top + 2, width - 1, height - 3), SystemColors.ControlLightLight);
                linesDraweer.DrawRightBottom(new Rectangle(left + 1, top + 3, width - 3, height - 4), mousePressed ? SystemColors.ControlLight : SystemColors.ControlDark);
                linesDraweer.DrawTopLine(new Rectangle(left + 1, top + 3, width - 3, height - 5), mousePressed ? SystemColors.ControlDark : SystemColors.ControlLight);
            }
            else
            {
                linesDraweer.DrawTopLine(new Rectangle(left, top + 2, width, height - 3), SystemColors.ControlLightLight);
                linesDraweer.DrawBottomLine(new Rectangle(left, top + 3, width, height - 4), mousePressed ? SystemColors.ControlLight : SystemColors.ControlDark);
                linesDraweer.DrawTopLine(new Rectangle(left, top + 3, width, height - 5), mousePressed ? SystemColors.ControlDark : SystemColors.ControlLight);
            }

            writer.FillBackground(left + 1, top + GetBorderLeftPadding() + 2, width - 3, height - 5, SystemColors.Control, GridWriterClass.BackGroundLayer);

            provideTitleTextPainter(
                    (theText, lastColumn) =>
                    {
                        prepareToDrawText(GetHeaderTextRectangle(columnRect, rightToLeft, headersDrawn == 0, lastColumn, alignment), _rightToLeft,
                                (textRect, drawHeaderTools) =>
                                {
                                    writer.Print(textRect, theText, GridWriterClass.TextLayer);
                                    drawHeaderTools(writer, new StandartControlStyle());
                                });
                    });

        }

        public static Rectangle GetHeaderTextRectangle(Rectangle columnRect, bool rightToLeft, bool firstColumn, bool lastColumn, ContentAlignment alignment)
        {
            var textArea = new Rectangle(columnRect.Left + 1, columnRect.Top, columnRect.Width - 4, columnRect.Height);

            if (rightToLeft)
                textArea.X++;
            if (firstColumn)
            {
                textArea.X++;
                if (!rightToLeft && (alignment != ContentAlignment.TopCenter)) textArea.Width--;
            }

            if (lastColumn)
            {
                textArea.Width++;
                if (rightToLeft) textArea.X--;
            }
            return textArea;
        }

        public void DrawGridCell(GridWriter writer, Rectangle rectangle, bool drawColumnSeparator, bool drawLineSeparator, bool boldSeparators, ColorScheme columnColor, Action<Action> setCommandForWhenAnotherRowIsDrawn, Action<Action> setCommandForWnenNoMoreRowsAreDrawn)
        {
            writer.FillBackground(rectangle, columnColor.BackColor, GridWriterClass.BackGroundLayer);
            var lineColor = _useCustomSeparatorsColor ? columnColor.ForeColor : (boldSeparators ? SystemColors.ControlDark : SystemColors.ControlLight);
            if (drawLineSeparator)
                writer.DrawHorizontalLine(lineColor, rectangle.Left, rectangle.Top - 1, rectangle.Width, GridWriterClass.LinesLayer);
            if (drawColumnSeparator)
                writer.DrawVerticalLine(lineColor, _rightToLeft ? rectangle.Left : rectangle.Right - 1, rectangle.Top, rectangle.Height, GridWriterClass.ColumnSeparatorLinesLayer);
        }
        public int GetBorderLeftPadding()
        {
            return 2;
        }

        public int GetBorderVerticalPadding()
        {
            return 2;
        }

        public int GetBorderRightPadding()
        {
            return 2;
        }

        public int GetActiveRowBorderWidth()
        {
            return 2;
        }

        public int GetHorizontalScrollTolerancePixels()
        {
            return 4;
        }

        public bool ZOrderAccordingToColumns()
        {
            return false;
        }

        public bool AlwaysStaysInFrontOfBoundControls()
        {
            return false;
        }

        public bool AllowHighlighitingSelectRowOnClickColumns()
        {
            return true;
        }

        class Windows3DLinesDrawer
        {
            GridWriter _writer;
            int _layer;
            public Windows3DLinesDrawer(GridWriter writer, int layer)
            {
                _writer = writer;
                _layer = layer;
            }

            public void DrawLeftLine(Rectangle r, Color p)
            {
                drawLine(p, r.Left, r.Left, r.Top, r.Bottom);
            }
            public void DrawRightLine(Rectangle r, Color p)
            {
                drawLine(p, r.Right, r.Right, r.Top, r.Bottom);
            }
            public void DrawTopLine(Rectangle r, Color p)
            {
                drawLine(p, r.Right, r.Left, r.Top, r.Top);
            }
            public void DrawBottomLine(Rectangle r, Color p)
            {
                drawLine(p, r.Right, r.Left, r.Bottom, r.Bottom);
            }

            public void DrawLeftTop(Rectangle r, Color p)
            {
                draw2LineShape(p, r.Left, r.Right, r.Top, r.Bottom);
            }
            public void DrawRightBottom(Rectangle r, Color p)
            {
                draw2LineShape(p, r.Right, r.Left, r.Bottom, r.Top);
            }

            public void DrawLeftBottom(Rectangle r, Color p)
            {
                draw2LineShape(p, r.Left, r.Right, r.Bottom, r.Top);
            }

            public void DrawRightTop(Rectangle r, Color p)
            {
                draw2LineShape(p, r.Right, r.Left, r.Top, r.Bottom);
            }

            void draw2LineShape(Color p, int pointX1, int pointX2, int pointY1, int pointY2)
            {
                DrawLines(p, new Point(pointX1, pointY2),
                             new Point(pointX1, pointY1),
                             new Point(pointX2, pointY1));
            }

            public void drawLine(Color p, int pointX1, int pointX2, int pointY1, int pointY2)
            {
                DrawLines(p, new Point(pointX1, pointY1),
                            new Point(pointX2, pointY2));
            }
            void DrawLines(Color color, params Point[] points)
            {
                Point lastDrawnPoint = points[0];
                for (int i = 1; i < points.Length; i++)
                {
                    Point currentPoint = points[i];
                    if (currentPoint.X == lastDrawnPoint.X)
                    {
                        _writer.DrawVerticalLine(color, currentPoint.X, Math.Min(currentPoint.Y, lastDrawnPoint.Y),
                                           Math.Abs(currentPoint.Y - lastDrawnPoint.Y) + 1, _layer);
                    }
                    else if (currentPoint.Y == lastDrawnPoint.Y)
                    {
                        _writer.DrawHorizontalLine(color, Math.Min(currentPoint.X, lastDrawnPoint.X), currentPoint.Y,
                                           Math.Abs(currentPoint.X - lastDrawnPoint.X), _layer);
                    }
                    else
                        throw new NotSupportedException();
                    lastDrawnPoint = currentPoint;
                }
            }
        }

    }

}
