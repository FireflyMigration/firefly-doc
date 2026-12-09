using System;
using System.Collections.Generic;
using System.Data.SqlTypes;
using System.Text;
using Firefly.Box;
using Firefly.Box.Advanced;

namespace WizardOfOz.Witch.Engine
{
    interface Row
    {
        void Update();
        void Delete();
        void DoUpdateOrInsertOnSavingRow();
        void DoDeleteOnSavingRow();
    }
    interface ActivityStrategy
    {
        void UpdateRowToDatabase(Row row);
        bool DoForceDelete { get; }
        void CreateNewRow(bool allowInsertInUpdateMode, Func<bool> allowInsert, CreateNewRowAndChangeActivityTo createNewRowAfterCurrentPosition, Action cannotCreateRow);
        bool UseEmptyDataView();
        bool DoLocate();
        ActivityStrategy GetStatusForExistingRow();
        void AffectUI(FormForUIController ui);
        void EnableRowActions(Action<bool> enableInsertRow, Action<bool> enableDeleteRow, Action<bool> enableDitto, bool enableInsertRowWhileInsertInUpdate);
        Activities GetMode();
        bool AllowsEditing();
        bool InitialActivityIsLegal(TaskType taskType);
        Number EvaluateCurrentValue(Func<Number> evaluateExpression);
        Number EvaluateOriginalValue(Func<Number> evaluateExpression);
        bool IsNewRow();
        void NoRowsFound(Action insertNewRow, Action<Action<Action>> switchToInsertIfAllowed);
        bool AllowInsert(bool allowInsertInUpdateActivity, bool allowInsert);
        bool IsInsertActivityOrUpdateInInsert();
        bool AllowMovingToExistingRowAfterUndo(Func<bool> updateAllowed);
        bool StayOnNewRowAfterUndo();
        void ReplaceActivityWithActivityOfParent(Action replace);
        bool SuppressCreationOfRowsByRelations();
    }

    delegate void CreateNewRowAndChangeActivityTo(ActivityStrategy thisActivity);

    class UpdateActivity : ActivityStrategy
    {
        public void UpdateRowToDatabase(Row row)
        {
            row.Update();
        }
        public bool DoForceDelete
        {
            get { return true; }
        }
        public void CreateNewRow(bool allowInsertInUpdateMode, Func<bool> allowInsert, CreateNewRowAndChangeActivityTo createNewRowAfterCurrentPosition, Action cannotCreateRow)
        {
            if (allowInsertInUpdateMode && allowInsert())
                createNewRowAfterCurrentPosition(new InsertInUpdateActivity());
            else
                cannotCreateRow();
        }

        public bool UseEmptyDataView()
        {
            return false;
        }

        public bool DoLocate()
        {
            return true;
        }

        public ActivityStrategy GetStatusForExistingRow()
        {
            return this;
        }

        public void AffectUI(FormForUIController ui)
        {
            ui.SetBrowseState(false);
        }

        public void EnableRowActions(Action<bool> enableInsertRow, Action<bool> enableDeleteRow, Action<bool> enableDitto, bool enableInsertRowWhileInsertInUpdate)
        {
            enableDeleteRow(true);
            enableInsertRow(true);
            enableDitto(false);
        }

        public bool RefreshGridRowAfterLeavingIt()
        {
            return true;
        }

        public Activities GetMode()
        {
            return _activity;
        }
        Activities _activity = Activities.Update;

        public bool AllowsEditing()
        {
            return true;
        }

        public bool InitialActivityIsLegal(TaskType taskType)
        {
            return taskType.UpdateInitialActivityAllowed();
        }

        public Number EvaluateCurrentValue(Func<Number> evaluateExpression)
        {
            return evaluateExpression();
        }

        public Number EvaluateOriginalValue(Func<Number> evaluateExpression)
        {
            return evaluateExpression();

        }

        public void WhenParking(bool whenNoRowsSwitchToInsert, Action findRowWithoutCreatingNewRows,
                                Action findRowsAndCreateNewRowWhenNoMoreRows)
        {
            if (whenNoRowsSwitchToInsert)
                findRowsAndCreateNewRowWhenNoMoreRows();
            else
                findRowWithoutCreatingNewRows();
        }

        public bool WhenNoRowsTryToCreateOne(bool switchToInsertWhenNoRows)
        {
            return switchToInsertWhenNoRows;
        }

