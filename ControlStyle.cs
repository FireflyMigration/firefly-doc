using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using Firefly.Box;
using Firefly.Box.UI;
using WizardOfOz.Witch.Printing;

namespace WizardOfOz.Witch.UI
{
    interface ControlStyleInterface
    {
        bool CanBeTransparent();
        Color GetBackground(Color color, bool enabled, bool allowFixedColorForDisabled);
        Color GetForeground(Color color);
        void DrawBorder(BorderDrawer drawer,Color backgroundColor);
        void HowToFitARectangle(OptionsForFittingARectangle options);
        bool IsShaded();
        Color Top3dColor();
        Color Bottom3dColor();
    }
    interface BorderDrawer
    {
        void DrawBorderAcordingTo3DPen();
        void DrawBorderAcordingToColorAndBorderSettings();

        Rectangle BorderRectangle { get; }
        void DrawRectangle(Color color, Rectangle rectangle);
        void DrawControl3DBorder(Border3DStyle border3DStyle);
        void DrawIfBorderIsNeeded(Action<BorderDrawer> drawBorder);
    }
    interface OptionsForFittingARectangle
    {
        void AccordingToBorder();
        void AccordingToDefaultLineWidth();
        void Manually(int addToLeft, int addToTop, int subtractFromRight, int subtractFromBottom);
    }


    class FlatControlStyle : ControlStyleInterface
    {

        public bool CanBeTransparent()
        {
            return true;
        }

        public Color GetBackground(Color color, bool enabled, bool allowFixedColorForDisabled)
        {
            return color;
        }

        public Color GetForeground(Color color)
        {
            return color;
        }

        public void DrawBorder(BorderDrawer drawer, Color backgroundColor)
        {
            drawer.DrawBorderAcordingToColorAndBorderSettings();
        }

        public void HowToFitARectangle(OptionsForFittingARectangle options)
        {
            options.AccordingToBorder();
        }

        public bool IsShaded()
        {
            return false;
        }
        public Color Top3dColor()
        {
            return Color.Black;
        }

        public Color Bottom3dColor()
        {
            return Color.Black;
        }
    }

    class Ugly3DControlStyle : ControlStyleInterface
    {
        public bool CanBeTransparent()
        {
            return false;
        }
        public Color GetBackground(Color color, bool enabled, bool allowFixedColorForDisabled)
        {
            return System.Drawing.SystemColors.Control;
        }

        public Color GetForeground(Color color)
        {
            return color;
        }

        public void DrawBorder(BorderDrawer drawer, Color backgroundColor)
        {
            drawer.DrawBorderAcordingTo3DPen();
        }

        public void HowToFitARectangle(OptionsForFittingARectangle options)
        {
            options.AccordingToDefaultLineWidth();
        }

        public bool IsShaded()
        {
            return true;
        }

        public Color Top3dColor()
        {
            return SystemColors.ButtonHighlight;
        }

        public Color Bottom3dColor()
        {
            return SystemColors.ButtonShadow;
        }
    }
    class UglyControlStyleWithoutFixedBackColor : StyleDelegator
    {
        public UglyControlStyleWithoutFixedBackColor(ControlStyleInterface style)
            : base(style)
        {
        }
        public override bool CanBeTransparent()
        {
            return true;
        }
        public override Color GetBackground(Color color, bool enabled, bool allowFixedColorForDisabled)
        {
            return color;
        }
    }

    class SunkenControlStyle : ControlStyleInterface
    {
        public bool CanBeTransparent()
        {
            return false;
        }

        public Color GetBackground(Color color, bool enabled, bool allowFixedColorForDisabled)
        {
            return System.Drawing.SystemColors.Control;
        }

        public Color GetForeground(Color color)
        {
            return color;
        }

        public void DrawBorder(BorderDrawer drawer, Color backgroundColor)
        {
            drawer.DrawBorderAcordingTo3DPen();
        }

        public void HowToFitARectangle(OptionsForFittingARectangle options)
        {
            options.AccordingToDefaultLineWidth();
        }

        public bool IsShaded()
        {
            return true;
        }
        public Color Top3dColor()
        {
            return SystemColors.ButtonShadow;
        }
        public Color Bottom3dColor()
        {
            return SystemColors.ButtonHighlight;
        }
    }
    class StyleDelegator : ControlStyleInterface
    {
        ControlStyleInterface _style;

        public virtual bool CanBeTransparent()
        {
            return _style.CanBeTransparent();
        }

        public virtual Color GetBackground(Color color, bool enabled, bool allowFixedColorForDisabled)
        {
            return _style.GetBackground(color, enabled, allowFixedColorForDisabled);
        }

        public virtual Color GetForeground(Color color)
        {
            return _style.GetForeground(color);
        }

        public virtual void DrawBorder(BorderDrawer drawer, Color backgroundColor)
        {
            _style.DrawBorder(drawer,backgroundColor);
        }

        public virtual void HowToFitARectangle(OptionsForFittingARectangle options)
        {
            _style.HowToFitARectangle(options);
        }

        public bool IsShaded()
        {
            return _style.IsShaded();
        }

        public Color Top3dColor()
        {
            return _style.Top3dColor();
        }

        public Color Bottom3dColor()
        {
            return _style.Bottom3dColor();
        }

        public StyleDelegator(ControlStyleInterface style)
        {
            _style = style;
        }
    }

