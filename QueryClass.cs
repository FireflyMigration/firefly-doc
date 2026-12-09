using System;
using System.Collections.Generic;
using System.Data;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.DataAccess.DataProviders;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;

namespace WizardOfOz.Witch.DataAccess
{
    class QueryClass : Query, LookupQuery, QueryResultProvider
    {
        IQuerySource _sources;
        private List<IJoin> _joins = new List<IJoin>();
        Sort _sort, _sortForSelect;
        FilterCondition _filter;
        MonitoredDatabaseRunner _runner;
        IdentifierProvider _myIdentifier;
        HashSet<ColumnBase> _columns = new HashSet<ColumnBase>();
        private List<ColumnBase> _selectedColumns = new List<ColumnBase>();
        private IRowsSource _rowSource;
        bool _disableCache;
        bool _allowLockAllRows;
        Entity _primaryEntity;
        Func<bool> _useOptimisticConcurrency;
        bool _doNotUseCommand;
        public QueryClass(Entity table, IRowsSource source, IEnumerable<ColumnBase> selectedColumns, FilterCondition filter, Sort sort, MonitoredDatabaseRunner runner, bool disableCache, Func<bool> useOptimisticConcurrency, bool doNotUseCommand)
        {
            _doNotUseCommand = doNotUseCommand;
            _allowLockAllRows = table.AllowRowLocking;
            _sort = sort;
            _sortForSelect = _sort;
            _filter = filter;
            _myIdentifier = new myIdentifier(this);
            _rowSource = source;
            if (_rowSource == null)
                throw new NullReferenceException();
            _primaryEntity = table;
            _sources = new MainTableSource(table, selectedColumns, this);
            _disableCache = disableCache;

            _runner = runner;
            _useOptimisticConcurrency = useOptimisticConcurrency;
        }

        class myIdentifier : IdentifierProvider
        {
            QueryClass _parent;
            public myIdentifier(QueryClass parent)
            {
                _parent = parent;
            }


            public bool Contains(ColumnBase column)
            {
                return _parent._sources.Contains(column);
            }
        }
        class MainTableSource : QuerySource
        {


            public MainTableSource(Entity table, IEnumerable<ColumnBase> selectedColumns, QueryClass parent)
                : base(selectedColumns, parent, table)
            {

            }

            protected override void NotifiyLookupedRows(InnerRow row, bool isNewRow)
            {
            }


        }

        class InnerJoinQuerySource : QuerySource
        {
            protected FilterCondition _filter;
            LookupInAQuery _lookupInQuery;
            protected IdentifierProvider _identifier;

            public InnerJoinQuerySource(Entity table, IEnumerable<ColumnBase> selectedColumns, FilterCondition filter, LookupInAQuery lookupInAQuery, QueryClass parent)
                : base(selectedColumns, parent, table)
            {

                _filter = filter;
                _lookupInQuery = lookupInAQuery;
                _identifier = parent._myIdentifier;
                _useIndex = false;
            }

            protected override void NotifiyLookupedRows(InnerRow row, bool isNewRow)
            {
                _lookupInQuery.SetCurrentRow(isNewRow ? null : row, delegate (DataProviderRow r)
                                                   {
                                                       if (r != row && !r.IsNewRow())
                                                           row.SetDataProviderRow(r);
                                                   });
            }
            public override IFilter Where
            {
                get
                {
                    return new FilterConditionBridgeToIFilter(_filter, _identifier, true);
                }
            }
            public override bool IsOuterJoin
            {
                get { return false; }
            }

            public override myRow Populate(InnerRowHelper x, IRowsReader provider)
            {
                return new InnerRow(this, r => provider.GetJoinedRow(_entityInDb, r), x);

            }
        }
        class OuterJoinQuerySource : InnerJoinQuerySource
        {
            public OuterJoinQuerySource(Entity table, IEnumerable<ColumnBase> selectedColumns, FilterCondition filter, LookupInAQuery lookupInAQuery, QueryClass parent)
                : base(table, selectedColumns, filter, lookupInAQuery, parent)
            {
            }

            public override bool IsOuterJoin
            {
                get
                {
                    return true;
                }
            }

        }

        interface IQuerySource
        {
            bool Contains(ColumnBase column);
            IQuerySource Add(IQuerySource item);
            myRow Populate(InnerRowHelper myRow, IRowsReader provider);
            myRow PopulateNewRow(InnerRowHelper newRow);
            bool AddColumnIfItFits(ColumnBase column);
        }

        class JoniedQuerySource : IQuerySource
        {
            List<IQuerySource> _sources = new List<IQuerySource>();
            public bool Contains(ColumnBase column)
            {
                foreach (var table in _sources)
                {
                    if (table.Contains(column))
                        return true;
                }
                return false;
            }

            public IQuerySource Add(IQuerySource item)
            {
                _sources.Add(item);
                return this;
            }

            public myRow Populate(InnerRowHelper x, IRowsReader provider)
            {
                var xx = new JoinedRowsBundle();
                foreach (var source in _sources)
                {
                    xx.AddInnerRow(source.Populate(xx, provider));
                }
                return xx;
            }

            public myRow PopulateNewRow(InnerRowHelper newRow)
            {

                var x = new JoinedRowsBundle();
                foreach (var source in _sources)
                {
                    x.AddInnerRow(source.PopulateNewRow(x));
                }
                return x;
            }

            public bool AddColumnIfItFits(ColumnBase column)
            {
                foreach (var source in _sources)
                {
                    if (source.AddColumnIfItFits(column))
                        return true;
                }
                return false;
            }
        }

        abstract class QuerySource : IQuerySource, IJoin
        {
            protected List<ColumnBase> _columns;
            protected Dictionary<ColumnBase, int> _columnIndexes = new Dictionary<ColumnBase, int>();
            protected ColumnBase[] _primaryKeyColumns;
            protected QueryClass _parent;
            internal Entity _entityInDb;
            protected bool _useIndex = true;
            public QuerySource(IEnumerable<ColumnBase> selectedColumns, QueryClass parent, Entity table)
            {
                _entityInDb = table;
                _parent = parent;
                _primaryKeyColumns = _entityInDb.PrimaryKeyColumns;
                foreach (var column in selectedColumns)
                {
                    _parent._columns.Add(column);
                    _parent._selectedColumns.Add(column);
                }


                _columns = new List<ColumnBase>(selectedColumns);
                int i = 0;
                foreach (var column in selectedColumns)
                {
                    column._internalIndexInRow = i;
                    _columnIndexes.Add(column, i++);
                }

                foreach (ColumnBase v in _primaryKeyColumns)
                {
                    if (!_parent._columns.Contains(v))
                    {
                        _columns.Add(v);
                        v._internalIndexInRow = i;
                        _columnIndexes.Add(v, i++);
                        _parent._selectedColumns.Add(v);
                        _parent._columns.Add(v);
                    }
                }
                if (table.AllowRowLocking)
                    _parent._allowLockAllRows = true;

            }

            protected abstract void NotifiyLookupedRows(InnerRow row, bool isNewRow);
            public myRow PopulateNewRow(InnerRowHelper r)
            {
                return new InnerRow(this, x => null, r);
            }

            public class InnerRow : IRowStorage, myRow
            {
                QuerySource _source;
                RowStrategy _strategy;
                IRow _providerRow;
                InnerRowHelper _row;

                public InnerRow(QuerySource source, Func<IRowStorage, IRow> rowProvider, InnerRowHelper row)
                {
                    _row = row;
                    _source = source;
                    _strategy = new ExistingRowStrategy(this);
                    _providerRow = rowProvider(this);
                    if (_providerRow == null)
                        _strategy = new NewRowStrategy(this);
                }
                public void DoUpdateOrInsertOnSavingRow()
                {
                    _strategy.DoUpdateOrInsertSavingRow();
                }

                public void DoDeleteOnSavingRow()
                {
                    _strategy.DoDeleteOnSavingRow();
                }
                public override string ToString()
                {
                    return _strategy.ToString();
                }

                interface RowStrategy
                {
                    void SetColumnsAcordingToYourValue();
                    void UpdateDatabaseAcordingToValues();
                    void DoUpdateOrInsertSavingRow();
                    void Delete();
                    void DoDeleteOnSavingRow();
                    void Lock(Action callIfRowDoesNotExist, bool checkForValueChange);
                    bool IsNewRow();
                    void ReloadRowData(Action callIfRowDoesNotExist);
                    void SetValue(ColumnBase column, IValueLoader loader);
                    void Unlock();
                    void ReloadRowDataAndIgnoreExceptions();
                    void LockAndIgnoreExceptions();
                    ColumnDataInRow GetValueOf(ColumnBase column);
                }

