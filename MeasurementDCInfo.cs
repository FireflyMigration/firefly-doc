using System;
using System.Collections.Generic;
using System.Text;

namespace Firefly.Box.UI.GDI
{
    internal static class MeasurementDCInfo
    {
        // Fields
        [ThreadStatic]
        private static CachedInfo cachedMeasurementDCInfo;

        // Methods
        internal static IntUnsafeNativeMethods.DRAWTEXTPARAMS GetTextMargins(Graphics wg, Font font)
        {
            CachedInfo cachedMeasurementDCInfo = MeasurementDCInfo.cachedMeasurementDCInfo;
            if (((cachedMeasurementDCInfo == null) || (cachedMeasurementDCInfo.LeftTextMargin <= 0)) || ((cachedMeasurementDCInfo.RightTextMargin <= 0) || (font != cachedMeasurementDCInfo.LastUsedFont)))
            {
                if (cachedMeasurementDCInfo == null)
                {
                    cachedMeasurementDCInfo = new CachedInfo();
                    MeasurementDCInfo.cachedMeasurementDCInfo = cachedMeasurementDCInfo;
                }
                IntUnsafeNativeMethods.DRAWTEXTPARAMS textMargins = font.GetTextMargins(wg.TextPadding);
                cachedMeasurementDCInfo.LeftTextMargin = textMargins.iLeftMargin;
                cachedMeasurementDCInfo.RightTextMargin = textMargins.iRightMargin;
            }
            return new IntUnsafeNativeMethods.DRAWTEXTPARAMS(cachedMeasurementDCInfo.LeftTextMargin, cachedMeasurementDCInfo.RightTextMargin);
        }

        internal static bool IsMeasurementDC(DeviceContext dc)
        {
            Graphics currentMeasurementGraphics = Graphics.GetCurrentMeasurementGraphics();
            if ((currentMeasurementGraphics != null) && (currentMeasurementGraphics.DeviceContext != null))
            {
                return (currentMeasurementGraphics.DeviceContext.Hdc == dc.Hdc);
            }
            return false;
        }

        internal static void Reset()
        {
            CachedInfo cachedMeasurementDCInfo = MeasurementDCInfo.cachedMeasurementDCInfo;
            if (cachedMeasurementDCInfo != null)
            {
                cachedMeasurementDCInfo.UpdateFont(null);
            }
        }

        internal static void ResetIfIsMeasurementDC(IntPtr hdc)
        {
            Graphics currentMeasurementGraphics = Graphics.GetCurrentMeasurementGraphics();
            if (((currentMeasurementGraphics != null) && (currentMeasurementGraphics.DeviceContext != null)) && (currentMeasurementGraphics.DeviceContext.Hdc == hdc))
            {
                CachedInfo cachedMeasurementDCInfo = MeasurementDCInfo.cachedMeasurementDCInfo;
                if (cachedMeasurementDCInfo != null)
                {
                    cachedMeasurementDCInfo.UpdateFont(null);
                }
            }
        }

        // Properties
        internal static Font LastUsedFont
        {
            get
            {
                if (cachedMeasurementDCInfo != null)
                {
                    return cachedMeasurementDCInfo.LastUsedFont;
                }
                return null;
            }
            set
            {
                if (cachedMeasurementDCInfo == null)
                {
                    cachedMeasurementDCInfo = new CachedInfo();
                }
                cachedMeasurementDCInfo.UpdateFont(value);
            }
        }

        // Nested Types
        private sealed class CachedInfo
        {
            // Fields
            public Font LastUsedFont;
            public int LeftTextMargin;
            public int RightTextMargin;

            // Methods
            internal void UpdateFont(Font font)
            {
                if (this.LastUsedFont != font)
                {
                    this.LastUsedFont = font;
                    this.LeftTextMargin = -1;
                    this.RightTextMargin = -1;
                }
            }
        }
    }

}
