using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using Firefly.Box;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.Data.Advanced
{
    /// <summary>
    /// Represents a columns collection
    /// </summary>
    /// <remarks>
    /// For more information see <see cref="BusinessProcess"/>.<see cref="BusinessProcess.Columns"/>, <see cref="UIController"/>.<see cref="UIController.Columns"/> or <see cref="Entity"/>.<see cref="Entity.Columns"/>
    /// </remarks>
    [DebuggerTypeProxy(typeof(myDebug))]
    [DebuggerDisplay("Count = {Count}")]
    public class ColumnCollection : IEnumerable<ColumnBase>
    {
        class myDebug
        {
            ColumnCollection _parent;

            public myDebug(ColumnCollection parent)
            {
                _parent = parent;
            }
            [DebuggerBrowsableAttribute(DebuggerBrowsableState.RootHidden)]
            //     [Obfuscation]
            public ColumnBase[] Items
            {
                get
                {


                    return _parent._columns.ToArray();
                }
            }
        }
        List<ColumnBase> _columns = new List<ColumnBase>();
        HashSet<ColumnBase> _forContains = new HashSet<ColumnBase>();

        Action<ColumnBase> _onAddAndOk;
        Action<ColumnBase> _onRemoveAndOk;

        internal ColumnCollection(Action<ColumnBase> onAddAndOk, Action<ColumnBase> onRemoveAndOk)
        {
            _onAddAndOk = onAddAndOk;
            _onRemoveAndOk = onRemoveAndOk;
        }


        internal void InternalAdd(ColumnBase column)
        {
            if (_forContains.Contains(column))
                return;//throw new InvalidOperationException(string.Format("{0} already exists in the column collection", column.GetColumnDescription()));
            _onAddAndOk(column);
            _columns.Add(column);
            _forContains.Add(column);

        }


        /// <summary>
        /// Checks if the column is part of the collection
        /// </summary>
        /// <param name="column">The column to search for</param>
        /// <returns>True if the column exists in the collection, otherwise false.</returns>
        public bool Contains(ColumnBase column)
        {
            return _forContains.Contains(column);
        }


        [Obfuscation]
        public int Count
        {
            get { return _forContains.Count; }
        }

        /// <summary>
        /// Add a range of columns to the collection
        /// </summary>
        /// <param name="columns">The columns to add</param>
        public void Add(params ColumnBase[] columns)
        {
            foreach (ColumnBase column in columns)
            {
                InternalAdd(column);
            }

        }
        public TypedColumnBase<T> Add<T>(TypedColumnBase<T> column)
        {
            InternalAdd(column);
            return column;
        }
        /// <returns>An array that contains all the columns in this <This/></returns>
        public ColumnBase[] ToArray()
        {
            return _columns.ToArray();
        }



        public IEnumerator<ColumnBase> GetEnumerator()
        {
            return _columns.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return _columns.GetEnumerator();
        }
        /// <summary>
        /// Returns the column at the specified index
        /// </summary>
        /// <param name="index">the index for the desired column</param>
        /// <returns>the column at the specified index</returns>
        public ColumnBase this[int index]
        {
            get
            {
                if (index >= _columns.Count)
                {
                    throw new ArgumentOutOfRangeException();
                }
                return _columns[index];
            }
        }
        /// <summary>
        /// Returns the column that natches the name specified
        /// </summary>
        /// <param name="columnName">The column name to search for</param>
        /// <returns>The column that matches the specified name</returns>
        public ColumnBase this[string columnName]
        {
            get
            {
                foreach (ColumnBase column in _columns)
                {
                    if (column.Name == columnName)
                        return column;
                }
                throw new ArgumentOutOfRangeException();
            }
        }

        internal IEnumerable<ColumnBase> GetColumnBasesArray()
        {
            return this;
        }

        internal void SelectAllColumns(Action<ColumnBase> selectColumn)
        {
            foreach (var column in _columns)
            {
                selectColumn(column);
            }
        }

        internal void SelectIfYouCan(ColumnBase p, Action<ColumnBase> select)
        {
            if (Contains(p))
                select(p);
        }

        internal void ResetDataToDefaultValue()
        {
            foreach (var column in _columns)
            {
                column.ResetToDefaultValue();
            }
        }

    }

    class EntityRelationCacheStorage
    {

        internal EntityRelationCacheStorage(Entity cotnextEntity)
        {
            _entry = new Advanced.EntityRelationCacheStorage.CacheEntry(cotnextEntity, this);
        }

        class CacheEntry : LookupQuery
        {
            List<ColumnBase> _columns;
            Entity _entity;
            EntityRelationCacheStorage _parent;
            Func<LookupQuery> _sourceQuery;
            Func<LookupQuery> _provideQuery;
            public CacheEntry(Entity entity, EntityRelationCacheStorage parent)
            {
                _parent = parent;
                _entity = entity;
            }
            internal void Reset()
            {
                _cache.Clear();
                ResetSourceQuery();
            }

            void ResetSourceQuery()
            {
                _sourceQuery =
                    () =>
                    {
                        var y = _provideQuery();
                        _sourceQuery = () => y;
                        return y;
                    };
            }

            Sort _sort;
            public void ProvideFor(IEnumerable<ColumnBase> selectedColumns, Func<LookupQuery> provideQuery, Sort sort)
            {
                _sort = sort;
                _provideQuery = provideQuery;
                ResetSourceQuery();
                var x = new List<ColumnBase>(selectedColumns);
                if (_columns != null)
                {

                    if (x.Count != _columns.Count)
                        Reset();
                    else
                        for (int i = 0; i < x.Count; i++)
                        {
                            if (x[i] != _columns[i])
                            {
                                Reset();
                                break;
                            }
                        }
                }
                else
                    Reset();
                _columns = x;


            }
            string _cacheKeyOfNewRow = null;
            public void DoOnRows(UberFilter filter, Action<QueryResult> whatToDoOnRows, bool supportWildCard, bool lockAllRows)
            {
                if (lockAllRows || !_entity.Cached)
                {
                    _sourceQuery().DoOnRows(filter, whatToDoOnRows, supportWildCard, lockAllRows);
                    return;
                }

                if (!_entity.CacheAFilterBasedOnTheseColumns(filter.GetFilterEqualColumns(), _sort))
                {
                    _sourceQuery().DoOnRows(filter, whatToDoOnRows, supportWildCard, lockAllRows);
                    return;
                }
                var f = filter.GetCompareKey();
                CachedResult r;
                if (_cache.TryGetValue(f, out r))
                {
                    whatToDoOnRows(r.GetQueryResult());
                    return;
                }
                bool foundRow = false;
                r = EmptyCachedResult.Instanse;

                _sourceQuery().DoOnRows(filter, delegate (QueryResult e)
                                                {
                                                    while (e.MoveNext())
                                                    {
                                                        r = r.Add(e.Current);
                                                        foundRow = true;
                                                        if (!filter.HasTrueCondition)
                                                            return;
                                                    }
                                                }, supportWildCard, lockAllRows);

                if (!foundRow)
                    _cacheKeyOfNewRow = f;
                if (foundRow || _entity.CacheEmptyResults)
                {
                    _cache.Add(f, r);
                }
                whatToDoOnRows(r.GetQueryResult());
            }
            LimitedDictionary<string, CachedResult> _cache = new LimitedDictionary<string, CachedResult>(1000);
            public DataProviderRow CreateTemporaryNewRow()
            {
                var r = _sourceQuery().CreateTemporaryNewRow();
                if (_cacheKeyOfNewRow != null)
                    return new NewRowInCacheDataProviderRow(r, _cacheKeyOfNewRow, this);
                return r;
            }
            class NewRowInCacheDataProviderRow : DataProviderRow
            {
                DataProviderRow _row;
                string _key;
                CacheEntry _parent;
                public NewRowInCacheDataProviderRow(DataProviderRow orig, string key, CacheEntry parent)
                {
                    _row = orig;
                    _key = key;
                    _parent = parent;
                }
                public void AddEqualToColumn(ColumnBase parentIdColumn, ColumnBase columnToTakeTheValueFrom, FilterCollection fc)
                {
                    _row.AddEqualToColumn(parentIdColumn, columnToTakeTheValueFrom, fc);
                }

                public void Delete()
                {
                    _row.Delete();
                }
                public void DoUpdateOrInsertOnSavingRow()
                {
                    _row.DoUpdateOrInsertOnSavingRow();
                }

                public void DoDeleteOnSavingRow()
                {
                    _row.DoDeleteOnSavingRow();
                }

                public DataRowFilter GetFilterChecker()
                {
                    return _row.GetFilterChecker();
                }

                public bool HasJoins()
                {
                    return _row.HasJoins();
                }

                public bool IsEqualTo(DataProviderRow b)
                {
                    var x = b as NewRowInCacheDataProviderRow;
                    if (x != null)
                        return _row.IsEqualTo(x._row);
                    return _row.IsEqualTo(b);
                }

                public bool IsNewRow()
                {
                    return _row.IsNewRow();
                }

                public void Lock(Action callIfRowDoesNotExist, bool checkForChanges)
                {
                    _row.Lock(callIfRowDoesNotExist, checkForChanges);
                }

                public void LockAndIgnoreExceptions()
                {
                    _row.LockAndIgnoreExceptions();
                }

                public void ReloadRowData(Action callIfRowDoesNotExist)
                {
                    _row.ReloadRowData(callIfRowDoesNotExist);
                }

                public void ReloadRowDataAndIgnoreExceptions()
                {
                    _row.ReloadRowDataAndIgnoreExceptions();
                }

                public void SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups()
                {
                    _row.SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups();
                }

                public void Unlock()
                {
                    _row.Unlock();
                }

                public void UpdateDatabaseAcordingToValues()
                {
                    _row.UpdateDatabaseAcordingToValues();
                    if (_key != null)
                    {
                        var r = new SingleQueryResult(_row);
                        if (_parent._entity.CacheEmptyResults)
                            _parent._cache[_key] = r;
                        else
                            _parent._cache.Add(_key, r);
                        _key = null;

                    }
                }

            }

            public void ClearCache()
            {
                Reset();

            }



            public IdentifierProvider GetIdentifier()
            {
                return _sourceQuery().GetIdentifier();
            }

            public void AddColumnIfItsNotThere(ColumnBase column)
            {
                _sourceQuery().AddColumnIfItsNotThere(column);
            }


        }

        CacheEntry _entry;
        internal LookupQuery ProvideCacheQuery(IEnumerable<ColumnBase> selectedColumns, Func<LookupQuery> provideQuery, Sort sort)
        {

            _entry.ProvideFor(selectedColumns, provideQuery, sort);
            return _entry;

        }

        internal void ClearCache()
        {
            _entry.Reset();
        }
    }
    class LimitedDictionary<keyType, valueType> where keyType : class
    {
        Dictionary<keyType, valueType> _items;
        Queue<keyType> _addedEntries;
        int _capacity;
        public LimitedDictionary(int capacity)
        {
            _capacity = capacity;
            _addedEntries = new Queue<keyType>();
            _items = new Dictionary<keyType, valueType>();
        }
        public LimitedDictionary(LimitedDictionary<keyType, valueType> clone)
        {

            _items = new Dictionary<keyType, valueType>(clone._items);
            _addedEntries = new Queue<keyType>(clone._addedEntries);
            _capacity = clone._capacity;
        }
        public valueType this[keyType key]
        {
            get
            {
                return _items[key];
            }
            set { _items[key] = value; }
        }

        public IEnumerable<valueType> Values { get { return _items.Values; } }


        public void Add(keyType key, valueType value)
        {
            if (_items.ContainsKey(key))
            {
                _items[key] = value;
                return;
            }
            if (_addedEntries.Count >= _capacity)
            {
                var x = _addedEntries.Dequeue();
                _items.Remove(x);
            }
            _items.Add(key, value);
            _addedEntries.Enqueue(key);
        }



        public bool TryGetValue(keyType keyType, out valueType valueType)
        {
            return _items.TryGetValue(keyType, out valueType);


        }

        public void Clear()
        {
            _items.Clear();
            _addedEntries.Clear();
        }

        public bool Remove(keyType comparableFilter)
        {
            return _items.Remove(comparableFilter);
        }
    }
}

