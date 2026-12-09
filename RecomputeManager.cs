using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Firefly.Box;
using Firefly.Box.UI;
using WizardOfOz.Witch.DataAccess;
using ColumnBase = Firefly.Box.Data.Advanced.ColumnBase;

namespace WizardOfOz.Witch.Engine
{
    interface ContextRunner
    {
        void RunInContext(Action command);
        ContextInstance CreateContextInstance();
    }
    interface ContextInstance : ContextUser, IDisposable
    {

    }
    interface ContextUser
    {
        void NeedContext();
    }
    interface ValueChangedHandler
    {
        bool HasAny { get; }
        void ExecuteValueChangedEvent(ContextUser contextUser);
    }
    class DummyValueChange : ValueChangedHandler
    {
        public static DummyValueChange Instance = new DummyValueChange();

        DummyValueChange()
        {
        }
        public bool HasAny
        {
            get { return false; }
        }

        public void ExecuteValueChangedEvent(ContextUser contextUser)
        {

        }
    }
    class NullContextRunner : ContextRunner
    {
        public void RunInContext(Action command)
        {
            command();
        }

        public ContextInstance CreateContextInstance()
        {
            return DummyContextInstance.Instance;
        }

    }
    class DummyContextInstance : ContextInstance
    {
        public static DummyContextInstance Instance = new DummyContextInstance();
        DummyContextInstance()
        {
        }

        public void NeedContext()
        {

        }

        public void Dispose()
        {

        }
    }

    interface IRecomputeManager
    {
        void DoWhileMonitoringColumnQuery(MonitoredCommand whatToDo, ContextUser contextUser,
                                                 RecomputeItem identidier);

        ColumnBase[] GetRecomputePathFor(ColumnBase columnBase);
        void DoWithoutMonitoringColumnQuery(Action what);
    }

    class RecomputeManager : ContextRunner, IRecomputeManager, RecomputeManagerForLateBoundRecomputeItem
    {
        ContextRunner _contextRunner;
        bool _accumulateChangeEventOnReevaluation;
        bool _bindValuesInActiveControllerContext;
        public bool ReevaluateControlExpressionsOnRelevantValueChangeOnly;

        public RecomputeManager(ContextRunner contextRunner, bool accumulateChangeEventOnReevaluation, bool bindValuesInActiveControllerContext)
        {
            AutoCompute = true;
            _contextRunner = contextRunner;
            _accumulateChangeEventOnReevaluation = accumulateChangeEventOnReevaluation;
            _bindValuesInActiveControllerContext = bindValuesInActiveControllerContext;
            _myDoWhileMonitoringColumnQueryC = new DoWhileMonitoringColumnQueryC(this);
        }

        List<RecomputeItem> _dataFlow = new List<RecomputeItem>();
        List<RecomputeItem> _controlExpressions = new List<RecomputeItem>();
        public void AddItemToRecomputeFlow(RecomputeItem item, Action<Action> sendDisposeCommandToMe)
        {
            _dataFlow.Add(item);
            if (_inited)
                item.Info = new RecomputeInfo(_dataFlow.Count - 1);
            sendDisposeCommandToMe(delegate { _dataFlow.Remove(item); });
        }

        int _recomputeSuspentions = 0;
        bool _suspendRecompute
        {
            get
            {
                return _recomputeSuspentions > 0 || !AutoCompute;
            }
            set
            {
                if (value) _recomputeSuspentions++; else if (_recomputeSuspentions > 0) _recomputeSuspentions--;
            }
        }
        public void SuspendRecompute()
        {
            _suspendRecompute = true;
        }

        public void ResumeRecompute()
        {
            _suspendRecompute = false;
        }
        public void ComputeNonDataItems(bool forCurrentRow)
        {
            if (_controlExpressions.Count > 0 || _controlsThatAreBoundToColumn.Count > 0)
                using (var contextUser = _contextRunner.CreateContextInstance())
                {
                    foreach (var item in _controlsThatAreBoundToColumn)
                        item.DoCompute(false, false, contextUser);
                    foreach (RecomputeItem r in _controlExpressions)
                    {
                        if (forCurrentRow)
                            r.DoCompute(false, false, contextUser);
                        else
                            r.ComputeControlExpressionsForNonCurrentRow(contextUser);
                    }
                }
        }

