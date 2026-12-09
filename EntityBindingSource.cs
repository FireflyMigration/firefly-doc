using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;

namespace Firefly.Box.Data.UnderConstruction
{
    public class EntityBindingSource : ITypedList, IBindingList, IComponent
    {
        Entity _from;
        [Browsable(false)]
        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Entity From
        {
            get { return _from; }
            set { _from = value; }
        }


        Sort _orderBy = new Sort();
        [Browsable(false)]
        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Sort OrderBy
        {
            get { return _orderBy; }
            set { _orderBy = value; }
        }

        FilterCollection _where = new FilterCollection();
        [Browsable(false)]
        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FilterCollection Where
        {
            get { return _where; }
        }

        ColumnCollection _columns = new ColumnCollection();
        [Browsable(false)]
        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ColumnCollection Columns
        {
            get { return _columns; }
        }
        public class ColumnCollection
        {

            internal PropertyDescriptorCollection _propertyDescriptor =
            new PropertyDescriptorCollection(new PropertyDescriptor[0]);

            public void Add(DateColumn t)
            {
                _propertyDescriptor.Add(new myPropertyDescriptor<DateTime>(
                                            t.Name, t.Caption, x =>
                                            {
                                                var z = x.Get(t);
                                                if (z == Date.Empty)
                                                    z = new Date(1, 1, 1);
                                                if (z == null)
                                                    return default(DateTime);
                                                return z.ToDateTime();
                                            }, (x, v) => x.Set(t, Date.FromDateTime(v))));
            }
            public void Add(BoolColumn t)
            {
                _propertyDescriptor.Add(new myPropertyDescriptor<bool>(
                                            t.Name, t.Caption, x => x.Get(t), (x, v) => x.Set(t, (Bool)v)));
            }
            public void Add(TextColumn t)
            {
                _propertyDescriptor.Add(new myPropertyDescriptor<string>(
                                            t.Name, t.Caption, x =>
                                            {
                                                var z = x.Get(t);
                                                if (z != null)
                                                    return z.TrimEnd();
                                                return t.NullDisplayText;
                                            }, (x, v) => x.Set(t, (Text)v)));
            }

            public void Add(NumberColumn id)
            {
                if (id.FormatInfo.DecimalDigits == 0&&id.FormatInfo.WholeDigits<9)
                    _propertyDescriptor.Add(new myPropertyDescriptor<int>(id.Name, id.Caption,
                                                                      x => x.Get(id), (x, v) => x.Set(id, (Number)v)));
                else
                    _propertyDescriptor.Add(new myPropertyDescriptor<decimal>(id.Name, id.Caption,
                                                                      x => x.Get(id), (x, v) => x.Set(id, (Number)v)));
            }

            public void Add<T>(string name, Func<BindingSourceRow, T> get)
            {
                _propertyDescriptor.Add(new myPropertyDescriptor<T>(name, name, get));
            }
        }

        public event Action<BindingSourceRow> EnterRow, LeaveRow, SavingRow;
        Iterator _i;
        Entity[] _entities;
        public void Load()
        {
            if (_from == null)
                throw new InvalidOperationException("From property is empty");
            var e = new List<Entity>();
            e.Add(_from);
            _relationCollection.AddEntityTo(e);
            _entities = e.ToArray();
            _i = new Iterator(_from);
            foreach (var row in _i.Select(Where, OrderBy))
            {
                var r = new BindingSourceRow(this, row, false);
                _relationCollection.AddRelationRowsTo(r, _entities);

                _list.Add(r);
            }
        }

