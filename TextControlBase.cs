using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Text;
using System.Windows.Forms;
using Firefly.Box.Advanced;
using Firefly.Box.Printing;
using Firefly.Box.Printing.Advanced;
using Firefly.Box.Testing;
using Firefly.Box.UI;
using Firefly.Box.UI.GDI;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;
using Font = System.Drawing.Font;
using Graphics = Firefly.Box.UI.GDI.Graphics;
using Text = Firefly.Box.Text;

namespace Firefly.Box.UI.Advanced
{
    /// <summary>
    /// The base class for all text controls
    /// </summary>
    [System.ComponentModel.ToolboxItem(false)]
    [System.ComponentModel.DefaultProperty("Text")]
    public class TextControlBase : ControlBase
    {
        public TextControlBase()
            : base()
        {
            _font = new Property<System.Drawing.Font>(
                delegate (System.Drawing.Font value)
                {
                    if (!_IsPrinting())
                    {
                        base.Font = null;
                        base.Font = value;
                        DoOnInnerControls(control =>
                                              {
                                                  control.Font = null;
                                                  control.Font = Font;
                                              });
                    }
                    _FontChanged();
                    DoInvalidate();
                }, _GetDefaultFont, true, false, font => { }, (font1, font2) => font1.Equals(font2) && font1.OriginalFontName == font2.OriginalFontName);

            _border = new Property<ControlBorderStyle>(delegate (ControlBorderStyle value)
                                                           {
                                                               _BorderChanged();
                                                               DoInvalidate();
                                                               RepositionChildControls();
                                                           }, ControlBorderStyle.None);
            _alignment = new Property<System.Drawing.ContentAlignment>(delegate (System.Drawing.ContentAlignment value)
                                                                           {
                                                                               AlignmentChanged();
                                                                               DoInvalidate();
                                                                           }, _GetDefaultAlignment());
            _multiline = new Property<bool>(delegate (bool value)
                                                {
                                                    DoOnInnerControls(delegate (WinformsControl obj)
                                                                          {
                                                                              obj.SetMultiline(value);
                                                                          });
                                                }, false);
            _text = new Property<string>(delegate (string value)
                                             {
                                                 SetText(value);
                                                 if (Visible)
                                                     UpdateAfterTextChanged();
                                             }, () => HasTextByDefault() ? base.Text : string.Empty, true, false,
                                             x =>
                                             {
                                                 _currentText =
                                                    () =>
                                                 {
                                                     var r = Translate(x);
                                                     _currentText = () => r;
                                                     return r;
                                                 };
                                                 __TextJustChanged();

                                             });

            _textAngle = new Property<int>(0);

            _fontScheme = UI.FontScheme.Create(_font, _textAngle);


            ResizeRedraw = true;

        }
        internal virtual void __TextJustChanged()
        {
        }
        internal virtual void _BorderChanged()
        {
        }

        bool _suppressTextChange = false;
        protected override void OnTextChanged(EventArgs e)
        {
            _text.Value = base.Text;
            if (_GetTextPropertyValue() != base.Text)
            {
                if (_suppressTextChange)
                    return;
                _suppressTextChange = true;
                try
                {
                    base.Text = _GetTextPropertyValue();
                }
                finally
                {
                    _suppressTextChange = false;
                }
            }
        }

        internal virtual ContentAlignment _GetDefaultAlignment()
        {
            return System.Drawing.ContentAlignment.TopLeft;
        }

        internal virtual Font _GetDefaultFont()
        {
            ControlBase cBase = Parent as ControlBase;
            if (cBase != null)
                return cBase.Font;
            Form f = Parent as Form;
            if (f != null)
                return f.Font;
            return base.Font;
        }

        public override string ToString()
        {
            return this.GetType().Name + " " + _GetText();
        }

        internal virtual void SetText(string text)
        {
        }

        internal Func<string> _currentText = () => string.Empty;
        internal virtual void UpdateAfterTextChanged()
        {
            DoInvalidate();
        }

        internal override void AddProperties(PropertiesCollector collector)
        {
            base.AddProperties(collector);


            collector.AddProperties(_border, _font, _alignment, _multiline, _text);
            _bgPainter.AddProperties(collector);
        }


        internal override void _InitRuntime()
        {
            base._InitRuntime();
            AlignmentChanged();
        }

        internal virtual bool HasTextByDefault()
        {
            return false;
        }

        internal virtual void _FontChanged()
        {
        }

