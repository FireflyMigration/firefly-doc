using System;
using System.Collections.Generic;

using System.Text;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;

namespace Firefly.Box.Data.DataProvider.UnderConstruction
{
    public class InMemoryDatabase : IEntityDataProvider
    {
        public void Dispose()
        {

        }

        class Table
        {
            List<string> _primaryKeyColumns = new List<string>();
            public Table(Entity e)
            {
                foreach (var c in e.Columns)
                {
                    c.SaveDefaultValueTo(new myValueSaver(x=>_columns.Add(c.Name, new Column(x))));
                }
                foreach (var c in e.PrimaryKeyColumns)
                {
                    _primaryKeyColumns.Add(c.Name);
                }
                if (_primaryKeyColumns.Count == 0)
                    throw new InvalidOperationException("Entity must have a primary key. Entity:" + e.EntityName);
            }
            class Column
            {
                public readonly object _defaultValue;


                public Column(object defaultValue)
                {
                    _defaultValue = defaultValue;
                }
            }
            static Exception GetJoinError()
            {
                throw new InvalidOperationException("Joins are not allowed for in memory database");
            }
            class Row 
            {
                Table _parent;
                long _id;
                public Row(Table parent,long id)
                {
                    _parent = parent;
                    _id = id;

                }

                Dictionary<string, object> _values = new Dictionary<string, object>();
                public void SetValue(string key, object value)
                {
                    _values.Add(key, value);
                }



                bool _deleted = false;
                public bool IsDeleted { get { return _deleted; } }

                

                public void DoUpdate(IEnumerable<ColumnBase> columns, IEnumerable<IValue> values,bool forceDuplicateIndexCheck)
                {
                    var y = new Dictionary<string, object>(_values);
                    var ci = columns.GetEnumerator();
                    
                    foreach (var value in values)
                    {
                        ci.MoveNext();
                        value.SaveTo(new myValueSaver(x => y[ci.Current.Name] = x));
                    }

                    foreach (var c in _parent._primaryKeyColumns)
                    {
                        if (!Comparer.Equal(_values[c], y[c]))
                            forceDuplicateIndexCheck = true;
                    }
                    if (forceDuplicateIndexCheck)
                    {
                        var mf = new myFilter();
                        foreach (var c in _parent._primaryKeyColumns)
                        {
                            mf.AddColumn(c, y[c]);
                        }
                        if (_parent.GetRows(mf).Count > 0)
                            throw new DatabaseErrorException(DatabaseErrorType.DuplicateIndex);
                    }

                    _values = y;
                }


                public IRow GetRow(IRowStorage storage, IEnumerable<ColumnBase> columns)
                {
                    
                    return new myIRow(storage, this,columns);
                }
                public class myIRow:IRow
                {
                    IRowStorage _storage;
                    Row _parent;
                    IEnumerable<ColumnBase> _columns;
                    public myIRow(IRowStorage storage, Row parent,IEnumerable<ColumnBase> columns)
                    {
                        _storage = storage;
                        _parent = parent;
                        _columns = columns;
                        ReloadData();
                    }

                    public void Lock()
                    {
                        if (_parent._deleted)
                            throw new DatabaseErrorException(DatabaseErrorType.RowDoesNotExist, DatabaseErrorHandlingStrategy.Rollback);
                    }

                    public void ReloadData()
                    {
                        if (_parent._deleted)
                            throw new DatabaseErrorException(DatabaseErrorType.RowDoesNotExist, DatabaseErrorHandlingStrategy.Rollback);
                        else
                            foreach (var column in _columns)
                            {
                                _storage.SetValue(column, new myValueLoader(_parent._values[column.Name]));
                            }
                    }
                    public void Delete(bool verifyRowHasNotChangedSinceLoaded)
                    {
                        _parent._deleted = true;
                        _parent._parent._rows.Remove(_parent);

                    }

                    public void Update(IEnumerable<ColumnBase> columns, IEnumerable<IValue> values, bool verifyRowHasNotChangedSinceLoaded)
                    {
                        _parent.DoUpdate(columns, values, false);
                    }

                    public bool IsEqualTo(IRow row)
                    {
                        var r = row as myIRow;
                        if (r == null)
                            return false;
                        foreach (var c in _parent._parent._primaryKeyColumns)
                        {
                            if (!Comparer.Equal(_parent._values[c], r._parent._values[c]))
                                return false;
                        }
                        return true;

                    }

                    public void Unlock()
                    {

                    }

                    public IValue GetValueIValue(ColumnBase column)
                    {
                        return column.LoadFrom(new myValueLoader(_parent._values[column.Name]));
                    }
                }
                class myValueLoader : IValueLoader
                {
                    object _value;

                    public myValueLoader(object value)
                    {
                        _value = value;
                    }

                    public bool IsNull()
                    {
                        return _value == null;
                    }

                    public Number GetNumber()
                    {
                        return (decimal)_value;
                    }

                    public string GetString()
                    {
                        return (string)_value;
                    }

                    public DateTime GetDateTime()
                    {
                        return (DateTime)_value;
                    }

