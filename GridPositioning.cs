
namespace WizardOfOz.Witch.Engine
{
    class GridPositioning
    {
        int _rowsInGrid;
        RowOrientedCursor _cursor;
        int _preferredIndex;
        bool _neverBelowPreferredIndex;
        public GridPositioning(int rowsInGrid, RowOrientedCursor cursor, int preferredIndex,bool neverBelowPreferredIndex)
        {
            _neverBelowPreferredIndex = neverBelowPreferredIndex;
            _rowsInGrid = rowsInGrid;
            _cursor = cursor;
            _preferredIndex = preferredIndex;
        }

        public void CalcParkOnIndex(System.Action<int> park)
        {
            int result = _preferredIndex;
            int loadedRows = 1;
            bool forwardFetchAttempted = false;
            if (result < _rowsInGrid - 1)
            {
                forwardFetchAttempted = true;
                _cursor.ResetToForwardCursor();
                while (loadedRows < _rowsInGrid && _cursor.MoveNext())
                {
                    loadedRows++;
                }
                if (!_neverBelowPreferredIndex && loadedRows + _preferredIndex < _rowsInGrid)
                {
                    result += _rowsInGrid - loadedRows - _preferredIndex;
                }
            }
            if (result > 0)
            {
                _cursor.ResetToBackwardCursor();
                int reversePosition = result;
                while (reversePosition > 0 && _cursor.MoveNext())
                {
                    reversePosition--;
                    loadedRows++;
                }
                if (reversePosition > 0)
                {
                    if (loadedRows < _rowsInGrid && !forwardFetchAttempted)
                    {
                        _cursor.ResetToForwardCursor();
                        while (loadedRows < _rowsInGrid && _cursor.MoveNext())
                        {
                            loadedRows++;
                            reversePosition++;
                        }
                    }
                    result -= reversePosition;
                }
            }

            park(result);
        }
    }
    interface RowOrientedCursor
    {
        void ResetToForwardCursor();
        void ResetToBackwardCursor();
        bool MoveNext();
        void RepositionToRow();
    }
}