namespace Firefly.Box.Data
{



    class EntityWrapperForColumnCollection
    {
        Entity _entity;
        int _unNamedColumns = 0;

        public EntityWrapperForColumnCollection(Entity entity)
        {
            _entity = entity;
        }
        public void ColumnAdded(ColumnBase column)
        {
            column.SetTable(_entity);
            if (string.IsNullOrEmpty(column.Name))
            {
                column.Name = "UnnamedColumn" + ++_unNamedColumns;
            }

        }
    }


    internal delegate void JoinAdderDelegate(Entity sqlTable);
    [Entity.EntityDoc]
    [UI.Advanced.ContainsData]
    [DebuggerDisplay("{Caption} ({EntityName})")]
    /// <summary>
    /// The base class of all entities that can serve as a data source of the <see cref="UIController"/> and the <see cref="BusinessProcess"/>
    /// </summary>

    public class Entity : TransactionProvider, SelectionVerifier, IdentifierProvider
    {
        internal Entity()
            : this("", null)
        {
        }
        internal void DoOnSavingRow(IEntityOnSavingRowEventArgs e)
        {
            this.OnSavingRow(e);
        }
        protected virtual void OnSavingRow(IEntityOnSavingRowEventArgs e)
        {
        }
        internal protected virtual FilterBase GetPreFilter()
        {
            return null;
        }
        internal class EntityDoc : Doc.DocumentationAttribute
        {
            public override void DoDocumentMember(Firefly.Box.Doc.DocumentItem item)
            {
                item.DoOnMember<System.Type>(
                    delegate
                    {
                        item.SetSummary(
                            "Represents an entity. All interactions between the code and the database are directed through this class.");
                        item.AddRemark("Used to describe an object within it's data provider.");
                        item.AddRemark("In an Sql database, an <This/> will be mapped to a Table, View or Synonym.");
                        item.AddRemark("Note that a primary key must be set for an entity to operate properly.");
                        item.AddRemark("When inherited, all members of that inherit from {0} will be automatically added to the <This/>'s {1} collection. " +
                            "Columns marked with the {2} attribute, will be set as primary keys. This behavior can be changed by overriding the {3}.",
                            typeof(ColumnBase), item.CreateSee("Columns"), typeof(PrimaryKeyAttribute), item.CreateSee("PopulateColumns"));

                        item.AddExample(
                            "This example demonstrates the declaration of the popular Microsoft sql demo database called pubs.", "pubs");

                    });
            }

        }

