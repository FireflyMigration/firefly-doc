
using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Engine;
using Firefly.Box.Testing;
using WizardOfOz.Witch.DataAccess;
using Cursor = WizardOfOz.Witch.DataAccess.Cursor;

namespace WizardOfOz.Witch.Engine
{
    class CachedRowsNavigator : RowsNavigator
    {
        List<DataProviderRow> _list;
        QueryResultProvider _resultProvider;
        bool _firstReached = false;
        bool _lastReached = false;
        CacheStrategy _cacheStrategy;

        int _scrollBarIndex = -1;
        int _scrollBarCount = 0;

        RowsOnScreen _rowsOnScreen;
        public CachedRowsNavigator(QueryResultProvider source, CacheStrategy cacheStrategy, RowsOnScreen rowsOnScreen)
        {
            _list = new List<DataProviderRow>();

            _resultProvider = source;
            _cacheStrategy = cacheStrategy;
            _rowsOnScreen = rowsOnScreen;
        }

        int _position = -1;

        bool TryToAddRowToCacheAndReturnTrueIfSucceeded(DataProviderRow row, bool trueToInsertAtBeginningOfList)
        {
            if (_rowsOnScreen.RowExists(row) && _list.Exists(providerRow => providerRow.IsEqualTo(row))) return false;

            if (trueToInsertAtBeginningOfList)
                _list.Insert(0, row);
            else
                _list.Add(row);
            return true;
        }

        public void AssertCachedRowsCount(int count)
        {
            Should.Equal(count, _list.Count);
        }

        public QueryResult FetchRowsThatMatchFilterOrAreAfterIt(FilterCondition filter, bool reverseParkOnRowOrder)
        {
            return _resultProvider.FetchRowsThatMatchFilterOrAreAfterIt(filter, reverseParkOnRowOrder);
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
            return _list.IndexOf(row);
        }

        public DataProviderRow GetRowAt(int index)
        {
            return _list[index];
        }

        public void ProvideStateForScrollBar(StateForScrollBar toMe)
        {
            toMe(_scrollBarIndex, _scrollBarCount, _firstReached, _lastReached);
        }

        DataProviderRow GetAnchorRow(bool fromEnd)
        {
            if (_list.Count == 0) return _tempAnchor;
            var anchorRowIndex = -1;
            if (fromEnd && _position >= 0)
                anchorRowIndex = _list.FindLastIndex(Math.Min(_position, _list.Count - 1), row => !row.IsNewRow());
            else if (!fromEnd && _position < _list.Count)
                anchorRowIndex = _list.FindIndex(Math.Max(_position, 0), row => !row.IsNewRow());
            if (anchorRowIndex == -1) return _tempAnchor;
            _tempAnchor = null;
            return _list[anchorRowIndex];
        }

        DataProviderRow _tempAnchor;

        public void PrepareForCollectStateForGrid(Action cacheCleared, Action reloadRowsWhileCollectingState)
        {
            _cacheStrategy.ClearCache(
                () =>
                {
                    ClearCache();
                    cacheCleared();
                });
        }

        public void RefreshDisplayedData(Action reloadDisplayedRows)
        {
        }

        public void YouAreReplacing(RowsNavigator rowsNavigator)
        {

        }

        List<DataProviderRow> _rowsToReload = new List<DataProviderRow>();
        public void AddRowToReloadTheNextTimeItBecomesCurrent(DataProviderRow row)
        {
            _rowsToReload.Add(row);
        }

        public bool ShouldReloadCurrentRow()
        {
            return _rowsToReload.Remove(CurrentRow);
        }

        public void ReloadDataInInsertActivity(Action switchToUpdateActivity)
        {
            switchToUpdateActivity();
        }

        public void ActivateRowNavigationCommands(Action<RowNavigationCommandsActivator> listener)
        {
            _cacheStrategy.NotifyCurrentRowChangedListener(new RowNavigationCommandsActivatorClass(_firstReached && _position <= 0, _lastReached && _position >= _list.Count - 1), listener);
        }

        public bool ShouldReloadEachRowDataWhenRefreshingDisplayedData()
        {
            return _cacheStrategy.ShouldReloadEachRowDataWhenRefreshingDisplayedData();
        }

        public void DisablePagingCommands(ActionForDisablePagingCommands action)
        {
            _cacheStrategy.DisablePagingCommands(() => action(_firstReached && _list.Count > 0 ? _list[0] : null, _lastReached && _list.Count > 0 ? _list[_list.Count - 1] : null));
        }

