using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.Engine;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Types;
using System.Reflection;

namespace Firefly.Box.Advanced
{
    /// <summary>
    /// Represents the relations used by a certain task.
    /// </summary>
    /// <remarks>For a detailed explanation of using relations, see <see cref="UIController"/>.<see cref="UIController.Relations"/> and <see cref="BusinessProcess"/>.<see cref="BusinessProcess.Relations"/> </remarks>
    /// <MYEXAMPLE code="RelationsTypes"></MYEXAMPLE>
    [DebuggerDisplay("Count = {Count}")]
    [DebuggerTypeProxy(typeof(myDebugProxy))]
    public class RelationCollection : IEnumerable<Relation>
    {
        class myDebugProxy
        {
            RelationCollection _parent;

            public myDebugProxy(RelationCollection parent)
            {
                _parent = parent;
            }
            [DebuggerBrowsable(DebuggerBrowsableState.RootHidden)]
            [Obfuscation]
            public Relation[] Items { get { return _parent._provideLookups(); } }
        }

        public int Count
        {
            get
            {
                return _provideLookups().Length;
            }
        }
        public Relation this[int i]
        {
            get { return _provideLookups()[i]; }
        }

        public Relation this[Entity entity]
        {
            get
            {
                var x = _provideLookups();
                for (int i = x.Length - 1; i >= 0; i--)
                {
                    if (x[i].From == entity)
                        return x[i];
                }
                throw new KeyNotFoundException();
            }
        }


        Action<Relation> _addLookup;
        Action<Entity> _addToEntities;
        Action<ColumnBase> _addColumn;
        Func<Relation[]> _provideLookups;

        internal RelationCollection(Action<Relation> addLookup, Action<Entity> addToEntities, Action<ColumnBase> addColumn, Func<Relation[]> provideLookups)
        {
            _addLookup = addLookup;
            _addToEntities = addToEntities;
            _addColumn = addColumn;
            _provideLookups = provideLookups;
        }

        /// <summary>
        /// Adds a relation to the collection
        /// </summary>
        /// <param name="relation">The relation to be added</param>
        public void Add(Relation relation)
        {
            relation.Init(_addToEntities,
                          delegate (IEnumerable<ColumnBase> obj)
                          {
                              foreach (ColumnBase column in obj)
                              {
                                  _addColumn(column);
                              }
                          });
            _addLookup(relation);

        }
        Relation InternalAdd(Relation relation)
        {
            Add(relation);
            return relation;
        }
        [RelationsCollectionAddDocumentation]
        public Relation Add(Entity entity, RelationType type, FilterBase where, Sort orderBy)
        {
            return InternalAdd(new Relation(entity, type, where, orderBy));
        }

        public Relation Add(Entity entity, FilterBase where, Sort orderBy)
        {
            return InternalAdd(new Relation(entity, where, orderBy));
        }

        public Relation Add(Entity entity, RelationType type, FilterBase where)
        {
            return InternalAdd(new Relation(entity, type, where));
        }

        public Relation Add(Entity entity, RelationType type, Sort orderBy)
        {
            return InternalAdd(new Relation(entity, type, orderBy));
        }

        public Relation Add(Entity entity, RelationType type)
        {
            return InternalAdd(new Relation(entity, type));
        }

        public Relation Add(Entity entity, FilterBase where)
        {
            return InternalAdd(new Relation(entity, where));
        }

        public Relation Add(Entity entity, Sort orderBy)
        {
            return InternalAdd(new Relation(entity, orderBy));
        }

        public Relation Add(Entity entity)
        {
            return InternalAdd(new Relation(entity));
        }


        public IEnumerator<Relation> GetEnumerator()
        {
            var result = new List<Relation>(_provideLookups());
            return result.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}

namespace WizardOfOz.Witch.Engine
{
    interface RelationRowLoadingHelper
    {
        void OnRowLoaded(object context, DataProviderRow row, Action resetDataToColumns);
        bool LockAllRows(bool isForRelation);
        void OnRowUnLoaded(DataProviderRow currentRow);
    }
    class DummyRelationRowLoadingHelper : RelationRowLoadingHelper
    {
        public static DummyRelationRowLoadingHelper Instance = new DummyRelationRowLoadingHelper();
        public void OnRowLoaded(object context, DataProviderRow row, Action resetDataToColumns)
        {

        }
        public void OnRowUnLoaded(DataProviderRow row) { 
        
        }

