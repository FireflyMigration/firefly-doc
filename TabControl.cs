using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms.VisualStyles;
using Firefly.Box.Advanced;
using Firefly.Box.Printing.Advanced;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.Printing;
using System.Drawing;
using System.Windows.Forms;
using WizardOfOz.Witch.UI;
using ContentAlignment = System.Drawing.ContentAlignment;
using Firefly.Box.Testing;

namespace Firefly.Box.UI
{
    /// <summary>
    /// Represents a standard windows tab control.
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]
    [ToolboxBitmap(typeof(System.Windows.Forms.TabControl))]
#if NET6_0_OR_GREATER
    [System.ComponentModel.Designer(nameof(TabControl.TabControlDesigner))]
#else
    [System.ComponentModel.Designer(typeof(TabControl.TabControlDesigner))]
#endif
    public class TabControl : ListControlBase, ListControlInterface
    {
        internal class TabControlDesigner : Firefly.Box.UI.Designer.ControlDesigner<TabControl>
        {
            protected override bool GetHitTest(Point point)
            {
                var p = Instance.PointToClient(point);

                return Instance.IsMouseArea(new MouseEventArgs(MouseButtons.Left, 1, p.X, p.Y, 0));
            }
            public override void InitializeNewComponent(System.Collections.IDictionary defaultValues)
            {
                base.InitializeNewComponent(defaultValues);
                SetDefaultValue("Values", "Tab 1,Tab 2");
            }
            public override void BuildDesigner(Firefly.Box.UI.Designer.IDesignerBuilder builder)
            {
                TabControl.BuildDesigner(builder, () => Instance, this);
            }
        }

        internal bool IsMouseArea(MouseEventArgs args)
        {
            return _mouseListener.IsArea(args);
        }

        internal static void BuildDesigner(Designer.IDesignerBuilder builder, Func<TabControl> instance, IServiceProvider sp)
        {
            builder.AddDataProperty();
            builder.AddProperty("Values", "Values");
            builder.AddProperty("DisplayValues", "Display Values");
            builder.AddAction("Show Next Tab", delegate { instance().NextTab(); });
            builder.AddAction("Show Previous Tab", delegate { instance().PreviousTab(); });

            builder.AddAction("Select Bound Controls",
                delegate
                {
                    System.ComponentModel.Design.ISelectionService selectionService =
                (System.ComponentModel.Design.ISelectionService)sp.GetService(
                typeof(System.ComponentModel.Design.ISelectionService));
                    System.Collections.ICollection selected = selectionService.GetSelectedComponents();

                    var x = new List<object>();
                    foreach (var item in selected)
                        x.Add(item);

                    var f = instance().FindForm();
                    if (f != null)
                        foreach (var item in f.Controls)
                        {
                            var cb = item as ControlBase;
                            if (cb != null && cb.BoundTo != null && cb.BoundTo.Control == instance())
                                x.Add(cb);
                        }

                    selectionService.SetSelectedComponents(new IComponent[] { });
                    selectionService.SetSelectedComponents(x);
                });
        }

        public bool UseVisualStyles { get; set; }
        protected virtual Image GetImage(string imageLocation)
        {
            return string.IsNullOrEmpty(imageLocation) ? null : Image.FromFile(imageLocation);
        }

        const int TAB_IMAGE_SIZE = 16;

        public TabControl()
        {
            UseVisualStyles = true;
            _imageSeparator = new ImageSeparator(GetImage);
            _mouseListener = new MouseClickListener(this, _RaiseSpecialTabControlExpand);
            AddKeyListener(Keys.Right, (Action)NextTab);
            AddKeyListener(Keys.Left, (Action)PreviousTab);
            AllowChangeInBrowse = true;


            _getSelectedTabColor = DefaultGetSelectedTabColor;
            _getSelectedTabTextColor = DefaultGetSelectedTabTextColor;
            _getSelectedTabFont = DefaultGetSelectedTabFont;

            _selectedTabColor = new Property<Color>(_GetDefaultBackColor());
            _selectedTabTextColor = new Property<Color>(_GetDefaultForeColor());
            _selectedTabFont = new Property<Font>(_GetDefaultFont());

            _imageFileName = new Property<string>(
                delegate (string value)
                {
                    Invalidate();
                }, string.Empty);
            AllowChangeInBrowse = true;

            UseMnemonic = true;

            _titleForeColor = new Property<Color>(Color.Empty);
            _titleBackColor = new Property<Color>(Color.Empty);

            _titleColorScheme = UI.ColorScheme.Create(_titleForeColor, _titleBackColor,
                                             "TitleForeColor", "TitleBackColor", "TitleColorScheme");

            _scrollBar = new myHScrollBar()
            {
                Size = new Size(34, 19),
                Location = new Point(Width - 34, 0),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                LargeChange = 1,
                Visible = false
            };
            _scrollBar.ValueChanged +=
                (sender, args) =>
                {
                    _clearMouseListenerAtNextPaint = true;
                    DoInvalidate();
                };
            Controls.Add(_scrollBar);
        }

        class myHScrollBar : Control
        {
            enum ButtonID
            {
                None = 0,
                Right = 1,
                Left = 2,
            }

            ButtonID pushed = ButtonID.None;
            ButtonID captured = ButtonID.None;
            ButtonID mouseOver = ButtonID.None;

            Timer timer;
            int timerInterval;

            bool doubleClickFired = false;
            int defaultButtonsHeight = 19;

            public int LargeChange { get; set; }
            event EventHandler _valueChanged;
            public event EventHandler ValueChanged
            {
                add
                {
                    _valueChanged += value;
                }
                remove
                {
                    _valueChanged -= value;
                }
            }
            public int Maximum { get; set; }
            public int Value { get; set; }

            internal myHScrollBar()
            {
                SetStyle(ControlStyles.Opaque | ControlStyles.FixedHeight | ControlStyles.FixedWidth, true);
                SetStyle(ControlStyles.Selectable, false);
            }

            void BeginButtonPress(MouseEventArgs e)
            {
                var halfWidth = Size.Width / 2;

                if (e.X > halfWidth)
                {
                    pushed = captured = ButtonID.Right;
                    Invalidate();

                }
                else
                {
                    pushed = captured = ButtonID.Left;
                    Invalidate();
                }
                Capture = true;
                Click(pushed);
                StartTimer();
            }

            void EndButtonPress()
            {
                pushed = ButtonID.None;
                captured = ButtonID.None;
                StopTimer();
                Capture = false;
                Invalidate();
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                //this.parent.FocusInternal();

                if (/*!parent.ValidationCancelled && */e.Button == MouseButtons.Left)
                {
                    BeginButtonPress(e);
                }
                if (e.Clicks == 2 && e.Button == MouseButtons.Left)
                {
                    doubleClickFired = true;
                }
                //parent.OnMouseDown(parent.TranslateMouseEvent(this, e));
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                if (Capture)
                {
                    Rectangle rect = ClientRectangle;
                    rect.Width /= 2;

                    if (captured == ButtonID.Right)
                    {
                        rect.X += rect.Width;
                    }

                    if (rect.Contains(e.X, e.Y))
                    {
                        if (pushed != captured)
                        {
                            StartTimer();
                            pushed = captured;
                            Invalidate();
                        }

                    }
                    else
                    {
                        if (pushed != ButtonID.None)
                        {
                            StopTimer();
                            pushed = ButtonID.None;
                            Invalidate();
                        }
                    }
                }

                Rectangle rectRight = ClientRectangle, rectLeft = ClientRectangle;
                rectLeft.Width /= 2;
                rectRight.X += rectRight.Width / 2;

                if (rectRight.Contains(e.X, e.Y))
                {
                    mouseOver = ButtonID.Right;
                    Invalidate();
                }
                else if (rectLeft.Contains(e.X, e.Y))
                {
                    mouseOver = ButtonID.Left;
                    Invalidate();
                }
                //parent.OnMouseMove(parent.TranslateMouseEvent(this, e));
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {

                if (/*!parent.ValidationCancelled && */e.Button == MouseButtons.Left)
                {
                    EndButtonPress();
                }

                /*
                Point pt = new Point(e.X, e.Y);
                pt = PointToScreen(pt);

                MouseEventArgs me = parent.TranslateMouseEvent(this, e);
                if (e.Button == MouseButtons.Left)
                {
                    if (!parent.ValidationCancelled && UnsafeNativeMethods.WindowFromPoint(pt.X, pt.Y) == Handle)
                    {
                        if (!doubleClickFired)
                        {
                            this.parent.OnClick(me);
                        }
                        else
                        {
                            doubleClickFired = false;
                            this.parent.OnDoubleClick(me);
                            this.parent.OnMouseDoubleClick(me);
                        }
                    }
                    doubleClickFired = false;
                }

                parent.OnMouseUp(me);
                */
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                mouseOver = ButtonID.None;
                Invalidate();

                // parent.OnMouseLeave(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var halfWidth = ClientSize.Width / 2;

                if (Application.RenderWithVisualStyles)
                {
                    VisualStyleRenderer vsr = new VisualStyleRenderer(mouseOver == ButtonID.Right ? VisualStyleElement.Spin.UpHorizontal.Hot : VisualStyleElement.Spin.UpHorizontal.Normal);

                    if (!Enabled)
                    {
                        vsr.SetParameters(VisualStyleElement.Spin.UpHorizontal.Disabled);
                    }
                    else if (pushed == ButtonID.Right)
                    {
                        vsr.SetParameters(VisualStyleElement.Spin.UpHorizontal.Pressed);
                    }

                    vsr.DrawBackground(e.Graphics, new Rectangle(halfWidth, 0, halfWidth, defaultButtonsHeight)/*, HandleInternal*/);

                    if (!Enabled)
                    {
                        vsr.SetParameters(VisualStyleElement.Spin.DownHorizontal.Disabled);
                    }
                    else if (pushed == ButtonID.Left)
                    {
                        vsr.SetParameters(VisualStyleElement.Spin.DownHorizontal.Pressed);
                    }
                    else
                    {
                        vsr.SetParameters(mouseOver == ButtonID.Left ? VisualStyleElement.Spin.DownHorizontal.Hot : VisualStyleElement.Spin.DownHorizontal.Normal);
                    }

                    vsr.DrawBackground(e.Graphics, new Rectangle(0, 0, halfWidth, defaultButtonsHeight)/*, HandleInternal*/);
                }
                else
                {
                    ControlPaint.DrawScrollButton(e.Graphics,
                                                  new Rectangle(halfWidth, 0, halfWidth, defaultButtonsHeight),
                                                  ScrollButton.Right,
                                                  pushed == ButtonID.Right ? System.Windows.Forms.ButtonState.Pushed : (Enabled ? System.Windows.Forms.ButtonState.Normal : System.Windows.Forms.ButtonState.Inactive));

                    ControlPaint.DrawScrollButton(e.Graphics,
                                                  new Rectangle(0, 0, halfWidth, defaultButtonsHeight),
                                                  ScrollButton.Left,
                                                  pushed == ButtonID.Left ? System.Windows.Forms.ButtonState.Pushed : (Enabled ? System.Windows.Forms.ButtonState.Normal : System.Windows.Forms.ButtonState.Inactive));
                }

                if (halfWidth != (ClientSize.Width + 1) / 2)
                {
                    using (Pen pen = new Pen(this.Parent.BackColor))
                    {
                        Rectangle clientRect = ClientRectangle;
                        e.Graphics.DrawLine(pen, clientRect.Left, clientRect.Bottom - 1, clientRect.Right - 1, clientRect.Bottom - 1);
                    }
                }

                base.OnPaint(e);
            }

            void StartTimer()
            {
                //parent.OnStartTimer();
                if (timer == null)
                {
                    timer = new Timer();
                    timer.Tick += new EventHandler(TimerHandler);
                }

                this.timerInterval = 500;

                timer.Interval = this.timerInterval;
                timer.Start();
            }

            void StopTimer()
            {
                if (timer != null)
                {
                    timer.Stop();
                    timer.Dispose();
                    timer = null;
                }
                //parent.OnStopTimer();
            }

            void TimerHandler(object source, EventArgs args)
            {
                if (!Capture)
                {
                    EndButtonPress();
                    return;
                }

                Click(pushed);

                if (timer != null)
                {
                    this.timerInterval *= 7;
                    this.timerInterval /= 10;

                    if (this.timerInterval < 1)
                    {
                        this.timerInterval = 1;
                    }

                    timer.Interval = this.timerInterval;
                }
            }

            void Click(ButtonID button)
            {
                var newValue = button == ButtonID.Right ? Math.Min(Maximum, Value + LargeChange) : button == ButtonID.Left ? Math.Max(0, Value - LargeChange) : Value;
                var raiseValueChanged = newValue != Value;
                Value = newValue;
                if (raiseValueChanged && _valueChanged != null)
                    _valueChanged(this, EventArgs.Empty);
            }
        }

        myHScrollBar _scrollBar;

        internal override bool _IsSelectable()
        {
            return true;
        }

        internal void FocusAndSelectNextTab()
        {
            _RequestFocus(NextTab);
        }

        internal void FocusAndSelectPreviousTab()
        {
            _RequestFocus(PreviousTab);
        }



        int _selectedIndex = -1;
        internal override void NextTab()
        {
            UserSelectTab(_visibleIndicesList == null ? _selectedIndex + 1 : _visibleIndicesList[Math.Min(_visibleIndicesList.IndexOf(_selectedIndex) + 1, _visibleIndicesList.Count - 1)]);
        }
        internal override void PreviousTab()
        {
            UserSelectTab(_visibleIndicesList == null ? _selectedIndex - 1 : _visibleIndicesList[Math.Max(_visibleIndicesList.IndexOf(_selectedIndex) - 1, 0)]);
        }

        void UserSelectTab(int i)
        {
            if (_readOnly && !DesignMode) return;
            if (_options.Count == 0)
                return;
            if (i < 0)
                i = _options.Count - 1;
            if (i >= _options.Count)
                i = 0;

            _RunBeforeUserStartsEditing();
            _RaiseSpecialTabControlExpand();

            SelectedIndex = i;
        }

        [System.ComponentModel.Browsable(false)]
        protected override System.Drawing.Size DefaultSize
        {
            get { return new System.Drawing.Size(200, 100); }
        }

        internal override Color _GetDefaultBackColor()
        {
            return System.Drawing.SystemColors.Control;
        }

        internal override Color _GetDefaultForeColor()
        {
            return SystemColors.ControlText;
        }
        internal override ControlStyle _GetDefaultControlStyle()
        {
            return ControlStyle.Standard;
        }

        internal override ListControlInterface _control
        {
            get { return this; }
        }

        internal override bool _ForceSelectedItem()
        {
            return !AllowNoSelectedTab;
        }

        List<string> _options = new List<string>();

        [System.ComponentModel.DefaultValue(-1)]
        [WizardOfOz.Witch.UI.Designer.DataCategory]

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                int oldSelectedIndex = _selectedIndex;
                _selectedIndex = value;
                if (_selectedIndexChanged != null && oldSelectedIndex != _selectedIndex)
                    _selectedIndexChanged();

            }
        }

        event Action _selectedIndexChanged;

        void ListControlInterface.Focus()
        {
            Select();
        }

        bool _readOnly = false;

        internal override bool _ContainsTransparentParts()
        {
            return true;
        }

        int GetIndexFromVisualIndex(int visualIndex)
        {
            if (_visibleIndicesList == null) return visualIndex;
            return _visibleIndicesList[visualIndex];
        }

        protected bool AlwaysShowFocusRectangle { get; set; }
        protected bool UseBackColorInVisualStyles { get; set; }

        public Size FixedTabItemSize { get; set; }

        bool _clearMouseListenerAtNextPaint;

        internal override void _InternalAddItemTo(AdvancedPrinter p, Rectangle a, PaintingHelper paintingHelper)
        {
            if (_clearMouseListenerAtNextPaint)
            {
                _clearMouseListenerAtNextPaint = false;
                _mouseListener.Clear();
            }
            var border = new WizardOfOz.Witch.Printing.BorderAnd3dDrawer(GetStyle(), ControlBorderStyle.Thin, paintingHelper.GetColor(), Enabled, BackgroundPaintManager.Instance);
            int maxTabWidth = 0;
            int tabHeight = 0;
            var focusIndex = AlwaysShowFocusRectangle || base.Focused ? Math.Max(0, _selectedIndex) : -1;
            bool alignTabsToTheRight = false;
            bool isCenterAligned = false;
            int index = 0;
            bool haveTabImage = false;

            var styleStandard = UseVisualStyles && Style == ControlStyle.Standard;
            var visualStyle = styleStandard && System.Windows.Forms.Application.RenderWithVisualStyles;
            var borderColor = styleStandard ? SystemColors.ControlDark : (Style == ControlStyle.Flat ? paintingHelper.GetBorderColor() : Color.Black);

            var sideTabs = HeaderPosition == TabHeaderPosition.Left || HeaderPosition == TabHeaderPosition.Right;

            var tabWidths = new List<int>();
            var options = GetOptions();
            if (sideTabs && GetRightToLeft())
                options.Reverse();

            _scrollBar.Maximum = options.Count - 1;

            foreach (string option in options)
            {
                var textDrawer = new TextDrawer(option, GetRightToLeft(), _rightToLeftLayout.Value, false,
                    _getSelectedTabFont(),
                    SelectedIndex == GetIndexFromVisualIndex(index) ? _getSelectedTabTextColor() : paintingHelper.GetForeColor(), Alignment, Enabled, UseMnemonic, DrawDisabledWhiteContour);
                textDrawer.DoOnHorizontal(delegate ()
                                              {

                                              },
                                          delegate ()
                                          {
                                              isCenterAligned = true;
                                          },
                                          delegate ()
                                          {
                                              alignTabsToTheRight = true;
                                          }, true);
                var textSize = textDrawer.MeasureString(p, 0);
                var thisTabWidth = textSize.Width + (styleStandard ? 13 : 20) + (visualStyle ? -1 : 0);

                if (SizeMode != TabSizeMode.Fill && TitlePadding > 0)
                {
                    const int defaultPadding = 6;
                    thisTabWidth += (TitlePadding - defaultPadding) * 2;
                }

                if (SizeMode == TabSizeMode.Fill)
                    thisTabWidth = this.Width / options.Count;

                var thisTabHeight = textSize.Height + 5;


                if (maxTabWidth < thisTabWidth)
                    maxTabWidth = thisTabWidth;
                if (tabHeight < thisTabHeight)
                    tabHeight = thisTabHeight;

                if (styleStandard && HaveTabImage(GetIndexFromVisualIndex(index)))
                {
                    thisTabWidth += 18;
                    haveTabImage = true;
                }

                tabWidths.Add(thisTabWidth);
                index++;
            }

            if (haveTabImage && styleStandard)
                maxTabWidth += 18;

            if (SizeMode == TabSizeMode.FixedIgnoreTextSizes)
            {
                maxTabWidth = FixedTabItemSize.Width;
                tabHeight = FixedTabItemSize.Height;
            }

            var totalTabsWidth = maxTabWidth * options.Count + 1;

            var firstTabPageIndex = _scrollBar.Value > 0 ? _scrollBar.Value : 0;
            if (firstTabPageIndex > 0 && totalTabsWidth < a.Width)
            {
                firstTabPageIndex = 0;
                _scrollBar.Value = 0;
            }
            if (firstTabPageIndex > 0)
            {
                options.RemoveRange(0, firstTabPageIndex);
                tabWidths.RemoveRange(0, firstTabPageIndex);
                totalTabsWidth -= firstTabPageIndex * maxTabWidth;
            }

            var backColor = Style != ControlStyle.Flat && FixedBackColorInNonFlatStyles ? System.Drawing.SystemColors.Control : border.GetBackgroundColor();

            var lineWidth = 1;

            if (!visualStyle)
                tabHeight += 2;

            Rectangle headersArea;
            Rectangle tabPageArea;

            if (!sideTabs)
            {
                if (isCenterAligned || totalTabsWidth > a.Width)
                {
                    if (SizeMode != TabSizeMode.Fixed && SizeMode != TabSizeMode.FixedIgnoreTextSizes)
                        maxTabWidth = a.Width / options.Count;
                    totalTabsWidth = a.Width;
                }

                headersArea = new Rectangle(a.Left + (alignTabsToTheRight ? a.Width - totalTabsWidth : 0) + (GetRightToLeft() ? 0 : 1), a.Top, totalTabsWidth, tabHeight);
                tabPageArea = new Rectangle(a.Left, a.Top + tabHeight, a.Width, a.Height - tabHeight);

                if (HeaderPosition == TabHeaderPosition.Bottom)
                {
                    headersArea.Y = a.Bottom - tabHeight;
                    tabPageArea.Y = a.Top;
                }
            }
            else
            {
                headersArea = new Rectangle(HeaderPosition == TabHeaderPosition.Left ? a.Left : a.Right - tabHeight, a.Top, tabHeight, a.Height);
                tabPageArea = new Rectangle(a.Left + (HeaderPosition == TabHeaderPosition.Left ? tabHeight : 0), a.Top, a.Width - tabHeight, a.Height);

                if (totalTabsWidth > a.Height || Alignment == ContentAlignment.MiddleCenter ||
                    Alignment == ContentAlignment.MiddleLeft || Alignment == ContentAlignment.MiddleRight)
                {
                    maxTabWidth = options.Count == 0 ? a.Height : a.Height / options.Count;
                    totalTabsWidth = a.Height;
                }
            }

            if (styleStandard)
            {
                switch (HeaderPosition)
                {
                    case TabHeaderPosition.Top:
                        tabPageArea.Y += 2;
                        tabPageArea.Height -= 2;
                        break;
                    case TabHeaderPosition.Bottom:
                        tabPageArea.Height -= 2;
                        break;
                    case TabHeaderPosition.Right:
                        tabPageArea.Width -= 2;
                        break;
                    case TabHeaderPosition.Left:
                        tabPageArea.X += 2;
                        tabPageArea.Width -= 2;
                        break;
                }
            }

            p.Add(a,
                delegate (IPrinterWriter w, Rectangle area)
                {
                    using (var borderPen = w.DoOnPen(BorderColor, 1))
                    {
                        w.DoInAdvanced(visualStyle,
                            r =>
                            {
                                r.DrawTabPage(tabPageArea, TitleBackColor);
                                if (UseBackColorInVisualStyles)
                                {
                                    tabPageArea.Inflate(-4, -4);
                                    w.FillRectangle(backColor, tabPageArea);
                                }
                            },
                                       () =>
                                       {
                                           visualStyle = false;
                                           borderPen.DrawRectangle(tabPageArea);
                                           tabPageArea.Width--;
                                           if (--tabPageArea.Height < 1) tabPageArea.Height = 1;
                                           tabPageArea.Offset(1, 1);
                                           tabPageArea.Width--;
                                           tabPageArea.Height--;
                                           if (border.IsShadedStyle())
                                           {
                                               for (int i = 0; i < 2; i++)
                                               {
                                                   border.Draw3dRectangle(w, tabPageArea);
                                                   tabPageArea.Inflate(-1, -1);
                                               }
                                           }
                                           w.FillRectangle(Style == ControlStyle.Flat && SelectedIndex > -1 ? _getSelectedTabColor() : backColor, tabPageArea);
                                       });

                    };

                });

            Action<IPrinterWriter, Rectangle, PrintableItemDelegate> printTab =
                (w3, a3, pid) =>
                {
                    if (sideTabs)
                        pid(w3, a3);
                    else
                        w3.Print(a3, pid);
                };

            p.Add(headersArea,
                delegate (IPrinterWriter w2, Rectangle area2)
                {
                    if (sideTabs)
                        area2 = headersArea;
                    var myLeft = sideTabs ? area2.Top : area2.Left + (styleStandard ? (GetRightToLeft() ? 4 : 1) : 0);
                    var totalWidthSoFar = 0;
                    var i = 0;

                    Action drawAbove = () => { };

                    foreach (string option in options)
                    {
                        var thisTabWidth = tabWidths[i];
                        if (!styleStandard || SizeMode == TabSizeMode.Fixed || SizeMode == TabSizeMode.FixedIgnoreTextSizes)
                        {
                            if (i == options.Count - 1 && !styleStandard)
                                thisTabWidth = Math.Max(0, totalTabsWidth - totalWidthSoFar);
                            else
                                thisTabWidth = maxTabWidth;
                        }

                        var idx = GetIndexFromVisualIndex(i) + firstTabPageIndex;
                        if (sideTabs && GetRightToLeft())
                            idx = options.Count - 1 - idx;
                        var selected = idx == _selectedIndex;
                        var focused = idx == focusIndex;

                        var tabRectangle = new Rectangle(myLeft, area2.Top, thisTabWidth - 1, area2.Height);

                        if (sideTabs)
                            tabRectangle = new Rectangle(HeaderPosition == TabHeaderPosition.Left ? area2.Left : area2.Right - tabHeight, myLeft, tabHeight, thisTabWidth);

                        if (visualStyle)
                        {
                            DrawVisualStyleTabItem(w2, a, area2, tabRectangle, printTab, option, idx, focused, selected, i == 0, i == options.Count - 1, x => drawAbove = x);
                        }
                        else
                        {
                            printTab(w2, tabRectangle,
                                delegate (IPrinterWriter w, Rectangle area)
                                {
                                    using (var borderPen = w.DoOnPen(borderColor, 1))
                                    {
                                        using (var top = w.DoOnPen(border.GetTop3DColor(), 1))
                                        {
                                            using (var bottom = w.DoOnPen(border.GetBottom3DColor(), 1))
                                            {
                                                AddMouseListenerForSelectedIndex(a, area, idx);
                                                if (styleStandard && !selected)
                                                {
                                                    area.Y++;
                                                }

                                                Func<BasicPointDrawer, PointDrawer> getPointDrawer = drawer => new PointDrawerBridgeToBasicPointDrawer(drawer);
                                                var tabItemDrawer = new TabItemDrawer(area.Left, area.Top, area.Width, area.Height);

                                                switch (HeaderPosition)
                                                {
                                                    case TabHeaderPosition.Bottom:
                                                        getPointDrawer = drawer => new BottomPointDrawer(drawer, area.Top, area.Height - 1);
                                                        tabItemDrawer = new TabItemDrawer(area.Left, area.Top, area.Width, area.Height - 1);
                                                        break;
                                                    case TabHeaderPosition.Right:
                                                        getPointDrawer = drawer => new RightPointDrawer(drawer, area.Left, area.Width);
                                                        tabItemDrawer = new TabItemDrawer(area.Top + 1, area.Left + 1, area.Height - 1, area.Width - 1);
                                                        break;
                                                    case TabHeaderPosition.Left:
                                                        getPointDrawer = drawer => new LeftPointDrawer(drawer);
                                                        tabItemDrawer = new TabItemDrawer(area.Top + 1, area.Left, area.Height - 1, area.Width);
                                                        break;
                                                }

                                                var insetMultiplier = 0;

                                                tabItemDrawer.DrawTab(getPointDrawer(new myPathDrawer(borderPen)), 0, lineWidth, selected);
                                                if (border.IsShadedStyle())
                                                {
                                                    insetMultiplier++;
                                                    var d = getPointDrawer(new myPathDrawer(top, bottom));
                                                    tabItemDrawer.DrawTab(d, lineWidth * insetMultiplier, lineWidth, selected);
                                                    if (selected)
                                                    {
                                                        insetMultiplier++;
                                                        tabItemDrawer.DrawTab(d, lineWidth * insetMultiplier, lineWidth, selected);
                                                    }
                                                }
                                                var filler = new myPathFiller();
                                                insetMultiplier++;
                                                tabItemDrawer.DrawTab(getPointDrawer(filler), lineWidth * insetMultiplier, 0, selected);
                                                w.DoOnBrush(selected && Style == ControlStyle.Flat ? _getSelectedTabColor() : backColor,
                                                    filler);

                                                Func<bool, TextDrawer> getTextDrawer =
                                                    withAngle =>
                                                        new TextDrawer(option, GetRightToLeft(), _rightToLeftLayout.Value, false,
                                                        selected ? _getSelectedTabFont() : _font.Value,
                                                        selected ? _getSelectedTabTextColor() : paintingHelper.GetForeColor(), ContentAlignment.MiddleCenter,
                                                            () => option, false, Enabled, UseMnemonic, withAngle ? TextAngle : 0, false, true, false, DrawDisabledWhiteContour);
                                                var rect = new Rectangle(area.Left + 1, area.Top + (focused ? 2 : 3), area.Width - 4, area.Height - 4);
                                                getTextDrawer(true).DrawText(w, rect);
                                                if (focused)
                                                {
                                                    var textSize = getTextDrawer(false).MeasureString(w, (sideTabs ? rect.Height : rect.Width));
                                                    if (sideTabs)
                                                        rect.Inflate(Math.Min(0, (textSize.Height - rect.Width) / 2), Math.Min(0, (textSize.Width - rect.Height) / 2 + 3));
                                                    else
                                                        rect.Inflate(Math.Min(0, (textSize.Width - rect.Width) / 2 + 3), Math.Min(0, (textSize.Height - rect.Height) / 2));
                                                    w.ProvideAdvancedGUIItems(items => items.DrawFocusRectangle(rect));
                                                }
                                            };
                                        };
                                    };

                                });
                        }
                        i++;
                        myLeft += thisTabWidth;
                        totalWidthSoFar += thisTabWidth;
                    }

                    drawAbove();

                    _scrollBar.LargeChange = totalWidthSoFar > a.Width - _scrollBar.Width ? 1 : i;
                    var v = HeaderPosition == TabHeaderPosition.Top &&
                        (_scrollBar.Value > 0 || totalWidthSoFar > headersArea.Width);
                    if (_scrollBar.Visible != v)
                    {
                        _scrollBar.Visible = v;
                        _suspendManager.AddCommandForAfterResume(DoInvalidate);
                    }
                });
        }

        void DrawVisualStyleTabItem(IPrinterWriter w2, Rectangle a, Rectangle area2, Rectangle tabRectangle, Action<IPrinterWriter, Rectangle, PrintableItemDelegate> printTab, string option, int idx, bool focused, bool selected, bool first, bool last, Action<Action> storeAndDrawAbove)
        {
            Action draw =
                () =>
                    printTab(w2, tabRectangle,
                        delegate (IPrinterWriter w, Rectangle area)
                        {
                            AddMouseListenerForSelectedIndex(a, area, idx);
                            w.DoInAdvanced(true, x =>
                            {
                                Image image = GetImage(idx);
                                Rectangle imageArea = image == null ? new Rectangle() : new Rectangle(area.Left + 5, area.Top + (area.Height - TAB_IMAGE_SIZE) / 2 + (selected ? 1 : 3), TAB_IMAGE_SIZE, TAB_IMAGE_SIZE);
                                int left = area.Left;
                                TabItemState tabItemState;
                                if (Enabled)
                                    if (selected)
                                        tabItemState = TabItemState.Selected;
                                    else
                                        if (_hotTracking && _tabItemIndexMouseOver == idx)
                                        tabItemState = TabItemState.Hot;
                                    else
                                        tabItemState = TabItemState.Normal;
                                else
                                    tabItemState = TabItemState.Disabled;

                                var r = area;
                                switch (HeaderPosition)
                                {
                                    case TabHeaderPosition.Top:
                                        if (selected)
                                            r.Height += 4;
                                        else
                                            r.Y += 2;
                                        break;
                                    case TabHeaderPosition.Bottom:
                                        if (selected)
                                        {
                                            r.Height += 4;
                                            r.Y -= 4;
                                        }
                                        else
                                            r.Height -= 2;
                                        break;
                                    case TabHeaderPosition.Right:
                                        if (selected)
                                        {
                                            r.Width += 4;
                                            r.X -= 4;
                                        }
                                        else
                                            r.Width -= 2;
                                        break;
                                    case TabHeaderPosition.Left:
                                        if (selected)
                                            r.Width += 4;
                                        else
                                            r.X += 2;
                                        break;
                                    default:
                                        break;
                                }

                                x.DrawTabItem(r,
                                    option, selected ? _getSelectedTabFont() : _font.Value, new StringDrawingProperties(ContentAlignment.MiddleCenter, GetRightToLeft(), RightToLeftLayout,
                                        false, (int)TextAngle, UseMnemonic, false, false, false), image, imageArea, focused, tabItemState, HeaderPosition, TitleBackColor, TitleForeColor);

                                Action<Rectangle> drawEmptyTab =
                                    y => x.DrawTabItem(y, "", _font.Value, _GetStandardStringDrawingProperties(false), null, Rectangle.Empty, false, tabItemState, HeaderPosition, TitleBackColor, TitleForeColor);

                                if (HeaderPosition == TabHeaderPosition.Top || HeaderPosition == TabHeaderPosition.Bottom)
                                {
                                    if (first)
                                    {
                                        if (selected)
                                            DrawSelectedShedowLines(w2, area2);
                                        else
                                            drawEmptyTab(new Rectangle(r.Location, new Size(1, r.Height)));
                                    }
                                }
                                else
                                {
                                    if (last && !selected)
                                        drawEmptyTab(new Rectangle(r.Left, r.Bottom, r.Width, 1));
                                }
                            }, () => { });
                        });

            if (selected)
            {
                tabRectangle.Inflate(2, 0);
                storeAndDrawAbove(draw);
            }
            else draw();
        }

        void DrawSelectedShedowLines(IPrinterWriter w, Rectangle area)
        {
            if (Alignment != ContentAlignment.BottomLeft && Alignment != ContentAlignment.MiddleLeft && Alignment != ContentAlignment.TopLeft)
            {
                using (var obj = w.DoOnPen(Color.FromArgb(208, 206, 191), 1))
                {
                    obj.DrawLine(area.Left + area.Width - 2, area.Top, area.Left + area.Width - 2, area.Top + area.Height + 2);
                };
                using (var obj = w.DoOnPen(Color.FromArgb(227, 224, 208), 1))
                {
                    obj.DrawLine(area.Left + area.Width - 1, area.Top + 1, area.Left + area.Width - 1, area.Top + area.Height + 2);
                };
            }
            using (var obj = w.DoOnPen(Color.FromArgb(145, 155, 156), 1))
            {
                obj.DrawLine(area.Left + area.Width - 3, area.Top + area.Height + 2, area.Left + area.Width - 3, area.Top + area.Height + 3);
                obj.DrawLine(area.Left - 1, area.Top + area.Height + 2, area.Left - 1, area.Top + area.Height + 3);
            };

        }


        Image GetImage(int index)
        {
            try
            {
                if (_imageListIndexes.Length - 1 < index)
                    return null;
                if (_tabImages.Length - 1 < _imageListIndexes[index] - 1 || _imageListIndexes[index] <= 0)
                    return null;
                return _tabImages[_imageListIndexes[index] - 1];
            }
            catch
            {
                return null;
            }
        }

        bool HaveTabImage(int index)
        {
            if (_tabImages == null || _tabImages.Length == 0)
                return false;
            if (_imageListIndexes.Length == 0)
                return false;
            if (_imageListIndexes.Length - 1 < index)
                return false;
            if (_imageListIndexes[index] == 0)
                return false;
            return true;
        }

        void AddMouseListenerForSelectedIndex(Rectangle containerArea, Rectangle listenerArea, int selectedIndexForArea)
        {
            _mouseListener.AddMouseSensitiveLocation(containerArea, listenerArea,
                delegate
                {
                    if (CheckIgnoreUserInput())
                        _RaiseSpecialTabControlExpand();
                    else
                    {
                        _lastClickedTabItemIndex = selectedIndexForArea;
                        UserSelectTab(selectedIndexForArea);
                    }
                }, selectedIndexForArea,
                delegate
                {
                    _tabItemIndexMouseOver = selectedIndexForArea;
                    DoInvalidate();
                }, delegate () { _tabItemIndexMouseOver = -1; DoInvalidate(); });
        }
        ControlBase.MouseClickListener _mouseListener;

        class TabItemDrawer
        {
            int left, top, width, height;

            public TabItemDrawer(int left, int top, int width, int height)
            {
                this.left = left;
                this.top = top;
                this.width = width;
                this.height = height;
            }

            public void DrawTab(PointDrawer pd, int inset, int sizeDelta, bool selected)
            {
                var zavitLength = Math.Max(3 - inset, 0);
                pd.Start(left + width - sizeDelta - inset, top - sizeDelta + height + (selected ? inset : 0));
                pd.DrawUp(height - sizeDelta - zavitLength - inset + (selected ? inset : 0));
                pd.DrawUpLeft(zavitLength);
                pd.DrawLeft(width - zavitLength * 2 - inset * 2 + 1 - sizeDelta);
                pd.DrawDownLeft(zavitLength);
                pd.DrawDown(height - sizeDelta - zavitLength - inset + (selected ? inset : 0));
            }
        }

        interface BasicPointDrawer
        {
            void Start(int x, int y);
            void DrawWithDelta(int x, int y);
        }
        interface PointDrawer
        {
            void Start(int x, int y);
            void DrawRight(int length);
            void DrawUp(int length);
            void DrawUpLeft(int length);
            void DrawLeft(int length);
            void DrawDownLeft(int length);
            void DrawDown(int length);
        }

        class LeftPointDrawer : PointDrawer
        {
            BasicPointDrawer _basic;

            public LeftPointDrawer(BasicPointDrawer basic)
            {
                _basic = basic;
            }

            public void Start(int x, int y)
            {
                _basic.Start(y, x);
            }

            public void DrawRight(int length)
            {
                _basic.DrawWithDelta(0, length);
            }
            public void DrawUp(int length)
            {
                _basic.DrawWithDelta(-length, 0);
            }

            public void DrawLeft(int i)
            {
                DrawRight(-i);
            }

            public void DrawUpLeft(int length)
            {
                _basic.DrawWithDelta(-length, -length);
            }

            public void DrawDownLeft(int length)
            {
                _basic.DrawWithDelta(length, -length);
            }

            public void DrawDown(int length)
            {
                _basic.DrawWithDelta(length, 0);
            }

        }

        class RightPointDrawer : PointDrawer
        {
            BasicPointDrawer _basic;
            int _headerLeft;
            int _headerWidth;

            public RightPointDrawer(BasicPointDrawer basic, int headerLeft, int headerWidth)
            {
                _basic = basic;
                _headerLeft = headerLeft;
                _headerWidth = headerWidth;
            }

            public void Start(int x, int y)
            {
                _basic.Start(_headerLeft + _headerWidth - (y - _headerLeft), x);
            }

            public void DrawRight(int length)
            {
                _basic.DrawWithDelta(0, length);
            }
            public void DrawUp(int length)
            {
                _basic.DrawWithDelta(length, 0);
            }

            public void DrawLeft(int i)
            {
                DrawRight(-i);
            }

            public void DrawUpLeft(int length)
            {
                _basic.DrawWithDelta(length, -length);
            }

            public void DrawDownLeft(int length)
            {
                _basic.DrawWithDelta(-length, -length);
            }

            public void DrawDown(int length)
            {
                _basic.DrawWithDelta(-length, 0);
            }

        }

        class BottomPointDrawer : PointDrawer
        {
            BasicPointDrawer _basic;
            int _headerTop;
            int _headerHeight;

            public BottomPointDrawer(BasicPointDrawer basic, int headerTop, int headerHeight)
            {
                _basic = basic;
                _headerTop = headerTop;
                _headerHeight = headerHeight;
            }

            public void Start(int x, int y)
            {
                _basic.Start(x, _headerTop + _headerHeight - (y - _headerTop));
            }

            public void DrawRight(int length)
            {
                _basic.DrawWithDelta(length, 0);
            }

            public void DrawUp(int length)
            {
                _basic.DrawWithDelta(0, length);
            }

            public void DrawLeft(int i)
            {
                DrawRight(-i);
            }

            public void DrawUpLeft(int length)
            {
                _basic.DrawWithDelta(-length, length);
            }

            public void DrawDownLeft(int length)
            {
                _basic.DrawWithDelta(-length, -length);
            }

            public void DrawDown(int length)
            {
                _basic.DrawWithDelta(0, -length);
            }
        }

        class PointDrawerBridgeToBasicPointDrawer : PointDrawer
        {
            BasicPointDrawer _basic;

            public PointDrawerBridgeToBasicPointDrawer(BasicPointDrawer basic)
            {
                _basic = basic;
            }

            public void Start(int x, int y)
            {
                _basic.Start(x, y);
            }

            public void DrawRight(int length)
            {
                _basic.DrawWithDelta(length, 0);
            }
            public void DrawUp(int length)
            {
                _basic.DrawWithDelta(0, -length);
            }

            public void DrawLeft(int i)
            {
                DrawRight(-i);
            }

            public void DrawUpLeft(int length)
            {
                _basic.DrawWithDelta(-length, -length);
            }

            public void DrawDownLeft(int length)
            {
                _basic.DrawWithDelta(-length, length);
            }

            public void DrawDown(int length)
            {
                _basic.DrawWithDelta(0, length);
            }

        }
        class myPathDrawer : BasicPointDrawer
        {
            IPen _topLeftPen;
            IPen _bottomRightPen;
            public myPathDrawer(IPen pen)
                : this(pen, pen)
            {
            }
            public myPathDrawer(IPen topLeftPen, IPen bottomRightPen)
            {
                _topLeftPen = topLeftPen;
                _bottomRightPen = bottomRightPen;
            }
            Point _lastPoint;

            public void Start(int startLeft, int startTop)
            {
                _lastPoint = new Point(startLeft, startTop);
            }


            void DrawToPoint(int x, int y, IPen pen)
            {
                Point secondPoint = new Point(x, y);
                pen.DrawLine(_lastPoint.X, _lastPoint.Y, secondPoint.X, secondPoint.Y);
                _lastPoint = secondPoint;
            }
            public void DrawWithDelta(int x, int y)
            {
                DrawToPoint(_lastPoint.X + x, _lastPoint.Y + y, y < 0 ? _bottomRightPen : y > 0 ? _topLeftPen : x < 0 ? _topLeftPen : _bottomRightPen);
            }
        }
        class myPathFiller : BasicPointDrawer, IAction<IBrush>
        {
            Point _lastPoint;
            List<Point> _points = new List<Point>();

            public void Start(int x, int y)
            {
                _lastPoint = new Point(x, y);
                _points.Add(_lastPoint);
            }

            public void DrawWithDelta(int x, int y)
            {
                Point newPoint = new Point(_lastPoint.X + x, _lastPoint.Y + y);
                _points.Add(newPoint);
                _lastPoint = newPoint;
            }


            public void Do(IBrush on)
            {
                on.FillPolygon(_points.ToArray());
            }
        }

        int[] ListControlInterface.GetSelectedInices()
        {
            return new int[] { SelectedIndex };
        }

        void ListControlInterface.SetSelectedIndices(int[] values)
        {
            SelectedIndex = values[0];
        }

        void ListControlInterface.RegisterSelectedIndexObserver(Action observer)
        {
            _selectedIndexChanged += observer;
        }

        void ListControlInterface.SetReadOnly(bool value)
        {
            _readOnly = value;
        }

        void ListControlInterface.ResetOptions(string[] options)
        {
            _options = new List<string>(options);
            Invalidate();
        }

        bool ListControlInterface.IsInputKey(Keys keys)
        {
            return false;
        }

        public int GetItemsCount()
        {
            return _options.Count;
        }

        internal void AssertSelectValue(int i, bool designMode, string shouldBe)
        {
            _source.SelectValue(new int[] { i }, designMode, true);
            Data.GetValue()((value, b) => Testing.Should.Equal(shouldBe, value.ToString()), false);
        }

        Color DefaultGetSelectedTabColor()
        {
            return BackColor;
        }
        [System.Reflection.Obfuscation]
        bool ShouldSerializeSelectedTabColor()
        {
            return _getSelectedTabColor != DefaultGetSelectedTabColor;
        }
        [System.Reflection.Obfuscation]
        void ResetSelectedTabColor()
        {
            _getSelectedTabColor = DefaultGetSelectedTabColor;
            Invalidate();
        }

        Func<Color> _getSelectedTabColor;
        Property<System.Drawing.Color> _selectedTabColor;
        public System.Drawing.Color SelectedTabColor
        {
            get
            {
                return _getSelectedTabColor();
            }
            set
            {
                _selectedTabColor.Value = value;
                _getSelectedTabColor = delegate { return _selectedTabColor.Value; };
                DoInvalidate();
            }
        }

        Color DefaultGetSelectedTabTextColor()
        {
            return ForeColor;
        }
        [System.Reflection.Obfuscation]
        bool ShouldSerializeSelectedTabTextColor()
        {
            return _getSelectedTabTextColor != DefaultGetSelectedTabTextColor;
        }
        [System.Reflection.Obfuscation]
        void ResetSelectedTabTextColor()
        {
            _getSelectedTabTextColor = DefaultGetSelectedTabTextColor;
            Invalidate();
        }

        Func<Color> _getSelectedTabTextColor;
        Property<System.Drawing.Color> _selectedTabTextColor;
        public System.Drawing.Color SelectedTabTextColor
        {
            get
            {
                return _getSelectedTabTextColor();
            }
            set
            {
                _selectedTabTextColor.Value = value;
                _getSelectedTabTextColor = delegate { return _selectedTabTextColor.Value; };
                DoInvalidate();
            }
        }

        Font DefaultGetSelectedTabFont()
        {
            return Font;
        }
        [System.Reflection.Obfuscation]
        bool ShouldSerializeSelectedTabFont()
        {
            return _getSelectedTabFont != DefaultGetSelectedTabFont;
        }
        [System.Reflection.Obfuscation]
        void ResetSelectedTabFont()
        {
            _getSelectedTabFont = DefaultGetSelectedTabFont;
            Invalidate();
        }
        Func<Font> _getSelectedTabFont;
        Property<System.Drawing.Font> _selectedTabFont;
        public System.Drawing.Font SelectedTabFont
        {
            get
            {
                return _getSelectedTabFont();
            }
            set
            {
                _selectedTabFont.Value = value;
                _getSelectedTabFont = delegate { return _selectedTabFont.Value; };
                DoInvalidate();
            }
        }

        ImageSeparator _imageSeparator;
        Bitmap[] _tabImages = null;
        Property<string> _imageFileName;

        [System.ComponentModel.DefaultValue("")]
        [System.ComponentModel.Editor(typeof(System.Windows.Forms.Design.FileNameEditor), typeof(System.Drawing.Design.UITypeEditor))]
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public string ImageListFileName
        {
            get { return _imageFileName.Value; }
            set
            {
                _imageFileName.Value = value;
                _tabImages = _imageSeparator.GetTabImages(_imageFileName.Value, new Size(TAB_IMAGE_SIZE, TAB_IMAGE_SIZE));
            }
        }
        public event BindingEventHandler<StringBindingEventArgs> BindImageListFileName
        {
            add { _binding.Add("ImageListFileName", () => ImageListFileName, x => ImageListFileName = x, value, false); }
            remove { _binding.Remove("ImageListFileName", value); }
        }

        int[] _imageListIndexes = new int[0];
        [DefaultValue("")]
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public string ImageListIndexes
        {
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    _imageListIndexes = new int[0];
                    return;
                }
                string[] array = value.Split(',');
                _imageListIndexes = new int[array.Length];

                int i = 0;
                foreach (string s in array)
                {
                    int imageIndex;
                    if (Int32.TryParse(s, out imageIndex))
                        _imageListIndexes[i] = imageIndex;
                    i++;
                }
                DoInvalidate();
            }
            get
            {
                string result = string.Empty;
                bool first = true;
                foreach (int i in _imageListIndexes)
                {
                    if (!first)
                        result += ",";
                    result += i.ToString();
                    first = false;
                }
                return result;
            }
        }
        public event BindingEventHandler<StringBindingEventArgs> BindImageListIndexes
        {
            add { _binding.Add("ImageListIndexes", () => ImageListIndexes, x => ImageListIndexes = x, value, false); }
            remove { _binding.Remove("ImageListIndexes", value); }
        }
        int _tabItemIndexMouseOver = -1;
        int _lastClickedTabItemIndex = -1;
        bool _hotTracking = false;
        [DefaultValue(false)]
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public bool HotTracking
        {
            get { return _hotTracking; }
            set { _hotTracking = value; }
        }



        [System.ComponentModel.Browsable(false), System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public new string Text
        {
            get { return string.Empty; }
            set { }
        }

        internal void AssertItems(params string[] x)
        {
            Context.Current.UICommands.Flush(false);
            Firefly.Box.Testing.Should.Equal(x, GetOptions().ToArray());
        }

        List<string> GetOptions()
        {
            var options = new List<string>();
            if (_visibleIndicesList == null)
                options.AddRange(_options);
            else
            {
                foreach (var i in _visibleIndicesList)
                    if (i >= 0 && i < _options.Count)
                        options.Add(_options[i]);
            }
            return options;
        }

        internal override bool UseDoubleBuffering()
        {
            return true;
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _imageSeparator.Dispose();
            }
        }

        internal override bool ProcessMnemonicForTesting(char c)
        {
            var i = _options.FindIndex(s => System.Windows.Forms.Control.IsMnemonic(c, s));
            if (i != -1 && (_visibleIndicesList == null || _visibleIndicesList.Contains(i)))
            {
                _RequestFocus(() => UserSelectTab(i));
                return true;
            }
            return base.ProcessMnemonicForTesting(c);
        }

        internal void AssertReadOnly(bool b)
        {
            _readOnly.ShouldBe(b);
        }

        public TabSizeMode SizeMode
        {
            get
            {
                return _sizeMode;
            }
            set
            {
                _sizeMode = value;
                Invalidate();
            }
        }
        public int TitlePadding
        {
            get
            {
                return _titlePadding;
            }
            set
            {
                _titlePadding = value;
                Invalidate();

            }
        }

        public TabHeaderPosition HeaderPosition { get; set; }

        internal override bool _IsPseudoContainer()
        {
            return UseVisualStyles && Style == ControlStyle.Standard;
        }

        protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
        {
            base.ScaleControl(factor, specified);
            FixedTabItemSize = new Size((int)(FixedTabItemSize.Width * factor.Width),
                (int)(FixedTabItemSize.Height * factor.Height));
        }

        string _visibleIndices = string.Empty;
        bool _allowNoSelectedTab = true;
        private int _titlePadding;
        private TabSizeMode _sizeMode;

        public string VisibleIndices
        {
            get { return _visibleIndices; }
            set
            {
                _visibleIndices = value;
                if (string.IsNullOrEmpty(_visibleIndices))
                    _visibleIndicesList = null;
                else
                {
                    _visibleIndicesList = new List<int>();
                    Array.ForEach(_visibleIndices.Split(','),
                        s1 =>
                        {
                            int i;
                            if (int.TryParse(s1, out i) && !_visibleIndicesList.Contains(i))
                                _visibleIndicesList.Add(i);
                        });
                    if (_visibleIndicesList.Count == 0)
                        _visibleIndicesList = null;
                }
                _clearMouseListenerAtNextPaint = true;
                DoInvalidate();
            }
        }

        public bool AllowNoSelectedTab
        {
            get { return _allowNoSelectedTab; }
            set { _allowNoSelectedTab = value; }
        }

        internal override bool _ScrollIntoViewWhenFocused()
        {
            return false;
        }

        public event BindingEventHandler<StringBindingEventArgs> BindVisibleIndices
        {
            add { _binding.Add("VisibleIndices", () => VisibleIndices, x => VisibleIndices = x, value, true); }
            remove { _binding.Remove("VisibleIndices", value); }
        }

        public int LastClickedTabIndex
        {
            get { return _lastClickedTabItemIndex; }
        }

        internal override void RaiseBeforeControlClick(Action<ControlBase> raise, Point location, bool isWithinActiveTask)
        {
            if (_tabItemIndexMouseOver >= 0)
                _lastClickedTabItemIndex = _tabItemIndexMouseOver;
            base.RaiseBeforeControlClick(raise, location, isWithinActiveTask);
        }

        internal override void _TryFocus()
        {
            var raiseExpand = _isActiveControl;
            base._TryFocus();
            if (raiseExpand) _RaiseSpecialTabControlExpand();
        }

        internal override bool _AllowApplyingBoundItemsOnActivation()
        {
            return true;
        }

        internal override bool _IgnoreUserMouseInput()
        {
            return false;
        }

        internal override bool _suspendSelectedAndItemsSetting
        {
            get
            {
                return false;
            }
        }

        internal override void YouHaveDataAndRemoveDisplayedDataFromYourControl()
        {
            if (!_ForceSelectedItem())
                base.YouHaveDataAndRemoveDisplayedDataFromYourControl();
        }

        internal override Size _GetPaddingForAdvancedAnchorOfAttachedControls()
        {
            return new Size(2, 2);
        }

        Property<System.Drawing.Color> _titleBackColor;

        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public System.Drawing.Color TitleBackColor
        {
            get
            {
                return _titleBackColor.Value;
            }
            set
            {
                _titleBackColor.Value = value;
                DoInvalidate();
            }
        }
        Property<System.Drawing.Color> _titleForeColor;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public System.Drawing.Color TitleForeColor
        {
            get
            {
                return _titleForeColor.Value;
            }
            set
            {
                _titleForeColor.Value = value;
                DoInvalidate();
            }
        }
        SchemeHelper<ColorScheme> _titleColorScheme;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public ColorScheme TitleColorScheme
        {
            get { return _titleColorScheme.Value; }
            set { _titleColorScheme.Value = value; }
        }
    }

    public enum TabSizeMode
    {
        FitToText,
        Fixed,
        FixedIgnoreTextSizes,
        Fill
    }

    public enum TabHeaderPosition
    {
        Top,
        Bottom,
        Right,
        Left
    }
}