        public void ClearCache()
        {
            if (_list.Count == 0 || (_list.Count == 1 && _list[0].IsNewRow())) return;

            var currentRow = CurrentRow;
            DataProviderRow previousRow = null;
            if (_position > 0)
                previousRow = _list[_position - 1];
            Clear(-1);
            if (currentRow != null)
                SetPositionTo(currentRow, previousRow, false, new RefechCurrentRowRefetchStrategy(true));
            else
                ClearAndGoToBeforeStartOfRows();
        }

        void Clear(int startingPosition, bool clearScrollBarState = true)
        {
            _list.Clear();
            _rowsToReload.Clear();
            _position = startingPosition;
            if (clearScrollBarState)
            {
                _scrollBarCount = 0;
                _scrollBarIndex = startingPosition;
            }
            _firstReached = false;
            _lastReached = false;
            DisposeCursors();
            _tempAnchor = null;
        }

        void DisposeCursors()
        {
            if (_forwardCursor != null)
            {
                _forwardCursor.Dispose();
                _forwardCursor = null;
            }
            if (_backCursor != null)
            {
                _backCursor.Dispose();
                _backCursor = null;
            }
        }
        public DataProviderRow CurrentRow
        {
            get
            {
                return _list[_position];
            }
        }

        public void GoToBeforeStartOfRows()
        {
            var clear = !_firstReached;
            _cacheStrategy.ClearCache(() => clear = true);
            if (clear)
                ClearAndGoToBeforeStartOfRows();
            else
                _scrollBarIndex = _position = -1;
        }
        void ClearAndGoToBeforeStartOfRows()
        {
            Clear(-1);
            _forwardCursor = new CursorClass(() => _resultProvider.FromStart(), new ForForwardCursor(this));
            _cursor = _forwardCursor;
            _firstReached = true;
        }
        public void GoToAfterEndOfRows()
        {
            var clear = !_lastReached;
            _cacheStrategy.ClearCache(() => clear = true);
            if (clear)
                ClearAndGoToAfterEndOfRows();
            else
                _scrollBarIndex = _position = _list.Count;
        }
        void ClearAndGoToAfterEndOfRows()
        {
            Clear(0);
            _backCursor = new CursorClass(() => _resultProvider.FromEnd(), new ForBackCursor(this));
            _cursor = _backCursor;
            _lastReached = true;
        }

        public void SetPositionTo(DataProviderRow row, bool clearCache, CurrentRowRefetchStrategy currentRowRefetchStrategy)
        {
            SetPositionTo(row, null, clearCache, currentRowRefetchStrategy);
        }

        void SetPositionTo(DataProviderRow row, DataProviderRow previousRow, bool clearCache, CurrentRowRefetchStrategy currentRowRefetchStrategy)
        {
            if (row == null)
            {
                ClearAndGoToBeforeStartOfRows();
                return;
            }
            var reallyClearCache = false;
            if (clearCache)
                _cacheStrategy.ClearCache(() => reallyClearCache = true);
            var i = 0;
            if ((i = _list.FindIndex(providerRow => DataProviderRowComparer.AreRowsSame(providerRow, row))) != -1 && !reallyClearCache)
            {
                _scrollBarIndex += i - _position;
                _position = i;
            }
            else
            {
                if (i != -1)
                {
                    Clear(-1, false);
                    _scrollBarIndex += i - _position;
                }
                else
                    Clear(-1);

                Action<DataProviderRow> insertRow =
                    r =>
                    {
                        _list.Insert(0, r);
                        _position++;
                        if (i == -1)
                        {
                            _scrollBarIndex++;
                            _scrollBarCount++;
                        }
                    };
                var anchorRow = row;
                if (row.IsNewRow())
                {
                    insertRow(row);
                    anchorRow = previousRow;
                }

                Action<DataProviderRow> insertAnchorRow =
                    r =>
                    {
                        insertRow(r);
                        _cursor = new SingleRowCursor(this);
                        _tempAnchor = _list[0];
                    };

                currentRowRefetchStrategy.Refetch(
                    (reverseFetching, ifNotFoundGotoLastRow) =>
                    {
                        DataProviderRow loadedRow = null;
                        try
                        {
                            using (var r = _resultProvider.From(anchorRow, reverseFetching))
                                if (r.MoveNext())
                                    loadedRow = r.Current;
                        }
                        finally
                        {
                            if (loadedRow != null)
                                insertAnchorRow(loadedRow);
                            else
                            {
                                if (ifNotFoundGotoLastRow)
                                {
                                    ClearAndGoToAfterEndOfRows();
                                    Cursor.MovePrevious();
                                }
                                else
                                {
                                    ClearAndGoToBeforeStartOfRows();
                                    Cursor.MoveNext();
                                }
                            }
                        }
                    },
                        () => insertAnchorRow(anchorRow));
            }
        }

        DataAccess.Cursor _cursor;
        public DataAccess.Cursor Cursor
        {
            get { return new myCursorWrapper(this, _cursor); }
        }