        Property<ControlBorderStyle> _border;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public ControlBorderStyle Border { get { return _border.Value; } set { _border.Value = value; } }
        SchemeHelper<FontScheme> _fontScheme;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public virtual FontScheme FontScheme { get { return _fontScheme.Value; } set { _fontScheme.Value = value; } }
        bool _useMnemonic = false;


        ///<summary>
        /// Gets or sets a value indicating whether the control interprets an ampersand character in the control's Text property to be an access key prefix character. 
        ///</summary>
        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        public bool UseMnemonic { get { return _useMnemonic; } set { _useMnemonic = value; } }

        public override void ResetFont()
        {
            _font.ResetToDefaultValue(_GetDefaultFont);
            Invalidate();
        }


        internal Property<System.Drawing.Font> _font;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public new System.Drawing.Font Font
        {
            get
            {
                return _font.Value;
            }
            set
            {
                if (value == null)
                    _font.ResetToDefaultValue(_GetDefaultFont);
                else
                    _font.Value = value;
            }
        }
        public event BindingEventHandler<FontBindingEventArgs> BindFont
        {
            add { _binding.Add("Font", () => Font, x => Font = x, value); }
            remove { _binding.Remove("Font", value); }
        }

        internal Property<string> _text;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        [System.ComponentModel.Browsable(true)]
        //[System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Visible)]
        [Editor(typeof(System.ComponentModel.Design.MultilineStringEditor), typeof(UITypeEditor))]
        public virtual new string Text
        {
            get { return _getDesignMode() ? _GetTextPropertyValue() : _GetText(); }
            set
            {

                _text.Value = value;
                _TextPropertyChanged();
            }
        }

        internal virtual string _GetTextPropertyValue()
        {
            return _text.Value;
        }

        internal virtual void _TextPropertyChanged()
        {

        }

        [System.Reflection.Obfuscation(Exclude = true)]
        bool ShouldSerializeText()
        {
            return _GetTextPropertyValue() != string.Empty;
        }

        #region Alignment

        internal virtual void AlignmentChanged()
        {
        }

        internal Property<System.Drawing.ContentAlignment> _alignment;
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        public System.Drawing.ContentAlignment Alignment { get { return _alignment.Value; } set { _alignment.Value = value; } }
        #endregion

        #region Multiline
        Property<bool> _multiline;
        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        public bool Multiline { get { return _multiline.Value; } set { _multiline.Value = value; } }
        #endregion

        #region TextAngle
        Property<int> _textAngle;
        [WizardOfOz.Witch.UI.Designer.BehaviorCategory]
        public int TextAngle { get { return _textAngle.Value; } set { _textAngle.Value = value; } }
        #endregion

        internal TextDrawer GetTextDrawer(PaintingHelper paintingHelper)
        {
            return GetTextDrawer(_GetText(), paintingHelper);
        }
        internal TextDrawer GetTextDrawer(string text, PaintingHelper paintingHelper)
        {
            return GetTextDrawer(text, delegate () { return paintingHelper.GetForeColor(); });
        }

        internal TextDrawer GetTextDrawer(string text, Font font, Color foreColor, ContentAlignment alignment)
        {
            return GetTextDrawer(text, font, delegate () { return foreColor; }, alignment);
        }

        internal TextDrawer GetTextDrawerForMeasurements()
        {
            return GetTextDrawer(_GetText(), delegate () { return Color.Gray; });
        }

        TextDrawer GetTextDrawer(string text, Func<Color> getForeColor)
        {
            return GetTextDrawer(text, _font.Value, getForeColor, Alignment);
        }

        TextDrawer GetTextDrawer(string text, Font font, Func<Color> getForeColor, ContentAlignment alignment)
        {
            return new WizardOfOz.Witch.Printing.TextDrawer(text, GetRightToLeftText(), _rightToLeftLayout.Value, _multiline.Value, font,
                getForeColor(), alignment, _GetText, _canBeExpandedDuringPrinting(), Enabled, _useMnemonic, _textAngle.Value, false, _fitTextInsideBorder, _GetNoWrap(),  DrawDisabledWhiteContour);
        }

        internal virtual bool _GetNoWrap()
        {
            return false;
        }

        internal virtual bool GetRightToLeftText()
        {
            return GetRightToLeft();
        }

        bool _fitTextInsideBorder = true;
        protected bool FitTextInsideBorder
        {
            get { return _fitTextInsideBorder; }
            set { _fitTextInsideBorder = value; }
        }



