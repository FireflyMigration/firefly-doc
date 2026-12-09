using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using Firefly.Box.Advanced;
using Firefly.Box.Printing.Advanced;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;
using Firefly.Box.UI.GDI;
using Brush = Firefly.Box.UI.GDI.Brush;
using Font = Firefly.Box.UI.GDI.Font;
using Graphics = Firefly.Box.UI.GDI.Graphics;
using Pen = Firefly.Box.UI.GDI.Pen;

namespace Firefly.Box.UI
{
    class GUIDrawer : AdvancedGUIItems, StringMeasurer, IPrinterWriter, IPageDrawer, IDisposable
    {
        Graphics _gdi;

        public GUIDrawer(Graphics gdi)
        {
            _gdi = gdi;
            _gdi.TextPadding = TextPaddingOptions.NoPadding;
        }

        public void Print(Rectangle area, PrintableItem item)
        {
            item.PrintTo(this, area);
        }

        public void Print(Rectangle area, PrintableItemDelegate item)
        {
            Print(area, new DelegateBridgToItem(item));
        }

        public IPen DoOnPen(Color c, int widthMultiplier)
        {
            return CreatePen(c, widthMultiplier, DashStyle.Solid);
        }

        public IPen DoOnPen(Color c, int widthMultiplier, DashStyle dashStyle)
        {
            return CreatePen(c, widthMultiplier, dashStyle);
        }

        class PenToolClass : IPen
        {
            Graphics _gdi;
            Pen _pen;
            Pen _linesPen;

            public PenToolClass(Graphics gdi, Pen pen, Pen linesPen)
            {
                _gdi = gdi;
                _pen = pen;
                _linesPen = linesPen;
            }

            public void DrawLines(PointF[] pointS)
            {
                for (int i = 0; i < pointS.Length - 1; i++)
                {
                    _gdi.DrawLine(_linesPen, Point.Truncate(pointS[i]), Point.Truncate(pointS[i + 1]));
                }
            }

            public void DrawRectangle(Rectangle rectangle)
            {
                _gdi.DrawRectangle(_pen, rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height);
            }

            public void DrawEllipse(Rectangle area)
            {
                Point point = new Point(area.Left + (int)Math.Round(area.Width / 2f), area.Top);
                _gdi.DrawEllipticalArc(_pen, area, point, point);
            }

            public void DrawAndFillEllipse(Rectangle area, Color fillColor)
            {
                using (var b = new Brush(_gdi.DeviceContext, fillColor))
                {
                    _gdi.DrawAndFillEllipse(_pen, b, area);
                }
            }

            public void DrawAndFillRectangleWithCurveEdges(Rectangle area, Point[] points, Color fillColor)
            {
                using (var b = new Brush(_gdi.DeviceContext, fillColor))
                {
                    _gdi.FillPolygon(b, points);
                }

                DrawLines(Array.ConvertAll(points, input => new PointF(input.X, input.Y)));
            }

            public void DrawArc(Rectangle area, int startAngle, int sweepAngle)
            {
                if (startAngle == 315)
                    _gdi.DrawEllipticalArc(_pen, area,
                                      new Point(area.Left + (int)Math.Round(area.Width / 4f),
                                                area.Top + (int)Math.Round(area.Height * 3f / 4f)),
                                      new Point(area.Left + (int)Math.Round(area.Width * 3f / 4f),
                                                area.Top + (int)Math.Round(area.Height / 4f)));
                else
                    _gdi.DrawEllipticalArc(_pen, area,
                       new Point(area.Left + (int)Math.Round(area.Width * 3f / 4f),
                                                    area.Top + (int)Math.Round(area.Height / 4f)),
                                          new Point(area.Left + (int)Math.Round(area.Width / 4f),
                                                    area.Top + (int)Math.Round(area.Height * 3f / 4f)));
            }

            public void DrawRoundRectangle(Rectangle area)
            {
                DrawAndFillRoundRectangle(area, Color.Transparent);
            }

