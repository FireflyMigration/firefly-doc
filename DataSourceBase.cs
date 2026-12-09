using System;
using System.Collections;
using System.ComponentModel;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;

using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.Designer;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.UI;


namespace Firefly.Box.UnderConstruction
{
    /// <summary>
    /// Used to combine Firefly.Box data access and business logic capabilities with regular .Net data binding.
    /// </summary>
    [ContainsData]
    abstract class DataSourceBase : IBindingListView, ITypedList,ITask
    {
        DataSource _dataSource;
        RecomputeManager _recomputeManager = new RecomputeManager();
        public DataSourceBase()
        {
            _dataSource = new DataSource(
                delegate(DataSource.AddDataMemberDelegate collector)
                    {
                        new TypeDataMembersFinder(new myDataMembersResultCollector(collector, this, "", "")).FindIn(
                            this.GetType(),this.GetType().Assembly);
                    }, _recomputeManager);
            _dataSource.EnterRow += delegate { EnterRow(); };
            _dataSource.LeaveRow += delegate { LeaveRow(); };

            _task = new Task(new myTaskType(this), new Task.DefaultTaskSettings());
            _task.Load += delegate { Load(); };
            
        }
        /// <summary>
        /// Adds a <paramref name="column"/> to this <This/>
        /// </summary>
        /// <param name="name">The name that will identify the <paramref name="column"/></param>
        /// <param name="column">The column to add</param>
        protected void AddDataMember(string name,ColumnBase column)
        {
            _dataSource.AddDataMember(name, column);
        }
        /// <param name="column">The column who's name is to be returned</param>
        /// <returns>The name of the <paramref name="column"/> </returns>
        protected string GetNameOf(ColumnBase column) {
            return _dataSource.GetNameOf(column); }

        class myDataMembersResultCollector : Firefly.Box.UI.Designer.DataMembersResultCollector
        {
            DataSource.AddDataMemberDelegate _dataMembersCollector;
            object _currentObject;
            object _parentObject;
            string _parentName;
            string _name;

            public myDataMembersResultCollector(DataSource.AddDataMemberDelegate dataMembersCollector, object currentObject, string parentName, string name)
            {
                _dataMembersCollector = dataMembersCollector;
                _currentObject = currentObject;
                _parentName = parentName;
                _name = name;
            }

            public DataMembersResultCollector AddSelectableNode(Type type, Type parentType)
            {

                ColumnBase column = _currentObject as ColumnBase;
                if (column != null)
                    _dataMembersCollector(_parentName == "" ? _name : string.Format("{0}_{1}", _parentName, _name), column);
                return null;
            }

            public DataMembersResultCollector AddChildNode(Type parentType)
            {
                myDataMembersResultCollector result = new myDataMembersResultCollector(_dataMembersCollector, _currentObject,
                                                                                       _parentName == ""
                                                                                           ? _name
                                                                                           : string.Format("{0}_{1}", _parentName, _name), "");
                result._parentObject = _currentObject;
                return result;
            }

            public void SetName(string name, Type type)
            {
                _name = name;
                _currentObject = _parentObject.GetType().GetField(name, System.Reflection.BindingFlags.Instance |
                                                                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).GetValue(_parentObject);
            }

            public void AddMethodNode(string methodName, Type returnType, bool hasParameters,Type parentType)
            {
            }
        }


       
        [Doc.AddAllColumns]
        protected void AddAllColumns()
        {
            _dataSource.AddAllColumns();
        }

        protected ColumnCollection Columns { get { return _dataSource.Columns; }}
        
        protected Entity From
        {
            set { _dataSource.From = value; }
        }
        [Doc.DontKnowHowToDocument]
        protected virtual void LeaveRow() { }
        [Doc.EnterRow]
        protected virtual void EnterRow() { }

        /// <summary>
        /// Runs the <This/>
        /// </summary>
        protected void Run()
        {
            FetchData();
            _task.Run();
        }

        protected FilterCollection Where
        {
            get { return _dataSource.Where; }
        }
        
