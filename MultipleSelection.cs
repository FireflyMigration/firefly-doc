using System;
using System.Collections.Generic;
using Firefly.Box.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;

namespace Firefly.Box.Engine
{
    interface RowSelectionStrategy
    {
        void AddNavigationActions(Command mavigateWhileMultiSelectingCommand, Command mavigateAndSelectCommand, Action<Action<Action<Navigator>>> action, EventHandlerBuilder builder);
        void WrapEventInvokation(Action action, Action raiseActionAgain);
        void AddActions(EventHandlerBuilder builder);
        bool IsRowSelected(DataProviderRow row, bool activeRowConsideredSelected);
        void Remove(DataProviderRow row);
        void CancelSelection();
        void DeleteSelected(Action deleteCurrentRow);
        void GotoRow(DataProviderRow row, bool whileMultiselecting, bool multiselectToRow, Action doAfterLeavingRow, Action doDefault, Action<GoToControl> provideGotoControl);
        void RowEntered();
        SelectedRowsData GetSelectedRowsData();
        SelectedRows GetSelectedRows();
        void Select(DataProviderRow row, bool clearPreviousSelection, bool selectRange);
        void RunActionWhichMayCauseNavigationAwayFromYou(Action action);
        bool AllowRepeatingRaisedCommandInMultiSelect();
    }

    class MultipleSelection : RowSelectionStrategy, SelectedRows
    {
        internal interface Controller
        {
            void LeaveRowWithoutClearingMultiSelection(Action<Navigator> obj);
            DataProviderRow CurrentRow { get; }
            void LeaveRow(Action<Navigator> action, bool returnToStartOfRow, bool cancelMultiselection, Action<GoToControl> provideGotoControl);
            GridForTask MultipleRowsControl { get; }
            int IndexOf(DataProviderRow row);
            DataProviderRow GetRowAt(int index);
            void LeaveRow(Action<Navigator> action);
            void IterateRows(QueryResult getQueryResult, Action runForEachRow);
            void DeleteSelectedRow(Action<Navigator> action);
            void IterationAborted();
            void IterateAllRows(Action<DataProviderRow> action);
        }

        interface IterationState
        {
            void WrapEventInvocation(Action action, Action raiseActionAgain);
            void Stop();
            void Remove(DataProviderRow row);
            void ClearSelection();
            SelectedRowsData GetSelectedRowsData();
            int Count();
            bool AllowRepeatingRaisedCommandInMultiSelect();
            bool Stopped();
        }

        class WithinIteration : IterationState
        {
            MultipleSelection _parent;
            List<DataProviderRow> _storage = new List<DataProviderRow>();
            int _multiSelectIterationIndex = -1;
            int _count;

            public WithinIteration(MultipleSelection parent)
            {
                _parent = parent;
            }

            public void Init()
            {
                _parent._selectedRows.Sort((x, y) => _parent._controller.IndexOf(x).CompareTo(_parent._controller.IndexOf(y)));
                _storage = new List<DataProviderRow>(_parent._selectedRows);
                _count = _storage.Count;
            }

            bool _allowStopping;
            bool _stop;
            public void WrapEventInvocation(Action action, Action raiseActionAgain)
            {
                if(_parent._selectedRows.Count == 0)
                {
                    action();
                    return;
                }
                var row = _parent._selectedRows[0];
                _stop = true;
                _parent._controller.LeaveRowWithoutClearingMultiSelection(
                    navigator =>
                    {
                        navigator.SetPositionToRow(row);
                        _stop = false;
                    });
                if (!_stop)
                {
                    _multiSelectIterationIndex++;
                    _allowStopping = true;
                    try
                    {
                        action();
                    }
                    catch (FlowAbortException e)
                    {
                        e.DoYourStuff();
                    }
                    finally
                    {
                        _allowStopping = false;
                    }
                    _parent._selectedRows.Remove(row);
                    _parent._controller.MultipleRowsControl.SelectedRowsChanged();
                    if (_stop || _parent._selectedRows.Count == 0)
                    {
                        if (_parent._controller.CurrentRow != null)
                            _parent._controller.LeaveRowWithoutClearingMultiSelection(
                                navigator =>
                                {
                                    _multiSelectIterationIndex = -1;
                                    _count = _storage.Count;
                                    navigator.SetPositionToRow(_parent._controller.CurrentRow);
                                });
                    }
                    else
                    {
                        raiseActionAgain();
                        return;
                    }
                }
                _parent._selectedRows = _storage;
                _parent._iteationState = new OutsideIteration(_parent);
                _parent._controller.MultipleRowsControl.SelectedRowsChanged();
                _parent._controller.MultipleRowsControl.Repaint();
            }

            public void Stop()
            {
                if (_allowStopping) _stop = true;
            }

            public void Remove(DataProviderRow row)
            {
                _storage.RemoveAll(providerRow => DataProviderRowComparer.AreRowsSame(providerRow, row));
            }