        public bool LockAllRows(bool isForRelation)
        {
            return false;
        }
    }
    class DataAndUserFlow
    {
        List<ColumnBase> _localColumns = new List<ColumnBase>();
        ColumnCollection _columns;

        Sort _orderBy = Empty;
        static Sort Empty = new Sort();
        List<ColumnBase> _selectedColumnBases = new List<ColumnBase>();
        RecomputeManager _recomputeManager;

        EntityCollection _entities;
        List<TransactionProvider> _transactionProviders = new List<TransactionProvider>();


        public EntityCollection Entities
        {
            get { return _entities; }
        }



        public Sort TableKey
        {
            set { _orderBy = value; }
        }

        FilterCollection _filterCollector = new FilterCollection(), _nonFixedNonDbFilterCollector = new FilterCollection();
        FilterCondition __filter, __fixedNonDbFilterCollector;
        FilterCondition _filter
        {
            get
            {
                if (__filter == null)
                {
                    __fixedNonDbFilterCollector = _nonFixedNonDbFilterCollector.CreateFixedFilter(_from, true);
                    __filter = _filterCollector.CreateFixedFilter(_from, true);
                }
                return __filter;
            }
        }
        FilterCondition _nonDbFilterCollector
        {
            get
            {
                if (__fixedNonDbFilterCollector == null)
                    __fixedNonDbFilterCollector = _nonFixedNonDbFilterCollector.CreateFixedFilter(_from, true);
                return __fixedNonDbFilterCollector;

            }
        }
        public FilterCollection Filter
        {
            get { return _filterCollector; }
        }
        public FilterCollection NonDbFilter
        {
            get { return _nonFixedNonDbFilterCollector; }
        }

        MonitoredDatabaseClient _monitor;

        Action<ColumnBase> _selectListener;
        RelationRowLoadingHelper _onRowLoaded = new DummyRelationRowLoadingHelper();
        public void SetRowLoadedListener(RelationRowLoadingHelper onRowLoaded)
        {
            _onRowLoaded = onRowLoaded;
        }
        class myDelegateToRelationRowLoadingHelper : RelationRowLoadingHelper
        {
            DataAndUserFlow _parent;

            public myDelegateToRelationRowLoadingHelper(DataAndUserFlow parent)
            {
                _parent = parent;
            }

            public void OnRowLoaded(object context, DataProviderRow row, Action resetDataToColumns)
            {
                _parent._onRowLoaded.OnRowLoaded(context, row,
                    resetDataToColumns);
            }

            public bool LockAllRows(bool isForRelation)
            {
                return _parent._onRowLoaded.LockAllRows(isForRelation);
            }

            public void OnRowUnLoaded(DataProviderRow currentRow)
            {
                _parent._onRowLoaded.OnRowUnLoaded(currentRow);
            }
        }

