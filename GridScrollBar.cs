using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using Firefly.Box.Testing;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.UI
{
    internal class GridScrollBar : GridScrollBarBase
    {
        public GridScrollBar()
        {
            SetStyle(
                System.Windows.Forms.ControlStyles.AllPaintingInWmPaint | System.Windows.Forms.ControlStyles.Opaque |
                System.Windows.Forms.ControlStyles.UserPaint | System.Windows.Forms.ControlStyles.OptimizedDoubleBuffer,
                true);

            UseVisualStyles = true;

            _scrollingHandler = new myScrollingHandler(this);

            _upArrowArea = new Area((p, rect, state) => p.DrawUpArrow(rect, state),
                                    () => _scrollingHandler.SmallDecrement());
            _upperTrackArea = new Area((p, rect, state) => p.DrawUpperVerticalTrack(rect, state),
                                       () => _scrollingHandler.LargeDecrement());
            _thumbArea = new Area((p, rect, state) => p.DrawVerticalThumb(rect, state), () => { });
            _thumbArea.IsDraggable = true;
            _thumbArea.Dragged +=
                () =>
                {
                    if (_thumbBeingDragged) return;
                    if (_thumbDragY == -1)
                        _thumbDragY = _lastMouseLocation.Y - _thumbArea.Rectangle.Y;
                    else
                    {
                        var delta = 0;
                        if (_pressedArea == _thumbArea &&
                            Math.Abs(delta = _lastMouseLocation.Y - _thumbArea.Rectangle.Y - _thumbDragY) >=
                            GetUnit() * SmallChange)
                        {
                            if (delta > 0)
                                _scrollingHandler.SmallIncrement();
                            else
                                _scrollingHandler.SmallDecrement();
                            try
                            {
                                _thumbBeingDragged = true;
                                _doWhileDraggingForTesting();
                            }
                            finally
                            {
                                _thumbBeingDragged = false;
                            }
                        }
                    }
                    ;
                };
            _lowerTrackArea = new Area((p, rect, state) => p.DrawLowerVerticalTrack(rect, state),
                                       () => _scrollingHandler.LargeIncrement());
            _downArrowArea = new Area((p, rect, state) => p.DrawDownArrow(rect, state),
                                      () => _scrollingHandler.SmallIncrement());

            ResetAreas();

            _pressTimer.Tick += (sender, e) => TimerTickForTesting();
        }

        public static int MinThumbHeight
        {
            get { return 10; }
        }

        Action _doWhileDraggingForTesting = () => { System.Windows.Forms.Application.DoEvents(); };

        internal void DoWhileDraggingForTesting(Action action)
        {
            _doWhileDraggingForTesting = action;
        }

        internal void TimerTickForTesting()
        {
            if (_pressedArea != null)
            {
                if (_pressedArea == _hotArea)
                    _pressedArea.Pressed();
                _pressedArea.Dragged();
            }
            _pressTimer.Interval = 20;
        }

        int _minimum = 0;
        int _maximum = 100;
        int _value = 0;
        int _smallChange = 1;
        int _largeChange = 10;
        const int _maxArrowHeight = 17;

        int _ArrowHeight
        {
            get { return Math.Min(ClientRectangle.Height / 2, _maxArrowHeight); }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            ResetHotArea(e.Location);
            _lastMouseLocation = e.Location;

            if (_pressedArea != null)
                _pressedArea.Dragged();
        }

        Point _lastMouseLocation = Point.Empty;

        void ResetHotArea(Point mouseLocation)
        {
            if (_hotArea == null || !_hotArea.Rectangle.Contains(mouseLocation))
            {
                Area newHotArea = null;
                _areas.ForEach(
                    area =>
                    {
                        if (area.Rectangle.Contains(mouseLocation))
                            newHotArea = area;
                    });
                _hotArea = newHotArea;
                Invalidate();
                Update();
            }
        }

        Area _pressedArea = null;

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            Area newPressedArea = null;
            _areas.ForEach(
                area =>
                {
                    if (area.Rectangle.Contains(e.Location))
                    {
                        newPressedArea = area;
                    }
                });
            if (newPressedArea != null)
            {
                _pressedArea = newPressedArea;
                Invalidate(newPressedArea.Rectangle);
                Update();
                newPressedArea.Pressed();
                newPressedArea.Dragged();
                _pressTimer.Interval = 400;
                _pressTimer.Start();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            StopPress();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!this.Capture)
                StopPress();
        }

        void StopPress()
        {
            _pressTimer.Stop();
            if (_pressedArea != null)
            {
                _pressedArea.EndDrag();
                _pressedArea = null;
                Refresh();
            }
        }

        static void SetValue<valueType>(Func<valueType> getValue, Action<valueType> setValue, valueType newValue)
        {
            if (!getValue().Equals(newValue))
                setValue(newValue);
        }

        public override int Minimum
        {
            get { return _minimum; }
            set
            {
                var newValue = Math.Min(_maximum - _largeChange, value);
                SetValue(() => _minimum,
                         (nv) =>
                         {
                             _minimum = nv;
                             ScrollbarDataChanged();
                         }, newValue);
            }
        }

        public override int Maximum
        {
            get { return _maximum; }
            set
            {
                var newValue = Math.Max(_minimum + _largeChange, value);
                SetValue(() => _maximum,
                         (nv) =>
                         {
                             _maximum = nv;
                             ScrollbarDataChanged();
                         }, newValue);
            }
        }

        public override int Value
        {
            get { return _value; }
            set
            {
                var newValue = Math.Max(Math.Min(Maximum - LargeChange, value), Minimum);
                SetValue(() => _value,
                         (nv) =>
                         {
                             _value = nv;
                             ScrollbarDataChanged();
                         }, newValue);
            }
        }

        public int SmallChange
        {
            get { return _smallChange; }
            set
            {
                SetValue(() => _smallChange,
                         (nv) =>
                         {
                             _smallChange = nv;
                             ScrollbarDataChanged();
                         }, value);
            }
        }

        public override int LargeChange
        {
            get { return _largeChange; }
            set
            {
                var newValue = Math.Min(_maximum - _minimum, value);
                SetValue(() => _largeChange,
                         (nv) =>
                         {
                             _largeChange = nv;
                             ScrollbarDataChanged();
                         }, newValue);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ResetAreas();
        }

        bool _forceDisable = false;

        void ScrollbarDataChanged()
        {
            if (_maximum < _minimum) throw new Exception("Maximum must be over minimum");
            _forceDisable = _minimum + _largeChange >= _maximum && !_extraLowerTrack && !_extraUpperTrack;

            ResetAreas();

            Invalidate();
        }

        Rectangle GetTrackRectangle()
        {
            return new Rectangle(ClientRectangle.X, ClientRectangle.Y + _ArrowHeight, ClientRectangle.Width,
                                 ClientRectangle.Height - 2 * _ArrowHeight);
        }

        float GetUnit()
        {
            return (GetTrackRectangle().Height - GetExtraTrackSize()) / (float)(_maximum - _minimum);
        }

        float _extraHeightRatio = 0.1f;

        int GetExtraTrackSize()
        {
            return
                (int)
                (GetTrackRectangle().Height * _extraHeightRatio * ((ExtraUpperTrack ? 1 : 0) + (ExtraLowerTrack ? 1 : 0)));
        }

        void ResetAreas()
        {
            var trackRect = GetTrackRectangle();
            var unit = GetUnit();
            var size = (int)Math.Min(Math.Max(Math.Round(_largeChange * unit), MinThumbHeight), trackRect.Height);
            var location = Math.Min((int)(trackRect.Y + (ExtraUpperTrack ? trackRect.Height * _extraHeightRatio : 0)
                                           + (_value - _minimum) * unit), trackRect.Bottom - size);

            _upArrowArea.Rectangle = new Rectangle(ClientRectangle.Location,
                                                   new Size(ClientRectangle.Width, _ArrowHeight));

            _downArrowArea.Rectangle = new Rectangle(ClientRectangle.X, ClientRectangle.Bottom - _ArrowHeight,
                                                     ClientRectangle.Width, _ArrowHeight);

            _upperTrackArea.Rectangle = new Rectangle(trackRect.Location,
                                                      new Size(trackRect.Width, location - trackRect.Y));
            _lowerTrackArea.Rectangle = new Rectangle(trackRect.X,
                                                      location + size,
                                                      trackRect.Width,
                                                      trackRect.Bottom - (location + size));
            _thumbArea.Rectangle = new Rectangle(trackRect.X, location, trackRect.Width, size);

            if (_hotArea != null)
                ResetHotArea(_lastMouseLocation);
        }

        System.Collections.Generic.List<Area> _areas
        {
            get { return new List<Area>(new[] { _upArrowArea, _upperTrackArea, _thumbArea, _lowerTrackArea, _downArrowArea }); }
        }

        Area _downArrowArea;
        Area _lowerTrackArea;
        Area _thumbArea;
        Area _upperTrackArea;
        Area _upArrowArea;
        int _thumbDragY = -1;
        bool _thumbBeingDragged = false;
        Timer _pressTimer = new Timer();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _pressTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        new delegate void Paint(ScrollBarPainting p, Rectangle rect, ScrollBarState state);

        class Area
        {
            public Area(Paint paint, Action pressed)
            {
                Paint = paint;
                Pressed = pressed;
            }

            public Rectangle Rectangle;
            public Paint Paint;
            public Action Pressed;
            public Action Dragged = () => { };
            public Action EndDrag = () => { };
            public bool IsDraggable = false;
        }

        Area _hotArea = null;

        protected override void OnPaint(PaintEventArgs e)
        {
            PaintForTesting(UseVisualStyles && Application.RenderWithVisualStyles
                                ? (ScrollBarPainting)new myScrollBarPainting(e.Graphics)
                                : new myScrollBarPaintingWithoutVisualStyles(e.Graphics));
        }

        public override bool UseVisualStyles { get; set; }

        internal void PaintForTesting(ScrollBarPainting p)
        {
            _areas.ForEach(
                area =>
                {
                    var state = ScrollBarState.Normal;
                    if (Enabled && !_forceDisable)
                    {
                        if (_pressedArea == null && _hotArea == area)
                            state = ScrollBarState.Hot;
                        else if (_pressedArea == area && (_hotArea == area || area.IsDraggable))
                            state = ScrollBarState.Pressed;
                    }
                    else
                        state = ScrollBarState.Disabled;
                    area.Paint(p, area.Rectangle, state);
                });
        }

        class myScrollBarPainting : ScrollBarPainting
        {
            Graphics _g;

            public myScrollBarPainting(Graphics g)
            {
                _g = g;
            }

            public void DrawUpArrow(Rectangle rect, ScrollBarState state)
            {
                ScrollBarRenderer.DrawArrowButton(_g, rect,
                                                  state == ScrollBarState.Disabled
                                                      ? ScrollBarArrowButtonState.UpDisabled
                                                      : (state == ScrollBarState.Hot
                                                             ? ScrollBarArrowButtonState.UpHot
                                                             : (state == ScrollBarState.Pressed
                                                                    ? ScrollBarArrowButtonState.UpPressed
                                                                    : ScrollBarArrowButtonState.UpNormal)));
            }

            public void DrawUpperVerticalTrack(Rectangle rect, ScrollBarState state)
            {
                ScrollBarRenderer.DrawUpperVerticalTrack(_g, rect, state);
            }

            public void DrawVerticalThumb(Rectangle rect, ScrollBarState state)
            {
                if (state == ScrollBarState.Disabled)
                    ScrollBarRenderer.DrawUpperVerticalTrack(_g, rect, state);
                else
                {
                    ScrollBarRenderer.DrawVerticalThumb(_g, rect, state);
                    if (SystemInformation.VerticalScrollBarThumbHeight < rect.Height)
                        ScrollBarRenderer.DrawVerticalThumbGrip(_g, rect, state);
                }
            }

            public void DrawLowerVerticalTrack(Rectangle rect, ScrollBarState state)
            {
                ScrollBarRenderer.DrawLowerVerticalTrack(_g, rect, state);
            }

            public void DrawDownArrow(Rectangle rect, ScrollBarState state)
            {
                ScrollBarRenderer.DrawArrowButton(_g, rect,
                                                  state == ScrollBarState.Disabled
                                                      ? ScrollBarArrowButtonState.DownDisabled
                                                      : (state == ScrollBarState.Hot
                                                             ? ScrollBarArrowButtonState.DownHot
                                                             : (state == ScrollBarState.Pressed
                                                                    ? ScrollBarArrowButtonState.DownPressed
                                                                    : ScrollBarArrowButtonState.DownNormal)));
            }
        }

        class myScrollBarPaintingWithoutVisualStyles : ScrollBarPainting
        {
            Graphics _g;

            public myScrollBarPaintingWithoutVisualStyles(Graphics g)
            {
                _g = g;
            }

            System.Windows.Forms.ButtonState ToButtonState(ScrollBarState state)
            {
                switch (state)
                {
                    case ScrollBarState.Normal:
                        return System.Windows.Forms.ButtonState.Normal;
                    case ScrollBarState.Hot:
                        return System.Windows.Forms.ButtonState.Normal;
                    case ScrollBarState.Pressed:
                        return System.Windows.Forms.ButtonState.Pushed;
                    case ScrollBarState.Disabled:
                        return System.Windows.Forms.ButtonState.Inactive;
                }
                return System.Windows.Forms.ButtonState.Normal;
            }

            public void DrawUpArrow(Rectangle rect, ScrollBarState state)
            {
                if (rect.Height > 0)
                    ControlPaint.DrawScrollButton(_g, rect, ScrollButton.Up, ToButtonState(state));
            }

            void DrawTrack(Rectangle rect, ScrollBarState state)
            {
                if (state == ScrollBarState.Pressed)
                {
                    _g.FillRectangle(SystemBrushes.ControlText, rect);
                }
                else
                {
                    using (var b = new HatchBrush(HatchStyle.Percent50, SystemColors.Control, SystemColors.Window))
                    {
                        _g.FillRectangle(b, rect);
                    }
                }
            }

            public void DrawUpperVerticalTrack(Rectangle rect, ScrollBarState state)
            {
                DrawTrack(rect, state);
            }

            public void DrawVerticalThumb(Rectangle rect, ScrollBarState state)
            {
                if (rect.Width > 0 && rect.Height > 0)
                    ControlPaint.DrawButton(_g, rect, System.Windows.Forms.ButtonState.Normal);
            }

            public void DrawLowerVerticalTrack(Rectangle rect, ScrollBarState state)
            {
                DrawTrack(rect, state);
            }

            public void DrawDownArrow(Rectangle rect, ScrollBarState state)
            {
                if (rect.Height > 0)
                    ControlPaint.DrawScrollButton(_g, rect, ScrollButton.Down, ToButtonState(state));
            }
        }

        internal void InvokeMouseMove(MouseButtons button, int x, int y)
        {
            OnMouseMove(new MouseEventArgs(button, 0, x, y, 0));
        }

        internal void InvokeMouseDown(int x, int y)
        {
            InvokeMouseMove(MouseButtons.None, x, y);
            OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
        }

        internal void AssertTimerInterval(int i)
        {
            _pressTimer.Interval.ShouldBe(i);
        }

        internal void InvokeMouseUp()
        {
            OnMouseUp(new MouseEventArgs(MouseButtons.None, 0, 0, 0, 0));
        }

        internal void InvokeMouseLeave()
        {
            OnMouseLeave(new EventArgs());
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _lastMouseLocation = Point.Empty;
            if (_hotArea != null)
            {
                _hotArea = null;
                Refresh();
            }
        }

        IGridScrollBarScrollingHandler _scrollingHandler;

        bool _extraUpperTrack;

        public override bool ExtraUpperTrack
        {
            get { return _extraUpperTrack; }
            set
            {
                SetValue(() => _extraUpperTrack,
                         (nv) =>
                         {
                             _extraUpperTrack = nv;
                             ScrollbarDataChanged();
                         }, value);
            }
        }

        bool _extraLowerTrack;

        public override bool ExtraLowerTrack
        {
            get { return _extraLowerTrack; }
            set
            {
                SetValue(() => _extraLowerTrack,
                         (nv) =>
                         {
                             _extraLowerTrack = nv;
                             ScrollbarDataChanged();
                         }, value);
            }
        }

        public override void SetScrollingHandler(IGridScrollBarScrollingHandler scrollingHandler)
        {
            _scrollingHandler = scrollingHandler;
        }

        class myScrollingHandler : IGridScrollBarScrollingHandler
        {
            GridScrollBar _parent;

            public myScrollingHandler(GridScrollBar parent)
            {
                _parent = parent;
            }

            public void SmallDecrement()
            {
                _parent.Value -= _parent.SmallChange;
            }

            public void SmallIncrement()
            {
                _parent.Value += _parent.SmallChange;
            }

            public void LargeDecrement()
            {
                _parent.Value -= _parent.LargeChange;
            }

            public void LargeIncrement()
            {
                _parent.Value += _parent.LargeChange;
            }

            public void Start()
            {
                _parent.Value = _parent.Minimum;
            }

            public void End()
            {
                _parent.Value = _parent.Maximum;
            }
        }
    }

    internal interface ScrollBarPainting
    {
        void DrawUpArrow(Rectangle rect, ScrollBarState state);
        void DrawUpperVerticalTrack(Rectangle rect, ScrollBarState state);
        void DrawVerticalThumb(Rectangle rect, ScrollBarState state);
        void DrawLowerVerticalTrack(Rectangle rect, ScrollBarState state);
        void DrawDownArrow(Rectangle rect, ScrollBarState state);
    }
}

namespace Firefly.Box.UI.Advanced
{
    public interface IGridScrollBarScrollingHandler
    {
        void SmallDecrement();
        void SmallIncrement();
        void LargeDecrement();
        void LargeIncrement();
        void Start();
        void End();
    }

    public abstract class GridScrollBarBase : Control
    {
        public abstract void SetScrollingHandler(IGridScrollBarScrollingHandler scrollingHandler);
        public abstract int Minimum { get; set; }
        public abstract int Maximum { get; set; }
        public abstract int Value { get; set; }
        public abstract int LargeChange { get; set; }
        public abstract bool ExtraUpperTrack { get; set; }
        public abstract bool ExtraLowerTrack { get; set; }
        public abstract bool UseVisualStyles { get; set; }
    }
}