        class myCursorWrapper : DataAccess.Cursor
        {
            CachedRowsNavigator _parent;
            DataAccess.Cursor _cursor;

            public myCursorWrapper(CachedRowsNavigator parent, Cursor cursor)
            {
                _parent = parent;
                _cursor = cursor;
            }

            public void Dispose()
            {
                _cursor.Dispose();
            }

            public bool MoveNext()
            {
                var x = _cursor.MoveNext();
                if (!x)
                {
                    _parent._cacheStrategy.RetryCursorPastEdgeRows(
                        () =>
                        {
                            _parent.DisposeCursors();
                            _parent.SetForwardCursor();
                            x = _parent._cursor.MoveNext();
                        });
                }
                if (x)
                {
                    if (++_parent._scrollBarIndex >= _parent._scrollBarCount)
                        _parent._scrollBarCount++;
                    return true;
                }
                else
                {
                    _parent._scrollBarIndex = _parent._scrollBarCount;
                    return false;
                }
            }

            public bool MovePrevious()
            {
                var x = _cursor.MovePrevious();
                if (!x)
                {
                    _parent._cacheStrategy.RetryCursorPastEdgeRows(
                        () =>
                        {
                            _parent.DisposeCursors();
                            _parent.SetForwardCursor();
                            x = _parent._cursor.MovePrevious();
                        });
                }
                if (x)
                {
                    if (_parent._scrollBarIndex <= 0)
                        _parent._scrollBarCount++;
                    else
                        _parent._scrollBarIndex--;
                    return true;
                }
                else
                {
                    _parent._scrollBarIndex = -1;
                    return false;
                }
            }
        }


        public void InsertRowAfterCurrentPosition()
        {
            DataAccess.DataProviderRow row = _resultProvider.CreateTemporaryNewRow();
            if (_position < _list.Count)
                ++_position;
            _list.Insert(_position, row);

            if (_scrollBarIndex < _scrollBarCount)
                _scrollBarIndex++;
            _scrollBarCount++;
        }

        public void RemoveCurrentRow(bool andMoveBackOneRow)
        {
            if (_list.Count == 1 && _position == 0 && !_list[0].IsNewRow())
                _tempAnchor = _list[0];
            _list.RemoveAt(_position);
            _scrollBarCount--;
            if (andMoveBackOneRow)
            {
                _position--;
                _scrollBarIndex--;
            }
        }

        public bool PositionOutsideKnownList()
        {
            return _position < 0 || _position >= _list.Count;
        }

        DataAccess.Cursor _forwardCursor = null;
        DataAccess.Cursor _backCursor = null;

        void SetForwardCursor()
        {
            if (_forwardCursor == null)
            {
                _forwardCursor =
                    new DataAccess.CursorClass(() =>
                        {
                            var anchor = GetAnchorRow(true);
                            if (anchor != null)
                                return _resultProvider.After(anchor, false);
                            return _resultProvider.FromStart();
                        }, new ForForwardCursor(this));
            }
            _cursor = _forwardCursor;
        }
        class ForForwardCursor : DataAccess.ForCursor
        {
            CachedRowsNavigator _parent;

            public ForForwardCursor(CachedRowsNavigator parent)
            {
                _parent = parent;
            }

            public bool PositionBeforeEndOfList()
            {
                return _parent._position < _parent._list.Count - 1;
            }

            public void Step()
            {
                _parent._position++;
            }

            public bool OnTheEdgeOfTheList()
            {
                return _parent._position == _parent._list.Count - 1;
            }

            public bool TryAddingRowToListAndReturnTrueIfSucceeded(DataProviderRow dataProviderRow)
            {
                if (!_parent.TryToAddRowToCacheAndReturnTrueIfSucceeded(dataProviderRow, false)) return false;
                _parent._position++;
                _parent._cacheStrategy.RowAdded(_parent._list.Count,
                    () =>
                    {
                        _parent._list.RemoveAt(0);
                        _parent._firstReached = false;
                        _parent._position--;
                        if (_parent._backCursor != null)
                        {
                            _parent._backCursor.Dispose();
                            _parent._backCursor = null;
                        }
                    });
                return true;
            }

            public void SetPositionToByondEdgeOfList()
            {
                _parent._lastReached = true;
                _parent._position = _parent._list.Count;
            }

            public bool PositionAfterBeginningOfList()
            {
                return _parent._position > 0;
            }

            public void StepBack()
            {
                _parent._position--;
            }

