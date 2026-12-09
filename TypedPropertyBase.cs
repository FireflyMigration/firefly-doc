using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.Testing;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.Data.Advanced
{
    /// <summary>
    /// The base class of all columns. 
    /// </summary>
    /// <remarks>
    /// Adds to <see cref="ColumnBase"/> the typed behavior according to it's type
    /// </remarks>
    /// <typeparam name="dataType">The type of data, of this col umn</typeparam>
    [Doc.FilterOnColumnDocumentation]
    [DebuggerDisplay("{DebuggerText()}")]
    public abstract class TypedColumnBase<dataType> : ColumnBase, ReferenceForFilter<dataType>, Parameter
    {
        [Obfuscation]
        internal string DebuggerText()
        {

            return Caption + " = " + DebuggerValue();

        }
        [Obfuscation]
        string DebuggerValue()
        {
            if (_CannotBeQueried())
                return "Not added to the columns collection or controller was not executed";
            else
            {
                dataType t = _value;
                if (t != null)
                    return _value.ToString();
                else
                    return "null";
            }
        }

        IColumnStorageSrategy<dataType> _storage;
        class NoStorage : IColumnStorageSrategy<dataType>
        {
            public dataType LoadFrom(IValueLoader loader)
            {
                throw new System.InvalidOperationException("Storage was not set");
            }

            public void SaveTo(dataType value, IValueSaver saver)
            {
                throw new System.InvalidOperationException("Storage was not set");
            }
        }

        internal abstract IColumnStorageSrategy<dataType> _getDefaultStorage();


        public virtual IColumnStorageSrategy<dataType> Storage { get { return (_storage ?? (_storage = _getDefaultStorage())); } set { _storage = value; } }

        internal TypedColumnBase(string name, string format, string caption, dataType defaultValue)
            : base(name, caption)
        {
            Format = format;
            if (defaultValue == null)
                AllowNull = true;
            DefaultValue = defaultValue;
            _originalValue = _value;
            _columnExpression = new NoExpressionColumnExpresion(this);
        }

        internal TypedColumnBase(string name, string format, dataType defaultValue)
            : this(name, format, null, defaultValue)
        {
        }

        internal TypedColumnBase(string name, dataType defaultValue)
            : this(name, null, null, defaultValue)
        {

        }
        /// <summary>
        /// Occurs when the <see cref="Value"/> of this column changes
        /// </summary>
        public new event ValueChangedHandler<dataType> ValueChanged;


        public override string ToString()
        {
            return ToString(null);
        }

        public override string ToString(string format)
        {
            return GetDisplayTextProvider(format, true).ToText(Value);

        }



        class myColumnDataInRow : ColumnDataInRow, IFilterItem, IValue
        {
            TypedColumnBase<dataType> _parent;
            dataType _value;

            public myColumnDataInRow(TypedColumnBase<dataType> parent, dataType value)
            {
                _parent = parent;
                _value = value;
            }
            public override string ToString()
            {
                return _value.ToString();
            }

            public void SaveTo(IValueSaver saver)
            {
                _parent.Storage.SaveTo(_value, saver);
            }

            public void SaveTo(IFilterItemSaver saver)
            {
                _parent.Storage.SaveTo(_value, saver);
            }
            public bool IsAColumn()
            {
                return false;
            }
            public void SetColumnAcordingToYourValue(bool updateUI)
            {
                _parent._value = _value;
                _parent._wasSet = false;
                if (updateUI)
                    _parent.RefreshControl();


            }

            public void IfYouWereUpdatedAddColumnsTo(UpdateHelper helper)
            {
                if (_parent._CannotBeUpdated()) return;
                if (!_parent.AreEqualOrdinal(_parent._getValueForDb(), _value))
                {
                    if (!_parent.DbReadOnly)
                    {
                        helper.AddChangedColumn(_parent);
                    }
                    helper.AddValueToSetToOriginalAfterSave(this);
                }
            }

            public void SaveCurrentValuesAsOriginalValues()
            {
                _value = _parent._value;
            }

            public bool IsEqualTo(ColumnDataInRow value)
            {
                var y = value as myColumnDataInRow;
                if (y == null)
                    return false;
                return Comparer.Equal(y._value, _value);
            }


            public void AddEqualToColumn(ColumnBase column, InternalFilterCollector collector)
            {
                collector.Add(new WizardOfOz.Witch.DataAccess.FiterConditionDelegateBridgeToCondition
                                  (delegate (Filter filter, bool supportWildCard)
                                       {
                                           filter.AddEqual(column, ((TypedColumnBase<dataType>)column)._GetWhereMeaningFullItemFor(_value));
                                       }));
            }

            ColumnFilterValue GetWhereMeaningFullItemFor(dataType to)
            {
                return _parent._GetWhereMeaningFullItemFor(to);
            }

            public int CompareValueTo(ColumnFilterValue to)
            {
                return to.CompareTo(_value) * -1;
            }

            public bool ValueStartsWith(ColumnFilterValue to)
            {
                return _value != null && to.DoesValuesStartsWithYou(_value.ToString());
            }

            public bool IsSubstringLessOrEqualTo(Text value)
            {
                return _parent.IsSubstringLessOrEqualTo(_value, value);
            }

            public void AddInfoTo(RowWasChangedHelper ex, ColumnDataInRow value)
            {
                object otherValue = null;
                var y = value as myColumnDataInRow;
                if (y != null)
                    otherValue = y._value;
                ex.Add(_parent, otherValue, _value, !IsEqualTo(value));
            }
        }

        internal virtual bool IsSubstringLessOrEqualTo(dataType valueToCompareFrom, Text valueToCompareTo)
        {
            return false;
        }

        internal override ColumnDataInRow GetDataInRowFrom(IValueLoader loader)
        {
            return new myColumnDataInRow(this,
                              AdjustSetValue(Storage.LoadFrom(loader), true));
        }

        internal override ColumnDataInRow GetCurrentDataInRow()
        {
            return new myColumnDataInRow(this, _getValueForDb());
        }

        internal override void AddToInsert(Action<ColumnBase> insertBuilder)
        {
            if (!DbReadOnly)
                insertBuilder(this);
        }

        internal override DataType GetCurrentValue()
        {
            return GetValueAsDataType();
        }

        dataType _value, _valueForDitto;
        dataType _originalValue;

        public new virtual dataType Value
        {
            get
            {
                _CheckIfCanBeQueried();
                return GetValuePrivate();
            }
            set
            {
                _CheckIfCanBeUpdated();
                _SetValue(value, false, false, false, true, false, false);
            }
        }

        internal dataType GetValuePrivate()
        {
            _wasQueried.ValueWasQueried();
            return AdjustGetValue(_getInternalValue());
        }
        internal dataType _getInternalValue()
        {
            return _value;
        }

        dataType ReferenceForFilter<dataType>.Value
        {
            get
            {
                _CheckIfCanBeQueried();
                return GetValuePrivate();
            }
        }

        ColumnFilterValue ReferenceForFilter<dataType>.GetColumnValue(TypedColumnBase<dataType> originalColumn)
        {
            return new myColumnFilterValue(this, originalColumn);
        }
        internal override ColumnFilterValue GetYourColumnFilterValue()
        {
            return new myColumnFilterValue(this, this);
        }


        dataType ReferenceForFilter<dataType>.GetValueWithoutCheckAndRecompute()
        {
            return _value;
        }


        internal override DisplayTo GetDisplayData()
        {
            return new MyDisplayTo(Value, this);
        }
        class MyDisplayTo : DisplayTo
        {
            dataType _value;
            TypedColumnBase<dataType> _parent;

            public MyDisplayTo(dataType value, TypedColumnBase<dataType> parent)
            {
                _value = value;
                _parent = parent;
            }

            public void DisplayOn(DataDisplayer display, string usingThisFormat)
            {
                var d = display;
                if (_parent.InternalCleared)
                    d = new myDataDisplayerWrapperForCleared(d);
                _parent.GetDisplayTextProvider(usingThisFormat, true).DisplayOn(d, !_parent.IsNull(_value) ? _value : default(dataType),
                                                                                _parent._taskFlowRunner.IsNewRow() &&
                                                                                _parent._columnExpression.SupportsEmptyValue());
            }
        }
        protected virtual bool IsNull(dataType value)
        {
            return ReferenceEquals(value, null);
        }

        internal override ListValueProvider GetListValue()
        {
            if (InternalCleared)
                return (consumer, multiselect) => consumer(null, true);
            var x = Value;
            if (IsNull(x))
                return (consumer, multiSelect) => consumer(null, false);
            return (consumer, multiselect) => consumer(x, false);
        }

        internal override void AddEqualToValueFilterTo(FilterCollection collection)
        {
            collection.Add(IsEqualTo(Value));
        }

        internal override void SaveDefaultValueTo(IValueSaver saver)
        {
            Storage.SaveTo(DefaultValue, saver);
        }

        internal override bool _valueIsDifferentThenOriginal()
        {
            return !Equals(_value, _originalValue);
        }

        class myDataDisplayerWrapperForCleared : DataDisplayer
        {
            DataDisplayer _wrapped;

            public myDataDisplayerWrapperForCleared(DataDisplayer wrapped)
            {
                _wrapped = wrapped;
            }

            public void SetRight2Left(bool value)
            {
                _wrapped.SetRight2Left(value);
            }

            public void SetDataText(string data, bool autoSkip)
            {
                _wrapped.SetDataText("", autoSkip);
            }

            public void SetNumberText(string data, bool autoSkip, bool emptyValue)
            {
                _wrapped.SetNumberText("", autoSkip, emptyValue);
            }

            public void SetMaskProvider(MaskProvider provider)
            {
                _wrapped.SetMaskProvider(provider);
            }

            public void SetImeMode(ImeMode imeMode)
            {
                _wrapped.SetImeMode(imeMode);
            }
        }

        public override object Parse(string value, string format)
        {
            object result = null;
            GetDisplayTextProvider(format, true).ParseDataAndSendItTo(value, _defaultValue, x => result = x,
                                                                      false, delegate { });
            return result;
        }
        internal virtual bool _useControlFormatOnUserInput() => false;
        internal protected override void ProcessUserInput(string value, string format, bool suppressValueChanged)
        {
            bool gotToSetValue = false;
            var prev = Format;
            try
            {
                if (!string.IsNullOrEmpty(format) && format != Format && _useControlFormatOnUserInput())
                {
                    Format = format;
                }
                GetDisplayTextProvider(format, true).ParseDataAndSendItTo(value, _defaultValue,
                                                                    delegate (dataType data)
                                                                    {
                                                                        gotToSetValue = true;
                                                                        _SetValue(data, false, true, false, true, false, suppressValueChanged);
                                                                        _NotifyChangeToUserControls();

                                                                    }, true, delegate () { throw new InvalidInputException(); });
            }
            catch
            {
                if (gotToSetValue)
                    throw;
                throw new InvalidInputException();
            }
            finally
            {
                if (prev != Format && _useControlFormatOnUserInput())
                    Format = prev;
            }
        }

        class myColumnFilterValue : ColumnFilterValue
        {
            dataType _value;
            WhereMeaningfullItem _where;
            ReferenceForFilter<dataType> _columnToCompareTo;
            TypedColumnBase<dataType> _parent, _actualColumnToCompare;
            bool _wasNull;

            public myColumnFilterValue(TypedColumnBase<dataType> parent, TypedColumnBase<dataType> columnToCompareTo)
            {
                var v = parent.GetValuePrivate();
                _wasNull = ReferenceEquals(v, null);
                _value = columnToCompareTo._CropValue(v, true);
                _columnToCompareTo = columnToCompareTo;
                _actualColumnToCompare = columnToCompareTo;
                _where = parent;
                _parent = parent;
            }

            public int CompareToCurrentValueOfColumn()
            {
                return _actualColumnToCompare.Compare(IsNull() ? default(dataType) : _value, _columnToCompareTo.GetValueWithoutCheckAndRecompute());
            }

            public bool IsEqualToCurrentValueOfColumn(bool ignoreCase)
            {
                if (IsNull())
                    return ReferenceEquals(_columnToCompareTo.GetValueWithoutCheckAndRecompute(), null);
                if (ignoreCase)
                {
                    var textValue = _value as Text;
                    if (textValue != null)
                        return textValue.Equals(_columnToCompareTo.GetValueWithoutCheckAndRecompute(), StringComparison.InvariantCultureIgnoreCase);
                }
                return _actualColumnToCompare.DbAreEqual(_value, _columnToCompareTo.GetValueWithoutCheckAndRecompute());
            }

            public bool CompareIfCurrentValueStartsWithYourValue(bool ignoreCase)
            {
                return ignoreCase ? _actualColumnToCompare._StartsWithIgnoreCase(_value.ToString(), _columnToCompareTo.GetValueWithoutCheckAndRecompute().ToString().Trim()) :
                    _value.ToString().StartsWith(_columnToCompareTo.GetValueWithoutCheckAndRecompute().ToString().Trim(), StringComparison.CurrentCulture);
            }

            public int CompareTo(object value)
            {
                return _actualColumnToCompare.CompareValueFromDbWithFilterValue(_value, (dataType)value);

            }

            public int CompareTo(ColumnFilterValue value)
            {
                return value.CompareTo(_value) * -1;
            }

            public bool DoesValuesStartsWithYou(string s)
            {
                return s.StartsWith(_value.ToString().TrimEnd(' '));
            }

            public void FixYourValue()
            {

            }

            public bool IsNull()
            {
                return _wasNull;
            }

            public void Visit(ColumnFilterValueVisitor visitor)
            {

            }

            public void IfYouBelongTo(Entity referenceEntity, Action<ColumnBase, ColumnFilterValue> call)
            {
                if (_parent.Entity == referenceEntity)
                    call(_parent, null);
            }

            public ColumnBase SendIdentifierTo(IdentifierProvider provider)
            {
                return _where.SendIdentifierTo(provider);
            }

            public void SaveYourValueToDb(IValueSaver handler)
            {
                _parent.Storage.SaveTo(_value, handler);

            }
        }

        protected virtual bool DbAreEqual(dataType a, dataType b)
        {
            if (ReferenceEquals(a, null))
                return ReferenceEquals(b, null);
            if (ReferenceEquals(b, null))
                return false;
            return a.Equals(b);
        }
        protected virtual bool AreEqualOrdinal(dataType a, dataType b)
        {
            if (ReferenceEquals(a, null))
                return ReferenceEquals(b, null);
            if (ReferenceEquals(b, null))
                return false;
            return a.Equals(b);
        }



        protected virtual int Compare(dataType a, dataType b)
        {
            return Comparer.Compare(a, b);
        }
        protected virtual int CompareValueFromDbWithFilterValue(dataType valueFromDb, dataType filterValue)
        {
            return Compare(valueFromDb, filterValue);
        }
        internal int TestCompare(dataType a, dataType b)
        {
            return Compare(a, b);
        }
        internal int TestCompareValueFromDbWithFilterValue(dataType a, dataType b)
        {
            return CompareValueFromDbWithFilterValue(a, b);
        }

        public virtual new dataType OriginalValue
        {
            get
            {
                _wasQueried.ValueWasQueried();
                return AdjustGetValue(_originalValue);
            }
        }




        public override void SaveYourValueToDb(IValueSaver handler)
        {
            Storage.SaveTo(_value, handler);
        }


        public override object GetValueFromDB(IValueLoader loader)
        {
            return Storage.LoadFrom(loader);
        }


        public override IValue LoadFrom(IValueLoader loader)
        {

            return new myColumnDataInRow(this, _CropValue(Storage.LoadFrom(loader), true));
        }

        internal override void SetYourValueToTheBindValueExpression()
        {
            _columnExpression.SetTheColumnAcordingToYou(new DummyRecomputeManager(), DummyContextInstance.Instance, new DummyRecomputeItem());
        }



        class DummyRecomputeItem : RecomputeItem
        {
            public void AddStateTo(StateCollector stateCollector)
            {
                throw new NotImplementedException();
            }

            public void DoCompute(bool isNewRow, bool updateOriginalValues, ContextUser contextUser)
            {
            }

            public void ExtractRecumputePathButDoNotDoCompute(bool inNoRowsState, ContextUser contextUser)
            {
            }

            public void ReComputeBecause(RecomputeItem itemChanged, ContextUser contextUser)
            {
            }

            public void SetOriginalValue(bool useDefaultValue, bool startOfRow)
            {
            }
            public void RestoreToStartOfRow()
            {
            }

            public bool AreYou(ColumnBase column)
            {
                throw new NotImplementedException();
            }

            public void ReevaulateControlExpressions(ContextUser contextUser)
            {
            }

            public ReomputeItemChangedChecker GetState()
            {
                return new DummyReomputeItemChangedChecker();
            }

            public RecomputeInfo Info { get; set; }
            public void AddToQueryRecomputePathArray(Action<ColumnBase> add)
            {

            }

            public bool AreYouFrom(IdentifierProvider identifier)
            {
                return false;
            }

            public void ComputeControlExpressionsForNonCurrentRow(ContextUser contextUser)
            {
            }

            public void RecomputeAfterValueChangedEvents(ContextInstance ctx)
            {
            }
        }




        /// <summary>
        /// Returns true if the current <see cref="Value"/> is null.
        /// </summary>
        /// <returns></returns>
        internal bool IsNull()
        {
            return _value == null;
        }
        internal string _formatString = null;
        //TODO:להתייחס למה קורה כשלא מגדירים פורמט
        public override string Format
        {
            get
            {
                return _formatString;
            }
            set
            {
                var x = _formatString;
                _formatString = value;
                OnFormatChanged(value);
                if (x == null && value != null)
                    RefreshControl();


            }
        }
        protected virtual void OnFormatChanged(string value)
        {
        }

        void Parameter.UpdateWithReturnValue(object basedOn)
        {
            if (((Parameter)this).DisableFormat())
            {
                var x = Format;
                Format = null;
                try
                {
                    ((ColumnBase)this).SetYourValue(basedOn);
                }
                finally
                {
                    Format = x;
                }
            }
            else
                ((ColumnBase)this).SetYourValue(basedOn);
        }

        bool Parameter.DisableFormat()
        {
            return _disableFormatOnParameters();
        }

        internal virtual bool _disableFormatOnParameters()
        {
            return false;
        }

        object Parameter.GetValue()
        {
            return Value;
        }

        bool _valueWasSet = false;
        class valueChangePreviousValue
        {
            public dataType Value;
        }
        valueChangePreviousValue _supressedValueChangeValue;

        internal virtual void _SetValue(dataType val, bool dueToDefaultValueChange, bool dueToUserChange, bool dueToCompute, bool markRowAsChanged, bool becauseOfBindValue, bool suppressValueChanged)
        {
            _cleared = false;
            dataType originalValue = _value;
            if (!dueToDefaultValueChange)
            {
                _valueWasSet = true;
                _wasSet = true;
            }

            _value = AdjustSetValue(val, false);
            if (suppressValueChanged && _supressedValueChangeValue == null)
            {
                _supressedValueChangeValue = new valueChangePreviousValue { Value = originalValue };
            }
            else if (_supressedValueChangeValue != null && !suppressValueChanged)
            {
                originalValue = _supressedValueChangeValue.Value;
                _supressedValueChangeValue = null;
            }
            if (dueToDefaultValueChange || dueToCompute || suppressValueChanged)
                return;

            if (dueToUserChange)
                _taskFlowRunner.UserChangedValueReevaluateExpand();
            base._NotifyValueWasSetToObservers(markRowAsChanged,
                _createValueChangedHandler(dueToUserChange, originalValue), becauseOfBindValue);

            TriggerValueChange();
        }

        class myColumnValueChangedDummy : ValueChangedHandler
        {
            public static myColumnValueChangedDummy Instance = new myColumnValueChangedDummy();
            public bool HasAny { get; private set; }
            public void ExecuteValueChangedEvent(ContextUser contextUser)
            {

            }
        }
        internal override ValueChangedHandler _createValueChangedHandler()
        {
            return _createValueChangedHandler(false, _originalValue);
        }

        internal override ReomputeItemChangedChecker GetStateChangedChecker()
        {
            return new myReomputeItemChangedChecker(this, _value);
        }

        internal override IValue GetCurrentDbValue()
        {
            return new myIValue(Storage, _getValueForDb());
        }

        internal override bool _hasValueChangeEvent()
        {
            return ValueChanged != null;
        }



        class myIValue : IValue
        {
            IColumnStorageSrategy<dataType> _storage;
            dataType _value;

            public myIValue(IColumnStorageSrategy<dataType> storage, dataType value)
            {
                _storage = storage;
                _value = value;
            }

            public void SaveTo(IValueSaver saver)
            {
                _storage.SaveTo(_value, saver);
            }
        }

        class myReomputeItemChangedChecker : ReomputeItemChangedChecker
        {
            ColumnBase _parent;
            object _value;
            public myReomputeItemChangedChecker(ColumnBase parent, object value)
            {
                _parent = parent;
                _value = value;
            }

            public bool HasChanged()
            {
                return !Comparer.Equal(_parent.Value, _value);
            }
        }

        ValueChangedHandler _createValueChangedHandler(bool dueToUserChange, dataType originalValue)
        {
            return ValueChanged != null ? (ValueChangedHandler)new ColumnValueChanged(ValueChanged != null, this, dueToUserChange, originalValue) : myColumnValueChangedDummy.Instance;
        }

        class ColumnValueChanged : ValueChangedHandler
        {
            bool _hasAny;

            TypedColumnBase<dataType> _parent;
            bool _dueToUserChange;
            dataType _originalValue;

            public ColumnValueChanged(bool hasAny, TypedColumnBase<dataType> parent, bool dueToUserChange, dataType originalValue)
            {
                _hasAny = hasAny;
                _parent = parent;
                _dueToUserChange = dueToUserChange;
                _originalValue = originalValue;
            }

            public bool HasAny
            {
                get { return _hasAny; }
            }

            public void ExecuteValueChangedEvent(ContextUser contextUser)
            {
                if (_hasAny)
                    _parent.ValueChanged(new ValueChangedEventArgs<dataType>(_dueToUserChange, _originalValue));
            }
        }
        protected virtual dataType AdjustGetValue(dataType value)
        {
            return value;
        }

        protected virtual dataType AdjustSetValue(dataType value, bool fromDB)
        {
            if (ReferenceEquals(value, null))
            {
                if (IsNullable())
                {
                    return default(dataType);
                }
                else
                {
                    value = _defaultValue;
                }
            }
            return _CropValue(value, fromDB);
        }

        internal virtual dataType _CropValue(dataType value, bool fromDB)
        {
            return value;
        }
        bool _allowNull = false;
        /// <summary>
        /// Gets or sets whether this column allows null values in it's <see cref="Value"/> property
        /// </summary>
        public override bool AllowNull
        {
            set
            {
                _allowNull = value;
                if (!value && _defaultValue == null)
                    DefaultValue = GetDefaultValueInsteadOfNullWhenNoNullIsAllowed();
            }
            get
            {
                return _allowNull;
            }
        }

        internal override bool IsNullable()
        {
            return _allowNull;
        }

        internal override void Ditto()
        {
            _SetValue(_valueForDitto, false, true, false, true, false, false);
            _NotifyChangeToUserControls();
        }

        internal override void StoreValueForDitto()
        {
            _valueForDitto = Value;
        }

        internal override void ClearValueForDitto()
        {
            _valueForDitto = DefaultValue;
        }



        internal abstract dataType GetDefaultValueInsteadOfNullWhenNoNullIsAllowed();

        internal override object _GetCurrentUnTypedValue()
        {
            return Value;
        }
        internal override void SetValue(object value)
        {
            Value = Cast(value);
        }

        internal override object _GetPreviousUnTypedValue()
        {
            return OriginalValue;
        }
        internal override void SetOriginalValue(bool useDefaultValue, bool startOfRow)
        {
            _originalValue = useDefaultValue ? _defaultValue : _value;
            if (startOfRow)
                _startOfRow = _originalValue;

        }
        dataType _startOfRow;

        internal override void RestoreToStartOfRow()
        {
            _value = _startOfRow;
        }
        internal sealed override WhereMeaningfullItem GetWhereMeaningfullItem()
        {
            return this;
        }



        internal override void SetYourValue(object basedOn)
        {
            _SetValue(Cast(basedOn), false, false, false, true, false, false);
        }
        internal override void UserChangedValueTo(object newValue)
        {
            _SetValue(Cast(newValue), false, true, false, true, false, false);
            _NotifyChangeToUserControls();
        }

        protected internal abstract dataType Cast(object value);

        public override void ResetToDefaultValue()
        {

            _value = _defaultValue;
            _originalValue = _value;
        }

        internal dataType _defaultValue;

        public virtual dataType DefaultValue
        {
            set
            {
                if (value == null && !IsNullable())
                    value = GetDefaultValueInsteadOfNullWhenNoNullIsAllowed();
                _defaultValue = AdjustSetValue(value, false);
                if (!_valueWasSet) _SetValue(_defaultValue, true, false, false, true, false, false);
                if (!_valueWasSet)
                    _originalValue = _defaultValue;
            }
            get { return _defaultValue; }
        }

        internal dataType _getValueForDb()
        {
            if (ReferenceEquals(_value, null) && !IsNullable())
                return GetDefaultValueInsteadOfNullWhenNoNullIsAllowed();
            return _value;
        }

        internal virtual ColumnFilterValue _getMyColumnWhereMeaningfillItem(ColumnFilterValue c, ReferenceForFilter<dataType> to, TypedColumnBase<dataType> parent)
        {
            return new myColumnWhereMeaningfullItem(c, to, this);
        }

        internal ColumnFilterValue _GetWhereMeaningFullItemFor(ReferenceForFilter<dataType> to, bool isTo, bool supportWildCard)
        {
            if (to == null) return new myValueWhereMeaningFullItem(this, default(dataType), true);
            ColumnFilterValue result = to.GetColumnValue(this);
            if (result != null)
                return _getMyColumnWhereMeaningfillItem(result, to, this);
            dataType val = AdjustGetValue(to.Value);
            if (val == null)
                if (AllowNull)
                    return new myValueWhereMeaningFullItem(this, default(dataType), true);
                else
                    return new myValueWhereMeaningFullItem(this, AdjustGetValue(default(dataType)), true);



            val = _CropValue(val, true);
            return _CreateValueFilterValue(val, supportWildCard);
        }
        internal virtual ColumnFilterValue _CreateValueFilterValue(dataType value, bool supportWildCard)
        {
            return new myValueWhereMeaningFullItem(this, value, ReferenceEquals(value, null));
        }








        class myColumnWhereMeaningfullItem : ColumnFilterValue
        {
            ColumnFilterValue _original;
            IFunc<dataType> _value;
            TypedColumnBase<dataType> _parent;
            bool _wasNull;

            public myColumnWhereMeaningfullItem(ColumnFilterValue original, ReferenceForFilter<dataType> to, TypedColumnBase<dataType> parent)
            {
                _original = original;
                _value = new GetValue(this, to);
                _parent = parent;
            }
            class GetValue : IFunc<dataType>
            {
                myColumnWhereMeaningfullItem _parent;
                ReferenceForFilter<dataType> _to;

                public GetValue(myColumnWhereMeaningfullItem parent, ReferenceForFilter<dataType> to)
                {
                    _parent = parent;
                    _to = to;
                }

                public dataType Get()
                {
                    var v = _to.Value;
                    _parent._wasNull = ReferenceEquals(v, null);

                    var x = _parent._parent._CropValue(v, true);
                    _parent._value = new IFuncConstant<dataType>(x);
                    return x;
                }
            }


            public int CompareToCurrentValueOfColumn()
            {
                return _original.CompareToCurrentValueOfColumn();
            }

            public bool IsEqualToCurrentValueOfColumn(bool ignoreCase)
            {
                return _original.IsEqualToCurrentValueOfColumn(ignoreCase);
            }

            public bool CompareIfCurrentValueStartsWithYourValue(bool ignoreCase)
            {
                return _original.CompareIfCurrentValueStartsWithYourValue(ignoreCase);
            }

            public int CompareTo(object value)
            {
                return _original.CompareTo(value);
            }

            public int CompareTo(ColumnFilterValue value)
            {
                return _original.CompareTo(value);
            }

            public bool DoesValuesStartsWithYou(string s)
            {
                return Text.TextComparer.StartsWith(s, _value.Get().ToString().TrimEnd(' '));
            }

            public void FixYourValue()
            {
                _value.Get();
            }

            public bool IsNull()
            {
                _value.Get();
                return _wasNull;
            }

            public void Visit(ColumnFilterValueVisitor visitor)
            {

            }

            public void IfYouBelongTo(Entity referenceEntity, Action<ColumnBase, ColumnFilterValue> call)
            {
                _original.IfYouBelongTo(referenceEntity, (a, b) => call(a, ((ReferenceForFilter<dataType>)_parent).GetColumnValue(_parent)));
            }

            public ColumnBase SendIdentifierTo(IdentifierProvider provider)
            {
                return _original.SendIdentifierTo(provider);
            }

            public void SaveYourValueToDb(IValueSaver handler)
            {
                _parent.Storage.SaveTo(_value.Get(), handler);

            }
        }
        internal ColumnFilterValue _GetWhereMeaningFullItemFor(dataType to)
        {
            return new myValueWhereMeaningFullItem(this, to, ReferenceEquals(to, null));
        }
        internal class myValueWhereMeaningFullItem : ColumnFilterValue
        {
            TypedColumnBase<dataType> _parent;
            dataType _value;
            bool _wasNull;
            public myValueWhereMeaningFullItem(TypedColumnBase<dataType> parent, dataType value, bool wasNull)
            {
                _parent = parent;
                _wasNull = wasNull;
                _value = value;

            }
            public ColumnBase SendIdentifierTo(IdentifierProvider provider)
            {
                return null;
            }
            public void SaveYourValueToDb(IValueSaver handler)
            {
                _parent.Storage.SaveTo(_value, handler);
            }

            public int CompareToCurrentValueOfColumn()
            {
                return _parent.CompareValueFromDbWithFilterValue(_value, _parent._value);
            }

            public bool IsEqualToCurrentValueOfColumn(bool ignoreCase)
            {
                _parent._wasQueried.ValueWasQueried();
                if (IsNull())
                    return ReferenceEquals(null, _parent._value);
                if (ignoreCase)
                {
                    var textValue = _value as Text;
                    if (textValue != null)
                        return textValue.Equals(_parent._value, StringComparison.InvariantCultureIgnoreCase);
                }
                return _parent.DbAreEqual(_value, _parent._value);
            }

            public bool CompareIfCurrentValueStartsWithYourValue(bool ignoreCase)
            {
                if (_parent._value == null || _value == null) return false;
                var toValue = _value.ToString();
                var value = _parent._value.ToString();
                if (ignoreCase)
                    return _parent._StartsWithIgnoreCase(value, toValue);
                if (value.Length < toValue.Length)
                    return false;
                return _parent.DbValueStartsWithFilterValue(value, toValue);
            }

            public int CompareTo(object value)
            {
                return _parent.CompareValueFromDbWithFilterValue(_value, value is dataType ? (dataType)value : default(dataType));
            }

            public int CompareTo(ColumnFilterValue value)
            {
                return value.CompareTo(_value) * -1;
            }

            public bool DoesValuesStartsWithYou(string s)
            {
                return _parent.DbValueStartsWithFilterValue(s, _value.ToString());

            }

            public void FixYourValue()
            {

            }

            public bool IsNull()
            {
                return _wasNull;
            }

            public void Visit(ColumnFilterValueVisitor visitor)
            {

            }

            public void IfYouBelongTo(Entity referenceEntity, Action<ColumnBase, ColumnFilterValue> call)
            {

            }
        }

        protected virtual bool DbValueStartsWithFilterValue(string dbValue, string startsWithFilterValue)
        {
            return Text.TextComparer.StartsWith(dbValue, startsWithFilterValue);
        }

        internal virtual bool _StartsWithIgnoreCase(string value, string startsWith)
        {
            return value.StartsWith(startsWith, StringComparison.CurrentCultureIgnoreCase);
        }


        public FilterBase IsEqualTo(Func<dataType> to)
        {
            return _IsEqualTo(_TranslateExpression(to));
        }
        class _IsEqualToFilterBase : FilterBase, FilterCondition
        {
            TypedColumnBase<dataType> _parent;
            ReferenceForFilter<dataType> _to;

            public _IsEqualToFilterBase(TypedColumnBase<dataType> parent, ReferenceForFilter<dataType> to)
            {
                _parent = parent;
                _to = to;
            }
            public bool IsEmpty { get { return false; } }
            internal override FilterCondition GetFilterCondition()
            {
                return this;
            }

            public void ApplyTo(Filter filter, bool supportWildCard)
            {
                ColumnFilterValue item = _parent._GetWhereMeaningFullItemFor(_to, false, supportWildCard);
                if (item != null)
                    _parent._implementIsEqualTo(item, filter, supportWildCard);
            }
        }
        internal FilterBase _IsEqualTo(ReferenceForFilter<dataType> to)
        {
            return new _IsEqualToFilterBase(this, to);
        }
        class _IsGreaterOrEqualToFilterBase : FilterBase, FilterCondition
        {
            TypedColumnBase<dataType> _parent;
            ReferenceForFilter<dataType> _to;
            public bool IsEmpty { get { return false; } }
            public _IsGreaterOrEqualToFilterBase(TypedColumnBase<dataType> parent, ReferenceForFilter<dataType> to)
            {
                _parent = parent;
                _to = to;
            }

            internal override FilterCondition GetFilterCondition()
            {
                return this;
            }

            public void ApplyTo(Filter filter, bool supportWildCard)
            {
                ColumnFilterValue item = _parent._GetWhereMeaningFullItemFor(_to, false, supportWildCard);
                if (item != null)
                    _parent._implementIsGreaterOrEqualTo(item, filter, supportWildCard);
            }
        }
        internal FilterBase _IsGreaterOrEqualTo(ReferenceForFilter<dataType> to)
        {
            return new _IsGreaterOrEqualToFilterBase(this, to);
        }

        internal virtual void _implementIsEqualTo(ColumnFilterValue item, Filter f, bool supportWildCard)
        {
            f.AddEqual(this, item);
        }
        internal virtual void _implementIsGreaterOrEqualTo(ColumnFilterValue item, Filter f, bool supportWildCard)
        {
            f.AddGreaterOrEqual(this, item);
        }

        public FilterBase IsBetween(Func<dataType> from, Func<dataType> to)
        {
            return _IsBetween(_TranslateExpression(from), _TranslateExpression(to));
        }
        internal ReferenceForFilter<dataType> _TranslateExpression(Func<dataType> exp)
        {
            return new ExpressionClass<dataType>(exp);
        }
        internal class ExpressionClass<BaseType> : ReferenceForFilter<BaseType>
        {
            public ExpressionClass(Func<BaseType> expression)
            {
                _del = expression;
            }
            readonly Func<BaseType> _del;

            public BaseType Value
            {
                get
                {
                    return _del();
                }
            }
            ColumnFilterValue ReferenceForFilter<BaseType>.GetColumnValue(TypedColumnBase<BaseType> originalColumn)
            {
                return null;
            }

            public bool CanYouBeQueried()
            {
                return true;
            }

            public BaseType GetValueWithoutCheckAndRecompute()
            {
                return Value;
            }
        }


        internal FilterBase _IsBetween(ReferenceForFilter<dataType> from, ReferenceForFilter<dataType> to)
        {
            return new WizardOfOz.Witch.DataAccess.FiterConditionDelegateBridgeToCondition(
                delegate (WizardOfOz.Witch.DataAccess.Filter f, bool supportWildCard)
                {
                    bool fromHasValue, toHasValue;
                    ColumnFilterValue fromValue, toValue;
                    fromHasValue = (fromValue = _GetWhereMeaningFullItemFor(from, false, supportWildCard)) != null;
                    toHasValue = (toValue = _GetWhereMeaningFullItemFor(to, true, supportWildCard)) != null;

                    if (!fromHasValue && !toHasValue)
                        return;
                    if (fromHasValue && toHasValue)

                        _implementBetweenValues(fromValue, toValue, f, supportWildCard);
                    if (fromHasValue && !toHasValue)
                        f.AddGreaterOrEqual(this, fromValue);
                    if (!fromHasValue)
                        _implementIsLessOrEqualTo(toValue, f, supportWildCard);
                });
        }

        internal virtual void _implementBetweenValues(ColumnFilterValue fromValue, ColumnFilterValue toValue, Filter f, bool supportWildCard)
        {
            if (fromValue.CompareTo(toValue) == 0)
                _implementIsEqualTo(fromValue, f, supportWildCard);
            else
                f.AddBetweenCondition(this, fromValue, toValue);
        }


        public FilterBase IsGreaterOrEqualTo(Func<dataType> to)
        {
            return _IsGreaterOrEqualTo(_TranslateExpression(to));
        }

        public FilterBase IsDifferentFrom(Func<dataType> from)
        {
            return _IsDifferentFrom(_TranslateExpression(from));
        }
        internal FilterBase _IsDifferentFrom(ReferenceForFilter<dataType> to)
        {
            return new WizardOfOz.Witch.DataAccess.FiterConditionDelegateBridgeToCondition(
                delegate (WizardOfOz.Witch.DataAccess.Filter f, bool supportWildCard)
                {
                    ColumnFilterValue item = _GetWhereMeaningFullItemFor(to, false, supportWildCard);
                    if (item != null)
                        f.AddDifferent(this, item);
                });
        }
        public FilterBase IsEqualTo(TypedColumnBase<dataType> to)
        {
            return _IsEqualTo(to);
        }
        public FilterBase IsBetween(Func<dataType> from, TypedColumnBase<dataType> to)
        {
            return _IsBetween(_TranslateExpression(from), to);
        }
        public FilterBase IsBetween(TypedColumnBase<dataType> from, Func<dataType> to)
        {
            return _IsBetween(from, _TranslateExpression(to));
        }
        public FilterBase IsBetween(dataType from, TypedColumnBase<dataType> to)
        {
            return _IsBetween(new dataTypeBridgeToReferenceForFilter(from), to);
        }
        public FilterBase IsBetween(TypedColumnBase<dataType> from, dataType to)
        {
            return _IsBetween(from, new dataTypeBridgeToReferenceForFilter(to));
        }
        public FilterBase IsBetween(TypedColumnBase<dataType> from, TypedColumnBase<dataType> to)
        {
            return _IsBetween(from, to);
        }
        public FilterBase IsGreaterOrEqualTo(TypedColumnBase<dataType> to)
        {
            return _IsGreaterOrEqualTo(to);
        }
        public FilterBase IsLessOrEqualTo(TypedColumnBase<dataType> to)
        {
            return _IsLessOrEqualTo(to);
        }
        public FilterBase IsGreaterThan(TypedColumnBase<dataType> to)
        {
            return _IsGreaterThan(to);
        }
        public FilterBase IsLessThan(TypedColumnBase<dataType> to)
        {
            return _IsLessThan(to);
        }
        public FilterBase IsEqualTo(dataType to)
        {
            return _IsEqualTo(new dataTypeBridgeToReferenceForFilter(to));
        }
        public FilterBase IsDifferentFrom(dataType to)
        {
            return _IsDifferentFrom(new dataTypeBridgeToReferenceForFilter(to));
        }
        public FilterBase IsDifferentFrom(TypedColumnBase<dataType> to)
        {
            return _IsDifferentFrom(to);
        }
        class dataTypeBridgeToReferenceForFilter : ReferenceForFilter<dataType>
        {
            dataType _value;

            public dataTypeBridgeToReferenceForFilter(dataType value)
            {
                _value = value;
            }

            public dataType Value
            {
                get { return _value; }
            }

            public ColumnFilterValue GetColumnValue(TypedColumnBase<dataType> originalColumn)
            {
                return null;
            }

            public bool CanYouBeQueried()
            {
                return true;
            }

            public dataType GetValueWithoutCheckAndRecompute()
            {
                return Value;
            }
        }
        public FilterBase IsBetween(Func<dataType> from, dataType to)
        {
            return _IsBetween(_TranslateExpression(from), new dataTypeBridgeToReferenceForFilter(to));
        }
        public FilterBase IsBetween(dataType from, Func<dataType> to)
        {
            return _IsBetween(new dataTypeBridgeToReferenceForFilter(from), _TranslateExpression(to));
        }
        public FilterBase IsBetween(dataType from, dataType to)
        {
            return _IsBetween(new dataTypeBridgeToReferenceForFilter(from), new dataTypeBridgeToReferenceForFilter(to));
        }
        public FilterBase IsGreaterOrEqualTo(dataType to)
        {
            return _IsGreaterOrEqualTo(new dataTypeBridgeToReferenceForFilter(to));
        }
        public FilterBase IsLessOrEqualTo(dataType to)
        {
            return _IsLessOrEqualTo(new dataTypeBridgeToReferenceForFilter(to));
        }
        public FilterBase IsGreaterThan(dataType to)
        {
            return _IsGreaterThan(new dataTypeBridgeToReferenceForFilter(to));
        }
        public FilterBase IsLessThan(dataType to)
        {
            return _IsLessThan(new dataTypeBridgeToReferenceForFilter(to));
        }

        public FilterBase IsLessOrEqualTo(Func<dataType> to)
        {
            return _IsLessOrEqualTo(_TranslateExpression(to));
        }

        internal FilterBase _IsLessOrEqualTo(ReferenceForFilter<dataType> to)
        {
            return new WizardOfOz.Witch.DataAccess.FiterConditionDelegateBridgeToCondition(
                delegate (WizardOfOz.Witch.DataAccess.Filter f, bool supportWildCard)
                {
                    ColumnFilterValue item = _GetWhereMeaningFullItemFor(to, true, supportWildCard);
                    if (item != null)
                        _implementIsLessOrEqualTo(item, f, supportWildCard);
                });
        }

        internal virtual void _implementIsLessOrEqualTo(ColumnFilterValue item, Filter f, bool supportWildCard)
        {
            f.AddLessOrEqual(this, item);
        }

        public FilterBase IsGreaterThan(Func<dataType> to)
        {
            return _IsGreaterThan(_TranslateExpression(to));
        }
        internal FilterBase _IsGreaterThan(ReferenceForFilter<dataType> to)
        {
            return new WizardOfOz.Witch.DataAccess.FiterConditionDelegateBridgeToCondition(
                delegate (WizardOfOz.Witch.DataAccess.Filter f, bool supportWildCard)
                {
                    ColumnFilterValue item = _GetWhereMeaningFullItemFor(to, false, supportWildCard);
                    if (item != null)
                        f.AddGreaterThan(this, item);
                });
        }

        public FilterBase IsLessThan(Func<dataType> to)
        {
            return _IsLessThan(_TranslateExpression(to));
        }
        internal FilterBase _IsLessThan(ReferenceForFilter<dataType> to)
        {
            return new WizardOfOz.Witch.DataAccess.FiterConditionDelegateBridgeToCondition(
                delegate (WizardOfOz.Witch.DataAccess.Filter f, bool supportWildCard)
                {
                    ColumnFilterValue item = _GetWhereMeaningFullItemFor(to, true, supportWildCard);
                    if (item != null)
                        f.AddLessThan(this, item);
                });
        }
        internal override void AddStateTo(StateCollector collector)
        {
            collector.Add(new ColumnFullState(this));
        }
        class ColumnFullState : SavedState
        {
            TypedColumnBase<dataType> _parent;
            dataType _value;
            dataType _originalValue;

            public ColumnFullState(TypedColumnBase<dataType> parent)
            {
                _parent = parent;
                _value = _parent._value;
                _originalValue = _parent._originalValue;
            }

            public void Restore()
            {
                _parent._value = _value;
                _parent._originalValue = _originalValue;
            }

            public void RestoreWithoutLocalColumns()
            {
                if (_parent.Entity == null)
                    _parent._originalValue = _parent._value;
                else
                    Restore();
            }
        }



        internal override string GetFormat(int type)
        {
            if (type == 1)
                Error.NotYetImplemented("didnt implement  getting the picture of the control");
            return _formatString;
        }




        internal abstract DisplayTextProvider<dataType> _CreateDisplayTextProvider(string format, string range, string nullDisplayText);

        string _lastFormat;
        bool _lastUseInputRange;

        DisplayTextProvider<dataType> _prevDisplayTextProvider;
        internal DisplayTextProvider<dataType> GetDisplayTextProvider(string format, bool useInputRange)
        {
            if (string.IsNullOrEmpty(format))
                format = _formatString;
            if (format != null && format.Length == 1 && format[0] == TextFormat.CharToIndicateTrim)
                format = _formatString + format;
            if (_prevDisplayTextProvider == null || !(_lastFormat == format && _lastUseInputRange == useInputRange))
            {
                _prevDisplayTextProvider = _CreateDisplayTextProvider(format, useInputRange ? _range : string.Empty, _nullDisplayText ?? string.Empty);
                _lastFormat = format;
                _lastUseInputRange = useInputRange;
            }
            return _prevDisplayTextProvider;


        }


        internal virtual bool _UseInputRangeOnIncrementalSearch()
        {
            return true;
        }

        internal override void BrowseAcordingTo(string browseText, string format, Browse1 browse, Action success)
        {
            try
            {
                GetDisplayTextProvider(format, _UseInputRangeOnIncrementalSearch()).ParseDataAndSendItTo(browseText, _defaultValue,
                    delegate (dataType data)
                    {
                        Func<bool> valueFits =
                            () => _value != null && Text.TextComparer.StartsWith(_value.ToString(), data.ToString());
                        browse(() => new WizardOfOz.Witch.DataAccess.FiterConditionDelegateBridgeToCondition(
                            delegate (Filter filter, bool supportWildCard)
                            {
                                filter.AddStartsWith(this, _GetWhereMeaningFullItemFor(data));
                            }), this, () => !ForceIncrementalSearchWhenCurrentValueMeetsCriteria() && valueFits());
                        if (valueFits())
                            success();
                    }, false, delegate { });


            }
            catch (Exception)
            {
            }
        }

        protected virtual bool ForceIncrementalSearchWhenCurrentValueMeetsCriteria()
        {
            return false;
        }

        internal override FilterBase GetEqualToFilter(object value)
        {
            return IsEqualTo(Cast(value));
        }

        internal override object GetDefaultValue()
        {
            return DefaultValue;
        }



        myInternalExpression _columnExpression;
        class NoExpressionColumnExpresion : myInternalExpression
        {
            TypedColumnBase<dataType> _parent;
            public NoExpressionColumnExpresion(TypedColumnBase<dataType> parent)
            {
                _parent = parent;
            }

            public void ExtractRecomputePathButDoNotRecompute(RecomputeManager callMeToMonitorRecompute, ContextUser contextUser, RecomputeItem identifier)
            {

                _parent._wasSet = false;
            }

            public void SetTheColumnAcordingToYou(IRecomputeManager callMeToMonitorRecompute, ContextUser contextUser, RecomputeItem identifier)
            {
                _parent._wasSet = false;
            }

            public void SetTheColumnAcordingToYouInRecompute(RecomputeManager callMeToMonitorRecompute, ContextUser contextUser, RecomputeItem identifier)
            {
                _parent._wasSet = false;
            }

            public bool SupportsEmptyValue()
            {
                return true;
            }
        }
        interface myInternalExpression
        {
            void ExtractRecomputePathButDoNotRecompute(RecomputeManager callMeToMonitorRecompute, ContextUser contextUser, RecomputeItem identifier);
            void SetTheColumnAcordingToYou(IRecomputeManager callMeToMonitorRecompute, ContextUser contextUser, RecomputeItem identifier);
            void SetTheColumnAcordingToYouInRecompute(RecomputeManager callMeToMonitorRecompute, ContextUser contextUser, RecomputeItem identifier);
            bool SupportsEmptyValue();
        }
        bool _expressionWasUsed = false;

        /// <summary>
        /// Binds the value of this column to the specified expression
        /// </summary>
        /// <remarks>
        /// The expression specified will determine the column's value in one of the following scenarios:
        /// <list type="bullet">
        /// <item>The column is bound to an entity, and a new row is created</item>
        /// <item>The column is NOT bound to an entity, and a row is entered</item>
        /// <item>One of the expression's elements change, acording to the reevaluation engine. For more information see <see cref="UIController.Columns"/></item>
        /// </list>
        /// </remarks>
        /// <MYEXAMPLE code="ColumnsCollection"></MYEXAMPLE>
        /// <param name="expression"></param>
        public TypedColumnBase<dataType> BindValue(Func<dataType> expression)
        {
            if (_inActiveTask())
                throw new NotSupportedException("A bind expression cannot be set after the task was executed");
            _columnExpression = new MyAutomaticColumnExpression(expression, this);
            return this;
        }


        public TypedColumnBase<dataType> BindValue(TypedColumnBase<dataType> column)
        {
            BindValue(() => column.Value);//this can be improved dramatically for performance
            return this;
        }

        /// <summary>
        /// Sets an expression that will be used for the value of this column
        /// </summary>
        /// <remarks>
        /// The expression specified will determine the column's value in one of the following scenarios:
        /// The expression specified will determine the column's value in one of the following scenarios:
        /// <list type="bullet">
        /// <item>The column is bound to an entity, and a new row is created</item>
        /// <item>The column is NOT bound to an entity, and a row is entered</item>
        /// <item>The value of one of the columns specified in the affecting columns parameter changed.</item>
        /// </list>
        /// For more information see <see cref="BindValue"/>
        /// </remarks>
        /// <param name="expression">The expression to use</param>
        /// <param name="affectingColumns">The columns that will be monitored for change</param>
        public TypedColumnBase<dataType> BindValueToColumnChange(Func<dataType> expression, params ColumnBase[] affectingColumns)
        {
            if (_inActiveTask())
                throw new NotSupportedException("A bind expression cannot be set after the task was executed");
            _columnExpression = new myManualColumnExpression(expression, this, affectingColumns);
            return this;
        }
        class MyAutomaticColumnExpression : myInternalExpression
        {
            SetValueForCompute _setValueForCompute;
            SetValueForRecomputeCompute _setValueForRecompute;
            SetValueForExtractRecomputePath _extractRecompute;

            public MyAutomaticColumnExpression(Func<dataType> expression, TypedColumnBase<dataType> parent)
            {
                _setValueForCompute =
                    new SetValueForCompute(expression, parent);
                _setValueForRecompute =
                    new SetValueForRecomputeCompute(expression, parent);
                _extractRecompute =
                    new SetValueForExtractRecomputePath(expression);
            }
            public void ExtractRecomputePathButDoNotRecompute(RecomputeManager callMeToMonitorRecompute, ContextUser contextUser, RecomputeItem identifier)
            {
                callMeToMonitorRecompute.DoWhileMonitoringColumnQuery(_extractRecompute, contextUser, identifier);

            }
            class SetValueForExtractRecomputePath : MonitoredCommand
            {
                Func<dataType> _expression;

                public SetValueForExtractRecomputePath(Func<dataType> expression)
                {
                    _expression = expression;
                }

                public void Do()
                {
                    _expression();
                }

                public void MonitoringEnded()
                {
                }
            }



            class SetValueForCompute : MonitoredCommand
            {
                Func<dataType> _expression;
                TypedColumnBase<dataType> _parent;
                dataType _val;
                public SetValueForCompute(Func<dataType> expression, TypedColumnBase<dataType> parent)
                {
                    _expression = expression;
                    _parent = parent;
                }

                public void Do()
                {
                    _val = _expression();

                }

                public void MonitoringEnded()
                {
                    _parent._SetValue(_val, false, false, true, false, true, false);
                }
            }
            class SetValueForRecomputeCompute : MonitoredCommand
            {
                Func<dataType> _expression;
                TypedColumnBase<dataType> _parent;
                dataType _val;
                public SetValueForRecomputeCompute(Func<dataType> expression, TypedColumnBase<dataType> parent)
                {
                    _expression = expression;
                    _parent = parent;
                }

                public void Do()
                {
                    _val = _expression();
                }

                public void MonitoringEnded()
                {
                    _parent._SetValue(_val, false, false, false, false, true, false);
                }
            }




            public void SetTheColumnAcordingToYou(IRecomputeManager callMeToMonitorRecompute, ContextUser contextUser, RecomputeItem identifier)
            {
                callMeToMonitorRecompute.DoWhileMonitoringColumnQuery(_setValueForCompute, contextUser, identifier);

            }

            public void SetTheColumnAcordingToYouInRecompute(RecomputeManager callMeToMonitorRecompute, ContextUser contextUser, RecomputeItem identifier)
            {
                callMeToMonitorRecompute.DoWhileMonitoringColumnQuery(_setValueForRecompute, contextUser, identifier);
            }

            public bool SupportsEmptyValue()
            {
                return false;
            }
        }

        class MyColumnExpression : ColumnExpression
        {
            TypedColumnBase<dataType> _parent;

            RecomputeManager _recomputeMonitor;


            public MyColumnExpression(TypedColumnBase<dataType> parent, RecomputeManager monitor)
            {
                _parent = parent;
                _recomputeMonitor = monitor;
            }



            public void ExtractRecomputePathButDoNotRecompute(ContextUser contextUser, RecomputeItem identifier)
            {
                _parent._columnExpression.ExtractRecomputePathButDoNotRecompute(_recomputeMonitor, contextUser, identifier);

            }

            public void SetTheColumnAcordingToYou(ContextUser contextUser, RecomputeItem identifier)
            {
                _parent._columnExpression.SetTheColumnAcordingToYou(_recomputeMonitor, contextUser, identifier);
            }

            public void RecomputeBecause(RecomputeItem changed, ContextUser contextUser, RecomputeItem identifier)
            {

                _parent._columnExpression.SetTheColumnAcordingToYouInRecompute(_recomputeMonitor, contextUser, identifier);

            }
        }



        class myManualColumnExpression : myInternalExpression
        {
            Func<dataType> _expression;
            TypedColumnBase<dataType> _parent;

            public myManualColumnExpression(Func<dataType> expression, TypedColumnBase<dataType> parent, params ColumnBase[] affectingColumns)
            {
                _expression = expression;
                _parent = parent;
                foreach (ColumnBase column in affectingColumns)
                {
                    column.ValueHasChangedForRecomputeUse += (isCompute, contextUser) =>
                                                                 {
                                                                     if (!isCompute && _parent._inActiveTask())
                                                                         SetTheColumnAcordingToYouInRecompute(null, contextUser, new DummyRecomputeItem());
                                                                 };
                }
            }


            public void ExtractRecomputePathButDoNotRecompute(RecomputeManager callMeToMonitorRecompute, ContextUser contextUser, RecomputeItem identifier)
            {
                _parent._wasSet = false;
            }


            public void SetTheColumnAcordingToYou(IRecomputeManager callMeToMonitorRecompute, ContextUser contextUser, RecomputeItem identifier)
            {

                contextUser.NeedContext();
                Do(callMeToMonitorRecompute, () =>
                 _parent._SetValue(_expression(), false, false, true, false, false, false));
            }

            public void SetTheColumnAcordingToYouInRecompute(RecomputeManager callMeToMonitorRecompute, ContextUser contextUser, RecomputeItem identifier)
            {

                contextUser.NeedContext();
                Do(callMeToMonitorRecompute, () =>
                 _parent._SetValue(_expression(), false, false, false, false, true, false));
            }
            void Do(IRecomputeManager callMeToMonitorRecompute, Action what)
            {
                if (callMeToMonitorRecompute == null)
                    what();
                else
                    callMeToMonitorRecompute.DoWithoutMonitoringColumnQuery(what);
            }

            public bool SupportsEmptyValue()
            {
                return false;
            }
        }
        ColumnQueryObserver _wasQueried = ColumnQueryObserverDummy.Instance;
        internal override void _AttachValueBindingTo(RecomputeManager manager, Action<ColumnExpression> sendExpression, ColumnQueryObserver queryObserver)
        {
            sendExpression(new MyColumnExpression(this, manager));
            _wasQueried = queryObserver;
        }
        internal override FormatInfo GetFormatInfo()
        {
            return GetDisplayTextProvider(null, true).GetFormatInfo();
        }


        public static implicit operator dataType(TypedColumnBase<dataType> a)
        {
            if (ReferenceEquals(a, null))
                return default(dataType);
            return a.Value;
        }
        public static bool operator ==(TypedColumnBase<dataType> a, dataType b)
        {
            if ((object)a == null)
                return (object)b == null;
            if ((object)b == null)
                return false;
            return Comparer.Equal(a.Value, b);
        }
        public static bool operator !=(TypedColumnBase<dataType> a, dataType b)
        {
            if ((object)a == null)
                return (object)b != null;
            if ((object)b == null)
                return true;
            return !Comparer.Equal(a.Value, b);
        }
        public static bool operator ==(TypedColumnBase<dataType> b, TypedColumnBase<dataType> a)
        {
            if ((object)a == null)
                return (object)b == null;
            if ((object)b == null)
                return false;
            return Comparer.Equal(a.Value, b.Value);
        }
        public static bool operator !=(TypedColumnBase<dataType> b, TypedColumnBase<dataType> a)
        {
            if ((object)a == null)
                return (object)b != null;
            if ((object)b == null)
                return true;
            return a.Compare(a.Value, b.Value) != 0;
        }
        public static bool operator ==(dataType b, TypedColumnBase<dataType> a)
        {
            return a == b;
        }
        public static bool operator !=(dataType b, TypedColumnBase<dataType> a)
        {
            return a != b;
        }

        public static Bool operator >=(TypedColumnBase<dataType> a, dataType b)
        {
            if (ReferenceEquals(a.Value, null) || ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return a.Compare(a.Value, b) >= 0;
        }
        public static Bool operator <=(TypedColumnBase<dataType> a, dataType b)
        {
            if (ReferenceEquals(a.Value, null) || ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return a.Compare(a.Value, b) <= 0;
        }
        public static Bool operator >(TypedColumnBase<dataType> a, dataType b)
        {
            if (ReferenceEquals(a.Value, null) || ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return a.Compare(a.Value, b) > 0;
        }
        public static Bool operator <(TypedColumnBase<dataType> a, dataType b)
        {
            if (ReferenceEquals(a.Value, null) || ReferenceEquals(a, null) || ReferenceEquals(b, null))
                return null;
            return a.Compare(a.Value, b) < 0;
        }


        public override bool Equals(object obj)
        {
            return base.Equals(obj);
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }


        internal virtual void CropAndSendTo(object value, Action<dataType> to)
        {
            to(Cast(value));
        }

        internal dataType GetValueForTesting()
        {
            return _value;
        }

        internal void EVILSetValueWithoutRecomputeOrNothing(dataType value)
        {
            _value = value;
            base.TriggerValueChange();
        }




        internal override object ConvertValue(Type toThisType)
        {
            if (IsNull())
                return null;
            return GetValueAsDataType().ConvertTo(toThisType);
        }
        internal override DataType GetValueAsDataType()
        {
            return GetValuePrivate() as DataType;
        }
        public static bool SupportInvalidValuesInInputRange { get; set; }

        internal override void SupplyRangeInformation(string range, AddRangeValue keyCollector, Action invalidRange)
        {
            DisplayTextProvider<dataType> displayProvider = _CreateDisplayTextProvider("", range, NullDisplayText);

            displayProvider.SendAllRangeItemsTo(
                delegate (string obj)
                {
                    try
                    {
                        displayProvider.ParseDataAndSendItTo(ListControlSourceClass.StripAmparsent(obj), DefaultValue,
                            delegate (dataType o)
                            {
                                keyCollector(o != null ? _CropValue(o, false) : default(dataType), obj);
                            }, false, null);
                    }
                    catch (InvalidInputException)
                    {
                        if (SupportInvalidValuesInInputRange)
                            keyCollector(DefaultValue, obj);
                        else
                            throw;

                    }

                }, invalidRange);

        }

    }
    class DummyRecomputeManager : IRecomputeManager
    {
        public void DoWhileMonitoringColumnQuery(MonitoredCommand whatToDo, ContextUser contextUser, RecomputeItem identidier)
        {
            whatToDo.Do();
            whatToDo.MonitoringEnded();
        }

        public void DoWithoutMonitoringColumnQuery(Action what)
        {
            what();
        }

        public ColumnBase[] GetRecomputePathFor(ColumnBase columnBase)
        {
            return new ColumnBase[0];
        }
    }
}