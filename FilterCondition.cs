using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.Doc;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;
using Filter = WizardOfOz.Witch.DataAccess.Filter;

namespace Firefly.Box.Data.Advanced
{
    /// <summary>
    /// A collection of filters that must evaluate to true for this filter condition to be met.
    /// 
    /// </summary>
    /// <remarks>All the filters added to this collection are treated as if the 'And' relation is applied to them.</remarks>
    /// <MYEXAMPLE code="WhereUsage" pubs="Y">filter usage</MYEXAMPLE>
    [DebuggerDisplay("{DebugDisplay}")]
    public class FilterCollection : FilterBase, InternalFilterCollector, ComplexFilterCondition, FilterCondition
    {
        List<FilterCondition> _filterCollector;
        FilterCondition _singleCondition;
        int _numOfConditions = 0;

        [Obfuscation]
        internal string DebugDisplay
        {
            get
            {
                return ToFilterString();
            }
        }
        public static Func<FilterBase, Entity[], string> FilterToDebugString = (filter, e) =>
        {
            var f = FilterBase.GetIFilter(filter, false, e);
            var r = new FilterBridgeToDataTableFilter() { DonotWrapColumnName = true };
            f.AddTo(r);
            return r.Result;
        };

        internal string ToFilterString(params Entity[] e)
        {
            if (!IsEmptyRecursive)
            {
                return FilterToDebugString(this, e);
            }
            return "None";
        }

        Action _whenFilterChanged;

        internal FilterCollection(Action whenFilterChanged)
        {
            _whenFilterChanged = whenFilterChanged;
        }

        public FilterCollection(IEnumerable<FilterBase> filters)
            : this()
        {
            foreach (var filterBase in filters)
            {
                Add(filterBase);
            }
        }

        public FilterCollection(params FilterBase[] filters)
            : this((IEnumerable<FilterBase>)filters)
        {

        }

        static Action DoNothing = delegate { };
        public FilterCollection()
            : this(DoNothing)
        {
        }
        internal class AddDoc : Doc.DocumentationAttribute
        {

            protected override void DocumentMethod(DocumentItem item, MethodBase method, SpecialMethodTools tools)
            {
                if (method.GetParameters()[0].ParameterType == typeof(string))
                {
                    item.SetSummary("Adds a custom filter that will be sent directly to the database as a string.");
                    CustomFilterComments(item);
                }
                else
                {
                    item.SetSummary("Adds a filter to the <this/>");
                    Doc.Filter.AddFuncRemarks(item, method, tools);

                }
                Doc.Filter.FilterUsageExample(item);
            }

            public static void CustomFilterComments(DocumentItem item)
            {
                item.AddRemark("Works similarly to the <see cref=\"String.Format(string,object[])\"/>.");
                item.AddRemark(
                    "Each value that will be sent in the <par_0/> parameter will undergo basic syntax transformations according to the following rules.");
                item.AddRemark(item.CreateList(l =>
                {
                    l.Item(
                        "A column that is part of the query, will be sent as it's name (with an appropriate alias in cases of join).");
                    l.Item("Columns that are not part of the query, will be represented by their values");
                    l.Item(
                        "Objects implementing the {0} interface, will have their {1} called to supply the content",
                        typeof(ICustomFilterMember), item.CreateSee(typeof(ICustomFilterMember), "SendFilterTo"));
                    l.Item("Numeric values will be sent as it");
                    l.Item(
                        "All other objects will be converted to string and sent as string parameters to the database.");
                }));
                item.AddExample("Custom Filter", "CustomFilterDemo");
                item.AddExample("ICustomFilterMember usage", "CustomFilterMemberDemo");
            }
        }
        [AddDoc]
        public void Add(Func<bool> expression)
        {
            Add(delegate (Filter filter, bool supportWildCard)
            {
                filter.AddUserCondition(expression);
            });
        }
        internal void AddDBExp(Expression<Func<bool>> expression)
        {
            var b = (BinaryExpression)((LambdaExpression)expression).Body;
            var left = (MemberExpression)b.Left;
            var right = (UnaryExpression)b.Right;
        }


        internal void InternalAdd(FilterCondition condition)
        {
            if (condition == null)
                return;
            switch (_numOfConditions)
            {
                case 0:
                    _singleCondition = condition;
                    _numOfConditions++;
                    break;
                case 1:
                    _filterCollector = new List<FilterCondition>();
                    _filterCollector.Add(_singleCondition);
                    _filterCollector.Add(condition);
                    _singleCondition = null;
                    _numOfConditions++;
                    break;
                default:
                    _filterCollector.Add(condition);
                    break;
            }
            _whenFilterChanged();
        }