        bool _doExtractRecompute = false;
        bool _inNoRowsState = false;
        void DoExtractRecompute()
        {
            if (!_doExtractRecompute) return;

            _rowWasChanged = false;
            using (var contextUser = _contextRunner.CreateContextInstance())
            {

                foreach (RecomputeItem r in _dataFlow)
                {
                    r.ExtractRecumputePathButDoNotDoCompute(_inNoRowsState, contextUser);
                }
                if (ReevaluateControlExpressionsOnRelevantValueChangeOnly)
                {
                    foreach (RecomputeItem r in _controlExpressions)
                        r.ExtractRecumputePathButDoNotDoCompute(_inNoRowsState, contextUser);
                }
            }
            _doExtractRecompute = false;
        }
        public void DoExtractRecomputePathButDoNotDoCompute(bool inNoRowsState, bool forceNow)
        {
            _doExtractRecompute = true;
            _inNoRowsState = inNoRowsState;

            if (inNoRowsState || forceNow)
                DoExtractRecompute();
        }

        ContextInstance _currentContext;

        ChangeStuff _changeStuff = new ChangeStuff();




        public event Action RowChanging;
        public void MarkRowWasChanged()
        {
            if (!_rowWasChanged)
                if (RowChanging != null)
                    RowChanging();
            _rowWasChanged = true;
        }