            public void DrawAndFillRoundRectangle(Rectangle area, Color fillColor)
            {
                var b = fillColor == Color.Transparent ? null : new Brush(_gdi.DeviceContext, fillColor);
                try
                {
                    _gdi.DrawAndFillRoundRectangle(_pen, b, area.X, area.Y, area.Width, area.Height, area.Width / 5, area.Height / 5);
                }
                finally
                {
                    if (b != null) b.Dispose();
                }
            }

            public void Dispose()
            {
                _pen.Dispose();
                _linesPen.Dispose();
            }
        }
        static PenStyle ConvertStyle(DashStyle style)
        {
            switch (style)
            {
                case DashStyle.Custom:
                    return PenStyle.UserStyle;
                case DashStyle.Dash:
                    return PenStyle.Dash;
                case DashStyle.DashDot:
                    return PenStyle.DashDot;
                case DashStyle.DashDotDot:
                    return PenStyle.DashDotDot;
                case DashStyle.Dot:
                    return PenStyle.Dot;
                case DashStyle.Solid:
                    return PenStyle.InsideFrame;
                default:
                    return PenStyle.InsideFrame;
            }
        }
        public IPen CreatePen(Color c, int widthMultiplier, DashStyle dashStyle)
        {
            return CreatePen(c, widthMultiplier, dashStyle, false);
        }

        public IPen CreatePen(Color c, int widthMultiplier, DashStyle dashStyle, bool flatLineCaps)
        {
            var pen = new Pen(_gdi.DeviceContext, ConvertStyle(dashStyle), dashStyle == DashStyle.Solid ? widthMultiplier : 1, c, dashStyle == DashStyle.Solid && flatLineCaps);
            var linesPen = pen;
            if (dashStyle == DashStyle.Solid && flatLineCaps)
                linesPen = new Pen(_gdi.DeviceContext, PenStyle.InsideFrame, (int)(widthMultiplier * 1.5), c, true);
            return (new PenToolClass(_gdi, pen, linesPen));
        }

        public void DrawGDIOnly(Action<System.Drawing.Graphics> draw)
        {
            using (System.Drawing.Graphics g = System.Drawing.Graphics.FromHdc(_gdi.DeviceContext.Hdc))
            {
                draw(g);
            }
            _gdi.ResetAfterUnknownPainting();
        }

        public void DrawImage(Image image, Rectangle sourceRectangle, Rectangle targetRectangle)
        {
            DrawImage(image, d => d(sourceRectangle, targetRectangle));
        }

        bool DoesPixelFormatSupportAlphaChannel(System.Drawing.Imaging.PixelFormat pf)
        {
            return pf == System.Drawing.Imaging.PixelFormat.Format32bppArgb ||
                pf == System.Drawing.Imaging.PixelFormat.Format32bppPArgb ||
                pf == System.Drawing.Imaging.PixelFormat.Format64bppArgb ||
                pf == System.Drawing.Imaging.PixelFormat.Format64bppPArgb ||
                pf == System.Drawing.Imaging.PixelFormat.Format16bppArgb1555 ||
                pf == System.Drawing.Imaging.PixelFormat.Indexed ||
                pf == System.Drawing.Imaging.PixelFormat.Format1bppIndexed ||
                pf == System.Drawing.Imaging.PixelFormat.Format4bppIndexed ||
                pf == System.Drawing.Imaging.PixelFormat.Format8bppIndexed;
        }

