using System;
using System.Collections.Generic;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.DataAccess.DataProviders;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;

namespace WizardOfOz.Witch.DataAccess
{
    interface Query
    {
        void AddJoin(Entity t, IEnumerable<ColumnBase> selectedColumns, FilterCondition joinFilter, LookupInAQuery lookup);
        void AddLeftOuterJoin(Entity t, IEnumerable<ColumnBase> selectedColumns, FilterCondition joinFilter, LookupInAQuery lookup);
        void Prepare(ApplyRowToColumnsForManualSort applyRowToColumns, Action notifyThisMayTakeLong, Firefly.Box.RowsProgressHandler sorting, bool donotFetchSort);
        void Construct(QueryConsumer client, ApplyRowToColumnsForManualSort applyRowToColumns, Firefly.Box.RowsProgressHandler sorting, bool donotFetchSort);
    }
    delegate void ApplyRowToColumnsForManualSort(DataProviderRow row, Action doOnColumnsOfRow);
    interface QueryConsumer
    {
        void UserResultProvider(QueryResultProvider provider);
        void UseQueryResult(ResetableQueryResult result, SubQueryResultProvider subQueryResultProvider);
    }

    delegate void ConsumeRows(
        Func<QueryResultProvider> getResultProvider,
        GetQueryResultDelegate getQueryResult,
        Func<CreateTemporaryNewRowDelegate> getCreateNewRow);

    delegate QueryResult GetQueryResultDelegate(bool allowLockAllRows);

    
    interface QueryResultProvider
    {
        QueryResult SubFilter(FilterCondition extraFilter);
        QueryResult FromStart();
        QueryResult From(DataProviderRow row, bool reverse);
        DataProviderRow CreateTemporaryNewRow();
        bool ProvidesInfiniteQueryResults();
        QueryResult AllRows(bool lockAllRows);
        
        QueryResult FromEnd();
        QueryResult After(DataProviderRow row, bool reverse);
        QueryResult FetchRowsThatMatchFilterOrAreAfterIt(FilterCondition filter, bool reverseParkOnRowOrder);
        QueryResult Preload();
    }

    interface SubQueryResultProvider
    {
        QueryResult SubFilter(FilterCondition extraFilter);
        DataProviderRow CreateTemporaryNewRow();
        QueryResult FetchRowsThatMatchFilterOrAreAfterIt(FilterCondition filter, bool reverseParkOnRowOrder);
        bool ProvidesInfiniteQueryResults();
    }

    class QueryResultProviderToSubQueryResultProvider : SubQueryResultProvider
    {
        QueryResultProvider _qrp;

        public QueryResultProviderToSubQueryResultProvider(QueryResultProvider qrp)
        {
            _qrp = qrp;
        }

        public QueryResult SubFilter(FilterCondition extraFilter)
        {
            return _qrp.SubFilter(extraFilter);
        }

        public DataProviderRow CreateTemporaryNewRow()
        {
            return _qrp.CreateTemporaryNewRow();
        }

        public QueryResult FetchRowsThatMatchFilterOrAreAfterIt(FilterCondition filter, bool reverseParkOnRowOrder)
        {
            return _qrp.FetchRowsThatMatchFilterOrAreAfterIt(filter, reverseParkOnRowOrder);
        }

        public bool ProvidesInfiniteQueryResults()
        {
            return _qrp.ProvidesInfiniteQueryResults();
        }
    }

    internal delegate DataProviderRow CreateTemporaryNewRowDelegate();
    
    interface QueryResult:IDisposable
    {
        bool MoveNext();
        DataProviderRow Current { get;}
    }
    
    interface ResetableQueryResult : IDisposable
    {
        bool MoveNext();
        DataProviderRow Current { get; }
        bool TryResetAndReturnFalseIfNotSupported();
        void RemoveRow(DataProviderRow row);
        void InsertRow(DataProviderRow row);
    }

    class ResettableQueryResultToQueryResult : QueryResult
    {
        ResetableQueryResult _x;

        public ResettableQueryResultToQueryResult(ResetableQueryResult x)
        {
            _x = x;
        }

        public void Dispose()
        {
            _x.Dispose();
        }

