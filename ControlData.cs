using System;
using System.CodeDom;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Forms;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.Designer;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;
using WizardOfOz.Witch.UI.Designer;
using BoolColumn = Firefly.Box.Data.BoolColumn;
using NumberColumn = Firefly.Box.Data.NumberColumn;
using TextColumn = Firefly.Box.Data.TextColumn;

namespace Firefly.Box.UI.Advanced
{
    [System.ComponentModel.DefaultValue(null)]
    [WizardOfOz.Witch.UI.Designer.DataCategory]
#if NET6_0_OR_GREATER
    [Editor(nameof(ControlDataUITypeEditor<ControlDataForDesigner>), typeof(System.Drawing.Design.UITypeEditor))]
#else
    [Editor(typeof(ControlDataUITypeEditor<ControlDataForDesigner>), typeof(System.Drawing.Design.UITypeEditor))]
#endif
    [ControlDataType(typeof(ControlDataForDesigner))]
    public class ControlData
    {
        class NullControlData : ControlData
        {
            public override string ToString()
            {
                return "";
            }
        }
        public string ToString(string format)
        {
            var x = new myDisplayer();
            GetDisplayDataDelegate().DisplayOn(x, format);
            return x.Result;
        }
        public string LastValueToString(string format, out bool isText)
        {
            var x = new myDisplayer();
            (_lastDataDislay ?? GetDisplayDataDelegate()).DisplayOn(x, format);
            isText = x.IsText;
            return x.Result;
        }

        class myDisplayer : DataDisplayer
        {
            public string Result;

            public bool IsText { get; internal set; }

            public void SetRight2Left(bool value)
            {
            }

            public void SetDataText(string data, bool autoSkip)
            {
                Result = data;
                IsText = true;
            }

            public void SetNumberText(string data, bool autoSkip, bool emptyValue)
            {
                Result = data;
            }

            public void SetMaskProvider(MaskProvider provider)
            {

            }

            public void SetImeMode(ImeMode imeMode)
            {

            }
        }


        internal static ControlData Null = new NullControlData();
        Func<ListValueProvider> _getValue = () => delegate { };
        Func<DisplayTo> _getDisplayDataDelegate = delegate { return DummyDisplayTo.Instance; };
        Action<Action<ColumnBase>, Action> _doOnColumn = delegate (Action<ColumnBase> arg1, Action arg2) { arg2(); };
        SupplyRangeInformationDelegate _supplyRangeInformation = delegate (string range, AddRangeValue value, Action invalidRange)
                                                                   {
                                                                       RangeTextParser.Parse(range,
                                                                        delegate (IEnumerable<string> o)
                                                                        {
                                                                            foreach (var c in o)
                                                                            {
                                                                                value((Text)c.TrimEnd(' '), c);
                                                                            }

                                                                        });
                                                                   };
        Func<string> _getInputRange = delegate { return ""; };

        public ColumnBase Column { get { return _column; } }
        ColumnBase _column;
        public ControlData(ColumnBase column)
        {
            _column = column;
            _getDisplayDataDelegate = column.GetDisplayData;
            _doOnColumn =
                delegate (Action<ColumnBase> arg1, Action arg2)
                {
                    arg1(column);
                };
            _getValue = delegate { return column.GetListValue(); };
            _supplyRangeInformation = (range, keyCollector, invalidRange) => column.SupplyRangeInformation(range, keyCollector, invalidRange);
            _getInputRange = () => column.InputRange;
        }
        internal ControlData()
        {

        }

        internal ListValueProvider GetValue()
        {
            return _getValue();
        }

        ControlData(Func<DisplayTo> getDisplayDataDelegate, Func<ListValueProvider> getValue, SupplyRangeInformationDelegate supplyRangeInformation)
        {
            _getDisplayDataDelegate = getDisplayDataDelegate;
            _getValue = getValue;
            _supplyRangeInformation = supplyRangeInformation;
        }

