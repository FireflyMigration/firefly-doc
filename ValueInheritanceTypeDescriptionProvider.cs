using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Text;
using System.ComponentModel;
using Firefly.Box.UI.Designer;

namespace Firefly.Box.UI.Advanced
{
    public class ValueInheritanceTypeDescriptionProvider : System.ComponentModel.TypeDescriptionProvider
    {
        static ValueInheritanceTypeDescriptionProvider()
        {
            _providerCache = new Cache<Type, TypeDescriptionProvider>(
                delegate (Type key)
                {
                    FireflyType t = key;
                    while (t.HasAttribute(typeof(TypeDescriptionProviderAttribute)) || t.Type.IsAbstract)
                        t = t.BaseType;
                    return TypeDescriptor.GetProvider(t);
                });
        }
        class typeBaseInstance
        {
            FireflyType _baseType;
            object _baseInstance;


            static typeBaseInstance()
            {
                _cache = new Cache<FireflyType, typeBaseInstance>(
                    delegate (FireflyType key)
                    {
                        return new typeBaseInstance(key);
                    });
            }

            typeBaseInstance(FireflyType baseType)
            {
                _baseType = baseType;
                _baseInstance = _baseType.GetDefaultInstance();

            }

            static Cache<FireflyType, typeBaseInstance> _cache;
            public static typeBaseInstance Create(FireflyType type)
            {
                return _cache[type];
            }


            public void DoOnValue(string name, Action<object> whatToDo)
            {
                _baseType.DoOnPropertyValue(name, _baseInstance, whatToDo);
            }

            public bool CanReset(string name, object component)
            {
                PropertyDescriptorCollection props = System.ComponentModel.TypeDescriptor.GetProperties(_baseInstance);
                PropertyDescriptor p = props.Find(name, false);
                if (p != null)
                {
                    switch (name)
                    {
                        case "BackColor":
                        case "ForeColor":
                        case "RigthToLeft":
                        case "Font":
                        case "BorderColor":
                        case "SelectedTabColor":
                        case "SelectedTabTextColor":
                        case "SelectedTabFont": return p.CanResetValue(_baseInstance);
                        default:
                            return p.CanResetValue(component);
                    }
                }
                return false;
            }
        }

        delegate PropertyDescriptor DecoratePropertyDelegate(PropertyDescriptor prop);


        public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object instance)
        {
            return new myTypeDescriptor(typeBaseInstance.Create(objectType), instance, GetProvider(objectType).GetTypeDescriptor(objectType, instance));
        }

        static Cache<Type, TypeDescriptionProvider> _providerCache;
        static TypeDescriptionProvider GetProvider(System.Type type)
        {
            return _providerCache[type];
        }

        public override ICustomTypeDescriptor GetExtendedTypeDescriptor(object instance)
        {
            return GetProvider(instance.GetType()).GetExtendedTypeDescriptor(instance);
        }
        public override string GetFullComponentName(object component)
        {
            return GetProvider(component.GetType()).GetFullComponentName(component);
        }
        public override Type GetReflectionType(Type objectType, object instance)
        {
            return GetProvider(objectType).GetReflectionType(objectType, instance);

        }
        public override object CreateInstance(IServiceProvider provider, Type objectType, Type[] argTypes, object[] args)
        {
            return GetProvider(objectType).CreateInstance(provider, objectType, argTypes, args);
        }
        public override IDictionary GetCache(object instance)
        {
            return GetProvider(instance.GetType()).GetCache(instance);
        }

        class myTypeDescriptor : ICustomTypeDescriptor
        {
            ICustomTypeDescriptor _descriptor;
            object _component;
            typeBaseInstance _base;
            DecoratePropertyDelegate _propertyDecorator;

            public myTypeDescriptor(typeBaseInstance baseTypeInstance, object component, ICustomTypeDescriptor descriptor)
            {
                _base = baseTypeInstance;
                PropertyDecorator dec = component as PropertyDecorator;
                if (dec != null)
                    _propertyDecorator = delegate (PropertyDescriptor prop) { return dec.DecorateProperty(prop); };
                else
                    _propertyDecorator = delegate (PropertyDescriptor prop) { return prop; };
                _descriptor = descriptor;
                _component = component;

            }

            public AttributeCollection GetAttributes()
            {
                return _descriptor.GetAttributes();
            }

            public string GetClassName()
            {
                return _descriptor.GetClassName();
            }

            public string GetComponentName()
            {
                var x = ((System.ComponentModel.IComponent)_component).Site;
                if (x != null)
                    return x.Name;
                return "";
            }

            public TypeConverter GetConverter()
            {
                return _descriptor.GetConverter();
            }

            public EventDescriptor GetDefaultEvent()
            {
                return _descriptor.GetDefaultEvent();
            }

            public PropertyDescriptor GetDefaultProperty()
            {
                return _descriptor.GetDefaultProperty();
            }

            public object GetEditor(Type editorBaseType)
            {
                return _descriptor.GetEditor(editorBaseType);
            }

            public EventDescriptorCollection GetEvents()
            {
                return _descriptor.GetEvents();
            }

            public EventDescriptorCollection GetEvents(Attribute[] attributes)
            {
                return _descriptor.GetEvents(attributes);
            }

