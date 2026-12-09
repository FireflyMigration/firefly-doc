using System;
using Firefly.Box.Data.DataProvider;
using System.Collections.Generic;
using System.Collections;


namespace Firefly.Box.Data.Advanced
{

    /// <summary>
    /// Rollsback the existing transaction
    /// </summary>
    /// <remarks>
    /// When this exception is thrown, all the tasks will abort until the task that initiated the trainsaction.</remarks>
    public class RollbackException : Exception
    {


        public RollbackException(bool recover)
        {
            _recover = recover;
        }
        bool _recover = false;
        public bool Recover
        {
            get { return _recover; }
        }
        public RollbackException(bool recover, string message, Exception innerException) : base(message, innerException)
        {
            _recover = recover;
        }
    }
    public class RowWasChangedHelper
    {
        System.Collections.Generic.List<Firefly.Box.Data.Advanced.RowWasChangedException.Info> _columns = new System.Collections.Generic.List<Firefly.Box.Data.Advanced.RowWasChangedException.Info>();



        internal void Add(ColumnBase column, object databaseValue, object inMemoryValue, bool changed)
        {
            _columns.Add(new Firefly.Box.Data.Advanced.RowWasChangedException.Info(column, databaseValue, inMemoryValue, changed));

        }
        public RowWasChangedException CreateExcpetion()
        {
            return new RowWasChangedException(ToString(), _columns.ToArray());
        }


        public override string ToString()
        {
            using (var sw = new System.IO.StringWriter())
            {
                sw.WriteLine("RowWasChangedException");
                sw.WriteLine("While locking the row, the following column values were found as difference since when the row was loaded.");
                sw.WriteLine("The changed columns are: ([Column]: [Value when row was loaded] <> [Value when row was locked]");
                foreach (var item in _columns)
                {
                    if (item.Changed)
                    {
                        sw.WriteLine(item.Column.Caption + " (" + item.Column.Name + "): " + (item.InMemoryValue ?? "") + " <> " + item.DatabaseValue ?? "");
                    }
                }
                return sw.ToString();
            }
        }

    }
    public class RowWasChangedException : Exception
    {

        private Info[] info;

        public RowWasChangedException(string message, Info[] info) : base(message)
        {
            this.info = info;
        }

        public Info[] ColumnValues { get { return info; } }
        public class Info
        {
            public readonly ColumnBase Column;
            public readonly object DatabaseValue;
            public readonly object InMemoryValue;
            public bool Changed;
            internal Info(ColumnBase parent, object databaseValue, object inMemoryValue, bool changed)
            {
                Column = parent;
                DatabaseValue = databaseValue;
                InMemoryValue = inMemoryValue;
                this.Changed = changed;
            }
        }
    }

    public class AbortAllTasksException : Exception
    {
        public AbortAllTasksException(Exception innerException) : base(innerException.Message, innerException)
        {
        }
    }
    public class AbortTaskException : Exception
    {
        public AbortTaskException(Exception innerException)
            : base(innerException.Message, innerException)
        {
        }
    }




}