        void InternalFilterCollector.Add(FilterCondition condition)
        {
            InternalAdd(condition);
        }
        public void Add(FilterBase filter)
        {

            InternalAdd(filter.GetFilterCondition());
        }
        internal void Add(FilterConditionDelegate cond)
        {
            InternalAdd((FilterCondition)new WizardOfOz.Witch.DataAccess.FiterConditionDelegateBridgeToCondition(cond));
        }

        internal string ToTestString(params Entity[] relevantEntities)
        {

            var x = new FilterConditionBridgeToIFilter(this, new myIdentifierProvider(new HashSet<Entity>(relevantEntities)), false);
            return "Has Filter Debug - display under construction";
        }


        class myIdentifierProvider : IdentifierProvider
        {
            HashSet<Entity> _hasEntity;

            public myIdentifierProvider(HashSet<Entity> hasEntity)
            {
                _hasEntity = hasEntity;
            }



            public bool Contains(ColumnBase column)
            {
                if (column.Entity == null)
                    return false;
                if (_hasEntity.Count == 0)
                    return true;
                return _hasEntity.Contains(column.Entity);
            }
        }

        void FilterCondition.ApplyTo(Filter filter, bool supportWildCard)
        {
            switch (_numOfConditions)
            {
                case 0:
                    return;
                case 1:
                    _singleCondition.ApplyTo(filter, supportWildCard);
                    break;
                default:
                    foreach (var c in _filterCollector)
                    {
                        c.ApplyTo(filter, supportWildCard);
                    }
                    break;

            }
        }




        public void Add(string customFilter, params object[] args)
        {
            ((InternalFilterCollector)this).Add(customFilter, args);
        }
        public void Add(ICustomFilterMember filter)
        {
            Add("{0}", filter);
        }

        void InternalFilterCollector.Add(string where, params object[] columnsAndValuesToFilter)
        {
            InternalAdd(new WrapWhere(where, columnsAndValuesToFilter));
        }
        internal void AddInternal(string where, params WhereMeaningfullItem[] columnsAndValuesToFilter)
        {
            ((InternalFilterCollector)this).Add(where, columnsAndValuesToFilter);
        }


        ComplexFilterCondition ComplexFilterCondition.Or(FilterCondition filter)
        {
            return new OrFilterCondition(this, filter);
        }

        ComplexFilterCondition ComplexFilterCondition.And(FilterCondition filter)
        {
            return new AndFilterCondition(this, filter);
        }

        public bool IsEmpty { get { return _numOfConditions == 0; } }

        internal bool IsEmptyRecursive
        {
            get
            {
                if (IsEmpty) return true;

                var f = new FilterForIsEmptyCheck();
                ApplyTo(f, false);
                return f.IsEmpty;
            }
        }

        class FilterForIsEmptyCheck : Filter
        {
            public bool IsEmpty = true;

            public void AddBetweenCondition(ColumnBase column, ColumnFilterValue from, ColumnFilterValue to)
            {
                IsEmpty = false;
            }

            public void AddEqual(ColumnBase column, ColumnFilterValue to)
            {
                IsEmpty = false;
            }

            public void AddDifferent(ColumnBase column, ColumnFilterValue from)
            {
                IsEmpty = false;
            }

            public void AddStartsWith(ColumnBase column, ColumnFilterValue to)
            {
                IsEmpty = false;
            }

            public void AddGreaterOrEqual(ColumnBase column, ColumnFilterValue to)
            {
                IsEmpty = false;
            }

            public void AddLessOrEqual(ColumnBase column, ColumnFilterValue to)
            {
                IsEmpty = false;
            }

            public void AddWhere(Action<TranslateToGatewayTerms, Action<string>> whereFactory)
            {
                IsEmpty = false;
            }

            public void AddOr(FilterCondition a, FilterCondition b)
            {
                IsEmpty = false;
            }

            public void AddLessThan(ColumnBase column, ColumnFilterValue to)
            {
                IsEmpty = false;
            }

            public void AddGreaterThan(ColumnBase column, ColumnFilterValue to)
            {
                IsEmpty = false;
            }

            public void AddUserCondition(Func<bool> condition)
            {
                IsEmpty = false;
            }

            public void AddLessOrEqualWithWildcard(TextColumn column, Text value, ColumnFilterValue filterItem)
            {
                IsEmpty = false;
            }

            public void AddTrueCondition()
            {

                IsEmpty = false;
            }
        }
        internal FilterCollection CloneWithPreFilter(Entity referenceEntity)
        {
            var fc = referenceEntity?.GetPreFilter();
            if (fc != null)
            {
                var condition = new FilterCollection();
                condition.Add(this);
                condition.Add(fc);
                return condition;
            }
            return this;
        }
        internal FilterCondition CreateFixedFilter(Entity referenceEntity, bool supportWildCard)
        {
            var condition = CloneWithPreFilter(referenceEntity);
            if (condition.IsEmpty)
                return DummyFilterCondition.Instance;
            return new StoredFilter(condition, referenceEntity, supportWildCard).GetInnerFilter();
        }