                class ExistingRowStrategy : RowStrategy
                {
                    InnerRow _row;
                    bool _wasLocked = false;
                    ColumnDataInRow[] _databaseValues;



                    public ExistingRowStrategy(InnerRow row)
                    {

                        _row = row;
                        _databaseValues = new ColumnDataInRow[row._source._columns.Count];
                    }
                    internal void LoadDataFromColumns()
                    {
                        if (_row._source._useIndex)
                        {
                            foreach (var c in _row._source._columns)
                            {
                                _databaseValues[c._internalIndexInRow] = c.GetCurrentDataInRow();
                            }
                        }
                        else
                            foreach (var index in _row._source._columnIndexes)
                            {
                                _databaseValues[index.Value] = index.Key.GetCurrentDataInRow();
                            }
                    }


                    public void SetColumnsAcordingToYourValue()
                    {
                        _row._source.NotifiyLookupedRows(_row, false);
                        foreach (ColumnDataInRow dataInRow in _databaseValues)
                        {
                            dataInRow.SetColumnAcordingToYourValue(false);
                        }
                    }
                    public override string ToString()
                    {
                        string result = "";
                        foreach (ColumnDataInRow row in _databaseValues)
                        {
                            result += "," + row;
                        }
                        return result;
                    }

                    public void UpdateDatabaseAcordingToValues()
                    {
                        new UpdateCommand(this, _databaseValues).RunWith(_row._source._parent._runner);

                    }
                    public void DoUpdateOrInsertSavingRow()
                    {
                        var h = new OnSavingRowUpdateHelper();
                        foreach (var value in _databaseValues)
                        {
                            value.IfYouWereUpdatedAddColumnsTo(h);
                            if (h.result)
                                break;
                        }
                        if (h.result)
                        {
                            _row._source.Entity.DoOnSavingRow(new EntityOnSavingRowEventArgs(Activities.Update));
                        }
                    }
                    class OnSavingRowUpdateHelper:UpdateHelper
                    { public bool result;

                        public void AddChangedColumn(ColumnBase column)
                        {
                            result = true;
                        }

                        public void AddValueToSetToOriginalAfterSave(ColumnDataInRow data)
                        {
                            
                        }
                    }
                    class UpdateCommand : RunMonitoredCommand, UpdateHelper
                    {
                        readonly ExistingRowStrategy _parent;

                        readonly ColumnDataInRow[] _databaseValues;

                        readonly List<ColumnDataInRow> _valuesToSetToOriginalValue;
                        readonly ColumnsForUpdateOrInsertCollector _colsAndValues;

                        public UpdateCommand(ExistingRowStrategy parent, ColumnDataInRow[] databaseValues)
                        {
                            _parent = parent;
                            _databaseValues = databaseValues;
                            _colsAndValues = new ColumnsForUpdateOrInsertCollector(databaseValues.Length);
                            _valuesToSetToOriginalValue = new List<ColumnDataInRow>(databaseValues.Length);
                        }

                        public void Run()
                        {
                            _parent._row._source._entityInDb.AboutToUpdate();
                            _colsAndValues.RunUpdate(_parent._row._providerRow, _parent._row._source._parent._useOptimisticConcurrency());

                        }



                        public void AddChangedColumn(ColumnBase column)
                        {
                            _colsAndValues.AddColumn(column);
                        }


                        public void AddValueToSetToOriginalAfterSave(ColumnDataInRow data)
                        {
                            _valuesToSetToOriginalValue.Add(data);
                        }

                        public void RunWith(MonitoredDatabaseRunner runner)
                        {
                            bool wasChanged = false;
                            foreach (var columnBase in _parent._row._source._columns)
                            {
                                if (columnBase._valueIsDifferentThenOriginal())
                                {
                                    wasChanged = true;
                                    break;
                                }
                            }
                            if (!wasChanged)
                                return;
                            foreach (var value in _databaseValues)
                            {
                                value.IfYouWereUpdatedAddColumnsTo(this);
                            }
                            if (_colsAndValues.Count > 0)
                            {
                                runner.RunQuery(this, true);
                            }
                            foreach (var value in _valuesToSetToOriginalValue)
                            {
                                value.SaveCurrentValuesAsOriginalValues();
                            }
                        }
                    }

                    public void Delete()
                    {
                        _row._source._parent._runner.RunQuery(new DeleteCommand(this), false);
                        _row._strategy = new DeletetRowStrategy(_databaseValues, _row._source);
                    }

                    class DeleteCommand : RunMonitoredCommand
                    {
                        ExistingRowStrategy _parent;

                        public DeleteCommand(ExistingRowStrategy parent)
                        {
                            _parent = parent;
                        }

                        public void Run()
                        {
                            _parent._row._source._entityInDb.AboutToUpdate();
                            _parent._row._providerRow.Delete(_parent._row._source._parent._useOptimisticConcurrency());

                        }
                    }

                    public void Lock(Action callIfRowDoesNotExist, bool checkForValueChange)
                    {
                        var locked = false;
                        Action lockSucceeded = () => locked = true;
                        var doLock = false;
                        DBLock(() => doLock = true);

                        Action callIfRowDoesNotExistOnce = () => { };
                        callIfRowDoesNotExistOnce = () =>
                        {
                            callIfRowDoesNotExist();
                            callIfRowDoesNotExistOnce = () => { };
                        };

                        var lockCommand = doLock ?
                            (RunMonitoredCommand)new LockCommand(this, callIfRowDoesNotExistOnce, lockSucceeded) :
                            new ReloadRowDataCommand(this, callIfRowDoesNotExistOnce);
                        var unlockCommand = doLock
                            ? (RunMonitoredCommand)new UnlockCommand(this)
                            : DummyRunMonitoredCommand.Instance;

                        if (checkForValueChange)
                            lockCommand = new LockAndVerify(this, lockCommand, unlockCommand);

                        if (doLock || (checkForValueChange && !_row._source._entityInDb.Cached))
                        {
                            try
                            {
                                _row._source._parent._runner.RunQuery(lockCommand, false);
                            }
                            catch {
                                var x = lockCommand as LockAndVerify;
                                if (x != null)
                                    x.Failed();
                                throw;
                            }
                        }

                        if (doLock && !locked)
                            callIfRowDoesNotExistOnce();
                    }

                    class myUpdateHelper : UpdateHelper
                    {
                        public bool WasChanged = false;
                        public void AddChangedColumn(ColumnBase column)
                        {
                            WasChanged = true;
                        }

                        public void AddValueToSetToOriginalAfterSave(ColumnDataInRow data)
                        {

                        }
                    }

                    class DummyRunMonitoredCommand : RunMonitoredCommand
                    {
                        public static DummyRunMonitoredCommand Instance = new DummyRunMonitoredCommand();
                        public void Run()
                        {
                        }
                    }

                    void DBLock(Action l)
                    {
                        _wasLocked = true;
                        _row._source._entityInDb.Lock(l);

                    }
                    class LockCommand : RunMonitoredCommand
                    {
                        ExistingRowStrategy _parent;
                        Action _callMeIfRowDoesNotExist;
                        Action _lockSucceeded;

                        public LockCommand(ExistingRowStrategy parent, Action callIfRowDoesNotExist, Action lockSucceeded)
                        {
                            _parent = parent;
                            _callMeIfRowDoesNotExist = callIfRowDoesNotExist;
                            _lockSucceeded = lockSucceeded;
                        }

                        public void Run()
                        {
                            try
                            {
                                _parent._row._providerRow.Lock();
                                _lockSucceeded();
                            }
                            catch (DatabaseErrorException e)
                            {
                                if (e.ErrorType == DatabaseErrorType.RowDoesNotExist)
                                    _callMeIfRowDoesNotExist();
                                throw;
                            }
                        }
                    }
                    class LockAndVerify : RunMonitoredCommand
                    {
                        ExistingRowStrategy _parent;
                        RunMonitoredCommand _lockCommand, _unlockCommand;


                        public LockAndVerify(ExistingRowStrategy parent, RunMonitoredCommand lockCommand, RunMonitoredCommand unLockCommand)
                        {
                            _parent = parent;
                            _lockCommand = lockCommand;
                            _unlockCommand = unLockCommand;
                        }

