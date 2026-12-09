using System;
using System.Collections.Generic;
using System.Text;
using WizardOfOz.Witch.Engine;

namespace Firefly.Box
{
    class Lazy<baseType>
    {
        Create _create;

        public Lazy(Lazy<baseType>.Create create)
        {
            _create = create;
        }
        public Lazy() 
            : this(delegate()
                      {
                          return (baseType)Activator.CreateInstance(typeof(baseType));
                      })
        {
             

        }

        baseType _val;
        public baseType Instance
        {
            get 
            {
                if (_val != null)
                    return _val;
                return _val = _create();
            }
        }
        public delegate baseType Create();
        public static implicit operator baseType(Lazy<baseType> a)
        {
            return a.Instance;
        }

        public void DoIfInstanciated(System.Action<baseType> action)
        {
            if (_val != null)
                action(_val);
        }

        public void CreateInstance()
        {
            _val = _create();
        }
        public override string ToString()
        {
            return Instance.ToString();
        }

        public void Dispose()
        {
            IDisposable p = _val as IDisposable;
            if (p != null)
                p.Dispose();

        }
    }
    class ChainOfResponsability
    {
        bool _done = false;
        public void Done()
        {
            _done = true;
        }
        public void Do(Action action)
        {
            if (!_done)
                action();
        }
        public ForeachInterface<Type> Foreach<Type>(IEnumerable<Type> list)
        {
            return new myForeach<Type>(list, this);

        }
        class myForeach<Type> : ForeachInterface<Type>
        {
            IEnumerable<Type> _list;
            ChainOfResponsability _parent;

            public myForeach(IEnumerable<Type> list, ChainOfResponsability parent)
            {
                _list = list;
                _parent = parent;
            }

            public void Do(Action<Type> whatToDo)
            {
                if (!_parent._done)
                {
                    foreach (Type type in _list)
                    {
                        whatToDo(type);
                        if (_parent._done)
                            return;
                    }
                }
            }
        }

        internal interface ForeachInterface<Type>
        {
            void Do(Action<Type> whatToDo);
        }

    }

    class LazyNew<baseType> where baseType : new()
    {

        public LazyNew()
        {
        }
        baseType _val;
        public baseType Instance
        {
            get
            {
                if (_val != null)
                    return _val;
                return _val = new baseType();
            }
        }
        public delegate baseType Create();
        public static implicit operator baseType(LazyNew<baseType> a)
        {
            return a.Instance;
        }
    }
    interface IAction
    {
        void Do();
    }
    interface IFunc<T>
    {
        T Get();
    }
    class IFuncBRidgeToFunc<T> : IFunc<T>
    {
        Func<T> _source;

        public IFuncBRidgeToFunc(Func<T> source)
        {
            _source = source;
        }

        public T Get()
        {
            return _source();
        }
    }
    class IFuncConstant<T> : IFunc<T>
    {
        T _value;

        public IFuncConstant(T value)
        {
            _value = value;
        }

        public T Get()
        {
            return _value;
        }
    }
    interface IAction<T>
    {
        void Do(T on);
    }

    
}