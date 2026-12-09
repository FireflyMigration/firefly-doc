using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Firefly.Box.Data.DataAccess
{
    class IFilterBuilderDateTimeFixer : IFilterBuilder, IDisposable
    {

        IFilterBuilder _filterBuilder;

        public IFilterBuilderDateTimeFixer(IFilterBuilder filterBuilder)
        {
            _filterBuilder = filterBuilder;
        }


        bool IsAValue(IFilterItem item)
        {

            return !item.IsAColumn();
        }







        class ComboContainer
        {
            Firefly.Box.Data.DateColumn _dateColumn;
            Firefly.Box.Data.TimeColumn _timeColumn;

            string _timeOp;
            DateTime _timeVal;
            DateTime _toTimeVal;
            string _dateOp;
            DateTime _dateVal;
            DateTime _toDateVal;


            public ComboContainer(Firefly.Box.Data.DateColumn dateColumn)
            {
                _dateColumn = dateColumn;
            }

            bool _hasIvalidTime;


            public void Time(Firefly.Box.Data.TimeColumn column, DateTime dateTime, string op, bool hasInvalidTime)
            {
                _hasIvalidTime = hasInvalidTime;
                switch (_timeOp)
                {
                    case null:
                        _timeColumn = column;
                        _timeOp = op;
                        _timeVal = dateTime;
                        return;
                    case ">=":
                        if (op == "<=")
                        {
                            _timeOp = "BB";
                            _toTimeVal = dateTime;
                            return;
                        }
                        break;
                    case "<=":
                        if (op == ">=")
                        {
                            _timeOp = "BB";
                            _toTimeVal = _timeVal;
                            _timeVal = dateTime;
                            return;
                        }
                        break;
                }
                throw new InvalidOperationException("Can't add another datetime filter to " + column.Name + " " +
                                                    _timeOp + " - " + op);

            }

            public bool Date(DateTime dateTime, string op)
            {
                switch (_dateOp)
                {
                    case null:
                        _dateOp = op;
                        _dateVal = dateTime;
                        return true;
                    case ">=":
                        if (op == "<=")
                        {
                            _dateOp = "BB";
                            _toDateVal = dateTime;
                            return true;
                        }
                        break;
                    case "<=":
                        if (op == ">=")
                        {
                            _dateOp = "BB";
                            _toDateVal = _dateVal;
                            _dateVal = dateTime;
                            return true;
                        }
                        break;
                }
                return false;
            }

            public void ApplyTo(IFilterBuilder builder)
            {
                var start = new DateTimeFilterItem(_dateVal);
                var end = new DateTimeFilterItem(_dateVal.AddSeconds(86399));

                var dateAndTimeTogether = new DateTimeFilterItem(
                    _dateVal.AddSeconds((_timeVal - DateTime.MinValue).TotalSeconds));
                if (_dateOp == _timeOp)
                {
                    switch (_dateOp)
                    {
                        case "=":
                            builder.AddEqualTo(_dateColumn,
                                               dateAndTimeTogether);
                            return;
                        case ">=":
                            builder.AddGreaterOrEqualTo(_dateColumn,
                                                        dateAndTimeTogether);
                            return;
                        case "<=":
                            builder.AddLessOrEqualTo(_dateColumn,
                                                     dateAndTimeTogether);
                            return;
                        case "<>":
                            builder.AddDifferentFrom(_dateColumn,
                                                     dateAndTimeTogether);
                            return;
                        case ">":
                            builder.AddGreaterThan(_dateColumn,
                                                   dateAndTimeTogether);
                            return;
                        case "<":
                            builder.AddLessThan(_dateColumn,
                                                dateAndTimeTogether);
                            return;
                    }
                }
                if (_dateOp == "=")
                {
                    switch (_timeOp)
                    {
                        case "BB":
                            builder.AddBetween(_dateColumn, dateAndTimeTogether,
                                               new DateTimeFilterItem(
                                                   _dateVal.AddSeconds((_toTimeVal - DateTime.MinValue).TotalSeconds)));
                            return;
                        case ">=":
                            builder.AddGreaterOrEqualTo(_dateColumn, dateAndTimeTogether);
                            builder.AddLessOrEqualTo(_dateColumn, end);
                            return;
                        case "<=":
                            builder.AddBetween(_dateColumn, start, dateAndTimeTogether);
                            return;
                    }
                }
                if (_dateOp == "BB")
                {
                    switch (_timeOp)
                    {
                        case "BB":
                            builder.AddBetween(_dateColumn, dateAndTimeTogether, new DateTimeFilterItem(
                                                                                     _toDateVal.AddSeconds(
                                                                                         (_toTimeVal - DateTime.MinValue)
                                                                                             .TotalSeconds)));
                            return;
                        case ">=":
                            builder.AddGreaterOrEqualTo(_dateColumn, dateAndTimeTogether);
                            builder.AddLessOrEqualTo(_dateColumn, new DateTimeFilterItem(_toDateVal.AddSeconds(86399)));
                            return;
                        case "<=":
                            builder.AddBetween(_dateColumn, start, new DateTimeFilterItem(
                                                                       _toDateVal.AddSeconds(
                                                                           (_timeVal - DateTime.MinValue)
                                                                               .TotalSeconds)));
                            return;
                    }
                }


                switch (_dateOp)
                {
                    case "BB":
                        builder.AddGreaterOrEqualTo(_dateColumn, start);
                        builder.AddLessOrEqualTo(_dateColumn, new DateTimeFilterItem(_toDateVal.AddSeconds(86399)));
                        break;
                    case "=":
                        builder.AddGreaterOrEqualTo(_dateColumn, start);
                        builder.AddLessOrEqualTo(_dateColumn, end);
                        break;
                    case ">=":
                        builder.AddGreaterOrEqualTo(_dateColumn, start);
                        break;
                    case "<=":
                        builder.AddLessOrEqualTo(_dateColumn, end);
                        break;
                    case ">":
                        builder.AddGreaterThan(_dateColumn, end);
                        break;
                    case "<":
                        builder.AddLessThan(_dateColumn, start);
                        break;
                    case "<>":
                        builder.AddOr(new DifferentFilterItem(y => y.AddLessThan(_dateColumn, start)),
                                      new DifferentFilterItem(y => y.AddGreaterThan(_dateColumn, end)));
                        break;
                    case null:
                        break;
                    default:
                        throw new InvalidOperationException();


                }
                var timeFilterItem = new DateTimeFilterItem(_timeVal);
                switch (_timeOp)
                {
                    case "BB":
                        builder.AddBetween(_timeColumn, timeFilterItem, new DateTimeFilterItem(_toTimeVal));
                        break;
                    case "=":
                        if (_hasIvalidTime)
                            builder.AddWhere("1=0");
                        else
                            builder.AddEqualTo(_timeColumn, timeFilterItem);
                        break;
                    case ">=":
                        builder.AddGreaterOrEqualTo(_timeColumn, timeFilterItem);
                        break;
                    case "<=":
                        builder.AddLessOrEqualTo(_timeColumn, timeFilterItem);
                        break;
                    case ">":
                        builder.AddGreaterThan(_timeColumn, timeFilterItem);
                        break;
                    case "<":
                        builder.AddLessThan(_timeColumn, timeFilterItem);
                        break;
                    case "<>":
                        builder.AddDifferentFrom(_timeColumn, timeFilterItem);
                        break;
                    case null:
                        break;
                    default:
                        throw new InvalidOperationException();
                }
            }
            class DifferentFilterItem : IFilter
            {
                Action<IFilterBuilder> _do;

                public DifferentFilterItem(Action<IFilterBuilder> @do)
                {
                    _do = @do;
                }

                public void AddTo(IFilterBuilder builder)
                {
                    _do(builder);
                }
            }
        }

        Dictionary<ColumnBase, List<ComboContainer>> _combos = new Dictionary<ColumnBase, List<ComboContainer>>();
        bool IsCombo(ColumnBase col, IFilterItem to, string op)
        {


            List<ComboContainer> resultList;

            {
                var tc = col as TimeColumn;
                if (tc != null && tc.DateColumnForDateTimeStorage != null && IsAValue(to))
                {
                    if (!tc.IsDateTime())
                        return false;
                    var dtc = new DateTimeCheckFilterItemSaver();
                    to.SaveTo(dtc);
                    if (!dtc.hasDateTime)
                        return false;
                    if (!_combos.TryGetValue(tc.DateColumnForDateTimeStorage, out resultList))
                    {
                        resultList = new List<ComboContainer>();
                        resultList.Add(new ComboContainer(tc.DateColumnForDateTimeStorage));
                        _combos.Add(tc.DateColumnForDateTimeStorage, resultList);
                    }
                    foreach (var result in resultList)
                    {
                        //        if (!result.HasTime)
                        {
                            result.Time(tc, dtc.dateTime, op, dtc._hasInvalidTime);
                            return true;
                        }
                    }
                    var r = new ComboContainer(tc.DateColumnForDateTimeStorage);
                    r.Time(tc, dtc.dateTime, op, dtc._hasInvalidTime);
                    return true;


                }
            }
            {
                var tc = col as DateColumn;
                if (tc != null && (tc.TimeColumnForDateTimeStorage != null || IsAValue(to)))
                {
                    if (!tc.IsDateTime())
                        return false;
                    var dtc = new DateTimeCheckFilterItemSaver();
                    to.SaveTo(dtc);
                    if (!dtc.hasDateTime)
                        return false;
                    if (!_combos.TryGetValue(tc, out resultList))
                    {
                        resultList = new List<ComboContainer>();
                        resultList.Add(new ComboContainer(tc));
                        _combos.Add(tc, resultList);
                    }
                    foreach (var result in resultList)
                    {


                        if (result.Date(dtc.dateTime, op))
                            return true;

                    }
                    var r = new ComboContainer(tc);
                    resultList.Add(r);
                    r.Date(dtc.dateTime, op);
                    return true;



                }
            }
            return false;
        }

        class DateTimeFilterItem : IFilterItem
        {
            DateTime _dateTime;

            public DateTimeFilterItem(DateTime dateTime)
            {
                _dateTime = dateTime;
            }

            public void SaveTo(IFilterItemSaver saver)
            {
                saver.SaveDateTime(_dateTime);
            }
            public bool IsAColumn()
            {
                return false;
            }
        }









        public void AddTrueCondition()
        {
            _filterBuilder.AddTrueCondition();
        }

        public void Dispose()
        {
            if (_combos.Count > 0)
                foreach (var value in _combos.Values)
                {
                    foreach (var comboContainer in value)
                    {
                        comboContainer.ApplyTo(_filterBuilder);
                    }

                }
        }

        public void AddBetween(ColumnBase column, IFilterItem from, IFilterItem to)
        {
            if (IsCombo(column, from, ">="))
            {
                IsCombo(column, to, "<=");
                return;
            }

            _filterBuilder.AddBetween(column, from, to);
        }

        public void AddEqualTo(ColumnBase column, IFilterItem item)
        {
            if (IsCombo(column, item, "="))
                return;
            _filterBuilder.AddEqualTo(column, item);

        }

        public void AddDifferentFrom(ColumnBase column, IFilterItem item)
        {
            if (IsCombo(column, item, "<>"))
                return;

            _filterBuilder.AddDifferentFrom(column, item);
        }

        public void AddStartsWith(ColumnBase column, IFilterItem item)
        {
            _filterBuilder.AddStartsWith(column, item);
        }

        public void AddGreaterOrEqualTo(ColumnBase column, IFilterItem item)
        {
            if (IsCombo(column, item, ">="))
                return;
            _filterBuilder.AddGreaterOrEqualTo(column, item);
        }

        public void AddLessOrEqualTo(ColumnBase column, IFilterItem item)
        {
            if (IsCombo(column, item, "<="))
                return;
            _filterBuilder.AddLessOrEqualTo(column, item);
        }

        public void AddLessThan(ColumnBase column, IFilterItem item)
        {
            if (IsCombo(column, item, "<"))
                return;
            _filterBuilder.AddLessThan(column, item);
        }

        public void AddGreaterThan(ColumnBase column, IFilterItem item)
        {
            if (IsCombo(column, item, ">"))
                return;
            _filterBuilder.AddGreaterThan(column, item);
        }

        public void AddWhere(string filterText, params IFilterItem[] formatItems)
        {
            _filterBuilder.AddWhere(filterText, formatItems);
        }

        public void AddOr(IFilter a, IFilter b)
        {
            _filterBuilder.AddOr(new MyIFilter(a),
                                  new MyIFilter(b));
        }
        class MyIFilter : IFilter
        {
            IFilter _filter;
            public MyIFilter(IFilter f)
            {
                _filter = f;
            }

            public void AddTo(IFilterBuilder builder)
            {
                _filter.AddTo(builder);
            }
        }

        public void AddLessOrEqualWithWildcard(Firefly.Box.Data.TextColumn column, Text value, IFilterItem filterItem)
        {
            _filterBuilder.AddLessOrEqualWithWildcard(column, value, filterItem);
        }
    }
    class DateTimeCheckFilterItemSaver : IFilterItemSaver
    {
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
        }

        public DateTime dateTime;
        public bool hasDateTime = false;
        public bool HasEmptyDate = false;
        public void SaveDateTime(DateTime value)
        {
            hasDateTime = true;
            dateTime = value;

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

        public void SaveColumn(ColumnBase column)
        {

        }

        public bool _hasInvalidTime;
        public void IvalidTime()
        {
            _hasInvalidTime = true;
        }

        public void SaveEmptyDateTime()
        {
            HasEmptyDate = true;
        }
    }
}
