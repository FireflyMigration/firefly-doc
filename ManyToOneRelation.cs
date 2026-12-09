using System;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;

namespace Firefly.Box
{
    /// <summary>
    /// Represents a many to one relation some times called a one to one relation.
    /// </summary>
    /// <remarks>
    /// If more than one row matches the criteria the first matching row will be used
    /// </remarks>
    /// <MYEXAMPLE code="FetchingRowsWithRelations"></MYEXAMPLE>
    /// <MYEXAMPLE code="RelationsTypes"></MYEXAMPLE>
    [DebuggerDisplay("{From.Caption}, {Type}")]
    public class Relation
    {
        Entity _entity;
        Sort _sort;
        DataView _myDataView = new DataView();
        RecomputeManager _recomputeManager;
        System.Collections.Generic.List<ColumnBase> _selectedColumns = new List<ColumnBase>();

        public Relation(Entity entity, FilterBase where, Sort orderBy)
            : this(entity, RelationType.Find, where, orderBy)
        {
        }
        public Relation(Entity entity, RelationType type, FilterBase where)
            : this(entity, type, where, null)
        {
        }
        public Relation(Entity entity, RelationType type, Sort orderBy)
            : this(entity, type, null, orderBy)
        {
        }
        public Relation(Entity entity, RelationType type)
            : this(entity, type, null, null)
        {
        }
        public Relation(Entity entity, FilterBase where)
            : this(entity, RelationType.Find, where, null)
        {
        }

        public Relation(Entity entity, Sort orderBy)
            : this(entity, RelationType.Find, null, orderBy)
        {
        }
        public Relation(Entity entity)
            : this(entity, RelationType.Find, null, null)
        {
        }
        [Obfuscation]
        [Doc.PropertyDocumentation]
        public Entity From { get { return _entity; } }
        /// <summary>
        /// Gets this <this/>'s type
        /// </summary>
        /// <MYEXAMPE code="RelationsTypes"></MYEXAMPE>
        [Obfuscation]
        public RelationType Type
        {
            get { return _type; }
        }
        /// <summary>
        /// Gets or sets the value determining order in which the rows are ordered
        /// </summary>
        /// 
        public Sort OrderBy { get { return _sort; } set { _sort = value; } }

        RelationType _type;
        public Relation(Entity entity, RelationType type, FilterBase where, Sort orderBy)
        {
            _type = type;
            _entity = entity;
            if (where != null)
                _filter.Add(where);
            switch (type)
            {
                case RelationType.Find:
                    _strategy = new Find(this);
                    break;
                case RelationType.Insert:
                    _strategy = new Create(this);
                    break;
                case RelationType.InsertIfNotFound:
                    _strategy = new InsertIfNotFound(this);
                    break;
                case RelationType.Join:
                    _strategy = new Join(this);
                    break;
                case RelationType.OuterJoin:
                    _strategy = new OuterJoin(this);
                    break;
                default:
                    throw new Error.DidNotAnticipateThis();
            }
            if (orderBy == null)
                _sort = new Sort();
            else
                _sort = orderBy;
            Load += delegate (bool foundRow) { _foundRow = foundRow; };
        }

        internal class RelationInFlow : RecomputeItem
        {
            RecomputeManager _recomputeMonitor;
            MonitoredDatabaseClient _monitor;
            Relation _parent;
            RelationRowLoadingHelper _onRowLoaded;
            public RelationInFlow(RecomputeManager recomputeMonitor,
                                  MonitoredDatabaseClient monitor,
                                  Relation parent, RelationRowLoadingHelper onRowLoaded)
            {
                _onRowLoaded = onRowLoaded;
                _monitor = monitor;
                _recomputeMonitor = recomputeMonitor;
                _parent = parent;
            }

            public void ExtractRecumputePathButDoNotDoCompute(bool inNoRowsState, ContextUser contextUser)
            {
                _parent._strategy.GetRowAndExtractRecomputePath(false, true, _recomputeMonitor, _monitor, _onRowLoaded, false, false, contextUser, this, inNoRowsState);
            }
            public void DoCompute(bool isNewRow, bool updateOriginalValues, ContextUser contextUser)
            {
                _parent._strategy.GetRowAndExtractRecomputePath(false, false, _recomputeMonitor, _monitor, _onRowLoaded, isNewRow, updateOriginalValues, contextUser, this, false);
            }

