using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.DataAccess;
using Firefly.Box.Testing;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.DataAccess.DataProviders;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.Data.DataProvider
{
    /// <summary>
    /// A Data provider that uses a <see cref="System.Data.DataSet"/> as it's source.

    /// </summary>
    /// <remarks> Can be used as an in memory database or a simple single user xml database</remarks>
    /// <MYEXAMPLE code="pubs"></MYEXAMPLE>
    public class DataSetDataProvider : IEntityDataProvider
    {
        System.Data.DataSet _dataSet;

        /// <summary>
        /// The source dataset of this data provider
        /// </summary>
        /// <MYEXAMPLE code="pubs"></MYEXAMPLE>
        public DataSet DataSet
        {
            get { return _dataSet; }
        }


        public DataSetDataProvider(System.Data.DataSet dataSet)
        {
            _dataSet = dataSet;
        }
        public DataSetDataProvider()
            : this(new System.Data.DataSet())
        {
        }
        public static bool IgnoreCase { get; set; }

        static DataSetDataProvider _dataProvider = new DataSetDataProvider(new System.Data.DataSet());
        internal static DataSetDataProvider Instance { get { return _dataProvider; } }
#if DEBUG
        internal static long _forTestingSelectsFromViews = 0;

#endif
        internal void ClearDataBase()
        {
            _dataSet = new System.Data.DataSet();
        }
        void VerifyTableExistance(Entity table)
        {

            System.Data.DataTable dt;
            if (!_dataSet.Tables.Contains(table.EntityName))
            {
                _dataSet.Tables.Add(dt = new System.Data.DataTable(table.EntityName));
                foreach (ColumnBase column in table.Columns)
                {
                    if (column == table.IdentityColumn)
                    {
                        var dc = new DataColumn(column.Name, typeof(long));
                        dc.AutoIncrement = true;
                        dt.Columns.Add(dc);
                    }

                    else
                    {
                        var tc = column as TimeColumn;
                        if (tc != null && tc.DateColumnForDateTimeStorage != null)
                            continue;
                        var create = new CreateColumnClass(column, dt);
                        column.SaveDefaultValueTo(create);
                        column.LoadFrom(create);

                        create.VerifyCreate();


                    }

                }
                var namesUsed = new HashSet<string>();

                var names = new List<string>();

                var pkColumns = new List<DataColumn>();
                foreach (ColumnBase column in table.PrimaryKeyColumns)
                {
                    pkColumns.Add(dt.Columns[column.Name]);
                    names.Add(column.Name);
                }
                names.Sort();
                namesUsed.Add(string.Join(",", names.ToArray()));
                if (pkColumns.Count > 0)
                    dt.PrimaryKey = pkColumns.ToArray();
                foreach (var item in table.Indexes)
                {
                    if (item.Unique && item.Segments.Count <= 32)
                    {
                        names.Clear();
                        var columns = new List<DataColumn>();
                        foreach (var segment in item.Segments)
                        {
                            columns.Add(dt.Columns[segment.Column.Name]);
                            names.Add(segment.Column.Name);
                        }
                        names.Sort();
                        var key = string.Join(",", names.ToArray());
                        if (!namesUsed.Contains(key))
                        {
                            namesUsed.Add(key);
                            dt.Constraints.Add(key, columns.ToArray(), false);
                        }
                    }
                }




            }
        }
        class CreateColumnClass : IValueLoader, IValueSaver
        {
            ColumnBase _column;
            DataTable _table;
            bool done = false;

            public CreateColumnClass(ColumnBase column, DataTable table)
            {
                _column = column;
                _table = table;
            }

            public void AddColumn(System.Type type, object defaultValue)
            {
                if (done)
                    return;
                var dc = new DataColumn(_column.Name, type);
                if (_defaultIsNull)
                    dc.DefaultValue = null;
                else
                    dc.DefaultValue = defaultValue;



                _table.Columns.Add(dc);
                done = true;
            }

            public bool IsNull()
            {
                return false;
            }

            public Number GetNumber()
            {
                AddColumn(typeof(decimal), 0);
                return 0;
            }

            public string GetString()
            {
                if (_column is DateColumn)
                    AddColumn(typeof(string), "00000000");
                else
                    AddColumn(typeof(string), "");
                return "";
            }

            public DateTime GetDateTime()
            {
                AddColumn(typeof(DateTime), null);
                return DateTime.Now;
            }

            public TimeSpan GetTimeSpan()
            {
                AddColumn(typeof(TimeSpan), null);
                return new TimeSpan();
            }

            public bool GetBoolean()
            {
                AddColumn(typeof(bool), false);
                return false;
            }

            public byte[] GetByteArray()
            {
                AddColumn(typeof(byte[]), new byte[0]);
                return new byte[] { };
            }

            public void VerifyCreate()
            {
                if (!done)
                    throw new InvalidOperationException("Unknown column type " + _column);
            }

            public void SaveInt(int value)
            {
                AddColumn(typeof(int), value);
            }

            public void SaveDecimal(decimal value, byte precision, byte scale)
            {
                AddColumn(typeof(decimal), value);
            }

            public void SaveString(string value, int length, bool fixedWidth)
            {
                if (value != null)
                    value = value.TrimEnd(' ');
                AddColumn(typeof(string), value);
            }

            public void SaveAnsiString(string value, int length, bool fixedWidth)
            {
                SaveString(value, length, fixedWidth);
            }
            bool _defaultIsNull = false;
            public void SaveNull()
            {
                _defaultIsNull = true;
                _column.LoadFrom(this);
            }

            public void SaveDateTime(DateTime value)
            {
                AddColumn(typeof(DateTime), value);
            }

            public void SaveTimeSpan(TimeSpan value)
            {
                AddColumn(typeof(TimeSpan), value);
            }

            public void SaveBoolean(bool value)
            {
                AddColumn(typeof(bool), value);
            }

            public void SaveByteArray(byte[] value)
            {
                AddColumn(typeof(byte[]), value);
            }

            public void SaveEmptyDateTime()
            {
                AddColumn(typeof(DateTime), default(DateTime));
            }
        }


        internal System.Data.DataTable GetTableFor(Entity t)
        {
            VerifyTableExistance(t);
            var result = _dataSet.Tables[t.EntityName];
            return result;
        }


        internal void AssertNumOfRows(Entity entity, int number)
        {
            System.Data.DataTable result = _dataSet.Tables[entity.EntityName];
            if (result == null)
                Should.Equal(number, 0);
            else
                Should.Equal(number, result.Rows.Count);
        }



        bool IEntityDataProvider.Contains(Entity entity)
        {
            return _dataSet.Tables.Contains(entity.EntityName);
        }

        long IEntityDataProvider.CountRows(Entity entity)
        {
            if (_dataSet.Tables.Contains(entity.EntityName))
                return _dataSet.Tables[entity.EntityName].Rows.Count;
            return 0;
        }



        void IEntityDataProvider.Drop(Entity entity)
        {
            var x = _dataSet.Tables[entity.EntityName];
            x.Rows.Clear();
            if (_tableInfos.ContainsKey(x))
                _tableInfos.Remove(x);
            _dataSet.Tables.Remove(entity.EntityName);
        }

        void IEntityDataProvider.Truncate(Entity entity)
        {
            if (_dataSet.Tables.Contains(entity.EntityName))
            {
                _dataSet.Tables[entity.EntityName].Rows.Clear();
            }
        }

        #region command factory




        class myCommandFactory : IRowsSource
        {
            System.Data.DataTable _dataTable;
            Entity _entity;
            DataSetDataProvider _parent;
            public myCommandFactory(Entity table, System.Data.DataTable dataTable, DataSetDataProvider parent)
            {
                _dataTable = dataTable;
                _entity = table;
                _parent = parent;
            }

            public IRowsProvider CreateReader(IEnumerable<ColumnBase> selectedColumns, IFilter where, Sort sort, IEnumerable<IJoin> joins, bool disableCache)
            {
                return new IRowsReaderProviderBridgeToNormalReader(_entity, where, sort,
                                                                   (filter, sort1) =>
                                                                   ExecuteReader(selectedColumns, filter, sort1, joins, false),
            (row, columnBase) =>
            {
                var x =
                    row as SingleDataTableRow;
                if (x != null)
                    return x.GetValueOf(columnBase);
                var y = row as MultipleDataTableRow;
                if (y != null)
                    return y.GetValueOf(columnBase);
                var z = row as myRow.InnerRow;
                return ((myRow.InnerRow)row).GetValueOf(columnBase);

            });
            }

            public IRowsReader ExecuteReader(IEnumerable<ColumnBase> selectedColumns, IFilter where, Sort sort, IEnumerable<IJoin> joins, bool lockAllRows)
            {
                return new mySelect(_entity, where, sort, _parent, joins, selectedColumns, _dataTable).ExecuteReader(false);
            }

            static IJoin[] _emptyJoinArray = new IJoin[0];
            public IRowsReader ExecuteCommand(IEnumerable<ColumnBase> selectedColumns, IFilter filter, Sort sort, bool firstRowOnly, bool shouldBeOnlyOneRowThatMatchesTheFilter, bool lockAllRows)
            {
                return new mySelect(_entity, filter, sort, _parent, _emptyJoinArray, selectedColumns, _dataTable).ExecuteReader(firstRowOnly);
            }

            public IRow Insert(IEnumerable<ColumnBase> columns, IEnumerable<IValue> values, IRowStorage storage, IEnumerable<ColumnBase> selectedColumns)
            {
                DataRow dr = _dataTable.NewRow();
                dr.BeginEdit();

                var x = new myInsertCommandBuilder(_entity, dr);
                var y = values.GetEnumerator();
                foreach (var column in columns)
                {
                    y.MoveNext();
                    x.AddColumn(column, y.Current);
                }
                dr.EndEdit();
                try
                {
                    _dataTable.Rows.Add(dr);
                }
                catch (System.Data.ConstraintException e)
                {
                    throw new DatabaseErrorException(DatabaseErrorType.DuplicateIndex, e);
                }

                var r = new myRow(storage, dr, _entity, columns);

                if (_entity.IdentityColumn != null)
                {

                    storage.SetValue(_entity.IdentityColumn, new IdentityValueLoader((long)dr[_entity.IdentityColumn.Name]));

                }
                return r.MainRow;
            }

            public bool IsOrderBySupported(Sort sort)
            {
                return true;
            }

            class IdentityValueLoader : IValueLoader
            {
                long _value;

                public IdentityValueLoader(long value)
                {
                    _value = value;
                }

                public bool IsNull()
                {
                    return false;
                }

                public Number GetNumber()
                {
                    return _value;
                }

                public string GetString()
                {
                    return _value.ToString();
                }

                public DateTime GetDateTime()
                {
                    throw new NotImplementedException();
                }

                public TimeSpan GetTimeSpan()
                {
                    throw new NotImplementedException();
                }

                public bool GetBoolean()
                {
                    throw new NotImplementedException();
                }

                public byte[] GetByteArray()
                {
                    throw new NotImplementedException();
                }
            }


            class myInsertCommandBuilder
            {
                IdentifierProvider _table;
                DataRow _dr;

                public myInsertCommandBuilder(IdentifierProvider table, DataRow dr)
                {
                    _table = table;
                    _dr = dr;
                }

                public void AddColumn(ColumnBase column, IValue value)
                {
                    value.SaveTo(new SaveColumnToDataRow(new DataRowGetDataForRow(_dr, column.Name)));

                }


            }

            public void Dispose()
            {
                // _dataTable = null;
                //   _entity = null;
            }
        }
        class mySelect : IdentifierProvider
        {
            List<SourceInSelect> _sources = new List<SourceInSelect>();
            Sort _sort;
            DataSetDataProvider _parent;
            IEnumerable<ColumnBase> _columns;

            public mySelect(Entity table, IFilter filter, Sort sort, DataSetDataProvider parent, IEnumerable<IJoin> joins, IEnumerable<ColumnBase> columns, DataTable dt)
            {
                _columns = columns;
                _sort = sort;
                _parent = parent;
                _sources.Add(new SourceInSelect(table, filter, false, dt, columns));
                foreach (var j in joins)
                {
                    _parent.VerifyTableExistance(j.Entity);
                    _sources.Add(new SourceInSelect(j.Entity, j.Where, j.IsOuterJoin, _parent.GetTableFor(j.Entity), columns));
                }
            }


            class SourceInSelect
            {
                Entity _table;
                IFilter _filter;
                bool _outerJoin;
                System.Data.DataTable _dataTable;
                IEnumerable<ColumnBase> _columns;
                public SourceInSelect(Entity table, IFilter filter, bool outerJoin, System.Data.DataTable dataTable, IEnumerable<ColumnBase> columns)
                {
                    _columns = columns;
                    _dataTable = dataTable;
                    _table = table;
                    _filter = filter;
                    _outerJoin = outerJoin;
                }
                bool _outerJoinRow = false;
                internal bool GetRows(SourceInSelect[] sources, int position, List<myRow> result, myRow currentRow, IdentifierProvider identifier)
                {
                    position++;
                    _outerJoinRow = false;
                    bool foundARow = false;
                    foreach (System.Data.DataRow dr in _dataTable.Rows)
                    {
                        if (CheckARow(currentRow, dr, position, result, sources, identifier))
                            foundARow = true;
                    }
                    if (!foundARow && _outerJoin)
                    {
                        _outerJoinRow = true;
                        return CheckARow(currentRow, null, position, result, sources, identifier);
                    }
                    return foundARow;

                }

                private bool CheckARow(myRow currentRow, DataRow dr, int position, List<myRow> result, SourceInSelect[] sources, IdentifierProvider identifier)
                {
                    myRow row = currentRow.Duplicate();
                    if (dr != null) row.Add(dr, _table);
                    if (position < sources.Length)
                    {
                        if (sources[position].GetRows(sources, position, result, row, identifier))
                            return true;
                    }
                    else
                    {
                        myFilter filter = new myFilter(row, identifier);
                        bool matches = true;
                        foreach (SourceInSelect source in sources)
                        {
                            if (!(matches = source.CheckFilterAndAddyourSelfToRowAndReturnFalseIfRowDoesntMatch(filter)))
                                break;

                        }
                        if (matches)
                        {
                            result.Add(row);
                            return true;
                        }
                    }
                    return false;
                }

                bool CheckFilterAndAddyourSelfToRowAndReturnFalseIfRowDoesntMatch(myFilter filter)
                {
                    if (_outerJoin && _outerJoinRow)
                    {
                        return true;
                    }
                    bool matches = filter.Aprove(_filter);
                    if (matches)
                    {
                        return true;
                    }
                    return false;
                }

                class myFilter : IFilterBuilder
                {
                    myRow _dr;
                    IdentifierProvider _identifier;
                    public myFilter(myRow dr, IdentifierProvider identifier)
                    {
                        _dr = dr;
                        _identifier = identifier;
                    }
                    bool __matches;
                    bool _matches { set { if (!value) __matches = false; } }
                    public bool Aprove(IFilter condition)
                    {
                        __matches = true;
                        condition.AddTo(this);
                        return __matches;
                    }
                    object GetValue(IFilterItem item)
                    {
                        var x = new MyGetValue(_dr);
                        item.SaveTo(x);
                        return x.Result;
                    }
                    class MyGetValue : IFilterItemSaver
                    {
                        public object Result;
                        myRow _row;

                        public MyGetValue(myRow row)
                        {
                            _row = row;
                        }

                        public void SaveInt(int value)
                        {
                            Result = value;
                        }

                        public void SaveDecimal(decimal value, byte precision, byte scale)
                        {
                            Result = value;
                        }

                        public void SaveString(string value, int length, bool fixedWidth)
                        {
                            Result = value;
                        }

                        public void SaveAnsiString(string value, int length, bool fixedWidth)
                        {
                            SaveString(value, length, fixedWidth);
                        }

                        public void SaveNull()
                        {
                            Result = null;
                        }

                        public void SaveDateTime(DateTime value)
                        {
                            Result = value;
                        }

                        public void SaveTimeSpan(TimeSpan value)
                        {
                            Result = value;
                        }

                        public void SaveBoolean(bool value)
                        {
                            Result = value;
                        }

                        public void SaveByteArray(byte[] value)
                        {
                            Result = value;
                        }

                        public void SaveColumn(ColumnBase column)
                        {
                            Result = column.GetValueFromDB(_row.Load(column));
                        }

                        public void SaveEmptyDateTime()
                        {
                            Result = Date.Empty;
                        }
                    }

                    public void AddBetween(ColumnBase column, IFilterItem from, IFilterItem to)
                    {
                        IComparable dt = column.GetValueFromDB(_dr.Load(column)) as IComparable;
                        _matches = Comparer.Compare(dt, GetValue(from)) >= 0 && Comparer.Compare(dt, GetValue(to)) <= 0;
                    }

                    public void AddEqualTo(ColumnBase column, IFilterItem item)
                    {
                        _matches = Comparer.Equal(column.GetValueFromDB(_dr.Load(column)), GetValue(item));
                    }

                    public void AddDifferentFrom(ColumnBase column, IFilterItem item)
                    {
                        _matches = !Comparer.Equal(column.GetValueFromDB(_dr.Load(column)), GetValue(item));
                    }

                    public void AddStartsWith(ColumnBase column, IFilterItem item)
                    {
                        _matches = column.GetValueFromDB(_dr.Load(column)).ToString().TrimEnd(' ').StartsWith(GetValue(item).ToString().TrimEnd(' '));
                    }

                    public void AddGreaterOrEqualTo(ColumnBase column, IFilterItem item)
                    {
                        _matches = Comparer.Compare(column.GetValueFromDB(_dr.Load(column)), GetValue(item)) >= 0;
                    }

                    public void AddLessOrEqualTo(ColumnBase column, IFilterItem item)
                    {
                        _matches = Comparer.Compare(column.GetValueFromDB(_dr.Load(column)), GetValue(item)) <= 0;
                    }




                    public void AddWhere(string filterText, params IFilterItem[] formatItems)
                    {
                        throw new System.NotImplementedException();
                    }

                    public void AddOr(IFilter a, IFilter b)
                    {
                        myFilter aFilter = new myFilter(_dr, _identifier),
                                 bFilter = new myFilter(_dr, _identifier);
                        _matches = aFilter.Aprove(a) || bFilter.Aprove(b);
                    }

                    public void AddTrueCondition()
                    {

                    }

                    public void AddLessOrEqualWithWildcard(TextColumn column, Text value, IFilterItem filterItem)
                    {
                        var val = column.GetValueFromDB(_dr.Load(column)) as Text;
                        if (val == null)
                        {
                            _matches = value == null;
                            return;
                        }
                        _matches = val.ToString().TrimEnd(' ').StartsWith(value.ToString().TrimEnd(' '));
                    }

                    public void AddLessThan(ColumnBase column, IFilterItem item)
                    {
                        _matches = Comparer.Compare(column.GetValueFromDB(_dr.Load(column)), GetValue(item)) < 0;
                    }

                    public void AddGreaterThan(ColumnBase column, IFilterItem item)
                    {
                        _matches = Comparer.Compare(column.GetValueFromDB(_dr.Load(column)), GetValue(item)) > 0;
                    }


                }


                public IRowsReader GetSingleTableSelectResult(Sort sort, bool firstRowOnly, DataSetDataProvider parent)
                {


                    {
                        IRowsReader result = null;
                        result = parent.TryGetRowsByView(_table, _columns, _dataTable, _filter, sort, firstRowOnly);
                        if (result != null)
                            return result;
                    }

                    return DataTableSelectResult.Create(_table, _columns, _dataTable, _filter, sort);
                }

                public bool Contains(ColumnBase column)
                {
                    return _table == column.Entity;
                }
            }
            class mySorter : IComparer<myRow>
            {
                List<itemInSort> _sortItems = new List<itemInSort>();
                bool reverse;
                public mySorter(Sort command)
                {
                    foreach (var o in command.Segments)
                    {
                        _sortItems.Add(new itemInSort(o.Column, o.Direction == SortDirection.Descending));
                    }
                    reverse = command.Reversed;
                }

                class itemInSort
                {
                    ColumnBase _Column;
                    bool _descending;

                    public itemInSort(ColumnBase column, bool descending)
                    {
                        _Column = column;
                        _descending = descending;
                    }
                    public int Compare(myRow x, myRow y)
                    {
                        IComparable cx = _Column.GetValueFromDB(x.Load(_Column)) as IComparable;
                        return cx.CompareTo(_Column.GetValueFromDB(y.Load(_Column))) * (_descending ? -1 : 1);
                    }
                }
                public int Compare(myRow x, myRow y)
                {
                    int result;
                    foreach (itemInSort sort in _sortItems)
                    {
                        if ((result = sort.Compare(x, y)) != 0)
                            return result;
                    }
                    return 0;
                }

                internal void Sort(List<myRow> result)
                {
                    if (_sortItems.Count > 0)
                        result.Sort(this);
                    if (reverse)
                        result.Reverse();
                }
            }



            public bool Contains(ColumnBase column)
            {
                foreach (var query in _sources)
                {
                    if (query.Contains(column))
                        return true;
                }
                return false;
            }

            public IRowsReader ExecuteReader(bool getFirstRowOnly)
            {
                if (_sources.Count == 1)
                {
                    return _sources[0].GetSingleTableSelectResult(_sort, getFirstRowOnly, _parent);
                }
                else
                {
                    List<myRow> result = new List<myRow>();
                    _sources[0].GetRows(_sources.ToArray(), 0, result, new myRow(_columns), this);
                    new mySorter(_sort).Sort(result);
                    return new resultBridgeToSelectResult(result);
                }
            }
            class resultBridgeToSelectResult : IRowsReader
            {
                IEnumerator<myRow> _enumerator;

                public resultBridgeToSelectResult(List<myRow> result)
                {
                    _enumerator = result.GetEnumerator();
                    AddCount();
                }

                public void Dispose()
                {
                    RemoveCount();
                }



                public bool Read()
                {
                    return _enumerator.MoveNext();
                }

                public IRow GetRow(IRowStorage storage)
                {
                    return _enumerator.Current.GetRow(storage);

                }

                public IRow GetJoinedRow(Entity e, IRowStorage storage)
                {
                    return _enumerator.Current.GetJoinedRow(e, storage);
                }
            }

            class myRow
            {
                MultipleDataTableRow MainRow { get { return _innerRows[0]; } }
                List<MultipleDataTableRow> _innerRows = new List<MultipleDataTableRow>();
                IEnumerable<ColumnBase> _columns;
                public myRow(IEnumerable<ColumnBase> columns)
                {
                    _columns = columns;
                }

                public myRow Duplicate()
                {
                    myRow result = new myRow(_columns);
                    foreach (MultipleDataTableRow r in _innerRows)
                        result._innerRows.Add(r);
                    return result;
                }
                public void Add(DataRow dr, Entity _table)
                {
                    _innerRows.Add(new MultipleDataTableRow(dr, _table, _columns));
                }


                public IValueLoader Load(ColumnBase column)
                {
                    IValueLoader result = null;
                    foreach (MultipleDataTableRow row in _innerRows)
                    {
                        result = row.Load(column);
                        if (result != null)
                            return result;
                    }
                    return null;
                }


                public void Dispose()
                {

                }



                public IRow GetRow(IRowStorage storage)
                {
                    MainRow.SetStorage(storage);
                    return MainRow;
                }

                public IRow GetJoinedRow(Entity e, IRowStorage storage)
                {
                    foreach (var row in _innerRows)
                    {
                        if (row.AreYou(e))
                        {
                            row.SetStorage(storage);
                            return row;
                        }
                    }
                    return null;
                }
            }
        }
        class TableInfo
        {
            DataTable _table;


            public TableInfo(DataTable table)
            {
                _table = table;
            }

            class IndexInfo
            {

                Dictionary<string, IndexColumnInfo> _positions = new Dictionary<string, IndexColumnInfo>();
                List<IndexColumnInfo> _segments = new List<IndexColumnInfo>();

                private class IndexColumnInfo
                {
                    public readonly string Name;
                    public readonly SortDirection Direction;
                    public readonly int Position;

                    public IndexColumnInfo(string name, SortDirection direction, int count)
                    {
                        this.Name = name;
                        this.Direction = direction;
                        this.Position = count;
                    }
                }
                string _sortString;
                DataView _view;

                public IndexInfo(Sort s, string sortString)
                {
                    _sortString = sortString;

                    foreach (var segment in s.Segments)
                    {
                        if (segment.Column is TimeColumn t)
                            if (t.DateColumnForDateTimeStorage != null)
                                continue;
                        var x = new IndexColumnInfo(segment.Column.Name, segment.Direction, _positions.Count);
                        _positions.Add(segment.Column.Name, x);
                        _segments.Add(x);
                    }
                }
                class myFilterConsumer : DataRowFilterChecker
                {
                    IndexInfo _parent;
                    public object[] Keys;
                    DataColumn[] _columns;
                    DataTable _table;
                    public myFilterConsumer(IndexInfo parent, DataTable table) : base(table)
                    {

                        _parent = parent;
                        Keys = new object[parent._positions.Count];
                        _columns = new DataColumn[parent._positions.Count];
                        _table = table;

                    }
                    public bool CheckRow(DataRow arg, int fromKey)
                    {
                        for (int i = fromKey; i < Keys.Length; i++)
                        {
                            var z = _columns[i];
                            if (ReferenceEquals(z, null))
                                continue;
                            if (MyCompare(arg[z], Keys[i]) != 0)
                                return false;
                        }
                        return CheckConditions(arg);

                    }
                    public bool CheckRow(DataRow arg)
                    {
                        return CheckRow(arg, 0);

                    }
                    class myGetData : GetDataForRow
                    {
                        object[] _keys;
                        int _position;

                        public myGetData(object[] keys, int position)
                        {
                            _keys = keys;
                            _position = position;
                        }

                        public void SetValue(object value, Type type)
                        {
                            _keys[_position] = value;
                        }



                        public void AllowNull()
                        {

                        }

                        public void SaveColumn(ColumnBase column)
                        {

                        }
                    }
                    HashSet<string> _equalToColumns = new HashSet<string>();
                    public override void AddEqualTo(ColumnBase column, IFilterItem item)
                    {
                        if (!_equalToColumns.Contains(column.Name))
                            _equalToColumns.Add(column.Name);
                        IndexColumnInfo i;
                        if (_parent._positions.TryGetValue(column.Name, out i))
                        {
                            IsEmpty = false;
                            item.SaveTo(new SaveColumnToDataRow(new myGetData(Keys, i.Position)));
                            _columns[i.Position] = _table.Columns[column.Name];
                        }
                        else
                            base.AddEqualTo(column, item);
                    }

                    internal System.Collections.IComparer GetSortHelper()
                    {
                        var _sortColumns = new List<SortItem>();
                        var x = 0;
                        for (int j = 0; j < _parent._segments.Count; j++)
                        {
                            var col = _parent._segments[j].Name;
                            if (!_equalToColumns.Contains(col))
                                _sortColumns.Add(new SortItem(_table.Columns[col], _parent._segments[j].Direction == SortDirection.Descending ? -1 : 1));
                        }
                        return new SortHelper(_sortColumns);
                    }
                    class SortItem
                    {
                        DataColumn _column;
                        int _multiplier;
                        public SortItem(DataColumn col, int multiplier)
                        {
                            _column = col;
                            _multiplier = multiplier;
                        }

                        internal int Compare(DataRow a, DataRow b)
                        {
                            return DataRowFilterChecker.MyCompare(a[_column], b[_column]) * _multiplier;
                        }
                    }
                    class SortHelper : System.Collections.IComparer
                    {
                        List<SortItem> _sortColumns;
                        public SortHelper(List<SortItem> sortColumn)
                        {
                            _sortColumns = sortColumn;
                        }


                        public int Compare(object x, object y)
                        {
                            var a = (DataRow)x;
                            var b = (DataRow)y;
                            for (int i = 0; i < _sortColumns.Count; i++)
                            {
                                var r = _sortColumns[i].Compare(a, b);
                                if (r != 0)
                                    return r;
                            }
                            return 0;
                        }

                    }
                }

                public IRowsReader GetRows(Entity table, DataTable dataTable, IEnumerable<ColumnBase> columns, IFilter filter, bool reversed, bool firstRowOnly)
                {
                    var ff = new myFilterConsumer(this, dataTable);
                    filter.AddTo(ff);
                    if (!ff.CanWork)
                        return null;
                    if (ff.IsEmpty && firstRowOnly)
                    {
                        InitView(dataTable);
                        return new DataTableSelectResult(() =>
                        {
                            if (_view.Count == 0)
                                return new DataRow[0];


                            if (reversed)
                                return new DataRow[] { _view[_view.Count - 1].Row };
                            else
                                return new DataRow[] { _view[0].Row };
                        }, table, columns, false, dataTable, ff.CheckRow);
                    }
                    for (int i = 0; i < ff.Keys.Length; i++)
                    {
                        if (ff.Keys[i] == null)
                            if (i == 0)
                                return null;
                            else
                                return GetPartialIndexResult(ff, i - 1, dataTable, table, columns, filter, reversed, firstRowOnly);
                    }
                    InitView(dataTable);
#if DEBUG
                    _forTestingSelectsFromViews++;
#endif
                    return new DataTableSelectResult(() =>
                    {
                        var j = _view.FindRows(ff.Keys);
                        return GetRowsArray(ff, j, ff.Keys.Length);
                    }, table, columns, reversed, dataTable, ff.CheckRow);
                }

                private static DataRow[] GetRowsArray(myFilterConsumer ff, DataRowView[] j, int fromKey)
                {
                    var k = 0;
                    var result = new DataRow[j.Length];
                    for (int i = 0; i < j.Length; i++)
                    {
                        var r = j[i].Row;
                        if (ff.CheckRow(r, fromKey))
                            result[k++] = r;
                    }
                    if (k == result.Length)
                        return result;
                    else
                    {
                        var r2 = new DataRow[k];

                        Array.Copy(result, r2, k);
                        return r2;
                    }
                }

                Dictionary<int, PartialView> _partialViews = new Dictionary<int, PartialView>();
                class PartialView
                {

                    IndexInfo _parent;
                    DataView _dataView;
                    DataTable _dataTable;

                    int _indexOfFirstKeyColumnNotFilteredByView;

                    public PartialView(int i, IndexInfo parent, DataTable dataTable)
                    {
                        _indexOfFirstKeyColumnNotFilteredByView = i + 1;
                        _parent = parent;
                        _dataTable = dataTable;
                        var s = "";
                        var j = 0;
                        foreach (var item in _parent._sortString.Split(','))
                        {
                            if (s.Length > 0)
                                s += ", ";
                            s += item;
                            if (j++ == i)
                                break;
                        }

                        _dataView = new DataView(dataTable, "", s, DataViewRowState.CurrentRows);

                    }

                    internal IRowsReader GetRows(myFilterConsumer ff, Entity table, IEnumerable<ColumnBase> columns, IFilter filter, bool reversed, bool firstRowOnly)
                    {
                        var shortFf = new object[_indexOfFirstKeyColumnNotFilteredByView];
                        for (int i = 0; i < _indexOfFirstKeyColumnNotFilteredByView; i++)
                        {
                            shortFf[i] = ff.Keys[i];
                        }
#if DEBUG

                        _forTestingSelectsFromViews++;
#endif
                        return new DataTableSelectResult(() =>
                        {
                            var j = _dataView.FindRows(shortFf);

                            var result = GetRowsArray(ff, j, _indexOfFirstKeyColumnNotFilteredByView);
                            var sortHelper = ff.GetSortHelper();

                            if (firstRowOnly && result.Length > 0)
                            {
                                var mult = 1;
                                if (reversed)
                                    mult = -1;
                                var r = result[0];
                                for (int i = 1; i < result.Length; i++)
                                {
                                    if (sortHelper.Compare(r, result[i]) * mult > 0)
                                        r = result[i];
                                }
                                return new DataRow[] { r };
                            }
                            Array.Sort(result, sortHelper);
                            return result;
                        }, table, columns, reversed, _dataTable, ff.CheckRow);

                    }


                }
                private IRowsReader GetPartialIndexResult(myFilterConsumer ff, int i, DataTable dataTable, Entity table, IEnumerable<ColumnBase> columns, IFilter filter, bool reversed, bool firstRowOnly)
                {
                    PartialView result;
                    if (!_partialViews.TryGetValue(i, out result))
                    {
                        lock (this)
                        {
                            if (!_partialViews.TryGetValue(i, out result))
                            {
                                _partialViews.Add(i, result = new PartialView(i, this, dataTable));
                            }
                        }
                    }
                    return result.GetRows(ff, table, columns, filter, reversed, firstRowOnly);
                }

                void InitView(DataTable dataTable)
                {
                    if (_view == null)
                        lock (this)
                        {
                            _view = new DataView(dataTable, "", _sortString, DataViewRowState.CurrentRows);
                        }
                }


            }

            Dictionary<string, IndexInfo> _indexes = new Dictionary<string, IndexInfo>();
            public IRowsReader GetRows(Entity table, IEnumerable<ColumnBase> columns, IFilter filter, string sortString, Sort s, bool firstRowOnly)
            {
                IndexInfo info;
                if (!_indexes.TryGetValue(sortString, out info))
                {
                    lock (_indexes)
                    {
                        if (!_indexes.TryGetValue(sortString, out info))
                        {
                            info = new IndexInfo(s, sortString);
                            _indexes.Add(sortString, info);
                        }
                    }
                }
                return info.GetRows(table, _table, columns, filter, s.Reversed, firstRowOnly);

            }
        }

        Dictionary<DataTable, TableInfo> _tableInfos = new Dictionary<DataTable, TableInfo>();
        public IRowsReader TryGetRowsByView(Entity table, IEnumerable<ColumnBase> columns, DataTable dataTable, IFilter filter, Sort sort, bool firstRowOnly)
        {
            var sortString = GetSortString(sort);
            if (sortString.Length == 0)
                return null;
            TableInfo result;
            if (!_tableInfos.TryGetValue(dataTable, out result))
            {
                lock (_tableInfos)
                {
                    if (!_tableInfos.TryGetValue(dataTable, out result))
                    {
                        result = new TableInfo(dataTable);
                        _tableInfos.Add(dataTable, result);
                    }
                }
            }
            return result.GetRows(table, columns, filter, sortString.ToString(), sort, firstRowOnly);

        }

        static string GetSortString(Sort sort, int limit = int.MaxValue)
        {

            var sortString = new StringBuilder();
            int i = 0;
            foreach (var segment in sort.Segments)
            {
                if (sortString.Length > 0)
                    sortString.Append(",");
                sortString.Append("[" + segment.Column.Name.Replace("]", "]") + "]");
                sortString.Append(segment.Direction == SortDirection.Descending ? " desc " : " asc ");
                if (i++ == limit)
                    break;
            }

            return sortString.ToString();
        }

        class myRow
        {
            internal InnerRow MainRow { get { return _innerRows[0]; } }
            internal class InnerRow : IRow, DataRowWrapper
            {
                System.Data.DataRow _row;
                Entity _table;
                IRowStorage _storage;
                IEnumerable<ColumnBase> _columns;
                public InnerRow(System.Data.DataRow row, Entity table, IRowStorage storage, IEnumerable<ColumnBase> columns)
                {
                    _storage = storage;
                    _row = row;
                    _table = table;
                    _columns = columns;
                }

                public IValueLoader Load(ColumnBase column)
                {
                    IValueLoader result = null;
                    if (_table == column.Entity)
                    {
                        object v = null;
                        if (_row.Table.Columns.Contains(column.Name))
                            v = _row[column.Name];
                        result = new ObjectBridgeToDataLoader(v);
                    };
                    return result;
                }


                public void Update(IEnumerable<ColumnBase> columns, IEnumerable<IValue> values, bool verifyRowHasNotChangedSinceLoaded)
                {
                    new DataRowUpdaterForReal(_row, _table).Update(columns, values);
                }

                public void Delete(bool verifyRowHasNotChangedSinceLoaded)
                {
                    new DataRowUpdaterForReal(_row, _table).Delete();
                }


                public void Lock()
                {

                }

                public void ReloadData()
                {
                    if (_row.RowState == DataRowState.Deleted || _row.RowState == DataRowState.Detached)
                        throw new DatabaseErrorException(DatabaseErrorType.RowDoesNotExist, DatabaseErrorHandlingStrategy.Rollback);
                    else
                        foreach (var column in _columns)
                        {
                            _storage.SetValue(column, Load(column));
                        }
                }

                public bool IsEqualTo(IRow row)
                {
                    var x = row as DataRowWrapper;
                    if (x != null)
                        return x.IsEqualTo(_row);
                    return false;
                }

                public void Unlock()
                {
                }


                public IValue GetValueOf(ColumnBase columnBase)
                {
                    return _storage.GetValue(columnBase) ?? columnBase.LoadFrom(Load(columnBase));
                }

                public bool IsEqualTo(DataRow dr)
                {
                    return _row == dr;
                }
            }
            List<InnerRow> _innerRows = new List<InnerRow>();

            public myRow(IRowStorage storage, DataRow dr, Entity entity, IEnumerable<ColumnBase> columns)
            {
                _innerRows.Add(new InnerRow(dr, entity, storage, columns));
            }



        }
        #endregion








        class myTestInstancesTransaction : ITransaction
        {
            int _numOfInstances;

            public myTestInstancesTransaction(int numOfInstances)
            {
                _numOfInstances = numOfInstances;
            }

            public void Commit()
            {
                //_instance.ShouldBe(_numOfInstances);
            }

            public void Rollback()
            {
                //_instance.ShouldBe(_numOfInstances);
            }
        }

        static int __instance = 0;
        static object _lock = new object();

        internal static void AddCount()
        {
#if DEBUG
            lock (_lock)
                __instance++;
#endif
        }

        internal static void RemoveCount()
        {
#if DEBUG
            lock (_lock)
                __instance--;
#endif
        }

        internal static void AssertActiveSelectResults(int number)
        {
            __instance.ShouldBe(number, "Active datatableDataProvider select results");
        }

        internal static Action GetCurrentActiveSelectResultAsserter()
        {
            int i = __instance;
            return delegate
                       {
                           AssertActiveSelectResults(i);
                       };
        }

        IRowsSource IEntityDataProvider.ProvideRowsSource(Entity entity)
        {
            if (string.IsNullOrEmpty(entity.EntityName))
                entity.EntityName = "untitled";

            var result = new myCommandFactory(entity, GetTableFor(entity), this);

            return result;
        }

        ITransaction IEntityDataProvider.BeginTransaction()
        {
            return new myTestInstancesTransaction(__instance);

        }

        bool IEntityDataProvider.SupportsTransactions
        {
            get { return false; }
        }

        public bool RequiresTransactionForLocking
        {
            get
            {
                return false;
            }
        }

        public void Dispose()
        {

        }
    }

    internal class MultipleDataTableRow : IRow, DataRowWrapper
    {
        System.Data.DataRow _row;
        Entity _table;
        IEnumerable<ColumnBase> _columns;
        public MultipleDataTableRow(System.Data.DataRow row, Entity table, IEnumerable<ColumnBase> columns)
        {
            _columns = columns;
            _row = row;
            _table = table;
        }

        public IValueLoader Load(ColumnBase column)
        {
            IValueLoader result = null;
            if (_table == column.Entity)
            {
                object v = null;
                if (_row.Table.Columns.Contains(column.Name))
                    v = _row[column.Name];
                result = new ObjectBridgeToDataLoader(v);
            };
            return result;
        }



        public void Update(IEnumerable<ColumnBase> columns, IEnumerable<IValue> values, bool verifyRowHasNotChangedSinceLoaded)
        {
            new DataRowUpdaterForReal(_row, _table).Update(columns, values);
        }

        public void Lock()
        {
            if (_row.RowState == DataRowState.Deleted)
                throw new DatabaseErrorException(DatabaseErrorType.RowDoesNotExist, DatabaseErrorHandlingStrategy.Rollback);
        }

        public void ReloadData()
        {
            if (_row.RowState == DataRowState.Deleted)
                throw new DatabaseErrorException(DatabaseErrorType.RowDoesNotExist, DatabaseErrorHandlingStrategy.Rollback);
            else
                foreach (var column in _columns)
                {
                    _storage.SetValue(column, Load(column));
                }
        }

        public bool IsEqualTo(IRow row)
        {
            var x = row as DataRowWrapper;
            if (x != null)
                return x.IsEqualTo(_row);
            return false;
        }

        public void Unlock()
        {
        }

        IRowStorage _storage;

        public void Delete(bool verifyRowHasNotChangedSinceLoaded)
        {
            new DataRowUpdaterForReal(_row, _table).Delete();

        }


        public void Dispose()
        {
        }

        public bool AreYou(Entity e)
        {
            return _table == e;
        }

        public void SetStorage(IRowStorage storage)
        {
            _storage = storage;
            foreach (var column in _columns)
            {
                storage.SetValue(column, Load(column));
            }
        }

        public IValue GetValueOf(ColumnBase column)
        {
            return _storage.GetValue(column) ?? column.LoadFrom(Load(column));
        }

        public bool IsEqualTo(DataRow dr)
        {
            return _row == dr;
        }
    }

    interface DataRowWrapper
    {
        bool IsEqualTo(DataRow dr);
    }
}

