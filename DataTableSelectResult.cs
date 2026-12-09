using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch;
using WizardOfOz.Witch.DataAccess;
using System.Data;
using WizardOfOz.Witch.DataAccess.DataProviders;
using WizardOfOz.Witch.Types;


namespace Firefly.Box.DataAccess
{
    class ColumnInfo

    {
        ColumnBase _col;
        DataColumn _dataColumn;
        public ColumnInfo(ColumnBase co, DataColumn col)
        {
            _col = co;
            _dataColumn = col;
        }

        internal void LoadValue(DataRow _row, IRowStorage _storage)
        {
            var val = new ObjectBridgeToDataLoader(_dataColumn==null?null: _row[_dataColumn]);
            _storage.SetValue(_col, val);
        }
    }
    class DataTableSelectResult : IRowsReader
    {
        Func<DataRow[]> _rowsFactory;
        DataRow[] _rows;
        Entity _table;
        int _position;
        Func<bool> _moveNext;
        List<ColumnInfo> _columns = new List<ColumnInfo>();

        bool _isDirty;
        DataTable _dataTable;
        string _tableName;
        public DataTableSelectResult(Func<DataRow[]> rowsFactory, Entity table, IEnumerable<ColumnBase> columns, bool reversed, DataTable dataTable, Func<DataRow, bool> doesRowMatchesFilter)
        {
            _doesRowMatchFilter = doesRowMatchesFilter;
            _dataTable = dataTable;
            foreach (var item in columns)
            {
                try
                {
                    _columns.Add(new ColumnInfo(item, dataTable.Columns[item.Name]));
                }
                catch
                {
                    _columns.Add(new ColumnInfo(item, null));
                }
            }
            _table = table;
            _rowsFactory = rowsFactory;
            _rows = _rowsFactory();
            if (reversed)
            {
                _position = _rows.Length;
                _moveNext = delegate () { return --_position >= 0; };
            }
            else
            {
                _position = -1;
                _moveNext = delegate { return ++_position < _rows.Length; };
            }
            lock (dataTable)
                dataTable.TableNewRow += dataTable_TableNewRow;
            DataSetDataProvider.AddCount();
        }
        bool _reloadQuery = false;
        Func<DataRow, bool> _doesRowMatchFilter;
        List<DataRow> _addedRows = new List<DataRow>();
        void dataTable_TableNewRow(object sender, DataTableNewRowEventArgs e)
        {
            _reloadQuery = true;
            _addedRows.Add(e.Row);
        }





        public static IRowsReader Create(Entity table, IEnumerable<ColumnBase> columns, DataTable dataTable, IFilter filter, Sort sort)
        {

            FilterBridgeToDataTableFilter f = new FilterBridgeToDataTableFilter();
            if (filter != null)
                filter.AddTo(f);
            bool reversed = false;
            if (sort.Reversed)
            {
                reversed = true;
            }

            string sortFraze = string.Empty;
            sort.AppendSortToCommand(a => sortFraze = a, table, false);


            return new DataTableSelectResult(() =>
            {
                var r = f.Select(dataTable, sortFraze);
#if DEBUG
                Test(r, dataTable, filter);
#endif
                return r;
            }, table, columns, reversed, dataTable, f.CheckRow);
        }
        static void Test(DataRow[] result, DataTable table, IFilter filter)
        {
            if (filter == null)
                return;

            var x = new DataRowFilterChecker(table);

            filter.AddTo(x);
            if (!x.CanWork)
                return;
            int i = 0;
            foreach (DataRow item in table.Rows)
            {
                if (x.CheckConditions(item))
                    i++;

            }
            if (result.Length != i)
                throw new Exception("Datatable select produced different result from our condition check.");

        }

        public void Dispose()
        {
            lock (_dataTable)
                _dataTable.TableNewRow -= dataTable_TableNewRow;

            DataSetDataProvider.RemoveCount();

        }
#if DEBUG
        internal static int TESTINGReloadIndex = 0;
        internal static int TESTINGReadRow = 0;
#endif
        public bool Read()
        {

            if (_reloadQuery)
            {
                _reloadQuery = false;
                bool reload = false;
                foreach (var r in _addedRows)
                {
                    if (r.RowState != DataRowState.Detached && r.RowState != DataRowState.Deleted)
                        if (_doesRowMatchFilter(r))
                        {
                            reload = true;
                            break;
                        }
                }
                _addedRows.Clear();
                if (reload)
                {
#if DEBUG
                    TESTINGReloadIndex++;
#endif

                    if (_rows.Length > _position && _position >= 0)
                    {
                        var currentRow = _rows[_position];
                        var r = _rowsFactory();
                        for (int i = 0; i < r.Length; i++)
                        {
                            if (currentRow == r[i])
                            {
                                _position = i;
                                _rows = r;
                                break;
                            }
                        }
                    }
                }


            }
            bool result;
            do
            {
#if DEBUG
                TESTINGReadRow++;
#endif
                result = _moveNext();
            } while (result && _rows[_position].RowState == DataRowState.Detached);
            return result;
        }

        public IRow GetRow(IRowStorage c)
        {
            return new SingleDataTableRow(_rows[_position], _table, c, _columns);

        }

        public IRow GetJoinedRow(Entity e, IRowStorage c)
        {
            throw new System.NotImplementedException();
        }


    }

    class SingleDataTableRow : IRow, DataRowWrapper
    {
        DataRow _row;
        Entity _table;
        IRowStorage _storage;
        List<ColumnInfo> _columns;

        public SingleDataTableRow(DataRow row, Entity table, IRowStorage storage, List<ColumnInfo> columns)
        {
            _columns = columns;
            _row = row;
            _table = table;
            _storage = storage;
            LoadColumns();

        }

        void LoadColumns()
        {
            for (int i = 0; i < _columns.Count; i++)
            {

                _columns[i].LoadValue(_row, _storage);

            }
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
            if (_row.RowState == DataRowState.Deleted || _row.RowState == DataRowState.Detached)
                throw new DatabaseErrorException(DatabaseErrorType.RowDoesNotExist, DatabaseErrorHandlingStrategy.Rollback);
        }

        public void ReloadData()
        {
            if (_row.RowState == DataRowState.Deleted || _row.RowState == DataRowState.Detached)
            {
                var fb = new FilterBridgeToDataTableFilter();
                foreach (var col in _table.PrimaryKeyColumns)
                {
                    fb.AddEqualTo(col, new FilterItemBridgeToIValue(_storage.GetValue(col)));

                }
                var r = fb.Select(_row.Table, "");
                if (r.Length == 1)
                {
                    _row = r[0];
                    LoadColumns();
                }
                else

                    throw new DatabaseErrorException(DatabaseErrorType.RowDoesNotExist,
                        DatabaseErrorHandlingStrategy.Rollback);
            }
            else
                LoadColumns();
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
            return _storage.GetValue(columnBase) ??
                columnBase.LoadFrom(new ObjectBridgeToDataLoader(_row.Table.Columns.Contains(columnBase.Name) ? _row[columnBase.Name] : null));
        }

        public bool IsEqualTo(DataRow dr)
        {
            return _row == dr;
        }
    }
}