        /// <summary>
        /// Loads all the rows according to the <see cref="Filter"/>
        /// </summary>
        public void FetchData()
        {
            _dataSource.FetchData();
        }

        protected Activities Activity
        {
            get { return _dataSource.Activity; }
            set { _dataSource.Activity = value; }
        }

        protected Form Form
        {
            get { return _task.View; }
            set { SetMockForm(value);}
        }

        [Doc.Documentation("Runs before the <This/> starts.")]
        protected virtual void Load()
        {
        }

        Task _task;

        internal void SetMockForm(FormForTask form)
        {
            _task.SetForm(form, () => { });
        }

        class myTaskType : TaskType
        {
            DataSourceBase _parent;

            public myTaskType(DataSourceBase parent)
            {
                _parent = parent;
            }
            public void AddMandatoryColumns(Action doit)
            {
                doit();
            }
            public void Run(RunToolsForTaskType options, EventHandlerBuilder builder)
            {
                builder.Add(Command.Exit, delegate { options.EndTask(); });
                options.RunInteractiveLoop(() => options.TaskHasEnded());
            }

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
                
            }

            public ITask GetTaskForCallStack()
            {
                return _parent;
            }

            public void AboutToRun(RecomputeManager rm, Action<Action> clearSavedDataViewBeforeRerun, Action forceRefreshOfSubformsOnDoCompute)
            {
                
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
                action((returnsTrue, reached) => reached());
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
            }

            public bool ForceFinalCommandToBeExit(bool exitCausedByExitCommand, bool beforeEnteringRow)
            {
                return false;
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
                doDefault();
            }

            public void HandleChar(Action enqueueAsInputText, Action dispatchToWindows)
            {
                dispatchToWindows();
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
            }

            public void ExpandAttemptedOnNonFocusableControl()
            {
            }

            public void CloseSemiModal(Action close, Action callAfterLeavingControl, bool closingAll)
            {
                callAfterLeavingControl();
                close();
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
            }

            public void DatabaseErrorOccured()
            {
            }

