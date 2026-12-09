using System;
using System.Collections.Generic;
using System.Reflection;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.Doc;
using Firefly.Box.Engine;

using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.UI;
using Form = Firefly.Box.UI.Form;

namespace Firefly.Box
{
    [BusinessProcessDoc]
    public sealed class BusinessProcess : ITask
    {
        GroupCollection _groups;

        TaskTypeBatch _taskType;

        Timer _messageLoopTimer = new TimerClass(1000);

        [AdvancedSettingsDoc]
        public class AdvancedSettings : Task.TaskSettings
        {
            bool _SuppressValueBindingInInsertActivity = false;
            public bool AccumulateChangeEventOnReevaluation { get; set; }
            public bool BindValuesInActiveControllerContext { get; set; }
            internal class SuppressValueBindingInInsertActivityDOC : Doc.PropertyDocumentationAttribute
            {
                protected override void SendPropertyDescriptionTo(DocumentItem item, PropertyInfo p, WriteSummaryForProperty to)
                {
                    to("if initial value binding is suppressed when the {0} {1} is set to Insert.",
                        item.CreateSee(typeof(BusinessProcess)), item.CreateSee(typeof(BusinessProcess), "Activity"));
                    item.AddRemark("This property doesn't affect reevaluation");
                    item.AddExample("SupressValueBinding", "SupressValueBindingDemo");
                }
            }
            [SuppressValueBindingInInsertActivityDOC]
            public bool SuppressValueBindingInInsertActivity
            {
                get { return _SuppressValueBindingInInsertActivity; }
                set { _SuppressValueBindingInInsertActivity = value; }
            }

            bool _ConditionalTransaction;
            bool _inheritCurrentHandledCommandFromCaller = true;

            [Doc.ConditionedTransaction]
            public bool ConditionalTransaction
            {
                set { _ConditionalTransaction = value; }
                get { return _ConditionalTransaction; }
            }
            
            public bool SuppressRowLockingInBrowseActivity { get; set; }
            public bool ShowEmptyRowValuesWhenNoRows { get { return false; } }

            public bool ParentViewAccordingToHandlerContext { get; set; }
            public bool ProcessExpressionCommandHandlersInOrderWithOtherHandlers { get; set; }

            public bool UseChildOpenTransaction { get; set; }
            public bool ForceResponsiveUserInterface { get; set; }
            public int UserInterfaceUpdateInterval { get; set; }

            RowsProgressHandler Task.TaskSettings.GetSorting()
            {
                return null;
            }
        }
        public bool ReloadRowBeforeGroupEnter { get; set; }
        AdvancedSettings _settings;
        public BusinessProcess()
            : this(new AdvancedSettings())
        {
        }

        Task _task;
        internal Task GetEngine()
        {
            return _task;
        }
        public BusinessProcess(AdvancedSettings advancedSettings)
        {
            _settings = advancedSettings;
            _taskType = new TaskTypeBatch(this);
            _task = new Task(_taskType, _settings);
            _groups = new GroupCollection(_task.GetTaskFlowRunner());
            _task.ShowForm = false;

        }
        internal void SetLockListener(Action<DataProviderRow> listener)
        {
            _task.SetLockListener(listener);
        }

        /// <summary>
        /// Runs the <this/>
        /// </summary>
        /// <remarks>
        /// When the business process is run, the following actions occur:
        /// <list type="bullet">
        /// <item>The <M_Load/> is executed</item>
        /// <item>The values of the filter defined in the <m_Where/> are fixed</item>
        /// <item>The <M_Start/> is executed</item>
        /// <item>The data will be loaded from the database</item>
        /// <item>Row Level Loop(*):
        ///     <list type="bullet">
        /// <item>The Row will be loaded from the database</item>
        /// <item>The Relations and Columns will evaluate according to the loaded row values</item>
        /// <item>The <M_EnterRow/> will be executed</item>
        /// <item>The <M_LeaveRow/> will be executed</item>
        /// <item>The <m_SavingRow/> will be executed if there was any change in the row, as indicated by the <m_RowChanged/>, or for new and deleted rows. For more information see <m_SavingRow/></item>
        /// <item>The Row will be saved to the database</item>
        /// </list> 
        /// </item>
        /// <item>The <M_End/> is executed</item>
        /// </list>
        /// <br/>
        /// This sequence can be broken, using the <M_Exit/>.<br/>
        /// <br/>
        /// <b>(*)Row Level Loop</b> - The <this/> will perform the Row Level Loop for each row of the entity that was set to the <m_From/>, 
        /// that matches the filter set in the <m_Where/>.<br/>
        /// When no entity was set to the <m_From/>, or when the <m_Activity/> is set to <see cref="Activities.Insert"/>, 
        /// the row iteration will be performed infinitely until the <M_Exit/> will force it to end.
        /// </remarks>
        /// <myexample code="BusinessProcessEventFlow" pubs="Y">The event flow of a <this/></myexample>
        public long Run()
        {
            try
            {
                _taskType._counter = 0;
                _task.Run();
                return Counter;

            }
            finally
            {
                if (_toDoAfterClosing.Count > 0)
                {
                    while (_toDoAfterClosing.Count > 0)
                        _toDoAfterClosing.Pop()();
                    _toDoAfterClosing = new Stack<Action>();
                }
            }
        }
        /// <summary>
        /// Performs the specified action on each row that matches the <m_Where/> filter.
        /// </summary>
        /// <remarks>
        /// Created for ease of use scenarios.<br/>
        /// Most simple business operations needs to perform an action for each row that matches the filter.<br/>
        /// Behaves the same way as registering that action to the <m_LeaveRow/>, and invoking the <m_Run/>.
        /// </remarks>
        /// <myExample code="ForEachRow" pubs="Y">This example demonstrates both ForEachRow and ForFirstRow</myExample>
        /// <param name="action">The <see cref="Action"/> to be performed for each row</param>
        /// <see cref="LeaveRow"/>
        /// <see cref="Run"/>
        public long ForEachRow(Action action)
        {
            LeaveRow += action;
            Run();
            LeaveRow -= action;
            return Counter;
        }
        /// <summary>
        /// Performs the specified action on each row that matches the <m_Where/> filter.
        /// </summary>
        /// <remarks>
        /// Created for ease of use scenarios.<br/>
        /// Most simple business operations needs to perform an action for each row that matches the filter.<br/>
        /// Behaves the same way as registering that action to the <m_LeaveRow/>, and invoking the <m_Run/>.
        /// </remarks>
        /// <myExample code="ForEachRow" pubs="Y">This example demonstrates both ForEachRow and ForFirstRow</myExample>
        /// <param name="action">The <see cref="Action"/> to be performed for each row</param>
        /// <see cref="LeaveRow"/>
        /// <see cref="Run"/>
        public long ForEachRow(FilterBase where, Action action)
        {
            if (_additionalWhere == null)
            {
                _additionalWhere = new FilterCollection();
                Where.Add(_additionalWhere);
            }
            try
            {
                _additionalWhere.Add(where);

                return ForEachRow(action);
            }
            finally
            {
                _additionalWhere.Clear();
            }
        }

