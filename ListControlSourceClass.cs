using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Flow;
using Firefly.Box.Testing;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;
using WizardOfOz.Witch.Engine;
using Binding = Firefly.Box.UI.Binding;

namespace Firefly.Box.UI
{
    public class DataControlBinding<T>
    {
        public ControlExtender Extender { get; private set; }

        //to implement 



        System.Windows.Forms.Control _c;
        public DataControlBinding(System.Windows.Forms.Control c)
        {
            _c = c;
            _dataMonitor = new DataRecomputeMonitor<T>(_SetValue, default(T));
            Extender = new ControlExtender();
            Extender.Control = _c;
            _c.ParentChanged += (s, a) => Extender.ContainerControl = _c.GetContainerControl() as ContainerControl;
        }
        bool _suspendChange = false;

        internal virtual void _SetValue(T value)
        {
            if (SetValue != null)
            {
                var x = _suspendChange;
                _suspendChange = true;
                try
                {
                    if (value is string)
                    {
                        value = (T)(object)value.ToString().TrimEnd();//W11079
                    }
                    if (value is Text)
                    {
                        value = (T)(object)new Text(value.ToString().TrimEnd());//W11079
                    }
                    Context.Current.InvokeUICommand(() => SetValue(value));
                }
                finally
                {
                    _suspendChange = x;
                }
            }
        }

        DataRecomputeMonitor<T> _dataMonitor;
        ControlData _dataUntyped = new ControlData();
        TypedControlData<T> _data = new TypedControlData<T>(() => default(T));

        public TypedControlData<T> Data
        {
            get { return _data; }
            set
            {
                _data = value;
                SetDataUntyped(_data, () => _data.GetCurrentValue());
            }
        }

        internal void SetDataUntyped(ControlData data, Func<T> getCurrentValue, bool monitorData = true)
        {
            if (monitorData)
                _dataMonitor.SetValue(data, getCurrentValue);
            _dataUntyped = data;
        }

        public event Func<T> GetValue;
        public event Action<T> SetValue;

        public void ValueChanged()
        {
            if (_suspendChange)
                return;
            var v = (object)null;
            if (GetValue != null)
                v = GetValue();
            _dataUntyped.DoOnColumn(columnBase => columnBase.UserChangedValueTo(v), () => { });
        }

        internal T _GetValue()
        {
            var v = default(T);
            if (GetValue != null)
                Context.Current.InvokeUICommand(() => v = GetValue());
            return v;
        }

        internal virtual void BindProperties(PropertyBinder binder)
        {
            binder.BindProperties(_dataMonitor);
        }

        class myColumnControl : ColumnControl
        {
            DataControlBinding<T> _parent;

            public myColumnControl(DataControlBinding<T> parent)
            {
                _parent = parent;
            }

            public void EndEditing(DoAfterEditingEnded andDo, bool beforeExpand, bool beforeUndo)
            {
            }

            public void Notify(Browse browse, Action UserStartedEditing)
            {
            }

            public void SetBrowseState(bool @on)
            {
            }

            public void VisitTextBox(DoOnTextBox doOnTextBox)
            {
            }

            public void ToggleExpand()
            {
            }

            public void DoColumnChange()
            {
            }

            public ControlBase GetControlBase()
            {
                return null;
            }

            public void HandleKey(Keys keys, Action dispatchToWindows, Action raiseKey, Action invokeKey)
            {
                raiseKey();
            }

            public void CheckKeyContext(KeyContextResult result)
            {
            }

            public void UndoEditing()
            {
            }

            public ControlForFlow GetFlowChecker()
            {
                return new WinFormsControlForFlowWrapper(_parent._c);
            }

            public void HandleExitCommand(Action doDefault)
            {
                doDefault();
            }

            public void DoOnColumn(Action<ColumnBase> action)
            {
                _parent._dataUntyped.DoOnColumn(action, () => { });
            }

            public void VisitTreeView(Action<TreeView> action)
            {
            }

            public void RefreshData()
            {
                _parent._dataMonitor.ForceRecalculationAndUpdate();
            }

            public void SetTemplateMode(bool @on)
            {
            }

            public void Reactivate()
            {
            }

            public void VisitButton(Action<Button> doOnButton)
            {
            }

            public void VisitRichTextBox(Action<System.Windows.Forms.RichTextBox> doOnTextBox)
            {
            }