            public PropertyDescriptorCollection GetProperties()
            {
                return GetProperties(_descriptor.GetProperties());
            }

            public PropertyDescriptorCollection GetProperties(Attribute[] attributes)
            {
                return GetProperties(_descriptor.GetProperties(attributes));
            }
            PropertyDescriptorCollection GetProperties(PropertyDescriptorCollection collection)
            {
                List<PropertyDescriptor> result = new List<PropertyDescriptor>();
                foreach (PropertyDescriptor p in collection)
                {
                    if (p.Name == "TabIndex" || p.Attributes.Contains(DesignerSerializationVisibilityAttribute.Hidden))
                        result.Add(p);
                    else
                        result.Add(_propertyDecorator(new myPropertyDescriptor(p, _base)));
                }
                return new PropertyDescriptorCollection(result.ToArray());
            }


            public object GetPropertyOwner(PropertyDescriptor pd)
            {
                return _descriptor.GetPropertyOwner(pd);
            }
            class myPropertyDescriptor : myPropertyDescriptorBase
            {
                PropertyDescriptor _baseDescriptor;
                typeBaseInstance _base;


                public myPropertyDescriptor(PropertyDescriptor baseDescriptor, typeBaseInstance baseInstance)
                    : base(baseDescriptor)
                {
                    _baseDescriptor = baseDescriptor;
                    _base = baseInstance;
                }

                public override bool CanResetValue(object component)
                {
                    bool result = false;
                    object currentValue = GetValue(component);
                    DoOnOriginalValue(delegate (object obj)
                                          {
                                              if (obj == null)
                                                  result = currentValue != null;
                                              else
                                                  result = !obj.Equals(currentValue);
                                          });
                    return result;
                }


                public override object GetValue(object component)
                {
                    return _baseDescriptor.GetValue(component);
                }
                public void DoOnOriginalValue(Action<object> whatToDo)
                {
                    _base.DoOnValue(_baseDescriptor.Name, whatToDo);
                }


                public override void ResetValue(object component)
                {
                    if (_base.CanReset(_baseDescriptor.Name, component))
                        DoOnOriginalValue(delegate (object obj)
                                              {
                                                  _baseDescriptor.SetValue(component, obj);
                                              });
                    else _baseDescriptor.ResetValue(component);

                }
                public override bool ShouldSerializeValue(object component)
                {
                    Firefly.Box.UI.Form form = component as Firefly.Box.UI.Form;
                    if (_baseDescriptor.Name == "BackColor" && form != null)
                    {
                        if (form.WasNotYetDeserialized)
                            return true;
                    }

                    bool result = true;
                    object currentValue = GetValue(component);
                    DoOnOriginalValue(
                        delegate (object obj)
                        {
                            if (IgnoreDefaultValueAttribute())
                                result = !Firefly.Box.Advanced.Comparer.Equal(obj, currentValue);
                            else
                                result = Firefly.Box.Advanced.Comparer.Equal(obj, currentValue) ? false :
                                    (this.Attributes[typeof(DefaultValueAttribute)] != null ? true : _baseDescriptor.ShouldSerializeValue(component));
                        });
                    return result;
                }

                bool IgnoreDefaultValueAttribute()
                {
                    return _baseDescriptor.ComponentType != null && _baseDescriptor.ComponentType.FullName.Contains("Firefly.Box.UI.Form");
                }

                protected override void FillAttributes(IList attributeList)
                {
                    if (IgnoreDefaultValueAttribute())
                    {
                        var originalList = new ArrayList();
                        base.FillAttributes(originalList);
                        foreach (var o in originalList)
                        {
                            var attr = o as DefaultValueAttribute;
                            if (attr == null)
                                attributeList.Add(o);
                        }
                        return;
                    }

                    base.FillAttributes(attributeList);
                }
            }
        }
    }
}

namespace Firefly.Box.UI
{
    interface PropertyDecorator
    {
        PropertyDescriptor DecorateProperty(PropertyDescriptor prop);
    }

    class myPropertyDescriptorBase : PropertyDescriptor
    {
        PropertyDescriptor _baseDescriptor;


        public myPropertyDescriptorBase(PropertyDescriptor baseDescriptor)
            : base(baseDescriptor)
        {
            _baseDescriptor = baseDescriptor;
        }

        public override bool CanResetValue(object component)
        {
            return _baseDescriptor.CanResetValue(component);
        }


        public override object GetValue(object component)
        {
            return _baseDescriptor.GetValue(component);
        }


        public override void ResetValue(object component)
        {
            _baseDescriptor.ResetValue(component);
        }

        public override void SetValue(object component, object value)
        {
            _baseDescriptor.SetValue(component, value);
        }

        public override bool ShouldSerializeValue(object component)
        {
            return _baseDescriptor.ShouldSerializeValue(component);
        }

        public override Type ComponentType
        {
            get { return _baseDescriptor.ComponentType; }
        }

        public override bool IsReadOnly
        {
            get { return _baseDescriptor.IsReadOnly; }
        }

        public override Type PropertyType
        {
            get { return _baseDescriptor.PropertyType; }
        }
    }
}
