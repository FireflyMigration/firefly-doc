using System;
using System.Windows.Forms;
using System.Drawing;
using System.Runtime.InteropServices;
using Firefly.Box.UI.GDI;
using Font = System.Drawing.Font;
using Graphics = System.Drawing.Graphics;

class RTFDrawer : IDisposable
{
    public void Dispose()
    {
        _richTextBox.Dispose();
    }

    RichTextBoxV5 _richTextBox;
    public RTFDrawer()
    {
        _richTextBox = new RichTextBoxV5();
    }

    void MeasureOrDraw(string rtfData, DeviceContext deviceContext, Rectangle area, Font font, Color color, Color backColor, bool rightToLeft, HorizontalAlignment alignment, bool useVersion41, bool measureOnly, Action<Func<int, int>> measurer)
    {
        _richTextBox.UseVersion41 = useVersion41;
        _richTextBox.Font = font;
        _richTextBox.ForeColor = color;
        _richTextBox.BackColor = backColor;
        _richTextBox.RightToLeft = rightToLeft ? RightToLeft.Yes : RightToLeft.No;
        _richTextBox.SelectionAlignment = alignment;
        if (rtfData.StartsWith("{\\rtf"))
            _richTextBox.Rtf = rtfData;
        else
            _richTextBox.Text = rtfData;

        _richTextBox.ScrollBars = RichTextBoxScrollBars.None;
        _richTextBox.Multiline = true;
        _richTextBox.WordWrap = true;

        STRUCT_CHARRANGE cr;
        cr.cpMin = 0;
        cr.cpMax = -1;

        var dpiX = deviceContext.DpiX;
        var dpiY = deviceContext.DpiY;

        deviceContext.DrawWithDeviceResolution(area,
            () =>
            {
                STRUCT_RECT rc;
                rc.top = (int)(area.Top * (1440f / dpiY));
                rc.bottom = (int)(area.Bottom * (1440f / dpiY));
                rc.left = (int)(area.Left * (1440f / dpiX));
                rc.right = (int)(area.Right * (1440f / dpiX));

                STRUCT_RECT rcPage;
                rcPage.top = rc.top;
                rcPage.bottom = rc.bottom;
                rcPage.left = rc.left;
                rcPage.right = rc.right;

                STRUCT_FORMATRANGE fr;
                fr.chrg = cr;
                fr.hdc = deviceContext.Hdc;
                fr.hdcTarget = deviceContext.Hdc;
                fr.rc = rc;
                fr.rcPage = rcPage;

                var lParam = Marshal.AllocCoTaskMem(Marshal.SizeOf(fr));

                measurer(
                    height =>
                    {
                        fr.rcPage.bottom = fr.rc.bottom = (int)((area.Top + height) * (1440f / dpiY));
                        Marshal.StructureToPtr(fr, lParam, false);
                        return SendMessage(_richTextBox.Handle, EM_FORMATRANGE, 0, lParam);
                    });
                Marshal.FreeCoTaskMem(lParam);

                if (!measureOnly)
                {
                    lParam = Marshal.AllocCoTaskMem(Marshal.SizeOf(rc));
                    Marshal.StructureToPtr(rc, lParam, false);
                    SendMessage(_richTextBox.Handle, EM_DISPLAYBAND, 0, lParam);
                    Marshal.FreeCoTaskMem(lParam);
                }
            });
    }

    public void Draw(string rtfData, DeviceContext deviceContext, Rectangle area, Font font, Color color, Color backColor, bool rightToLeft, HorizontalAlignment alignment, bool useVersion41)
    {
        MeasureOrDraw(rtfData, deviceContext, area, font, color, backColor, rightToLeft, alignment, useVersion41, false, measure => measure(area.Height));
    }
    [StructLayout(LayoutKind.Sequential)]
    struct STRUCT_RECT
    {
        public Int32 left;
        public Int32 top;
        public Int32 right;
        public Int32 bottom;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct STRUCT_CHARRANGE
    {
        public Int32 cpMin;
        public Int32 cpMax;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct STRUCT_FORMATRANGE
    {
        public IntPtr hdc;
        public IntPtr hdcTarget;
        public STRUCT_RECT rc;
        public STRUCT_RECT rcPage;
        public STRUCT_CHARRANGE chrg;
    }

    [DllImport("user32.dll")]
    static extern Int32 SendMessage(IntPtr hWnd, Int32 msg, Int32 wParam, IntPtr lParam);

    const Int32 EM_FORMATRANGE = 0x400 + 57;
    const Int32 EM_DISPLAYBAND = 0x400 + 51;

    public Size Measure(string rtf, Graphics graphics, Font font, int width, bool rightToLeft, HorizontalAlignment alignment, bool useVersion41)
    {
        using (var g = Firefly.Box.UI.GDI.Graphics.FromGraphics(graphics))
            return Measure(rtf, g.DeviceContext, font, width, rightToLeft, alignment, useVersion41);
    }

    static int _screenDpiX;
    public Size Measure(string rtf, DeviceContext dc, Font font, int width, bool rightToLeft, HorizontalAlignment alignment, bool useVersion41)
    {
        var result = Size.Empty;

        if (_screenDpiX == 0)
        {
            using (var g = _richTextBox.CreateGraphics())
                _screenDpiX = (int)g.DpiX;
        }
        MeasureOrDraw(rtf, dc, new Rectangle(0, 0, width * dc.DpiX / 96, 0), font, Color.Black, Color.Transparent, rightToLeft, alignment, useVersion41, true,
            measure =>
            {
                var textLength = _richTextBox.TextLength;
                if (textLength == 0) return;

                var height = 0;
                ContentsResizedEventHandler contentsResized =
                    (sender, args) =>
                    {
                        height = args.NewRectangle.Height;
                    };
                _richTextBox.Width = 0;
                _richTextBox.ContentsResized += contentsResized;
                try
                {
                    _richTextBox.Width = width;
                }
                finally
                {
                    _richTextBox.ContentsResized -= contentsResized;
                }

                if (_screenDpiX == 96 && height > 0)
                {
                    result = new Size(width, height);
                    return;
                }

                var fontHeight = font.Height;

                if (height == 0)
                    height = Math.Max(_richTextBox.GetLineFromCharIndex(textLength - 1) + 1, 1) * fontHeight;

                var heightWhichIsBigEnough = int.MaxValue;
                var heightWhichIsNotBigEnough = 0;
                while (true)
                {
                    var lastCharIndexThatFitsOneBased = measure(height * dc.DpiY / 96);
                    if (lastCharIndexThatFitsOneBased >= textLength)
                        heightWhichIsBigEnough = height;
                    else
                        heightWhichIsNotBigEnough = height;
                    if (heightWhichIsBigEnough - heightWhichIsNotBigEnough < 3)
                    {
                        result = new Size(width, (heightWhichIsNotBigEnough == 0 ? (int)(fontHeight * 0.75) : (heightWhichIsBigEnough + heightWhichIsNotBigEnough) / 2));
                        return;
                    }
                    if (heightWhichIsBigEnough == int.MaxValue)
                        height = (int)(height * 1.5);
                    else if (heightWhichIsNotBigEnough == 0)
                        height = (int)(height * 0.8);
                    else
                        height = (int)((heightWhichIsBigEnough + heightWhichIsNotBigEnough) / 2);
                }
            });
        return result;
    }
}