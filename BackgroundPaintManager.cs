using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;
using Graphics = Firefly.Box.UI.GDI.Graphics;

namespace Firefly.Box.UI.Advanced
{

    class BackgroundPaintManager
    {
        public static BackgroundPaintManager Instance;

        static Dictionary<GradientStyle, IBackgroundPainter> _byEnum =
            new Dictionary<GradientStyle, IBackgroundPainter>();

        static Dictionary<IBackgroundPainter, GradientStyle> _byClass =
            new Dictionary<IBackgroundPainter, GradientStyle>();
        static BackgroundPaintManager()
        {
            Add(GradientStyle.None, new SolidBackground());
            Add(GradientStyle.Horizontal, new HorizontalGradientStyle());
            Add(GradientStyle.HorizontalWide, new HorizontalWideGradientStyle());
            Add(GradientStyle.VerticalWide, new VerticalWideGradientStyle());
            Add(GradientStyle.DiagonalLeft, new TopLeftGradientStyle());
            Add(GradientStyle.DiagonalRight, new TopRightGradientStyle());
            Add(GradientStyle.Center, new CenterGradientStyle());
            Add(GradientStyle.HorizontalMirror, new HorizontalMirorGradientStyle());
            Add(GradientStyle.VerticalMirror, new VerticalMirorGradientStyle());
            Add(GradientStyle.Vertical, new VerticalGradientStyle());
            Add(GradientStyle.DiagonalLeftMirror, new TopLeftMirorGradientStyle());
            Add(GradientStyle.CornerTopLeft, new TopLeftCornerGradientStyle());
            Add(GradientStyle.CornerBottomRight, new BottomRightCornerGradientStyle());
            Add(GradientStyle.CornerBottomLeft, new BottomLeftCornerGradientStyle());

            Instance = new BackgroundPaintManager();
        }

        internal SpecificValuesPainter getPainter()
        {
            return new SpecificValuesPainter(_bgPainter, BackGradientColor1, BackGradientColor2);
        }

        internal class SpecificValuesPainter
        {
            IBackgroundPainter _bgPainter;
            Color _backGradientColor1, _backGradientColor2;
            public SpecificValuesPainter(IBackgroundPainter bgPainter,
            Color backGradientColor1, Color backGradientColor2)
            {
                this._bgPainter = bgPainter;
                this._backGradientColor1 = backGradientColor1;
                _backGradientColor2 = backGradientColor2;

            }
            public void Paint(System.Drawing.Graphics g, Color backColor, Rectangle rect)
            {
                Paint(g, backColor, rect, x => x);
            }
            public void Paint(System.Drawing.Graphics g, Color backColor, Rectangle rect, Func<Color, Color> fixTransparancy)
            {
                if (rect.Height > 0 && rect.Width > 0)
                    _bgPainter.Paint(g, backColor, fixTransparancy(_backGradientColor1), fixTransparancy(_backGradientColor2), rect);
            }
            public void Paint(IPrinterWriter g, Color backColor, Rectangle rect)
            {
                if (rect.Height > 0 && rect.Width > 0)
                    _bgPainter.Paint(g, backColor, _backGradientColor1, _backGradientColor2, rect);
            }
        }
        static void Add(GradientStyle s, IBackgroundPainter painter)
        {
            _byEnum.Add(s, painter);
            _byClass.Add(painter, s);
        }
        public void Paint(System.Drawing.Graphics g, Color backColor, Rectangle rect)
        {
            Paint(g, backColor, rect, x => x);
        }
        public void Paint(IPrinterWriter g, Color backColor, Rectangle rect)
        {
            Paint(g, backColor, rect, x => x);
        }
        public void Paint(System.Drawing.Graphics g, Color backColor, Rectangle rect, Func<Color, Color> fixTransparancy)
        {
            if (rect.Height > 0 && rect.Width > 0)
                _bgPainter.Paint(g, backColor, fixTransparancy(BackGradientColor1), fixTransparancy(BackGradientColor2), rect);
        }
        public void Paint(IPrinterWriter g, Color backColor, Rectangle rect, Func<Color, Color> fixTransparancy)
        {
            if (rect.Height > 0 && rect.Width > 0)
                _bgPainter.Paint(g, backColor, fixTransparancy(BackGradientColor1), fixTransparancy(BackGradientColor2), rect);
        }

        public GradientStyle BackGradientStyle
        {
            get { return _byClass[_bgPainter]; }
            set { _bgPainter = _byEnum[value]; }
        }