            public void HandleChar(char c, Action dispatchToWindows)
            {
            }

            public void ClearDefaultData()
            {
            }

            public void InvokeHelpRequested(Action invokeOnForm)
            {
                invokeOnForm();
            }

            public void ValueChangedFromExpand()
            {
            }

            public IControl GetIControl()
            {
                return new WinFormsControlWrapper(_parent._c);
            }
        }

        internal IControl GetIControl()
        {
            return new myIControl(this, _c);
        }

        class myIControl : IControl
        {
            DataControlBinding<T> _parent;
            Control _control;

            public myIControl(DataControlBinding<T> parent, Control control)
            {
                _parent = parent;
                _control = control;
            }

            public void Init(ActionsForControls actionsForControls, Suspended suspendManager)
            {

            }

            public void ActivateUI()
            {

            }

            public void DoOnColumnControl(Action<ColumnControl> what)
            {
                what(new myColumnControl(_parent));
            }

            public bool AreYou(System.Windows.Forms.Control control)
            {
                return control == _control;
            }

            public void ResetDeferredBounds()
            {

            }

            public void AddDataViewElements(DataViewElementsCollector toMe)
            {
                _parent._dataUntyped.DoOnColumn(@base => toMe.AddColumnControl(@base, new myColumnControl(_parent)), () => { });
            }

            public void BindProperties(PropertyBinder binder)
            {
                _parent.BindProperties(binder);
            }

            public void BlockUIChanges()
            {

            }

            public void UnblockUIChanges()
            {

            }

            public bool SuppressFocusedControlValidationInNavigation { get; private set; }

            bool IControl.TagEquals(string controlTag)
            {
                return controlTag.Equals(_control.Tag as string, StringComparison.InvariantCultureIgnoreCase);
            }

            public void ApplyLoadingTimeOnlyBindings()
            {

            }

            public void VisitSubForm(Action<ISubForm> visit)
            {
            }

            public void ProvideMaxToleratedFormWidthReduction(Action<int> provide)
            {
            }

            public void ReevaluateTabIndex()
            {
            }

            public bool AllowedToCauseExpandOfOtherControls()
            {
                return false;
            }

            public bool AreYouThis(IControl checkMe)
            {
                return checkMe.AreYou(_control);
            }

            public bool Matches(Predicate<ControlBase> ifControlMatches)
            {
                return false;
            }
        }
    }

    public class ListControlBinding : DataControlBinding<object>
    {





        System.Windows.Forms.Control _c;
        public ListControlBinding(System.Windows.Forms.Control c)
            : base(c)
        {
            _c = c;
            _source = new ListControlSourceClass(new myClient(this));
            _dt.Columns.Add("Index", typeof(int));
            _dt.Columns.Add("Value", typeof(string));
        }
        System.Data.DataTable _dt = new System.Data.DataTable();
        int[] _lastSelectedIndices = new[] { -1 };

        ListControlSourceClass _source;
        public ControlData Data
        {
            get { return _source.Data; }
            set
            {
                _source.Data = value;
                SetDataUntyped(value, () => value.Value, false);
            }
        }

        public Entity ListSource
        {
            get { return _source.ListSource; }
            set { _source.ListSource = value; }
        }

        public ColumnBase ValueColumn
        {
            get { return _source.ValueColumn; }
            set { _source.ValueColumn = value; }
        }

        public ColumnBase DisplayColumn
        {
            get { return _source.DisplayColumn; }
            set { _source.DisplayColumn = value; }
        }

        public FilterCollection ListWhere
        {
            get { return _source.ListWhere; }
        }

        public Sort ListOrderBy
        {
            get { return _source.ListOrderBy; }
            set { _source.ListOrderBy = value; }
        }
        public string Values
        {
            get { return _source.Values; }
            set { _source.Values = value; }
        }
        public string DisplayValues
        {
            get { return _source.DisplayValues; }
            set
            {
                _source.DisplayValues = value;
            }
        }

        public event BindingEventHandler<StringBindingEventArgs> BindValues { add { _source.BindValues += value; } remove { _source.BindValues -= value; } }
        public event BindingEventHandler<StringBindingEventArgs> BindDisplayValues { add { _source.BindDisplayValues += value; } remove { _source.BindDisplayValues -= value; } }

        public object DataSource { get { return _dt; } }
        public string ValueMember { get { return "Index"; } }
        public string DisplayMember { get { return "Value"; } }

