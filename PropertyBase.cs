using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.Advanced
{
    /// <summary>
    /// Represents settings that apply to the <see cref="ColumnBase.Expand"/>'s event on a <see cref="ColumnBase"/>
    /// </summary>
    [DebuggerDisplay("Enabled = {Enabled}, AfterExpandGoToNextControl = {AfterExpandGoToNextControl}")]
    internal class ExpandSettings
    {
        Func<bool> _enabled = Bool.Yes;
        bool _afterExpandGoToNextControl = false;
        internal ExpandSettings()
        {
        }

        [Obfuscation]
        internal bool Enabled
        {
            get { return _enabled(); }
        }
        /// <summary>
        /// When evaluates to true, the <see cref="ColumnBase.Expand"/> is enabled
        /// </summary>
        public void BindEnabled(Func<bool> condition)
        {
            _enabled = condition;
        }

        /// <summary>
        /// When set to true, after the <see cref="ColumnBase.Expand"/> completes, the <see cref="UIController"/> will automatically perform <see cref="Command.GoToNextControl"/>
        /// </summary>
        [Obfuscation]
        public bool AfterExpandGoToNextControl
        {
            get { return _afterExpandGoToNextControl; }
            set { _afterExpandGoToNextControl = value; }
        }

        internal bool CanYouExpand()
        {
            return _enabled();
        }

        internal void MoveToNextColumn(Action command)
        {
            if (_afterExpandGoToNextControl)
                command();
        }
    }
}

namespace Firefly.Box.Data.Advanced
{
    /// <summary>
    /// The Base class of all columns. 
    /// </summary>
    /// <remarks>
    /// Represents the basic storage of data, and it's interaction with <see cref="UIController"/>, <see cref="BusinessProcess"/> and the database.
    /// </remarks>
    [UI.Advanced.IsData]
    public abstract class ColumnBase : WizardOfOz.Witch.Engine.StateSaver, WhereMeaningfullItem, IFilterItem,IFormattable
    {
        string _caption;
        internal int _internalIndexInRow = -1;

        internal ColumnBase(string name)
        {
            _name = name;
            _caption = _name;
        }

        protected ColumnBase(string name, string caption)
            : this(name)
        {
            if (caption != null)
                Caption = caption;
        }


        internal bool _wasSet = false;
        public bool WasSet { get { return _wasSet; } }
        public abstract string ToString(string format);

        internal void SetChangeObserver(ColumnChangeObserver observer)
        {
            _changeObservers = observer;
        }

        internal delegate void ValueHasChangedForRecomputeUseDelegate(bool isCompute, ContextUser contextUser);
        internal event ValueHasChangedForRecomputeUseDelegate ValueHasChangedForRecomputeUse;


        public string Caption { get { return _caption; } set { _caption = value; } }
        string _displayName;
        public string DisplayName { get { return _displayName ?? Caption; }set { _displayName = value; } }

        internal string _nullDisplayText = null;
        /// <summary>
        /// Gets or sets the text that will be displayed if this column's <see cref="Value"/> is null.
        /// </summary>
        public string NullDisplayText
        {
            set { _nullDisplayText = value; }
            get { return _nullDisplayText; }
        }

        ColumnChangeObserver _changeObservers = new dummyColumnChangeObserver();

        class dummyColumnChangeObserver : ColumnChangeObserver
        {
            public void ValueWasSet(bool supressRowChange, ValueChangedHandler valueChanged, ValueChangedHandler valueHasChangedForRecomputeUse, bool becauseOfBindValue)
            {
                if (valueChanged.HasAny)
                    valueChanged.ExecuteValueChangedEvent(DummyContextInstance.Instance);
            }
        }


        internal void _NotifyChangeToUserControls()
        {
            if (_boundControls != null)
                _taskFlowRunner.RefreshControl(() => _boundControls.DoColumnChange());

        }

        internal abstract void UserChangedValueTo(object newValue);

        void WizardOfOz.Witch.Engine.StateSaver.AddStateTo(WizardOfOz.Witch.Engine.StateCollector collector)
        {
            AddStateTo(collector);
        }
        internal abstract void AddStateTo(WizardOfOz.Witch.Engine.StateCollector collector);
        internal abstract object _GetCurrentUnTypedValue();
        internal abstract void SetValue(object value);
        public abstract bool AllowNull { get; set; }
        internal abstract object _GetPreviousUnTypedValue();
        /// <summary>
        /// Gets the original value as it was before the EnterRow event.
        /// </summary>
        public object OriginalValue
        {
            get
            {
                return _GetPreviousUnTypedValue();
            }
        }
        internal abstract void SetOriginalValue(bool useDefaultValue, bool startOfRow);
        internal abstract void RestoreToStartOfRow();


