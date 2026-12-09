using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box;

namespace WizardOfOz.Witch.Engine
{
    interface StateSaver
    {
        void AddStateTo(StateCollector stateCollector);
    }

    interface StateCollector
    {
        void Add(SavedState state);
    }

    interface SavedState
    {
        void Restore();
        void RestoreWithoutLocalColumns();
    }
    class NullSavedState : SavedState
    {
        public void Restore()
        {
        }
        public void RestoreWithoutLocalColumns()
        {
            Restore();
        }
    }
    class DummyStateCollector:StateCollector
    {
        DummyStateCollector()
        {
        }

        public static DummyStateCollector Instance = new DummyStateCollector();
        public void Add(SavedState state)
        {
            
        }
    }
    class SavedStateClass : SavedState,StateCollector
    {
        List<SavedState> _state;

        public SavedStateClass()
        {
            _state = new List<SavedState>();
        }
        SavedStateClass(int capacity)
        {
            _state = new List<SavedState>(capacity);
        }


        public void Add(SavedState state)
        {
            _state.Add(state);
        }

        public void Restore()
        {
            foreach (SavedState state in _state)
            {
                state.Restore();
            }
        }
        public override string ToString()
        {
            StringBuilder result = new StringBuilder();
            foreach (object state in _state)
            {
                if (result.Length > 0)
                    result.Append(", ");
                result.Append(state.ToString());
            }
            return "{"+result.ToString()+"}";
        }

        public SavedStateClass CreateWithSameCapacity()
        {
            return new SavedStateClass(_state.Capacity);
        }

        public void Clear()
        {
            _state.Clear();
        }

        public void RestoreWithoutLocalColumns()
        {
            foreach (SavedState state in _state)
            {
                state.RestoreWithoutLocalColumns();
            }
        }
    }

    class SavedStateCommand : SavedState
    {
        Action _restoreState;

        public SavedStateCommand(Action restoreState)
        {
            _restoreState = restoreState;
        }

        public void Restore()
        {
            _restoreState();
        }

        public void RestoreWithoutLocalColumns()
        {
            Restore();
        }
    }
}