            public void ClearSelection()
            {
                _storage.Clear();
                _parent._controller.MultipleRowsControl.SelectedRowsChanged();
            }

            public SelectedRowsData GetSelectedRowsData()
            {
                return new mySelectedRowsData(_multiSelectIterationIndex);
            }

            public int Count()
            {
                return _count;
            }

            public bool AllowRepeatingRaisedCommandInMultiSelect()
            {
                return false;
            }

            public bool Stopped()
            {
                return _stop;
            }
        }

        class OutsideIteration : IterationState
        {
            MultipleSelection _parent;

            public OutsideIteration(MultipleSelection parent)
            {
                _parent = parent;
            }

            public void WrapEventInvocation(Action action, Action raiseActionAgain)
            {
                if (_parent._selectedRows.Count == 0)
                    action();
                else
                {
                    var x = new WithinIteration(_parent);
                    x.Init();
                    _parent._iteationState = x;
                    _parent._iteationState.WrapEventInvocation(action, raiseActionAgain);
                }
            }

            public void Stop()
            {
            }

            public void Remove(DataProviderRow row)
            {
            }

            public void ClearSelection()
            {
                if (_parent._selectedRows.Count <= 0) return;
                _parent._selectedRows.Clear();
                _parent._controller.MultipleRowsControl.SelectedRowsChanged();
            }

            public SelectedRowsData GetSelectedRowsData()
            {
                return new mySelectedRowsData(-1);
            }

            public int Count()
            {
                return _parent._selectedRows.Count;
            }

            public bool AllowRepeatingRaisedCommandInMultiSelect()
            {
                return true;
            }

            public bool Stopped()
            {
                return true;
            }
        }

        Controller _controller;
        List<DataProviderRow> _selectedRows = new List<DataProviderRow>();
        IterationState _iteationState;

        public MultipleSelection(Controller controller)
        {
            _controller = controller;
            _iteationState = new OutsideIteration(this);
        }

        public void AddNavigationActions(Command mavigateWhileMultiSelectingCommand, Command mavigateAndSelectCommand, Action<Action<Action<Navigator>>> action, EventHandlerBuilder builder)
        {
            builder.Add(mavigateWhileMultiSelectingCommand,
                delegate
                {
                    action(_controller.LeaveRowWithoutClearingMultiSelection);
                });
            builder.Add(mavigateAndSelectCommand,
                delegate
                {
                    NavigateAndSelect(action, false, control => { });
                });
        }

        void NavigateAndSelect(Action<Action<Action<Navigator>>> action, bool returnToStartOfRow, Action<GoToControl> provideGotoControl)
        {
            var fromRow = _selectedRows.Count > 0 ? _selectedRows[0] : _controller.CurrentRow;
            var oldRow = _controller.CurrentRow;
            action(delegate(Action<Navigator> action1)
            {
                _controller.LeaveRow(
                    delegate(Navigator navigator)
                    {
                        action1(navigator);

                        SelectRange(fromRow, _controller.CurrentRow);

                        if (_controller.MultipleRowsControl.ActiveRowConsideredSelected ||
                            DataProviderRowComparer.AreRowsSame(oldRow, _controller.CurrentRow))
                            _selectedRows.Add(_controller.CurrentRow);
                        _controller.MultipleRowsControl.SelectedRowsChanged();
                    }, returnToStartOfRow, true, provideGotoControl);
            });

        }

        void SelectRange(DataProviderRow fromRow, DataProviderRow toRow)
        {
            var i = _controller.IndexOf(fromRow);
            var j = _controller.IndexOf(toRow);
            if (i == -1 || j == -1) return;

            var x = i;
            while (x != j)
            {
                _selectedRows.Add(_controller.GetRowAt(x));
                x += Comparer.Compare(j - i, 0);
            }
        }

        public void WrapEventInvokation(Action action, Action raiseActionAgain)
        {
            _iteationState.WrapEventInvocation(action, raiseActionAgain);
        }

        public void AddActions(EventHandlerBuilder builder)
        {
            builder.Add(Command.ToggleCurrentRowMultiSelection,
                delegate
                {
                    ToggleSelection(_controller.CurrentRow);
                    _controller.MultipleRowsControl.SelectedRowsChanged();
                    _controller.MultipleRowsControl.Repaint();
                });
            builder.Add(Command.MultiSelectAllRows,
                delegate
                {
                    _controller.LeaveRow(
                        navigator =>
                        {
                            navigator.Reload(
                                reloader =>
                                {
                                    _controller.IterateAllRows(r => _selectedRows.Add(r));
                                    reloader.ParkOnPreviouslyParkedRow(true);
                                });
                        });
                });
            builder.Add(Command.CancelMultiSelection, delegate { Clear(); });
        }

        void ToggleSelection(DataProviderRow row)
        {
            if (_selectedRows.RemoveAll(providerRow => DataProviderRowComparer.AreRowsSame(providerRow, row)) == 0)
                _selectedRows.Add(row);
        }

