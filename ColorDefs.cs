using System;
using System.ComponentModel;
using System.Drawing;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.GDI;
using WizardOfOz.Witch.UI;
using Graphics = Firefly.Box.UI.GDI.Graphics;


namespace Firefly.Box.UI
{
    /// <summary>
    /// Represents a color scheme that contains a <see cref="ForeColor"/> and a <see cref="BackColor"/>.
    /// </summary>
    /// <remarks>
    /// When applied to a control using the <see cref="ControlBase"/>.<see cref="ColorScheme"/> property, the control's ForeColor and BackColor changes according to the values of this <This/>
    /// </remarks>
    [TypeDescriptionProvider(typeof(ValueInheritanceTypeDescriptionProvider))]
    [ToolboxBitmap(typeof(ColorScheme))]
    [System.ComponentModel.DesignerCategory("Component")]

    public class ColorScheme : System.ComponentModel.IComponent
    {
        static ColorScheme()
        {
            using (System.Windows.Forms.Control c = new System.Windows.Forms.Control())
            {
                _default = new ColorScheme(c.ForeColor, c.BackColor);
            }
        }

        System.Drawing.Color _foreColor;
        System.Drawing.Color _backColor;
        public ColorScheme(System.Drawing.Color foreColor, System.Drawing.Color backColor)
        {
            _foreColor = foreColor;
            _backColor = backColor;
        }


        internal static readonly ColorScheme _default;
        ISite _site;


        public ColorScheme()
            : this(Color.Black, Color.White)
        {
        }
        public ColorScheme(IContainer container)
            : this()
        {
            container.Add(this);
        }

        internal delegate void ApplyToDelegate(System.Drawing.Color backColor, System.Drawing.Color forColor);

        public Color ForeColor
        {
            get { return _foreColor; }
            set { _foreColor = value; }
        }

        public Color BackColor
        {
            get
            {
                if (TransparentBackground)
                    return Color.Transparent;
                return _backColor;
            }
            set { _backColor = value; }
        }
        public bool TransparentBackground { get; set; }

        internal bool TransperentBackground()
        {
            return Graphics.IsTransperantOrEmpty(BackColor);
        }
        internal static SchemeHelper<ColorScheme> Create(SchemaHelperProperty<Color> foreColorProp, SchemaHelperProperty<Color> backColorProp, string foreColorName, string backColorName)
        {
            return Create(foreColorProp, backColorProp, foreColorName, backColorName, "ColorScheme");
        }
        class GotForeColor : SchemeHelper<ColorScheme>.SendSchemeValueToDelegate<Color>
        {
            public static GotForeColor Instance = new GotForeColor();
            public Color Send(ColorScheme schema)
            {
                return schema.ForeColor;
            }
        }
        class GotBackColor : SchemeHelper<ColorScheme>.SendSchemeValueToDelegate<Color>
        {
            public static GotBackColor Instance = new GotBackColor();
            public Color Send(ColorScheme schema)
            {
                return schema.BackColor;
            }
        }
        internal static SchemeHelper<ColorScheme> Create(SchemaHelperProperty<Color> foreColorProp, SchemaHelperProperty<Color> backColorProp, string foreColorName, string backColorName, string schemaPropertyName)
        {
            SchemeHelper<ColorScheme> result = new SchemeHelper<ColorScheme>(_default, schemaPropertyName, _default);
            result.Add(foreColorProp, foreColorName, GotForeColor.Instance);
            if (backColorProp != null)
                result.Add(backColorProp, backColorName, GotBackColor.Instance);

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
        }

        internal Color GetBackThatIsNotTransparent()
        {
            if (_backColor == Color.Transparent)
                return SystemColors.Control;
            else
                return _backColor;
        }

        internal Color GetBackColorIgnoreTransparentBackground()
        {
            return _backColor;
        }
    }
}