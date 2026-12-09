using System;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Flow;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.UI;

namespace WizardOfOz.Witch.Engine
{
    internal interface UserFlowConditionalItem : ParkedColumn
    {
        void ActivateFlow(UserFlowItemActivationResult result, FlowMode mode, Direction direction, bool requiresTabStop, DuplicateIndexCheckHelper helper, bool noData, FlowMode flowModeForColumns, Action<Action> runInputValidation, Action<Action, FlowActionVisitor> runInFlowContext);
        bool CanYouExpandBefore();
        bool CanYouExpandAfter();
        void WhoAreYouReally(UnderlyingUserFlowObjectVisitor visitor);
        bool CheckEnabled();
        void RunExpandBeforeOrAfter(RunExpandResult result, System.Action noExpandBeforeOrAfter);
        void ActivateFlowTemplateMode(UserFlowItemActivationResult result);
        bool AreYou(ColumnBase column);
        bool CanBeParkedOnWhenIdle();
        bool IsSameAs(UserFlowConditionalItem item);
    }

    interface ParkedColumn
    {
        void LeaveControlWithoutCommiting();
        void SaveDataAndDo(Action what, Action gotoNextControl);
        void LeaveColumn(Action andDo, LeaveColumnBehavior leaveColumnBehavior, DuplicateIndexCheckHelper helper);
        bool LeaveColumnWithFlowBackwardInExpand();
    }

    class DummyParkedColumn : ParkedColumn
    {
        public void LeaveControlWithoutCommiting()
        {
        }

        public void SaveDataAndDo(Action what, Action gotoNextControl)
        {
            what();
        }

        public void LeaveColumn(Action andDo, LeaveColumnBehavior leaveColumnBehavior, DuplicateIndexCheckHelper helper)
        {
            andDo();
        }

        public bool LeaveColumnWithFlowBackwardInExpand()
        {
            return false;
        }
    }

    delegate void RunExpandResult(int expandItemPositionedThisMuch, UserFlowConditionalItem afterThisItem);

    internal interface UnderlyingUserFlowObjectVisitor
    {
        void Iam(ControlForFlow control);
        void Iam(CachedTaskBase taskFactory);
        void Iam(Command command);
        void IamStartBlock(UserFlowConditionalItem blockStart, UserFlowConditionalItem blockEnd);
        void IamEndBlock();
    }
    class UnderlyingUserFlowObjectVisitorBase:UnderlyingUserFlowObjectVisitor
    {
        public virtual void Iam(ControlForFlow control)
        {
            
        }

        public virtual void Iam(CachedTaskBase taskFactory)
        {
        }

        public virtual void Iam(Command command)
        {
        }

        public virtual void IamStartBlock(UserFlowConditionalItem blockStart, UserFlowConditionalItem blockEnd)
        {
        }

        public virtual void IamEndBlock()
        {
        }
    }

    class UnderlyingUserFlowObjectVisitorClass : UnderlyingUserFlowObjectVisitor
    {
        ControlForFlow _control;
        CachedTaskBase _taskFactory;
        Command _command;

        public CachedTaskBase ResultTaskFactory { get { return _taskFactory; } }
        public Command ResultCommand { get { return _command; } }

        public void Iam(ControlForFlow control)
        {
            _control = control;
        }

        public bool Check(IControl c)
        {
            return _control != null && _control.AreYou(c);
        }

        public void Iam(CachedTaskBase taskFactory)
        {
            _taskFactory = taskFactory;
        }

        public void Iam(Command command)
        {
            _command = command;
        }

        public void IamStartBlock(UserFlowConditionalItem blockStart, UserFlowConditionalItem blockEnd)
        {
            
        }

        public void IamEndBlock()
        {
        }
    }

    class CheckIfFlowItemIsControl : UnderlyingUserFlowObjectVisitorBase
    {
        public bool Result;
        public override void Iam(ControlForFlow control)
        {
            Result = true;
        }
    }
}