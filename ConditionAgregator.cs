using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box.Advanced;

namespace Firefly.Box.Engine
{
    interface ConditionSourceCollector
    {
        void AddSource(System.Action<System.Action<bool>> source);
        void AddSource(Func<bool> source);
    }
    class ConditionAgregator
    {
        List<System.Action<bool>>  _listeners = new List<Action<bool>>();
        bool _currentValue = true;
        public ConditionAgregator(System.Action<ConditionSourceCollector> addConditionsTo)
        {
            addConditionsTo(new myConditionSourceCollector(this));
            ReEvaluateValue();
        }

        class myConditionSourceCollector : ConditionSourceCollector
        {
            ConditionAgregator _parent;

            public myConditionSourceCollector(ConditionAgregator parent)
            {
                _parent = parent;
            }

            public void AddSource(System.Action<System.Action<bool>> source)
            {

                aPushSource s = new aPushSource(_parent);
                AddSource(s.GetLastValue);
                source(s.SetValue);
                
            }
            public void AddSource(Func<bool> source)
            {
                _parent._sources.Add(source);
            }
        }
        
        public void ReEvaluateValue()
        {
            bool prevCurrentValue = _currentValue;
            _currentValue = true;
            foreach (Func<bool> source in _sources)
            {
                if (!source())
                {
                    _currentValue = false;
                    break;
                }
            }
            if (prevCurrentValue!=_currentValue)
                foreach (Action<bool> action in _listeners)
                {
                    action(_currentValue);
                }
        }

        List<Func<bool>> _sources = new List<Func<bool>>();
        class aPushSource
        {
            bool _value;
            ConditionAgregator _parent;

            public aPushSource(ConditionAgregator parent)
            {
                _parent = parent;
            }

            public void SetValue(bool value)
            {
                _value = value;
                _parent.ReEvaluateValue();

            }
            public bool GetLastValue()
            {
                return _value;
            }
        }
        public void AddListener(System.Action<bool> listener)
        {
            _listeners.Add(listener);
            listener(_currentValue);
        }

    }

}