            public void ReComputeBecause(RecomputeItem itemChanged, ContextUser contextUser)
            {
                {
                    _parent._strategy.GetRowAndExtractRecomputePath(true, false, _recomputeMonitor, _monitor, _onRowLoaded, false, true, contextUser, this, false);
                }
            }

            public void SetOriginalValue(bool useDefaultValue, bool startOfRow)
            {
                if (startOfRow)
                    _parent._strategy.SetStartOfRow();
            }
            public void RestoreToStartOfRow()
            {

            }

            public bool AreYou(ColumnBase column)
            {
                return false;
            }

            public void ReevaulateControlExpressions(ContextUser contextUser)
            {

            }

            public ReomputeItemChangedChecker GetState()
            {
                return new DummyReomputeItemChangedChecker();
            }

            public RecomputeInfo Info { get; set; }
            public void AddToQueryRecomputePathArray(Action<ColumnBase> add)
            {

            }

            public bool AreYouFrom(IdentifierProvider identifier)
            {
                return false;
            }

            public void ComputeControlExpressionsForNonCurrentRow(ContextUser contextUser)
            {
            }

            public void AddStateTo(StateCollector stateCollector)
            {
                _parent._strategy.AddStateTo(stateCollector);
            }

            public ColumnBase[] GetRecomputePath()
            {
                return _recomputeMonitor.GetRecomputePathFor(this);
            }

            public void RecomputeAfterValueChangedEvents(ContextInstance ctx)
            {
            }
        }

        FilterCollection _filter = new FilterCollection();

        /// <summary>
        /// The <ReturnType/> according to which rows will be loaded in this <Type/>
        /// </summary>

        public FilterCollection Where
        {
            get { return _filter; }
        }


        LookupStrategy _strategy;

        internal void UpdateDatabaseAcordingToValues(bool suppressCreationOfRowsByRelations)
        {
            _strategy.UpdateDatabaseAcordingToValues(suppressCreationOfRowsByRelations);
        }
        internal void DoOnSavingRowAccordingToValues()
        {
            _strategy.DoOnSavingRowAccordingToValues();
        }

        Action _selectAllColumns = delegate { };

        internal void Init(Action<Entity> registerEntity, Action<IEnumerable<ColumnBase>> selectFieldsWhenYouNeedIt)
        {
            registerEntity(_entity);
            _selectAllColumns = delegate ()
            {
                selectFieldsWhenYouNeedIt(_entity.Columns);
            };
        }

        internal void SendMandatoryColumnsTo(Action<ColumnBase> to)
        {
            _entity.SendMandatoryColumnsTo(to);
        }

        List<ColumnFromRelationInDataView> _columnsInRelation = new List<ColumnFromRelationInDataView>();
        class ColumnFromRelationInDataView : RecomputeItem
        {
            ColumnInDataView _source;

            public ColumnFromRelationInDataView(ColumnInDataView source)
            {
                _source = source;
                _source.SetIdentifier(this);
            }

            public void AddStateTo(StateCollector stateCollector)
            {
                _source.AddStateTo(stateCollector);
            }

            public void DoCompute(bool isNewRow, bool updateOriginalValues, ContextUser contextUser)
            {

            }

            public void ExtractRecumputePathButDoNotDoCompute(bool inNoRowsState, ContextUser contextUser)
            {

            }

            public void ReComputeBecause(RecomputeItem itemChanged, ContextUser contextUser)
            {
                _source.ReComputeBecause(itemChanged, contextUser);
            }

            public void SetOriginalValue(bool useDefaultValue, bool startOfRow)
            {
                _source.SetOriginalValue(useDefaultValue, startOfRow);
            }
            public void RestoreToStartOfRow()
            {
                _source.RestoreToStartOfRow();
            }

            public bool AreYou(ColumnBase column)
            {
                return _source.AreYou(column);
            }

            public void ReevaulateControlExpressions(ContextUser contextUser)
            {

            }

            public ReomputeItemChangedChecker GetState()
            {
                return _source.GetState();
            }

            public RecomputeInfo Info { get; set; }
            public void AddToQueryRecomputePathArray(Action<ColumnBase> add)
            {
                _source.AddToQueryRecomputePathArray(add);
            }

            public bool AreYouFrom(IdentifierProvider identifier)
            {
                return _source.AreYouFrom(identifier);
            }

