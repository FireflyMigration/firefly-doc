using System;
using System.Collections.Generic;
using System.ComponentModel;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.UI
{
    class SchemeHelper<Type> : object
    {
        Type _value, _nullValue;

        string _schemaPropertyName;

        internal delegate bool IsDefaultSchemaDelegate(Type schemaValue);


        public SchemeHelper(Type value, string schemaPropertyName, Type nullValue)
        {
            _value = value;
            _nullValue = nullValue;
            _schemaPropertyName = schemaPropertyName;
        }

        public Type Value
        {
            get { return _value; }
            set
            {
                List<UpdateAcordingToDelegate> updates = new List<UpdateAcordingToDelegate>();
                foreach (SchemaItem item in _items)
                {
                    item.CheckAcordingTo(_value, delegate(UpdateAcordingToDelegate obj)
                                                     {
                                                         updates.Add(obj);
                                                     });
                }
                _value = value;
                if (value == null || value.Equals(_nullValue))
                {
                    _value = _nullValue;
                }

                else
                {
                    foreach (UpdateAcordingToDelegate update in updates)
                    {
                        update(_value);
                    }
                }


            }
        }

        List<SchemaItem> _items = new List<SchemaItem>();
        public void Add<ItemType>(SchemaHelperProperty<ItemType> itemProperty, string propertyName, SendSchemeValueToDelegate<ItemType> sendSchemaValueTo)
        {
            _items.Add(new SchemeItem<ItemType>(this, itemProperty, sendSchemaValueTo, propertyName));
        }

        interface SchemaItem
        {
            void CheckAcordingTo(Type oldValue, System.Action<UpdateAcordingToDelegate> addUpdateCommandForNewValue);

            PropertyDescriptor DecorateProperty(PropertyDescriptor prop, string schemePropertyName, Type nullValue);
        }

        internal delegate void UpdateAcordingToDelegate(Type schema);
        
        internal interface SendSchemeValueToDelegate<ItemType>
        {
            ItemType Send(Type schema);
        }
        internal interface SendSchemaValue<ItemType>
        {
            void Send(ItemType value);
        }
        class SchemeItem<ItemType> : SchemaItem,PropertyValueChangedMonitor<ItemType>
        {
            SchemaHelperProperty<ItemType> _itemProperty;
            SendSchemeValueToDelegate<ItemType> _sendSchemaValueTo;
            string _itemPropertyName;
            bool _changedSeperately;
            bool _suspeChangedNotification = false;
            SchemeHelper<Type> _parent;

            public SchemeItem(SchemeHelper<Type> parent, SchemaHelperProperty<ItemType> itemProperty, SendSchemeValueToDelegate<ItemType> sendSchemaValueTo, string propertyName)
            {
                _parent = parent;
                _itemProperty = itemProperty;
                _sendSchemaValueTo = sendSchemaValueTo;
                _itemPropertyName = propertyName;
                itemProperty.SetValueChangedObserver( this);

            }
            public void ValueWasChanged(ItemType value)
            {
                var obj = _sendSchemaValueTo.Send(_parent.Value);
                if (obj.Equals(value))
                    _changedSeperately = false;
                else
                {
                    if (!_suspeChangedNotification)
                        _changedSeperately = true;
                }
            }
            
            

            public void CheckAcordingTo(Type oldValue, Action<UpdateAcordingToDelegate> addUpdateCommandForNewValue)
            {
                if (!_changedSeperately)
                    addUpdateCommandForNewValue(
                        delegate(Type schema)
                        {
                            _itemProperty.Value =  _sendSchemaValueTo.Send(schema);
                        });

            }

           
            public PropertyDescriptor DecorateProperty(PropertyDescriptor prop, string schemePropertyName,
                                                       Type nullValue)
            {
                if (_itemPropertyName == prop.Name)
                    return new DependentValueProperty<Type, ItemType>(
                        prop, schemePropertyName,
                        delegate(Type propValue, Action<ItemType> to)
                        {
                            if (!object.ReferenceEquals(propValue, nullValue))
                               to( _sendSchemaValueTo.Send(propValue));
                        });
                return prop;
            }
       
            
        }
        public PropertyDescriptor DecorateProperty(PropertyDescriptor prop)
        {
            PropertyDescriptor result = prop;
            foreach (SchemaItem item in _items)
            {
                result = item.DecorateProperty(result, _schemaPropertyName, _nullValue);
            }
            return result;
        }
        class DependentValueProperty<referencePropertyType, propertyType> : myPropertyDescriptorBase
        {
            string _referencePropertyName;
            SendValueFromReferencePropertyToDelegate _sendValueTo;

            public DependentValueProperty(PropertyDescriptor baseDescriptor, string referencePropertyName, SendValueFromReferencePropertyToDelegate sendValueTo)
                : base(baseDescriptor)
            {
                _referencePropertyName = referencePropertyName;
                _sendValueTo = sendValueTo;
            }

            internal delegate void SendValueFromReferencePropertyToDelegate(
                referencePropertyType propValue, System.Action<propertyType> to);

            void Do(object component, System.Action<propertyType> doWithReferencePropertyValue, Action defaultBehaviour)
            {
                bool done = false;
                _sendValueTo((referencePropertyType)TypeDescriptor.GetProperties(component)[_referencePropertyName].GetValue(component),
                    delegate(propertyType obj)
                    {
                        done = true;
                        doWithReferencePropertyValue(obj);
                    });
                if (!done)
                    defaultBehaviour();

            }

            public override bool CanResetValue(object component)
            {
                bool result = false;
                Do(component,
                   delegate(propertyType obj) { result = !obj.Equals(GetValue(component)); },
                   delegate
                   {
                       result = base.CanResetValue(component);
                   });
                return result;
            }


            public override void ResetValue(object component)
            {
                Do(component,
                    delegate(propertyType obj) { SetValue(component, obj); },
                    delegate() { base.ResetValue(component); });
            }
            public override bool ShouldSerializeValue(object component)
            {
                bool result = false;
                Do(component,
                   delegate(propertyType obj) { result = !obj.Equals(GetValue(component)); },
                   delegate
                   {
                       result = base.ShouldSerializeValue(component);
                   });
                return result;
            }


        }
    }
    interface SchemaHelperProperty<Type>
    {
        Type Value { get; set; }
        void SetValueChangedObserver(PropertyValueChangedMonitor<Type> observer);
    }
    interface PropertyValueChangedMonitor<Type>
    {
        void ValueWasChanged(Type value);
    }
    class DummyPropertyValueChangeMonitor<Type>:PropertyValueChangedMonitor<Type>
    {
        public static PropertyValueChangedMonitor<Type> Instance = new DummyPropertyValueChangeMonitor<Type>();
        public void ValueWasChanged(Type value)
        {
            
        }
    }
}