        internal string _GetText()
        {
            var x = _VirtualGetText();
            if (ReferenceEquals(x, null))
                return string.Empty;
            return TrimEndOfTextForDisplay(x);
        }
        internal static bool DefaultDrawDisabledWhiteContour = !Application.RenderWithVisualStyles;
        bool _drawDisabledWhiteContour= DefaultDrawDisabledWhiteContour;
        public bool DrawDisabledWhiteContour { get { return _drawDisabledWhiteContour; }set { _drawDisabledWhiteContour = value; } }
        internal string TrimEndOfTextForDisplay(string text)
        {
            if (_KeepTrackingSpaces())
                return text.TrimEnd('\r', '\n', '\0');
            return text.TrimEnd(' ', '\r', '\n', '\0');
        }

        internal virtual bool _KeepTrackingSpaces()
        {
            return false;
        }

        internal virtual string _VirtualGetText()
        {
            return _currentText();
        }

        internal virtual bool _UseRtf()
        {
            return false;
        }

        internal virtual string _GetRtf()
        {
            return _currentText();
        }

        WizardOfOz.Witch.Printing.BorderAnd3dDrawer GetBorderDrawer(PaintingHelper paintingHelper, ControlStyleInterface style)
        {
            return new WizardOfOz.Witch.Printing.BorderAnd3dDrawer(style, Border, paintingHelper.GetColor(), Enabled, _bgPainter);
        }

        internal WizardOfOz.Witch.Printing.BorderAnd3dDrawer GetBorderDrawer(PaintingHelper paintingHelper)
        {
            return GetBorderDrawer(paintingHelper, GetStyle());
        }

        internal BackgroundPaintManager _bgPainter = new BackgroundPaintManager();

        public Color BackGradientColor2
        {
            get { return _bgPainter.BackGradientColor2; }
            set
            {
                _bgPainter.BackGradientColor2 = value;
                DoInvalidate();
            }
        }

        public Color BackGradientColor1
        {
            get { return _bgPainter.BackGradientColor1; }
            set
            {
                _bgPainter.BackGradientColor1 = value;
                DoInvalidate();
            }

        }

        public GradientStyle BackGradientStyle
        {
            get { return _bgPainter.BackGradientStyle; }
            set { _bgPainter.BackGradientStyle = value; }
        }
        public event BindingEventHandler<ColorSchemeBindingEventArgs> BindBackGradientColorScheme
        {
            add { _binding.Add("BackGradientColorScheme", () => BackGradientColorScheme, x => BackGradientColorScheme = x, value); }
            remove { _binding.Remove("BackGradientColorScheme", value); }
        }
        public ColorScheme BackGradientColorScheme
        {
            get { return _bgPainter.BackGradientColorScheme; }
            set { _bgPainter.BackGradientColorScheme = value;
                DoInvalidate();
            }
        }

        internal virtual bool _PaintRtfContent(PaintingHelper paintingHelper) { return true; }

        internal override void _InternalAddItemTo(AdvancedPrinter p, Rectangle a, PaintingHelper paintingHelper)
        {

            if (_UseRtf())
            {
                var rtf = _PaintRtfContent(paintingHelper) ? _GetRtf() : "";
                var heightToAddToRtfArea = 1;
                _DoUnlessInGridPaintingState(
                    () =>
                    {
                        if (!_IsPrinting())
                            heightToAddToRtfArea = Font.Height;
                    });

                var cs = paintingHelper.GetColor();

                var rightToLeft = GetRightToLeftText();
                var halign = HorizontalAlignment.Left;
                GetTextDrawerForMeasurements().DoOnHorizontal(() => halign = HorizontalAlignment.Left, () => halign = HorizontalAlignment.Center, () => halign = HorizontalAlignment.Right, false);

                var pi = new mySplittableForRtf(GetBorderDrawer(paintingHelper, CreateStyleFrom(Style == ControlStyle.Flat ? ControlStyle.Flat : ControlStyle.Standard)), heightToAddToRtfArea, cs.BackColor, cs.ForeColor, Font, rtf, rightToLeft, halign, _UseRichTextVersion41());

                if (p.SupportsResize && _ResizeToFitRtf())
                {
                    var heightRequired = p.GetStringMeasurer().MeasureRTFString(rtf, Font, a.Width, rightToLeft, halign, _UseRichTextVersion41()).Height;
                    if (heightRequired > a.Height)
                        p.Add(new Rectangle(a.X, a.Y, a.Width, heightRequired), heightRequired - a.Height, pi);
                    else
                        p.Add(a, pi.PrintTo);
                }
                else
                    p.Add(a, pi.PrintTo);
            }
            else
                GetTextDrawer(paintingHelper).DrawTextToAdvancedPrinter(p, a, GetBorderDrawer(paintingHelper), _ReizeToFitPrintedContainer());
        }