        public event BindingEventHandler<EventArgs> BindListSource
        {
            add { _source.BindListSource += value; }
            remove { _source.BindListSource -= value; }
        }

        public event Func<object> GetSelectedValue;
        public event Action<object> SetSelectedValue;
        public event Action<object> SetDataSource;

        bool _suspendSelectedValueChanged;
        Func<int[]> _getLastSelectedIndices = () => new int[] { -1 };
        public void SelectedValueChanged()
        {
            if (!_bound) return;
            var x = GetSelectedIndices();
            if (!_suspendSelectedValueChanged)
                _source.SelectValue(x, false, true);
            _getLastSelectedIndices = () => x;
        }

        int[] GetSelectedIndices()
        {
            int[] r = new int[0];
            if (GetSelectedValue != null)
                r = new int[] { (int)(GetSelectedValue() ?? -1) };
            return r;
        }

        void SuspendSelectedValueChangedAndRun(Action action)
        {
            _suspendSelectedValueChanged = true;
            try
            {
                Context.Current.InvokeUICommand(action);
            }
            finally
            {
                _suspendSelectedValueChanged = false;
            }
        }

        class myClient : ListControlSourceClient
        {
            ListControlBinding _parent;

            public myClient(ListControlBinding parent)
            {
                _parent = parent;
            }

            public void SetSelectedIndices(int[] value)
            {
                _parent._lastSelectedIndices = value;
                if (_parent._bound && _parent.SetSelectedValue != null)
                    _parent.SuspendSelectedValueChangedAndRun(() => _parent.SetSelectedValue(value.Length == 0 ? (object)null : value[0]));
            }

            public void NotifyUserChangedData()
            {

            }
            class myPopulator : ItemPopulator
            {
                System.Data.DataTable _dt;
                public myPopulator(System.Data.DataTable dt)
                {
                    _dt = dt;
                }

                int i = 0;

                public void AddToOptionList(string value)
                {
                    _dt.Rows.Add(i++, value);
                }
            }
            public void PopulateItems(PopulateItems usingMe)
            {
                var dt = _parent._dt.Clone();
                dt.Clear();
                usingMe(new myPopulator(dt));
                _parent._dt = dt;
                if (_parent._bound && _parent.SetDataSource != null)
                    _parent.SuspendSelectedValueChangedAndRun(() => _parent.SetDataSource(dt));
            }

            public string Translate(string term)
            {
                return term;
            }

            public object GetSender()
            {
                return _parent._c;
            }

            public int[] GetSelectedIndices()
            {
                return _parent._getLastSelectedIndices();
            }

            public bool AllowApplyingBoundItemsOnActivation()
            {
                return false;
            }
        }

        bool _bound;
        internal override void BindProperties(PropertyBinder binder)
        {
            _source.BindProperties(binder);
            _bound = true;
            if (_dt.Rows.Count > 0 && SetDataSource != null)
                SuspendSelectedValueChangedAndRun(() => SetDataSource(_dt));

            if (_lastSelectedIndices != null && SetSelectedValue != null)
                SuspendSelectedValueChangedAndRun(() => SetSelectedValue(_lastSelectedIndices.Length == 0 ? (object)null : _lastSelectedIndices[0]));
        }

    }

    public class TextDataControlBinding : DataControlBinding<Text>
    {
        public TextDataControlBinding(Control c)
            : base(c)
        {
        }

        TextControlData _data = new TextControlData(() => "");

        public new TextControlData Data
        {
            get { return _data; }
            set
            {
                _data = value;
                base.Data = value;
            }
        }

        internal override void _SetValue(Text value)
        {
            if (value == null)
            {
                base._SetValue(value);
                return;
            }
            value = value.TrimEnd();
            var v = _GetValue();
            if (v == null || v.TrimEnd() != value)
                base._SetValue(value);
        }
    }

    public class NumberDataControlBinding : DataControlBinding<Number>
    {
        public NumberDataControlBinding(Control c)
            : base(c)
        {
        }

        NumberControlData _data = new NumberControlData(() => 0);

        public new NumberControlData Data
        {
            get { return _data; }
            set
            {
                _data = value;
                base.Data = value;
            }
        }
    }
    public class DateDataControlBinding : DataControlBinding<Date>
    {
        public DateDataControlBinding(Control c)
            : base(c)
        {
        }