        /// <summary>
        /// Gets the currently stored value.
        /// </summary>
        public virtual object Value
        {
            set
            {
                _CheckIfCanBeUpdated();
                SetValue(value);
            }
            get
            {
                _CheckIfCanBeQueried();
                return _GetCurrentUnTypedValue();
            }
        }
        public object DefaultValue
        {
            get { return GetDefaultValue(); }

        }

        internal void _CheckIfCanBeQueried()
        {
            if (_CannotBeQueried())
                throw new ColumnNotAddedToColumnCollection(this);
        }
        public bool CanYouBeQueried()
        {
            return !_CannotBeQueried();
        }

        internal bool _CannotBeQueried()
        {

            return _entity != null && _entity._inTask && !_wasEverSelected;
        }
        internal bool _CannotBeUpdated()
        {
            return _CannotBeQueried();
            return _entity != null && !_inActiveTask();
        }
        internal bool _inActiveTask()
        {
            return _taskFlowRunner != dummyTaskFlowRunner.Instance;
        }

        internal void _CheckIfCanBeUpdated()
        {
            if (_CannotBeUpdated())
                throw new ColumnNotAddedToColumnCollection(this);
        }

        internal void SetTable(Entity entity)
        {
            _entity = entity;
        }
        /// <summary>
        /// Gets the <see cref="Entity"/> to which this column is bound. 
        /// </summary>
        public Entity Entity { get { return _entity; } }

        string _name = null;
        Entity _entity;
        public string Name
        {
            get { return _name; }
            set
            {
                _name = value;
                if (string.IsNullOrEmpty(Caption))
                    Caption = value;
            }
        }
        /// <summary>
        /// Determines if this column is only read from the database but not saved to it.
        /// </summary>
        /// <remarks> When set to true, this column will be included while extracting data from the database (select statements) but will be excluded while updating data to the database (Update and insert statements).
        /// Useful for database calculated columns, and views with inner selects
        ///</remarks>
        public bool DbReadOnly
        {
            get { return _dbReadOnly; }
            set { _dbReadOnly = value; }
        }

        public bool ExcludeFromDbWhere { get; set; }

        bool _dbReadOnly;

        bool _onChangeMarkRowAsChanged = true;

        /// <summary>
        /// Determines if the <see cref="UIController"/>.<see cref="UIController.RowChanged"/> property will be set, when this column is changed.
        /// 
        /// </summary>
        /// <remarks>When set to false, a change to this column will constitute a change to the row, and will not cause a lock when the locking is set to OnUserEdit
        /// For more information see <see cref="UIController"/>.<see cref="UIController.RowChanged"/> and <see cref="UIController.SavingRow"/>
        /// </remarks>
        /// <MYEXAMPLE code="RowChangedDemo"></MYEXAMPLE>
        public bool OnChangeMarkRowAsChanged
        {
            get { return _onChangeMarkRowAsChanged; }
            set { _onChangeMarkRowAsChanged = value; }
        }

        internal bool IsEntityBasedColumn()
        {
            return _entity != null;
        }
        /// <summary>
        /// Resets the column's value, to its default one.
        /// </summary>
        public abstract void ResetToDefaultValue();




        internal abstract string GetFormat(int type);

        ColumnControl _boundControls = null;


        internal TaskFlowRunner _taskFlowRunner = dummyTaskFlowRunner.Instance;

        /// <summary>
        /// Occurs when the <see cref="Value"/> of this column changes
        /// </summary>
        public event Action ValueChanged;

        /// <summary>
        /// Occurs when the user parks on a control that is bound to this column and invokes the <see cref="Command.Expand"/> <see cref="Command"/>
        /// </summary>
        public event Action Expand;




        ExpandSettings _expandSettings = new ExpandSettings();
        /// <summary>
        /// Returns an <returnType/> that represents additional settings for the <see cref="Expand"/> event
        /// </summary>

        public bool AfterExpandGoToNextControl { set { _expandSettings.AfterExpandGoToNextControl = value; } get { return _expandSettings.AfterExpandGoToNextControl; } }




        public abstract string Format
        {
            get;
            set;
        }
        /// <summary>
        /// Used to provide additional info on the specified <see cref="Format"/>
        /// </summary>
        public FormatInfo FormatInfo { get { return GetFormatInfo(); } }
        internal abstract FormatInfo GetFormatInfo();