        public void ValueWasSetFor(RecomputeItem item, ValueChangedHandler valueChange, ValueChangedHandler valueHasChangedForRecomputeUse, bool supressRowWasChanged, bool becauseOfBindValue)
        {
            if (_currentContext == null)
            {
                DoExtractRecompute();
                if (_taskEnded)
                {
                    valueChange.ExecuteValueChangedEvent(DummyContextInstance.Instance);
                    return;
                }
                if (_suspendRecompute) return;

                try
                {
                    using (var ctx = _contextRunner.CreateContextInstance())
                    {
                        _currentContext = _bindValuesInActiveControllerContext ? DummyContextInstance.Instance : ctx;
                        ValueWasSetFor(item, valueChange, valueHasChangedForRecomputeUse, supressRowWasChanged, becauseOfBindValue);

                        if (!ReevaluateControlExpressionsOnRelevantValueChangeOnly && _maxRecomputeIndex == int.MaxValue)
                            for (int index = 0; index < _controlExpressions.Count; index++)
                                _controlExpressions[index].ReevaulateControlExpressions(ctx);

                        if (_maxRecomputeIndex == int.MaxValue)
                            for (int index = 0; index < _controlExpressions.Count; index++)
                                _controlExpressions[index].RecomputeAfterValueChangedEvents(ctx);
                    }
                }
                finally
                {
                    _currentContext = null;
                }
            }
            else
            {
                var prev = _changeStuff;
                if (!becauseOfBindValue)
                {
                    if (_changeStuff._itemsUsed.Contains(item))
                    {
                        var x = new Queue<ChangeAndItem>();
                        while (_changeStuff._valueChangeToRun.Count > 0)
                        {
                            var c = _changeStuff._valueChangeToRun.Dequeue();
                            if (!c.IsSameAs(item))
                                x.Enqueue(c);
                            else
                                valueChange = c._handler;
                        }
                        _changeStuff._valueChangeToRun = x;
                    }
                    _changeStuff = item.Info.ChangeStuff;
                }
                if (!supressRowWasChanged)
                {
                    MarkRowWasChanged();
                }
                var rootInAccumulatingChangeEvents = false;
                if (_accumulateChangeEventOnReevaluation)
                {
                    if (valueChange.HasAny && !_changeStuff._accumulatingValueChageEvents)
                    {
                        _changeStuff._accumulatingValueChageEvents = true;
                        rootInAccumulatingChangeEvents = true;
                    }

                    if (becauseOfBindValue && valueChange.HasAny && _changeStuff._accumulatingValueChageEvents)
                    {
                        if (!_changeStuff._itemsUsed.Contains(item))
                        {
                            _changeStuff._itemsUsed.Add(item);
                            _changeStuff._valueChangeToRun.Enqueue(new ChangeAndItem(valueChange, item));
                        }
                    }
                }
                try
                {
                    var info = item.Info;
                    if (info.Index > _maxRecomputeIndex)
                        return;
                    if (info.DependentControls != null)
                        foreach (var c in info.DependentControls)
                        {
                            c.ReComputeBecause(item, _currentContext);
                        }

                    bool[] dependentItems = info.DependentItems;
                    if (dependentItems != null)
                    {
                        var max = info.MaxDependentItem;
                        info.DependentItems = null;
                        info.MaxDependentItem = -1;

                        if (max >= 0)
                        {
                            bool[] itemsToIterate = new bool[max + 1];
                            Array.Copy(dependentItems, itemsToIterate, max + 1);

                            for (int i = 0; i < max + 1; i++)
                            {
                                if (i <= _maxRecomputeIndex)
                                    if (itemsToIterate[i])
                                        _dataFlow[i].ReComputeBecause(item, _currentContext);
                            }
                        }
                    }
                    valueHasChangedForRecomputeUse.ExecuteValueChangedEvent(_currentContext);
                    for (int index = 0; index < _controlExpressions.Count; index++)
                        _controlExpressions[index].ReComputeBecause(item, _currentContext);
                }
                finally
                {

                    if (!becauseOfBindValue || rootInAccumulatingChangeEvents || !_accumulateChangeEventOnReevaluation)
                    {
                        try
                        {
                            if (_changeStuff._valueChangeToRun.Count > 0 || valueChange.HasAny)
                            {
                                _currentContext.NeedContext();
                                if (!_changeStuff._itemsUsed.Contains(item))
                                    valueChange.ExecuteValueChangedEvent(_currentContext);
                                while (_changeStuff._valueChangeToRun.Count > 0)
                                {
                                    var x = _changeStuff._valueChangeToRun.Dequeue();
                                    x.RemoveFrom(_changeStuff._itemsUsed);
                                    x.ExecuteValueChangedEvent();
                                }
                            }
                        }
                        finally
                        {
                            _changeStuff._itemsUsed.Clear();
                            if (_changeStuff._valueChangeToRun.Count > 0)//10x performance improvement
                                _changeStuff._valueChangeToRun.Clear();
                            if (rootInAccumulatingChangeEvents)
                                _changeStuff._accumulatingValueChageEvents = false;
                        }
                    }
                    _changeStuff = prev;
                }
            }

        }



        class DummyAction : RecomputeListener
        {
            public void Do(RecomputeItem @on)
            {

            }
            public void RelationRowFoundWasQueried()
            {

            }
        }


        RecomputeListener _valueWasQueriedFor = new DummyAction();
        public void DoWhileMonitoringColumnQuery(RecomputeListener monitor, Action whatToDo)
        {
            var prev = _valueWasQueriedFor;
            _valueWasQueriedFor = monitor;
            try
            {
                whatToDo();
            }
            finally
            {
                _valueWasQueriedFor = prev;
            }
        }

        public void TaskStart()
        {
            if (!_inited)
            {

                int j = 0;
                foreach (var i in _dataFlow)
                {
                    i.Info = new RecomputeInfo(j++);
                }
                _inited = true;
            }
            _taskEnded = false;
        }
        bool _inited = false;

        int _currentlyMonitoredItemIndex;
        public void DoWhileMonitoringColumnQuery(MonitoredCommand whatToDo, ContextUser contextUser, RecomputeItem identidier)
        {
            if (_taskEnded)
                return;
            var prev = _valueWasQueriedFor;
            var previousMonitoredItemIndex = _currentlyMonitoredItemIndex;
            _currentlyMonitoredItemIndex = identidier.Info.Index;

            _valueWasQueriedFor = _myDoWhileMonitoringColumnQueryC;
            try
            {
                contextUser.NeedContext();
                whatToDo.Do();
            }
            finally
            {
                _currentlyMonitoredItemIndex = previousMonitoredItemIndex;
                _valueWasQueriedFor = prev;
            }
            whatToDo.MonitoringEnded();
        }
        public ColumnBase[] GetRecomputePathFor(RecomputeItem it)
        {

            int index = -1;
            int i = 0;
            foreach (var recomputeItem in _dataFlow)
            {
                if (recomputeItem == it)
                {
                    index = i;
                    break;

                }
                i++;
            }
            return RecomputePathFor(it, index);
        }