        FilterCollection _additionalWhere;

        /// <summary>
        /// Indicates if the current row has changed. 
        /// </summary>
        /// <remarks>
        /// This property indicates whether the current row has changed. In case it has, it will be save 
        /// to the database on the <m_SavingRow/>.
        /// <list type="bullet">
        /// Operations List:
        /// <item>Will Return "True" when the row has changed </item>
        /// <item>Causes <m_SavingRow/> when leaving the row </item>
        /// <item><m_RowChanged/> becomes insignificant if <see cref="ColumnBase.OnChangeMarkRowAsChanged"/> 
        /// is set to "False"</item>
        /// </list>
        /// </remarks>
        /// <myexample code="RowChangedProperty"> The following example show the iterations between <m_RowChanged/>
        /// and <see cref="ColumnBase.OnChangeMarkRowAsChanged"/> </myexample>
        public bool RowChanged { get { return _task.RowWasChanged; } }



        class ForFirstRowDoc : Doc.DocumentationAttribute
        {
            protected override void DocumentMethod(DocumentItem item, MethodBase method, SpecialMethodTools tools)
            {
                item.SetSummary("Performs the specified action on the first row that matches the <m_Where/> filter.");
                item.AddRemark(
                    "Usually used to insert a single row to an entity, or fetching the value of a certain row");
                item.AddRemark(
                    "Behaves the same way as registering that action to the <m_LeaveRow/>, and calling the <m_Exit/> while specifying the {0} timing, and invoking the <m_Run/>.",
                    item.CreateSee(ExitTiming.AfterRow));
                item.AddExample("This example demonstrates both ForEachRow and ForFirstRow", "ForEachRow");
                item.SeeAlso("Run");
                item.SeeAlso("LeaveRow");
                item.SeeAlso("Exit");
                tools.Param(0, "The Action to be performed for the first row");
            }
        }
        [ForFirstRowDoc]
        public bool ForFirstRow(Action action)
        {
            _task.Exit(ExitTiming.AfterRow, () => true);
            ForEachRow(action);
            _task.Exit(ExitTiming.AfterRow, () => false);
            return Counter == 1l;
        }
        public bool ForFirstRow(FilterBase where, Action action)
        {
            if (_additionalWhere == null)
            {
                _additionalWhere = new FilterCollection();
                Where.Add(_additionalWhere);
            }
            try
            {
                _task.Exit(ExitTiming.AfterRow, () => true);
                _additionalWhere.Add(where);

                ForEachRow(action);
                return Counter == 1l;
            }
            finally
            {
                _task.Exit(ExitTiming.AfterRow, () => false);
                _additionalWhere.Clear();
            }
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

        public event AbortRowEventHandler AbortRowOccurred;



        internal class GroupsDoc : Doc.PropertyDocumentationAttribute
        {
            public override void DoDocumentMember(DocumentItem item)
            {
                item.AddExample("Groups", "GroupsDemo");
                base.DoDocumentMember(item);
            }
        }
        [GroupsDoc]
        public GroupCollection Groups
        {
            get { return _groups; }
        }


        [Doc.AddAllColumns]
        public void AddAllColumns()
        {
            _task.AddAllColumns();
        }
        [Doc.Invoke]
        public void Raise(Command command, params object[] untypedArgs)
        {
            _task.Raise(command, untypedArgs);
        }

        public void Raise(System.Windows.Forms.Keys keyCombination, params object[] untypedArgs)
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

        public void MarkRowAsChanged()
        {
            _task.MarkRowWasChanged();
        }

        public void Invoke(System.Windows.Forms.Keys keyCombination, params object[] untypedArgs)
        {
            _task.Invoke(keyCombination, untypedArgs);
        }

        public void Raise<T>(Command command, ArrayColumn<T> untypedArgs)
        {
            _task.Raise(command, untypedArgs);
        }

        public void Raise<T>(System.Windows.Forms.Keys keyCombination, ArrayColumn<T> untypedArgs)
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

        [Doc.DeltaOf]
        public Number DeltaOf(Func<Number> expression)
        {
            return _task.DeltaOf(expression);
        }

        [Doc.Entities]
        public EntityCollection Entities { get { return _task.Entities; } }

        [Doc.Locking]
        public LockingStrategy RowLocking
        {
            get { return _task.RowLocking; }
            set { _task.RowLocking = value; }
        }
        /// <summary>
        /// Returns the number of cycles started so far. 
        /// </summary>
        /// <remarks>
        /// Will return 1 even if the <see cref="Exit(ExitTiming,Func{bool})"/> evaluated to true for the first row.<br/>
        /// That's because the row was loaded, the counter advanced and then the <see cref="Exit(ExitTiming,Func{bool})"/> evaluated and ended the task.
        /// </remarks>
        public long Counter
        {
            get { return _taskType.Counter; }
        }
        [Doc.TransactionScope]
        public TransactionScopes TransactionScope
        {
            get
            {

                return _task.TransactionScope;
            }
            set { _task.TransactionScope = value; }
        }
        public TransactionType TransactionType
        {
            get { return _task.TransactionType; }
            set { _task.TransactionType = value; }
        }

        [Doc.Exit]
        public void Exit(ExitTiming timing, Func<bool> condition)
        {
            _task.Exit(timing, condition);
        }
        public void Exit()
        {
            _taskType.ExitNow();
        }
        public void Exit(ExitTiming timing)
        {
            _task.Exit(timing, () => true);
        }

        /// <summary>
        /// Determines the form to be displayed while this <see cref="BusinessProcess"/> is running
        /// </summary>
        /// <remarks>
        /// The Form's content will be refreshed when ever a row was left and the interval set in the <M_UserInterfaceRefreshInterval/>, is reached.
        /// </remarks>
        /// <MYEXAMPLE code="BusinessProcessForm" pubs="N">Usage of form of a <this/></MYEXAMPLE>
        public Form View
        {
            get { return _task.View; }
            set { MockForm = value; }
        }

        internal FormForTask MockForm
        {
            set { _task.SetForm(value, () => { ShowView = true; }); }
        }
        [Doc.PropertyDocumentation]
        public string Title
        {
            get { return _task.Title; }
            set { _task.Title = value; }
        }
        [Doc.From]
        public Entity From
        {
            set { _task.From = value; }
            get { return _task.From; }
        }
        [Doc.OrderBy]
        public Sort OrderBy
        {
            set { _task.OrderBy = value; }
            get { return _task.OrderBy; }
        }


        /// <summary>
        /// Determines the main activity to be performed in this <see cref="BusinessProcess"/>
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
        /// <description>The default. Iterate the existing rows</description>
        /// </item>
        /// <item>
        /// <term><see cref="Activities.Delete"/> </term>
        /// <description>Deletes each row that matches the <see cref="Where"/></description>
        /// </item>
        ///  <item>
        /// <term><see cref="Activities.Insert"/> </term>
        /// <description>Creates new row for each cycle, disregarding the <see cref="Where"/></description>
        /// </item>
        ///  <item>
        /// <term><see cref="Activities.Browse"/> </term>
        /// <description>Has no meaning in a <this/> - will operate the same as Update</description>
        /// </item>
        /// </list>
        /// </remarks>
        /// <myExample code="DemoBusinessProcess" pubs="Y">This examples demonstrates the usage of <m_Activity/> in a <this/></myExample>
        public Activities Activity
        {
            get { return _task.Activity; }
            set { _task.Activity = value; }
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

        internal class HandlersDoc : Doc.PropertyDocumentationAttribute
        {
            public override void DoDocumentMember(DocumentItem item)
            {
                item.AddExample("usage of handlers", "TaskInvoke");
                base.DoDocumentMember(item);
            }
        }
        [HandlersDoc]
        public HandlerCollection Handlers
        {
            get { return _task.Handlers; }
        }



        [Doc.DeleteRowAfterLeavingIt]
        public void DeleteRowAfterLeavingItIf(Func<bool> condition)
        {
            _task.DeleteRowAfterLeavingItIf(condition);
        }

        [Doc.ShowView]
        public bool ShowView
        {
            set { _task.ShowForm = value; }
            get { return _task.ShowForm; }
        }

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

        /// <summary>
        /// Gets or sets the value determining if the <this/> will listen to certain inputs from the user that will cause it to terminate.<br/>
        /// </summary>
        /// <remarks>
        /// Gets or sets the value determining if the <this/> will listen to certain inputs from the user that will cause it to terminate.
        /// Those inputs are:
        /// <list type="bullet">
        /// <item>The user presses the Escape key on the keyboard</item>
        /// <item>The <see cref="Command.Exit"/> command is raised</item>
        /// <item>The <see cref="Firefly.Box.Command.ExitApplication"/> command is raised</item>
        /// <item>The user clicks on another form that is open</item>
        /// </list>
        /// </remarks>
        /// <myExample code="DemoAllowUserAbort" pubs="N">Usage of AllowUserAbort</myExample>
        public bool AllowUserAbort
        {
            set { _allowUserAbort = value; }
            get { return _allowUserAbort; }
        }

        bool _allowUserAbort = false;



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
        [Doc.EnterRow]
        public event Action EnterRow
        {
            add { _task.EnterRow += value; }
            remove { _task.EnterRow -= value; }
        }
        [Doc.TaskEvent("A Row is left, and before it is saved to the database")]
        public event Action LeaveRow
        {
            add { _task.LeaveRow += value; }
            remove { _task.LeaveRow -= value; }
        }
        /// <summary>
        /// Occurs when the <this/> is about to save the row
        /// </summary>
        /// <remarks>
        /// When running business process the SavingRow event will occur after the <M_LeaveRow/> under the following circumstances:
        /// <list type="bullet">
        /// <item>An existing row was changed, as indicated by the <m_RowChanged/> </item>
        /// <item>An existing row is about to be deleted</item>
        /// <item>A new row is about to be inserted</item>
        /// <item>This event occurs twice after deleting row when <M_DeleteRowAfterLeavingItIf/> is used, 
        /// for more information see <M_DeleteRowAfterLeavingItIf/></item>
        /// <item>The actual saving to the database can be prevented by setting the Cancel property of it's event args to true</item>
        /// </list>
        /// </remarks>
        /// <myexample code="BusinessProcessSavingRow">The different subtleties of <M_SavingRow/></myexample>
        public event SavingRowEventHandler SavingRow
        {
            add { _task.SavingRow += value; }
            remove { _task.SavingRow -= value; }
        }
        public event Action AfterSavingRow
        {
            add { _task.AfterSavingRow += value; }
            remove { _task.AfterSavingRow -= value; }
        }

        [Doc.LoadEvent(false)]
        public event Action Load
        {
            add { _task.Load += value; }
            remove { _task.Load -= value; }
        }

        internal Task GetTask()
        {
            return _task;
        }
        [Doc.LockCurrentRow]
        public void LockCurrentRow()
        {
            _task.LockCurrentRow();
        }


        class docUserInterfaceRefreshInterval : Doc.PropertyDocumentationAttribute
        {
            protected override void SendPropertyDescriptionTo(DocumentItem item, PropertyInfo p, PropertyDocumentationAttribute.WriteSummaryForProperty to)
            {
                to("the interval in milliseconds for the user interface refresh");
                item.AddRemark(
                    "Whenever this interval occurs, all the controls on the form are updated with their current values, and the UI is refreshed");
                item.AddExample("The usage of UserInterfaceRefreshInterval", "BusinessProcessForm");
            }
        }
        [docUserInterfaceRefreshInterval]
        public int UserInterfaceRefreshInterval
        {
            set
            {
                _messageLoopTimer = new TimerClass(value);
            }
        }

        int _userInterfaceRefreshRowsInterval;
        public int UserInterfaceRefreshRowsInterval
        {
            set
            {
                _userInterfaceRefreshRowsInterval = value;
            }
            get { return _userInterfaceRefreshRowsInterval; }
        }

        [Doc.Relations]
        public RelationCollection Relations
        {
            get { return _task.Relations; }
        }
        [Doc.PropertyDocumentation("if a transaction is currently open.")]
        public bool InTransaction
        {
            get { return _task.InTransaction; }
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

        public Group TransactionScopeGroup
        {
            get
            {
                return _task.TransactionScopeGroup;
            }
            set
            {
                _task.TransactionScopeGroup = value;
            }
        }

        public bool AutoCompute
        {
            get { return _task.AutoCompute; }
            set { _task.AutoCompute = value; }
        }

        public bool BindEntireDataviewRowBeforeWhereExpression
        {
            get { return _task.InitEntireRowOnWhereExpression; }
            set
            {
                _task.InitEntireRowOnWhereExpression = value;
            }
        }

        [Doc.Activated]
        internal event Action Activated
        {
            add { _task.Activated += value; }
            remove { _task.Activated -= value; }
        }
        [Doc.Activated]
        internal event Action Deactivated
        {
            add { _task.Deactivated += value; }
            remove { _task.Deactivated -= value; }
        }

        class TaskTypeBatch : TaskType
        {

            BusinessProcess _parent;

            public TaskTypeBatch(BusinessProcess parent)
            {

                _parent = parent;
            }
            public void AddMandatoryColumns(Action doit)
            {
                doit();
            }
            class myRowInitHelper : RowInitHelper
            {
                public bool GoodRow = true;
                bool _ignoreFilter;
                public myRowInitHelper(bool ignoreFilter)
                {
                    _ignoreFilter = ignoreFilter;
                }

                public bool DoBeforeEnteringRowAndReturnTrueToContinueInit(DataProviderRow row, BeforeEnteringRow beforeEnteringRow)
                {
                    beforeEnteringRow(row, () => GoodRow = false, providerRow => { });
                    return GoodRow;
                }

                public void ComputeNonDataItems(Action<bool> compute)
                {
                }

                public bool DoInitAndReturnTrueToContinue(DataProviderRow row, InitRowAndReturnIfMatchesFilter initRowAndReturnIfMatchesFilter)
                {
                    GoodRow = initRowAndReturnIfMatchesFilter(row, true, _ignoreFilter);
                    return GoodRow;
                }

                public void CleanUp(Action initCleanup)
                {
                    initCleanup();
                }
            }

            class myRows : QueryConsumer
            {
                QueryResult _rows;
                RunToolsForTaskType _options;

                CreateTemporaryNewRowDelegate _createNewRow;

                public myRows(RunToolsForTaskType options)
                {
                    _options = options;
                }

                public DataProviderRow CurrentRow;

                myRowInitHelper _initHelper = new myRowInitHelper(false);
                public bool Move()
                {
                    while (_rows.MoveNext())
                    {
                        _initHelper.GoodRow = true;
                        _options.InitRow(_rows.Current, _initHelper);
                        CurrentRow = _rows.Current;
                        if (_initHelper.GoodRow) return true;
                    }
                    CurrentRow = null;
                    return false;
                }

                public void CreateTemporaryNewRow()
                {
                    CurrentRow = _createNewRow();
                }

                public void Dispose()
                {
                    if (_rows != null)
                        _rows.Dispose();
                    CurrentRow = null;
                    _createNewRow = null;
                }

                public void UserResultProvider(QueryResultProvider provider)
                {
                    SetRows(provider.AllRows(_options.AllowLockAllRowsForFromEntity()), provider.CreateTemporaryNewRow);
                }

                public void UseQueryResult(ResetableQueryResult result, SubQueryResultProvider subQueryResultProvider)
                {
                    SetRows(new ResettableQueryResultToQueryResult(result), subQueryResultProvider.CreateTemporaryNewRow);
                }

                void SetRows(QueryResult result, CreateTemporaryNewRowDelegate newRowProvider)
                {
                    _rows = result;
                    _createNewRow = newRowProvider;
                }
            }

            class myRowNavigatorForControl : RowNavigatorForControl
            {
                TaskTypeBatch _parent;
                Func<DataProviderRow> _getCurrentRow;
                public myRowNavigatorForControl(TaskTypeBatch parent, Func<DataProviderRow> getCurrentRow)
                {
                    _parent = parent;
                    _getCurrentRow = getCurrentRow;
                }

                public void AdjustScrollBar(GridScrollBarBase scrollBar)
                {
                    scrollBar.Minimum = 0;
                    scrollBar.Maximum = _parent._counter;
                    scrollBar.Value = _parent._counter;
                }

                public void ChangeSortTo(Sort orderByCommand, Action onSuccess, bool gotoFirstRowOnSort)
                {
                }

                public DataProviderRow GetCurrentRow()
                {
                    return _getCurrentRow();
                }

                public void GotoRow(DataProviderRow row, bool cancelMultiselection, bool multiselectAsYouGo, bool multiselectToRow, Action doAfterLeavingRow, Action<GoToControl> provideGotoControl)
                {
                }

                public void UseTempCursor(Action<TempCursor> action, bool restoreToPreviousState)
                {
                }

                public void CreateRow()
                {
                }

                public bool IsRowSelected(DataProviderRow row)
                {
                    return false;
                }

                public void NavigateInFlow(TaskAction action)
                {
                }

                public void SelectRow(DataProviderRow row, bool clearPreviousSelection, bool selectRange)
                {
                }

                public bool IsActive()
                {
                    return true;
                }

                public void SetGridRowStateToControls(Action setState)
                {
                    setState();
                }

                public void RefreshPagingCommandsEnabledState()
                {
                }

                public void AddStateTo(StateCollector collector)
                {
                }
            }

            bool _exitNow;
            RunToolsForTaskType _options;
            DataProviderRow _currentRow;
            public void Run(RunToolsForTaskType options, EventHandlerBuilder builder)
            {
                _options = options;
                builder.Add(Command.Exit, delegate { _parent.BeforeExiting(options.EndTask); });
                var r = new myRows(options);
                options.MultipleRowsControl.SetRowNavigator(new myRowNavigatorForControl(this, () => r.CurrentRow));
                options.ProvideQueryResultTo(r, true);
                options.RemoveDisplayedDataFromForm(true);
                try
                {
                    Func<bool> move;
                    if (options.ActivityStrategy.UseEmptyDataView())
                    {
                        move = delegate
                                   {
                                       r.CreateTemporaryNewRow();
                                       options.InitNewRow(r.CurrentRow, !_parent._settings.SuppressValueBindingInInsertActivity, true);
                                       return true;
                                   };
                    }
                    else
                        move = () => r.Move();

                    _counter = 0;
                    _parent._groups.Init(new myGroupManagerClient(r, options,_parent));

                    _parent._messageLoopTimer.Reset();

                    var forcePaintTimer = _parent._settings.UserInterfaceUpdateInterval > 0 ? new TimerClass(_parent._settings.UserInterfaceUpdateInterval) : null;

                    bool first = true;
                    while (!_exitNow && (first || !options.TaskHasEnded()))
                    {
                        first = false;
                        //  move();
                        if (!move())
                        {
                            options.EndTask();
                            break;
                        }
                        _currentRow = r.CurrentRow;
                        options.DoRowCycle(
                            delegate(RowCycleActions actions)
                            {
                                options.SetOriginalValues();
                                _parent._groups.LoadRow(options.ShouldExitBeforeEnterRow);
                                _counter++;
                                options.ComputeNonDataItems();
                                options.MultipleRowsControl.AddCurrentState();
                                options.MultipleRowsControl.Repaint();
                                options.EnterRowFastForBusinessProcess(_parent._groups);

                                if (options.TaskHasEnded())
                                {
                                    options.MultipleRowsControl.Remove(_currentRow, () => { });
                                    options.PaintForm();
                                    return;
                                }
                                options.LeaveRow(new myLeaveRowTools(_parent, r.CurrentRow, _parent.Activity == Activities.Delete || _parent.Activity == Activities.Insert), null, false);
                                options.MultipleRowsControl.ForcePaintForEveryRowInBusinessProcess(() => actions.ForcePaint());
                                var userInterfaceRefreshRowsIntervalElapsed = _parent._userInterfaceRefreshRowsInterval > 0 &&
                                    _counter % _parent._userInterfaceRefreshRowsInterval == 0;
                                if (_parent._messageLoopTimer.Elapsed() || userInterfaceRefreshRowsIntervalElapsed)
                                {
                                    if (_parent._allowUserAbort)
                                    {
                                        _options.SetCurrentHandledCommand(null);
                                        _options.PaintForm();
                                        actions.ProcessWindowsMessagesAndEvents(userInterfaceRefreshRowsIntervalElapsed);
                                    }
                                    else
                                    {
                                        actions.ForcePaint();
                                        if (_parent._settings.ForceResponsiveUserInterface)
                                            actions.ProcessWindowsMessages();
                                    }
                                    _parent._messageLoopTimer.Reset();
                                }
                                if (forcePaintTimer != null && forcePaintTimer.Elapsed())
                                {
                                    actions.ForcePaint();
                                    forcePaintTimer.Reset();
                                }
                                if (options.ShouldExitTaskAfterRow())
                                    options.EndTaskByExitStrategy();
                                _parent._groups.LeaveRow();
                            });
                    }
                    _parent._groups.LeaveTask();
                }
                finally
                {
                    _exitNow = false;
                    _currentRow = null;
                    r.Dispose();
                }
            }
            class myRow : Row
            {
                DataProviderRow _row;

                public myRow(DataProviderRow row)
                {
                    _row = row;
                }

                public void Update()
                {
                    _row.UpdateDatabaseAcordingToValues();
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
            }

            class myLeaveRowTools : LeaveRowTools
            {
                BusinessProcess _parent;
                DataProviderRow _currentRow;
                bool _forceLeaveRow;

                public myLeaveRowTools(BusinessProcess parent, DataProviderRow currentRow, bool forceLeaveRow)
                {
                    _parent = parent;
                    _currentRow = currentRow;
                    _forceLeaveRow = forceLeaveRow;
                }

                public void RowWasLeft(bool rowDeleted)
                {

                }

                public Bool ShouldAlwaysPerformUserLeaveRow(bool hasAnyRelationThatShouldInsert)
                {
                    return _forceLeaveRow || hasAnyRelationThatShouldInsert;
                }

                public void DoThingsBeforeSavingRowToDatabase()
                {

                }

                public void DoOnRow(Action<Row> action)
                {
                    action(new myRow(_currentRow));
                }

                public bool HasUserFlow { get { return false; } }
                public void Aborted(Action quitRowWithoutThrowingException)
                {
                    if (_parent.AbortRowOccurred == null) return;
                    var x = new AbortRowEventArgs();
                    _parent.AbortRowOccurred(x);
                    if (x.ContinueProcessing) quitRowWithoutThrowingException();
                }

                public void RowMarkedForSaving()
                {
                }

                public bool EvaluateExitCondition(bool rowDeletedDueToDeleteRowAfterLeavingIt)
                {
                    return false;
                }
            }

            class myGroupManagerClient : GroupManagerClient
            {
                myRows _userFlow;
                RunToolsForTaskType _runTools;
                BusinessProcess _bp;
                public myGroupManagerClient(myRows userFlow, RunToolsForTaskType runTools,BusinessProcess bp)
                {
                    _userFlow = userFlow;
                    _runTools = runTools;
                    _bp = bp;
                }


                public RowState GetCurrentRowState()
                {
                    return new myRowState(_userFlow.CurrentRow, _runTools,_bp.ReloadRowBeforeGroupEnter);
                }


                class myRowState : RowState
                {
                    DataProviderRow _row;
                    SavedState _state;
                    RunToolsForTaskType _tools;
                    bool _reloadRow;
                    public myRowState(DataProviderRow row, RunToolsForTaskType tools,bool reloadRow)
                    {
                        _reloadRow = reloadRow;
                        _row = row;
                        _tools = tools;
                        _state = _tools.GetCurrentRowState();

                    }

                    public void Restore()
                    {
                        _state.Restore();
                    }


                    public void SaveChangedToDB()
                    {
                        _tools.SaveRowToDB(_row);
                    }

                    public void Init()
                    {
                        if (_reloadRow)
                            _row.ReloadRowDataAndIgnoreExceptions();
                        RestoreWithoutLocalColumns();
                        _row.SetColumnsAcordingToYourValueOrDefaultValuesForANewRowAndRefreshJoinedLookups();
                        _tools.ResetBeginingOfRow();
                        
                        _tools.InitRow(_row, new myRowInitHelper(true));
                    }

                    public void RestoreWithoutLocalColumns()
                    {
                        _state.RestoreWithoutLocalColumns();
                    }
                }
            }

            public long Counter
            {
                get
                {
                    return _counter;
                }
                
            }

            internal int _counter = 0;

            public bool BrowseInitialActivityAllowed()
            {
                return true;
            }
            public bool InsertInitialActivityAllowed()
            {
                return true;
            }
            public bool UpdateInitialActivityAllowed()
            {
                return true;
            }
            public bool DeleteInitialActivityAllowed()
            {
                return true;
            }

            public void AColumnWasSelected(ColumnBase obj)
            {

            }

            public void SelectMandatoryColumns(Action<ColumnBase> select)
            {
                _parent._groups.SelectMandatoryColumns(select);
            }

            public ITask GetTaskForCallStack()
            {
                return _parent;
            }

            public void AboutToRun(RecomputeManager rm, Action<Action> clearSavedDataViewBeforeRerun, Action forceRefreshOfSubformsOnDoCompute)
            {

                _counter = 0;
            }

            public void ReevaluateExpand()
            {

            }

            public void WrapEventInvokation(Action action, bool repeatInMultiselection, Action raiseActionAgain)
            {
                action();
            }

            public void RunTaskAction(TaskAction action)
            {
            }

            public void RowLevelTransactionFailed()
            {

            }

            public void NavigateTo(NavigationTarget navigationTarget)
            {

            }

            public void IncrementalSearchOn(Func<FilterCondition> filter, ColumnBase column)
            {

            }

            public void DoAfterLeavingRow(Action whatToDo)
            {
                whatToDo();
            }

            public void ResetFilters()
            {

            }

            public void RunCustomCommand(CustomCommandPrecondition precondition, Action action, Action<Action<Action>> runBeforeLeavingControl)
            {
                action();
            }

            public SelectedRowsData GetSelectedRowsData()
            {
                return DummySelectedRowsData.Instance;
            }

            public SelectedRows GetSelectedRows()
            {
                return DummySelectedRowsData.Instance;
            }

            public void YouAreNowTheActiveTask(ContextInstance contextInstance)
            {

            }

            public void RunActionWhichMayCauseNavigationAwayFromYou(Action action)
            {
                action();
            }

            public void UseCallingTaskCurrentHandledCommandAndKeys(Action use)
            {
                use();
            }

            public bool ForceFinalCommandToBeExit(bool exitCausedByExitCommand, bool beforeEnteringRow)
            {
                return beforeEnteringRow && _parent.From == null;
            }

            public bool IsExpandable(IControl control)
            {
                return false;
            }

            public bool IgnoreLockExceptions()
            {
                return false;
            }

            public void ProcessUnhandledCommand(Command c, Action enqueueCommandAgain, Action doDefault)
            {
                c.UnhandledWithinBusinessProcess(() => _parent._toDoAfterClosing.Push(enqueueCommandAgain));
            }

            public void HandleChar(Action enqueueAsInputText, Action dispatchToWindows)
            {
                _parent._toDoAfterClosing.Push(enqueueAsInputText);
            }

            public bool EvaluateForceDeleteBeforeSavingRow()
            {
                return false;
            }

            public void RunTaskSection(FlowEvent flowEvent)
            {
                flowEvent.Do();
            }

            public bool RunTaskCondition(Func<bool> condition)
            {
                return condition();
            }

            public void RunTaskSection(Action action)
            {
                action();
            }

            public void RunInFlowContext(Action action, FlowActionVisitor flowActionVisitor)
            {
                action();
            }

            public void UpdatedRowWasChangedSinceLoaded()
            {
            }

            public void RecoverFromRowLevelExceptionWithoutRollback()
            {
            }

            public bool FocusIsAllowedForAllControls()
            {
                return false;
            }

            public void PrepareQueryEarly(Action prepare)
            {
                prepare();
            }

            public void ExpandAttemptedOnNonFocusableControl()
            {
            }

            public void CloseSemiModal(Action close, Action callAfterLeavingControl, bool closingAll)
            {
                _parent.BeforeExiting(
                    () =>
                    {
                        callAfterLeavingControl();
                        close();
                    });
            }

            public void DisposeGlobalHandler()
            {
            }

            public void SendCurrentRowTo(Action<DataProviderRow> action)
            {
            }

            public void InvokeNavigationCommand(IControl control)
            {
            }

            public void ExpandParkedColumn()
            {
            }

            public void ReachedByNavigation()
            {
                if (_parent._allowUserAbort)
                    _options.ProcessSingleEvent((e,r) => e);
            }

            public void DatabaseErrorOccured()
            {
            }

            public void ExitNow()
            {
                _exitNow = true;
                _parent._toDoAfterClosing.Push(() => _exitNow = false);
            }

            public void PerformCompute()
            {
                _options.DoCompute();
            }

            public void IllegalInitialActivity()
            {
                throw new IllegalActivityException(_options.ActivityStrategy.GetMode());
            }

            public void AfterLockWithCheckChanges()
            {
            }

            public void NavigationIdle()
            {
            }

            public void EventProcessingCompleted()
            {
            }

            public void TabOrderChanged()
            {
            }

            public bool AllowRepeatingRaisedCommandInMultiSelect()
            {
                return true;
            }

            public void HandleCloseFormByUser(Action handled)
            {
            }

            public bool TaskFormMayParentChildForms()
            {
                return true;
            }
        }

        Stack<Action> _toDoAfterClosing = new Stack<Action>();

        internal void InternalForTestSetTimers(Timer messageLoopTimer, Timer idleProcessingTimer)
        {
            _messageLoopTimer = messageLoopTimer;
            _task.InternalForTestSetTimers(idleProcessingTimer);
        }

        internal static BusinessProcess CreateWithSupressInitInInsert()
        {
            BusinessProcess.AdvancedSettings settings = new BusinessProcess.AdvancedSettings();
            settings.SuppressValueBindingInInsertActivity = true;
            return new BusinessProcess(settings);
        }

        internal static BusinessProcess CreateWithConditionedTransaction()
        {
            AdvancedSettings settings = new AdvancedSettings();
            settings.ConditionalTransaction = true;
            return new BusinessProcess(settings);
        }

        internal static BusinessProcess CreateRowInsertTask(Firefly.Box.Data.Entity entity)
        {
            BusinessProcess result = new BusinessProcess();
            result.Activity = Activities.Insert;
            result.From = entity;
            result.AddAllColumns();
            result.Exit(ExitTiming.AfterRow, () => true);
            return result;
        }

        internal static BusinessProcess CreateBatchTableIterator(Entity entity)
        {
            BusinessProcess t = new BusinessProcess();
            t.From = entity;
            t.AddAllColumns();
            return t;
        }
        /// <summary>
        /// Used for quick, read-only pass over all the rows of the <this/>.
        /// </summary>
        /// <remarks>
        /// This method purpose is to create a quick and "cheap" read of all the rows of the <this/>.<br/>
        /// This Method can be performed only from <m_Start/>, <m_End/>, <m_EnterRow/>, <m_LeaveRow/> and <m_SavingRow/>.
        /// </remarks>
        /// 
        /// <myExample code="ReadAllRows">using the read all rows to display each row's precentage of the total value</myExample>
        public void ReadAllRows(Action runForEachRow)
        {
            _task.ReadAllRows(runForEachRow);
        }

        internal void SetUnlockListener(Action<DataProviderRow> listener)
        {
            _task.SetUnlockListener(listener);
        }

        public void PerformCompute()
        {
            if (AutoCompute) return;
            _taskType.PerformCompute();
        }

        FilterCollection _tempFilter;

        IDisposable UseFilter(FilterBase filter)
        {
            return new myFilterManager(this, filter);
        }

        class myFilterManager : IDisposable
        {
            BusinessProcess _parent;
            public myFilterManager(BusinessProcess parent, FilterBase f)
            {
                _parent = parent;
                if (_parent._tempFilter == null)
                {
                    _parent._tempFilter = new FilterCollection();
                    _parent.Where.Add(_parent._tempFilter);
                }
                if (f != null)
                    _parent._tempFilter.Add(f);
            }

            public void Dispose()
            {
                _parent._tempFilter.Clear();
            }
        }

        public Number Sum(Func<Number> valueExperssion)
        {
            return Sum(valueExperssion, null);
        }
        public Number Sum(NumberColumn column)
        {
            return Sum(() => column.Value, null);
        }
        public Number Sum(NumberColumn column, FilterBase where)
        {
            return Sum(() => column.Value, where);
        }

        public Number Sum(Func<Number> valueExperssion, FilterBase where)
        {
            using (UseFilter(where))
            {
                Number result = 0;
                ForEachRow(() => { result += valueExperssion(); });
                return result;
            }
        }

        public Number Get(Func<Number> valueExpression)
        {
            return Get(valueExpression, (FilterBase)Where);
        }

        public Number Get(Func<Number> valueExpression, FilterBase where)
        {
            return InternalGet(valueExpression, Number.Zero, where);
        }
        public T Get<T>(TypedColumnBase<T> column)
        {
            return Get(column, null);
        }

        public T Get<T>(TypedColumnBase<T> column, FilterBase where)
        {
            return InternalGet<T>(() => column.Value, column.DefaultValue, where);
        }

        public Text Get(Func<Text> valueExpression)
        {
            return Get(valueExpression, (FilterBase)null);
        }

        public Text Get(Func<Text> valueExpression, FilterBase where)
        {
            return InternalGet(valueExpression, Text.Empty, where);
        }

        T InternalGet<T>(Func<T> func, T defaultValue, FilterBase where)
        {
            using (UseFilter(where))
            {
                T result = defaultValue;
                ForFirstRow(() => result = func());
                return result;
            }
        }

        public event CancelEventHandler BeforeExit;

        void BeforeExiting(Action exit)
        {
            var cancel = new CancelEventArgs();
            if (BeforeExit != null)
                BeforeExit(cancel);
            if (!cancel.Cancel)
                exit();
        }

        public void RefreshWhere()
        {
            _task.RefreshWhere();
        }
    }

    class BusinessProcessDocAttribute : DocumentationAttribute
    {
        public override void DoDocumentMember(DocumentItem item)
        {
            item.DoOnMember<Type>(a =>
                                          item.SetSummary(
                                              "Used to iterate rows of entities and perform business logic operations, without user interaction.")
                                      );
            item.AddRemark(
                "The business process is executed using the <m_Run/>. See the <m_Run/> for a detailed explanation of the event flow for the <this/>");
            item.AddExample("This example demonstrates several examples of using a <this/>", "DemoBusinessProcess");

        }
    }

    internal class AdvancedSettingsDoc : Doc.DocumentationAttribute
    {
        public override void DoDocumentMember(Firefly.Box.Doc.DocumentItem item)
        {
            item.DoOnMember<Type>(
                delegate
                {
                    item.SetSummary("Includes advanced settings for the <This/>");
                    item.AddRemark(
                        "These settings are not commonly used, and therefore were extracted to an inner class.");
                    item.AddRemark("This class can then be passed to the constructor of the <this/>.");
                });
        }
    }

    interface RowCycleActions
    {
        void ProcessWindowsMessagesAndEvents(bool forceEvents);
        void ForcePaint();
        void ProcessWindowsMessages();
    }
}