        public bool IsRowSelected(DataProviderRow row, bool activeRowConsideredSelected)
        {
            return _selectedRows.Count > 0 ? _selectedRows.Exists(providerRow => DataProviderRowComparer.AreRowsSame(row, providerRow)) : activeRowConsideredSelected && DataProviderRowComparer.AreRowsSame(row, _controller.CurrentRow);
        }

        public void Remove(DataProviderRow row)
        {
            _selectedRows.RemoveAll(providerRow => DataProviderRowComparer.AreRowsSame(providerRow, row));
            _iteationState.Remove(row);
        }

        public void CancelSelection()
        {
            _iteationState.ClearSelection();
        }

        public void DeleteSelected(Action deleteCurrentRow)
        {
            var rowsToDelete = new List<DataProviderRow>(_selectedRows);
            while (rowsToDelete.Count > 1)
            {
                while (rowsToDelete.Count > 0 && !DataProviderRowComparer.AreRowsSame(_controller.CurrentRow, rowsToDelete[0]))
                {
                    if (_selectedRows.Contains(rowsToDelete[0]))
                        _controller.LeaveRowWithoutClearingMultiSelection(n => n.SetPositionToRow(rowsToDelete[0]));
                    if (!DataProviderRowComparer.AreRowsSame(_controller.CurrentRow, rowsToDelete[0])) rowsToDelete.RemoveAt(0);
                }
                if (rowsToDelete.Count <= 1) break;
                rowsToDelete.RemoveAt(0);
                _controller.DeleteSelectedRow(
                    delegate(Navigator navigator)
                    {
                        navigator.SetPositionToRow(rowsToDelete[0]);
                    });
                if (_iteationState.Stopped())
                    return;
            }
            if (rowsToDelete.Count == 0 || DataProviderRowComparer.AreRowsSame(_controller.CurrentRow, rowsToDelete[0]))
                deleteCurrentRow();
        }

        public void GotoRow(DataProviderRow row, bool whileMultiselecting, bool multiselectToRow, Action doAfterLeavingRow, Action doDefault, Action<GoToControl> provideGotoControl)
        {
            if (!whileMultiselecting && !multiselectToRow)
            {
                doDefault();
                return;
            }

            if (multiselectToRow)
            {
                NavigateAndSelect(
                    action => action(navigator =>
                    {
                        navigator.SetPositionToRow(row);
                        doAfterLeavingRow();
                    }), true, provideGotoControl);
            }
            else
            {
                if (_selectedRows.Count == 0)
                    _selectedRows.Add(_controller.CurrentRow);
                _controller.LeaveRow(
                    delegate(Navigator navigator)
                    {
                        navigator.SetPositionToRow(row);
                        if (_controller.MultipleRowsControl.ActiveRowConsideredSelected)
                            ToggleSelection(_controller.CurrentRow);
                        doAfterLeavingRow();
                    }, true, false, provideGotoControl);
                _controller.MultipleRowsControl.SelectedRowsChanged();
            }
        }

        public void RowEntered()
        {
            if (_controller.MultipleRowsControl.ActiveRowConsideredSelected)
                _controller.MultipleRowsControl.SelectedRowsChanged();
        }

        public SelectedRowsData GetSelectedRowsData()
        {
            return _iteationState.GetSelectedRowsData();
        }

        public SelectedRows GetSelectedRows()
        {
            return this;
        }

        public void Select(DataProviderRow row, bool clearPreviousSelection, bool selectRange)
        {
            if (clearPreviousSelection)
                _selectedRows.Clear();
            if (selectRange && _selectedRows.Count > 0)
            {
                var from = _selectedRows[0];
                _selectedRows.Clear();
                SelectRange(from, row);
                _selectedRows.Add(row);
            }
            else
                ToggleSelection(row);

            _controller.MultipleRowsControl.SelectedRowsChanged();
            _controller.MultipleRowsControl.Repaint();
        }

        public void RunActionWhichMayCauseNavigationAwayFromYou(Action action)
        {
            CancelSelection();
            action();
        }

        class mySelectedRowsData : SelectedRowsData
        {
            int _index;


            public mySelectedRowsData(int index)
            {
                _index = index;
            }

            public int GetCurrentIndex()
            {
                return _index;
            }
        }

        public void StopIteration()
        {
            _iteationState.Stop();
            _controller.IterationAborted();
        }

        public void Clear()
        {
            CancelSelection();
            _controller.MultipleRowsControl.Repaint();
        }

        public void Iterate(Action runForEachRow)
        {
            _controller.IterateRows(new ListQueryResultProvider(_selectedRows).GetQueryResult(), runForEachRow);
        }

        public int GetCount()
        {
            return _iteationState.Count();
        }

        public bool AllowRepeatingRaisedCommandInMultiSelect()
        {
            return _iteationState.AllowRepeatingRaisedCommandInMultiSelect();
        }
    }
}
