using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Firefly.Box.UI.GDI
{
    [Flags]
    internal enum PenStyle
    {
        Alternate = 8,
        Cosmetic = 0,
        Dash = 1,
        DashDot = 3,
        DashDotDot = 4,
        Default = 0,
        Dot = 2,
        EndcapFlat = 0x200,
        EndcapRound = 0,
        EndcapSquare = 0x100,
        Geometric = 0x10000,
        InsideFrame = 6,
        JoinBevel = 0x1000,
        JoinMiter = 0x2000,
        JoinRound = 0,
        Null = 5,
        Solid = 0,
        UserStyle = 7
    }

    internal sealed class Pen : MarshalByRefObject, IDisposable
    {
        Color color;
        DeviceContext dc;
        IntPtr nativeHandle;
        PenStyle style;
        int width;
        bool flatLineCaps;

        public Pen(DeviceContext dc, PenStyle style, int width, Color color, bool flatLineCaps)
        {
            this.style = style;
            this.width = width;
            this.color = color;
            this.dc = dc;
            this.flatLineCaps = flatLineCaps;
        }

        private void CreatePen()
        {
            if (flatLineCaps)
                this.nativeHandle =
                    IntUnsafeNativeMethods.ExtCreatePen((int)(this.style | PenStyle.Geometric | PenStyle.EndcapFlat | PenStyle.JoinMiter), width,
                                                        new IntUnsafeNativeMethods.LOGBRUSH() {lbColor = ColorTranslator.ToWin32(color)}, 0, (int[]) null);
            else
                this.nativeHandle = HandleCollector.Add(IntCreatePen((int)this.style, this.width, ColorTranslator.ToWin32(this.color)), IntUnsafeNativeMethods.CommonHandles.GDI);
        }

        [DllImport("gdi32.dll", EntryPoint = "CreatePen", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        static extern IntPtr IntCreatePen(int fnStyle, int nWidth, int crColor);

        public void Dispose()
        {
            this.Dispose(true);
        }

        private void Dispose(bool disposing)
        {
            if ((this.nativeHandle != IntPtr.Zero) && (this.dc != null))
            {
                this.dc.DeleteObject(this.nativeHandle, GdiObjectType.Pen);
                this.nativeHandle = IntPtr.Zero;
            }
            if (disposing)
            {
                GC.SuppressFinalize(this);
            }
        }

        ~Pen()
        {
            this.Dispose(false);
        }

        public IntPtr HPen
        {
            get
            {
                if (this.nativeHandle == IntPtr.Zero)
                {
                    this.CreatePen();
                }
                return this.nativeHandle;
            }
        }
    }
}
