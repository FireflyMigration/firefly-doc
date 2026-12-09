using System;

namespace Firefly.Box.Engine
{
    interface TaskExit
    {
        bool BeforeEnterRow();
        bool AfterLeaveRow();
        bool TaskShouldEndNow();
    }
    class DoNotExit : TaskExit
    {
        public bool BeforeEnterRow()
        {
            return false;
        }

        public bool AfterLeaveRow()
        {
            return false;
        }

        public bool TaskShouldEndNow()
        {
            return false;
        }

        static internal DoNotExit Instance = new DoNotExit();
    }
    class ExitBeforeEnterRowClass : TaskExit
    {
        Func<bool> _condition;

        public ExitBeforeEnterRowClass(Func<bool> condition)
        {
            _condition = condition;
        }

        public bool BeforeEnterRow()
        {
            return _condition();
        }

        public bool AfterLeaveRow()
        {
            return false;
        }
        public bool TaskShouldEndNow()
        {
            return false;
        }
    }
    class ExitAfterLeaveRowClass : TaskExit
    {
        Func<bool> _condition;

        public ExitAfterLeaveRowClass(Func<bool> condition)
        {
            _condition = condition;
        }

        public bool BeforeEnterRow()
        {
            return false;
        }

        public bool AfterLeaveRow()
        {
            return _condition();
        }

        public bool TaskShouldEndNow()
        {
            return false;
        }
    }
    class ExitAsSoonAsPossible : TaskExit
    {
        Func<bool> _condition;

        public ExitAsSoonAsPossible(Func<bool> condition)
        {
            _condition = condition;
        }

        public bool BeforeEnterRow()
        {
            return _condition();
        }

        public bool AfterLeaveRow()
        {
            return _conditionIsTrue || _condition();
        }

        bool _conditionIsTrue;
        public bool TaskShouldEndNow()
        {
            _conditionIsTrue = _condition();
            return _conditionIsTrue;
        }
    }
}