        public override string ToString()
        {
            if (Caption != EntityName && Caption != null && EntityName != null)
                return string.Format("{0}({1})", Caption, EntityName);
            return EntityName;

        }

        public bool CheckDuplicateIndex { get; set; }
        /// <summary>
        /// Used to determine which columns represent the <see cref="Entity"/>'s primary key.
        /// </summary>
        /// <MYEXAMPLE code="pubs"></MYEXAMPLE>
        public class PrimaryKeyAttribute : Attribute
        {
            bool _identity = false;
            /// <summary>
            /// Used to mark Identity columns in the database.
            /// </summary>
            public bool Identity
            {
                get { return _identity; }
                set { _identity = value; }
            }
        }
        string _entityName;
        string _caption;
        IEntityDataProvider _dataProvider;


        public Entity(string entityName, IEntityDataProvider dataProvider)
            : this(entityName, entityName, dataProvider)
        {
        }

        public Entity(string entityName, string caption, IEntityDataProvider dataProvider)
        {
            _caption = caption;
            _entityName = entityName;
            _dataProvider = dataProvider;
            _cacheStorage = new EntityRelationCacheStorage(this);
            _ColumnsCollection = new ColumnCollection(new EntityWrapperForColumnCollection(this).ColumnAdded, x => x.SetTable(null));

            PopulateColumns();
        }




