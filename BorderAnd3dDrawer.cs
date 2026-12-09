using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;
using Firefly.Box.Advanced;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.UI;

namespace WizardOfOz.Witch.Printing
{
    class BorderAnd3dDrawer
    {
        ControlStyleInterface _style;
        ControlBorderStyle _border;
        ColorScheme _color;
        bool _enabled;
        BackgroundPaintManager.SpecificValuesPainter _backgroundPaintManager;
        

        public BorderAnd3dDrawer(ControlStyleInterface style, ControlBorderStyle border, ColorScheme color, bool enabled,BackgroundPaintManager backGroundPaintManager)
        {
            _backgroundPaintManager = backGroundPaintManager.getPainter(); ;
            _style = style;
            _border = border;
            _color = color;
            _enabled = enabled;
            
        }

        internal static System.Drawing.Color Color3DFace = SystemColors.Control;

        public bool TransperentBackground
        {
            get { return _color.TransperentBackground(); }
        }

        public void DrawBackgroundColor(IPrinterWriter g, Rectangle r)
        {
            _backgroundPaintManager.Paint(g, _style.GetBackground(_color.BackColor, _enabled,false), r);
            
        }

        
        public void DrawStyleBorder(IPrinterWriter g, Rectangle area)
        {
            _style.DrawBorder(new myBorderDrawer(this, g, area),_style.GetBackground(_color.BackColor,_enabled,false));
        }
        class myBorderDrawer : BorderDrawer
        {
            BorderAnd3dDrawer _parent;
            IPrinterWriter _g; Rectangle _r;

            public myBorderDrawer(BorderAnd3dDrawer parent, IPrinterWriter g, Rectangle r)
            {
                _parent = parent;
                _g = g;
                _r = r;
            }

            public void DrawBorderAcordingTo3DPen()
            {
                _parent.Draw3dRectangle(_g, _r);
            }

            public void DrawBorderAcordingToColorAndBorderSettings()
            {
                _parent.DrawBorderAcordingToColorAndBorderSettings(_g, _r);
            }

            public Rectangle BorderRectangle
            {
                get { return _r; }
            }

            public void DrawRectangle(Color color, Rectangle rectangle)
            {
                _g.DrawRectangle(color, 1, rectangle);
            }

            public void DrawControl3DBorder(Border3DStyle border3DStyle)
            {
                _g.DoInAdvanced(true, x => x.DrawControl3DBorder(_r, border3DStyle), () => _g.DrawRectangle(SystemColors.ControlDark, 1, _r));
            }

            public void DrawIfBorderIsNeeded(Action<BorderDrawer> drawBorder)
            {
                if (_parent._border!= ControlBorderStyle.None)
                    drawBorder(this);
            }
        }
        public void DrawBorderAcordingToColorAndBorderSettings(IPrinterWriter w, Rectangle area)
        {
            switch (_border)
            {
                case ControlBorderStyle.None:
                    break;
                case ControlBorderStyle.Thin:
                    w.DrawRectangle(_color.ForeColor, 1, new Rectangle(area.Left, area.Top, area.Width - 1, area.Height - 1));
                    break;
                case ControlBorderStyle.Thick:
                    w.DrawRectangle(_color.ForeColor, 2, new Rectangle(area.Left + 1, area.Top + 1, area.Width - 2, area.Height - 2));
                    break;
                default:
                    throw new Error.DidNotAnticipateThis();
            }

        }
        public Rectangle FitRectangleAcordingToBorder(ForRectangleFitting g, Rectangle area)
        {
            switch (_border)
            {
                case ControlBorderStyle.None:
                    return area;
                case ControlBorderStyle.Thin:
                    {
                        int m = g.GetNormalLineWidth();
                        return new Rectangle(area.Left + m, area.Top + m, area.Width - m * 2, area.Height - m * 2);
                    }
                case ControlBorderStyle.Thick:
                    {
                        int m = g.GetNormalLineWidth() * 2;
                        return new Rectangle(area.Left + m * 1, area.Top + m * 1, area.Width - m * 2, area.Height - m * 2);
                    }
                default:
                    throw new Error.DidNotAnticipateThis();
            }

        }
        public Rectangle FitRectangleAcordingToBorderAndStyle(ForRectangleFitting g, Rectangle area)
        {
            OptionsForFittingARectangleClass options = new OptionsForFittingARectangleClass(this, g, area);
            _style.HowToFitARectangle(options);
            return options.Result;
        }

        class OptionsForFittingARectangleClass : OptionsForFittingARectangle
        {
            BorderAnd3dDrawer _parent;
            ForRectangleFitting _g;
            Rectangle _area;
            public Rectangle Result;

            public OptionsForFittingARectangleClass(BorderAnd3dDrawer parent, ForRectangleFitting g, Rectangle area)
            {
                _parent = parent;
                _g = g;
                _area = area;
                Result = _area;
            }

            public void AccordingToBorder()
            {
                Result = _parent.FitRectangleAcordingToBorder(_g, _area);
            }

            public void AccordingToDefaultLineWidth()
            {
                int m = _g.GetNormalLineWidth();
                Result = new Rectangle(_area.Left + m, _area.Top + m, _area.Width - m * 2, _area.Height - m * 2);
            }

            public void Manually(int addToLeft, int addToTop, int subtractFromRight, int subtractFromBottom)
            {
                Result = new Rectangle(_area.Left + addToLeft, _area.Top + addToTop, _area.Width - addToLeft - subtractFromRight,
                    _area.Height - addToTop - subtractFromBottom);
            }
        }

        public void Draw3dRectangle(IPrinterWriter g, Rectangle area)
        {
            if (!_style.IsShaded()) return;
            Draw2PensRectangle(g, area, GetTop3DColor(), GetBottom3DColor());
        }
        public static void Draw2PensRectangle(IPrinterWriter g, Rectangle area, Color topPen, Color bottomPen)
        {
            int thinLine = g.GetNormalLineWidth();
            g.DrawLine(bottomPen, area.Right - thinLine, area.Top + thinLine, area.Right - thinLine, area.Bottom - thinLine);
            g.DrawLine(bottomPen, area.Left + thinLine, area.Bottom - thinLine, area.Right, area.Bottom - thinLine);
            g.DrawLine(topPen, area.Left, area.Top, area.Left, area.Bottom);
            g.DrawLine(topPen, area.Left, area.Top, area.Right, area.Top);
        }


        public Color GetTop3DColor()
        {
            return _style.Top3dColor();
        }

        public Color GetBottom3DColor()
        {
            return _style.Bottom3dColor();
        }

        public Color GetBackgroundColor()
        {
            System.Drawing.Color result = _color.BackColor;
            result = _style.GetBackground(_color.BackColor, true,false);
            return result;
        }

        internal void DrawInBorder(IPrinterWriter w, Rectangle area, PrintableItem somethingToDraw)
        {
            var areaInsideBorder = FitRectangleAcordingToBorderAndStyle(new ForRectangleFittingPrinterWriterAdapter(w), area);
            DrawBackgroundColor(w, areaInsideBorder);
            somethingToDraw.PrintTo(w, areaInsideBorder);
            DrawStyleBorder(w, area);
        }

        public bool IsShadedStyle()
        {
            return _style.IsShaded();
        }


    }
}
