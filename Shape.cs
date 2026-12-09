using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using Firefly.Box.Printing.Advanced;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.Printing;

namespace Firefly.Box.UI
{
    /// <summary>
    /// Represents a shape 
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]
    [ToolboxBitmap(typeof(Shape), "Control_Square.bmp")]
    public class Shape : TextControlBase
    {
        bool _square;
        public bool Square
        {
            get { return _square; }
            set { _square = value; Invalidate(); }
        }
        bool _roundSquare;
        public bool RoundSquare
        {
            get { return _roundSquare; }
            set { _roundSquare = value; Invalidate(); }
        }

        bool _elipse;
        public bool Elipse
        {
            get { return _elipse; }
            set { _elipse = value; Invalidate(); }
        }

        bool _lineNesw;
        public bool LineNESW
        {
            get { return _lineNesw; }
            set { _lineNesw = value; Invalidate(); }
        }

        bool _lineNwse;
        public bool LineNWSE
        {
            get { return _lineNwse; }
            set { _lineNwse = value; Invalidate(); }
        }

        bool _lineHorizontal;
        public bool LineHorizontal
        {
            get { return _lineHorizontal; }
            set { _lineHorizontal = value; Invalidate(); }
        }

        bool _lineVertical;
        public bool LineVertical
        {
            get { return _lineVertical; }
            set
            {
                _lineVertical = value;
                Invalidate();
            }
        }

        internal override bool _ContainsTransparentParts()
        {
            if (Style == ControlStyle.Standard || Elipse)
                return true;
            else
                return base._ContainsTransparentParts();
        }
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        [Doc.PropertyDocumentation]
        public int LineWidth { get { return base.internalLineWidth; } set { base.internalLineWidth = value; } }
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        [Doc.PropertyDocumentation]
        public System.Drawing.Drawing2D.DashStyle LineDashStyle { get { return base.InternalLineDashStyle; } set { base.InternalLineDashStyle = value; } }

        internal override void _InternalAddItemTo(AdvancedPrinter p, Rectangle a, PaintingHelper paintingHelper)
        {
            WizardOfOz.Witch.Printing.BorderAnd3dDrawer squareBorder =
                    new WizardOfOz.Witch.Printing.BorderAnd3dDrawer(GetStyle(), ControlBorderStyle.None,
                                                                    paintingHelper.GetColor(), Enabled, _bgPainter);
            if (Square)
            {


                WizardOfOz.Witch.Printing.TextDrawer textDrawer = GetTextDrawer(paintingHelper);
                WizardOfOz.Witch.Printing.LineDrawer line = paintingHelper.CreateLineDrawer();
                p.Add(a, delegate (WizardOfOz.Witch.Printing.IPrinterWriter w, System.Drawing.Rectangle area)
                             {
                                 if (Style == ControlStyle.Standard && RoundSquare)
                                 {
                                     line.DoOnPen(w,
                                                  delegate (IPen obj)
                                                  {
                                                      Rectangle rect = RectangleTools.Size(area, -1, -1);
                                                      Point[] points = new Point[]
                                                                                   {
                                                                                       new Point(rect.Left + 3, rect.Top)
                                                                                       ,
                                                                                       new Point(rect.Right - 3,
                                                                                                 rect.Top),
                                                                                       new Point(rect.Right,
                                                                                                 rect.Top + 3),
                                                                                       new Point(rect.Right,
                                                                                                 rect.Bottom - 3)
                                                                                       ,
                                                                                       new Point(rect.Right - 3,
                                                                                                 rect.Bottom)
                                                                                       ,
                                                                                       new Point(rect.Left + 3,
                                                                                                 rect.Bottom)
                                                                                       ,
                                                                                       new Point(rect.Left,
                                                                                                 rect.Bottom - 3)
                                                                                       ,
                                                                                       new Point(rect.Left, rect.Top + 3)
                                                                                       ,
                                                                                       new Point(rect.Left + 3, rect.Top)
                                                                                   };

                                                      obj.DrawAndFillRectangleWithCurveEdges(area, points,
                                                                                             BackColor);
                                                  });
                                 }
                                 else
                                 {
                                     if (!Elipse && !RoundSquare)
                                     {
                                         if (Style == ControlStyle.Standard)
                                             BackgroundPaintManager.Instance.Paint(w, BackColor, area);
                                         else
                                         {
                                             var r = area;
                                             if (_IsPrinting() && Style == ControlStyle.Flat)
                                             {
                                                 r.Width--;
                                                 r.Height--;
                                             }
                                             squareBorder.DrawBackgroundColor(w, r);
                                         }
                                     }
                                     squareBorder.DrawStyleBorder(w, area);
                                     if (Style == ControlStyle.Flat)
                                     {
                                         var r = area;
                                         if (!(_IsPrinting() || line.Width == 1))
                                         {
                                             r.Width++;
                                             r.Height++;
                                         }
                                         line.DoOnPen(w, pen => pen.DrawRectangle(r));
                                     }
                                 }
                                 textDrawer.DrawText(w, area);

                             });

            }
            {
                BorderAnd3dDrawer border = GetBorderDrawer(paintingHelper);
                TextDrawer textDrawer = GetTextDrawer(paintingHelper);
                LineDrawer line = paintingHelper.CreateLineDrawer();

                if (RoundSquare)
                {
                    p.Add(new Rectangle(a.X, a.Y, a.Width, a.Height),
                          delegate (IPrinterWriter w, Rectangle area)
                          {
                              area = border.FitRectangleAcordingToBorder(w, area);

                              line.DoOnPen(w,
                                  pen =>
                                  {
                                      if (!border.TransperentBackground)
                                          pen.DrawAndFillRoundRectangle(area, border.GetBackgroundColor());
                                      else
                                          pen.DrawRoundRectangle(area);
                                  });
                              textDrawer.DrawText(w, area);
                          });
                }

                if (Elipse)
                {

                    p.Add(new Rectangle(a.X, a.Y, a.Width, a.Height),
                          delegate (IPrinterWriter w, Rectangle area)
                          {
                              border.DrawBorderAcordingToColorAndBorderSettings(w, area);
                              area = border.FitRectangleAcordingToBorder(w, area);
                              area = new Rectangle(area.X, area.Y, area.Width - 1, area.Height - 1);
                              if (Style == ControlStyle.Flat)
                              {
                                  if (!border.TransperentBackground)
                                  {
                                      line.DoOnPen(w,
                                                   delegate (IPen obj)
                                                   {
                                                       obj.DrawAndFillEllipse(area, border.GetBackgroundColor());
                                                   });
                                  }
                                  else
                                  {
                                      line.DoOnPen(w,
                                                   delegate (IPen pen)
                                                   {
                                                       pen.DrawEllipse(area);
                                                   });
                                  }
                              }
                              else
                              {
                                  using (var obj = w.DoOnPen(border.GetBackgroundColor(), 1))
                                  {
                                      obj.DrawAndFillEllipse(area, border.GetBackgroundColor());
                                  };

                                  using (var p1 = w.DoOnPen(border.GetBottom3DColor(), 1))
                                  {
                                      using (var p2 = w.DoOnPen(border.GetTop3DColor(), 1))
                                      {
                                          p1.DrawArc(area, 315, 180);
                                          p2.DrawArc(area, 135, 180);

                                      };
                                  };

                              }
                              textDrawer.DrawText(w, area);
                          });
                }
                if (!Elipse && !Square && !RoundSquare)
                    base._InternalAddItemTo(p, a, paintingHelper);
                if (CustomDraw != null)
                {
                    CustomDraw(new ShapeDrawer(p, a));

                }

                p.Add(a, (writer, rectangle) =>
                             {

                                 Action<float, float, float, float> draw =
                                     (xStart, yStart, xEnd, yEnd) =>
                                     {
                                         Line.DrawLine(line, writer,
                                             new PointF(rectangle.X + rectangle.Width * xStart, rectangle.Y + rectangle.Height * yStart),
                                             new PointF(rectangle.X + rectangle.Width * xEnd, rectangle.Y + rectangle.Height * yEnd), border, Style);
                                     };
                                 if (LineHorizontal)
                                     draw(0, 0.5f, 1, 0.5f);
                                 if (LineVertical)
                                     draw(0.5f, 0, 0.5f, 1);
                                 if (LineNESW)
                                     draw(0, 1, 1, 0);
                                 if (LineNWSE)
                                     draw(0, 0, 1, 1);
                             });
            }


        }
        protected event Action<ShapeDrawer> CustomDraw;
        protected class ShapeDrawer
        {
            AdvancedPrinter _writer;
            public Rectangle Area { get; private set; }
            internal ShapeDrawer(AdvancedPrinter w, Rectangle area)
            {
                _writer = w;
                Area = area;
            }
            public void UseBrush(Color c, Action<IBrush> on)
            {
                _writer.Add(Area, (w, a) =>
                {
                    w.DoOnBrush(c, new myBrushAction(on));
                });



            }
            class myBrushAction : IAction<IBrush>
            {
                Action<IBrush> _what;
                public myBrushAction(Action<IBrush> b)
                {
                    _what = b;
                }

                public void Do(IBrush on)
                {
                    _what(on);
                }
            }
        }
    }

}
