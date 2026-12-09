using System;
using System.Collections;
using System.Collections.Generic;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using WizardOfOz.Witch.DataAccess;

namespace WizardOfOz.Witch.Engine
{
    interface RecomputeItem : StateSaver
    {
        void DoCompute(bool isNewRow, bool updateOriginalValues, ContextUser contextUser);
        void ExtractRecumputePathButDoNotDoCompute(bool inNoRowsState, ContextUser contextUser);
        void ReComputeBecause(RecomputeItem itemChanged, ContextUser contextUser);
        void SetOriginalValue(bool useDefaultValue, bool startOfRow);
        void RestoreToStartOfRow();


        bool AreYou(ColumnBase column);
        void ReevaulateControlExpressions(ContextUser contextUser);
        ReomputeItemChangedChecker GetState();
        RecomputeInfo Info { get; set; }
        void AddToQueryRecomputePathArray(Action<ColumnBase> add);
        bool AreYouFrom(IdentifierProvider identifier);
        void ComputeControlExpressionsForNonCurrentRow(ContextUser contextUser);
        void RecomputeAfterValueChangedEvents(ContextInstance ctx);
    }
    class ChangeAndItem
    {
        public ValueChangedHandler _handler;
        RecomputeItem _item;

        public ChangeAndItem(ValueChangedHandler handler, RecomputeItem item)
        {
            _handler = handler;
            _item = item;
        }


        public void ExecuteValueChangedEvent()
        {
            _handler.ExecuteValueChangedEvent(DummyContextInstance.Instance);
        }

        public bool IsSameAs(RecomputeItem item)
        {
            return _item == item;
        }

        public void RemoveFrom(HashSet<RecomputeItem> itemsUsed)
        {
            itemsUsed.Remove(_item);
        }
    }
    class RecomputeInfo
    {
        int _index;

        public RecomputeInfo(int index)
        {
            _index = index;
            MaxDependentItem = -1;
        }

        public bool[] DependentItems;
        public int MaxDependentItem;
        public ChangeStuff ChangeStuff = new ChangeStuff();
        public int Index { get { return _index; } }

        public List<RecomputeItem> DependentControls;
    }
    class ChangeStuff
    {
        public bool _accumulatingValueChageEvents = false;
        public HashSet<RecomputeItem> _itemsUsed = new HashSet<RecomputeItem>();
        public Queue<ChangeAndItem> _valueChangeToRun = new Queue<ChangeAndItem>();
    }

    interface LateBoundRecomputeItem : StateSaver
    {
        void AttachToRecomputeManager(RecomputeManagerForLateBoundRecomputeItem manager);
        void UpdateProperty();
        void ForceRecalculationAndUpdate();
        void Reset();
    }

    interface RecomputeManagerForLateBoundRecomputeItem : ContextRunner
    {
        void RemoveControlExpression(RecomputeItem recomputeItem);
        void AddControlExpression(RecomputeItem recomputeItem);
        void DoWhileMonitoringColumnQuery(RecomputeListener recomputeListener, Action action);
        void AddColumnControl(ColumnBase column, RecomputeItem columnBasedRecomputeItem);
    }

    interface ValueQueryListener
    {
        void ValueWasQueriedFor(RecomputeItem i);
    }

    interface ReomputeItemChangedChecker
    {
        bool HasChanged();
    }

    class DummyReomputeItemChangedChecker : ReomputeItemChangedChecker
    {
        public bool HasChanged()
        {
            return false;
        }
    }

    internal class ExpressionRecomputeMonitor<type> : Engine.LateBoundRecomputeItem
    {
        ExpressionRecomputeMonitor _monitor;
        System.Action<type> _setValueDelegate;
        Func<type> _calculateValue;
        bool _lastComputedValueSet = false;
        type _lastComputedValue;
        bool _everComputed;

        public ExpressionRecomputeMonitor(System.Action<type> setValueDelegate, type initialValue)
            : this(setValueDelegate)
        {
            _lastComputedValueSet = true;
            _lastComputedValue = initialValue;
        }

        System.Collections.IComparer _comparer = new GeneralComparer();

        public ExpressionRecomputeMonitor(System.Action<type> setValueDelegate)
        {
            _setValueDelegate = setValueDelegate;

            _monitor = new ExpressionRecomputeMonitor(
                delegate (bool doActualUpdate, Action a)
                {
                    Do(doActualUpdate);
                }, collector =>
                {
                    if (_everComputed)
                        collector.Add(new SavedStateClass(this, _lastComputedValue));
                });
        }
        public ExpressionRecomputeMonitor(Func<type> calculateValue, System.Action<type> setValue,
            System.Collections.IComparer comparer) : this(setValue)
        {
            _calculateValue = calculateValue;
            _comparer = comparer;
        }

        class GeneralComparer : System.Collections.IComparer
        {
            public int Compare(object x, object y)
            {
                IComparable a = x as IComparable;
                if (a != null)
                    return a.CompareTo(y);
                else
                    return x == y ? 0 : 1;
            }
        }

        public void AttachToRecomputeManager(RecomputeManagerForLateBoundRecomputeItem manager)
        {
            _monitor.AttachToRecomputeManager(manager);
        }
        bool _forceNextUpdate = true;
        void Do(bool doActualUpdate)
        {
            if (_calculateValue == null) return;
            type newValue = _calculateValue();
            if (doActualUpdate)
            {
                Update(newValue);
            }
        }
        void Update(type newValue)
        {
            if (_forceNextUpdate || newValue == null && _lastComputedValueSet ||
                newValue != null && !_lastComputedValueSet ||
                _comparer.Compare(newValue, _lastComputedValue) != 0)
            {
                _forceNextUpdate = false;
                _everComputed = true;
                _lastComputedValueSet = true;
                _lastComputedValue = newValue;
                if (_setValueDelegate != null)
                    _setValueDelegate(_lastComputedValue);
            }
        }

        class SavedStateClass : Engine.SavedState
        {
            ExpressionRecomputeMonitor<type> _parent;
            type _value;

            public SavedStateClass(ExpressionRecomputeMonitor<type> parent, type value)
            {
                _parent = parent;
                _value = value;

            }
            public void RestoreWithoutLocalColumns()
            {
                Restore();
            }
            public void Restore()
            {
                _parent.Update(_value);
            }
            public override string ToString()
            {
                return _value.ToString();
            }
        }

        internal void SetValue(Func<type> value)
        {
            _calculateValue = value;
            if (_monitor.IsBound())
                Do(true);
        }
        public void UpdateProperty()
        {
            if (_calculateValue != null)
            {
                _lastComputedValueSet = true;
                _setValueDelegate(_lastComputedValue);
            }
        }

        public type Val
        {
            get
            {
                if (_lastComputedValueSet)
                    return _lastComputedValue;
                else
                {
                    Do(true);
                    return _lastComputedValue;
                }
            }
        }

        public void ForceRecalculationAndUpdate()
        {
            _monitor.ForceRecalculationAndUpdate();
        }
        public void ForceRecalculationAndUpdate(ContextInstance contextInstance)
        {
            _monitor.ForceRecalculationAndUpdate(contextInstance);
        }

        public void AddStateTo(StateCollector stateCollector)
        {
            stateCollector.Add(new SavedStateClass(this, _lastComputedValue));
        }

        public void Reset()
        {
            _forceNextUpdate = true;
        }


    }
}
