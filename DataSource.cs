using System;
using System.ComponentModel;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.UnderConstruction
{
    /// <summary>
    /// Used to combine FireflyBox dataAccess and business logic capabilities with regular .Net data binding.
    /// </summary>
    class DataSource : System.ComponentModel.IBindingListView, ITypedList
    {
        RecomputeManager _recomputeManager;
        DataAndUserFlow _dataAndUserFlow;

        internal delegate void CollectMoreDataMembers(AddDataMemberDelegate collector);
        internal delegate void AddDataMemberDelegate(string name, ColumnBase column);

        CollectMoreDataMembers _collectMoreDataMembers;
        public DataSource()
            : this(delegate { })
        {
        }

        internal DataSource(CollectMoreDataMembers collectMoreDataMembers) :
            this(collectMoreDataMembers, new RecomputeManager())
        {
        }

        internal DataSource(CollectMoreDataMembers collectMoreDataMembers, RecomputeManager recomputeManager)
        {
            _recomputeManager = recomputeManager;

            _dataAndUserFlow = new DataAndUserFlow(_recomputeManager, new DummyMonitorClient(), delegate { }, source => source, delegate { }, null);
            _collectMoreDataMembers = collectMoreDataMembers;
        }

        class myColumnChangeObserver : ColumnChangeObserver
        {
            DataSource _parent;
            ColumnBase _Column;

            public myColumnChangeObserver(DataSource parent, ColumnBase column)
            {
                _parent = parent;
                _Column = column;
            }

            public void ValueWasSet(bool supressRowChange, ValueChangedHandler valueChanged, ValueChangedHandler valueHasChangedForRecomputeUse, bool becauseOfBindValue)
            {
                if (_parent._currentItem != null)
                    _parent._currentItem.UpdateCache(_Column);
                if (_parent._listChanged != null)
                    _parent._listChanged(_parent,
                                         new ListChangedEventArgs(ListChangedType.ItemChanged,
                                                                  _parent._list.IndexOf(_parent._currentItem),
                                                                  ((ITypedList)_parent).GetItemProperties(null)[
                                                                      _Column.Caption]));
            }


        }

        System.Collections.Generic.List<ListItem> _list = new System.Collections.Generic.List<ListItem>();
        void Populate(QueryResult queryResult)
        {
            _list = new System.Collections.Generic.List<ListItem>();
            using (queryResult)
            {
                while (queryResult.MoveNext())
                    _list.Add(new ListItem(this, queryResult.Current));
            }
        }

        public FilterCollection Where { get { return _dataAndUserFlow.Filter; } }

        public event Action EnterRow, LeaveRow;

        CreateTemporaryNewRowDelegate _createNewRow = delegate { return null; };

        class myConsumer : QueryConsumer
        {
            DataSource _parent;

            public myConsumer(DataSource parent)
            {
                _parent = parent;
            }

            public void UserResultProvider(QueryResultProvider provider)
            {
                _parent._createNewRow = provider.CreateTemporaryNewRow;
                _parent.Populate(provider.AllRows(false));
            }

            public void UseQueryResult(ResetableQueryResult result, SubQueryResultProvider subQueryResultProvider)
            {
                _parent._createNewRow = subQueryResultProvider.CreateTemporaryNewRow;
                _parent.Populate(new ResettableQueryResultToQueryResult(result));
            }
        }

        public Entity From
        {
            set
            {

                _dataAndUserFlow.SetFrom(value);
            }
        }

        Activities _activity = Box.Activities.Update;
        public Activities Activity
        {
            get { return _activity; }
            set { _activity = value; }
        }



        System.Collections.Generic.Dictionary<ColumnBase, string> _registeredDataMembers =
            new System.Collections.Generic.Dictionary<ColumnBase, string>();

        /// <summary>
        /// Used to manually add another data member to the dataview exposed to the bindingSource
        /// </summary>
        /// <param name="name">The name that will represent the data member</param>
        /// <param name="column">The bound column</param>
        public void AddDataMember(string name, ColumnBase column)
        {
            _registeredDataMembers.Add(column, name);
        }

        public void AddAllColumns()
        {
            _dataAndUserFlow.SelectAll();
        }

        public ColumnCollection Columns { get { return _dataAndUserFlow.Columns; } }


        #region IBindingListView Members

        void System.ComponentModel.IBindingListView.ApplySort(System.ComponentModel.ListSortDescriptionCollection sorts)
        {
            throw new Exception("The method or operation is not implemented. 1");
        }

        string System.ComponentModel.IBindingListView.Filter
        {
            get
            {
                throw new Exception("The method or operation is not implemented. 2");
            }
            set
            {
                throw new Exception("The method or operation is not implemented. 3");
            }
        }

        void System.ComponentModel.IBindingListView.RemoveFilter()
        {
            throw new Exception("The method or operation is not implemented. 4");
        }

        System.ComponentModel.ListSortDescriptionCollection System.ComponentModel.IBindingListView.SortDescriptions
        {
            get { throw new Exception("The method or operation is not implemented. 5"); }
        }

        bool System.ComponentModel.IBindingListView.SupportsAdvancedSorting
        {
            get { return false; }
        }

        bool System.ComponentModel.IBindingListView.SupportsFiltering
        {
            get { return false; }
        }

        #endregion

        #region IBindingList Members

        void System.ComponentModel.IBindingList.AddIndex(System.ComponentModel.PropertyDescriptor property)
        {
            throw new Exception("The method or operation is not implemented. 6");
        }

        object System.ComponentModel.IBindingList.AddNew()
        {
            ListItem newItem = new ListItem(this, _createNewRow());
            _list.Add(newItem);
            return newItem;
        }

        bool System.ComponentModel.IBindingList.AllowEdit
        {
            get { return _activity != Activities.Browse; }
        }

        bool System.ComponentModel.IBindingList.AllowNew
        {
            get { return _activity != Activities.Browse; }
        }

        bool System.ComponentModel.IBindingList.AllowRemove
        {
            get { return _activity != Activities.Browse; }
        }

        void System.ComponentModel.IBindingList.ApplySort(System.ComponentModel.PropertyDescriptor property, System.ComponentModel.ListSortDirection direction)
        {
            throw new Exception("The method or operation is not implemented. 8");
        }

        int System.ComponentModel.IBindingList.Find(System.ComponentModel.PropertyDescriptor property, object key)
        {
            throw new Exception("The method or operation is not implemented. 9");
        }

        bool System.ComponentModel.IBindingList.IsSorted
        {
            get { return false; }
        }

        event System.ComponentModel.ListChangedEventHandler _listChanged;
        event System.ComponentModel.ListChangedEventHandler System.ComponentModel.IBindingList.ListChanged
        {
            add { _listChanged += value; }
            remove { _listChanged -= value; }
        }

        void System.ComponentModel.IBindingList.RemoveIndex(System.ComponentModel.PropertyDescriptor property)
        {
            throw new Exception("The method or operation is not implemented.10");
        }

        void System.ComponentModel.IBindingList.RemoveSort()
        {
            throw new Exception("The method or operation is not implemented.11");
        }

        System.ComponentModel.ListSortDirection System.ComponentModel.IBindingList.SortDirection
        {
            get { throw new Exception("The method or operation is not implemented.12"); }
        }

        System.ComponentModel.PropertyDescriptor System.ComponentModel.IBindingList.SortProperty
        {
            get { throw new Exception("The method or operation is not implemented.13"); }
        }

        bool System.ComponentModel.IBindingList.SupportsChangeNotification
        {
            get { return true; }
        }

        bool System.ComponentModel.IBindingList.SupportsSearching
        {
            get { return false; }
        }

        bool System.ComponentModel.IBindingList.SupportsSorting
        {
            get { return false; }
        }

        #endregion

        #region IList Members

        int System.Collections.IList.Add(object value)
        {
            throw new Exception("The method or operation is not implemented.14");
        }

        void System.Collections.IList.Clear()
        {
            throw new Exception("The method or operation is not implemented.15");
        }

        bool System.Collections.IList.Contains(object value)
        {
            throw new Exception("The method or operation is not implemented.16");
        }

        int System.Collections.IList.IndexOf(object value)
        {
            throw new Exception("The method or operation is not implemented.17");
        }

        void System.Collections.IList.Insert(int index, object value)
        {
            throw new Exception("The method or operation is not implemented.18");
        }

        bool System.Collections.IList.IsFixedSize
        {
            get { throw new Exception("The method or operation is not implemented.19"); }
        }

        bool System.Collections.IList.IsReadOnly
        {
            get { throw new Exception("The method or operation is not implemented.20"); }
        }

        void System.Collections.IList.Remove(object value)
        {
            throw new Exception("The method or operation is not implemented.21");
        }

        void System.Collections.IList.RemoveAt(int index)
        {
            throw new Exception("The method or operation is not implemented.22");
        }

        object System.Collections.IList.this[int index]
        {
            get
            {
                return _list[index];
            }
            set
            {
            }
        }

        ListItem _currentItem;
        class ListItem : IEditableObject
        {
            DataSource _parent;
            DataProviderRow _row;

            System.Collections.Generic.Dictionary<ColumnBase, object> _cachedValues =
                new System.Collections.Generic.Dictionary<ColumnBase, object>();

            public ListItem(DataSource parent, DataProviderRow row)
            {
                _parent = parent;
                _row = row;
            }

            public void SetAsCurrent()
            {
                if (_parent._currentItem != this)
                {
                    _parent._currentItem = this;
                    _cachedValues.Clear();
                    _parent._recomputeManager.Init(_row, true,
                        initializer =>
                            {
                                initializer.Compute(false);
                            });
                    _parent._recomputeManager.SetOriginalValues(false);
                }
            }

            public void BeginEdit()
            {
                SetAsCurrent();
                if (_parent.EnterRow != null)
                    _parent.EnterRow();
            }

            public void EndEdit()
            {
                SetAsCurrent();
                if (_parent.LeaveRow != null)
                    _parent.LeaveRow();
                _row.UpdateDatabaseAcordingToValues();
                _parent._dataAndUserFlow.UpdateLookupedTablesToTheDatabase(_parent._activity == Activities.Delete);

            }

            public void CancelEdit()
            {

                _parent._recomputeManager.UndoChangesInCurrentRow();
            }

            public object GetValueFor(ColumnBase column)
            {
                object value;
                if (_cachedValues.TryGetValue(column, out value))
                    return value;
                SetAsCurrent();
                if (_cachedValues.TryGetValue(column, out value))
                    return value;
                value = column.ConvertValue(column.GetBasicType());
                _cachedValues.Add(column, value);
                return value;
            }

            public void UpdateCache(ColumnBase column)
            {
                if (_cachedValues.ContainsKey(column))
                    _cachedValues.Remove(column);
                GetValueFor(column);
            }
        }

        #endregion

        #region ICollection Members

        void System.Collections.ICollection.CopyTo(Array array, int index)
        {
            throw new Exception("The method or operation is not implemented.23");
        }

        int System.Collections.ICollection.Count
        {
            get { return _list.Count; }
        }

        bool System.Collections.ICollection.IsSynchronized
        {
            get { return ((System.Collections.ICollection)_list).IsSynchronized; }
        }

        object System.Collections.ICollection.SyncRoot
        {
            get { return ((System.Collections.ICollection)_list).SyncRoot; }
        }

        #endregion

        #region IEnumerable Members

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
        {
            throw new Exception("The method or operation is not implemented.26");
        }

        #endregion

        #region ITypedList Members

        PropertyDescriptorCollection ITypedList.GetItemProperties(PropertyDescriptor[] listAccessors)
        {
            _collectMoreDataMembers(AddDataMember);
            _collectMoreDataMembers = delegate { };
            System.Collections.Generic.List<PropertyDescriptor> _properties =
                new System.Collections.Generic.List<PropertyDescriptor>();
            foreach (ColumnBase column in _dataAndUserFlow.Columns)
            {
                string caption;
                if (!_registeredDataMembers.TryGetValue(column, out caption))
                    caption = column.Caption;
                _properties.Add(new myPropertyDescriptor(column, caption));
            }
            return new PropertyDescriptorCollection(_properties.ToArray());
        }

        int i = 0;
        public RelationCollection Relations
        {
            get { return _dataAndUserFlow.Relations; }
        }

        internal string GetNameOf(ColumnBase prop)
        {
            string result;
            if (_registeredDataMembers.TryGetValue(prop, out result))
            {
                return result;
            }
            result = "prop" + i++;
            AddDataMember(result, prop);
            return result;
        }

        class myPropertyDescriptor : PropertyDescriptor
        {

            ColumnBase _Column;

            public myPropertyDescriptor(ColumnBase column, string name) : base(name, new Attribute[] { })
            {

                _Column = column;
            }

            public override bool CanResetValue(object component)
            {
                return true;
            }

            public override object GetValue(object component)
            {
                return ((ListItem)component).GetValueFor(_Column);
            }

            public override void ResetValue(object component)
            {
            }

            public override void SetValue(object component, object value)
            {
                ((ListItem)component).SetAsCurrent();
                _Column.UserChangedValueTo(value);
            }

            public override bool ShouldSerializeValue(object component)
            {
                return false;
            }

            public override Type ComponentType
            {
                get { return typeof(ListItem); }
            }

            public override bool IsReadOnly
            {
                get { return false; }
            }

            public override Type PropertyType
            {
                get { return _Column.GetBasicType(); }
            }

            public override string DisplayName
            {
                get
                {
                    return _Column.Caption;
                }
            }
        }

        string ITypedList.GetListName(PropertyDescriptor[] listAccessors)
        {
            return "Items";
        }

        #endregion


        /// <summary>
        /// Loads all the rows according to the <see cref="Where"/>
        /// </summary>
        public void FetchData()
        {
            _dataAndUserFlow.AddMandatoryColumns(dummyTaskFlowRunner.Instance, delegate { }, delegate { }, x => x());
            _dataAndUserFlow.ProviderQueryConsumerHandler(true, delegate (Action<QueryConsumer> obj)
                                                               {
                                                                   obj(new myConsumer(this));
                                                               }, () => { }, false);
            foreach (ColumnBase column in _dataAndUserFlow.Columns)
            {
                column.SetChangeObserver(new myColumnChangeObserver(this, column));
            }
            if (_listChanged != null)
                _listChanged(this, new ListChangedEventArgs(ListChangedType.Reset, -1));
        }
    }
}
