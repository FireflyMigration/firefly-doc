using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Firefly.Box.UI
{
    class ToolTip : System.Windows.Forms.ToolTip
    {
        public ToolTip()
        {
            Initialize();
        }

        public ToolTip(IContainer components)
            : base(components)
        {
            Initialize();
        }

        public bool RightToLeft { get; set; }

        void Initialize()
        {
            AutoPopDelay = 10000;
            OwnerDraw = true;

            Draw +=
                (sender, args) =>
                {
                    args.DrawBackground();
                    args.DrawBorder();

                    var textBounds = args.Bounds;
                    var textFormatFlags = TextFormatFlags.HidePrefix | TextFormatFlags.WordBreak | TextFormatFlags.Default | TextFormatFlags.NoPadding;
                    textBounds.Inflate(Math.Min(textBounds.Width, 2) * -1, 0);
                    if (RightToLeft)
                        textFormatFlags |= TextFormatFlags.Right | TextFormatFlags.RightToLeft;
                    TextRenderer.DrawText(args.Graphics, args.ToolTipText, args.Font, textBounds, SystemColors.InfoText, textFormatFlags);
                };
        }
    }
}