        static readonly ColumnBase defaultBoolColumn = new BoolColumn(),
                                   defaultNumberColumn = new NumberColumn(),
                                   defaultTextColumn = new TextColumn(),
                                   defaultDateColumn = new DateColumn(),
                                   defaultTimeColumn = new TimeColumn();


        public virtual object Value
        {
            get
            {
                object result = null; _getValue()((value, b) => result = value, false);
                return result;
            }
        }


        public static ControlData FromBool(Func<Bool> expression)
        {
            return Create(expression, (range, keyCollector, invalidRange) => defaultBoolColumn.SupplyRangeInformation(range, keyCollector, invalidRange));
        }
        public static ControlData FromDate(Func<Date> expression)
        {
            return Create(expression, (range, keyCollector, invalidRange) => defaultDateColumn.SupplyRangeInformation(range, keyCollector, invalidRange));
        }
        public static ControlData FromTime(Func<Time> expression)
        {
            return Create(expression, (range, keyCollector, invalidRange) => defaultTimeColumn.SupplyRangeInformation(range, keyCollector, invalidRange));
        }
        public static ControlData FromNumber(Func<Number> expression)
        {
            return Create(expression, (range, keyCollector, invalidRange) => defaultNumberColumn.SupplyRangeInformation(range, keyCollector, invalidRange));
        }
        public static ControlData FromText(Func<Text> expression)
        {
            return Create(expression, (range, keyCollector, invalidRange) => defaultTextColumn.SupplyRangeInformation(range, keyCollector, invalidRange));
        }

        static ControlData Create<type>(Func<type> expression, SupplyRangeInformationDelegate supplyRangeInformation)
            where type : DataType
        {
            bool inProgress = false;
            return new ControlData(
                delegate
                {
                    if (inProgress)
                        return EmptyTextDisplayTo.Instance;
                    inProgress = true;
                    try
                    {
                        DataType t = expression();
                        if (t != null && !t.IsSpecialNullValue())
                            return new DisplayOnBridgeToDatatype(t);
                        return EmptyTextDisplayTo.Instance;
                    }
                    finally
                    {
                        inProgress = false;
                    }
                }, delegate
                   {
                       var x = expression();
                       return (consumer, stam) => consumer(x, false);
                   }, supplyRangeInformation);
        }
        class DisplayOnBridgeToDatatype : DisplayTo, IComparable
        {
            DataType _t;

            public DisplayOnBridgeToDatatype(DataType t)
            {
                _t = t;
            }

            public void DisplayOn(DataDisplayer display, string usingThisFormat)
            {
                _t.DisplayOn(display, usingThisFormat);
            }

            public int CompareTo(object obj)
            {
                var x = obj as DisplayOnBridgeToDatatype;
                return x == null ? 1 : Comparer.Compare(_t, x._t);
            }
        }
        DisplayTo _lastDataDislay = null;
        internal DisplayTo GetDisplayDataDelegate()
        {
            return _lastDataDislay = _getDisplayDataDelegate();
        }

        internal void DoOnColumn(Action<ColumnBase> doOnColumn, Action doOnNonColumn)
        {
            _doOnColumn(doOnColumn, doOnNonColumn);
        }

        internal virtual string StringToDisplay()
        {
            return "Shouldnt Happen";
        }

        public static implicit operator ControlData(ColumnBase column)
        {
            return new ControlData(column);
        }
        internal string GetInputRange()
        {
            return _getInputRange();
        }

        internal void SupplyRangeInformation(string values, AddRangeValue to, Action invalidRange)
        {
            _supplyRangeInformation(values, to, invalidRange);
        }

        internal class ControlDataForDesigner : ControlData, DesignerControlData
        {
            DesignerValueHelper _helper;

            public ControlDataForDesigner(CodeExpression expression)
            {
                _helper = new DesignerValueHelper(expression);

            }
            public ControlDataForDesigner()
                : this(null)
            {

            }
            public override string ToString()
            {
                return _helper.ToString();
            }

            public bool IsNull()
            {
                return _helper.IsNull();
            }

            public void SaveExpressionTo(Action<CodeExpression> saveExpression)
            {
                _helper.SaveExpressionTo(saveExpression);
            }