        public bool IsNewRow()
        {
            return false;
        }

        public void NoRowsFound(Action insertNewRow, Action<Action<Action>> switchToInsertIfAllowed)
        {
            switchToInsertIfAllowed(
                action =>
                {
                    _activity = Activities.Insert;
                    try { action(); }
                    finally
                    {
                        _activity = Activities.Update;
                    }
                });
        }

        public bool AllowInsert(bool allowInsertInUpdateActivity, bool allowInsert)
        {
            return allowInsertInUpdateActivity && allowInsert;
        }

        public bool IsInsertActivityOrUpdateInInsert()
        {
            return false;
        }

        public bool AllowMovingToExistingRowAfterUndo(Func<bool> updateAllowed)
        {
            return updateAllowed();
        }

        public bool StayOnNewRowAfterUndo()
        {
            return false;
        }

        public void ReplaceActivityWithActivityOfParent(Action replace)
        {
        }

        public bool SuppressCreationOfRowsByRelations()
        {
            return false;
        }
    }
    class InsertInUpdateActivity : ActivityStrategy
    {
        public bool SuppressCreationOfRowsByRelations()
        {
            return false;
        }
        InsertActivity _insert = new InsertActivity();

        public void UpdateRowToDatabase(Row row)
        {
            _insert.UpdateRowToDatabase(row);
        }

        public void CreateNewRow(bool allowInsertInUpdateMode, Func<bool> allowInsert, CreateNewRowAndChangeActivityTo createNewRowAfterCurrentPosition, Action cannotCreateRow)
        {
            if (allowInsertInUpdateMode && allowInsert())
                createNewRowAfterCurrentPosition(new InsertInUpdateActivity());
            else
                cannotCreateRow();
        }

        public bool UseEmptyDataView()
        {
            return false;
        }

        public bool DoLocate()
        {
            return _insert.DoLocate();
        }

        public ActivityStrategy GetStatusForExistingRow()
        {
            return new UpdateActivity();
        }

        public void AffectUI(FormForUIController ui)
        {
            _insert.AffectUI(ui);
        }

        public void EnableRowActions(Action<bool> enableInsertRow, Action<bool> enableDeleteRow, Action<bool> enableDitto, bool enableInsertRowWhileInsertInUpdate)
        {
            _insert.EnableRowActions((enableInsertRow1) => enableInsertRow(enableInsertRow1 && enableInsertRowWhileInsertInUpdate), enableDeleteRow, enableDitto, true);
        }

        public Activities GetMode()
        {
            return _insert.GetMode();
        }

        public bool AllowsEditing()
        {
            return _insert.AllowsEditing();
        }

        public bool InitialActivityIsLegal(TaskType taskType)
        {
            return _insert.InitialActivityIsLegal(taskType);
        }

        public Number EvaluateCurrentValue(Func<Number> evaluateExpression)
        {
            return _insert.EvaluateCurrentValue(evaluateExpression);
        }

        public Number EvaluateOriginalValue(Func<Number> evaluateExpression)
        {
            return _insert.EvaluateOriginalValue(evaluateExpression);
        }

        public bool IsNewRow()
        {
            return true;
        }

        public void NoRowsFound(Action insertNewRow, Action<Action<Action>> switchToInsertIfAllowed)
        {
            _insert.NoRowsFound(insertNewRow, switchToInsertIfAllowed);
        }

        public bool AllowInsert(bool allowInsertInUpdateActivity, bool allowInsert)
        {
            return _insert.AllowInsert(allowInsertInUpdateActivity, allowInsert);
        }

        public bool IsInsertActivityOrUpdateInInsert()
        {
            return false;
        }

        public bool AllowMovingToExistingRowAfterUndo(Func<bool> updateAllowed)
        {
            return _insert.AllowMovingToExistingRowAfterUndo(updateAllowed);
        }

        public bool StayOnNewRowAfterUndo()
        {
            return false;
        }

        public void ReplaceActivityWithActivityOfParent(Action replace)
        {
        }

        public bool DoForceDelete
        {
            get { return _insert.DoForceDelete; }
        }
    }

