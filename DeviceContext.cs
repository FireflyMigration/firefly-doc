using System;
using System.Collections;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Firefly.Box.UI.GDI
{
    internal enum DeviceContextType
    {
        Unknown,
        Display,
        NCWindow,
        NamedDevice,
        Information,
        Memory,
        Metafile
    }

    internal enum GdiObjectType
    {
        Bitmap = 7,
        Brush = 2,
        ColorSpace = 14,
        DisplayDC = 3,
        EnhancedMetafileDC = 12,
        EnhMetafile = 13,
        ExtendedPen = 11,
        Font = 6,
        MemoryDC = 10,
        Metafile = 9,
        MetafileDC = 4,
        Palette = 5,
        Pen = 1,
        Region = 8
    }
    internal enum DeviceCapabilities
    {
        LogicalPixelsX = 0x58,
        LogicalPixelsY = 90,
        HorizontalResolution = 8,
        VerticalResolution = 10
    }

    internal enum DeviceContextMapMode
    {
        Anisotropic = 8,
        HiEnglish = 5,
        HiMetric = 3,
        Isotropic = 7,
        LoEnglish = 4,
        LoMetric = 2,
        Text = 1,
        Twips = 6
    }
    
    internal enum DeviceContextBackgroundMode
    {
        Opaque = 2,
        Transparent = 1
    }
    internal enum DeviceContextGraphicsMode
    {
        Advanced = 2,
        Compatible = 1,
        ModifyWorldIdentity = 1
    }
    [Flags]
    internal enum DeviceContextBinaryRasterOperationFlags
    {
        Black = 1,
        CopyPen = 13,
        MaskNotPen = 3,
        MaskPen = 9,
        MaskPenNot = 5,
        MergeNotPen = 12,
        MergePen = 15,
        MergePenNot = 14,
        Nop = 11,
        Not = 6,
        NotCopyPen = 4,
        NotMaskPen = 8,
        NotMergePen = 2,
        NotXorPen = 10,
        White = 0x10,
        XorPen = 7
    }

    internal enum DeviceContextTextAlignment
    {
        BaseLine = 0x18,
        Bottom = 8,
        Center = 6,
        Default = 0,
        Left = 0,
        NoUpdateCP = 0,
        Right = 2,
        RtlReading = 0x100,
        Top = 0,
        UpdateCP = 1,
        VerticalBaseLine = 2,
        VerticalCenter = 3
    }

    internal sealed class DeviceContext : MarshalByRefObject, IDisposable
    {
        Stack contextStack;
        DeviceContextType dcType;
        IntPtr hCurrentBmp;
        IntPtr hCurrentBrush;
        IntPtr hCurrentFont;
        IntPtr hCurrentPen;
        IntPtr hDC;
        IntPtr hInitialBmp;
        IntPtr hInitialBrush;
        IntPtr hInitialFont;
        IntPtr hInitialPen;
        IntPtr hWnd;
        Font selectedFont;
        int _dpiX=-1, _dpiY=-1;
        DeviceContext(IntPtr hDC, DeviceContextType dcType)
        {
            this.hWnd = (IntPtr)(-1);
            this.hDC = hDC;
            this.dcType = dcType;
            this.CacheInitialState();
            AddDeviceContext(this);
            if (dcType == DeviceContextType.Display)
            {
                this.hWnd = IntUnsafeNativeMethods.WindowFromDC(new HandleRef(this, this.hDC));
            }
        }

        void CacheInitialState()
        {
            this.hCurrentPen = this.hInitialPen = IntUnsafeNativeMethods.GetCurrentObject(new HandleRef(this, this.hDC), 1);
            this.hCurrentBrush = this.hInitialBrush = IntUnsafeNativeMethods.GetCurrentObject(new HandleRef(this, this.hDC), 2);
            this.hCurrentBmp = this.hInitialBmp = IntUnsafeNativeMethods.GetCurrentObject(new HandleRef(this, this.hDC), 7);
            this.hCurrentFont = this.hInitialFont = IntUnsafeNativeMethods.GetCurrentObject(new HandleRef(this, this.hDC), 6);
        }

        public static DeviceContext CreateDC(string driverName, string deviceName, string fileName, HandleRef devMode)
        {
            return new DeviceContext(IntUnsafeNativeMethods.CreateDC(driverName, deviceName, fileName, devMode), DeviceContextType.NamedDevice);
        }

        public void DeleteObject(IntPtr handle, GdiObjectType type)
        {
            IntPtr zero = IntPtr.Zero;
            switch (type)
            {
                case GdiObjectType.Pen:
                    if (handle == this.hCurrentPen)
                    {
                        IntUnsafeNativeMethods.SelectObject(new HandleRef(this, this.Hdc), new HandleRef(this, this.hInitialPen));
                        this.hCurrentPen = IntPtr.Zero;
                    }
                    zero = handle;
                    break;

                case GdiObjectType.Brush:
                    if (handle == this.hCurrentBrush)
                    {
                        IntUnsafeNativeMethods.SelectObject(new HandleRef(this, this.Hdc), new HandleRef(this, this.hInitialBrush));
                        this.hCurrentBrush = IntPtr.Zero;
                    }
                    zero = handle;
                    break;

                case GdiObjectType.Bitmap:
                    if (handle == this.hCurrentBmp)
                    {
                        IntUnsafeNativeMethods.SelectObject(new HandleRef(this, this.Hdc), new HandleRef(this, this.hInitialBmp));
                        this.hCurrentBmp = IntPtr.Zero;
                    }
                    zero = handle;
                    break;
            }
            IntUnsafeNativeMethods.DeleteObject(new HandleRef(this, zero));
        }

        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        internal void Dispose(bool disposing)
        {
            if (this.hDC != IntPtr.Zero)
            {
                if (disposing)
                {
                    RemoveDeviceContext(this);
                }
                this.DisposeFont(disposing);
                switch (this.dcType)
                {
                    case DeviceContextType.Unknown:
                    case DeviceContextType.NCWindow:
                        return;

                    case DeviceContextType.Display:
                        ReleaseHdc();
                        return;

                    case DeviceContextType.NamedDevice:
                    case DeviceContextType.Information:
                        IntUnsafeNativeMethods.DeleteHDC(new HandleRef(this, this.hDC));
                        this.hDC = IntPtr.Zero;
                        return;

                    case DeviceContextType.Memory:
                        IntUnsafeNativeMethods.DeleteDC(new HandleRef(this, this.hDC));
                        this.hDC = IntPtr.Zero;
                        return;
                }
            }
        }

        public void DisposeFont(bool disposing)
        {
            if (this.hDC == IntPtr.Zero) return;

            if ((this.selectedFont != null) && (this.selectedFont.Hfont != IntPtr.Zero))
            {
                if (IntUnsafeNativeMethods.GetCurrentObject(new HandleRef(this, this.hDC), 6) == this.selectedFont.Hfont)
                {
                    IntUnsafeNativeMethods.SelectObject(new HandleRef(this, this.Hdc), new HandleRef(null, this.hInitialFont));
                    IntPtr hInitialFont = this.hInitialFont;
                }
                var x = this.selectedFont;
                this.selectedFont = null;
                x.Dispose(disposing);
            }
        }

        ~DeviceContext()
        {
            this.Dispose(false);
        }

        public static DeviceContext FromCompatibleDC(IntPtr hdc)
        {
            return new DeviceContext(IntUnsafeNativeMethods.CreateCompatibleDC(new HandleRef(null, hdc)), DeviceContextType.Memory);
        }

        public static DeviceContext FromHdc(IntPtr hdc)
        {
            return new DeviceContext(hdc, DeviceContextType.Unknown);
        }

        public int GetDeviceCapabilities(DeviceCapabilities capabilityIndex)
        {
            return IntUnsafeNativeMethods.GetDeviceCaps(new HandleRef(this, this.Hdc), (int)capabilityIndex);
        }

        public void IntersectClip(Region wr)
        {
            if (wr.HRegion != IntPtr.Zero)
            {
                var wrapper = new Region(0, 0, 0, 0);
                try
                {
                    if (IntUnsafeNativeMethods.GetClipRgn(new HandleRef(this, this.Hdc), new HandleRef(wrapper, wrapper.HRegion)) == 1)
                    {
                        wr.CombineRegion(wrapper, wr, RegionCombineMode.AND);
                    }
                    this.SetClip(wr);
                }
                finally
                {
                    wrapper.Dispose();
                }
            }
        }

        bool IsFontOnContextStack(Font wf)
        {
            if (this.contextStack != null)
            {
                foreach (GraphicsState state in this.contextStack)
                {
                    if (state.hFont == wf.Hfont)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public void RestoreHdc()
        {
            IntUnsafeNativeMethods.RestoreDC(new HandleRef(this, this.hDC), -1);
            if (this.contextStack != null)
            {
                var state = (GraphicsState)this.contextStack.Pop();
                this.hCurrentBmp = state.hBitmap;
                this.hCurrentBrush = state.hBrush;
                this.hCurrentPen = state.hPen;
                this.hCurrentFont = state.hFont;
                if ((state.font != null) && state.font.IsAlive)
                {
                    this.selectedFont = state.font.Target as Font;
                }
                else
                {
                    Font selectedFont = this.selectedFont;
                    this.selectedFont = null;
                    if ((selectedFont != null) && MeasurementDCInfo.IsMeasurementDC(this))
                    {
                        selectedFont.Dispose();
                    }
                }
            }
            MeasurementDCInfo.ResetIfIsMeasurementDC(this.hDC);
        }

        public int SaveHdc()
        {
            var hDC = new HandleRef(this, this.Hdc);
            int num = IntUnsafeNativeMethods.SaveDC(hDC);
            if (this.contextStack == null)
            {
                this.contextStack = new Stack();
            }
            var state = new GraphicsState();
            state.hBitmap = this.hCurrentBmp;
            state.hBrush = this.hCurrentBrush;
            state.hPen = this.hCurrentPen;
            state.hFont = this.hCurrentFont;
            state.font = new WeakReference(this.selectedFont);
            this.contextStack.Push(state);
            return num;
        }

        Font _lastFont = null;
        public void SelectFont(Font font)
        {
            if (_lastFont == font) return;

            IntPtr ptr = this.SelectObject(font.Hfont, GdiObjectType.Font);
            _lastFont = font;
            Font selectedFont = this.selectedFont;
            this.selectedFont = font;
            this.hCurrentFont = font.Hfont;
            if ((selectedFont != null) && MeasurementDCInfo.IsMeasurementDC(this))
            {
                selectedFont.Dispose();
            }
            if (MeasurementDCInfo.IsMeasurementDC(this))
            {
                if (ptr != IntPtr.Zero)
                {
                    MeasurementDCInfo.LastUsedFont = font;
                    return;
                }
                MeasurementDCInfo.Reset();
            }
        }

        public IntPtr SelectObject(IntPtr hObj, GdiObjectType type)
        {
            switch (type)
            {
                case GdiObjectType.Pen:
                    this.hCurrentPen = hObj;
                    break;

                case GdiObjectType.Brush:
                    this.hCurrentBrush = hObj;
                    break;

                case GdiObjectType.Bitmap:
                    this.hCurrentBmp = hObj;
                    break;
            }
            return IntUnsafeNativeMethods.SelectObject(new HandleRef(this, this.Hdc), new HandleRef(null, hObj));
        }

        public Color SetBackgroundColor(Color newColor)
        {
            return ColorTranslator.FromWin32(IntUnsafeNativeMethods.SetBkColor(new HandleRef(this, this.Hdc), ColorTranslator.ToWin32(newColor)));
        }

        public DeviceContextBackgroundMode SetBackgroundMode(DeviceContextBackgroundMode newMode)
        {
            return (DeviceContextBackgroundMode)IntUnsafeNativeMethods.SetBkMode(new HandleRef(this, this.Hdc), (int)newMode);
        }

        public void SetClip(Region region)
        {
            HandleRef hDC = new HandleRef(this, this.Hdc);
            HandleRef hRgn = new HandleRef(region, region == null ? IntPtr.Zero : region.HRegion);
            IntUnsafeNativeMethods.SelectClipRgn(hDC, hRgn);
        }

        public DeviceContextGraphicsMode SetGraphicsMode(DeviceContextGraphicsMode newMode)
        {
            return (DeviceContextGraphicsMode)IntUnsafeNativeMethods.SetGraphicsMode(new HandleRef(this, this.Hdc), (int)newMode);
        }

        public DeviceContextMapMode SetMapMode(DeviceContextMapMode newMode)
        {
            return (DeviceContextMapMode)IntUnsafeNativeMethods.SetMapMode(new HandleRef(this, this.Hdc), (int)newMode);
        }

        public DeviceContextBinaryRasterOperationFlags SetRasterOperation(DeviceContextBinaryRasterOperationFlags rasterOperation)
        {
            return (DeviceContextBinaryRasterOperationFlags)IntUnsafeNativeMethods.SetROP2(new HandleRef(this, this.Hdc), (int)rasterOperation);
        }

        public DeviceContextTextAlignment SetTextAlignment(DeviceContextTextAlignment newAligment)
        {
            return (DeviceContextTextAlignment)IntUnsafeNativeMethods.SetTextAlign(new HandleRef(this, this.Hdc), (int)newAligment);
        }

        public Color SetTextColor(Color newColor)
        {
            return ColorTranslator.FromWin32(IntUnsafeNativeMethods.SetTextColor(new HandleRef(this, this.Hdc), ColorTranslator.ToWin32(newColor)));
        }
        
        IntPtr GetHdc()
        {
            if (this.hDC == IntPtr.Zero)
            {
                this.hDC = IntUnsafeNativeMethods.GetDC(new HandleRef(this, this.hWnd));
            }
            return this.hDC;
        }
        
        void ReleaseHdc()
        {
            if ((this.hDC != IntPtr.Zero) && (this.dcType == DeviceContextType.Display))
            {
                IntUnsafeNativeMethods.ReleaseDC(new HandleRef(this, this.hWnd), new HandleRef(this, this.hDC));
                this.hDC = IntPtr.Zero;
            }
        }
        
        public void TranslateTransform(int dx, int dy)
        {
            var point = new IntUnsafeNativeMethods.POINT();
            IntUnsafeNativeMethods.OffsetViewportOrgEx(new HandleRef(this, this.Hdc), dx, dy, point);
        }

        public DeviceContextBackgroundMode BackgroundMode
        {
            get
            {
                return (DeviceContextBackgroundMode)IntUnsafeNativeMethods.GetBkMode(new HandleRef(this, this.Hdc));
            }
        }

        public DeviceContextBinaryRasterOperationFlags BinaryRasterOperation
        {
            get
            {
                return (DeviceContextBinaryRasterOperationFlags)IntUnsafeNativeMethods.GetROP2(new HandleRef(this, this.Hdc));
            }
        }

        public int DpiX
        {
            get
            {
                if (_dpiX >= 0)
                    return _dpiX;
                return this.GetDeviceCapabilities(DeviceCapabilities.LogicalPixelsX);
            }
        }

        public int DpiY
        {
            get
            {
                if (_dpiY >= 0)
                    return _dpiY;
                return this.GetDeviceCapabilities(DeviceCapabilities.LogicalPixelsY);
            }
        }

        public IntPtr Hdc
        {
            get
            {
                if ((this.hDC == IntPtr.Zero) && (this.dcType == DeviceContextType.Display))
                {
                    this.hDC = GetHdc();
                    this.CacheInitialState();
                }
                return this.hDC;
            }
        }

        public DeviceContextMapMode MapMode
        {
            get
            {
                return (DeviceContextMapMode)IntUnsafeNativeMethods.GetMapMode(new HandleRef(this, this.Hdc));
            }
        }

        public DeviceContextTextAlignment TextAlignment
        {
            get
            {
                return (DeviceContextTextAlignment)IntUnsafeNativeMethods.GetTextAlign(new HandleRef(this, this.Hdc));
            }
        }

        class GraphicsState
        {
            internal WeakReference font;
            internal IntPtr hBitmap;
            internal IntPtr hBrush;
            internal IntPtr hFont;
            internal IntPtr hPen;
        }

        public void ResetAfterUnknownPainting()
        {
            _lastFont = null;
        }

        class WeakRefCollection : IEnumerable
        {
            private ArrayList _innerList;

            internal WeakRefCollection()
            {
                this._innerList = new ArrayList(4);
            }

            public void Add(object value)
            {
                this.InnerList.Add(this.CreateWeakRefObject(value));
            }

            public bool Contains(object value)
            {
                return this.InnerList.Contains(this.CreateWeakRefObject(value));
            }

            WeakRefObject CreateWeakRefObject(object value)
            {
                if (value == null)
                {
                    return null;
                }
                return new WeakRefObject(value);
            }

            public override bool Equals(object obj)
            {
                var refs = obj as WeakRefCollection;
                if ((refs == null) || (this.Count != refs.Count))
                {
                    return false;
                }
                for (int i = 0; i < this.Count; i++)
                {
                    if (this.InnerList[i] != refs.InnerList[i])
                    {
                        return false;
                    }
                }
                return true;
            }

            public IEnumerator GetEnumerator()
            {
                return this.InnerList.GetEnumerator();
            }

            public void Remove(object value)
            {
                this.InnerList.Remove(this.CreateWeakRefObject(value));
            }

            public int Count
            {
                get
                {
                    return this.InnerList.Count;
                }
            }

            internal ArrayList InnerList
            {
                get
                {
                    return this._innerList;
                }
            }

            public object this[int index]
            {
                get
                {
                    WeakRefObject obj2 = this.InnerList[index] as WeakRefObject;
                    if ((obj2 != null) && obj2.IsAlive)
                    {
                        return obj2.Target;
                    }
                    return null;
                }
                set
                {
                    this.InnerList[index] = this.CreateWeakRefObject(value);
                }
            }

            class WeakRefObject
            {
                int hash;
                WeakReference weakHolder;

                internal WeakRefObject(object obj)
                {
                    if (obj != null)
                    {
                        this.hash = obj.GetHashCode();
                        this.weakHolder = new WeakReference(obj);
                    }
                    else
                    {
                        this.weakHolder = null;
                        this.hash = 0;
                    }
                }

                public override bool Equals(object obj)
                {
                    if (obj == this)
                    {
                        return true;
                    }
                    WeakRefObject obj2 = obj as WeakRefObject;
                    return (((obj2 != null) && (this.Target == obj2.Target)) && (this.Target != null));
                }

                public override int GetHashCode()
                {
                    return this.hash;
                }

                internal bool IsAlive
                {
                    get
                    {
                        return this.weakHolder.IsAlive;
                    }
                }

                internal object Target
                {
                    get
                    {
                        return this.weakHolder != null ? this.weakHolder.Target : null;
                    }
                }
            }
        }

        [ThreadStatic] static WeakRefCollection activeDeviceContexts;
        static void AddDeviceContext(DeviceContext dc)
        {
            if (activeDeviceContexts == null)
            {
                activeDeviceContexts = new WeakRefCollection();
            }
            if (!activeDeviceContexts.Contains(dc))
            {
                activeDeviceContexts.Add(dc);
            }
        }

        public static bool IsFontInUse(Font wf)
        {
            if (wf != null)
            {
                for (int i = 0; i < activeDeviceContexts.Count; i++)
                {
                    var context = activeDeviceContexts[i] as DeviceContext;
                    if ((context != null) && ((context.selectedFont == wf) || context.IsFontOnContextStack(wf)))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        static void RemoveDeviceContext(DeviceContext dc)
        {
            if (activeDeviceContexts != null)
            {
                activeDeviceContexts.Remove(dc);
            }
        }

        public void SetResolution(int dpiX, int dpiY)
        {
            _dpiX = dpiX;
            _dpiY = dpiY;
        }

        public void DrawWithDeviceResolution(Rectangle area, Action draw)
        {
            if (DpiX == GetDeviceCapabilities(DeviceCapabilities.LogicalPixelsX) && DpiY == GetDeviceCapabilities(DeviceCapabilities.LogicalPixelsY))
            {
                draw();
                return;
            }

            SaveHdc();
            try
            {
                var x = area.Right;
                var y = area.Bottom;
                SetMapMode(DeviceContextMapMode.Anisotropic);
                var s = new IntUnsafeNativeMethods.SIZE();
                IntUnsafeNativeMethods.SetWindowExtEx(new HandleRef(this, hDC), x, y, s);
                IntUnsafeNativeMethods.SetViewportExtEx(new HandleRef(this, hDC), x*DpiX / GetDeviceCapabilities(DeviceCapabilities.LogicalPixelsX),
                                                      y*DpiY/GetDeviceCapabilities(DeviceCapabilities.LogicalPixelsY), s);

                draw();
            }
            finally 
            {
                RestoreHdc();
            }
        }

    }
}