        abstract class GradientStyleBase : IBackgroundPainter
        {
            static protected Blend blend;
            static GradientStyleBase()
            {
                blend = new Blend();
                blend.Factors = new float[] { 0f, .4f, .8f, 1f };
                blend.Positions = new float[] { 0f, .1f, .5f, 1f };
            }
            public abstract void Paint(System.Drawing.Graphics g, Color backcolor, Color grad1, Color grad2,
                              Rectangle clientRectangle);
            public void Paint(IPrinterWriter g, Color backcolor, Color grad1, Color grad2, Rectangle clientRectangle)
            {
                g.ProvideAdvancedGUIItems(y => y.DrawGDIOnly(gr => Paint(gr, backcolor, grad1, grad2,
                                                                         clientRectangle)));
            }
        }

        class HorizontalGradientStyle : GradientStyleBase
        {
            public override void Paint(System.Drawing.Graphics g, Color backcolor, Color grad1, Color grad2, Rectangle clientRectangle)
            {
                using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(clientRectangle,
                    grad2, grad1, 90))
                {
                    b.Blend = blend;
                    g.FillRectangle(b, clientRectangle);
                }
            }

        }
        class VerticalWideGradientStyle : GradientStyleBase
        {
            public override void Paint(System.Drawing.Graphics g, Color backcolor, Color grad1, Color grad2, Rectangle clientRectangle)
            {
                using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(clientRectangle,
                    grad2, grad1, 0f))
                {
                    b.SetBlendTriangularShape(0.5f, 1f);
                    g.FillRectangle(b, clientRectangle);
                }
            }

        }
        class HorizontalWideGradientStyle : GradientStyleBase
        {
            public override void Paint(System.Drawing.Graphics g, Color backcolor, Color grad1, Color grad2, Rectangle clientRectangle)
            {
                using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(clientRectangle,
                    grad2, grad1, 90))
                {
                    b.SetBlendTriangularShape(0.5f, 1f);
                    g.FillRectangle(b, clientRectangle);
                }
            }

        }
        class HorizontalMirorGradientStyle : GradientStyleBase
        {
            public override void Paint(System.Drawing.Graphics g, Color backcolor, Color grad1, Color grad2, Rectangle clientRectangle)
            {

                var r = new Rectangle(clientRectangle.Location,clientRectangle.Size);
                r.Inflate(r.Width/8,r.Height/8);
                using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(r,
                   grad1, grad2, 90))
                {
                    b.SetBlendTriangularShape(0.5f, 1f);
                    g.FillRectangle(b, clientRectangle);
                }
            }

        }
        class VerticalMirorGradientStyle : GradientStyleBase
        {
            public override void Paint(System.Drawing.Graphics g, Color backcolor, Color grad1, Color grad2, Rectangle clientRectangle)
            {
                using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(clientRectangle,
                   grad2, grad1, 0f))
                {
                    b.SetBlendTriangularShape(0.5f, 0.7f);
                    g.FillRectangle(b, clientRectangle);
                }
            }

        }
        class VerticalGradientStyle : GradientStyleBase
        {
            public override void Paint(System.Drawing.Graphics g, Color backcolor, Color grad1, Color grad2, Rectangle clientRectangle)
            {
                using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(clientRectangle,
                        grad1, grad2, LinearGradientMode.Horizontal))
                {
                    b.Blend = blend;
                    g.FillRectangle(b, clientRectangle);
                }
            }

        }

        internal void AddProperties(ControlBase.PropertiesCollector collector)
        {
            collector.AddProperties(_gradColor1, _gradColor2);
        }

        class TopLeftMirorGradientStyle : GradientStyleBase
        {
            public override void Paint(System.Drawing.Graphics g, Color backcolor, Color grad1, Color grad2, Rectangle clientRectangle)
            {
                using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(clientRectangle,
                   grad2, grad1, System.Drawing.Drawing2D.LinearGradientMode.ForwardDiagonal))
                {
                    b.SetBlendTriangularShape(0.5f, 0.7f);
                    g.FillRectangle(b, clientRectangle);
                }
            }

        }
        class TopLeftCornerGradientStyle : GradientStyleBase
        {
            public override void Paint(System.Drawing.Graphics g, Color backcolor, Color grad1, Color grad2, Rectangle clientRectangle)
            {
                using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(clientRectangle,
                   grad1, grad2, System.Drawing.Drawing2D.LinearGradientMode.ForwardDiagonal))
                {
                    b.Blend = blend;
                    g.FillRectangle(b, clientRectangle);
                }
            }

        }
        class BottomRightCornerGradientStyle : GradientStyleBase
        {
            public override void Paint(System.Drawing.Graphics g, Color backcolor, Color grad1, Color grad2, Rectangle clientRectangle)
            {
                using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(clientRectangle,
                   grad1, grad2, System.Drawing.Drawing2D.LinearGradientMode.ForwardDiagonal))
                {
                    b.Blend = blend;
                    g.FillRectangle(b, clientRectangle);
                }
            }

        }
        class BottomLeftCornerGradientStyle : GradientStyleBase
        {
            public override void Paint(System.Drawing.Graphics g, Color backcolor, Color grad1, Color grad2, Rectangle clientRectangle)
            {
                using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(clientRectangle,
                   grad2, grad1, System.Drawing.Drawing2D.LinearGradientMode.BackwardDiagonal))
                {
                    b.Blend = blend;
                    g.FillRectangle(b, clientRectangle);
                }
            }

        }
        class TopLeftGradientStyle : GradientStyleBase
        {
            public override void Paint(System.Drawing.Graphics g, Color backcolor, Color grad1, Color grad2, Rectangle clientRectangle)
            {
                using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(clientRectangle,
                    grad1, grad2,
                    System.Drawing.Drawing2D.LinearGradientMode.ForwardDiagonal))
                {
                    if (true)
                    {
                        blend = new Blend();
                        blend.Factors = new float[] { 0f, .2f, .9f, 1f };
                        blend.Positions = new float[] { 0f, .4f, .9f, 1f };
                        b.Blend = blend;
                    }
                    g.FillRectangle(b, clientRectangle);
                }
            }

        }
        class TopRightGradientStyle : GradientStyleBase
        {
            public override void Paint(System.Drawing.Graphics g, Color backcolor, Color grad1, Color grad2, Rectangle clientRectangle)
            {
                using (var b = new System.Drawing.Drawing2D.LinearGradientBrush(clientRectangle,
                    grad2, grad1,
                    System.Drawing.Drawing2D.LinearGradientMode.BackwardDiagonal))
                {
                    b.Blend = blend;
                    g.FillRectangle(b, clientRectangle);
                }
            }

        }
        class CenterGradientStyle : GradientStyleBase
        {
            public override void Paint(System.Drawing.Graphics g, Color backcolor, Color grad1, Color grad2, Rectangle clientRectangle)
            {

                GraphicsPath path = new GraphicsPath();
                path.AddRectangle(clientRectangle);

                // Use the path to construct a brush.
                using (var pthGrBrush = new PathGradientBrush(path))
                {

                    // Set the color at the center of the path to blue.
                    pthGrBrush.CenterColor = grad1;

                    // Set the color along the entire boundary  
                    // of the path to aqua.
                    Color[] colors = { grad2 };
                    pthGrBrush.SurroundColors = colors;

                    g.FillRectangle(pthGrBrush, clientRectangle);
                }


            }

        }


        IBackgroundPainter _bgPainter;

        internal interface IBackgroundPainter
        {
            void Paint(System.Drawing.Graphics g, Color backcolor, Color grad1, Color grad2, Rectangle clientRectangle);
            void Paint(IPrinterWriter g, Color backcolor, Color grad1, Color grad2, Rectangle clientRectangle);

        }

        class SolidBackground : IBackgroundPainter
        {
            public void Paint(System.Drawing.Graphics g, Color backcolor, Color grad1, Color grad2, Rectangle clientRectangle)
            {
                using (Graphics wg = Graphics.FromGraphics(g))
                {
                    using (var x = new GUIDrawer(wg))
                        x.FillRectangle(backcolor, clientRectangle);
                }
            }

            public void Paint(IPrinterWriter g, Color backcolor, Color grad1, Color grad2, Rectangle clientRectangle)
            {
                g.FillRectangle(backcolor, clientRectangle);
            }

            public GradientStyle GetStyle()
            {
                return GradientStyle.None;
            }
        }
        public BackgroundPaintManager()
        {
            BackGradientStyle = GradientStyle.None;
            _gradColor1 = new Property<Color>(Color.White);
            _gradColor2 = new Property<Color>(Color.Black);
            _gradientColorScheme = ColorScheme.Create(_gradColor1, _gradColor2,
                "BackGradientColor1", "BackGradientColor2", "BackGradientColorScheme");
        }
        Property<System.Drawing.Color> _gradColor1, _gradColor2;
        SchemeHelper<ColorScheme> _gradientColorScheme;
        public ColorScheme BackGradientColorScheme
        {
            get { return _gradientColorScheme.Value; }
            set { _gradientColorScheme.Value = value; }
        }
        public Color BackGradientColor1
        {
            get { return _gradColor1.Value; }
            set { _gradColor1.Value = value; }
        }

        public Color BackGradientColor2
        {
            get { return _gradColor2.Value; }
            set { _gradColor2.Value = value; }
        }


        public PropertyDescriptor DecorateProperty(PropertyDescriptor p)
        {
            return _gradientColorScheme.DecorateProperty(p);
        }
    }
}