        /// <summary>
        /// When set to true, whenever this <This/> is used within a <see cref="Relation"/> the data will be cached. 
        /// </summary>
        /// <remarks>
        /// Caching only works if the <see cref="Relation"/>.<see cref="Relation.Where"/> is unique. the uniqueness is checked against the <see cref="PrimaryKeyColumns"/> and the <see cref="Indexes"/> collection
        /// </remarks>
        public bool Cached
        {
            set { _cached = value; }
            get { return _cached; }
        }
        bool _reuseSelectResultOnPaging;
        public bool ReuseSelectResultOnPaging
        {
            get
            {
                return _reuseSelectResultOnPaging;
            }
            set
            {
                _reuseSelectResultOnPaging = value;
            }
        }
        public bool CacheNonUniqueResults { get; set; }
        public bool CacheEmptyResults { get; set; }



        internal void IncrementalSearchOn(ColumnBase column, Action<Sort> changeOrderBy)
        {
            _orderBy.IncrementalSearchOn(column, changeOrderBy);
        }

        internal IdentifierProvider GetIdendtifierProvider()
        {
            return this;
        }

        internal void ResetYourColumnsToDefaultValue()
        {
            _ColumnsCollection.ResetDataToDefaultValue();
        }

        [Doc.PropertyDocumentation("the name of the entity in the database")]
        public virtual string EntityName
        {
            get
            {
                return GetName();
            }
            set
            {
                _entityName = value.TrimEnd(' ');
            }
        }

        string GetName()
        {
            return _entityName;
        }

        SortCollection _orderBy = new SortCollection();
        /// <summary>
        /// Returns a collection of <see cref="Sort"/>s that are associated with this <This/>
        /// </summary>
        public SortCollection Indexes
        {
            get { return _orderBy; }
        }



        public string Caption
        {
            get { return _caption; }
            set { _caption = value; }
        }


        /// <summary>
        /// Returns an array containing the columns that are used as this <This/> primary key
        /// </summary>

        public ColumnBase[] PrimaryKeyColumns
        {
            get { return _PrimaryKeyColumns; }
        }
        [Obfuscation]
        ColumnBase[] _PrimaryKeyColumns = new ColumnBase[] { };

        ColumnBase[] _InternalPrimaryKeyColumns;


        /// <summary>
        /// Sets this <This/> primary key.

        /// </summary>
        /// <remarks>
        /// Usually the primary key on an entity is set using the <see cref="PrimaryKeyAttribute"/>.
        /// Use this method when you override the <see cref="PopulateColumns"/>
        /// Note that a primary key must be set for an entity to operate properly.</remarks>
        /// <param name="columns">The columns that will be used as this <This/>'s primary key</param>
        public void SetPrimaryKey(params ColumnBase[] columns)
        {
            _PrimaryKeyColumns = columns;
            List<ColumnBase> columnsList = new List<ColumnBase>();
            foreach (ColumnBase column in columns)
            {
                columnsList.Add(column);
                if (!_ColumnsCollection.Contains(column))
                    _ColumnsCollection.Add(column);
            }

            _InternalPrimaryKeyColumns = columnsList.ToArray();
        }



        ColumnBase _identityColumn = null;

        public ColumnBase IdentityColumn
        {
            get { return _identityColumn; }
            set
            {
                _identityColumn = value;
                if (value != null)
                    _identityColumn.DbReadOnly = true;


                if (value != null)
                {
                    if (PrimaryKeyColumns == null || PrimaryKeyColumns.Length == 0)
                        SetPrimaryKey(value);

                }
                else
                {
                    if (_PrimaryKeyColumns != null && _PrimaryKeyColumns.Length == 1 && _PrimaryKeyColumns[0] == _identityColumn)
                        _PrimaryKeyColumns = null;
                }
            }
        }





        bool _allowRowLocking = false;

        class AllowRowLockingDoc : Doc.PropertyDocumentationAttribute
        {
            protected override void SendPropertyDescriptionTo(Firefly.Box.Doc.DocumentItem item, PropertyInfo p, Firefly.Box.Doc.PropertyDocumentationAttribute.WriteSummaryForProperty to)
            {
                to("whether this {0} allows physical row locking.", typeof(Entity));
                item.AddRemark(
                    "Locking is initiated in a {0} or a {1} using the {2} or acording to the {3}.",
                    typeof(UIController), typeof(BusinessProcess),
                    item.CreateSee(typeof(UIController), "LockCurrentRow"),
                    item.CreateSee(typeof(UIController), "RowLocking"));
                item.AddRemark(
                    "When such a locking is initialted, only rows that belong to entities that their AllowRowLocking property set to true, will be locked");
            }
        }
        [AllowRowLockingDoc]
        public bool AllowRowLocking { get { return _allowRowLocking; } set { _allowRowLocking = value; } }



        IRowsSource _source = new DummyTaskRowsSource();



        internal void Lock(Action yes)
        {
            if (_allowRowLocking)
                yes();
        }

        internal void ProvideIndexData(Action<Sort> toMe)
        {
            foreach (Sort sort in _orderBy)
            {
                toMe(sort);
            }
        }



        bool _cached = true;


        EntityRelationCacheStorage _cacheStorage;

        bool UseOptimisticConcurrency()
        {
            return _useOptimisticConcurrency();
        }