        RelationCollection _relationCollection = new RelationCollection();
        [Browsable(false)]
        [System.ComponentModel.DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public RelationCollection Relations
        {
            get
            {
                return _relationCollection;
            }
        }
        public class RelationCollection
        {
            List<Relation> _relations = new List<Relation>();
            public void Add(Entity from, RelationType type, FilterBase filter)
            {
                _relations.Add(new Relation(from, type, filter));
            }
            class Relation
            {
                Entity _from;
                RelationType _type;
                FilterBase _where;

                public Relation(Entity @from, RelationType type, FilterBase @where)
                {
                    _from = from;
                    _type = type;
                    _where = where;
                }


                public void AddEntityTo(List<Entity> entities)
                {
                    entities.Add(_from);
                }

                public void AddRelatedRowTo(BindingSourceRow row, Entity[] e)
                {

                    row.AddRelationRow(_from, (columnThatWasUsed, provideRow) =>
                                                  {
                                                      var i = new Iterator(_from);
                                                      i._getIFilter = x => new myIFilter(FilterBase.GetIFilter(x, false,e), row,columnThatWasUsed);
                                                      if (_type != RelationType.Insert)
                                                          foreach (var r in i.Select(_where))
                                                          {
                                                              provideRow( r, true);
                                                              return;
                                                          }
                                                      var nr = i.CreateRow();
                                                      provideRow(nr, _type != RelationType.Find);
                                                  });
                    


                }
                class myIFilter : IFilter
                {
                    IFilter _source;
                    BindingSourceRow _row;

                    Action<ColumnBase> _columnWasUsed;
                    public myIFilter(IFilter source, BindingSourceRow row,Action<ColumnBase> columnWasUsed)
                    {
                        _source = source;
                        _row = row;
                        _columnWasUsed = columnWasUsed;
                    }

                    public void AddTo(IFilterBuilder builder)
                    {
                        _source.AddTo(new myBuilder(builder, this));
                    }
                    class myBuilder : IFilterBuilder
                    {
                        IFilterBuilder _filter;
                        myIFilter _row;

                        public myBuilder(IFilterBuilder filter, myIFilter row)
                        {
                            _filter = filter;
                            _row = row;
                        }

                        IFilterItem Transate(IFilterItem item)
                        {
                            var x = new myFilterItemSaver(_row, item);
                            item.SaveTo(x);
                            return x._item;

                        }
                        class myFilterItemSaver : IFilterItemSaver
                        {
                            myIFilter _row;

                            public IFilterItem _item;

                            public myFilterItemSaver(myIFilter row, IFilterItem item)
                            {
                                _row = row;
                                _item = item;
                            }

                            public void SaveInt(int value)
                            {
                            }

                            public void SaveDecimal(decimal value, byte precision, byte scale)
                            {
                            }

                            public void SaveString(string value, int length, bool fixedWidth)
                            {
                            }

                            public void SaveAnsiString(string value, int length, bool fixedWidth)
                            {
                            }

                            public void SaveNull()
                            {
                            }

                            public void SaveDateTime(DateTime value)
                            {
                            }

                            public void SaveTimeSpan(TimeSpan value)
                            {
                                
                            }

                            public void SaveBoolean(bool value)
                            {
                            }

                            public void SaveByteArray(byte[] value)
                            {
                            }

                            public void SaveColumn(ColumnBase column)
                            {
                                _row._columnWasUsed(column);
                                _item = new myBridge(_row._row.GetIvalue(column));
                            }

                            public void SaveEmptyDateTime()
                            {
                                
                            }

                            class myBridge : IFilterItem
                            {
                                IValue _value;

                                public myBridge(IValue value)
                                {
                                    _value = value;
                                }

                                public void SaveTo(IFilterItemSaver saver)
                                {
                                    _value.SaveTo(saver);
                                }
                                public bool IsAColumn()
                                {
                                    return false;
                                }
                            }
                        }

                        public void AddBetween(ColumnBase column, IFilterItem from, IFilterItem to)
                        {
                            _filter.AddBetween(column, Transate(from), Transate(to));
                        }

                        public void AddEqualTo(ColumnBase column, IFilterItem item)
                        {
                            _filter.AddEqualTo(column, Transate(item));
                        }

                        public void AddDifferentFrom(ColumnBase column, IFilterItem item)
                        {
                            _filter.AddEqualTo(column, Transate(item));
                        }

                        public void AddStartsWith(ColumnBase column, IFilterItem item)
                        {
                            _filter.AddStartsWith(column, Transate(item));
                        }

                        public void AddGreaterOrEqualTo(ColumnBase column, IFilterItem item)
                        {
                            _filter.AddGreaterOrEqualTo(column, Transate(item));
                        }

                        public void AddLessOrEqualTo(ColumnBase column, IFilterItem item)
                        {
                            _filter.AddLessOrEqualTo(column, Transate(item));
                        }

                        public void AddLessThan(ColumnBase column, IFilterItem item)
                        {
                            _filter.AddLessThan(column, Transate(item));
                        }

                        public void AddGreaterThan(ColumnBase column, IFilterItem item)
                        {
                            _filter.AddGreaterThan(column, Transate(item));
                        }

                        public void AddWhere(string filterText, params IFilterItem[] formatItems)
                        {
                            var l = new List<IFilterItem>();
                            foreach (var item in formatItems)
                            {
                                l.Add(Transate(item));
                            }
                            _filter.AddWhere(filterText, l.ToArray());
                        }

                        public void AddOr(IFilter a, IFilter b)
                        {
                            var ax = new myIFilter(a, _row._row,_row._columnWasUsed);
                            var bx = new myIFilter(b, _row._row, _row._columnWasUsed);
                            _filter.AddOr(ax, bx);
                        }

                        public void AddTrueCondition()
                        {
                            _filter.AddTrueCondition();
                        }

                        public void AddLessOrEqualWithWildcard(TextColumn column, Text value, IFilterItem filterItem)
                        {
                            _filter.AddLessOrEqualWithWildcard(column, value, filterItem);
                        }
                    }
                }
            }


            public void AddRelationRowsTo(BindingSourceRow row, Entity[] e)
            {
                foreach (var r in _relations)
                {
                    r.AddRelatedRowTo(row, e);
                }
            }

            public void AddEntityTo(List<Entity> entities)
            {
                foreach (var r in _relations)
                {
                    r.AddEntityTo(entities);
                }
            }
        }



        public class BindingSourceRow : IEditableObject
        {
            Dictionary<Firefly.Box.Data.Entity, Row> _rows = new Dictionary<Firefly.Box.Data.Entity, Row>();
            List<Row> _rowsForUpdate = new List<Row>();
            bool _isNewRow;
            EntityBindingSource _parent;
            public BindingSourceRow(EntityBindingSource parent, Row row, bool newRow)
            {
                _isNewRow = newRow;
                _parent = parent;

                _rowsForUpdate.Add(row);
                _rows.Add(parent._from, row);
            }
            bool _inEdit = false;
            public void BeginEdit()
            {
                Trigger(_parent.EnterRow);
                _inEdit = true;
            }

            void Trigger(Action<BindingSourceRow> action)
            {
                if (action != null)
                    action(this);
            }

            public void EndEdit()
            {
                if (!_inEdit)
                    return;
                _inEdit = false;


                Trigger(_parent.LeaveRow);
                if (RowChanged)
                {
                    try
                    {
                        Trigger(_parent.SavingRow);
                        foreach (var row in _rowsForUpdate)
                        {
                            row.UpdateDatabase();
                        }
                    }
                    catch
                    {
                        if (_isNewRow)
                        {
                            _parent.Remove(this);
                        }
                        else
                        {
                            CancelEdit();
                            _parent.Refresh(this);
                        }
                        throw;
                    }
                }
                _isNewRow = false;
                
            }
            public bool RowChanged
            {
                get
                {
                    foreach (var row in _rowsForUpdate)
                    {
                        if (row.WasChanged)
                            return true;
                    }
                    return false;
                }
            }

            public void CancelEdit()
            {
                if (_isNewRow)
                    _parent._list.Remove(this);
                else
                {
                    foreach (var row in _rows)
                    {
                        row.Value.CancelChanges();
                    }
                    foreach (var relation in _relations)
                    {
                        relation.ReloadRelation();
                    }
                    _parent.Refresh(this);
                }
            }
            public T Get<T>(TypedColumnBase<T> column)
            {
                return _rows[column.Entity].Get(column);
            }
            public void Set<T>(TypedColumnBase<T> column, T value)
            {
                _rows[column.Entity].Set(column, value);
                ColumnWasChanged(column);
                _parent.Refresh(this);
            }

            void ColumnWasChanged(ColumnBase column)
            {
                foreach (var relation in _relations)
                {
                    relation.ColumnWasChanged(column);
                }
            }

            class RelationInRow
            {
                Firefly.Box.Data.Entity _entity;
                Action<Action<ColumnBase>, Action<Row, bool>> _provideRow;
                BindingSourceRow _row;
                public RelationInRow(Entity entity, Action<Action<ColumnBase>, Action<Row, bool>> provideRow,BindingSourceRow row)
                {
                    _row = row;
                    _entity = entity;
                    _provideRow = provideRow;
                }

                HashSet<ColumnBase> _usedColumns = new HashSet<ColumnBase>();

                public void Load()
                {
                    _provideRow(column => { _usedColumns.Add(column); }, (row, shouldUpdate) =>
                    {
                        _row._rows.Add(_entity, row);
                        if (shouldUpdate)
                            _row._rowsForUpdate.Add(row);
                    });
                }

                public void ColumnWasChanged(ColumnBase column)
                {
                    if (_usedColumns.Contains(column))
                    {
                        ReloadRelation();
                        foreach (var col in _entity.Columns)
                        {
                            _row.ColumnWasChanged(col);
                        }
                    }
                }

                public void ReloadRelation()
                {
                    var r = _row._rows[_entity];
                    if (_row._rowsForUpdate.Contains(r))
                        _row._rowsForUpdate.Remove(r);
                    _row._rows.Remove(_entity);
                    _usedColumns.Clear();
                    Load();
                }
            }

            List<RelationInRow> _relations = new List<RelationInRow>();
            public void AddRelationRow(Firefly.Box.Data.Entity entity,Action<Action<ColumnBase>,Action<Row,bool>> provideRow)
            {
                var r = new RelationInRow(entity, provideRow,this);
                _relations.Add(r);
                r.Load();

                
                
            }

            public IValue GetIvalue(ColumnBase column)
            {
                return (_rows[column.Entity]).GetValue(column);
            }

            public void Delete()
            {
                if (!_isNewRow)
                    _rows[_parent._from].Delete();
            }
        }

        void Refresh(BindingSourceRow row)
        {
            if (ListChanged == null)
                return;
            foreach (PropertyDescriptor descriptor in Columns._propertyDescriptor)
            {
                ListChanged(this, new ListChangedEventArgs(ListChangedType.ItemChanged, IndexOf(row),descriptor));    
            }
            
        }

        List<BindingSourceRow> _list = new List<BindingSourceRow>();



        public string GetListName(PropertyDescriptor[] listAccessors)
        {
            return _from.Caption;
        }



        public PropertyDescriptorCollection GetItemProperties(PropertyDescriptor[] listAccessors)
        {
            return _columns._propertyDescriptor;
        }
        public void AddAllColumns()
        {
            foreach (var column in _from.Columns)
            {
                {
                    var c = column as NumberColumn;
                    if (c != null)
                    {
                        Columns.Add(c);
                    }
                }
                {
                    var c = column as TextColumn;
                    if (c != null)
                    {
                        Columns.Add(c);
                    }
                }
                {
                    var c = column as BoolColumn;
                    if (c != null)
                    {
                        Columns.Add(c);
                    }
                }
                {
                    var c = column as DateColumn;
                    if (c != null)
                    {
                        Columns.Add(c);
                    }
                }
            }
        }

        class myPropertyDescriptor<T> : PropertyDescriptor
        {
            Func<BindingSourceRow, T> _get;
            Action<BindingSourceRow, T> _set;
            string _displayName;
            public myPropertyDescriptor(string name, string displayName, Func<BindingSourceRow, T> get,
            Action<BindingSourceRow, T> set)
                : this(name, displayName, get)
            {
                _set = set;
            }
            public myPropertyDescriptor(string name, string displayName, Func<BindingSourceRow, T> get)
                : base(name, new Attribute[0])
            {
                _get = get;

                _displayName = displayName;
            }

            public override string DisplayName
            {
                get
                {
                    return _displayName;
                }
            }

            public override bool CanResetValue(object component)
            {
                return false;
            }

            public override object GetValue(object component)
            {
                return _get(((BindingSourceRow)component));
            }

            public override void ResetValue(object component)
            {

            }

            public override void SetValue(object component, object value)
            {
                _set(((BindingSourceRow)component), (T)value);

            }

            public override bool ShouldSerializeValue(object component)
            {
                return false;
            }

            public override Type ComponentType
            {
                get { return typeof(BindingSourceRow); }
            }

            public override bool IsReadOnly
            {
                get { return _set == null; }
            }

            public override Type PropertyType
            {
                get { return typeof(T); }
            }
        }


        public IEnumerator GetEnumerator()
        {
            return _list.GetEnumerator();
        }

        void ICollection.CopyTo(Array array, int index)
        {
            throw new NotImplementedException();
        }

        public int Count
        {
            get { return _list.Count; }
        }

        object ICollection.SyncRoot
        {
            get { return ((ICollection)_list).SyncRoot; }
        }

        bool ICollection.IsSynchronized
        {
            get { return ((ICollection)_list).IsSynchronized; }
        }

        public int Add(object value)
        {
            throw new NotImplementedException();
        }
        public object AddNew()
        {
            var r = new BindingSourceRow(this, _i.CreateRow(), true);
            _relationCollection.AddRelationRowsTo(r, _entities);
            _list.Add(r);
            return r;
        }
        public bool Contains(object value)
        {
            return _list.Contains((BindingSourceRow)value);
        }

        void IList.Clear()
        {
            throw new NotImplementedException();
        }

        public int IndexOf(object value)
        {
            return _list.IndexOf((BindingSourceRow)value);
        }

        public void Insert(int index, object value)
        {
            throw new NotImplementedException();
        }

        public void Remove(object value)
        {
            RemoveAt(_list.IndexOf((BindingSourceRow)value));
        }

        public void RemoveAt(int index)
        {
            var x = _list[index];
            x.Delete();
            _list.RemoveAt(index);
            TriggerListChanged(new ListChangedEventArgs(ListChangedType.ItemDeleted, index));
        }

        void TriggerListChanged(ListChangedEventArgs args)
        {
            if (ListChanged != null)
                ListChanged(this, args);
        }

        public BindingSourceRow this[int index]
        {
            get
            {
                return _list[index];
            }
            set { _list[index] = value; }
        }
        object IList.this[int index]
        {
            get { return _list[index]; }
            set { _list[index] = (BindingSourceRow)value; }
        }

        bool IList.IsReadOnly
        {
            get { throw new NotImplementedException(); }
        }

        bool IList.IsFixedSize
        {
            get { throw new NotImplementedException(); }
        }



        void IBindingList.AddIndex(PropertyDescriptor property)
        {
            throw new NotImplementedException();
        }

        void IBindingList.ApplySort(PropertyDescriptor property, ListSortDirection direction)
        {
            throw new NotImplementedException();
        }

        int IBindingList.Find(PropertyDescriptor property, object key)
        {
            throw new NotImplementedException();
        }

        void IBindingList.RemoveIndex(PropertyDescriptor property)
        {
            throw new NotImplementedException();
        }

        void IBindingList.RemoveSort()
        {
            throw new NotImplementedException();
        }

        bool IBindingList.AllowNew
        {
            get { return AllowInsert; }
        }
        [DefaultValue(false)]
        public bool AllowInsert { get; set; }

        bool IBindingList.AllowEdit
        {
            get { return AllowUpdate; }
        }
        [DefaultValue(false)]
        public bool AllowUpdate { get; set; }

        bool IBindingList.AllowRemove
        {
            get { return AllowDelete; }
        }
        [DefaultValue(false)]
        public bool AllowDelete { get; set; }

        bool IBindingList.SupportsChangeNotification
        {
            get { return true; }
        }

        bool IBindingList.SupportsSearching
        {
            get { return false; }
        }

        bool IBindingList.SupportsSorting
        {
            get { return false; }
        }

        bool IBindingList.IsSorted
        {
            get { return false; }
        }

        PropertyDescriptor IBindingList.SortProperty
        {
            get { throw new NotImplementedException(); }
        }

        ListSortDirection IBindingList.SortDirection
        {
            get { throw new NotImplementedException(); }
        }


        public event ListChangedEventHandler ListChanged;



        void IDisposable.Dispose()
        {

        }

        public ISite Site { get; set; }

        public event EventHandler Disposed;
    }
}