        internal abstract WhereMeaningfullItem GetWhereMeaningfullItem();
        internal abstract ColumnFilterValue GetYourColumnFilterValue();
        internal void Register(ColumnControl control)
        {
            _boundControls = control;
        }

        internal bool CanYouExpand()
        {
            return _expandSettings.CanYouExpand() && Expand != null;
        }

        internal void DoExpand(Action moveToNextColumnCommand, Action doDefault)
        {
            if (_boundControls != null)
            {
                var valueBeforeEndEditing = Value;
                var stateBeforeEndEditing = new SavedStateClass();
                AddStateTo(stateBeforeEndEditing);
                _boundControls.EndEditing(
                    (restartEditing, stayFocused) =>
                    {
                        var movedToNextColumn = false;
                        var valueBeforeExpand = Value;
                        Action doValueChangeAfterExpandIfNothingHappened =
                            () =>
                            {
                                if (Comparer.Equal(valueBeforeEndEditing, valueBeforeExpand)) return;
                                stateBeforeEndEditing.Restore();
                                UserChangedValueTo(valueBeforeExpand);
                            };
                        if (_expandSettings.CanYouExpand() && Expand != null)
                        {
                            var valueWasChangedInExpand = false;
                            var vc = new Action(() => valueWasChangedInExpand = true);
                            ValueChanged += vc;
                            try
                            {
                                Expand();
                            }
                            finally
                            {
                                ValueChanged -= vc;
                            }
                            if (!valueWasChangedInExpand)
                                doValueChangeAfterExpandIfNothingHappened();
                            _expandSettings.MoveToNextColumn(
                                delegate
                                {
                                    moveToNextColumnCommand();
                                    movedToNextColumn = true;
                                });
                            if (valueWasChangedInExpand)
                            {
                                if (movedToNextColumn)
                                    _NotifyChangeToUserControls();
                                else
                                    _boundControls.ValueChangedFromExpand();
                            }
                        }
                        else
                            doDefault();
                        if (!movedToNextColumn)
                            restartEditing();
                    }, true, false);
            }
            else if (Expand != null)
                Expand();
        }

        internal abstract DataType GetValueAsDataType();

        internal abstract Type GetBasicType();

        internal abstract object ConvertValue(Type toThisType);
        internal abstract bool IsNullable();

        internal abstract void Ditto();
        internal abstract void StoreValueForDitto();
        internal abstract void ClearValueForDitto();


        internal abstract void SetYourValue(object basedOn);


        internal abstract void AddToInsert(Action<ColumnBase> insertBuilder);
        internal abstract DataType GetCurrentValue();
        IRecomputeManager _recomputeManager = new DummyRecomputeManager();
        internal void AttachValueBindingTo(RecomputeManager manager,
            Action<ColumnExpression> sendExpression, ColumnQueryObserver queryObserver)
        {
            _recomputeManager = manager;
            _AttachValueBindingTo(manager, sendExpression, queryObserver);
        }

        internal abstract void _AttachValueBindingTo(RecomputeManager manager,
                                                    Action<ColumnExpression> sendExpression, ColumnQueryObserver queryObserver);
        public ColumnBase[] __RecomputePath { get { return _recomputeManager.GetRecomputePathFor(this); } }

        bool _wasEverSelected = false;
        internal void StartTask(TaskFlowRunner runner, Action<Action> collector)
        {
            _wasEverSelected = true;
            CheckIfUsedWithinATask();
            _taskFlowRunner = runner;
            collector(delegate () { _taskFlowRunner = dummyTaskFlowRunner.Instance; });
            BeginTask(collector);
        }

        private void CheckIfUsedWithinATask()
        {
            if (_inActiveTask())
                throw new NotSupportedException(
                    string.Format("{0} is already used within an active controller - you cannot use the same column instance in more than one controller", GetColumnDescription()));
        }

        internal string GetColumnDescription()
        {
            var result = string.Format("Column {0}({1})", Caption, Name);
            if (Entity != null)
                result += string.Format(" from Entity {0}({1})", Entity.Caption, Entity.EntityName);
            return result;
        }

        internal void YouAreSelectedInATask()
        {
            CheckIfUsedWithinATask();
        }
        public abstract object Parse(string value, string format);

        internal void DoIfNotSelected(Action what)
        {
            if (!_inActiveTask())
                what();

        }