            public void ComputeControlExpressionsForNonCurrentRow(ContextUser contextUser)
            {
            }


            public void CollectRecomputeChangeInRelation(Action<RecomputeChangeInRelation> add)
            {
                _source.CollectRecomputeChangeInRelation(add, this);
            }

            public void RecomputeAfterValueChangedEvents(ContextInstance ctx)
            {
            }
        }
        List<ColumnBase> _allColumns = new List<ColumnBase>();
        internal void SelectIfYouCan(ColumnBase p, Action success)
        {

            ChainOfResponsability c = new ChainOfResponsability();
            Action onSuccess =
                delegate
                {
                    c.Done();
                    success();
                    _allColumns.Add(p);
                    ColumnInDataView item = new ColumnInDataView(_recomputeManager, p);
                    _myDataView.Add(item);
                    var itemInRelation = new ColumnFromRelationInDataView(item);
                    _columnsInRelation.Add(itemInRelation);
                    _recomputeManager.AddItemToRecomputeFlow(itemInRelation, delegate { });
                };
            c.Do(delegate
            {
                ((SelectionVerifier)_entity).SelectIfYouCan(p,
                                                            delegate (ColumnBase column)
                                                            {
                                                                _selectedColumns.Add(column);
                                                                onSuccess();
                                                            });
            });
            c.Do(delegate ()
            {
                if (_associatedLocalColumns.Contains(p))
                {
                    onSuccess();
                }
            });

        }
        [Doc.AddAllColumnsForRelation]
        public void AddAllColumns()
        {
            _selectAllColumns();
        }
        #region LookupStrategy
        abstract class LookupStrategy
        {
            bool _currentRowIsNew = false, _startOfRowRowIsNew;
            protected WizardOfOz.Witch.DataAccess.DataProviderRow _currentRow, _startOfRowRow;
            protected Relation _parent;
            public LookupStrategy(Relation parent)
            {
                _parent = parent;
            }

            bool CalculateCondition()
            {
                return _parent._lastCondition = _parent._condition();
            }
            protected LookupQuery _myQuery;

            bool _inRecompuet = false;

            public void GetRowAndExtractRecomputePath(bool isRecompute, bool justExtractRecomputePath, RecomputeManager recomputeMonitor, MonitoredDatabaseClient monitor, RelationRowLoadingHelper onRowLoaded, bool isNewRow, bool updateOriginalValues, ContextUser contextUser, RecomputeItem identifier, bool isNoRowState)
            {
                if (_inRecompuet)
                    return;
                _inRecompuet = true;
                try
                {
                    if (_myQuery == null)
                    {
                        Sort s = _parent._sort;
                        _myQuery = _parent._entity.CreateLookupQuery(_parent._selectedColumns, s, monitor, _parent._associatedLocalColumns.Count > 0);
                    }
                    if (_currentRow != null)
                    {
                        onRowLoaded.OnRowUnLoaded(_currentRow);
                        _currentRow = null;
                    }
                    recomputeMonitor.DoWhileMonitoringColumnQuery(new GetRowsMonitoredAction(contextUser, justExtractRecomputePath, isRecompute, isNewRow, updateOriginalValues, this, onRowLoaded, isNoRowState), contextUser, identifier);
                }
                finally
                {
                    _inRecompuet = false;
                }
            }
            List<RecomputeChangeInRelation> _valueChangeActions;
            class GetRowsMonitoredAction : MonitoredCommand
            {
                ContextUser _contextUser;
                bool _justExtractRecomputePath;
                bool _isRecompute;
                bool _isNewRow;
                bool _updateOriginalValues;
                LookupStrategy _parent;
                RelationRowLoadingHelper _onRowLoaded;
                bool _inNoRowsState;
                public GetRowsMonitoredAction(ContextUser contextUser, bool justExtractRecomputePath, bool isRecompute, bool isNewRow, bool updateOriginalValues, LookupStrategy parent, RelationRowLoadingHelper onRowLoaded, bool inNoRowsState)
                {
                    _contextUser = contextUser;
                    _justExtractRecomputePath = justExtractRecomputePath;
                    _isRecompute = isRecompute;
                    _isNewRow = isNewRow;
                    _updateOriginalValues = updateOriginalValues;
                    _parent = parent;
                    _onRowLoaded = onRowLoaded;
                    _inNoRowsState = inNoRowsState;
                }

