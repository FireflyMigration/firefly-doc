using System;
using System.Collections.Generic;

using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using EnvDTE;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.DataAccess;
using Firefly.Box.Doc;
using Firefly.Box.Engine;
using Firefly.Box.Flow;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UnderConstruction.Advanced;
using Firefly.Box.UnderConstruction.UI.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.UI;
using Cursor = WizardOfOz.Witch.DataAccess.Cursor;
using EventHandler = WizardOfOz.Witch.Engine.EventHandler;
using Filter = WizardOfOz.Witch.DataAccess.Filter;
using Form = Firefly.Box.UI.Form;
using Timer = Firefly.Box.Engine.Timer;


namespace Firefly.Box.Advanced
{
    public class CancelEventArgs
    {
        public bool Cancel { get; set; }
    }

    public delegate void CancelEventHandler(CancelEventArgs e);
    public class SavingRowEventArgs
    {
        public bool Cancel { get; set; }
        public bool CancelAndUndo { get; set; }
    }

    public delegate void SavingRowEventHandler(SavingRowEventArgs e);

    public enum KeepNewRowValuesVisibleAfterExit
    {
        No, Yes, IfRowWasEntered, Always
    }

    /// <summary>
    /// Provides options for the <see cref="UIController"/>.<see cref="UIController.SaveRowAndDo"/>
    /// </summary>
    public class UIOptions
    {
        Reloader _reloader;
        Action _defaultAction = delegate { };
        internal UIOptions(Reloader reloader)
        {
            _reloader = reloader;
            _defaultAction = delegate { _reloader.ParkOnPreviouslyParkedRow(false); };
            _tView = new TemplateView(reloader);
        }
        /// <summary>
        /// The <see cref="UIController"/> will reload all the data according to the specified <see cref="UIController.Where"/> and <see cref="UIController.OrderBy"/>
        /// </summary>
        public void ReloadData()
        {
            ReloadData(false);
        }

        /// <summary>
        /// The <see cref="UIController"/> will navigate to the first row that matches the <see cref="UIController.Where"/>. If the <see cref="UIController.StartFromLastRow"/> is set to true, it'll park on the last row that matches the <see cref="UIController.Where"/>
        /// </summary>
        public void GoToDefaultRow()
        {
            _reloader.ParkOnDefaultRow();
            _defaultAction = delegate { };
        }
        /// <summary>
        /// The <see cref="UIController"/> will navigate to the last row that matches the <see cref="UIController.Where"/>
        /// </summary>
        public void GoToLastRow()
        {
            _reloader.ParkOnLastRow();
            _defaultAction = delegate { };
        }
        /// <summary>
        /// The <see cref="UIController"/> will navigate to the first row that matches the <see cref="UIController.Where"/>
        /// </summary>
        public void GoToFirstRow()
        {
            _reloader.ParkOnFirstRow();
            _defaultAction = delegate { };
        }
        /// <summary>
        /// The <see cref="UIController"/> will try to return to the row on which it parked, before the <see cref="UIController.SaveRowAndDo"/> was called
        /// </summary>
        public void GoToPreviouslyParkedRow()
        {
            _reloader.ParkOnPreviouslyParkedRow(false);
            _defaultAction = delegate { };
        }
        /// <summary>
        /// The <see cref="UIController"/> will navigate to the first row according to the: 
        /// <see cref="UIController.StartOnRowWhere"/> and <see cref="UIController.StartFromLastRow"/>
        /// </summary>
        public void GoToRowAccordingToStartOnRowWhere()
        {
            _reloader.RefreshParkFilter();
            _reloader.ParkOnRowAccordingToParkFilter(true);
            _defaultAction = delegate { };
        }
        /// <summary>
        /// The <see cref="UIController"/> will park on the first row that matches the filter specified in the <paramref name="usingThisFilter"/> parameter
        /// </summary>
        /// <param name="usingThisFilter">The filter according to which the required row will be found</param>
        public void GoToRow(FilterBase usingThisFilter)
        {
            GoToRow(usingThisFilter, false);
        }

        /// <summary>
        /// The <see cref="UIController"/> will park on the first row that matches the filter specified in the <paramref name="usingThisFilter"/> parameter
        /// </summary>
        /// <param name="usingThisFilter">The filter according to which the required row will be found</param>
        public void GoToRow(FilterBase usingThisFilter, bool ifNotFoundGoToPreviouslyParkedRow)
        {
            FilterCollection f = new FilterCollection();
            f.Add(usingThisFilter);
            _reloader.ParkOnRow(f, ifNotFoundGoToPreviouslyParkedRow);
            _defaultAction = delegate { };
        }

        public void GoToNextRow()
        {
            _reloader.NextRow();
        }

        public void GoToPreviousRow()
        {
            _reloader.PreviousRow();
        }

        internal void Default()
        {
            _defaultAction();
        }

        TemplateView _tView;
        public TemplateView TemplateView { get { return _tView; } }


        public void ReloadData(bool repositionGridToStartOnRowPosition)
        {
            _reloader.ReloadData(true);
            if (repositionGridToStartOnRowPosition)
                _reloader.RepositionGridToStartOnRowPosition();
            _defaultAction = delegate { _reloader.ParkOnPreviouslyParkedRow(false); };
        }
    }

    public class TemplateView
    {
        Reloader _reloader;
        internal TemplateView(Reloader reloader)
        {
            _reloader = reloader;
        }

        public bool IsColumnEmpty(ColumnBase column)
        {
            return column.InternalCleared;
        }
        public void SetEmptyColumn(ColumnBase column, bool value)
        {
            column.InternalCleared = value;
        }

        public void Run(Action runAfterClearingUI)
        {
            _reloader.RunTemplateView(new TemplateViewMode(this), runAfterClearingUI);
        }
        class TemplateViewMode : ViewMode
        {
            TemplateView _parent;

            public TemplateViewMode(TemplateView parent)
            {
                _parent = parent;
            }

            myRowsNavigator _rowsNavigator = new myRowsNavigator();
            public RowsNavigator GetRowsNavigator()
            {
                return _rowsNavigator;
            }

            public void InitRow(Action init)
            {
            }

            public void SaveRow(Action saveRow)
            {
            }

            public void Exit(Action doDefault)
            {
                _modeExited = true;
            }

            public bool IsFlowDisabled()
            {
                return true;
            }

            public void RunFlowItem(Action runFlowItemNormally, Action runFlowItemInTemplateMode)
            {
                runFlowItemInTemplateMode();
            }

            public void DoAfterLeavingRow(Action doAfterLeavingRow, Action whatToDo)
            {
                _modeExited = true;
                whatToDo();
            }

            public void RunActionWhichMayCauseNavigationAwayFromYou(Action action)
            {
            }

            public void RunTempCursor(Action run)
            {
            }

            public void SetGridRowStateToControls(Action setState)
            {
            }

            public bool FocusIsAllowedForAllControls()
            {
                return true;
            }

            bool _modeExited = false;
            public bool ModeExited()
            {
                return _modeExited;
            }

            public bool TaskShouldEndNow(Func<bool> shouldEnd)
            {
                return false;
            }

            class myRowsNavigator : RowsNavigator
            {
                WizardOfOz.Witch.DataAccess.DataProviderRow _theRow = new myOneAndOnlyRow();
                public WizardOfOz.Witch.DataAccess.DataProviderRow CurrentRow
                {
                    get { return _position == 0 ? _theRow : null; }
                }

                class myOneAndOnlyRow : WizardOfOz.Witch.DataAccess.DataProviderRow
                {
                    WizardOfOz.Witch.DataAccess.DataProviderRow _row = DummyDataProviderRow.Instance;

                    public void SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups()
                    {
                        _row.SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups();
                    }
                    public void DoUpdateOrInsertOnSavingRow()
                    {
                        _row.DoUpdateOrInsertOnSavingRow();
                    }

                    public void DoDeleteOnSavingRow()
                    {
                        _row.DoDeleteOnSavingRow();
                    }

                    public void UpdateDatabaseAcordingToValues()
                    {
                        _row.UpdateDatabaseAcordingToValues();
                    }

                    public void Delete()
                    {
                        _row.Delete();
                    }

                    public void Lock(Action callIfRowDoesNotExist, bool checkForChanges)
                    {
                        _row.Lock(callIfRowDoesNotExist, checkForChanges);
                    }

                    public bool IsNewRow()
                    {
                        return _row.IsNewRow();
                    }

                    public void ReloadRowData(Action callIfRowDoesNotExist)
                    {
                        _row.ReloadRowData(callIfRowDoesNotExist);
                    }

                    public void ReloadRowDataAndIgnoreExceptions()
                    {
                        _row.ReloadRowDataAndIgnoreExceptions();
                    }

                    public bool IsEqualTo(DataProviderRow b)
                    {
                        return this == b;
                    }

                    public void Unlock()
                    {
                        _row.Unlock();
                    }

                    public void LockAndIgnoreExceptions()
                    {
                        _row.LockAndIgnoreExceptions();
                    }

                    public bool HasJoins()
                    {
                        return _row.HasJoins();
                    }

                    public DataRowFilter GetFilterChecker()
                    {
                        return _row.GetFilterChecker();
                    }

                    public void AddEqualToColumn(ColumnBase parentIdColumn, ColumnBase columnToTakeTheValueFrom, FilterCollection fc)
                    {
                        _row.AddEqualToColumn(parentIdColumn, columnToTakeTheValueFrom, fc);
                    }
                }

                int _position = -1;
                public void GoToBeforeStartOfRows()
                {
                    _position = -1;
                }

                public void GoToAfterEndOfRows()
                {
                    _position = 1;
                }

                public void SetPositionTo(DataProviderRow row, bool clearCache, CurrentRowRefetchStrategy currentRowRefetchStrategy)
                {
                    if (DataProviderRowComparer.AreRowsSame(_theRow, row)) _position = 0;
                }

                public WizardOfOz.Witch.DataAccess.Cursor Cursor
                {
                    get { return new myCursor(this); }
                }

                class myCursor : Cursor
                {
                    myRowsNavigator _parent;

                    public myCursor(myRowsNavigator parent)
                    {
                        _parent = parent;
                    }

                    public bool MoveNext()
                    {
                        if (_parent._position < 1)
                            return ++_parent._position == 0;
                        return false;
                    }

                    public bool MovePrevious()
                    {
                        if (_parent._position > -1)
                            return --_parent._position == 0;
                        return false;
                    }

                    public void Dispose()
                    {
                    }
                }

                public void InsertRowAfterCurrentPosition()
                {
                }

                public void RemoveCurrentRow(bool andMoveBackOneRow)
                {
                }

                public bool PositionOutsideKnownList()
                {
                    return false;
                }

                public WizardOfOz.Witch.DataAccess.QueryResult FetchRowsThatMatchFilterOrAreAfterIt(WizardOfOz.Witch.DataAccess.FilterCondition filter, bool reverseParkOnRowOrder)
                {
                    throw new NotImplementedException();
                }

                public SavedState SavePositionState()
                {
                    return new SavedStateClass();
                }

                public bool ShouldCreateANewRowIfAtEnd()
                {
                    return false;
                }

                public int IndexOf(WizardOfOz.Witch.DataAccess.DataProviderRow row)
                {
                    return -1;
                }

                public WizardOfOz.Witch.DataAccess.DataProviderRow GetRowAt(int index)
                {
                    return CurrentRow;
                }

                public void ProvideStateForScrollBar(StateForScrollBar toMe)
                {
                }

                public void PrepareForCollectStateForGrid(Action cacheCleared, Action reloadRowsWhileCollectingState)
                {
                }

                public void RefreshDisplayedData(Action reloadDisplayedRows)
                {
                    _position = -1;
                }

                public void YouAreReplacing(RowsNavigator rowsNavigator)
                {

                }

                public void AddRowToReloadTheNextTimeItBecomesCurrent(DataProviderRow row)
                {
                }

                public bool ShouldReloadCurrentRow()
                {
                    return false;
                }

                public void ReloadDataInInsertActivity(Action switchToUpdateActivity)
                {
                }

                public void ActivateRowNavigationCommands(Action<RowNavigationCommandsActivator> listener)
                {
                }

                public bool ShouldReloadEachRowDataWhenRefreshingDisplayedData()
                {
                    return false;
                }

                public void DisablePagingCommands(ActionForDisablePagingCommands action)
                {
                    action(CurrentRow, CurrentRow);
                }

                public void ClearCache()
                {
                }

                public void Dispose()
                {
                }

                public bool CurrentRowIsLast()
                {
                    return false;
                }

                public void ProvideStateForRerun(Action<object> toMe)
                {
                }

                public void RestoreState(object state)
                {
                }
            }
        }

        public void Exit()
        {
            _reloader.ExitTemplateView();
        }
    }

    public class CachedRowsInfo
    {
        public CachedRowsInfo(int count, int position)
        {
            _count = count;
            _position = position;
        }

        int _count;
        int _position;

        public int Count { get { return _count; } }
        public int Position { get { return _position; } }
    }
}

namespace Firefly.Box
{
    /// <summary>
    /// Represents a <This/> in a classic Model View Controller pattern.
    /// </summary>
    /// <remarks>
    /// The <this/> controls the interaction between the user ("View") and the application.
    /// <br/>
    /// For information about the event flow, and the execution behavior of a <this/> see the documentation of the <m_Run/>.<br/>
    /// Controls from the Firefly.Box.UI namespace, that are placed on the <Form/>, can only receive focus if they are associated to a column, 
    /// that is part of the <m_Columns/> collection of the <this/>.
    /// </remarks>
    /// <MyExample code="SimpleUIController" pubs="Y" UITools="Y">Simple <This/></MyExample>
    public sealed class UIController : ITask
    {
        TaskTypeInteractive _taskType;
        UIControllerFlow _uiFlow;
        Task _task;
        [AdvancedSettingsDoc]
        public class AdvancedSettings : Task.TaskSettings
        {
            public static bool UseFlowModeTabForMouseFlowMovement { get; set; }
            public bool SuppressRowLockingInBrowseActivity { get; set; }
            Action assertUIControllerNotConstructed = delegate { };

            bool _ConditionalTransaction;
            [Doc.ConditionedTransaction]
            public bool ConditionalTransaction
            {
                set
                {
                    assertUIControllerNotConstructed(); _ConditionalTransaction = value;
                }
                get { return _ConditionalTransaction; }
            }

            public AdvancedSettings()
            {
                KeepNewRowValuesVisibleAfterExit = KeepNewRowValuesVisibleAfterExit.No;
            }
            public event RowsProgressHandler SortingRows;
            public event RowsProgressHandler FindingRows;

            RowsProgressHandler Task.TaskSettings.GetSorting()
            {
                return SortingRows;
            }

            public KeepNewRowValuesVisibleAfterExit KeepNewRowValuesVisibleAfterExit { get; set; }
            public bool ShowEmptyRowValuesWhenNoRows { get; set; }

            public bool AccumulateChangeEventOnReevaluation { get; set; }

            public bool ParentViewAccordingToHandlerContext { get; set; }

            public bool ProcessExpressionCommandHandlersInOrderWithOtherHandlers { get; set; }

            public bool StayInInsertActivityIfUpdateNotAllowed { get; set; }

            public bool UseChildOpenTransaction { get; set; }

            public bool EnableGotoFirstRowCommandWhenCurrentRowIsFirst { get; set; }

            public bool EnableGotoLastRowCommandWhenCurrentRowIsLast { get; set; }
            public bool BindValuesInActiveControllerContext { get; set; }
            public bool DisableClosingByClickOnParent { get; set; }
            public bool SuppressEndOnExitAfterRollbackExceptionWithoutTransactionWhileInInsertActivity { get; set; }
            public bool SuppressInputValidationOfFocusedControlWhenClosingByClickOnParentAndRowHasNotChanged { get; set; }
            public bool ForceInputValidationOfFocusedControlWhenLeavingRow { get; set; }
            public bool ProcessFlowBeforeQueuedEventsAfterExitingSubForm { get; set; }
            public bool HideReloadedRowsNotMatchingWhere { get; set; }
            public bool UndoChangesInRowRevertsControllerState { get; set; }
            public bool CheckExitBeforeRowWhenNoRows { get; set; }

            delegate UIControllerFlow GetUIFlowDelegate(TaskForFlow taskForUserFlow);

            GetUIFlowDelegate _getUIControllerFlow = taskForUserFlow => new TabOrderedUIControllerFlow(taskForUserFlow);

            /// <summary>
            /// Changes the <see cref="UIController"/> to be controlled by the user flow
            /// </summary>
            /// <returns>An <returntype/> that can be used to add action's that will be performed as part of the flow</returns>
            /// <remarks>
            /// When this method is called, the tab order of the controls on the form, is determined by the order in which the columns were added to
            ///  the <see cref="UIController.Columns"/> collection and is no longer controlled by the <see cref="IControl.TabIndex"/> of the controls.<br/>
            /// Actions to perform between the columns, can be added using the <see cref="UserFlow"/> object returned by this method.
            /// </remarks>
            /// <MyExample code="FlowUIControllerDemo">Basic usage of Flow UIController</MyExample>
            /// <MYEXAMPLE code="DemoFlowMode"></MYEXAMPLE>
            public UserFlow UseUserFlow()
            {
                TaskForFlow _taskForFlow = null;
                assertUIControllerNotConstructed();
                var result = new UserFlow(() =>
                                                   {
                                                       if (_taskForFlow == null)
                                                           throw new UserFlowDisabledException();
                                                       return _taskForFlow;
                                                   });
                _getUIControllerFlow =
                    delegate (TaskForFlow taskForUserFlow)
                    {
                        _taskForFlow = taskForUserFlow;
                        return result;
                    };
                return result;
            }

            internal UIControllerFlow GetUIFlow(TaskForFlow taskForUserFlow)
            {
                assertUIControllerNotConstructed =
                    delegate
                    {
                        throw new Exception("Operation is not allowed after UIController is constructed.");
                    };
                return _getUIControllerFlow(taskForUserFlow);
            }

            internal RowsProgressHandler GetFindingRows()
            {
                return FindingRows;
            }
        }

        public void MarkRowAsChanged()
        {
            _task.MarkRowWasChanged();
        }

        public UIController()
            : this(new AdvancedSettings())
        { }
        RowsProgressHandler _findingRows;
        bool _undoChangesInRowRevertsControllerState;
        public UIController(AdvancedSettings advancedSettings)
        {
            _taskType = new TaskTypeInteractive(this);
            _allowInsertInUpdateActivity = new AllowActivityValue(true);
            _allowInsert = new AllowActivityValue(true);
            _allowDelete = new AllowActivityValue(true);
            _allowUpdate = new AllowActivityValue(true);
            _allowBrowse = new AllowActivityValue(true);
            _allowActivitySwitch = new AllowActivityValue(true);
            _findingRows = advancedSettings.GetFindingRows();
            _keepNewRowValuesVisibleAfterExit = advancedSettings.KeepNewRowValuesVisibleAfterExit;
            _task = new Task(_taskType, advancedSettings);
            _uiFlow = advancedSettings.GetUIFlow(new myTaskForUserFlowClass(this));
            _stayInInsertActivityIfUpdateNotAllowed = advancedSettings.StayInInsertActivityIfUpdateNotAllowed;
            _task.ShowForm = true;
            _enableGotoFirstRowCommandWhenCurrentRowIsFirst =
                advancedSettings.EnableGotoFirstRowCommandWhenCurrentRowIsFirst;
            _enableGotoLastRowCommandWhenCurrentRowIsLast =
                advancedSettings.EnableGotoLastRowCommandWhenCurrentRowIsLast;
            _disableClosingByClickOnParent = advancedSettings.DisableClosingByClickOnParent;

            _suppressEndOnExitAfterRollbackExceptionWithoutTransactionWhileInInsertActivity =
                advancedSettings.SuppressEndOnExitAfterRollbackExceptionWithoutTransactionWhileInInsertActivity;
            _suppressInputValidationOfFocusedControlWhenClosingByClickOnParentAndRowHasNotChanged =
                advancedSettings.SuppressInputValidationOfFocusedControlWhenClosingByClickOnParentAndRowHasNotChanged;
            _forceInputValidationOfFocusedControlWhenLeavingRow =
                advancedSettings.ForceInputValidationOfFocusedControlWhenLeavingRow;
            _processFlowBeforeQueuedEventsAfterExitingSubForm =
                advancedSettings.ProcessFlowBeforeQueuedEventsAfterExitingSubForm;
            _hideReloadedRowsNotMatchingWhere = advancedSettings.HideReloadedRowsNotMatchingWhere;
            _undoChangesInRowRevertsControllerState = advancedSettings.UndoChangesInRowRevertsControllerState;
            _checkExitBeforeRowWhenNoRows = advancedSettings.CheckExitBeforeRowWhenNoRows;
        }

        bool _stayInInsertActivityIfUpdateNotAllowed;
        bool _enableGotoFirstRowCommandWhenCurrentRowIsFirst;
        bool _enableGotoLastRowCommandWhenCurrentRowIsLast;
        bool _disableClosingByClickOnParent;

        bool _suppressEndOnExitAfterRollbackExceptionWithoutTransactionWhileInInsertActivity;
        bool _suppressInputValidationOfFocusedControlWhenClosingByClickOnParentAndRowHasNotChanged;
        bool _forceInputValidationOfFocusedControlWhenLeavingRow;
        bool _processFlowBeforeQueuedEventsAfterExitingSubForm;
        bool _hideReloadedRowsNotMatchingWhere;
        bool _checkExitBeforeRowWhenNoRows;

        class myTaskForUserFlowClass : TaskForFlow
        {
            UIController _parent;

            public myTaskForUserFlowClass(UIController parent)
            {
                _parent = parent;
            }

            public WizardOfOz.Witch.Engine.ControlForFlow GetFlowFromUI(ColumnBase column)
            {
                return new myFlowForColumnInUserFlow(_parent, column);
            }

            public bool ColumnInDataView(ColumnBase column)
            {
                return _parent._task.ColumnInDataView(column);
            }


        }

        /// <summary>
        /// Runs the <This/>. 
        /// </summary>
        /// <remarks>
        /// The run method is synchronous and will hold this thread until the user exists the <this/>. Similar, thought not same as <see cref="System.Windows.Forms.Form.ShowDialog()"/>
        /// When the task is executed the following events take place:
        /// <list type="bullet">
        /// <item>The <m_Load/> is executed</item>
        /// <item>The <m_Start/> is executed</item>
        /// <item>The rows are loaded from the database</item>
        /// <item>For each row the user navigates to, the <m_EnterRow/> is executed</item>
        /// <item>When the user leaves a row, the following events are executed
        /// <list type = "bullet">
        /// <item>In any case the <m_LeaveRow/> is executed</item>
        /// <item>If the row was changed, the <m_SavingRow/> is executed and the changes are saved to the database. For an in depth explanation of leave row and it's subtleties, see <m_SavingRow/></item>
        /// </list></item>
        /// <item>The <m_End/> is executed, when the user exits the <this/> and after the row he parked on was left</item>
        /// </list>
        /// <br/>Other events that happen are the <M_Activated/> and <M_Deactivated/>. Those events are triggered when the <this/> receives focus, or loses focus.
        /// </remarks>
        /// <MyExample code="UIControllerEventFlow" pubs="Y" UITools = "Y">UIController event flow</MyExample>
        public void Run()
        {
            _endedWithNoData = false;
            ExitedBecauseThereAreNoRowsAndInsertActivityIsNotAllowed = false;
            try
            {
                _task.Run();
            }
            finally
            {
                _rowsInfoAtClosing = null;
            }
        }
        internal void Run(Action whatToDoWhenLeaveRow)
        {
            LeaveRow += whatToDoWhenLeaveRow;
            Run();
            LeaveRow -= whatToDoWhenLeaveRow;
        }

        internal void SetTableAndSelectAllColumns(Entity entity)
        {
            From = entity;
            AddAllColumns();
        }

        public override string ToString()
        {
            return _task.ToString();
        }
        [Doc.PreviewDatabaseError]
        public event DatabaseErrorEventHandler PreviewDatabaseError
        {
            add { _task.PreviewDatabaseError += value; }
            remove { _task.PreviewDatabaseError -= value; }
        }
        [Doc.DataBaseErrorOccurred]
        public event DatabaseErrorEventHandler DatabaseErrorOccurred
        {
            add { _task.DatabaseErrorOccurred += value; }
            remove { _task.DatabaseErrorOccurred -= value; }
        }

        [Doc.AddAllColumns]
        public void AddAllColumns()
        {
            _task.AddAllColumns();
        }

        [Doc.DeltaOf]
        public Number DeltaOf(Func<Number> expression)
        {
            return _task.DeltaOf(expression);
        }
        [Doc.Invoke]
        public void Raise(Command command, params object[] untypedArgs)
        {
            _task.Raise(command, untypedArgs);
        }


        public void Raise(Keys keyCombination, params object[] untypedArgs)
        {
            _task.Raise(keyCombination, untypedArgs);
        }


        public void Raise(string customCommandKey, params object[] untypedArgs)
        {
            _task.Raise(customCommandKey, untypedArgs);
        }
        [Doc.Invoke]

        public void Invoke(string customCommandKey, params object[] untypedArgs)
        {
            _task.Invoke(customCommandKey, untypedArgs);
        }
        public void Invoke(Command command, params object[] untypedArgs)
        {
            _task.Invoke(command, untypedArgs);
        }
        public void Invoke(CommandWithArgs command)
        {
            _task.Invoke(command._trigger, command._args);
        }
        public void Raise(CommandWithArgs command)
        {
            _task.Raise(command._trigger, command._args);
        }

        public void Invoke(System.Windows.Forms.Keys keyCombination, params object[] untypedArgs)
        {
            _task.Invoke(keyCombination, untypedArgs);
        }
        public void Raise<T>(Command command, ArrayColumn<T> untypedArgs)
        {
            _task.Raise(command, untypedArgs);
        }


        public void Raise<T>(Keys keyCombination, ArrayColumn<T> untypedArgs)
        {
            _task.Raise(keyCombination, untypedArgs);
        }


