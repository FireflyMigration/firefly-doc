using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using Firefly.Box.Advanced;
using Firefly.Box.Printing.Advanced;
using Firefly.Box.Testing;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.Designer;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.UI
{
    /// <summary>
    /// Represents a control that contains RadioButtons organized as a list
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]
    [ToolboxBitmap(typeof(System.Windows.Forms.RadioButton))]
#if NET6_0_OR_GREATER
    [System.ComponentModel.Designer(nameof(RadioButton.RadioButtonDesigner))]
#else
    [System.ComponentModel.Designer(typeof(RadioButton.RadioButtonDesigner))]
#endif
    public class RadioButton : ListControlBase, ListControlInterface
    {
        internal class RadioButtonDesigner : Firefly.Box.UI.Designer.ControlDesigner<RadioButton>
        {
            public override void InitializeNewComponent(System.Collections.IDictionary defaultValues)
            {
                base.InitializeNewComponent(defaultValues);
                SetDefaultValue("Values", "Option 1,Option 2");
            }

            public override void BuildDesigner(IDesignerBuilder builder)
            {
                ListControlBase.BuildDesigner(builder, ()=> Instance);
            }
        }

        internal override bool _IsSelectable()
        {
            return true;
        }

        internal override void NextTab()
        {
            UserSelectTab(_selectedIndex + 1);
        }
        internal override void PreviousTab()
        {
            UserSelectTab(_selectedIndex - 1);
        }

        void UserSelectTab(int i)
        {
            if (!_readOnly)
            {
                if (_selectedIndex == i || _options.Count == 0)
                    return;
                if (i < 0)
                {
                    var previousRadioButton = this;
                    do
                    { previousRadioButton = _actionsForControls.GetPreviousControlWithSameData(previousRadioButton, GetData().Column) as RadioButton; }
                    while (previousRadioButton != null && !previousRadioButton.Enabled);
                    if (previousRadioButton != null)
                    {
                        previousRadioButton.SelectLastValue();
                        previousRadioButton.TryFocus(() => { });
                        return;
                    }
                    return;
                    i = _options.Count - 1;
                }
                if (i >= _options.Count)
                {
                    var nextRadioButton = this;
                    do
                    { nextRadioButton = _actionsForControls.GetNextControlWithSameData(nextRadioButton, GetData().Column) as RadioButton; }
                    while (nextRadioButton != null && !nextRadioButton.Enabled);
                    if (nextRadioButton != null)
                    {
                        nextRadioButton.SelectFirstValue();
                        nextRadioButton.TryFocus(() => { });
                        return;
                    }
                    return;
                    i = 0;
                }
                _RunBeforeUserStartsEditing();
                SelectedIndex = i;
            }
        }

        void SelectFirstValue()
        {
            UserSelectTab(0);
        }

        void SelectLastValue()
        {
            UserSelectTab(_options.Count - 1);
        }


        public RadioButton()
        {
            _mouseClickListener = new MouseClickListener(this, () => { });
            AddKeyListener(Keys.Down, delegate ()
            {
                UserSelectTab(_selectedIndex + 1);
            });
            AddKeyListener(Keys.Up, delegate ()
            {
                UserSelectTab(_selectedIndex - 1);
            });
            AddKeyListener(Keys.Right, delegate ()
            {
                UserSelectTab(_selectedIndex + _itemsInColumn);
            });
            AddKeyListener(Keys.Left, delegate ()
            {
                UserSelectTab(_selectedIndex - _itemsInColumn);
            });
        }


        internal void AssertItems(params string[] args)
        {
            AssertList(args);
        }


        int _columns = 1;
        [Doc.PropertyDocumentation("the number of columns in which to display the radio button options")]
        [WizardOfOz.Witch.UI.Designer.DataCategory]
        public int Columns
        {
            get
            {
                return _columns;
            }
            set
            {

                _columns = Math.Max(1, value);
            }
        }

        internal override ListControlInterface _control
        {
            get { return this; }
        }
        List<string> _options = new List<string>();
        int _selectedIndex = -1;
        void ListControlInterface.Focus()
        {
            Select();
        }

        bool _readOnly = false;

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
        protected override System.Drawing.Size DefaultSize
        {
            get { return new System.Drawing.Size(100, 50); }
        }

        WizardOfOz.Witch.Printing.BorderAnd3dDrawer GetRadioButtonBorderDrawer(PaintingHelper paintingHelper)
        {
            ControlStyleInterface style = GetStyle();
            if (_style.Value == ControlStyle.Raised || _style.Value == ControlStyle.Sunken)
                style = CreateStyleFrom(ControlStyle.Flat);
            return new WizardOfOz.Witch.Printing.BorderAnd3dDrawer(style, Border, paintingHelper.GetColor(), Enabled, BackgroundPaintManager.Instance);
        }

        int _radioTextSpacing = 9;
        public int RadioTextSpacing
        {
            get { return _radioTextSpacing; }
            set { _radioTextSpacing = value; }
        }

        RightToLeft _rightToLeftText = RightToLeft.Inherit;
        public System.Windows.Forms.RightToLeft RightToLeftText
        {
            get { return _rightToLeftText; }
            set { _rightToLeftText = value; }
        }

        event Action _selectedIndexChanged;
        int _itemsInColumn = 1;
        internal override void _InternalAddItemTo(AdvancedPrinter p, Rectangle a, PaintingHelper paintingHelper)
        {
            BorderAnd3dDrawer border = GetRadioButtonBorderDrawer(paintingHelper);

            Action DrawBorder = delegate
            {
                p.Add(a, delegate (IPrinterWriter w, Rectangle area)
                {
                    border.DrawBackgroundColor(w, area);
                    //  if (Style != ControlStyle.Standard)
                    border.DrawStyleBorder(w, area);
                });
            };

            if (_options.Count == 0)
            {
                DrawBorder();
                return;
            }
            var focusIndex = base.Focused ? Math.Max(0, _selectedIndex) : -1;

            var multiline = Multiline && Columns == 1;

            Func<string, TextDrawer> getTextDrawer =
                s => new TextDrawer(s,
                    _rightToLeftText == System.Windows.Forms.RightToLeft.Inherit ? GetRightToLeft() : _rightToLeftText == System.Windows.Forms.RightToLeft.Yes,
                    _rightToLeftLayout.Value, multiline, _font.Value, paintingHelper.GetForeColor(), _alignment.Value, Enabled, UseMnemonic, DrawDisabledWhiteContour);

            var buttonWidthWithPadding = _buttonHeight - 1 + _radioTextSpacing;

            Action<int, Rectangle, Size> paintItem =
                (index, bounds, textSize) =>
                {
                    var textDrawer = getTextDrawer(_options[index]);
                    var marked = index == (DesignMode ? 0 : _selectedIndex);
                    if (_appearance == RadioButtonAppearance.Button)
                    {
                        p.Add(bounds,
                            (w, area) =>
                            {
                                w.ProvideAdvancedGUIItems(
                                    x =>
                                        x.DrawButton(area, Enabled ? (marked ? PushButtonState.Pressed : PushButtonState.Normal) : PushButtonState.Disabled, index == focusIndex));
                                textDrawer.DrawText(w, new Rectangle(area.Left + 5, area.Top, area.Width - 5, area.Height));
                            });

                        RegisterMouseForOption(a, bounds.Height, bounds.Width, bounds.Left, bounds.Top, index);
                    }
                    else
                    {
                        DrawRadioButton(bounds.Left, bounds.Top - 7 + (int)Math.Ceiling((bounds.Height) * 0.5), p,
                            paintingHelper.GetColor(), marked);

                        var img = !Firefly.Box.Text.IsNullOrEmpty(_imageFileName) ? GetImage(_imageFileName) : null;
                        if (img != null)
                        {
                            if (!Enabled)
                            {
                                var disabledImage = new Bitmap(img);
                                using (var g = Graphics.FromImage(disabledImage))
                                    ControlPaint.DrawImageDisabled(g, img, 0, 0, border.GetBackgroundColor());
                                img = disabledImage;
                            }
                            var imageRectangle = new Rectangle(bounds.Left + buttonWidthWithPadding, bounds.Top + (bounds.Height - img.Size.Height) / 2, img.Size.Width, img.Size.Height);

                            RegisterMouseForOption(a, imageRectangle.Height, bounds.Width, bounds.Left, imageRectangle.Top,
                                index);

                            p.Add(imageRectangle, (w, area) => new ImagePainterWithLayout(img, ImageLayout.None, area, false, w, false, false).Paint());
                            return;
                        }

                        if (multiline)
                            textSize = textDrawer.MeasureString(p, textSize.Width);

                        var textRectangle = new Rectangle(bounds.Left + buttonWidthWithPadding,
                            bounds.Top + (bounds.Height - textSize.Height) / 2, textSize.Width, textSize.Height);

                        if (!ForceFixedColumnWidth && textRectangle.Right > a.Right)
                            textRectangle.Width = Math.Max(0, a.Right - textRectangle.Left);


                        RegisterMouseForOption(a, Math.Max(_buttonHeight, textRectangle.Height), bounds.Width, bounds.Left, textRectangle.Top,
                            index);

                        p.Add(textRectangle, (w, area) => textDrawer.DrawText(w, area));
                        if (index == focusIndex)
                        {
                            var selectionRectangle = textRectangle;
                            selectionRectangle.Y = Math.Max(selectionRectangle.Y - 1, a.Top);
                            selectionRectangle.Width = Math.Min(selectionRectangle.Width + 1,
                                a.Right - selectionRectangle.Left);
                            selectionRectangle.Height = Math.Min(selectionRectangle.Height + 2,
                                a.Bottom - selectionRectangle.Top);
                            p.Add(selectionRectangle,
                                (w, area) => w.ProvideAdvancedGUIItems(items => items.DrawFocusRectangle(area)));
                        }
                    }
                };


            DrawBorder();

            if (_options.Count == 1)
            {
                paintItem(0, a, new Size(a.Width - buttonWidthWithPadding, a.Height));
                return;
            }

            _itemsInColumn = (int)Math.Ceiling((double)_options.Count / Columns);

            var cellAdditionalWith = buttonWidthWithPadding + Math.Max(0, (7 - _radioTextSpacing) / 2);

            var textWidth = 0;
            var textHeight = 0;

            foreach (string option in _options)
            {
                var textDrawer = getTextDrawer(option);
                var textSize = textDrawer.MeasureString(p, 0);
                if (textWidth < textSize.Width)
                    textWidth = textSize.Width;
                if (textHeight < textSize.Height)
                    textHeight = textSize.Height;
            }

            if (multiline)
                textWidth = Math.Min(textWidth, Math.Max(0, a.Width - cellAdditionalWith));

            var margin = border.FitRectangleAcordingToBorder(new ThinBorderForRectangleFitting(), a).Left - a.Left;

            var cellWidth = textWidth + cellAdditionalWith;

            var minimalHorizontalPadding = 4 + Math.Max(0, ((textHeight - 16) / 3));
            var minimalVerticalPadding = _itemsInColumn <= 1 ? 0 : (int)((textHeight) * 0.5) + 2;

            var cellHeight = Math.Max(multiline ? (a.Height - minimalVerticalPadding * _itemsInColumn) / _itemsInColumn : textHeight, _buttonHeight);

            var horizontalPadding = Math.Max(minimalHorizontalPadding, (a.Width - (cellWidth) * Columns) / (Columns + 1));
            var verticalPadding = Math.Max(minimalVerticalPadding, (a.Height - cellHeight * _itemsInColumn) / (_itemsInColumn + (multiline ? 0 : 1)));

            if (_appearance == RadioButtonAppearance.Button)
            {
                horizontalPadding = verticalPadding = 0;
                cellWidth = a.Width / Columns;
                cellHeight = _itemsInColumn == 0 ? 0 : a.Height / _itemsInColumn;
            }

            int i = 0;
            var currentCellLeft = a.Left + horizontalPadding + (horizontalPadding == minimalHorizontalPadding ? (margin - 1) : 0);
            for (int c = 0; c < Columns; c++)
            {
                int currentCellTop = a.Top + verticalPadding + (verticalPadding == minimalVerticalPadding ? (margin - 1) : 0);

                for (int j = 0; j < _itemsInColumn; j++)
                {
                    if (i >= _options.Count)
                        break;

                    paintItem(i, new Rectangle(currentCellLeft, currentCellTop, cellWidth, cellHeight), new Size(textWidth, textHeight));

                    currentCellTop += cellHeight + verticalPadding;
                    i++;
                }
                currentCellLeft += cellWidth + horizontalPadding;
            }

        }

        [Browsable(false)]
        [DefaultValue(false)]
        public bool ForceFixedColumnWidth { get; set; }

        void RegisterMouseForOption(Rectangle a, int cellHeight, int cellWidth, int currentCellLeft, int currentCellTop, int optionIndex)
        {
            _mouseClickListener.AddRightToLeftSensetiveLocation(a, currentCellLeft, currentCellTop, cellWidth, cellHeight,
                                                                delegate
                                                                {
                                                                    UserSelectTab(optionIndex);
                                                                }, optionIndex);
        }
        internal override ControlStyleInterface CreateStyleFrom(ControlStyle style)
        {
            var result = base.CreateStyleFrom(style);
            if (style == ControlStyle.Standard)
                return new myStyle(result);
            return result;

        }
        class myStyle : ControlStyleInterface
        {
            ControlStyleInterface _source;
            public myStyle(ControlStyleInterface source)
            {
                _source = source;
            }

            public bool CanBeTransparent()
            {
                return _source.CanBeTransparent();
            }

            public Color GetBackground(Color color, bool enabled, bool allowFixedColorForDisabled)
            {
                return color;
            }

            public Color GetForeground(Color color)
            {
                return _source.GetForeground(color);
            }

            public void DrawBorder(BorderDrawer drawer, Color backgroundColor)
            {
                drawer.DrawIfBorderIsNeeded((x)=>_source.DrawBorder(x,backgroundColor));

            }

            public void HowToFitARectangle(OptionsForFittingARectangle options)
            {
                _source.HowToFitARectangle(options);
            }

            public bool IsShaded()
            {
                return _source.IsShaded();
            }

            public Color Top3dColor()
            {
                return _source.Top3dColor();
            }

            public Color Bottom3dColor()
            {
                return _source.Bottom3dColor();
            }
        }

        int _buttonHeight = 11;

        protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
        {
            base.ScaleControl(factor, specified);
            _buttonHeight = (int)(_buttonHeight * factor.Height);
            _radioTextSpacing = (int)(_radioTextSpacing * factor.Width);
        }

        void DrawRadioButton(int x, int y, AdvancedPrinter ap, Firefly.Box.UI.ColorScheme color, bool marked)
        {
            int buttonHeight = _buttonHeight;
            ap.Add(new Rectangle(x, y, _buttonHeight + 2, _buttonHeight + 2),
                   delegate (IPrinterWriter w, Rectangle area)
                   {
                       Rectangle r = new Rectangle(area.X, area.Y + 1, buttonHeight, buttonHeight);
                       w.DoInAdvanced(Style == ControlStyle.Standard ||
                                      Style == ControlStyle.Sunken ||
                                      Style == ControlStyle.Raised,
                                      w1 =>
                                      {
                                          RadioButtonState state;
                                          if (Enabled)
                                              state = marked ? RadioButtonState.CheckedNormal : RadioButtonState.UncheckedNormal;
                                          else
                                              state = marked ? RadioButtonState.CheckedDisabled : RadioButtonState.UncheckedDisabled;
                                          w1.DrawRadioButton(area, state);
                                      }, () =>
                                      {
                                          using (var p = w.DoOnPen(Enabled ? color.ForeColor : System.Drawing.SystemColors.GrayText, 1))
                                          {
                                              p.DrawAndFillEllipse(r, color.BackColor);
                                              r.Inflate(-3, -3);
                                              if (marked)
                                                  p.DrawAndFillEllipse(r,
                                                                       Enabled
                                                                           ? color.ForeColor
                                                                           : System.Drawing.SystemColors.
                                                                                 GrayText);
                                          };
                                      });



                   });
        }
        MouseClickListener _mouseClickListener;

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
        }

        bool ListControlInterface.IsInputKey(Keys keys)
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
        public int GetItemsCount()
        {
            return _options.Count;
        }

        public event BindingEventHandler<IntBindingEventArgs> BindColumns
        {
            add { _binding.Add("Columns", () => Columns, x => Columns = x, value); }
            remove { _binding.Remove("Columns", value); }
        }

        internal void AssertRightToLeft(RightToLeft rightToLeft)
        {
            Should.Equal(rightToLeft == RightToLeft.Yes, GetRightToLeft());

        }

        internal void AssertList(params string[] args)
        {
            Should.Equal(args, _options.ToArray());
        }

        internal override ControlLayer _GetLayer()
        {
            return NormalControlLayer.Instance;
        }

        internal override bool _TabStop()
        {
            if (_selectedIndex >= 0) return base._TabStop();

            if (!base._TabStop()) return false;

            var tabStop = false;
            if (Data != null)
                Data.DoOnColumn(
                    c =>
                    {
                        if (_actionsForControls.GetPreviousControlWithSameData(this, c) == null)
                        {
                            tabStop = true;
                            var ctl = (InputControlBase)this;
                            while ((ctl = _actionsForControls.GetNextControlWithSameData(ctl, c)) != null)
                            {
                                var rb = ctl as RadioButton;
                                if (rb == null || rb.SelectedIndex < 0) continue;
                                tabStop = false;
                                return;
                            }
                        }
                    }, () => { });
            return tabStop;
        }

        RadioButtonAppearance _appearance = RadioButtonAppearance.Normal;
        [DefaultValue(RadioButtonAppearance.Normal)]
        public RadioButtonAppearance Appearance
        {
            get { return _appearance; }
            set
            {
                _appearance = value;
                Invalidate();
            }
        }

        string _imageFileName;
        ///<summary>
        /// The path to the filename containing this <This/>'s image
        ///</summary>
        [System.ComponentModel.DefaultValue("")]
        [System.ComponentModel.Editor(typeof(System.Windows.Forms.Design.FileNameEditor), typeof(System.Drawing.Design.UITypeEditor))]

        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public string ImageLocation { get { return _imageFileName; } set { _imageFileName = value; Invalidate(); } }

        protected virtual Image GetImage(string imageLocation)
        {
            return string.IsNullOrEmpty(imageLocation) ? null : Image.FromFile(imageLocation);
        }
    }

    public enum RadioButtonAppearance
    {
        Normal,
        Button
    }
}