        void DrawImage(Image image, Action<Action<Rectangle, Rectangle>> drawAtPoint)
        {
            IntUnsafeNativeMethods.SetStretchBltMode(_gdi.DeviceContext.Hdc, 3);
            var bmp = image as Bitmap;
            if (bmp == null)
                bmp = new Bitmap(image);
            var useAlpha = DoesPixelFormatSupportAlphaChannel(bmp.PixelFormat);
            try
            {
                var pSource = IntUnsafeNativeMethods.CreateCompatibleDC(new HandleRef(_gdi.DeviceContext, _gdi.DeviceContext.Hdc));
                var hBitmap = bmp.GetHbitmap(Color.Black);
                try
                {
                    var pOrig = IntUnsafeNativeMethods.SelectObject(new HandleRef(bmp, pSource),
                        new HandleRef(bmp, hBitmap));

                    drawAtPoint(
                        (sourceRectangle, targetRectangle) =>
                            IntUnsafeNativeMethods.AlphaBlend(_gdi.DeviceContext.Hdc, targetRectangle.X, targetRectangle.Y,
                                targetRectangle.Width, targetRectangle.Height, pSource,
                                sourceRectangle.X, sourceRectangle.Y, sourceRectangle.Width, sourceRectangle.Height,
                                new IntUnsafeNativeMethods.BLENDFUNCTION(0, 0, 0xff, (byte)(useAlpha ? 1 : 0))));

                    IntUnsafeNativeMethods.SelectObject(new HandleRef(bmp, pSource), new HandleRef(bmp, pOrig));
                }
                finally
                {
                    IntUnsafeNativeMethods.DeleteObject(new HandleRef(bmp, hBitmap));
                    IntUnsafeNativeMethods.DeleteDC(new HandleRef(bmp, pSource));
                }
            }
            finally
            {
                if (bmp != image) bmp.Dispose();
            }
        }

        public void FillRectangle(Color color, Rectangle area)
        {
            _gdi.FillRectangle(GetBrush(color), area);
        }

        public void DrawRectangle(Color color, int widthMultiplier, Rectangle rectangle)
        {
            using (var obj = DoOnPen(color, widthMultiplier)) { obj.DrawRectangle(new Rectangle(rectangle.X, rectangle.Y, rectangle.Width + 1, rectangle.Height + 1)); };
        }

        public void DrawLines(Color color, int widthMultiplier, params PointF[] pointFS)
        {
            using (var pen = DoOnPen(color, widthMultiplier)) { pen.DrawLines(pointFS); }
        }




        Dictionary<int, Brush> _brushes = new Dictionary<int, Brush>();
        public Brush GetBrush(Color c)
        {
            int i = c.ToArgb();
            Brush result;
            if (!_brushes.TryGetValue(i, out result))
            {
                result = new Brush(_gdi.DeviceContext, c);
                _brushes.Add(i, result);
            }
            return result;
        }


        public IBrush CreateBrush(Color color)
        {
            return new BrushToolClass(_gdi, GetBrush(color));
        }
        public void DoOnBrush(Color color, IAction<IBrush> whatToDo)
        {
            using (var b = CreateBrush(color))
                whatToDo.Do(b);

        }


        class BrushToolClass : IBrush
        {
            Graphics _gdi;
            Brush _brush;

            public BrushToolClass(Graphics gdi, Brush brush)
            {
                _gdi = gdi;
                _brush = brush;
            }

            public void FillPolygon(Point[] points)
            {
                _gdi.FillPolygon(_brush, points);
            }

            public void FillRectangle(Rectangle area)
            {
                _gdi.FillRectangle(_brush, area);
            }

            public void Dispose()
            {

            }
        }

        public void DrawLine(Color color, float x1, float y1, float x2, float y2)
        {
            using (var obj = DoOnPen(color, 1)) { obj.DrawLines(new[] { new PointF(x1, y1), new PointF(x2, y2) }); };
        }

        public void DrawControl3DBorder(Rectangle rectangle, Border3DStyle border3DStyle)
        {
            DrawGDIOnly(
                delegate (System.Drawing.Graphics obj)
                {
                    System.Windows.Forms.ControlPaint.DrawBorder3D(obj, rectangle, border3DStyle);
                });
        }

        public void DrawButton(Rectangle area, PushButtonState buttonState, bool focused)
        {
            DrawGDIOnly(
                obj =>
                {
                    if (Application.RenderWithVisualStyles)
                        ButtonRenderer.DrawButton(obj, area, focused, buttonState);
                    else
                    {
                        var state = System.Windows.Forms.ButtonState.Normal;
                        switch (buttonState)
                        {
                            case PushButtonState.Pressed:
                                state = System.Windows.Forms.ButtonState.Pushed;
                                break;
                            case PushButtonState.Disabled:
                                state = System.Windows.Forms.ButtonState.Inactive;
                                break;
                        }
                        ControlPaint.DrawButton(obj, area, state);
                        if (focused)
                        {
                            area.Inflate(-4, -4);
                            ControlPaint.DrawFocusRectangle(obj, area);
                        }
                    }
                });
        }

