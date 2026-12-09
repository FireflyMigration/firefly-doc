using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Firefly.Box.Data.Advanced;

namespace Firefly.Box.Data.DataProvider
{
    public class IRowsReaderProviderBridgeToNormalReader : IRowsProvider
    {
        Func<IFilter, Sort, IRowsReader> _provideRows;
        Func<IRow, ColumnBase, IValue> _provideValueForRow;
        IFilter _filter;
        Sort _sort;
        Sort _originalSort;
        Entity _entity;
        public IRowsReaderProviderBridgeToNormalReader(Firefly.Box.Data.Entity entity, IFilter filter, Sort sort, Func<IFilter, Sort, IRowsReader> provideRows, Func<IRow, ColumnBase, IValue> provideValueForRow)
        {
            _entity = entity;
            _provideValueForRow = provideValueForRow;

            _provideRows = provideRows;
            _filter = filter;
            _sort = sort;
            _originalSort = sort;
            if (!_sort.Unique)
            {
                _sort = _sort.Clone();

                Sort shortUniqueIndex = null;
                foreach (var index in entity.Indexes)
                {
                    if (index.Unique && (shortUniqueIndex == null || index.Segments.Count < shortUniqueIndex.Segments.Count))
                    {
                        shortUniqueIndex = index;
                    }
                }
                if (shortUniqueIndex != null)
                {

                    foreach (var item in shortUniqueIndex.Segments)
                    {
                        if (!_sort.Segments.Contains(item.Column))
                            _sort.Segments.Add(item);
                    }
                }
                else
                {
                    foreach (var col in entity.PrimaryKeyColumns)
                    {
                        if (!_sort.Segments.Contains(col))
                            _sort.Segments.Add(col);
                    }
                }
                _sort.Unique = true;
            }
        }

        public IRowsReader FromStart()
        {
            return _provideRows(_filter, GetSort(_sort, false));
        }

        public IRowsReader From(IFilter filter, bool reverse)
        {
            return _provideRows(new FilterThatExtendsTillTheEnd(_originalSort.Segments, _filter, filter, reverse ? !_originalSort.Reversed : _originalSort.Reversed), GetSortIgnoreOriginalReverse(reverse));
        }

        public IRowsReader From(IRow row, bool reverse)
        {
            return RowsAfterProvider(row, reverse, _filter, _sort, _provideRows, _provideValueForRow, true);

        }

        private IRowsReader RowsAfterProvider(IRow row, bool reverse, IFilter _filter, Sort _sort, Func<IFilter, Sort, IRowsReader> _provideRows, Func<IRow, ColumnBase, IValue> _provideValueForRow, bool fromRow)
        {
            var far = new FilterAfterRow(_filter, _sort.Segments, reverse ? !_sort.Reversed : _sort.Reversed, x => _provideValueForRow(row, x), fromRow, col =>
            col.Entity != _entity // not perfect but should be enough for now
            );
            //return _provideRows(far, GetSort(_sort, reverse));
            return far.ProvideRowsReader(f => _provideRows(f, GetSort(_sort, reverse)));
        }

        Sort GetSortIgnoreOriginalReverse(bool newReverse)
        {
            if (!newReverse)
                return _sort;
            var s = _sort.Clone();
            s.Reversed = !s.Reversed;
            return s;
            /*
            if (_sort.Reversed == newReverse) return _sort;
            var s = SQLDataProviderHelper.Duplicate(_sort);
            s.Reversed = newReverse;
            return s;*/
        }

        static Sort GetSort(Sort _sort, bool reverse)
        {
            if (!reverse)
                return _sort;
            var s = _sort;
            s = s.Clone();
            s.Reversed = !s.Reversed;
            return s;
        }
        public IRowsReader After(IRow row, bool reverse)
        {
            return RowsAfterProvider(row, reverse, _filter, _sort, _provideRows, _provideValueForRow, false);
        }
        class FilterJoiner : IFilter
        {
            IFilter[] _filters;

            public FilterJoiner(params IFilter[] filters)
            {
                _filters = filters;
            }

            public void AddTo(IFilterBuilder builder)
            {
                foreach (var f in _filters)
                {
                    f.AddTo(builder);
                }
            }
        }
        public IRowsReader Find(IFilter filter, bool reverse)
        {
            return _provideRows(new FilterJoiner(_filter, filter), GetSort(_sort, reverse));
        }

        public IRowsReader FromEnd()
        {
            return _provideRows(_filter, GetSort(_sort, true));
        }

    }
    class FilterAfterRow : IFilter
    {
        IFilter _filter;
        IEnumerable<SortSegment> _sortSegments;
        bool _reverse;
        Func<ColumnBase, IValue> _provideValueForRow;

