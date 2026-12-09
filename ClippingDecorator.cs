using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using Firefly.Box.Printing.Advanced;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.UI
{
    class ClippingDecorator : IPrinterWriter
    {
        Rectangle _clipRectangle;
        IPrinterWriter _decorated;

        public ClippingDecorator(Rectangle clipRectangle, IPrinterWriter decorated)
        {
            _clipRectangle = clipRectangle;
            _decorated = decorated;
        }

        void Do(Rectangle area, Action whatToDo)
        {
            var a = area;
            a.Inflate(1, 1);
            if (a.IntersectsWith(_clipRectangle)) 
                whatToDo();
        }

        public void Print(Rectangle area, PrintableItem item)
        {
            Do(area, delegate() { item.PrintTo(this, area); });
        }

        public void Print(Rectangle area, PrintableItemDelegate item)
        {
            Print(area, new DelegateBridgToItem(item));
        }

        public IPen DoOnPen(Color c, int widthMultiplier)
        {
            var p = _decorated.DoOnPen(c, widthMultiplier);
            return new PenToolClass(this,p);
        }

        class PenToolClass : IPen
        {
            ClippingDecorator _parent;
            IPen _decorated;

            public PenToolClass(ClippingDecorator parent, IPen decorated)
            {
                _parent = parent;
                _decorated = decorated;
            }

            public void DrawLines(PointF[] pointS)
            {
                _decorated.DrawLines(pointS);
            }

            public void DrawRectangle(Rectangle rectangle)
            {
                _parent.Do(rectangle, delegate() { _decorated.DrawRectangle(rectangle); });
            }

            public void DrawEllipse(Rectangle area)
            {
                _parent.Do(area, delegate() { _decorated.DrawEllipse(area); });
            }

            public void DrawAndFillEllipse(Rectangle area, Color fillColor)
            {
                _parent.Do(area, delegate { _decorated.DrawAndFillEllipse(area, fillColor); });
            }

            public void DrawAndFillRectangleWithCurveEdges(Rectangle area, Point[] points, Color fillColor)
            {
                _decorated.DrawAndFillRectangleWithCurveEdges(area, points, fillColor);
            }

            public void DrawArc(Rectangle area, int startAngle, int sweepAngle)
            {
                _parent.Do(area, () => _decorated.DrawArc(area, startAngle, sweepAngle));
            }

            public void DrawRoundRectangle(Rectangle area)
            {
                _parent.Do(area, () => _decorated.DrawRoundRectangle(area));
            }

            public void DrawAndFillRoundRectangle(Rectangle area, Color fillColor)
            {
                _parent.Do(area, () => _decorated.DrawAndFillRoundRectangle(area, fillColor));
            }

            public void Dispose()
            {
                _decorated.Dispose();
            }
        }

        public IPen DoOnPen(Color c, int widthMultiplier, DashStyle dashStyle)
        {
            var p = _decorated.DoOnPen(c, widthMultiplier,dashStyle);
            return new PenToolClass(this, p);
        }

        public void DrawImage(Image image, Rectangle sourceRectangle, Rectangle targetRectangle)
        {
            Do(targetRectangle, delegate { _decorated.DrawImage(image, sourceRectangle, targetRectangle); });
        }

        public void FillRectangle(Color color, Rectangle area)
        {
            Do(area, delegate { _decorated.FillRectangle(color, area); });
        }

        public void DrawRectangle(Color color, int widthMultiplier, Rectangle rectangle)
        {
            Do(rectangle, delegate { _decorated.DrawRectangle(color, widthMultiplier, rectangle); });
        }

        public void DrawLines(Color color, int widthMultiplier, params PointF[] pointFS)
        {
            _decorated.DrawLines(color, widthMultiplier, pointFS);
        }

        public void DoOnBrush(Color color, IAction<IBrush> whatToDo)
        {
            _decorated.DoOnBrush(color, whatToDo);
        }
        

        

        public void DrawLine(Color color, float x1, float y1, float x2, float y2)
        {
            _decorated.DrawLine(color, x1, y1, x2, y2);
        }

        public void Invert(Rectangle area)
        {
            Do(area, () => _decorated.Invert(area));
        }

        public void ProvideAdvancedGUIItems(Action<AdvancedGUIItems> to)
        {
            _decorated.ProvideAdvancedGUIItems(
                items =>
                    {
                        to(new myAdvancedGUIItems(this, items));
                    });
        }

        class myAdvancedGUIItems : AdvancedGUIItems
        {
            AdvancedGUIItems _wrapped;
            ClippingDecorator _parent;

            public myAdvancedGUIItems(ClippingDecorator parent, AdvancedGUIItems wrapped)
            {
                _parent = parent;
                _wrapped = wrapped;
            }

            public void DrawButton(Rectangle area, PushButtonState buttonState, bool focused)
            {
                _parent.Do(area, () => _wrapped.DrawButton(area, buttonState, focused));
            }

            public void DrawCheckBox(Rectangle area, CheckBoxState checkBoxState)
            {
                _parent.Do(area, () => _wrapped.DrawCheckBox(area, checkBoxState));
            }

            public void DrawControl3DBorder(Rectangle rectangle, Border3DStyle border3DStyle)
            {
                _parent.Do(rectangle, () => _wrapped.DrawControl3DBorder(rectangle, border3DStyle));
            }

            public void DrawFocusRectangle(Rectangle rectangle)
            {
                _parent.Do(rectangle, () => _wrapped.DrawFocusRectangle(rectangle));
            }

            public void DrawGDIOnly(Action<Graphics> draw)
            {
                _wrapped.DrawGDIOnly(draw);
            }

            public void DrawRadioButton(Rectangle area, RadioButtonState radioButtonState)
            {
                _parent.Do(area, () => _wrapped.DrawRadioButton(area, radioButtonState));
            }

            public void DrawTabItem(Rectangle area, string text, Font font, StringDrawingProperties stringDrawingProperties, Image image, Rectangle imageArea, bool focused, TabItemState tabItemState, TabHeaderPosition position, Color backColor, Color foreColor)
            {
                _parent.Do(area, () => _wrapped.DrawTabItem(area, text, font, stringDrawingProperties, image, imageArea, focused, tabItemState, position, backColor, foreColor));
            }

            public void DrawTabPage(Rectangle area, Color backColor)
            {
                _parent.Do(area, () => _wrapped.DrawTabPage(area, backColor));
            }

            public Size MeasureString(string text, Font font, int width, StringDrawingProperties stringDrawingProperties)
            {
                return _wrapped.MeasureString(text, font, width, stringDrawingProperties);
            }

            public void DrawVisualStyleBackground(Rectangle area, VisualStyleElement visualStyleElement, bool rightToLeft)
            {
                _parent.Do(area, () =>_wrapped.DrawVisualStyleBackground(area, visualStyleElement, rightToLeft));
            }
        }

        public void DrawRTFString(string rtf, Rectangle area, Font font, Color color, Color backColor, bool rightToLeft, HorizontalAlignment alignment, bool useVersion41)
        {
            Do(area, delegate { _decorated.DrawRTFString(rtf, area, font, color, backColor, rightToLeft, alignment, useVersion41); });
        }

        public int GetAverageCharWidth(Font font)
        {
            return _decorated.GetAverageCharWidth(font);
        }

        public void DrawImageTiled(Image image, Rectangle sourceRectangle, Rectangle targetRectangle)
        {
            _decorated.DrawImageTiled(image, sourceRectangle, targetRectangle);
        }

        public int GetNormalLineWidth()
        {
            return _decorated.GetNormalLineWidth();
        }

        public void DrawString(string text, Font font, Color color, Rectangle area, StringDrawingProperties stringDrawingProperties)
        {
            Do(area, delegate { _decorated.DrawString(text, font, color, area, stringDrawingProperties); });
        }

    }
}
