using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;

namespace Firefly.Box.UI.GDI
{
    [SuppressUnmanagedCodeSecurity]
    internal static class IntUnsafeNativeMethods
    {
        public static bool Arc(HandleRef hDC, int nLeftRect, int nTopRect, int nRightRect, int nBottomRect, int nXStartArc, int nYStartArc, int nXEndArc, int nYEndArc)
        {
            return IntArc(hDC, nLeftRect, nTopRect, nRightRect, nBottomRect, nXStartArc, nYStartArc, nXEndArc, nYEndArc);
        }

        public static bool BeginPath(HandleRef hDC)
        {
            return IntBeginPath(hDC);
        }

        public static IntUnsafeNativeMethods.RegionFlags CombineRgn(HandleRef hRgnDest, HandleRef hRgnSrc1, HandleRef hRgnSrc2, RegionCombineMode combineMode)
        {
            if (((hRgnDest.Wrapper != null) && (hRgnSrc1.Wrapper != null)) && (hRgnSrc2.Wrapper != null))
            {
                return IntCombineRgn(hRgnDest, hRgnSrc1, hRgnSrc2, combineMode);
            }
            return IntUnsafeNativeMethods.RegionFlags.ERROR;
        }

        public static IntPtr CreateCompatibleDC(HandleRef hDC)
        {
            return HandleCollector.Add(IntCreateCompatibleDC(hDC), IntUnsafeNativeMethods.CommonHandles.GDI);
        }

        public static IntPtr CreateDC(string lpszDriverName, string lpszDeviceName, string lpszOutput, HandleRef lpInitData)
        {
            return HandleCollector.Add(IntCreateDC(lpszDriverName, lpszDeviceName, lpszOutput, lpInitData), IntUnsafeNativeMethods.CommonHandles.HDC);
        }

        public static IntPtr CreateFontIndirect(object lf)
        {
            return HandleCollector.Add(IntCreateFontIndirect(lf), IntUnsafeNativeMethods.CommonHandles.GDI);
        }

        public static IntPtr CreateIC(string lpszDriverName, string lpszDeviceName, string lpszOutput, HandleRef lpInitData)
        {
            return HandleCollector.Add(IntCreateIC(lpszDriverName, lpszDeviceName, lpszOutput, lpInitData), IntUnsafeNativeMethods.CommonHandles.HDC);
        }

        public static bool DeleteDC(HandleRef hDC)
        {
            HandleCollector.Remove((IntPtr)hDC, IntUnsafeNativeMethods.CommonHandles.GDI);
            return IntDeleteDC(hDC);
        }

        public static bool DeleteHDC(HandleRef hDC)
        {
            HandleCollector.Remove((IntPtr)hDC, IntUnsafeNativeMethods.CommonHandles.HDC);
            return IntDeleteDC(hDC);
        }

        public static bool DeleteObject(HandleRef hObject)
        {
            HandleCollector.Remove((IntPtr)hObject, IntUnsafeNativeMethods.CommonHandles.GDI);
            return IntDeleteObject(hObject);
        }

        public static int DrawTextEx(HandleRef hDC, string text, ref IntUnsafeNativeMethods.RECT lpRect, int nFormat, [In, Out] IntUnsafeNativeMethods.DRAWTEXTPARAMS lpDTParams)
        {
            if (Marshal.SystemDefaultCharSize == 1)
            {
                lpRect.top = Math.Min((int) 0x7fff, (int) lpRect.top);
                lpRect.left = Math.Min((int) 0x7fff, (int) lpRect.left);
                lpRect.right = Math.Min((int) 0x7fff, (int) lpRect.right);
                lpRect.bottom = Math.Min((int) 0x7fff, (int) lpRect.bottom);
                int num2 = WideCharToMultiByte(0, 0, text, text.Length, null, 0, IntPtr.Zero, IntPtr.Zero);
                byte[] pOutBytes = new byte[num2];
                WideCharToMultiByte(0, 0, text, text.Length, pOutBytes, pOutBytes.Length, IntPtr.Zero, IntPtr.Zero);
                num2 = Math.Min(num2, 0x2000);
                return DrawTextExA(hDC, pOutBytes, num2, ref lpRect, nFormat, lpDTParams);
            }
            return DrawTextExW(hDC, text, text.Length, ref lpRect, nFormat, lpDTParams);
        }