        ColumnBase[] RecomputePathFor(RecomputeItem it, int index)
        {
            if (it == null)
                return new ColumnBase[0];
            var result = new List<ColumnBase>();
            foreach (var ri in _dataFlow)
            {
                if (ri.Info != null)
                {
                    var info = ri.Info.DependentItems;
                    if (info != null && info.Length > index && info[index])
                        ri.AddToQueryRecomputePathArray(y => result.Add(y));
                }
            }
            return result.ToArray();
        }

        public ColumnBase[] GetRecomputePathFor(ColumnBase columnBase)
        {
            RecomputeItem it = null;
            int index = -1;
            int i = 0;
            foreach (var recomputeItem in _dataFlow)
            {
                if (recomputeItem.AreYou(columnBase))
                {
                    it = recomputeItem;
                    index = i;
                    break;

                }
                i++;
            }
            return RecomputePathFor(it, index);
        }

        DoWhileMonitoringColumnQueryC _myDoWhileMonitoringColumnQueryC;
        class DoWhileMonitoringColumnQueryC : RecomputeListener
        {
            RecomputeManager _parent;
            public DoWhileMonitoringColumnQueryC(RecomputeManager parent)
            {
                _parent = parent;
            }

            public void Do(RecomputeItem item)
            {
                if (_parent._currentlyMonitoredItemIndex <= item.Info.Index) return;
                bool[] dependentItems = item.Info.DependentItems ?? (item.Info.DependentItems = new bool[_parent._dataFlow.Count]);
                dependentItems[_parent._currentlyMonitoredItemIndex] = true;
                if (item.Info.MaxDependentItem < _parent._currentlyMonitoredItemIndex)
                    item.Info.MaxDependentItem = _parent._currentlyMonitoredItemIndex;
            }
            public void RelationRowFoundWasQueried()
            {

            }
        }

        public void DoWhileMonitoringColumnQuery(RecomputeListener monitor, Action<Action> whatToDoAndCommandToStopMonitoring)
        {
            var prev = _valueWasQueriedFor;
            _valueWasQueriedFor = monitor;
            try
            {
                whatToDoAndCommandToStopMonitoring(() => _valueWasQueriedFor = prev);
            }
            finally
            {
                _valueWasQueriedFor = prev;
            }
        }

        public void ValueWasQueriedFor(RecomputeItem item)
        {
            _valueWasQueriedFor.Do(item);
        }
        bool _rowWasChanged = false;

        public bool RowWasChanged { get { return _rowWasChanged; } }

        public bool AutoCompute { get; set; }
        public bool InitEntireRowOnWhereExpression { get; set; }


        public void AddControlExpression(RecomputeItem listener)
        {
            _controlExpressions.Add(listener);
        }
        public void RemoveControlExpression(RecomputeItem listener)
        {
            _controlExpressions.Remove(listener);
        }



        internal interface RowInitializer
        {
            void Compute(bool specialComputeForNewRow);
            void ComputeUntil(ColumnBase column);
            void ExctractRecomputeOnly();
            void FinilizeCompute();
            bool ComputeExpression(Func<bool> condition, IdentifierProvider identifier);
        }

        internal class dummyRowInitializer : RecomputeManager.RowInitializer
        {
            dummyRowInitializer()
            {
            }

            internal static dummyRowInitializer Instance = new dummyRowInitializer();

            public void Compute(bool specialComputeForNewRow)
            {

            }

            public void ComputeUntil(ColumnBase column)
            {
            }

            public void ExctractRecomputeOnly()
            {
            }

            public void FinilizeCompute()
            {
            }

