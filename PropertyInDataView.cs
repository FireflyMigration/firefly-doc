using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Flow;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;

namespace WizardOfOz.Witch.Engine
{

    class ColumnInUserFlow : UserFlowConditionalItem
    {
        ControlForFlow _control;
        ColumnBase _column;

        public ColumnInUserFlow(ColumnBase column, ControlForFlow control)
        {
            _column = column;
            _control = control;
        }

        public ColumnInUserFlow(ControlForFlow control)
            : this(null, control)
        {
        }

        public void ActivateFlow(UserFlowItemActivationResult result, FlowMode mode, Direction direction, bool requiresTabStop, DuplicateIndexCheckHelper helper, bool noData, FlowMode flowModeForColumns, Action<Action> runInputValidation, Action<Action, FlowActionVisitor> runInFlowContext)
        {
            _control.Activate(flowModeForColumns, direction, requiresTabStop, noData,
                () =>
                {
                    if (_column != null)
                        _column.PerformDuplicateIndexChecks(helper);
                },
                () => result.ParkedOnColumn(_column != null ? (FocusedColumn)new myFocusedColumn(this) : new DummyFocusedColumn()), runInputValidation, runInFlowContext);
        }

        class myFocusedColumn : FocusedColumn
        {
            ColumnInUserFlow _parent;

            public myFocusedColumn(ColumnInUserFlow parent)
            {
                _parent = parent;
            }

            public bool IsNullable()
            {
                return _parent._column.IsNullable();
            }

            public void Ditto()
            {
                _parent._column.Ditto();
            }

            public bool CanYouExpand()
            {
                return _parent._column.CanYouExpand();
            }

            public void SetToNull()
            {
                _parent._column.Value = null;
            }

            public void DoExpand(Action moveToNextColumnCommand, Action doDefault)
            {
                try
                {
                    _parent._column.DoExpand(moveToNextColumnCommand, doDefault);
                }
                catch (FlowAbortException e)
                {
                    e.DoYourStuff();
                }
            }

            public bool Matches(IControl control)
            {
                return _parent._control.AreYou(control);
            }

            public bool IsEditable()
            {
                return _parent._control.IsEditable();
            }
        }

        public bool CanYouExpandBefore()
        {
            return _control.CanYouExpandBefore();
        }

        public bool CanYouExpandAfter()
        {
            return _control.CanYouExpandAfter();
        }

        public void LeaveColumn(Action andDo, LeaveColumnBehavior leaveColumnBehavior, DuplicateIndexCheckHelper helper)
        {
            leaveColumnBehavior.Leave(_control,
                () =>
                {
                    if (_column != null)
                        _column.PerformDuplicateIndexChecks(helper);
                }, andDo);
        }

        public bool LeaveColumnWithFlowBackwardInExpand()
        {
            return _control == null ? false : _control.LeaveColumnWithFlowBackwardInExpand();
        }

        public void WhoAreYouReally(UnderlyingUserFlowObjectVisitor visitor)
        {
            visitor.Iam(_control);
        }

        public bool CheckEnabled()
        {
            return _control.CheckEnabled();
        }

        public void RunExpandBeforeOrAfter(RunExpandResult result, Action noExpandBeforeOrAfter)
        {
            noExpandBeforeOrAfter();
        }

        public void LeaveControlWithoutCommiting()
        {
            _control.ExitEditing();
        }

        public void SaveDataAndDo(Action what, Action gotoNextControl)
        {
            _control.SaveYourDataAndDo(what, gotoNextControl);
        }

        public void ActivateFlowTemplateMode(UserFlowItemActivationResult result)
        {
            if (_column != null)
                _control.ActivateTemplateMode(
                    () =>
                    {
                        result.ParkedOnColumn(new myFocusedColumn(this));
                    });
        }

        public bool AreYou(ColumnBase column)
        {
            return _column == column;
        }

        public bool CanBeParkedOnWhenIdle()
        {
            return true;
        }

        public bool IsSameAs(UserFlowConditionalItem item)
        {
            var x = item as ColumnInUserFlow;
            if (x == null) return false;
            return x._column == _column;
        }
    }

    interface ControlForFlow
    {
        bool CheckEnabled();
        void DoValidating();
        void ActivateTemplateMode(Action selectionSucceeded);
        bool AreYou(IControl thisControl);
        void ExitEditing();
        void SaveYourDataAndDo(Action what, Action gotoNextControl);
        void Activate(FlowMode mode, Direction direction, bool requiresTabStop, bool noData, Action duplicateIndexCheck, Action activationSucceeded, Action<Action> runInputValidation, Action<Action, FlowActionVisitor> runInFlowContext);
        void Leave(bool stopOnInvalidInput, bool forceInputValidation, bool performControlLeave, bool forceDuplicateIndexCheck, Action performDupIndexCheckAndThrowExceptionIfFailed, Action andDo);
        bool LeaveColumnWithFlowBackwardInExpand();
        bool CanYouExpandBefore();
        bool CanYouExpandAfter();
        bool IsEditable();
    }