        [DllImport("user32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        public static extern int DrawTextExA(HandleRef hDC, byte[] lpszString, int byteCount, ref IntUnsafeNativeMethods.RECT lpRect, int nFormat, [In, Out] IntUnsafeNativeMethods.DRAWTEXTPARAMS lpDTParams);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern int DrawTextExW(HandleRef hDC, string lpszString, int nCount, ref IntUnsafeNativeMethods.RECT lpRect, int nFormat, [In, Out] IntUnsafeNativeMethods.DRAWTEXTPARAMS lpDTParams);

        public static int ExtTextOut(HandleRef hDC, int x, int y, uint options, string text, ref IntUnsafeNativeMethods.RECT lpRect)
        {
            if (Marshal.SystemDefaultCharSize == 1)
            {
                lpRect.top = Math.Min((int)0x7fff, (int)lpRect.top);
                lpRect.left = Math.Min((int)0x7fff, (int)lpRect.left);
                lpRect.right = Math.Min((int)0x7fff, (int)lpRect.right);
                lpRect.bottom = Math.Min((int)0x7fff, (int)lpRect.bottom);
                int num2 = WideCharToMultiByte(0, 0, text, text.Length, null, 0, IntPtr.Zero, IntPtr.Zero);
                byte[] pOutBytes = new byte[num2];
                WideCharToMultiByte(0, 0, text, text.Length, pOutBytes, pOutBytes.Length, IntPtr.Zero, IntPtr.Zero);
                num2 = Math.Min(num2, 0x2000);
                return ExtTextOutA(hDC, x, y, options, ref lpRect, pOutBytes, num2, IntPtr.Zero);
            }
            return ExtTextOutW(hDC, x, y, options, ref lpRect, text, text.Length, IntPtr.Zero);
        }

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode, EntryPoint = "ExtTextOutW")]
        static extern int ExtTextOutW(HandleRef hdc, int X, int Y, uint fuOptions, [In] ref RECT lprc, string lpString, int cbCount, [In] IntPtr lpDx);

        [DllImport("gdi32.dll", CharSet = CharSet.Ansi, EntryPoint = "ExtTextOutA")]
        static extern int ExtTextOutA(HandleRef hdc, int X, int Y, uint fuOptions, [In] ref RECT lprc, byte[] lpString, int cbCount, [In] IntPtr lpDx);

        public static bool Ellipse(HandleRef hDc, int x1, int y1, int x2, int y2)
        {
            return IntEllipse(hDc, x1, y1, x2, y2);
        }

        public static bool EndPath(HandleRef hDC)
        {
            return IntEndPath(hDC);
        }

        public static bool FillRect(HandleRef hDC, [In] ref IntUnsafeNativeMethods.RECT rect, HandleRef hbrush)
        {
            return IntFillRect(hDC, ref rect, hbrush);
        }

        public static int GetBkMode(HandleRef hDC)
        {
            return IntGetBkMode(hDC);
        }

        public static int GetClipRgn(HandleRef hDC, HandleRef hRgn)
        {
            return IntGetClipRgn(hDC, hRgn);
        }

        public static IntPtr GetCurrentObject(HandleRef hDC, int uObjectType)
        {
            return IntGetCurrentObject(hDC, uObjectType);
        }

        public static IntPtr GetDC(HandleRef hWnd)
        {
            return HandleCollector.Add(IntGetDC(hWnd), IntUnsafeNativeMethods.CommonHandles.HDC);
        }

