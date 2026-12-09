using System;
using Firefly.Box.Printing.Advanced;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.Designer;
using WizardOfOz.Witch.Printing;
using System.Drawing;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.UI
{
    /// <summary>
    /// Specifies the position of the image on the control.
    /// </summary>
    public enum ImageLayout
    {
        /// <summary>
        /// The image is left-aligned at the top across the control's client rectangle.
        /// </summary>
        None,
        /// <summary>
        /// The image is tiled across the control's client rectangle.
        /// </summary>
        Tile,
        /// <summary>
        /// The image is stretched across the control's client rectangle.
        /// </summary>
        Stretch,
        /// <summary>
        /// The image is scaled to fit the control's client rectangle.
        /// </summary>
        ScaleToFit,
        /// <summary>
        /// The image is scaled to fill the control's client rectangle.
        /// </summary>
        ScaleToFill
    }

    /// <summary>
    /// Represents a Windows control that displays a frame around a group of controls with an optional caption
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]
#if NET6_0_OR_GREATER
    [System.ComponentModel.Designer(nameof(TextActionDesigner))]
#else
    [System.ComponentModel.Designer(typeof(TextActionDesigner))]
#endif
    [ToolboxBitmap(typeof(System.Windows.Forms.GroupBox))]
    public class GroupBox : TextControlBase
    {
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        [Doc.PropertyDocumentation]
        public int LineWidth { get { return base.internalLineWidth; } set { base.internalLineWidth = value; } }
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        [Doc.PropertyDocumentation]
        public System.Drawing.Drawing2D.DashStyle LineDashStyle { get { return base.InternalLineDashStyle; } set { base.InternalLineDashStyle = value; } }

        internal override void _StyleChanged()
        {
            RecreateHandle();
        }
        internal override bool _IsResponsibleForTabIndexOfAttachedControls()
        {
            return ContainerForAutoTabOrder;
        }
        public bool ContainerForAutoTabOrder {

            get;set;
        }

        internal override bool HasTextByDefault()
        {
            return true;
        }

        protected override System.Drawing.Size DefaultSize
        {
            get { return new System.Drawing.Size(200, 100); }
        }

        internal override ControlStyle _GetDefaultControlStyle()
        {
            return ControlStyle.Sunken;
        }

        internal override Color _GetDefaultForeColor()
        {
            if (UseVisualStyles)
                return
                    new System.Windows.Forms.VisualStyles.VisualStyleRenderer(
                        System.Windows.Forms.VisualStyles.VisualStyleElement.Button.GroupBox.Normal).GetColor(
                        System.Windows.Forms.VisualStyles.ColorProperty.TextColor);

            else
                return SystemColors.ControlText;
        }

        Color GetBorderColorForStandartStyle()
        {
            if (UseVisualStyles)
                return
                    new System.Windows.Forms.VisualStyles.VisualStyleRenderer(
                        System.Windows.Forms.VisualStyles.VisualStyleElement.Button.GroupBox.Normal).GetColor(
                        System.Windows.Forms.VisualStyles.ColorProperty.BorderColorHint);

            else
                return SystemColors.ControlDark;
        }
        public virtual bool ForceTransparentBackgroundOnStandardStyle { get; set; }
        internal override bool _ContainsTransparentParts()
        {
            if (Style == ControlStyle.Standard && ForceTransparentBackgroundOnStandardStyle)
                return true;
            return base._ContainsTransparentParts();
        }

        bool _topMarginWhenTextIsEmpty;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public bool TopMarginWhenTextIsEmpty { get { return _topMarginWhenTextIsEmpty; } set { _topMarginWhenTextIsEmpty = value; DoInvalidate(); } }

        internal override void _InternalAddItemTo(AdvancedPrinter p, Rectangle a, PaintingHelper paintingHelper)
        {
            bool line3d = Style == ControlStyle.Standard;
            var text = _GetText() ?? "";
            TextDrawer t = GetTextDrawer(text, paintingHelper);
            int width = Width;
            Size textSize = new Size(0, 0);

            var textWidthOfset = 0;
            if (text.Length > 0)
            {
                textSize = t.MeasureString(p, width);
                TextDrawer tempSize = GetTextDrawer("a", paintingHelper);
                textWidthOfset = tempSize.MeasureString(p, 20).Width - 2;
            }
            var textSpacing = line3d ? textWidthOfset / 2 + 1 : 1;

            WizardOfOz.Witch.Printing.BorderAnd3dDrawer border =
                new BorderAnd3dDrawer(line3d ? (ControlStyleInterface)(new FlatControlStyle()) : GetStyle(),
                                      line3d ? ControlBorderStyle.Thin : ControlBorderStyle.None,
                                      paintingHelper.GetColor(), Enabled, BackgroundPaintManager.Instance);
            LineDrawer line = paintingHelper.CreateLineDrawer();

            p.Add(a,
                  delegate(IPrinterWriter w, Rectangle area)
                  {
                      var height = System.Math.Min(area.Height, textSize.Height);
                      Rectangle textArea = new Rectangle(area.Left, area.Top, area.Width, height);


                      if (textSize.Width < width - textWidthOfset)
                      {
                          t.DoOnHorizontal(
                              delegate()
                              {
                                  textArea = new Rectangle(area.Left + textWidthOfset + textSpacing, area.Top, textSize.Width, height);
                              },
                              delegate()
                              {
                                  textArea = new Rectangle(area.Left + (area.Width - textSize.Width) / 2, area.Top, textSize.Width, height);
                              },
                              delegate
                              {
                                  textArea = new Rectangle(area.Left + area.Width - textWidthOfset - textSize.Width - textSpacing * 2 + 1, area.Top, textSize.Width, height);
                              }, false);
                      }

                      var c = BackColor;
                      if (Style != ControlStyle.Standard)
                          c = GetStyle().GetBackground(BackColor, Enabled,false);
                      if (ForceTransparentBackgroundOnStandardStyle && Style == ControlStyle.Standard)
                          c = Color.Transparent;
                      _bgPainter.Paint(w, c, area);
                      //w.FillRectangle(c, area);


                      Rectangle textAreaInGraphicsUnit = textArea;
                      t.DrawText(w, textAreaInGraphicsUnit);

                      var topMargin = textAreaInGraphicsUnit.Height / 2;
                      if (topMargin == 0 && TopMarginWhenTextIsEmpty)
                          topMargin = FontHeight / 2;

                      Rectangle borderArea =
                          new Rectangle(area.Left, area.Top + topMargin, area.Width,
                                        area.Height - topMargin);


                      if (GetStyle().IsShaded() && Style != ControlStyle.Standard)
                      {
                          Color topColor = GetStyle().Top3dColor();
                          Color bottomColor = GetStyle().Bottom3dColor();
                          int thinLine = w.GetNormalLineWidth();

                          w.DrawLines(bottomColor, 0,
                                      new Point(borderArea.Right - thinLine, borderArea.Top + thinLine),
                                      new Point(borderArea.Right - thinLine, borderArea.Bottom - thinLine),
                                      new Point(borderArea.Left + thinLine, borderArea.Bottom - thinLine));

                          w.DrawLines(topColor, 0,
                                      new Point(borderArea.Left, borderArea.Bottom),
                                      new Point(borderArea.Left, borderArea.Top),
                                      new Point(textArea.Left + (textArea.Width > 0 ? -1 : 0), borderArea.Top));

                          w.DrawLine(topColor, textArea.Right + (textArea.Width > 0 ? 1 : 0), borderArea.Top, borderArea.Right, borderArea.Top);
                      }

                      if (Style == ControlStyle.Flat)
                      {
                          var offset = line.Width / 2;
                          DrawGroupBoxRectangle(w, line,
                                                new Rectangle(borderArea.Left + offset, borderArea.Top + offset, borderArea.Width - 1 - offset * 2,
                                                              borderArea.Height - 1 - offset * 2),
                                                textArea, textSpacing);
                      }

                      if (line3d)
                      {
                          if (UseVisualStyles)
                          {
                              DrawGroupBoxRectangleWithEdge(w,
                                                            new LineDrawer(GetBorderColorForStandartStyle(), 1,
                                                                           System.Drawing.Drawing2D.DashStyle.Solid),
                                                            new Rectangle(borderArea.Left, borderArea.Top,
                                                                          borderArea.Width - 1,
                                                                          borderArea.Height - 1),
                                                            textArea, textSpacing);
                          }
                          else
                          {
                              Rectangle line3DRect =
                              new Rectangle(borderArea.Left, borderArea.Top,
                                            borderArea.Width - 2,
                                            borderArea.Height - 2);
                              LineDrawer firstLine = new LineDrawer(

                                       SystemColors.ControlDark
                                      ,
                                  1, System.Drawing.Drawing2D.DashStyle.Solid);
                              LineDrawer secondLine = new LineDrawer(
                                       SystemColors.ControlLightLight
                                      ,
                                  1, System.Drawing.Drawing2D.DashStyle.Solid);

                              Rectangle secondBorder = line3DRect;
                              secondBorder.Offset(1, 1);

                              DrawGroupBoxRectangle(w, secondLine, secondBorder, textArea, textSpacing);
                              DrawGroupBoxRectangle(w, firstLine, line3DRect, textArea, textSpacing);
                          }
                      }

                  });

        }

        static void DrawGroupBoxRectangle(IPrinterWriter w, LineDrawer line, Rectangle borderArea, Rectangle textArea, int textSpacing)
        {
            line.DoOnPen(w,
                         delegate(IPen pen)
                         {
                             pen.DrawLines(new PointF[]
                                                   {
                                                       new PointF(textArea.Right + (textArea.Width >0 ? textSpacing:0), borderArea.Top),
                                                       new PointF(borderArea.Right, borderArea.Top),
                                                       new PointF(borderArea.Right, borderArea.Bottom),
                                                       new PointF(borderArea.Left, borderArea.Bottom),
                                                       new PointF(borderArea.Left, borderArea.Top),
                                                       new PointF(textArea.Left + (textArea.Width > 0 ? - textSpacing :0), borderArea.Top)
                                                   }
                                 );
                         });
        }
        static void DrawGroupBoxRectangleWithEdge(IPrinterWriter w, LineDrawer line, Rectangle borderArea, Rectangle textArea, int textSpacing)
        {
            line.DoOnPen(w,
                         delegate(IPen pen)
                         {
                             pen.DrawLines(new PointF[]
                                                   {
                                                       new PointF(textArea.Right + (textArea.Width >0 ? textSpacing:0), borderArea.Top),
                                                       new PointF(borderArea.Right - 3 , borderArea.Top),
                                                       new PointF(borderArea.Right  , borderArea.Top + 3),
                                                       new PointF(borderArea.Right, borderArea.Bottom - 3),
                                                       new PointF(borderArea.Right - 3 , borderArea.Bottom),
                                                       new PointF(borderArea.Left + 3 , borderArea.Bottom),
                                                       new PointF(borderArea.Left, borderArea.Bottom - 3),
                                                       new PointF(borderArea.Left, borderArea.Top + 3),
                                                       new PointF(borderArea.Left + 3, borderArea.Top),
                                                       new PointF(textArea.Left + (textArea.Width > 0 ? - textSpacing :0), borderArea.Top)
                                                   }
                                 );
                         });

        }
        bool _useVisualStyles = true;
        public bool UseVisualStyles
        {
            get
            {
                return _useVisualStyles && System.Windows.Forms.Application.RenderWithVisualStyles;
            }
            set { _useVisualStyles = value; }
        }

        public bool IsPseudoContainer { get; set; }

        internal override bool _IsPseudoContainer()
        {
            return IsPseudoContainer;
        }
    }

}

