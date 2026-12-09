using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.UI
{
    class DataRecomputeMonitor<type> : LateBoundRecomputeItem
    {
        LateBoundRecomputeItem _recomputeMonitor = new DummyLateBoundRecomputeItem();
        Action<type> _what;
        type _defaultValue;
        public DataRecomputeMonitor(Action<type> what, type defaultValue)
        {
            _what = what;
            _defaultValue = defaultValue;

        }

        public void SetValue(ControlData data, Func<type> func)
        {
            data.DoOnColumn(x => _recomputeMonitor = new ColumnBasedRecomputeItem(x, _what, func),
                () =>
                {
                    var x = new WizardOfOz.Witch.Engine.ExpressionRecomputeMonitor<type>(
                        delegate(type obj)
                        {
                            _what(obj);
                        }, _defaultValue);
                    x.SetValue(func);
                    _recomputeMonitor = x;
                });


        }
        class ColumnBasedRecomputeItem : LateBoundRecomputeItem, RecomputeItem, ColumnChangeObserver
        {
            ColumnBase _column;
            Action<type> _what;
            Func<type> _value;

            public ColumnBasedRecomputeItem(ColumnBase column, Action<type> what, Func<type> value)
            {
                _column = column;
                _what = what;
                _value = value;


            }

            public void AddStateTo(StateCollector stateCollector)
            {
                stateCollector.Add(new myState(_value(), this));
            }
            class myState : SavedState
            {
                type _value;
                ColumnBasedRecomputeItem _parent;

                public myState(type value, ColumnBasedRecomputeItem parent)
                {
                    _value = value;
                    _parent = parent;
                }
                public void RestoreWithoutLocalColumns()
                {
                    Restore();
                }
                public void Restore()
                {
                    _parent._what(_value);
                }
            }

            public void AttachToRecomputeManager(RecomputeManagerForLateBoundRecomputeItem manager)
            {
                manager.AddColumnControl(_column, this);
            }

            public void UpdateProperty()
            {
                _what(_value());
            }

            public void ForceRecalculationAndUpdate()
            {
                _what(_value());
            }

            public void Reset()
            {
            }

            public void DoCompute(bool isNewRow, bool updateOriginalValues, ContextUser contextUser)
            {
                _what(_value());
            }

            public void ExtractRecumputePathButDoNotDoCompute(bool inNoRowsState, ContextUser contextUser)
            {

            }

            public void ReComputeBecause(RecomputeItem itemChanged, ContextUser contextUser)
            {
                if (itemChanged.AreYou(_column))
                {

                    _what(_value());
                }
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

            public void ReevaulateControlExpressions(ContextUser contextUser)
            {
                _what(_value());
            }

            public ReomputeItemChangedChecker GetState()
            {
                return new DummyReomputeItemChangedChecker();
            }

            public RecomputeInfo Info { get; set; }
            public void AddToQueryRecomputePathArray(Action<ColumnBase> add)
            {
                add(_column);
            }

            public bool AreYouFrom(IdentifierProvider identifier)
            {
                return identifier.Contains(_column);
            }

            public void ComputeControlExpressionsForNonCurrentRow(ContextUser contextUser)
            {
            }

            public void ValueWasSet(bool supressRowChange, ValueChangedHandler valueChanged, ValueChangedHandler valueHasChangedForRecomputeUse, bool becauseOfBindValue)
            {
                _what(_value());
            }

            public void RecomputeAfterValueChangedEvents(ContextInstance ctx)
            {
            }
        }

        class DummyLateBoundRecomputeItem : LateBoundRecomputeItem
        {

            public void AddStateTo(StateCollector stateCollector)
            {

            }

            public void AttachToRecomputeManager(RecomputeManagerForLateBoundRecomputeItem manager)
            {

            }

            public void UpdateProperty()
            {

            }

            public void ForceRecalculationAndUpdate()
            {

            }

            public void Reset()
            {
            }
        }
        public void AddStateTo(StateCollector stateCollector)
        {
            _recomputeMonitor.AddStateTo(stateCollector);
        }

        public void AttachToRecomputeManager(RecomputeManagerForLateBoundRecomputeItem manager)
        {
            _recomputeMonitor.AttachToRecomputeManager(manager);
        }

        public void UpdateProperty()
        {
            _recomputeMonitor.UpdateProperty();
        }

        public void ForceRecalculationAndUpdate()
        {
            _recomputeMonitor.ForceRecalculationAndUpdate();
        }

        public void Reset()
        {
            _recomputeMonitor.Reset();
        }
    }
}
