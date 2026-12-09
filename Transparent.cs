using System.Drawing;
using System.Windows.Forms;
using Firefly.Box.Advanced;
using Firefly.Box.Testing;
using ControlBase=Firefly.Box.UI.Advanced.ControlBase;

namespace WizardOfOz.Witch.UI
{
    interface TransparencySupportingControl
    {
        void Paint(System.Windows.Forms.PaintEventArgs e);
    }

    interface ParentOfTransparentControls
    {
        void AddTransparentChildControl(System.Windows.Forms.Control childControl);
        void PaintAsBackground(System.Windows.Forms.PaintEventArgs e);
    }

    interface GraphicsWrapper
    {
        void TranslateDraw(int dx, int dy, DrawingCommand command);
    }

    delegate void DrawingCommand(System.Windows.Forms.PaintEventArgs e);

    class TransparentPainter
    {
        internal void PaintWithBackground(GraphicsWrapper graphicsWrapper, bool paintBackgroundOnly)
        {
            System.Windows.Forms.Control parent = _owner.Parent;
            var parentOfTransparentControls = parent as ParentOfTransparentControls;

            System.Drawing.Rectangle rectToDraw = _owner.Bounds;
            graphicsWrapper.TranslateDraw(-rectToDraw.X, -rectToDraw.Y,
                delegate(System.Windows.Forms.PaintEventArgs e)
                {
                    if (parentOfTransparentControls != null)
                        parentOfTransparentControls.PaintAsBackground(e);
                    else
                    {
                        using (Brush b = new SolidBrush(parent.BackColor))
                        {
                            e.Graphics.FillRectangle(b, e.ClipRectangle);
                        }
                    }                        
                });

            for (int i = parent.Controls.Count - 1; i >= 0; i--)
            {
                System.Windows.Forms.Control c = parent.Controls[i];
                if (_owner == c && paintBackgroundOnly)
                    break;
                var myControl = c as TransparencySupportingControl;
                bool visible = c.Visible;
                if (c is ControlBase)
                    visible = ((ControlBase)c).Visible;
                if (visible)
                {
                    System.Drawing.Rectangle controlBounds = c.Bounds;
                    if (controlBounds.IntersectsWith(rectToDraw))
                    {
                        graphicsWrapper.TranslateDraw(controlBounds.X - rectToDraw.X, controlBounds.Y - rectToDraw.Y,
                            delegate(System.Windows.Forms.PaintEventArgs e1)
                            {
                                if (myControl != null)
                                    myControl.Paint(e1);
                                else
                                {
                                    typeof(System.Windows.Forms.Control).GetMethod("InvokePaint",
                                        System.Reflection.BindingFlags.Instance |
                                        System.Reflection.BindingFlags.NonPublic).Invoke(c,
                                        new object[] { c, e1 });
                                }
                            });
                    }
                }
                if (_owner == c)
                    break;
            }
        }
        System.Windows.Forms.Control _owner;
        System.Windows.Forms.Control.ControlCollection _ownerControls;
        public TransparentPainter(System.Windows.Forms.Control owner)
        {
            _owner = owner;
            _ownerControls = _owner.Controls;
            _owner.ControlAdded +=
                delegate(object sender, ControlEventArgs e)
                {
                    e.Control.Invalidated +=
                        new System.Windows.Forms.InvalidateEventHandler(Control_Invalidated);
                };
            _owner.ControlRemoved +=
                delegate(object sender, ControlEventArgs e)
                {
                    e.Control.Invalidated -=
                        new System.Windows.Forms.InvalidateEventHandler(Control_Invalidated);
                    _transparentChildControls.Remove(e.Control);
                };
            _owner.Invalidated += 
                delegate(object sender, InvalidateEventArgs e)
                    {
                        _transparentChildControls.ForEach(delegate(System.Windows.Forms.Control obj) { obj.Invalidate(); });
                    };
        }

        System.Collections.Generic.List<System.Windows.Forms.Control> _transparentChildControls =
            new System.Collections.Generic.List<System.Windows.Forms.Control>();

        internal void AddTransparentChildControl(System.Windows.Forms.Control childControl)
        {
            if (!_transparentChildControls.Contains(childControl))
                _transparentChildControls.Add(childControl);
        }

        void Control_Invalidated(object sender, System.Windows.Forms.InvalidateEventArgs e)
        {
            System.Windows.Forms.Control sourceControl = sender as System.Windows.Forms.Control;
            if (sourceControl != null)
            {
                foreach (System.Windows.Forms.Control control in _transparentChildControls)
                {
                    if (control != sourceControl && control.Bounds.IntersectsWith(sourceControl.Bounds) &&
                        _ownerControls.GetChildIndex(sourceControl) > _ownerControls.GetChildIndex(control))
                        control.Invalidate();
                }
            }
        }
    }
}
