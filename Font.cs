using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Firefly.Box.UI.GDI
{
    internal sealed class Font : MarshalByRefObject, ICloneable, IDisposable
    {
        bool everOwnedByCacheManager;
        float fontSize;
        IntPtr hFont;
        int lineSpacing;
        IntUnsafeNativeMethods.LOGFONT logFont;
        bool ownedByCacheManager;
        bool ownHandle;
        FontStyle style;

        private Font(IntUnsafeNativeMethods.LOGFONT lf, bool createHandle)
        {
            this.fontSize = -1f;
            this.logFont = lf;
            if (this.logFont.lfFaceName == null)
            {
                this.logFont.lfFaceName = "Microsoft Sans Serif";
            }
            this.style = FontStyle.Regular;
            if (lf.lfWeight == 700)
            {
                this.style |= FontStyle.Bold;
            }
            if (lf.lfItalic == 1)
            {
                this.style |= FontStyle.Italic;
            }
            if (lf.lfUnderline == 1)
            {
                this.style |= FontStyle.Underline;
            }
            if (lf.lfStrikeOut == 1)
            {
                this.style |= FontStyle.Strikeout;
            }
            if (createHandle)
            {
                this.CreateFont();
            }
        }

        Graphics _measurementGraphics;
        public Font(string faceName, float size, FontStyle style, byte charSet, int escapement, Graphics measurementGraphics)
        {
            _measurementGraphics = measurementGraphics;
            this.fontSize = -1f;
            this.logFont = new IntUnsafeNativeMethods.LOGFONT();
            int num = (int)Math.Round((double)((_measurementGraphics.DeviceContext.DpiY * size) / 72f));
            this.logFont.lfHeight = -num;
            this.logFont.lfFaceName = (faceName != null) ? faceName : "Microsoft Sans Serif";
            this.logFont.lfCharSet = charSet;
            this.logFont.lfOutPrecision = 4;
            this.logFont.lfQuality = 0;
            this.logFont.lfWeight = ((style & FontStyle.Bold) == FontStyle.Bold) ? 700 : 400;
            this.logFont.lfItalic = ((style & FontStyle.Italic) == FontStyle.Italic) ? ((byte)1) : ((byte)0);
            this.logFont.lfUnderline = ((style & FontStyle.Underline) == FontStyle.Underline) ? ((byte)1) : ((byte)0);
            this.logFont.lfStrikeOut = ((style & FontStyle.Strikeout) == FontStyle.Strikeout) ? ((byte)1) : ((byte)0);
            this.logFont.lfEscapement = escapement;
            this.style = style;
            this.CreateFont();
        }

        IntUnsafeNativeMethods.DRAWTEXTPARAMS _textMargins = null;
        public IntUnsafeNativeMethods.DRAWTEXTPARAMS GetTextMargins(TextPaddingOptions textPadding)
        {
            if (_textMargins != null)
                return _textMargins;
            else
            {
                int leftMargin = 0;
                int rightMargin = 0;
                float overhangPadding = 0f;
                switch (textPadding)
                {
                    case TextPaddingOptions.GlyphOverhangPadding:
                        overhangPadding = this.GetOverhangPadding();
                        leftMargin = (int)Math.Ceiling((double)overhangPadding);
                        rightMargin = (int)Math.Ceiling((double)(overhangPadding * 1.5f));
                        break;

                    case TextPaddingOptions.LeftAndRightPadding:
                        overhangPadding = this.GetOverhangPadding();
                        leftMargin = (int)Math.Ceiling((double)(2f * overhangPadding));
                        rightMargin = (int)Math.Ceiling((double)(overhangPadding * 2.5f));
                        break;
                }
                return _textMargins = new IntUnsafeNativeMethods.DRAWTEXTPARAMS(leftMargin, rightMargin);
            }
        }
        public float GetOverhangPadding()
        {

            return ((float)Height) / 6f;

        }

        public object Clone()
        {
            return new Font(this.logFont, true);
        }

        private void CreateFont()
        {
            this.hFont = IntUnsafeNativeMethods.CreateFontIndirect(this.logFont);
            if (this.hFont == IntPtr.Zero)
            {
                this.logFont.lfFaceName = "Microsoft Sans Serif";
                this.logFont.lfOutPrecision = 7;
                this.hFont = IntUnsafeNativeMethods.CreateFontIndirect(this.logFont);
            }
            IntUnsafeNativeMethods.GetObject(new HandleRef(this, this.hFont), this.logFont);
            this.ownHandle = true;
        }

        public void Dispose()
        {
            this.Dispose(true);
        }

        internal void Dispose(bool disposing)
        {
            bool flag = false;
            if ((this.ownHandle && (!this.ownedByCacheManager || !disposing)) && ((this.everOwnedByCacheManager || !disposing) || !DeviceContext.IsFontInUse(this)))
            {
                IntUnsafeNativeMethods.DeleteObject(new HandleRef(this, this.hFont));
                this.hFont = IntPtr.Zero;
                this.ownHandle = false;
                flag = true;
            }
            if (disposing && (flag || !this.ownHandle))
            {
                GC.SuppressFinalize(this);
            }
        }

        public override bool Equals(object font)
        {
            Font font2 = font as Font;
            if (font2 != null)
            {
                if (font2 == this)
                {
                    return true;
                }
                if (((this.Name == font2.Name) && (this.LogFontHeight == font2.LogFontHeight)) && ((this.Style == font2.Style) && (this.CharSet == font2.CharSet)) && (this.logFont.lfEscapement == font2.logFont.lfEscapement))
                {
                    return true;
                }
            }
            return false;
        }

        ~Font()
        {
            this.Dispose(false);
        }

        public static Font FromFont(System.Drawing.Font font)
        {
            return FromFont(font, 0, Graphics.MeasurementGraphics);
        }
        public static Font FromFont(System.Drawing.Font font, int escapement, Graphics measurementGraphics)
        {
            var faceName = string.IsNullOrEmpty(font.OriginalFontName) ? font.Name : font.OriginalFontName;
            if (((faceName != null) && (faceName.Length > 1)) && (faceName[0] == '@'))
            {
                faceName = faceName.Substring(1);
            }

            return new Font(faceName, font.SizeInPoints,font.Style, font.GdiCharSet, escapement, measurementGraphics);
        }

        public override int GetHashCode()
        {
            return ((((((int)this.Style) << 13) | (((int)this.Style) >> 0x13)) ^ ((this.CharSet << 0x1a) | (this.CharSet >> 6))) ^ ((int)((((uint)this.Size) << 7) | (((uint)this.Size) >> 0x19))));
        }

        byte CharSet
        {
            get
            {
                return this.logFont.lfCharSet;
            }
        }

        public int Height
        {
            get
            {
                if (this.lineSpacing == 0)
                {
                    Graphics measurementGraphics = Graphics.MeasurementGraphics;
                    measurementGraphics.DeviceContext.SelectFont(this);
                    IntUnsafeNativeMethods.TEXTMETRIC textMetrics = measurementGraphics.GetTextMetrics();
                    this.lineSpacing = textMetrics.tmHeight;
                }
                return this.lineSpacing;
            }
        }

        public IntPtr Hfont
        {
            get
            {
                return this.hFont;
            }
        }

        int LogFontHeight
        {
            get
            {
                return this.logFont.lfHeight;
            }
        }

        string Name
        {
            get
            {
                return this.logFont.lfFaceName;
            }
        }

        public bool OwnedByCacheManager
        {
            get
            {
                return this.ownedByCacheManager;
            }
            set
            {
                if (value)
                {
                    this.everOwnedByCacheManager = true;
                }
                this.ownedByCacheManager = value;
            }
        }

        float Size
        {
            get
            {
                if (this.fontSize < 0f)
                {
                    Graphics measurementGraphics = _measurementGraphics;
                    measurementGraphics.DeviceContext.SelectFont(this);
                    IntUnsafeNativeMethods.TEXTMETRIC textMetrics = measurementGraphics.GetTextMetrics();
                    int num = (this.logFont.lfHeight > 0) ? textMetrics.tmHeight : (textMetrics.tmHeight - textMetrics.tmInternalLeading);
                    this.fontSize = (num * 72f) / ((float)measurementGraphics.DeviceContext.DpiY);
                }
                return this.fontSize;
            }
        }

        public int AverageCharWidth
        {
            get
            {
                _measurementGraphics.DeviceContext.SelectFont(this);
                IntUnsafeNativeMethods.TEXTMETRIC textMetrics = _measurementGraphics.GetTextMetrics();
                return textMetrics.tmAveCharWidth;
            }
        }

        FontStyle Style
        {
            get
            {
                return this.style;
            }
        }

        [ThreadStatic]
        static int currentIndex;

        [ThreadStatic]
        static List<KeyValuePair<System.Drawing.Font, Font>> windowsFontCache;

        public static Font GetFontWithCaching(System.Drawing.Font font)
        {
            if (font == null)
            {
                return null;
            }
            int num = 0;
            int currentIndex = Font.currentIndex;
            while (num < WindowsFontCache.Count)
            {
                KeyValuePair<System.Drawing.Font, Font> pair2 = WindowsFontCache[currentIndex];
                if (pair2.Key.Equals(font) && pair2.Key.OriginalFontName == font.OriginalFontName)
                    return WindowsFontCache[currentIndex].Value;
                currentIndex--;
                num++;
                if (currentIndex < 0)
                {
                    currentIndex = 9;
                }
            }
            Font font3 = FromFont(font);
            KeyValuePair<System.Drawing.Font, Font> item = new KeyValuePair<System.Drawing.Font, Font>(font, font3);
            Font.currentIndex++;
            if (Font.currentIndex == 10)
            {
                Font.currentIndex = 0;
            }
            if (WindowsFontCache.Count != 10)
            {
                font3.OwnedByCacheManager = true;
                WindowsFontCache.Add(item);
                return font3;
            }
            Font wf = null;
            bool flag = false;
            int num3 = Font.currentIndex;
            int num4 = num3 + 1;
            while (!flag)
            {
                if (num4 >= 10)
                {
                    num4 = 0;
                }
                if (num4 == num3)
                {
                    flag = true;
                }
                KeyValuePair<System.Drawing.Font, Font> pair4 = WindowsFontCache[num4];
                wf = pair4.Value;
                if (!DeviceContext.IsFontInUse(wf))
                {
                    Font.currentIndex = num4;
                    flag = true;
                    break;
                }
                num4++;
                wf = null;
            }
            if (wf != null)
            {
                WindowsFontCache[Font.currentIndex] = item;
                font3.OwnedByCacheManager = true;
                wf.OwnedByCacheManager = false;
                wf.Dispose();
                return font3;
            }
            font3.OwnedByCacheManager = false;
            return font3;
        }

        static List<KeyValuePair<System.Drawing.Font, Font>> WindowsFontCache
        {
            get
            {
                if (windowsFontCache == null)
                {
                    currentIndex = -1;
                    windowsFontCache = new List<KeyValuePair<System.Drawing.Font, Font>>(10);
                }
                return windowsFontCache;
            }
        }

        public SizeF AverageCharSize
        {
            get
            {
                _measurementGraphics.DeviceContext.SelectFont(this);
                var textMetrics = _measurementGraphics.GetTextMetrics();
                return new SizeF(textMetrics.tmAveCharWidth, textMetrics.tmHeight);
            }
        }
    }
}