            public bool ComputeExpression(Func<bool> condition, IdentifierProvider identifier)
            {
                return condition();
            }
        }
        class myRowInitializer : RowInitializer
        {
            RecomputeManager _parent;
            bool _updateOriginalValues;

            public myRowInitializer(RecomputeManager parent, bool updateOriginalValues)
            {
                _parent = parent;
                _length = _parent._dataFlow.Count;
                _updateOriginalValues = updateOriginalValues;
            }

            public void Compute(bool specialComputeForNewRow)
            {
                using (var contextUser = _parent._contextRunner.CreateContextInstance())
                {
                    foreach (RecomputeItem r in _parent._dataFlow)
                    {
                        _parent._maxRecomputeIndex = r.Info.Index;
                        r.DoCompute(specialComputeForNewRow, _updateOriginalValues, contextUser);
                    }
                };
            }

            int _position = 0, _length;


            public void ComputeUntil(ColumnBase column)
            {
                if (_position == _length)
                    return;
                using (var contextUser = _parent._contextRunner.CreateContextInstance())
                {
                    for (int i = 0; i < _length; i++)
                    {

                        if (i >= _position)
                        {
                            _position++;
                            _parent._maxRecomputeIndex = _position;
                            _parent._dataFlow[i].DoCompute(false, _updateOriginalValues, contextUser);
                        }
                        if (_parent._dataFlow[i].AreYou(column))
                            break;
                    }
                }


            }
            public void FinilizeCompute()
            {
                if (_position == _length)
                    return;
                using (var contextUser = _parent._contextRunner.CreateContextInstance())
                {
                    while (_position < _length)
                    {
                        var x = _position++;
                        _parent._maxRecomputeIndex = x;
                        _parent._dataFlow[x].DoCompute(false, _updateOriginalValues, contextUser);
                    }
                }
            }

            public bool ComputeExpression(Func<bool> condition, IdentifierProvider identifier)
            {
                if (_parent.InitEntireRowOnWhereExpression)
                {
                    FinilizeCompute();
                    return condition();
                }


                var p = _parent._valueWasQueriedFor;
                _parent._valueWasQueriedFor = new ContinueCompute(this, identifier);
                try
                {
                    return condition();
                }
                finally
                {
                    _parent._valueWasQueriedFor = p;
                }

            }
            class ContinueCompute : RecomputeListener
            {
                myRowInitializer _parent;
                IdentifierProvider _identifier;
                public ContinueCompute(myRowInitializer parent, IdentifierProvider identifier)
                {
                    _parent = parent;
                    _identifier = identifier;
                }

                public void Do(RecomputeItem @on)
                {
                    if (!@on.AreYouFrom(_identifier))
                    {
                        _parent.FinilizeCompute();
                    }
                }
                public void RelationRowFoundWasQueried()
                {
                    _parent.FinilizeCompute();
                }
            }

            public bool _wasStateSaved = false;

            public void ExctractRecomputeOnly()
            {
                _parent.DoExtractRecomputePathButDoNotDoCompute(false, true);
            }


        }



        DataProviderRow _lastInitializedRow;
        int _maxRecomputeIndex = int.MaxValue;
        public void Init(DataProviderRow row, bool updateOriginalValues, Action<RowInitializer> doInit)
        {
            _doExtractRecompute = false;
            //SuspendRecompute();
            _maxRecomputeIndex = -1;
            try
            {
                row.SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups();
                var rowInitializer = AutoCompute ? (RowInitializer)new myRowInitializer(this, updateOriginalValues) : RecomputeManager.dummyRowInitializer.Instance;


                doInit(rowInitializer);
                _lastInitializedRow = row;
            }
            finally
            {
                //          ResumeRecompute();
                _maxRecomputeIndex = int.MaxValue;
            }
            _rowWasChanged = false;
        }



        public void ResetBeginingOfRow()
        {

            foreach (var r in _dataFlow)
                r.SetOriginalValue(false, true);

        }

