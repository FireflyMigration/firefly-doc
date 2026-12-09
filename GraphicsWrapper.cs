using System.Drawing;

namespace WizardOfOz.Witch.UI
{
    class GraphicsWrapperClass : GraphicsWrapper
    {
        System.Windows.Forms.PaintEventArgs _e;
        Size _alternativeClipAreaSize;

        public GraphicsWrapperClass(System.Windows.Forms.PaintEventArgs e, Size alternativeClipAreaSize)
        {
            _e = e;
            _alternativeClipAreaSize = alternativeClipAreaSize;
        }

        public void TranslateDraw(int dx, int dy, DrawingCommand command)
        {
            _e.Graphics.TranslateTransform( dx, dy);
            using (System.Drawing.Region r = _e.Graphics.Clip)
            {
                if (!r.IsEmpty(_e.Graphics))
                {
                    System.Drawing.Rectangle clipRect = _e.ClipRectangle;
                    clipRect.Offset(-dx, -dy);
                    if (clipRect.Size.IsEmpty)
                        clipRect.Size = _alternativeClipAreaSize;
                    using (
                        System.Windows.Forms.PaintEventArgs e =
                            new System.Windows.Forms.PaintEventArgs(_e.Graphics, clipRect))
                    {
                        command(e);
                    }
                }
            }
            _e.Graphics.TranslateTransform(-dx, -dy);
        }
    }
}