    class DeleteActivity : ActivityStrategy
    {
        public bool SuppressCreationOfRowsByRelations()
        {
            return true ;
        }
        public void UpdateRowToDatabase(Row row)
        {
            row.Delete();
        }
        public bool DoForceDelete
        {
            get { return false; }
        }
        public void CreateNewRow(bool allowInsertInUpdateMode, Func<bool> allowInsert, CreateNewRowAndChangeActivityTo createNewRowAfterCurrentPosition, Action cannotCreateRow)
        {
            cannotCreateRow();
        }

        public bool UseEmptyDataView()
        {
            return false;
        }

        public bool DoLocate()
        {
            return false;
        }

        public ActivityStrategy GetStatusForExistingRow()
        {
            return this;
        }

        public void AffectUI(FormForUIController _mainForm)
        {
        }

        public void EnableRowActions(Action<bool> enableInsertRow, Action<bool> enableDeleteRow, Action<bool> enableDitto, bool enableInsertRowWhileInsertInUpdate)
        {
            enableDeleteRow(true);
            enableInsertRow(false);
            enableDitto(false);
        }

        public Activities GetMode()
        {
            return _activity;
        }
        Activities _activity = Activities.Delete;

        public bool AllowsEditing()
        {
            return true;
        }

        public bool InitialActivityIsLegal(TaskType taskType)
        {
            return taskType.DeleteInitialActivityAllowed();
        }

        public Number EvaluateCurrentValue(Func<Number> evaluateExpression)
        {
            return 0;
        }

        public Number EvaluateOriginalValue(Func<Number> evaluateExpression)
        {
            return evaluateExpression();
        }

        public bool IsNewRow()
        {
            return false;
        }

        public void NoRowsFound(Action insertNewRow, Action<Action<Action>> switchToInsertIfAllowed)
        {
        }

        public bool AllowInsert(bool allowInsertInUpdateActivity, bool allowInsert)
        {
            return false;
        }

        public bool IsInsertActivityOrUpdateInInsert()
        {
            return false;
        }

        public bool AllowMovingToExistingRowAfterUndo(Func<bool> updateAllowed)
        {
            return true;
        }

        public bool StayOnNewRowAfterUndo()
        {
            return false;
        }

        public void ReplaceActivityWithActivityOfParent(Action replace)
        {
        }
    }
    class InsertActivity : ActivityStrategy
    {
        public bool SuppressCreationOfRowsByRelations()
        {
            return false;
        }
        public InsertActivity()
        {

        }
        public void UpdateRowToDatabase(Row row)
        {
            row.Update();
        }
        public bool DoForceDelete { get { return false; } }
        public void CreateNewRow(bool allowInsertInUpdateMode, Func<bool> allowInsert, CreateNewRowAndChangeActivityTo createNewRowAfterCurrentPosition, Action cannotCreateRow)
        {
            if (allowInsert())
                createNewRowAfterCurrentPosition(this);
            else
                cannotCreateRow();
        }

        public bool UseEmptyDataView()
        {
            return true;
        }

        public bool DoLocate()
        {
            return false;
        }

        public ActivityStrategy GetStatusForExistingRow()
        {
            return new UpdateInInsertActivity();
        }

        public void AffectUI(FormForUIController ui)
        {
            ui.SetBrowseState(false);
        }

        public void EnableRowActions(Action<bool> enableInsertRow, Action<bool> enableDeleteRow, Action<bool> enableDitto, bool enableInsertRowWhileInsertInUpdate)
        {
            enableDeleteRow(false);
            enableInsertRow(true);
            enableDitto(true);
        }

        public bool RefreshGridRowAfterLeavingIt()
        {
            return true;
        }

        public Activities GetMode()
        {
            return Activities.Insert;
        }

        public bool AllowsEditing()
        {
            return true;
        }

        public bool InitialActivityIsLegal(TaskType taskType)
        {
            return taskType.InsertInitialActivityAllowed();
        }

        public Number EvaluateCurrentValue(Func<Number> evaluateExpression)
        {
            return evaluateExpression();
        }

        public Number EvaluateOriginalValue(Func<Number> evaluateExpression)
        {
            return 0;
        }

        public bool WhenNoRowsTryToCreateOne(bool switchToInsertWhenNoRows)
        {
            return true;
        }

        public bool IsNewRow()
        {
            return true;
        }

        public void NoRowsFound(Action insertNewRow, Action<Action<Action>> switchToInsertIfAllowed)
        {
            insertNewRow();
        }