        public void Raise<T>(string customCommandKey, ArrayColumn<T> untypedArgs)
        {
            _task.Raise(customCommandKey, untypedArgs);
        }
        [Doc.Invoke]

        public void Invoke<T>(string customCommandKey, ArrayColumn<T> untypedArgs)
        {
            _task.Invoke(customCommandKey, untypedArgs);
        }
        public void Invoke<T>(Command command, ArrayColumn<T> untypedArgs)
        {
            _task.Invoke(command, untypedArgs);
        }

        public void Invoke<T>(System.Windows.Forms.Keys keyCombination, ArrayColumn<T> untypedArgs)
        {
            _task.Invoke(keyCombination, untypedArgs);
        }

        public void Invoke(Action action)
        {
            _task.Invoke(action);
        }

        internal class HandlersDoc : Doc.PropertyDocumentationAttribute
        {
            public override void DoDocumentMember(DocumentItem item)
            {
                item.AddExample("usage of handlers", "TaskInvoke");
                base.DoDocumentMember(item);
            }
        }
        [BusinessProcess.HandlersDoc]
        public HandlerCollection Handlers
        {
            get { return _task.Handlers; }
        }

        [Doc.Locking]
        public LockingStrategy RowLocking
        {
            get { return _task.RowLocking; }
            set { _task.RowLocking = value; }
        }
        [Doc.TransactionScope]
        public TransactionScopes TransactionScope
        {
            get { return _task.TransactionScope; }
            set
            {
                if (TransactionScope == TransactionScopes.Group)
                    throw new InvalidOperationException("Group transaction can only be used in a BusinessProcess");
                _task.TransactionScope = value;
            }
        }


        /// <summary>
        /// The main form of this <This/>. This <returnType/> will be displayed when the <see cref="Run()"/> will be called.
        /// </summary>
        /// <MyExample code="SimpleUIController" pubs="Y" UITools="Y">Simple <This/></MyExample>
        public Form View
        {
            get { return _task.View; }
            set { MockForm = value; }
        }

        internal FormForUIController MockForm
        {
            set
            {
                _task.SetForm(value, () => { _form = value; });
            }
        }

        FormForUIController _form = DummyForm.Instance;

        AllowActivityValue _allowInsertInUpdateActivity;
        /// <summary>
        /// Determines if the user can Insert a new row, while in <see cref="Firefly.Box.Activities.Update"/> <see cref="Activity"/>.
        /// </summary>
        /// <remarks>
        /// When this property is set to true, and the <m_AllowInsert/> is set to true, the user can insert rows while in <see cref="Firefly.Box.Activities.Update"/> <see cref="Activity"/> in one of the following methods:
        /// <list type="bullet">
        /// <item>Raise the <see cref="Command.InsertRow"/> <see cref="Command"/></item>
        /// <item>Navigate beyond the last row</item>
        /// </list>
        /// </remarks>
        /// <myExample code="InsertInUpdate" pubs="Y" UITools = "Y">Insert in Update Activity</myExample>
        public bool AllowInsertInUpdateActivity
        {
            get
            {
                return _allowInsertInUpdateActivity.GetLastValue();
            }
            set
            {
                _allowInsertInUpdateActivity.SetValue(value);
            }
        }
        [Doc.PropertyDocumentation]
        public string Title
        {
            get { return _task.Title; }
            set { _task.Title = value; }
        }

        Func<bool> _allowCRUD = () => false;
        Func<bool> _allowSwitchTo = () => true;


        [Doc.From]
        public Entity From
        {
            set
            {
                _task.From = value;
                if (value == null)
                {
                    _allowCRUD = () => false;
                    _allowSwitchTo = () => true;
                }
                else
                {
                    _allowCRUD = () => true;
                    _allowSwitchTo = () => true;
                }


            }
            get { return _task.From; }
        }

        Sort _orderBy;
        [Doc.OrderBy]
        public Sort OrderBy
        {
            set
            {
                if (_task.OrderBy == value) return;
                _orderBy = value;
                _task.OrderBy = value;
                _taskType.OrderByChanged();
            }
            get { return _task.OrderBy; }
        }


        /// <summary>
        /// Determines the main activity to be performed in this <This/>
        /// </summary>
        /// <remarks>
        /// Allowed values
        /// <list type="table">
        /// <listheader>
        /// <term>Activity</term>
        /// <description>operation</description>
        /// </listheader>
        /// <item>
        /// <term><see cref="Activities.Update"/> </term>
        /// <description>The default. The user can navigate any row in the view, and perform changes as he see fit.</description>
        /// </item>
        ///  <item>
        /// <term><see cref="Activities.Insert"/> </term>
        /// <description>The user will be presented with an empty screen, and will be able to create new rows.</description>
        /// </item>
        ///  <item>
        /// <term><see cref="Activities.Browse"/> </term>
        /// <description>The user will be able to browse the data without performing changes to it. If <see cref="AllowIncrementalSearch"/> is true, the user will be able to type values, and navigate to a row that matches the values he typed, see example below</description>
        /// </item>
        /// </list>
        /// The <see cref="Activities.Delete"/> activity is not allowed. A row can be deleted using the <see cref="Command.DeleteRow"/> or the <see cref="DeleteRowAfterLeavingItIf"/>.
        /// </remarks>
        /// <MYEXAMPLE code="BasicIncrementalSearch" pubs="Y" UITools="Y">incremental search</MYEXAMPLE>
        /// <MyExample code = "DemoSwitchActivities" pubs="Y" UITools="Y">Deferent Activities</MyExample>

        public Activities Activity
        {
            get { return _task.Activity; }
            set { _task.Activity = value; }
        }
        public bool ExitedBecauseThereAreNoRowsAndInsertActivityIsNotAllowed { get; private set; }
        class DocActivityChanged : Doc.DocumentationAttribute
        {
            public override void DoDocumentMember(DocumentItem item)
            {
                item.SetSummary("Executes whenever the <M_Activity/> of the <This/> changes.");

                item.AddExample("Deferent Activities", "DemoSwitchActivities");
            }
        }
        [DocActivityChanged]
        public event Action ActivityChanged
        {
            add { _task.ActivityChanged += value; }
            remove { _task.ActivityChanged -= value; }
        }
        [Doc.ApplicationProperty]
        public ModuleController Module
        {
            set { _task.Module = value; }
            get { return _task.Module; }
        }

        [Doc.Filter]
        public FilterCollection Where
        {
            get { return _task.Filter; }
        }
        /// <summary>
        /// This Where will always be evaluated in memory and may have performance implications
        /// </summary>
        public FilterCollection NonDbWhere
        {
            get { return _task.NonDbFilter; }
        }

        FilterCollection _parkOnRowFilterCollector = new FilterCollection();
        FilterCondition __fixedParkOnRowFilterCollector;
        FilterCondition _fixedParkOnRowFilterCollector
        {
            get
            {
                if (__fixedParkOnRowFilterCollector == null)
                    __fixedParkOnRowFilterCollector = _parkOnRowFilterCollector.CreateFixedFilter(From, true);
                return __fixedParkOnRowFilterCollector;

            }
        }

        class StartOnRowWhereDoc : Doc.DocumentationAttribute
        {
            public override void DoDocumentMember(Firefly.Box.Doc.DocumentItem item)
            {
                item.SetSummary("Determines the row on which the <this/> will start on.");
                Doc.OrderBy.PerformanceTip(item, "StartOnRowWhere filter", false);
                item.CreateSee("StartFromLastRow");
                item.AddExample("Start On Row ", "StartOnRowWhereDemo");
            }
        }
        [StartOnRowWhereDoc]
        public FilterCollection StartOnRowWhere { get { return _parkOnRowFilterCollector; } }

        public event StartOnRowWhereErrorHandler StartOnRowWhereError;

        AllowActivityValue _allowDelete;

        AllowActivityValue _allowInsert;

        class AllowInsertDoc : Doc.PropertyDocumentationAttribute
        {
            protected override void SendPropertyDescriptionTo(Firefly.Box.Doc.DocumentItem item, PropertyInfo p, WriteSummaryForProperty to)
            {
                to("if the user is allowed to insert rows");
                item.AddRemark(
                    "This property controls whether the {0} <M_Activity/> is valid when the <This/> is run, and if the user can use" +
                    " the {1} {2}.", Activities.Insert, item.CreateSee(typeof(Command), "SwitchToInsertActivity"),
                    typeof(Command));
                item.AddRemark(
                    "If the <M_AllowInsertInUpdateActivity/> is set to true, the <m_AllowInsert/> controls that as well");
                item.CreateSee("AllowInsertInUpdateActivity");
                item.AddExample("Allow insert and insert in update activity", "InsertInUpdate");
                item.AddExample("Deferent Activities", "DemoSwitchActivities");
            }
        }
        [AllowInsertDoc]
        public bool AllowInsert
        {
            set { _allowInsert.SetValue(value); }
            get { return _allowInsert.GetLastValue(); }
        }
        [Doc.ExpressionOfProperty(true)]
        public void BindAllowInsert(Func<bool> condition)
        {
            _allowInsert.SetValue(condition);
        }
        AllowActivityValue _allowUpdate;
        [Doc.AllowActivity]
        public bool AllowUpdate
        {
            set { _allowUpdate.SetValue(value); }
            get { return _allowUpdate.GetLastValue(); }
        }
        [Doc.ExpressionOfProperty(true)]
        public void BindAllowUpdate(Func<bool> condition)
        {
            _allowUpdate.SetValue(condition);
        }
        [Doc.ExpressionOfProperty(true)]
        public void BindAllowActivitySwitch(Func<bool> condition)
        {
            _allowActivitySwitch.SetValue(condition);
        }
        AllowActivityValue _allowBrowse;
        class AllowBrowseDoc : Doc.AllowActivity
        {
            protected override void SendPropertyDescriptionTo(Firefly.Box.Doc.DocumentItem item, PropertyInfo p, WriteSummaryForProperty to)
            {
                base.SendPropertyDescriptionTo(item, p, to);
                item.AddRemark(
                    "The {0} activity can be set before the execution of the <this/> or the user can raise the {1} command to switch to it.\n" +
                    "While in {0} activity, the user cannot make any changes to the values but can use incremental search",
                    Activities.Browse, item.CreateSee(typeof(Command), "SwitchToBrowseActivity"));
                item.CreateSee("AllowIncrementalSearch");
                item.AddExample("Using incremental search", "BasicIncrementalSearch");
                item.AddExample("Deferent Activities", "DemoSwitchActivities");
            }
        }
        [AllowBrowseDoc]
        public bool AllowBrowse
        {
            set { _allowBrowse.SetValue(value); }
            get { return _allowBrowse.GetLastValue(); }
        }
        [Doc.ExpressionOfProperty(true)]
        public void BindAllowBrowse(Func<bool> condition)
        {
            _allowBrowse.SetValue(condition);
        }
        Func<bool> _allowIncrementalSearch = Bool.Yes;

        bool _switchToInsertWhenNoRows = false;

        class SwitchToInsertDoc : Doc.PropertyDocumentationAttribute
        {
            protected override void SendPropertyDescriptionTo(DocumentItem item, PropertyInfo p, WriteSummaryForProperty to)
            {
                to("if when no rows are found, the <This/> will switch to insert activity automatically.");
                item.AddRemark(
                    "If this property is set to true, and the <M_AllowInsert/> is set to false, the <This/> will exit, when no rows are found.");
                item.AddExample("Deferent Activities", "DemoSwitchActivities");

            }
        }
        [SwitchToInsertDoc]
        public bool SwitchToInsertWhenNoRows
        {
            get { return _switchToInsertWhenNoRows; }
            set { _switchToInsertWhenNoRows = value; }
        }

        /// <summary>
        /// Determines if the user is allowed to perform Incremental Search while the <see cref="Activity"/> is set to <see cref="Box.Activities.Browse"/>. 
        /// </summary>
        /// <remarks>If set to true, the user will be able to type values, and navigate to a row that matches the values he typed.</remarks>
        /// <see cref="Activity"/>
        /// <see cref="SortOnIncrementalSearch"/>
        /// <MyExample code="BasicIncrementalSearch" pubs="Y" UITools="Y"></MyExample>
        public bool AllowIncrementalSearch
        {
            set { _allowIncrementalSearch = Bool.From(value); }
            get { return _allowIncrementalSearch(); }
        }
        [Doc.ExpressionOfProperty(true)]
        public void BindAllowIncrementalSearch(Func<bool> condition)
        {
            _allowIncrementalSearch = condition;
        }
        Func<bool> _moveToNextRowAfterLastColumn = Bool.No;

        Func<bool> _sortOnIncrementalSearch = Bool.Yes;

        bool _allowSelect = false;


        bool _reverseParkOnRowOrder = false;
        [Doc.CloseForm]
        public bool KeepViewVisibleAfterExit
        {
            set { _task.KeepFormVisibleAfterExit = value; }
            get { return _task.KeepFormVisibleAfterExit; }
        }
        [Doc.ExpressionOfProperty(true)]
        public void BindKeepViewVisibleAfterExit(Func<bool> condition)
        {
            _task.BindKeepFormVisibleAfterExit(condition);
        }


        [Doc.Columns]
        public ColumnCollection Columns
        {
            get { return _task.Columns; }
        }


        [Doc.EndEvent]
        public event Action End
        {
            add { _task.End += value; }
            remove { _task.End -= value; }
        }
        public event Action<Command> ProcessingCommand { add { _task.ProcessingCommand += value; } remove { _task.ProcessingCommand -= value; } }
        [Doc.StartEvent]
        public event Action Start
        {
            add { _task.Start += value; }
            remove { _task.Start -= value; }
        }


        [Doc.LoadEvent(false)]
        public event Action Load
        {
            add { _task.Load += value; }
            remove { _task.Load -= value; }
        }
        [Doc.Activated]
        public event Action Activated
        {
            add { _task.Activated += value; }
            remove { _task.Activated -= value; }
        }
        [Doc.Activated]
        public event Action Deactivated
        {
            add { _task.Deactivated += value; }
            remove { _task.Deactivated -= value; }
        }

        internal Task GetTask()
        {
            return _task;
        }
        [Doc.Entities]
        public EntityCollection Entities { get { return _task.Entities; } }
        [Doc.LockCurrentRow]
        public void LockCurrentRow()
        {
            _task.LockCurrentRow();
        }
        class myFlowForColumnInUserFlow : WizardOfOz.Witch.Engine.ControlForFlow
        {
            UIController _parent;
            ColumnBase _Column;
            WizardOfOz.Witch.Engine.ControlForFlow _control;

            public myFlowForColumnInUserFlow(UIController parent, ColumnBase column)
            {
                _parent = parent;
                _Column = column;
            }

            void FetchDecorated()
            {
                if (_control == null)
                    _control = _parent._form.GetFlowChecker(_Column);
            }

            public bool CheckEnabled()
            {
                FetchDecorated();
                return _control.CheckEnabled();
            }

            public void DoValidating()
            {
                FetchDecorated();
                _control.DoValidating();
            }

            public void ActivateTemplateMode(Action selectionSucceeded)
            {
                FetchDecorated();
                _control.ActivateTemplateMode(selectionSucceeded);
            }

            public bool AreYou(IControl thisControl)
            {
                FetchDecorated();
                return _control.AreYou(thisControl);
            }

            public void ExitEditing()
            {
                FetchDecorated();
                _control.ExitEditing();
            }

            public void SaveYourDataAndDo(Action what, Action gotoNextControl)
            {
                FetchDecorated();
                _control.SaveYourDataAndDo(what, gotoNextControl);
            }

            public void Activate(FlowMode mode, Direction direction, bool requiresTabStop, bool noData, Action duplicateIndexCheck, Action activationSucceeded, Action<Action> runInputValidation, Action<Action, FlowActionVisitor> runInFlowContext)
            {
                FetchDecorated();
                _control.Activate(mode, direction, requiresTabStop, noData, duplicateIndexCheck, activationSucceeded, runInputValidation, runInFlowContext);
            }

            public void Leave(bool stopOnInvalidInput, bool forceInputValidation, bool performControlLeave, bool forceDuplicateIndexCheck,
                Action performDupIndexCheckAndThrowExceptionIfFailed, Action andDo)
            {
                FetchDecorated();
                _control.Leave(stopOnInvalidInput, forceInputValidation, performControlLeave, forceDuplicateIndexCheck, performDupIndexCheckAndThrowExceptionIfFailed, andDo);
            }

            public bool LeaveColumnWithFlowBackwardInExpand()
            {
                FetchDecorated();
                return _control.LeaveColumnWithFlowBackwardInExpand();
            }

            public bool CanYouExpandBefore()
            {
                FetchDecorated();
                return _control.CanYouExpandBefore();
            }

            public bool CanYouExpandAfter()
            {
                FetchDecorated();
                return _control.CanYouExpandAfter();
            }

            public bool IsEditable()
            {
                FetchDecorated();
                return _control.IsEditable();
            }
        }

        bool _endedWithNoData = false;
        CachedRowsInfo _rowsInfoAtClosing;

        internal class TaskTypeInteractive : TaskType
        {
            [Obfuscation]
            internal int Count { get { return _parent._uiFlow.GetItemCount(); } }

            UIController _parent;

            public TaskTypeInteractive(UIController parent)
            {
                _parent = parent;
                _viewMode = new NormalViewMode(() => _rowsNavigator);
            }
            bool _running = false;
            DataProviderRow _parkedRowBeforeTaskClosed;
            int _parkedRowIndexBeforeTaskClosed = -1;
            object _rowsNavigatorStateBeforeTaskClosed;
            string _whereStringBeforeTaskClosed;
            string _nonDbWhereStringBeforeTaskClosed;
            Activities _activityBeforeTaskClosed;
            Sort _orderByBeforeTaskClosed;

            bool _newRowEntered;
            public void AddMandatoryColumns(Action doit)
            {
                _parent._uiFlow.AddMandatoryColumns(doit);
            }
            public void Run(RunToolsForTaskType options, EventHandlerBuilder builder)
            {
                _options = options;
                if (_parent.From != null && _options.MultipleRowsControl.AllowMultiSelection)
                    _rowSelection = new MultipleSelection(new myControllerForMultipleSelection(this));
                else
                    _rowSelection = new SingleSelection();

                AddActionsTo(builder);
                _position = -1;
                _parkedColumn = new DummyFocusedColumn();
                _noParkedColumn = true;
                _undoHappening = false;
                _newRowEntered = false;
                _noControlFoundToFocus = false;

                _saveRow =
                    delegate (LeaveRowTools tools, FlowToEndOfRow flow, bool deleteRow)
                    {
                        tools.RowWasLeft(false);
                    };
                _wrapRunnedTask = (task, mode) => { task(); };
                _running = true;
                _taskEndedByUndoChangesInRowAndExit = false;
                try
                {
                    _options.AddToRecompute(new RecomputeItemClass(this), _disposeAtEndOfExcecutions.Add);

                    _options.MultipleRowsControl.SetRowNavigator(new RowNavigatorForControlClass(this));

                    Reload(
                        delegate (Reloader reloader)
                        {
                            reloader.ReloadData(true);
                            _forceReturnToStartOfRowAfterEnteringNextRow = false;
                            reloader.SetActivity(_options.ActivityStrategy);
                            reloader.ParkOnRowAccordingToParkFilter(false);
                        }, false, delegate { });

                    ClearSavedParkedRowData();
                    _parent.ReloadDataOnReEntry = false;

                    ReevaluateAllowedActivities();
                    _options.RunInteractiveLoop(() => _options.TaskHasEnded());
                    if (!_taskEndedByUndoChangesInRowAndExit)
                        LeaveRow(navigator => { });

                    if (!(_parent.From != null && NoData))
                    {
                        if (CurrentRow == null || CurrentRow.IsNewRow())
                        {
                            if (_parent._keepNewRowValuesVisibleAfterExit ==
                                KeepNewRowValuesVisibleAfterExit.Always)
                            {
                                _options.RemoveDisplayedDataFromForm();
                                _options.ComputeNonDataItems();

                                if (_newRowEntered)
                                    _options.MultipleRowsControl.ShowDummyRow();
                            }
                            else
                            {
                                if (_newRowEntered && _parent._keepNewRowValuesVisibleAfterExit != KeepNewRowValuesVisibleAfterExit.No ||
                                     _parent._keepNewRowValuesVisibleAfterExit == KeepNewRowValuesVisibleAfterExit.Yes && _parent._allowInsert.GetValue())
                                {
                                    _options.ComputeNonDataItems();
                                }
                                else
                                    _options.RemoveDisplayedDataFromForm();
                                _options.MultipleRowsControl.ShowDummyRow();
                            }
                        }
                        else
                        {
                            _options.SaveDataViewForRerun(
                                () =>
                                {
                                    _parkedRowBeforeTaskClosed = CurrentRow;
                                    _parkedRowIndexBeforeTaskClosed = _options.MultipleRowsControl.GetParkedRowIndex();
                                    _rowsNavigator.ProvideStateForRerun(
                                        x => _rowsNavigatorStateBeforeTaskClosed = x);
                                    _whereStringBeforeTaskClosed = _parent._task.GetCurrentFilterString();
                                    _nonDbWhereStringBeforeTaskClosed = _parent.NonDbWhere.ToFilterString(_parent.From);
                                    _activityBeforeTaskClosed = _options.ActivityStrategy.GetStatusForExistingRow().GetMode();
                                    _orderByBeforeTaskClosed = _parent._task.OrderBy;
                                });
                        }
                    }
                }
                catch (RollbackException)
                {
                    try
                    {
                        UndoChangedInCurrentRow(false, false, false);
                    }
                    catch { }
                    throw;
                }
                finally
                {
                    _parent._form.EndEditingDueToUndo(() => { });
                    _parent._endedWithNoData = NoData;
                    _parent._rowsInfoAtClosing = CachedRowsInfo;
                    _rowsNavigator.Dispose();
                    _rowsNavigator = new RowsNavigatorDummy();
                    foreach (Action action in _disposeAtEndOfExcecutions)
                    {
                        action();
                    }
                    _disposeAtEndOfExcecutions = new List<Action>();
                    _running = false;
                    _idleAction = null;
                }
            }

            class myControllerForMultipleSelection : MultipleSelection.Controller
            {
                TaskTypeInteractive _parent;

                public myControllerForMultipleSelection(TaskTypeInteractive parent)
                {
                    _parent = parent;
                }

                public void LeaveRowWithoutClearingMultiSelection(Action<Navigator> obj)
                {
                    _parent.LeaveRow(obj, false, false, true, delegate { }, false, control => { }, false, true, false, false);
                }

                public DataProviderRow CurrentRow { get { return _parent.CurrentRow; } }
                public void LeaveRow(Action<Navigator> action, bool returnToStartOfRow, bool cancelMultiselection, Action<GoToControl> provideGotoControl)
                {
                    _parent.LeaveRow(action, false, false, true, delegate { }, returnToStartOfRow, provideGotoControl, cancelMultiselection, true, false, false);
                }

                public GridForTask MultipleRowsControl { get { return _parent._options.MultipleRowsControl; } }
                public int IndexOf(DataProviderRow row)
                {
                    return _parent._rows.IndexOf(row);
                }

                public DataProviderRow GetRowAt(int index)
                {
                    return _parent._rows.GetRowAt(index);
                }

                public void LeaveRow(Action<Navigator> action)
                {
                    _parent.LeaveRow(action);
                }

                public bool Step(DoNotMoveTheFirstTime directedRows)
                {
                    return _parent.Step(directedRows, false, false);
                }

                public void IterateRows(QueryResult getQueryResult, Action runForEachRow)
                {
                    _parent._options.IterateRows(getQueryResult, runForEachRow);
                }

                public void DeleteSelectedRow(Action<Navigator> action)
                {
                    _parent._options.DeleteSelectedRow(() => _parent.LeaveAndDeleteRow(action));
                }

                public void IterationAborted()
                {
                    _parent._options.EnqueueExitAsSoonAsPossibleCheck();
                }

                public void IterateAllRows(Action<DataProviderRow> action)
                {
                    _parent._rows.GoToBeforeStartOfRows();
                    while (_parent.Step(new RowsMovingForward(false), false, false))
                        action(_parent.CurrentRow);
                }
            }

            void GoToNextColumn()
            {
                LeaveControlAndGoTo(new GoToUserFlowItemHelperForTabMovement(Direction.Forward));
            }

            bool StandingOnANewRow()
            {
                return CurrentRow != null && CurrentRow.IsNewRow();
            }

            RunToolsForTaskType _options;
            bool _noParkedColumn = true;
            FocusedColumn _parkedColumn = new DummyFocusedColumn();
            RowsNavigator _rowsNavigator = new RowsNavigatorDummy();
            RowsNavigator _rows
            {
                get
                {
                    return _viewMode.GetRowsNavigator();
                }
            }

            Action<bool> _currentActivityAllowsEditing = delegate { };
            SavedStateClass _localColumnsStateOnEnterRow;

