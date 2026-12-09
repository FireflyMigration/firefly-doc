using WizardOfOz.Witch.DataAccess;

namespace WizardOfOz.Witch.Engine
{
    interface CursorMover
    {
        bool Move(Cursor cursor, bool validCurrentRow);
        void MoveOne(GridParkedRow parkedRow);
        bool ShouldCreateANewRowIfAtEnd();
        CursorMover Reverse();
        CursorMover AfterRowWasDeleted();
        bool ShouldMoveBackOneRowAfterCurrentRowIsRemoved();
        CursorMover NewRowWasNotFoundWhereItWasSupposedToBe();
    }
    interface GridParkedRow
    {
        void MoveDownOne();
        void MoveUpOne();
    }

    class DoNotMoveTheFirstTime : CursorMover
    {
        CursorMover _decorated;
        bool _first = true;

        public DoNotMoveTheFirstTime(CursorMover decorated)
        {
            _decorated = decorated;
        }

        public bool Move(Cursor cursor, bool validCurrentRow)
        {
            if (_first && validCurrentRow)
            {
                _first = false;
                return true;
            }
            _first = false;
            return _decorated.Move(cursor, validCurrentRow);
        }

        public void MoveOne(GridParkedRow parkedRow)
        {
        }

        public bool ShouldCreateANewRowIfAtEnd()
        {
            return _decorated.ShouldCreateANewRowIfAtEnd();
        }

        public CursorMover Reverse()
        {
            return new DoNotMoveTheFirstTime(_decorated.Reverse());
        }

        public CursorMover AfterRowWasDeleted()
        {
            return this;
        }

        public bool ShouldMoveBackOneRowAfterCurrentRowIsRemoved()
        {
            return _decorated.ShouldMoveBackOneRowAfterCurrentRowIsRemoved();
        }

        public CursorMover NewRowWasNotFoundWhereItWasSupposedToBe()
        {
            return this;
        }
    }

    class RowsMovingBackwards : CursorMover
    {
        bool _whenNoRowsCreate;

        public RowsMovingBackwards(bool whenNoRowsCreate)
        {
            _whenNoRowsCreate = whenNoRowsCreate;
        }

        public bool Move(Cursor cursor, bool validCurrentRow)
        {
            return cursor.MovePrevious();
        }

        public void MoveOne(GridParkedRow parkedRow)
        {
            parkedRow.MoveUpOne();
        }

        public bool ShouldCreateANewRowIfAtEnd()
        {
            return false;
        }

        public CursorMover Reverse()
        {
            return new RowsMovingForward(_whenNoRowsCreate);
        }

        public CursorMover AfterRowWasDeleted()
        {
            return new DoNotMoveTheFirstTime(this);
        }

        public bool ShouldMoveBackOneRowAfterCurrentRowIsRemoved()
        {
            return false;
        }

        public CursorMover NewRowWasNotFoundWhereItWasSupposedToBe()
        {
            return this;
        }
    }
    class RowsMovingForward : CursorMover
    {
        bool _createRowWhenThereAreNoRows;

        public RowsMovingForward(bool createRowWhenThereAreNoRows)
        {
            _createRowWhenThereAreNoRows = createRowWhenThereAreNoRows;
        }

        public bool Move(Cursor cursor, bool validCurrentRow)
        {
            return cursor.MoveNext();
        }

        public void MoveOne(GridParkedRow parkedRow)
        {
            parkedRow.MoveDownOne();
        }

        public bool ShouldCreateANewRowIfAtEnd()
        {
            return _createRowWhenThereAreNoRows;
        }

        public CursorMover Reverse()
        {
            return new RowsMovingBackwards(_createRowWhenThereAreNoRows);
        }

        public CursorMover AfterRowWasDeleted()
        {
            return this;
        }

        public bool ShouldMoveBackOneRowAfterCurrentRowIsRemoved()
        {
            return true;
        }

        public CursorMover NewRowWasNotFoundWhereItWasSupposedToBe()
        {
            return new DoNotMoveTheFirstTime(new RowsMovingBackwards(false));
        }
    }
}