        internal Number DeltaOf(Func<Number> expression, ActivityStrategy activity, out Number current, out Number original)
        {
            current = activity.EvaluateCurrentValue(expression);
            original = activity.EvaluateOriginalValue(
                delegate
                {
                    var currentState = SaveCurrentState();
                    RestoreToOriginalValues();
                    Number result = expression();
                    currentState.Restore();
                    return result;
                });

            if (original == null)
                original = 0;
            if (current == null)
                current = 0;
            return current - original;

        }

        private void RestoreToOriginalValues()
        {
            for (int i = 0; i < _dataFlow.Count; i++)
            {
                _dataFlow[i].RestoreToStartOfRow();
            }
        }

        SavedStateClass _lastSavedStateForCapacity = new SavedStateClass();
        internal SavedState SaveCurrentState()
        {
            _lastSavedStateForCapacity = _lastSavedStateForCapacity.CreateWithSameCapacity();
            for (int i = 0; i < _dataFlow.Count; i++)
            {
                _dataFlow[i].AddStateTo(_lastSavedStateForCapacity);
            }

            return _lastSavedStateForCapacity;
        }
        internal SavedState SetOriginalValuesAndGetState()
        {
            _lastSavedStateForCapacity = _lastSavedStateForCapacity.CreateWithSameCapacity();
            for (int i = 0; i < _dataFlow.Count; i++)
            {
                _dataFlow[i].SetOriginalValue(false, true);
                _dataFlow[i].AddStateTo(_lastSavedStateForCapacity);
            }

            return _lastSavedStateForCapacity;
        }
        public void SetOriginalValues(bool useDefaultValues)
        {
            for (int index = 0; index < _dataFlow.Count; index++)
                _dataFlow[index].SetOriginalValue(useDefaultValues, true);
        }

        internal void AddCurrentStateWithControlExpressions(StateCollector stateCollector)
        {
            foreach (var item in _dataFlow)
                item.AddStateTo(stateCollector);
            foreach (var item in _controlsThatAreBoundToColumn)
                item.AddStateTo(stateCollector);
            foreach (var item in _controlExpressions)
                item.AddStateTo(stateCollector);
        }

        internal void UndoChangesInCurrentRow()
        {
            _rowWasChanged = false;
        }
        public RecomputeManager()
            : this(new NullContextRunner(), false, false)
        {

        }
        public void RunInContext(Action command)
        {
            _contextRunner.RunInContext(command);
        }

        public ContextInstance CreateContextInstance()
        {
            return _contextRunner.CreateContextInstance();
        }


        public bool LastInitializedRowIs(DataProviderRow row)
        {
            return _lastInitializedRow != null && DataProviderRowComparer.AreRowsSame(row, _lastInitializedRow);
        }
        bool _taskEnded = true;
        public void TaskEnded()
        {
            _taskEnded = true;
            _lastInitializedRow = null;
            _doExtractRecompute = false;
        }



        List<RecomputeItem> _controlsThatAreBoundToColumn = new List<RecomputeItem>();
        public void AddColumnControl(ColumnBase column, RecomputeItem item)
        {
            var added = false;
            foreach (var i in _dataFlow)
            {
                if (i.AreYou(column))
                {
                    if (i.Info.DependentControls == null)
                        i.Info.DependentControls = new List<RecomputeItem>();
                    i.Info.DependentControls.Add(item);
                    _controlsThatAreBoundToColumn.Add(item);
                    added = true;
                }
            }
            if (!added)
                AddControlExpression(item);
        }



        public void DoCompute()
        {
            new myRowInitializer(this, false).Compute(false);
        }

        public void RelationRowFoundWasQueried()
        {

            _valueWasQueriedFor.RelationRowFoundWasQueried();
        }

        public void DoWithoutMonitoringColumnQuery(Action what)
        {
            var x = _valueWasQueriedFor;
            _valueWasQueriedFor = new DummyAction();
            try { what(); }
            finally
            {
                _valueWasQueriedFor = x;
            }
        }
    }
    interface MonitoredCommand
    {
        void Do();
        void MonitoringEnded();
    }
    interface RecomputeListener
    {
        void Do(RecomputeItem on);
        void RelationRowFoundWasQueried();
    }
}
