using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;

namespace Firefly.Box.UI.GDI
{
    internal enum TextPaddingOptions
    {
        GlyphOverhangPadding,
        NoPadding,
        LeftAndRightPadding
    }
    [Flags]
    internal enum IntTextFormatFlags
    {
        Bottom = 8,
        CalculateRectangle = 0x400,
        Default = 0,
        EndEllipsis = 0x8000,
        ExpandTabs = 0x40,
        ExternalLeading = 0x200,
        HidePrefix = 0x100000,
        HorizontalCenter = 1,
        Internal = 0x1000,
        Left = 0,
        ModifyString = 0x10000,
        NoClipping = 0x100,
        NoFullWidthCharacterBreak = 0x80000,
        NoPrefix = 0x800,
        PathEllipsis = 0x4000,
        PrefixOnly = 0x200000,
        Right = 2,
        RightToLeft = 0x20000,
        SingleLine = 0x20,
        TabStop = 0x80,
        TextBoxControl = 0x2000,
        Top = 0,
        VerticalCenter = 4,
        WordBreak = 0x10,
        WordEllipsis = 0x40000
    }

    [Flags]
    internal enum ApplyGraphicsProperties
    {
        None,
        Clipping,
        TranslateTransform,
        All
    }

    internal sealed class Graphics : MarshalByRefObject, IDisposable
    {
        DeviceContext dc;
        bool disposeDc;
        public const int GdiUnsupportedFlagMask = -16777216;
        System.Drawing.Graphics graphics;
        public static readonly System.Drawing.Size MaxSize = new System.Drawing.Size(0x7fffffff, 0x7fffffff);
        TextPaddingOptions paddingFlags;

        Graphics(DeviceContext dc)
        {
            this.dc = dc;
            this.dc.SaveHdc();
        }

        static Rectangle AdjustForVerticalAlignment(HandleRef hdc, string text, Rectangle bounds, IntTextFormatFlags flags, IntUnsafeNativeMethods.DRAWTEXTPARAMS dtparams)
        {
            if (((((flags & IntTextFormatFlags.Bottom) == IntTextFormatFlags.Default) && ((flags & IntTextFormatFlags.VerticalCenter) == IntTextFormatFlags.Default)) || ((flags & IntTextFormatFlags.SingleLine) != IntTextFormatFlags.Default)) || ((flags & IntTextFormatFlags.CalculateRectangle) != IntTextFormatFlags.Default))
            {
                return bounds;
            }
            var lpRect = new IntUnsafeNativeMethods.RECT(bounds);
            flags |= IntTextFormatFlags.CalculateRectangle;
            int num = IntUnsafeNativeMethods.DrawTextEx(hdc, text, ref lpRect, (int)flags, dtparams);
            if (num > bounds.Height)
            {
                return bounds;
            }
            Rectangle rectangle = bounds;
            if ((flags & IntTextFormatFlags.VerticalCenter) != IntTextFormatFlags.Default)
            {
                rectangle.Y = (rectangle.Top + (rectangle.Height / 2)) - (num / 2);
                return rectangle;
            }
            rectangle.Y = rectangle.Bottom - num;
            return rectangle;
        }

        public static Graphics CreateMeasurementWindowsGraphics()
        {
            var graphics = new Graphics(DeviceContext.FromCompatibleDC(IntPtr.Zero));
            graphics.disposeDc = true;
            return graphics;
        }

        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        internal void Dispose(bool disposing)
        {
            if (this.dc != null)
            {
                try
                {
                    this.dc.DisposeFont(disposing);
                    this.dc.RestoreHdc();
                    if (this.disposeDc)
                    {
                        this.dc.Dispose(disposing);
                    }
                    if (this.graphics != null)
                    {
                        this.graphics.ReleaseHdcInternal(this.dc.Hdc);
                        this.graphics = null;
                    }
                }
                catch (Exception ex)
                {
                    if ((ex is SecurityException) || (ex is NullReferenceException) || (ex is StackOverflowException) || (ex is OutOfMemoryException) || (ex is ThreadAbortException) || (ex is ExecutionEngineException) || (ex is IndexOutOfRangeException) || (ex is AccessViolationException))
                    {
                        throw;
                    }
                }
                finally
                {
                    this.dc = null;
                }
            }
        }