        public bool AllowInsert(bool allowInsertInUpdateActivity, bool allowInsert)
        {
            return true;
        }

        public bool IsInsertActivityOrUpdateInInsert()
        {
            return true;
        }

        public bool AllowMovingToExistingRowAfterUndo(Func<bool> updateAllowed)
        {
            return updateAllowed();
        }

        public bool StayOnNewRowAfterUndo()
        {
            return true;
        }

        public void ReplaceActivityWithActivityOfParent(Action replace)
        {
        }

        class UpdateInInsertActivity : ActivityStrategy
        {
            UpdateActivity _update = new UpdateActivity();
            public bool SuppressCreationOfRowsByRelations()
            {
                return false;
            }

            public void UpdateRowToDatabase(Row row)
            {
                _update.UpdateRowToDatabase(row);
            }

            public void CreateNewRow(bool allowInsertInUpdateMode, Func<bool> allowInsert, CreateNewRowAndChangeActivityTo createNewRowAfterCurrentPosition, Action cannotCreateRow)
            {
                _activity = Activities.Insert;
                if (allowInsert())
                    createNewRowAfterCurrentPosition(new InsertActivity());
                else
                {
                    cannotCreateRow();
                    _activity = Activities.Update;
                }
            }

            public bool UseEmptyDataView()
            {
                return true;
            }

            public bool DoLocate()
            {
                return _update.DoLocate();
            }

            public ActivityStrategy GetStatusForExistingRow()
            {
                return this;
            }

            public void AffectUI(FormForUIController ui)
            {
                _update.AffectUI(ui);
            }

            public void EnableRowActions(Action<bool> enableInsertRow, Action<bool> enableDeleteRow, Action<bool> enableDitto, bool enableInsertRowWhileInsertInUpdate)
            {
                _update.EnableRowActions(enableInsertRow, enableDeleteRow, enableDitto, enableInsertRowWhileInsertInUpdate);
            }

            public Activities GetMode()
            {
                return _activity;
            }
            Activities _activity = Activities.Update;

            public bool AllowsEditing()
            {
                return _update.AllowsEditing();
            }

            public bool InitialActivityIsLegal(TaskType taskType)
            {
                return _update.InitialActivityIsLegal(taskType);
            }

            public Number EvaluateCurrentValue(Func<Number> evaluateExpression)
            {
                return _update.EvaluateCurrentValue(evaluateExpression);
            }

            public Number EvaluateOriginalValue(Func<Number> evaluateExpression)
            {
                return _update.EvaluateOriginalValue(evaluateExpression);
            }

            public bool IsNewRow()
            {
                return false;
            }

            public void NoRowsFound(Action insertNewRow, Action<Action<Action>> switchToInsertIfAllowed)
            {
                switchToInsertIfAllowed(
                    action =>
                    {
                        _activity = Activities.Insert;
                        try { action(); }
                        finally
                        {
                            _activity = Activities.Update;
                        }
                    });
            }

            public bool AllowInsert(bool allowInsertInUpdateActivity, bool allowInsert)
            {
                return true;
            }

            public bool IsInsertActivityOrUpdateInInsert()
            {
                return true;
            }

            public bool AllowMovingToExistingRowAfterUndo(Func<bool> updateAllowed)
            {
                return _update.AllowMovingToExistingRowAfterUndo(updateAllowed);
            }

            public bool StayOnNewRowAfterUndo()
            {
                return true;
            }

            public void ReplaceActivityWithActivityOfParent(Action replace)
            {
            }

            public bool DoForceDelete
            {
                get { return _update.DoForceDelete; }
            }
        }
    }
    class BrowseActivity : ActivityStrategy
    {
        public bool SuppressCreationOfRowsByRelations()
        {
            return false;
        }
        public void UpdateRowToDatabase(Row row)
        {
            row.Update();
        }

        public bool DoForceDelete
        {
            get { return true; }
        }

        public void CreateNewRow(bool allowInsertInUpdateMode, Func<bool> allowInsert, CreateNewRowAndChangeActivityTo createNewRowAfterCurrentPosition, Action cannotCreateRow)
        {
            cannotCreateRow();
        }

        public bool UseEmptyDataView()
        {
            return false;
        }

        public bool DoLocate()
        {
            return true;
        }

        public ActivityStrategy GetStatusForExistingRow()
        {
            return this;
        }

