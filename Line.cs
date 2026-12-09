using System;
using System.ComponentModel;
using System.Drawing;
using Firefly.Box.Advanced;
using Firefly.Box.Printing.Advanced;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.Designer;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.UI
{
    /// <summary>
    /// Represents a line in the user interface or printing.
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]
    [System.Drawing.ToolboxBitmap(typeof(Line), "Control_Line.bmp")]
    public class Line : ControlBase
    {
        public Line()
        {
            _pointsBinding = new Binding(this);
            _start = new Property<Point>(delegate { }, new Point(0, 0));
            _end = new Property<Point>(delegate { }, new Point(50, 0));
        }

        Binding _pointsBinding;
        internal override void _BindProperties(PropertyBinder binder)
        {
            base._BindProperties(binder);
            _pointsBinding.Bind(binder);
        }

        internal override bool _ContainsTransparentParts()
        {
            return true;
        }

        protected override Size ToleratedContainerOverflow
        {
            get { return new Size(2, 2); }
        }

        internal override Rectangle GetCurrentBounds()
        {
            var r = base.GetCurrentBounds();
            SetPositionAndSize((point, size) => r = new Rectangle(point, size));
            return r;
        }

        internal override void _InternalAddItemTo(AdvancedPrinter p, Rectangle a, PaintingHelper paintingHelper)
        {
            BorderAnd3dDrawer border = new BorderAnd3dDrawer(GetStyle(), ControlBorderStyle.None, paintingHelper.GetColor(), Enabled, BackgroundPaintManager.Instance);
            LineDrawer line = paintingHelper.CreateLineDrawer();
            var x = GetGeneratePointsAcordingToArea();
            p.Add(a, delegate (IPrinterWriter w, Rectangle area)
                              {

                                  x(area,
                                      (p1, p2) =>
                                      {
                                          if (_IsPrinting() && Style == ControlStyle.Flat && p1.X == p2.X)
                                          {
                                              line.DoOnPen(w,
                                                  pen => pen.DrawLines(new[] { p1, new PointF(p2.X, p2.Y - 0.5f) }));
                                          }
                                          DrawLine(line, w, p1, p2, border, Style, AntiAlias && !_IsPrinting());
                                      });


                              }, _ReizeToFitPrintedContainer());
        }
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public bool AntiAlias { get; set; }

        internal static void DrawLine(LineDrawer line, IPrinterWriter w, PointF p1, PointF p2, BorderAnd3dDrawer border, ControlStyle style, bool antiAlias = false)
        {
            if (style == ControlStyle.Flat)
                w.DoInAdvanced(antiAlias, a => a.DrawGDIOnly(g => line.DrawAntiAlias(g, p1, p2)), () => line.DoOnPen(w, pen => pen.DrawLine(p1.X, p1.Y, p2.X, p2.Y)));
            else
            {
                Color bottomColor = border.GetBottom3DColor(), topColor = border.GetTop3DColor();
                if (p1.X == p2.X)
                {
                    w.DrawLine(topColor, p1.X, p1.Y, p2.X, p2.Y + 1);
                    w.DrawLine(bottomColor, p1.X + 1, p1.Y, p2.X + 1, p2.Y + 1);
                }
                else
                {
                    w.DrawLine(topColor, p1.X, p1.Y, p2.X, p2.Y);
                    w.DrawLine(bottomColor, p1.X, p1.Y + 1, p2.X, p2.Y + 1);
                }
            }
        }

        internal override void AddProperties(ControlBase.PropertiesCollector collector)
        {
            collector.AddProperties(_start, _end);
            base.AddProperties(collector);
        }

        int MinimumWidth
        {
            get
            {
                switch (_style.Value)
                {
                    case ControlStyle.Flat:
                        return internalLineWidth;
                    default:
                        return 2;
                }
            }
        }
        int HalfMinimumWidth
        {
            get
            {
                return MinimumWidth / 2;
            }
        }
        internal override void _LineWidthChanghed()
        {
            SetPositionAndSize(false);
        }
        internal override void _StyleChanged()
        {
            base._StyleChanged();
            SetPositionAndSize(false);
        }
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        [Doc.PropertyDocumentation]
        public int LineWidth { get { return base.internalLineWidth; } set { base.internalLineWidth = value; } }
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        [Doc.PropertyDocumentation]
        public System.Drawing.Drawing2D.DashStyle LineDashStyle { get { return base.InternalLineDashStyle; } set { base.InternalLineDashStyle = value; } }

        delegate void SetPointsDelegate(Point a, Point b);

        Action<Rectangle, SetPointsDelegate> GetGeneratePointsAcordingToArea()
        {
            var start = Start;
            var end = End;

            return
                (area, setPoints) =>
                {
                    if (Style == ControlStyle.Flat)
                    {
                        area = new Rectangle(area.Left + HalfMinimumWidth, area.Top + HalfMinimumWidth, area.Width - MinimumWidth, area.Height - MinimumWidth);
                    }
                    else
                    {
                        area = RectangleTools.Size(area, area.Width == 2 && start.X == end.X ? -2 : -1, -2);
                    }

                    int x1, y1, x2, y2;
                    if (start.X < end.X)
                    {
                        x1 = area.Left;
                        x2 = area.Right;
                    }
                    else
                    {
                        x1 = area.Right;
                        x2 = area.Left;
                    }
                    if (start.Y < end.Y)
                    {
                        y1 = area.Top;
                        y2 = area.Bottom;
                    }
                    else
                    {
                        y1 = area.Bottom;
                        y2 = area.Top;
                    }

                    setPoints(new Point(x1, y1), new Point(x2, y2));
                };
        }

        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new System.Drawing.Point Location
        {
            get { return base.Location; }
            set
            {
                base.Location = value;
            }
        }
        bool _suspendPositionAndSize = false;
        void SetPositionAndSize(bool setFromBind)
        {
            if (_suspendPositionAndSize || IsDisposed)
                return;
            _suspendPositionAndSize = true;

            if (setFromBind)
                _DoUnlessInGridPaintingState(_pointsBinding.Apply);

            SetPositionAndSize(
                (point, size) =>
                {
                    if (setFromBind)
                        _controlExtender.SetFromBindBounds(point.X, point.Y, size.Width, size.Height);
                    else
                    {
                        DeferredLeft = point.X;
                        DeferredTop = point.Y;
                        DeferredWidth = size.Width;
                        DeferredHeight = size.Height;
                    }
                });
            _suspendPositionAndSize = false;
            if (_wasActivatedForUI)
                CalcPointsAcordingToBounds();
            DoInvalidate();
        }

        void SetPositionAndSize(Action<Point, Size> setter)
        {
            if (DesignMode)
            {
                setter(
                    new Point(Math.Min(_start.Value.X, _end.Value.X),
                        Math.Min(_start.Value.Y, _end.Value.Y)),
                    new Size(Math.Max(Math.Abs(_start.Value.X - _end.Value.X), MinimumWidth),
                        Math.Max(Math.Abs(_start.Value.Y - _end.Value.Y), MinimumWidth)));
            }
            else if (_style.Value == ControlStyle.Flat)
            {
                setter(
                    new Point(Math.Min(_start.Value.X, _end.Value.X) - HalfMinimumWidth,
                        Math.Min(_start.Value.Y, _end.Value.Y) - HalfMinimumWidth),
                    new Size(Math.Abs(_start.Value.X - _end.Value.X) + MinimumWidth,
                        Math.Abs(_start.Value.Y - _end.Value.Y) + MinimumWidth));
            }
            else
            {
                setter(new Point(Math.Min(_start.Value.X, _end.Value.X),
                    Math.Min(_start.Value.Y, _end.Value.Y)),
                    new Size(Math.Max(Math.Abs(_start.Value.X - _end.Value.X) + 1, 2),
                        Math.Abs(_start.Value.Y - _end.Value.Y) + 2));
            }
        }

        protected override void OnClientSizeChanged(EventArgs e)
        {
            CalcPointsAcordingToBounds();
        }
        protected override void OnLocationChanged(EventArgs e)
        {
            CalcPointsAcordingToBounds();
        }
        void CalcPointsAcordingToBounds()
        {
            if (_suspendPositionAndSize)
                return;

            GetGeneratePointsAcordingToArea()(base.GetCurrentBounds(), delegate (Point a, Point b)
                                                        {
                                                            _start.Value = a;
                                                            _end.Value = b;
                                                        });
        }

        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new System.Drawing.Size Size
        {
            get { return base.Size; }
            set { base.Size = value; }
        }

        Property<System.Drawing.Point> _start;
        [Doc.PropertyDocumentation("the starting point of this <This/>")]
        public System.Drawing.Point Start
        {
            get { return TranslateLocationPropertyGet(_start.Value); }
            set
            {
                _start.Value = TranslateLocationPropertySet(value);
                SetPositionAndSize(false);
            }
        }

        Property<System.Drawing.Point> _end;
        [Doc.PropertyDocumentation("the end point of this <This/>")]
        public System.Drawing.Point End
        {
            get { return TranslateLocationPropertyGet(_end.Value); }
            set
            {
                _end.Value = TranslateLocationPropertySet(value);
                SetPositionAndSize(false);
            }
        }

        public event BindingEventHandler<IntBindingEventArgs> BindStart_X
        {
            add
            {
                _pointsBinding.Add("Start_X", () => Start.X,
                    x =>
                    {
                        _startXBound = true;
                        _virtualParent.AdjustChildHorizontalBounds(x, HalfMinimumWidth, x1 => x = x1);
                        _start.Value = new Point(x, Start.Y);
                        SetPositionAndSize(true);
                    }, value);
            }
            remove { _pointsBinding.Remove("Start_X", value); }
        }

        public event BindingEventHandler<IntBindingEventArgs> BindStart_Y
        {
            add
            {
                _pointsBinding.Add("Start_Y", () => Start.Y,
                    x =>
                    {
                        _start.Value = new Point(Start.X, x);
                        SetPositionAndSize(true);
                    }, value);
            }
            remove { _pointsBinding.Remove("Start_Y", value); }
        }

        public event BindingEventHandler<IntBindingEventArgs> BindEnd_X
        {
            add
            {
                _pointsBinding.Add("End_X", () => End.X,
                    x =>
                    {
                        _virtualParent.AdjustChildHorizontalBounds(x, HalfMinimumWidth, x1 => x = x1);
                        _end.Value = new Point(x, End.Y);
                        SetPositionAndSize(true);
                    }, value);
            }
            remove { _pointsBinding.Remove("End_X", value); }
        }
        public event BindingEventHandler<IntBindingEventArgs> BindEnd_Y
        {
            add
            {
                _pointsBinding.Add("End_Y", () => End.Y,
                    x =>
                    {
                        _end.Value = new Point(End.X, x);
                        SetPositionAndSize(true);
                    }, value);
            }
            remove { _pointsBinding.Remove("End_Y", value); }
        }

        internal override int _GetTopPaddingForPaintingArea()
        {
            var result = 0;
            GetGeneratePointsAcordingToArea()(base.GetCurrentBounds(), (point, point1) => result = Math.Min(point.Y, point1.Y) - Top);
            return result;
        }

        internal override int _GetLeftPaddingForPaintingArea()
        {
            var result = 0;
            GetGeneratePointsAcordingToArea()(base.GetCurrentBounds(), (point, point1) => result = Math.Min(point.X, point1.X) - Left);
            return result;
        }

        bool _startXBound;
        protected override bool _IsTopBound()
        {
            return base._IsTopBound() || _startXBound;
        }

        Point TranslateLocationPropertySet(Point p)
        {
            if (!DesignMode) return p;
            var parent = Parent as System.Windows.Forms.ScrollableControl;
            if (parent != null)
            {
                Point autoScrollPosition = parent.AutoScrollPosition;
                p.Offset(autoScrollPosition.X, autoScrollPosition.Y);
            }
            return p;
        }

        Point TranslateLocationPropertyGet(Point p)
        {
            if (!DesignMode) return p;
            var parent = Parent as System.Windows.Forms.ScrollableControl;
            if (parent != null)
            {
                Point autoScrollPosition = parent.AutoScrollPosition;
                p.Offset(-autoScrollPosition.X, -autoScrollPosition.Y);
            }
            return p;
        }

        internal override void InternalForceRecalculationAndUpdateYourState()
        {
            _pointsBinding.Apply();
            base.InternalForceRecalculationAndUpdateYourState();
        }

        protected override void ScaleControl(SizeF factor, System.Windows.Forms.BoundsSpecified specified)
        {
            var lineWidth = Style == ControlStyle.Flat ? LineWidth : 2;
            if (Height <= lineWidth) specified &= ~System.Windows.Forms.BoundsSpecified.Height;
            if (Width <= lineWidth) specified &= ~System.Windows.Forms.BoundsSpecified.Width;
            base.ScaleControl(factor, specified);
        }
    }
}