                public void Do()
                {
                    _contextUser.NeedContext();
                    if (_parent._valueChangeActions == null)
                    {
                        _parent._valueChangeActions = new List<RecomputeChangeInRelation>();
                        foreach (var c in _parent._parent._columnsInRelation)
                        {
                            c.CollectRecomputeChangeInRelation(_parent._valueChangeActions.Add);

                        }
                    }
                    foreach (var r in _parent._valueChangeActions)
                    {
                        r.FixOriginalValue(_isRecompute);
                    }

                    if (_justExtractRecomputePath)
                    {
                        if (_parent._parent._condition())
                            try
                            {
                                _parent._parent._filter.CreateFixedFilterUberFilter(_parent._parent._entity, _parent._parent._strategy.SupportWildCardFilter, _parent._myQuery);
                            }
                            catch { }
                    }
                    else if (_parent.CalculateCondition())
                    {
                        _parent._currentRow = _parent.GetRowFromProvider(_isRecompute, _isNewRow, _updateOriginalValues, _parent._parent._filter.CreateFixedFilterUberFilter(_parent._parent._entity, _parent._parent._strategy.SupportWildCardFilter, _parent._myQuery), _onRowLoaded, _contextUser);
                    }
                    else
                        try { _parent._parent._filter.CreateFixedFilterUberFilter(_parent._parent._entity, _parent._parent._strategy.SupportWildCardFilter, _parent._myQuery); }
                        catch { }

                    _parent._currentRowIsNew = _parent._currentRow == null;
                    if (_parent._currentRowIsNew)
                    {
                        _parent._currentRow = _parent._myQuery.CreateTemporaryNewRow();
                        _parent._parent._recomputeManager.SuspendRecompute();
                        try
                        {
                            _parent._currentRow.SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups();
                            if (_justExtractRecomputePath)
                                _parent._parent._myDataView.ExtractRecomputePathButDoNotRecompute(_contextUser, _inNoRowsState);
                            else
                                _parent._parent._myDataView.DoCompute(!_justExtractRecomputePath, _updateOriginalValues, _contextUser, _isRecompute);
                        }
                        finally
                        {
                            _parent._parent._recomputeManager.ResumeRecompute();
                        }


                    }
                }

                public void MonitoringEnded()
                {
                    if (_justExtractRecomputePath) return;
                    if (_parent._parent.Load != null)
                    {
                        if (!_isRecompute)
                            _parent._parent._recomputeManager.SuspendRecompute();
                        try
                        {

                            _parent._parent.Load(!_parent._currentRowIsNew);
                        }
                        finally
                        {
                            if (!_isRecompute)
                                _parent._parent._recomputeManager.ResumeRecompute();
                        }
                    }
                    foreach (var valueChangeAction in _parent._valueChangeActions)
                        valueChangeAction.Fire(_parent._parent._recomputeManager, _isRecompute);
                }
            }

            protected virtual bool SupportWildCardFilter
            {
                get { return false; }

            }

            class dummyRow : DataProviderRow
            {
                public void SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups()
                {

                }

                public void UpdateDatabaseAcordingToValues()
                {
                }

                public void Delete()
                {
                }
                public void DoUpdateOrInsertOnSavingRow()
                {

                }

                public void DoDeleteOnSavingRow()
                {

                }

                public void Lock(Action callIfRowDoesNotExist, bool checkForChanges)
                {
                }

                public bool IsNewRow()
                {
                    return true;
                }

                public void ReloadRowData(Action callIfRowDoesNotExist)
                {
                }

                public void ReloadRowDataAndIgnoreExceptions()
                {
                }

                public bool IsEqualTo(DataProviderRow b)
                {
                    return false;
                }

                public void Unlock()
                {
                }

                public void LockAndIgnoreExceptions()
                {
                }

                public bool HasJoins()
                {
                    return false;
                }

                public DataRowFilter GetFilterChecker()
                {
                    return DummyDataRowFitler.Instance;
                }