        internal abstract DisplayTo GetDisplayData();
        internal protected abstract void ProcessUserInput(string value, string format, bool suppressValueChanged);
        internal abstract void BrowseAcordingTo(string browseText, string format, Browse1 browse, Action success);
        internal abstract void SupplyRangeInformation(string range, AddRangeValue keyCollector, Action invalidRange);
        internal void RefreshControl()
        {
            if (_boundControls != null)
                _taskFlowRunner.RefreshControl(() => _boundControls.RefreshData());
        }

        internal void _NotifyValueWasSetToObservers(bool markRowAsChanged, ValueChangedHandler valueChanged, bool becauseOfBindValue)
        {

            RefreshControl();
            _changeObservers.ValueWasSet(!(markRowAsChanged && OnChangeMarkRowAsChanged), valueChanged, _createValueHasChangedForRecomputeUse(false), becauseOfBindValue);
        }

        ValueChangedHandler _createValueHasChangedForRecomputeUse(bool dueToCompute)
        {
            return ValueHasChangedForRecomputeUse != null ? (ValueChangedHandler)new ColumnValueChanged(ValueHasChangedForRecomputeUse != null, this, dueToCompute) : myColumnValueChangedDummy.Instance;
        }

        class myColumnValueChangedDummy : ValueChangedHandler
        {
            public static myColumnValueChangedDummy Instance = new myColumnValueChangedDummy();
            public bool HasAny { get; private set; }
            public void ExecuteValueChangedEvent(ContextUser contextUser)
            {

            }
        }

        class ColumnValueChanged : ValueChangedHandler
        {
            bool _hasAny;
            ColumnBase _parent;
            bool _dueToCompute;

            public ColumnValueChanged(bool hasAny, ColumnBase parent, bool dueToCompute)
            {
                _hasAny = hasAny;
                _parent = parent;
                _dueToCompute = dueToCompute;
            }

            public bool HasAny
            {
                get { return _hasAny; }
            }

            public void ExecuteValueChangedEvent(ContextUser contextUser)
            {
                if (_hasAny)
                    _parent.ValueHasChangedForRecomputeUse(_dueToCompute, contextUser);
            }
        }


        internal string _range;
        internal bool _cleared = false;
        internal bool InternalCleared
        {
            get { return _cleared; }
            set
            {
                if (_cleared != value)
                {
                    if (value)
                        ResetToDefaultValue();
                    _cleared = value;
                    RefreshControl();
                }
            }
        }

        /// <summary>
        /// Get or sets this column's input range. 
        /// </summary>
        /// <remarks>
        /// This input range will be used to validate user input and as the default of a <see cref="ListControlBase"/> <see cref="ListControlBase.Values"/> property of controls that are bound to this property.
        /// </remarks>
        public string InputRange
        {
            set
            {
                _range = value;
            }
            get { return _range; }
        }

        internal bool IsInUseAndWasChanged
        {
            get
            {
                if (_CannotBeQueried())
                    return false;
                return !Firefly.Box.Advanced.Comparer.Equal(Value, OriginalValue);
            }

        }



        internal abstract FilterBase GetEqualToFilter(object value);
        internal abstract object GetDefaultValue();



        internal virtual void BeginTask(Action<Action> collector)
        {
        }

        ColumnBase WhereMeaningfullItem.SendIdentifierTo(IdentifierProvider provider)
        {
            if (provider.Contains(this))
                return this;
            return null;
        }



        void WhereMeaningfullItem.SaveYourValueToDb(IValueSaver handler)
        {
            SaveYourValueToDb(handler);
        }

        public abstract void SaveYourValueToDb(IValueSaver handler);


        public abstract object GetValueFromDB(IValueLoader loader);
        internal abstract ColumnDataInRow GetDataInRowFrom(IValueLoader loader);

        public abstract IValue LoadFrom(IValueLoader loader);




        void IFilterItem.SaveTo(IFilterItemSaver saver)
        {
            saver.SaveColumn(this);
        }
        bool IFilterItem.IsAColumn()
        {
            return true;
        }

        internal abstract void SetYourValueToTheBindValueExpression();


        internal abstract ColumnDataInRow GetCurrentDataInRow();

        internal abstract ListValueProvider GetListValue();

        internal void TriggerValueChange()
        {
            if (ValueChanged != null)
                ValueChanged();
        }

        internal void PerformDuplicateIndexChecks(DuplicateIndexCheckHelper helper)
        {
            if (Entity != null)
                Entity.PerformDuplicateIndexChecks(this, helper);
        }

        internal abstract void AddEqualToValueFilterTo(FilterCollection collection);

        internal virtual bool AlwaysIncludeInNonDbFilter()
        {
            return false;
        }

