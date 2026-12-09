using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.DataAccess;


namespace Firefly.Box.Data.DataProvider
{
    public interface IEntityDataProvider : IDisposable
    {
        IRowsSource ProvideRowsSource(Entity entity);
        ITransaction BeginTransaction();
        bool SupportsTransactions { get; }
        bool RequiresTransactionForLocking { get; }

        bool Contains(Entity entity);
        long CountRows(Entity entity);
        void Drop(Entity entity);
        void Truncate(Entity entity);
    }
   
    

    public interface ITransaction
    {
        void Commit();
        void Rollback();
    }
    
    public interface IJoin
    {
        Entity Entity { get;}
        IFilter Where { get; }
        bool IsOuterJoin { get; }
    }

    public interface IRowsSource : IDisposable
    {
        IRowsProvider CreateReader(IEnumerable<ColumnBase> selectedColumns, IFilter where, Sort sort, IEnumerable<IJoin> joins, bool disableCache);
        IRowsReader ExecuteReader(IEnumerable<ColumnBase> selectedColumns, IFilter where, Sort sort, IEnumerable<IJoin> joins, bool lockAllRows);
        IRowsReader ExecuteCommand(IEnumerable<ColumnBase> selectedColumns, IFilter filter, Sort sort, bool firstRowOnly,bool shouldBeOnlyOneRowThatMatchesTheFilter,bool lockAllRows);
        IRow Insert(IEnumerable<ColumnBase> columns, IEnumerable<IValue> values, IRowStorage storage, IEnumerable<ColumnBase> selectedColumns);
        bool IsOrderBySupported(Sort sort);
    }
    public interface IRowsProvider
    {
        IRowsReader FromStart();
        IRowsReader From(IFilter filter, bool reverse);
        IRowsReader From(IRow row, bool reverse);
        IRowsReader FromEnd();
        IRowsReader After(IRow row, bool reverse);
        IRowsReader Find(IFilter filter, bool reverse);
    }
    
    
    public interface IRowsReader : IDisposable
    {
        bool Read();
        IRow GetRow(IRowStorage c);
        IRow GetJoinedRow(Entity e, IRowStorage c);
    }
   
    

    
 
    public interface IRowStorage
    {
        IValue GetValue(ColumnBase column);
        void SetValue(ColumnBase column, IValueLoader value);
        
    }
   
    public interface IRow
    {
        void Delete(bool verifyRowHasNotChangedSinceLoaded);
        void Update(IEnumerable<ColumnBase> columns, IEnumerable<IValue> values, bool verifyRowHasNotChangedSinceLoaded);
        void Lock();
        void ReloadData();

        bool IsEqualTo(IRow row);
        void Unlock();
    }
    
    public interface IValueLoader
    {
        bool IsNull();
        Number GetNumber();
        string GetString();
        DateTime GetDateTime();
        TimeSpan GetTimeSpan();
        bool GetBoolean();
        byte[] GetByteArray();
    }
    public interface IColumnStorageSrategy<T>
    {
        T LoadFrom(IValueLoader loader);
        void SaveTo(T value, IValueSaver saver);
    }
    public interface IValueSaver
    {
        void SaveInt(int value);
        void SaveDecimal(decimal value, byte precision, byte scale);
        void SaveString(string value, int length,bool fixedWidth);
        void SaveAnsiString(string value, int length,bool fixedWidth);
        void SaveNull();
        void SaveDateTime(DateTime value);
        void SaveEmptyDateTime();
        void SaveTimeSpan(TimeSpan value);
        void SaveBoolean(bool value);
        void SaveByteArray(byte[] value);
    }
    

    
    

    public interface IFilter
    {
        void AddTo(IFilterBuilder builder);
    }
    
    public interface IFilterBuilder
    {
        void AddBetween(ColumnBase column, IFilterItem from, IFilterItem to);
        void AddEqualTo(ColumnBase column, IFilterItem item);
        void AddDifferentFrom(ColumnBase column, IFilterItem item);
        void AddStartsWith(ColumnBase column, IFilterItem item);
        void AddGreaterOrEqualTo(ColumnBase column, IFilterItem item);
        void AddLessOrEqualTo(ColumnBase column, IFilterItem item);
        void AddLessThan(ColumnBase column, IFilterItem item);
        void AddGreaterThan(ColumnBase column, IFilterItem item);
        void AddWhere(string filterText, params IFilterItem[] formatItems);
        void AddOr(IFilter a, IFilter b);
        void AddTrueCondition();
        void AddLessOrEqualWithWildcard(TextColumn column, Text value, IFilterItem filterItem);
        
    }
    