                        public void Run()
                        {
                            _shouldUnlock = false;
                            var x = new ColumnDataInRow[_parent._databaseValues.Length];
                            _parent._databaseValues.CopyTo(x, 0);
                            _lockCommand.Run();
                            bool wasThereAChange = false;
                            for (int i = 0; i < x.Length; i++)
                            {
                                if (!x[i].IsEqualTo(_parent._databaseValues[i]))
                                {
                                    wasThereAChange = true;
                                }
                            }
                            if (wasThereAChange)
                            {
                                var ex = new RowWasChangedHelper();
                                for (int i = 0; i < x.Length; i++)
                                {
                                    x[i].AddInfoTo(ex, _parent._databaseValues[i]);
                                }
                                var y = new myUpdateHelper();
                                foreach (var v in x)
                                {
                                    v.IfYouWereUpdatedAddColumnsTo(y);
                                }
                                if (y.WasChanged)
                                {
                                    _parent._databaseValues = x;
                                }
                                else
                                    foreach (var v in _parent._databaseValues)
                                    {
                                        v.SetColumnAcordingToYourValue(true);
                                    }
                                _shouldUnlock = true;
                                
                                throw new DatabaseErrorException(DatabaseErrorType.RowWasChangedSinceLoaded,ex.CreateExcpetion(), DatabaseErrorHandlingStrategy.Rollback);
                            }


                        }
                        bool _shouldUnlock;

                        internal void Failed()
                        {
                            if (_shouldUnlock)
                                _unlockCommand.Run();
                        }

                        class myUpdateHelper : UpdateHelper
                        {
                            public bool WasChanged = false;
                            public void AddChangedColumn(ColumnBase column)
                            {
                                WasChanged = true;
                            }

                            public void AddValueToSetToOriginalAfterSave(ColumnDataInRow data)
                            {

                            }
                        }
                    }
                    class UnlockCommand : RunMonitoredCommand
                    {
                        ExistingRowStrategy _parent;

                        public UnlockCommand(ExistingRowStrategy parent)
                        {
                            _parent = parent;
                        }

                        public void Run()
                        {
                            _parent._row._providerRow.Unlock();
                        }
                    }

                    class LockAndIgnoreExceptionsCommand : RunMonitoredCommand
                    {
                        IRow _row;

                        public LockAndIgnoreExceptionsCommand(IRow row)
                        {
                            _row = row;
                        }

                        public void Run()
                        {
                            try
                            {
                                _row.Lock();
                            }
                            catch (DatabaseErrorException ex)
                            {
                                if (ex.ErrorType == DatabaseErrorType.LockedRow)
                                    throw;
                            }
                        }
                    }

                    public bool IsNewRow()
                    {
                        return false;
                    }

                    public void ReloadRowData(Action callIfRowDoesNotExist)
                    {
                        if (_row._row.HasJoins())
                        {
                            var fc = new FilterCollection();
                            for (int i = 0; i < _row._source._primaryKeyColumns.Length; i++)
                            {
                                var col = _row._source._primaryKeyColumns[i];
                                if (_row._source._useIndex)
                                    _databaseValues[col._internalIndexInRow].AddEqualToColumn(col, fc);
                                else
                                    _databaseValues[_row._source._columnIndexes[col]].AddEqualToColumn(col, fc);

                            }
                            using (var x = _row._source._parent.SelectWithoutOriginalFilter(fc))
                            {
                                if (x.MoveNext())
                                    _row._row.Refresh(x.Current);
                                else
                                    callIfRowDoesNotExist();
                            }
                        }
                        else
                        {
                            _row._source._parent._runner.RunQuery(new ReloadRowDataCommand(this, callIfRowDoesNotExist), false);
                        }
                    }

                    public void SetValue(ColumnBase column, IValueLoader loader)
                    {
                        if (_row._source._useIndex)
                        {
                            if (column._internalIndexInRow >= 0 && loader != null && column.Entity == _row._source.Entity)
                                _databaseValues[column._internalIndexInRow] = column.GetDataInRowFrom(loader);
                        }
                        else
                        {
                            int coloumIndex;
                            if (_row._source._columnIndexes.TryGetValue(column, out coloumIndex))
                                _databaseValues[coloumIndex] = column.GetDataInRowFrom(loader);
                        }
                    }

                    public void Unlock()
                    {
                        if (_wasLocked)
                            _row._source._entityInDb.Lock(
                                () => _row._source._parent._runner.RunQuery(new UnlockCommand(this), false));
                    }

                    public void ReloadRowDataAndIgnoreExceptions()
                    {
                        try
                        {
                            _row._providerRow.ReloadData();
                        }
                        catch (DatabaseErrorException) { }
                    }

                    public void LockAndIgnoreExceptions()
                    {
                        DBLock(() => _row._source._parent._runner.RunQuery(new LockAndIgnoreExceptionsCommand(_row._providerRow), false));
                    }

                    public ColumnDataInRow GetValueOf(ColumnBase col)
                    {
                        if (_row._source._useIndex)
                        {
                            if (col._internalIndexInRow >= 0 && col.Entity == _row._source.Entity && col._internalIndexInRow < _databaseValues.Length)
                                return _databaseValues[col._internalIndexInRow];
                        }
                        else
                        {
                            int i;
                            if (_row._source._columnIndexes.TryGetValue(col, out i))
                                return _databaseValues[i];
                        }
                        return null;
                    }

                    class ReloadRowDataCommand : RunMonitoredCommand
                    {
                        ExistingRowStrategy _parent;
                        Action _callMeIfRowDoesNotExist;

                        public ReloadRowDataCommand(ExistingRowStrategy parent, Action callMeIfRowDoesNotExist)
                        {
                            _parent = parent;
                            _callMeIfRowDoesNotExist = callMeIfRowDoesNotExist;
                        }

                        public void Run()
                        {
                            try
                            {
                                _parent._row._providerRow.ReloadData();
                            }
                            catch (DatabaseErrorException e)
                            {
                                if (e.ErrorType == DatabaseErrorType.RowDoesNotExist)
                                    _callMeIfRowDoesNotExist();
                                throw;
                            }
                        }
                    }

                    public void SetColumnAcordingToValue(ColumnBase column)
                    {
                        if (_row._source._useIndex)
                            _databaseValues[column._internalIndexInRow].SetColumnAcordingToYourValue(false);
                        else
                            _databaseValues[_row._source._columnIndexes[column]].SetColumnAcordingToYourValue(false);
                    }

                 

                    public void DoDeleteOnSavingRow()
                    {
                        _row._source.Entity.DoOnSavingRow(new EntityOnSavingRowEventArgs(Activities.Delete));
                    }
                }

                class NewRowStrategy : RowStrategy
                {
                    InnerRow _row;
                    public NewRowStrategy(InnerRow row)
                    {
                        _row = row;
                    }
                    public void SetColumnsAcordingToYourValue()
                    {
                        _row._source.NotifiyLookupedRows(_row, true);
                        foreach (ColumnBase v in _row._source._columns)
                            v.ResetToDefaultValue();
                    }


                    public void UpdateDatabaseAcordingToValues()
                    {
                        var ic = new InsertCommand(this, SetExistingRowStrategy);
                        _row._source._parent._runner.RunQuery(ic, true);
                    }
                    void SetExistingRowStrategy()
                    {
                        if (_row._strategy == this)
                        {
                            var x = new ExistingRowStrategy(_row);
                            x.LoadDataFromColumns();
                            _row._strategy = x;

                        }
                    }

                    class InsertCommand : RunMonitoredCommand
                    {
                        NewRowStrategy _parent;
                        Action _insertCommandSucceeded;
                        public InsertCommand(NewRowStrategy parent, Action insertCommandSucceeded)
                        {
                            _parent = parent;
                            _insertCommandSucceeded = insertCommandSucceeded;
                        }

                        public void Run()
                        {
                            _parent._row._source._entityInDb.AboutToUpdate();
                            var col = new ColumnsForUpdateOrInsertCollector(_parent._row._source._columns.Count);

                            foreach (var columnBase in _parent._row._source._columns)
                            {
                                columnBase.AddToInsert(a =>
                                {
                                    col.AddColumn(a);
                                });
                            }
                            var providerRow = col.Insert(_parent._row._source._entityInDb.InternalGetRowSource(), _parent._row,_parent._row._source._columns);

                            if (providerRow == null) return;
                            _parent._row._providerRow = providerRow;
                            _insertCommandSucceeded();
                        }

                    }



                    public void Delete()
                    {
                        throw new Error.ShouldntHappen("Cant delete new row");
                    }

                    public void Lock(Action callIfRowDoesNotExist, bool checkForValueChange)
                    {

                    }

                    public bool IsNewRow()
                    {
                        return true;
                    }

                    public void ReloadRowData(Action callIfRowDoesNotExist)
                    {

                    }

                    public void SetValue(ColumnBase column, IValueLoader loader)
                    {
                        SetExistingRowStrategy();
                        _row._strategy.SetValue(column, loader);
                        ((ExistingRowStrategy)_row._strategy).SetColumnAcordingToValue(column);
                    }

                    public void Unlock()
                    {
                    }

