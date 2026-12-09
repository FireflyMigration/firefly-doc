using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Firefly.Box.UI;
using Font = System.Drawing.Font;
using Graphics = Firefly.Box.UI.GDI.Graphics;

namespace Firefly.Box.Printing.Advanced
{
    public class PageDrawerClass : IPageDrawer
    {
        System.Drawing.Graphics _g;
        GUIDrawer _gd;
        Graphics _wg;

        public PageDrawerClass(System.Drawing.Graphics g)
        {
            _g = g;

            _wg = Graphics.FromGraphics(_g);
            _gd = new GUIDrawer(_wg);
        }

        public void Dispose()
        {
            _gd.Dispose();
            _wg.Dispose();
        }

        public static bool FlatLineCaps;

        public IPen CreatePen(Color color, int penWidth, DashStyle dashStyle)
        {
            return _gd.CreatePen(color, penWidth, dashStyle, FlatLineCaps);
        }

        public void DrawString(string text, Font font, Color foreGround, Rectangle area, StringDrawingProperties stringDrawingProperties)
        {
            text = GetTextAccordingToCharSet(text, font);
            _gd.DrawString(text, font, foreGround, area, stringDrawingProperties);
        }

        static string GetTextAccordingToCharSet(string originalText, Font font)
        {
            if (font.GdiCharSet == 255 && font.Name != font.OriginalFontName)
            {
                return new string(System.Text.Encoding.GetEncoding(862).GetChars(System.Text.Encoding.GetEncoding(1255).GetBytes(originalText.ToCharArray())));
            }
            return originalText;
        }

        public static Size MeasureString(string text, System.Drawing.Graphics graphics, Font font, int width, StringDrawingProperties stringDrawingProperties)
        {
            text = GetTextAccordingToCharSet(text, font);
            using (var wg = UI.GDI.Graphics.FromGraphics(graphics))
            {
                using (var gd = new GUIDrawer(wg))
                {
                    var result = gd.MeasureString(text, font, width * wg.DeviceContext.DpiX / 96, stringDrawingProperties);
                    return new Size(result.Width * 96 / wg.DeviceContext.DpiX, result.Height * 96 / wg.DeviceContext.DpiY + 1);
                }
            }
        }

        public void DrawImage(Image image, Rectangle sourceRectangle, Rectangle targetRectangle)
        {
            _gd.Dispose();
            _gd = null;
            _wg.Dispose();
            var oldPageUnit = _g.PageUnit;
            _g.PageUnit = GraphicsUnit.Inch;
            try
            {
                lock (image)
                {
                    var i = image;
                    if (!_screenDpiIs96 && ((image.Flags & (int)System.Drawing.Imaging.ImageFlags.HasRealDpi) == 0))
                        i = new Bitmap(i);
                    try
                    {
                        _g.DrawImage(i, new RectangleF(targetRectangle.X / _g.DpiX,
                                                           targetRectangle.Y / _g.DpiY,
                                                           targetRectangle.Width / _g.DpiX,
                                                           targetRectangle.Height / _g.DpiY), sourceRectangle,
                                     GraphicsUnit.Pixel);
                    }
                    finally
                    {
                        if (i != image) i.Dispose();
                    }
                }
            }
            catch
            {
            }
            finally
            {
                _g.PageUnit = oldPageUnit;
                _wg = Graphics.FromGraphics(_g);
                _gd = new GUIDrawer(_wg);
            }
        }

        static bool _screenDpiIs96 = true;
        static PageDrawerClass()
        {
            using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero))
                _screenDpiIs96 = g.DpiX == 96;
        }

        public IBrush CreateBrush(Color color)
        {
            return _gd.CreateBrush(color);
        }

        public void DrawRTFString(string rtf, Rectangle rectangle, Font font, Color color, Color backColor, bool rightToLeft, HorizontalAlignment alignment, bool useVersion41)
        {
            _gd.DrawRTFString(rtf, rectangle, font, color, backColor, rightToLeft, alignment, useVersion41);
        }

        public int GetAverageCharWidth(Font font)
        {
            return _gd.GetAverageCharWidth(font);
        }

        public static Size MeasureRTFString(string rtf, System.Drawing.Graphics graphics, Font font, int width, bool rightToLeft, bool useVersion41)
        {
            using (var x = new RTFDrawer())
                return x.Measure(rtf, graphics, font, width, rightToLeft, HorizontalAlignment.Left, useVersion41);
        }
    }
}