        DateControlData _data = new DateControlData(() => Date.Empty);

        public new DateControlData Data
        {
            get { return _data; }
            set
            {
                _data = value;
                base.Data = value;
            }
        }
    }
    public class BoolDataControlBinding : DataControlBinding<Bool>
    {
        public BoolDataControlBinding(Control c)
            : base(c)
        {
        }

        BoolControlData _data = new BoolControlData(() => false);

        public new BoolControlData Data
        {
            get { return _data; }
            set
            {
                _data = value;
                base.Data = value;
            }
        }
    }

    public class ObjectDataControlBinding : DataControlBinding<object>
    {
        public ObjectDataControlBinding(Control c)
            : base(c)
        {
        }

        ControlData _data = new ControlData();

        public new ControlData Data
        {
            get { return _data; }
            set
            {
                _data = value;
                SetDataUntyped(value, () => value.Value);
            }
        }
    }
}
namespace WizardOfOz.Witch.UI
{


    interface ListControlSourceClient
    {
        void SetSelectedIndices(int[] value);
        void NotifyUserChangedData();
        void PopulateItems(PopulateItems usingMe);
        string Translate(string term);
        object GetSender();
        int[] GetSelectedIndices();
        bool AllowApplyingBoundItemsOnActivation();
    }

    delegate void PopulateItems(ItemPopulator addThemToMe);
    interface ItemPopulator
    {
        void AddToOptionList(string value);
    }

    delegate void ListValueProvider(ListValueConsumer to, bool multiSelect);
    delegate void ListValueConsumer(object value, bool emptyValue);
    class ListControlSourceClass
    {

        ListControlSourceClient _client;
        internal WizardOfOz.Witch.Engine.ExpressionRecomputeMonitor<ListValueProvider> _listDataMonitor;
        WizardOfOz.Witch.Engine.ExpressionRecomputeMonitor<List<keyAndValue>> _listItemsMonitor;

        public ListControlSourceClass(ListControlSourceClient client)
        {
            _client = client;
            _filter = new FilterCollection(() => Reset());
            _listValuesBinding = new Binding(client.GetSender());

            _listDataMonitor =
                new WizardOfOz.Witch.Engine.ExpressionRecomputeMonitor<ListValueProvider>(DetermineSelectedItem, (consumer, multiselect) =>
                                                                                                                     { });
            _listItemsMonitor = new WizardOfOz.Witch.Engine.ExpressionRecomputeMonitor<List<keyAndValue>>(GenerateListItems,
                SendListItemsToClient, new ListComparer());
        }

        void DetermineSelectedItem(ListValueProvider val1)
        {
            var currentSelected = new List<int>();
            if (_listData == null)
                _listItemsMonitor.ForceRecalculationAndUpdate();
            bool happend = false;
            val1(
                (val, emptyValue) =>
                {
                    if (happend && !MultiSelect)
                        return;
                    happend = true;
                    var v = val;


                    int i = 0;

                    if (!emptyValue)
                    {
                        foreach (keyAndValue value in _listData)
                        {
                            if (value.AreYou(v, false, false))
                            {
                                currentSelected.Add(i);
                                return;
                            }
                            i++;
                        }
                        i = 0;
                        foreach (keyAndValue value in _listData)
                        {
                            if (value.AreYou(v, true, _listSource != null))
                            {
                                currentSelected.Add(i);
                                return;
                            }
                            i++;
                        }
                    }

                }, MultiSelect);
            if (currentSelected.Count == 0)
                currentSelected.Add(-1);

            _client.SetSelectedIndices(currentSelected.ToArray());
        }
        string _values = string.Empty;
        string _displayValues = string.Empty;
        string _boundValues = string.Empty;
        string _boundDisplayValues = string.Empty;
        bool _bindingListItems = false;
        bool _valuesSet;
        public string Values
        {
            set
            {
                if (!_bindingListItems || _uiActivated)
                    _boundValues = string.IsNullOrEmpty(value) || !TrimStartOfValues ? value : value.TrimStart(' ');
                _valuesSet = !string.IsNullOrEmpty(value);
                if (!_bindingListItems)
                {
                    _values = value;
                    Reset();
                }
            }
            get { return _values; }
        }
        public string DisplayValues
        {
            get { return _displayValues; }
            set
            {
                if (!_bindingListItems || _uiActivated)
                    _boundDisplayValues = string.IsNullOrEmpty(value) ? value : value.TrimStart(' ');
                if (!_bindingListItems)
                {
                    _displayValues = value;
                    Reset();
                }
            }
        }