        public void DrawCheckBox(Rectangle area, CheckBoxState checkBoxState)
        {
            var a = area;
            a.Width++;
            a.Height++;
            DrawGDIOnly(
                delegate (System.Drawing.Graphics g)
                {
                    if (Application.RenderWithVisualStyles)
                    {
                        new VisualStyleRenderer(VisualStyleElement.Button.CheckBox.UncheckedNormal.ClassName, VisualStyleElement.Button.CheckBox.UncheckedNormal.Part,
                            (int)checkBoxState).DrawBackground(g, a);
                    }
                    else if (IsMixed(checkBoxState))
                    {
                        ControlPaint.DrawMixedCheckBox(g, a, ConvertToButtonState(checkBoxState));
                    }
                    else
                    {
                        ControlPaint.DrawCheckBox(g, a, ConvertToButtonState(checkBoxState));
                    }
                });
        }

        static System.Windows.Forms.ButtonState ConvertToButtonState(CheckBoxState state)
        {
            switch (state)
            {
                case CheckBoxState.UncheckedPressed:
                    return System.Windows.Forms.ButtonState.Pushed;

                case CheckBoxState.UncheckedDisabled:
                    return System.Windows.Forms.ButtonState.Inactive;

                case CheckBoxState.CheckedNormal:
                case CheckBoxState.CheckedHot:
                    return System.Windows.Forms.ButtonState.Checked;

                case CheckBoxState.CheckedPressed:
                    return (System.Windows.Forms.ButtonState.Checked | System.Windows.Forms.ButtonState.Pushed);

                case CheckBoxState.CheckedDisabled:
                    return (System.Windows.Forms.ButtonState.Checked | System.Windows.Forms.ButtonState.Inactive);

                case CheckBoxState.MixedNormal:
                case CheckBoxState.MixedHot:
                    return System.Windows.Forms.ButtonState.Checked;

                case CheckBoxState.MixedPressed:
                    return (System.Windows.Forms.ButtonState.Checked | System.Windows.Forms.ButtonState.Pushed);

                case CheckBoxState.MixedDisabled:
                    return (System.Windows.Forms.ButtonState.Checked | System.Windows.Forms.ButtonState.Inactive);
            }
            return System.Windows.Forms.ButtonState.Normal;
        }

        static bool IsMixed(CheckBoxState state)
        {
            switch (state)
            {
                case CheckBoxState.MixedNormal:
                case CheckBoxState.MixedHot:
                case CheckBoxState.MixedPressed:
                case CheckBoxState.MixedDisabled:
                    return true;
            }
            return false;
        }

        public void DrawFocusRectangle(Rectangle rectangle)
        {
            DrawGDIOnly(
                delegate (System.Drawing.Graphics obj)
                {
                    System.Windows.Forms.ControlPaint.DrawFocusRectangle(obj, rectangle);
                });
        }

        public void DrawRadioButton(Rectangle area, RadioButtonState radioButtonState)
        {
            DrawGDIOnly(
                delegate (System.Drawing.Graphics obj)
                {
                    System.Windows.Forms.RadioButtonRenderer.DrawRadioButton(obj, area.Location, radioButtonState);
                });
        }

