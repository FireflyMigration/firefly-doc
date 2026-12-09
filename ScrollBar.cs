using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.Designer;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.UI
{
    /// <summary>
    /// Represents a standard windows ScrollBar.
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]
    [ToolboxBitmap(typeof(System.Windows.Forms.VScrollBar))]
#if NET6_0_OR_GREATER
    [Designer(nameof(InputControlDataDesigner))]
#else
    [System.ComponentModel.Designer(typeof(InputControlDataDesigner))]
#endif
    public class ScrollBar : InputControlBase
    {
        myScrollBar _scrollBar;
        DataRecomputeMonitor<Number> _dataMonitor;

        public ScrollBar()
        {
            _scrollBar = new myScrollBar(this) { TabStop = true };
            this.Controls.Add(_scrollBar);
            SmallChange = LargeChange = 1;

            _dataMonitor = new DataRecomputeMonitor<Number>(
                obj =>
                {
                    Firefly.Box.Context.Current.InvokeUICommand(() =>
                    _scrollBar.Value = Adjust(Math.Max(Minimum,
                        Math.Min(Maximum, obj))));
                }, 0);
            _scrollBar.Scroll +=
                (sender, args) =>
                {
                    _actionsForControls.BeginInvoke(
                        () =>
                        {
                            _data.UserChangedValueTo((Number)_scrollBar.Value / _multiplier);
                            Context.Current.UICommands.Flush(false);
                        });
                };

            AddKeyListener(Keys.Up, () => ScrollOrientation == System.Windows.Forms.ScrollOrientation.VerticalScroll);
            AddKeyListener(Keys.Down, () => ScrollOrientation == System.Windows.Forms.ScrollOrientation.VerticalScroll);
            AddKeyListener(Keys.Left, () => ScrollOrientation == System.Windows.Forms.ScrollOrientation.HorizontalScroll);
            AddKeyListener(Keys.Right, () => ScrollOrientation == System.Windows.Forms.ScrollOrientation.HorizontalScroll);
        }

        internal override void RepositionChildControls()
        {
            _scrollBar.Bounds = this.ClientRectangle;
        }

        internal override void _BindProperties(PropertyBinder binder)
        {
            base._BindProperties(binder);
            binder.BindProperties(_dataMonitor);
        }

        internal override void RefreshData()
        {
            _dataMonitor.ForceRecalculationAndUpdate();
        }

        internal override void _Focus()
        {
            _scrollBar.Select();
        }

        protected override Size DefaultSize
        {
            get
            {
                using (var sb = new VScrollBar())
                    return sb.Size;
            }
        }

        ScrollBarData _data = ScrollBarData.Null;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ScrollBarData Data
        {
            get
            {
                return _data;
            }
            set
            {
                _data = value ?? ScrollBarData.Null;
                base.SetData(value);
                _dataMonitor.SetValue(_data, () => _data.GetCurrentValue());
                if (string.IsNullOrEmpty(_inputRange))
                    RangeTextParser.Parse(_data.GetInputRange(), new myRangeParserClient(this), false);
            }
        }

        string _inputRange = "";
        public string InputRange
        {
            get { return _inputRange; }
            set
            {
                _inputRange = value;
                RangeTextParser.Parse(_inputRange, new myRangeParserClient(this), false);
            }
        }

        class myRangeParserClient : RangeTextParserClient
        {
            ScrollBar _parent;

            public myRangeParserClient(ScrollBar parent)
            {
                _parent = parent;
            }

            public void Add(string value, bool startsWithSlashSpace)
            {
            }

            public void Add(string fromValue, string toValue)
            {
                _parent.Minimum = Number.Parse(fromValue.Trim());
                _parent.Maximum = Number.Parse(toValue.Trim());
            }
        }

        ScrollOrientation _scrollOrientation = ScrollOrientation.HorizontalScroll;
        public System.Windows.Forms.ScrollOrientation ScrollOrientation
        {
            get { return _scrollOrientation; }
            set { _scrollOrientation = value; }
        }

        double Adjust(int x)
        {
            return x / _multiplier;
        }

        int Adjust(double x)
        {
            return (int)(x * _multiplier);
        }

        public double Minimum
        {
            get { return Adjust(_scrollBar.Minimum); }
            set { _scrollBar.Minimum = Adjust(value); }
        }

        public double Maximum
        {
            get { return Adjust(_scrollBar.Maximum); }
            set { _scrollBar.Maximum = Adjust(value); }
        }

        public double LargeChange
        {
            get { return Adjust(_scrollBar.LargeChange); }
            set { _scrollBar.LargeChange = Adjust(value); }
        }

        public double SmallChange
        {
            get { return _scrollBar.SmallChange; }
            set
            {
                var x = value.ToString(CultureInfo.InvariantCulture);
                int newMult = 1;
                if (x.Contains("."))
                {
                    x = x.Substring(x.IndexOf(".") + 1);
                    for (int i = 0; i < x.Length; i++)
                    {
                        newMult *= 10;
                    }
                }
                if (newMult > _multiplier)
                {
                    _scrollBar.Maximum = _scrollBar.Maximum * newMult / _multiplier;
                    _scrollBar.Value = _scrollBar.Value * newMult / _multiplier;
                    _scrollBar.Minimum = _scrollBar.Minimum * newMult / _multiplier;
                    _scrollBar.LargeChange = _scrollBar.LargeChange * newMult / _multiplier;
                    _multiplier = newMult;
                }
                var val = Adjust(value);
                if (_scrollBar.LargeChange < val)
                    _scrollBar.LargeChange = val;
                _scrollBar.SmallChange = val;

            }
        }

        int _multiplier = 1;

        class myScrollBar : System.Windows.Forms.ScrollBar
        {
            ScrollBar _parent;

            public myScrollBar(ScrollBar parent)
            {
                _parent = parent;
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    var cp = base.CreateParams;
                    if (_parent != null && _parent.ScrollOrientation == ScrollOrientation.VerticalScroll)
                        cp.Style |= 1;
                    return cp;
                }
            }
        }
    }
}