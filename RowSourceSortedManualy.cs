using System;
using System.Collections.Generic;
using Firefly.Box;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.Types;

namespace WizardOfOz.Witch.DataAccess
{
    class RowSourceSortedManualy : ResetableQueryResult
    {
        class myRow
        {
            DataProviderRow _row;
            DataType[] _compareValues;
            int _order;
            Sort _sort;
            public myRow(DataProviderRow row, Sort sort,int order)
            {
                _order = order;
                _row = row;
                _sort = sort;
                UpdateValues();
            }

         
            internal class Comparer : IComparer<myRow>
            {
                List<int> _multipliers = new List<int>();
                public int Compare(myRow x, myRow y)
                {
                    int j = 0;
                    foreach (int i in _multipliers)
                    {
                        int result = Firefly.Box.Advanced.Comparer.Compare(x._compareValues[j], y._compareValues[j]) * i;
                        j++;
                        if (result != 0)
                            return result;
                    }
                    return x._order.CompareTo(y._order) * (x._sort.Reversed ? -1 : 1);
                }
                public void AddSortColumn( bool descending)
                {
                    _multipliers.Add(descending ? -1 : 1);
                }
            }

            public DataProviderRow GetDataRow()
            {
                return _row;
            }

            public void UpdateValues()
            {
                var Values = new List<DataType>();
                foreach (var segment in _sort.Segments)
                    Values.Add(segment.Column.GetCurrentValue());
                _compareValues = Values.ToArray();
            }
        }

        List<myRow> _rows;
        ApplyRowToColumnsForManualSort _applyRowToColumns;
        myRow.Comparer _c;
        Sort _sort;
        Firefly.Box.RowsProgressHandler _sorting;
        bool _ignoreReset = true;
        public RowSourceSortedManualy(Sort sort, ApplyRowToColumnsForManualSort applyRowToColumns, Firefly.Box.RowsProgressHandler sorting)
        {
            _sorting = sorting;
            _applyRowToColumns = applyRowToColumns;
            _sort = sort;
            if (sort.Reversed)
                sort = sort.CreateReversedSortBySegment();
            _c = new myRow.Comparer();
            foreach (var segment in sort.Segments)
                _c.AddSortColumn(segment.Direction == SortDirection.Descending);
        }

        IEnumerator<myRow> _enumerator;
        public bool MoveNext()
        {
            _ignoreReset = false;
            return _enumerator.MoveNext();
        }

        public DataProviderRow Current
        {
            get { return _enumerator.Current.GetDataRow(); }
        }

        public bool TryResetAndReturnFalseIfNotSupported()
        {
            if (_rows == null || _ignoreReset) return true;
            foreach (var newRow in _newRows)
            {
                _applyRowToColumns(newRow.GetDataRow(), () => { });
                newRow.UpdateValues();
                _rows.Add(newRow);
            }
            foreach (var deletedRow in _deletedRows)
            {
                _rows.Remove(deletedRow);
            }
            _newRows.Clear();
            _deletedRows.Clear();
            _rows.Sort(_c);
            Dispose();
            _enumerator = _rows.GetEnumerator();
            return true;
        }

        List<myRow> _deletedRows = new List<myRow>(),_newRows = new List<myRow>();
        public void RemoveRow(DataProviderRow row)
        {
            foreach (var myRow in _rows)
            {
                if (myRow.GetDataRow().IsEqualTo(row))
                    _deletedRows.Add(myRow);
            }
            _newRows.RemoveAll((myRow) => myRow.GetDataRow().IsEqualTo(row));
            _ignoreReset = false;
        }

        public void InsertRow(DataProviderRow row)
        {
            _newRows.Add(new myRow(row,_sort,int.MaxValue));
            _ignoreReset = false;
        }

        public void Dispose()
        {
            if (_enumerator != null)
                _enumerator.Dispose();
        }

        public void Populate(Func<QueryResult> usingThisResult)
        {
            _rows = new List<myRow>();
            RowsProgressEventArgs args = null;
            if (_sorting != null)
            {
                args = new Firefly.Box.RowsProgressEventArgs();
            }
            try
            {
                using (QueryResult r = usingThisResult())
                {
                    int i = 0;
                    while (r.MoveNext())
                    {
                        _applyRowToColumns(r.Current,
                                                delegate { _rows.Add(new myRow(r.Current, _sort, i++)); });
                        if (_sorting != null)
                        {
                            args.Rows = i;
                            _sorting(args);
                        }
                    }
                    _rows.Sort(_c);
                    _enumerator = _rows.GetEnumerator();
                }
            }
            finally {
                if (_sorting != null)
                {
                    args.Done = true;
                    _sorting(args);
                }
            }
        }
    }
}