    class StandardControlStyleWithoutFixedBackColor : StyleDelegator
    {
        public StandardControlStyleWithoutFixedBackColor(ControlStyleInterface style)
            : base(style)
        {
        }
        public override Color GetBackground(Color color, bool enabled, bool allowFixedColorForDisabled)
        {
            return (enabled ? color : System.Drawing.SystemColors.Control);
        }
    }
    class StandardControlStyleWithoutFixedBackColorAndWithoutFixedReadonlyBackColor : StyleDelegator
    {
        public StandardControlStyleWithoutFixedBackColorAndWithoutFixedReadonlyBackColor(ControlStyleInterface style)
            : base(style)
        {
        }
        public override Color GetBackground(Color color, bool enabled, bool allowFixedColorForDisabled)
        {
            return color;
        }
    }

    class StandartControlStyle : ControlStyleInterface
    {
        public bool CanBeTransparent()
        {
            return true;
        }
        public Color GetBackground(Color color, bool enabled, bool allowFixedColorForDisabled)
        {
            return (enabled ? System.Drawing.SystemColors.Window : System.Drawing.SystemColors.Control);
        }

        public Color GetForeground(Color color)
        {
            return color;
        }

        public void DrawBorder(BorderDrawer drawer, Color backgroundColor)
        {
            if (System.Windows.Forms.Application.RenderWithVisualStyles)
            {
                Rectangle r = new Rectangle(drawer.BorderRectangle.X, drawer.BorderRectangle.Y, drawer.BorderRectangle.Width - 1, drawer.BorderRectangle.Height - 1);
                drawer.DrawRectangle(new VisualStyleRenderer(VisualStyleElement.TextBox.TextEdit.Normal).GetColor(ColorProperty.BorderColor), r);
                r.Inflate(-1, -1);
                DrawInnerControlRectangle(drawer, r, new VisualStyleRenderer(VisualStyleElement.TextBox.TextEdit.Normal).GetColor(ColorProperty.FillColor));
            }
            else
                drawer.DrawControl3DBorder(System.Windows.Forms.Border3DStyle.Sunken);
        }

        internal static void DrawInnerControlRectangle(BorderDrawer drawer, Rectangle r,Color color)
        {
            drawer.DrawRectangle(color, r);
        }

        public void HowToFitARectangle(OptionsForFittingARectangle options)
        {
            options.Manually(2, 2, 2, 2);
        }

        public bool IsShaded()
        {
            return true;
        }
        public Color Top3dColor()
        {
            return SystemColors.ButtonHighlight;
        }
        public Color Bottom3dColor()
        {
            return SystemColors.ButtonShadow;
        }
    }
    internal class InnerBorderInStandardStyleClass : ControlStyleInterface
    {
        private ControlStyleInterface controlStyle;

        public InnerBorderInStandardStyleClass(ControlStyleInterface controlStyle)
        {
            this.controlStyle = controlStyle;
        }

        public Color Bottom3dColor()
        {
            return controlStyle.Bottom3dColor();
        }

        public bool CanBeTransparent()
        {
            return controlStyle.CanBeTransparent();
        }

        public void DrawBorder(BorderDrawer drawer,Color backgroundColor)
        {
            if (System.Windows.Forms.Application.RenderWithVisualStyles)
            {
                Rectangle r = new Rectangle(drawer.BorderRectangle.X, drawer.BorderRectangle.Y, drawer.BorderRectangle.Width - 1, drawer.BorderRectangle.Height - 1);
                drawer.DrawRectangle(new VisualStyleRenderer(VisualStyleElement.TextBox.TextEdit.Normal).GetColor(ColorProperty.BorderColor), r);
                r.Inflate(-1, -1);
                StandartControlStyle.DrawInnerControlRectangle(drawer, r, backgroundColor);
            }
            else
                this.controlStyle.DrawBorder(drawer,backgroundColor);
        }

        public Color GetBackground(Color color, bool enabled, bool allowFixedColorForDisabled)
        {
            return controlStyle.GetBackground(color, enabled, allowFixedColorForDisabled);
        }

        public Color GetForeground(Color color)
        {
            return controlStyle.GetForeground(color);
        }

        public void HowToFitARectangle(OptionsForFittingARectangle options)
        {
            controlStyle.HowToFitARectangle(options);
        }

        public bool IsShaded()
        {
            return controlStyle.IsShaded();
        }

        public Color Top3dColor()
        {
            return controlStyle.Top3dColor();
        }
    }

    internal class FixedDisabledReadonlyBackColorForFlatStyleClassNonTransparent : ControlStyleInterface
    {
        private ControlStyleInterface controlStyle;

        public FixedDisabledReadonlyBackColorForFlatStyleClassNonTransparent(ControlStyleInterface controlStyle)
        {
            this.controlStyle = controlStyle;
        }

        public Color Bottom3dColor()
        {
            return controlStyle.Bottom3dColor();
        }

        public bool CanBeTransparent()
        {
            return controlStyle.CanBeTransparent();
        }

        public void DrawBorder(BorderDrawer drawer, Color backgroundColor)
        {
            controlStyle.DrawBorder(drawer,backgroundColor);
        }

        public Color GetBackground(Color color, bool enabled, bool allowFixedColorForDisabled)
        {
            if (allowFixedColorForDisabled && !enabled && color!=Color.Transparent)
                return SystemColors.Control;
            return controlStyle.GetBackground(color, enabled, allowFixedColorForDisabled);
        }

        public Color GetForeground(Color color)
        {
            return controlStyle.GetForeground(color);
        }

        public void HowToFitARectangle(OptionsForFittingARectangle options)
        {
            controlStyle.HowToFitARectangle(options);
        }

        public bool IsShaded()
        {
            return controlStyle.IsShaded();
        }

        public Color Top3dColor()
        {
            return controlStyle.Top3dColor();
        }
    }
}