                    public TimeSpan GetTimeSpan()
                    {
                        return (TimeSpan) _value;
                    }

                    public bool GetBoolean()
                    {
                        return (bool)_value;
                    }

                    public byte[] GetByteArray()
                    {
                        return (byte[])_value;
                    }
                }

                public void YouWereDeleted()
                {
                    _deleted = true;
                }

                public object GetValue(string name)
                {
                    return _values[name];
                }

                public int SortCompareTo(Row row1, Sort sort)
                {

                    foreach (var segment in sort.Segments)
                    {
                        int compare = Comparer.Compare(_values[segment.Column.Name], row1._values[segment.Column.Name]) * (segment.Direction == SortDirection.Ascending ? 1 : -1);
                        if (compare != 0)
                            return compare;
                    }
                    return _id.CompareTo(row1._id);
                }

                
            }
            class myValueSaver : IFilterItemSaver
            {
                Action<object> _save;

                public myValueSaver(Action<object> save)
                {
                    _save = save;
                }

                public void SaveInt(int value)
                {
                    _save((decimal)value);
                }

                public void SaveDecimal(decimal value, byte precision, byte scale)
                {
                    _save(value);
                }

                public void SaveString(string value, int length, bool fixedWidth)
                {
                    _save(value.TrimEnd(' '));
                }

                public void SaveAnsiString(string value, int length, bool fixedWidth)
                {
                    _save(value.TrimEnd(' '));
                }

                public void SaveNull()
                {
                    _save(null);
                }

                public void SaveDateTime(DateTime value)
                {
                    _save(value);
                }

                public void SaveTimeSpan(TimeSpan value)
                {
                    _save(value);
                }

                public void SaveBoolean(bool value)
                {
                    _save(value);
                }

                public void SaveByteArray(byte[] value)
                {
                    _save(value);
                }

                public void SaveColumn(ColumnBase column)
                {
                    throw new NotSupportedException("Column in filter, joins are not allowed for in memory database");
                }

                public void SaveEmptyDateTime()
                {
                    _save(Date.Empty);
                }
            }

            Dictionary<string, Column> _columns = new Dictionary<string, Column>();
            

            List<Row> _rows = new List<Row>();
            long _id=0;
            public void Truncate()
            {
                _id = 0;
                _rows.Clear();
                foreach (var row in _rows)
                {
                    row.YouWereDeleted();
                }
                
            }

            public IRowsSource GetRowsSource(Entity entity)
            {
                return new myRowsSource(entity, this);
            }
            class myFilter : IFilterBuilder
            {
                List<Func<Row, bool>> _conditions = new List<Func<Row, bool>>();
                public void AddBetween(ColumnBase column, IFilterItem from, IFilterItem to)
                {
                    AddGreaterOrEqualTo(column, from);
                    AddLessOrEqualTo(column, to);
                }

                public void AddEqualTo(ColumnBase column, IFilterItem item)
                {
                    Add(column, item, x => x == 0);

                }

                public void AddDifferentFrom(ColumnBase column, IFilterItem item)
                {
                    Add(column, item, x => x != 0);
                }

                void Add(ColumnBase column, IFilterItem item, Func<int, bool> condition)
                {
                    object i = null;
                    item.SaveTo(new myValueSaver(x => i = x));
                    _conditions.Add(r => condition(Comparer.Compare(r.GetValue(column.Name), i)));
                }

                public void AddStartsWith(ColumnBase column, IFilterItem item)
                {
                    object i = null;
                    item.SaveTo(new myValueSaver(x => i = x));
                    _conditions.Add(r => r.GetValue(column.Name).ToString().StartsWith(i.ToString()));
                }

                public void AddGreaterOrEqualTo(ColumnBase column, IFilterItem item)
                {
                    Add(column, item, x => x >= 0);
                }

                public void AddLessOrEqualTo(ColumnBase column, IFilterItem item)
                {
                    Add(column, item, x => x <= 0);
                }

                public void AddLessThan(ColumnBase column, IFilterItem item)
                {
                    Add(column, item, x => x < 0);
                }

                public void AddGreaterThan(ColumnBase column, IFilterItem item)
                {
                    Add(column, item, x => x > 0);
                }

                public void AddWhere(string filterText, params IFilterItem[] formatItems)
                {
                    throw new InvalidOperationException("string based where is not allowed for In memory database");
                }

                public void AddOr(IFilter a, IFilter b)
                {
                    var af = new myFilter();
                    var bf = new myFilter();
                    a.AddTo(af);
                    b.AddTo(bf);
                    _conditions.Add(x => af.Matches(x) || bf.Matches(x));
                }
                public bool Matches(Row r)
                {
                    foreach (var c in _conditions)
                    {
                        if (!c(r))
                            return false;
                    }
                    return true;
                }

                public void AddTrueCondition()
                {

                }

                public void AddLessOrEqualWithWildcard(TextColumn column, Text value, IFilterItem filterItem)
                {

                    _conditions.Add(r => r.GetValue(column.Name).ToString().StartsWith(value.ToString()));
                }