        internal IRowsReader ProvideRowsReader(Func<IFilter, IRowsReader> provideRows)
        {
            var l = new List<IFilter>();
            this.BuildTheFilters(new DummyFilterBuilder(), f => l.Insert(0, f));
            if (l.Count == 0)
                return provideRows(_filter);
            return new myRowsReader(l.GetEnumerator(), provideRows, this);

        }
        class AndFilter : IFilter
        {
            IFilter _a;
            IFilter _b;
            public AndFilter(IFilter a, IFilter b)
            {
                _a = a;
                _b = b;
            }

            public void AddTo(IFilterBuilder builder)
            {
                _a.AddTo(builder);
                _b.AddTo(builder);
            }
        }
        class DummyFilterBuilder : IFilterBuilder
        {
            public void AddBetween(ColumnBase column, IFilterItem from, IFilterItem to)
            {
            }

            public void AddDifferentFrom(ColumnBase column, IFilterItem item)
            {
            }

            public void AddEqualTo(ColumnBase column, IFilterItem item)
            {
            }

            public void AddGreaterOrEqualTo(ColumnBase column, IFilterItem item)
            {
            }

            public void AddGreaterThan(ColumnBase column, IFilterItem item)
            {
            }

            public void AddLessOrEqualTo(ColumnBase column, IFilterItem item)
            {
            }

            public void AddLessOrEqualWithWildcard(Firefly.Box.Data.TextColumn column, Text value, IFilterItem filterItem)
            {
            }

            public void AddLessThan(ColumnBase column, IFilterItem item)
            {
            }

            public void AddOr(IFilter a, IFilter b)
            {
            }

            public void AddStartsWith(ColumnBase column, IFilterItem item)
            {
            }

            public void AddTrueCondition()
            {
            }

            public void AddWhere(string filterText, params IFilterItem[] formatItems)
            {
            }
        }
        class myRowsReader : IRowsReader
        {
            IRowsReader _originalReader;
            IEnumerator<IFilter> _orFilters;
            Func<IFilter, IRowsReader> _provideRows;
            FilterAfterRow _parent;
            public myRowsReader(IEnumerator<IFilter> orFilters, Func<IFilter, IRowsReader> provideRows, FilterAfterRow parent)
            {
                _orFilters = orFilters;
                _provideRows = provideRows;
                _parent = parent;
                _orFilters.MoveNext();
                _originalReader = _provideRows(new AndFilter(_parent._filter, _orFilters.Current));
            }
            bool _done = false;

            public void Dispose()
            {
                if (_originalReader != null)
                    _originalReader.Dispose();
            }

            public IRow GetJoinedRow(Firefly.Box.Data.Entity e, IRowStorage c)
            {
                return _originalReader.GetJoinedRow(e, c);
            }

            public IRow GetRow(IRowStorage c)
            {
                return _originalReader.GetRow(c);
            }

            public bool Read()
            {
                if (_done)
                    return false;
                bool foundRows = false;
                while (!(foundRows = _originalReader.Read()))
                {

                    if (!_orFilters.MoveNext())
                    {
                        _done = true;

                        return false;
                    }
                    if (_originalReader != null)
                    {
                        _originalReader.Dispose();
                    }
                    _originalReader = _provideRows(new AndFilter(_parent._filter, _orFilters.Current));
                }
                return true;
            }
        }

        bool _fromRow;


        public FilterAfterRow(IFilter filter, IEnumerable<SortSegment> sortSegments, bool reverse, Func<ColumnBase, IValue> provideValueForRow,
            bool fromRow, Func<ColumnBase, bool> isFromOuterJoin)
        {
            _filter = filter;
            _sortSegments = sortSegments;
            _reverse = reverse;
            _provideValueForRow = provideValueForRow;
            _fromRow = fromRow;
            _isFromOuterJoin = isFromOuterJoin;
        }



        class SegmentFilter : IFilter
        {
            IEnumerable<ColumnBase> _equalColumn;
            ColumnBase _column;
            IValue _value;
            bool _greaterThen;
            Func<ColumnBase, IValue> _provideValueForRow;
            bool _fromOuterJoin;
            public SegmentFilter(IEnumerable<ColumnBase> equalColumn, ColumnBase column, IValue value, bool greaterThen, Func<ColumnBase, IValue> provideValueForRow, bool fromOuterJoin)
            {
                _fromOuterJoin = fromOuterJoin;
                _value = value;
                _equalColumn = equalColumn;
                _column = column;
                _greaterThen = greaterThen;
                _provideValueForRow = provideValueForRow;
            }