                    public void ReloadRowDataAndIgnoreExceptions()
                    {
                    }

                    public void LockAndIgnoreExceptions()
                    {
                    }

                    public ColumnDataInRow GetValueOf(ColumnBase column)
                    {
                        return null;
                    }

                    public void DoUpdateOrInsertSavingRow()
                    {
                        _row._source.Entity.DoOnSavingRow(new EntityOnSavingRowEventArgs(Activities.Insert));
                    }

                    public void DoDeleteOnSavingRow()
                    {
                        throw new Error.ShouldntHappen("Cant delete new row");
                    }
                }

                class DeletetRowStrategy : RowStrategy
                {
                    ColumnDataInRow[] _oldDatabaseValues;
                    QuerySource _source;
                    public DeletetRowStrategy(ColumnDataInRow[] oldDatabaseValues, QuerySource source)
                    {
                        _source = source;
                        _oldDatabaseValues = oldDatabaseValues;
                    }

                    public void SetColumnsAcordingToYourValue()
                    {
                        throw new Error.ShouldntHappen("Row Was Deleted");
                    }

                    public void UpdateDatabaseAcordingToValues()
                    {

                    }

                    public void Delete()
                    {
                        throw new Error.ShouldntHappen("Row Was Deleted");
                    }

                    public void Lock(Action callIfRowDoesNotExist, bool checkForValueChange)
                    {
                        throw new Error.ShouldntHappen("Row Was Deleted");
                    }

                    public bool IsNewRow()
                    {
                        return false;
                    }

                    public void ReloadRowData(Action callIfRowDoesNotExist)
                    {
                        throw new System.NotImplementedException();
                    }

                    public void SetValue(ColumnBase column, IValueLoader loader)
                    {
                        throw new InvalidOperationException("Row was deleted");
                    }

                    public void Unlock()
                    {
                    }

                    public void ReloadRowDataAndIgnoreExceptions()
                    {
                        throw new InvalidOperationException("Row was deleted");
                    }

                    public void LockAndIgnoreExceptions()
                    {
                        throw new Error.ShouldntHappen("Row Was Deleted");
                    }

                    public ColumnDataInRow GetValueOf(ColumnBase col)
                    {
                        int i;
                        if (_source._columnIndexes.TryGetValue(col, out i))
                            return _oldDatabaseValues[i];
                        return null;
                    }

                    public void DoUpdateOrInsertSavingRow()
                    {
                        
                    }

                    public void DoDeleteOnSavingRow()
                    {
                        throw new Error.ShouldntHappen("Row Was Deleted");
                    }
                }
                class OtherDataProviderEmptyRowStrategy : RowStrategy
                {
                    InnerRow _row;

                    public OtherDataProviderEmptyRowStrategy(InnerRow row)
                    {
                        _row = row;
                    }

                    public void SetColumnsAcordingToYourValue()
                    {
                        foreach (ColumnBase v in _row._source._columns)
                            v.ResetToDefaultValue();
                    }

                    public void UpdateDatabaseAcordingToValues()
                    {
                    }

                    public void Delete()
                    {
                    }

                    public void Lock(Action callIfRowDoesNotExist, bool checkForValueChange)
                    {
                    }

                    public bool IsNewRow()
                    {
                        return true;
                    }

                    public void ReloadRowData(Action callIfRowDoesNotExist)
                    {
                    }

                    public void SetValue(ColumnBase column, IValueLoader loader)
                    {
                    }

                    public void Unlock()
                    {
                    }

                    public void ReloadRowDataAndIgnoreExceptions()
                    {
                    }

                    public void LockAndIgnoreExceptions()
                    {
                    }

                    public ColumnDataInRow GetValueOf(ColumnBase column)
                    {
                        return null;
                    }

                    public void DoUpdateOrInsertSavingRow()
                    {
                        
                    }

                    public void DoDeleteOnSavingRow()
                    {
                        
                    }
                }
                class OtherDataProviderRowStrategy : RowStrategy
                {
                    InnerRow _parent;
                    DataProviderRow _row;

                    public OtherDataProviderRowStrategy(InnerRow parent, DataProviderRow row)
                    {
                        _parent = parent;
                        _row = row;
                    }

                    public void SetColumnsAcordingToYourValue()
                    {
                        _parent._source.NotifiyLookupedRows(_parent, false);
                        _row.SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups();
                    }

                    public void UpdateDatabaseAcordingToValues()
                    {
                        if (!_row.IsNewRow())
                        {
                            _row.UpdateDatabaseAcordingToValues();
                        }
                    }

                    public void Delete()
                    {
                        _row.Delete();
                    }

                    public void Lock(Action callIfRowDoesNotExist, bool checkForValueChange)
                    {
                        _row.Lock(callIfRowDoesNotExist, checkForValueChange);
                    }

                    public bool IsNewRow()
                    {
                        return _row.IsNewRow();
                    }



                    public void ReloadRowData(Action callIfRowDoesNotExist)
                    {
                        _row.ReloadRowData(callIfRowDoesNotExist);
                    }

                    public void SetValue(ColumnBase column, IValueLoader loader)
                    {
                        throw new NotImplementedException();
                    }

                    public void Unlock()
                    {
                        _row.Unlock();
                    }

                    public void ReloadRowDataAndIgnoreExceptions()
                    {
                        _row.ReloadRowDataAndIgnoreExceptions();
                    }

                    public void LockAndIgnoreExceptions()
                    {
                        _row.LockAndIgnoreExceptions();
                    }

                    public ColumnDataInRow GetValueOf(ColumnBase column)
                    {
                        return null;
                    }

                    public void DoUpdateOrInsertSavingRow()
                    {
                        if (!_row.IsNewRow())
                            _row.DoUpdateOrInsertOnSavingRow();
                    }

                    public void DoDeleteOnSavingRow()
                    {
                        _row.DoDeleteOnSavingRow();
                    }
                }

                public void SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups()
                {
                    _strategy.SetColumnsAcordingToYourValue();
                }
                public void UpdateDatabaseAcordingToValues()
                {
                    _strategy.UpdateDatabaseAcordingToValues();
                }
                public void Delete()
                {
                    _strategy.Delete();
                }

                public void Lock(Action callIfRowDoesNotExist, bool checkForChanges)
                {
                    _strategy.Lock(callIfRowDoesNotExist, checkForChanges);
                }

                public void SetDataProviderRow(DataProviderRow r)
                {
                    if (r == null)
                        _strategy = new OtherDataProviderEmptyRowStrategy(this);
                    else
                        _strategy = new OtherDataProviderRowStrategy(this, r);
                }


                public bool IsNewRow()
                {
                    return _strategy.IsNewRow();
                }


                public void ReloadRowData(Action callIfRowDoesNotExist)
                {
                    _strategy.ReloadRowData(callIfRowDoesNotExist);
                }

                public bool IsEqualTo(DataProviderRow b)
                {
                    if (_providerRow == null) return object.ReferenceEquals(this, b);
                    var x = b as InnerRow;
                    if (x != null)
                        return _providerRow.IsEqualTo(x._providerRow);
                    return false;
                }

                public void Unlock()
                {
                    _strategy.Unlock();
                }



                public ColumnDataInRow GetValue(ColumnBase column)
                {
                    var result = _strategy.GetValueOf(column);
                    if (result != null)
                        return result;
                    return _row.GetValue(column);

                }

                IValue IRowStorage.GetValue(ColumnBase column)
                {
                    return GetValue(column);
                }

                public void SetValue(ColumnBase column, IValueLoader value)
                {
                    _strategy.SetValue(column, value);
                }

                public IRow GetRow()
                {
                    return _providerRow;
                }

                public void ReloadRowDataAndIgnoreExceptions()
                {
                    _strategy.ReloadRowDataAndIgnoreExceptions();
                }

                public void LockAndIgnoreExceptions()
                {
                    if (_source._entityInDb.AllowRowLocking)
                        _strategy.LockAndIgnoreExceptions();
                }

                public bool HasJoins()
                {
                    return false;
                }

                public DataRowFilter GetFilterChecker()
                {
                    return new FilterOnColumnsForDataProviderRow(this);
                }

                public void AddEqualToColumn(ColumnBase parentIdColumn, ColumnBase columnToTakeTheValueFrom, FilterCollection fc)
                {
                    var x = GetValue(columnToTakeTheValueFrom);
                    if (x != null)
                        x.AddEqualToColumn(parentIdColumn, fc);
                }

                public void AttachToRow(InnerRowHelper row)
                {
                    _row = row;
                }