        internal LookupQuery CreateLookupQuery(IEnumerable<ColumnBase> selectedColumns, Sort sort, MonitoredDatabaseClient monitor, bool hasAssociatedNonEntityColumns)
        {
            Func<LookupQuery> provideQuery = () => new QueryClass(this, _source, selectedColumns, DummyFilterCondition.Instance, sort, new MonitoredDatabaseRunnerClass(monitor, this), false, UseOptimisticConcurrency
                , hasAssociatedNonEntityColumns);
            return _cacheStorage.ProvideCacheQuery(selectedColumns, provideQuery, sort);
        }
        class PreloadLookupQuery : LookupQuery
        {
            Func<LookupQuery> _sourceQuery;

            public PreloadLookupQuery(Func<LookupQuery> sourceQuery)
            {
                _sourceQuery = sourceQuery;
            }


            public void DoOnRows(UberFilter filter, Action<QueryResult> whatToDoOnRows, bool supportWildCard, bool lockAllRows)
            {


                CachedResult r = EmptyCachedResult.Instanse;
                _sourceQuery().DoOnRows(filter, delegate (QueryResult e)
                                                {
                                                    while (e.MoveNext())
                                                    {
                                                        r = r.Add(e.Current);
                                                    }
                                                }, supportWildCard, lockAllRows);

                whatToDoOnRows(r.GetQueryResult());

            }

            public DataProviderRow CreateTemporaryNewRow()
            {
                return _sourceQuery().CreateTemporaryNewRow();
            }

            public void ClearCache()
            {

            }



            public IdentifierProvider GetIdentifier()
            {
                return _sourceQuery().GetIdentifier();
            }

            public void AddColumnIfItsNotThere(ColumnBase column)
            {
                _sourceQuery().AddColumnIfItsNotThere(column);
            }
        }

        bool _sourceUsed = false;

        void DisposeSource(MonitoredDatabaseClient monitor)
        {
            new MonitoredDatabaseRunnerClass(monitor, this).RunQuery(new DisposeSourceCommand(this), false);
        }

        class DisposeSourceCommand : RunMonitoredCommand
        {
            Entity _parent;
            public DisposeSourceCommand(Entity parent)
            {
                _parent = parent;
            }
            public void Run()
            {
                _parent._source.Dispose();
                _parent._source = null;
            }
        }


        void CreateSource(MonitoredDatabaseClient monitor, Func<IRowsSource, IRowsSource> wrapRowsSource)
        {
            if (_source != null)
                DisposeSource(monitor);

            try
            {
                new MonitoredDatabaseRunnerClass(monitor, this).RunQuery(
                    new StartTaskCommand(this, wrapRowsSource), false);
            }

            finally
            {
                _sourceUsed = false;
                if (_source == null || _source is DummyTaskRowsSource)
                    if (Columns.Count == 0)
                    {
                        _source = new InfiniteRowsSource(this);
                    }
                    else
                        _source = new NoRowsRowSource();
            }
        }
        public IRowsSource GetRowsSourceUnderConstruction()
        {
            return _dataProvider.ProvideRowsSource(this);
        }

        internal virtual void CreateQuery(IEnumerable<ColumnBase> selectedColumns, FilterCondition filter, Sort sort, MonitoredDatabaseClient monitor, Action<Query> sendQueryTo, bool reloadData, Func<IRowsSource, IRowsSource> wrapRowsSource)
        {
            var m = new MonitoredDatabaseRunnerClass(monitor, this);
            if (_sourceUsed && reloadData && false)
                CreateSource(monitor, wrapRowsSource);
            _sourceUsed = true;
            sendQueryTo(new QueryClass(this, _source, selectedColumns, filter, sort, m, !InternalReuseSelectResultOnPaging(), UseOptimisticConcurrency, false));
        }
        class InfiniteRowsSource : IRowsSource, IRowsReader, IRow
        {
            Entity _parent;

            public InfiniteRowsSource(Entity parent)
            {
                _parent = parent;
            }

            public void Dispose()
            {

            }

            public IValueLoader Load(ColumnBase column)
            {
                throw new System.NotSupportedException();
            }


            public IRowsProvider CreateReader(IEnumerable<ColumnBase> selectedColumns, IFilter where, Sort sort, IEnumerable<IJoin> joins, bool disableCache)
            {
                return new IRowsReaderProviderBridgeToNormalReader(_parent, where, sort,
                                                                   (filter, sort1) => this, (row, columnBase) =>
                                                                   {
                                                                       throw
                                                                           new InvalidOperationException
                                                                               ();
                                                                   }

        );
            }

            public IRowsReader ExecuteReader(IEnumerable<ColumnBase> selectedColumns, IFilter where, Sort sort, IEnumerable<IJoin> joins, bool lockAllRows)
            {
                return this;
            }

            public IRowsReader ExecuteCommand(IEnumerable<ColumnBase> selectedColumns, IFilter filter, Sort sort, bool firstRowOnly, bool shouldBeOnlyOneRowThatMatchesTheFilter, bool lockAllRows)
            {
                return this;
            }

            public IRow Insert(IEnumerable<ColumnBase> columns, IEnumerable<IValue> values, IRowStorage storage, IEnumerable<ColumnBase> selectedColumns)
            {
                throw new System.NotSupportedException();
            }

            public bool IsOrderBySupported(Sort sort)
            {
                return true;
            }

            public void Delete(bool verifyRowHasNotChangedSinceLoaded)
            {

            }

            public void Update(IEnumerable<ColumnBase> columns, IEnumerable<IValue> values, bool verifyRowHasNotChangedSinceLoaded)
            {

            }

            public void Lock()
            {

            }

            public void ReloadData()
            {

            }

            public bool IsEqualTo(IRow row)
            {
                return false;
            }