        public void DrawTabItem(Rectangle area, string text, System.Drawing.Font font, StringDrawingProperties stringDrawingProperties, Image image, Rectangle imageArea, bool focused, TabItemState tabItemState, TabHeaderPosition position, Color backColor, Color foreColor)
        {
            var textArea = area;
            DrawGDIOnly(delegate (System.Drawing.Graphics g)
                            {
                                Action<System.Drawing.Graphics, Rectangle> draw =
                                (obj, area1) =>
                                {
                                    var imageRectangle = new Rectangle(area1.Left + 6, area1.Top + (area1.Height - 16) / 2 + (focused ? 0 : 1), 16, 16);
                                    if (image != null && backColor == Color.Empty)
                                        System.Windows.Forms.TabRenderer.DrawTabItem(obj, area1, image, imageRectangle, false, tabItemState);
                                    else
                                        System.Windows.Forms.TabRenderer.DrawTabItem(obj, area1, tabItemState);

                                    if (backColor != Color.Empty)
                                    {
                                        var vse = VisualStyleElement.Tab.TabItem.Normal;
                                        var vsr = new VisualStyleRenderer(vse.ClassName, vse.Part, (int)tabItemState);
                                        var r1 = vsr.GetBackgroundContentRectangle(obj, area1);
                                        using (var b = new SolidBrush(backColor))
                                            g.FillRectangle(b, r1);
                                        var gp = new GraphicsPath();
                                        gp.AddLine(r1.Left, r1.Bottom, r1.Left, r1.Top);
                                        gp.AddLine(r1.Left, r1.Top, r1.Right, r1.Top);
                                        gp.AddLine(r1.Right, r1.Top, r1.Right, r1.Bottom);
                                        g.DrawPath(SystemPens.ControlDark, gp);

                                        if (image != null)
                                            vsr.DrawImage(g, imageRectangle, image);
                                    }

                                    if (image != null)
                                    {
                                        textArea.X += 22;
                                        textArea.Width -= 22;
                                    }
                                };

                                var r = area;
                                var rft = RotateFlipType.RotateNoneFlipNone;
                                switch (position)
                                {
                                    case TabHeaderPosition.Bottom:
                                        if (stringDrawingProperties.RightToLeft)
                                            rft = RotateFlipType.Rotate180FlipX;
                                        else
                                            rft = RotateFlipType.Rotate180FlipNone;
                                        break;
                                    case TabHeaderPosition.Right:
                                        if (stringDrawingProperties.RightToLeft)
                                            rft = RotateFlipType.Rotate90FlipY;
                                        else
                                            rft = RotateFlipType.Rotate90FlipNone;
                                        r = new Rectangle(r.Location, new Size(r.Height, r.Width));
                                        break;
                                    case TabHeaderPosition.Left:
                                        if (stringDrawingProperties.RightToLeft)
                                            rft = RotateFlipType.Rotate270FlipY;
                                        else
                                            rft = RotateFlipType.Rotate270FlipNone;
                                        r = new Rectangle(r.Location, new Size(r.Height, r.Width));
                                        break;
                                    default:
                                        if (stringDrawingProperties.RightToLeft)
                                            rft = RotateFlipType.RotateNoneFlipX;
                                        break;
                                }

                                if (rft != RotateFlipType.RotateNoneFlipNone)
                                    DrawWithRotateFlip(g, r, rft, draw);
                                else draw(g, area);
                            });

            if (text != string.Empty)
            {
                if (focused) textArea.Height--;
                var textColor = foreColor;
                if (textColor == Color.Empty)
                {
                    var vse = VisualStyleElement.Tab.TabItem.Normal;
                    var vsr = new VisualStyleRenderer(vse.ClassName, vse.Part, (int)tabItemState);
                    textColor = vsr.GetColor(ColorProperty.TextColor);
                }

                DrawString(text, font, textColor, textArea, stringDrawingProperties);
            }

            if (focused)
            {
                DrawGDIOnly(delegate (System.Drawing.Graphics obj)
                {
                    area.Inflate(-3, -3);
                    ControlPaint.DrawFocusRectangle(obj, area);
                });
            }
        }

        public void DrawTabPage(Rectangle area, Color backColor)
        {
            DrawGDIOnly(delegate (System.Drawing.Graphics obj)
                            {
                                System.Windows.Forms.TabRenderer.DrawTabPage(obj, area);
                                if (backColor != Color.Empty)
                                {
                                    var vse = VisualStyleElement.Tab.TabItem.Normal;
                                    var vsr = new VisualStyleRenderer(vse);
                                    var r1 = vsr.GetBackgroundContentRectangle(obj, area);
                                    using (var b = new SolidBrush(backColor))
                                        obj.FillRectangle(b, r1);
                                    var r2 = new Rectangle(r1.Location, Size.Subtract(r1.Size, new Size(1, 1)));
                                    obj.DrawRectangle(SystemPens.ControlDark, r2);
                                }
                            });
        }

