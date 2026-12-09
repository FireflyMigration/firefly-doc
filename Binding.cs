using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Doc;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.UI
{
    class Binding
    {
        class CustomBinding : Doc.DocumentationAttribute
        {
            protected override void DocumentMethod(DocumentItem item, MethodBase method, SpecialMethodTools tools)
            {
                tools.SetSummary("Adds a custom binding. A custom <paramref name=\"updateAction\"/> can be set, and will be executed whenever there is a change in the value according to the <recomputerules/>");
                tools.Param("updatedObject", "The item who's property is to be bound");
                tools.Param("expression",
                          "An expression that will be monitored according to the <recomputerules/>. When ever there is a change, the <paramref name=\"updateAction\"/> will be executed.");
                tools.Param("reference",
                    "A reference to he monitored value. When ever it is  changed, the <paramref name=\"updateAction\"/> will be executed.");
                tools.Param("updateAction", "The {0} to be executed when ever the bound value changes",
                          item.CreateSee(typeof(System.Action<>)));
            }
        }



        object _sender;
        public Binding(object sender)
        {
            _sender = sender;
        }


        System.Collections.Generic.List<PropertyBinding> _bindings = new List<PropertyBinding>();


        interface PropertyBinding
        {
            void BindObjectsBindingTo(PropertyBinder binder);
            void ForceUpdate();
            void Reset();
        }
        class GenericPropertyBinding<b> : PropertyBinding
        {
            ExpressionRecomputeMonitor<b> _monitor;
            public GenericPropertyBinding(Func<b> value, System.Action<b> updateCommand)
            {
                _monitor = new ExpressionRecomputeMonitor<b>(updateCommand);
                _monitor.SetValue(value);
            }

            public void BindObjectsBindingTo(PropertyBinder binder)
            {
                binder.BindProperties(_monitor);
            }

            public void ForceUpdate()
            {
                _monitor.ForceRecalculationAndUpdate();
            }

            public void Reset()
            {
                _monitor.Reset();
            }
        }

        [CustomBinding]
        public void AddCustomBinding<b>(Action<b> updateAction, Func<b> expression)
        {
            _bindings.Add(new GenericPropertyBinding<b>(expression, updateAction));
        }

        internal void Bind(PropertyBinder binder)
        {
            foreach (PropertyBinding binding in _bindings)
            {
                binding.BindObjectsBindingTo(binder);
            }
        }

        public void Apply()
        {
            foreach (PropertyBinding binding in _bindings)
            {
                binding.ForceUpdate();
            }
        }

        public void Reset()
        {
            foreach (PropertyBinding binding in _bindings)
            {
                binding.Reset();
            }
        }

        class EventPropertyBinding<T, E> : PropertyBinding
        {
            GenericPropertyBinding<T> _binding;
            Dictionary<string, EventPropertyBinding<T, E>> _theList;
            string _name;
            Binding _parent;
            public EventPropertyBinding(Binding parent, Dictionary<string, EventPropertyBinding<T, E>> theList, string name, Action<T> setValue, Func<IEnumerable<E>, T> getEvaluatedValue)
            {
                _parent = parent;
                _name = name;
                _binding = new GenericPropertyBinding<T>(() => getEvaluatedValue(_events), setValue);
                _theList = theList;
            }

            List<E> _events = new List<E>();

            public bool IsEmpty
            {
                get { return _events.Count == 0; }
            }

            public void Add(E e)
            {
                _events.Add(e);
            }
            public void Remove(E e)
            {
                _events.Remove(e);
                if (_events.Count == 0)
                {
                    _theList.Remove(_name);
                    _parent._bindings.Remove(this);
                }

            }

            public void BindObjectsBindingTo(PropertyBinder binder)
            {
                _binding.BindObjectsBindingTo(binder);
            }

            public void ForceUpdate()
            {
                _binding.ForceUpdate();
            }

            public void Reset()
            {
                _binding.Reset();
            }

            public void ForEachEvent(Action<E> action)
            {
                foreach (var @event in _events)
                    action(@event);
            }

            internal void RemoveAll()
            {
                _events.Clear();
                _theList.Remove(_name);
                _parent._bindings.Remove(this);
            }
        }

        Dictionary<string, EventPropertyBinding<bool, BindingEventHandler<BooleanBindingEventArgs>>> _boolEvents = new Dictionary<string, EventPropertyBinding<bool, BindingEventHandler<BooleanBindingEventArgs>>>();
        public void Add(string name, Func<bool> getValue, Action<bool> setValue, BindingEventHandler<BooleanBindingEventArgs> handler)
        {
            EventPropertyBinding<bool, BindingEventHandler<BooleanBindingEventArgs>> ev;
            if (!_boolEvents.TryGetValue(name, out ev))
            {
                ev = new EventPropertyBinding<bool, BindingEventHandler<BooleanBindingEventArgs>>(this, _boolEvents, name, setValue,
                    events =>
                    {
                        var x = new BooleanBindingEventArgs(getValue());
                        foreach (var list in events)
                        {
                            list(_sender, x);
                        }
                        return x.Value;
                    });
                _boolEvents.Add(name, ev);
                _bindings.Add(ev);
            }
            ev.Add(handler);
        }
        Dictionary<string, EventPropertyBinding<string, BindingEventHandler<StringBindingEventArgs>>> _stringEvents = new Dictionary<string, EventPropertyBinding<string, BindingEventHandler<StringBindingEventArgs>>>();
        public void Add(string name, Func<string> getValue, Action<string> setValue, BindingEventHandler<StringBindingEventArgs> handler, bool ignoreEmptyStringValue)
        {
            EventPropertyBinding<string, BindingEventHandler<StringBindingEventArgs>> ev;
            if (!_stringEvents.TryGetValue(name, out ev))
            {
                var initialValue = "";
                Action<string> setInitialValue;
                setInitialValue =
                    s =>
                    {
                        initialValue = s;
                        setInitialValue = s1 => { };
                    };

                ev = new EventPropertyBinding<string, BindingEventHandler<StringBindingEventArgs>>(this, _stringEvents, name, setValue,
                    events =>
                    {
                        var v = getValue();
                        setInitialValue(v);

                        var x = new StringBindingEventArgs(v);
                        foreach (var list in events)
                        {
                            list(_sender, x);
                        }
                        return !ignoreEmptyStringValue || x.Value != null && !string.IsNullOrEmpty(x.Value.Trim()) ? x.Value : initialValue;
                    });
                _stringEvents.Add(name, ev);
                _bindings.Add(ev);
            }
            ev.Add(handler);
        }
        Dictionary<string, EventPropertyBinding<int, BindingEventHandler<IntBindingEventArgs>>> _intEvents = new Dictionary<string, EventPropertyBinding<int, BindingEventHandler<IntBindingEventArgs>>>();
        public void Add(string name, Func<int> getValue, Action<int> setValue, BindingEventHandler<IntBindingEventArgs> handler)
        {
            EventPropertyBinding<int, BindingEventHandler<IntBindingEventArgs>> ev;
            if (!_intEvents.TryGetValue(name, out ev))
            {
                ev = new EventPropertyBinding<int, BindingEventHandler<IntBindingEventArgs>>(this, _intEvents, name, setValue,
                    events =>
                    {
                        var x = new IntBindingEventArgs(getValue());
                        foreach (var list in events)
                        {
                            list(_sender, x);
                        }
                        return x.Value;
                    });
                _intEvents.Add(name, ev);
                _bindings.Add(ev);
            }
            ev.Add(handler);
        }
        Dictionary<string, EventPropertyBinding<float, BindingEventHandler<FloatBindingEventArgs>>> _floatEvents = new Dictionary<string, EventPropertyBinding<float, BindingEventHandler<FloatBindingEventArgs>>>();
        public void Add(string name, Func<float> getValue, Action<float> setValue, BindingEventHandler<FloatBindingEventArgs> handler)
        {
            EventPropertyBinding<float, BindingEventHandler<FloatBindingEventArgs>> ev;
            if (!_floatEvents.TryGetValue(name, out ev))
            {
                ev = new EventPropertyBinding<float, BindingEventHandler<FloatBindingEventArgs>>(this, _floatEvents, name, setValue,
                    events =>
                    {
                        var x = new FloatBindingEventArgs(getValue());
                        foreach (var list in events)
                        {
                            list(_sender, x);
                        }
                        return x.Value;
                    });
                _floatEvents.Add(name, ev);
                _bindings.Add(ev);
            }
            ev.Add(handler);
        }
        Dictionary<string, EventPropertyBinding<ColorScheme, BindingEventHandler<ColorSchemeBindingEventArgs>>> _colorSchemeEvents = new Dictionary<string, EventPropertyBinding<ColorScheme, BindingEventHandler<ColorSchemeBindingEventArgs>>>();
        public void Add(string name, Func<ColorScheme> getValue, Action<ColorScheme> setValue, BindingEventHandler<ColorSchemeBindingEventArgs> handler)
        {
            EventPropertyBinding<ColorScheme, BindingEventHandler<ColorSchemeBindingEventArgs>> ev;
            if (!_colorSchemeEvents.TryGetValue(name, out ev))
            {
                ev = new EventPropertyBinding<ColorScheme, BindingEventHandler<ColorSchemeBindingEventArgs>>(this, _colorSchemeEvents, name, setValue,
                    events =>
                    {
                        var x = new ColorSchemeBindingEventArgs(getValue());
                        foreach (var list in events)
                        {
                            list(_sender, x);
                        }
                        return x.Value;
                    });
                _colorSchemeEvents.Add(name, ev);
                _bindings.Add(ev);
            }
            ev.Add(handler);
        }
        Dictionary<string, EventPropertyBinding<FontScheme, BindingEventHandler<FontSchemeBindingEventArgs>>> _fontSchemeEvents = new Dictionary<string, EventPropertyBinding<FontScheme, BindingEventHandler<FontSchemeBindingEventArgs>>>();
        public void Add(string name, Func<FontScheme> getValue, Action<FontScheme> setValue, BindingEventHandler<FontSchemeBindingEventArgs> handler)
        {
            EventPropertyBinding<FontScheme, BindingEventHandler<FontSchemeBindingEventArgs>> ev;
            if (!_fontSchemeEvents.TryGetValue(name, out ev))
            {
                ev = new EventPropertyBinding<FontScheme, BindingEventHandler<FontSchemeBindingEventArgs>>(this, _fontSchemeEvents, name, setValue,
                    events =>
                    {
                        var x = new FontSchemeBindingEventArgs(getValue());
                        foreach (var list in events)
                        {
                            list(_sender, x);
                        }
                        return x.Value;
                    });
                _fontSchemeEvents.Add(name, ev);
                _bindings.Add(ev);
            }
            ev.Add(handler);
        }

        public void CustomBind<T>(Func<T> getValue, Action<T> setValue)
        {
            if (typeof(ColumnBase).IsAssignableFrom(typeof(T)))
                throw new InvalidOperationException(
                    "Do not custom bind to a column object. Please bind to it's value by using the .Value property");
            var x = new GenericPropertyBinding<T>(getValue, setValue);
            _bindings.Add(x);
        }


        Dictionary<string, EventPropertyBinding<Color, BindingEventHandler<ColorBindingEventArgs>>> _colorEvents = new Dictionary<string, EventPropertyBinding<Color, BindingEventHandler<ColorBindingEventArgs>>>();
        public void Add(string name, Func<Color> getValue, Action<Color> setValue, BindingEventHandler<ColorBindingEventArgs> handler)
        {
            EventPropertyBinding<Color, BindingEventHandler<ColorBindingEventArgs>> ev;
            if (!_colorEvents.TryGetValue(name, out ev))
            {
                ev = new EventPropertyBinding<Color, BindingEventHandler<ColorBindingEventArgs>>(this, _colorEvents, name, setValue,
                    events =>
                    {
                        var x = new ColorBindingEventArgs(getValue());
                        foreach (var list in events)
                        {
                            list(_sender, x);
                        }
                        return x.Value;
                    });
                _colorEvents.Add(name, ev);
                _bindings.Add(ev);
            }
            ev.Add(handler);
        }
        Dictionary<string, EventPropertyBinding<Font, BindingEventHandler<FontBindingEventArgs>>> _fontEvents = new Dictionary<string, EventPropertyBinding<Font, BindingEventHandler<FontBindingEventArgs>>>();
        public void Add(string name, Func<Font> getValue, Action<Font> setValue, BindingEventHandler<FontBindingEventArgs> handler)
        {
            EventPropertyBinding<Font, BindingEventHandler<FontBindingEventArgs>> ev;
            if (!_fontEvents.TryGetValue(name, out ev))
            {
                ev = new EventPropertyBinding<Font, BindingEventHandler<FontBindingEventArgs>>(this, _fontEvents, name, setValue,
                    events =>
                    {
                        var x = new FontBindingEventArgs(getValue());
                        foreach (var list in events)
                        {
                            list(_sender, x);
                        }
                        return x.Value;
                    });
                _fontEvents.Add(name, ev);
                _bindings.Add(ev);
            }
            ev.Add(handler);
        }
        Dictionary<string, EventPropertyBinding<ContextMenuStrip, BindingEventHandler<ContextMenuStripBindingEventArgs>>> _contextMenuStripEvents = new Dictionary<string, EventPropertyBinding<ContextMenuStrip, BindingEventHandler<ContextMenuStripBindingEventArgs>>>();
        Dictionary<string, EventPropertyBinding<ControlStyle, BindingEventHandler<ControlStyleBindingEventArgs>>> _styleEvents = new Dictionary<string, EventPropertyBinding<ControlStyle, BindingEventHandler<ControlStyleBindingEventArgs>>>();
        Dictionary<string, EventPropertyBinding<IButtonControl, BindingEventHandler<IButtonControlBindingEventArgs>>> _iButtonControlEvents = new Dictionary<string, EventPropertyBinding<IButtonControl, BindingEventHandler<IButtonControlBindingEventArgs>>>();
        Dictionary<string, EventPropertyBinding<ImeMode, BindingEventHandler<ImeModeBindingEventArgs>>> _imeModeControlEvents = new Dictionary<string, EventPropertyBinding<ImeMode, BindingEventHandler<ImeModeBindingEventArgs>>>();
        Dictionary<string, EventPropertyBinding<RefreshHiddenSubform, BindingEventHandler<RefreshHiddenSubformBindingEventArgs>>> _refreshHiddenSubformControlEvents = new Dictionary<string, EventPropertyBinding<RefreshHiddenSubform, BindingEventHandler<RefreshHiddenSubformBindingEventArgs>>>();
        public void Add(string name, Func<ContextMenuStrip> getValue, Action<ContextMenuStrip> setValue, BindingEventHandler<ContextMenuStripBindingEventArgs> handler)
        {
            EventPropertyBinding<ContextMenuStrip, BindingEventHandler<ContextMenuStripBindingEventArgs>> ev;
            if (!_contextMenuStripEvents.TryGetValue(name, out ev))
            {
                ev = new EventPropertyBinding<ContextMenuStrip, BindingEventHandler<ContextMenuStripBindingEventArgs>>(this, _contextMenuStripEvents, name, setValue,
                    events =>
                    {
                        var x = new ContextMenuStripBindingEventArgs(getValue());
                        foreach (var list in events)
                        {
                            list(_sender, x);
                        }
                        return x.Value;
                    });
                _contextMenuStripEvents.Add(name, ev);
                _bindings.Add(ev);
            }
            ev.Add(handler);
        }
        public void Add(string name, Func<ControlStyle> getValue, Action<ControlStyle> setValue, BindingEventHandler<ControlStyleBindingEventArgs> handler)
        {
            EventPropertyBinding<ControlStyle, BindingEventHandler<ControlStyleBindingEventArgs>> ev;
            if (!_styleEvents.TryGetValue(name, out ev))
            {
                ev = new EventPropertyBinding<ControlStyle, BindingEventHandler<ControlStyleBindingEventArgs>>(this, _styleEvents, name, setValue,
                    events =>
                    {
                        var x = new ControlStyleBindingEventArgs(getValue());
                        foreach (var list in events)
                        {
                            list(_sender, x);
                        }
                        return x.Value;
                    });
                _styleEvents.Add(name, ev);
                _bindings.Add(ev);
            }
            ev.Add(handler);
        }
        public void Add(string name, Func<IButtonControl> getValue, Action<IButtonControl> setValue, BindingEventHandler<IButtonControlBindingEventArgs> handler)
        {
            EventPropertyBinding<IButtonControl, BindingEventHandler<IButtonControlBindingEventArgs>> ev;
            if (!_iButtonControlEvents.TryGetValue(name, out ev))
            {
                ev = new EventPropertyBinding<IButtonControl, BindingEventHandler<IButtonControlBindingEventArgs>>(this, _iButtonControlEvents, name, setValue,
                    events =>
                    {
                        var x = new IButtonControlBindingEventArgs(getValue());
                        foreach (var list in events)
                        {
                            list(_sender, x);
                        }
                        return x.Value;
                    });
                _iButtonControlEvents.Add(name, ev);
                _bindings.Add(ev);
            }
            ev.Add(handler);
        }
        public void Add(string name, Func<ImeMode> getValue, Action<ImeMode> setValue, BindingEventHandler<ImeModeBindingEventArgs> handler)
        {
            EventPropertyBinding<ImeMode, BindingEventHandler<ImeModeBindingEventArgs>> ev;
            if (!_imeModeControlEvents.TryGetValue(name, out ev))
            {
                ev = new EventPropertyBinding<ImeMode, BindingEventHandler<ImeModeBindingEventArgs>>(this, _imeModeControlEvents, name, setValue,
                    events =>
                    {
                        var x = new ImeModeBindingEventArgs(getValue());
                        foreach (var list in events)
                        {
                            list(_sender, x);
                        }
                        return x.Value;
                    });
                _imeModeControlEvents.Add(name, ev);
                _bindings.Add(ev);
            }
            ev.Add(handler);
        }

        public void Add(string name, Func<RefreshHiddenSubform> getValue, Action<RefreshHiddenSubform> setValue, BindingEventHandler<RefreshHiddenSubformBindingEventArgs> handler)
        {
            EventPropertyBinding<RefreshHiddenSubform, BindingEventHandler<RefreshHiddenSubformBindingEventArgs>> ev;
            if (!_refreshHiddenSubformControlEvents.TryGetValue(name, out ev))
            {
                ev = new EventPropertyBinding<RefreshHiddenSubform, BindingEventHandler<RefreshHiddenSubformBindingEventArgs>>(this, _refreshHiddenSubformControlEvents, name, setValue,
                    events =>
                    {
                        var x = new RefreshHiddenSubformBindingEventArgs(getValue());
                        foreach (var list in events)
                        {
                            list(_sender, x);
                        }
                        return x.Value;
                    });
                _refreshHiddenSubformControlEvents.Add(name, ev);
                _bindings.Add(ev);
            }
            ev.Add(handler);
        }


        public void Remove(string name, BindingEventHandler<BooleanBindingEventArgs> handler)
        {
            _boolEvents[name].Remove(handler);
        }
        public void Remove(string name, BindingEventHandler<StringBindingEventArgs> handler)
        {
            _stringEvents[name].Remove(handler);
        }
        public void Remove(string name, BindingEventHandler<IntBindingEventArgs> handler)
        {
            _intEvents[name].Remove(handler);
        }
        public void Remove(string name, BindingEventHandler<FloatBindingEventArgs> handler)
        {
            _floatEvents[name].Remove(handler);
        }
        public void Remove(string name, BindingEventHandler<ColorSchemeBindingEventArgs> handler)
        {
            _colorSchemeEvents[name].Remove(handler);
        }
        public void Remove(string name, BindingEventHandler<FontSchemeBindingEventArgs> handler)
        {
            _fontSchemeEvents[name].Remove(handler);
        }
        public void Remove(string name, BindingEventHandler<ColorBindingEventArgs> handler)
        {
            _colorEvents[name].Remove(handler);
        }
        public void Remove(string name, BindingEventHandler<FontBindingEventArgs> handler)
        {
            _fontEvents[name].Remove(handler);
        }
        public void Remove(string name, BindingEventHandler<ContextMenuStripBindingEventArgs> handler)
        {
            _contextMenuStripEvents[name].Remove(handler);
        }
        public void Remove(string name, BindingEventHandler<ControlStyleBindingEventArgs> handler)
        {
            _styleEvents[name].Remove(handler);
        }
        public void Remove(string name, BindingEventHandler<IButtonControlBindingEventArgs> handler)
        {
            _iButtonControlEvents[name].Remove(handler);
        }
        public void Remove(string name, BindingEventHandler<ImeModeBindingEventArgs> handler)
        {
            _imeModeControlEvents[name].Remove(handler);
        }

        public void Remove(string name, BindingEventHandler<RefreshHiddenSubformBindingEventArgs> handler)
        {
            _refreshHiddenSubformControlEvents[name].Remove(handler);
        }

        public bool HasIntEvent(string name)
        {
            EventPropertyBinding<int, BindingEventHandler<IntBindingEventArgs>> ev;
            if (!_intEvents.TryGetValue(name, out ev))
                return false;
            return !ev.IsEmpty;
        }

        public bool HasStringEvent(string name)
        {
            EventPropertyBinding<string, BindingEventHandler<StringBindingEventArgs>> ev;
            if (!_stringEvents.TryGetValue(name, out ev))
                return false;
            return !ev.IsEmpty;
        }

        public bool EvaluateBoolBinding(string name, bool currentValue)
        {
            EventPropertyBinding<bool, BindingEventHandler<BooleanBindingEventArgs>> ev;
            if (_boolEvents.TryGetValue(name, out ev))
            {
                var b = new BooleanBindingEventArgs(currentValue);
                ev.ForEachEvent(handler => handler(_sender, b));
                return b.Value;
            }
            return currentValue;
        }

        internal void RemoveAllIntBinding(string name)
        {
            EventPropertyBinding<int, BindingEventHandler<IntBindingEventArgs>> ev;
            if (_intEvents.TryGetValue(name, out ev))
                ev.RemoveAll();
        }
    }
}