                internal class ColumnsForUpdateOrInsertCollector
                {
                    readonly List<ColumnBase> _updatedColumns;
                    readonly List<IValue> _values;
                    public ColumnsForUpdateOrInsertCollector(int capacity)
                    {
                        _updatedColumns = new List<ColumnBase>(capacity);
                        _values = new List<IValue>(capacity);
                    }
                    HashSet<ColumnBase> _columnsToIgnore = new HashSet<ColumnBase>();

                    public int Count
                    {
                        get { return _updatedColumns.Count; }

                    }
                    class NullValue : IValue
                    {
                        public void SaveTo(IValueSaver saver)
                        {
                            saver.SaveNull();
                        }
                    }
                    class EmptyDateTimeValue : IValue
                    {


                        public EmptyDateTimeValue()
                        {

                        }

                        public void SaveTo(IValueSaver saver)
                        {
                            saver.SaveEmptyDateTime();
                        }
                    }
                    class DateTimeCombinedValue : IValue
                    {
                        DateTime _dateTime;

                        public DateTimeCombinedValue(DateTime dateTime)
                        {
                            _dateTime = dateTime;
                        }

                        public void SaveTo(IValueSaver saver)
                        {
                            saver.SaveDateTime(_dateTime);
                        }
                    }
                    public void AddColumn(ColumnBase column)
                    {
                        if (_columnsToIgnore.Contains(column))
                            return;
                        var tc = column as TimeColumn;
                        if (tc != null)
                        {
                            if (tc.DateColumnForDateTimeStorage != null)
                                column = tc.DateColumnForDateTimeStorage;
                        }

                        var dc = column as DateColumn;
                        if (dc != null)
                        {
                            if (dc.TimeColumnForDateTimeStorage != null)
                            {
                                _columnsToIgnore.Add(dc);
                                _columnsToIgnore.Add(dc.TimeColumnForDateTimeStorage);
                                _updatedColumns.Add(column);
                                if (dc.IsNull())
                                    _values.Add(new NullValue());
                                else if (dc.Value <= Date.Empty)
                                {
                                    _values.Add(new EmptyDateTimeValue());
                                }
                                else
                                {
                                    if (dc.TimeColumnForDateTimeStorage.IsNull())
                                        dc.TimeColumnForDateTimeStorage.Value = Time.StartOfDay;
                                    _values.Add(
                                          new DateTimeCombinedValue(
                                              dc.Value.ToDateTime().AddSeconds(
                                                  dc.TimeColumnForDateTimeStorage.Value.TotalSeconds)));
                                }
                                return;
                            }
                        }

                        _updatedColumns.Add(column);
                        _values.Add(column.GetCurrentDbValue());
                    }

                    public void RunUpdate(IRow providerRow, bool useOptimisticConcurrency)
                    {
                        providerRow.Update(_updatedColumns, _values, useOptimisticConcurrency);
                    }

                    public IRow Insert(IRowsSource internalGetRowSource, InnerRow row, IEnumerable<ColumnBase> selectedColumns)
                    {
                        return internalGetRowSource.Insert(_updatedColumns, _values, row,selectedColumns);
                    }
                }
            }

            public bool Contains(ColumnBase column)
            {
                return _entityInDb == column.Entity;

            }

            public IQuerySource Add(IQuerySource item)
            {
                var r = new JoniedQuerySource();
                r.Add(this);
                return r.Add(item);
            }

            public bool AddColumnIfItFits(ColumnBase column)
            {
                if (Contains(column))
                {
                    _columns.Add(column);
                    column._internalIndexInRow = _columnIndexes.Count;
                    _columnIndexes.Add(column, _columnIndexes.Count);
                    _parent._columns.Add(column);
                    _parent._selectedColumns.Add(column);
                    return true;
                }
                return false;
            }

            public Entity Entity
            {
                get { return _entityInDb; }
            }

            public virtual IFilter Where
            {
                get { throw new System.NotImplementedException(); }
            }

            public virtual bool IsOuterJoin
            {
                get { throw new System.NotImplementedException(); }
            }

            public virtual myRow Populate(InnerRowHelper x, IRowsReader provider)
            {
                return new InnerRow(this, r => provider.GetRow(r), x);
            }
        }

        public void AddJoin(Entity t, IEnumerable<ColumnBase> selectedColumns, FilterCondition joinFilter, LookupInAQuery lookup)
        {
            var item = new InnerJoinQuerySource(t, selectedColumns, joinFilter, lookup, this);
            _sources = _sources.Add(item);
            _joins.Add(item);
        }

        public void AddLeftOuterJoin(Entity t, IEnumerable<ColumnBase> selectedColumns, FilterCondition joinFilter, LookupInAQuery lookup)
        {
            var item = new OuterJoinQuerySource(t, selectedColumns, joinFilter, lookup, this);
            _sources = _sources.Add(item);
            _joins.Add(item);
        }

        Action<QueryConsumer> _construct;

        public void Prepare(ApplyRowToColumnsForManualSort applyRowToColumns, Action notifyThisMayTakeLong, Firefly.Box.RowsProgressHandler sorting, bool donotFetchSort)
        {
            var _sortColumns = new List<ColumnBase>();

            var sortContainsColumnsWhichDoNotBelongToAnyQuerySource = false;
            foreach (var o in _sort.Segments)
            {

                if (_sources.Contains(o.Column) && !o.Column.ExcludeFromDbWhere)
                {
                    _sortColumns.Add(o.Column);
                }
                else
                {
                    sortContainsColumnsWhichDoNotBelongToAnyQuerySource = true;
                }
            }

            SelectColumns(_sortColumns);

            if (!sortContainsColumnsWhichDoNotBelongToAnyQuerySource && _rowSource.IsOrderBySupported(_sort)||donotFetchSort)
                _construct = consumer => consumer.UserResultProvider(this);
            else
            {
                notifyThisMayTakeLong();
                _sortForSelect = new Sort();
                var rows = new RowSourceSortedManualy(_sort, applyRowToColumns, sorting);
                rows.Populate(() => AllRows(false));
                _construct = consumer => consumer.UseQueryResult(rows, new mySubQueryResultProviderForManualSort(this, applyRowToColumns));
            }
        }

        class mySubQueryResultProviderForManualSort : SubQueryResultProvider
        {
            QueryClass _parent;
            ApplyRowToColumnsForManualSort _applyRowToColumns;

            public mySubQueryResultProviderForManualSort(QueryClass parent, ApplyRowToColumnsForManualSort applyRowToColumns)
            {
                _parent = parent;
                _applyRowToColumns = applyRowToColumns;
            }

            public DataProviderRow CreateTemporaryNewRow()
            {
                return _parent.CreateTemporaryNewRow();
            }

            public QueryResult SubFilter(FilterCondition extraFilter)
            {
                var rows = new RowSourceSortedManualy(_parent._sort, _applyRowToColumns, null);
                rows.Populate(() => _parent.SubFilter(extraFilter));
                return new ResettableQueryResultToQueryResult(rows);
            }

            public QueryResult FetchRowsThatMatchFilterOrAreAfterIt(FilterCondition filter, bool reverseParkOnRowOrder)
            {
                return _parent.FetchRowsThatMatchFilterOrAreAfterIt(filter, reverseParkOnRowOrder);
            }

            public bool ProvidesInfiniteQueryResults()
            {
                return _parent.ProvidesInfiniteQueryResults();
            }
        }

        QueryResult SelectWithoutOriginalFilter(FilterCollection filter)
        {
            var selectFinalFilter = new FilterCollection();
            selectFinalFilter.InternalAdd(filter);
            var columnSelector = new FilterColumnSelector(AddColumnIfItFits);
            selectFinalFilter.ApplyTo(columnSelector, true);
            var result = new SelectMonitoredCommand(this, new FilterConditionBridgeToIFilter(selectFinalFilter, _myIdentifier, true), PrepareSort(false), false);
            _runner.RunQuery(result, false);
            return result.Result;
        }

        public QueryResult SubFilter(FilterCondition extraFilter)
        {
            var result = new SubFilterCommand(this, extraFilter);
            _runner.RunQuery(result, false);
            return result.Result;
        }

        class SubFilterCommand : RunMonitoredCommand
        {
            QueryClass _parent;
            IRowsProvider _provider;
            public SubFilterCommand(QueryClass parent, FilterCondition extraFilter)
            {
                _parent = parent;
                _provider = _parent._rowSource.CreateReader(_parent._selectedColumns, _parent.PrepareFilter(extraFilter, true), _parent.PrepareSort(false), _parent._joins, _parent._disableCache);
            }
            public void Run()
            {
                Result = new QueryResultBridgeToSelectedRowsProvider(_provider.FromStart(), _parent);
            }

            public QueryResult Result = new EmptyQueryResult();
        }