        /// <summary>
        /// Clears the filter of all it's content
        /// </summary>
        public void Clear()
        {
            _filterCollector = null;
            _singleCondition = null;
            _numOfConditions = 0;
            _whenFilterChanged();
        }

        internal override FilterCondition GetFilterCondition()
        {
            return this;
        }

        internal static bool IsTrue(FilterCondition fc, bool ignoreCase, bool supportWildCard)
        {
            if (fc.IsEmpty)
                return true;
            var result = new WizardOfOz.Witch.DataAccess.FilterOnColumns(RecomputeManager.dummyRowInitializer.Instance, ignoreCase, supportWildCard, DummyIdentifierProvider.Instance);
            fc.ApplyTo(result, supportWildCard);
            return result.GetIsTrue();
        }

        internal UberFilter CreateFixedFilterUberFilter(Entity entity, bool supportWildCardFilter, LookupQuery myQuery)
        {
            return new UberFilter(CloneWithPreFilter(entity), supportWildCardFilter, myQuery, entity);
        }
    }



    class UberFilter
    {




        FilterBuilder _b = new FilterBuilder();
        FilterOnColumns _forTrue;
        Entity _e;
        public UberFilter(FilterCondition filter, bool supportWildCard, LookupQuery myq, Entity e)
        {
            _e = e;


            var ident = myq.GetIdentifier();
            _forTrue = new WizardOfOz.Witch.DataAccess.FilterOnColumns(RecomputeManager.dummyRowInitializer.Instance, false, supportWildCard, DummyIdentifierProvider.Instance);
            if (!filter.IsEmpty)
                using (var f = new FilterBridgeToIFilterConsumer(ident, _b, supportWildCard))
                    filter.ApplyTo(new FixFilterDelegator(myq, new MyFilterDelegator(_forTrue,
                        new FilterRelevanceDecorator(f, ident))), supportWildCard);

        }

        public bool HasTrueCondition { get { return _b.HasTrueCondition; } }
        public bool IsTrue()
        {
            return _forTrue.GetIsTrue();
        }
        public IFilter GetIFilter()
        {
            return _b.GetIFilter();
        }
        public bool OnlyOneRowShouldMatchThisFilter()
        {

            return _b.IsUniqueFilter(_e);
        }
        string _key;
        public string GetCompareKey()
        {
            if (_key != null)
                return _key;
            var fc = new FilterKeyCreator();
            _b.AddTo(fc);
            _key = fc.sb.ToString();
            return _key;
        }

        public HashSet<ColumnBase> GetFilterEqualColumns()
        {

            return _b.GetFilterEqualColumns();
        }
    }

    class FixFilterDelegator : Filter, IdentifierProvider
    {
        LookupQuery _q;
        Filter _a;

        public FixFilterDelegator(LookupQuery q, Filter a)
        {
            _q = q;
            _a = a;
        }

        public void AddBetweenCondition(ColumnBase column, ColumnFilterValue @from, ColumnFilterValue to)
        {
            DoOnColumn(column);
            DoOnfilterItem(@from);
            DoOnfilterItem(to);
            _a.AddBetweenCondition(column, @from, to);
        }

        void DoOnfilterItem(ColumnFilterValue @from)
        {
            @from.FixYourValue();
            @from.SendIdentifierTo(this);
        }

        public bool Contains(ColumnBase column)
        {
            DoOnColumn(column);
            return true;
        }

        void DoOnColumn(ColumnBase column)
        {
            _q.AddColumnIfItsNotThere(column);
        }

        public void AddDifferent(ColumnBase column, ColumnFilterValue @from)
        {
            DoOnColumn(column);
            DoOnfilterItem(@from);
            _a.AddDifferent(column, @from);
        }

        public void AddEqual(ColumnBase column, ColumnFilterValue to)
        {
            DoOnColumn(column);
            DoOnfilterItem(to);
            _a.AddEqual(column, to);
        }

        public void AddGreaterOrEqual(ColumnBase column, ColumnFilterValue to)
        {
            DoOnColumn(column);
            DoOnfilterItem(to);
            _a.AddGreaterOrEqual(column, to);
        }

        public void AddGreaterThan(ColumnBase column, ColumnFilterValue to)
        {
            DoOnColumn(column);
            DoOnfilterItem(to);
            _a.AddGreaterThan(column, to);
        }