namespace Firefly.Box.Data
{
    interface GetDataForRow
    {
        void SetValue(object value, Type type);
        void AllowNull();
        void SaveColumn(ColumnBase column);
    }
    class DataRowGetDataForRow : GetDataForRow
    {
        DataRow _dr;
        string _dbName;

        public DataRowGetDataForRow(DataRow dr, string dbName)
        {
            _dr = dr;
            _dbName = dbName;
        }

        public void SetValue(object value, Type type)
        {
            try
            {
                _dr[_dbName] = value;
            }
            catch
            {
                if (!_dr.Table.Columns.Contains(_dbName))
                {
                    _dr.Table.Columns.Add(_dbName, type);
                    _dr[_dbName] = value;
                }
            }
        }

        public void VerifyColumn(Type type)
        {
            if (!_dr.Table.Columns.Contains(_dbName))
            {
                _dr.Table.Columns.Add(_dbName, type);
            }
        }

        public void AllowNull()
        {
            _dr.Table.Columns[_dbName].AllowDBNull = true;
        }

        public void SaveColumn(ColumnBase column)
        {
            throw new InvalidOperationException();
        }
    }
    class SaveColumnToDataRow : IFilterItemSaver
    {
        GetDataForRow _client;
        public SaveColumnToDataRow(GetDataForRow client)
        {
            _client = client;
        }



