using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Firefly.Box.UI.GDI
{
    class Brush : MarshalByRefObject, IDisposable
    {
        private Color color;
        private DeviceContext dc;
        private IntPtr nativeHandle;

        public Brush(DeviceContext dc, Color color)
        {
            this.dc = dc;
            this.color = color;
        }

        public void Dispose()
        {
            this.Dispose(true);
        }

        protected virtual void Dispose(bool disposing)
        {
            if ((this.dc != null) && (this.nativeHandle != IntPtr.Zero))
            {
                this.dc.DeleteObject(this.nativeHandle, GdiObjectType.Brush);
                this.nativeHandle = IntPtr.Zero;
            }
            if (disposing)
            {
                GC.SuppressFinalize(this);
            }
        }

        ~Brush()
        {
            this.Dispose(false);
        }

        public Color Color
        {
            get
            {
                return this.color;
            }
        }

        public IntPtr HBrush
        {
            get
            {
                if (this.nativeHandle == IntPtr.Zero)
                {
                    nativeHandle = CreateSolidBrush(ColorTranslator.ToWin32(Color));
                }
                return this.nativeHandle;
            }
        }

        static IntPtr CreateSolidBrush(int crColor)
        {
            return HandleCollector.Add(IntCreateSolidBrush(crColor), IntUnsafeNativeMethods.CommonHandles.GDI);
        }

        [DllImport("gdi32.dll", EntryPoint = "CreateSolidBrush", CharSet = CharSet.Auto, SetLastError = true, ExactSpelling = true)]
        static extern IntPtr IntCreateSolidBrush(int crColor);
    }
}