            void UndoChangedInCurrentRow(bool exitTask, bool enterRow, bool dueToRollbackExceptionOutsideTransaction)
            {
                _parent._form.EndEditingDueToUndo(
                    () =>
                    {
                        var currentRowIsNew = CurrentRow != null ? CurrentRow.IsNewRow() : false;
                        var newRowAtEndOfGrid = currentRowIsNew && _rows.CurrentRowIsLast() && _options.MultipleRowsControl.GetParkedRowIndex() > 0;
                        _options.UserAskedToUndo();
                        if (_parent._undoChangesInRowRevertsControllerState && _localColumnsStateOnEnterRow != null)
                        {
                            _localColumnsStateOnEnterRow.Restore();
                        }
                        _undoHappening = true;
                        try
                        {
                            new LeaveRowToolsClass(this,
                                delegate (Navigator obj)
                                {
                                    var x = false;
                                    if (exitTask)
                                    {
                                        _parent._form.HandleExitCommand(() => _options.EndTask());
                                        _taskEndedByUndoChangesInRowAndExit = true;
                                    }
                                    else if (((x = dueToRollbackExceptionOutsideTransaction && _parent._suppressEndOnExitAfterRollbackExceptionWithoutTransactionWhileInInsertActivity &&
                                        _options.ActivityStrategy.IsInsertActivityOrUpdateInInsert()) || _rows.PositionOutsideKnownList()) && _options.ShouldExitTaskAfterRow())
                                        _options.EndTaskByExitStrategy(x);
                                    else
                                    {
                                        if (CurrentRow != null)
                                            CurrentRow.SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups();
                                        if ((currentRowIsNew && _options.ActivityStrategy.StayOnNewRowAfterUndo()) || !_options.ActivityStrategy.AllowMovingToExistingRowAfterUndo(() => _parent._allowUpdate.GetLastValue()))
                                            obj.CreateNewRow();
                                        else if (newRowAtEndOfGrid)
                                            obj.Move(new RowsMovingForward(false));
                                        else
                                            obj.Move(new DoNotMoveTheFirstTime(new RowsMovingForward(false)));
                                    }
                                }, enterRow, false, true, delegate { }, false, delegate { }, false).RowWasLeft(false);
                        }
                        finally
                        {
                            if (!_options.TaskHasEnded())
                                _undoHappening = false;
                        }
                        if (exitTask) return;
                        _position = 0;
                        ActivateCurrentColumnFirstTimeInARow();
                    });
            }

            void UndoChangedInCurrentRow(bool exitTask)
            {
                UndoChangedInCurrentRow(exitTask, !exitTask, false);
            }
            public void IncrementalSearchOn(Func<FilterCondition> filter, ColumnBase column)
            {
                if (!_parent._allowIncrementalSearch()) return;
                if (_parent.BeforeIncrementalSearch != null)
                {
                    var x = new BeforeIncrementalSearchEventArgs(column);
                    _parent.BeforeIncrementalSearch(x);
                    if (x.Cancel)
                        return;
                }
                LeaveRow(navigator => navigator.Reload(
                    reloader =>
                    {
                        if (_parent._task.From == null)
                        {
                            reloader.ParkOnPreviouslyParkedRow(false);
                            return;
                        }
                        if (_parent._sortOnIncrementalSearch())
                        {
                            if (_parent.OrderBy.Segments.Count > 0 && _parent.OrderBy.Segments[0].Column == column)
                            {

                            }
                            else
                                _parent.From.IncrementalSearchOn(column,
                                                                 delegate (Sort obj)
                                                                 {
                                                                     if (_parent.OrderBy != obj)
                                                                     {
                                                                         var r = _parent.OrderBy.Reversed;
                                                                         _parent.OrderBy = obj;
                                                                         _parent.OrderBy.Reversed = r;
                                                                         reloader.ReloadData(false);
                                                                     }
                                                                 });
                        }
                        reloader.ClearRowsCache();
                        var fc = new FilterCollection();
                        fc.InternalAdd(filter());
                        reloader.ParkOnRowForIncrementalSearch(fc, column);
                    }), false, false, true, delegate { }, false,
                    control => { }, true, true, true, false, true, delegate { }, false);
            }

            bool Step(CursorMover directedRows, bool ensureValidRowAfterStep, bool reloadRowData, bool checkDatabaseRange = false)
            {
                bool result = Move(directedRows, false, reloadRowData, () => { }, checkDatabaseRange);
                if (!result && ensureValidRowAfterStep) Move(directedRows.Reverse(), false, false, () => { }, false);
                return result;
            }

            DataProviderRow CurrentRow
            {
                get { return !_rows.PositionOutsideKnownList() ? _rows.CurrentRow : null; }
            }

            bool _reloadDataOnInit = false;
            bool _suppressReloadDataOnInit = false;

            class myInitHelperForEnteringRow : RowInitHelper
            {
                TaskTypeInteractive _parent;
                CursorMover _cursorMover;
                bool _reloadRowData;
                Action _rowDiscarded;
                Action _rowRemovedFromGrid;

                public myInitHelperForEnteringRow(TaskTypeInteractive parent, CursorMover cursorMover, bool reloadRowData, Action rowDiscarded, Action rowRemovedFromGrid)
                {
                    _parent = parent;
                    _cursorMover = cursorMover;
                    _reloadRowData = reloadRowData;
                    _rowDiscarded = rowDiscarded;
                    _rowRemovedFromGrid = rowRemovedFromGrid;
                }

                bool _goodRow = true;
                bool _rowDataReloaded;

                void DiscardRow()
                {
                    _goodRow = false;
                    _parent.RemoveCurrentRow(_cursorMover.ShouldMoveBackOneRowAfterCurrentRowIsRemoved(), _rowRemovedFromGrid);
                    _rowDiscarded();
                }

                public bool DoBeforeEnteringRowAndReturnTrueToContinueInit(DataProviderRow row, BeforeEnteringRow beforeEnteringRow)
                {
                    beforeEnteringRow(row, DiscardRow,
                        r =>
                        {
                            if (!_goodRow) return;
                            if (_reloadRowData || ((_parent._reloadDataOnInit ||
                                                  !(_parent._parent.From != null && _parent._parent.From.Cached) ||
                                                  _parent._rowsNavigator.ShouldReloadCurrentRow()) &&
                                                 !_parent._suppressReloadDataOnInit))
                            {
                                r.ReloadRowData(DiscardRow);
                                _rowDataReloaded = true;
                            }
                        });
                    return _goodRow;
                }

                public void ComputeNonDataItems(Action<bool> computeTrueForCurrentRow)
                {
                    computeTrueForCurrentRow(true);
                }

                public bool DoInitAndReturnTrueToContinue(DataProviderRow row, InitRowAndReturnIfMatchesFilter initRowAndReturnIfMatchesFilter)
                {
                    if (!initRowAndReturnIfMatchesFilter(row, true, !(_parent._parent._hideReloadedRowsNotMatchingWhere && !_parent._options.ActivityStrategy.UseEmptyDataView() && _rowDataReloaded)))
                        DiscardRow();
                    if (_goodRow && _parent._parent.ReevaluateBindValueAndRelationsOnEnterRow)
                        if (!initRowAndReturnIfMatchesFilter(row, true, true))
                            DiscardRow();

                    return _goodRow;
                }

                public void CleanUp(Action initCleanup)
                {
                    initCleanup();
                }
            }

            class myInitHelperWithoutEnteringRow : RowInitHelper
            {
                TaskTypeInteractive _parent;
                bool _moveBackOneRowAfterCurrentRowIsRemoved;
                bool _reloadRowData;
                Action _rowDiscarded;
                bool _checkDatabaseRange;

                bool _goodRow = true;

                public myInitHelperWithoutEnteringRow(TaskTypeInteractive parent, bool moveBackOneRowAfterCurrentRowIsRemoved, bool reloadRowData, Action rowDiscarded, bool checkDatabaseRange)
                {
                    _parent = parent;
                    _moveBackOneRowAfterCurrentRowIsRemoved = moveBackOneRowAfterCurrentRowIsRemoved;
                    _reloadRowData = reloadRowData;
                    _rowDiscarded = rowDiscarded;
                    _checkDatabaseRange = checkDatabaseRange;
                }

                void DiscardRow()
                {
                    _goodRow = false;
                    _parent.RemoveCurrentRow(_moveBackOneRowAfterCurrentRowIsRemoved, () => { });
                    _rowDiscarded();
                }

                public bool DoBeforeEnteringRowAndReturnTrueToContinueInit(DataProviderRow row, BeforeEnteringRow beforeEnteringRow)
                {
                    if (_reloadRowData)
                        _parent.CurrentRow.ReloadRowData(DiscardRow);
                    return _goodRow;
                }

                public void ComputeNonDataItems(Action<bool> computeTrueForCurrentRow)
                {
                    computeTrueForCurrentRow(false);
                }

                public bool DoInitAndReturnTrueToContinue(DataProviderRow row, InitRowAndReturnIfMatchesFilter initRowAndReturnIfMatchesFilter)
                {
                    if (!initRowAndReturnIfMatchesFilter(row, false, !_checkDatabaseRange))
                        DiscardRow();
                    if (_goodRow)
                        _parent._options.SetOriginalValuesForRelationColumns();
                    return _goodRow;
                }

                public void CleanUp(Action initCleanup)
                {
                }
            }

            bool Move(CursorMover directedRows, bool aboutToEnterRow, bool reloadRowData, Action rowRemovedFromGrid, bool checkDatabaseRange)
            {
                RowsProgressEventArgs args = null;
                if (_parent._findingRows != null)
                {
                    args = new RowsProgressEventArgs();
                }

                try
                {
                    while (directedRows.Move(_rows.Cursor, !_rows.PositionOutsideKnownList()))
                    {
                        if (args != null)
                        {
                            args.Rows++;
                            _parent._findingRows(args);
                        }
                        var goodRow = true;
                        var ih = aboutToEnterRow
                            ? (RowInitHelper)new myInitHelperForEnteringRow(this, directedRows, reloadRowData, () => goodRow = false, () =>
                            {
                                rowRemovedFromGrid();
                                directedRows = directedRows.AfterRowWasDeleted();
                            }) :
                            new myInitHelperWithoutEnteringRow(this, directedRows.ShouldMoveBackOneRowAfterCurrentRowIsRemoved(),
                                reloadRowData, () => goodRow = false, checkDatabaseRange);
                        _viewMode.InitRow(
                            () =>
                            {
                                if (StandingOnANewRow())
                                    _options.InitNewRow(CurrentRow, true, aboutToEnterRow);
                                else
                                    _options.InitRow(CurrentRow, ih);
                            });
                        if (goodRow)
                        {
                            if (aboutToEnterRow && _reloadDataOnInit)
                                _reloadDataOnInit = false;
                            return true;
                        }
                    }
                    return false;
                }
                finally

                {
                    if (args != null)
                    {
                        args.Done = true;
                        _parent._findingRows(args);
                    }
                }
            }

            delegate bool SwitchToTabMode(int blockStartPosition, int blockEndPosition);
            class UserFlowItemActivationResultClass : UserFlowItemActivationResultHelper
            {
                TaskTypeInteractive _parent;
                SwitchToTabMode _switchToTabMode;
                Action<Action> _wrapRunnedTask;

                public UserFlowItemActivationResultClass(TaskTypeInteractive parent, SwitchToTabMode switchToTabMode, Action<Action> wrapRunnedTask)
                {
                    _parent = parent;
                    _switchToTabMode = switchToTabMode;
                    _wrapRunnedTask = wrapRunnedTask;
                }

                public bool IsParkedOnColumn = false;

                public void ParkedOnColumn(FocusedColumn column)
                {
                    IsParkedOnColumn = true;
                    _parent._noParkedColumn = false;
                    _parent._parkedColumn = column;
                    _parent._enableSetToNull(column.IsNullable());
                    _parent._enableDittoForControl(column.IsEditable());
                }

                public void MovePositionTo(int newPosition)
                {
                    _parent._position = newPosition;
                }

                public void SwitchToStepModeIfYouAreTryingToMoveInFastModeToBetween(int a, int b)
                {
                    if (_switchToTabMode(a, b))
                        SwitchToStepMode = true;
                }

                public bool SwitchToStepMode = false;

                public void WrapRunnedTask(Action runTask, bool andParkOnTask)
                {
                    _wrapRunnedTask(
                        () =>
                        {
                            runTask();
                            if (andParkOnTask && !_parent._parent._processFlowBeforeQueuedEventsAfterExitingSubForm)
                            {
                                IsParkedOnColumn = true;
                                _parent._noParkedColumn = false;
                            };
                        });
                }
            }

            int _position;
            void DoOnParkedColumn(Action<ParkedColumn> action)
            {
                if (!_noParkedColumn && _position >= 0 && _position < _parent._uiFlow.GetItemCount())
                    action(_parent._uiFlow.GetUserConditionalItemAtIndex(_position));
                else
                    action(new DummyParkedColumn());
            }

            void ActivateCurrentColumnFirstTimeInARow()
            {
                Context.Current.UICommands.Flush(false);
                if (--_position < -1) _position = -1;
                GoToUserFlowItem(new GoToUserFlowItemHelperForFirstMovement(false));
            }
            class myDiplicateIndexCheckHelper : DuplicateIndexCheckHelper
            {
                TaskTypeInteractive _parent;
                bool _doNotCheck;
                public myDiplicateIndexCheckHelper(TaskTypeInteractive parent, bool disable)
                {
                    _parent = parent;
                    _doNotCheck = disable;
                }

                public void CheckDuplicateIndex(Entity entity, Sort sort)
                {
                    if (_parent._viewMode.IsFlowDisabled() || _doNotCheck)
                        return;
                    var cols = new List<ColumnBase>(new List<SortSegment>(sort.Segments).ConvertAll(input => input.Column));
                    foreach (var col in cols.ToArray())
                    {
                        if (!col._inActiveTask()) return;
                        if (_parent._options.WasColumnAddedBecauseItWasMandatoryAndNotBecauseItExisted(col))
                            cols.Remove(col);
                    }
                    var perform = true;
                    if (cols.Count > 0)
                    {
                        for (int i = _parent._position + 1; perform && i <= _parent._parent._uiFlow.GetLastColumnPosition(); i++)
                        {
                            foreach (var col in cols)
                            {
                                if (_parent._parent._uiFlow.GetUserConditionalItemAtIndex(i).AreYou(col))
                                {
                                    perform = false;
                                    break;
                                }
                            }
                        }
                    }
                    if (perform)
                        _parent._options.PerformDuplicateIndexCheckFor(entity, sort);
                }

                public bool PerformDuplicateCheckOn(ColumnBase column)
                {
                    return _parent._options.ShouldPerformDuplicateCheckOn(column);

                }

            }
            void LeaveControl(Action whatToDoAfterLeft, LeaveColumnBehavior leaveColumnBehavior)
            {
                try
                {
                    DoOnParkedColumn(
                        item => item.LeaveColumn(
                            () =>
                            {
                                _noParkedColumn = true;
                                try
                                {
                                    whatToDoAfterLeft();
                                }
                                catch (FlowAbortException e) { e.DoYourStuff(); }
                                if (!_options.TaskHasEnded() && _noParkedColumn)
                                    ActivateCurrentColumnFirstTimeInARow();
                            }, leaveColumnBehavior, new myDiplicateIndexCheckHelper(this, false)));
                }
                catch (FlowAbortException e)
                {
                    e.DoYourStuff();
                    if (TaskShouldEndNow())
                    {
                        _noParkedColumn = true;
                        SaveRowWithoutValidationAndDo(n => _options.EndTaskByExitStrategy());
                    }
                }
            }

            bool TaskShouldEndNow()
            {
                return _viewMode.TaskShouldEndNow(() => _options.TaskShouldEndNow());
            }

            void GoToUserFlowItem(int itemToNavigateToIndex, Action callAfterColumnIsReached)
            {
                GoToUserFlowItem(itemToNavigateToIndex, callAfterColumnIsReached, delegate { return false; }, false);
            }
            void GoToUserFlowItem(int itemToNavigateToIndex, Action callAfterColumnIsReached, TurnBack turnBackIf, bool suppressCurrentControlValidation)
            {
                if (itemToNavigateToIndex != _position)
                    LeaveControlAndGoTo(
                        new GoToUserFlowItemHelperForSkip(_position, itemToNavigateToIndex, true), suppressCurrentControlValidation);

                if (itemToNavigateToIndex == _position)
                    callAfterColumnIsReached();
            }
            interface GoToUserFlowItemHelper
            {
                bool TurnBack(int currentPosition, Direction flowDirection);
                void ReachedItem(int currentPosition, ReachedItemOptions options);
                bool SwitchToTabMode(int blockStartPosition, int blockEndPosition);
                void SetDirectionAndMode(DirectionAndModeSetter setter);
                bool GoBackFromEndOfFlow();
                void AfterFirstItemIsProcessed(Action switchToTabHelper);
                bool RequireTabStop(int thisPosition);
                void BeforeStartingFlowLoop();
                void VisitFlowForControlLeave(IFlowVisitor visitor);
                void VisitFlowForInputValidation(IFlowVisitor visitor, Action useDefault);
                void BeforeEndingTask();
            }
            class GoToUserFlowItemHelperForExpand : GoToUserFlowItemHelper
            {
                bool _expandBefore;
                Action _runBeforeFlow;
                bool _leaveColumnWithFlowBackward;

                public GoToUserFlowItemHelperForExpand(bool expandBefore, Action runBeforeFlow, bool leaveColumnWithFlowBackward)
                {
                    _expandBefore = expandBefore;
                    _runBeforeFlow = runBeforeFlow;
                    _leaveColumnWithFlowBackward = leaveColumnWithFlowBackward;
                }

                public bool TurnBack(int currentPosition, Direction flowDirection)
                {
                    return false;
                }

                public void ReachedItem(int currentPosition, ReachedItemOptions options)
                {
                }

                public bool SwitchToTabMode(int blockStartPosition, int blockEndPosition)
                {
                    return false;
                }

                public void SetDirectionAndMode(DirectionAndModeSetter setter)
                {
                    setter(Direction.Any, _expandBefore ? FlowMode.ExpandBefore : FlowMode.ExpandAfter, _expandBefore ? FlowMode.ExpandBefore : FlowMode.ExpandAfter);
                }

                public bool GoBackFromEndOfFlow()
                {
                    return false;
                }

                public void AfterFirstItemIsProcessed(Action switchToTabHelper)
                {
                    switchToTabHelper();
                }

                public bool RequireTabStop(int thisPosition)
                {
                    return true;
                }

                public void BeforeStartingFlowLoop()
                {
                    _runBeforeFlow();
                }

                public void VisitFlowForControlLeave(IFlowVisitor what)
                {
                    if (_leaveColumnWithFlowBackward)
                        what.TabBackward();
                    else
                        what.TabForward();
                }

                public void VisitFlowForInputValidation(IFlowVisitor visitor, Action useDefault)
                {
                    useDefault();
                }

                public void BeforeEndingTask()
                {
                }
            }

            interface ReachedItemOptions
            {
                void SwitchToTabAndContinue();
                void ExitFlow();
            }
            class ReachedItemOptionsClass : ReachedItemOptions
            {
                public bool switchToTabAndContinue = false;
                public void SwitchToTabAndContinue()
                {
                    switchToTabAndContinue = true;
                }
                public bool exitFlow = false;
                public void ExitFlow()
                {
                    exitFlow = true;
                }
            }

            delegate void DirectionAndModeSetter(Direction direction, FlowMode mode, FlowMode modeForColumns);
            delegate bool TurnBack(int currentPosition);

            class GoToUserFlowItemHelperForFirstLastControl : GoToUserFlowItemHelper
            {
                bool _gotoFirstControl;
                int _initialPosition;
                int _finalPosition;

                public GoToUserFlowItemHelperForFirstLastControl(bool gotoFirstControl, int initialPosition, int finalPosition)
                {
                    _gotoFirstControl = gotoFirstControl;
                    _initialPosition = initialPosition;
                    _finalPosition = finalPosition;
                }

                public void VisitFlowForControlLeave(IFlowVisitor what)
                {
                    if (_gotoFirstControl)
                        what.TabBackward();
                    else
                        what.TabForward();
                }

                public void VisitFlowForInputValidation(IFlowVisitor visitor, Action useDefault)
                {
                    if (_gotoFirstControl)
                        visitor.SkipBackward();
                    else
                        visitor.SkipForward();
                }

                public void BeforeEndingTask()
                {
                }

                public bool TurnBack(int currentPosition, Direction flowDirection)
                {
                    return _gotoFirstControl && flowDirection == Direction.Backward && currentPosition <= _finalPosition ||
                           !_gotoFirstControl && flowDirection == Direction.Forward && currentPosition >= _finalPosition;
                }

                public void ReachedItem(int currentPosition, ReachedItemOptions options)
                {
                    if (currentPosition == _finalPosition)
                        options.SwitchToTabAndContinue();
                }

                public bool SwitchToTabMode(int blockStartPosition, int blockEndPosition)
                {
                    return blockStartPosition < _finalPosition && blockEndPosition > _finalPosition || !_gotoFirstControl && blockStartPosition > _finalPosition;
                }

                public void SetDirectionAndMode(DirectionAndModeSetter setter)
                {
                    setter(_initialPosition <= _finalPosition ? Direction.Forward : Direction.Backward, FlowMode.Skip, FlowMode.Skip);
                }

                public bool GoBackFromEndOfFlow()
                {
                    return true;
                }

                public void AfterFirstItemIsProcessed(Action switchToTabHelper)
                {
                }

                public bool RequireTabStop(int thisPosition)
                {
                    return true;
                }

                public void BeforeStartingFlowLoop()
                {
                }
            }

            class GoToUserFlowItemHelperForSkip : GoToUserFlowItemHelper
            {
                int _initialPosition;
                int _finalPosition;
                Action<ReachedItemOptions> _whatToDoWhenItemIsReached;
                bool _mouseMovement;

                public GoToUserFlowItemHelperForSkip(int initialPosition, int finalPosition,
                    Action<ReachedItemOptions> whatToDoWhenItemIsReached)
                {
                    _initialPosition = initialPosition;
                    _finalPosition = finalPosition;
                    _whatToDoWhenItemIsReached = whatToDoWhenItemIsReached;
                }

                public GoToUserFlowItemHelperForSkip(int initialPosition, int finalPosition,
                   bool isMouseMovement)
                    : this(initialPosition, finalPosition,
                    delegate (ReachedItemOptions obj)
                    {
                        obj.SwitchToTabAndContinue();
                    })
                {
                    _mouseMovement = isMouseMovement;
                }

                public bool TurnBack(int currentPosition, Direction flowDirection)
                {
                    return false;
                }

                public void ReachedItem(int currentPosition, ReachedItemOptions options)
                {
                    if (currentPosition == _finalPosition)
                        _whatToDoWhenItemIsReached(options);
                }

                public bool SwitchToTabMode(int blockStartPosition, int blockEndPosition)
                {
                    return blockStartPosition < _finalPosition && blockEndPosition > _finalPosition;
                }

                public void SetDirectionAndMode(DirectionAndModeSetter setter)
                {
                    setter(_initialPosition <= _finalPosition ? Direction.Forward : Direction.Backward,
                        _mouseMovement && AdvancedSettings.UseFlowModeTabForMouseFlowMovement ? FlowMode.Tab : FlowMode.Skip, FlowMode.Skip);
                }

                public bool GoBackFromEndOfFlow()
                {
                    return true;
                }

                public void AfterFirstItemIsProcessed(Action switchToTabHelper)
                {
                }

                public bool RequireTabStop(int thisPosition)
                {
                    return !(_mouseMovement && _finalPosition == thisPosition);
                }

                public void BeforeStartingFlowLoop()
                {
                }

                public void VisitFlowForControlLeave(IFlowVisitor what)
                {
                    if (_initialPosition < _finalPosition)
                        what.SkipForward();
                    else
                        what.SkipBackward();
                }

                public void VisitFlowForInputValidation(IFlowVisitor visitor, Action useDefault)
                {
                    useDefault();
                }

                public void BeforeEndingTask()
                {
                    _whatToDoWhenItemIsReached(new ReachedItemOptionsClass());
                }
            }

            class GoToUserFlowItemHelperForTabMovement : GoToUserFlowItemHelper
            {
                Direction _direction;

                public GoToUserFlowItemHelperForTabMovement(Direction direction)
                {
                    _direction = direction;
                }

                public bool TurnBack(int currentPosition, Direction flowDirection)
                {
                    return false;
                }

                public void ReachedItem(int currentPosition, ReachedItemOptions options)
                {
                }

                public bool SwitchToTabMode(int blockStartPosition, int blockEndPosition)
                {
                    return false;
                }

                public void SetDirectionAndMode(DirectionAndModeSetter setter)
                {
                    setter(_direction, FlowMode.Tab, FlowMode.Tab);
                }

                public bool GoBackFromEndOfFlow()
                {
                    return false;
                }

                public void AfterFirstItemIsProcessed(Action switchToTabHelper)
                {
                }

                public bool RequireTabStop(int thisPosition)
                {
                    return true;
                }

                public void BeforeStartingFlowLoop()
                {
                }

                public void VisitFlowForControlLeave(IFlowVisitor what)
                {
                    if (_direction == Direction.Forward)
                        what.TabForward();
                    else
                        what.TabBackward();
                }

                public void VisitFlowForInputValidation(IFlowVisitor visitor, Action useDefault)
                {
                    useDefault();
                }

                public void BeforeEndingTask()
                {
                }
            }

            class GoToUserFlowItemHelperForFirstMovement : GoToUserFlowItemHelper
            {
                bool _isNewRow;
                public GoToUserFlowItemHelperForFirstMovement(bool isNewRow)
                {
                    _isNewRow = isNewRow;
                }
                public bool TurnBack(int currentPosition, Direction flowDirection)
                {
                    return false;
                }

                public void ReachedItem(int currentPosition, ReachedItemOptions options)
                {
                }

                public bool SwitchToTabMode(int blockStartPosition, int blockEndPosition)
                {
                    return false;
                }

                public void SetDirectionAndMode(DirectionAndModeSetter setter)
                {
                    setter(Direction.Forward, FlowMode.Tab, FlowMode.Tab);
                }

                public bool GoBackFromEndOfFlow()
                {
                    return true;
                }

                public void AfterFirstItemIsProcessed(Action switchToTabHelper)
                {
                }

                public bool RequireTabStop(int thisPosition)
                {
                    return !_isNewRow;
                }

                public void BeforeStartingFlowLoop()
                {
                }

                public void VisitFlowForControlLeave(IFlowVisitor what)
                {
                    what.TabForward();
                }

                public void VisitFlowForInputValidation(IFlowVisitor visitor, Action useDefault)
                {
                    useDefault();
                }

                public void BeforeEndingTask()
                {
                }
            }

            void LeaveControlAndGoTo(GoToUserFlowItemHelper helper)
            {
                LeaveControlAndGoTo(helper, false);
            }

