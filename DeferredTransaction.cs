using System;
using System.Collections.Generic;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.DataAccess;
using Firefly.Box.DataAccess.Transactions;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;

namespace Firefly.Box.Engine
{
    class SessionTransaction : Transaction
    {
        TaskTransactionContainer _task;
        SavedStateClass _state = new SavedStateClass();
        public SessionTransaction(TaskTransactionContainer task)
        {
            _task = task;
            task.AddStateTo(_state.Add);
        }

        public void OpenTransaction(TransactionTypeStrategy transactionTypeStrategy, MonitoredDatabaseClient monitorClient)
        {
            throw new Error.ShouldntHappen("a transaction is already open");
        }

        public void IsThereAnOpenTransaction(Action<Transaction, TransactionType> yes)
        {
            yes(this, TransactionType.Virtual);
        }

        public void AParentTransactionWasOpened(DbTransaction t, MonitoredDatabaseClient monitorClient)
        {
        }

        void Rollback()
        {

            ResetTransaction();
            _task.RollbackHappened();
            _state.Restore();
        }
        void ResetTransaction()
        {
            _task.SetTransaction(new WithinTransaction(_task));
        }

        public void RollbackIfYouAreARootTransaction()
        {
            Rollback();
        }

        public void Commit(MonitoredDatabaseClient monitorClient)
        {
            while (_operations.Count > 0)
                _operations.Dequeue()();

            ResetTransaction();
        }

        public void AProviderWasAdded(TransactionProvider provider, MonitoredDatabaseClient monitorClient)
        {
        }

        public void Catched(RollbackException e, Action callMeIfYouRollbacked)
        {
            if (e.Recover)
            {
                _task.RecoverFromRowLevelExceptionWithoutRollback();
                return;
            }
            Rollback();
            callMeIfYouRollbacked();
        }

        public IRowsSource WrapRowsSource(IRowsSource wrapMe)
        {
            return wrapMe;
            // Actual Session Transaction Implementation
            return new myRowsSourceWrapper(this, wrapMe);
        }

        public bool IsOptimisticConcurrencyRequired()
        {
            return true;
        }

        Queue<Action> _operations = new Queue<Action>();
        Dictionary<myRow, Dictionary<ColumnBase, IValue>> _updatedRowValues = new Dictionary<myRow, Dictionary<ColumnBase, IValue>>();

        class myRowsSourceWrapper : IRowsSource
        {
            IRowsSource _wrapped;
            SessionTransaction _parent;

            public myRowsSourceWrapper(SessionTransaction parent, IRowsSource wrapped)
            {
                _parent = parent;
                _wrapped = wrapped;
            }

            public void Dispose()
            {
                _wrapped.Dispose();
            }

            public IRowsProvider CreateReader(IEnumerable<ColumnBase> selectedColumns, IFilter where, Sort sort, IEnumerable<IJoin> joins, bool disableCache)
            {
                return new myRowsProvider(this, _wrapped.CreateReader(selectedColumns, where, sort, joins, disableCache));
            }

            class myRowsProvider : IRowsProvider
            {
                myRowsSourceWrapper _parent;
                IRowsProvider _wrapped;

                public myRowsProvider(myRowsSourceWrapper parent, IRowsProvider wrapped)
                {
                    _parent = parent;
                    _wrapped = wrapped;
                }

                public IRowsReader FromStart()
                {
                    return new myRowsReader(_parent, _wrapped.FromStart());
                }

                public IRowsReader From(IFilter filter, bool reverse)
                {
                    return new myRowsReader(_parent, _wrapped.From(filter, reverse));
                }

                public IRowsReader From(IRow row, bool reverse)
                {
                    return new myRowsReader(_parent, _wrapped.From(row, reverse));
                }

                public IRowsReader FromEnd()
                {
                    return new myRowsReader(_parent, _wrapped.FromEnd());
                }

                public IRowsReader After(IRow row, bool reverse)
                {
                    return new myRowsReader(_parent, _wrapped.After(row, reverse));
                }

                public IRowsReader Find(IFilter filter, bool reverse)
                {
                    return new myRowsReader(_parent, _wrapped.Find(filter, reverse));
                }
            }

            class myRowsReader : IRowsReader
            {
                myRowsSourceWrapper _parent;
                IRowsReader _wrapped;

                public myRowsReader(myRowsSourceWrapper parent, IRowsReader wrapped)
                {
                    _parent = parent;
                    _wrapped = wrapped;
                }

                public void Dispose()
                {
                    _wrapped.Dispose();
                }

                public bool Read()
                {
                    return _wrapped.Read();
                }

