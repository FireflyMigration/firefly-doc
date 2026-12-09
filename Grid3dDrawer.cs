using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms.VisualStyles;
using Firefly.Box;
using Firefly.Box.UI;
using WizardOfOz.Witch.Printing;
using ContentAlignment = System.Drawing.ContentAlignment;

namespace WizardOfOz.Witch.UI
{
    class Grid3dDrawer : GridStyle
    {

        bool _rightToLeft;
        ControlStyleInterface _style;
        ColorScheme _gridColor;
        public Grid3dDrawer(bool rightToLeft, ControlStyleInterface style,ColorScheme gridColor)
        {
            _rightToLeft = rightToLeft;
            _style = style;
            _gridColor = gridColor;
        }


        public void DrawGrid(GridWriter writer, Rectangle area, bool rightToLeft, int titleHeight)
        {
            if (titleHeight != 0)
            {
                writer.DrawHorizontalLine(_style.Top3dColor(), area.Left - 1, area.Top + 2, area.Width, GridWriterClass.BorderLayer);
                writer.DrawHorizontalLine(_style.Bottom3dColor(), area.Left - 1, area.Top + titleHeight, area.Width, GridWriterClass.BorderLayer);
                writer.DrawHorizontalLine(Color.Black, area.Left - 1, area.Top + GetBorderVerticalPadding() + titleHeight - 1, area.Width, GridWriterClass.BorderLayer);
            }
            writer.Print(area,
                delegate(IPrinterWriter w, Rectangle area2)
                {
                    BorderAnd3dDrawer.Draw2PensRectangle(w, area2, _style.Bottom3dColor(), _style.Top3dColor());
                }, GridWriterClass.BorderLayer);
            area.Inflate(-1, -1);

            writer.DrawVerticalLine(Color.Black, area.X, area.Y, area.Height, GridWriterClass.BorderLayer);
            writer.DrawHorizontalLine(Color.Black, area.X, area.Top, area.Width, GridWriterClass.BorderLayer);
            writer.DrawVerticalLine(Color.Black, area.Right - 1, area.Y, area.Height, GridWriterClass.BorderLayer);
            writer.DrawHorizontalLine(_style.Bottom3dColor(), area.X, area.Bottom - 1, area.Width, GridWriterClass.BorderLayer);
        }

        public void DrawGridTitle(GridWriter writer, Rectangle columnRect, ProvideTitleTextPainter provideTitleTextPainter, bool drawSeparator, bool rightToLeft, ColorScheme color, PrepareToDrawGridHeaderText prepareToDrawText, bool mouseOver, bool mousePressed, ContentAlignment alignment, int headersDrawn, bool previousSeparatorDrawn)
        {
            Rectangle r = new Rectangle(columnRect.Left, columnRect.Top + GetBorderVerticalPadding() + 1, columnRect.Width, columnRect.Height - GetBorderVerticalPadding() - 1);
            DrawHeaderGridCell(writer, r, drawSeparator, color, delegate(Action obj) { obj(); }, delegate(Action obj) { obj(); });

            prepareToDrawText(
                new Rectangle(columnRect.Left + 1 + (headersDrawn == 0 ? 1 : 0), columnRect.Top, columnRect.Width - 4 - (headersDrawn == 0 ? 1 : 0), columnRect.Height), _rightToLeft,
                    (textRect, drawHeaderTools) =>
                    {
                        provideTitleTextPainter(

                                (theText, lastColumn) =>
                                writer.Print(textRect, theText, GridWriterClass.TextLayer));

                        drawHeaderTools(writer, new StandartControlStyle());
                    });
        }

        public void DrawHeaderGridCell(GridWriter writer, Rectangle rectangle, bool drawColumnSeparator, ColorScheme columnColor, Action<Action> setCommandForWhenAnotherRowIsDrawn, Action<Action> setCommandForWnenNoMoreRowsAreDrawn)
        {
            setCommandForWnenNoMoreRowsAreDrawn(
                delegate()
                {

                    int left = rectangle.Left, width = rectangle.Width;

                    if (drawColumnSeparator)
                    {
                        width -= 4;
                        int line1Pos, line2Pos, line3Pos, line4Pos;
                        if (_rightToLeft)
                        {
                            left += 4;

                            line1Pos = rectangle.Left;
                            line2Pos = line1Pos + 1;
                            line3Pos = line1Pos + 2;
                            line4Pos = line1Pos + 3;
                        }
                        else
                        {
                            line4Pos = rectangle.Right - 1;
                            line3Pos = line4Pos - 1;
                            line2Pos = line4Pos - 2;
                            line1Pos = line4Pos - 3;
                        }

                        writer.DrawVerticalLine(_style.Bottom3dColor(), line1Pos, rectangle.Top, rectangle.Height, GridWriterClass.LinesLayer);
                        writer.DrawVerticalLine(_style.Bottom3dColor(), line2Pos, rectangle.Top, rectangle.Height - 1, GridWriterClass.LinesLayer);
                        writer.DrawVerticalLine(_style.Bottom3dColor(), line3Pos, rectangle.Top, 1, GridWriterClass.LinesLayer);

                        writer.DrawVerticalLine(_style.Top3dColor(), line4Pos, rectangle.Top, rectangle.Height, GridWriterClass.LinesLayer);
                        writer.DrawVerticalLine(_style.Top3dColor(), line3Pos, rectangle.Top + 1, rectangle.Height - 1, GridWriterClass.LinesLayer);
                        writer.DrawVerticalLine(_style.Top3dColor(), line2Pos, rectangle.Top + rectangle.Height - 1, 1, GridWriterClass.LinesLayer);

                    }
                    writer.FillBackground(left, rectangle.Top, width, rectangle.Height,  _style.GetBackground(columnColor.BackColor == Color.Transparent ? _gridColor.BackColor : columnColor.BackColor,true,false), GridWriterClass.BackGroundLayer);
                });

        }