            void LeaveControlAndGoTo(GoToUserFlowItemHelper helper, bool suppressCurrentControlValidation)
            {
                RunInFlowContext(() => LeaveControl(() => GoToUserFlowItem(helper), new LeaveColumnBehavior(!suppressCurrentControlValidation, !suppressCurrentControlValidation, true)),
                    GetControlLevelFlowActionVisitor(new FlowSectionBrideToAction(helper.VisitFlowForControlLeave)));
            }

            WrapRunnedTaskInFlow _wrapRunnedTask = (task, mode) => task();

            class GoToUserFlowItemState : FlowActionVisitor
            {
                GoToUserFlowItemHelper _helper;
                Direction _flowDirection;
                FlowMode _flowMode;
                FlowMode _flowModeForColumns;
                bool _turnedBack;
                bool _turnedBackAtEdgeOfFlow;
                bool _reachedEndOfFlow;
                bool _errorEncountered;

                public GoToUserFlowItemState(GoToUserFlowItemHelper helper, Direction flowDirection, FlowMode flowMode, FlowMode flowModeForColumns)
                {
                    _helper = helper;
                    _flowDirection = flowDirection;
                    _flowMode = flowMode;
                    _flowModeForColumns = flowModeForColumns;
                }

                public int Advance(int position)
                {
                    return _flowDirection == Direction.Backward ? position - 1 : position + 1;
                }

                public GoToUserFlowItemHelper Helper { get { return _helper; } }

                public FlowMode FlowMode
                {
                    get { return _flowMode; }
                }

                public bool ErrorEncountered
                {
                    get { return _errorEncountered; }
                    set { _errorEncountered = value; }
                }

                public Direction FlowDirection
                {
                    get { return _flowDirection; }
                }

                public FlowMode FlowModeForColumns
                {
                    get { return _flowModeForColumns; }
                }

                public void FlipDirection()
                {
                    _flowDirection = _flowDirection == Direction.Backward ? Direction.Forward : Direction.Backward;
                }

                public bool IsSkip()
                {
                    return _flowMode == FlowMode.Skip;
                }

                public void SwitchToTabMode()
                {
                    _flowMode = FlowMode.Tab;
                    _flowModeForColumns = FlowMode.Tab;
                }

                public bool CheckTurningBackAndReturnTrueForRegularTabProcessing(int position)
                {
                    if (_flowMode != FlowMode.Tab) return false;

                    if (!_turnedBack && _helper.TurnBack(position, _flowDirection))
                    {
                        FlipDirection();
                        _turnedBack = true;
                        return false;
                    }
                    return true;
                }

                public bool CheckForEndOfFlow()
                {
                    var x = _reachedEndOfFlow && _reachedStartOfFlow;
                    _reachedEndOfFlow = true;
                    return x;
                }

                public void ResetHelper(GoToUserFlowItemHelper helper)
                {
                    _reachedEndOfFlow = false;
                    _reachedStartOfFlow = false;
                    _helper = helper;
                }

                public bool IsExpand()
                {
                    return _flowMode == FlowMode.ExpandAfter || _flowMode == FlowMode.ExpandBefore;
                }

                public void Visit(IFlowVisitor obj)
                {
                    if (_flowMode == FlowMode.Skip)
                    {
                        if (_flowDirection == Direction.Backward)
                            obj.SkipBackward();
                        else
                            obj.SkipForward();
                    }
                    else
                    {
                        if (_flowDirection == Direction.Backward)
                            obj.TabBackward();
                        else
                            obj.TabForward();
                    }
                }

                public void ProcessError()
                {
                    _errorEncountered = true;
                    FlipDirection();
                    _helper = new GoToUserFlowItemHelperForTabMovement(_flowDirection);
                    _helper.SetDirectionAndMode((direction, mode, modeForColumns) =>
                    {
                        _flowDirection = direction;
                        _flowMode = mode;
                        _flowModeForColumns = modeForColumns;
                    });
                }

                public void AfterFirstItemIsProcessed()
                {
                    _helper.AfterFirstItemIsProcessed(
                                            () =>
                                            {
                                                _helper = new GoToUserFlowItemHelperForTabMovement(Direction.Forward);
                                                _helper.SetDirectionAndMode((direction, mode, modeForColumns) =>
                                                {
                                                    _flowDirection = direction;
                                                    _flowMode = mode;
                                                    _flowModeForColumns = modeForColumns;
                                                });
                                            });

                }

                bool _reachedStartOfFlow;
                public void ReachedStartOfFlow()
                {
                    _reachedStartOfFlow = true;
                }
            }

            void GoToUserFlowItem(GoToUserFlowItemHelper helper)
            {
                var flowDirection = Direction.Forward;
                var flowMode = FlowMode.Skip;
                var flowModeForColumns = FlowMode.Skip;

                DirectionAndModeSetter directionAndModeSetter =
                    (direction, mode, modeForColumns) =>
                    {
                        flowDirection = direction;
                        flowMode = mode;
                        flowModeForColumns = modeForColumns;
                    };
                helper.BeforeStartingFlowLoop();
                helper.SetDirectionAndMode(directionAndModeSetter);

                GoToUserFlowItem(new GoToUserFlowItemState(helper, flowDirection, flowMode, flowModeForColumns));
            }

            void SaveRowWithoutValidationAndDo(Action<Navigator> doThis)
            {
                try
                {
                    SaveRow(new LeaveRowToolsClass(this, doThis, true, false, true, () => { }, false, delegate { }, false), andDo => andDo(), false);
                }
                catch (FlowAbortException e)
                {
                    e.DoYourStuff();
                }
            }

            void GoToUserFlowItem(GoToUserFlowItemState state)
            {
                var myResult = new UserFlowItemActivationResultClass(this,
                    (blockStartPosition, blockEndPosition) =>
                    state.Helper.SwitchToTabMode(blockStartPosition, blockEndPosition), action => _wrapRunnedTask(action, state.IsSkip()));

                if (CurrentRow == null && !_parent._uiFlow.AllowFlowWhenNoRows()) return;
                if (CurrentRow == null && _noControlFoundToFocus && state.IsSkip()) return;

                while (true)
                {
                    _position = state.Advance(_position);
                    var options = new ReachedItemOptionsClass();
                    state.Helper.ReachedItem(_position, options);
                    if (options.exitFlow) return;
                    if (options.switchToTabAndContinue || myResult.SwitchToStepMode)
                        state.SwitchToTabMode();

                    Func<bool> outOfBounds = () => _position >= _parent._uiFlow.GetItemCount() || _position < 0;
                    if (state.FlowMode == FlowMode.Skip)
                    {
                        if (outOfBounds())
                        {
                            state.FlipDirection();
                            if (_options.TaskHasEnded()) return;
                            continue;
                        }
                    }
                    if (state.CheckTurningBackAndReturnTrueForRegularTabProcessing(_position))
                    {
                        if (_position >= _parent._uiFlow.GetItemCount())
                        {
                            if (state.CheckForEndOfFlow())
                            {
                                if (CurrentRow != null)
                                {
                                    _parent._uiFlow.NoControlFoundToFocus(CurrentRow.IsNewRow(),
                                        () =>
                                        {
                                            Context.Current.CallStack.ClearEvents();
                                            SaveRowWithoutValidationAndDo(n => _options.EndTask());
                                        });
                                }
                                _noControlFoundToFocus = true;
                                return;
                            }
                            if (state.Helper.GoBackFromEndOfFlow())
                            {
                                state.FlipDirection();
                            }
                            else
                            {
                                if (!_noControlFoundToFocus && _parent._moveToNextRowAfterLastColumn())
                                {
                                    if (NoData)
                                    {
                                        SaveRowWithoutValidationAndDo(n => _options.EndTask());
                                        return;
                                    }
                                    state.ResetHelper(new GoToUserFlowItemHelperForFirstMovement(false));
                                    _options.SetCurrentHandledCommand(Command.GoToNextRow);
                                    SaveRowWithoutValidationAndDo(n => n.Move(new RowsMovingForward(true)));
                                    if (_options.TaskHasEnded())
                                        return;
                                }
                                else
                                    state.ReachedStartOfFlow();
                                _position = -1;
                            }
                            if (_options.TaskHasEnded()) return;
                            continue;
                        }
                        if (_position < 0)
                        {
                            if (state.ErrorEncountered)
                            {
                                Advanced.Error.CantParkOnAnyColumnBecouseOfErrors();
                                var e = new CancelEventArgs();
                                if (_parent.ExitingAfterFailedReactivatingInvalidatedControl != null)
                                    _parent.ExitingAfterFailedReactivatingInvalidatedControl(e);
                                if (!e.Cancel)
                                {
                                    UndoChangedInCurrentRow(true);
                                    return;
                                }
                            }
                            state.ReachedStartOfFlow();
                            state.FlipDirection();
                            if (_options.TaskHasEnded()) return;
                            continue;
                        }

                    }
                    else if (outOfBounds())
                        continue;

                    if (!state.IsExpand() && TaskShouldEndNow())
                    {
                        var p = _position;
                        state.Helper.BeforeEndingTask();
                        if (!_controlFoundToFocusSinceReload && _parent._uiFlow.SuppressSavingRowInExitAsSoonAsPossibleBeforeFirstControlFocused())
                        {
                            _options.EndTaskByExitStrategy();
                            _taskEndedByUndoChangesInRowAndExit = true;
                        }
                        else
                            SaveRowWithoutValidationAndDo(n => _options.EndTaskByExitStrategy());
                        if (!_options.TaskHasEnded())
                            SkipToFlowPosition(p);
                        return;
                    }
                    if (_options.TaskHasEnded())
                        return;

                    try
                    {
                        RunInFlowContext(
                            () => _viewMode.RunFlowItem(
                                () =>
                                {
                                    _parent._uiFlow.GetUserConditionalItemAtIndex(_position).ActivateFlow(
                                        _parent._uiFlow.CreateUserFlowItemActivationResult(myResult),
                                        state.FlowMode, state.FlowDirection, state.Helper.RequireTabStop(_position),
                                        new myDiplicateIndexCheckHelper(this, false), NoData, state.FlowModeForColumns,
                                        action => RunInFlowContext(action, GetControlLevelFlowActionVisitor(new FlowSectionBrideToAction(
                                            visitor => state.Helper.VisitFlowForInputValidation(visitor, () => state.Visit(visitor))))), RunInFlowContext);
                                },
                                () =>
                                {
                                    if (state.FlowMode == FlowMode.Tab)
                                        _parent._uiFlow.GetUserConditionalItemAtIndex(_position).ActivateFlowTemplateMode(_parent._uiFlow.CreateUserFlowItemActivationResult(myResult));
                                }), GetControlLevelFlowActionVisitor(state));
                    }
                    catch (FlowAbortException e)
                    {
                        e.DoYourStuff();
                        state.ProcessError();
                        _wrapRunnedTask = (task, mode) => task();
                    }
                    if (myResult.IsParkedOnColumn)
                    {
                        _controlFoundToFocusSinceReload = true;
                        _noControlFoundToFocus = false;
                        if (state.FlowMode == FlowMode.Skip)
                            _wrapRunnedTask = (task, mode) => task();
                        state.ResetHelper(new GoToUserFlowItemHelperForTabMovement(state.FlowDirection));
                        SetIdleAction(state);
                        return;
                    }
                    state.AfterFirstItemIsProcessed();
                }
            }

            void SetIdleAction(GoToUserFlowItemState state)
            {
                if (_position >= 0 && _position < _parent._uiFlow.GetItemCount() && !_parent._uiFlow.GetUserConditionalItemAtIndex(_position).CanBeParkedOnWhenIdle())
                {
                    _idleAction =
                        () =>
                        {
                            if (_position >= 0 && _position < _parent._uiFlow.GetItemCount() && !_parent._uiFlow.GetUserConditionalItemAtIndex(_position).CanBeParkedOnWhenIdle())
                                GoToUserFlowItem(state);
                        };
                }
            }

            bool _noControlFoundToFocus;
            bool _controlFoundToFocusSinceReload;
            FlowActionVisitor GetControlLevelFlowActionVisitor(FlowActionVisitor useMeAsDefault)
            {
                return _noControlFoundToFocus
                           ? new FlowSectionBrideToAction(visitor => visitor.SkipForward())
                           : useMeAsDefault;
            }

            public void RunInFlowContext(Action command, FlowActionVisitor context)
            {
                FlowActionVisitor old = _parent._visitFlow;
                _parent._visitFlow = context;
                try
                {
                    command();
                }
                finally
                {
                    _parent._visitFlow = old;
                }
            }

            public void UpdatedRowWasChangedSinceLoaded()
            {
                _options.ClearRelationCache();
                _reloadDataOnInit = true;
            }

            bool _undoHappening = false;

            public void RunTaskSection(FlowEvent action)
            {
                FlowActionVisitor old = _parent._visitFlow;

                if (_undoHappening)
                    _parent._visitFlow = FlowSectionVisitorTypes.Cancel;
                else
                    _parent._visitFlow = FlowSectionVisitorTypes.Select;
                try
                {
                    action.Do();
                }
                finally
                {
                    _parent._visitFlow = old;
                }
            }
            public void RunTaskSection(Action action)
            {
                FlowActionVisitor old = _parent._visitFlow;

                if (_undoHappening)
                    _parent._visitFlow = FlowSectionVisitorTypes.Cancel;
                else
                    _parent._visitFlow = FlowSectionVisitorTypes.Select;
                try
                {
                    action();
                }
                finally
                {
                    _parent._visitFlow = old;
                }
            }

            public bool RunTaskCondition(Func<bool> condition)
            {
                var result = false;
                RunTaskSection(() => result = condition());
                return result;
            }

            Action<bool> _currentFlowItemCanExpand = delegate { };
            internal void Reload(ReloadAction action, bool moveToFirstVariable, Action doAfterRowIsSaved)
            {
                LeaveRow(navigator =>
                {
                    _currentModeDoesNotAllowReloadDataAfterSavingRow = false;
                    navigator.Reload(action);
                }, false, false, true, delegate { }, moveToFirstVariable, control => { }, true, true, true, false, false, doAfterRowIsSaved, !moveToFirstVariable);
            }

            class myRowOrientedCursor : RowOrientedCursor
            {
                TaskTypeInteractive _parent;
                DataProviderRow _currentRow;
                bool _backward = false;
                bool _reloadRowData;
                bool _checkDatabaseRange;

                public myRowOrientedCursor(TaskTypeInteractive parent, bool reloadRowData, bool checkDatabaseRange = false)
                {
                    _parent = parent;
                    _currentRow = _parent.CurrentRow;
                    _reloadRowData = reloadRowData;
                    _checkDatabaseRange = checkDatabaseRange;
                }

                public void ResetToForwardCursor()
                {
                    RepositionToRow();
                    _backward = false;
                }

                public void ResetToBackwardCursor()
                {
                    RepositionToRow();
                    _backward = true;
                }

                bool _repositionOnNextReset = false;

                public bool MoveNext()
                {
                    if (_parent.Step(!_backward ? new RowsMovingForward(true) : (CursorMover)new RowsMovingBackwards(true), true, _reloadRowData, _checkDatabaseRange))
                    {
                        if (_backward)
                            _parent._options.MultipleRowsControl.InsertCurrentStateAtTop();
                        else
                            _parent._options.MultipleRowsControl.AddCurrentState();
                        _repositionOnNextReset = true;
                        return true;
                    }
                    return false;
                }

                public void RepositionToRow()
                {
                    if (!_repositionOnNextReset) return;
                    _parent.SetPositionToRowAndInit(_currentRow);
                    _currentRow = _parent.CurrentRow;
                    _repositionOnNextReset = false;
                }
            }

            class RowNavigatorForControlClass : RowNavigatorForControl
            {
                TaskTypeInteractive _parent;
                public RowNavigatorForControlClass(TaskTypeInteractive parent)
                {
                    _parent = parent;
                }

                public void AdjustScrollBar(GridScrollBarBase scrollBar)
                {
                    if (!_parent._running)
                    {
                        scrollBar.Value = 0;
                        return;
                    }
                    _parent._rows.ProvideStateForScrollBar(
                        (index, count, firstReached, lastReached) =>
                        {
                            scrollBar.LargeChange = 1;
                            scrollBar.Minimum = 0;
                            scrollBar.Maximum = count;
                            scrollBar.Value = index;
                            scrollBar.ExtraUpperTrack = !firstReached;
                            scrollBar.ExtraLowerTrack = !lastReached;
                        });
                }

                public void ChangeSortTo(Sort orderByCommand, Action onSuccess, bool gotoFirstRowOnSort)
                {
                    _parent.Reload(
                        delegate (Reloader reloader)
                        {
                            _parent._options.RemoveDisplayedDataFromForm();
                            onSuccess();
                            if (_parent._parent._orderBy != null && _parent._parent._orderBy.Reversed)
                            {
                                orderByCommand = orderByCommand.CreateReversedSortBySegment();
                                orderByCommand.Reversed = true;
                            }
                            _parent._parent._task.OrderBy = orderByCommand;
                            reloader.RepositionGridToStartOnRowPosition();
                            reloader.ReloadData(false);
                            if (gotoFirstRowOnSort)
                                reloader.ParkOnFirstRow();
                            else
                                reloader.ParkOnPreviouslyParkedRow(false);
                        }, false, delegate { });
                }

                public DataProviderRow GetCurrentRow()
                {
                    return _parent.CurrentRow ?? _parent._parkedRowBeforeTaskClosed;
                }

                public void GotoRow(DataProviderRow row, bool cancelMultiselection, bool multiselectAsYouGo, bool multiselectToRow, Action doAfterLeavingRow, Action<GoToControl> provideGotoControl)
                {
                    if (!_parent._running) return;
                    _parent._rowSelection.GotoRow(row, multiselectAsYouGo, multiselectToRow, doAfterLeavingRow,
                            () =>
                            {
                                _parent.LeaveRow(delegate (Navigator navigator)
                                                     {
                                                         navigator.SetPositionToRow(row);
                                                         doAfterLeavingRow();
                                                     }, false, false, true, () => { }, true, provideGotoControl, cancelMultiselection, true, true, false);
                            }, provideGotoControl);
                }

                public void UseTempCursor(Action<TempCursor> action, bool restoreToPreviousState)
                {
                    if (!_parent._running) return;
                    _parent._viewMode.RunTempCursor(
                        () =>
                        {
                            var s = _parent._options.GetCurrentRowStateWithControlExpressions();
                            SavedState oldState = _parent._rows.SavePositionState();
                            DataProviderRow oldRow = _parent.CurrentRow;
                            try
                            {
                                action(new TempCursorClass(_parent));
                            }
                            finally
                            {
                                if (restoreToPreviousState)
                                {
                                    if (oldRow != null)
                                        _parent._rows.SetPositionTo(oldRow, false, new RefechCurrentRowRefetchStrategy(true));
                                    else
                                        oldState.Restore();

                                    s.Restore();
                                }
                            }
                        });
                }

                public void CreateRow()
                {
                    _parent.LeaveRow(navigator => navigator.CreateNewRow());
                }

                public bool IsRowSelected(DataProviderRow row)
                {
                    return _parent._rowSelection.IsRowSelected(row, _parent._options.MultipleRowsControl.ActiveRowConsideredSelected);
                }

                public void NavigateInFlow(TaskAction action)
                {
                    _parent.RunTaskAction(action);
                }

                public void SelectRow(DataProviderRow row, bool clearPreviousSelection, bool selectRange)
                {
                    _parent._rowSelection.Select(row, clearPreviousSelection, selectRange);
                }

                public bool IsActive()
                {
                    return _parent._running;
                }

                public void SetGridRowStateToControls(Action setState)
                {
                    _parent._viewMode.SetGridRowStateToControls(setState);
                }

                public void RefreshPagingCommandsEnabledState()
                {
                    _parent.EnablePagingCommands();
                }

                public void AddStateTo(StateCollector collector)
                {
                    _parent._options.AddStateTo(collector);
                }

                class TempCursorClass : TempCursor
                {
                    TaskTypeInteractive _parent;
                    public TempCursorClass(TaskTypeInteractive parent)
                    {
                        _parent = parent;
                    }

                    public void SetPositionTo(DataProviderRow row)
                    {
                        SetPositionTo(row, false);
                    }

                    public void SetPositionTo(DataProviderRow row, bool clearCache)
                    {
                        _parent._rows.SetPositionTo(row, clearCache, new RefechCurrentRowRefetchStrategy(true));
                    }

                    public bool MoveNext()
                    {
                        return _parent.Step(new RowsMovingForward(false), false, false);
                    }
                }
            }

            class RecomputeItemClass : RecomputeItem
            {
                TaskTypeInteractive _parent;

                public RecomputeItemClass(TaskTypeInteractive parent)
                {
                    _parent = parent;
                }

                public void DoCompute(bool isNewRow, bool updateOriginalValues, ContextUser contextUser)
                {
                }

                public void ExtractRecumputePathButDoNotDoCompute(bool inNoRowsState, ContextUser contextUser)
                {
                }

                public void ReComputeBecause(RecomputeItem itemChanged, ContextUser contextUser)
                {
                    _parent._enableInsertRow(true);
                }

                public void SetOriginalValue(bool useDefaultValue, bool startOfRow)
                {

                }
                public void RestoreToStartOfRow()
                {
                }


                public bool AreYou(ColumnBase column)
                {
                    return false;
                }

                public void AddStateTo(StateCollector stateCollector)
                {

                }

                public void ReevaulateControlExpressions(ContextUser contextUser)
                {
                }

                public ReomputeItemChangedChecker GetState()
                {
                    return new DummyReomputeItemChangedChecker();
                }

                public RecomputeInfo Info { get; set; }
                public void AddToQueryRecomputePathArray(Action<ColumnBase> add)
                {

                }

                public bool AreYouFrom(IdentifierProvider identifier)
                {
                    return false;
                }

                public void ComputeControlExpressionsForNonCurrentRow(ContextUser contextUser)
                {
                }

                public void RecomputeAfterValueChangedEvents(ContextInstance ctx)
                {
                }
            }
            bool _currentModeDoesNotAllowReloadDataAfterSavingRow = false;

            bool InsertAllowed()
            {
                return _options.ActivityStrategy.AllowInsert(_parent._allowInsertInUpdateActivity.GetValue(),
                    _parent._allowInsert.GetValue());
            }

            class ReloaderClass : Reloader
            {
                TaskTypeInteractive _parent;
                DataProviderRow _previouslyParkedRow;
                Navigator _navigator;
                public ReloaderClass(TaskTypeInteractive parent, DataProviderRow previouslyParkedRow, Navigator navigator)
                {
                    _navigator = navigator;
                    _parent = parent;
                    _previouslyParkedRow = previouslyParkedRow;

                }

                public void SetActivity(ActivityStrategy activity)
                {
                    SwitchToMode(activity);
                }

                public void ParkOnDefaultRow()
                {
                    if (_parent._parent._reverseParkOnRowOrder)
                        ParkOnLastRow(view => view.Default());
                    else
                        ParkOnFirstRow();
                }

                public void ParkOnFirstRow()
                {
                    _parent._options.MultipleRowsControl.Clear();
                    _parent._rows.GoToBeforeStartOfRows();
                    _navigator.CollectStateForGrid(view => view.First(), false, new RowsMovingForward(false));
                }

                void ParkOnLastRow(Action<WhereToParkAfterRefreshingView> park)
                {
                    _parent._options.MultipleRowsControl.Clear();
                    _parent._rows.GoToAfterEndOfRows();
                    _navigator.CollectStateForGrid(park, false, new RowsMovingBackwards(false));
                }

                public void ParkOnLastRow()
                {
                    ParkOnLastRow(view => view.Last());
                }

                public void ParkOnPreviouslyParkedRow(bool moveToNextRowIfNotFound)
                {
                    if (_previouslyParkedRow != null)
                    {
                        _parent._options.MultipleRowsControl.Clear();
                        _previouslyParkedRow.ReloadRowDataAndIgnoreExceptions();
                        _parent._rows.SetPositionTo(_previouslyParkedRow, true, new RefechCurrentRowRefetchStrategy(!moveToNextRowIfNotFound));
                        _navigator.CollectStateForGrid(
                            view =>
                            {
                                if (_repositionToDefaultGridPosition)
                                    view.Default();
                                else
                                    view.AsBefore(_previouslyParkedRow);
                            }, true, new DoNotMoveTheFirstTime(moveToNextRowIfNotFound ? (CursorMover)new RowsMovingForward(false) : new RowsMovingBackwards(false)));
                    }
                    else
                        ParkOnDefaultRow();
                }

                public void ParkOnRowAccordingToParkFilter(bool ifNotFoundParkOnDefaultRow)
                {
                    if (_parent._parent._task.From != null &&
                        _parent._options.ActivityStrategy.DoLocate())
                    {
                        if (IsFilterEmpty(_parent._parent._fixedParkOnRowFilterCollector))
                        {
                            if (ifNotFoundParkOnDefaultRow)
                                ParkOnDefaultRow();
                            else
                                ParkOnPreviouslyParkedRow(true);
                        }
                        else
                        {
                            ParkOnRow(_parent._parent._fixedParkOnRowFilterCollector, a => a(),
                                      a =>
                                      {
                                          a();
                                          if (!ifNotFoundParkOnDefaultRow && _parent._parent.StartFromFirstRowIfStartOnRowWhereFails)
                                              ParkOnFirstRow();
                                          else
                                              ParkOnDefaultRow();
                                      }, true);
                        }
                    }
                    else
                        ParkOnPreviouslyParkedRow(true);
                }

                bool IsFilterEmpty(FilterCondition fc)
                {
                    if (fc.IsEmpty)
                        return true;
                    var fcc = fc as FilterCollection;
                    if (fcc != null)
                        return fcc.IsEmptyRecursive;
                    return false;
                }

                public void ParkOnRow(FilterCollection usingThisFilter, bool ifNotFoundGoToPreviouslyParkedRow)
                {
                    ParkOnRow(usingThisFilter, a => a(),
                        a =>
                        {
                            if (ifNotFoundGoToPreviouslyParkedRow)
                                ParkOnPreviouslyParkedRow(true);
                            else
                            {
                                a();
                                ParkOnDefaultRow();
                            }
                        }, true);

                }