        public void AddLessOrEqual(ColumnBase column, ColumnFilterValue to)
        {
            DoOnColumn(column);
            DoOnfilterItem(to);
            _a.AddLessOrEqual(column, to);
        }

        public void AddLessOrEqualWithWildcard(TextColumn column, Text value, ColumnFilterValue filterItem)
        {
            DoOnColumn(column);
            DoOnfilterItem(filterItem);
            _a.AddLessOrEqualWithWildcard(column, value, filterItem);
        }

        public void AddLessThan(ColumnBase column, ColumnFilterValue to)
        {
            DoOnColumn(column);
            DoOnfilterItem(to);
            _a.AddLessThan(column, to);
        }

        public void AddOr(FilterCondition a, FilterCondition b)
        {
            _a.AddOr(new myD(a, this), new myD(b, this));
        }

        class myD : FilterCondition
        {
            FilterCondition _orig;
            FixFilterDelegator _parent;

            public myD(FilterCondition orig, FixFilterDelegator parent)
            {
                _orig = orig;
                _parent = parent;
            }

            public void ApplyTo(Filter filter, bool supportWildCard)
            {
                _orig.ApplyTo(new FixFilterDelegator(_parent._q, filter), supportWildCard);
            }

            public bool IsEmpty { get; private set; }
        }





        public void AddStartsWith(ColumnBase column, ColumnFilterValue to)
        {
            DoOnColumn(column);
            DoOnfilterItem(to);
            _a.AddStartsWith(column, to);
        }

        public void AddTrueCondition()
        {
            _a.AddTrueCondition();
        }

        public void AddUserCondition(Func<bool> condition)
        {
            _a.AddUserCondition(condition);
        }

        public void AddWhere(Action<TranslateToGatewayTerms, Action<string>> whereFactory)
        {
            var r = new List<WhereMeaningfullItem>();
            string result = null;
            whereFactory(item =>
            {
                item.SendIdentifierTo(this);
                var i = item;
                var z = i as ColumnBase;
                if (z != null)
                {
                    var x = z.GetYourColumnFilterValue();
                    x.FixYourValue();
                    i = x;
                }
                r.Add(i);
                return '\0' + (r.Count - 1).ToString() + '\0';
            }, s => { result = s; });

            if (result != null)
            {
                Action<TranslateToGatewayTerms, Action<string>> factory = (terms, action) =>
                {
                    var whereString = result;
                    int i = 0;
                    foreach (var item in r)
                    {
                        whereString = whereString.Replace('\0' + i++.ToString() + '\0',
                            terms(item));
                    }
                    action(whereString);
                };
                _a.AddWhere(factory);
            }
        }
    }

    class MyFilterDelegator : Filter
    {
        Filter _a, _b;


        public MyFilterDelegator(Filter a, Filter b)
        {
            _a = a;
            _b = b;
        }

        public void AddBetweenCondition(ColumnBase column, ColumnFilterValue @from, ColumnFilterValue to)
        {
            _a.AddBetweenCondition(column, @from, to);
            _b.AddBetweenCondition(column, @from, to);
        }






        public void AddDifferent(ColumnBase column, ColumnFilterValue @from)
        {
            _a.AddDifferent(column, @from);
            _b.AddDifferent(column, @from);
        }

        public void AddEqual(ColumnBase column, ColumnFilterValue to)
        {
            _a.AddEqual(column, to);
            _b.AddEqual(column, to);
        }

        public void AddGreaterOrEqual(ColumnBase column, ColumnFilterValue to)
        {
            _a.AddGreaterOrEqual(column, to);
            _b.AddGreaterOrEqual(column, to);
        }

        public void AddGreaterThan(ColumnBase column, ColumnFilterValue to)
        {
            _a.AddGreaterThan(column, to);
            _b.AddGreaterThan(column, to);
        }

        public void AddLessOrEqual(ColumnBase column, ColumnFilterValue to)
        {
            _a.AddLessOrEqual(column, to);
            _b.AddLessOrEqual(column, to);
        }

        public void AddLessOrEqualWithWildcard(TextColumn column, Text value, ColumnFilterValue filterItem)
        {
            _a.AddLessOrEqualWithWildcard(column, value, filterItem);
            _b.AddLessOrEqualWithWildcard(column, value, filterItem);
        }

        public void AddLessThan(ColumnBase column, ColumnFilterValue to)
        {
            _a.AddLessThan(column, to);
            _b.AddLessThan(column, to);
        }

        public void AddOr(FilterCondition a, FilterCondition b)
        {

            _a.AddOr(a, b);
            _b.AddOr(a, b);
        }





        public void AddStartsWith(ColumnBase column, ColumnFilterValue to)
        {
            _a.AddStartsWith(column, to);
            _b.AddStartsWith(column, to);
        }