        public bool MoveNext()
        {
            return _x.MoveNext();
        }

        public DataProviderRow Current
        {
            get { return _x.Current; }
        }
    }
    
    class EmptyQueryResult : QueryResult, ResetableQueryResult
    {
        public bool MoveNext()
        {
            return false;
        }

        public DataProviderRow Current
        {
            get { throw new NotImplementedException(); }
        }

        public bool TryResetAndReturnFalseIfNotSupported()
        {
            return false;
        }

        public void RemoveRow(DataProviderRow row)
        {
        }

        public void InsertRow(DataProviderRow row)
        {
            
        }

        public void Dispose()
        {
        }
    }

    class QueryResultProviderForEmptyDataView : QueryResultProvider, SubQueryResultProvider
    {
        SubQueryResultProvider _provider;

        public QueryResultProviderForEmptyDataView(QueryResultProvider provider)
            : this(new QueryResultProviderToSubQueryResultProvider(provider))
        {
            
        }

        public QueryResultProviderForEmptyDataView(SubQueryResultProvider provider)
        {
            _provider = provider;
        }

        public QueryResult After(DataProviderRow row, bool reverse)
        {
            return new EmptyQueryResult();
        }

        public QueryResult AllRows(bool lockAllRows)
        {
            return new EmptyQueryResult();
        }
        public QueryResult Preload()
        {
            return new EmptyQueryResult();
        }

        public DataProviderRow CreateTemporaryNewRow()
        {
            return _provider.CreateTemporaryNewRow();
        }

        public QueryResult FetchRowsThatMatchFilterOrAreAfterIt(FilterCondition filter, bool reverseParkOnRowOrder)
        {
            return new EmptyQueryResult();
        }

        public QueryResult From(DataProviderRow row, bool reverse)
        {
            return new EmptyQueryResult();
        }

        public QueryResult FromEnd()
        {
            return new EmptyQueryResult();
        }

        public QueryResult FromStart()
        {
            return new EmptyQueryResult();
        }

        public bool ProvidesInfiniteQueryResults()
        {
            return _provider.ProvidesInfiniteQueryResults();
        }

        public QueryResult SubFilter(FilterCondition extraFilter)
        {
            return new EmptyQueryResult();
        }
    }


    class ListQueryResultProvider : CachedResult
    {
        List<DataProviderRow> _source=new List<DataProviderRow>();

        public ListQueryResultProvider()
        {
        }

        public ListQueryResultProvider(List<DataProviderRow> row)
        {
            _source = row;
        }


        class myQueryResult : QueryResult
        {
            IEnumerator<DataProviderRow> _enumerator;

            public myQueryResult(IEnumerator<DataProviderRow> enumerator)
            {
                _enumerator = enumerator;
            }

            public bool MoveNext()
            {
                return _enumerator.MoveNext();
            }

            public DataProviderRow Current
            {
                get { return _enumerator.Current; }
            }

            public void Dispose()
            {
            }
        }
        public QueryResult GetQueryResult()
        {
            return new myQueryResult(_source.GetEnumerator());

        }

        public CachedResult Add(DataProviderRow current)
        {
            _source.Add(current);
            return this;
        }
    }
    class SingleQueryResult : CachedResult
    {
        DataProviderRow _source;

        public SingleQueryResult(DataProviderRow source)
        {
            _source = source;
        }

        class myQueryResult : QueryResult
        {
            DataProviderRow _enumerator;
            bool _done=false;

            public myQueryResult(DataProviderRow enumerator)
            {
                _enumerator = enumerator;
            }

            public bool MoveNext()
            {
                if (_done)
                    return false;
                _done = true;
                return true;
                
            }

            public DataProviderRow Current
            {
                get { return _enumerator; }
            }

            public void Dispose()
            {
            }
        }
        public QueryResult GetQueryResult()
        {
            return new myQueryResult(_source);

        }

        public CachedResult Add(DataProviderRow current)
        {
            var r = new ListQueryResultProvider();
            r.Add(_source);
            return r.Add(current);
        }
    }
    class EmptyCachedResult : CachedResult
    {
        public static EmptyCachedResult Instanse = new EmptyCachedResult();