        public void DrawGridCell(GridWriter writer, Rectangle rectangle, bool drawColumnSeparator, bool drawLineSeparator, bool boldSeparators, ColorScheme columnColor, Action<Action> setCommandForWhenAnotherRowIsDrawn, Action<Action> setCommandForWnenNoMoreRowsAreDrawn)
        {
            Action drawingCommand =
                () =>
                {
                    if (drawLineSeparator)
                    {

                        int leftOfset, columnSeparatorLength;
                        columnSeparatorLength = drawColumnSeparator ? 4 : 0;
                        leftOfset = _rightToLeft ? columnSeparatorLength : 0;

                        writer.DrawHorizontalLine(_style.Bottom3dColor(), rectangle.Left + leftOfset, rectangle.Top - 2,
                                                  rectangle.Width - columnSeparatorLength, GridWriterClass.LinesLayer);
                        writer.DrawHorizontalLine(_style.Top3dColor(), rectangle.Left + leftOfset, rectangle.Top - 1,
                                                  rectangle.Width - columnSeparatorLength, GridWriterClass.LinesLayer);
                        Rectangle r = new Rectangle(rectangle.Left, rectangle.Top, rectangle.Width, rectangle.Height);
                        FlatGridStyle.DrawCellWithColumnSeparator(r, _style.Top3dColor(), _style.Bottom3dColor(), _style.GetBackground(columnColor.BackColor == Color.Transparent ? _gridColor.BackColor : columnColor.BackColor, true,false), _rightToLeft, drawColumnSeparator, writer, true);
                    }
                    else
                    {
                        Rectangle r = RectangleTools.Clone(rectangle);
                        FlatGridStyle.DrawCellWithColumnSeparator(r, _style.Top3dColor(), _style.Bottom3dColor(), _style.GetBackground(columnColor.BackColor == Color.Transparent ? _gridColor.BackColor : columnColor.BackColor, true,false), _rightToLeft, drawColumnSeparator, writer, true);
                    }
                };
            setCommandForWhenAnotherRowIsDrawn(drawingCommand);
            setCommandForWnenNoMoreRowsAreDrawn(drawingCommand);
        }



        public int GetBorderLeftPadding()
        {
            return 2;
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
            return GetBorderRightPadding() + GetBorderLeftPadding() + 1;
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

        public void Draw3dCell(AddItemToPrintCommand command, Rectangle rectangle, bool drawColumnSeparator, bool drawLineSeparator, bool rightToLeft, Color backColor, GridWriter writer)
        {
            int height = 0;
            if (drawLineSeparator)
            {
                height = -2;
                writer.DrawHorizontalLine(_style.Top3dColor(), rectangle.Left, rectangle.Bottom - 2, rectangle.Width - 1, GridWriterClass.LinesLayer);
                writer.DrawHorizontalLine(_style.Bottom3dColor(), rectangle.Left, rectangle.Bottom - 1, rectangle.Width - 1, GridWriterClass.LinesLayer);
            }
            Rectangle r = new Rectangle(rectangle.Left, rectangle.Top, rectangle.Width, rectangle.Height + height);
            FlatGridStyle.DrawCellWithColumnSeparator(r, _style.Top3dColor(), _style.Bottom3dColor(), backColor, rightToLeft, drawColumnSeparator, writer, true);

        }


    }

    class GridXPStyle : GridStyle
    {
        Windows3DGridStyle _windows3DGridStyle;

        bool _rightToLeft;
        ControlBorderStyle _border;
        bool _allowTransparentCells;
        bool _useCustomHeaderBackColor;
        Color _separatorsColor;
        