                public void AddColumn(string s, object o)
                {
                    _conditions.Add(r => Comparer.Compare(r.GetValue(s), o) == 0);
                }
            }
            List<Row> GetRows(myFilter f)
            {
                var result = new List<Row>();
                foreach (var r in _rows)
                {
                    if (f.Matches(r))
                        result.Add(r);
                }
                return result;
            }
            class myRowsSource : IRowsSource
            {
                Entity _entity;
                Table _parent;

                public myRowsSource(Entity entity, Table parent)
                {
                    _entity = entity;
                    _parent = parent;
                }

                public void Dispose()
                {

                }

                public IRowsProvider CreateReader(IEnumerable<ColumnBase> selectedColumns, IFilter where, Sort sort, IEnumerable<IJoin> joins, bool disableCache)
                {
                    if (joins.GetEnumerator().MoveNext())
                        throw GetJoinError();
                    return new IRowsReaderProviderBridgeToNormalReader(_entity, where, sort,
                                                                           (filter, sort1) =>
                                                                           ExecuteReader(selectedColumns, filter, sort1, joins, false),
                                                                           (row, columnBase) =>
                                                                           {
                                                                               Row.myIRow r = (Row.myIRow)row;
                                                                               return r.GetValueIValue(columnBase);

                                                                           });
                }


                public IRowsReader ExecuteReader(IEnumerable<ColumnBase> selectedColumns, IFilter where, Sort sort, IEnumerable<IJoin> joins, bool lockAllRows)
                {
                    if (joins.GetEnumerator().MoveNext())
                        throw GetJoinError();
                    return GetRowsReader(selectedColumns, where, sort, false);
                }
                IRowsReader GetRowsReader(IEnumerable<ColumnBase> selectedColumns, IFilter where, Sort sort, bool reverse)
                {

                    var f = new myFilter();
                    where.AddTo(f);
                    List<Row> result = _parent.GetRows(f);
                    if (sort.Segments.Count > 0)
                    {
                        result.Sort((row, row1) => row.SortCompareTo(row1, sort));
                    }
                    if (reverse && !sort.Reversed || sort.Reversed && !reverse)
                        result.Reverse();
                    return new RowsReader(selectedColumns, result);
                }

                

                
                class RowsReader : IRowsReader
                {

                    IEnumerator<Row> _rows;
                    IEnumerable<ColumnBase> _columns;
                    public RowsReader(IEnumerable<ColumnBase> columns, IEnumerable<Row> rows)
                    {
                        _columns = columns;
                        _rows = rows.GetEnumerator();
                    }

                    public void Dispose()
                    {

                    }

                    public bool Read()
                    {
                        var result= _rows.MoveNext();
                        while (result && _rows.Current.IsDeleted)
                            result = _rows.MoveNext();
                        return result;

                    }

                    public IRow GetRow(IRowStorage c)
                    {
                        return _rows.Current.GetRow(c, _columns);
                    }

                    public IRow GetJoinedRow(Entity e, IRowStorage c)
                    {
                        throw GetJoinError();
                    }


                }

                public IRowsReader ExecuteCommand(IEnumerable<ColumnBase> selectedColumns, IFilter filter, Sort sort, bool firstRowOnly, bool shouldBeOnlyOneRowThatMatchesTheFilter, bool lockAllRows)
                {
                    return ExecuteReader(selectedColumns, filter, sort, new IJoin[0], false);
                }

                
                public IRow Insert(IEnumerable<ColumnBase> columns, IEnumerable<IValue> values, IRowStorage storage, IEnumerable<ColumnBase> selectedColumns)
                {
                    var r = new Row(_parent,_parent._id++);
                    foreach (var column in _parent._columns)
                    {
                        r.SetValue(column.Key, column.Value._defaultValue);
                    }
                    r.DoUpdate(columns, values,true);
                    _parent._rows.Add(r);

                    return r.GetRow(storage,columns);
                }



                public bool IsOrderBySupported(Sort sort)
                {
                    return true;
                }
            }

            public long CountRows()
            {
                return _rows.Count;
            }
        }

        Dictionary<string, Table> _tables = new Dictionary<string, Table>();
        public bool RequiresTransactionForLocking
        {
            get
            {
                return false;
            }
        }
        public IRowsSource ProvideRowsSource(Entity entity)
        {
            return Get(entity).GetRowsSource(entity);
        }
        Table Get(Entity e)
        {
            Table result;
            if (_tables.TryGetValue(e.EntityName, out result))
                return result;
            result = new Table(e);

            _tables.Add(e.EntityName, result);
            return result;
        }

        public ITransaction BeginTransaction()
        {
            throw new InvalidOperationException("Transactions are not allowed for In memory database");
        }

        public bool SupportsTransactions
        {
            get { return false; }
        }

        public bool Contains(Entity entity)
        {
            return _tables.ContainsKey(entity.EntityName);
        }

        public long CountRows(Entity entity)
        {
            return Get(entity).CountRows();
        }

        public void Drop(Entity entity)
        {
            _tables.Remove(entity.EntityName);
        }

        public void Truncate(Entity entity)
        {
            Get(entity).Truncate();
        }
    }
}