        public void SaveInt(int value)
        {

            _client.SetValue(value, typeof(int));
        }

        public void SaveDecimal(decimal value, byte precision, byte scale)
        {

            _client.SetValue(value, typeof(decimal));
        }

        public void SaveString(string value, int length, bool fixedWidth)
        {

            if (value == null)
                _client.SetValue(DBNull.Value, typeof(string));
            else
                _client.SetValue(value.TrimEnd(' ').ToString(), typeof(string));
        }

        public void SaveAnsiString(string value, int length, bool fixedWidth)
        {
            SaveString(value, length, fixedWidth);
        }

        public void SaveNull()
        {
            //VerifyColumn(typeof(decimal));
            _client.AllowNull();

            _client.SetValue(DBNull.Value, typeof(object));
        }

        public void SaveDateTime(DateTime value)
        {

            _client.SetValue(value, typeof(DateTime));
        }

        public void SaveTimeSpan(TimeSpan value)
        {

            _client.SetValue(value, typeof(TimeSpan));
        }

        public void SaveBoolean(bool value)
        {
            _client.SetValue(value, typeof(bool));
        }

        public void SaveByteArray(byte[] value)
        {
            if (value == null)
                _client.SetValue(DBNull.Value, typeof(byte[]));
            else
                _client.SetValue(value, typeof(byte[]));
        }

