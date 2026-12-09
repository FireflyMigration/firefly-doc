using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Firefly.Box.Engine;
using Firefly.Box.Testing;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using Cursor = WizardOfOz.Witch.DataAccess.Cursor;

namespace Firefly.Box.DataAccess
{
    class QueryResultRowsNavigator : RowsNavigator
    {
        List<DataProviderRow> _rows = new List<DataProviderRow>();
        delegate bool GetNextRowDelegate();
        GetNextRowDelegate _getNextRow;
        CreateTemporaryNewRowDelegate _createRow;
        Action _dispose = delegate { };
        bool _endReached = false;
        ResetableQueryResult _queryResult;
        CacheStrategy _cacheStrategy;

        public QueryResultRowsNavigator(ResetableQueryResult queryResult, CreateTemporaryNewRowDelegate createRow, CacheStrategy cacheStrategy)
        {
            _createRow = createRow;
            _queryResult = queryResult;
            _cacheStrategy = cacheStrategy;
            _Reset(true);
            _cursor = new myCursor(this);
        }

        int _position = -1;

        public DataProviderRow CurrentRow
        {
            get
            {
                return _rows[_position];
            }
        }

        public void GoToBeforeStartOfRows()
        {
            _position = -1;
        }

        public void GoToAfterEndOfRows()
        {
            while (_getNextRow())
            {
            }
            _position = _rows.Count;
        }

        public void SetPositionTo(DataProviderRow row, bool clearCache, CurrentRowRefetchStrategy currentRowRefetchStrategy)
        {
            if (clearCache) _cacheStrategy.ClearCache(() => _Reset(false));
            _position = -1;

            var rowFound = false;
            foreach (DataProviderRow providerRow in _rows)
            {
                _position++;
                if (DataProviderRowComparer.AreRowsSame(providerRow, row))
                {
                    rowFound = true;
                    break;
                }
            }
            if (!rowFound)
            {
                while (_getNextRow())
                    if (DataProviderRowComparer.AreRowsSame(_rows[++_position], row))
                    {
                        rowFound = true;
                        break;
                    }
                if (!rowFound)
                {
                    if (_previousRowsNavigatorPosition >= 0 && _previousRowsNavigatorPosition < _rows.Count)
                        _position = _previousRowsNavigatorPosition;
                    else
                        _position = _rows.Count > 0 ? 0 : -1;
                }
            }
            if (rowFound && clearCache)
                currentRowRefetchStrategy.Refetch((reverseFetching, ifNotFoundGotoLastRow) => _rows[_position].ReloadRowData(() => RemoveCurrentRow(reverseFetching)), () => { });
        }

        myCursor _cursor;
        public Cursor Cursor
        {
            get { return _cursor; }
        }
        class myCursor : Cursor
        {
            QueryResultRowsNavigator _parent;

            public myCursor(QueryResultRowsNavigator parent)
            {
                _parent = parent;
            }

            public bool MoveNext()
            {
                if (_parent._position < _parent._rows.Count - 1)
                {
                    _parent._position++;
                    return true;
                }
                if (_parent._getNextRow())
                {
                    _parent._position++;
                    return true;
                }
                _parent._position = _parent._rows.Count;
                return false;

            }

            public bool MovePrevious()
            {
                if (_parent._position < 0)
                    return false;
                _parent._position--;
                return _parent._position >= 0;
            }

            public void Dispose()
            {

            }
        }

        public void InsertRowAfterCurrentPosition()
        {
            if (_position < _rows.Count)
                _position++;
            var r = _createRow();
            _rows.Insert(_position, r);
            _queryResult.InsertRow(r);
        }

        public void RemoveCurrentRow(bool andMoveBackOneRow)
        {
            _queryResult.RemoveRow(_rows[_position]);
            _rows.RemoveAt(_position);
            if (andMoveBackOneRow || _position >= _rows.Count && !_getNextRow()) _position--;
        }

        public bool PositionOutsideKnownList()
        {
            return _position < 0 || _position >= _rows.Count;
        }

        public QueryResult FetchRowsThatMatchFilterOrAreAfterIt(FilterCondition filter, bool reverseOrder)
        {

            if (reverseOrder)
                while (_getNextRow())
                {
                }

            return new myQueryResult(reverseOrder ? -1 : 1, reverseOrder ? _rows.Count : -1, this,
                x =>
                {
                    var rowChecher =x.GetFilterChecker(); 
                    filter.ApplyTo(rowChecher, true);
                    if (rowChecher.MatchesFilter)
                    {
                        //_checkCurrentRow = delegate { return true; };
                        return true;
                    }
                    return false;
                });

        }

