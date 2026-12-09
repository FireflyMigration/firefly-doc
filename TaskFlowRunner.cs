using System;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Interop;
using Firefly.Box.UnderConstruction.Advanced;

namespace WizardOfOz.Witch.Engine
{
    interface TaskFlowRunner : ContextRunner
    {
        void UserChangedValueReevaluateExpand();
        bool IsNewRow();
        void GroupLeave(Group group);
        void GroupEnter(Group group);
        void InvokeComEvent(Command command, bool immediate, object[] args);
        void ForEachObjectColumnEvent(ColumnBase comColumn, Action<string> doThis);

        void AddDeltaOf(ColumnBase column, Action<Number> addValue, Func<Number> expression);
        void RefreshControl(Action refresh);
    }

    abstract class FlowEventBase : FlowAction
    {
        public abstract void Do();
    }

    class FlowEvent : FlowEventBase
    {
        public event Action e;
        public override void Do()
        {
            if (e != null)
                e();
        }
    }

    class dummyTaskFlowRunner : TaskFlowRunner
    {
        public static dummyTaskFlowRunner Instance = new dummyTaskFlowRunner();
        public void Run(Action command)
        {
            if (command != null) command();
        }

        public void UserChangedValueReevaluateExpand()
        {

        }

        public bool IsNewRow()
        {
            return false;
        }

        public void GroupLeave(Group group)
        {

        }

        public void GroupEnter(Group group)
        {

        }

        public void InvokeComEvent(Command command, bool immediate, object[] args)
        {
        }

        public void ForEachObjectColumnEvent(ColumnBase comColumn, Action<string> doThis)
        {
        }

        public void RunInContext(Action command)
        {
            command();
        }

        public ContextInstance CreateContextInstance()
        {
            return DummyContextInstance.Instance;
        }

        public void AddDeltaOf(ColumnBase column, Action<Number> addValue, Func<Number> expression)
        {
            throw new InvalidOperationException("Add Delta Of is only valid in the context of a controller");
        }

        public void RefreshControl(Action refresh)
        {
        }
    }
    interface FlowAction
    {
        void Do();

    }
    class IActionBridgeToAction : IAction
    {
        readonly Action _action;

        public IActionBridgeToAction(Action action)
        {
            _action = action;
        }

        public void Do()
        {
            _action();
        }
    }

    class FuncBridgeToIAction<T> : IAction
    {
        public T Result;

        Func<T> _func;

        public FuncBridgeToIAction(Func<T> func)
        {
            _func = func;
        }

        public void Do()
        {
            Result = _func();
        }
    }


}