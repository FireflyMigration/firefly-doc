using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using Firefly.Box.Testing;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.Designer;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;
using ContentAlignment = System.Drawing.ContentAlignment;
using System.Drawing.Design;
using WizardOfOz.Witch.UI.Designer;

namespace Firefly.Box.UI
{
    /// <summary>
    /// Represents a windows CheckBox
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]
#if NET6_0_OR_GREATER
    [Designer(nameof(Designer.TextAndDataDesigner))]
    [Designer(nameof(InputControlDataDesigner))]
#else
    [Designer(typeof(Designer.TextAndDataDesigner))]
    [System.ComponentModel.Designer(typeof(InputControlDataDesigner))]
#endif
    [ToolboxBitmap(typeof(System.Windows.Forms.CheckBox))]
    public class CheckBox : InputControlBase
    {
        Bool _checked = false;

        public CheckBox()
        {
            Alignment = ContentAlignment.MiddleLeft;
            CheckAlign = ContentAlignment.MiddleLeft;
            _dataMonitor = new DataRecomputeMonitor<Bool>(
                delegate (Bool obj)
                {

                    _checked = obj;
                    if (_isActiveControl && ColumnChangeWhileFocusedForcesRowChange && !_userChangingValue)
                        _DoUnlessInGridPaintingState(_actionsForControls.RowWasChanged);
                    DoInvalidate();
                }, false);

            UseMnemonic = true;
        }
        internal override string _VirtualGetText()
        {
            return base._VirtualGetText().Replace("&&", "&");
        }
        public bool Checked
        {
            get { return _checked == true; }
        }

        public System.Windows.Forms.CheckState CheckState
        {
            get
            {
                if (_checked == null && (ThreeState || !DisplayNullAsFalseWhenThreeStateIsFalse))
                    return System.Windows.Forms.CheckState.Indeterminate;
                else if (_checked)
                    return System.Windows.Forms.CheckState.Checked;
                else
                    return System.Windows.Forms.CheckState.Unchecked;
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
        public virtual event BindingEventHandler<StringBindingEventArgs> BindImageLocation
        {
            add { _binding.Add("ImageLocation", () => ImageLocation, x => ImageLocation = x, value, false); }
            remove { _binding.Remove("ImageLocation", value); }
        }
        protected virtual Image GetImage(string imageLocation)
        {
            return string.IsNullOrEmpty(imageLocation) ? null : Image.FromFile(imageLocation);
        }
        internal override bool _IsSelectable()
        {
            return true;
        }

        internal override ControlLayer _GetLayer()
        {
            return NormalControlLayer.Instance;
        }

        [AppearanceCategory]
        public bool CheckBoxPadding { get; set; }
        [AppearanceCategory]
        public bool ExtraTextSpacingInVisualStyle { get; set; }

        [Browsable(false)]
        public bool WidthByFontWhenRightAligned { get; set; }

        DataRecomputeMonitor<Bool> _dataMonitor;

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyData == Keys.Space)
                UserClicked();
        }
        internal override ControlStyle _GetDefaultControlStyle()
        {
            return ControlStyle.Standard;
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

        internal override void InternalVirtualOnMouseDown(MouseEventArgs e)
        {
            UserClicked();
        }

        internal override void InternalVirtualOnMouseDoubleClick(MouseEventArgs e)
        {
            UserClicked();
        }

        ContentAlignment _checkAlign = ContentAlignment.MiddleLeft;

        [DefaultValue(ContentAlignment.MiddleLeft)]

        public ContentAlignment CheckAlign
        {
            get { return _checkAlign; }
            set
            {
                switch (value)
                {
                    case ContentAlignment.MiddleLeft:
                    case ContentAlignment.MiddleRight:
                        break;
                    default:
                        throw new NotSupportedException(value.ToString() + " is not supported at this time");
                }
                _checkAlign = value;
                Invalidate();
            }
        }
        bool _userChangingValue = false;
        void SetData(Bool val)
        {
            try
            {
                _userChangingValue = true;
                _data.UserChangedValueTo(val);
            }
            finally
            {
                _userChangingValue = false;
            }
        }

        public void UserClicked()
        {
            if (_GetCurrentReadOnlyStateIncludingBrowseAndTemplateMode()) return;

            _RunBeforeUserStartsEditing();

            _actionsForControls.BeginInvoke(
                () =>
                {

                    _WrapValueChange(
                        () =>
                        {
                            if (_checked == null)
                                if (_threeState)
                                    SetData(false);
                                else
                                    SetData(true);
                            else if (!_checked)
                                SetData(true);
                            else if (_checked)
                                if (ThreeState)
                                    SetData(null);
                                else
                                    SetData(false);
                        });

                    _ValueChangedAndCommitted();
                });
        }

        internal override void YouHaveDataAndRemoveDisplayedDataFromYourControl()
        {
            _checked = false;
            _dataMonitor.Reset();
            DoInvalidate();
        }

        CheckBoxData _data = CheckBoxData.Null;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public new CheckBoxData Data
        {
            get
            {
                return _data;
            }
            set
            {
                _data = value ?? CheckBoxData.Null;
                base.SetData(value);
                _dataMonitor.SetValue(_data, () => _data.GetCurrentValue());
            }
        }

        static CheckBox()
        {
            using (System.Windows.Forms.CheckBox cb = new System.Windows.Forms.CheckBox())
            {
                _defaultSize = cb.Size;
            }
        }

        static Size _defaultSize;
        bool _threeState;
        public bool ColumnChangeWhileFocusedForcesRowChange { get; set; }

        protected override System.Drawing.Size DefaultSize
        {
            get
            {
                return _defaultSize;
            }
        }
        /// <summary>
        /// Gets or sets the value that determines if this is a three state checkbox.
        /// </summary>
        /// <remarks>
        /// Three state checkbox allows for true,false and null values.
        /// </remarks>
        public bool ThreeState
        {
            get { return _threeState; }
            set { _threeState = value; }
        }
        public bool DisplayNullAsFalseWhenThreeStateIsFalse { get; set; }
        public event BindingEventHandler<BooleanBindingEventArgs> BindThreeState
        {
            add { _binding.Add("ThreeState", () => ThreeState, x => ThreeState = x, value); }
            remove { _binding.Remove("ThreeState", value); }
        }

        int _checkboxSize = 12;

        protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
        {
            base.ScaleControl(factor, specified);
            _checkboxSize = (int)(_checkboxSize * factor.Width);
        }

        [AppearanceCategory]
        public int MaxCheckBoxWidth { get { return _checkboxSize; } set { _checkboxSize = Math.Max(4, value); } }

        [DefaultValue(false)]
        public bool UseColumnInputRangeWhenEmptyText { get; set; }
        internal override string _GetTextPropertyValue()
        {
            var x = base._GetTextPropertyValue();
            if (UseColumnInputRangeWhenEmptyText&&Firefly.Box.Text.IsNullOrEmpty(x))
            {
                if (Data != null && Data.Column != null && Data.Column.InputRange != null)
                    return Data.Column.InputRange;
            }
            return x;
        }

        [AppearanceCategory]
        public bool ForceBlackCheckmarkOnFlatStyles { get; set; }
        [AppearanceCategory]
        public bool DrawDisabledCheckboxAsNormal { get; set; }
        internal override void _InternalAddItemTo(AdvancedPrinter p, Rectangle a, PaintingHelper paintingHelper)
        {
            BorderAnd3dDrawer border = GetBorderDrawer(paintingHelper);
            TextDrawer textDrawer = DesignMode ? GetTextDrawer(_GetTextPropertyValue(), paintingHelper) : GetTextDrawer(paintingHelper);
            Size textSize = Size.Ceiling(textDrawer.MeasureString(p, 0, true));
            ColorScheme color = paintingHelper.GetColor();

            bool enabled = Enabled;
            bool drawNull = CheckState == CheckState.Indeterminate;
            bool drawChecked = CheckState == CheckState.Checked;
            bool showFocus = base.Focused && paintingHelper.IncludeUICues();
            p.Add(a, delegate (IPrinterWriter w, Rectangle area)
                         {
                             border.DrawBackgroundColor(w, area);
                             border.DrawBorderAcordingToColorAndBorderSettings(w, area);

                             bool checkToTheRight = CheckAlign == ContentAlignment.MiddleRight &&
                                                    !(GetRightToLeft() && RightToLeftLayout) ||
                                                    CheckAlign == ContentAlignment.MiddleLeft && GetRightToLeft() &&
                                                    RightToLeftLayout;

                             var rtl = checkToTheRight ? (PositionTranslator)new RightToLeftAdapter(area) : (PositionTranslator)SimplePositionTranslator.Instance;

                             var resizedArea = border.FitRectangleAcordingToBorder(w, area);

                             if (_appearance == CheckBoxAppearance.Button)
                             {
                                 w.ProvideAdvancedGUIItems(
                                     x => x.DrawButton(area, enabled ? (drawChecked ? PushButtonState.Pressed : PushButtonState.Normal) : PushButtonState.Disabled, showFocus));
                                 textDrawer.DrawText(w, rtl.Translate(new Rectangle(area.Left + 5, area.Top, area.Width - 5, area.Height)));
                             }
                             else
                             {
                                 var charPadding = (int)(textDrawer.GetAverageCharWidth(w) / 2) - 2 - (checkToTheRight ? 1 : 0);
                                 var checkboxPadding = (CheckBoxPadding ? 2 + charPadding : 0);
                                 var finalCheckBoxSize = Math.Min(_checkboxSize, Math.Min(resizedArea.Width - checkboxPadding, resizedArea.Height));
                                 var boxRectangle = new Rectangle(resizedArea.Left + checkboxPadding, resizedArea.Top + (resizedArea.Height - finalCheckBoxSize - 1) / 2, finalCheckBoxSize, finalCheckBoxSize);

                                 if (checkToTheRight)
                                 {
                                     var x = WidthByFontWhenRightAligned ? charPadding : 0;
                                     boxRectangle.X += (x + 1);
                                     boxRectangle.Width = Math.Max(3, boxRectangle.Width - (x + 1));
                                 }
                                 Rectangle translatedRectangle = rtl.Translate(boxRectangle);
                                 bool drawAsEnabled = enabled;
                                 if (DrawDisabledCheckboxAsNormal)
                                     drawAsEnabled = true;
                                 w.DoInAdvanced(_style.Value == ControlStyle.Standard || _style.Value == ControlStyle.Sunken,
                                     x =>
                                     x.DrawCheckBox(translatedRectangle,
                                         (drawAsEnabled ? (drawNull ? CheckBoxState.MixedNormal : drawChecked ? CheckBoxState.CheckedNormal : CheckBoxState.UncheckedNormal) :
                                         (drawNull ? CheckBoxState.MixedDisabled : drawChecked ? CheckBoxState.CheckedDisabled : CheckBoxState.UncheckedDisabled))),
                                         () =>
                                         {
                                             var raised = _style.Value == ControlStyle.Raised;
                                             w.DrawRectangle(drawAsEnabled ? color.ForeColor : SystemColors.ControlDark, 1, translatedRectangle);
                                             if (raised)
                                             {
                                                 var borderDrawer = GetBorderDrawer(paintingHelper);
                                                 borderDrawer.Draw3dRectangle(w, translatedRectangle);
                                             }
                                             if (drawNull)
                                             {
                                                 Rectangle r = new Rectangle(translatedRectangle.Location, translatedRectangle.Size);
                                                 r.Inflate(new Size(-2, -2));
                                                 w.FillRectangle(drawAsEnabled ? (ForceBlackCheckmarkOnFlatStyles ? Color.Black : color.ForeColor) : SystemColors.ControlDark, r);
                                             }
                                             else if (drawChecked)
                                             {
                                                 var checkMarkRectangle = translatedRectangle;
                                                 checkMarkRectangle.Inflate(-2, -2);
                                                 w.DrawLines(drawAsEnabled ? (ForceBlackCheckmarkOnFlatStyles ? Color.Black : color.ForeColor) : SystemColors.ControlDark, 2, new PointF[]{
                                           new Point(checkMarkRectangle.Left, checkMarkRectangle.Top + checkMarkRectangle.Height / 2)
                                           , new Point(checkMarkRectangle.Left + checkMarkRectangle.Width / 2, checkMarkRectangle.Bottom)
                                           , new Point(checkMarkRectangle.Right,checkMarkRectangle.Top) });
                                             }
                                         });

                                 if (textDrawer.HasText())
                                 {

                                     var textLeft = boxRectangle.Right + (CheckBoxPadding ? 3 : 4 + (_IsPrinting() || Application.RenderWithVisualStyles && !ExtraTextSpacingInVisualStyle ? 0 : 2)) + charPadding;
                                     if (Multiline)
                                     {
                                         textSize = Size.Ceiling(textDrawer.MeasureString(p, resizedArea.Right - textLeft, true));
                                     }
                                     System.Drawing.Rectangle textRectangle =
                                         new Rectangle(textLeft, resizedArea.Top + (resizedArea.Height - textSize.Height) / 2,
                                                       Math.Max(0, resizedArea.X + resizedArea.Width - textLeft - (CheckBoxPadding ? 2 + charPadding : 0)),
                                                       textSize.Height);



                                     textRectangle = rtl.Translate(textRectangle);
                                     Rectangle selection = new Rectangle(textRectangle.Left - 1,
                                                                         textRectangle.Top,
                                                                         textSize.Width + 2 > textRectangle.Width
                                                                             ? textRectangle.Width + 2
                                                                             : textSize.Width + 2,
                                                                         textRectangle.Height);
                                     if ((Alignment == System.Drawing.ContentAlignment.BottomRight ||
                                         Alignment == System.Drawing.ContentAlignment.MiddleRight ||
                                         Alignment == System.Drawing.ContentAlignment.TopRight) && !(RightToLeftLayout && GetRightToLeft()) ||
                                         RightToLeftLayout && GetRightToLeft() && (
                                         Alignment == System.Drawing.ContentAlignment.TopLeft ||
                                         Alignment == System.Drawing.ContentAlignment.MiddleLeft ||
                                         Alignment == System.Drawing.ContentAlignment.BottomLeft
                                         ))
                                         selection.X = textRectangle.Right - selection.Width;
                                     else if (Alignment == ContentAlignment.BottomCenter || Alignment == ContentAlignment.MiddleCenter || Alignment == ContentAlignment.TopCenter)
                                         selection.X += (int)Math.Ceiling((decimal)(textRectangle.Width - selection.Width) / (decimal)2);
                                     // selection = rtl.Translate(selection);
                                     textDrawer.DrawTextWithSelection(w, textRectangle, showFocus, selection);
                                 }
                                 else
                                     if (showFocus)
                                 {
                                     boxRectangle.Inflate(2, 2);
                                     w.ProvideAdvancedGUIItems(x => x.DrawFocusRectangle(rtl.Translate(boxRectangle)));
                                 }
                             }

                         });
        }

        internal override string GetCurrentText()
        {
            return Translate(base.GetCurrentText());
        }


        internal void AssertFalse()
        {
            Should.False(_checked);
        }
        internal void AssertTrue()
        {
            Should.True(_checked);
        }
        internal void AssertNull()
        {
            Should.Equal(null, _checked);
        }
        internal override ControlStyleInterface CreateStyleFrom(ControlStyle style)
        {
            if (style == ControlStyle.Standard)
                style = ControlStyle.Raised;
            return base.CreateStyleFrom(style);
        }

        CheckBoxAppearance _appearance = CheckBoxAppearance.Normal;
        [DefaultValue(CheckBoxAppearance.Normal)]
        public CheckBoxAppearance Appearance
        {
            get { return _appearance; }
            set
            {
                _appearance = value;
                Invalidate();
            }
        }

        internal override void _ClickedOnGrid(Action doNotSendMouseMessage)
        {
            doNotSendMouseMessage();
            UserClicked();
        }

        internal override void _ActivateBeforeFocus()
        {
            DoInvalidate();
        }

        internal override void _Focus()
        {
            base._Focus();
        }

        internal override Func<char, bool> _GetCheckMnemonic()
        {
            var text = _VirtualGetText();
            return c => Control.IsMnemonic(c, text);
        }

        internal override void _HandleMnemonic()
        {
            _RequestFocus(UserClicked);
        }
    }


    public enum CheckBoxAppearance
    {
        Normal,
        Button
    }
}