        public void SaveColumn(ColumnBase column)
        {
            _client.SaveColumn(column);
        }

        public void SaveEmptyDateTime()
        {
            _client.SetValue(Date.Empty, typeof(DateTime));
        }
    }


    class DataRowUpdaterForReal
    {
        DataRow _row;
        Entity _table;


        public DataRowUpdaterForReal(DataRow row, Entity table)
        {
            _row = row;
            _table = table;
        }

        public void Update(IEnumerable<ColumnBase> columns, IEnumerable<IValue> values)
        {
            Do(delegate
                   {

                       _row.BeginEdit();
                       var x = values.GetEnumerator();
                       foreach (ColumnBase v in columns)
                       {
                           x.MoveNext();
                           if (v.Entity == _table)
                           {
                               x.Current.SaveTo(
                                   new SaveColumnToDataRow(new DataRowGetDataForRow(_row, v.Name)));
                               ;
                           };
                       }
                       _row.EndEdit();
                   });
        }

        public void Delete()
        {
            Do(delegate
                   {
                       _row.Delete();
                   });
        }


        void Do(Action a)
        {
            try
            {
                a();
            }
            catch (System.Data.ConstraintException e)
            {
                throw new DatabaseErrorException(DatabaseErrorType.DuplicateIndex, e);
            }
        }



    }
    class DataRowFilterChecker : IFilterBuilder
    {