        internal abstract void SaveDefaultValueTo(IValueSaver saver);

        internal abstract bool _valueIsDifferentThenOriginal();


        internal void ValueWasChangedInRelationRecompute(RecomputeItem c, RecomputeManager recomputeManager, Action<Action<bool>> collectValueChangeAction)
        {
            collectValueChangeAction(isRecompute =>
            {
                var x = isRecompute ? _createValueChangedHandler() : DummyValueChange.Instance;
                recomputeManager.ValueWasSetFor(c, x, _createValueHasChangedForRecomputeUse(!isRecompute), true, false);
            });
        }
        class RecomputeChangeInRelationWithValueChangeEvent : RecomputeChangeInRelation
        {
            ValueChangedHandler _val;
            ColumnBase _parent;
            RecomputeItem _item;

            public RecomputeChangeInRelationWithValueChangeEvent(ColumnBase parent, RecomputeItem item)
            {
                _parent = parent;
                _item = item;
            }

            public void FixOriginalValue(bool isRecompute)
            {
                _val = isRecompute ? _parent._createValueChangedHandler() : DummyValueChange.Instance;
            }

            public void Fire(RecomputeManager recomputeManager, bool isRecompute)
            {
                recomputeManager.ValueWasSetFor(_item, _val, _parent._createValueHasChangedForRecomputeUse(!isRecompute), true, false);
            }
        }

        class RecomputeChangeInRelationWithoutValueChangeEvent : RecomputeChangeInRelation
        {
            ColumnBase _parent;
            RecomputeItem _item;

            public RecomputeChangeInRelationWithoutValueChangeEvent(ColumnBase parent, RecomputeItem item)
            {
                _parent = parent;
                _item = item;
            }

            public void FixOriginalValue(bool isRecompute)
            {

            }

            public void Fire(RecomputeManager recomputeManager, bool isRecompute)
            {
                recomputeManager.ValueWasSetFor(_item, DummyValueChange.Instance, _parent._createValueHasChangedForRecomputeUse(!isRecompute), true, false/*not sure*/);
            }
        }

        internal abstract ValueChangedHandler _createValueChangedHandler();

        internal abstract ReomputeItemChangedChecker GetStateChangedChecker();

        internal abstract IValue GetCurrentDbValue();

        internal virtual bool AlwaysMatchInMemoryFilter()
        {
            return false;
        }

        internal void CollectRecomputeChangeInRelation(RecomputeItem item, Action<RecomputeChangeInRelation> add)
        {
            if (_hasValueChangeEvent())
                add(new RecomputeChangeInRelationWithValueChangeEvent(this, item));
            else
            {
                add(new RecomputeChangeInRelationWithoutValueChangeEvent(this, item));
            }
        }

        internal abstract bool _hasValueChangeEvent();


        internal virtual void InvokeStartOnRowWhereErrorOnFailedIncrementalSearch(Action obj)
        {
            obj();
        }

        internal virtual bool AllowParkOnNextInInrementalSearch() { return false; }

        public virtual string ToString(string format, IFormatProvider formatProvider)
        {
            return ToString(format);
        }
    }



    interface RecomputeChangeInRelation
    {
        void FixOriginalValue(bool isRecompute);
        void Fire(RecomputeManager recomputeManager, bool isRecompute);
    }

    interface DuplicateIndexCheckHelper
    {
        void CheckDuplicateIndex(Entity entity, Sort sort);
        bool PerformDuplicateCheckOn(ColumnBase column);
    }

    /// <summary>
    /// Provides data for a ValueChaged event
    /// </summary>
    /// <typeparam name="dataType">The value's type</typeparam>
    public class ValueChangedEventArgs<dataType>
    {
        bool _changedByUser;
        dataType _previousValue;

        internal ValueChangedEventArgs(bool wasChangedByUser, dataType previousValue)
        {
            _changedByUser = wasChangedByUser;
            _previousValue = previousValue;
        }
        /// <summary>
        /// Determines if the change was made by the user, on the form.
        /// </summary>
        public bool ChangedByUser
        {
            get { return _changedByUser; }
        }
        /// <summary>
        /// The value before the change was initiated
        /// </summary>
        public dataType PreviousValue
        {
            get { return _previousValue; }
        }
    }
    /// <summary>
    /// Represents the method that will be called whenever a column value's changes.
    /// </summary>
    /// <typeparam name="dataType">the type of the value</typeparam>
    /// <param name="e">data for the value changed event</param>
    public delegate void ValueChangedHandler<dataType>(ValueChangedEventArgs<dataType> e);
}