        Func<IRowsSource, IRowsSource> _wrapRowsSource;
        Action<Action> _prepareQuery;
        RowsProgressHandler _sorting;
        internal DataAndUserFlow(RecomputeManager recomputeManager, MonitoredDatabaseClient monitor, Action<ColumnBase> selectListener,
            Func<IRowsSource, IRowsSource> wrapRowsSource, Action<Action> prepareQuery, RowsProgressHandler sorting)
        {
            _sorting = sorting;
            var myWrapper = new myDelegateToRelationRowLoadingHelper(this);
            _selectListener = selectListener;
            _recomputeManager = recomputeManager;
            _wrapRowsSource = wrapRowsSource;
            _prepareQuery = prepareQuery;
            _entities = new EntityCollection(a => _transactionProviders.Add(a));
            _columns = new ColumnCollection(delegate (ColumnBase column)
                                           {
                                               column.YouAreSelectedInATask();

                                               ChainOfResponsability c = new ChainOfResponsability();
                                               c.Do(delegate ()
                                               {
                                                   _rootVerifier.SelectIfYouCan(column,
                                                       delegate (ColumnBase obj)
                                                       {
                                                           c.Done();
                                                           if (!_selectedColumnBases.Contains(obj))
                                                           {
                                                               _selectedColumnBases.Add(obj);
                                                           }

                                                           AddRecomputeItemToFlow(new ColumnInDataView(_recomputeManager, column));
                                                       });
                                               });
                                               c.Foreach(_lookups).Do(
                                                   delegate (Relation obj)
                                                   {
                                                       obj.SelectIfYouCan(column,
                                                           delegate ()
                                                           {
                                                               if (_lookupsThatWerentAddedToTheFlow.Contains(obj))
                                                               {
                                                                   obj.AddToRecomputeFlow(_monitor, AddRecomputeItemToFlow, _recomputeManager, myWrapper, CallMeIfColumnBelongsToCurrentTask);
                                                                   _lookupsThatWerentAddedToTheFlow.Remove(obj);
                                                               }
                                                               _hasLookupColumns = true;

                                                               c.Done();
                                                           });
                                                   });
                                               c.Do(delegate
                                               {
                                                   if (column.IsEntityBasedColumn())
                                                   {
                                                       throw new Exception(
                                                           string.Format(
                                                               "Column '{0}({2})' is associated with Entity '{1}' that is not included in the dataview. Did you forget to set the From or include that entity in a relation?", column.Name,
                                                               column.Entity.ToString(), column.Caption));
                                                   }
                                                   else
                                                   {
                                                       _localColumns.Add(column);


                                                       AddRecomputeItemToFlow(new ColumnInDataView(_recomputeManager, column));
                                                   }
                                               });
                                               _selectListener(column);
                                           }, x => { throw new NotSupportedException("Can't remove a column from a task"); });
            _monitor = monitor;
            _relations = new RelationCollection(relationBase =>
                                                      {
                                                          _lookups.Add(relationBase);
                                                          _lookupsThatWerentAddedToTheFlow.Add(relationBase);
                                                      }, _entities.Add, x => Columns.Add(x), _lookups.ToArray);
            _onCreateQuery =
                delegate ()
                {
                    foreach (Relation relationBase in _lookupsThatWerentAddedToTheFlow)
                    {
                        relationBase.AddToRecomputeFlow(_monitor, AddRecomputeItemToFlow, _recomputeManager, myWrapper, CallMeIfColumnBelongsToCurrentTask);
                    }
                    _lookupsThatWerentAddedToTheFlow.Clear();
                    _onCreateQuery = delegate { };
                };
        }

        void CallMeIfColumnBelongsToCurrentTask(ColumnBase column, Action callIfColumnBelonds)
        {
            if (_columns.Contains(column))
                callIfColumnBelonds();
        }



        void AddRecomputeItemToFlow(RecomputeItem item)
        {
            _recomputeManager.AddItemToRecomputeFlow(item, delegate { });

        }
        bool _hasLookupColumns = false;
        SelectionVerifier _rootVerifier = new SelectionVerifierDummy();

        RelationCollection _relations;
        public Firefly.Box.Advanced.RelationCollection Relations { get { return _relations; } }
        List<Relation> _lookups = new List<Relation>();
        List<Relation> _lookupsThatWerentAddedToTheFlow = new List<Relation>();


        internal void UpdateLookupedTablesToTheDatabase(bool suppressCreationOfRowsByRelations)
        {
            foreach (var l in _lookups)
            {
                l.UpdateDatabaseAcordingToValues(suppressCreationOfRowsByRelations);
            }
        }
        internal void DoOnSavingRowForLookupedTables()
        {
            foreach (var l in _lookups)
            {
                l.DoOnSavingRowAccordingToValues();
            }
        }

        public ColumnCollection Columns
        {
            get { return _columns; }
        }