        void SendListItemsToClient(List<keyAndValue> val)
        {
            _listData = val;
            _client.PopulateItems(
                delegate (ItemPopulator addThemToMe)
                {
                    foreach (keyAndValue value in _listData)
                        value.Set(addThemToMe);
                });
            _values = _boundValues;
            _displayValues = _boundDisplayValues;
            _listDataMonitor.UpdateProperty();
        }

        bool _displayValuesWereSetByExpression;
        internal void DisplayValuesWereSetByExpression()
        {
            _displayValuesWereSetByExpression = true;
        }
        Binding _listValuesBinding;
        public event BindingEventHandler<StringBindingEventArgs> BindValues
        {
            add { _listValuesBinding.Add("Values", () => Values, x => Values = TrimValues(x), value, IgnoreEmptyBoundValues); }
            remove { _listValuesBinding.Remove("Values", value); }
        }

        string TrimValues(string values)
        {
            if (values == null)
                return null;
            var x = values.TrimEnd(' ');
            return string.IsNullOrEmpty(x) ? values : x;
        }
        public bool DisableValuesValidation { get; set; }

        bool _trimStartOfValues;
        public bool TrimStartOfValues
        {
            get { return _trimStartOfValues; }
            set
            {
                _trimStartOfValues = value;
                _boundValues = string.IsNullOrEmpty(_boundValues) || !TrimStartOfValues ? _boundValues : _boundValues.TrimStart(' ');
            }
        }
        public bool ClearListIfListSourceHasNoRowsAndDisplayValueWasSet { get; set; }
        public event BindingEventHandler<StringBindingEventArgs> BindDisplayValues
        {
            add
            {
                _listValuesBinding.Add("DisplayValues", () => DisplayValues, x =>
                {
                    if (!(Text.IsNullOrEmpty(x) && Text.IsNullOrEmpty(DisplayValues)))
                    {
                        DisplayValues = TrimValues(x);
                        DisplayValuesWereSetByExpression();
                    }
                }, value, false);
            }
            remove { _listValuesBinding.Remove("DisplayValues", value); }
        }