        public void DrawAndFillEllipse(Pen pen, Brush brush, Rectangle bounds)
        {
            var hdc = new HandleRef(this.dc, this.dc.Hdc);
            if (pen != null)
            {
                IntUnsafeNativeMethods.SelectObject(hdc, new HandleRef(pen, pen.HPen));
            }
            if (brush != null)
            {
                IntUnsafeNativeMethods.SelectObject(hdc, new HandleRef(brush, brush.HBrush));
            }
            IntUnsafeNativeMethods.Ellipse(hdc, bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
        }

        public void DrawEllipticalArc(Pen pen, Rectangle rect, Point start, Point end)
        {
            var hdc = new HandleRef(this.dc, this.dc.Hdc);
            if (pen != null)
            {
                IntUnsafeNativeMethods.SelectObject(hdc, new HandleRef(pen, pen.HPen));
            }
            IntUnsafeNativeMethods.Arc(hdc, rect.Left, rect.Top, rect.Right, rect.Bottom, start.X, start.Y, end.X, end.Y);
        }

        public void DrawLine(Pen pen, Point p1, Point p2)
        {
            this.DrawLine(pen, p1.X, p1.Y, p2.X, p2.Y);
        }

        public void DrawLine(Pen pen, int x1, int y1, int x2, int y2)
        {
            var hdc = new HandleRef(this.dc, this.dc.Hdc);
            var rasterOperation = this.dc.BinaryRasterOperation;
            var newMode = this.dc.BackgroundMode;
            if (rasterOperation != DeviceContextBinaryRasterOperationFlags.CopyPen)
            {
                rasterOperation = this.dc.SetRasterOperation(DeviceContextBinaryRasterOperationFlags.CopyPen);
            }
            if (newMode != DeviceContextBackgroundMode.Transparent)
            {
                newMode = this.dc.SetBackgroundMode(DeviceContextBackgroundMode.Transparent);
            }
            if (pen != null)
            {
                this.dc.SelectObject(pen.HPen, GdiObjectType.Pen);
            }
            var pt = new IntUnsafeNativeMethods.POINT();
            IntUnsafeNativeMethods.MoveToEx(hdc, x1, y1, pt);
            IntUnsafeNativeMethods.LineTo(hdc, x2, y2);
            if (newMode != DeviceContextBackgroundMode.Transparent)
            {
                this.dc.SetBackgroundMode(newMode);
            }
            if (rasterOperation != DeviceContextBinaryRasterOperationFlags.CopyPen)
            {
                this.dc.SetRasterOperation(rasterOperation);
            }
            IntUnsafeNativeMethods.MoveToEx(hdc, pt.x, pt.y, null);
        }

        public void DrawRectangle(Pen pen, int x, int y, int width, int height)
        {
            var hdc = new HandleRef(this.dc, this.dc.Hdc);
            if (pen != null)
            {
                this.dc.SelectObject(pen.HPen, GdiObjectType.Pen);
            }
            var rasterOperation = this.dc.BinaryRasterOperation;
            if (rasterOperation != DeviceContextBinaryRasterOperationFlags.CopyPen)
            {
                rasterOperation = this.dc.SetRasterOperation(DeviceContextBinaryRasterOperationFlags.CopyPen);
            }
            IntUnsafeNativeMethods.SelectObject(hdc, new HandleRef(null, IntUnsafeNativeMethods.GetStockObject(5)));
            IntUnsafeNativeMethods.Rectangle(hdc, x, y, x + width, y + height);
            if (rasterOperation != DeviceContextBinaryRasterOperationFlags.CopyPen)
            {
                this.dc.SetRasterOperation(rasterOperation);
            }
        }

        public void DrawAndFillRoundRectangle(Pen pen, Brush brush, int x, int y, int width, int height, int ellipseWidth, int ellipseHeight)
        {
            var hdc = new HandleRef(this.dc, this.dc.Hdc);
            if (pen != null)
                this.dc.SelectObject(pen.HPen, GdiObjectType.Pen);
            var rasterOperation = this.dc.BinaryRasterOperation;
            if (rasterOperation != DeviceContextBinaryRasterOperationFlags.CopyPen)
                rasterOperation = this.dc.SetRasterOperation(DeviceContextBinaryRasterOperationFlags.CopyPen);
            if (brush != null)
                IntUnsafeNativeMethods.SelectObject(hdc, new HandleRef(brush, brush.HBrush)); 
            else
                IntUnsafeNativeMethods.SelectObject(hdc, new HandleRef(null, IntUnsafeNativeMethods.GetStockObject(5)));
            
            IntUnsafeNativeMethods.RoundRect(hdc, x, y, x + width, y + height, ellipseWidth, ellipseHeight);
            if (rasterOperation != DeviceContextBinaryRasterOperationFlags.CopyPen)
                this.dc.SetRasterOperation(rasterOperation);
        }

        void PrepareToDrawText(Font font, Color foreColor)
        {
            if (!_textAlignmentSet)
            {
                if (this.dc.TextAlignment != DeviceContextTextAlignment.Top)
                {
                    this.dc.SetTextAlignment(DeviceContextTextAlignment.Top);
                }
            }
            if (!foreColor.IsEmpty && (_lastTextColor == Color.Empty || (foreColor != _lastTextColor && _lastTextColor.ToArgb() != foreColor.ToArgb())))
            {
                this.dc.SetTextColor(foreColor);
                _lastTextColor = foreColor;
            }
            if (!_textAlignmentSet || _oldMode != DeviceContextBackgroundMode.Transparent)
            {
                this.dc.SetBackgroundMode(DeviceContextBackgroundMode.Transparent);
                _oldMode = DeviceContextBackgroundMode.Transparent;
            }
            _textAlignmentSet = true;
            this.dc.SelectFont(font);
        }

        public void DrawText(string text, Font font, Rectangle bounds, Color foreColor, IntTextFormatFlags flags)
        {
            if (String.IsNullOrEmpty(text) || (IsTransperantOrEmpty(foreColor))) return;

            var hdc = new HandleRef(this.dc, this.dc.Hdc);

            PrepareToDrawText(font, foreColor);

            var dtparams = font.GetTextMargins(TextPadding);
            bounds = AdjustForVerticalAlignment(hdc, text, bounds, flags, dtparams);
            if (bounds.Width == MaxSize.Width)
            {
                bounds.Width -= bounds.X;
            }
            if (bounds.Height == MaxSize.Height)
            {
                bounds.Height -= bounds.Y;
            }
            var lpRect = new IntUnsafeNativeMethods.RECT(bounds);
            IntUnsafeNativeMethods.DrawTextEx(hdc, text, ref lpRect, (int)flags, dtparams);
        }

        public void DrawRotatedText(string text, Font font, Color foreColor, Point location, Rectangle bounds)
        {
            if (String.IsNullOrEmpty(text) || (IsTransperantOrEmpty(foreColor))) return;

            var hdc = new HandleRef(this.dc, this.dc.Hdc);

            PrepareToDrawText(font, foreColor);

            if (bounds.Width == MaxSize.Width)
            {
                bounds.Width -= bounds.X;
            }
            if (bounds.Height == MaxSize.Height)
            {
                bounds.Height -= bounds.Y;
            }
            var lpRect = new IntUnsafeNativeMethods.RECT(bounds);
            IntUnsafeNativeMethods.ExtTextOut(hdc, location.X, location.Y, 4 /* ETO_CLIPPED */, text, ref lpRect);
        }


        static int _transperantCodeArgb = Color.Transparent.ToArgb();
        public static bool IsTransperantOrEmpty(Color a)
        {
            return a.IsEmpty || _transperantCodeArgb == a.ToArgb();
        }


        Color _lastTextColor = Color.Empty;

        bool _textAlignmentSet = false;
        DeviceContextBackgroundMode _oldMode;

        public void FillRectangle(Brush brush, Rectangle rect)
        {
            if (IsTransperantOrEmpty(brush.Color)) return;
            var hDC = new HandleRef(this.dc, this.dc.Hdc);
            var handle = brush.HBrush;
            var rect1 = new IntUnsafeNativeMethods.RECT(rect);
            IntUnsafeNativeMethods.FillRect(hDC, ref rect1, new HandleRef(brush, handle));
        }

        ~Graphics()
        {
            this.Dispose(false);
        }

        public static Graphics FromGraphics(System.Drawing.Graphics g)
        {
            int dpiX = (int)g.DpiX, dpiY = (int)g.DpiY;
            Region wr = null;
            float[] elements = null;
            System.Drawing.Region region = null;
            Matrix matrix = null;

            object[] objArray = g.GetContextInfo() as object[];
            if ((objArray != null) && (objArray.Length == 2))
            {
                region = objArray[0] as System.Drawing.Region;
                matrix = objArray[1] as Matrix;
            }
            if (matrix != null)
            {
                elements = matrix.Elements;
                matrix.Dispose();
            }
            if (region != null)
            {
                if (!region.IsInfinite(g))
                    wr = Region.FromRegion(region, g);
                region.Dispose();
            }
            var dc = DeviceContext.FromHdc(g.GetHdc());
            dc.SetResolution(dpiX, dpiY);
            var graphics = new Graphics(dc);
            
            graphics.disposeDc = true;
            graphics.graphics = g;
            if (wr != null)
            {
                using (Region region3 = wr)
                {
                    graphics.DeviceContext.IntersectClip(wr);
                }
            }
            if (elements != null)
            {
                graphics.DeviceContext.TranslateTransform((int)elements[4], (int)elements[5]);
            }
            return graphics;
        }

        public IntUnsafeNativeMethods.TEXTMETRIC GetTextMetrics()
        {
            var lptm = new IntUnsafeNativeMethods.TEXTMETRIC();
            var hDC = new HandleRef(this.dc, this.dc.Hdc);
            bool flag = this.dc.MapMode != DeviceContextMapMode.Text;
            if (flag)
            {
                this.dc.SaveHdc();
            }
            try
            {
                if (flag)
                {
                    DeviceContextMapMode mode = this.dc.SetMapMode(DeviceContextMapMode.Text);
                }
                IntUnsafeNativeMethods.GetTextMetrics(hDC, ref lptm);
            }
            finally
            {
                if (flag)
                {
                    this.dc.RestoreHdc();
                }
            }
            return lptm;
        }

        public Size MeasureText(string text, Font font, Size proposedSize, IntTextFormatFlags flags)
        {
            if (String.IsNullOrEmpty(text))
            {
                return Size.Empty;
            }
            IntUnsafeNativeMethods.DRAWTEXTPARAMS lpDTParams = null;
            if (MeasurementDCInfo.IsMeasurementDC(this.DeviceContext))
            {
                lpDTParams = MeasurementDCInfo.GetTextMargins(this, font);
            }
            if (lpDTParams == null)
            {
                lpDTParams = font.GetTextMargins(TextPadding);
            }
            int num = (1 + lpDTParams.iLeftMargin) + lpDTParams.iRightMargin;
            if (proposedSize.Width <= num)
            {
                proposedSize.Width = num;
            }
            if (proposedSize.Height <= 0)
            {
                proposedSize.Height = 1;
            }
            IntUnsafeNativeMethods.RECT lpRect = IntUnsafeNativeMethods.RECT.FromXYWH(0, 0, proposedSize.Width, proposedSize.Height);
            HandleRef hDC = new HandleRef(null, this.dc.Hdc);
            if (font != null)
            {
                this.dc.SelectFont(font);
            }
            if ((proposedSize.Height >= MaxSize.Height) && ((flags & IntTextFormatFlags.SingleLine) != IntTextFormatFlags.Default))
            {
                flags &= ~(IntTextFormatFlags.Bottom | IntTextFormatFlags.VerticalCenter);
            }
            if (proposedSize.Width == MaxSize.Width)
            {
                flags &= ~IntTextFormatFlags.WordBreak;
            }
            flags |= IntTextFormatFlags.CalculateRectangle;
            IntUnsafeNativeMethods.DrawTextEx(hDC, text, ref lpRect, (int)flags, lpDTParams);
            return lpRect.Size;
        }

        public DeviceContext DeviceContext
        {
            get
            {
                return this.dc;
            }
        }

        public TextPaddingOptions TextPadding
        {
            get
            {
                return this.paddingFlags;
            }
            set
            {
                if (this.paddingFlags != value)
                {
                    this.paddingFlags = value;
                }
            }
        }

        public void FillPolygon(Brush brush, Point[] pointFS)
        {
            if (pointFS.Length == 0) return;
            if (IsTransperantOrEmpty(brush.Color)) return;


            HandleRef hdc = new HandleRef(this.dc, this.dc.Hdc);
            if (brush != null)
            {
                IntUnsafeNativeMethods.SelectObject(hdc, new HandleRef(brush, brush.HBrush));
            }
            IntUnsafeNativeMethods.BeginPath(hdc);
            IntUnsafeNativeMethods.MoveToEx(hdc, (int)pointFS[0].X, (int)pointFS[0].Y, null);
            for (int i = 1; i < pointFS.Length; i++)
            {
                IntUnsafeNativeMethods.LineTo(hdc, (int)pointFS[i].X, (int)pointFS[i].Y);
            }
            IntUnsafeNativeMethods.EndPath(hdc);
            IntUnsafeNativeMethods.FillPath(hdc);
        }

        public void Invert(Rectangle rectangle)
        {
            HandleRef hDC = new HandleRef(this.dc, this.dc.Hdc);
            IntUnsafeNativeMethods.BitBlt(hDC, rectangle.X, rectangle.Y,
                rectangle.Width, rectangle.Height, new HandleRef(null, IntPtr.Zero), 0, 0, 0x550009 /* DSTINVERT */);
        }

        public void ResetAfterUnknownPainting()
        {
            _lastTextColor = Color.Empty;
            dc.ResetAfterUnknownPainting();
        }

        [ThreadStatic]
        static Graphics measurementGraphics;

        public static Graphics GetCurrentMeasurementGraphics()
        {
            return measurementGraphics;
        }

        public static Graphics MeasurementGraphics
        {
            get
            {
                if ((measurementGraphics == null) || (measurementGraphics.DeviceContext == null))
                {
                    measurementGraphics = CreateMeasurementWindowsGraphics();
                }
                return measurementGraphics;
            }
        }

    }
}
