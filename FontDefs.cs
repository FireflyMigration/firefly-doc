using System;
using System.ComponentModel;
using System.Drawing;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.UI
{
    /// <summary>
    /// Represents a font scheme that contains a <see cref="Font"/> and a <see cref="TextAngle"/>
    /// </summary>
    ///<remarks>
    /// When applied to a control using the <see cref="ControlBase"/>.<see cref="FontScheme"/> property, the control's Font and TextAngle changes according to the values of this <This/>
    /// </remarks>
    [TypeDescriptionProvider(typeof(ValueInheritanceTypeDescriptionProvider))]
    [System.ComponentModel.DesignerCategory("Component")]
    [ToolboxBitmap(typeof(FontScheme))]
    public class FontScheme : System.ComponentModel.IComponent
    {
        static System.Drawing.Font _defaultFont = System.Drawing.SystemFonts.DefaultFont;
        System.Drawing.Font _myFont = _defaultFont;
        int _direction = 0;
        static FontScheme()
        {
            using (System.Windows.Forms.Control c = new System.Windows.Forms.Control())
            {
                _default = new FontScheme();
                _default.Font = c.Font;
                c.Dispose();
            }
        }
        public FontScheme()
        {
        }

        static readonly FontScheme _default;
        ISite _site;


        internal void ApplyTo(System.Windows.Forms.Control control)
        {
            control.Font = _myFont;
        }
        public System.Drawing.Font Font
        {
            get { return _myFont; }
            set { _myFont = value; }
        }

        public int TextAngle
        {
            get { return _direction; }
            set { _direction = value; }
        }

        public static implicit operator System.Drawing.Font(FontScheme f)
        {
            return f._myFont;
        }

        class GetFont : SchemeHelper<FontScheme>.SendSchemeValueToDelegate<Font>
        {
            public static GetFont Instance = new GetFont();
            public Font Send(FontScheme schema)
            {
                return schema.Font;
            }
        }
        class GetAngle : SchemeHelper<FontScheme>.SendSchemeValueToDelegate<int>
        {
            public static GetAngle Instance = new GetAngle();
            public int Send(FontScheme schema)
            {
                return schema.TextAngle;
            }
        }
        internal static SchemeHelper<FontScheme> Create(SchemaHelperProperty<Font> font, SchemaHelperProperty<int> angle)
        {
            SchemeHelper<FontScheme> result = new SchemeHelper<FontScheme>(FontScheme._default, "FontScheme", FontScheme._default);
            result.Add<Font>(font, "Font", GetFont.Instance);
                
            if (angle != null)
                result.Add<int>(angle, "TextAngle", GetAngle.Instance);
            return result;
        }

        public event EventHandler Disposed;
        public ISite Site
        {
            get { return _site; }
            set { _site = value; }
        }

        public void Dispose()
        {
            if (Disposed != null)
                Disposed(this, new EventArgs());
            _myFont.Dispose();
            
        }
    }
}