        bool _forceRefresh = false;
        List<keyAndValue> GenerateListItems()
        {
            ListControlSourceClass me = this;
            string values = string.Empty;
            string displayValues = string.Empty;

            _bindingListItems = true;
            try
            {
                _listValuesBinding.Apply();
            }
            finally
            {
                _bindingListItems = false;
            }

            values = _boundValues;
            if (string.IsNullOrEmpty(values) && !_valuesSet)
                values = _data.GetInputRange();
            displayValues = _boundDisplayValues;

            bool hasDisplayValues = !string.IsNullOrEmpty(displayValues) || _displayValuesWereSetByExpression;
            if (!hasDisplayValues)
                displayValues = values;
            if (!_forceRefresh &&
                (me._lastFetchFilter != null &&
                 me._lastListSource == me._listSource &&
                 me._prevDisplayColumn == me._DisplayColumn &&
                 me._prevValueColumn == me._ValueColumn &&
                 me._prevTableOrderBy == me._tableOrderBy &&
                 new ComparableFilter(me._filter, true).CompareTo(new ComparableFilter(me._lastFetchFilter, true)) || me._listSource == null)
                && me._lastDisplayValues == displayValues
                && values == me._lastValues
                && me._data == me._lastData)
                return _listCache;
            _forceRefresh = false;
            _lastValues = values;
            _lastDisplayValues = displayValues;
            _lastData = _data;
            _lastListSource = _listSource;
            _prevTableOrderBy = _tableOrderBy;
            _prevValueColumn = _ValueColumn;
            _prevDisplayColumn = _DisplayColumn;

            _listCache = new List<keyAndValue>();
            try
            {
                displayValues = _client.Translate(displayValues);

                var invalidRange = false;
                var d = new Dictionary<string, object>();
                Action<string> valueAdded =
                    o =>
                    {
                        if (d.ContainsKey(o))
                        {
                            if (!DisableValuesValidation)
                                invalidRange = true;
                        }
                        else
                            d.Add(o, null);
                    };
                if (DisableValuesValidation && values != null)
                {
                    values = values.Replace("-", "\\-").Replace("\\\\-", "\\-");
                }
                if (_data == ControlData.Null)
                {
                    RangeTextParser.Parse(values,
                                          delegate (IEnumerable<string> obj)
                                          {
                                              foreach (var s in obj)
                                              {
                                                  _listCache.Add(new keyAndValue((Text)s));
                                                  valueAdded(s);
                                              }

                                          });
                }
                else
                {
                    try
                    {
                        _data.SupplyRangeInformation(values,
                                                     delegate (object val, string displayValue)
                                                     {
                                                         _listCache.Add(new keyAndValue(val, displayValue));
                                                         valueAdded(displayValue);
                                                     }, () =>
                                                     {
                                                         invalidRange = true;
                                                     });
                    }
                    catch { }
                }
                if (invalidRange)
                    _listCache.Clear();
                else
                    if (!string.IsNullOrEmpty(displayValues) || hasDisplayValues)
                {
                    try
                    {
                        int i = 0;
                        RangeTextParser.ParseAndIgnoreRange(displayValues,
                                                            delegate (IEnumerable<string> obj)
                                                            {
                                                                foreach (var s in obj)
                                                                {
                                                                    if (i < _listCache.Count)
                                                                        _listCache[i].SetValue(s);
                                                                    i++;
                                                                }

                                                            });
                        if (hasDisplayValues)
                        {

                            if (i != _listCache.Count)
                                if (DisableValuesValidation)
                                {
                                    foreach (var item in _listCache)
                                    {
                                        item.SetValue(item.GetKey().ToString());
                                    }
                                }
                                else
                                    _listCache.Clear();

                        }
                        else
                            while (i < _listCache.Count)
                            {
                                _listCache.RemoveAt(_listCache.Count - 1);
                            }
                    }
                    catch
                    {
                        "".ToString();
                    }
                }
                if (_listSource != null && _activated)
                {
                    if (_ValueColumn == null && _DisplayColumn == null)
                        return _listCache;

                    if (_ValueColumn == null)
                        _ValueColumn = _DisplayColumn;

                    var columns = new List<ColumnBase>();
                    columns.Add(_ValueColumn);
                    if (_DisplayColumn != _ValueColumn)
                        columns.Add(_DisplayColumn);
                    var t = new Firefly.Box.Data.UnderConstruction.Iterator(_listSource, columns.ToArray());
                    Sort s;
                    if (_tableOrderBy != null)
                        s = _tableOrderBy;
                    else
                        s = new Sort();
                    bool isFirst = true;

                    var usedValues = new HashSet<DataType>();
                    foreach (var r in t.Select(_filter, s))
                    {
                        if (isFirst && (!hasDisplayValues || string.IsNullOrEmpty(displayValues)))
                            _listCache.Clear();
                        isFirst = false;
                        var x = r.GetValueAsDatatype(_ValueColumn);
                        if (x != null && !usedValues.Contains(x))
                        {
                            var v = r.GetValueAsDatatype(_DisplayColumn);
                            _listCache.Add(
                                new keyAndValue(x, v == null ? "" :
                                                v.ToString(_DisplayColumn.Format).Trim()));
                            usedValues.Add(x);
                        }
                    }
                    if (isFirst)
                    {
                        if (ClearListIfListSourceHasNoRowsAndDisplayValueWasSet)
                        {
                            if (hasDisplayValues)
                                _listCache.Clear();
                        }

                    }

                    _lastFetchFilter = _filter.CreateFixedFilter(_listSource, true);
                }
            }
            catch
            {
                _listCache = new List<keyAndValue>();
            }

            return _listCache;

        }

        class ListComparer : System.Collections.IComparer
        {
            public int Compare(object x, object y)
            {
                List<keyAndValue> a = (List<keyAndValue>)x;
                List<keyAndValue> b = (List<keyAndValue>)y;
                if (a.Count != b.Count) return 1;
                for (int i = 0; i < a.Count; i++)
                    if (a[i].CompareTo(b[i]) != 0) return 1;
                return 0;
            }
        }

        bool _suspendReset = false;
        internal void Reset()
        {
            if (_suspendReset)
                return;
            _listItemsMonitor.ForceRecalculationAndUpdate();
        }

        internal static Text StripAmparsent(Text s)
        {
            s = s.Replace("&&", "\u0001");
            s = s.Replace("&", "");
            s = s.Replace("\u0001", "&");
            return s;
        }


