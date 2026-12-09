using System;
using Firefly.Box;
using Firefly.Box.Data;

namespace WizardOfOz.Witch.DataAccess
{
    interface Cursor : System.IDisposable
    {
        bool MoveNext();
        bool MovePrevious();
    }
    interface ForCursor
    {
        bool PositionBeforeEndOfList();
        void Step();
        bool OnTheEdgeOfTheList();
        bool TryAddingRowToListAndReturnTrueIfSucceeded(DataProviderRow dataProviderRow);
        void SetPositionToByondEdgeOfList();
        bool PositionAfterBeginningOfList();
        void StepBack();
        bool MoveByondTheEdgeOfKnownData();
        bool Reversed();
        void SetPositionToBeforeBeginningOfList();
        bool ThereIsNothingBeyondTheEdgeOfKnownData();
    }
    class CursorClass : Cursor
    {
        Func<QueryResult> _getQueryResult;
        ForCursor _forCursor;
        QueryResult _source;

        public CursorClass(Func<QueryResult> getQueryResult, ForCursor forCursor)
        {
            _getQueryResult = getQueryResult;
            _forCursor = forCursor;
        }

        QueryResult GetSource()
        {
            if (_source == null)
            {
                try
                {
                    _source = _getQueryResult();
                }
                catch 
                {
                    _forCursor.SetPositionToByondEdgeOfList();
                    throw;
                }
            }
            return _source;
        }

        public bool MoveNext()
        {
            if (_forCursor.Reversed())
                return MoveAgainstDirection();
            else
                return MoveWithDirection();
        }

        bool MoveWithDirection()
        {
            if (_forCursor.PositionBeforeEndOfList())
            {
                _forCursor.Step();
                return true;
            }
            if (_forCursor.OnTheEdgeOfTheList())
            {
                while (GetSource().MoveNext())
                {
                    if (_forCursor.TryAddingRowToListAndReturnTrueIfSucceeded(GetSource().Current))
                        return true;
                }
                _forCursor.SetPositionToByondEdgeOfList();
                return false;
            }
            return false;
        }

        bool MoveAgainstDirection()
        {
            if (_forCursor.PositionAfterBeginningOfList())
            {
                _forCursor.StepBack();
                return true;
            }
            if (_forCursor.ThereIsNothingBeyondTheEdgeOfKnownData())
            {
                _forCursor.SetPositionToBeforeBeginningOfList();
                return false;
            }
            else
                return _forCursor.MoveByondTheEdgeOfKnownData();
        }

        public bool MovePrevious()
        {
            if (_forCursor.Reversed())
                return MoveWithDirection();
            else
                return MoveAgainstDirection();
        }

        public void Dispose()
        {
            if (_source != null)
                _source.Dispose();
        }
    }
}
