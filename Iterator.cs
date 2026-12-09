using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.Data.UnderConstruction
{

    public class Row : IIteratorRow, IRowStorage
    {
        public T Get<T>(TypedColumnBase<T> column)
        {
            var x = new myValueSaverAndLoader();
            if (_values.ContainsKey(column))
                _values[column].SaveTo(x);
            else
                _originalValues[column].SaveTo(x);
            return column.Storage.LoadFrom(x);
        }
        public T GetOriginal<T>(TypedColumnBase<T> column)
        {
            var x = new myValueSaverAndLoader();
            _originalValues[column].SaveTo(x);
            return column.Storage.LoadFrom(x);
        }




        class myValueSaverAndLoader : IValueSaver, IValueLoader
        {
            object _value;

            public void SaveInt(int value)
            {
                _value = value;
            }

            public void SaveDecimal(decimal value, byte precision, byte scale)
            {
                _value = value;
            }

            public void SaveString(string value, int length, bool fixedWidth)
            {
                _value = value;
            }

            public void SaveAnsiString(string value, int length, bool fixedWidth)
            {
                _value = value;
            }

            public void SaveNull()
            {
                _value = null;
            }

            public void SaveDateTime(DateTime value)
            {
                _value = value;
            }

            public void SaveTimeSpan(TimeSpan value)
            {
                _value = value;
            }

            public void SaveBoolean(bool value)
            {
                _value = value;
            }

            public void SaveByteArray(byte[] value)
            {
                _value = value;
            }

            public bool IsNull()
            {
                return _value == null;
            }

            public Number GetNumber()
            {
                return Number.Cast(_value);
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
                throw new NotImplementedException();
            }

            public bool GetBoolean()
            {
                return (bool)_value;
            }

            public byte[] GetByteArray()
            {
                return (byte[])_value;
            }

            public void SaveEmptyDateTime()
            {
                _value = Date.Empty;
            }
        }

        Dictionary<ColumnBase, IValue> _originalValues = new Dictionary<ColumnBase, IValue>(),
            _values = new Dictionary<ColumnBase, IValue>();
        IValue IRowStorage.GetValue(ColumnBase column)
        {
            return _originalValues[column];
        }
        public IValue GetValue(ColumnBase column)
        {
            if (_values.ContainsKey(column))
                return _values[column];
            return _originalValues[column];
        }

        void IRowStorage.SetValue(ColumnBase column, IValueLoader value)
        {
            var val = column.LoadFrom(value);
            if (_originalValues.ContainsKey(column))
                _originalValues[column] = val;
            else
                _originalValues.Add(column, val);
        }

        void IIteratorRow.LoadRowFrom(IRowsReader row)
        {
            _row = row.GetRow(this);
        }

        IRow _row;
        internal DataType GetValueAsDatatype(ColumnBase column)
        {
            DataType result = null;
            GetValueAsDatatype(column as TypedColumnBase<Text>, x => result = x);
            GetValueAsDatatype(column as TypedColumnBase<Number>, x => result = x);
            GetValueAsDatatype(column as TypedColumnBase<Date>, x => result = x);
            GetValueAsDatatype(column as TypedColumnBase<Time>, x => result = x);
            GetValueAsDatatype(column as TypedColumnBase<Bool>, x => result = x);
            return result;
        }
        void GetValueAsDatatype<T>(TypedColumnBase<T> column, Action<T> to)
        {
            if (column != null)
                to(Get(column));
        }
        public void Set(Firefly.Box.Data.NumberColumn column, Number value)
        {
            Set<Number>(column, value);
        }
        public void Set(Firefly.Box.Data.TextColumn column, Text value)
        {
            Set<Text>(column, value);
        }

        public void Set<T>(TypedColumnBase<T> column, T value)
        {
            if (_values.ContainsKey(column))
                _values[column] = new myIValue<T>(value, column);
            else
                _values.Add(column, new myIValue<T>(value, column));
        }
        class myIValue<T> : IValue
        {
            T _value;
            TypedColumnBase<T> _storage;

            public myIValue(T value, TypedColumnBase<T> storage)
            {
                _value = value;
                _storage = storage;
            }

            public void SaveTo(IValueSaver saver)
            {
                _storage.Storage.SaveTo(_value, saver);
            }
        }

        public void UpdateDatabase()
        {
            if (_values.Count == 0)
                return;
            var c = new List<ColumnBase>();
            var v = new List<IValue>();
            foreach (var value in _values)
            {
                c.Add(value.Key);
                v.Add(value.Value);
            }
            if (_row != null)
                _row.Update(c, v, false);
            else
            {
                _row = _insertCommand(c, v, this,c);
            }
            foreach (var value in _values)
            {
                if (_originalValues.ContainsKey(value.Key))
                    _originalValues[value.Key] = value.Value;
                else
                    _originalValues.Add(value.Key, value.Value);
            }
            _values.Clear();

        }

        Func<IEnumerable<ColumnBase>, IEnumerable<IValue>, IRowStorage,IEnumerable<ColumnBase>, IRow> _insertCommand;
        public bool WasChanged { get { return _values.Count > 0 || _row == null; } }

        void IIteratorRow.YouAreANewRow(IEnumerable<ColumnBase> columns, Func<IEnumerable<ColumnBase>, IEnumerable<IValue>, IRowStorage,IEnumerable<ColumnBase>, IRow> insertCommand)
        {

            _insertCommand = insertCommand;
            foreach (var column in columns)
            {
                var x = new myValueSaverAndLoader();
                column.SaveDefaultValueTo(x);
                _originalValues.Add(column, column.LoadFrom(x));
            }
        }


        public void CancelChanges()
        {
            _values.Clear();
        }

        public void Delete()
        {
            _row.Delete(false);
        }

        public void Lock()
        {
            _row.Lock();
        }

        public void Unlock()
        {
            _row.Unlock();
        }
    }
    public class Iterator : GenericIterator<Row>
    {
        public Iterator(Entity e, params ColumnBase[] columns)
            : base(e, () => new Row(), columns)
        {
        }


    }

    public interface IIteratorRow
    {
        void LoadRowFrom(IRowsReader row);
        T Get<T>(TypedColumnBase<T> column);
        void YouAreANewRow(IEnumerable<ColumnBase> columns, Func<IEnumerable<ColumnBase>, IEnumerable<IValue>, IRowStorage,IEnumerable<ColumnBase>, IRow> insertCommand);
    }

    public interface IBatchRowCreator<T>:IDisposable where T : class, IIteratorRow
    {
        T CreateRow();
    }


    public class GenericIterator<T>
        where T : class, IIteratorRow
    {
        ColumnBase[] _columns;
        Func<T> _factory;
        Entity _e;
        public GenericIterator(Entity e, Func<T> factory, params ColumnBase[] columns)
        {

            _columns = columns;
            if (_columns.Length == 0)
                _columns = e.Columns.ToArray();
            _factory = factory;
            _e = e;
            _getIFilter = x => FilterBase.GetIFilter(x, true, _e);
        }
        public T[] Select(Sort sort)
        {
            return Select(new FilterCollection(), sort);
        }
        public T[] Select(FilterBase filter)
        {
            return Select(filter, new Sort());
        }

        public T[] Select(FilterBase filter, Sort sort)
        {
            return InternalSelect(_columns, filter, sort, false);
        }

        public IBatchRowCreator<T> GetBatchRowsCreator()
        {
            return new myBatchRowCreator(this);
        }

        class myBatchRowCreator : IDisposable, IBatchRowCreator<T>
        {
            IRowsSource _rs;
            GenericIterator<T> _parent;

            public myBatchRowCreator( GenericIterator<T> parent)
            {
                _parent = parent;
                _rs = _parent._e.GetRowsSourceUnderConstruction();
                
            }

            public void Dispose()
            {
                _rs.Dispose();
            }

            public T CreateRow()
            {
                var r = _parent._factory();
                r.YouAreANewRow(_parent._columns, _rs.Insert);
                return r;
            }
        }

        public Func<FilterBase, IFilter> _getIFilter;
        public T CreateRow()
        {
            var r = _factory();
            using (var rs = _e.GetRowsSourceUnderConstruction())
            {
                r.YouAreANewRow(_columns, rs.Insert);
            }



            return r;
        }

        T[] InternalSelect(ColumnBase[] columns, FilterBase filter, Sort sort, bool firstRowOnly)
        {
            var l = new List<T>();
            using (var rs = _e.GetRowsSourceUnderConstruction())
            {
                using (var x = rs.ExecuteCommand(columns, _getIFilter(filter), sort, firstRowOnly, false, false))
                {
                    while (x.Read())
                    {
                        var r = _factory();
                        r.LoadRowFrom(x);

                        l.Add(r);
                    }
                }
            }
            return l.ToArray();
        }
        public IEnumerable<T> SelectCommand()
        {
            return SelectCommand(new FilterCollection(), new Sort());
        }
        public IEnumerable<T> SelectCommand(Sort sort)
        {
            return SelectCommand(new FilterCollection(), sort);
        }
        public IEnumerable<T> SelectCommand(FilterBase filter)
        {
            return SelectCommand(filter, new Sort());
        }

        public IEnumerable<T> SelectCommand(FilterBase filter, Sort sort)
        {
            return InternalSelectCommand(_columns, filter, sort, false);
        }
        IEnumerable<T> InternalSelectCommand(ColumnBase[] columns, FilterBase filter, Sort sort, bool firstRowOnly)
        {
            return new myEnumerable(this, rs => rs.ExecuteCommand(columns, _getIFilter(filter), sort, firstRowOnly, false, false));

        }
        class myEnumerable : IEnumerable<T>
        {
            GenericIterator<T> _parent;
            Func<IRowsSource, IRowsReader> _reader;

            public myEnumerable(GenericIterator<T> parent, Func<IRowsSource, IRowsReader> reader)
            {
                _parent = parent;
                _reader = reader;
            }


            class myEnumerator : IEnumerator<T>
            {
                GenericIterator<T> _parent;
                IRowsReader _reader;
                IRowsSource _source;

                public myEnumerator(GenericIterator<T> parent, IRowsReader reader, IRowsSource source)
                {
                    _parent = parent;
                    _reader = reader;
                    _source = source;
                }

                public void Dispose()
                {
                    _reader.Dispose();
                    _source.Dispose();
                }

                public bool MoveNext()
                {
                    return _reader.Read();
                }

                public void Reset()
                {
                    throw new NotImplementedException();
                }

                public T Current
                {
                    get
                    {
                        var r = _parent._factory();
                        r.LoadRowFrom(_reader);

                        return r;
                    }
                }

                object IEnumerator.Current
                {
                    get { return Current; }
                }
            }
            public IEnumerator<T> GetEnumerator()
            {
                var rs = _parent._e.GetRowsSourceUnderConstruction();
                return new myEnumerator(_parent, _reader(rs), rs);
            }

            IEnumerator IEnumerable.GetEnumerator()
            {
                return GetEnumerator();
            }
        }

        public ColumnType GetValue<ColumnType>(TypedColumnBase<ColumnType> column, FilterBase filter)
        {
            bool val;
            return GetValue(column, filter, new Sort(), out val);
        }

        public T GetRow(FilterBase filter)
        {
            var x = InternalSelect(_columns, filter, new Sort(), true);
            if (x.Length == 0)
                return null;
            return x[0];
        }

        public ColumnType GetValue<ColumnType>(TypedColumnBase<ColumnType> column, FilterBase filter, Sort sort, out bool valueFound)
        {

            var x = InternalSelect(new ColumnBase[] { column }, filter, sort, false);
            if (x.Length > 0)
            {
                valueFound = true;
                return x[0].Get(column);
            }
            valueFound = false;
            return column.DefaultValue;

        }

        public T[] Select()
        {
            return Select(new FilterCollection(), new Sort());
        }

    }
}
