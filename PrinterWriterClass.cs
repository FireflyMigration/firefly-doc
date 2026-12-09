using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Printing.Advanced;

namespace WizardOfOz.Witch.Printing
{
    class PrinterWriterClass : IPrinterWriter
    {
        IPageDrawer _graphics;
        IPrinterWriter _printerWriterClassFontChange;
        float _ofset;
        IPrintingUnitConvertor _convert;

        public PrinterWriterClass(IPageDrawer graphics, double ofset, IPrintingUnitConvertor convert)
        {
            _graphics = graphics;
            _ofset = (float)ofset;
            _convert = convert;
            _printerWriterClassFontChange = this;
        }
        public void Print(Rectangle area, PrintableItem item)
        {
            item.PrintTo(_printerWriterClassFontChange, area);
        }

        public void Print(Rectangle area, PrintableItemDelegate item)
        {
            Print(area, new DelegateBridgToItem(item));
        }

        public IPen DoOnPen(Color c, int widthMultiplier)
        {
            return DoOnPen(c, widthMultiplier, DashStyle.Solid);
        }

        static Font GetFont(Font font)
        {
            if ((font.OriginalFontName ?? font.Name) == "MS Sans Serif")
                return new Font("Arial", font.Size, font.Style, font.Unit, font.GdiCharSet, font.GdiVerticalFont);
            return font;
        }

        public void DrawString(string text, Font font, Color foreGround, Rectangle area,
                               StringDrawingProperties stringDrawingProperties)
        {
            var a = (RectangleF) area;
            a.Offset(0, _ofset);
            _graphics.DrawString(text, GetFont(font), foreGround, _convert.ScaleForString(a), stringDrawingProperties);
        }

        public void DrawImage(Image image, Rectangle sourceRectangle, Rectangle targetRectangle)
        {
            _graphics.DrawImage(image, sourceRectangle, OfsetAndScale(targetRectangle));
        }


        public void FillRectangle(Color color, Rectangle area)
        {
            DoOnBrush(color, new FillRectangle(area));
        }


        public void DrawRectangle(Color color, int widthMultiplier, Rectangle rectangle)
        {
            using (var pen = DoOnPen(color, widthMultiplier))
            {
                pen.DrawRectangle(new Rectangle(rectangle.X, rectangle.Y, rectangle.Width + 1, rectangle.Height + 1));
            }
        }

        public void DrawLines(Color color, int widthMultiplier, params PointF[] pointFS)
        {
            using (var pen = DoOnPen(color, widthMultiplier))
            {
                pen.DrawLines(pointFS);
            }
        }

        public void DoOnBrush(Color color, IAction<IBrush> whatToDo)
        {
            using (var b = _graphics.CreateBrush(color))
            {
                whatToDo.Do(new BrushOfset(this, b));
            }

        }

        class BrushOfset : IBrush
        {
            IBrush _tool;
            PrinterWriterClass _parent;
            
            public BrushOfset( PrinterWriterClass parent,IBrush brush)
            {
                _tool = brush;
                _parent = parent;
            }

            public void FillPolygon(Point[] points)
            {
                _tool.FillPolygon(Array.ConvertAll(_parent.OfsetAndScale(Array.ConvertAll(points, p => new PointF(p.X, p.Y))), p1 => Point.Truncate(p1)));
            }

            public void FillRectangle(Rectangle area)
            {
                var a = (RectangleF) area;
                a.Offset(0, _parent._ofset);
                _tool.FillRectangle(_parent._convert.ScaleForFill(a));
            }

            public void Dispose()
            {
                _tool.Dispose();
            }
        }



        public void DrawLine(Color color, float x1, float y1, float x2, float y2)
        {
            using (var obj = DoOnPen(color, 1))
            {
                obj.DrawLine(x1, y1, x2, y2);
            }
        }

        public void Invert(Rectangle area)
        {
            throw new NotImplementedException();
        }

        public void ProvideAdvancedGUIItems(Action<AdvancedGUIItems> to)
        {

        }