                bool _repositionToDefaultGridPosition = false;
                public void ParkOnRowForIncrementalSearch(FilterCollection usingThisFilter, ColumnBase column)
                {
                    _repositionToDefaultGridPosition = true;
                    var ok = true;
                    ParkOnRow(usingThisFilter, column.InvokeStartOnRowWhereErrorOnFailedIncrementalSearch,
                        a =>
                        {
                            column.InvokeStartOnRowWhereErrorOnFailedIncrementalSearch(a);
                            ok = false;
                            ParkOnPreviouslyParkedRow(false);
                        }, column.AllowParkOnNextInInrementalSearch());
                    if (ok && _parent._parent.IncrementalSearch != null)
                        _parent._parent.IncrementalSearch(new IncrementalSearchEventArgs(usingThisFilter));
                }

                public void ReloadData(bool refreshFilter)
                {
                    if (refreshFilter && this._parent._options.IsInsertActivityOrUpdateInInsert())
                    {
                        _parent._rows.ReloadDataInInsertActivity(
                            () =>
                            {
                                if (_parent._parent._allowUpdate.GetValue())
                                {
                                    SwitchToMode(new UpdateActivity());
                                    _repositionToDefaultGridPosition = true;
                                }
                                else if (!_parent._parent._stayInInsertActivityIfUpdateNotAllowed)
                                    _parent._options.EndTask();
                            });
                    }

                    _parent._options.ProvideQueryResultTo(new myQueryConsumer(_parent), refreshFilter);
                    if (refreshFilter)
                        _parent._forceReturnToStartOfRowAfterEnteringNextRow = true;
                }

                class myQueryConsumer : QueryConsumer
                {
                    TaskTypeInteractive _parent;

                    public myQueryConsumer(TaskTypeInteractive parent)
                    {
                        _parent = parent;
                    }

                    void SetNewRowsNavigator(RowsNavigator rn)
                    {
                        rn.YouAreReplacing(_parent._rowsNavigator);
                        _parent._rowsNavigator.Dispose();
                        _parent._rowsNavigator = rn;
                        if (_parent._rowsNavigatorStateBeforeTaskClosed != null)
                            _parent._rowsNavigator.RestoreState(_parent._rowsNavigatorStateBeforeTaskClosed);
                    }

                    public void UserResultProvider(QueryResultProvider provider)
                    {
                        _parent._options.MultipleRowsControl.Initialize(new QueryResultProviderToSubQueryResultProvider(provider),
                            obj => obj(new myRowInitializer(_parent._options)), _parent._parent.ShouldPreloadData(), SetNewRowsNavigator,
                            rowsOnScreen =>
                            {
                                var cs = GetCacheStratrgy(rowsOnScreen);
                                if (_parent._parent.ShouldPreloadData())
                                {
                                    var x = new QueryResultRowsNavigator(
                                        new QueryResultToNotResetable(() => provider.Preload()), provider.CreateTemporaryNewRow, cs);
                                    SetNewRowsNavigator(x);
                                    x.GoToAfterEndOfRows();
                                }
                                else
                                    SetNewRowsNavigator(new CachedRowsNavigator(provider, cs, rowsOnScreen));
                            });
                    }
                    CacheStrategy GetCacheStratrgy(RowsOnScreen r)
                    {
                        return _parent._parent._task.From == null || _parent._parent._task.From.Cached ||
                            _parent._options.ActivityStrategy.UseEmptyDataView() ? (CacheStrategy)new FullCache() :
                            (_parent._parent._task.From.ReuseSelectResultOnPaging ? (CacheStrategy)new PartialCache() : new NoCache(r));
                    }
                    class myRowInitializer : RowInitializer
                    {
                        RunToolsForTaskType _parent;

                        public myRowInitializer(RunToolsForTaskType parent)
                        {
                            _parent = parent;
                        }

                        public void InitRow(DataProviderRow row, Action rowShouldBeRemoved)
                        {
                            _parent.InitRow(row, new myInitHelper(rowShouldBeRemoved));
                        }

                        class myInitHelper : RowInitHelper
                        {
                            Action _discardRow;

                            public myInitHelper(Action discardRow)
                            {
                                _discardRow = discardRow;
                            }

                            public bool DoBeforeEnteringRowAndReturnTrueToContinueInit(DataProviderRow row, BeforeEnteringRow beforeEnteringRow)
                            {
                                return true;
                            }

                            public void ComputeNonDataItems(Action<bool> compute)
                            {
                            }

                            public bool DoInitAndReturnTrueToContinue(DataProviderRow row, InitRowAndReturnIfMatchesFilter initRowAndReturnIfMatchesFilter)
                            {
                                var x = initRowAndReturnIfMatchesFilter(row, false, true);
                                if (!x)
                                    _discardRow();
                                return x;
                            }

                            public void CleanUp(Action initCleanup)
                            {
                            }
                        }
                    }

                    public void UseQueryResult(ResetableQueryResult result, SubQueryResultProvider subQueryResultProvider)
                    {
                        _parent._options.MultipleRowsControl.Initialize(subQueryResultProvider,
                            obj => obj(new myRowInitializer(_parent._options)), _parent._parent.ShouldPreloadData(), SetNewRowsNavigator,
                            rowsOnScreen =>
                            {
                                var x = new QueryResultRowsNavigator(result, subQueryResultProvider.CreateTemporaryNewRow, GetCacheStratrgy(new DummyRowsOnScreen()));
                                SetNewRowsNavigator(x);
                                if (_parent._parent.ShouldPreloadData())
                                    x.GoToAfterEndOfRows();
                            });
                    }
                }

                public void RepaintGrid()
                {
                    _parent._options.MultipleRowsControl.Repaint();
                }

                public void RunTemplateView(ViewMode viewMode, Action runAfterClearingUI)
                {
                    _parent._options.SuspendRecomputeAndRestoreState(
                        () =>
                        {
                            var oldMode = _parent._viewMode;
                            _parent._viewMode = viewMode;
                            try
                            {
                                _parent._options.RemoveDisplayedDataFromForm();
                                runAfterClearingUI();
                                _parent._parent._form.SetTemplateMode(true);
                                _parent._enableDeleteRow(false);
                                _parent._enableDittoForRow(false);
                                _parent._enableInsertRow(false);
                                _parent._enableSelect(false);
                                ParkOnFirstRow();
                                _parent._position = 0;
                                _parent.ActivateCurrentColumnFirstTimeInARow();
                                _parent._options.RunInteractiveLoop(() => _parent._viewMode.ModeExited());
                            }
                            finally
                            {
                                _parent._enableSelect(true);
                                _parent._viewMode = oldMode;
                                try
                                {
                                    _parent.DoOnParkedColumn(item => item.LeaveColumn(() => { }, new LeaveColumnBehavior(false, true, false), new myDiplicateIndexCheckHelper(_parent, true)));
                                }
                                catch (FlowAbortException e)
                                {
                                    e.DoYourStuff();
                                }
                                _parent._parent._form.SetTemplateMode(false);
                                _parent._noParkedColumn = true;
                            }
                        });
                }

                public void RepositionGridToStartOnRowPosition()
                {
                    _repositionToDefaultGridPosition = true;
                }

                public void ExitTemplateView()
                {
                    _parent._parent._task.RaiseBeforeOtherQueuedCommands(Command.Exit);
                }

                public void NextRow()
                {
                    _navigator.Move(new RowsMovingForward(false));
                }

                public void PreviousRow()
                {
                    _navigator.Move(new RowsMovingBackwards(false));
                }

                void SwitchToMode(ActivityStrategy @new)
                {
                    _parent.SwitchToActivity(@new, true);
                }

                class dummyRowInitializer : RecomputeManager.RowInitializer
                {
                    dummyRowInitializer()
                    {
                    }

                    public static dummyRowInitializer Instance = new dummyRowInitializer();
                    public void Compute(bool specialComputeForNewRow)
                    {

                    }

                    public void ComputeUntil(ColumnBase column)
                    {
                    }

                    public void ExctractRecomputeOnly()
                    {
                    }

                    public void FinilizeCompute()
                    {
                    }

                    public bool ComputeExpression(Func<bool> condition, IdentifierProvider identifier)
                    {
                        return condition();
                    }
                }

                class myInitRowHelperForParkOnRow : RowInitHelper
                {
                    public bool GoodRow;
                    public bool DoBeforeEnteringRowAndReturnTrueToContinueInit(DataProviderRow row, BeforeEnteringRow beforeEnteringRow)
                    {
                        return true;
                    }

                    public void ComputeNonDataItems(Action<bool> compute)
                    {
                    }

                    public bool DoInitAndReturnTrueToContinue(DataProviderRow row, InitRowAndReturnIfMatchesFilter initRowAndReturnIfMatchesFilter)
                    {
                        GoodRow = initRowAndReturnIfMatchesFilter(row, false, true);
                        return GoodRow;
                    }

                    public void CleanUp(Action initCleanup)
                    {
                        initCleanup();
                    }
                }

                void ParkOnRow(FilterCondition locateFilter, Action<Action> invokeStartOnRowError, Action<Action> parkFailed, bool allowParkOnNext)
                {
                    bool foundLocatedRow = false;
                    DataProviderRow foundRow = null;

                    using (QueryResult source = _parent._rows.FetchRowsThatMatchFilterOrAreAfterIt(locateFilter, _parent._parent._reverseParkOnRowOrder))
                    {
                        var entireFilter = new FilterCollection();
                        ((InternalFilterCollector)entireFilter).Add(locateFilter);

                        Func<bool> checkNonKeyFilter =
                            () =>
                            {
                                var fc = new FilterOnColumns(dummyRowInitializer.Instance, false, true, DummyIdentifierProvider.Instance);
                                var f = fc as Filter;
                                if (_parent._parent.From != null)
                                {
                                    var filterColumns = new List<ColumnBase>();
                                    entireFilter.ApplyTo(new FilterRelevanceDecorator(
                                        new FilterOnColumns(dummyRowInitializer.Instance, false, true, DummyIdentifierProvider.Instance)
                                        , new DummyIdentifierProvider(
                                        c =>
                                        {
                                            filterColumns.Add(c);
                                            return true;
                                        })), true);
                                    foreach (var segment in _parent._parent.OrderBy.Segments)
                                    {
                                        if (segment.Column.Entity != _parent._parent.From) break;
                                        if (!filterColumns.Contains(segment.Column)) break;
                                        filterColumns.Remove(segment.Column);
                                    }
                                    f = new FilterRelevanceDecorator(fc, new DummyIdentifierProvider(c => filterColumns.Contains(c)));
                                }
                                entireFilter.ApplyTo(f, true);
                                return fc.GetIsTrue();
                            };
                        checkNonKeyFilter();
                        while (foundRow == null && source.MoveNext())
                        {
                            var rowMatchesCaseInsensitive = false;
                            var x = new myInitRowHelperForParkOnRow();
                            _parent._options.InitRow(source.Current, x);
                            if (!x.GoodRow) continue;
                            if (FilterCollection.IsTrue(entireFilter, false, true))
                            {
                                foundRow = source.Current;
                                foundLocatedRow = true;
                            }
                            else if (checkNonKeyFilter())
                            {
                                rowMatchesCaseInsensitive = FilterCollection.IsTrue(entireFilter, true, true);
                                if (!rowMatchesCaseInsensitive)
                                    foundRow = source.Current;
                            }
                        }

                        if (foundRow != null && (foundLocatedRow || allowParkOnNext))
                        {
                            if (!foundLocatedRow)
                            {
                                invokeStartOnRowError(
                                    () =>
                                    {
                                        Context.Current.CallStack.ClearEvents();
                                        if (_parent._parent.StartOnRowWhereError != null)
                                            _parent._parent.StartOnRowWhereError(new StartOnRowWhereErrorEventArgs(false));
                                    });
                            }
                            _parent._rows.SetPositionTo(foundRow, true, new DoNotRefetchCurrentRowRefetchStrategy());

                            _navigator.CollectStateForGrid(
                                view =>
                                {
                                    if (_repositionToDefaultGridPosition)
                                        view.Default();
                                    else
                                        view.AsBefore(foundRow);
                                }, false, new DoNotMoveTheFirstTime(new RowsMovingForward(false)));
                        }
                        else
                        {
                            parkFailed(
                                () =>
                                {
                                    _navigator.DoBeforeEnteringRow(
                                        () =>
                                        {
                                            if (_parent._options.ActivityStrategy.DoLocate())
                                            {
                                                Context.Current.CallStack.ClearEvents();
                                                if (_parent._parent.StartOnRowWhereError != null)
                                                    _parent._parent.StartOnRowWhereError(
                                                        new StartOnRowWhereErrorEventArgs(true));
                                            }
                                        });
                                });
                        }
                    }
                }

                public void ClearRowsCache()
                {
                    _parent._rows.ClearCache();
                }

                public void RefreshParkFilter()
                {
                    _parent.ResetFilters();
                }
            }

            void EnablePagingCommands()
            {
                var nextPageEnabled = true;
                var previousPageEnabled = true;
                if (CurrentRow != null)
                    _rows.DisablePagingCommands(
                        (firstRow, lastRow) =>
                        {
                            nextPageEnabled = lastRow == null || CurrentRow == null || (!(CurrentRow.IsEqualTo(lastRow) && !InsertAllowed()) && !_options.MultipleRowsControl.PagingWouldDoNothing(lastRow));
                            previousPageEnabled = firstRow == null || CurrentRow == null || (!CurrentRow.IsEqualTo(firstRow) && !_options.MultipleRowsControl.PagingWouldDoNothing(firstRow));
                        });
                _gotoNextPageEnabledListeners.ForEach(action => action(nextPageEnabled));
                _gotoPreviousPageEnabledListeners.ForEach(action => action(previousPageEnabled));
            }

            public void RecoverFromRowLevelExceptionWithoutRollback()
            {
                _position = 0;
                ActivateCurrentColumnFirstTimeInARow();
            }

            public bool FocusIsAllowedForAllControls()
            {
                return _viewMode.FocusIsAllowedForAllControls();
            }

            public void PrepareQueryEarly(Action prepare)
            {
            }

            public void ExpandAttemptedOnNonFocusableControl()
            {
                _parent._uiFlow.RunExpandEventOfParkedColumnEvenIfRaisedByOtherControls(RunParkedColumnExpandEvent);
            }

            public void CloseSemiModal(Action close, Action callAfterLeavingControl, bool closingAll)
            {
                if (_parent._disableClosingByClickOnParent && !closingAll) return;

                Action callAfterLeavingControlAndClose =
                    () =>
                    {
                        callAfterLeavingControl();
                        close();
                    };

                if (!_running)
                {
                    callAfterLeavingControlAndClose();
                    return;
                }
                _viewMode.DoAfterLeavingRow(
                    () =>
                    {
                        _parent.BeforeExiting(
                            () =>
                            {
                                RunInFlowContext(
                            () =>
                            {
                                _options.DoWhileCurrentCommandIs(Command.Exit,
                                    () =>
                                    {
                                        LeaveControl(
                                            () =>
                                            {
                                                callAfterLeavingControl();
                                                LeaveRow(delegate { close(); });
                                            },
                                            new LeaveColumnBehavior(_parent._task.RowWasChanged || !closingAll && !_parent._suppressInputValidationOfFocusedControlWhenClosingByClickOnParentAndRowHasNotChanged,
                                                true, true, _parent._task.RowWasChanged));
                                    });
                            }, new FlowSectionBrideToAction(visitor => visitor.SkipForward()));
                            });
                    }, callAfterLeavingControlAndClose);
            }

            public void DisposeGlobalHandler()
            {
            }

            public void SendCurrentRowTo(Action<DataProviderRow> action)
            {
                action(CurrentRow);
            }

            void LeaveRow(System.Action<Navigator> movementOrder)
            {
                LeaveRow(movementOrder, false, false, true, delegate { }, false, control => { }, true, true, _parent._forceInputValidationOfFocusedControlWhenLeavingRow && !StandingOnANewRow(), false);
            }

            void LeaveRowWithoutValidations(System.Action<Navigator> movementOrder)
            {
                LeaveRow(movementOrder, false, false, true, delegate { }, false, control => { }, true, true, false, false, true, delegate { }, false);
            }

            void LeaveRowAndReturnToStartOfRow(Action<Navigator> movementOrder)
            {
                LeaveRow(movementOrder, false, false, true, delegate { }, true, control => { }, true, true, false, false);
            }

            void LeaveAndDeleteRow(Action<Navigator> movementOrder)
            {
                LeaveRow(movementOrder, false, true, true, delegate { }, false, control => { }, false, true, false, false);
            }

            void SkipToFlowPosition(int position)
            {
                _position = -1;
                GoToUserFlowItem(
                    StandingOnANewRow() || position < 0 ? (GoToUserFlowItemHelper)new GoToUserFlowItemHelperForFirstMovement(StandingOnANewRow() &&
                    !_options.ActivityStrategy.UseEmptyDataView()) :
                    new GoToUserFlowItemHelperForSkip(_position, position, true));
            }

            void LeaveRow(Action<Navigator> movementOrder, bool forceLeaveRow, bool deleteRow, bool enterRow,
                Action beforeRowIsSaved,
                bool returnToStartOfRow, Action<GoToControl> provideGotoControl, bool cancelMultiSelection,
                bool removeEmptyNewRow, bool validateFocusedControl, bool forceMovementOrderAfterDeleteRow)
            {
                LeaveRow(movementOrder, forceLeaveRow, deleteRow, enterRow, beforeRowIsSaved, returnToStartOfRow, provideGotoControl,
                    cancelMultiSelection, removeEmptyNewRow, validateFocusedControl, forceMovementOrderAfterDeleteRow, false, delegate { }, false);
            }

            void LeaveRow(Action<Navigator> movementOrder, bool forceLeaveRow, bool deleteRow, bool enterRow, Action beforeRowIsSaved,
                bool returnToStartOfRow, Action<GoToControl> provideGotoControl, bool cancelMultiSelection, bool removeEmptyNewRow, bool validateFocusedControl, bool forceMovementOrderAfterDeleteRow, bool ignoreValidations, Action afterRowIsSaved,
                bool ignoreExitConditionAfterDeleteRowAfterLeavingIt)
            {
                var flowAborted = false;
                var oldPosition = _position;

                RunInFlowContext(() =>
                    {
                        LeaveControl(
                                delegate
                                {
                                    if (cancelMultiSelection)
                                        _rowSelection.CancelSelection();

                                    try
                                    {
                                        _forceReturnToStartOfRowAfterEnteringNextRow = false;
                                        SaveRow(new LeaveRowToolsClass(this, movementOrder, enterRow, forceLeaveRow, removeEmptyNewRow, beforeRowIsSaved, forceMovementOrderAfterDeleteRow, afterRowIsSaved, ignoreExitConditionAfterDeleteRowAfterLeavingIt),
                                                  delegate (Action andDo)
                                                  {
                                                      if (ignoreValidations)
                                                          andDo();
                                                      else
                                                      {
                                                          flowAborted = true;
                                                          GoToUserFlowItem(
                                                              new GoToUserFlowItemHelperForSkip(_position,
                                                                  _parent._uiFlow.GetItemCount(),
                                                                  delegate (ReachedItemOptions obj)
                                                                  {
                                                                      _options.PerformDuplicateIndexCheckForEntities();
                                                                      obj.ExitFlow();
                                                                      flowAborted = false;
                                                                      andDo();
                                                                  }));
                                                      }
                                                  }, deleteRow);
                                    }
                                    catch (FlowAbortException e)
                                    {
                                        e.DoYourStuff();
                                        if (!_options.TaskHasEnded())
                                            SkipToFlowPosition(oldPosition);
                                        return;
                                    }
                                    if (flowAborted || _options.TaskHasEnded()) return;
                                    Action gotoPosition =
                                        () =>
                                        {
                                            if (returnToStartOfRow || _forceReturnToStartOfRowAfterEnteringNextRow)
                                                SkipToFlowPosition(0);
                                            else
                                                SkipToFlowPosition(oldPosition);
                                        };
                                    provideGotoControl(
                                        (c, a) =>
                                        {
                                            var i = _parent._uiFlow.FindIndex(
                                                item =>
                                                {
                                                    var v = new UnderlyingUserFlowObjectVisitorClass();
                                                    item.WhoAreYouReally(v);
                                                    return v.Check(c);
                                                });
                                            if (i >= 0)
                                            {
                                                _position = -1;
                                                GoToUserFlowItem(new GoToUserFlowItemHelperForSkip(_position, i, true));
                                                if (_position == i) a();
                                                gotoPosition = () => { };
                                            }
                                        });
                                    gotoPosition();
                                }, new LeaveColumnBehavior(validateFocusedControl || _parent._task.RowWasChanged, true, true));
                    }, new FlowSectionBrideToAction(visitor => visitor.SkipForward()));
            }

            bool _forceReturnToStartOfRowAfterEnteringNextRow;

            void SaveRow(LeaveRowTools tools, FlowToEndOfRow flow, bool deleteRow)
            {
                _viewMode.SaveRow(
                    () =>
                    {
                        _saveRow(tools, flow, deleteRow);
                    });
            }

            delegate void LeaveRowDelegate(LeaveRowTools tools, FlowToEndOfRow flow, bool deleteRow);

            LeaveRowDelegate _saveRow;

            class LeaveRowToolsClass : LeaveRowTools
            {
                TaskTypeInteractive _parent;
                System.Action<Navigator> _movementOrder;
                bool _enterRow;
                bool _forceUserLeaveRow;
                Action _beforeRowIsSaved;
                bool _rowUpdatedToDB = false;
                bool _sortColumnsHaveBeenUpdated = false;
                bool _rowDeleted = false;
                bool _wasOnNewRow;
                bool _removeEmptyNewRow;
                bool _forceMovementOrderAfterDeleteRow;
                Action _afterRowIsSaved;
                bool _ignoreExitConditionAfterDeleteRowAfterLeavingIt;

                public LeaveRowToolsClass(TaskTypeInteractive parent, Action<Navigator> movementOrder, bool enterRow, bool forceUserLeaveRow, bool removeEmptyNewRow, Action beforeRowIsSaved, bool forceMovementOrderAfterDeleteRow, Action afterRowIsSaved, bool ignoreExitConditionAfterDeleteRowAfterLeavingIt)
                {
                    _parent = parent;
                    _movementOrder = movementOrder;
                    _enterRow = enterRow;
                    _forceUserLeaveRow = forceUserLeaveRow;
                    _beforeRowIsSaved = beforeRowIsSaved;
                    _removeEmptyNewRow = removeEmptyNewRow;
                    _wasOnNewRow = _parent.StandingOnANewRow();
                    _forceMovementOrderAfterDeleteRow = forceMovementOrderAfterDeleteRow;
                    _afterRowIsSaved = afterRowIsSaved;
                    _ignoreExitConditionAfterDeleteRowAfterLeavingIt = ignoreExitConditionAfterDeleteRowAfterLeavingIt;
                }

                void RemoveCurrentRowAndMoveBackOneRow()
                {
                    _parent._rowSelection.Remove(_parent.CurrentRow);
                    _parent.RemoveCurrentRow(true, () => { });
                    _rowDeleted = true;
                }

