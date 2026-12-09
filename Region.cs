using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace Firefly.Box.UI.GDI
{
    internal sealed class Region : MarshalByRefObject, ICloneable, IDisposable
    {
        // Fields
        private IntPtr nativeHandle;
        private bool ownHandle;

        // Methods
        private Region()
        {
        }

        public Region(Rectangle rect)
        {
            this.CreateRegion(rect);
        }

        public Region(int x, int y, int width, int height)
        {
            this.CreateRegion(new Rectangle(x, y, width, height));
        }

        public object Clone()
        {
            if (!this.IsInfinite)
            {
                return new Region(this.ToRectangle());
            }
            return new Region();
        }

        public IntUnsafeNativeMethods.RegionFlags CombineRegion(Region region1, Region region2, RegionCombineMode mode)
        {
            return IntUnsafeNativeMethods.CombineRgn(new HandleRef(this, this.HRegion), new HandleRef(region1, region1.HRegion), new HandleRef(region2, region2.HRegion), mode);
        }

        private void CreateRegion(Rectangle rect)
        {
            this.nativeHandle = IntUnsafeNativeMethods.CreateRectRgn(rect.X, rect.Y, rect.X + rect.Width, rect.Y + rect.Height);
            this.ownHandle = true;
        }

        public void Dispose()
        {
            this.Dispose(true);
        }

        public void Dispose(bool disposing)
        {
            if (this.nativeHandle != IntPtr.Zero)
            {
                if (this.ownHandle)
                {
                    IntUnsafeNativeMethods.DeleteObject(new HandleRef(this, this.nativeHandle));
                }
                this.nativeHandle = IntPtr.Zero;
                if (disposing)
                {
                    GC.SuppressFinalize(this);
                }
            }
        }

        ~Region()
        {
            this.Dispose(false);
        }

        public static Region FromHregion(IntPtr hRegion, bool takeOwnership)
        {
            Region region = new Region();
            if (hRegion != IntPtr.Zero)
            {
                region.nativeHandle = hRegion;
                if (takeOwnership)
                {
                    region.ownHandle = true;
                    HandleCollector.Add(hRegion, IntUnsafeNativeMethods.CommonHandles.GDI);
                }
            }
            return region;
        }

        public static Region FromRegion(System.Drawing.Region region, System.Drawing.Graphics g)
        {
            if (region.IsInfinite(g))
            {
                return new Region();
            }
            return FromHregion(region.GetHrgn(g), true);
        }

        public Rectangle ToRectangle()
        {
            if (this.IsInfinite)
            {
                return new Rectangle(-2147483647, -2147483647, 0x7fffffff, 0x7fffffff);
            }
            var clipRect = new IntUnsafeNativeMethods.RECT();
            IntUnsafeNativeMethods.GetRgnBox(new HandleRef(this, this.nativeHandle), ref clipRect);
            return new Rectangle(new Point(clipRect.left, clipRect.top), clipRect.Size);
        }

        // Properties
        public IntPtr HRegion
        {
            get
            {
                return this.nativeHandle;
            }
        }

        public bool IsInfinite
        {
            get
            {
                return (this.nativeHandle == IntPtr.Zero);
            }
        }

        public void Offset(int dx, int dy)
        {
            IntUnsafeNativeMethods.OffsetRgn(new HandleRef(this, this.nativeHandle), dx, dy);
        }
    }
}