        public QueryResult AllRows(bool lockAllRows)
        {
            var result = new SelectMonitoredCommand(this, PrepareFilter(null, true), PrepareSort(false), lockAllRows && _allowLockAllRows);
            _runner.RunQuery(result, false);
            return result.Result;
        }
        public QueryResult Preload()
        {
            var result = new PreloadQueryResult(this, PrepareFilter(null, true), PrepareSort(false), false);
            _runner.RunQuery(result, false);
            return result.Result;
        }
        class PreloadQueryResult : RunMonitoredCommand
        {
            QueryClass _parent;

            IFilter _filter;
            Sort _sort;
            bool _lockAllRows;

            public PreloadQueryResult(QueryClass parent, IFilter filter, Sort sort, bool lockAllRows)
            {
                _lockAllRows = lockAllRows;
                _parent = parent;
                _filter = filter;
                _sort = sort;

            }

            public void Run()
            {
                if (_parent._joins.Count == 0)
                    Result = new QueryResultBridgeToSelectedRowsProvider(_parent._rowSource.ExecuteCommand(_parent._selectedColumns, _filter, _sort,false,false,false), _parent);
                else
                    Result = new QueryResultBridgeToSelectedRowsProvider(_parent._rowSource.CreateReader(_parent._selectedColumns, _filter, _sort, _parent._joins,false).FromStart(), _parent);
            }
            public QueryResult Result = new EmptyQueryResult();

        }

        public QueryResult FromEnd()
        {
            var result = new FromEndCommand(this);
            _runner.RunQuery(result, false);
            return result.Result;
        }

        public QueryResult After(DataProviderRow row, bool reverse)
        {
            var x = row as myRow;
            var result = new AfterRowCommand(this, x.GetRow(), reverse);
            _runner.RunQuery(result, false);
            return result.Result;
        }

        public QueryResult FetchRowsThatMatchFilterOrAreAfterIt(FilterCondition filter, bool reverseParkOnRowOrder)
        {
            var columnsInFilter = new List<ColumnBase>();
            var f = new FilterColumnSelector(columnsInFilter.Add, true);
            filter.ApplyTo(f, true);
            var sortBasedFilter = false;
            for (var i = _sort.Segments.Count - 1; i >= 0; i--)
            {
                var x = columnsInFilter.Remove(_sort.Segments[i].Column);
                if (x)
                    sortBasedFilter = true;
                if (sortBasedFilter && !x)
                {
                    sortBasedFilter = false;
                    break;
                }
            }

            if (sortBasedFilter)
            {
                var result = new FromCommand(this, new FilterConditionBridgeToIFilter(filter, _myIdentifier, true), reverseParkOnRowOrder);
                _runner.RunQuery(result, false);
                return result.Result;
            }
            else
            {
                var result = new FindCommand(this, new FilterConditionBridgeToIFilter(filter, _myIdentifier, true), reverseParkOnRowOrder);
                _runner.RunQuery(result, false);
                return result.Result;
            }
        }


        IRowsProvider _rowsProvider;
        public QueryResult FromStart()
        {
            var result = new FromStartCommand(this);
            _runner.RunQuery(result, false);
            return result.Result;
        }

        public QueryResult From(DataProviderRow row, bool reverse)
        {
            var x = row as myRow;
            if (x == null) return new EmptyQueryResult();
            var y = x.GetRow();
            if (y == null)
                return new EmptyQueryResult();
            var result = new FromRowCommand(this, y, reverse);
            _runner.RunQuery(result, false);
            return result.Result;
        }
        class FindCommand : RowsReaderProviderCommand
        {
            IFilter _filter;
            bool _reverse;

            public FindCommand(QueryClass parent, IFilter filter, bool reverse)
                : base(parent)
            {
                _filter = filter;
                _reverse = reverse;
            }

            protected override IRowsReader CreateReader(IRowsProvider p)
            {
                return p.Find(_filter, _reverse);
            }

        }
        abstract class RowsReaderProviderCommand : RunMonitoredCommand
        {
            QueryClass _parent;

            public RowsReaderProviderCommand(QueryClass parent)
            {
                _parent = parent;
                if (_parent._rowsProvider == null)
                {
                    _parent._rowsProvider = _parent._rowSource.CreateReader(_parent._selectedColumns,
                                                                            _parent.PrepareFilter(null, true),
                                                                            _parent.PrepareSort(false), _parent._joins, _parent._disableCache);
                }
            }

            public void Run()
            {
                Result = new QueryResultBridgeToSelectedRowsProvider(CreateReader(_parent._rowsProvider), _parent);
            }

            protected abstract IRowsReader CreateReader(IRowsProvider p);

            public QueryResult Result = new EmptyQueryResult();
        }
        class AfterRowCommand : RowsReaderProviderCommand
        {
            IRow _filter;
            bool _rverese;

            public AfterRowCommand(QueryClass parent, IRow filter, bool rverese)
                : base(parent)
            {
                _filter = filter;
                _rverese = rverese;
            }

            protected override IRowsReader CreateReader(IRowsProvider p)
            {
                return p.After(_filter, _rverese);
            }

        }
        class FromRowCommand : RowsReaderProviderCommand
        {
            IRow _filter;
            bool _rverese;

            public FromRowCommand(QueryClass parent, IRow filter, bool rverese)
                : base(parent)
            {
                _filter = filter;
                _rverese = rverese;
            }

            protected override IRowsReader CreateReader(IRowsProvider p)
            {
                return p.From(_filter, _rverese);
            }

        }
        class FromCommand : RowsReaderProviderCommand
        {
            IFilter _filter;
            bool _rverese;

            public FromCommand(QueryClass parent, IFilter filter, bool rverese)
                : base(parent)
            {
                _filter = filter;
                _rverese = rverese;
            }

            protected override IRowsReader CreateReader(IRowsProvider p)
            {
                return p.From(_filter, _rverese);
            }

        }
        class FromEndCommand : RowsReaderProviderCommand
        {
            public FromEndCommand(QueryClass parent)
                : base(parent)
            {
            }
            protected override IRowsReader CreateReader(IRowsProvider p)
            {
                return p.FromEnd();
            }

        }
        class FromStartCommand : RowsReaderProviderCommand
        {
            public FromStartCommand(QueryClass parent)
                : base(parent)
            {
            }
            protected override IRowsReader CreateReader(IRowsProvider p)
            {
                return p.FromStart();
            }

        }

        class SelectMonitoredCommand : RunMonitoredCommand
        {
            QueryClass _parent;

            IFilter _filter;
            Sort _sort;
            bool _lockAllRows;

            public SelectMonitoredCommand(QueryClass parent, IFilter filter, Sort sort, bool lockAllRows)
            {
                _lockAllRows = lockAllRows;
                _parent = parent;
                _filter = filter;
                _sort = sort;

            }

            public void Run()
            {
                Result = new QueryResultBridgeToSelectedRowsProvider(_parent._rowSource.ExecuteReader(_parent._selectedColumns, _filter, _sort, _parent._joins, _lockAllRows), _parent);
            }
            public QueryResult Result = new EmptyQueryResult();

        }
        class QueryResultBridgeToSelectedRowsProvider : QueryResult
        {
            IRowsReader _provider;
            QueryClass _parent;
            RowsReaderReadCommand _read;

            class RowsReaderReadCommand : RunMonitoredCommand
            {
                IRowsReader _provider;

                public RowsReaderReadCommand(IRowsReader provider)
                {
                    _provider = provider;

                }

                public bool Result;

                public void Run()
                {
                    Result = false;
                    Result = _provider.Read();

                }
            }

            public QueryResultBridgeToSelectedRowsProvider(IRowsReader provider, QueryClass parent)
            {
                _parent = parent;
                _provider = provider;
                _read = new RowsReaderReadCommand(_provider);
            }


            bool Read()
            {

                _parent._runner.RunQuery(_read, false);
                return _read.Result;
            }

            public void Dispose()
            {
                _parent._runner.RunQuery(new ActionMonitoredCommand( _provider.Dispose), false);
                
            }

            DataProviderRow _row;
            public bool MoveNext()
            {
                while (Read())
                {


                    var x = _parent._sources.Populate(DummyInnerRowHelper.Instance, _provider);

                    if (_parent._filter != null)
                    {
                        var f = x.GetFilterChecker();
                        _parent._filter.ApplyTo(new FilterRelevanceDecorator(f, new myIdentityDataProvider(_parent._primaryEntity)), true);
                        if (!f.MatchesFilter) continue;
                    }
                    _row = x;
                    return true;
                }
                _row = null;
                return false;
            }

            public DataProviderRow Current
            {
                get { return _row; }
            }
        }



        class FilterOnColumnsForDataProviderRow : DataRowFilter
        {
            bool _matchesFilter = true;