    interface FlowForRunTask
    {
        bool CheckEntireCondition(FlowMode mode, Direction direction, bool requiresTabStop);
        bool CheckEnabled();
        bool ParkOnTask();
        bool IsSameAs(FlowForRunTask flow);
        bool CanBeParkedOnWhenIdle();
    }

    class ColumnInDataView : RecomputeItem, ColumnChangeObserver, ColumnQueryObserver
    {
        ColumnBase _column;
        ColumnExpression _expression;
        RecomputeManager _recomputeManager;
        RecomputeItem _myIdentifier;
        bool _entityColumn;
        internal ColumnInDataView(RecomputeManager recomputeManager, ColumnBase column)
        {
            _column = column;
            column.AttachValueBindingTo(recomputeManager,
                delegate(ColumnExpression expression)
                {
                    _expression = expression;
                }, this);

            _column.SetChangeObserver(this);
            _recomputeManager = recomputeManager;
            _myIdentifier = this;
            _entityColumn = _column.IsEntityBasedColumn();
        }
        public override string ToString()
        {
            return _column.ToString();
        }

        public void ValueWasSet(bool supressRowChange, ValueChangedHandler valueChanged, ValueChangedHandler valueHasChangedForRecomputeUse, bool becauseOfBindValue)
        {
            _recomputeManager.ValueWasSetFor(_myIdentifier, valueChanged, valueHasChangedForRecomputeUse, supressRowChange,becauseOfBindValue);
        }


        public void DoCompute(bool isNewRow, bool updateOriginalValues, ContextUser contextUser)
        {
            if (isNewRow || !_entityColumn)
                _expression.SetTheColumnAcordingToYou(contextUser, _myIdentifier);
            else
            {
                _expression.ExtractRecomputePathButDoNotRecompute(contextUser, _myIdentifier);
            }


        }
        public void ExtractRecumputePathButDoNotDoCompute(bool inNoRowsState, ContextUser contextUser)
        {
            if (inNoRowsState && !_column.OnChangeMarkRowAsChanged)
                _expression.SetTheColumnAcordingToYou(contextUser, _myIdentifier);
            else
                _expression.ExtractRecomputePathButDoNotRecompute(contextUser, _myIdentifier);
        }

        public void ReComputeBecause(RecomputeItem itemChanged, ContextUser contextUser)
        {
            _expression.RecomputeBecause(itemChanged, contextUser, _myIdentifier);
        }

        public void SetOriginalValue(bool useDefaultValue, bool startOfRow)
        {
            _column.SetOriginalValue(useDefaultValue,startOfRow);
        }
        public void RestoreToStartOfRow()
        {
            _column.RestoreToStartOfRow();
        }
        
       


        public bool AreYou(ColumnBase column)
        {
            return ReferenceEquals(_column, column);
        }

        public void ReevaulateControlExpressions(ContextUser contextUser)
        {

        }

        public ReomputeItemChangedChecker GetState()
        {
            return _column.GetStateChangedChecker();
        }

        public RecomputeInfo Info { get; set; }
        public void AddToQueryRecomputePathArray(Action<ColumnBase> add)
        {
            add(_column);
        }


        public void AddStateTo(StateCollector stateCollector)
        {
            _column.AddStateTo(stateCollector);
        }

        public void ValueWasQueried()
        {
            _recomputeManager.ValueWasQueriedFor(_myIdentifier);
        }

        public void SetIdentifier(RecomputeItem item)
        {
            _myIdentifier = item;
        }



        internal void CollectRecomputeChangeInRelation(Action<RecomputeChangeInRelation> add, RecomputeItem item)
        {
            _column.CollectRecomputeChangeInRelation(item, add);
        }

        public bool AreYouFrom(IdentifierProvider identifier)
        {
            return identifier.Contains(_column);
        }

        public void ComputeControlExpressionsForNonCurrentRow(ContextUser contextUser)
        {
        }

        public void RecomputeAfterValueChangedEvents(ContextInstance ctx)
        {
        }
    }

    class LeaveColumnBehavior
    {
        bool _forceInputValidation;
        bool _performControlLeave;
        bool _stopOnInvalidInput;
        bool _forceDuplicateIndexCheck;


        public LeaveColumnBehavior(bool forceInputValidation, bool performControlLeave, bool stopOnInvalidInput) :
            this(forceInputValidation, performControlLeave, stopOnInvalidInput, forceInputValidation)
        {
        }

        public LeaveColumnBehavior(bool forceInputValidation, bool performControlLeave, bool stopOnInvalidInput, bool forceDuplicateIndexCheck)
        {
            _forceInputValidation = forceInputValidation;
            _performControlLeave = performControlLeave;
            _stopOnInvalidInput = stopOnInvalidInput;
            _forceDuplicateIndexCheck = forceDuplicateIndexCheck;
        }

        public void Leave(ControlForFlow control, Action performDupIndexCheckAndThrowExceptionIfFailed, Action andDo)
        {
            control.Leave(_stopOnInvalidInput, _forceInputValidation, _performControlLeave, _forceDuplicateIndexCheck,
                performDupIndexCheckAndThrowExceptionIfFailed, andDo);
        }
    }
}