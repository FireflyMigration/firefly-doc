using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using Firefly.Box.Printing.Advanced;
using Firefly.Box.UI;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;

namespace WizardOfOz.Witch.Printing
{
    class LineDrawer
    {
        Color _color;
        int _lineWidth;
        DashStyle _dashStyle;
        public int Width { get { return _lineWidth; } }

        public LineDrawer(Color c)
            : this(c, 1, DashStyle.Solid)
        {
        }
        public LineDrawer(ColorScheme color)
            : this(color, 1, DashStyle.Solid)
        {
        }
        public LineDrawer(ColorScheme color, int lineWidth, DashStyle dashStyle)
            : this(color.ForeColor, lineWidth, dashStyle)
        {
        }
        public LineDrawer(Color color, int lineWidth, DashStyle dashStyle)
        {
            _color = color;
            _lineWidth = lineWidth;
            _dashStyle = dashStyle;
        }

        public void DoOnPen(IPrinterWriter g, Action<IPen> doOnPen)
        {
            using (var obj = g.DoOnPen(_color, Math.Max(1, _lineWidth), _dashStyle))
            {
                doOnPen(obj);
            };
        }

        public void DrawHorizontalLine(AddItemToPrintCommand p, int left, int top, int length)
        {
            DrawLine(p, left, top, length, 0);
        }
        public void DrawVertical(AddItemToPrintCommand p, int left, int top, int length)
        {
            DrawLine(p, left, top, 0, length);
        }

        void DrawLine(AddItemToPrintCommand p, int left, int top, int width, int height)
        {
            p(new Rectangle(left, top, width, height),
                delegate(IPrinterWriter w, Rectangle area)
                {
                    DoOnPen(w,
                        delegate(IPen obj)
                        {
                            obj.DrawLine(area.Left, area.Top, area.Right, area.Bottom);
                        });
                });
        }

        public void DrawAntiAlias(Graphics g, PointF p1, PointF p2)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using (var p = new Pen(_color, _lineWidth) { DashStyle = _dashStyle })
                g.DrawLine(p, p1.X, p1.Y, p2.X, p2.Y);
        }
    }
}