            myRow _row;
            public FilterOnColumnsForDataProviderRow(myRow row)
            {
                _row = row;
            }

            public bool MatchesFilter
            {
                get { return _matchesFilter; }
                set
                {
                    if (!_matchesFilter)
                        return;
                    if (_isEmpty)
                        _isEmpty = false;
                    if (value)
                        return;
                    _matchesFilter = false;
                }
            }

            bool _isEmpty = true;
            public bool IsEmpty { get { return _isEmpty; } }

            public void AddBetweenCondition(ColumnBase column, ColumnFilterValue from, ColumnFilterValue to)
            {
                AddGreaterOrEqual(column, from);
                AddLessOrEqual(column, to);
            }

            public void AddEqual(ColumnBase column, ColumnFilterValue to)
            {
                Check(column, to, i => i == 0);
            }

            public void AddDifferent(ColumnBase column, ColumnFilterValue from)
            {
                Check(column, from, i => i != 0);
            }

            void Check(ColumnBase column, ColumnFilterValue to, Func<int, bool> theCheck)
            {
                ColumnDataInRow data = _row.GetValue(column);
                if (data != null)
                    MatchesFilter = theCheck(data.CompareValueTo(to));
            }

            public void AddStartsWith(ColumnBase column, ColumnFilterValue to)
            {
                ColumnDataInRow data = _row.GetValue(column);
                if (data != null)
                    MatchesFilter = data.ValueStartsWith(to);
            }

            public void AddGreaterOrEqual(ColumnBase column, ColumnFilterValue to)
            {
                if (!to.IsNull())
                    Check(column, to, i => i >= 0);
            }

            public void AddLessOrEqual(ColumnBase column, ColumnFilterValue to)
            {
                if (!to.IsNull())
                    Check(column, to, i => i <= 0);
            }

            public void AddWhere(Action<TranslateToGatewayTerms, Action<string>> whereFactory)
            {

            }

            public void AddOr(FilterCondition a, FilterCondition b)
            {
                FilterOnColumnsForDataProviderRow filterA = new FilterOnColumnsForDataProviderRow(_row), filterB = new FilterOnColumnsForDataProviderRow(_row);
                a.ApplyTo(filterA, true);
                if (!filterA.MatchesFilter)
                    b.ApplyTo(filterB, true);
                MatchesFilter = filterA.MatchesFilter || filterB.MatchesFilter;
            }

            public void AddLessThan(ColumnBase column, ColumnFilterValue to)
            {
                if (!to.IsNull())
                    Check(column, to, i => i < 0);
            }

            public void AddGreaterThan(ColumnBase column, ColumnFilterValue to)
            {
                if (!to.IsNull())
                    Check(column, to, i => i > 0);
            }

            public void AddUserCondition(Func<bool> condition)
            {
            }

            public void AddLessOrEqualWithWildcard(TextColumn column, Text value, ColumnFilterValue filterItem)
            {
                ColumnDataInRow data = _row.GetValue(column);
                if (data != null)
                    MatchesFilter = data.IsSubstringLessOrEqualTo(value);
            }

            public void AddTrueCondition()
            {
                MatchesFilter = true;
            }
        }
        class myIdentityDataProvider : IdentifierProvider
        {
            IdentifierProvider _e;

            public myIdentityDataProvider(IdentifierProvider e)
            {
                _e = e;
            }

            public bool Contains(ColumnBase cb)
            {
                return _e.Contains(cb) && cb.AlwaysIncludeInNonDbFilter();
            }
        }




        private Sort PrepareSort(bool reverseRowOrder)
        {
            Sort sort = _sortForSelect;
            if (reverseRowOrder)
            {
                sort = sort.Clone();
                sort.Reversed = !sort.Reversed;
            }
            return sort;
        }
        bool _addedColumns = false;
        private IFilter PrepareFilter(FilterCondition extraFilter, bool supportWildCard)
        {
            MakeSureAllColumnsAreSelected(extraFilter, supportWildCard);
            return PrepareFilter(extraFilter, supportWildCard, _myIdentifier, _filter);
        }

        void MakeSureAllColumnsAreSelected(FilterCondition extraFilter, bool supportWildCard)
        {
            if (!_addedColumns)
            {
                FilterColumnSelector columnSelector = null;
                if (extraFilter != null && !extraFilter.IsEmpty)
                {
                    if (columnSelector == null)
                        columnSelector = new FilterColumnSelector(AddColumnIfItFits);
                    extraFilter.ApplyTo(columnSelector, supportWildCard);
                }
                if (_filter != null && !_filter.IsEmpty)
                {
                    if (columnSelector == null)
                        columnSelector = new FilterColumnSelector(AddColumnIfItFits);
                    _filter.ApplyTo(columnSelector, supportWildCard);
                }

                _addedColumns = true;
            }
        }

        public static IFilter PrepareFilter(FilterCondition extraFilter, bool supportWildCard, IdentifierProvider dentifierProvider, FilterCondition filterCondition)
        {
            FilterCollection selectFinalFilter = new FilterCollection();
            if (extraFilter != null) selectFinalFilter.InternalAdd(extraFilter);
            selectFinalFilter.InternalAdd(filterCondition);

            return new FilterConditionBridgeToIFilter(selectFinalFilter, dentifierProvider, supportWildCard);
        }

        class FilterColumnSelector : Filter, IdentifierProvider
        {
            System.Action<ColumnBase> _selectColumn;
            bool _selectOnlyLeftSideColumns;

            public FilterColumnSelector(Action<ColumnBase> selectColumn, bool selectOnlyLeftSideColumns = false)
            {
                _selectColumn = selectColumn;
                _selectOnlyLeftSideColumns = selectOnlyLeftSideColumns;
            }

            public void AddBetweenCondition(ColumnBase column, ColumnFilterValue from, ColumnFilterValue to)
            {
                SelectWhereMeaningfull(column, from, to);
            }
            void SelectWhereMeaningfull(params WhereMeaningfullItem[] items)
            {
                foreach (WhereMeaningfullItem item in items)
                {
                    item.SendIdentifierTo(this);
                    if (_selectOnlyLeftSideColumns) return;
                }
            }

            public void AddEqual(ColumnBase column, ColumnFilterValue to)
            {
                SelectWhereMeaningfull(column, to);
            }

            public void AddDifferent(ColumnBase column, ColumnFilterValue from)
            {
                SelectWhereMeaningfull(column, from);
            }

            public void AddStartsWith(ColumnBase column, ColumnFilterValue to)
            {
                SelectWhereMeaningfull(column, to);
            }

            public void AddGreaterOrEqual(ColumnBase column, ColumnFilterValue to)
            {
                SelectWhereMeaningfull(column, to);
            }

            public void AddLessOrEqual(ColumnBase column, ColumnFilterValue to)
            {
                SelectWhereMeaningfull(column, to);
            }

            public void AddWhere(Action<TranslateToGatewayTerms, Action<string>> whereFactory)
            {
                whereFactory(delegate (WhereMeaningfullItem x)
                                 {
                                     SelectWhereMeaningfull(x);
                                     return "";
                                 }, x => { });
            }

            public void AddOr(FilterCondition a, FilterCondition b)
            {
                a.ApplyTo(this, true);
                b.ApplyTo(this, true);
            }

            public void AddLessThan(ColumnBase column, ColumnFilterValue to)
            {
                SelectWhereMeaningfull(column, to);
            }

            public void AddGreaterThan(ColumnBase column, ColumnFilterValue to)
            {
                SelectWhereMeaningfull(column, to);
            }

            public void AddUserCondition(Func<bool> condition)
            {
            }

            public void AddLessOrEqualWithWildcard(TextColumn column, Text value, ColumnFilterValue filterItem)
            {
                SelectWhereMeaningfull(column);
            }

            public void AddTrueCondition()
            {

            }



            public bool Contains(ColumnBase column)
            {
                _selectColumn(column);
                return true;
            }
        }

        interface myRow : DataProviderRow
        {
            IRow GetRow();
            void AttachToRow(InnerRowHelper joinedRowsBundle);
            ColumnDataInRow GetValue(ColumnBase column);
        }

        interface InnerRowHelper
        {
            bool HasJoins();
            void Refresh(DataProviderRow current);
            ColumnDataInRow GetValue(ColumnBase column);
        }

        class DummyInnerRowHelper : InnerRowHelper
        {
            public static DummyInnerRowHelper Instance = new DummyInnerRowHelper();
            public bool HasJoins()
            {
                return false;
            }

            public void Refresh(DataProviderRow current)
            {

            }

            public ColumnDataInRow GetValue(ColumnBase column)
            {
                return null;
            }
        }

