using System;
using System.Collections;
using System.Collections.Generic;
using System.Windows.Forms;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.Printing;

namespace Firefly.Box.UI
{
    class ZOrder
    {
        System.Windows.Forms.Control _control;
        Func<bool> _autoZOrder;
        List<System.Windows.Forms.Control> _originalControlsZOrder = new List<System.Windows.Forms.Control>();
        List<System.Windows.Forms.Control> _lastArrangedControls = new List<System.Windows.Forms.Control>();
        Func<bool> _designMode;
        Func<bool> _ignoreZOrderValue;


        public ZOrder(Control control, Func<bool> autoZOrder, Func<bool> designMode, Func<bool> ignoreZOrderValue)
        {
            _control = control;
            _autoZOrder = autoZOrder;
            _designMode = designMode;
            _ignoreZOrderValue = ignoreZOrderValue;
        }

        static int GetLayerIndex(ZOrdered c)
        {
            var l = c.GetLayer();
            if (l != null)
            {
                if (l.IsBackground()) return 0;
                if (l.IsBehindControls()) return 2;
            }
            return 3;
        }

        static int CompareLayer(ZOrdered x, ZOrdered y)
        {
            return Comparer.Default.Compare(GetLayerIndex(x), GetLayerIndex(y));
        }

        static int GetLayerIndexIgnoreBehindControl(ZOrdered c)
        {
            var l = c.GetLayer();
            if (l != null)
            {
                if (l.IsBackground() || l.IsBehindControls()) return 0;
            }
            return 1;
        }

        static int CompareLayerIgnoreBehindControl(ZOrdered x, ZOrdered y)
        {
            return Comparer.Default.Compare(GetLayerIndexIgnoreBehindControl(x), GetLayerIndexIgnoreBehindControl(y));
        }

        interface ZOrdered
        {
            ControlLayer GetLayer();
            int ZOrder { get; }
            int GetTop();
            int GetLeft();
        }

        class ZOrderedForControlBase : ZOrdered
        {
            ControlBase _cb;

            public ZOrderedForControlBase(ControlBase cb)
            {
                _cb = cb;
            }

            public ControlLayer GetLayer()
            {
                return _cb._GetLayer();
            }

            public int GetTop()
            {
                return _cb.Top + _cb._GetTopPaddingForPaintingArea();
            }

            public int GetLeft()
            {
                return _cb.Left + _cb._GetLeftPaddingForPaintingArea();
            }

            public int ZOrder
            {
                get { return _cb.ZOrder; }
            }
        }

        class ZOrderedForForm : ZOrdered
        {
            Form _f;

            public ZOrderedForForm(Form f)
            {
                _f = f;
            }

            public ControlLayer GetLayer()
            {
                return _f.ParticipateInZOrder ? ContainerControlLayer.Instance : null;
            }

            public int GetTop()
            {
                return _f.Top;
            }

            public int GetLeft()
            {
                return _f.Left;
            }

            public int ZOrder
            {
                get { return 0; }
            }
        }

        class ZOrderedForOtherControls : ZOrdered
        {
            Control _c;

            public ZOrderedForOtherControls(Control c)
            {
                _c = c;
            }

            public ControlLayer GetLayer()
            {
                return null;
            }

            public int GetTop()
            {
                return _c.Top;
            }

            public int GetLeft()
            {
                return _c.Left;
            }

            public int ZOrder
            {
                get { return 0; }
            }
        }

        static ZOrdered GetZOrdered(Control c)
        {
            var cb = c as ControlBase;
            if (cb != null) return new ZOrderedForControlBase(cb);
            var f = c as Form;
            if (f != null) return new ZOrderedForForm(f);
            return new ZOrderedForOtherControls(c);
        }

        static Stack<ControlBase> GetPseudoContainersStack(ControlBase cb)
        {
            var x = new Stack<ControlBase>();
            var c = cb;
            do
            {
                x.Push(c);
            }
            while ((c = c._GetPseudoContainer()) != null);
            return x;
        }