            public bool MoveByondTheEdgeOfKnownData()
            {
                if (_parent._backCursor == null)
                {
                    _parent._backCursor =
                            new DataAccess.CursorClass(() =>
                            {
                                var anchor = _parent.GetAnchorRow(false);
                                if (anchor != null)
                                    return _parent._resultProvider.After(anchor, true);
                                return _parent._resultProvider.FromEnd();
                            }, new ForBackCursor(_parent));
                }

                _parent._cursor = _parent._backCursor;
                return _parent._cursor.MovePrevious();
            }

            public bool Reversed()
            {
                return false;
            }

            public void SetPositionToBeforeBeginningOfList()
            {
                _parent._position = -1;
            }

            public bool ThereIsNothingBeyondTheEdgeOfKnownData()
            {
                return _parent._firstReached && !_parent._cacheStrategy.AlwaysLookBeyondTheEdgeOfKnownData();
            }
        }
        class ForBackCursor : DataAccess.ForCursor
        {
            CachedRowsNavigator _parent;
            public ForBackCursor(CachedRowsNavigator parent)
            {
                _parent = parent;
            }

            public bool PositionBeforeEndOfList()
            {
                return _parent._position > 0;
            }

            public void Step()
            {
                _parent._position--;
            }

            public bool OnTheEdgeOfTheList()
            {
                return _parent._position == 0;
            }

            public bool TryAddingRowToListAndReturnTrueIfSucceeded(DataProviderRow dataProviderRow)
            {
                if (!_parent.TryToAddRowToCacheAndReturnTrueIfSucceeded(dataProviderRow, true)) return false;
                _parent._cacheStrategy.RowAdded(_parent._list.Count,
                    () =>
                    {
                        _parent._list.RemoveAt(_parent._list.Count - 1);
                        _parent._lastReached = false;
                        if (_parent._forwardCursor != null)
                        {
                            _parent._forwardCursor.Dispose();
                            _parent._forwardCursor = null;
                        }
                    });
                return true;
            }

            public void SetPositionToByondEdgeOfList()
            {
                _parent._firstReached = true;
                _parent._position = -1;
            }

            public bool PositionAfterBeginningOfList()
            {
                return _parent._position < _parent._list.Count - 1;
            }

            public void StepBack()
            {
                _parent._position++;
            }

            public bool MoveByondTheEdgeOfKnownData()
            {
                _parent.SetForwardCursor();
                return _parent._cursor.MoveNext();
            }

            public bool Reversed()
            {
                return true;
            }

            public void SetPositionToBeforeBeginningOfList()
            {
                _parent._position = _parent._list.Count;
            }

            public bool ThereIsNothingBeyondTheEdgeOfKnownData()
            {
                return _parent._lastReached && !_parent._cacheStrategy.AlwaysLookBeyondTheEdgeOfKnownData();
            }
        }
        class SingleRowCursor : DataAccess.Cursor
        {
            CachedRowsNavigator _parent;
            DataAccess.ForCursor _forwardCursor;
            DataAccess.ForCursor _backCursor;

            public SingleRowCursor(CachedRowsNavigator parent)
            {
                _parent = parent;
                _forwardCursor = new ForForwardCursor(_parent);
                _backCursor = new ForBackCursor(_parent);
            }

            public bool MoveNext()
            {
                if (_forwardCursor.OnTheEdgeOfTheList())
                    return _backCursor.MoveByondTheEdgeOfKnownData();
                else
                {
                    _forwardCursor.Step();
                    return true;
                }
            }

            public bool MovePrevious()
            {
                if (_backCursor.OnTheEdgeOfTheList())
                    return _forwardCursor.MoveByondTheEdgeOfKnownData();
                else
                {
                    _backCursor.Step();
                    return true;
                }
            }

            public void Dispose()
            {
            }
        }

        public void Dispose()
        {
            Clear(-1);
        }

        public bool CurrentRowIsLast()
        {
            return _lastReached && _position == _list.Count - 1;
        }

        public void ProvideStateForRerun(Action<object> toMe)
        {
            _cacheStrategy.ProvideStateForRerun(() =>
                toMe(new StateForRerun { List = new List<DataProviderRow>(_list), FirstReached = _firstReached, LastReached = _lastReached }));
        }

        public void RestoreState(object state)
        {
            var x = state as StateForRerun;
            if (x == null) return;
            _list = x.List;
            _firstReached = x.FirstReached;
            _lastReached = x.LastReached;
            SetForwardCursor();
        }

        class StateForRerun
        {
            public List<DataProviderRow> List;
            public bool FirstReached;
            public bool LastReached;
        }

    }

    interface RowsOnScreen
    {
        bool RowExists(DataProviderRow row);
        int HowManyRowsAreVisible();
    }

    class DummyRowsOnScreen : RowsOnScreen
    {
        public bool RowExists(DataProviderRow row)
        {
            return false;
        }

        public int HowManyRowsAreVisible()
        {
            return 1;
        }
    }
}