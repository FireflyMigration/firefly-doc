using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace Firefly.Box.UI
{
    interface SpecialAnchorResizer
    {
        void Apply(Rectangle myOriginalBounds, Size myParentOriginalSize, Resizable me, ResizedByUser parent, bool rightToLeft, bool horizontalOnly);
        void AdjustTop(int top, Action<int> setTop);
        void AdjustLeft(int left, Action<int> setLeft);
        void AdjustWidth(int width, Action<int> setWidth);
        void AdjustHeight(int height, Action<int> setHeight);
        Size GetOriginalSize();
    }
    interface Resizable
    {
        void SetBounds(int left, int top, int width, int height);
        void WhenBoundsChange(WhenBoundsChangeListener listener);
        void Anchor(AnchorStyles anchorStyles);
        Rectangle GetBounds();
    }
    interface ResizedByUser
    {
        void WhenResized(Resized callMe);
        int HeightDelta { get; }
        int WidthDelta { get; }
    }
    delegate void Resized(System.Drawing.Size newSize, Point newLocation, bool doNotPerformAnchor);
    delegate void WhenBoundsChangeListener(Rectangle newBounds, bool moveWithoutResetting);


    /// <summary>
    /// A more advanced type of anchoring that the one used in <see cref="System.Windows.Forms.Control.Anchor"/>.
    /// </summary>
    /// <remarks>
    /// The anchoring can be set in relative percentage of the anchoring and not the absolute used in <see cref="System.Windows.Forms.Control.Anchor"/>.
    /// </remarks>
    /// <example>
    /// Lets say we have a form width of 100, and a control width of 50.
    /// When regular <see cref="System.Windows.Forms.Control.Anchor"/> is set to right, the width of the control will increase matching the width of the form.
    /// when the user resizes the form to width 300, the control's width will be 250.
    /// 
    /// When using advanced anchoring I can set the <see cref="RightPercentage"/> to 25.
    /// So when the user resizes the form to width 200, the control's width will be 100 (50 + 200*25%)
    /// 
    /// The <This/> matches it's right to left behavior to the <see cref="Firefly.Box.UI.Form"/>'s <see cref="Firefly.Box.UI.Form.RightToLeft"/> property
    /// </example>
    /// <myexample code="AdvancedAnchorDemo">Usage of Advanced Anchor</myexample>
    [System.ComponentModel.TypeConverter(typeof(AdvancedAnchor.TypeConverter))]
    public class AdvancedAnchor : SpecialAnchorResizer
    {
        int _leftPercentage, _rightPercentage, _topPercentage, _bottomPercentage;
        bool _enabled = true;

        public AdvancedAnchor(int leftPercentage, int rightPercentage, int topPercentage, int bottomPercentage)
            : this(leftPercentage, rightPercentage, topPercentage, bottomPercentage, true)
        {
        }

        public AdvancedAnchor(int leftPercentage, int rightPercentage, int topPercentage, int bottomPercentage,
                              bool enabled)
        {
            if (_leftPercentage < 0 || _leftPercentage > 100 || _rightPercentage < 0 || _rightPercentage > 100 ||
                _topPercentage < 0 || _topPercentage > 100
                || _bottomPercentage < 0 || _bottomPercentage > 100)
                throw new InvalidOperationException("Anchor sizes must be between 0 and 100");
            _leftPercentage = leftPercentage;
            _rightPercentage = rightPercentage;
            _topPercentage = topPercentage;
            _bottomPercentage = bottomPercentage;
            _enabled = enabled;
        }

        [Doc.PropertyDocumentation]
        public int LeftPercentage
        {
            get { return _leftPercentage; }
            set { _leftPercentage = value; }
        }

        [Doc.PropertyDocumentation]
        public int RightPercentage
        {
            get { return _rightPercentage; }
            set { _rightPercentage = value; }
        }

        [Doc.PropertyDocumentation]
        public int TopPercentage
        {
            get { return _topPercentage; }
            set { _topPercentage = value; }
        }

        [Doc.PropertyDocumentation]
        public int BottomPercentage
        {
            get { return _bottomPercentage; }
            set { _bottomPercentage = value; }
        }

        [Doc.PropertyDocumentation]
        public bool Enabled
        {
            get { return _enabled; }
            set { _enabled = value; }
        }

        static int Fit(int original, int delta, int ratio)
        {
            if (ratio == 0) return original;
            return (int)(original + delta * ratio / 100);
        }

        System.Drawing.Rectangle _originalBounds;
        System.Drawing.Size _parentOriginalSize;
        bool _rightToLeft;
        bool _horizontalOnly;

        Rectangle GetNewBounds(Size newSize)
        {
            var newWidth =
                Fit(_originalBounds.Width, newSize.Width - _parentOriginalSize.Width, _rightPercentage);
            var newLeft = _rightToLeft
                              ? newSize.Width - Fit(_parentOriginalSize.Width - _originalBounds.Right,
                                                    newSize.Width - _parentOriginalSize.Width, _leftPercentage) -
                                newWidth
                              : Fit(_originalBounds.Left, newSize.Width - _parentOriginalSize.Width, _leftPercentage);
            var newTop = _horizontalOnly ? _originalBounds.Top :
                Fit(_originalBounds.Top, newSize.Height - _parentOriginalSize.Height, _topPercentage);
            var newHeight = _horizontalOnly ? _originalBounds.Height :
                Fit(_originalBounds.Height, newSize.Height - _parentOriginalSize.Height, _bottomPercentage);
            return new Rectangle(newLeft, newTop, newWidth, newHeight);
        }

        ResizedByUser _container = new ResizedByUserDummy();
        class ResizedByUserDummy : ResizedByUser
        {
            public void WhenResized(Resized callMe)
            {
            }

            public int HeightDelta { get { return 0; } }
            public int WidthDelta { get { return 0; } }
        }
        void SpecialAnchorResizer.Apply(Rectangle myOriginalBounds, Size myParentOriginalSize, Resizable me, ResizedByUser container, bool rightToLeft, bool horizontalOnly)
        {
            if (!_enabled) return;

            _originalBounds = myOriginalBounds;
            _parentOriginalSize = myParentOriginalSize;
            _rightToLeft = rightToLeft;
            _horizontalOnly = horizontalOnly;
            _container = container;
            System.Drawing.Size parentLatestSize = _parentOriginalSize;
            Point parentLatestLocation;
            Rectangle myLatestBounds = _originalBounds;
            Resized resized =
                (newSize, newLocation, doNotPerformAnchor) =>
                {
                    parentLatestSize = newSize;
                    parentLatestLocation = newLocation;
                    if (doNotPerformAnchor)
                    {
                        _originalBounds = myLatestBounds;
                        _parentOriginalSize = parentLatestSize;
                        return;
                    }
                    if (!_enabled) return;
                    var r = GetNewBounds(newSize);
                    myLatestBounds = r;
                    me.SetBounds(r.Left, r.Top, System.Math.Max(0, r.Width), System.Math.Max(0, r.Height));
                };
            me.Anchor(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left);
            me.WhenBoundsChange(
                (newBounds, moveWithoutResettings) =>
                {
                    if (moveWithoutResettings)
                    {
                        _originalBounds.Offset(new Point(newBounds.X - myLatestBounds.X, newBounds.Y - myLatestBounds.Y));
                        myLatestBounds.Location = newBounds.Location;
                        return;
                    }
                    _originalBounds = newBounds;
                    myLatestBounds = newBounds;
                    _parentOriginalSize = parentLatestSize;
                });
            _container.WhenResized(resized);
        }

        void SpecialAnchorResizer.AdjustTop(int top, Action<int> setTop)
        {
            setTop(Fit(top, _container.HeightDelta, _topPercentage));
        }

        void SpecialAnchorResizer.AdjustLeft(int left, Action<int> setLeft)
        {
            setLeft(Fit(left, _container.WidthDelta, _rightToLeft ? Math.Max(0, 100 - _leftPercentage - _rightPercentage) : _leftPercentage));
        }

        void SpecialAnchorResizer.AdjustWidth(int width, Action<int> setWidth)
        {
            setWidth(Fit(width, _container.WidthDelta, _rightPercentage));
        }

        void SpecialAnchorResizer.AdjustHeight(int height, Action<int> setHeight)
        {
            setHeight(Fit(height, _container.HeightDelta, _bottomPercentage));
        }

        public override bool Equals(object obj)
        {
            var sa = obj as AdvancedAnchor;
            if (sa == null) return false;
            return sa._leftPercentage == _leftPercentage && sa._rightPercentage == _rightPercentage &&
                   sa._topPercentage == _topPercentage && sa._bottomPercentage == _bottomPercentage &&
                   sa._enabled == _enabled;
        }

        class TypeConverter : OurTypeConverter<AdvancedAnchor>
        {
            protected override string GetDescription(AdvancedAnchor item)
            {
                if (item._enabled)
                    return string.Join(", ", new string[]
                                                 {
                                                     item._leftPercentage.ToString(), item._rightPercentage.ToString(),
                                                     item._topPercentage.ToString(), item._bottomPercentage.ToString()
                                                 });
                else
                    return "Disabled";

            }

            public override bool CanConvertFrom(System.ComponentModel.ITypeDescriptorContext context, Type sourceType)
            {
                if (sourceType == typeof(string)) return true;
                return base.CanConvertFrom(context, sourceType);
            }

            public override object ConvertFrom(System.ComponentModel.ITypeDescriptorContext context,
                                               System.Globalization.CultureInfo culture, object value)
            {
                if (value is string)
                {
                    string[] splitted = ((string)value).Split(',');
                    if (splitted.Length != 4) throw new Firefly.Box.Advanced.InvalidInputException();
                    int[] numbers = new System.Collections.Generic.List<string>(splitted).ConvertAll<int>(
                        delegate (string source) { return int.Parse(source); }).ToArray();
                    return new AdvancedAnchor(numbers[0], numbers[1], numbers[2], numbers[3]);
                }
                return base.ConvertFrom(context, culture, value);
            }


            protected override System.ComponentModel.Design.Serialization.InstanceDescriptor CreateInstanceDescriptor(
                AdvancedAnchor item)
            {
                if (item._enabled)
                    return new System.ComponentModel.Design.Serialization.InstanceDescriptor(
                        typeof(AdvancedAnchor).GetConstructors()[0], new object[]
                                                                          {
                                                                              item._leftPercentage,
                                                                              item._rightPercentage,
                                                                              item._topPercentage,
                                                                              item._bottomPercentage
                                                                          });
                else
                    return new System.ComponentModel.Design.Serialization.InstanceDescriptor(
                        typeof(AdvancedAnchor).GetConstructors()[1], new object[]
                                                                          {
                                                                              item._leftPercentage,
                                                                              item._rightPercentage,
                                                                              item._topPercentage,
                                                                              item._bottomPercentage, false
                                                                          });
            }


            protected override string[] GetSortedPropertiesNames()
            {
                return new string[] { "Enabled", "LeftPercentage", "RightPercentage", "TopPercentage", "BottomPercentage" };
            }

            public override object CreateInstance(System.ComponentModel.ITypeDescriptorContext context,
                                                  System.Collections.IDictionary propertyValues)
            {
                return new AdvancedAnchor((int)propertyValues["LeftPercentage"],
                                          (int)propertyValues["RightPercentage"],
                                          (int)propertyValues["TopPercentage"],
                                          (int)propertyValues["BottomPercentage"], (bool)propertyValues["Enabled"]);
            }


        }

        public AdvancedAnchor Clone()
        {
            return new AdvancedAnchor(_leftPercentage, _rightPercentage, _topPercentage, _bottomPercentage, _enabled);
        }

        internal void SendMinimalBottomRight(Action<Point> toMe)
        {
            if (!_enabled) return;
            var leftPtg = _rightToLeft ? 100 - _leftPercentage : _leftPercentage;
            var x = ((decimal)(leftPtg + _rightPercentage)) / 100;
            var y = ((decimal)(_topPercentage + _bottomPercentage)) / 100;
            var x1 = ((decimal)leftPtg) / 100;
            var y1 = ((decimal)_topPercentage) / 100;
            toMe(new Point(Math.Max(leftPtg == 100 ? 0 : (int)Math.Round(_originalBounds.Left - _parentOriginalSize.Width * x1 / (1 - x1)), (int)Math.Round((x >= 1 ? 0 : _originalBounds.Right - Math.Max(_parentOriginalSize.Width - _originalBounds.Right, 0) * x / (1 - x)))),
                Math.Max(_topPercentage == 100 ? 0 : (int)Math.Round(_originalBounds.Top - _parentOriginalSize.Height * y1 / (1 - y1)), (int)Math.Round((y >= 1 ? 0 : _originalBounds.Bottom - Math.Max(_parentOriginalSize.Height - _originalBounds.Bottom, 0) * y / (1 - y))))));
        }

        internal bool UseRelativeDeferredLeftInRightToLeft()
        {
            return _leftPercentage != 0;
        }

        internal void ApplyFormLeftBinding(Action apply)
        {
            if (!_enabled || _leftPercentage == 0) apply();
        }

        internal void ApplyFormTopBinding(Action apply)
        {
            if (!_enabled || _topPercentage == 0) apply();
        }

        internal void ApplyFormWidthBinding(Action apply)
        {
            if (!_enabled || _rightPercentage == 0) apply();
        }

        internal void ApplyFormHeightBinding(Action apply)
        {
            if (!_enabled || _bottomPercentage == 0) apply();
        }

        Size SpecialAnchorResizer.GetOriginalSize()
        {
            return _originalBounds.Size;
        }
    }

    interface SpecialAnchorManager
    {
        void ApplySpecialAnchor(Control parent, bool horizontalOnly, bool fitInsideParent);
        void BoundsChanged(bool moveWithoutResettings);
        void Dispose();
        void AdjustTop(int top, Action<int> setTop);
        void AdjustLeft(int left, Action<int> setLeft);
        void AdjustWidth(int width, Action<int, int> setWidthAndClippedWidth);
        void AdjustHeight(int height, Action<int> setHeight);
        Size GetOriginalSize(Size currentSize);
        void ControlMoved();
        Rectangle AdjustBounds(Rectangle rectangle);
    }
    class SpecialAnchorManagerDummy : SpecialAnchorManager
    {
        public void ApplySpecialAnchor(Control parent, bool horizontalOnly, bool fitInsideParent)
        {
        }

        public void BoundsChanged(bool moveWithoutResettings)
        {
        }

        public void Dispose()
        {
        }

        public void AdjustTop(int top, Action<int> setTop)
        {
            setTop(top);
        }

        public void AdjustLeft(int left, Action<int> setLeft)
        {
            setLeft(left);
        }

        public void AdjustWidth(int width, Action<int, int> setWidthAndClippedWidth)
        {
            setWidthAndClippedWidth(width, 0);
        }

        public void AdjustHeight(int height, Action<int> setHeight)
        {
            setHeight(height);
        }

        public Size GetOriginalSize(Size currentSize)
        {
            return currentSize;
        }

        public void ControlMoved()
        {
        }

        public Rectangle AdjustBounds(Rectangle rectangle)
        {
            return rectangle;
        }
    }
    public interface ControlForSpecialAnchorManager
    {
        Control Parent { get; }
        void SetBounds(int left, int top, int width, int height, int clippedWidth);
        void SetAnchor(AnchorStyles anchorStyles);
        Rectangle GetCurrentBounds();
    }
    class SpecialAnchorManagerClass : Resizable, SpecialAnchorManager
    {
        ControlForSpecialAnchorManager _control;
        public delegate System.Drawing.Rectangle GetCurrentBounds();
        SpecialAnchorResizer _resizer;

        public SpecialAnchorManagerClass(ControlForSpecialAnchorManager control, SpecialAnchorResizer resizer)
        {
            _control = control;
            _resizer = resizer;
        }

        HasDisplaySize _container = null;

        Resized _parentResized = delegate { };
        bool _fitInsideParent;

        void DisplaySizeChanged(Size newSize, bool doNotPerformAnchor)
        {
            _parentResized(newSize, _container.Location, doNotPerformAnchor);
        }

        bool _suspendWhileSettingBounds = false;
        void Resizable.SetBounds(int left, int top, int width, int height)
        {
            _suspendWhileSettingBounds = true;
            try
            {
                var parentScrollable = _control.Parent as ScrollableControl;
                if (parentScrollable != null)
                {
                    left += parentScrollable.AutoScrollPosition.X;
                    top += parentScrollable.AutoScrollPosition.Y;
                }
                var w = GetWidth(left, width);
                _control.SetBounds(GetLeft(left), top, w, height, w < width ? width - w : 0);
            }
            finally { _suspendWhileSettingBounds = false; }
        }

        class ResizedByUserClass : ResizedByUser
        {
            SpecialAnchorManagerClass _parent;
            public ResizedByUserClass(SpecialAnchorManagerClass parent)
            {
                _parent = parent;
            }
            public void WhenResized(Resized callMe)
            {
                _parent._parentResized = callMe;
            }

            public int HeightDelta
            {
                get
                {
                    return _parent._container == null ? 0 : _parent._container.FastDisplaySize.Height - _parent._container.OriginalDisplaySize.Height;
                }
            }

            public int WidthDelta
            {
                get
                {
                    return _parent._container == null ? 0 : _parent._container.FastDisplaySize.Width - _parent._container.OriginalDisplaySize.Width;
                }
            }
        }

        public void ApplySpecialAnchor(Control myParent, bool horizontalOnly, bool fitInsideParent)
        {
            Deregister();
            if (myParent == null) return;

            _fitInsideParent = fitInsideParent;
            _container = myParent as HasDisplaySize;
            if (_container == null)
                _container = new DummyHasDisplaySizeForControl(myParent);
            _container.DisplaySizeChanged += DisplaySizeChanged;
            _parentResized = delegate { };
            _resizer.Apply(_control.GetCurrentBounds(), _container.OriginalClientSize, this, new ResizedByUserClass(this), myParent.FindForm() != null && myParent.FindForm().RightToLeft == RightToLeft.Yes, horizontalOnly);
            if (_container.OriginalClientSize != _container.ClientSize || _fitInsideParent)
            {
                _parentResized(_container.ClientSize, _container.Location, false);
                _parentResized(_container.DisplaySize, _container.Location, true);
            }
            else
                _parentResized(_container.FastDisplaySize, _container.Location, true);
        }

        void Deregister()
        {
            if (_container != null)
            {
                _container.DisplaySizeChanged -= DisplaySizeChanged;
                _container = null;
            }
        }
        public void Dispose()
        {
            Deregister();
        }

        public void AdjustTop(int top, Action<int> setTop)
        {
            _resizer.AdjustTop(top, setTop);
        }

        public void AdjustLeft(int left, Action<int> setLeft)
        {
            _resizer.AdjustLeft(left, l => setLeft(GetLeft(l)));
        }

        public void AdjustWidth(int width, Action<int, int> setWidthAndClippedWidth)
        {
            _resizer.AdjustWidth(width, w =>
            {
                var w1 = GetWidth(GetBounds().Left, w);
                setWidthAndClippedWidth(w1, w1 < w ? w - w1 : 0);
            });
        }

        public void AdjustHeight(int height, Action<int> setHeight)
        {
            _resizer.AdjustHeight(height, setHeight);
        }

        private WhenBoundsChangeListener _listener = delegate { };
        void Resizable.WhenBoundsChange(WhenBoundsChangeListener listener)
        {
            _listener = listener;
        }

        public void BoundsChanged(bool moveWithoutResettings)
        {
            if (_suspendWhileSettingBounds) return;
            _listener(GetBounds(), moveWithoutResettings);
        }

        public void Anchor(AnchorStyles anchorStyles)
        {
            _control.SetAnchor(anchorStyles);
        }

        public Rectangle GetBounds()
        {
            var b = _control.GetCurrentBounds();
            var parentScrollable = _control.Parent as ScrollableControl;
            if (parentScrollable != null)
                b.Offset(-parentScrollable.AutoScrollPosition.X, -parentScrollable.AutoScrollPosition.Y);

            return b;
        }

        public Size GetOriginalSize(Size currentSize)
        {
            return _resizer.GetOriginalSize();
        }

        int GetWidth(int left, int width)
        {
            if (_fitInsideParent)
            {
                var x = left - GetLeft(left);
                if (x < 0) width += x;
                width = Math.Max(0, Math.Min(width, _container.Location.X + _container.ClientSize.Width - _container.Padding.Width - GetLeft(left) - 1));
            }
            return width;
        }

        int GetLeft(int left)
        {
            return _fitInsideParent ? Math.Max(left, _container.Location.X + _container.Padding.Width) : left;
        }

        public void ControlMoved()
        {
            if (_fitInsideParent && _container != null)
                _parentResized(_container.DisplaySize, _container.Location, false);
        }

        public Rectangle AdjustBounds(Rectangle rectangle)
        {
            if (_fitInsideParent)
            {
                return new Rectangle(rectangle.X, rectangle.Y, GetWidth(rectangle.X, rectangle.Width), rectangle.Height);
            }
            else
                return rectangle;
        }
    }

    delegate void DisplaySizeChanged(System.Drawing.Size newSize, bool doNotPerformAnchor);

    interface HasDisplaySize
    {
        Size DisplaySize { get; }
        Size OriginalDisplaySize { get; }
        Size FastDisplaySize { get; }
        event DisplaySizeChanged DisplaySizeChanged;
        Size ClientSize { get; }
        Size OriginalClientSize { get; }
        Point Location { get; }
        Size Padding { get; }
    }

    class DummyHasDisplaySizeForControl : HasDisplaySize
    {
        System.Windows.Forms.Control _c;

        public DummyHasDisplaySizeForControl(Control c)
        {
            _c = c;
        }

        public Size DisplaySize
        {
            get { return _c.ClientSize; }
        }

        public Size OriginalDisplaySize
        {
            get { return _c.ClientSize; }
        }
        public Size FastDisplaySize
        {
            get { return _c.ClientSize; }
        }

        DisplaySizeChanged _displaySizeChanged = delegate { };
        public event DisplaySizeChanged DisplaySizeChanged
        {
            add
            {
                _displaySizeChanged = value;
                _c.Resize += _c_ClientSizeChanged;
            }
            remove
            {
                _displaySizeChanged = delegate { };
                _c.Resize -= _c_ClientSizeChanged;
            }
        }

        public Size ClientSize
        {
            get { return _c.ClientSize; }
        }

        public Size OriginalClientSize
        {
            get { return _c.ClientSize; }
        }

        public Point Location
        {
            get
            {
                return _c.Location;
            }
        }

        public Size Padding
        {
            get
            {
                return Size.Empty;
            }
        }

        void _c_ClientSizeChanged(object sender, EventArgs e)
        {
            _displaySizeChanged(_c.ClientSize, false);
        }
    }
}