        public bool CanWork = true;


        public bool IsEmpty = true;
        List<Predicate<DataRow>> _conditions = new List<Predicate<DataRow>>();
        DataTable _dataTable;
        public DataRowFilterChecker(DataTable dataTable)
        {
            _dataTable = dataTable;

        }
        internal static int MyCompare(object a, object b)
        {
            if (a is string && b is string && DataSetDataProvider.IgnoreCase)
                return string.Compare(a.ToString().TrimEnd(' '), b.ToString().TrimEnd(' '), true);
            return Comparer.Compare(a, b, true);
        }

        public void AddBetween(ColumnBase column, IFilterItem from, IFilterItem to)
        {
            IsEmpty = false;
            var x = new GetDataForFilter(_dataTable.Columns[column.Name]);
            var y = new SaveColumnToDataRow(x);
            from.SaveTo(y);
            x.SetValToFromVal();
            to.SaveTo(y);
            _conditions.Add(x.IsBetween);
        }

        class GetDataForFilter : GetDataForRow
        {
            public object _val;
            DataColumn _col;

            public GetDataForFilter(DataColumn col)
            {
                _col = col;

            }

            public void SetValue(object value, Type type)
            {
                _val = value;
            }



            public void AllowNull()
            {

            }

            public void SaveColumn(ColumnBase column)
            {

            }