            public void IllegalInitialActivity()
            {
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
        [Doc.Relations]
        protected RelationCollection Relations{get { return _dataSource.Relations; }}
        protected Sort OrderBy { get { return _task.OrderBy; } }

        #region Data Binding Implementation

        void IBindingListView.ApplySort(ListSortDescriptionCollection sorts)
        {
            ((IBindingListView)_dataSource).ApplySort(sorts);
        }

        void IBindingListView.RemoveFilter()
        {
            ((IBindingListView)_dataSource).RemoveFilter();
        }

        string IBindingListView.Filter
        {
            get { return ((IBindingListView)_dataSource).Filter; }
            set { ((IBindingListView)_dataSource).Filter = value; }
        }

        ListSortDescriptionCollection IBindingListView.SortDescriptions
        {
            get { return ((IBindingListView)_dataSource).SortDescriptions; }
        }

        bool IBindingListView.SupportsAdvancedSorting
        {
            get { return ((IBindingListView)_dataSource).SupportsAdvancedSorting; }
        }

        bool IBindingListView.SupportsFiltering
        {
            get { return ((IBindingListView)_dataSource).SupportsFiltering; }
        }

        object IBindingList.AddNew()
        {
            return ((IBindingList)_dataSource).AddNew();
        }

        void IBindingList.AddIndex(PropertyDescriptor property)
        {
            ((IBindingList)_dataSource).AddIndex(property);
        }

        void IBindingList.ApplySort(PropertyDescriptor property, ListSortDirection direction)
        {
            ((IBindingList)_dataSource).ApplySort(property, direction);
        }

        int IBindingList.Find(PropertyDescriptor property, object key)
        {
            return ((IBindingList)_dataSource).Find(property, key);
        }

        void IBindingList.RemoveIndex(PropertyDescriptor property)
        {
            ((IBindingList)_dataSource).RemoveIndex(property);
        }

        void IBindingList.RemoveSort()
        {
            ((IBindingList)_dataSource).RemoveSort();
        }

        bool IBindingList.AllowNew
        {
            get { return ((IBindingList)_dataSource).AllowNew; }
        }

        bool IBindingList.AllowEdit
        {
            get { return ((IBindingList)_dataSource).AllowEdit; }
        }

        bool IBindingList.AllowRemove
        {
            get { return ((IBindingList)_dataSource).AllowRemove; }
        }

        bool IBindingList.SupportsChangeNotification
        {
            get { return ((IBindingList)_dataSource).SupportsChangeNotification; }
        }

        bool IBindingList.SupportsSearching
        {
            get { return ((IBindingList)_dataSource).SupportsSearching; }
        }

        bool IBindingList.SupportsSorting
        {
            get { return ((IBindingList)_dataSource).SupportsSorting; }
        }

        bool IBindingList.IsSorted
        {
            get { return ((IBindingList)_dataSource).IsSorted; }
        }

        PropertyDescriptor IBindingList.SortProperty
        {
            get { return ((IBindingList)_dataSource).SortProperty; }
        }

        ListSortDirection IBindingList.SortDirection
        {
            get { return ((IBindingList)_dataSource).SortDirection; }
        }

        event ListChangedEventHandler IBindingList.ListChanged
        {
            add { ((IBindingList)_dataSource).ListChanged += value; }
            remove { ((IBindingList)_dataSource).ListChanged -= value; }
        }

        int IList.Add(object value)
        {
            return ((IList)_dataSource).Add(value);
        }

        bool IList.Contains(object value)
        {
            return ((IList)_dataSource).Contains(value);
        }

        void IList.Clear()
        {
            ((IList)_dataSource).Clear();
        }

        int IList.IndexOf(object value)
        {
            return ((IList)_dataSource).IndexOf(value);
        }

        void IList.Insert(int index, object value)
        {
            ((IList)_dataSource).Insert(index, value);
        }

        void IList.Remove(object value)
        {
            ((IList)_dataSource).Remove(value);
        }

        void IList.RemoveAt(int index)
        {
            ((IList)_dataSource).RemoveAt(index);
        }

        object IList.this[int index]
        {
            get { return ((IList)_dataSource)[index]; }
            set { ((IList)_dataSource)[index] = value; }
        }

        bool IList.IsReadOnly
        {
            get { return ((IList)_dataSource).IsReadOnly; }
        }

        bool IList.IsFixedSize
        {
            get { return ((IList)_dataSource).IsFixedSize; }
        }

        void ICollection.CopyTo(Array array, int index)
        {
            ((ICollection)_dataSource).CopyTo(array, index);
        }

        int ICollection.Count
        {
            get { return ((ICollection)_dataSource).Count; }
        }

        object ICollection.SyncRoot
        {
            get { return ((ICollection)_dataSource).SyncRoot; }
        }

        bool ICollection.IsSynchronized
        {
            get { return ((ICollection)_dataSource).IsSynchronized; }
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return ((IEnumerable)_dataSource).GetEnumerator();
        }

        string ITypedList.GetListName(PropertyDescriptor[] listAccessors)
        {
            return ((ITypedList)_dataSource).GetListName(listAccessors);
        }

        PropertyDescriptorCollection ITypedList.GetItemProperties(PropertyDescriptor[] listAccessors)
        {
            return ((ITypedList)_dataSource).GetItemProperties(listAccessors);
        }

        #endregion

        Form ITask.View
        {
            get { throw new NotImplementedException(); }
        }

        Activities ITask.Activity
        {
            get { throw new NotImplementedException(); }
        }

        string ITask.Title
        {
            get { throw new NotImplementedException(); }
        }

        ColumnCollection ITask.Columns
        {
            get { return Columns; }
        }

        EntityCollection ITask.Entities
        {
            get { throw new NotImplementedException(); }
        }



        bool ITask.InTransaction
        {
            get { throw new NotImplementedException(); }
        }

        LockingStrategy ITask.RowLocking
        {
            get { throw new NotImplementedException(); }
        }

        public Command CurrentHandledCommand
        {
            get { return null; }
        }

        public string CurrentHandledKey
        {
            get { return null; }
        }

        public ControlBase CurrentHandledControl
        {
            get { return null; }
        }
    }
}
