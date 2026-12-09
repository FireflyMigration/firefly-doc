using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Firefly.Box.UI.GDI;

namespace Firefly.Box.UI
{
    class NonTrueTypeFontHelper
    {
        Control _c;
        Action<bool> _setUserPaintStyle;
        public NonTrueTypeFontHelper(Control control, Action<bool> setUserPaintStyle)
        {
            _c = control;
            _setUserPaintStyle = setUserPaintStyle;
        }

        Font _nonTrueTypeFont = null;
        
        void WrapFontChange(System.Drawing.Font newFont, Action a)
        {
            if (_nonTrueTypeFont != null)
            {
                _nonTrueTypeFont.Dispose();
                _nonTrueTypeFont = null;
            }

            if (!_c.IsHandleCreated ||newFont==null|| newFont.Name == newFont.OriginalFontName)
            {
                a();
            }
            else
            {
                _setUserPaintStyle(true);
                try
                {
                    a();
                }
                finally
                {
                    _setUserPaintStyle(false);
                }
                _nonTrueTypeFont = Firefly.Box.UI.GDI.Font.GetFontWithCaching(_c.Font);
                SendMessage(new HandleRef(this, _c.Handle), 0x30, _nonTrueTypeFont.Hfont, IntPtr.Zero);
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        static extern IntPtr SendMessage(HandleRef hWnd, int msg, IntPtr wParam, IntPtr lParam);
        
        public void Dispose()
        {
            if (_nonTrueTypeFont != null)
            {
                _nonTrueTypeFont.Dispose();
                _nonTrueTypeFont = null;
            }
        }

        public void FontPropertySet(System.Drawing.Font value, Action callBase)
        {
            WrapFontChange(value, callBase);
        }

        public void OnHandleCreated(Action callBase)
        {
            WrapFontChange(_c.Font, callBase);
        }

        public void OnFontChanged(Action callBase)
        {
            WrapFontChange(_c.Font, callBase);
        }
    }
}