            internal bool IsEqualTo(DataRow obj)
            {
                return Compare(obj) == 0;
            }

            private int Compare(DataRow obj)
            {

                return MyCompare(obj[_col], _val);
            }



            internal bool IsDifferentFrom(DataRow obj)
            {
                return Compare(obj) != 0;
            }

            internal bool IsGreaterOrEqualTo(DataRow obj)
            {
                return Compare(obj) >= 0;
            }

            internal bool IsLessOrEqualTo(DataRow obj)
            {
                return Compare(obj) <= 0;
            }

            internal bool IsLessThan(DataRow obj)
            {
                return Compare(obj) < 0;
            }

            internal bool IsGreaterThan(DataRow obj)
            {
                return Compare(obj) > 0;
            }
            object _fromVal;
            internal void SetValToFromVal()
            {

                _fromVal = _val;
                _val = null;
            }

            internal bool IsBetween(DataRow obj)
            {
                var data = obj[_col];
                return MyCompare(data, _fromVal) >= 0 && MyCompare(data, _val) <= 0;
            }
        }

        public virtual void AddEqualTo(ColumnBase column, IFilterItem item)
        {

            IsEmpty = false;
            var x = new GetDataForFilter(_dataTable.Columns[column.Name]);
            item.SaveTo(new SaveColumnToDataRow(x));
            _conditions.Add(x.IsEqualTo);


        }