                public void AddEqualToColumn(ColumnBase parentIdColumn, ColumnBase columnToTakeTheValueFrom, FilterCollection fc)
                {

                }
            }
            protected virtual DataProviderRow GetRowFromProvider(bool isRecompute, bool isNewRow, bool updateOriginalValues, UberFilter filter, RelationRowLoadingHelper onRowLoaded, ContextUser contextUser)
            {
                DataProviderRow result = null;
                _parent._recomputeManager.SuspendRecompute();
                try
                {
                    bool doLock = false;
                    if (onRowLoaded.LockAllRows(true))
                        _parent._entity.Lock(() => doLock = true);
                    _myQuery.DoOnRows(filter, delegate (QueryResult data)
                    {
                        while (data.MoveNext())
                        {

                            data.Current.SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups();
                            _parent._myDataView.DoCompute(false, updateOriginalValues, contextUser, isRecompute);
                            if (!filter.IsTrue())
                                continue;
                            result = data.Current;
                            return;
                        }
                    }, SupportWildCardFilter, doLock);
                    if (result != null)
                    {
                        onRowLoaded.OnRowLoaded(_parent, result, () =>
                        {
                        });

                    }
                    else
                    {
                        onRowLoaded.OnRowLoaded(_parent, new dummyRow(), () => { });
                    }
                }
                finally
                {
                    _parent._recomputeManager.ResumeRecompute();
                }

                return result;
            }

            internal void AddJoinsToQuery(Query q)
            {
                if (_parent._fixedEnabled)
                {
                    ProtectedAddJoinsToQuery(q);
                }
            }
            protected virtual void ProtectedAddJoinsToQuery(Query q)
            {
            }
            public bool CurrentRowMatchesConditions()
            {
                if (!_parent._lastCondition || !_parent._fixedEnabled) return true;
                return ProtectedCurrentRowMatchesConditions();
            }

            protected virtual bool ProtectedCurrentRowMatchesConditions()
            {
                return true;
            }

            internal void UpdateDatabaseAcordingToValues(bool suppressCreationOfRowsByRelations)
            {
                if (!_parent._lastCondition || !_parent._fixedEnabled) return;
                if (_currentRowIsNew && suppressCreationOfRowsByRelations)
                    return;
                ProtectedUpdateDatabaseAcordingToValues(_currentRowIsNew);
            }
            internal void DoOnSavingRowAccordingToValues()
            {
                if (!_parent._lastCondition || !_parent._fixedEnabled) return;
                ProtectedDoOnSavingRowAccordingToValues(_currentRowIsNew);
            }

            protected virtual void ProtectedUpdateDatabaseAcordingToValues(bool currentRowIsNew)
            {
                if (!currentRowIsNew)
                    UpdateRowToDatabase();
            }
            protected virtual void ProtectedDoOnSavingRowAccordingToValues(bool currentRowIsNew)
            {
                if (!currentRowIsNew)
                    CallOnSavingRow();
            }
            protected void CallOnSavingRow()
            {
                _currentRow.DoUpdateOrInsertOnSavingRow();
            }
            protected void UpdateRowToDatabase()
            {
                _currentRow.UpdateDatabaseAcordingToValues();
                if (_updateStartOfRowRow != null && !_startOfRowRowIsNew && !_startOfRowRow.IsEqualTo(_currentRow))
                {
                    var st = new SavedStateClass();
                    AddStateTo(st);
                    try
                    {
                        _startOfRowRow.SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups();
                        _updateStartOfRowRow.ForEach(x => x());
                        _startOfRowRow.UpdateDatabaseAcordingToValues();
                        _updateStartOfRowRow = null;
                    }
                    finally
                    {
                        st.Restore();
                    }
                }
            }


            public void DisposeTaskResources()
            {
                _myQuery = null;//consider removing - one test fails without this line
            }

            public virtual void AddStateTo(StateCollector collector)
            {
                collector.Add(new myLookupState(this));

            }
            class myLookupState : SavedState
            {
                DataProviderRow _row;
                bool _currentRowIsNew;
                LookupStrategy _parent;
                bool _foundRow;
                bool _condition;

                public myLookupState(LookupStrategy parent)
                {
                    _parent = parent;
                    _row = _parent._currentRow;
                    _currentRowIsNew = _parent._currentRowIsNew;
                    _foundRow = _parent._parent._foundRow;
                    _condition = _parent._parent._lastCondition;



                }

                public void RestoreWithoutLocalColumns()
                {
                    Restore();
                }
                public void Restore()
                {
                    _parent._currentRow = _row;
                    _parent._currentRowIsNew = _currentRowIsNew;
                    _parent._parent._foundRow = _foundRow;
                    _parent._parent._lastCondition = _condition;
                }
            }