            public string GetFullPath()
            {
                return _helper.GetFullPath();
            }
            internal override string StringToDisplay()
            {
                return _helper.ToString();
            }
        }


    }

    [System.ComponentModel.DefaultValue(null)]
    [WizardOfOz.Witch.UI.Designer.DataCategory]
    [ControlDataType(typeof(ButtonControlDataForDesigner))]
#if NET6_0_OR_GREATER
    [Editor(nameof(ButtonControlDataDesigner), typeof(System.Drawing.Design.UITypeEditor))]
#else
    [Editor(typeof(ButtonControlDataDesigner), typeof(System.Drawing.Design.UITypeEditor))]
#endif
    public class ButtonData : ControlData
    {

        public ButtonData(TextColumn column)
            : base(column)
        {
            _notifyChangeToUserControls = column._NotifyChangeToUserControls;
            _getButtonSource = column.GetButtonSource;
            _getValue = () => column.Value;
        }

        Func<string> _getValue = () => "";

        public ButtonData(Func<Text> expression)
            : base()
        {
            _getValue = () => expression();
            _getButtonSource = delegate
                                   {
                                       return new TextButtonSource(expression());
                                   };
        }
        public override object Value
        {
            get { return _getValue(); }
        }


        internal new static readonly ButtonData Null = new NullButton();
        class NullButton : ButtonData
        {
            public NullButton()
                : base(delegate { return ""; })
            {
            }

            public override string ToString()
            {
                return "";
            }
        }
        internal class ButtonControlDataForDesigner : ButtonData, DesignerControlData
        {
            DesignerValueHelper _helper;

            public ButtonControlDataForDesigner(CodeExpression expression)
                : base(delegate { return ""; })
            {
                _helper = new DesignerValueHelper(expression);

            }

            public override string ToString()
            {
                return _helper.ToString();
            }

            public bool IsNull()
            {
                return _helper.IsNull();
            }

            public void SaveExpressionTo(Action<CodeExpression> saveExpression)
            {
                _helper.SaveExpressionTo(saveExpression);
            }

            public string GetFullPath()
            {
                return _helper.GetFullPath();
            }
        }
        internal class ButtonControlDataDesigner : ControlDataUITypeEditor<ButtonControlDataForDesigner>
        {
            internal override void SelectAndSendTo(SelectTypeHelper selector)
            {
                selector.SaveMethodAsNewInstanceOf(typeof(ButtonData), typeof(Text));
                selector.SaveColumnIfTypeMatches(typeof(TextColumn));
            }
        }
        Action _notifyChangeToUserControls = delegate { };
        internal void NotifyChangeToUserControls()
        {
            _notifyChangeToUserControls();
        }
        internal ButtonSource GetButtonSource()
        {
            return _getButtonSource();
        }

        Func<ButtonSource> _getButtonSource;

        public static implicit operator ButtonData(TextColumn column)
        {
            return new ButtonData(column);
        }
    }

#if NET6_0_OR_GREATER
    [Editor(nameof(CheckBoxData) + nameof(CheckBoxData.BoolUIEditor), typeof(System.Drawing.Design.UITypeEditor))]
#else
    [Editor(typeof(BoolUIEditor), typeof(System.Drawing.Design.UITypeEditor))]
#endif
    [WizardOfOz.Witch.UI.Designer.ControlDataType(typeof(BoolControlDataForDesigner))]
    public class CheckBoxData : ControlData
    {

        System.Action<Bool> _userChangedDataTo = delegate { };
        Func<Bool> _getCurrentValue;
        public CheckBoxData(BoolColumn column)
            : base(column)
        {
            _userChangedDataTo = delegate (Bool obj)
                                     {
                                         column.UserChangedValueTo(obj);
                                     };
            _getCurrentValue = delegate { return column.GetBooleanDisplayValue(); };
        }


        public CheckBoxData(Func<Bool> getCurrentValue)
        {
            _getCurrentValue = getCurrentValue;
        }

        internal new static readonly CheckBoxData Null = new BoolControlDataForDesigner(null);
        internal void UserChangedValueTo(Bool newValue)
        {
            _userChangedDataTo(newValue);
        }