            public void Unlock()
            {
            }

            public bool Read()
            {
                return true;
            }

            public IRow GetRow(IRowStorage c)
            {

                return this;
            }

            public IRow GetJoinedRow(Entity e, IRowStorage c)
            {
                return this;
            }
        }
        class NoRowsRowSource : IRowsSource, IRowsReader, IRowsProvider
        {
            public void Dispose()
            {

            }


            public IRowsProvider CreateReader(IEnumerable<ColumnBase> selectedColumns, IFilter where, Sort sort, IEnumerable<IJoin> joins, bool disableCache)
            {
                return this;
            }

            public IRowsReader ExecuteReader(IEnumerable<ColumnBase> selectedColumns, IFilter where, Sort sort, IEnumerable<IJoin> joins, bool lockAllRows)
            {
                return this;
            }

            public IRowsReader ExecuteCommand(IEnumerable<ColumnBase> selectedColumns, IFilter filter, Sort sort, bool firstRowOnly, bool shouldBeOnlyOneRowThatMatchesTheFilter, bool lockAllRows)
            {
                return this;
            }

            public IRow Insert(IEnumerable<ColumnBase> columns, IEnumerable<IValue> values, IRowStorage storage, IEnumerable<ColumnBase> selectedColumns)
            {
                throw new NotSupportedException();
            }

            public bool IsOrderBySupported(Sort sort)
            {
                return true;
            }

            public bool Read()
            {
                return false;
            }

            public IRow GetRow(IRowStorage c)
            {
                throw new System.InvalidOperationException();
            }

            public IRow GetJoinedRow(Entity e, IRowStorage c)
            {
                throw new System.InvalidOperationException();
            }

            public IRowsReader FromStart()
            {
                return this;
            }

            public IRowsReader From(IFilter filter, bool reverse)
            {
                return this;
            }

            public IRowsReader From(IRow row, bool reverse)
            {
                return this;
            }

            public IRowsReader FromEnd()
            {
                return this;
            }

            public IRowsReader After(IRow row, bool reverse)
            {
                return this;
            }

            public IRowsReader Find(IFilter filter, bool reverse)
            {
                return this;
            }
        }
        class StartTaskCommand : RunMonitoredCommand
        {
            Entity _parent;
            Func<IRowsSource, IRowsSource> _wrapRowsSource;

            public StartTaskCommand(Entity parent, Func<IRowsSource, IRowsSource> wrapRowsSource)
            {
                _parent = parent;
                _wrapRowsSource = wrapRowsSource;
            }

            public void Run()
            {
                _parent._source = _wrapRowsSource(_parent._dataProvider.ProvideRowsSource(_parent));
            }
        }






        /// <summary>
        /// Returns a <returnType/> that contains all the columns of this <This/>
        /// </summary>
        public ColumnCollection Columns
        {
            get { return _ColumnsCollection; }
        }

        ColumnCollection _ColumnsCollection;





        bool IdentifierProvider.Contains(ColumnBase column)
        {
            return column.Entity == this;
        }

        internal protected virtual bool CacheAFilterBasedOnTheseColumns(HashSet<ColumnBase> columns, Sort relationSort)
        {

            if (CacheNonUniqueResults)
                foreach (var columnBase in columns)
                {
                    return true;
                }
            bool ok = false;
            if (relationSort != null && relationSort.Segments.Count > 0)
            {
                foreach (var segment in relationSort.Segments)
                {
                    if (!columns.Contains(segment.Column))
                        return false;
                }
                return true;
            }
            return FilterBasedOnTheseColumnReturnsOneRow(columns);
        }

        internal protected virtual bool FilterBasedOnTheseColumnReturnsOneRow(HashSet<ColumnBase> equalToColumnsInFilter)
        {
            bool ok;
            if (!(_InternalPrimaryKeyColumns == null || _InternalPrimaryKeyColumns.Length == 0))
            {
                ok = true;
                foreach (ColumnBase column in _PrimaryKeyColumns)
                {
                    if (!equalToColumnsInFilter.Contains(column))
                    {
                        ok = false;
                        break;
                    }
                }
                if (ok)
                    return true;
            }

            foreach (var s in Indexes)
            {
                if (s.Unique)
                {
                    ok = true;
                    foreach (var segment in s.Segments)
                    {
                        if (!equalToColumnsInFilter.Contains(segment.Column))
                        {
                            ok = false;
                            break;
                        }
                    }
                    if (ok)
                        return true;
                }
            }
            return false;
        }


        internal void _addActiveTransactionTo(ITransactionCollector collector, MonitoredDatabaseClient monitorClient)
        {
            if (_dataProvider.SupportsTransactions)
            {

                new MonitoredDatabaseRunnerClass(monitorClient, this).RunQuery(
                    new BeginTransactionOperation(collector, _dataProvider), false);
            }
        }

        class BeginTransactionOperation : RunMonitoredCommand
        {
            ITransactionCollector _collector;
            IEntityDataProvider _dataProvider;

            public BeginTransactionOperation(ITransactionCollector collector, IEntityDataProvider dataProvider)
            {
                _collector = collector;
                _dataProvider = dataProvider;
            }

            public void Run()
            {
                _collector.Add(_dataProvider.BeginTransaction());
            }
        }

        internal void AddJoinTo(JoinAdderDelegate joiner)
        {
            joiner(this);
        }