        Action<Action<ColumnBase>> _selectFromColumns = delegate { };
        IdentifierProvider _mainIdentifierProvider = DummyIdentifierProvider.Instance;
        Entity _from;
        internal void SetFrom(Entity mainTable)
        {
            _rootVerifier = mainTable;
            _selectFromColumns = mainTable.SelectAllColumns;
            _mainIdentifierProvider = mainTable.GetIdendtifierProvider();
            _from = mainTable;
            _fetchRows = delegate (Action<Action<QueryConsumer>> consumer, bool reloadData, Action notifyThisMayTakeLong, bool donotFetchSort)
                            {
                                var sortCommand = _orderBy;
                                bool forceFinilizeCompute = false;
                                foreach (var segment in sortCommand.Segments)
                                {
                                    SelectIfNotSelected(segment.Column, dummyTaskFlowRunner.Instance, action => action());
                                    if (segment.Column.Entity != _from)
                                        forceFinilizeCompute = true;
                                }

                                mainTable.CreateQuery(_selectedColumnBases, _filter, sortCommand, _monitor,
                                   delegate (Query query)
                                       {
                                           foreach (Relation lookup in _lookups)
                                           {
                                               lookup.AddYourSelfTo(query);
                                           }
                                           ApplyRowToColumnsForManualSort a =
                                               (row, doOnColumnsOfRow) =>
                                               {
                                                   var old = _onRowLoaded;
                                                   _onRowLoaded = DummyRelationRowLoadingHelper.Instance;
                                                   try
                                                   {
                                                       _recomputeManager.Init(row, false, initializer =>
                                                       {
                                                           if (CurrentDataFitsRange(false, initializer))
                                                           {
                                                               if (forceFinilizeCompute)
                                                                   initializer.FinilizeCompute();
                                                               doOnColumnsOfRow();
                                                           }
                                                       });
                                                   }
                                                   finally
                                                   {
                                                       _onRowLoaded = old;
                                                   }
                                               };
                                           _prepareQuery(() => query.Prepare(a, notifyThisMayTakeLong, _sorting,donotFetchSort));
                                           consumer(queryConsumer => query.Construct(queryConsumer, a, _sorting,donotFetchSort));
                                       }, reloadData, _wrapRowsSource);
                            };

        }

        Action _onCreateQuery;
        bool _runOnce = false;
        public void ProviderQueryConsumerHandler(bool refreshFilter, Action<Action<QueryConsumer>> provideQeueryConsumerHandler, Action notifyThisMayTakeLong, bool donotFetchSort)
        {
            _onCreateQuery();
            if (refreshFilter)
            {
                __filter = null;
                __fixedNonDbFilterCollector = null;
            }
            _fetchRows(provideQeueryConsumerHandler, refreshFilter, notifyThisMayTakeLong,donotFetchSort);
        }

        delegate void FetchRowsStrategy(Action<Action<QueryConsumer>> consumer, bool reloadData, Action notifyThisMayTakeLong, bool donotFetchSort);
        FetchRowsStrategy _fetchRows = delegate { };
        public bool HasAnyRelationThatShouldInsert
        {
            get
            {

                foreach (var lookup in _lookups)
                {
                    if (lookup.ShouldInsert)
                        return true;
                }
                return false;
            }
        }

        public void DisposeTaskResources()
        {
            __filter = null;
            __fixedNonDbFilterCollector = null;
            foreach (Relation lookup in _lookups)
            {
                lookup.DisposeTaskResources();
            }
        }



        internal void AddTransactionProviderTo(Action<TransactionProvider> add)
        {
            foreach (var provider in _transactionProviders)
                add(provider);
        }

        public void SelectIfNotSelected(ColumnBase obj, TaskFlowRunner runner, System.Action<Action> collector)
        {
            if (!_columns.Contains(obj))
                obj.DoIfNotSelected(delegate
                                        {
                                            Columns.Add(obj);
                                            obj.StartTask(runner, collector);
                                            _columnsThatWereAddedBecauseTheyWereNotSelectedButWereNeeded.Add(obj);
                                        });
        }

        HashSet<ColumnBase> _columnsThatWereAddedBecauseTheyWereNotSelectedButWereNeeded = new HashSet<ColumnBase>();
        public bool WasColumnAddedBecauseItWasMandatoryAndNotBecauseItExisted(ColumnBase col)
        {
            return _columnsThatWereAddedBecauseTheyWereNotSelectedButWereNeeded.Contains(col);
        }

        internal void BeginTaskForColumns(TaskFlowRunner runner, System.Action<Action> collector)
        {
            if (!_runOnce)
                if (_selectedColumnBases.Count == 0 && !_hasLookupColumns && _localColumns.Count == 0)
                    SelectAll();
            foreach (ColumnBase column in _columns)
            {
                column.StartTask(runner, collector);
            }
        }

        internal void AddMandatoryColumns(TaskFlowRunner runner, System.Action<Action> collector, Action<Action<ColumnBase>> selectNeededFieldsThatWereNotSelected, Action<Action> letTaskTypeKnowAddingMandatoryColumns)
        {
            if (!_runOnce)
            {
                selectNeededFieldsThatWereNotSelected(x => SelectIfNotSelected(x, runner, collector));
                letTaskTypeKnowAddingMandatoryColumns(() =>
                {

                    _rootVerifier.SendMandatoryColumnsTo(x => SelectIfNotSelected(x, runner, collector));
                    foreach (Relation lookup in _lookups)
                    {
                        lookup.SendMandatoryColumnsTo(x => SelectIfNotSelected(x, runner, collector));
                    }
                    foreach (var segment in _orderBy.Segments)
                    {
                        var y = _columns.Count;
                        SelectIfNotSelected(segment.Column, runner, collector);
                        if (y != _columns.Count)
                            segment.Column.DbReadOnly = true;
                    }
                });

                _runOnce = true;
            }
        }