        internal Bool GetCurrentValue()
        {
            return _getCurrentValue();
        }
        internal class BoolUIEditor : WizardOfOz.Witch.UI.Designer.ControlDataUITypeEditor<BoolControlDataForDesigner>
        {
            internal override void SelectAndSendTo(SelectTypeHelper selector)
            {

                selector.SaveMethodAsNewInstanceOf(typeof(CheckBoxData), typeof(Bool));

                selector.SaveColumnIfTypeMatches(typeof(BoolColumn));
            }

        }
        internal class BoolControlDataForDesigner : CheckBoxData, WizardOfOz.Witch.UI.Designer.DesignerControlData
        {
            WizardOfOz.Witch.UI.Designer.DesignerValueHelper _helper;
            public BoolControlDataForDesigner(System.CodeDom.CodeExpression expression)
                : base(delegate { return false; })
            {
                _helper = new WizardOfOz.Witch.UI.Designer.DesignerValueHelper(expression);
            }
            internal override string StringToDisplay()
            {
                return _helper.ToString();
            }

            public override string ToString()
            {
                return _helper.ToString();
            }

            public bool IsNull()
            {
                return _helper.IsNull();
            }

            public void SaveExpressionTo(Action<CodeExpression> saveExpression)
            {
                _helper.SaveExpressionTo(saveExpression);
            }

            public string GetFullPath()
            {
                return _helper.GetFullPath();
            }
        }
        public static implicit operator CheckBoxData(BoolColumn column)
        {
            return new CheckBoxData(column);
        }


    }

#if NET6_0_OR_GREATER
    [Editor(nameof(RichTextUIEditor), typeof(System.Drawing.Design.UITypeEditor))]
#else
    [Editor(typeof(RichTextUIEditor), typeof(System.Drawing.Design.UITypeEditor))]
#endif
    public class RichTextBoxData : ControlData
    {

        internal class RichTextUIEditor : WizardOfOz.Witch.UI.Designer.ControlDataUITypeEditor<RichTextUIEditorControlDataForDesigner>
        {
            internal override void SelectAndSendTo(SelectTypeHelper selector)
            {

                selector.MethodAsStaticFactoryBasedOnTypeOf(typeof(RichTextBoxData), typeof(Text), typeof(byte[]));

                selector.SaveColumnIfTypeMatches(typeof(ByteArrayColumn));
            }

        }
        public static RichTextBoxData FromText(Func<Text> func)
        {
            return new RichTextBoxData(() =>
                                           {
                                               var x = func();
                                               if (x == null)
                                                   return "";
                                               return x.ToString();
                                           });
        }

        public static RichTextBoxData FromByteArray(Func<byte[]> func)
        {
            return new RichTextBoxData(() =>
                                           {
                                               var x = func();
                                               if (x == null)
                                                   return "";
                                               return new string(System.Text.Encoding.Default.GetChars(x));
                                           });
        }

        internal class RichTextUIEditorControlDataForDesigner : RichTextBoxData, DesignerControlData
        {
            WizardOfOz.Witch.UI.Designer.DesignerValueHelper _helper;
            public RichTextUIEditorControlDataForDesigner(System.CodeDom.CodeExpression expression)
                : base(new ByteArrayColumn())
            {
                _helper = new WizardOfOz.Witch.UI.Designer.DesignerValueHelper(expression);
            }
            internal override string StringToDisplay()
            {
                return _helper.ToString();
            }

            public override string ToString()
            {
                return _helper.ToString();
            }

            public bool IsNull()
            {
                return _helper.IsNull();
            }

            public void SaveExpressionTo(Action<CodeExpression> saveExpression)
            {
                _helper.SaveExpressionTo(saveExpression);
            }

            public string GetFullPath()
            {
                return _helper.GetFullPath();
            }
        }
        Func<string> _getValue = delegate { return string.Empty; };
        Action<string> _setValue;