        public GridXPStyle(bool rightToLeft, ControlBorderStyle border, bool allowTransparentCells, Color separatorsColor, bool useCustomHeaderBackColor)
        {
            _rightToLeft = rightToLeft;
            _border = border;
            _allowTransparentCells = allowTransparentCells;
            _useCustomHeaderBackColor = useCustomHeaderBackColor;
            _separatorsColor = separatorsColor;
            _windows3DGridStyle = new Windows3DGridStyle(_rightToLeft, _border, _separatorsColor != Color.Empty);
        }

        public void DrawGrid(GridWriter writer, Rectangle area, bool rightToLeft, int titleHeight)
        {
            if (_separatorsColor != Color.Empty && titleHeight > 0)
                writer.DrawHorizontalLine(_separatorsColor, area.X, area.Top + titleHeight + GetBorderLeftPadding() - 1,
                    area.Width, GridWriterClass.LinesLayer);

            if (_border == ControlBorderStyle.None) return;
            writer.DrawBorder(area, GetBorderVisualStyleColor(), 1, 0, GridWriterClass.BorderLayer);
            Rectangle r = area;
            r.Inflate(new Size(-1, -1));
            writer.DrawBorder(r, SystemColors.Window, 1, 0, GridWriterClass.BorderLayer);
        }

        static Color GetBorderVisualStyleColor()
        {
            if (System.Windows.Forms.Application.RenderWithVisualStyles)
                return new VisualStyleRenderer(VisualStyleElement.TextBox.TextEdit.Normal).GetColor(ColorProperty.BorderColor);
            else
                return SystemColors.ControlDark;
        }

        public void DrawGridTitle(GridWriter writer, Rectangle columnRect, ProvideTitleTextPainter provideTitleTextPainter, bool separator, bool rightToLeft, ColorScheme color, PrepareToDrawGridHeaderText prepareToDrawText, bool mouseOver, bool mousePressed, ContentAlignment alignment, int headersDrawn, bool previousSeparatorDrawn)
        {
            prepareToDrawText(Windows3DGridStyle.GetHeaderTextRectangle(columnRect, rightToLeft, headersDrawn == 0, false, alignment), _rightToLeft,
                (textRect, drawHeaderTools) =>
                {
                    provideTitleTextPainter(
                        (theText, lastColumn) => writer.Print(textRect, theText, GridWriterClass.TextLayer));
                    drawHeaderTools(writer, new StandartControlStyle());
                });

            if (_useCustomHeaderBackColor)
                _windows3DGridStyle.DrawGridCell(writer, columnRect, separator, false, false, color, delegate { }, delegate { });
            else
                writer.Print(columnRect,
                         delegate(IPrinterWriter w, Rectangle area)
                         {
                             area.Inflate(0, 2);
                                 w.ProvideAdvancedGUIItems(
                                     x => x.DrawVisualStyleBackground(area, mousePressed ? VisualStyleElement.Header.Item.Pressed :
                                             (mouseOver ? VisualStyleElement.Header.Item.Hot : VisualStyleElement.Header.Item.Normal), rightToLeft));
                         }, GridWriterClass.BackGroundLayer);
        }

        public void DrawGridCell(GridWriter writer, Rectangle rectangle, bool drawColumnSeparator, bool drawLineSeparator, bool boldSeparators, ColorScheme columnColor, Action<Action> setCommandForWhenAnotherRowIsDrawn, Action<Action> setCommandForWnenNoMoreRowsAreDrawn)
        {
            if (!_allowTransparentCells && columnColor.BackColor == Color.Transparent)
                columnColor = new ColorScheme(columnColor.ForeColor, SystemColors.Window);
            _windows3DGridStyle.DrawGridCell(writer, rectangle, drawColumnSeparator, drawLineSeparator, boldSeparators, columnColor,
                                            setCommandForWhenAnotherRowIsDrawn, setCommandForWnenNoMoreRowsAreDrawn);
        }

        public int GetBorderLeftPadding()
        {
            if (_border == ControlBorderStyle.None) return 0;
            return _windows3DGridStyle.GetBorderLeftPadding();
        }

        public int GetBorderVerticalPadding()
        {
            if (_border == ControlBorderStyle.None) return 0;
            return _windows3DGridStyle.GetBorderVerticalPadding();
        }

        public int GetBorderRightPadding()
        {
            if (_border == ControlBorderStyle.None) return 0;
            return _windows3DGridStyle.GetBorderLeftPadding();
        }

        public int GetActiveRowBorderWidth()
        {
            return 1;
        }

        public int GetHorizontalScrollTolerancePixels()
        {
            return _windows3DGridStyle.GetHorizontalScrollTolerancePixels();
        }

        public bool ZOrderAccordingToColumns()
        {
            return true;
        }

        public bool AlwaysStaysInFrontOfBoundControls()
        {
            return true;
        }

        public bool AllowHighlighitingSelectRowOnClickColumns()
        {
            return true;
        }
    }
}