        public void Invert(Rectangle area)
        {
            _gdi.Invert(area);
        }

        public void ProvideAdvancedGUIItems(Action<AdvancedGUIItems> to)
        {
            to(this);
        }

        public void DrawRTFString(string rtf, Rectangle rectangle, System.Drawing.Font font, Color color, Color backColor, bool rightToLeft, HorizontalAlignment alignment, bool useVersion41)
        {
            using (var drawer = new RTFDrawer())
                drawer.Draw(rtf, _gdi.DeviceContext, rectangle, font, color, backColor, rightToLeft, alignment, useVersion41);
            _gdi.ResetAfterUnknownPainting();
        }

        public Size MeasureRTFString(string rtf, System.Drawing.Font font, int width, bool rightToLeft, HorizontalAlignment alignment, bool useVersion41)
        {
            var result = Size.Empty;
            using (var drawer = new RTFDrawer())
                result = drawer.Measure(rtf, _gdi.DeviceContext, font, width, rightToLeft, alignment, useVersion41);
            return result;
        }

        public int GetNormalLineWidth()
        {
            return 1;
        }
        static IntTextFormatFlags GetIntTextFormatFlags(TextFormatFlags flags)
        {
            if ((((ulong)flags) & 0xffffffffff000000) == 0)
            {
                return (IntTextFormatFlags)flags;
            }
            return (((IntTextFormatFlags)flags) & ((IntTextFormatFlags)0xffffff));
        }

        Dictionary<System.Drawing.Font, Dictionary<int, Font>> _fontCache =
        new Dictionary<System.Drawing.Font, Dictionary<int, Font>>(new myEqualityComparerForFont());

        class myEqualityComparerForFont : IEqualityComparer<System.Drawing.Font>
        {
            public bool Equals(System.Drawing.Font x, System.Drawing.Font y)
            {
                return x.Equals(y) && x.OriginalFontName == y.OriginalFontName;
            }

            public int GetHashCode(System.Drawing.Font obj)
            {
                return obj.GetHashCode();
            }
        }

        public Font GetFont(System.Drawing.Font font, int withThisFontEscapement)
        {
            Font result;
            Dictionary<int, Font> fontPerEscapement;
            if (!_fontCache.TryGetValue(font, out fontPerEscapement))
            {
                fontPerEscapement = new Dictionary<int, Font>();
                result = Font.FromFont(font, withThisFontEscapement, _gdi);
                fontPerEscapement.Add(withThisFontEscapement, result);
                _fontCache.Add(font, fontPerEscapement);
                return result;
            }
            if (!fontPerEscapement.TryGetValue(withThisFontEscapement, out result))
            {
                result = Font.FromFont(font, withThisFontEscapement, _gdi);
                fontPerEscapement.Add(withThisFontEscapement, result);
                return result;
            }
            return result;
        }
        class DrawStringClass : StringActualDrawer
        {
            System.Drawing.Font font;
            GUIDrawer _parent;
            string _text;
            StringDrawingProperties stringDrawingProperties;
            Color color;

            public DrawStringClass(System.Drawing.Font font, GUIDrawer parent, string text, StringDrawingProperties stringDrawingProperties, Color color)
            {
                this.font = font;
                _parent = parent;
                this._text = text;
                if (this._text.Contains("\0"))
                {
                    this._text = text.TrimEnd('\0').Replace('\0', ' ');
                }
                this.stringDrawingProperties = stringDrawingProperties;
                this.color = color;

            }

            public Size Measure()
            {
                var f = _parent.GetFont(font, 0);
                {
                    return _parent._gdi.MeasureText(_text, f, Graphics.MaxSize,
                                          GetIntTextFormatFlags(stringDrawingProperties.GetTextFormatFlags() |
                                                                TextFormatFlags.ExternalLeading));
                }
            }

