using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Firefly.Box.UI.GDI;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;
using Control = System.Windows.Forms.Control;
using Graphics=Firefly.Box.UI.GDI.Graphics;
using Region=Firefly.Box.UI.GDI.Region;

namespace Firefly.Box.UI
{
    interface CanPaintChildControls
    {
        bool PaintsChildControls();
        void InvalidateByChild(Rectangle invalidRect);
        void UpdateByChild();
    }

    interface CanBePaintedByParent
    {
        bool PaintByParentAllowed();
        void Paint(IPrinterWriter w, Rectangle area, StringMeasurer measurer);
        void PaintOnTopOfOtherControls(IPrinterWriter w, Rectangle area, StringMeasurer measurer);
    }

    delegate void PaintOnTopOfOtherControls(IPrinterWriter w);

    interface ChildControlPaintingHelperClient
    {
        void RecreateHandle();
        void Invalidate(Rectangle invalidRect);
        void RegisterCreateHandleListener(CreateHandleListener listener);
        void RegisterCreateParamsModifier(Action<CreateParams> modifier);
        void RegisterInvalidateByChildListener(Action<Rectangle> listener);
    }

    delegate void CreateHandleListener(bool designMode, bool rightToLeftLayout, bool transparentForm);

    class ChildControlPaintingHelper
    {
        bool _paintChildControls = false;

        public bool PaintChildControls
        {
            get { return _paintChildControls; }
            set
            {
                if (_paintChildControls != value)
                {
                    _paintChildControls = value;
                    _client.RecreateHandle();
                }
            }
        }

        ChildControlPaintingHelperClient _client;
        bool _disabled = false;

        public ChildControlPaintingHelper(ChildControlPaintingHelperClient client)
        {
            _client = client;
            _client.RegisterCreateHandleListener(
                delegate(bool designMode, bool rightToLeftLayout, bool transparentForm)
                {
                    if (designMode || rightToLeftLayout || transparentForm)
                        _disabled = true;
                });
            _client.RegisterCreateParamsModifier(
                delegate(CreateParams cp)
                {
                    if (Active())
                        cp.Style = cp.Style & ~0x02000000;
                });
            _client.RegisterInvalidateByChildListener(
                delegate(Rectangle invalidRect)
                {
                    if (Active())
                        _client.Invalidate(invalidRect);
                });
        }

        bool Active()
        {
            return _paintChildControls && !_disabled;
        }

        public delegate void PaintBackground(System.Drawing.Graphics g, Rectangle clipRectangle);

        public void Paint(Control parentControl, PaintEventArgs e, PaintBackground paintBackground,
            bool rightToLeftLayoutApplied, bool getClipRegionFromSystem, bool doNotClip)
        {
            if (!Active())
            {
                paintBackground(e.Graphics, e.ClipRectangle);
            }
            else
            {
                var clientRectangle = parentControl.ClientRectangle;
                if (clientRectangle.Width == 0 || clientRectangle.Height == 0) return;

                Region clipRegion = null;
                try
                {
                    if (getClipRegionFromSystem)
                    {
                        Region systemClipRegion = new Region(Rectangle.Empty);

                        IntPtr hdc = e.Graphics.GetHdc();

                        GetRandomRgn(hdc, systemClipRegion.HRegion, 4);
                        Point screenOffset = parentControl.PointToScreen(Point.Empty);
                        if (System.Environment.OSVersion.Platform == PlatformID.Win32NT)
                            systemClipRegion.Offset(-screenOffset.X, -screenOffset.Y);
                        e.Graphics.ReleaseHdc(hdc);

                        clipRegion = new Region(Rectangle.Empty);
                        clipRegion.CombineRegion(clipRegion, systemClipRegion, RegionCombineMode.OR);
                        systemClipRegion.Dispose();

                        ExcludeChildWinFormsControlsFromRegionRecursive(clipRegion, parentControl.Controls,
                            delegate(Point arg) { return parentControl.PointToClient(arg); }, rightToLeftLayoutApplied, parentControl.ClientRectangle);
                    }
                    else
                    {
                        clipRegion = new Region(e.ClipRectangle);
                    }

                    using (Graphics g = Graphics.FromGraphics(e.Graphics))
                    {
                        if (!doNotClip)
                            g.DeviceContext.SetClip(clipRegion);
                        using (BufferedGraphics bg = BufferedGraphicsManager.Current.Allocate(g.DeviceContext.Hdc, clientRectangle))
                        {
                            paintBackground(bg.Graphics, Rectangle.Ceiling(clipRegion.ToRectangle()));
                            Action<System.Windows.Forms.Control, Action<CanBePaintedByParent, IPrinterWriter, Rectangle, StringMeasurer>> paintControl =
                                (control, actualPainting) =>
                                    {
                                        if (!control.Visible) return;
                                        var controlBoundsRelativeToArea = GetBoundsRelativeToScreen(control);
                                        controlBoundsRelativeToArea.Location = parentControl.PointToClient(controlBoundsRelativeToArea.Location);
                                        if (controlBoundsRelativeToArea.IntersectsWith(e.ClipRectangle))
                                        {
                                            var child = control as CanBePaintedByParent;
                                            if (child != null && child.PaintByParentAllowed())
                                            {
                                                var clipRegionForChild = new Region(Rectangle.Empty);
                                                var g1 = Graphics.FromGraphics(bg.Graphics);
                                                try
                                                {
                                                    clipRegionForChild.CombineRegion(clipRegionForChild, clipRegion, RegionCombineMode.OR);
                                                    var controlBoundsRelativeToArea1 = controlBoundsRelativeToArea;
                                                    using (var controlBoundsRegion = new Region(controlBoundsRelativeToArea1))
                                                    {
                                                        clipRegionForChild.CombineRegion(clipRegionForChild, controlBoundsRegion, RegionCombineMode.AND);
                                                    }

                                                    g1.DeviceContext.SetClip(clipRegionForChild);
                                                    using (var gui = new GUIDrawer(g1))
                                                    {
                                                        actualPainting(child, new ClippingDecorator(Rectangle.Ceiling(clipRegionForChild.ToRectangle()), gui), controlBoundsRelativeToArea, gui);
                                                    }
                                                }
                                                finally
                                                {
                                                    clipRegionForChild.Dispose();
                                                    g1.Dispose();
                                                }
                                            }
                                        }
                                    };

                            for (var i = parentControl.Controls.Count - 1; i >= 0; i--)
                                paintControl(parentControl.Controls[i], (c, w, area, measurer) => c.Paint(w, area, measurer));
                            
                            for (var i = parentControl.Controls.Count - 1; i >= 0; i--)
                                paintControl(parentControl.Controls[i], (c, w, area, measurer) => c.PaintOnTopOfOtherControls(w, area, measurer));
                            
                            bg.Render();
                        }
                    }
                }
                finally
                {
                    if (clipRegion != null)
                        clipRegion.Dispose();
                }
            }
        }