        List<keyAndValue> _listData = new List<keyAndValue>();
        List<keyAndValue> _listCache = new List<keyAndValue>();

        class keyAndValue
        {
            object _key;
            string _value;
            public keyAndValue(object key, string value)
            {
                _key = key;

                _value = value;
            }
            public keyAndValue(object key)
                : this(key, key.ToString())
            {
            }
            public void Set(ItemPopulator control)
            {
                control.AddToOptionList(_value);
            }

            public void SetValue(string obj)
            {
                _value = obj;
            }

            public bool AreYou(object data, bool secondPass, bool forListSource)
            {
                var dt = _key as DataType;
                if (dt != null)
                    return dt.AreYouAnInputRangeThatFits((DataType)data, secondPass, forListSource);
                return Comparer.Equal(data, _key);
            }

            public void SelectValueTo(ControlData property, bool changedByUser)
            {
                property.DoOnColumn(delegate (ColumnBase obj)
                                          {
                                              if (changedByUser)
                                                  obj.UserChangedValueTo(_key);
                                              else
                                              {
                                                  var x = obj.OnChangeMarkRowAsChanged;
                                                  obj.OnChangeMarkRowAsChanged = false;
                                                  try
                                                  {
                                                      obj.SetYourValue(_key);
                                                  }
                                                  finally
                                                  {
                                                      obj.OnChangeMarkRowAsChanged = x;
                                                  }
                                              }
                                          }, delegate
                                                 {
                                                 });
            }

            public override string ToString()
            {
                return _key.ToString();
            }

            public string GetValue()
            {
                return StripAmparsent(_value);
            }

            public int CompareTo(keyAndValue me)
            {
                if (_key.GetType() != me._key.GetType()) return 1;
                if (AreYou(me._key, false, false) && _value.CompareTo(me._value) == 0) return 0;
                return 1;
            }

            public object GetKey()
            {
                return _key;
            }
        }

        FilterCondition _lastFetchFilter = null;
        string _lastValues, _lastDisplayValues;

        Firefly.Box.Data.Entity _listSource, _lastListSource;


        ColumnBase _ValueColumn, _DisplayColumn, _prevValueColumn, _prevDisplayColumn;
        Sort _tableOrderBy, _prevTableOrderBy;
        FilterCollection _filter;




        public ControlData Data
        {
            get { return _data; }
            set
            {
                _data = value ?? ControlData.Null;
                _listDataMonitor.SetValue(_data.GetValue);
            }
        }

        public Entity ListSource
        {
            get { return _listSource; }
            set
            {
                if (_listSource != value)
                {
                    if (_listSource != null)
                        _listSource.ReadOnly = true;
                    _listSource = value;
                    Reset();
                }
            }
        }

        public ColumnBase ValueColumn
        {
            set
            {
                if (_ValueColumn != value)
                {
                    _ValueColumn = value;
                    Reset();
                }
            }
            get { return _ValueColumn; }
        }


        ControlData _data = ControlData.Null;
        ControlData _lastData = null;

        public void SelectValue(int[] i, bool designMode, bool changedByUser = true)
        {
            var same = false;
            var currentSelectedIndex = _client.GetSelectedIndices();
            if (i.Length == currentSelectedIndex.Length)
            {
                same = true;
                for (int j = 0; j < i.Length; j++)
                {
                    if (!(i[j] == currentSelectedIndex[j]))
                    {
                        same = false;
                        break;
                    }

                }
            }

            if (same || ((_readOnly || _data == ControlData.Null) && !designMode || _listData == null || !MultiSelect && _listData.Count <= i[0]))
                return;

            var oldSelectedIndex = currentSelectedIndex;
            currentSelectedIndex = i;
            _client.SetSelectedIndices(currentSelectedIndex);
            if (!designMode && !MultiSelect && i[0] >= 0)
            {
                try
                {
                    _listData[i[0]].SelectValueTo(_data, changedByUser);
                }
                catch (FlowAbortException)
                {
                    throw;
                }
                catch (Exception)
                {
                    currentSelectedIndex = oldSelectedIndex;
                    _client.SetSelectedIndices(currentSelectedIndex);
                    throw;
                }
            }
            if (changedByUser)
                _client.NotifyUserChangedData();
        }
        bool _readOnly = false;
        public void SetReadOnly(bool readOnly)
        {
            _readOnly = readOnly;
        }