        public SavedState SavePositionState()
        {
            int savedPosition = _position;
            return new SavedStateCommand(delegate { _position = savedPosition; });
        }

        public bool ShouldCreateANewRowIfAtEnd()
        {
            return true;
        }

        public int IndexOf(DataProviderRow row)
        {
            return _rows.IndexOf(row);
        }

        public DataProviderRow GetRowAt(int index)
        {
            return _rows[index];
        }

        public void ProvideStateForScrollBar(StateForScrollBar toMe)
        {
            toMe(_position, _rows.Count, true, _endReached);
        }

        public void PrepareForCollectStateForGrid(Action cacheCleared, Action reloadRowsWhileCollectingState)
        {
            _cacheStrategy.ClearCache(reloadRowsWhileCollectingState);
        }

        public void RefreshDisplayedData(Action reloadDisplayedRows)
        {
            _Reset(false);
            reloadDisplayedRows();
        }

        void _Reset(bool first)
        {
            _position = -1;
            if (!_queryResult.TryResetAndReturnFalseIfNotSupported() && !first) return;
            _dispose = _queryResult.Dispose;
            _rows = new List<DataProviderRow>(_rows.Count);
            _endReached = false;
            _getNextRow =
                delegate()
                {
                    if (_queryResult.MoveNext())
                    {
                        _rows.Add(_queryResult.Current);
                        return true;
                    }
                    _dispose();
                    _dispose = delegate { };
                    _endReached = true;
                    _getNextRow = (() => false);
                    return false;
                };
        }

        int _previousRowsNavigatorPosition = -2;
        public void YouAreReplacing(RowsNavigator rowsNavigator)
        {
            var x = rowsNavigator as QueryResultRowsNavigator;
            if (x != null)
                _previousRowsNavigatorPosition = x._position;
        }

        public void AddRowToReloadTheNextTimeItBecomesCurrent(DataProviderRow row)
        {
        }

        public bool ShouldReloadCurrentRow()
        {
            return false;
        }

        public void ReloadDataInInsertActivity(Action switchToUpdateActivity)
        {
            switchToUpdateActivity();
        }

        public void ActivateRowNavigationCommands(Action<RowNavigationCommandsActivator> listener)
        {
            _cacheStrategy.NotifyCurrentRowChangedListener(new RowNavigationCommandsActivatorClass(_position <= 0, _endReached && _position >= _rows.Count - 1), listener);
        }

        public bool ShouldReloadEachRowDataWhenRefreshingDisplayedData()
        {
            return false;
        }

        public void DisablePagingCommands(ActionForDisablePagingCommands action)
        {
            action(_rows.Count > 0 ? _rows[0] : null, _endReached && _rows.Count > 0 ? _rows[_rows.Count - 1] : null);
        }

        public void ClearCache()
        {
        }

        public bool CurrentRowIsLast()
        {
            return _endReached && _position == _rows.Count - 1;
        }

        class myQueryResult : QueryResult
        {
            int _delta;
            int _position;
            QueryResultRowsNavigator _parent;

            public myQueryResult(int delta, int position, QueryResultRowsNavigator parent, Func<DataProviderRow, bool> checkCurrentRow)
            {
                _delta = delta;
                _position = position;
                _parent = parent;
                _position = position;
                _checkCurrentRow = () => checkCurrentRow(Current);

            }

            CheckCurrentRowDelegate _checkCurrentRow;

            delegate bool CheckCurrentRowDelegate();

            public bool MoveNext()
            {
                while (true)
                {
                    if (_position == _parent._rows.Count - 1 && _delta > 0)
                    {
                        _parent._getNextRow();
                    }
                    _position += _delta;
                    if (_position >= 0 && _position < _parent._rows.Count)
                    {
                        if (_checkCurrentRow())
                            return true;
                    }
                    else
                        return false;
                }
            }

            public DataProviderRow Current
            {
                get { return _parent._rows[_position]; }
            }

            public void Dispose()
            {
            }
        }

        public void AssertCache(int i)
        {
            Should.Equal(i, _rows.Count);
        }

        public void Dispose()
        {
            _dispose();
        }

        public void ProvideStateForRerun(Action<object> toMe)
        {
        }

        public void RestoreState(object state)
        {
        }
    }
}