        public void AddTrueCondition()
        {
            _a.AddTrueCondition();
            _b.AddTrueCondition();
        }

        public void AddUserCondition(Func<bool> condition)
        {
            _a.AddUserCondition(condition);
            _b.AddUserCondition(condition);
        }

        public void AddWhere(Action<TranslateToGatewayTerms, Action<string>> whereFactory)
        {
            _a.AddWhere(whereFactory);
            _b.AddWhere(whereFactory);
        }


    }

    class FilterKeyCreator : IFilterBuilder, IFilterItemSaver
    {
        public StringBuilder sb = new StringBuilder();
        public void AddBetween(ColumnBase column, IFilterItem @from, IFilterItem to)
        {
            sb.Append(column.Name);
            sb.Append("{B ");
            @from.SaveTo(this);
            sb.Append(", ");
            to.SaveTo(this);
            sb.Append("}");
        }

        public void AddEqualTo(ColumnBase column, IFilterItem item)
        {
            sb.Append(column.Name);
            sb.Append("=");
            item.SaveTo(this);
        }

        public void AddDifferentFrom(ColumnBase column, IFilterItem item)
        {
            sb.Append(column.Name);
            sb.Append("<>");
            item.SaveTo(this);
        }

        public void AddStartsWith(ColumnBase column, IFilterItem item)
        {
            sb.Append(column.Name);
            sb.Append("~");
            item.SaveTo(this);
        }

        public void AddGreaterOrEqualTo(ColumnBase column, IFilterItem item)
        {
            sb.Append(column.Name);
            sb.Append(">=");
            item.SaveTo(this);
        }

        public void AddLessOrEqualTo(ColumnBase column, IFilterItem item)
        {
            sb.Append(column.Name);
            sb.Append("<=");
            item.SaveTo(this);
        }

        public void AddLessThan(ColumnBase column, IFilterItem item)
        {
            sb.Append(column.Name);
            sb.Append("<");
            item.SaveTo(this);
        }

        public void AddGreaterThan(ColumnBase column, IFilterItem item)
        {
            sb.Append(column.Name);
            sb.Append(">");
            item.SaveTo(this);
        }

        public void AddWhere(string filterText, params IFilterItem[] formatItems)
        {
            sb.Append(filterText);
            foreach (var ft in formatItems)
            {
                ft.SaveTo(this);
            }
        }

        public void AddOr(IFilter a, IFilter b)
        {
            sb.Append("{");
            a.AddTo(this);
            sb.Append("||");
            b.AddTo(this);
            sb.Append("}");
        }

        public void AddTrueCondition()
        {
            sb.Append("1=1");
        }

        public void AddLessOrEqualWithWildcard(TextColumn column, Text value, IFilterItem filterItem)
        {
            sb.Append(column.Name);
            sb.Append("<=*");
            sb.Append(value);
        }
        public void SaveInt(int value)
        {
            sb.Append(value);
        }

        public void SaveDecimal(decimal value, byte precision, byte scale)
        {
            sb.Append(value);
        }

        public void SaveString(string value, int length, bool fixedWidth)
        {
            sb.Append(value);
        }

        public void SaveAnsiString(string value, int length, bool fixedWidth)
        {
            sb.Append(value);
        }

        public void SaveNull()
        {
            sb.Append("null");
        }

        public void SaveDateTime(DateTime value)
        {
            sb.Append(value);
        }

        public void SaveTimeSpan(TimeSpan value)
        {
            sb.Append(value);
        }

        public void SaveBoolean(bool value)
        {
            sb.Append(value);
        }

        public void SaveByteArray(byte[] value)
        {

            if (value == null)
            {
                sb.Append("null");
                return;
            }

            sb.Append("0x");
            foreach (byte b in value)
            {

                sb.Append(b.ToString("x").PadLeft(2, '0'));
            }

        }

        public void SaveColumn(ColumnBase column)
        {
            sb.Append(column.Name);
        }

        public void SaveEmptyDateTime()
        {
            sb.Append("EmptyDateTime");
        }
    }
    class FilterBuilder : IFilterBuilder, IFilter
    {
        FilterItem _iFilter = FilterItem.Instance;
        internal class FilterItem : IFilter
        {
            public static FilterItem Instance = new FilterItem();
            public virtual void AddTo(IFilterBuilder builder)
            {

            }

            public Junction Add(FilterItem item)
            {
                return new Junction(this, item);
            }
        }

        internal class Junction : FilterItem
        {
            IFilter _a, _b;

            public Junction(IFilter a, IFilter b)
            {
                _a = a;
                _b = b;
            }

            public override void AddTo(IFilterBuilder builder)
            {
                _a.AddTo(builder);
                _b.AddTo(builder);
            }
        }

