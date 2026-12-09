using System;
using System.Collections.Generic;
using Firefly.Box;

namespace WizardOfOz.Witch.Engine
{
    class AllowActivityValue
    {
        bool _lastValue;
        public AllowActivityValue(bool defaultValue)
        {
            _lastValue = defaultValue;
            SetValue(() => defaultValue);
        }

        List<System.Action<bool>> _listeners = new List<Action<bool>>();
        Func<bool> _expression;
        public void SetValue(Func<bool> reference)
        {
            _expression =
                () =>
                {
                    _evaluating = true;
                    try
                    {
                        var x = reference();
                        _listeners.ForEach(action => action(x));
                        return x;
                    }
                    finally
                    {
                        _evaluating = false;
                    }
                };
        }
        public void SetValue(bool value)
        {
            SetValue(Bool.From(value));
            GetValue();
        }

        bool _evaluating = false;

        public void AddListener(Action<bool> listener, Action<Action> sendDisposeCommandToMe)
        {
            _listeners.Add(listener);
            listener(_lastValue);
            sendDisposeCommandToMe(delegate { _listeners.Remove(listener); });
        }

        public bool GetValue()
        {
            if (_evaluating)
                return _lastValue;
            return _lastValue = _expression();
        }

        public bool GetLastValue()
        {
            return _lastValue;
        }
    }
}