                public void RowWasLeft(bool rowDeleted)
                {
                    _parent._denyUndoForCurrentRow = false;
                    _parent._enableUndo(true);
                    _parent._saveRow =
                        delegate (LeaveRowTools tools, FlowToEndOfRow flow, bool row)
                        {
                            tools.RowWasLeft(false);
                        };

                    var newRowRemovedFromEndOfDataView = false;
                    if (_parent.CurrentRow != null && (_removeEmptyNewRow && _parent.CurrentRow.IsNewRow() || _parent._parent.From == null && _parent._options.ActivityStrategy.UseEmptyDataView()))
                    {
                        RemoveCurrentRowAndMoveBackOneRow();
                        newRowRemovedFromEndOfDataView = _parent._rows.CurrentRowIsLast();
                    }

                    if (!_beforeRowIsSavedRunned)
                        _beforeRowIsSaved();
                    _afterRowIsSaved();

                    if (_parent._options.TaskHasEnded())
                        return;

                    var doBeforeEnteringRow = new List<Action>();
                    var parkedRowIndex = _parent._options.MultipleRowsControl.GetParkedRowIndex();
                    Navigator nav = new NavigatorClass(_parent, _rowDeleted, parkedRowIndex == -1 ? _parent._parkedRowIndexBeforeTaskClosed : parkedRowIndex, _wasOnNewRow,
                        action1 => doBeforeEnteringRow.Add(action1));

                    if (!_parent._currentModeDoesNotAllowReloadDataAfterSavingRow)
                    {
                        if (newRowRemovedFromEndOfDataView)
                            nav.RefreshDisplayedData(true, false, false, false);
                        else if ((_rowUpdatedToDB || ShouldAlwaysPerformUserLeaveRow(false)) &&
                            (_parent._parent._reloadDataAfterLeaveRow() || _sortColumnsHaveBeenUpdated && _parent._parent.ReloadDataAfterUpdatingOrderByColumns))
                            nav.RefreshDisplayedData(_parent._parent.CurrentHandledCommand != Command.ReloadData, false, _sortColumnsHaveBeenUpdated, _sortColumnsHaveBeenUpdated && _parent._parent.ReloadDataAfterUpdatingOrderByColumns);
                    }

                    if (rowDeleted && !_forceMovementOrderAfterDeleteRow)
                    {
                        _parent._options.ClearValuesForDitto();
                        nav.Move(new RowsMovingForward(false));
                    }
                    else
                    {
                        if (!_parent.StandingOnANewRow())
                            _parent._options.StoreValuesForDitto();
                        _movementOrder(nav);
                    }
                    nav.MovementCompleted();
                    if (_parent._options.TaskHasEnded())
                        return;
                    if (_parent._rows.PositionOutsideKnownList())
                    {
                        _parent._options.MultipleRowsControl.Clear();
                        _parent._options.ActivityStrategy.NoRowsFound(nav.CreateNewRow,
                            action =>
                            {
                                if (_parent._parent._switchToInsertWhenNoRows)
                                {
                                    var allowInsert = false;
                                    action(() => allowInsert = _parent._parent._allowInsert.GetValue());
                                    if (allowInsert)
                                    {
                                        nav.Reload(
                                            reloader =>
                                            {
                                                reloader.SetActivity(new InsertActivity());
                                                reloader.ReloadData(false);
                                                reloader.ParkOnFirstRow();
                                                nav.CreateNewRow();
                                            });
                                    }
                                    else _parent._parent.ExitedBecauseThereAreNoRowsAndInsertActivityIsNotAllowed = true;
                                }
                            });
                        _parent._currentModeDoesNotAllowReloadDataAfterSavingRow = true;
                    }
                    if (_parent._parent.From != null)
                        _parent._rows.ActivateRowNavigationCommands(
                            activator =>
                            {
                                activator.EnableGotoNextRow(
                                    nextRowEnabled =>
                                    {
                                        if (!nextRowEnabled)
                                            nextRowEnabled = _parent.InsertAllowed();
                                        _parent._gotoNextRowEnabledListeners.ForEach(action => action(nextRowEnabled));
                                    });
                                activator.EnableGotoPreviousRow(
                                    previousRowEnabled =>
                                    {
                                        if (!previousRowEnabled)
                                            previousRowEnabled = _parent._options.ActivityStrategy.UseEmptyDataView();
                                        _parent._gotoPreviousRowEnabledListeners.ForEach(action => action(previousRowEnabled));
                                    });

                                _parent.EnablePagingCommands();
                            });

                    if (_enterRow)
                    {
                        _parent._options.NavigationCompleted(
                            x =>
                            {
                                if (_parent._rows.PositionOutsideKnownList())
                                {
                                    x.CallMeIfThereIsNoCurrentRow();
                                    if (_parent._parent._switchToInsertWhenNoRows)
                                    {
                                        _parent._options.EndTask();
                                    }
                                    else
                                    {
                                        if (_parent._parent.NoDataStateEntered != null)
                                            _parent._parent.NoDataStateEntered();
                                        x.SwichToNoRowState(() => !_parent.NoData);
                                        if (_parent._parent._checkExitBeforeRowWhenNoRows)
                                            _parent._options.ShouldExitBeforeEnterRow();
                                    }
                                }
                                else
                                {
                                    doBeforeEnteringRow.ForEach(action => action());
                                    x.SendCurrentRowToMe(
                                        () =>
                                        {
                                            _parent._saveRow =
                                                (tools, flow, deleteRow) =>
                                                    _parent._options.LeaveRow(tools,
                                                        andDo => flow(() =>
                                                                      {
                                                                          var o = _parent._saveRow;
                                                                          _parent._saveRow = (rowTools, row, b) => rowTools.RowWasLeft(false);
                                                                          try
                                                                          {
                                                                              andDo();
                                                                          }
                                                                          catch (Exception)
                                                                          {
                                                                              _parent._saveRow = o;
                                                                              throw;
                                                                          }
                                                                      }), deleteRow);
                                            if (!_parent._options.ActivityStrategy.IsNewRow())
                                                _parent._options.SetOriginalValues();
                                            _parent._options.ComputeNonDataItems();
                                        }, () => _parent._newRowEntered = _parent.StandingOnANewRow());
                                }
                            }, _parent._enableInsertRow, _parent._enableDeleteRow, _parent._enableDittoForRow);
                        _parent._rowSelection.RowEntered();
                        if (_parent._parent._undoChangesInRowRevertsControllerState)
                        {
                            _parent._localColumnsStateOnEnterRow = new SavedStateClass();
                            _parent._options.AddStateTo(_parent._localColumnsStateOnEnterRow);
                        }
                    }
                }

                public Bool ShouldAlwaysPerformUserLeaveRow(bool hasAnyRelationThatShouldInsert)
                {
                    return _forceUserLeaveRow || _parent._parent._forceLeaveRow();
                }

                bool _beforeRowIsSavedRunned;
                public void DoThingsBeforeSavingRowToDatabase()
                {
                    _beforeRowIsSavedRunned = true;
                    _beforeRowIsSaved();
                }

                public void DoOnRow(Action<Row> action)
                {
                    action(new DataProviderRowAdapter(this, _parent.CurrentRow));
                }

                public bool HasUserFlow { get { return true; } }
                public void Aborted(Action quitRowWithoutThrowingException)
                {
                }

                public void RowMarkedForSaving()
                {
                    _rowUpdatedToDB = true;
                }

                public bool EvaluateExitCondition(bool rowDeletedDueToDeleteRowAfterLeavingIt)
                {
                    return !_ignoreExitConditionAfterDeleteRowAfterLeavingIt || !rowDeletedDueToDeleteRowAfterLeavingIt;
                }

                class DataProviderRowAdapter : Row
                {
                    LeaveRowToolsClass _parent;
                    DataProviderRow _row;

                    public DataProviderRowAdapter(LeaveRowToolsClass parent, DataProviderRow row)
                    {
                        _parent = parent;
                        _row = row;
                    }

                    public void Update()
                    {
                        if (_parent._parent._parent.OrderBy != null)
                        {
                            foreach (var seg in _parent._parent._parent.OrderBy.Segments)
                            {
                                if (seg.Column.IsInUseAndWasChanged)
                                    _parent._sortColumnsHaveBeenUpdated = true;
                            }
                        }
                        _row.UpdateDatabaseAcordingToValues();
                        if (_row.HasJoins())
                            _parent._parent._rows.AddRowToReloadTheNextTimeItBecomesCurrent(_row);
                    }

                    public void Delete()
                    {
                        _row.Delete();
                        _parent.RemoveCurrentRowAndMoveBackOneRow();
                    }

                    public void DoUpdateOrInsertOnSavingRow()
                    {
                        _row.DoUpdateOrInsertOnSavingRow();
                    }

                    public void DoDeleteOnSavingRow()
                    {
                        _row.DoDeleteOnSavingRow();
                    }
                }
            }

            void RunParkedColumnExpandEvent(Action doDefault)
            {
                _parkedColumn.DoExpand(GoToNextColumn, doDefault);
            }

            void RunParkedColumnExpandEvent()
            {
                RunParkedColumnExpandEvent(() => { });
            }

            void Expand()
            {
                if (_viewMode.IsFlowDisabled())
                    RunParkedColumnExpandEvent(() => { });
                else
                {

                    Action<bool, Action> doExpand =
                        (before, runIfFailed) =>
                        {
                            int testedPosition = _position + (before ? -1 : 1);
                            if (testedPosition >= 0 && testedPosition < _parent._uiFlow.GetItemCount())
                            {
                                UserFlowConditionalItem item =
                                    _parent._uiFlow.GetUserConditionalItemAtIndex(testedPosition);
                                if (before && item.CanYouExpandBefore() ||
                                    !before && item.CanYouExpandAfter())
                                {
                                    var leaveColumnWithFlowBackward = false;
                                    DoOnParkedColumn(column => leaveColumnWithFlowBackward = column.LeaveColumnWithFlowBackwardInExpand());
                                    LeaveControlAndGoTo(new GoToUserFlowItemHelperForExpand(before,
                                                                                            () =>
                                                                                            {
                                                                                                if (before) _position -= 2;
                                                                                            }, leaveColumnWithFlowBackward), false);
                                }
                                else
                                    runIfFailed();
                            }
                            else
                                runIfFailed();
                        };

                    doExpand(false, () => doExpand(true, () => RunParkedColumnExpandEvent(() => LeaveControl(() => { }, new LeaveColumnBehavior(true, true, false)))));
                }
            }

            void SwitchToActivity(ActivityStrategy newActivity, bool whileReloading, bool causedByCommand = false)
            {
                if (whileReloading)
                    Array.ForEach(new[] { _parent._allowUpdate, _parent._allowInsert,
                        _parent._allowBrowse, _parent._allowActivitySwitch }, value => value.GetValue());

                newActivity.AffectUI(_parent._form);
                _options.SwitchToActivity(newActivity, causedByCommand);

                if (!whileReloading) return;

                if (newActivity.UseEmptyDataView())
                    _currentModeDoesNotAllowReloadDataAfterSavingRow = true;
                _currentActivityAllowsEditing(_options.ActivityStrategy.AllowsEditing());

            }

            void AddSwitchToActivityAction(EventHandlerBuilder builder, Command command, ActivityStrategy strategy,
                AllowActivityValue allow)
            {
                builder.Add(command,
                    delegate
                    {
                        _viewMode.DoAfterLeavingRow(
                            () =>
                            {
                                var old = _options.ActivityStrategy;

                                Reload(delegate (Reloader reloader)
                                {
                                    reloader.RepositionGridToStartOnRowPosition();
                                    if (strategy.UseEmptyDataView() || (old.UseEmptyDataView() && !strategy.UseEmptyDataView()))
                                        reloader.ReloadData(false);
                                    reloader.ParkOnPreviouslyParkedRow(false);
                                }, false, () =>
                                {
                                    old = _options.ActivityStrategy;
                                    SwitchToActivity(strategy, true, true);
                                });
                            }, () => _parent.Raise(command));
                    },
                    delegate (Action<bool> obj)
                    {
                        bool allowSpecificSwitch = true;
                        bool allowSwitch = true;


                        allow.AddListener((a) =>
                                              {
                                                  allowSpecificSwitch = a;
                                                  obj(allowSpecificSwitch && allowSwitch);
                                              }, _disposeAtEndOfExcecutions.Add);
                        _parent._allowActivitySwitch.AddListener(a =>
                        {
                            allowSwitch = a;
                            obj(allowSpecificSwitch && allowSwitch);
                        }, _disposeAtEndOfExcecutions.Add);
                    });
            }
            void RemoveCurrentRow(bool moveBackOneRowAfterCurrentRowIsRemoved, Action rowRemovedFromGrid)
            {
                DataProviderRow currentRow = CurrentRow;
                _rows.RemoveCurrentRow(moveBackOneRowAfterCurrentRowIsRemoved);
                _options.MultipleRowsControl.Remove(currentRow, rowRemovedFromGrid);
                _rowSelection.Remove(currentRow);
            }

            RowSelectionStrategy _rowSelection = new SingleSelection();

            class SingleSelection : RowSelectionStrategy
            {
                public void AddNavigationActions(Command mavigateWhileMultiSelectingCommand, Command mavigateAndSelectCommand, Action<Action<Action<Navigator>>> action, EventHandlerBuilder builder)
                {
                }

                public void WrapEventInvokation(Action action, Action raiseActionAgain)
                {
                    action();
                }

                public void AddActions(EventHandlerBuilder builder)
                {

                }

                public bool IsRowSelected(DataProviderRow row, bool activeRowConsideredSelected)
                {
                    return activeRowConsideredSelected;
                }

                public void Remove(DataProviderRow row)
                {
                }

                public void CancelSelection()
                {

                }

                public void DeleteSelected(Action deleteCurrentRow)
                {
                    deleteCurrentRow();
                }

                public void GotoRow(DataProviderRow row, bool whileMultiselecting, bool multiselectToRow, Action doAfterLeavingRow, Action doDefault, Action<GoToControl> provideGotoControl)
                {
                    doDefault();
                }

                public void RowEntered()
                {
                }

                public SelectedRowsData GetSelectedRowsData()
                {
                    return DummySelectedRowsData.Instance;
                }

                public SelectedRows GetSelectedRows()
                {
                    return DummySelectedRowsData.Instance;
                }

                public void Select(DataProviderRow row, bool clearPreviousSelection, bool selectRange)
                {
                }

                public void RunActionWhichMayCauseNavigationAwayFromYou(Action action)
                {
                    action();
                }

                public bool AllowRepeatingRaisedCommandInMultiSelect()
                {
                    return true;
                }
            }

            delegate void AddRowNavigationAction(Command command, Command mavigateAndSelectCommand, Command mavigateWhileMultiSelectingCommand, Action<Action<Action<Navigator>>> action, Action<Action<bool>> notifyEnabledTo);

            bool IsUndoCacelled()
            {
                if (_denyUndoForCurrentRow) return true;
                if (_parent.Undoing != null)
                {
                    CancelEventArgs e = new CancelEventArgs();
                    _parent.Undoing(e);
                    if (e.Cancel)
                        return true;
                }
                return false;
            }

            List<Action<bool>> _gotoNextRowEnabledListeners;
            List<Action<bool>> _gotoPreviousRowEnabledListeners;

            List<Action<bool>> _gotoNextPageEnabledListeners;
            List<Action<bool>> _gotoPreviousPageEnabledListeners;

            bool _taskEndedByUndoChangesInRowAndExit = false;
            void AddActionsTo(EventHandlerBuilder builder)
            {
                System.Collections.Generic.List<Action<bool>> currentActivityAllowsEditingListeners =
                    new List<Action<bool>>();

                _currentActivityAllowsEditing =
                    delegate (bool obj)
                    {
                        currentActivityAllowsEditingListeners.ForEach(
                            delegate (Action<bool> obj1)
                            {
                                obj1(obj);
                            });
                    };

                builder.Add(Command.Expand,
                    (ctrl, args) =>
                    {
                        if (ctrl == null) return;
                        var c = args.Length > 0 ? args[args.Length - 1] as ControlBase : null;
                        if (_parkedColumn.Matches(ctrl) && (c == null || c == ctrl) || ctrl.AllowedToCauseExpandOfOtherControls())
                            Expand();
                        else
                            _parent._uiFlow.RunExpandEventOfParkedColumnEvenIfRaisedByOtherControls(RunParkedColumnExpandEvent);
                    },
                    delegate (Action<bool> obj) { _currentFlowItemCanExpand = obj; });
                builder.Add(Command.GoToNextControl, delegate { GoToNextColumn(); });
                builder.Add(Command.GoToPreviousControl, delegate
                {
                    LeaveControlAndGoTo(new GoToUserFlowItemHelperForTabMovement(Direction.Backward));
                });

                builder.Add(Command.GoToLastControl,
                            delegate
                            {
                                LeaveControlAndGoTo(new GoToUserFlowItemHelperForFirstLastControl(false, _position, _parent._uiFlow.GetLastColumnPosition()));
                            });
                builder.Add(Command.GoToFirstControl,
                            delegate
                            {
                                LeaveControlAndGoTo(new GoToUserFlowItemHelperForFirstLastControl(true, _position, _parent._uiFlow.GetFirstColumnPosition()));
                            });

                builder.Add(Command.UndoChangesInRow,
                    delegate
                    {
                        _viewMode.Exit(
                            () =>
                            {
                                if (!IsUndoCacelled()) UndoChangedInCurrentRow(false);
                            });
                    }, n =>
                    {
                        n(true);
                        _enableUndo = n;
                    });

                builder.Add(Command.UndoChangesInRowAndExit,
                            delegate
                            {
                                _parent.BeforeExiting(() =>
                                    {
                                        if (IsUndoCacelled())
                                            _parent._form.HandleExitCommand(() => LeaveRowWithoutValidations(delegate { _options.EndTask(); _taskEndedByUndoChangesInRowAndExit = true; }));
                                        else
                                            UndoChangedInCurrentRow(true);
                                    });
                            });
                builder.Add(Command.Select,
                    delegate
                    {
                        LeaveRow(delegate { _options.EndTask(); }, true, false, true, delegate { }, false, control => { }, true, true, true, false);
                    }, new ConditionAgregator(
                                    delegate (ConditionSourceCollector collector)
                                    {
                                        collector.AddSource(
                                            delegate (Action<bool> obj) { obj(_parent._allowSelect); });
                                        collector.AddSource(
                                            delegate (Action<bool> obj1)
                                            {
                                                obj1(true);
                                                _enableSelect = obj1;
                                            });
                                    }).AddListener);

                builder.Add(Command.ReloadData,
                    (ctrl, parameters) =>
                    {
                        Number reloadType = 0;
                        if (parameters != null && parameters.Length > 0 && parameters[0] != null)
                            if (!Number.TryCast(parameters[0], out reloadType))
                                reloadType = 0;
                        Reload(
                            delegate (Reloader reloader)
                            {
                                reloader.RefreshParkFilter();
                                reloader.ReloadData(true);

                                switch ((int)reloadType)
                                {
                                    case 1:
                                        reloader.RepositionGridToStartOnRowPosition();
                                        reloader.ParkOnRowAccordingToParkFilter(true);
                                        break;
                                    case 2:
                                        reloader.ParkOnDefaultRow();
                                        break;
                                    default:
                                        reloader.ParkOnPreviouslyParkedRow(true);
                                        break;
                                }
                            }, true, delegate { });
                    });

                if (_parent._allowSwitchTo())
                {
                    AddSwitchToActivityAction(builder, Command.SwitchToUpdateActivity, new UpdateActivity(),
                                              _parent._allowUpdate);
                    if (_options.MultipleRowsControl.AllowInsertActivity())
                        AddSwitchToActivityAction(builder, Command.SwitchToInsertActivity, new InsertActivity(),
                                                  _parent._allowInsert);
                }
                AddSwitchToActivityAction(builder, Command.SwitchToBrowseActivity, new BrowseActivity(),
                    _parent._allowBrowse);

                AddRowNavigationAction addRowNavigationAction =
                    delegate (Command command, Command mavigateAndSelectCommand, Command mavigateWhileMultiSelectingCommand,
                        Action<Action<Action<Navigator>>> action, Action<Action<bool>> notifyEnabledTo)
                    {
                        builder.Add(command, (control, args) => action(movementOrder => LeaveRow(movementOrder)), notifyEnabledTo);
                        _rowSelection.AddNavigationActions(mavigateWhileMultiSelectingCommand, mavigateAndSelectCommand, action, builder);
                    };

                _gotoNextRowEnabledListeners = new List<Action<bool>>();
                _gotoPreviousRowEnabledListeners = new List<Action<bool>>();
                _gotoNextPageEnabledListeners = new List<Action<bool>>();
                _gotoPreviousPageEnabledListeners = new List<Action<bool>>();

                builder.Add(Command.GoToNextRow,
                            delegate { _options.MultipleRowsControl.GotoNextOrPreviousRow(() => LeaveRow(navigator => navigator.Move(new RowsMovingForward(true)))); }, _gotoNextRowEnabledListeners.Add);
                addRowNavigationAction(null, Command.MultiSelectToNextRow, Command.GoToNextRowWhileMultiSelecting,
                    action => action(navigator => navigator.Move(new RowsMovingForward(false))), _gotoNextRowEnabledListeners.Add);
                builder.Add(Command.GoToPreviousRow,
                            delegate { _options.MultipleRowsControl.GotoNextOrPreviousRow(() => LeaveRow(navigator => navigator.Move(new RowsMovingBackwards(true)))); }, _gotoPreviousRowEnabledListeners.Add);
                addRowNavigationAction(null, Command.MultiSelectToPreviousRow, Command.GoToPreviousRowWhileMultiSelecting,
                    action => action(navigator => navigator.Move(new RowsMovingBackwards(true))), _gotoPreviousRowEnabledListeners.Add);

                builder.Add(Command.SaveCurrentRow, delegate
                {
                    if (!_rows.PositionOutsideKnownList())
                        LeaveRowAndReturnToStartOfRow(
                            delegate (Navigator obj)
                            {
                                _options.ClearRelationCache();
                                _reloadDataOnInit = true;
                                obj.Move(new DoNotMoveTheFirstTime(new RowsMovingForward(true)));
                            });
                });
                if (_parent._allowCRUD())
                {
                    builder.Add(Command.InsertRow,
                                delegate { LeaveRow(delegate (Navigator obj) { obj.CreateNewRow(); }); },
                                new ConditionAgregator(
                                    delegate (ConditionSourceCollector collector)
                                    {
                                        collector.AddSource(
                                            delegate (Action<bool> obj)
                                            {
                                                _parent._allowInsertInUpdateActivity.AddListener(obj, _disposeAtEndOfExcecutions.Add);
                                            });

                                        collector.AddSource(
                                            delegate (Action<bool> obj)
                                            {
                                                _parent._allowInsert.AddListener(obj, _disposeAtEndOfExcecutions.Add);
                                            });

                                        collector.AddSource(
                                            delegate (Action<bool> obj) { _enableInsertRow = obj; });
                                        collector.AddSource(
                                            delegate (Action<bool> obj) { currentActivityAllowsEditingListeners.Add(obj); });
                                    }).AddListener);
                    builder.Add(Command.DeleteRow,
                                delegate
                                {
                                    if (_parent.Deleting != null)
                                    {
                                        CancelEventArgs e = new CancelEventArgs();
                                        _parent.Deleting(e);
                                        if (e.Cancel)
                                            return;
                                    }
                                    _rowSelection.DeleteSelected(
                                        () =>
                                        {
                                            LeaveAndDeleteRow(
                                                delegate (Navigator navigator)
                                                {
                                                    navigator.Move(new RowsMovingForward(false));
                                                });
                                        });
                                },
                                new ConditionAgregator(
                                    delegate (ConditionSourceCollector collector)
                                    {
                                        collector.AddSource(
                                            delegate (Action<bool> obj) { currentActivityAllowsEditingListeners.Add(obj); });
                                        collector.AddSource(
                                            delegate (Action<bool> obj1) { _enableDeleteRow = obj1; });
                                        collector.AddSource(
                                            delegate (Action<bool> obj)
                                            {
                                                _parent._allowDelete.AddListener(obj,
                                                                                         _disposeAtEndOfExcecutions.Add);
                                            });

                                    }).AddListener);
                }
                Action<Scroller, Action<Action<Navigator>>> gotoPage =
                    (scroller, leaveRow) => _options.MultipleRowsControl.ScrollScreen(scroller, action => leaveRow(navigator => action(navigator, mover => Step(mover, true, false))));

                addRowNavigationAction(Command.GoToNextPage, Command.MultiSelectToNextPage, Command.GoToNextPageWhileMultiSelecting,
                    action => gotoPage(new NextScroller(), action), _gotoNextPageEnabledListeners.Add);
                addRowNavigationAction(Command.GoToPreviousPage, Command.MultiSelectToPreviousPage, Command.GoToPreviousPageWhileMultiSelecting,
                    action => gotoPage(new PreviousScroller(), action), _gotoPreviousPageEnabledListeners.Add);

                Action<Scroller, Action<Action<Navigator>>> gotoEdge =
                    (scroller, leaveRow) => _options.MultipleRowsControl.ScrollToEdgeRow(scroller, action => leaveRow(navigator => action(navigator, mover => Step(mover, true, false))));

                builder.Add(Command.GoToBottomGridRow, (control, args) => gotoEdge(new NextScroller(), movementOrder => LeaveRow(movementOrder)));
                builder.Add(Command.GoToTopGridRow, (control, args) => gotoEdge(new PreviousScroller(), movementOrder => LeaveRow(movementOrder)));


                Action<Command, Command, ReloadAction, Action<Action<bool>>> addRowNavigationCommandWithReload =
                    (command, commandWhileMultiSelecting, action, notifyEnabledTo) => addRowNavigationAction(command, null, commandWhileMultiSelecting, action1 => action1(navigator => navigator.Reload(action)), notifyEnabledTo);

                addRowNavigationCommandWithReload(Command.GoToFirstRow, Command.GoToFirstRowWhileMultiSelecting, reloader => reloader.ParkOnFirstRow(),
                    action =>
                    {
                        if (_parent._enableGotoFirstRowCommandWhenCurrentRowIsFirst)
                            action(true);
                        else
                            _gotoPreviousRowEnabledListeners.Add(action);
                    });

                addRowNavigationCommandWithReload(Command.GoToLastRow, Command.GoToLastRowWhileMultiSelecting, reloader => reloader.ParkOnLastRow(),
                                        action =>
                                        {
                                            if (_parent._enableGotoLastRowCommandWhenCurrentRowIsLast)
                                                action(true);
                                            else
                                                _gotoNextRowEnabledListeners.Add(action);
                                        });

                builder.Add(Command.SetFocusedControlValueToNull,
                    delegate
                    {
                        _parkedColumn.SetToNull();
                        GoToNextColumn();
                    },
                    new ConditionAgregator(
                        delegate (ConditionSourceCollector collector)
                        {
                            collector.AddSource(
                                delegate (Action<bool> obj) { currentActivityAllowsEditingListeners.Add(obj); });
                            collector.AddSource(
                                delegate (Action<bool> obj) { _enableSetToNull = obj; });
                        }).AddListener);
                builder.Add(Command.SetFocusedControlValueSameAsInPreviousRow,
                    delegate
                    {
                        _parent._form.UndoLastEdit();
                        _parkedColumn.Ditto();
                        GoToNextColumn();
                    },
                    new ConditionAgregator(
                        delegate (ConditionSourceCollector collector)
                        {
                            collector.AddSource(
                                delegate (Action<bool> obj) { _enableDittoForRow = obj; });
                            collector.AddSource(
                                delegate (Action<bool> obj) { _enableDittoForControl = obj; });
                        }).AddListener);

                builder.Add(Command.RefreshDisplayedData,
                    delegate
                    {
                        LeaveRowAndReturnToStartOfRow(
                            obj =>
                            {
                                _options.ClearRelationCache();
                                _reloadDataOnInit = true;
                                obj.RefreshDisplayedData(false, true, false, false);
                                obj.Move(new DoNotMoveTheFirstTime(new RowsMovingForward(false)));
                            });
                    });
                builder.Add(Command.Exit,
                    delegate
                    {
                        _viewMode.Exit(() => _parent.BeforeExiting(() => _parent._form.HandleExitCommand(
                            () => LeaveRow(obj => _options.EndTask(), false, false, true, delegate { }, false,
                                control => { }, false, true, false, true))));
                    });

                _rowSelection.AddActions(builder);

                _gotoNextRowEnabledListeners.ForEach(action => action(true));
                _gotoPreviousRowEnabledListeners.ForEach(action => action(true));
                _gotoNextPageEnabledListeners.ForEach(action => action(true));
                _gotoPreviousPageEnabledListeners.ForEach(action => action(true));
            }

            System.Action<bool> _enableDeleteRow = delegate { };
            System.Action<bool> _enableInsertRow = delegate { };
            System.Action<bool> _enableSetToNull = delegate { };
            System.Action<bool> _enableDittoForRow = delegate { };
            System.Action<bool> _enableDittoForControl = delegate { };
            System.Action<bool> _enableSelect = delegate { };

