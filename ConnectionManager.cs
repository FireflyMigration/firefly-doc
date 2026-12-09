using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using Firefly.Box.Advanced;
using Firefly.Box.Data.DataProvider;

namespace WizardOfOz.Witch.DataAccess
{
    class ConnectionManager<type>
        where type : System.Data.IDbConnection
    {
        type __connection;
        bool _opened = false;

        public ConnectionManager(type _connection)
        {
            __connection = _connection;
        }

        type Instance
        {
            get
            {
                if (__connection.State != ConnectionState.Open)
                {
                    if (_opened)
                        throw new InvalidOperationException("The database connection is closed");
                    else
                    {
                        __connection.Open();
                        _opened = true;
                    }
                }
                return __connection;
            }
        }
        public void AddActiveTransactionTo(ITransactionCollector collector)
        {
            if (_currentTransaction == null)
            {
                _currentTransaction = new myTransactionMember(Instance.BeginTransaction(), this);
            }
            collector.Add(_currentTransaction);
        }
        public IDbCommand CreateCommand()
        {
            IDbCommand command = Instance.CreateCommand();
            command.CommandTimeout = 0;
            if (_currentTransaction != null)
                _currentTransaction.DecorateSqlCommand(command);
            return command;
            
        }
        myTransactionMember _currentTransaction;

        class myTransactionMember : ITransaction
        {
            IDbTransaction _trans;
            ConnectionManager<type> _parent;

            public myTransactionMember(IDbTransaction trans, ConnectionManager<type> parent)
            {
                _trans = trans;
                _parent = parent;
            }
            public void DecorateSqlCommand(IDbCommand command)
            {
                command.Transaction = _trans;
            }
            public void Commit()
            {
                _trans.Commit();
                _parent._currentTransaction = null;
            }
            public void Rollback()
            {
                _trans.Rollback();
                _parent._currentTransaction = null;
            }
        }

        public void Close()
        {
            __connection.Close();
        }
    }
}