            public void DrawTheString(Rectangle inThisArea, float withThisFontEscapement, TextFormatFlags andTheseFormatFlags)
            {
                var f = _parent.GetFont(font, (int)(withThisFontEscapement * 10));
                {
                    var x = andTheseFormatFlags;
                    if (withThisFontEscapement > 0f) x |= TextFormatFlags.ExternalLeading;

                    _parent._gdi.DrawText(_text, f, inThisArea, color, GetIntTextFormatFlags(x));
                }
            }

            public void DrawRotatedString(Point location, int withThisFontEscapement, Rectangle clippingRectangle, bool hidePrefix)
            {
                var f = _parent.GetFont(font, (int)(withThisFontEscapement * 10));
                {
                    var s = _text;
                    if (hidePrefix)
                    {
                        s = s.Replace("&&", "\0");
                        s = s.Replace("&", "");
                        s = s.Replace("\0", "&");
                    }
                    _parent._gdi.DrawRotatedText(s, f, color, location, clippingRectangle);
                }
            }
        }

        public void DrawString(string text, System.Drawing.Font font, Color color, Rectangle area, StringDrawingProperties stringDrawingProperties)
        {
            if (string.IsNullOrEmpty(text))
                return;


            stringDrawingProperties.PrepareDrawString(area, new DrawStringClass(font, this, text, stringDrawingProperties, color));

        }

        public Size MeasureString(string text, System.Drawing.Font font, int width, StringDrawingProperties stringDrawingProperties)
        {
            var f = GetFont(font, 0);
            return _gdi.MeasureText(text, f, new Size(width <= 0 ? int.MaxValue : width, int.MaxValue), GetIntTextFormatFlags(stringDrawingProperties.GetTextFormatFlags()));
        }

        public void DrawVisualStyleBackground(Rectangle area, VisualStyleElement visualStyleElement, bool rightToLeft)
        {
            DrawGDIOnly(
                graphics =>
                {
                    Action<System.Drawing.Graphics, Rectangle> draw = (g, a) => new VisualStyleRenderer(visualStyleElement).DrawBackground(g, a);
                    if (rightToLeft)
                        DrawWithRotateFlip(graphics, area, RotateFlipType.RotateNoneFlipX, draw);
                    else
                        draw(graphics, area);
                });
        }

        void DrawWithRotateFlip(System.Drawing.Graphics graphics, Rectangle area, RotateFlipType rotateFlipType, Action<System.Drawing.Graphics, Rectangle> draw)
        {
            using (var bmp = new Bitmap(area.Width, area.Height))
            {
                draw(System.Drawing.Graphics.FromImage(bmp), new Rectangle(0, 0, area.Width, area.Height));
                bmp.RotateFlip(rotateFlipType);
                graphics.DrawImageUnscaled(bmp, area.Location);
            }
        }

        public int MeasureStringAndReturnNumberOfCharsThatFit(string text, System.Drawing.Font font, int width, int height,
                                                              StringDrawingProperties stringDrawingProperties)
        {
            throw new Error.NotSupportedException();
        }

        public int GetAverageCharWidth(System.Drawing.Font font)
        {
            return GetFont(font, 0).AverageCharWidth;
        }

        public void DrawImageTiled(Image image, Rectangle sourceRectangle, Rectangle targetRectangle)
        {
            DrawImage(image, 
                      d =>
                      {
                          for (var x = targetRectangle.Left; x < targetRectangle.Left + targetRectangle.Width; x += sourceRectangle.Width)
                              for (var y = targetRectangle.Top; y < targetRectangle.Top + targetRectangle.Height; y += sourceRectangle.Height)
                              {
                                  var target = new Rectangle(x, y, sourceRectangle.Width, sourceRectangle.Height);
                                  target.Intersect(targetRectangle);
                                  d(new Rectangle(Point.Empty, target.Size), target);
                              }
                      });
        }

        public void Dispose()
        {
            foreach (var cache in _fontCache)
            {
                foreach (var font in cache.Value.Values)
                {
                    font.Dispose();
                }
            }
            foreach (var brush in _brushes.Values)
            {
                brush.Dispose();
            }
        }
    }
}