        bool _activated = false;
        public ColumnBase DisplayColumn
        {
            get { return _DisplayColumn; }
            set
            {
                if (_DisplayColumn != value)
                {
                    _DisplayColumn = value;
                    Reset();
                }
            }
        }

        public FilterCollection ListWhere
        {
            get { return _filter; }
        }

        public Sort ListOrderBy
        {
            set
            {
                if (_tableOrderBy != value)
                {
                    _tableOrderBy = value;
                    Reset();
                }
            }
            get
            {
                if (_tableOrderBy == null)
                    _tableOrderBy = new Sort();
                return _tableOrderBy;
            }
        }

        public bool IgnoreEmptyBoundValues { get; set; }

        public void BindProperties(PropertyBinder binder)
        {
            binder.BindProperties(_listDataMonitor, _listItemsMonitor);
            if (!_everBound)
                RefreshListSourceBinding();
            _activated = true;

            if (_client.AllowApplyingBoundItemsOnActivation() && (!string.IsNullOrEmpty(_boundDisplayValues) || _listValuesBinding.HasStringEvent("DisplayValues")))
                _uiActivated = true;
            Reset();
            if (!_uiActivated)
            {
                _uiActivated = true;
                _listValuesBinding.Reset();
            }
        }
        bool _uiActivated = false;

        public string GetTextToDisplay()
        {
            var currentSelectedIndex = _client.GetSelectedIndices();
            if (currentSelectedIndex[0] < 0 || currentSelectedIndex[0] >= _listData.Count) return "";
            return _listData[currentSelectedIndex[0]].GetValue();
        }

        public CultureInfo GetListCulture()
        {
            string hebrewLetters = "אבגדהוזחטיכלמנסעפצקרשתףךץןם";
            int startsWithAnEnglishLetter = 0;
            foreach (keyAndValue keyAndValue in _listData)
            {
                string s = keyAndValue.GetValue();
                if (s.Length > 0)
                    if (hebrewLetters.IndexOf(s[0]) == -1)
                        startsWithAnEnglishLetter++;
            }
            return startsWithAnEnglishLetter >= _listData.Count - startsWithAnEnglishLetter ? new CultureInfo("EN-US") : new CultureInfo("HE-IL");
        }

        public void AssertCulture(CultureInfo cultureInfo)
        {
            Reset();
            Should.Equal(cultureInfo, GetListCulture());
        }

        public event BindingEventHandler<EventArgs> BindListSource;

        bool _everBound = false;
        public bool MultiSelect;

        void RefreshListSourceBinding()
        {
            if (BindListSource != null)
            {
                _everBound = true;
                var x = new EventArgs();
                _suspendReset = true;

                try
                {
                    BindListSource(_client.GetSender(), x);
                }
                finally
                {
                    _suspendReset = false;
                }
                Reset();
            }
        }

        public void CommitData()
        {
            if (MultiSelect)
            {
                _data.DoOnColumn(column =>
                                     {
                                         var currentSelectedIndex = _client.GetSelectedIndices();
                                         if (currentSelectedIndex[0] == -1)
                                         {
                                             column.UserChangedValueTo(null);
                                         }
                                         else
                                         {
                                             if (column is Firefly.Box.Data.TextColumn)
                                             {
                                                 var result = "";
                                                 foreach (var i in currentSelectedIndex)
                                                 {
                                                     if (result.Length > 0)
                                                         result += ",";
                                                     result += _listData[i].GetKey().ToString().TrimEnd();
                                                 }

                                                 column.UserChangedValueTo(result);
                                             }
                                             else
                                             {
                                                 var result = new List<object>();
                                                 foreach (var i in currentSelectedIndex)
                                                 {
                                                     result.Add(_listData[i].GetKey());
                                                 }

                                                 column.UserChangedValueTo(result.ToArray());
                                             }
                                         }
                                     }, delegate { });

            }
        }
        public void RefreshData()
        {
            _listDataMonitor.ForceRecalculationAndUpdate();
        }

        public void RefreshListSources()
        {
            _forceRefresh = true;
        }

        public void RemoveDisplayedDataFromYourControl()
        {
            _client.SetSelectedIndices(new int[] { -1 });
        }

        internal void ProvideListValues(Action<object, string> listValuesCollector)
        {
            foreach (var item in _listData)
            {
                listValuesCollector(item.GetKey(), item.GetValue());
            }

        }
    }

}
