using System;
using System.Drawing;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.UI;

namespace WizardOfOz.Witch.UI
{
    interface UntypedProperty
    {
        void SetSuspendManager(Func<Suspended> manager, SuspendedCommandStillValid commandStillValid);
        void SwitchToSimpleMode();
    }

    class Property<propertyType> : UntypedProperty, SchemaHelperProperty<propertyType>
    {
        public delegate void Apply(propertyType value);
        Func<Suspended> _suspended;

        Apply _applyValue;
        Apply _applyValueWithoutSuspend;
        Func<propertyType, propertyType, bool> _equals;

        bool _simpleMode = false;
        public Property(propertyType defaultValue)
            : this(delegate { }, defaultValue, true, false)
        {
        }
        public Property(Func<propertyType> defaultValue)
            : this(delegate { }, defaultValue, true, false, delegate { })
        {
        }

        public Property(Apply applyValue, propertyType defaultValue)
            : this(applyValue, defaultValue, true, false)
        {
        }
        public Property(Apply applyValue, Func<propertyType> defaultValue)
            : this(applyValue, defaultValue, true, false, delegate { })
        {
        }
        bool _notifyChangesOnly = true;
        public Property(Apply applyValue, propertyType defaultValue, bool notifyChangesOnly)
            : this(applyValue, defaultValue, notifyChangesOnly, false)
        {
            _notifyChangesOnly = notifyChangesOnly;
        }
        public Property(Apply applyValue, propertyType defaultValue, bool notifyChangesOnly, bool applyImmdediatly)
            : this(applyValue, delegate { return defaultValue; }, notifyChangesOnly, applyImmdediatly, delegate { })
        {
        }

        public Property(Apply applyValue, Func<propertyType> defaultValue, bool notifyChangesOnly, bool applyImmdediatly, Apply applyValueWithoutSuspending)
            : this(applyValue, defaultValue, notifyChangesOnly, applyImmdediatly, applyValueWithoutSuspending, (a, b) => a.Equals(b))
        {
        }

        public Property(Apply applyValue, Func<propertyType> defaultValue, bool notifyChangesOnly, bool applyImmdediatly, Apply applyValueWithoutSuspending, Func<propertyType, propertyType, bool> equals)
        {
            _applyValue = applyValue;
            _applyValueWithoutSuspend = applyValueWithoutSuspending;
            _currentValue = new IFuncBRidgeToFunc<propertyType>(defaultValue);
            _lastAppliedValue = _currentValue.Get();
            _notifyChangesOnly = notifyChangesOnly;
            _equals = equals;
            if (applyImmdediatly)
                ApplyValueFull(_currentValue.Get());
        }

        void ApplyValueFull(propertyType value)
        {
            _applyValueWithoutSuspend(value);
            ApplyValue(value);
        }

        void ApplyValue(propertyType value)
        {
            _applyValue(value);
            _lastAppliedValue = value;
        }

        IFunc<propertyType> _currentValue;


        public propertyType Value
        {
            get
            {
                return _currentValue.Get();
            }
            set
            {
                SetValue(value,false);
                _changeObserver.ValueWasChanged(value);
            }
        }

        PropertyValueChangedMonitor<propertyType> _changeObserver =
            DummyPropertyValueChangeMonitor<propertyType>.Instance;

        public void SetValueChangedObserver(PropertyValueChangedMonitor<propertyType> observer)
        {
            _changeObserver = observer;
        }

        public void LockValue(propertyType value)
        {
            propertyType currentValue = _currentValue.Get();

            SetValue(value,true);
            if (_unlockValue==null)
                _unlockValue = () => currentValue;
        }

        public void UnlockValue()
        {
            Func<propertyType> uc = _unlockValue;
            if (uc != null)
            {
                _unlockValue = null;
                SetValue(uc(),true);
            }

        }
        Func<propertyType> _unlockValue = null;
        Guid _myGuid = Guid.NewGuid();

        bool AreNotEqual(propertyType a, propertyType b)
        {
            if (!_notifyChangesOnly || !CheckEquality(a, b))
                return true;
            return false;
        }

        void SetValue(propertyType value,bool fromLock)
        {
            if (_unlockValue != null && !fromLock)
            {
                _unlockValue = () => value;
                return;
            }

            if (_simpleMode)
            {
                if (AreNotEqual(value, _currentValue.Get()))
                {
                    _currentValue = new IFuncConstant<propertyType>(value);
                    ApplyValueFull(value);
                }
                return;
            }

            propertyType oldValue = _currentValue.Get();
            _currentValue = new IFuncConstant<propertyType>(value);



            if (AreNotEqual(_currentValue.Get(), oldValue))
                _applyValueWithoutSuspend(_currentValue.Get());

            if (_suspended != null && _suspended() != null)
            {
                _flush =
                    () =>
                    {
                        if (AreNotEqual(_currentValue.Get(), _lastAppliedValue))
                            ApplyValue(_currentValue.Get());
                    };

                _suspended().AddSuspendedCommandWithId(_myGuid, _flush, _commandStillValid);
            }
            else
            {
                if (AreNotEqual(_currentValue.Get(), oldValue))
                    ApplyValue(_currentValue.Get());
            }
        }

        SuspendedCommandStillValid _commandStillValid = delegate { return true; };
        public void SetSuspendManager(Func<Suspended> manager, SuspendedCommandStillValid commandStillValid)
        {
            _suspended = manager;
            _commandStillValid = commandStillValid;
        }

        public void SwitchToSimpleMode()
        {
            _simpleMode = true;
        }



        Action _flush = () => { };
        public void Flush()
        {
            _flush();
            _flush = () => { };
        }

        public void ReApply()
        {
            ApplyValueFull(_currentValue.Get());
        }

        bool CheckEquality(propertyType a, propertyType b)
        {
            if (a == null)
                return b == null;
            else
                return _equals(a, b);
        }



        propertyType _lastAppliedValue = default(propertyType);

        public void ResetToDefaultValue(Func<propertyType> defaultValue)
        {
            _currentValue = new IFuncBRidgeToFunc<propertyType>(defaultValue);
            ApplyValueFull(_currentValue.Get());
        }

        public propertyType GetValueUnlocked()
        {
            if (_unlockValue == null)
                return Value;
            else
                return _unlockValue();
        }
    }

    class PropertyWithPreviewChange<propertyType> : SchemaHelperProperty<propertyType>, UntypedProperty
    {
        Property<propertyType> _property;

        public PropertyWithPreviewChange(Func<propertyType> getBaseValue, Action<propertyType> setValue)
        {
            _property = new Property<propertyType>(delegate(propertyType value)
                                                       {
                                                           _getValue = getBaseValue;
                                                           setValue(value);
                                                           _getValue = GetValue;
                                                       }, getBaseValue());
            _getValue = GetValue;

        }
        propertyType GetValue()
        {
            return _property.Value;
        }

        Func<propertyType> _getValue;
        public propertyType Value
        {
            get
            {
                return _getValue();
            }
            set
            {
                _property.Value = value;
            }
        }

        public void SetValueChangedObserver(PropertyValueChangedMonitor<propertyType> observer)
        {
            _property.SetValueChangedObserver(observer);
        }

        public void SetSuspendManager(Func<Suspended> manager, SuspendedCommandStillValid commandStillValid)
        {
            ((UntypedProperty)_property).SetSuspendManager(manager, commandStillValid);
        }

        public void SwitchToSimpleMode()
        {
            ((UntypedProperty)_property).SwitchToSimpleMode();
        }
    }
}