            public void AddTo(IFilterBuilder builder)
            {
                foreach (var columnBase in _equalColumn)
                {
                    builder.AddEqualTo(columnBase, new FilterItemBridgeToIValue(_provideValueForRow(columnBase)));
                }
                var n = new CheckNull();
                _value.SaveTo(n);

                if (n.Null)
                {
                    var nullsLast = false; // Need to add support for Oracle & DB2 which are "nulls last"
                    var includeNonNullValues = _greaterThen ^ nullsLast;
                    if (!includeNonNullValues)
                    {
                        if (_allowEqualRow)
                            builder.AddWhere("{0} is null", _column);
                        else
                            builder.AddWhere("1=0");
                    }
                    else if (!_allowEqualRow)
                        builder.AddWhere("{0} is not null", _column);
                }
                else
                {
                    {
                        var value = new FilterItemBridgeToIValue(_value);
                        var dc = _column as DateColumn;

                        if (_greaterThen)
                        {
                            if (_allowEqualRow)
                                builder.AddGreaterOrEqualTo(_column, value);
                            else
                                builder.AddGreaterThan(_column, value);
                        }
                        else
                        {
                            IFilter z = new LessOrEqualTo(_column, value, _allowEqualRow);
                            if (_column.AllowNull || _fromOuterJoin)
                            {
                                builder.AddOr(new IsNullFilter(_column), z);
                            }
                            else
                                z.AddTo(builder);

                        }

                    }









                }
            }

            class LessOrEqualTo : IFilter
            {
                ColumnBase _column;
                IFilterItem _value;
                bool _allowEqualRow;

                public LessOrEqualTo(ColumnBase column, IFilterItem value, bool allowEqualRow)
                {
                    _column = column;
                    _value = value;
                    _allowEqualRow = allowEqualRow;
                }

                public void AddTo(IFilterBuilder builder)
                {
                    if (_allowEqualRow)
                        builder.AddLessOrEqualTo(_column, _value);
                    else
                        builder.AddLessThan(_column, _value);
                }
            }
            class IsNullFilter : IFilter, IFilterItem
            {
                ColumnBase _column;

                public IsNullFilter(ColumnBase column)
                {
                    _column = column;
                }

                public void AddTo(IFilterBuilder builder)
                {
                    builder.AddEqualTo(_column, this);
                }

                public bool IsAColumn()
                {
                    return false;
                }

                public void SaveTo(IFilterItemSaver saver)
                {
                    saver.SaveNull();
                }
            }


            bool _allowEqualRow;
            public void AllowEqualRow()
            {
                _allowEqualRow = true;
            }
        }
        class OrFilter : IFilter
        {
            IFilter _left;
            IFilter _right;

            public OrFilter(IFilter left, IFilter right)
            {
                _left = left;
                _right = right;
            }
            public void AddTo(IFilterBuilder builder)
            {
                builder.AddOr(_left, _right);
            }
        }
        class CheckNull : IValueSaver
        {
            public bool Null = false;
            public void SaveInt(int value)
            {
            }

            public void SaveDecimal(decimal value, byte precision, byte scale)
            {
            }

            public void SaveString(string value, int length, bool fixedWidth)
            {
            }

            public void SaveAnsiString(string value, int length, bool fixedWidth)
            {

            }

            public void SaveNull()
            {
                Null = true;
            }

            public void SaveDateTime(DateTime value)
            {
            }

            public void SaveTimeSpan(TimeSpan value)
            {

            }

            public void SaveBoolean(bool value)
            {
            }

            public void SaveByteArray(byte[] value)
            {
            }