            public virtual bool GetShouldInsert(bool found)
            {
                return false;
            }

            internal void SetStartOfRow()
            {
                _startOfRowRow = _currentRow;
                _startOfRowRowIsNew = _currentRowIsNew;
                _updateStartOfRowRow = null;
            }
            List<Action> _updateStartOfRowRow = null;

            internal void AddDeltaOf(Action<Number> addValue, Number startValue, Number currentValue, Number delta)
            {
                if (_startOfRowRowIsNew && _parent.Enabled)
                {
                    addValue(currentValue);
                    return;
                }

                if (_startOfRowRow == null || _startOfRowRow.IsEqualTo(_currentRow))
                {
                    addValue(delta);
                    return;
                }
                else
                {
                    if (_updateStartOfRowRow == null)
                        _updateStartOfRowRow = new List<Action>();
                    _updateStartOfRowRow.Add(() => addValue(-startValue));
                    addValue(currentValue);
                }
            }
        }



        internal void AddDeltaOf(Action<Number> column, Number startValue, Number currentValue, Number delta)
        {
            _strategy.AddDeltaOf(column, startValue, currentValue, delta);
        }

        class Find : LookupStrategy
        {
            public Find(Relation parent)
                : base(parent)
            {
            }
        }
        class Create : LookupStrategy
        {
            public Create(Relation parent)
                : base(parent)
            {
            }
            protected override DataProviderRow GetRowFromProvider(bool isRecompute, bool isNewRow, bool updateOriginalValues, UberFilter filter, RelationRowLoadingHelper onRowLoaded, ContextUser contextUser)
            {
                return null;
            }
            protected override void ProtectedUpdateDatabaseAcordingToValues(bool currentRowIsNew)
            {
                UpdateRowToDatabase();
            }
            protected override void ProtectedDoOnSavingRowAccordingToValues(bool currentRowIsNew)
            {
                CallOnSavingRow();
            }
            public override bool GetShouldInsert(bool found)
            {
                return true;
            }

        }
        class InsertIfNotFound : LookupStrategy
        {
            public InsertIfNotFound(Relation parent)
                : base(parent)
            {
            }
            protected override void ProtectedUpdateDatabaseAcordingToValues(bool currentRowIsNew)
            {
                UpdateRowToDatabase();
            }
            protected override void ProtectedDoOnSavingRowAccordingToValues(bool currentRowIsNew)
            {
                CallOnSavingRow();
            }

            public override bool GetShouldInsert(bool found)
            {
                return !found;
            }
        }
        class Join : OuterJoin
        {
            public Join(Relation parent)
                : base(parent)
            {
            }


            protected override void ProtectedAddJoinsToQuery(Query q)
            {

                _wasInitialized = true;
                _parent._entity.AddJoinTo(delegate (Entity sqlTable)
                {

                    q.AddJoin(sqlTable, _parent._selectedColumns, _parent._filter.CloneWithPreFilter(_parent.From), _myLookupInAQuery);
                });

            }

            protected override bool ProtectedCurrentRowMatchesConditions()
            {
                if (_wasInitialized)
                {
                    if (_myLookupInAQuery.CurrentRow == null)
                        return true;
                    if (_myLookupInAQuery.CurrentRow.IsNewRow())
                        return false;
                    return true;
                }
                return true;
            }

        }
        class OuterJoin : LookupStrategy
        {
            protected bool _wasInitialized = false;