        void DefaultSetValue(string what)
        {
            DoOnColumn(c => c.UserChangedValueTo(what), delegate { });
        }
        public RichTextBoxData(ByteArrayColumn column)
            : base(column)
        {
            _getValue = delegate { return column.ToStringForRichTextBox(); };
            _setValue = s => column.UserChangedValueTo(column.InternalFromStringForRichTextBox(s));

        }

        RichTextBoxData(Func<string> getValue)
        {
            _getValue = getValue;
            _setValue = DefaultSetValue;
        }
        internal string GetRichData()
        {
            return _getValue();
        }

        internal void UserChangedValueTo(string rtf)
        {
            _setValue(rtf);
        }

        public static implicit operator RichTextBoxData(ByteArrayColumn column)
        {
            return new RichTextBoxData(column);
        }
        public static implicit operator RichTextBoxData(TextColumn column)
        {
            return FromText(() => column.Value);
        }


        internal static RichTextBoxData Null = new RichTextBoxData(() => "");
    }

#if NET6_0_OR_GREATER
    [Editor(nameof(ScrollBarData)+nameof(NumberUIEditor), typeof(System.Drawing.Design.UITypeEditor))]
#else
    [Editor(typeof(NumberUIEditor), typeof(System.Drawing.Design.UITypeEditor))]
#endif
    [WizardOfOz.Witch.UI.Designer.ControlDataType(typeof(NumberControlDataForDesigner))]
    public class ScrollBarData : ControlData
    {
        System.Action<Number> _userChangedDataTo = delegate { };
        Func<Number> _getCurrentValue;
        public ScrollBarData(NumberColumn column)
            : base(column)
        {
            _userChangedDataTo = delegate (Number obj)
            {
                column.UserChangedValueTo(obj);
            };
            _getCurrentValue = delegate { return column.Value; };
        }


        public ScrollBarData(Func<Number> getCurrentValue)
        {
            _getCurrentValue = getCurrentValue;
        }

        internal new static readonly ScrollBarData Null = new NumberControlDataForDesigner(null);
        internal void UserChangedValueTo(Number newValue)
        {
            _userChangedDataTo(newValue);
        }

        internal Number GetCurrentValue()
        {
            return _getCurrentValue();
        }
        internal class NumberUIEditor : WizardOfOz.Witch.UI.Designer.ControlDataUITypeEditor<NumberControlDataForDesigner>
        {
            internal override void SelectAndSendTo(SelectTypeHelper selector)
            {

                selector.SaveMethodAsNewInstanceOf(typeof(CheckBoxData), typeof(Number));

                selector.SaveColumnIfTypeMatches(typeof(NumberColumn));
            }

        }
        internal class NumberControlDataForDesigner : ScrollBarData, DesignerControlData
        {
            WizardOfOz.Witch.UI.Designer.DesignerValueHelper _helper;
            public NumberControlDataForDesigner(System.CodeDom.CodeExpression expression)
                : base(delegate { return 0; })
            {
                _helper = new WizardOfOz.Witch.UI.Designer.DesignerValueHelper(expression);
            }
            internal override string StringToDisplay()
            {
                return _helper.ToString();
            }

            public override string ToString()
            {
                return _helper.ToString();
            }

            public bool IsNull()
            {
                return _helper.IsNull();
            }

            public void SaveExpressionTo(Action<CodeExpression> saveExpression)
            {
                _helper.SaveExpressionTo(saveExpression);
            }

            public string GetFullPath()
            {
                return _helper.GetFullPath();
            }
        }
        public static implicit operator ScrollBarData(NumberColumn column)
        {
            return new ScrollBarData(column);
        }
    }

    public class TypedControlData<T> : ControlData
    {
        TypedColumnBase<T> _column;
        Func<T> _getValue;
        public TypedControlData(TypedColumnBase<T> column) : base(column)
        {
            _column = column;
            _getValue = () => _column.Value;
        }
        public TypedControlData(Func<T> getValue)
        {
            _getValue = getValue;
        }

