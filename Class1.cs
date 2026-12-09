using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Firefly.Box.UI.Designer;
using WizardOfOz.Witch.UI.Designer;

namespace Firefly.Box
{
    //change for branch noa
    class FireflyType
    { 
        System.Type _type;
        PropertyFinder<PropertyInfo> _f;
        FireflyType(Type type)  
        {   
            _type = type;
            _hasAttributeCache = new Cache<Type, object[]>( 
                delegate(Type key)  
                { 
                     return _type.GetCustomAttributes(key, true); 
                });
            _properties = new Cache<string, PropertyInfo>(
                delegate(string key)
                {
                    _f = _f ?? PropertyFinder<PropertyInfo>.Create(_type);
                    PropertyInfo result = _f.GetProperty(key);
                    return result;
                });

        }
        Cache<Type, object[]> _hasAttributeCache;

        static Cache<System.Type, FireflyType> _typeCache = new Cache<Type, FireflyType>(
            delegate(Type key)
            {
                return new FireflyType(key);
            });

        FireflyType _baseType;
        public FireflyType BaseType
        {
            get { return _baseType = _baseType ?? Create(_type.BaseType); }
        }

        public System.Type Type
        {
            get { return _type; }
        }

        public static FireflyType Create(System.Type type)
        {
            return _typeCache[type];
        }

        public bool HasAttribute(Type type)
        {
            return _hasAttributeCache[type].Length > 0;
        }
        public static implicit operator FireflyType(System.Type type)
        {
            return Create(type);
        }

        public void DoOnAttribute<AttributeType>(Action<AttributeType> helper)
        {
            object[] attr = _hasAttributeCache[typeof(AttributeType)];
            if (attr.Length > 0)
            {
                helper((AttributeType)attr[0]);
            }
        }

        object _defaultInstance;
        public object GetDefaultInstance()
        {
            if (_defaultInstance != null)
                return _defaultInstance;
            Type t = _type;
            while (t.IsAbstract || !CanBeCreated(t))
            {
                t = t.BaseType;
            }
            return _defaultInstance = Activator.CreateInstance(t);
        }

        static bool CanBeCreated(Type t)
        {
            foreach (ConstructorInfo info in t.GetConstructors())
            {
                if (info.GetParameters().Length == 0)
                {
                    return true;
                }
            }
            return false;
        }

        Cache<string, PropertyInfo> _properties;
        

        public void DoOnPropertyValue(string propertyName, object instance, Action<object> whatToDo)
        {
            PropertyInfo info = _properties[propertyName];
            if (info != null)
                whatToDo(info.GetValue(instance, new object[0]));
        }

        
    }

        class Cache<keyType, valueType>
    {
        Dictionary<keyType, valueType> _cache = new Dictionary<keyType, valueType>();
        public delegate valueType CreateDelegate(keyType key);

        CreateDelegate _create;

        public Cache(CreateDelegate create)
        {
            _create = create;
        }

        public valueType this[keyType key]
        {
            get
            {
                lock (this)
                {
                    valueType result;
                    if (!_cache.TryGetValue(key, out result))
                    {
                        result = _create(key);
                        _cache.Add(key, result);
                    }
                    return result;
                }
            }
        }


    }
}