        bool _hasOr;
        public bool IsUniqueFilter(Data.Entity entity)
        {
            if (_hasOr)
                return false;
            return entity.FilterBasedOnTheseColumnReturnsOneRow(_equalToColumns);
        }
        public bool HasTrueCondition = false;
        HashSet<ColumnBase> _equalToColumns = new HashSet<ColumnBase>();
        class Between : FilterItem
        {
            ColumnBase _col;
            IFilterItem _from, _to;

            public Between(ColumnBase col, IFilterItem @from, IFilterItem to)
            {
                _col = col;
                _from = @from;
                _to = to;
            }
            public override void AddTo(IFilterBuilder builder)
            {
                builder.AddBetween(_col, _from, _to);
            }
        }
        public void AddBetween(ColumnBase column, IFilterItem @from, IFilterItem to)
        {
            _iFilter = _iFilter.Add(new Between(column, @from, to));
        }
        class EqualTo : FilterItem
        {
            ColumnBase _col;
            IFilterItem _to;

            public EqualTo(ColumnBase col, IFilterItem to)
            {
                _col = col;
                _to = to;
            }
            public override void AddTo(IFilterBuilder builder)
            {
                builder.AddEqualTo(_col, _to);
            }
        }
        public void AddEqualTo(ColumnBase column, IFilterItem item)
        {
            _iFilter = _iFilter.Add(new EqualTo(column, item));
            _equalToColumns.Add(column);
        }
        class AddDifferentFromc : FilterItem
        {
            ColumnBase _col;
            IFilterItem _to;

            public AddDifferentFromc(ColumnBase col, IFilterItem to)
            {
                _col = col;
                _to = to;
            }
            public override void AddTo(IFilterBuilder builder)
            {
                builder.AddDifferentFrom(_col, _to);
            }
        }
        public void AddDifferentFrom(ColumnBase column, IFilterItem item)
        {
            _iFilter = _iFilter.Add(new AddDifferentFromc(column, item));
        }
        class AddStartsWithc : FilterItem
        {
            ColumnBase _col;
            IFilterItem _to;

            public AddStartsWithc(ColumnBase col, IFilterItem to)
            {
                _col = col;
                _to = to;
            }
            public override void AddTo(IFilterBuilder builder)
            {
                builder.AddStartsWith(_col, _to);
            }
        }
        public void AddStartsWith(ColumnBase column, IFilterItem item)
        {
            _iFilter = _iFilter.Add(new AddStartsWithc(column, item));
        }

        class AddGreaterOrEqualToc : FilterItem
        {
            ColumnBase _col;
            IFilterItem _to;

            public AddGreaterOrEqualToc(ColumnBase col, IFilterItem to)
            {
                _col = col;
                _to = to;
            }
            public override void AddTo(IFilterBuilder builder)
            {
                builder.AddGreaterOrEqualTo(_col, _to);
            }
        }
        public void AddGreaterOrEqualTo(ColumnBase column, IFilterItem item)
        {
            _iFilter = _iFilter.Add(new AddGreaterOrEqualToc(column, item));
        }
        class AddLessOrEqualToc : FilterItem
        {
            ColumnBase _col;
            IFilterItem _to;

            public AddLessOrEqualToc(ColumnBase col, IFilterItem to)
            {
                _col = col;
                _to = to;
            }
            public override void AddTo(IFilterBuilder builder)
            {
                builder.AddLessOrEqualTo(_col, _to);
            }
        }
        public void AddLessOrEqualTo(ColumnBase column, IFilterItem item)
        {
            _iFilter = _iFilter.Add(new AddLessOrEqualToc(column, item));
        }
        class AddLessThanc : FilterItem
        {
            ColumnBase _col;
            IFilterItem _to;

            public AddLessThanc(ColumnBase col, IFilterItem to)
            {
                _col = col;
                _to = to;
            }
            public override void AddTo(IFilterBuilder builder)
            {
                builder.AddLessThan(_col, _to);
            }
        }
        public void AddLessThan(ColumnBase column, IFilterItem item)
        {
            _iFilter = _iFilter.Add(new AddLessThanc(column, item));
        }
        class AddGreaterThanc : FilterItem
        {
            ColumnBase _col;
            IFilterItem _to;

            public AddGreaterThanc(ColumnBase col, IFilterItem to)
            {
                _col = col;
                _to = to;
            }
            public override void AddTo(IFilterBuilder builder)
            {
                builder.AddGreaterThan(_col, _to);
            }
        }
        public void AddGreaterThan(ColumnBase column, IFilterItem item)
        {
            _iFilter = _iFilter.Add(new AddGreaterThanc(column, item));
        }
        class AddWherec : FilterItem
        {
            string _filterText;
            IFilterItem[] _formatItems;