        public void SelectAll()
        {
            Action<ColumnBase> select = delegate (ColumnBase prop)
                                              {
                                                  if (!Columns.Contains(prop))
                                                      Columns.Add(prop);

                                              };
            _selectFromColumns(select);
            foreach (Relation lookup in _lookups)
            {
                lookup.SelectAllColumns(select);
            }
        }

        public void DoIfHasEntities(Action action)
        {
            if (_entities.Count > 0)
                action();
        }

        public void ClearRelationsCache()
        {
            foreach (var entity in Entities)
            {
                entity.ClearRelationCache();
            }

        }

        public void BeginTaskForEntities(System.Action<Action> collector, Func<bool> useOptimisticConcurrency)
        {
            _entities.BeginTask(useOptimisticConcurrency, collector, _monitor, _wrapRowsSource);
        }

        public bool ColumnInDataView(ColumnBase column)
        {
            return _columns.Contains(column);
        }

        class ExcludeIdentifier : IdentifierProvider
        {
            IdentifierProvider _source;

            public ExcludeIdentifier(IdentifierProvider source)
            {
                _source = source;
            }

            public bool Contains(ColumnBase column)
            {
                return !_source.Contains(column);
            }
        }

        public bool CurrentDataFitsRange(bool excludeDatabaseRange, RecomputeManager.RowInitializer initializer)
        {
            bool filterResult = _filter.IsEmpty && _nonDbFilterCollector.IsEmpty;
            if (!filterResult)
            {
                if (_nonDbFilterCollector.IsEmpty)
                    filterResult = true;
                else
                {
                    var fc1 = new FilterOnColumns(initializer, false, true, _mainIdentifierProvider);
                    _nonDbFilterCollector.ApplyTo(fc1, true);
                    filterResult = fc1.GetIsTrue();
                }
                if (filterResult)
                {
                    var fc = new FilterOnColumns(initializer, false, true, _mainIdentifierProvider);
                    _filter.ApplyTo(excludeDatabaseRange ? (Filter)new FilterRelevanceDecorator(fc, new ExcludeIdentifier(_mainIdentifierProvider)) : fc, true);
                    filterResult = fc.GetIsTrue();
                }

            }
            if (!filterResult)
                return false;
            for (int i = 0; i < _lookups.Count; i++)
            {
                if (!_lookups[i].CurrentRowMatchesConditions())
                    return false;
            }
            return true;
        }

        public void ResetDataToNoRowAndNoDataState()
        {
            foreach (Entity e in _entities)
            {
                e.ResetYourColumnsToDefaultValue();
            }
        }

        public void PerformDuplicationIndexCheckFor(Entity entity, Sort sort)
        {
            entity.PerformActualDuplicateIndexCheck(_monitor, sort);
        }

        public void SetOriginalValuesForRelationColumns()
        {
            foreach (var relation in _lookups)
            {
                relation.SetOriginalValuesForColumns();
            }
        }

        internal void RecheckCurrentDataFitsRangeAfterLock()
        {
            if (_lookups.Count > 0 || _nonDbFilterCollector.IsEmpty) return;

            _nonDbFilterCollector.ApplyTo(new FilterWhichOnlyChecksUserCondition(
                () =>
                {
                    new MonitoredDatabaseRunnerClass(_monitor, _from).RunQuery(
                        new monitoredCommandForRowWasChangedSinceLoadedError(), false);
                }), true);
        }
        class monitoredCommandForRowWasChangedSinceLoadedError : RunMonitoredCommand
        {
            public void Run()
            {
                throw new DatabaseErrorException(DatabaseErrorType.RowWasChangedSinceLoaded, DatabaseErrorHandlingStrategy.Rollback);
            }
        }

        class FilterWhichOnlyChecksUserCondition : Filter
        {
            Action _callMeIfUserConditionFailed;

            public FilterWhichOnlyChecksUserCondition(Action callMeIfUserConditionFailed)
            {
                _callMeIfUserConditionFailed = callMeIfUserConditionFailed;
            }

