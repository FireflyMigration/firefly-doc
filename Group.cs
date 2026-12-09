using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using WizardOfOz.Witch;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.Advanced
{



    /// <summary>
    /// Used to monitor changes in a column's value, between deferent rows. Usually used for subtotals. 
    /// </summary>
    /// <GroupDemo/>
    [DebuggerDisplay("Count = {Count}")]
    [DebuggerTypeProxy(typeof(myDebug))]
    public class GroupCollection
    {
        class myDebug
        {
            GroupCollection _parent;

            public myDebug(GroupCollection parent)
            {
                _parent = parent;
            }
            [Obfuscation]
            [DebuggerBrowsable(DebuggerBrowsableState.RootHidden)]
            public Group[] Items { get { return _parent._groups.ToArray(); } }
        }

        TaskFlowRunner _flowRunner;
        internal GroupCollection(TaskFlowRunner runner)
        {
            _flowRunner = runner;
        }

        [Obfuscation]
        public int Count
        {
            get { return _groups.Count; }
        }

        List<Group> _groups = new List<Group>();
        Dictionary<ColumnBase, Group> _groupsByColumn = new Dictionary<ColumnBase, Group>();
        /// <summary>Adds a new group to the <see cref="BusinessProcess"/></summary>
        /// <param name="monitoredColumn">The column that is monitored for change</param>
        /// <returns>an <see cref="Group"/> that monitors the column's change between rows. </returns>
        ///<see cref="Group.Enter"/><see cref="Group.Leave"/>
        /// <GroupDemo/>
        public Group Add(ColumnBase monitoredColumn)
        {
            Group result = new Group(monitoredColumn, _flowRunner);
            _groups.Add(result);
            if (!_groupsByColumn.ContainsKey(monitoredColumn))
                _groupsByColumn.Add(monitoredColumn, result);
            return result;
        }

        internal void Init(GroupManagerClient client)
        {
            _saver = client;
            _previosRow = DummyRowState.Instance;
            foreach (Group group in _groups)
            {
                group.Init();
            }
        }
        internal void LoadRow(Func<bool> shouldExitBeforeEnterRow)
        {
            if (_previosRow == DummyRowState.Instance)
                return;
            int i = 0;
            while (i < _groups.Count)
            {
                if (_groups[i].CheckForChange())
                {
                    RowState currentRow = _saver.GetCurrentRowState();
                    _previosRow.Restore();

                    for (int j = _groups.Count - 1; j >= i; j--)
                    {
                        _groups[j].LeaveValue();
                        _flowRunner.GroupLeave(_groups[j]);
                    }
                    _previosRow.SaveChangedToDB();
                    _previosRow = _saver.GetCurrentRowState();
                    if (shouldExitBeforeEnterRow())
                    {
                        _previosRow = DummyRowState.Instance;
                        return;
                    }
                    currentRow.Init();
                    return;
                }
                i++;
            }
        }

        internal void EnterRow()
        {
            int i = 0;
            while (i < _groups.Count)
            {
                if (_groups[i].CheckForChange())
                {
                    for (int j = i; j < _groups.Count; j++)
                    {
                        _flowRunner.GroupEnter(_groups[j]);
                        _groups[j].EnterValue();
                    }
                    return;
                }
                i++;
            }
        }
        GroupManagerClient _saver;
        RowState _previosRow = DummyRowState.Instance;


        internal void LeaveRow()
        {
            if (_groups.Count > 0)
            {
                _previosRow = _saver.GetCurrentRowState();
            }
        }

        internal void LeaveTask()
        {
            var x = _saver.GetCurrentRowState();
            _previosRow.Restore();
            for (int i = _groups.Count - 1; i >= 0; i--)
            {
                _groups[i].LeaveValue();
                _flowRunner.GroupLeave(_groups[i]);
            }
            _previosRow.SaveChangedToDB();
            _previosRow = DummyRowState.Instance;
        //    x.RestoreWithoutLocalColumns();
        }

        /// <summary>
        /// Returns the <see cref="Group"/> for the specified column
        /// </summary>
        /// <param name="column">The monitored column</param>
        /// <returns>The <see cref="Group"/> that monitors the column's change between rows.</returns>
        /// <GroupDemo/>
        public Group this[ColumnBase column]
        {
            get
            {
                Group result;
                if (!_groupsByColumn.TryGetValue(column, out result))
                    result = Add(column);
                return result;
            }
        }

        internal void SelectMandatoryColumns(Action<ColumnBase> select)
        {
            foreach (Group group in _groups)
            {
                group.SelectMandatoryColumns(select);
            }
        }


    }
}

namespace Firefly.Box
{



    /// <summary>
    /// Returned by <see cref="BusinessProcess"/>.<see cref="BusinessProcess.Groups"/> to group on a column.
    /// </summary>
    ///<remarks>
    /// This interface represents the commands that will be invoked when the columns value is changed.
    /// Read <see cref="BusinessProcess.Groups"/> for more information.
    /// </remarks>
    /// <GroupDemo/>
    [DebuggerDisplay("{Column.Caption}")]
    public class Group
    {
        ColumnBase _value;
        object _lastKnownValue = NoValue;
        static object NoValue = new object();
        TaskFlowRunner _flowRunner;
        internal Group(ColumnBase column, TaskFlowRunner flowRunner)
        {
            _value = column;
            _flowRunner = flowRunner;
        }

        FlowEvent _enter = new FlowEvent();
        FlowEvent _leave = new FlowEvent();
        [DebuggerBrowsable(DebuggerBrowsableState.RootHidden)]
        [Obfuscation]
        public ColumnBase Column { get { return _value; } }
        /// <summary>
        /// Fired when the value monitored by <see cref="BusinessProcess.Groups"/>  was changed.
        /// The value visible is the new value
        /// </summary>
        /// <GroupDemo/>
        public event Action Enter { add { _enter.e += value; } remove { _enter.e -= value; } }
        /// <summary>
        /// Fired when the value monitored by <see cref="BusinessProcess.Groups"/> is about to change.
        /// The value visible is the old value. <seealso cref="BusinessProcess.Groups"/>
        /// </summary>
        /// <GroupDemo/>
        public event Action Leave { add { _leave.e += value; } remove { _leave.e -= value; } }

        internal void Init()
        {
            _lastKnownValue = NoValue;
        }

        internal bool CheckForChange()
        {
            if (_lastKnownValue == NoValue) return true;
            return !Comparer.Equal(_value.Value, _lastKnownValue);
        }

        internal void EnterValue()
        {
            _lastKnownValue = _value.Value;
            _enter.Do();

        }

        internal void LeaveValue()
        {
            if (_lastKnownValue == NoValue)
                return;
            _lastKnownValue = NoValue;
            _leave.Do();

        }

        internal void SelectMandatoryColumns(Action<ColumnBase> select)
        {
            select(_value);
        }
    }
}

namespace WizardOfOz.Witch.Engine
{
    interface GroupManagerClient
    {
        RowState GetCurrentRowState();

    }
    interface RowState
    {
        void Restore();
        void SaveChangedToDB();
        void Init();
        void RestoreWithoutLocalColumns();
    }

    internal class DummyRowState : RowState
    {
        DummyRowState()
        {
        }

        public static readonly DummyRowState Instance = new DummyRowState();
        public void Restore()
        {

        }

        public void SaveChangedToDB()
        {
        }

        public void Init()
        {

        }

        public void RestoreWithoutLocalColumns()
        {
            
        }
    }
}