            public OuterJoin(Relation parent)
                : base(parent)
            {
            }
            protected override bool SupportWildCardFilter
            {
                get
                {
                    return true;
                }
            }
            protected override void ProtectedAddJoinsToQuery(Query q)
            {
                _wasInitialized = true;
                _parent._entity.AddJoinTo(
                    delegate (Entity sqlTable)
                    {

                        q.AddLeftOuterJoin(sqlTable, _parent._selectedColumns, _parent._filter.CloneWithPreFilter(_parent.From), _myLookupInAQuery);
                    });

            }
            protected override DataProviderRow GetRowFromProvider(bool isRecompute, bool isNewRow, bool updateOriginalValues, UberFilter filter, RelationRowLoadingHelper onRowLoaded, ContextUser contextUser)
            {
                if (!_wasInitialized)
                    return null;
                if (isRecompute || isNewRow)
                    return base.GetRowFromProvider(isRecompute, isNewRow, updateOriginalValues, filter, onRowLoaded, contextUser);
                filter.IsTrue();
                _parent._myDataView.DoCompute(false, updateOriginalValues, contextUser, isRecompute);
                return _myLookupInAQuery.CurrentRow;
            }
            protected override void ProtectedUpdateDatabaseAcordingToValues(bool currentRowIsNew)
            {
                //if (!currentRowIsNew)
                _myLookupInAQuery.NotifyRowChange(_currentRow);
                base.ProtectedUpdateDatabaseAcordingToValues(currentRowIsNew);
            }
            public override void AddStateTo(StateCollector collector)
            {
                _myLookupInAQuery.AddStateTo(collector);
                base.AddStateTo(collector);
            }
            protected myLookupInAQuery _myLookupInAQuery = new myLookupInAQuery();
            protected class myLookupInAQuery : WizardOfOz.Witch.DataAccess.LookupInAQuery
            {
                public DataProviderRow CurrentRow;
                RowWasUpdatedToDBDelegate _callWhenRowIsUpdatedToDB;
                public void SetCurrentRow(DataProviderRow row, RowWasUpdatedToDBDelegate callWhenRowIsUpdatedToDB)
                {
                    CurrentRow = row;
                    _callWhenRowIsUpdatedToDB = callWhenRowIsUpdatedToDB;
                }
                public void NotifyRowChange(DataProviderRow row)
                {
                    if (_callWhenRowIsUpdatedToDB != null)
                        _callWhenRowIsUpdatedToDB(row);
                }

                public void AddStateTo(StateCollector collector)
                {
                    collector.Add(new myState(this));
                }
                class myState : SavedState
                {
                    myLookupInAQuery _parent;
                    public DataProviderRow CurrentRow;
                    RowWasUpdatedToDBDelegate _callWhenRowIsUpdatedToDB;

                    public myState(myLookupInAQuery parent)
                    {
                        _parent = parent;
                        CurrentRow = _parent.CurrentRow;
                        _callWhenRowIsUpdatedToDB = _parent._callWhenRowIsUpdatedToDB;
                    }

                    public void Restore()
                    {
                        _parent.CurrentRow = CurrentRow;
                        _parent._callWhenRowIsUpdatedToDB = _callWhenRowIsUpdatedToDB;
                    }

                    public void RestoreWithoutLocalColumns()
                    {
                        Restore();
                    }
                }
            }
        }

        #endregion
        Func<bool> _condition = Bool.Yes;
        bool _lastCondition = true;
        /// <summary>
        /// Determines if this <Type/> is enabled. 
        /// </summary>
        /// <remarks>
        /// If it is not enabled, rows will not be loaded, and will not be saved to the database.
        /// </remarks>
        public bool Enabled
        {
            set
            {
                _condition = Bool.From(value);
                _fixedEnabled = value;
                _lastCondition = value;
            }
            get
            {
                return _lastCondition;
            }
        }

        bool _fixedEnabled = true;
        [Doc.ExpressionOfProperty(false)]
        public void BindEnabled(Func<bool> condition)
        {
            _condition = condition;
        }

        /// <summary>
        /// Returns true if this relation points to an existing row
        /// </summary>
        public bool RowFound
        {
            get
            {
                if (_recomputeManager != null)
                    _recomputeManager.RelationRowFoundWasQueried();
                return _foundRow;
            }
        }
        /// <summary>
        /// Occurs whenever a row is loaded to this <Type/>
        /// </summary>
        public event RelationLoadHandler Load;
        bool _foundRow = false;