            public void AddBetweenCondition(ColumnBase column, ColumnFilterValue from, ColumnFilterValue to)
            {
            }

            public void AddDifferent(ColumnBase column, ColumnFilterValue from)
            {
            }

            public void AddEqual(ColumnBase column, ColumnFilterValue to)
            {
            }

            public void AddGreaterOrEqual(ColumnBase column, ColumnFilterValue to)
            {
            }

            public void AddGreaterThan(ColumnBase column, ColumnFilterValue to)
            {
            }

            public void AddLessOrEqual(ColumnBase column, ColumnFilterValue to)
            {
            }

            public void AddLessOrEqualWithWildcard(TextColumn column, Text value, ColumnFilterValue filterItem)
            {
            }

            public void AddLessThan(ColumnBase column, ColumnFilterValue to)
            {
            }

            public void AddOr(FilterCondition a, FilterCondition b)
            {
            }

            public void AddStartsWith(ColumnBase column, ColumnFilterValue to)
            {
            }

            public void AddTrueCondition()
            {
            }

            public void AddUserCondition(Func<bool> condition)
            {
                if (!condition()) _callMeIfUserConditionFailed();
            }

            public void AddWhere(Action<TranslateToGatewayTerms, Action<string>> whereFactory)
            {
            }
        }

        internal void AfterFormDisplay()
        {
            _entities.AfterFormDisplay(_monitor);
        }
        Entity[] _fromAndJoins;
        internal string GetCurrentFilterString()
        {
            var fc = new FilterCollection();
            fc.InternalAdd(_filterCollector);
            if (_fromAndJoins == null) {
                var l = new List<Entity>();
                if (l!=null)
                    l.Add(_from);
                foreach (var r in _lookups)
                {
                    if (r.Type == RelationType.Join || r.Type == RelationType.OuterJoin)
                        l.Add(r.From);
                }
                _fromAndJoins = l.ToArray();

            }
            foreach (var relation in _lookups)
                relation.AddYourSelfTo(new myQueryForGetFilter(fc));
            return fc.ToFilterString(_fromAndJoins);
        }

        class myQueryForGetFilter : Query
        {
            FilterCollection _filter;
            public myQueryForGetFilter(FilterCollection filter)
            {
                _filter = filter;
            }
            public void AddJoin(Entity t, IEnumerable<ColumnBase> selectedColumns, FilterCondition joinFilter, LookupInAQuery lookup)
            {
                _filter.InternalAdd(joinFilter);
            }

            public void AddLeftOuterJoin(Entity t, IEnumerable<ColumnBase> selectedColumns, FilterCondition joinFilter, LookupInAQuery lookup)
            {
                _filter.InternalAdd(joinFilter);
            }

            public void Construct(QueryConsumer client, ApplyRowToColumnsForManualSort applyRowToColumns, RowsProgressHandler sorting, bool donotFetchSort)
            {
            }

            public void Prepare(ApplyRowToColumnsForManualSort applyRowToColumns, Action notifyThisMayTakeLong, RowsProgressHandler sorting, bool donotFetchSort)
            {
            }
        }
    }

    internal delegate bool RowsIterator();

    interface RowMovementResult
    {
        void RowFound();
        void RowNotFound();
    }

    class RowMovementResultClass : RowMovementResult
    {
        Action _rowFound;
        Action _rowNotFound;

        public RowMovementResultClass()
            : this(delegate
                {
                },
            delegate
            {
            })
        {
        }

        public RowMovementResultClass(Action rowFound)
            : this(rowFound,
            delegate
            {
            })
        {
        }
        public RowMovementResultClass(Action rowFound, Action rowNotFound)
        {
            _rowFound = rowFound;
            _rowNotFound = rowNotFound;
        }

        public void RowFound()
        {
            _rowFound();
        }

        public void RowNotFound()
        {
            _rowNotFound();
        }
    }
    interface SelectionVerifier
    {
        void SelectIfYouCan(ColumnBase p, System.Action<ColumnBase> select);
        void SendMandatoryColumnsTo(Action<ColumnBase> to);
    }
    class SelectionVerifierDummy : SelectionVerifier
    {
        public void SelectIfYouCan(ColumnBase p, Action<ColumnBase> select)
        {

        }

        public void SendMandatoryColumnsTo(Action<ColumnBase> to)
        {

        }
    }
}