        [DllImport("gdi32.dll", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern int GetDeviceCaps(HandleRef hDC, int nIndex);
        public static int GetMapMode(HandleRef hDC)
        {
            return IntGetMapMode(hDC);
        }

        public static int GetObject(HandleRef hFont, IntUnsafeNativeMethods.LOGFONT lp)
        {
            return IntGetObject(hFont, Marshal.SizeOf(typeof(IntUnsafeNativeMethods.LOGFONT)), lp);
        }

        public static IntUnsafeNativeMethods.RegionFlags GetRgnBox(HandleRef hRgn, [In, Out] ref IntUnsafeNativeMethods.RECT clipRect)
        {
            return IntGetRgnBox(hRgn, ref clipRect);
        }

        [DllImport("gdi32.dll", SetLastError = true, ExactSpelling = true)]
        public static extern int GetROP2(HandleRef hdc);
        public static IntPtr GetStockObject(int nIndex)
        {
            return IntGetStockObject(nIndex);
        }

        [DllImport("gdi32.dll", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern int GetTextAlign(HandleRef hdc);
        [DllImport("gdi32.dll", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern int GetTextColor(HandleRef hDC);

        public static int GetTextMetrics(HandleRef hDC, ref IntUnsafeNativeMethods.TEXTMETRIC lptm)
        {
            if (Marshal.SystemDefaultCharSize == 1)
            {
                var textmetrica = new IntUnsafeNativeMethods.TEXTMETRICA();
                int textMetricsA = GetTextMetricsA(hDC, ref textmetrica);
                lptm.tmHeight = textmetrica.tmHeight;
                lptm.tmAscent = textmetrica.tmAscent;
                lptm.tmDescent = textmetrica.tmDescent;
                lptm.tmInternalLeading = textmetrica.tmInternalLeading;
                lptm.tmExternalLeading = textmetrica.tmExternalLeading;
                lptm.tmAveCharWidth = textmetrica.tmAveCharWidth;
                lptm.tmMaxCharWidth = textmetrica.tmMaxCharWidth;
                lptm.tmWeight = textmetrica.tmWeight;
                lptm.tmOverhang = textmetrica.tmOverhang;
                lptm.tmDigitizedAspectX = textmetrica.tmDigitizedAspectX;
                lptm.tmDigitizedAspectY = textmetrica.tmDigitizedAspectY;
                lptm.tmFirstChar = (char)textmetrica.tmFirstChar;
                lptm.tmLastChar = (char)textmetrica.tmLastChar;
                lptm.tmDefaultChar = (char)textmetrica.tmDefaultChar;
                lptm.tmBreakChar = (char)textmetrica.tmBreakChar;
                lptm.tmItalic = textmetrica.tmItalic;
                lptm.tmUnderlined = textmetrica.tmUnderlined;
                lptm.tmStruckOut = textmetrica.tmStruckOut;
                lptm.tmPitchAndFamily = textmetrica.tmPitchAndFamily;
                lptm.tmCharSet = textmetrica.tmCharSet;
                return textMetricsA;
            }
            return GetTextMetricsW(hDC, ref lptm);
        }

        [DllImport("gdi32.dll", CharSet = CharSet.Ansi, SetLastError = true, ExactSpelling = true)]
        public static extern int GetTextMetricsA(HandleRef hDC, [In, Out] ref IntUnsafeNativeMethods.TEXTMETRICA lptm);
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode, SetLastError = true, ExactSpelling = true)]
        public static extern int GetTextMetricsW(HandleRef hDC, [In, Out] ref IntUnsafeNativeMethods.TEXTMETRIC lptm);
        [DllImport("gdi32.dll", EntryPoint = "Arc", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern bool IntArc(HandleRef hDC, int nLeftRect, int nTopRect, int nRightRect, int nBottomRect, int nXStartArc, int nYStartArc, int nXEndArc, int nYEndArc);
        [DllImport("gdi32.dll", EntryPoint = "BeginPath", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern bool IntBeginPath(HandleRef hDC);
        [DllImport("gdi32.dll", EntryPoint = "CombineRgn", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern IntUnsafeNativeMethods.RegionFlags IntCombineRgn(HandleRef hRgnDest, HandleRef hRgnSrc1, HandleRef hRgnSrc2, RegionCombineMode combineMode);
        [DllImport("gdi32.dll", EntryPoint = "CreateCompatibleDC", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern IntPtr IntCreateCompatibleDC(HandleRef hDC);
        [DllImport("gdi32.dll", EntryPoint = "CreateDC", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr IntCreateDC(string lpszDriverName, string lpszDeviceName, string lpszOutput, HandleRef lpInitData);
        [DllImport("gdi32.dll", EntryPoint = "CreateFontIndirect", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr IntCreateFontIndirect([In, Out, MarshalAs(UnmanagedType.AsAny)] object lf);
        [DllImport("gdi32.dll", EntryPoint = "CreateIC", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr IntCreateIC(string lpszDriverName, string lpszDeviceName, string lpszOutput, HandleRef lpInitData);
        [DllImport("gdi32.dll", EntryPoint = "DeleteDC", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern bool IntDeleteDC(HandleRef hDC);
        [DllImport("gdi32.dll", EntryPoint = "DeleteObject", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern bool IntDeleteObject(HandleRef hObject);
        [DllImport("gdi32.dll", EntryPoint = "Ellipse", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern bool IntEllipse(HandleRef hDc, int x1, int y1, int x2, int y2);
        [DllImport("gdi32.dll", EntryPoint = "EndPath", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern bool IntEndPath(HandleRef hDC);
        [DllImport("user32.dll", EntryPoint = "FillRect", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern bool IntFillRect(HandleRef hdc, [In] ref IntUnsafeNativeMethods.RECT rect, HandleRef hbrush);
        [DllImport("gdi32.dll", EntryPoint = "GetBkMode", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern int IntGetBkMode(HandleRef hDC);
        [DllImport("gdi32.dll", EntryPoint = "GetClipRgn", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern int IntGetClipRgn(HandleRef hDC, HandleRef hRgn);
        [DllImport("gdi32.dll", EntryPoint = "GetCurrentObject", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern IntPtr IntGetCurrentObject(HandleRef hDC, int uObjectType);
        [DllImport("user32.dll", EntryPoint = "GetDC", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern IntPtr IntGetDC(HandleRef hWnd);
        [DllImport("gdi32.dll", EntryPoint = "GetMapMode", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern int IntGetMapMode(HandleRef hDC);
        [DllImport("gdi32.dll", EntryPoint = "GetObject", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern int IntGetObject(HandleRef hFont, int nSize, [In, Out] IntUnsafeNativeMethods.LOGFONT lf);
        [DllImport("gdi32.dll", EntryPoint = "GetRgnBox", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern IntUnsafeNativeMethods.RegionFlags IntGetRgnBox(HandleRef hRgn, [In, Out] ref IntUnsafeNativeMethods.RECT clipRect);
        [DllImport("gdi32.dll", EntryPoint = "GetStockObject", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern IntPtr IntGetStockObject(int nIndex);
        [DllImport("gdi32.dll", EntryPoint = "LineTo", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern bool IntLineTo(HandleRef hdc, int x, int y);
        [DllImport("gdi32.dll", EntryPoint = "MoveToEx", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern bool IntMoveToEx(HandleRef hdc, int x, int y, IntUnsafeNativeMethods.POINT pt);
        [DllImport("gdi32.dll", EntryPoint = "OffsetViewportOrgEx", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern bool IntOffsetViewportOrgEx(HandleRef hDC, int nXOffset, int nYOffset, [In, Out] IntUnsafeNativeMethods.POINT point);
        [DllImport("gdi32.dll", EntryPoint = "Rectangle", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern bool IntRectangle(HandleRef hdc, int left, int top, int right, int bottom);
        [DllImport("gdi32.dll", EntryPoint = "RoundRect", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern bool IntRoundRect(HandleRef hdc, int left, int top, int right, int bottom, int ellipseWidth, int ellipseHeight);
        [DllImport("user32.dll", EntryPoint = "ReleaseDC", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern int IntReleaseDC(HandleRef hWnd, HandleRef hDC);
        [DllImport("gdi32.dll", EntryPoint = "RestoreDC", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern bool IntRestoreDC(HandleRef hDC, int nSavedDC);
        [DllImport("gdi32.dll", EntryPoint = "SaveDC", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern int IntSaveDC(HandleRef hDC);
        [DllImport("gdi32.dll", EntryPoint = "SelectClipRgn", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern IntUnsafeNativeMethods.RegionFlags IntSelectClipRgn(HandleRef hDC, HandleRef hRgn);
        [DllImport("gdi32.dll", EntryPoint = "SelectObject", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern IntPtr IntSelectObject(HandleRef hdc, HandleRef obj);
        [DllImport("gdi32.dll", EntryPoint = "SetBkMode", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern int IntSetBkMode(HandleRef hDC, int nBkMode);
        [DllImport("gdi32.dll", EntryPoint = "SetGraphicsMode", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern int IntSetGraphicsMode(HandleRef hDC, int iMode);
        [DllImport("gdi32.dll", EntryPoint = "SetMapMode", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern int IntSetMapMode(HandleRef hDC, int nMapMode);
        [DllImport("gdi32.dll", EntryPoint = "StrokePath", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern bool IntStrokePath(HandleRef hDC);
        [DllImport("gdi32.dll", EntryPoint = "FillPath", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern bool FillPath(HandleRef hDC);

        [DllImport("gdi32.dll", EntryPoint = "OffsetRgn", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern int OffsetRgn(HandleRef hRgnDest, int xOffset, int yOffset);

        [DllImport("gdi32.dll", EntryPoint = "SetViewportExtEx", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern bool SetViewportExtEx(HandleRef hDC, int nXExtent, int nYExtent, [In, Out] IntUnsafeNativeMethods.SIZE size);

        [DllImport("gdi32.dll", EntryPoint = "SetWindowExtEx", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern bool SetWindowExtEx(HandleRef hDC, int nXExtent, int nYExtent, [In, Out] IntUnsafeNativeMethods.SIZE size);


        public static bool LineTo(HandleRef hdc, int x, int y)
        {
            return IntLineTo(hdc, x, y);
        }

        public static bool MoveToEx(HandleRef hdc, int x, int y, IntUnsafeNativeMethods.POINT pt)
        {
            return IntMoveToEx(hdc, x, y, pt);
        }

        public static bool OffsetViewportOrgEx(HandleRef hDC, int nXOffset, int nYOffset, [In, Out] IntUnsafeNativeMethods.POINT point)
        {
            return IntOffsetViewportOrgEx(hDC, nXOffset, nYOffset, point);
        }

        public static bool Rectangle(HandleRef hdc, int left, int top, int right, int bottom)
        {
            return IntRectangle(hdc, left, top, right, bottom);
        }

        public static bool RoundRect(HandleRef hdc, int left, int top, int right, int bottom, int ellipseWidth, int ellipseHeight)
        {
            return IntRoundRect(hdc, left, top, right, bottom, ellipseWidth, ellipseHeight);
        }

        public static int ReleaseDC(HandleRef hWnd, HandleRef hDC)
        {
            HandleCollector.Remove((IntPtr)hDC, IntUnsafeNativeMethods.CommonHandles.HDC);
            return IntReleaseDC(hWnd, hDC);
        }

        public static bool RestoreDC(HandleRef hDC, int nSavedDC)
        {
            return IntRestoreDC(hDC, nSavedDC);
        }

        public static int SaveDC(HandleRef hDC)
        {
            return IntSaveDC(hDC);
        }

        public static IntUnsafeNativeMethods.RegionFlags SelectClipRgn(HandleRef hDC, HandleRef hRgn)
        {
            return IntSelectClipRgn(hDC, hRgn);
        }

        public static IntPtr SelectObject(HandleRef hdc, HandleRef obj)
        {
            return IntSelectObject(hdc, obj);
        }

        [DllImport("gdi32.dll", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern int SetBkColor(HandleRef hDC, int clr);
        public static int SetBkMode(HandleRef hDC, int nBkMode)
        {
            return IntSetBkMode(hDC, nBkMode);
        }

        public static int SetGraphicsMode(HandleRef hDC, int iMode)
        {
            iMode = IntSetGraphicsMode(hDC, iMode);
            return iMode;
        }

        public static int SetMapMode(HandleRef hDC, int nMapMode)
        {
            return IntSetMapMode(hDC, nMapMode);
        }

        [DllImport("gdi32.dll", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern int SetROP2(HandleRef hDC, int nDrawMode);
        [DllImport("gdi32.dll", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern int SetTextAlign(HandleRef hDC, int nMode);
        [DllImport("gdi32.dll", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern int SetTextColor(HandleRef hDC, int crColor);

        public static bool StrokePath(HandleRef hDC)
        {
            return IntStrokePath(hDC);
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        public static extern int WideCharToMultiByte(int codePage, int flags, [MarshalAs(UnmanagedType.LPWStr)] string wideStr, int chars, [In, Out] byte[] pOutBytes, int bufferBytes, IntPtr defaultChar, IntPtr pDefaultUsed);
        [DllImport("user32.dll", SetLastError = true, ExactSpelling = true)]
        public static extern IntPtr WindowFromDC(HandleRef hDC);

        public static IntPtr CreateRectRgn(int x1, int y1, int x2, int y2)
        {
            return HandleCollector.Add(IntCreateRectRgn(x1, y1, x2, y2), CommonHandles.GDI);
        }

        public static IntPtr ExtCreatePen(int fnStyle, int dwWidth, LOGBRUSH lplb, int dwStyleCount, int[] lpStyle)
        {
            return HandleCollector.Add(IntExtCreatePen(fnStyle, dwWidth, lplb, dwStyleCount, lpStyle), CommonHandles.GDI);
        }

        [DllImport("gdi32.dll", EntryPoint = "CreateRectRgn", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern IntPtr IntCreateRectRgn(int x1, int y1, int x2, int y2);

        [DllImport("gdi32.dll", EntryPoint = "ExtCreatePen", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        static extern IntPtr IntExtCreatePen(int fnStyle, int dwWidth, LOGBRUSH lplb, int dwStyleCount, [MarshalAs(UnmanagedType.LPArray)] int[] lpStyle);

        public sealed class CommonHandles
        {
            public static readonly int GDI = HandleCollector.RegisterType("GDI", 90, 50);
            public static readonly int HDC = HandleCollector.RegisterType("HDC", 100, 2);
        }

        [DllImport("gdi32.dll", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        public static extern bool BitBlt(HandleRef hDC, int x, int y, int nWidth, int nHeight, HandleRef hSrcDC, int xSrc, int ySrc, int dwRop);

        [DllImport("gdi32.dll")]
        internal static extern int SetStretchBltMode(IntPtr hdc, int iStretchMode);

        [DllImport("gdi32.dll", EntryPoint = "GdiAlphaBlend")]
        public static extern bool AlphaBlend(IntPtr hdcDest, int nXOriginDest, int nYOriginDest,
            int nWidthDest, int nHeightDest, IntPtr hdcSrc, int nXOriginSrc, int nYOriginSrc, int nWidthSrc, int nHeightSrc, BLENDFUNCTION blendFunction);

        [StructLayout(LayoutKind.Sequential)]
        public struct BLENDFUNCTION
        {
            byte BlendOp;
            byte BlendFlags;
            byte SourceConstantAlpha;
            byte AlphaFormat;

            public BLENDFUNCTION(byte op, byte flags, byte alpha, byte format)
            {
                BlendOp = op;
                BlendFlags = flags;
                SourceConstantAlpha = alpha;
                AlphaFormat = format;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public class DRAWTEXTPARAMS
        {
            private int cbSize;
            public int iTabLength;
            public int iLeftMargin;
            public int iRightMargin;
            public int uiLengthDrawn;
            public DRAWTEXTPARAMS()
            {
                this.cbSize = Marshal.SizeOf(typeof(DRAWTEXTPARAMS));
            }

            public DRAWTEXTPARAMS(DRAWTEXTPARAMS original)
            {
                this.cbSize = Marshal.SizeOf(typeof(DRAWTEXTPARAMS));
                this.iLeftMargin = original.iLeftMargin;
                this.iRightMargin = original.iRightMargin;
                this.iTabLength = original.iTabLength;
            }

            public DRAWTEXTPARAMS(int leftMargin, int rightMargin)
            {
                this.cbSize = Marshal.SizeOf(typeof(DRAWTEXTPARAMS));
                this.iLeftMargin = leftMargin;
                this.iRightMargin = rightMargin;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public class LOGBRUSH
        {
            public int lbStyle;
            public int lbColor;
            public int lbHatch;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public class LOGFONT
        {
            public int lfHeight;
            public int lfWidth;
            public int lfEscapement;
            public int lfOrientation;
            public int lfWeight;
            public byte lfItalic;
            public byte lfUnderline;
            public byte lfStrikeOut;
            public byte lfCharSet;
            public byte lfOutPrecision;
            public byte lfClipPrecision;
            public byte lfQuality;
            public byte lfPitchAndFamily;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 0x20)]
            public string lfFaceName;
        }

        [StructLayout(LayoutKind.Sequential)]
        public class POINT
        {
            public int x;
            public int y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int left;
            public int top;
            public int right;
            public int bottom;
            public RECT(int left, int top, int right, int bottom)
            {
                this.left = left;
                this.top = top;
                this.right = right;
                this.bottom = bottom;
            }

            public RECT(Rectangle r)
            {
                this.left = r.Left;
                this.top = r.Top;
                this.right = r.Right;
                this.bottom = r.Bottom;
            }

            public static RECT FromXYWH(int x, int y, int width, int height)
            {
                return new RECT(x, y, x + width, y + height);
            }

            public Size Size
            {
                get
                {
                    return new Size(this.right - this.left, this.bottom - this.top);
                }
            }
            public Rectangle ToRectangle()
            {
                return new Rectangle(this.left, this.top, this.right - this.left, this.bottom - this.top);
            }
        }

        public enum RegionFlags
        {
            ERROR,
            NULLREGION,
            SIMPLEREGION,
            COMPLEXREGION
        }

        [StructLayout(LayoutKind.Sequential)]
        public class SIZE
        {
            public int cx;
            public int cy;
            public SIZE()
            {
            }

            public SIZE(int cx, int cy)
            {
                this.cx = cx;
                this.cy = cy;
            }

            public Size ToSize()
            {
                return new Size(this.cx, this.cy);
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct TEXTMETRIC
        {
            public int tmHeight;
            public int tmAscent;
            public int tmDescent;
            public int tmInternalLeading;
            public int tmExternalLeading;
            public int tmAveCharWidth;
            public int tmMaxCharWidth;
            public int tmWeight;
            public int tmOverhang;
            public int tmDigitizedAspectX;
            public int tmDigitizedAspectY;
            public char tmFirstChar;
            public char tmLastChar;
            public char tmDefaultChar;
            public char tmBreakChar;
            public byte tmItalic;
            public byte tmUnderlined;
            public byte tmStruckOut;
            public byte tmPitchAndFamily;
            public byte tmCharSet;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct TEXTMETRICA
        {
            public int tmHeight;
            public int tmAscent;
            public int tmDescent;
            public int tmInternalLeading;
            public int tmExternalLeading;
            public int tmAveCharWidth;
            public int tmMaxCharWidth;
            public int tmWeight;
            public int tmOverhang;
            public int tmDigitizedAspectX;
            public int tmDigitizedAspectY;
            public byte tmFirstChar;
            public byte tmLastChar;
            public byte tmDefaultChar;
            public byte tmBreakChar;
            public byte tmItalic;
            public byte tmUnderlined;
            public byte tmStruckOut;
            public byte tmPitchAndFamily;
            public byte tmCharSet;
        }
    }

    internal enum RegionCombineMode
    {
        AND = 1,
        COPY = 5,
        DIFF = 4,
        MAX = 5,
        MIN = 1,
        OR = 2,
        XOR = 3
    }
}