        internal virtual bool _UseRichTextVersion41()
        {
            return true;
        }

        internal virtual bool _ResizeToFitRtf()
        {
            return false;
        }

        class mySplittableForRtf : SplittablePrintableItem
        {
            BorderAnd3dDrawer _border;
            int _heightToAddToRtfArea;
            Color _backColor;
            Color _foreColor;
            Font _font;
            string _rtf;
            bool _rightToLeft;
            readonly HorizontalAlignment _halign;
            bool _useVersion41;

            public mySplittableForRtf(BorderAnd3dDrawer border, int heightToAddToRtfArea, Color backColor, Color foreColor, Font font, string rtf, bool rightToLeft, HorizontalAlignment halign, bool useVersion41)
            {
                _border = border;
                _heightToAddToRtfArea = heightToAddToRtfArea;
                _backColor = backColor;
                _foreColor = foreColor;
                _font = font;
                _rtf = rtf;
                _rightToLeft = rightToLeft;
                _halign = halign;
                _useVersion41 = useVersion41;
            }

            public void PrintTo(IPrinterWriter p, Rectangle area)
            {
                var rtfArea = _border.FitRectangleAcordingToBorderAndStyle(p, area);
                rtfArea.Height += _heightToAddToRtfArea;

                if (_backColor != Color.Transparent)
                    p.FillRectangle(_backColor, rtfArea);

                p.DrawRTFString(_rtf, rtfArea, _font, _foreColor, _backColor, _rightToLeft, _halign, _useVersion41);
                _border.DrawStyleBorder(p, area);
            }

            public void SplitBetween(Printer currentPage, PrintableControlsCollection nextPage, Rectangle areaToPrintOn, int heightUntilEndOfPage)
            {
                currentPage.Add(areaToPrintOn, this);
            }
        }

        internal System.Drawing.Rectangle _GetAreaInsideBorder()
        {
            return GetBorderDrawer(new DummyPaintingHelper(this)).FitRectangleAcordingToBorderAndStyle(new ThinBorderForRectangleFitting(), ClientRectangle);
        }

        internal System.Drawing.Rectangle _GetAreaInsideBorder(System.Drawing.Rectangle entireArea, IPrinterWriter pw)
        {
            return GetBorderDrawer(new DummyPaintingHelper(this)).FitRectangleAcordingToBorderAndStyle(pw, entireArea);
        }

        internal void AssertCurrentTextEquals(string expected)
        {
            Should.Equal(expected, _GetText());
        }
        /// <param name="text">the string to measure</param>
        /// <returns>The <returnType/> needed to contain the <paramref name="text"/> specified</returns>
        public Size MeasureString(string text)
        {
            Size m = MeasureString(text, Font, Alignment, GetRightToLeftText(), Multiline, TextAngle, UseMnemonic, RightToLeftLayout);
            return new Size(m.Width + 4, m.Height + 5);
        }

        /// <param name="length">The length of the string to fit</param>
        /// <returns>The <returnType/> needed to contain a string that matches the <paramref name="length"/> specified</returns>
        public Size MeasureString(int length)
        {
            Size m = MeasureString(length, Font, Alignment, GetRightToLeftText(), Multiline, TextAngle, UseMnemonic, RightToLeftLayout);
            return new Size(m.Width + 4, m.Height + 5);
        }
        public static Size MeasureString(int length, Font f, ContentAlignment alignment, bool rightToLeft, bool multiLine, int textAngle, bool useMnemonic, bool rightToLeftLayout)
        {
            return MeasureString(new string('M', length), f, alignment, rightToLeft, multiLine, textAngle, useMnemonic, rightToLeftLayout);

        }

        public static Size MeasureString(string t, Font f, ContentAlignment alignment, bool rightToLeft, bool multiLine, int textAngle, bool useMnemonic, bool rightToLeftLayout)
        {
            using (System.Drawing.Graphics g = new System.Windows.Forms.Control().CreateGraphics())
            {
                using (Graphics wg = Graphics.FromGraphics(g))
                {
                    using (GUIDrawer d = new GUIDrawer(wg))
                        return d.MeasureString(t, f, 0,
                            new StringDrawingProperties(alignment, rightToLeft, rightToLeftLayout, multiLine, textAngle, useMnemonic, false, false, false));
                }
            }
        }
        internal override PropertyDescriptor _DecorateProperty(PropertyDescriptor prop)
        {
            return _bgPainter.DecorateProperty(_fontScheme.DecorateProperty(prop));
        }