        class myQueryResult : QueryResult
        {
            public static myQueryResult Instanse = new myQueryResult();
            public bool MoveNext()
            {
                return false;

            }

            public DataProviderRow Current
            {
                get { return null; }
            }

            public void Dispose()
            {
            }
        }
        public QueryResult GetQueryResult()
        {
            return myQueryResult.Instanse;

        }

        public CachedResult Add(DataProviderRow current)
        {
            return new SingleQueryResult(current);
        }
    }

    interface CachedResult
    {
        QueryResult GetQueryResult();
        CachedResult Add(DataProviderRow current);
    }

    interface LookupQuery
    {
        void DoOnRows(UberFilter filter, Action<QueryResult> rows, bool supportWildCard,bool lockAllRows);
        DataProviderRow CreateTemporaryNewRow();
        void ClearCache();
        
        IdentifierProvider GetIdentifier();
        void AddColumnIfItsNotThere(ColumnBase column);
    }

    interface LookupInAQuery
    {
        void SetCurrentRow(DataProviderRow row,RowWasUpdatedToDBDelegate callWhenRowIsUpdatedToDB);
    }
    delegate void RowWasUpdatedToDBDelegate (DataProviderRow row);
    internal class DummyQuery : Query,QueryResult,QueryResultProvider
    {
        public QueryResult SubFilter(FilterCondition extraFilter)
        {
            return this;
        }

        public QueryResult FromStart()
        {
            return this;
        }

        public QueryResult From(DataProviderRow row, bool reverse)
        {
            return this;
        }

        DataProviderRow _current;
        public DataProviderRow CreateTemporaryNewRow()
        {
            return new DummyNewDataProviderRow();
        }

        public bool ProvidesInfiniteQueryResults()
        {
            return true;
        }

        public QueryResult AllRows(bool lockAllRows)
        {
            return this;
        }
        public QueryResult Preload()
        {
            return this;
        }

        public QueryResult FromEnd()
        {
            return this;
        }

        public QueryResult After(DataProviderRow row, bool reverse)
        {
            return this;
        }

        public QueryResult FetchRowsThatMatchFilterOrAreAfterIt(FilterCondition filter, bool reverseParkOnRowOrder)
        {
            return this;
        }

        public QueryResultProvider Reversed()
        {
            return this;
        }

        public void Construct(QueryConsumer client, ApplyRowToColumnsForManualSort a, Firefly.Box.RowsProgressHandler sorting, bool donotFetchSort)
        {
            client.UserResultProvider(this);
        }

        public DataProviderRow Current
        {
            get { return _current; }
        }

        public void Dispose()
        {
            
        }


        public bool MoveNext()
        {
            _current = DummyDataProviderRow.Instance;
            return true;
        }

        public void Reset()
        {
            
        }

        public void AddJoin(Entity t, IEnumerable<ColumnBase> selectedColumns, FilterCondition joinFilter, LookupInAQuery lookup)
        {
            throw new InvalidOperationException("cant add join to duumy query");
        }

        public void AddLeftOuterJoin(Entity t, IEnumerable<ColumnBase> selectedColumns, FilterCondition joinFilter, LookupInAQuery lookup)
        {
            throw new InvalidOperationException("cant add join to duumy query");
        }

        public void Prepare(ApplyRowToColumnsForManualSort applyRowToColumns, Action notifyThisMayTakeLong, Firefly.Box.RowsProgressHandler sorting, bool donotFetchSort)
        {
        }
    }

    class QueryResultToNotResetable : ResetableQueryResult
    {
        QueryResult _r = new DummyQuery();
        Func<QueryResult> _getQueryResult;

        public QueryResultToNotResetable(Func<QueryResult> getQueryResult)
        {
            _getQueryResult = getQueryResult;
            _r = _getQueryResult();
        }

        public void Dispose()
        {
            _r.Dispose();
        }

        public bool MoveNext()
        {
            return _r.MoveNext();
        }

        public DataProviderRow Current
        {
            get { return _r.Current; }
        }

        public bool TryResetAndReturnFalseIfNotSupported()
        {
            return false;
        }

        public void RemoveRow(DataProviderRow row)
        {
        }

        public void InsertRow(DataProviderRow row)
        {

        }
    }
}