        class JoinedRowsBundle : myRow, InnerRowHelper
        {

            List<myRow> _innerRows = new List<myRow>();
            public void SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups()
            {
                foreach (QuerySource.InnerRow row in _innerRows)
                {
                    row.SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups();
                }
            }

            public void UpdateDatabaseAcordingToValues()
            {
                _innerRows[0].UpdateDatabaseAcordingToValues();
            }
            public void Delete()
            {
                _innerRows[0].Delete();
            }
            public void DoUpdateOrInsertOnSavingRow()
            {
                _innerRows[0].DoUpdateOrInsertOnSavingRow();
            }

            public void DoDeleteOnSavingRow()
            {
                _innerRows[0].DoDeleteOnSavingRow();
            }

            public void Lock(Action callIfRowDoesNotExist, bool checkForChanges)
            {
                for (int i = 0; i < _innerRows.Count; i++)
                {
                    _innerRows[i].Lock(callIfRowDoesNotExist, checkForChanges);
                }

            }

            internal void AddInnerRow(myRow innerRow)
            {
                _innerRows.Add(innerRow);
            }
            public override string ToString()
            {
                string result = "";
                foreach (QuerySource.InnerRow row in _innerRows)
                {
                    result += row.ToString();
                }
                return result;
            }

            public bool IsNewRow()
            {
                return _innerRows[0].IsNewRow();
            }

            public void ReloadRowData(Action callIfRowDoesNotExist)
            {
                _innerRows[0].ReloadRowData(callIfRowDoesNotExist);
            }

            public void ReloadRowDataAndIgnoreExceptions()
            {
                _innerRows[0].ReloadRowDataAndIgnoreExceptions();
            }

            public bool IsEqualTo(DataProviderRow b)
            {
                var x = b as JoinedRowsBundle;
                if (x != null)
                    return _innerRows[0].IsEqualTo(x._innerRows[0]);
                return false;
            }

            public void Unlock()
            {
                for (int i = 0; i < _innerRows.Count; i++)
                {
                    _innerRows[i].Unlock();
                }

            }

            public void LockAndIgnoreExceptions()
            {
                for (int i = 0; i < _innerRows.Count; i++)
                {
                    _innerRows[i].LockAndIgnoreExceptions();
                }
            }

            public bool HasJoins()
            {
                return _innerRows.Count > 1;
            }

            public DataRowFilter GetFilterChecker()
            {
                return new FilterOnColumnsForDataProviderRow(this);
            }

            public void AddEqualToColumn(ColumnBase parentIdColumn, ColumnBase columnToTakeTheValueFrom, FilterCollection fc)
            {
                var x = GetValue(columnToTakeTheValueFrom);
                if (x != null)
                    x.AddEqualToColumn(parentIdColumn, fc);
            }

            public IRow GetRow()
            {
                return _innerRows[0].GetRow();
            }

            public void AttachToRow(InnerRowHelper joinedRowsBundle)
            {
                throw new NotImplementedException();
            }



            bool _inGetValue = false;
            public ColumnDataInRow GetValue(ColumnBase column)
            {
                if (_inGetValue)
                    return null;
                _inGetValue = true;
                try
                {
                    ColumnDataInRow result = null;
                    foreach (var innerRow in _innerRows)
                    {
                        result = innerRow.GetValue(column);
                        if (result != null)
                            return result;
                    }
                    return null;
                }
                finally
                {
                    _inGetValue = false;
                }
            }

            public void Refresh(DataProviderRow withThisRow)
            {
                var r = withThisRow as JoinedRowsBundle;
                if (withThisRow == null) throw new Error.DidNotAnticipateThis();

                _innerRows = r._innerRows;
                foreach (var innerRow in _innerRows)
                    innerRow.AttachToRow(this);
            }
        }

        public void DoOnRows(UberFilter filter, Action<QueryResult> doOnRows, bool supportWildCard, bool lockAllRows)
        {

            _addedColumns = true;
            _runner.RunQuery(new DoOnRowsCommand(this, filter, doOnRows, lockAllRows), supportWildCard);
        }
        class DoOnRowsCommand : RunMonitoredCommand
        {
            Action<QueryResult> _doOnRows;
            QueryClass _parent;
            UberFilter _filter;
            bool _lockAllRows;
            public DoOnRowsCommand(QueryClass parent, UberFilter filter, Action<QueryResult> doOnRows, bool lockAllRows)
            {
                _lockAllRows = lockAllRows;
                _filter = filter;
                _parent = parent;
                _doOnRows = doOnRows;

            }

            public void Run()
            {
                if (_parent._doNotUseCommand)
                {
                    using (var x = new QueryResultBridgeToSelectedRowsProvider(
                       _parent._rowSource.ExecuteReader(_parent._selectedColumns, _filter.GetIFilter(),
                                                                _parent.PrepareSort(false), new IJoin[0], _lockAllRows), _parent))
                    {
                        _doOnRows(x);
                    }
                }
                else
                    using (var x = new QueryResultBridgeToSelectedRowsProvider(
                        _parent._rowSource.ExecuteCommand(_parent._selectedColumns, _filter.GetIFilter(),
                                                                 _parent.PrepareSort(false), !_filter.HasTrueCondition, _filter.OnlyOneRowShouldMatchThisFilter(), _lockAllRows), _parent))
                    {
                        _doOnRows(x);
                    }
            }
        }

        public DataProviderRow CreateTemporaryNewRow()
        {

            return _sources.PopulateNewRow(DummyInnerRowHelper.Instance);

        }

        public bool ProvidesInfiniteQueryResults()
        {
            return false;
        }



        public void ClearCache()
        {

        }



        public IdentifierProvider GetIdentifier()
        {

            return _myIdentifier;
        }

        public void AddColumnIfItsNotThere(ColumnBase column)
        {
            if (_addedColumns)
                return;
            AddColumnIfItFits(column);
        }

        public void Construct(QueryConsumer client, ApplyRowToColumnsForManualSort applyRowToColumns, Firefly.Box.RowsProgressHandler sorting, bool donotFetchSort)
        {
            if (_construct == null)
                Prepare(applyRowToColumns, () => { }, sorting,donotFetchSort);
            _construct(client);
        }

        public void AddColumnIfItFits(ColumnBase column)
        {
            if (_columns.Contains(column))
                return;



            _sources.AddColumnIfItFits(column);



        }

        public void SelectColumns(List<ColumnBase> columns)
        {
            foreach (ColumnBase column in columns)
            {
                AddColumnIfItFits(column);

            }

        }



    }

    class FilterConditionBridgeToIFilter : IFilter
    {
        FilterCondition _theFilter;
        IdentifierProvider _provider;
        bool _supportWildCard;
        public FilterConditionBridgeToIFilter(FilterCondition theFilter, IdentifierProvider provider, bool supportWildCard)
        {
            _supportWildCard = supportWildCard;
            _theFilter = theFilter;
            _provider = provider;
        }

        public void AddTo(IFilterBuilder builder)
        {
            using (var f = new FilterBridgeToIFilterConsumer(_provider, builder, _supportWildCard))
                _theFilter.ApplyTo(new FilterRelevanceDecorator(f, _provider), _supportWildCard);
        }


    }

    interface DataRowFilter : Filter
    {
        bool MatchesFilter { get; }
    }

    class DummyDataRowFitler : DataRowFilter
    {
        public static DummyDataRowFitler Instance = new DummyDataRowFitler();
        public void AddBetweenCondition(ColumnBase column, ColumnFilterValue @from, ColumnFilterValue to)
        {

        }

        public void AddEqual(ColumnBase column, ColumnFilterValue to)
        {

        }

        public void AddDifferent(ColumnBase column, ColumnFilterValue @from)
        {

        }

        public void AddStartsWith(ColumnBase column, ColumnFilterValue to)
        {

        }

        public void AddGreaterOrEqual(ColumnBase column, ColumnFilterValue to)
        {

        }

        public void AddLessOrEqual(ColumnBase column, ColumnFilterValue to)
        {

        }

        public void AddWhere(Action<TranslateToGatewayTerms, Action<string>> whereFactory)
        {

        }

        public void AddOr(FilterCondition a, FilterCondition b)
        {

        }

        public void AddLessThan(ColumnBase column, ColumnFilterValue to)
        {

        }

        public void AddGreaterThan(ColumnBase column, ColumnFilterValue to)
        {

        }

        public void AddUserCondition(Func<bool> condition)
        {

        }

        public void AddLessOrEqualWithWildcard(TextColumn column, Text value, ColumnFilterValue filterItem)
        {

        }

        public void AddTrueCondition()
        {

        }

        public bool MatchesFilter { get { return true; } }
    }
}