            public void SaveEmptyDateTime()
            {

            }
        }
        public void AddTo(IFilterBuilder builder)
        {
            IFilter f = null;
            BuildTheFilters(builder, ff =>
            {
                f = f == null ? (IFilter)ff : new OrFilter(f, ff);
            });
            if (f != null)
                f.AddTo(builder);
        }
        Func<ColumnBase, bool> _isFromOuterJoin;
        private void BuildTheFilters(IFilterBuilder builder, Action<IFilter> sendFilter)
        {
            var eq = new CollectEqualToColumnsFilterBuilderDelegate(builder);
            _filter.AddTo(eq);
            var previousColumns = new List<ColumnBase>();

            SegmentFilter lastSegmentFilter = null;
            foreach (var segment in _sortSegments)
            {
                if (!segment.Column.ExcludeFromDbWhere && !eq.HasEqualToFilter(segment.Column))
                {

                    var tc = segment.Column as TimeColumn;
                    if (tc != null && tc.DateColumnForDateTimeStorage != null)
                        continue;
                    var v = _provideValueForRow(segment.Column);
                    if (v == null) continue;
                    lastSegmentFilter = new SegmentFilter(previousColumns.ToArray(), segment.Column, v,
                        segment.Direction ==
                        (_reverse ? SortDirection.Descending : SortDirection.Ascending)
                        , _provideValueForRow, _isFromOuterJoin(segment.Column));
                    sendFilter(lastSegmentFilter);
                    previousColumns.Add(segment.Column);
                }
            }
            if (_fromRow && lastSegmentFilter != null)
                lastSegmentFilter.AllowEqualRow();

        }

        class DummyFilter : IFilter
        {
            public void AddTo(IFilterBuilder builder)
            {

            }
        }
    }

    internal class CollectEqualToColumnsFilterBuilderDelegate : IFilterBuilder
    {
        private IFilterBuilder builder;

        public CollectEqualToColumnsFilterBuilderDelegate(IFilterBuilder builder)
        {
            this.builder = builder;
        }
        HashSet<ColumnBase> _equalToColumns = new HashSet<ColumnBase>();
        public void AddBetween(ColumnBase column, IFilterItem from, IFilterItem to)
        {
            builder.AddBetween(column, from, to);
        }

        public bool HasEqualToFilter(ColumnBase cc)
        {
            return _equalToColumns.Contains(cc);
        }
        public void AddDifferentFrom(ColumnBase column, IFilterItem item)
        {
            builder.AddDifferentFrom(column, item);
        }

        public void AddEqualTo(ColumnBase column, IFilterItem item)
        {
            _equalToColumns.Add(column);
            builder.AddEqualTo(column, item);
        }

        public void AddGreaterOrEqualTo(ColumnBase column, IFilterItem item)
        {
            builder.AddGreaterOrEqualTo(column, item);
        }

        public void AddGreaterThan(ColumnBase column, IFilterItem item)
        {
            builder.AddGreaterThan(column, item);
        }

        public void AddLessOrEqualTo(ColumnBase column, IFilterItem item)
        {
            builder.AddLessOrEqualTo(column, item);
        }

        public void AddLessOrEqualWithWildcard(Firefly.Box.Data.TextColumn column, Text value, IFilterItem filterItem)
        {
            builder.AddLessOrEqualWithWildcard(column, value, filterItem);
        }

        public void AddLessThan(ColumnBase column, IFilterItem item)
        {
            builder.AddLessThan(column, item);
        }

        public void AddOr(IFilter a, IFilter b)
        {
            builder.AddOr(a, b);
        }

        public void AddStartsWith(ColumnBase column, IFilterItem item)
        {
            builder.AddStartsWith(column, item);
        }

        public void AddTrueCondition()
        {
            builder.AddTrueCondition();
        }

        public void AddWhere(string filterText, params IFilterItem[] formatItems)
        {
            builder.AddWhere(filterText, formatItems);
        }
    }

    class FilterThatExtendsTillTheEnd : IFilter
    {
        Dictionary<ColumnBase, bool> _sortedColumns = new Dictionary<ColumnBase, bool>();
        IFilter _fixedFilter;
        IFilter _condition;

        public FilterThatExtendsTillTheEnd(IEnumerable<SortSegment> sortSegments, IFilter fixedFilter, IFilter condition, bool reversed)
        {
            _fixedFilter = fixedFilter;

            foreach (var segment in sortSegments)
            {
                _sortedColumns.Add(segment.Column, segment.Direction == (!reversed ? SortDirection.Descending : SortDirection.Ascending));
            }
            _condition = condition;
        }
        class myFilter : IFilter, IFilterBuilder
        {
            Dictionary<ColumnBase, bool> _sortedColumns = new Dictionary<ColumnBase, bool>();

            IFilterBuilder _filter;
            IFilter _condition;
            public myFilter(Dictionary<ColumnBase, bool> sortedColumns, IFilter condition)
            {
                _sortedColumns = sortedColumns;
                _condition = condition;
            }
            public void AddBetween(ColumnBase column, IFilterItem from, IFilterItem to)
            {

                if (_sortedColumns.ContainsKey(column))
                {
                    if (_sortedColumns[column])
                        AddLessOrEqualTo(column, to);
                    else
                        AddGreaterOrEqualTo(column, from);
                }
                else
                    _filter.AddBetween(column, from, to);
            }