            public AddWherec(string filterText, IFilterItem[] formatItems)
            {
                _filterText = filterText;
                _formatItems = formatItems;
            }

            public override void AddTo(IFilterBuilder builder)
            {
                builder.AddWhere(_filterText, _formatItems);
            }
        }

        public void AddWhere(string filterText, params IFilterItem[] formatItems)
        {
            _iFilter = _iFilter.Add(new AddWherec(filterText, formatItems));
        }

        class Orc : FilterItem
        {
            FilterItem _a, _b;

            public Orc(FilterItem a, FilterItem b)
            {
                _a = a;
                _b = b;
            }
            public override void AddTo(IFilterBuilder builder)
            {
                builder.AddOr(_a, _b);
            }
        }

        public void AddOr(IFilter a, IFilter b)
        {
            _hasOr = true;
            var fba = new FilterBuilder();
            var fbb = new FilterBuilder();
            a.AddTo(fba);
            b.AddTo(fbb);
            if (fba.HasTrueCondition || fbb.HasTrueCondition)
                HasTrueCondition = true;


            _iFilter = _iFilter.Add(new Orc(fba._iFilter, fbb._iFilter));
        }

        class AddTrueConditionc : FilterItem
        {
            public static AddTrueConditionc Instance = new AddTrueConditionc();
            public override void AddTo(IFilterBuilder builder)
            {
                builder.AddTrueCondition();
            }
        }

        public void AddTrueCondition()
        {
            HasTrueCondition = true;
            _iFilter = _iFilter.Add(AddTrueConditionc.Instance);
        }
        class AddLessOrEqualWithWildcardc : FilterItem
        {
            TextColumn _col;
            IFilterItem _to;
            Text _value;

            public AddLessOrEqualWithWildcardc(TextColumn col, IFilterItem to, Text value)
            {
                _col = col;
                _to = to;
                _value = value;
            }
            public override void AddTo(IFilterBuilder builder)
            {
                builder.AddLessOrEqualWithWildcard(_col, _value, _to);
            }
        }
        public void AddLessOrEqualWithWildcard(TextColumn column, Text value, IFilterItem filterItem)
        {
            _iFilter = _iFilter.Add(new AddLessOrEqualWithWildcardc(column, filterItem, value));
        }

        public IFilter GetIFilter()
        {
            return _iFilter;

        }

        public HashSet<ColumnBase> GetFilterEqualColumns()
        {
            return _equalToColumns;
        }

        public void AddTo(IFilterBuilder builder)
        {
            _iFilter.AddTo(builder);
        }
    }
}

namespace Firefly.Box.Data
{
    class WrapWhere : FilterCondition
    {
        string _where;
        object[] _columnsAndValues;
        public WrapWhere(string where, params object[] columnsAndValues)
        {
            _where = where;
            _columnsAndValues = columnsAndValues;
        }
        public bool IsEmpty { get { return false; } }
        public void ApplyTo(Filter filter, bool supportWildCard)
        {

            filter.AddWhere((terns, andSendTo) =>
            {
                var r = Translate(terns, _where, _columnsAndValues).TrimEnd(' ');
                if (r.Length > 0)
                    andSendTo("(" + r + ")");
            });

        }
        static string Translate(TranslateToGatewayTerms terms, string text, object[] args)
        {
            var result = new string[args.Length];
            for (int i = 0; i < args.Length; i++)
            {
                var x = args[i] as ICustomFilterMember;
                if (x != null)
                    x.SendFilterTo((filter, args2) => result[i] = Translate(terms, filter, args2));
                else result[i] = terms(args[i] as WhereMeaningfullItem ?? new NormalValueMeaningfullItem(args[i]));
            }
            if (result.Length == 0)
                return text;
            //return new FormatParser(text).ToString(result);
            return string.Format(text.Replace("{{", "{{{{").Replace("}}", "}}}}"), result);
        }

        class NormalValueMeaningfullItem : WhereMeaningfullItem
        {
            object _o;
            public NormalValueMeaningfullItem(object o)
            {
                _o = o;
            }
            public ColumnBase SendIdentifierTo(IdentifierProvider provider)
            {
                return null;
            }
            class myFilterItemSaver : IFilterItemSaver
            {
                IValueSaver _source;

                public myFilterItemSaver(IValueSaver source)
                {
                    _source = source;
                }

                public void SaveInt(int value)
                {
                    _source.SaveInt(value);
                }

                public void SaveDecimal(decimal value, byte precision, byte scale)
                {
                    _source.SaveDecimal(value, precision, scale);
                }