            class NavigatorClass : Navigator
            {
                TaskTypeInteractive _parent;

                delegate void CreateNewRowDelegate(Action runIfFailed);
                CreateNewRowDelegate _createNewRow;
                bool _afterRowWasDeleted;
                int _previousParkedRowIndex;
                bool _wasOnNewRow;
                bool _newRowWasNotFoundWhereItWasSupposedToBe;
                Action<Action> _doBeforeEnteringRow;
                bool _movementCompleted;

                public NavigatorClass(TaskTypeInteractive parent, bool afterRowWasDeleted, int previousParkedRowIndex, bool wasOnNewRow,
                    Action<Action> doBeforeEnteringRow)
                {
                    _parent = parent;
                    _afterRowWasDeleted = afterRowWasDeleted;
                    _previousParkedRowIndex = previousParkedRowIndex;
                    _wasOnNewRow = wasOnNewRow;
                    _doBeforeEnteringRow = doBeforeEnteringRow;
                    _createNewRow =
                        delegate (Action runIfFailed)
                        {
                            _parent._options.ActivityStrategy.CreateNewRow(
                                _parent._parent._allowInsertInUpdateActivity.GetValue(),
                                () => _parent._parent._allowInsert.GetValue(),
                                delegate (ActivityStrategy activity)
                                {
                                    DataProviderRow oldRow = _parent._rows.PositionOutsideKnownList() ? null : _parent.CurrentRow;
                                    if (!_movementCompleted)
                                        _parent._options.InitRow(oldRow == null ? DummyDataProviderRow.Instance : oldRow, new myRowInitHelperForInitBeforeCreateNewRow());
                                    _parent.SwitchToActivity(activity, false);
                                    _parent._rows.InsertRowAfterCurrentPosition();
                                    _parent._options.InitNewRow(_parent.CurrentRow, true, true);
                                    if (oldRow != null)
                                        _parent._options.MultipleRowsControl.InsertCurrentState(oldRow);
                                    else
                                        _parent._options.MultipleRowsControl.AddCurrentState();
                                    _createNewRow = delegate { };
                                }, runIfFailed);
                        };
                }

                class myRowInitHelperForInitBeforeCreateNewRow : RowInitHelper
                {
                    public bool DoBeforeEnteringRowAndReturnTrueToContinueInit(DataProviderRow row, BeforeEnteringRow beforeEnteringRow)
                    {
                        return true;
                    }

                    public void ComputeNonDataItems(Action<bool> compute)
                    {
                        compute(true);
                    }

                    public bool DoInitAndReturnTrueToContinue(DataProviderRow row, InitRowAndReturnIfMatchesFilter initRowAndReturnIfMatchesFilter)
                    {
                        return initRowAndReturnIfMatchesFilter(row, true, false);
                    }

                    public void CleanUp(Action initCleanup)
                    {
                        initCleanup();
                    }
                }

                public void Move(CursorMover directedRows)
                {
                    GridParkedRow parkedRow = _parent._options.MultipleRowsControl.GetGridParkedRow();
                    CursorMover cursorMover = _afterRowWasDeleted ? directedRows.AfterRowWasDeleted() :
                        _newRowWasNotFoundWhereItWasSupposedToBe ? directedRows.NewRowWasNotFoundWhereItWasSupposedToBe() : directedRows;
                    _newRowWasNotFoundWhereItWasSupposedToBe = false;
                    var doNotCreateRow = false;
                    if (_parent.Move(cursorMover, true, false, () => doNotCreateRow = true, false))
                        cursorMover.MoveOne(parkedRow);
                    else
                    {
                        Action reverseMovement =
                                delegate
                                {
                                    var reverse = cursorMover.Reverse();
                                    if (!_parent.Move(reverse, true, false, () => { }, false))
                                    {
                                        if (reverse.ShouldCreateANewRowIfAtEnd())
                                            _createNewRow(delegate { });
                                    }
                                };
                        if (!doNotCreateRow && cursorMover.ShouldCreateANewRowIfAtEnd() && _parent._rows.ShouldCreateANewRowIfAtEnd())
                            _createNewRow(reverseMovement);
                        else
                            reverseMovement();
                    }
                }

                public void CreateNewRow()
                {
                    _createNewRow(delegate { });
                }

                public void Reload(ReloadAction action)
                {
                    _afterRowWasDeleted = false;
                    _parent._controlFoundToFocusSinceReload = false;
                    _parent._suppressReloadDataOnInit = true;
                    try
                    {
                        action(new ReloaderClass(_parent, _parent.CurrentRow ?? _parent._parkedRowBeforeTaskClosed, this));
                    }
                    finally
                    {
                        _parent._suppressReloadDataOnInit = false;
                    }
                }
                public void CollectStateForGrid(Action<WhereToParkAfterRefreshingView> whereToPark, bool clearCache, CursorMover directedRows)
                {
                    var stateCollected = false;

                    _parent._options.MultipleRowsControl.CollectState(
                        helper =>
                        {
                            var reloadEachRowData = _parent._rows.ShouldReloadEachRowDataWhenRefreshingDisplayedData() || _parent._rowsNavigatorStateBeforeTaskClosed != null;
                            _parent.Step(directedRows, true, reloadEachRowData);
                            stateCollected = true;

                            if (_parent.CurrentRow == null) return;

                            var oldRowIndex = _previousParkedRowIndex;
                            var newCurrentRow = _parent.CurrentRow;

                            if (!_parent._options.LastInitializedRowIs(newCurrentRow))
                                _parent.SetPositionToRowAndInit(newCurrentRow);
                            if (clearCache)
                                _parent._rows.PrepareForCollectStateForGrid(() =>
                                {
                                    reloadEachRowData = false;
                                    _parent.SetPositionToRowAndInit(_parent.CurrentRow);
                                }, () => reloadEachRowData = true);

                            helper.RepositionTo(new myRowOrientedCursor(_parent, reloadEachRowData), whereToPark, oldRowIndex);
                            var x = new myWhereToParkAfterRefreshingView();
                            whereToPark(x);
                            if (x.PreviouslyParkedRow != null && !helper.Contains(x.PreviouslyParkedRow) && helper.GetTopRow() != null)
                                _parent.SetPositionToRowAndInit(helper.GetRowAtPosition(_previousParkedRowIndex));
                            helper.Repaint();
                        });

                    if (stateCollected && _parent.CurrentRow == null) return;

                    if (!stateCollected && clearCache)
                        _parent._rows.PrepareForCollectStateForGrid(delegate { }, () => { });

                    Move(stateCollected ? new DoNotMoveTheFirstTime(directedRows) : directedRows);
                }

                class myWhereToParkAfterRefreshingView : WhereToParkAfterRefreshingView
                {
                    public DataProviderRow PreviouslyParkedRow;
                    public void AsBefore(DataProviderRow previouslyParkedRow)
                    {
                        PreviouslyParkedRow = previouslyParkedRow;
                    }

                    public void Default()
                    {
                    }

                    public void First()
                    {
                    }

                    public void Last()
                    {
                    }
                }

                public void SetPositionToRow(DataProviderRow row)
                {
                    _parent._rows.SetPositionTo(row, false, new RefechCurrentRowRefetchStrategy(true));
                    Move(new DoNotMoveTheFirstTime(new RowsMovingForward(false)));
                }

                public void DoBeforeEnteringRow(Action action)
                {
                    _doBeforeEnteringRow(action);
                }

                public void RefreshDisplayedData(bool alwaysReturnToTheSameGridRowIndex, bool forceReloadEachRowData,
                    bool forceClearCache, bool reloadData)
                {
                    if (_parent.CurrentRow == null) return;

                    var checkDatabaseRange = !forceReloadEachRowData;

                    var stateCollected = false;
                    _parent._options.MultipleRowsControl.CollectState(
                        helper =>
                        {
                            var oldRow = _parent.CurrentRow;

                            _parent._rows.RefreshDisplayedData(() => forceReloadEachRowData = true);

                            var topRow = helper.GetTopRow();
                            helper.Clear();

                            var reloadEachRowData = forceReloadEachRowData || _parent._rows.ShouldReloadEachRowDataWhenRefreshingDisplayedData();

                            if (reloadData)
                            {
                                Reload(x => x.ReloadData(false));
                                reloadEachRowData = false;
                                checkDatabaseRange = false;
                            }

                            if (topRow != null)
                                _parent.SetPositionToRowAndInit(topRow, new RefechCurrentRowRefetchStrategy(false, false), forceReloadEachRowData, checkDatabaseRange);

                            if (_parent.CurrentRow == null)
                            {
                                helper.Repaint();
                            }
                            else
                            {
                                if (!reloadData)
                                {
                                    var cacheCleared = false;
                                    Action cacheClearedAction =
                                        () =>
                                        {
                                            _parent.SetPositionToRowAndInit(_parent.CurrentRow);
                                            reloadEachRowData = false;
                                            cacheCleared = true;
                                        };

                                    _parent._rows.PrepareForCollectStateForGrid(cacheClearedAction, () => { });

                                    if (forceClearCache && !cacheCleared)
                                    {
                                        _parent._rows.ClearCache();
                                        cacheClearedAction();
                                    }
                                }

                                try
                                {
                                    if (_parent.CurrentRow != null)
                                    {
                                        helper.RepositionTo(new myRowOrientedCursor(_parent, reloadEachRowData, checkDatabaseRange), view => view.First(), 0);

                                        var rowAtPreviousPosition = helper.GetRowAtPosition(_previousParkedRowIndex);
                                        if ((alwaysReturnToTheSameGridRowIndex || oldRow.IsEqualTo(rowAtPreviousPosition)) && !rowAtPreviousPosition.IsEqualTo(_parent.CurrentRow))
                                            _parent.SetPositionToRowAndInit(rowAtPreviousPosition);
                                        else if (helper.Contains(oldRow) && !oldRow.IsEqualTo(_parent.CurrentRow))
                                        {
                                            _parent.SetPositionToRowAndInit(oldRow);
                                            var p = _parent._options.MultipleRowsControl.GetParkedRowIndex();
                                            if (p >= 0)
                                                _previousParkedRowIndex = p;
                                        }
                                        if (_wasOnNewRow && !oldRow.IsEqualTo(_parent.CurrentRow) && !_parent._rows.CurrentRowIsLast())
                                            _newRowWasNotFoundWhereItWasSupposedToBe = true;
                                    }
                                }
                                finally
                                {
                                    helper.Repaint();
                                }

                                stateCollected = true;
                            }
                        });
                    if (!stateCollected && forceClearCache)
                        _parent._rows.PrepareForCollectStateForGrid(delegate { }, () => { });
                }

                public void MovementCompleted()
                {
                    _movementCompleted = true;
                }
            }

            class mySpecialEventHandlerForVerySpecialCase : WizardOfOz.Witch.Engine.EventHandler
            {
                WizardOfOz.Witch.Engine.EventHandler _decorated;
                Action _reEnqueue;

                public mySpecialEventHandlerForVerySpecialCase(WizardOfOz.Witch.Engine.EventHandler decorated, Action reEnqueue)
                {
                    _decorated = decorated;
                    _reEnqueue = reEnqueue;
                }

                public void CheckKeyContext(KeyContextResult result)
                {
                    _decorated.CheckKeyContext(result);
                }

                public void ProcessNavigationCommand(Action cmd, Func<bool> abortCommand)
                {
                    if (!abortCommand())
                        _reEnqueue();
                }

                public void RunCustomCommand(CustomCommandPrecondition precondition, Action action, Action<Action<Action>> runBeforeLeavingControl)
                {
                    if (precondition != CustomCommandPrecondition.None)
                    {
                        _reEnqueue();
                        return;
                    }
                    _decorated.RunCustomCommand(precondition, action, runBeforeLeavingControl);
                }

                public bool ParkedControlIs(ControlBase controlBase)
                {
                    return _decorated.ParkedControlIs(controlBase);
                }

                public void WrapInvokingFromQueue(Command command, Func<IControl, IControl> controlBase, bool doNotRepeatInMultiSelect, Action<IControl> invoke, Action raiseAgain)
                {
                    _decorated.WrapInvokingFromQueue(command, controlBase, doNotRepeatInMultiSelect, invoke, raiseAgain);
                }

                public void ProcessUnhandledCommand(Command c, Action doDefault)
                {
                    _decorated.ProcessUnhandledCommand(c, doDefault);
                }

                public void SendKeys(Keys keys)
                {
                    _decorated.SendKeys(keys);
                }

                public void GoTo(Func<IControl, IControl> control, Command commandToInvokeBefore, Action gotoAction)
                {
                    _decorated.GoTo(control, commandToInvokeBefore, gotoAction);
                }

                public void ExpandParkedColumn()
                {
                    _decorated.ExpandParkedColumn();
                }

                public void DoUserActionByName(string actionName)
                {
                    _decorated.DoUserActionByName(actionName);
                }

                public void Handle(Command command, CommandInvokationStuff stuff, Action defaultAction)
                {
                    if (command == Command.Exit) return;

                    if (command == Command.CloseForm)
                    {
                        _decorated.Handle(command, stuff, defaultAction);
                        return;
                    }
                    _reEnqueue();
                }

                public void Invoke(ListenerRunner runner)
                {
                    _decorated.Invoke(runner);
                }

                public void UserAskedToPutString(string text, Action defaultAction)
                {
                    _decorated.UserAskedToPutString(text, defaultAction);
                }
            }

            public void NavigateTo(NavigationTarget target)
            {
                var startPosition = _position;
                var taskIsWithinBlock = false;
                int i = _parent._uiFlow.FindIndex(target.Matches);

                var flag = false;
                if (i != -1 && _parent._uiFlow.GetUserConditionalItemAtIndex(i).CheckEnabled())
                {
                    _wrapRunnedTask =
                        delegate (Action runTask, bool inSkipMode)
                        {
                            if (taskIsWithinBlock && (i > startPosition && _position > i || i < startPosition && i < _position))
                                flag = true;
                            if (flag)
                            {
                                runTask();
                                return;
                            }
                            if (_position == i)
                            {
                                target.WrapRunnedTask(runTask);
                                _parent._uiFlow.ProcessSingleEventSpecialAfterNavigatedTaskCloses(
                                     () => _options.ProcessSingleEvent((eventHandler, reEnqueueEvent) => new mySpecialEventHandlerForVerySpecialCase(eventHandler, reEnqueueEvent)));
                                flag = true;
                            }
                            else if (inSkipMode)
                                runTask();
                        };

                    RunExpandResult runExpandResult =
                        (expandItemPositionedThisMuch, afterThisItem) => GoToUserFlowItem(_parent._uiFlow.FindIndex(obj => obj == afterThisItem) + expandItemPositionedThisMuch,
                            Expand);
                    Action noExpandBeforeOrAfter = delegate { };
                    UserFlowConditionalItem itemBeingInspected = _parent._uiFlow.GetUserConditionalItemAtIndex(i);
                    noExpandBeforeOrAfter =
                        delegate
                        {
                            bool stop = false;
                            myVisitor startBlockFinder = new myVisitor(
                                delegate (UserFlowConditionalItem startBlock, UserFlowConditionalItem endBlock)
                                {
                                    stop = true;
                                    taskIsWithinBlock = true;
                                    itemBeingInspected = startBlock;
                                    startBlock.RunExpandBeforeOrAfter(runExpandResult, noExpandBeforeOrAfter);
                                });
                            for (int j = _parent._uiFlow.FindIndex(
                                delegate (UserFlowConditionalItem obj) { return obj == itemBeingInspected; }) - 1; j >= 0; j--)
                            {
                                _parent._uiFlow.GetUserConditionalItemAtIndex(j).WhoAreYouReally(startBlockFinder);
                                if (stop)
                                    return;
                            }
                            GoToUserFlowItem(i, delegate { });
                        };
                    _parent._uiFlow.GetUserConditionalItemAtIndex(i).RunExpandBeforeOrAfter(runExpandResult, noExpandBeforeOrAfter);
                }
                else
                    target.UnableToReach();
            }

            public void RunTaskAction(TaskAction action)
            {
                action(
                    delegate (IControl control, Action callAfterColumnIsReached)
                    {
                        var v = new UnderlyingUserFlowObjectVisitorClass();
                        var i = _parent._uiFlow.FindIndex(
                            item =>
                            {
                                item.WhoAreYouReally(v);
                                return v.Check(control);
                            });
                        if (i == -1) return;
                        GoToUserFlowItem(i, callAfterColumnIsReached, delegate { return false; }, control.SuppressFocusedControlValidationInNavigation);
                    });
            }

            public void InvokeNavigationCommand(IControl control)
            {
                var v = new UnderlyingUserFlowObjectVisitorClass();
                Predicate<UserFlowConditionalItem> predicate =
                    item =>
                    {
                        item.WhoAreYouReally(v);
                        return v.Check(control);
                    };
                var i = _parent._uiFlow.FindIndex(predicate);
                if (i == -1)
                {
                    _parent._uiFlow.NavigateToOutOfFlowControl(_position, predicate,
                        direction => GoToUserFlowItem(new SkipInDirectionHelper(_parent, direction)));
                }
                else
                    GoToUserFlowItem(i, () => { });
            }

            public void ExpandParkedColumn()
            {
                if (!CanUserFlowItemExpand(_position))
                    RunParkedColumnExpandEvent();
            }

            public void ReachedByNavigation()
            {
                SetIdleAction(new GoToUserFlowItemState(new GoToUserFlowItemHelperForTabMovement(Direction.Forward),
                    Direction.Forward, FlowMode.Tab, FlowMode.Tab));
            }

            public void DatabaseErrorOccured()
            {
                Context.Current.DiscardPendingCommands();
            }

            class SkipInDirectionHelper : GoToUserFlowItemHelper
            {
                UIController _parent;
                Direction _direction;

                public SkipInDirectionHelper(UIController parent, Direction direction)
                {
                    _parent = parent;
                    _direction = direction;
                }

                public void VisitFlowForControlLeave(IFlowVisitor what)
                {
                    if (_direction == Direction.Forward)
                        what.SkipForward();
                    else
                        what.SkipBackward();
                }

                public bool TurnBack(int currentPosition, Direction flowDirection)
                {
                    return false;
                }

                bool _reachedOnce;
                public void ReachedItem(int currentPosition, ReachedItemOptions options)
                {
                    if (_direction == Direction.Forward && currentPosition >= _parent._uiFlow.GetItemCount() ||
                        currentPosition < 0)
                    {
                        if (_reachedOnce)
                            options.SwitchToTabAndContinue();
                        _reachedOnce = true;
                    }
                }

                public bool SwitchToTabMode(int blockStartPosition, int blockEndPosition)
                {
                    return false;
                }

                public void SetDirectionAndMode(DirectionAndModeSetter setter)
                {
                    setter(_direction, FlowMode.Skip, FlowMode.Skip);
                }

                public bool GoBackFromEndOfFlow()
                {
                    return true;
                }

                public void AfterFirstItemIsProcessed(Action switchToTabHelper)
                {
                }

                public bool RequireTabStop(int thisPosition)
                {
                    return true;
                }

                public void BeforeStartingFlowLoop()
                {
                }
                public void VisitFlowForInputValidation(IFlowVisitor visitor, Action useDefault)
                {
                    useDefault();
                }

                public void BeforeEndingTask()
                {
                }
            }

            List<Action> _disposeAtEndOfExcecutions = new List<Action>();

            public void DoAfterLeavingRow(Action whatToDo)
            {
                if (!_running)
                {
                    whatToDo();
                    return;
                }
                _viewMode.DoAfterLeavingRow(() => LeaveRow(delegate { whatToDo(); }), () => whatToDo());
            }

            public void ResetFilters()
            {
                _parent.__fixedParkOnRowFilterCollector = null;
                var x = _parent._fixedParkOnRowFilterCollector;
            }

            public bool NoData
            {
                get { return _rows.PositionOutsideKnownList() && !_parent._switchToInsertWhenNoRows && !_options.ActivityStrategy.UseEmptyDataView(); }
            }

            public CachedRowsInfo CachedRowsInfo
            {
                get
                {
                    var result = new CachedRowsInfo(0, 0);
                    _rows.ProvideStateForScrollBar(
                        (index, count, reached, lastReached) =>
                        {
                            if (StandingOnANewRow())
                                result = new CachedRowsInfo(count - 1, -1);
                            else
                                result = new CachedRowsInfo(count, index);
                        });
                    return result;
                }
            }

            public void RunCustomCommand(CustomCommandPrecondition precondition, Action action, Action<Action<Action>> runBeforeLeavingControl)
            {
                if (precondition == CustomCommandPrecondition.None)
                {
                    action();
                    return;
                }

                if (precondition == CustomCommandPrecondition.SaveControlDataToColumn)
                {
                    DoOnParkedColumn(item => item.SaveDataAndDo(
                        () =>
                        {
                            runBeforeLeavingControl(action1 => action1());
                            action();
                            if (TaskShouldEndNow())
                                DoAfterLeavingRow(_options.EndTaskByExitStrategy);
                        }, GoToNextColumn));
                }
                else
                {
                    var gotoNextColumn = false;
                    runBeforeLeavingControl(action1 => DoOnParkedColumn(column => column.SaveDataAndDo(action1, () => gotoNextColumn = true)));
                    switch (precondition)
                    {
                        case CustomCommandPrecondition.LeaveControl:
                            LeaveControl(action, new LeaveColumnBehavior(true, true, false));
                            break;
                        case CustomCommandPrecondition.LeaveRow:
                            LeaveRow(x => x.Move(new DoNotMoveTheFirstTime(new RowsMovingBackwards(false))), false, false, true, delegate { }, false, control => action(), true, false, false, false);
                            break;
                        case CustomCommandPrecondition.LeaveRowAndSaveToDatabaseAfterHandlerInvokation:
                            LeaveRow(x => { x.Move(new DoNotMoveTheFirstTime(new RowsMovingBackwards(false))); }, false, false, true, delegate { action(); }, false, control => { }, true, false, false, false);
                            break;
                        default:
                            throw new Error.DidNotAnticipateThis();
                    }
                    if (gotoNextColumn && precondition != CustomCommandPrecondition.LeaveControl)
                        GoToNextColumn();
                }

            }

            public SelectedRowsData GetSelectedRowsData()
            {
                return _rowSelection.GetSelectedRowsData();
            }

            public SelectedRows GetSelectedRows()
            {
                return _rowSelection.GetSelectedRows();
            }

            public void YouAreNowTheActiveTask(ContextInstance contextInstance)
            {
                //ReevaluateAllowedActivities();
            }

            public void RunActionWhichMayCauseNavigationAwayFromYou(Action action)
            {
                _viewMode.RunActionWhichMayCauseNavigationAwayFromYou(
                    () => _rowSelection.RunActionWhichMayCauseNavigationAwayFromYou(action));
            }

            public void UseCallingTaskCurrentHandledCommandAndKeys(Action use)
            {
            }

            public bool ForceFinalCommandToBeExit(bool exitCausedByExitCommand, bool beforeEnteringRow)
            {
                return exitCausedByExitCommand;
            }

            public bool IsExpandable(IControl control)
            {
                var expandable = false;
                var i = _parent._uiFlow.FindIndex(
                    item =>
                    {
                        var v = new UnderlyingUserFlowObjectVisitorClass();
                        item.WhoAreYouReally(v);
                        return v.Check(control);
                    });
                if (i != -1) expandable = CanUserFlowItemExpand(i);
                return expandable;
            }

            public bool IgnoreLockExceptions()
            {
                return CurrentRow.IsNewRow();
            }

            public void ProcessUnhandledCommand(Command c, Action enqueueCommandAgain, Action doDefault)
            {
                doDefault();
            }

            public void HandleChar(Action enqueueAsInputText, Action dispatchToWindows)
            {
                dispatchToWindows();
            }

            public bool EvaluateForceDeleteBeforeSavingRow()
            {
                return true;
            }

            public void RowLevelTransactionFailed()
            {
                UndoChangedInCurrentRow(false, true, !_parent.InTransaction);
            }

            public void ReevaluateExpand()
            {
                _currentFlowItemCanExpand(_parkedColumn.CanYouExpand() || (_options != null && _options.CheckExpandHandlerExists(_parent._form.GetCurrentControl())) || CanUserFlowItemExpand(_position));
            }

            bool CanUserFlowItemExpand(int userFlowItemPosition)
            {
                return (!_viewMode.IsFlowDisabled() &&
                        (userFlowItemPosition > 0 &&
                         _parent._uiFlow.GetUserConditionalItemAtIndex(userFlowItemPosition - 1).CanYouExpandBefore() ||
                         userFlowItemPosition < (_parent._uiFlow.GetItemCount() - 1) &&
                         _parent._uiFlow.GetUserConditionalItemAtIndex(userFlowItemPosition + 1).CanYouExpandAfter()));
            }

            void SetPositionToRowAndInit(DataProviderRow row)
            {
                SetPositionToRowAndInit(row, new RefechCurrentRowRefetchStrategy(true), false, false);
            }
            void SetPositionToRowAndInit(DataProviderRow row, CurrentRowRefetchStrategy currentRowRefetchStrategy, bool forceReloadRow, bool checkDatabaseRange)
            {
                _rows.SetPositionTo(row, forceReloadRow, currentRowRefetchStrategy);
                if (CurrentRow == null) return;
                var reloadRow = forceReloadRow;
                var reverse = false;
                if (reloadRow)
                {
                    currentRowRefetchStrategy.Refetch(
                        (reverseFetching, notFoundGotoLastRow) => reverse = reverseFetching, () => reloadRow = false);
                }
                if (CurrentRow == null) return;
                _viewMode.InitRow(
                    () =>
                    {
                        if (!StandingOnANewRow())
                        {
                            var rowDiscarded = false;
                            do
                            {
                                rowDiscarded = false;
                                _options.InitRow(CurrentRow, new myInitHelperWithoutEnteringRow(this, !reverse,
                                    reloadRow, () => rowDiscarded = true, checkDatabaseRange));
                            } while (rowDiscarded && (reverse ? _rows.Cursor.MovePrevious() : _rows.Cursor.MoveNext()));
                        }
                        else
                        {
                            SwitchToActivity(new InsertInUpdateActivity(), false);
                            _options.InitNewRow(CurrentRow, true, false);
                        }
                    });
            }