        public void DrawRTFString(string rtf, Rectangle rectangle, Font font, Color color, Color backColor, bool rightToLeft, HorizontalAlignment alignment, bool useVersion41)
        {
            _graphics.DrawRTFString(rtf, OfsetAndScale(rectangle), font, color, backColor, rightToLeft, alignment, useVersion41);
        }

        public int GetAverageCharWidth(Font font)
        {
            return _graphics.GetAverageCharWidth(font);
        }

        public void DrawImageTiled(Image image, Rectangle sourceRectangle, Rectangle targetRectangle)
        {
            for (var x = targetRectangle.Left; x < targetRectangle.Left + targetRectangle.Width; x += sourceRectangle.Width)
                for (var y = targetRectangle.Top; y < targetRectangle.Top + targetRectangle.Height; y += sourceRectangle.Height)
                {
                    var r = new Rectangle(x, y, sourceRectangle.Width, sourceRectangle.Height);
                    r.Intersect(targetRectangle);
                    DrawImage(image, new Rectangle(sourceRectangle.Location, r.Size), r);
                }
        }

        public IPen DoOnPen(Color c, int widthMultiplier, DashStyle dashStyle)
        {
            var p = _graphics.CreatePen(c, _convert.ScaleHorizontal(widthMultiplier), dashStyle);
            return new DoOnPenOfsetter(p, this);
        }

        class DoOnPenOfsetter : IPen
        {
            IPen _tool;
            PrinterWriterClass _parent;
            public DoOnPenOfsetter(IPen tool, PrinterWriterClass parent)
            {
                _tool = tool;
                _parent = parent;
            }

            public void DrawLines(PointF[] pointS)
            {
                _tool.DrawLines(_parent.OfsetAndScale(pointS));
            }

            public void DrawRectangle(Rectangle rectangle)
            {
                _tool.DrawRectangle(_parent.OfsetAndScale(rectangle));
            }

            public void DrawEllipse(Rectangle area)
            {
                _tool.DrawEllipse(_parent.OfsetAndScale(area));
            }

            public void DrawAndFillEllipse(Rectangle area, Color fillColor)
            {
                _tool.DrawAndFillEllipse(_parent.OfsetAndScale(area), fillColor);
            }

            public void DrawAndFillRectangleWithCurveEdges(Rectangle area, Point[] points, Color fillColor)
            {
                _tool.DrawAndFillRectangleWithCurveEdges(_parent.OfsetAndScale(area),
                    Array.ConvertAll(_parent.OfsetAndScale(Array.ConvertAll(points, input => new PointF(input.X, input.Y))), input => Point.Truncate(input)), fillColor);
            }

            public void DrawArc(Rectangle area, int startAngle, int sweepAngle)
            {
                _tool.DrawArc(_parent.OfsetAndScale(area), startAngle, sweepAngle);
            }

            public void DrawRoundRectangle(Rectangle area)
            {
                _tool.DrawRoundRectangle(_parent.OfsetAndScale(area));
            }

            public void DrawAndFillRoundRectangle(Rectangle area, Color fillColor)
            {
                _tool.DrawAndFillRoundRectangle(_parent.OfsetAndScale(area), fillColor);
            }

            public void Dispose()
            {
                _tool.Dispose();
            }
        }



        int OfsetAndScale(float y1)
        {
            return _convert.ScaleVertical(y1 + _ofset);
        }
        PointF[] OfsetAndScale(PointF[] points)
        {
            PointF[] result = new PointF[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                result[i] = new PointF(_convert.ScaleHorizontal(points[i].X), OfsetAndScale(points[i].Y));
            }
            return result;
        }
        Rectangle OfsetAndScale(RectangleF rect)
        {
            return new Rectangle(_convert.ScaleHorizontal(rect.X), OfsetAndScale(rect.Y), _convert.ScaleHorizontal(rect.Width), _convert.ScaleVertical(rect.Height));
        }

        public int GetNormalLineWidth()
        {
            return 1;
        }
    }
}