            public void AddEqualTo(ColumnBase column, IFilterItem item)
            {
                if (_sortedColumns.ContainsKey(column))
                {
                    if (!_sortedColumns[column])
                        AddGreaterOrEqualTo(column, item);
                    else
                        AddLessOrEqualTo(column, item);
                }
                else
                    _filter.AddEqualTo(column, item);
            }

            public void AddDifferentFrom(ColumnBase column, IFilterItem item)
            {
                _filter.AddDifferentFrom(column, item);
            }

            public void AddStartsWith(ColumnBase column, IFilterItem item)
            {
                if (_sortedColumns.ContainsKey(column))
                {
                    if (!_sortedColumns[column])
                        AddGreaterOrEqualTo(column, item);
                    else
                    {
                        var tc = column as TextColumn;
                        if (tc != null)
                        {
                            var x = new myFilterItemSaverForStartsWith(tc);
                            item.SaveTo(x);
                            if (x.Result != "")
                                AddLessOrEqualWithWildcard(tc, x.Result, item);
                            else
                                AddLessOrEqualTo(column, item);
                        }
                    }
                }
                else
                    _filter.AddStartsWith(column, item);
            }

            class myFilterItemSaverForStartsWith : IFilterItemSaver
            {
                TextColumn _tc;
                public myFilterItemSaverForStartsWith(TextColumn tc)
                {
                    _tc = tc;
                }

                public string Result = "";
                public void SaveAnsiString(string value, int length, bool fixedWidth)
                {
                    Result = value;
                }

                public void SaveBoolean(bool value)
                {
                }

                public void SaveByteArray(byte[] value)
                {
                    Result = _tc.Value;
                }

                public void SaveColumn(ColumnBase column)
                {
                }

                public void SaveDateTime(DateTime value)
                {
                }

                public void SaveDecimal(decimal value, byte precision, byte scale)
                {
                }

                public void SaveEmptyDateTime()
                {
                }

                public void SaveInt(int value)
                {
                }

                public void SaveNull()
                {
                }

                public void SaveString(string value, int length, bool fixedWidth)
                {
                    Result = value;
                }

                public void SaveTimeSpan(TimeSpan value)
                {
                }
            }

            public void AddGreaterOrEqualTo(ColumnBase column, IFilterItem item)
            {
                if (!_sortedColumns.ContainsKey(column) || !_sortedColumns[column])
                    _filter.AddGreaterOrEqualTo(column, item);
            }

            public void AddLessOrEqualTo(ColumnBase column, IFilterItem item)
            {
                if (!_sortedColumns.ContainsKey(column) || _sortedColumns[column])
                    _filter.AddLessOrEqualTo(column, item);
            }

            public void AddWhere(string filterText, params IFilterItem[] formatItems)
            {
                _filter.AddWhere(filterText, formatItems);
            }


            public void AddOr(IFilter a, IFilter b)
            {
                _filter.AddOr(new myFilter(_sortedColumns, a), new myFilter(_sortedColumns, b));
            }

            public void AddLessThan(ColumnBase column, IFilterItem item)
            {
                if (!_sortedColumns.ContainsKey(column) || _sortedColumns[column])
                    _filter.AddLessThan(column, item);
            }

            public void AddGreaterThan(ColumnBase column, IFilterItem item)
            {
                if (!_sortedColumns.ContainsKey(column) || !_sortedColumns[column])
                    _filter.AddGreaterThan(column, item);
            }

            public void AddTrueCondition()
            {
                _filter.AddTrueCondition();
            }

            public void AddLessOrEqualWithWildcard(Firefly.Box.Data.TextColumn column, Text value, IFilterItem filterItem)
            {
                if (!_sortedColumns.ContainsKey(column) || _sortedColumns[column])
                    _filter.AddLessOrEqualWithWildcard(column, value, filterItem);
            }


            public void AddTo(IFilterBuilder builder)
            {
                _filter = builder;
                _condition.AddTo(this);
            }





        }
        public void AddTo(IFilterBuilder builder)
        {
            _fixedFilter.AddTo(builder);
            new myFilter(_sortedColumns, _condition).AddTo(builder);
        }
    }


    public class FilterItemBridgeToIValue : IFilterItem
    {
        IValue _value;

        public FilterItemBridgeToIValue(IValue value)
        {
            _value = value;
        }

        public void SaveTo(IFilterItemSaver saver)
        {
            _value.SaveTo(saver);
        }
        public bool IsAColumn()
        {
            return false;
        }
    }

}