        List<Control> GetSortedControls(Func<ZOrdered, ZOrdered, int> layerComparison)
        {
            var controls = new List<Control>(_originalControlsZOrder.ToArray());
            InsertionSort(controls,
                (x, y) =>
                {
                    var cbX = x as ControlBase;
                    var cbY = y as ControlBase;
                    if (cbX != null && cbY != null)
                    {
                        var cStackX = GetPseudoContainersStack(cbX);
                        var cStackY = GetPseudoContainersStack(cbY);

                        do
                        {
                            if (cStackX.Count > 0)
                                cbX = cStackX.Pop();
                            if (cStackY.Count > 0)
                                cbY = cStackY.Pop();
                        } while (cbX == cbY);

                        if (cbX._GetPseudoContainer() == cbY)
                            return -1;
                        else if (cbY._GetPseudoContainer() == cbX)
                            return 1;

                        x = cbX;
                        y = cbY;
                    }
                    var zoX = GetZOrdered(x);
                    var zoY = GetZOrdered(y);

                    var compareLayer = layerComparison(zoY, zoX);
                    if (compareLayer != 0) return compareLayer;

                    if (zoX.GetLayer() != null && zoY.GetLayer() != null)
                        return CompareWithoutBackgroundLayer(zoX, zoY);
                    return 0;
                });
            return controls;
        }

        bool _suspend = false;
        bool _arrangeZOrderAfterResume;
        void ArrangeZOrder()
        {
            if (_control.IsDisposed) return;
            if (_suspend)
            {
                _arrangeZOrderAfterResume = true;
                return;
            }

            var controls = GetSortedControls(CompareLayer);

            _suspendWhileChandingZOrder = true;
            try
            {
                var i = 0;
                for (; i < controls.Count; i++)
                    if (_control.Controls[i] != controls[i])
                    {
                        _control.Controls.SetChildIndex(_control.Controls[i], controls.IndexOf(_control.Controls[i]));
                        break;
                    }
                for (; i < controls.Count; i++)
                    if (_control.Controls[i] != controls[i])
                        _control.Controls.SetChildIndex(controls[i], i);
            }
            finally
            {
                _suspendWhileChandingZOrder = false;
                _lastArrangedControls = controls;
            }
        }

        static void InsertionSort<T>(IList<T> list, Comparison<T> comparison)
        {
            int count = list.Count;
            for (int j = 1; j < count; j++)
            {
                T key = list[j];

                int i = j - 1;
                for (; i >= 0 && comparison(list[i], key) > 0; i--)
                {
                    list[i + 1] = list[i];
                }
                list[i + 1] = key;
            }
        }

        static int CompareWithoutBackgroundLayer(ZOrdered cbX, int xTop, int xLeft, ZOrdered cbY, int yTop, int yLeft, bool autoZOrder, bool ignoreZOrderValue)
        {
            if (autoZOrder)
            {
                var result = 0;
                result = xTop.CompareTo(yTop);
                if (result != 0) return result;
                result = xLeft.CompareTo(yLeft);
                if (result != 0) return result;
            }
            return ignoreZOrderValue ? 0 : cbX.ZOrder.CompareTo(cbY.ZOrder);
        }

        public static int Compare(ControlBase x, int xLeftOffset, ControlBase y, int yLeftOffset, bool autoZOrder, bool ignoreZOrderValue)
        {
            var compareLayer = CompareLayer(GetZOrdered(x), GetZOrdered(y));
            if (compareLayer != 0) return compareLayer;

            return CompareWithoutBackgroundLayer(GetZOrdered(x), x.DeferredTop, x.DeferredLeft + xLeftOffset, GetZOrdered(y), y.DeferredTop, y.DeferredLeft + yLeftOffset, autoZOrder, ignoreZOrderValue);
        }

        public void Init()
        {
            _control.ControlAdded += _control_ControlAdded;
            _control.ControlRemoved += _control_ControlRemoved;
            _control.Layout += _control_Layout;
        }