        internal virtual void _CallMeForEachTransactionalEntity(TaskTransactionalEntitiesInfo andTellMeIfLocksAreOn)
        {
            if (_dataProvider.SupportsTransactions)
                andTellMeIfLocksAreOn.IHaveTransactions(AllowRowLocking, _dataProvider.RequiresTransactionForLocking);

        }

        internal void _selectIfYouCan(ColumnBase p, Action<ColumnBase> select)
        {
            _ColumnsCollection.SelectIfYouCan(p, select);

        }
        internal void SelectAllColumns(Action<ColumnBase> selectColumn)
        {
            _ColumnsCollection.SelectAllColumns(selectColumn);

        }

        /// <summary>
        /// Automatically populates the columns of the enitity using reflection.

        /// </summary>
        /// <remarks>
        /// This method is automatically called when the entity is created.
        /// Override this method to add the columns manualy.
        /// Note that when you override this method, you should also call the <see cref="SetPrimaryKey"/> method, to set the primary key.
        /// </remarks>
        protected virtual void PopulateColumns()
        {
            StartPopColumns(this);
        }

        static Dictionary<Type, Action<Entity>> _entityDescriptors = new Dictionary<Type, Action<Entity>>();
        static void StartPopColumns(Entity e)
        {
            var type = e.GetType();

            Action<Entity> describeEntity;
            if (!_entityDescriptors.TryGetValue(type, out describeEntity))
            {
                lock (type)
                    lock (_entityDescriptors)
                        if (!_entityDescriptors.TryGetValue(type, out describeEntity))
                        {
                            var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                            List<FieldInfo> primaryKeys = new List<FieldInfo>();
                            FieldInfo identity = null;

                            foreach (var info in fields)
                            {
                                object[] attributes = info.GetCustomAttributes(typeof(PrimaryKeyAttribute), false);
                                if (attributes.Length > 0)
                                {
                                    PrimaryKeyAttribute pk = attributes[0] as PrimaryKeyAttribute;
                                    if (pk != null)
                                    {
                                        if (pk.Identity)
                                        {
                                            if (identity != null)
                                                throw new Exception(
                                                    "There can be only one column defined as a primary key identity property");
                                            identity = info;
                                        }

                                        primaryKeys.Add(info);
                                    }
                                }
                            }
                            describeEntity =
                                delegate (Entity entityToDescribe)
                                {
                                    foreach (FieldInfo info in fields)
                                    {
                                        object o = info.GetValue(entityToDescribe);
                                        ColumnBase prop = o as ColumnBase;
                                        if (prop != null)
                                        {
                                            if (string.IsNullOrEmpty(prop.Name))
                                                prop.Name = info.Name;
                                            entityToDescribe.Columns.Add(prop);
                                        }
                                        else
                                        {
                                            var sort = o as Sort;
                                            if (sort != null)
                                            {
                                                if (string.IsNullOrEmpty(sort.Name))
                                                    sort.Name = info.Name;
                                                entityToDescribe.Indexes.Add(sort);
                                            }
                                        }
                                    }
                                    if (identity != null)
                                    {
                                        var p = identity.GetValue(entityToDescribe) as ColumnBase;
                                        entityToDescribe.IdentityColumn = p;
                                    }

                                    {
                                        List<ColumnBase> pkColumns = new List<ColumnBase>();
                                        foreach (var key in primaryKeys)
                                        {
                                            pkColumns.Add(key.GetValue(entityToDescribe) as ColumnBase);
                                        }
                                        if (pkColumns.Count > 0)
                                            entityToDescribe.SetPrimaryKey(pkColumns.ToArray());
                                    }
                                };
                            _entityDescriptors.Add(type, describeEntity);
                        }
            }
            describeEntity(e);


        }


        internal void SendMandatoryColumnsTo(Action<ColumnBase> to)
        {
            foreach (ColumnBase column in _PrimaryKeyColumns)
            {
                to(column);
            }
            if (_identityColumn != null)
                to(_identityColumn);
            var x = GetMandatoryColumns();
            if (x != null && x.Length > 0)
            {
                for (int i = 0; i < x.Length; i++)
                {
                    to(x[i]);
                }
            }
        }
        protected virtual ColumnBase[] GetMandatoryColumns()
        {
            return null;
        }

        /// <summary>
        /// Checks if the <This/> exists in the data provider.
        /// </summary>
        /// <returns></returns>
        public bool Exists()
        {
            return _dataProvider.Contains(this);
        }

        /*/// <summary>
        /// Sums the values in the specified <paramref name="column"/> according to the specified <paramref name="where"/>
        /// </summary>
        /// <param name="column">The column who's values are to be summed</param>
        /// <param name="where">The filter that will determine which rows will be included in this operation</param>
        /// <returns></returns>
        public Number Sum(ColumnBase column, FilterBase where)
        {
            return _dataProvider.Sum(this, column, where.GetFilterCondition(), GenerateTableName(""));
        }*/
        /// <summary>
        /// Returns the number of rows that exist in the <see cref="DataProvider"/>
        /// </summary>
        /// <returns>The number of rows</returns>
        public long CountRows()
        {
            return _dataProvider.CountRows(this);
        }

        /// <summary>
        /// Instructs the <see cref="DataProvider"/> to drop this <This/>
        /// </summary>
        public void Drop()
        {
            _dataProvider.Drop(this);
        }
        /// <summary>
        /// Instructs the <see cref="DataProvider"/> to truncate this <This/>
        /// </summary>
        public void Truncate()
        {
            _dataProvider.Truncate(this);
        }

