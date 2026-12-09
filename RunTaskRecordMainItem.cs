using System;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Flow;

namespace WizardOfOz.Witch.Engine
{
    class RunTaskUserFlowItem : UserFlowConditionalItem
    {
        FlowClass _flow;
        FlowForRunTask _flowForRunTask;

        Action _runTask;
        CachedTaskBase _taskFactory;

        public RunTaskUserFlowItem(CachedTaskBase taskFactory, FlowForRunTask flowForRunTask, Action runTask)
        {
            _runTask = runTask;
            _taskFactory = taskFactory;
            _flow = new FlowClass(null);
            _flowForRunTask = flowForRunTask ?? _flow;
        }

        public RunTaskUserFlowItem(CachedTaskBase taskFactory, Action runTask) : this(taskFactory, null, runTask)
        {
        }

        public RunTaskUserFlowItem(Func<Task> task, FlowForRunTask flowForRunTask, Action runTask) : this(new myCachedTask(task), flowForRunTask, runTask) { }
        class myCachedTask : CachedTaskBase
        {
            Func<Task> _taskBase;

            public myCachedTask(Func<Task> taskBase)
            {
                _taskBase = taskBase;
            }

            public bool CreatedThisTask(Task task)
            {
                return _taskBase() == task;
            }

            public void IfYourTaskIsOfTheSameTypeAs(object thisTask, Action runThis)
            {
                throw new NotImplementedException();
            }
        }

        public void ActivateFlow(UserFlowItemActivationResult result, FlowMode mode, Direction direction, bool requiresTabStop, DuplicateIndexCheckHelper helper, bool noData, FlowMode flowModeForColumns, Action<Action> runInputValidation, Action<Action, FlowActionVisitor> runInFlowContext)
        {
            if (_flowForRunTask.CheckEntireCondition(mode, direction, requiresTabStop))
                result.WrapRunnedTask(_runTask, _flowForRunTask.ParkOnTask());
        }

        public bool CanYouExpandBefore()
        {
            return _flow.CanYouExpandBefore();
        }

        public bool CanYouExpandAfter()
        {
            return _flow.CanYouExpandAfter();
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
            _flow.DoIfEnabled(delegate { visitor.Iam(_taskFactory); });
        }

        public bool CheckEnabled()
        {
            return _flowForRunTask.CheckEnabled();
        }

        public void RunExpandBeforeOrAfter(RunExpandResult result, Action noExpandBeforeOrAfter)
        {
            _flow.RunExpandBeforeOrAfter(this, result, noExpandBeforeOrAfter);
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
            return _flowForRunTask.CanBeParkedOnWhenIdle();
        }

        public FlowClass GetFlow()
        {
            return _flow;
        }

        public bool IsSameAs(UserFlowConditionalItem item)
        {
            var x = item as RunTaskUserFlowItem;
            if (x == null) return false;
            return _flowForRunTask.IsSameAs(x._flowForRunTask);
        }
    }
}
