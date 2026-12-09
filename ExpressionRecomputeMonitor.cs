using System;
using System.Collections.Generic;
using Firefly.Box;
using Firefly.Box.Data.Advanced;
using WizardOfOz.Witch.DataAccess;

namespace WizardOfOz.Witch.Engine
{
    delegate void CommandForRecomputeMonitorDelegate(bool doActualUpdate, Action callMeToStopMonitoring);
    class DummyContextRunner : ContextRunner
    {
        public static readonly DummyContextRunner Instance = new DummyContextRunner();
        public void RunInContext(Action command)
        {
            command();
        }

        public ContextInstance CreateContextInstance()
        {
            return DummyContextInstance.Instance;

        }

        public bool IsInTemplateState()
        {
            return false;
        }
    }
    internal class ExpressionRecomputeMonitor
    {
        CommandForRecomputeMonitorDelegate _command;
        RecomputeManagerForLateBoundRecomputeItem _manager = null;
        ContextRunner _contextRunner = DummyContextRunner.Instance;


        RecomputeItemClass _recomputeItem;
        Action<StateCollector> _addStateTo;

        public ExpressionRecomputeMonitor(CommandForRecomputeMonitorDelegate commandToMonitor, Action<StateCollector> addStateTo)
        {
            _command = commandToMonitor;
            _addStateTo = addStateTo;
            _wrapMonitoredCommand = delegate(Action action) { action(); };

            _recomputeItem = new RecomputeItemClass(this);
            _collectInstance = new CollectAffectingItems(this);
        }

        Action<Action> _wrapMonitoredCommand;

        HashSet<RecomputeItem> _affectingItems = new HashSet<RecomputeItem>();

        public ExpressionRecomputeMonitor(CommandForRecomputeMonitorDelegate commandToMonitor)
            : this(commandToMonitor, delegate { })
        {
        }


        void Do(bool doActualUpdate, ContextUser contextUser)
        {
            _wrapMonitoredCommand(
                          delegate
                          {
                              contextUser.NeedContext();
                              _command(doActualUpdate, () => { });
                          });
        }

        CollectAffectingItems _collectInstance;
        public void AttachToRecomputeManager(RecomputeManagerForLateBoundRecomputeItem manager)
        {
            if (manager == _manager)
                return;
            if (_manager != null)
                _manager.RemoveControlExpression(_recomputeItem);
            _manager = manager;
            var y = _wrapMonitoredCommand;
            _wrapMonitoredCommand = x =>
            {
                _affectingItems.Clear();
                _manager.DoWhileMonitoringColumnQuery(_collectInstance,
                                                      () => y(x));

            };
            _contextRunner = manager;
            _manager.AddControlExpression(_recomputeItem);
        }
        class CollectAffectingItems : RecomputeListener
        {
            ExpressionRecomputeMonitor _parent;

            public CollectAffectingItems(ExpressionRecomputeMonitor parent)
            {
                _parent = parent;
            }

            public void Do(RecomputeItem @on)
            {
                _parent._affectingItems.Add(@on);
            }

            public void RelationRowFoundWasQueried()
            {
                
            }
        }

        public void ForceRecalculationAndUpdate()
        {
            Do(true, DummyContextInstance.Instance);
        }
        public void ForceRecalculationAndUpdate(ContextInstance contextInstance)
        {
            Do(true,contextInstance);
        }

        class RecomputeItemClass : Engine.RecomputeItem
        {
            ExpressionRecomputeMonitor _parent;

            public RecomputeItemClass(ExpressionRecomputeMonitor parent)
            {
                _parent = parent;
            }

            public void DoCompute(bool isNewRow, bool updateOriginalValues, ContextUser contextUser)
            {
                _parent.Do(true, contextUser);
            }

            public void ExtractRecumputePathButDoNotDoCompute(bool inNoRowsState, ContextUser contextUser)
            {
                _parent.Do(false, contextUser);
            }

            public void ReComputeBecause(RecomputeItem itemChanged, ContextUser contextUser)
            {
                if (_parent._affectingItems.Contains(itemChanged))
                    _parent.Do(true, contextUser);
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
                _parent.Do(true, contextUser);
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

            public void AddStateTo(Engine.StateCollector stateCollector)
            {
                _parent._addStateTo(stateCollector);
            }

            public void RecomputeAfterValueChangedEvents(ContextInstance ctx)
            {
            }
        }



        public bool IsBound()
        {
            return _manager != null;
        }

       
    }

    internal class NullStateSaver : StateSaver
    {
        public void AddStateTo(StateCollector stateCollector)
        {

        }
    }
}