        /// <summary>
        /// Determines a column that will be set whenever the <Type/> is loaded or reloaded.
        /// </summary>
        /// <remarks>
        /// The column will be set with true if a row was found, otherwise it'll be set with false.
        /// </remarks>
        /// <param name="loadListener">The column that will be set whenever the <Type/> is loaded or reloaded</param>
        public void NotifyRowWasFoundTo(BoolColumn loadListener)
        {
            Load += foundRow => EvilSetValue<Bool>(loadListener, foundRow);
        }
        void EvilSetValue<T>(TypedColumnBase<T> column, T value)
        {
            if (RecomputeOnNotifyRowWasFoundToParentColumn)
            {
                var x = column.OnChangeMarkRowAsChanged;
                try
                {
                    column.OnChangeMarkRowAsChanged = false;
                    column.Value = value;
                }
                finally
                {
                    column.OnChangeMarkRowAsChanged = x;
                }
            }
            else
            {
                bool done = false;
                _callMeIfColumnBelongsToCurrentTask(column,
                                                    delegate
                                                    {
                                                        done = true;
                                                        var x = column.OnChangeMarkRowAsChanged;
                                                        column.OnChangeMarkRowAsChanged = false;
                                                        try
                                                        {
                                                            column.Value = value;
                                                        }
                                                        finally
                                                        {
                                                            column.OnChangeMarkRowAsChanged = x;
                                                        }
                                                    });
                if (!done)
                    column.EVILSetValueWithoutRecomputeOrNothing(value);
            }
        }
        public static bool RecomputeOnNotifyRowWasFoundToParentColumn { get; set; }

        /// <summary>
        /// Determines a column that will be set whenever the <Type/> is loaded or reloaded.
        /// </summary>
        /// <remarks>The column will be set with 0 if a row was found, otherwise it'll be set with 1.</remarks>
        /// <param name="loadListener">The column that will be set whenever the <Type/> is loaded or reloaded</param>
        public void NotifyRowWasFoundTo(NumberColumn loadListener)
        {
            Load += foundRow => EvilSetValue<Number>(loadListener, foundRow ? 0 : 1);
        }

        internal bool CurrentRowMatchesConditions()
        {
            return _strategy.CurrentRowMatchesConditions();
        }

        internal void AddYourSelfTo(Query query)
        {
            _strategy.AddJoinsToQuery(query);
        }

        internal void DisposeTaskResources()
        {
            _strategy.DisposeTaskResources();
        }

        List<ColumnBase> _associatedLocalColumns = new List<ColumnBase>();
        /// <summary>
        /// Allows for columns that are not associated with the <Type/>'s <see cref="From"/> to be included in the <Type/> reevaluation.
        /// </summary>
        /// <remarks>
        /// Columns that are associated with a relation can be used in it's filter, as the are evaluated with it.
        /// </remarks>
        /// <param name="columns">The columns to be associated</param>
        public void Associate(params ColumnBase[] columns)
        {
            foreach (ColumnBase columnBase in columns)
            {
                if (columnBase.IsEntityBasedColumn())
                    throw new Exception("Can't associate an Entity bound Column. This column is bound to " +
                                        columnBase.Entity.ToString());
                if (_allColumns.Contains(columnBase))
                    throw new Exception("You cann't associate a column after it was selected");
                _associatedLocalColumns.Add(columnBase);
            }
        }
        internal void SendLookupVerifierTo(Action<Action> me)
        {
            me(delegate { });
        }

        Action<ColumnBase, Action> _callMeIfColumnBelongsToCurrentTask = delegate { };
        internal bool ShouldInsert
        {
            get
            {
                return _strategy.GetShouldInsert(RowFound) && _lastCondition;
            }
        }

        public ColumnBase[] __RecomputePath
        {
            get
            {
                if (_myRecomputeItem == null)
                    return new ColumnBase[0];
                return _myRecomputeItem.GetRecomputePath();
            }
        }

        RelationInFlow _myRecomputeItem;
        internal void AddToRecomputeFlow(MonitoredDatabaseClient monitor, Action<RecomputeItem> addToRecomputeFlow, RecomputeManager recomputeManager, RelationRowLoadingHelper onRowLoaded, Action<ColumnBase, Action> callMeIfColumnBelongsToCurrentTask)
        {
            _callMeIfColumnBelongsToCurrentTask = callMeIfColumnBelongsToCurrentTask;
            _recomputeManager = recomputeManager;
            addToRecomputeFlow(_myRecomputeItem = new RelationInFlow(recomputeManager, monitor, this, onRowLoaded));
        }
        internal void SelectAllColumns(Action<ColumnBase> select)
        {
            _entity.SelectAllColumns(select);
        }


        public void SetOriginalValuesForColumns()
        {
            foreach (var c in _columnsInRelation)
            {
                c.SetOriginalValue(false, false);
            }
        }
    }
}

namespace Firefly.Box.Data
{
    delegate void OnRowLoadedDelegate(object context, DataProviderRow row, Action resetDataToColumns);
}