            public void WrapEventInvokation(Action action, bool repeatInMultiselection, Action raiseActionAgain)
            {
                if (repeatInMultiselection)
                    _rowSelection.WrapEventInvokation(action, raiseActionAgain);
                else
                    action();
                ReevaluateAllowedActivities();
            }

            void ReevaluateAllowedActivities()
            {
                Array.ForEach(new[] { _parent._allowUpdate, _parent._allowInsert,
                    _parent._allowDelete, _parent._allowInsert, _parent._allowBrowse, _parent._allowActivitySwitch }, value => value.GetValue());
            }

            ViewMode _viewMode;

            public bool BrowseInitialActivityAllowed()
            {
                return _parent._allowBrowse.GetValue();
            }
            public bool InsertInitialActivityAllowed()
            {
                return _parent._allowSwitchTo() && _parent._allowInsert.GetValue();
            }
            public bool UpdateInitialActivityAllowed()
            {
                return _parent._allowUpdate.GetValue();
            }
            public bool DeleteInitialActivityAllowed()
            {
                return false;
            }

            public void AColumnWasSelected(ColumnBase obj)
            {
                _parent._uiFlow.AColumnWasSelected(obj);
            }

            public void SelectMandatoryColumns(Action<ColumnBase> select)
            {

            }

            public ITask GetTaskForCallStack()
            {
                return _parent;
            }

            public void AboutToRun(RecomputeManager rm, Action<Action> clearSavedDataViewBeforeRerun, Action forceRefreshOfSubformsOnDoCompute)
            {
                _parent._uiFlow.AboutToRun(
                    delegate (FlowBuilderForForm obj)
                    {
                        _parent._form.PopulateFlow(obj);
                    });

                if (_parkedRowBeforeTaskClosed != null)
                    clearSavedDataViewBeforeRerun(ClearSavedParkedRowData);

                if (_parkedRowBeforeTaskClosed != null &&
                    (_parent.ReloadDataOnReEntry || _whereStringBeforeTaskClosed != null && _parent._task.GetCurrentFilterString() != _whereStringBeforeTaskClosed ||
                    _nonDbWhereStringBeforeTaskClosed != null && _nonDbWhereStringBeforeTaskClosed != new FilterCollection().ToFilterString() ||
                    _parent._task.OrderBy != _orderByBeforeTaskClosed))
                {
                    ClearSavedParkedRowData();
                    forceRefreshOfSubformsOnDoCompute();
                }

                _parent.ReloadDataOnReEntry = _rowsNavigatorStateBeforeTaskClosed == null;

                if (_parkedRowBeforeTaskClosed != null)
                    _parent.Activity = _activityBeforeTaskClosed;
            }

            void ClearSavedParkedRowData()
            {
                _parkedRowBeforeTaskClosed = null;
                _parkedRowIndexBeforeTaskClosed = -1;
                _rowsNavigatorStateBeforeTaskClosed = null;
                _whereStringBeforeTaskClosed = null;
                _nonDbWhereStringBeforeTaskClosed = null;
            }

            delegate void DoOnBlockDelegate(UserFlowConditionalItem startBlock, UserFlowConditionalItem endBlock);

            class myVisitor : UnderlyingUserFlowObjectVisitor
            {
                DoOnBlockDelegate _whatToDo;

                public myVisitor(DoOnBlockDelegate whatToDo)
                {
                    _whatToDo = whatToDo;
                }

                int _numberOfEndBlocks = 0;
                public void Iam(ControlForFlow control)
                {

                }

                public void Iam(CachedTaskBase taskFactory)
                {
                }

                public void Iam(Command command)
                {
                }

                public void IamStartBlock(UserFlowConditionalItem blockStart, UserFlowConditionalItem blockEnd)
                {
                    _numberOfEndBlocks--;
                    if (_numberOfEndBlocks == -1)
                        _whatToDo(blockStart, blockEnd);
                }

                public void IamEndBlock()
                {
                    _numberOfEndBlocks++;
                }
            }

            public void OrderByChanged()
            {
                if (_options != null)
                    _options.MultipleRowsControl.OrderByChanged();
            }

            public void IllegalInitialActivity()
            {
                if (_parent.IllegalActivity != null)
                    _parent.IllegalActivity();
            }

            public void AfterLockWithCheckChanges()
            {
                if (_parent.From != null && CurrentRow != null && !CurrentRow.IsNewRow())
                    _options.RecheckCurrentDataFitsRangeAfterLock();
            }

            public void NavigationIdle()
            {
                if (_idleAction != null)
                {
                    var x = _idleAction;
                    _idleAction = null;
                    _options.EnqueueOnIdleAction(x);
                }
            }

            public void EventProcessingCompleted()
            {
                if (_options != null)
                    _options.MultipleRowsControl.Idle();
            }

            public void TabOrderChanged()
            {
                var currentItem = _position >= 0 && _position < _parent._uiFlow.GetItemCount() ? _parent._uiFlow.GetUserConditionalItemAtIndex(_position) : null;
                _parent._uiFlow.TabOrderChanged(
                    flowBuilder =>
                    {
                        _parent._form.PopulateFlow(flowBuilder);
                        if (currentItem != null)
                            _position = _parent._uiFlow.FindIndex(x => x.IsSameAs(currentItem));
                    });
            }

            public bool AllowRepeatingRaisedCommandInMultiSelect()
            {
                return _rowSelection.AllowRepeatingRaisedCommandInMultiSelect();
            }

            public void HandleCloseFormByUser(Action handled)
            {
                _parent._form.HandleCloseFormByUser(handled,
                    () =>
                    {
                        _idleAction =
                            () =>
                            {
                                _wrapRunnedTask = (task, mode) => _options.DoWhileCurrentCommandIs(Command.Exit, () => DoAfterLeavingRow(() => _options.EndTask()));
                                GoToUserFlowItem(new GoToUserFlowItemState(new GoToUserFlowItemHelperForTabMovement(Direction.Forward), Direction.Forward, FlowMode.Tab, FlowMode.Tab));
                                if (!_options.TaskHasEnded())
                                    _parent._task.RaiseBeforeOtherQueuedCommands(Command.CloseForm);
                            };
                    });
            }
            Action _idleAction;

            bool _denyUndoForCurrentRow = false;
            Action<bool> _enableUndo = delegate { };

            internal void DenyUndoForCurrentRow()
            {
                _denyUndoForCurrentRow = true;
                _enableUndo(false);
            }

            public bool TaskFormMayParentChildForms()
            {
                return true;
            }
        }

        public void RefreshWhere()
        {
            _task.RefreshWhere();
        }

        public void DenyUndoForCurrentRow()
        {
            _taskType.DenyUndoForCurrentRow();
        }

        public event Action IllegalActivity;

        public bool ReevaluateBindValueAndRelationsOnEnterRow { get; set; }

        Func<bool> _reloadDataAfterLeaveRow = Bool.No;
        AllowActivityValue _allowActivitySwitch;
        public bool AllowActivitySwitch
        {
            get { return _allowActivitySwitch.GetLastValue(); }
            set
            {
                _allowActivitySwitch.SetValue(value);
            }
        }



        /// <summary>
        /// Saves the current row to the DB and performs the specified <paramref name="action"/> after the row was saved successfully.
        /// </summary>
        /// <param name="action">The action to be performed after the row is left</param>
        /// <remarks>
        /// This method is intended to perform operations like print the current row etc... while making sure that any changes made by the used are saved to DB and are verified.<br/>
        /// Also this method is used to reload the data of the <this/> or navigate to deferent rows, both are done using the <see cref="UIOptions"/> interface.
        /// </remarks>
        /// <MYEXAMPLE code="SaveRowAndDoDemo" pubs="Y" UITools="Y">using leave row to access changed data from the current row</MYEXAMPLE>

        public void SaveRowAndDo(System.Action<UIOptions> action)
        {
            if (_inProgress)
                throw new InvalidOperationException();
            _inProgress = true;

            try
            {

                _taskType.Reload(
                    delegate (Reloader reloader)
                    {
                        var op = new UIOptions(reloader);
                        reloader.RepaintGrid();
                        try
                        {
                            action(op);
                        }
                        finally
                        {
                            foreach (var c in Columns)
                            {
                                c.InternalCleared = false;
                            }
                        }
                        op.Default();
                    }, false, delegate { });
            }
            finally
            {

                _inProgress = false;
            }
        }

        bool _inProgress = false;
        [Doc.Relations]
        public RelationCollection Relations
        {
            get { return _task.Relations; }
        }
        [Doc.Exit]
        public void Exit(ExitTiming timing, Func<bool> condition)
        {
            _task.Exit(timing, condition);
        }
        public void Exit(ExitTiming timing)
        {
            _task.Exit(timing, () => true);
        }
        public void Exit()
        {
            Raise(Command.Exit);
        }

        internal void NoConditionedTransaction()
        {
            _task.NoConditionedTransaction();
        }
        [Doc.PropertyDocumentation("if a transaction is currently open.")]
        public bool InTransaction
        {
            get { return _task.InTransaction; }
        }


        /// <summary>
        /// Used to determine the user navigation type, between the controls
        /// </summary>
        /// <remarks>
        /// Very Rarely Used, If ever.
        /// </remarks>
        /// <param name="visitor">An interface which methods will be called according to the specific user navigation options</param>
        public void VisitFlow(IFlowVisitor visitor)
        {
            _visitFlow.Visit(visitor);
        }
        FlowActionVisitor _visitFlow = FlowSectionVisitorTypes.Select;

        class DocUserEdit : Doc.PropertyDocumentationAttribute
        {
            protected override void SendPropertyDescriptionTo(DocumentItem item, PropertyInfo p, WriteSummaryForProperty to)
            {
                to("REEDIT" +
                    "indicating that the current row was changed, and will be save to the database, after the <m_SavingRow/> will execute.");

                item.AddRemark(
                    "The <M_RowChanged/> is set to true, if the value of a column that is part of the <M_Columns/> collection was changed.");
                item.AddRemark(
                    "A Column value can change without settings the <M_RowChanged/>, if the column's {0} is set to false, or if the value was set using the {1} method.",
                    item.CreateSee(typeof(ColumnBase), "OnChangeMarkRowAsChanged"),
                    "fixme");
                item.AddRemark(
                    "The <M_RowChanged/> affects the behavior of <m_SavingRow/>, see it for in depth coverage of the subject.");
                item.AddExample("RowChanged and SavingRow", "RowChangedDemo");


            }
        }
        [DocUserEdit]
        public bool RowChanged
        {
            get { return _task.RowWasChanged; }
        }
        public event Action RowChanging { add { _task.RowChanging += value; } remove { _task.RowChanging -= value; } }

        class DocMoveToNextRowAfterLastColumn : Doc.PropertyDocumentationAttribute
        {
            protected override void SendPropertyDescriptionTo(DocumentItem item, PropertyInfo p, WriteSummaryForProperty to)
            {
                to(
                    "if when the user is parked on the last column, and presses tab, he will automatically move to the next row.");
                item.AddExample("", "MoveToNextRowAfterLastColumnDemo");
            }
        }

        [DocMoveToNextRowAfterLastColumn]
        public bool GoToToNextRowAfterLastControl
        {
            set { _moveToNextRowAfterLastColumn = Bool.From(value); }
            get { return _moveToNextRowAfterLastColumn(); }
        }
        [Doc.ExpressionOfProperty(true)]
        public void BindGoToToNextRowAfterLastControl(Func<bool> condition)
        {
            _moveToNextRowAfterLastColumn = condition;
        }
        class DocSortInIncrementalSeach : Doc.PropertyDocumentationAttribute
        {
            protected override void SendPropertyDescriptionTo(DocumentItem item, PropertyInfo p, WriteSummaryForProperty to)
            {
                to(
                    "if when the user uses the incremental search, the OrderBy will change to match to column the user is searching on.");
                item.AddRemark(
                    "If set to true, when the uses starts the incremental search, the <This/> will search for the first" +
                    " {0} in the {1} collection of the entity set in the <M_From/>, that start with the Column the user" +
                    " searches on. If such a {0} was found, the <M_OrderBy/> will be set by it.",
                    typeof(Sort), item.CreateSee(typeof(Entity), "Indexes"));
                item.CreateSee("AllowIncrementalSearch");
                item.CreateSee(Activities.Browse);
                item.CreateSee("Activity");
                item.CreateSee("AllowBrowse");
                item.AddExample("Sort on incremental search", "SortOnIncrementalSearch");


            }
        }
        [DocSortInIncrementalSeach]
        public bool SortOnIncrementalSearch
        {
            get { return _sortOnIncrementalSearch(); }
            set { _sortOnIncrementalSearch = Bool.From(value); }
        }
        [Doc.ExpressionOfProperty(true)]
        public void BindSortOnIncrementalSearch(Func<bool> condition)
        {
            _sortOnIncrementalSearch = condition;
        }





        [DocSelect]
        public bool AllowSelect
        {
            set { _allowSelect = value; }
            get { return _allowSelect; }
        }
        class StartOnLastRow : Doc.PropertyDocumentationAttribute
        {
            protected override void SendPropertyDescriptionTo(DocumentItem item, PropertyInfo p, PropertyDocumentationAttribute.WriteSummaryForProperty to)
            {
                to("If the <This/> should start from the last row.");
                item.AddRemark(
                    "If a <M_StartOnRowWhere/> was set, the <m_StartFromLastRow/> will cause the <M_StartOnRowWhere/> filter to be evaluated in descending order, causing the last matching row to be selected.");
            }
        }
        [StartOnLastRow]
        public bool StartFromLastRow
        {
            set { _reverseParkOnRowOrder = value; }
            get { return _reverseParkOnRowOrder; }
        }

        class DocReloadDisplayDataAfterLeaveRow : Doc.PropertyDocumentationAttribute
        {
            protected override void SendPropertyDescriptionTo(DocumentItem item, PropertyInfo p, WriteSummaryForProperty to)
            {
                to("if whenever a row is left, all the displays rows in the grid are reevaluated.");
                item.AddRemark(
                    "Normally only the values from the current rows are evaluated on the grid. Use this property to make sure all the rows on the grid are reevaluated, bear in mind that there is a performance cost to it.");
                item.AddRemark("The same behavior can be achieved manually by raising the {0} {1}.",
                               item.CreateSee(typeof(Command), "RefreshDisplayedData"), typeof(Command));
                item.AddExample("reload displayed data", "RefreshDisplayedDataDemo");
            }
        }

        [DocReloadDisplayDataAfterLeaveRow]
        public bool ReloadDataAfterSavingRow
        {
            get { return _reloadDataAfterLeaveRow(); }
            set { _reloadDataAfterLeaveRow = Bool.From(value); }
        }
        [Doc.ExpressionOfProperty(true)]
        public void BindReloadDataAfterSavingRow(Func<bool> condition)
        {
            _reloadDataAfterLeaveRow = condition;
        }

        /// <summary>
        /// Occurs when the user tries to delete a row.
        /// </summary>
        /// <remarks> An <see cref="CancelEventArgs"/> is provided. If the <see cref="CancelEventArgs.Cancel"/> is set to true, the row will not be deleted.</remarks>
        ///<MyExample code="DeletingDemo" pubs="Y" UITools="Y">using the deleting event</MyExample>
        public event CancelEventHandler Deleting;
        /// <summary>
        /// Occurs when the user tries to undo the changed in a row.
        /// </summary>
        /// <remarks> An <see cref="CancelEventArgs"/> is provided. If the <see cref="CancelEventArgs.Cancel"/> is set to true, the undo will not be performed.</remarks>
        /// ///<MyExample code="UndoingDemo" pubs="Y" UITools="Y">using the Undoing event</MyExample>
        public event CancelEventHandler Undoing;

        /// <summary>
        /// Occurs when the the <see cref="UIController"/> is about to exit because a flow abort exception was thrown and there is no control to return keyboard focus to.
        /// </summary>
        /// <remarks> An <see cref="CancelEventArgs"/> is provided. If <see cref="CancelEventArgs.Cancel"/> is set to true, the undo will not be performed.</remarks>
        public event CancelEventHandler ExitingAfterFailedReactivatingInvalidatedControl;

        /// <summary>
        /// Forces the <this/> to perform the <m_SavingRow/>, when the user leaves the row. Overrides the default <m_SavingRow/> rules
        /// </summary>
        /// <remarks>
        /// For more information about the default <m_SavingRow/> behavior, see the <m_SavingRow/> documentation.
        /// </remarks>
        /// <see cref="SavingRow"/>
        /// <MyExample code="DemoLeaveRow" pubs="Y" UITools = "Y">leave row</MyExample>
        public bool ForceSaveRow
        {
            get { return _forceLeaveRow(); }
            set { _forceLeaveRow = Bool.From(value); }
        }
        Func<bool> _forceLeaveRow = Bool.No;
        KeepNewRowValuesVisibleAfterExit _keepNewRowValuesVisibleAfterExit;

        [Doc.ExpressionOfProperty(true)]
        public void BindForceSaveRow(Func<bool> condition)
        {
            _forceLeaveRow = condition;
        }

        [Doc.DeleteRowAfterLeavingIt]
        public void DeleteRowAfterLeavingItIf(Func<bool> condition)
        {
            _task.DeleteRowAfterLeavingItIf(condition);
        }

        /// <summary>
        /// Determines if the user is allowed to use the <see cref="Command.DeleteRow"/>, <see cref="Command"/> to delete the current row.
        /// </summary>
        /// <MyExample code="DemoRaiseDelete" pubs="Y" UITools="Y">using the DeleteRow Command</MyExample>
        /// <MyExample code="DemoSwitchActivities" pubs="Y" UITools="Y">Deferent Activities</MyExample>
        public bool AllowDelete
        {
            set { _allowDelete.SetValue(value); }
            get { return _allowDelete.GetLastValue(); }
        }


        [Doc.ExpressionOfProperty(true)]
        public void BindAllowDelete(Func<bool> condition)
        {
            _allowDelete.SetValue(condition);
        }


        [EnterRow]
        public event Action EnterRow
        {
            add { _task.EnterRow += value; }
            remove { _task.EnterRow -= value; }
        }
        public event Action AfterSavingRow
        {
            add { _task.AfterSavingRow += value; }
            remove { _task.AfterSavingRow -= value; }
        }
        /// <summary>
        /// Occurs whenever the user leaves a row, and that row is about to be saved to the Database.
        /// </summary>
        /// <remarks>
        /// <h3>The SavingRow Process</h3>When the user leaves a row, and that row needs to be saved the <This/> will perform the following steps:
        /// <list type="Bullets">
        /// <item><see cref="InputControlBase.InputValidation"/> for all the controls on the form according to the tab order, starting from the currently focused control. </item>
        /// <item>The row is saved to the database.</item>
        /// <item>Notice that The <m_LeaveRow/> is being raised as well, just before the <m_SavingRow/> occures.</item>
        /// </list> 
        /// <br/>
        /// The <SavingRow/> will happen, when the user leaves a row, in one of the following scenarios:
        /// <list type="bullet">
        /// <item>The <M_RowChanged/> is true. For more information on the causes, see <M_RowChanged/></item>
        /// <item>The <M_ForceSaveRow/> is set to true.</item>
        /// <item>The <see cref="Command.Select"/> <see cref="Command"/> was raised and the <M_AllowSelect/> is set to true</item>
        /// <item>The row was deleted using one of the following methods:
        /// <list type="bullet">
        /// <item>The <see cref="Command.DeleteRow"/> <see cref="Command"/> was raised.</item>
        /// <item>An expression provided to the <see cref="DeleteRowAfterLeavingItIf"/> evaluates to true</item>
        /// </list>
        /// Notice that in this scenario, if the row was changed, the <SavingRow/> will happen twice, once for the row change, and once for the deletion of the row.
        /// </item>
        /// </list>
        /// If none of these scenarios occurred the changes to the row <b>will not be saved to the database</b>. 
        /// Also if the row is a new row, and none of the mentioned scenarios occurred, the row <b>will not be inserted to the database</b>.
        /// </remarks>
        /// <MyExample code="UIControllerEventFlow" pubs="Y" UITools = "Y">UIController event flow</MyExample>
        /// <MyExample code="DemoLeaveRow" pubs="Y" UITools = "Y">leave row</MyExample>
        /// <MyExample code="RowChangedDemo"><RowChanged/> and <SavingRow/></MyExample>
        /// <seealso cref="RowChanged"/>
        /// <seealso cref="ForceSaveRow"/>
        /// <seealso cref="DeleteRowAfterLeavingIt"/>
        /// <seealso cref="AllowSelect"/>

        public event SavingRowEventHandler SavingRow
        {
            add { _task.SavingRow += value; }
            remove { _task.SavingRow -= value; }
        }
        /// <summary>
        /// Occurs whenever the user leaves a row, before the <m_RowChanged/> occurs
        /// </summary>
        /// <remarks>
        /// When the user leaves the row (whether the row needs to be saved to the database 
        /// or not) this event is raised and can be used for various operations.
        /// </remarks>
        /// <MyExample code="UIControllerEventFlow" pubs="Y" UITools = "Y">UIController event flow</MyExample>
        public event Action LeaveRow
        {
            add { _task.LeaveRow += value; }
            remove { _task.LeaveRow -= value; }
        }

        internal void SetLockListener(Action<DataProviderRow> listener)
        {
            _task.SetLockListener(listener);
        }

        internal void SetUnlockListener(Action<DataProviderRow> listener)
        {
            _task.SetUnlockListener(listener);
        }

        internal Task GetEngine()
        {
            return _task;
        }

        public void ReadAllRows(Action runForEachRow)
        {
            _task.ReadAllRows(runForEachRow);
        }

        public Command CurrentHandledCommand
        {
            get { return _task.CurrentHandledCommand; }
        }

        public string CurrentHandledKey
        {
            get { return _task.CurrentHandledKey; }
        }

        public ControlBase CurrentHandledControl
        {
            get { return _task.CurrentHandledControl; }
        }

        public bool NoData
        {
            get { return _taskType.NoData || _endedWithNoData; }
        }

        public bool PreloadData { get; set; }
        bool ShouldPreloadData()
        {
            return PreloadData && From != null;
        }
        public CachedRowsInfo CachedRowsInfo
        {
            get { return _rowsInfoAtClosing ?? _taskType.CachedRowsInfo; }
        }

        public TransactionType TransactionType
        {
            get { return _task.TransactionType; }
            set { _task.TransactionType = value; }
        }

        public bool ReloadDataAfterUpdatingOrderByColumns { get; set; }

        public bool StartFromFirstRowIfStartOnRowWhereFails { get; set; }


        internal void InternalForTestSetTimers(Timer idleProcessingTimer)
        {
            _task.InternalForTestSetTimers(idleProcessingTimer);
        }


        public event Action NoDataStateEntered;

        public event CancelEventHandler BeforeExit;

        void BeforeExiting(Action exit)
        {
            var cancel = new CancelEventArgs();
            if (BeforeExit != null)
                BeforeExit(cancel);
            if (!cancel.Cancel)
                exit();
        }

        public event IncrementalSearchHandler IncrementalSearch;

        public event BeforeIncrementalSearchHandler BeforeIncrementalSearch;

        public bool ReloadDataOnReEntry { get; set; }
    }

    delegate void GoToTaskOptions();

    delegate void WrapRunnedTaskInFlow(Action runTask, bool inSkipMode);


    interface UIControllerFlow
    {
        int GetItemCount();
        UserFlowItemActivationResult CreateUserFlowItemActivationResult(UserFlowItemActivationResultHelper helper);
        UserFlowConditionalItem GetUserConditionalItemAtIndex(int index);
        int FindIndex(Predicate<UserFlowConditionalItem> predicate);
        int GetLastColumnPosition();
        int GetFirstColumnPosition();
        void AColumnWasSelected(ColumnBase column);
        void AboutToRun(Action<FlowBuilderForForm> haveFormPopulateFlow);
        void NoControlFoundToFocus(bool isNewRow, Action exitTask);

        void ProcessSingleEventSpecialAfterNavigatedTaskCloses(Action process);
        void RunExpandEventOfParkedColumnEvenIfRaisedByOtherControls(Action runExpandEvent);
        void NavigateToOutOfFlowControl(int position, Predicate<UserFlowConditionalItem> control, Action<Direction> skipInDirection);
        void TabOrderChanged(Action<FlowBuilderForForm> rePopulateFlow);
        void AddMandatoryColumns(Action doit);
        bool AllowFlowWhenNoRows();
        bool SuppressSavingRowInExitAsSoonAsPossibleBeforeFirstControlFocused();
    }

    interface UserFlowItemActivationResultHelper
    {
        void ParkedOnColumn(FocusedColumn column);
        void MovePositionTo(int newPosition);
        void SwitchToStepModeIfYouAreTryingToMoveInFastModeToBetween(int a, int b);
        void WrapRunnedTask(Action runTask, bool andParkOnTask);
    }

    public class IncrementalSearchEventArgs
    {
        FilterBase _filter;

        public IncrementalSearchEventArgs(FilterBase filter)
        {
            _filter = filter;
        }

        public FilterBase Filter { get { return _filter; } }
    }
    public class BeforeIncrementalSearchEventArgs
    {
        ColumnBase _column;

        public BeforeIncrementalSearchEventArgs(ColumnBase column)
        {
            _column = column;
        }

        public ColumnBase SearchedColumn { get { return _column; } }
        public bool Cancel { get; set; }
    }
    public class RowsProgressEventArgs
    {
        public int Rows { get; internal set; }
        public bool Done { get; internal set; }
    }

    public delegate void IncrementalSearchHandler(IncrementalSearchEventArgs args);
    public delegate void BeforeIncrementalSearchHandler(BeforeIncrementalSearchEventArgs args);
    public delegate void RowsProgressHandler(RowsProgressEventArgs e);
}
