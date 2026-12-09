using System;
using Firefly.Box;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Flow;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.Engine;
using Type = Firefly.Box.Flow.FlowMode;
using Firefly.Box.Advanced;

namespace Firefly.Box.Flow
{
    /// <summary>
    /// Determines the navigation mode between controls.
    /// </summary>
    /// <remarks>
    /// Usually used with <see cref="UIController"/> using object return by the <see cref="Firefly.Box.UIController.AdvancedSettings.UseUserFlow"/> method.
    /// </remarks>
    /// <MYEXAMPLE code="DemoFlowMode">FlowMode</MYEXAMPLE>
    public enum FlowMode
    {
        /// <summary>
        /// The user is navigating between columns using the <see cref="Command.GoToNextControl"/> or <see cref="Command.GoToPreviousControl"/> commands, which are mapped by default to the Tab and Shift Tab keys accordingly.
        /// </summary>
        Tab,
        /// <summary>
        /// The user is either navigating using the mouse in the current row or leaving the current row.
        /// </summary>
        Skip,
        /// <summary>
        /// A combination of <see cref="Tab"/> and <see cref="Skip"/>
        /// </summary>
        TabOrSkip,
        /// <summary>
        /// When the user is parked on the next selected column and invokes the <see cref="Command.Expand"/> <see cref="Command"/>. After the <see cref="Command"/> execution, th user will return to the property that originated the <see cref="Command.Expand"/> <see cref="Command"/>.
        /// </summary>
        ExpandBefore,
        /// <summary>
        /// When the user is parked on the previous selected propert and invokes the <see cref="Command.Expand"/> <see cref="Command"/>. After the <see cref="Command"/> execution the user will park on the next column.
        /// </summary>
        ExpandAfter
    }

    /// <summary>
    /// Used to specifiy the direction of the user navigation between controls, acording to their <see cref="ControlBase.TabIndex"/>
    /// .TabIndex"/>
    /// </summary>
    public enum Direction
    {
        /// <summary>
        /// Forward in ascending order.
        /// </summary>
        Forward,
        /// <summary>
        /// Backward in descending order
        /// </summary>
        Backward,
        /// <summary>
        /// Means that the direction doesn't matter
        /// </summary>
        Any
    }
}

namespace WizardOfOz.Witch.Engine
{
    class FlowClass : UserFlowConditionalItem, FlowForRunTask
    {
        UserFlowItem _item;
        Func<bool> _condition = Bool.Yes;


        Type _flowType = Type.TabOrSkip;
        Direction _direction = Direction.Any;
        public FlowClass(UserFlowItem item)
        {
            _item = item;
        }


        public FlowClass(Func<bool> canFocus, Type defaultFlowMode, Direction defaultDirection)
            : this(null)
        {
            _condition = canFocus;
            _flowType = defaultFlowMode;
            _direction = defaultDirection;
        }

        public void ActivateFlow(UserFlowItemActivationResult result, FlowMode mode, Direction direction, bool requiresTabStop, DuplicateIndexCheckHelper helper, bool noData, FlowMode flowModeForColumns, Action<Action> runInputValidation, Action<Action, FlowActionVisitor> runInFlowContext)
        {
            if (!_condition()) return;
            if (!Check(mode, direction)) return;
            _item.ActivateFlow(result);
        }
        public void SetToNull()
        {
        }


        bool TypeMatches(Type type)
        {
            if (type == Type.ExpandBefore || type == Type.ExpandAfter) return type == _flowType;
            if (_flowType == Type.TabOrSkip) return true;
            return _flowType == type;
        }
        bool DirectionMatches(Direction direction)
        {
            if (_direction == Direction.Any || direction == Direction.Any) return true;
            return _direction == direction;
        }


        public bool CanYouExpandBefore()
        {
            return _flowType == Type.ExpandBefore && _condition();
        }

        public bool CanYouExpandAfter()
        {
            return _flowType == Type.ExpandAfter && _condition();
        }


        internal bool Check(Type type, Direction direction)
        {
            if (!DirectionMatches(direction)) return false;
            if (!TypeMatches(type)) return false;
            return true;
        }

        public bool CanFocus
        {
            set { _condition = Bool.From(value); }
        }



        public void CanFocusWhen(Func<bool> condition)
        {
            _condition = condition;
        }

        public void CanFocusWhen(Func<bool> condition, Type mode)
        {
            _condition = condition;
            _flowType = mode;
        }

        public void CanFocusWhen(Func<bool> condition, Direction direction)
        {
            _condition = condition;
            _direction = direction;
        }

        public void CanFocusWhen(Func<bool> condition, Type mode, Direction direction)
        {
            _condition = condition;
            _flowType = mode;
            _direction = direction;
        }

        public void CanFocusWhen(Type type, Direction direction)
        {
            _flowType = type;
            _direction = direction;
        }

        public void CanFocusWhen(Direction direction)
        {
            _direction = direction;
        }

        public void CanFocusWhen(Type type)
        {
            _flowType = type;
        }
        public void LeaveColumn(Action andDo, LeaveColumnBehavior leaveColumnBehavior, DuplicateIndexCheckHelper helper)
        {
            andDo();
        }

        public bool LeaveColumnWithFlowBackwardInExpand()
        {
            return false;
        }

        public void WhoAreYouReally(UnderlyingUserFlowObjectVisitor visitor)
        {
        }

        public bool CheckEnabled()
        {
            return _condition();
        }

        public bool ParkOnTask()
        {
            return false;
        }

        internal void DoIfEnabled(Action command)
        {
            if (_condition())
                command();
        }

        public Type GetFlowMode()
        {
            return _flowType;
        }

        public bool CheckEntireCondition(Type type, Direction direction, bool requiresTabStop)
        {
            if (!_condition()) return false;
            return Check(type, direction);

        }

        public void RunExpandBeforeOrAfter(UserFlowConditionalItem item, RunExpandResult result, Action noExpandBeforeOrAfter)
        {
            switch (this._flowType)
            {
                case Type.ExpandAfter:
                    result(-1, item);
                    break;
                case Type.ExpandBefore:
                    result(1, item);
                    break;
                default:
                    noExpandBeforeOrAfter();
                    break;
            }
        }

        public void RunExpandBeforeOrAfter(RunExpandResult result, Action noExpandBeforeOrAfter)
        {
            RunExpandBeforeOrAfter(this, result, noExpandBeforeOrAfter);
        }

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

        public FlowClass GetISelectInFlow()
        {
            return this;
        }

        public bool IsSameAs(UserFlowConditionalItem item)
        {
            return false;
        }

        public bool IsSameAs(FlowForRunTask flow)
        {
            return false;
        }
    }
}