                public void SaveString(string value, int length, bool fixedWidth)
                {
                    _source.SaveString(value, length, fixedWidth);
                }

                public void SaveAnsiString(string value, int length, bool fixedWidth)
                {
                    _source.SaveAnsiString(value, length, fixedWidth);
                }

                public void SaveNull()
                {
                    _source.SaveNull();
                }

                public void SaveDateTime(DateTime value)
                {
                    _source.SaveDateTime(value);
                }

                public void SaveTimeSpan(TimeSpan value)
                {
                    _source.SaveTimeSpan(value);
                }

                public void SaveBoolean(bool value)
                {
                    _source.SaveBoolean(value);
                }

                public void SaveByteArray(byte[] value)
                {
                    _source.SaveByteArray(value);
                }

                public void SaveColumn(ColumnBase column)
                {
                    throw new NotImplementedException();
                }

                public void SaveEmptyDateTime()
                {
                    _source.SaveEmptyDateTime();
                }
            }

            public void SaveYourValueToDb(IValueSaver handler)
            {
                var i = _o as IFilterItem;
                if (i != null)
                    i.SaveTo(new myFilterItemSaver(handler));
                else
                {
                    Number n = 0;
                    if (Number.TryCast(_o, out n))
                    {
                        n.SaveTo(handler);
                        return;
                    }
                    Date d;
                    if (Date.TryCast(_o, out d))
                    {
                        DateColumn.SaveDateToDb(d, handler);
                        return;
                    }
                    var s = _o.ToString();
                    handler.SaveString(s, s.Length, false);
                }
            }


            public void SaveTo(IFilterItemSaver saver)
            {
                SaveYourValueToDb(saver);
            }
        }
    }
}

namespace WizardOfOz.Witch.DataAccess
{
    class OrFilterCondition : Firefly.Box.Data.Advanced.FilterBase, ComplexFilterCondition
    {
        FilterCondition _a, _b;
        public OrFilterCondition(FilterCondition a, FilterCondition b)
        {
            _a = a;
            _b = b;
        }
        public bool IsEmpty { get { return false; } }
        public ComplexFilterCondition Or(FilterCondition filter)
        {
            return new OrFilterCondition(this, filter);
        }

        public ComplexFilterCondition And(FilterCondition filter)
        {
            return new AndFilterCondition(this, filter);
        }

        public new void ApplyTo(Filter filter, bool supportWildCard)
        {
            filter.AddOr(_a, _b);
        }

        internal override FilterCondition GetFilterCondition()
        {
            return this;
        }
    }
    class AndFilterCondition : Firefly.Box.Data.Advanced.FilterBase, ComplexFilterCondition
    {
        FilterCondition _a, _b;
        public AndFilterCondition(FilterCondition a, FilterCondition b)
        {
            _a = a;
            _b = b;
        }
        public bool IsEmpty { get { return false; } }
        public ComplexFilterCondition Or(FilterCondition filter)
        {
            return new OrFilterCondition(this, filter);
        }

        public ComplexFilterCondition And(FilterCondition filter)
        {
            return new AndFilterCondition(this, filter);
        }

        public new void ApplyTo(Filter filter, bool supportWildCard)
        {
            _a.ApplyTo(filter, supportWildCard);
            _b.ApplyTo(filter, supportWildCard);
        }

        internal override FilterCondition GetFilterCondition()
        {
            return this;
        }
    }
    delegate void FilterConditionDelegate(Filter filter, bool supportWildCard);
    class FiterConditionDelegateBridgeToCondition : Firefly.Box.Data.Advanced.FilterBase, FilterCondition
    {
        FilterConditionDelegate _del;
        public FiterConditionDelegateBridgeToCondition(FilterConditionDelegate del)
        {
            _del = del;

        }
        public new void ApplyTo(Filter filter, bool supportWildCard)
        {
            _del.Invoke(filter, supportWildCard);
        }
        public bool IsEmpty { get { return false; } }
        internal override FilterCondition GetFilterCondition()
        {
            return this;
        }
    }

    interface ComplexFilterCondition : FilterCondition
    {
        ComplexFilterCondition Or(FilterCondition filter);
        ComplexFilterCondition And(FilterCondition filter);
    }

    interface FilterCondition
    {
        void ApplyTo(Filter filter, bool supportWildCard);
        bool IsEmpty { get; }
    }
    class DummyFilterCondition : FilterCondition
    {
        public static FilterCondition Instance = new DummyFilterCondition();
        public void ApplyTo(Filter filter, bool supportWildCard)
        {

        }

        public bool IsEmpty { get { return true; } }
    }

    interface InternalFilterCollector
    {
        void Add(FilterCondition condition);
        void Add(string where, params object[] columnsAndValuesToFilter);
    }
}