        void _control_Layout(object sender, LayoutEventArgs args)
        {
            if (!_suspendWhileChandingZOrder && args.AffectedControl != null && args.AffectedProperty == "ChildIndex"
                        && _control.Controls.GetChildIndex(args.AffectedControl) != _lastArrangedControls.IndexOf(args.AffectedControl))
            {
                _originalControlsZOrder.Remove(args.AffectedControl);
                _originalControlsZOrder.Insert(_control.Controls.GetChildIndex(args.AffectedControl),
                                               args.AffectedControl);
                ArrangeZOrder();
                return;
            }

            if (args.AffectedControl == null ||
                (args.AffectedControl != _control && args.AffectedControl.Parent != _control)) return;

            if (_autoZOrder() && Array.IndexOf(new[] { "Bounds", "Location", "Size" }, args.AffectedProperty) != -1 ||
                (args.AffectedProperty == CausesZOrderChange))
            {
                ArrangeZOrder();
                return;
            }

            if (!_designMode() || args.AffectedProperty != "Visible") return;

            var c = _control.Controls;
            if (c.Count != _lastArrangedControls.Count)
            {
                ArrangeZOrder();
                return;
            }
            for (var i = 0; i < c.Count; i++)
            {
                if (_lastArrangedControls[i] == c[i]) continue;
                ArrangeZOrder();
                return;
            }
        }

        void _control_ControlRemoved(object sender, ControlEventArgs e)
        {
            _originalControlsZOrder.Remove(e.Control);
            ArrangeZOrder();
        }

        void _control_ControlAdded(object sender, ControlEventArgs e)
        {
            _originalControlsZOrder.Add(e.Control);
            ArrangeZOrder();
        }

        bool _suspendWhileChandingZOrder = false;

        public const string CausesZOrderChange = "CausesZOrderChange";

        public void Dispose()
        {
            _control.ControlAdded -= _control_ControlAdded;
            _control.ControlRemoved -= _control_ControlRemoved;
            _control.Layout -= _control_Layout;

        }

        public void RunWhileSuspended(Action a)
        {
            _suspend = true;
            _arrangeZOrderAfterResume = false;
            try
            {
                a();
            }
            finally
            {
                _suspend = false;
                if (_arrangeZOrderAfterResume)
                    ArrangeZOrder();
            }
        }

        public void ForEach(Action<Control> doThis)
        {
            var controls = GetSortedControls(CompareLayerIgnoreBehindControl);
            for (var i = controls.Count - 1; i >= 0; i--)
                doThis(controls[i]);
        }

        int CompareWithoutBackgroundLayer(ZOrdered cbX, ZOrdered cbY)
        {
            return CompareWithoutBackgroundLayer(cbY, cbY.GetTop(), cbY.GetLeft(), cbX, cbX.GetTop(), cbX.GetLeft(), _autoZOrder(), _ignoreZOrderValue());
        }

        public void SetChildIndex(Control control, Control toBeInFrontOfThisControl)
        {
            _originalControlsZOrder.Remove(control);
            _originalControlsZOrder.Insert(_originalControlsZOrder.IndexOf(toBeInFrontOfThisControl), control);
            _suspendWhileChandingZOrder = true;
            try
            {
                var i = 0;
                if ((i = _control.Controls.GetChildIndex(toBeInFrontOfThisControl)) >= 0)
                    _control.Controls.SetChildIndex(control, i);
            }
            finally
            {
                _suspendWhileChandingZOrder = false;
            }
            ArrangeZOrder();
        }
    }

    interface ControlLayer
    {
        bool IsBackground();
        bool IsBehindControls();
    }

    class BackgroundControlLayer : ControlLayer
    {
        public static BackgroundControlLayer Instance = new BackgroundControlLayer();

        public bool IsBackground()
        {
            return true;
        }

        public bool IsBehindControls()
        {
            return false;
        }
    }

    class ContainerControlLayer : ControlLayer
    {
        public static ContainerControlLayer Instance = new ContainerControlLayer();
        public bool IsBackground()
        {
            return false;
        }

        public bool IsBehindControls()
        {
            return false;
        }
    }

    class ActiveTextBoxLayer : ControlLayer
    {
        public static ActiveTextBoxLayer Instance = new ActiveTextBoxLayer();

        public bool IsBackground()
        {
            return false;
        }

        public bool IsBehindControls()
        {
            return true;
        }
    }

    class NormalControlLayer : ControlLayer
    {
        public static NormalControlLayer Instance = new NormalControlLayer();

        public bool IsBackground()
        {
            return false;
        }

        public bool IsBehindControls()
        {
            return false;
        }
    }
}