        public void AddDifferentFrom(ColumnBase column, IFilterItem item)
        {
            IsEmpty = false;
            var x = new GetDataForFilter(_dataTable.Columns[column.Name]);
            item.SaveTo(new SaveColumnToDataRow(x));
            _conditions.Add(x.IsDifferentFrom);

        }

        public void AddStartsWith(ColumnBase column, IFilterItem item)
        {
            CanWork = false;
        }

        public void AddGreaterOrEqualTo(ColumnBase column, IFilterItem item)
        {
            IsEmpty = false;
            var x = new GetDataForFilter(_dataTable.Columns[column.Name]);
            item.SaveTo(new SaveColumnToDataRow(x));
            _conditions.Add(x.IsGreaterOrEqualTo);
        }

        public void AddLessOrEqualTo(ColumnBase column, IFilterItem item)
        {
            IsEmpty = false;
            var x = new GetDataForFilter(_dataTable.Columns[column.Name]);
            item.SaveTo(new SaveColumnToDataRow(x));
            _conditions.Add(x.IsLessOrEqualTo);
        }

        public void AddLessThan(ColumnBase column, IFilterItem item)
        {
            IsEmpty = false;
            var x = new GetDataForFilter(_dataTable.Columns[column.Name]);
            item.SaveTo(new SaveColumnToDataRow(x));
            _conditions.Add(x.IsLessThan);
        }

        public void AddGreaterThan(ColumnBase column, IFilterItem item)
        {
            IsEmpty = false;
            var x = new GetDataForFilter(_dataTable.Columns[column.Name]);
            item.SaveTo(new SaveColumnToDataRow(x));
            _conditions.Add(x.IsGreaterThan);
        }


        public void AddWhere(string filterText, params IFilterItem[] formatItems)
        {
            CanWork = false;
        }

        public void AddOr(IFilter a, IFilter b)
        {
            CanWork = false;
        }

        public void AddTrueCondition()
        {
            IsEmpty = false;
        }

        public void AddLessOrEqualWithWildcard(TextColumn column, Text value, IFilterItem filterItem)
        {
            CanWork = false;
        }


        public bool CheckConditions(DataRow r)
        {
            for (int i = 0; i < _conditions.Count; i++)
            {
                if (!_conditions[i](r))
                    return false;
            }
            return true;
        }
    }
}
