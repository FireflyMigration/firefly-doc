
using System;
using System.Collections.Generic;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Flow;
using WizardOfOz.Witch.Types;

namespace WizardOfOz.Witch.Engine
{
    class BlockInFlow
    {
        FlowClass _myFlow = new FlowClass(null);

        myEndBlock _myEndBlock;
        MainBlockGroup _blockGroupStart;
        System.Collections.Generic.List<GroupInBlock> _groups = new List<GroupInBlock>();
        public BlockInFlow()
        {
            _blockGroupStart = new MainBlockGroup(this);
            _groups.Add(_blockGroupStart);
        }
        public FlowClass GetFlowSettings()
        {
            return _myFlow;
        }
        public UserFlowConditionalItem GetBlocksConditionalItem()
        {
            return _blockGroupStart;
        }
        public UserFlowConditionalItem AddElseBlock(Func<bool> condition)
        {
            ElseGroup start = new ElseGroup(condition, this);
            _groups.Add(start);
            return start;
        }
        internal UserFlowConditionalItem CreateEndBlockUserFlowItem()
        {
            if (_myEndBlock != null)
                throw new InvalidOperationException("this block has already ended, there is a mismatch between start and end blocks");
            _myEndBlock = new myEndBlock(this);
            return _myEndBlock;
        }
        abstract class GroupInBlock : UserFlowConditionalItem
        {
            public abstract bool CheckCondition();
            public abstract void ActivateFlow(UserFlowItemActivationResult result, FlowMode mode, Direction direction, bool requiresTabStop, DuplicateIndexCheckHelper helper, bool noData, FlowMode flowModeForColumns, Action<Action> runInputValidation, Action<Action, FlowActionVisitor> runInFlowContext);
            public abstract bool CanYouExpandBefore();
            public abstract bool CanYouExpandAfter();

            public void LeaveColumn(Action andDo, LeaveColumnBehavior leaveColumnBehavior, DuplicateIndexCheckHelper helper) {
                andDo(); }

            public bool LeaveColumnWithFlowBackwardInExpand()
            {
                return false;
            }

            public abstract void WhoAreYouReally(UnderlyingUserFlowObjectVisitor visitor);

            public bool CheckEnabled()
            {
                return CheckCondition();
            }

            public abstract void RunExpandBeforeOrAfter(RunExpandResult result, Action noExpandBeforeOrAfter);

            public void LeaveControlWithoutCommiting()
            {
            }

            public void SaveDataAndDo(Action what, Action gotoNextControl)
            {
                what();
            }

            public void ActivateFlowTemplateMode(UserFlowItemActivationResult result)
            {
                
            }

            public bool AreYou(ColumnBase column)
            {
                return false;
            }

            public bool CanBeParkedOnWhenIdle()
            {
                return false;
            }

            public bool IsSameAs(UserFlowConditionalItem item)
            {
                return item == this;
            }
        }
        class MainBlockGroup : GroupInBlock
        {
            BlockInFlow _parent;
            public MainBlockGroup(BlockInFlow parent)
            {
                _parent = parent;
            }
            public override bool CheckCondition()
            {
                return _parent._myFlow.CheckEnabled();
            }
            public override void ActivateFlow(UserFlowItemActivationResult result, FlowMode mode, Direction direction, bool requiresTabStop, DuplicateIndexCheckHelper helper, bool noData, FlowMode flowModeForColumns, Action<Action> runInputValidation, Action<Action, FlowActionVisitor> runInFlowContext)
            {
                if (direction != Direction.Backward)
                {
                    if (_parent._myFlow.Check(mode, direction))
                    {
                        foreach (GroupInBlock start in _parent._groups)
                        {
                            if (start.CheckCondition())
                            {
                                result.MovePositionTo(start);
                                result.SwitchToStepModeIfYouAreTryingToMoveInFastModeToBetween(
                                    _parent._blockGroupStart, start);
                                return;
                            }
                        }
                    }
                    if (_parent._myEndBlock == null)
                        throw new MissingEndBlockException();
                    result.MovePositionTo(_parent._myEndBlock);
                    result.SwitchToStepModeIfYouAreTryingToMoveInFastModeToBetween(_parent._blockGroupStart,
                                                                                   _parent._myEndBlock);
                }
            }
            public override bool CanYouExpandBefore()
            {
                return false;
            }

            public override bool CanYouExpandAfter()
            {
                if (_parent._myFlow.Check(FlowMode.ExpandAfter, Direction.Any))
                {
                    return AtLeastOneConditionInTheBlockIsTrue();
                }
                return false;
            }

            public bool AtLeastOneConditionInTheBlockIsTrue()
            {
                foreach (GroupInBlock start in _parent._groups)
                {
                    if (start.CheckCondition()) return true;
                }
                return false;
            }

            public override void WhoAreYouReally(UnderlyingUserFlowObjectVisitor visitor)
            {
                visitor.IamStartBlock(this, _parent._myEndBlock);
            }