        public event BindingEventHandler<FontSchemeBindingEventArgs> BindFontScheme
        {
            add { _binding.Add("FontScheme", () => FontScheme, x => FontScheme = x, value); }
            remove { _binding.Remove("FontScheme", value); }
        }

        public event BindingEventHandler<StringBindingEventArgs> BindText
        {
            add { _binding.Add("Text", () => _GetTextPropertyValue(), x => Text = x, value, false); }
            remove { _binding.Remove("Text", value); }
        }



        internal StringDrawingProperties _GetStandardStringDrawingProperties(bool showMnemonic)
        {
            return new StringDrawingProperties(Alignment, GetRightToLeftText(), RightToLeftLayout, false, 0, showMnemonic, !showMnemonic, false, false);
        }

        internal override void _ApplySpecialAnchorOnAttached(SpecialAnchorManager specialAnchorManager, Rectangle boundControlBounds, Action doDefault)
        {
            if (_IsPseudoContainer() && boundControlBounds.IntersectsWith(Bounds))
                specialAnchorManager.ApplySpecialAnchor(this, false, true);
            else
                base._ApplySpecialAnchorOnAttached(specialAnchorManager, boundControlBounds, doDefault);
        }

        bool _loaded = false;
        protected override void OnLoad()
        {
            _loaded = true;
            base.OnLoad();
        }

        bool _scaling = false;
        protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
        {
            _scaling = true;
            try
            {
                base.ScaleControl(factor, specified);
            }
            finally
            {
                _scaling = false;
            }
        }

        Point _lastLocation = Point.Empty;
        protected override void OnLocationChanged(EventArgs e)
        {
            var asp = _controlExtender.GetAutoScrollPosition();
            var l = Location - new Size(asp.X, asp.Y);

            if (_IsPseudoContainer() && _loaded && !_scaling)
            {
                _attachableControl.DoOnAttachedControls(
                    control =>
                    {
                        if (!control.BoundsIntersectWith(_originalBounds)) return;
                        if (_lastLocation.X != l.X)
                            control.MoveLeft(l.X - _lastLocation.X);
                        if (_lastLocation.Y != l.Y)
                            control.MoveTop(l.Y - _lastLocation.Y);
                    });
            }
            _lastLocation = l;
            base.OnLocationChanged(e);
        }

        internal override bool _IgnoreBoundControlsWhenCalculatingContainerDisplaySize()
        {
            return _IsPseudoContainer();
        }

        internal override ControlLayer _GetLayer()
        {
            return _IsPseudoContainer() ? (ControlLayer)ContainerControlLayer.Instance : base._GetLayer();
        }

        protected override void OnDragEnter(DragEventArgs drgevent)
        {
            base.OnDragEnter(drgevent);

            drgevent.Effect = AllowDrop ? drgevent.AllowedEffect & ~DragDropEffects.Link : DragDropEffects.None;
        }

        protected override void OnDragDrop(DragEventArgs drgevent)
        {
            _Drop(drgevent, () => base.OnDragDrop(drgevent));
        }

        internal override void _DoDrop(DragEventArgs args)
        {
            _InvokeDragDropCommandAndReturnTrueIfHandled();
        }

        internal override bool ProcessMnemonicForTesting(char c)
        {
            if (UseMnemonic && Visible && _GetCheckMnemonic()(c))
            {
                if (Enabled)
                {
                    _HandleMnemonic();
                    return true;
                }
                if (!IgnoreMnemonicWhenDisabled) return true;
            }
            return base.ProcessMnemonicForTesting(c);
        }

        [Browsable(false)]
        public bool IgnoreMnemonicWhenDisabled { get; set; }

        internal virtual Func<char, bool> _GetCheckMnemonic()
        {
            return c => false;
        }

        internal virtual void _HandleMnemonic()
        {

        }

        internal override Func<char, Action<Action>, bool> _GetProcessMnemonicForGridHotSpot()
        {
            var checkMnemonic = _GetCheckMnemonic();
            return (c, gotoRowAndDo) =>
            {
                if (checkMnemonic(c)) { gotoRowAndDo(_HandleMnemonic); return true; }
                return false;
            };
        }
    }

    public enum GradientStyle
    {
        None,
        Horizontal,
        DiagonalLeft,
        DiagonalRight,
        Center,
        Vertical,
        VerticalMirror,
        HorizontalMirror,
        DiagonalLeftMirror,
        CornerTopLeft,
        CornerBottomRight,
        VerticalWide,
        HorizontalWide,
        CornerBottomLeft


    }
}