        public T GetCurrentValue()
        {
            return _getValue();
        }
    }

#if NET6_0_OR_GREATER
    [Editor(nameof(DateUIEditor), typeof(System.Drawing.Design.UITypeEditor))]
#else
    [Editor(typeof(DateUIEditor), typeof(System.Drawing.Design.UITypeEditor))]
#endif
    [WizardOfOz.Witch.UI.Designer.ControlDataType(typeof(DateControlDataForDesigner))]
    public class DateControlData : TypedControlData<Date>
    {
        public DateControlData(TypedColumnBase<Date> column)
            : base(column)
        {
        }

        public DateControlData(Func<Date> getValue)
            : base(getValue)
        {
        }

        public static implicit operator DateControlData(DateColumn column)
        {
            return new DateControlData(column);
        }
        public static DateControlData FromDate(Func<Date> expression)
        {
            return new DateControlData(() => expression());
        }


        internal class DateUIEditor : WizardOfOz.Witch.UI.Designer.ControlDataUITypeEditor<DateControlDataForDesigner>
        {
            internal override void SelectAndSendTo(SelectTypeHelper selector)
            {
                selector.SaveMethodAsNewInstanceOf(typeof(DateControlData), typeof(Date));
                selector.SaveColumnIfTypeMatches(typeof(DateColumn));
            }

        }

        internal class DateControlDataForDesigner : DateControlData, DesignerControlData
        {
            WizardOfOz.Witch.UI.Designer.DesignerValueHelper _helper;
            public DateControlDataForDesigner(System.CodeDom.CodeExpression expression)
                : base(delegate { return Date.Empty; })
            {
                _helper = new WizardOfOz.Witch.UI.Designer.DesignerValueHelper(expression);
            }
            internal override string StringToDisplay()
            {
                return _helper.ToString();
            }

            public override string ToString()
            {
                return _helper.ToString();
            }

            public bool IsNull()
            {
                return _helper.IsNull();
            }

            public void SaveExpressionTo(Action<CodeExpression> saveExpression)
            {
                _helper.SaveExpressionTo(saveExpression);
            }

            public string GetFullPath()
            {
                return _helper.GetFullPath();
            }
        }
    }

#if NET6_0_OR_GREATER
    [Editor(nameof(TextUIEditor), typeof(System.Drawing.Design.UITypeEditor))]
#else
    [Editor(typeof(TextUIEditor), typeof(System.Drawing.Design.UITypeEditor))]
#endif
    [WizardOfOz.Witch.UI.Designer.ControlDataType(typeof(TextControlDataForDesigner))]
    public class TextControlData : TypedControlData<Text>
    {
        public TextControlData(TypedColumnBase<Text> column)
            : base(column)
        {
        }

        public TextControlData(Func<Text> getValue)
            : base(getValue)
        {
        }

        public static implicit operator TextControlData(TextColumn column)
        {
            return new TextControlData(column);
        }

        internal class TextUIEditor : WizardOfOz.Witch.UI.Designer.ControlDataUITypeEditor<TextControlDataForDesigner>
        {
            internal override void SelectAndSendTo(SelectTypeHelper selector)
            {
                selector.SaveMethodAsNewInstanceOf(typeof(TextControlData), typeof(Text));
                selector.SaveColumnIfTypeMatches(typeof(TextColumn));
            }

        }

        internal class TextControlDataForDesigner : TextControlData, DesignerControlData
        {
            WizardOfOz.Witch.UI.Designer.DesignerValueHelper _helper;
            public TextControlDataForDesigner(System.CodeDom.CodeExpression expression)
                : base(delegate { return Text.Empty; })
            {
                _helper = new WizardOfOz.Witch.UI.Designer.DesignerValueHelper(expression);
            }
            internal override string StringToDisplay()
            {
                return _helper.ToString();
            }

            public override string ToString()
            {
                return _helper.ToString();
            }

            public bool IsNull()
            {
                return _helper.IsNull();
            }

            public void SaveExpressionTo(Action<CodeExpression> saveExpression)
            {
                _helper.SaveExpressionTo(saveExpression);
            }