            public override void RunExpandBeforeOrAfter(RunExpandResult result, Action noExpandBeforeOrAfter)
            {
                switch (_parent._myFlow.GetFlowMode())
                {
                    case FlowMode.ExpandAfter:
                        result(-1, this);
                        break;
                    case FlowMode.ExpandBefore:
                        result(1, _parent._myEndBlock);
                        break;
                    default:
                        noExpandBeforeOrAfter();
                        break;
                }
            }

            public FlowMode GetFlowMode()
            {
                return _parent._myFlow.GetFlowMode();
            }
        }
        class ElseGroup : GroupInBlock
        {
            Func<bool> _condition;
            BlockInFlow _parent;
            public ElseGroup(Func<bool> condition, BlockInFlow parent)
            {
                _condition = condition;
                _parent = parent;
            }
            public override void ActivateFlow(UserFlowItemActivationResult result, FlowMode mode, Direction direction, bool requiresTabStop, DuplicateIndexCheckHelper helper, bool noData, FlowMode flowModeForColumns, Action<Action> runInputValidation, Action<Action, FlowActionVisitor> runInFlowContext)
            {
                if (direction == Direction.Backward)
                {
                    result.MovePositionTo(_parent._blockGroupStart);
                    return;
                }
                result.MovePositionTo(_parent._myEndBlock);
                return;
            }
            public override bool CanYouExpandBefore()
            {
                return false;
            }
            public override bool CanYouExpandAfter()
            {
                return false;
            }
            public override bool CheckCondition()
            {
                return _condition();
            }

            public override void WhoAreYouReally(UnderlyingUserFlowObjectVisitor visitor)
            {
            }
            public override void RunExpandBeforeOrAfter(RunExpandResult result, Action noExpandBeforeOrAfter)
            {
                throw new NotImplementedException();
            }
        }
        class myEndBlock : UserFlowConditionalItem
        {
            BlockInFlow _parent;
            public myEndBlock(BlockInFlow parent)
            {
                _parent = parent;
            }
            public void ActivateFlow(UserFlowItemActivationResult result, FlowMode mode, Direction direction, bool requiresTabStop, DuplicateIndexCheckHelper helper, bool noData, FlowMode flowModeForColumns, Action<Action> runInputValidation, Action<Action, FlowActionVisitor> runInFlowContext)
            {
                if (direction == Direction.Backward)
                {
                    if (_parent._myFlow.Check(mode, direction))
                    {
                        int i = 0;
                        foreach (GroupInBlock groupStart in _parent._groups)
                        {
                            if (groupStart.CheckCondition())
                            {
                                UserFlowConditionalItem targetItem;
                                if (i < _parent._groups.Count - 1)
                                    targetItem = _parent._groups[i + 1];
                                else
                                    targetItem = _parent._myEndBlock;
                                result.MovePositionTo(targetItem);
                                result.SwitchToStepModeIfYouAreTryingToMoveInFastModeToBetween(targetItem, _parent._myEndBlock);
                                return;
                            }
                            i++;
                        }
                    }
                    result.MovePositionTo(_parent._blockGroupStart);
                    result.SwitchToStepModeIfYouAreTryingToMoveInFastModeToBetween(_parent._blockGroupStart, _parent._myEndBlock);
                    return;
                }
                if (mode == FlowMode.ExpandBefore)
                {
                    if (_parent._myFlow.Check(mode, direction))
                    {
                        foreach (GroupInBlock groupStart in _parent._groups)
                        {
                            if (groupStart.CheckCondition())
                            {
                                result.MovePositionTo(groupStart);
                                return;
                            }
                        }
                    }
                }
            }
            public bool CanYouExpandBefore()
            {
                return _parent._blockGroupStart.GetFlowMode() == FlowMode.ExpandBefore &&
                       _parent._blockGroupStart.AtLeastOneConditionInTheBlockIsTrue();
            }

            public bool CanYouExpandAfter()
            {
                return false;
            }

            public void LeaveColumn(Action andDo, LeaveColumnBehavior leaveColumnBehavior, DuplicateIndexCheckHelper helper) {
                andDo(); }

            public bool LeaveColumnWithFlowBackwardInExpand()
            {
                return false;
            }

            public void WhoAreYouReally(UnderlyingUserFlowObjectVisitor visitor)
            {
                visitor.IamEndBlock();
            }

            public bool CheckEnabled()
            {
                return true;
            }

            public void RunExpandBeforeOrAfter(RunExpandResult result, Action noExpandBeforeOrAfter)
            {
                
            }

            public void LeaveControlWithoutCommiting()
            {
            }

            public void SaveDataAndDo(Action what, Action gotoNextControl)
            {
                
            }

            public void ActivateFlowTemplateMode(UserFlowItemActivationResult result)
            {
            }

            public bool AreYou(ColumnBase column)
            {
                return false;
            }

            public bool CanBeParkedOnWhenIdle()
            {
                return false;
            }

            public bool IsSameAs(UserFlowConditionalItem item)
            {
                return item == this;
            }
        }
    }
}