        internal IRowsSource InternalGetRowSource()
        {
            return _source;
        }


        void TransactionProvider.AddActiveTransactionTo(ITransactionCollector collector, MonitoredDatabaseClient monitorClient)
        {
            _addActiveTransactionTo(collector, monitorClient);
        }

        void TransactionProvider.CallMeIfYouHaveTransactions(TaskTransactionalEntitiesInfo andTellMeIfLocksAreOn)
        {
            _CallMeForEachTransactionalEntity(andTellMeIfLocksAreOn);

        }


        internal bool _inTask = false;

        Func<bool> _useOptimisticConcurrency = () => false;
        internal void StartTask(Func<bool> useOptimisticConcurrency, Action<Action> addActionToBeCAlledWhenTaskEnds, MonitoredDatabaseClient monitor, Func<IRowsSource, IRowsSource> wrapRowsSource)
        {
            CheckIfEntityIsUsed();
            addActionToBeCAlledWhenTaskEnds(() => DisposeSource(monitor));
            CreateSource(monitor, wrapRowsSource);
            _inTask = true;
            _useOptimisticConcurrency = useOptimisticConcurrency;
            addActionToBeCAlledWhenTaskEnds(delegate () { _inTask = false; _useOptimisticConcurrency = () => false; });
        }

        void CheckIfEntityIsUsed()
        {
            if (_inTask)
                throw new NotSupportedException(
                    string.Format(
                        "The entity {0} is already used within an active task, you cannot use the same entity instance in more than one task",
                        this));
        }




        void SelectionVerifier.SelectIfYouCan(ColumnBase p, Action<ColumnBase> select)
        {
            _selectIfYouCan(p, select);
        }

        void SelectionVerifier.SendMandatoryColumnsTo(Action<ColumnBase> to)
        {
            SendMandatoryColumnsTo(to);
        }


        internal void YouWereAddedToATask()
        {
            CheckIfEntityIsUsed();
        }
        public bool ReadOnly { get; set; }
        internal void AboutToUpdate()
        {
            if (ReadOnly)
                throw new DatabaseErrorException(DatabaseErrorType.ReadOnlyEntityUpdate,
                                                 DatabaseErrorHandlingStrategy.Rollback);
        }

        internal void PerformDuplicateIndexChecks(ColumnBase currentColumn, DuplicateIndexCheckHelper helper)
        {
            if (CheckDuplicateIndex)
            {
                foreach (var index in Indexes)
                {
                    if (index.Unique)
                    {
                        bool wasChange = false;
                        bool isCurrentColumn = false;
                        bool identityBasedIndex = false;
                        foreach (var s in index.Segments)
                        {
                            if (s.Column == IdentityColumn)
                            {
                                identityBasedIndex = true;
                                break;
                            }
                            if (s.Column == currentColumn)
                                isCurrentColumn = true;
                            if (helper.PerformDuplicateCheckOn(s.Column))
                                wasChange = true;
                        }
                        if (wasChange && (isCurrentColumn || currentColumn == null) && !identityBasedIndex)
                            helper.CheckDuplicateIndex(this, index);
                    }

                }
            }

        }

        internal void PerformActualDuplicateIndexCheck(MonitoredDatabaseClient monitor, Sort sort)
        {
            var m = new MonitoredDatabaseRunnerClass(monitor, this);
            var f = new FilterCollection();
            foreach (var seg in sort.Segments)
            {
                seg.Column.AddEqualToValueFilterTo(f);
            }
            using (var rs = _dataProvider.ProvideRowsSource(this))
                m.RunQuery(new DuplicateIndexCheckCommand(new FilterConditionBridgeToIFilter(f, this, false), rs, sort), false);
        }
        class DuplicateIndexCheckCommand : RunMonitoredCommand
        {
            IFilter _filter;
            IRowsSource _source;
            Sort _sort;

            public DuplicateIndexCheckCommand(IFilter filter, IRowsSource source, Sort sort)
            {
                _filter = filter;
                _source = source;
                _sort = sort;
            }

            public void Run()
            {
                using (var x = _source.ExecuteCommand(new[] { _sort.Segments[0].Column }, _filter, _sort, true, true, false))
                {
                    if (x.Read())

                        throw new DatabaseErrorException(DatabaseErrorType.DuplicateIndex);
                }
            }
        }

        public virtual void ClearRelationCache()
        {
            _cacheStorage.ClearCache();
        }


        internal bool InternalReuseSelectResultOnPaging()
        {
            return _cached || _reuseSelectResultOnPaging;
        }

        internal void InternalAfterDisplayForm(MonitoredDatabaseClient monitor)
        {
            new MonitoredDatabaseRunnerClass(monitor, this).RunQuery(
                    new AfterDisplayFormCommand(this), false);
            AfterDisplayForm();
        }
        protected virtual void AfterDisplayForm()
        { }
        class AfterDisplayFormCommand : RunMonitoredCommand
        {
            Entity _parent;


            public AfterDisplayFormCommand(Entity parent)
            {
                _parent = parent;

            }

            public void Run()
            {
                _parent.AfterDisplayForm();
            }
        }
    }

    class EntityOnSavingRowEventArgs : IEntityOnSavingRowEventArgs
    {
        public EntityOnSavingRowEventArgs(Activities a)
        {
            this.Activity = a;
        }
        public Activities Activity { get; private set; }
    }
    namespace Advanced
    {
        public interface IEntityOnSavingRowEventArgs
        {
            Activities Activity { get; }
        }
    }
}