        public void AffectUI(FormForUIController ui)
        {
            ui.SetBrowseState(true);
        }

        public void EnableRowActions(Action<bool> enableInsertRow, Action<bool> enableDeleteRow, Action<bool> enableDitto, bool enableInsertRowWhileInsertInUpdate)
        {
            enableDeleteRow(false);
            enableInsertRow(false);
            enableDitto(false);
        }

        public Activities GetMode()
        {
            return _activity;
        }

        Activities _activity = Activities.Browse;

        public bool AllowsEditing()
        {
            return false;
        }

        public bool InitialActivityIsLegal(TaskType taskType)
        {
            return taskType.BrowseInitialActivityAllowed();
        }

        public Number EvaluateCurrentValue(Func<Number> evaluateExpression)
        {
            return evaluateExpression();
        }

        public Number EvaluateOriginalValue(Func<Number> evaluateExpression)
        {
            return evaluateExpression();
        }

        public bool IsNewRow()
        {
            return false;
        }

        public void NoRowsFound(Action insertNewRow, Action<Action<Action>> switchToInsertIfAllowed)
        {
            switchToInsertIfAllowed(
                action =>
                {
                    _activity = Activities.Insert;
                    try { action(); }
                    finally
                    {
                        _activity = Activities.Browse;
                    }
                });
        }

        public bool AllowInsert(bool allowInsertInUpdateActivity, bool allowInsert)
        {
            return false;
        }

        public bool IsInsertActivityOrUpdateInInsert()
        {
            return false;
        }

        public bool AllowMovingToExistingRowAfterUndo(Func<bool> updateAllowed)
        {
            return true;
        }

        public bool StayOnNewRowAfterUndo()
        {
            return false;
        }

        public void ReplaceActivityWithActivityOfParent(Action replace)
        {
        }
    }

    class AsParentActivity : ActivityStrategy
    {
        public bool SuppressCreationOfRowsByRelations()
        {
            return false;
        }
        public bool DoForceDelete
        {
            get { throw new NotImplementedException(); }
        }

        public void AffectUI(FormForUIController ui)
        {
            throw new NotImplementedException();
        }

        public bool AllowInsert(bool allowInsertInUpdateActivity, bool allowInsert)
        {
            throw new NotImplementedException();
        }

        public bool AllowMovingToExistingRowAfterUndo(Func<bool> updateAllowed)
        {
            throw new NotImplementedException();
        }

        public bool AllowsEditing()
        {
            throw new NotImplementedException();
        }

        public void CreateNewRow(bool allowInsertInUpdateMode, Func<bool> allowInsert, CreateNewRowAndChangeActivityTo createNewRowAfterCurrentPosition, Action cannotCreateRow)
        {
            throw new NotImplementedException();
        }

        public bool DoLocate()
        {
            throw new NotImplementedException();
        }

        public void EnableRowActions(Action<bool> enableInsertRow, Action<bool> enableDeleteRow, Action<bool> enableDitto, bool enableInsertRowWhileInsertInUpdate)
        {
            throw new NotImplementedException();
        }

        public Number EvaluateCurrentValue(Func<Number> evaluateExpression)
        {
            throw new NotImplementedException();
        }

        public Number EvaluateOriginalValue(Func<Number> evaluateExpression)
        {
            throw new NotImplementedException();
        }

        public Activities GetMode()
        {
            return Activities.AsParent;
        }

        public ActivityStrategy GetStatusForExistingRow()
        {
            throw new NotImplementedException();
        }

        public bool InitialActivityIsLegal(TaskType taskType)
        {
            throw new NotImplementedException();
        }

        public bool IsInsertActivityOrUpdateInInsert()
        {
            throw new NotImplementedException();
        }

        public bool IsNewRow()
        {
            throw new NotImplementedException();
        }

        public void NoRowsFound(Action insertNewRow, Action<Action<Action>> switchToInsertIfAllowed)
        {
            throw new NotImplementedException();
        }

        public void ReplaceActivityWithActivityOfParent(Action replace)
        {
            replace();
        }

        public bool StayOnNewRowAfterUndo()
        {
            throw new NotImplementedException();
        }

        public void UpdateRowToDatabase(Row row)
        {
            throw new NotImplementedException();
        }

        public bool UseEmptyDataView()
        {
            throw new NotImplementedException();
        }
    }
}