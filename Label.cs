using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.Design;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.Designer;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;
using System.Windows.Forms.VisualStyles;

namespace Firefly.Box.UI
{
    /// <summary>
    /// Represents a standard Windows label. 
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]
    [ToolboxBitmap(typeof(System.Windows.Forms.Label))]
#if NET6_0_OR_GREATER
    [System.ComponentModel.Designer(nameof(TextActionDesigner))]
#else
    [System.ComponentModel.Designer(typeof(TextActionDesigner))]
#endif
    public class Label : TextControlBase
    {
        internal override ControlStyleInterface CreateStyleFrom(ControlStyle style)
        {
            var b = base.CreateStyleFrom(style);
            if (style == ControlStyle.Standard)
                return new myStandardStyle(b);
            return b;
        }

        class myStandardStyle : StyleDelegator
        {
            public myStandardStyle(ControlStyleInterface decorated) : base(decorated)
            {

            }

            public void DrawBorder(BorderDrawer drawer, Color backgroundColor)
            {
                if (System.Windows.Forms.Application.RenderWithVisualStyles)
                {
                    var r = new Rectangle(drawer.BorderRectangle.X + 1, drawer.BorderRectangle.Y + 1, drawer.BorderRectangle.Width - 2, drawer.BorderRectangle.Height - 2);
                    drawer.DrawRectangle(new VisualStyleRenderer(VisualStyleElement.TextBox.TextEdit.Normal).GetColor(ColorProperty.FillColor), r);
                    r.Offset(-1, -1);
                    drawer.DrawRectangle(new VisualStyleRenderer(VisualStyleElement.TextBox.TextEdit.Normal).GetColor(ColorProperty.BorderColor), r);
                }
                else
                    drawer.DrawControl3DBorder(System.Windows.Forms.Border3DStyle.Sunken);
            }
        }


        protected override System.Drawing.Size DefaultSize
        {
            get
            {
                return TextBox._defaultSize;
            }
        }

        internal override bool HasTextByDefault()
        {
            return true;
        }
        internal override ControlStyle _GetDefaultControlStyle()
        {
            return ControlStyle.Flat;
        }
        [Doc.AutoSize]
        public void ResizeToFitContent()
        {
            Size = MeasureString(_GetTextPropertyValue());
        }


        bool _useRtf = false;

        [Doc.PropertyDocumentation("if the label should display rich text data.")]
        public bool UseRtf { get { return _useRtf; } set { _useRtf = value; DoInvalidate(); } }

        string _rtf = "";
        [Doc.PropertyDocumentation("this <This/> rich text data")]
#if NET6_0_OR_GREATER
        [Editor(nameof(RtfDesignerEditor), typeof(System.Drawing.Design.UITypeEditor))]
#else
        [Editor(typeof(RtfDesignerEditor), typeof(System.Drawing.Design.UITypeEditor))]
#endif
        public string Rtf { get { return _rtf; } set { _rtf = value; DoInvalidate(); } }
        public event BindingEventHandler<StringBindingEventArgs> BindRtf
        {
            add { _binding.Add("Rtf", () => Rtf, x => Rtf = x, value, false); }
            remove { _binding.Remove("Rtf", value); }
        }
        internal override bool _UseRtf()
        {
            return _useRtf;
        }

        internal override string _GetRtf()
        {
            return _rtf;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {

            }
            base.Dispose(disposing);
        }

        internal override ControlLayer _GetLayer()
        {
            return _useRtf ? NormalControlLayer.Instance : base._GetLayer();
        }
    }

    class RtfDesignerEditor : UITypeEditor
    {
        public override bool IsDropDownResizable
        {
            get
            {
                return true;
            }
        }

        public override object EditValue(System.ComponentModel.ITypeDescriptorContext context, IServiceProvider provider, object value)
        {
            return RtfDesignerEditorImpl.EditValue(context, provider, value);
        }
        public override UITypeEditorEditStyle GetEditStyle(System.ComponentModel.ITypeDescriptorContext context)
        {
            return UITypeEditorEditStyle.Modal;
        }
    }
}