            public string GetFullPath()
            {
                return _helper.GetFullPath();
            }
        }
    }
#if NET6_0_OR_GREATER
    [Editor(nameof(NumberUIEditor), typeof(System.Drawing.Design.UITypeEditor))]
#else
    [Editor(typeof(NumberUIEditor), typeof(System.Drawing.Design.UITypeEditor))]
#endif
    [WizardOfOz.Witch.UI.Designer.ControlDataType(typeof(NumberControlDataForDesigner))]
    public class NumberControlData : TypedControlData<Number>
    {
        public NumberControlData(TypedColumnBase<Number> column)
            : base(column)
        {
        }

        public NumberControlData(Func<Number> getValue)
            : base(getValue)
        {
        }

        public static implicit operator NumberControlData(NumberColumn column)
        {
            return new NumberControlData(column);
        }

        internal class NumberUIEditor : WizardOfOz.Witch.UI.Designer.ControlDataUITypeEditor<NumberControlDataForDesigner>
        {
            internal override void SelectAndSendTo(SelectTypeHelper selector)
            {
                selector.SaveMethodAsNewInstanceOf(typeof(NumberControlData), typeof(Number));
                selector.SaveColumnIfTypeMatches(typeof(NumberColumn));
            }

        }

        internal class NumberControlDataForDesigner : NumberControlData, DesignerControlData
        {
            WizardOfOz.Witch.UI.Designer.DesignerValueHelper _helper;
            public NumberControlDataForDesigner(System.CodeDom.CodeExpression expression)
                : base(delegate { return 0; })
            {
                _helper = new WizardOfOz.Witch.UI.Designer.DesignerValueHelper(expression);
            }
            internal override string StringToDisplay()
            {
                return _helper.ToString();
            }

            public override string ToString()
            {
                return _helper.ToString();
            }

            public bool IsNull()
            {
                return _helper.IsNull();
            }

            public void SaveExpressionTo(Action<CodeExpression> saveExpression)
            {
                _helper.SaveExpressionTo(saveExpression);
            }

            public string GetFullPath()
            {
                return _helper.GetFullPath();
            }
        }
    }

#if NET6_0_OR_GREATER
    [Editor(nameof(BoolUIEditor), typeof(System.Drawing.Design.UITypeEditor))]
#else
    [Editor(typeof(BoolUIEditor), typeof(System.Drawing.Design.UITypeEditor))]
#endif
    [WizardOfOz.Witch.UI.Designer.ControlDataType(typeof(BoolControlDataForDesigner))]
    public class BoolControlData : TypedControlData<Bool>
    {
        public BoolControlData(TypedColumnBase<Bool> column)
            : base(column)
        {
        }

        public BoolControlData(Func<Bool> getValue)
            : base(getValue)
        {
        }

        public static implicit operator BoolControlData(BoolColumn column)
        {
            return new BoolControlData(column);
        }

        internal class BoolUIEditor : WizardOfOz.Witch.UI.Designer.ControlDataUITypeEditor<BoolControlDataForDesigner>
        {
            internal override void SelectAndSendTo(SelectTypeHelper selector)
            {
                selector.SaveMethodAsNewInstanceOf(typeof(BoolControlData), typeof(Bool));
                selector.SaveColumnIfTypeMatches(typeof(BoolColumn));
            }

        }

        internal class BoolControlDataForDesigner : BoolControlData, DesignerControlData
        {
            WizardOfOz.Witch.UI.Designer.DesignerValueHelper _helper;
            public BoolControlDataForDesigner(System.CodeDom.CodeExpression expression)
                : base(delegate { return false; })
            {
                _helper = new WizardOfOz.Witch.UI.Designer.DesignerValueHelper(expression);
            }
            internal override string StringToDisplay()
            {
                return _helper.ToString();
            }

            public override string ToString()
            {
                return _helper.ToString();
            }

            public bool IsNull()
            {
                return _helper.IsNull();
            }

            public void SaveExpressionTo(Action<CodeExpression> saveExpression)
            {
                _helper.SaveExpressionTo(saveExpression);
            }

            public string GetFullPath()
            {
                return _helper.GetFullPath();
            }
        }
    }
}