    public interface IValue
    {
        void SaveTo(IValueSaver saver);
    }
    public interface IFilterItem
    {
        void SaveTo(IFilterItemSaver saver);
        bool IsAColumn();
    }
    public interface IFilterItemSaver : IValueSaver
    {
        void SaveColumn(ColumnBase column);
    }
    
    


    class DummyFilter : IFilter
    {
        public void AddTo(IFilterBuilder builder)
        {

        }
    }

   
    

    
    
    
    
    
    class DummyTransaction : ITransaction
    {
        public static DummyTransaction Instance = new DummyTransaction();

        public void Commit()
        {

        }

        public void Rollback()
        {

        }
    }
    class DummyTaskRowsSource : IRowsSource
    {
        public void Dispose()
        {

        }

        public IRowsProvider CreateReader(IEnumerable<ColumnBase> selectedColumns, IFilter where, Sort sort, IEnumerable<IJoin> joins, bool disableCache)
        {
            throw new InvalidOperationException("Task not started"); 
        }

        public IRowsReader ExecuteReader(IEnumerable<ColumnBase> selectedColumns, IFilter where, Sort sort, IEnumerable<IJoin> joins, bool lockAllRows)
        {
            throw new InvalidOperationException("Task not started");
        }

        public IRowsReader ExecuteCommand(IEnumerable<ColumnBase> selectedColumns, IFilter filter, Sort sort, bool firstRowOnly, bool shouldBeOnlyOneRowThatMatchesTheFilter, bool lockAllRows)
        {
            throw new InvalidOperationException("Task not started");
        }

        public IRow Insert(IEnumerable<ColumnBase> columns, IEnumerable<IValue> values, IRowStorage storage, IEnumerable<ColumnBase> selectedColumns)
        {
            throw new InvalidOperationException("Task not started");
        }

        public bool IsOrderBySupported(Sort sort)
        {
            throw new InvalidOperationException("Task not started");
        }
    }
    interface ITransactionCollector
    {
        void Add(ITransaction member);
    }

    public class DatabaseErrorException : Exception
    {
        DatabaseErrorType _errorType;
        DatabaseErrorHandlingStrategy _strategy;
        
        public DatabaseErrorException(DatabaseErrorType errorType,DatabaseErrorHandlingStrategy defaultStrategy):base((errorType.ToString()))
        {
            _errorType = errorType;
            _strategy = defaultStrategy;
        }

        public DatabaseErrorException(DatabaseErrorType errorType, Exception innerException)
            : this(errorType, innerException, DatabaseErrorHandlingStrategy.Throw)
        {
        }
        public DatabaseErrorException(DatabaseErrorType errorType, string message, Exception innerException, DatabaseErrorHandlingStrategy defaultStrategy)
            : base(message, innerException)
        {
            _errorType = errorType;
            _strategy = defaultStrategy;

        }
        public DatabaseErrorException(DatabaseErrorType errorType, Exception innerException, DatabaseErrorHandlingStrategy defaultStrategy)
            : this(errorType, innerException.Message, innerException, defaultStrategy)
        {
            

        }
        public DatabaseErrorException(DatabaseErrorType errorType):this(errorType,DatabaseErrorHandlingStrategy.Throw)
        {
        }

        public DatabaseErrorType ErrorType { get { return _errorType; } }

        internal DatabaseErrorEventArgs CreateErrorArgs(Entity entity,bool isUpdateOrInsert,int retries,DateTime start)
        {
            var x = _errorType;
            if (x == DatabaseErrorType.UnknownError && isUpdateOrInsert)
                x = DatabaseErrorType.DataChangeFailed;
            return new DatabaseErrorEventArgs(entity, x, _strategy, this,retries,start);
        }
    }
}