                public IRow GetRow(IRowStorage c)
                {
                    var s = new myRowStorage(c);
                    var r = _wrapped.GetRow(s);
                    var row = new myRow(_parent._parent, () => r);
                    Dictionary<ColumnBase, IValue> updatedRowValues;
                    if (_parent._parent._updatedRowValues.TryGetValue(row, out updatedRowValues))
                    {
                        s.SetValues.ForEach(
                            action => action(
                                (cb, l) =>
                                {
                                    IValue v;
                                    if (updatedRowValues.TryGetValue(cb, out v))
                                    {
                                        var x = new myValueSaverAndLoader();
                                        v.SaveTo(x);
                                        c.SetValue(cb, x);
                                    }
                                    else
                                        c.SetValue(cb, l);
                                }));
                    }
                    else
                        s.SetValues.ForEach(action => action(c.SetValue));
                    return row;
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

                    public void SaveEmptyDateTime()
                    {
                        _value = Date.Empty;
                    }
                }

                class myRowStorage : IRowStorage
                {
                    IRowStorage _wrapped;

                    public myRowStorage(IRowStorage wrapped)
                    {
                        _wrapped = wrapped;
                    }

                    public IValue GetValue(ColumnBase column)
                    {
                        return _wrapped.GetValue(column);
                    }

                    public List<Action<Action<ColumnBase, IValueLoader>>> SetValues = new List<Action<Action<ColumnBase, IValueLoader>>>();
                    public void SetValue(ColumnBase column, IValueLoader value)
                    {
                        SetValues.Add(action => action(column, value));
                    }
                }

                public IRow GetJoinedRow(Entity e, IRowStorage c)
                {
                    return _wrapped.GetJoinedRow(e, c);
                }
            }

            public IRowsReader ExecuteReader(IEnumerable<ColumnBase> selectedColumns, IFilter where, Sort sort, IEnumerable<IJoin> joins, bool lockAllRows)
            {
                return new myRowsReader(this, _wrapped.ExecuteReader(selectedColumns, where, sort, joins, lockAllRows));
            }

            public IRowsReader ExecuteCommand(IEnumerable<ColumnBase> selectedColumns, IFilter filter, Sort sort, bool firstRowOnly, bool shouldBeOnlyOneRowThatMatchesTheFilter, bool lockAllRows)
            {
                return new myRowsReader(this, _wrapped.ExecuteCommand(selectedColumns, filter, sort, firstRowOnly, shouldBeOnlyOneRowThatMatchesTheFilter, lockAllRows));
            }

            public IRow Insert(IEnumerable<ColumnBase> columns, IEnumerable<IValue> values, IRowStorage storage, IEnumerable<ColumnBase> selectedColumns)
            {
                IRow row = null;
                _parent._operations.Enqueue(() => row = _wrapped.Insert(columns, values, storage,selectedColumns));
                return new myRow(_parent, () => row);
            }

            public bool IsOrderBySupported(Sort sort)
            {
                return _wrapped.IsOrderBySupported(sort);
            }

        }
        class myRow : IRow
        {
            SessionTransaction _parent;
            Func<IRow> _wrapped;

            public myRow(SessionTransaction parent, Func<IRow> wrapped)
            {
                _parent = parent;
                _wrapped = wrapped;
            }

            public void Delete(bool verifyRowHasNotChangedSinceLoaded)
            {
                _parent._operations.Enqueue(() => _wrapped().Delete(verifyRowHasNotChangedSinceLoaded));
            }

            public void Update(IEnumerable<ColumnBase> columns, IEnumerable<IValue> values, bool verifyRowHasNotChangedSinceLoaded)
            {
                _parent._operations.Enqueue(() => _wrapped().Update(columns, values, verifyRowHasNotChangedSinceLoaded));

                Dictionary<ColumnBase, IValue> updatedRowValues;
                if (!_parent._updatedRowValues.TryGetValue(this, out updatedRowValues))
                {
                    updatedRowValues = new Dictionary<ColumnBase, IValue>();
                    _parent._updatedRowValues.Add(this, updatedRowValues);
                }
                var columnsList = new List<ColumnBase>(columns);
                var valuesList = new List<IValue>(values);
                for (var i = 0; i < columnsList.Count; i++)
                    updatedRowValues[columnsList[i]] = valuesList[i];
            }

            public void Lock()
            {
                throw new NotImplementedException();
            }

            public void ReloadData()
            {
                _wrapped().ReloadData();
            }

            public bool IsEqualTo(IRow row)
            {
                throw new NotImplementedException();
            }

            public void Unlock()
            {
                throw new NotImplementedException();
            }

            public override bool Equals(object obj)
            {
                var x = obj as myRow;
                return x != null && _wrapped().IsEqualTo(x._wrapped());
            }

            public override int GetHashCode()
            {
                return 0;
            }
        }
    }
}