        [DllImport("gdi32.dll")]
        static extern int GetRandomRgn(IntPtr hdc, IntPtr hrgn, int iNum);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool IsWindowVisible(IntPtr hWnd);

        [StructLayout(LayoutKind.Sequential)]
        struct RECT
        {
            public int left;
            public int top;
            public int right;
            public int bottom;
            public Rectangle ToRectangle()
            {
                return new Rectangle(this.left, this.top, this.right - this.left, this.bottom - this.top);
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, ExactSpelling = true)]
        static extern bool GetWindowRect(HandleRef hWnd, [In, Out] ref RECT rect);

        Rectangle GetBoundsRelativeToScreen(System.Windows.Forms.Control control)
        {
            RECT rc = new RECT();
            GetWindowRect(new HandleRef(this, control.Handle), ref rc);
            return rc.ToRectangle();
        }

        void ExcludeChildWinFormsControlsFromRegionRecursive(Region region, System.Windows.Forms.Control.ControlCollection controls,
            Func<Point, Point> screenToClient, bool rightToLeftLayoutApplied, Rectangle parentRectangleRelativeToClient)
        {
            using (Region original = new Region(Rectangle.Empty))
            {
                original.CombineRegion(original, region, RegionCombineMode.OR);

                for (int i = controls.Count - 1; i >= 0; i--)
                {
                    System.Windows.Forms.Control control = controls[i];
                    if (control.IsHandleCreated && IsWindowVisible(control.Handle))
                    {
                        CanBePaintedByParent paintedByParent = control as CanBePaintedByParent;
                        Rectangle controlBounds = GetBoundsRelativeToScreen(control);
                        System.Drawing.Point location = screenToClient(controlBounds.Location);
                        Rectangle controlRect = new Rectangle(location.X + (rightToLeftLayoutApplied ? 2 : 0), location.Y,
                            controlBounds.Size.Width, controlBounds.Size.Height);
                        controlRect.Intersect(parentRectangleRelativeToClient);
                        using (Region controlRegion = new Region(controlRect))
                        {
                            if (paintedByParent == null || !paintedByParent.PaintByParentAllowed())
                            {
                                region.CombineRegion(region, controlRegion, RegionCombineMode.DIFF);
                            }
                            else
                            {
                                using (Region intersection = new Region(Rectangle.Empty))
                                {
                                    intersection.CombineRegion(intersection, original, RegionCombineMode.OR);
                                    intersection.CombineRegion(intersection, controlRegion, RegionCombineMode.AND);
                                    region.CombineRegion(region, intersection, RegionCombineMode.OR);
                                }
                                ExcludeChildWinFormsControlsFromRegionRecursive(region, control.Controls, screenToClient, rightToLeftLayoutApplied,
                                    controlRect);
                            }
                        }
                    }
                }
            }
        }

        public bool PaintsChildControls()
        {
            return Active();
        }
    }
}
