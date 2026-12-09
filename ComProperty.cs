using System;
using System.CodeDom;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using Firefly.Box.Interop;
using Firefly.Box.Interop.UI;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UnderConstruction;
using Firefly.Box.UnderConstruction.Advanced;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;
using EventHandler = WizardOfOz.Witch.Engine.EventHandler;
using TextColumn = Firefly.Box.Data.TextColumn;

namespace Firefly.Box.UnderConstruction.Advanced
{
    class ObjectEvent<dataType> : Command
    {
        ComColumn<dataType> _column;
        string _eventName;

        public ObjectEvent(ComColumn<dataType> column, string eventName)
        {
            _column = column;
            _eventName = eventName;
        }

        internal override void CheckTriggerApplies(Trigger trigger, bool ignoredEnabled, bool includeExpressions, RunListener runThis)
        {
            trigger.DoOnCommand(delegate (Command obj)
            {
                var objectEvent = obj as ObjectEvent<dataType>;
                if (objectEvent != null && (_column == null || object.ReferenceEquals(objectEvent._column, _column)) && objectEvent._eventName == _eventName)
                    runThis(action1 => { }, action => action());
            });
        }

        internal override void DefaultAction(EventHandler handler, CommandInvokationStuff stuff, Action defaultAction)
        {

        }

        internal override KeyCombination GetKeys()
        {
            return null;
        }

        public override void SendObjectColumnEventName(ColumnBase objectColumn, Action<string> doThis)
        {
            var x = objectColumn as ComColumn<dataType>;
            if (_column == null || object.ReferenceEquals(_column, x))
                doThis(_eventName);
        }
    }
}

namespace Firefly.Box.Interop.UI
{
    [System.ComponentModel.DefaultValue(null)]
    [WizardOfOz.Witch.UI.Designer.DataCategory]
    [WizardOfOz.Witch.UI.Designer.ControlDataType(typeof(ActiveXDataDesignerReference))]
#if NET6_0_OR_GREATER
    [Editor(nameof(ActiveXUIEditor), typeof(System.Drawing.Design.UITypeEditor))]
#else
    [Editor(typeof(ActiveXUIEditor), typeof(System.Drawing.Design.UITypeEditor))]
#endif
    public class ActiveXData : ControlData
    {
        internal class ActiveXUIEditor : WizardOfOz.Witch.UI.Designer.ControlDataUITypeEditor<ActiveXDataDesignerReference>
        {
            internal override void SelectAndSendTo(SelectTypeHelper selector)
            {
                selector.SaveColumnIfTypeMatches(typeof(ActiveXInterfaceForData));
            }
        }
        internal class ActiveXDataDesignerReference : ActiveXData, WizardOfOz.Witch.UI.Designer.DesignerControlData
        {
            WizardOfOz.Witch.UI.Designer.DesignerValueHelper _helper;
            public ActiveXDataDesignerReference(System.CodeDom.CodeExpression expression)
                : base()
            {
                _helper = new WizardOfOz.Witch.UI.Designer.DesignerValueHelper(expression);
            }

            public override string ToString()
            {
                return _helper.ToString();
            }

            public bool IsNull()
            {
                return _helper.IsNull();
            }

            public void SaveExpressionTo(Action<CodeExpression> saveExpression)
            {
                _helper.SaveExpressionTo(saveExpression);
            }

            public string GetFullPath()
            {
                return _helper.GetFullPath();
            }

        }
        Action<Action<Control>> _do = action => { };
        ColumnBase _Column;
        static ActiveXData()
        {
            Null = new ActiveXData();
        }

        internal ActiveXData() { }

        public ActiveXData(Action<Action<Control>> @do, ColumnBase column)
            : base(column)
        {
            _do = @do;
            _Column = column;
        }

        internal static ActiveXData Null;


        internal void AddActiveXControl(Action<Control> toMe)
        {
            _do(toMe);
        }

        internal override string StringToDisplay()
        {
            return base.ToString();
        }
    }
}

namespace Firefly.Box.Interop
{
    [Doc.DontKnowHowToDocument]
    public class ComColumn<dataType> : TypedColumnBase<dataType>
    {
        public static implicit operator dataType(ComColumn<dataType> v)
        {
            return v.Value;
        }

        internal virtual void _SetInitialValue()
        {
            object obj = null;
            Context.Current.InvokeUICommand(
                () =>
                {
                    try
                    {
                        obj = CreateInstanceCore();
                    }
                    catch
                    {
                    }
                });
            if (obj is dataType)
                Value = (dataType)obj;
            else
                Value = default(dataType);
        }

        protected virtual dataType CreateInstanceCore()
        {
            return (dataType)System.Activator.CreateInstance(_comClassToCreate, true);
        }

        List<Action> _runWhenValueIsChanged = new List<Action>();

        Type _comClassToCreate;

        public Type InstanceType { get { return _comClassToCreate; } set { _comClassToCreate = value; } }

        internal override void _SetValue(dataType val, bool dueToDefaultValueChange, bool dueToUserChange, bool dueToCompute, bool markRowAsChanged, bool becauseOfBindValue, bool suppressValueChanged)
        {
            _runWhenValueIsChanged.ForEach(action => action());
            _runWhenValueIsChanged.Clear();

            if (val != null && _registerEventHandlers != null)
                _registerEventHandlers(val);

            base._SetValue(val, dueToDefaultValueChange, dueToUserChange, dueToCompute, markRowAsChanged, becauseOfBindValue, suppressValueChanged);
        }

        internal override dataType _CropValue(dataType value, bool fromDB)
        {
            return value;
        }

        internal override dataType GetDefaultValueInsteadOfNullWhenNoNullIsAllowed()
        {
            return default(dataType);
        }


        bool _autoCreateInstance = true;

        public bool CreateInstance
        {
            get { return _autoCreateInstance; }
            set { _autoCreateInstance = value; }
        }

        /// <summary>
        /// Initializes a new instance of the class.
        /// </summary>
        /// <param name="caption">The caption for this column</param>

        /// of the hosted object will be automatically created or will the column be initiated with a null value</param>
        public ComColumn(string caption)
            : base(caption, null, default(dataType))
        {

            if (typeof(dataType).IsClass)
                _comClassToCreate = typeof(dataType);
        }

        protected virtual bool ValueIsComObject()
        {
            return ReferenceEquals(base.Value, null) || ForTestingTreatAsComObject || Marshal.IsComObject(base.Value) ||
                   typeof(AxHost).IsAssignableFrom(typeof(dataType));
        }

        static Dictionary<Type, Type> _eventHandlingTypes = new Dictionary<Type, Type>();
        static object CreateEventHandlingObject(Type t)
        {
            Type eventHanldingType = null;
            if (!_eventHandlingTypes.TryGetValue(t, out eventHanldingType))
            {
                lock (_eventHandlingTypes)
                {
                    if (!_eventHandlingTypes.TryGetValue(t, out eventHanldingType))
                    {
                        var aName = new AssemblyName();
                        aName.Name = "ComEvents" + Guid.NewGuid();
                        AssemblyBuilder ab = null;
#if NET6_0_OR_GREATER
                        ab = System.Reflection.Emit.AssemblyBuilder.DefineDynamicAssembly(aName, AssemblyBuilderAccess.Run);
#else
                        ab = AppDomain.CurrentDomain.DefineDynamicAssembly(aName, AssemblyBuilderAccess.Run);
#endif
                        var mb = ab.DefineDynamicModule(aName.Name);
                        var tb = mb.DefineType("Handler", TypeAttributes.Class | TypeAttributes.Public);

                        var callMeField = tb.DefineField("CallMe", typeof(Func<string, object[], object>),
                                                         FieldAttributes.Public);

                        foreach (EventInfo eInfo in t.GetEvents(BindingFlags.Instance | BindingFlags.Public))
                        {
                            var handlerType = eInfo.EventHandlerType;
                            var invokeMethod = handlerType.GetMethod("Invoke");
                            var parms = invokeMethod.GetParameters();
                            var parmTypes = new Type[parms.Length];
                            for (int i = 0; i < parms.Length; i++)
                            {
                                parmTypes[i] = parms[i].ParameterType;
                            }

                            var handlerBuilder = tb.DefineMethod(eInfo.Name, MethodAttributes.Public,
                                                                 invokeMethod.ReturnType, parmTypes);
                            var il = handlerBuilder.GetILGenerator();

                            il.DeclareLocal(typeof(object[]));
                            if (invokeMethod.ReturnType != typeof(void))
                                il.DeclareLocal(invokeMethod.ReturnType);
                            il.Emit(OpCodes.Nop);
                            il.Emit(OpCodes.Ldarg, 0);
                            il.Emit(OpCodes.Ldfld, callMeField);
                            il.Emit(OpCodes.Ldc_I4, parmTypes.Length);
                            il.Emit(OpCodes.Newarr, typeof(object));
                            il.Emit(OpCodes.Stloc_0);

                            var j = 0;
                            foreach (Type type in parmTypes)
                            {
                                il.Emit(OpCodes.Ldloc_0);
                                il.Emit(OpCodes.Ldc_I4, j);
                                il.Emit(OpCodes.Ldarg, j + 1);
                                if (type.IsValueType)
                                    il.Emit(OpCodes.Box, type);
                                il.Emit(OpCodes.Stelem_Ref);

                                j++;
                            }
                            il.Emit(OpCodes.Ldstr, eInfo.Name);
                            il.Emit(OpCodes.Ldloc_0);
                            il.Emit(OpCodes.Callvirt, typeof(Func<string, object[], object>).GetMethod("Invoke"));
                            if (invokeMethod.ReturnType != typeof(void))
                            {
                                il.Emit(OpCodes.Unbox_Any, invokeMethod.ReturnType);
                                il.Emit(OpCodes.Stloc_1);
                                il.Emit(OpCodes.Ldloc_1);
                            }
                            else
                                il.Emit(OpCodes.Pop);
                            il.Emit(OpCodes.Ret);
                        }

                        eventHanldingType = tb.CreateType();

                        _eventHandlingTypes.Add(t, eventHanldingType);
                    }
                }
            }
            return System.Activator.CreateInstance(eventHanldingType);
        }

        private Action<object> _registerEventHandlers;



        public ComColumn()
            : this(typeof(dataType).Name)
        {
        }

        internal override void BeginTask(Action<Action> collector)
        {
            if (_registerEventHandlers == null)
            {
                var t = typeof(dataType);
                var events = new List<EventInfo>();

                _taskFlowRunner.ForEachObjectColumnEvent(this,
                    s =>
                    {
                        var eInfo = t.GetEvent(s, BindingFlags.Instance | BindingFlags.Public);
                        if (eInfo != null)
                            events.Add(eInfo);
                    });

                var eventHandlingObject = CreateEventHandlingObject(t);
                eventHandlingObject.GetType().GetField("CallMe").SetValue(eventHandlingObject,
                    new Func<string, object[], object>(
                        (eventName, parameters) =>
                        {
                            var paramsAndRetVal = new object[parameters.Length];
                            if (parameters.Length > 0)
                            {
                                if (parameters.Length == 2 && ValueIsComObject() && typeof(dataType).IsAssignableFrom(parameters[0].GetType()))
                                {
                                    var fieldValues = new List<object>();
                                    foreach (var f in parameters[1].GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
                                        fieldValues.Add(f.GetValue(parameters[1]));
                                    fieldValues.Add(null);
                                    paramsAndRetVal = fieldValues.ToArray();

                                    if (eventName.EndsWith("Event") && parameters[1].GetType().Name.EndsWith(eventName))
                                        eventName = eventName.Substring(0, eventName.Length - 5);
                                }
                                else
                                    Array.Copy(parameters, paramsAndRetVal, parameters.Length);
                            }
                            _taskFlowRunner.InvokeComEvent(new ObjectEvent<dataType>(this, eventName), ValueIsComObject(), paramsAndRetVal);
                            return null;
                        }));

                _registerEventHandlers =
                    o =>
                    {
                        foreach (EventInfo ei in events)
                        {
                            var eventInfo = ei;
                            var d = Delegate.CreateDelegate(eventInfo.EventHandlerType, eventHandlingObject, eventInfo.Name);
                            try
                            {
                                eventInfo.AddEventHandler(o, d);
                                _runWhenValueIsChanged.Add(
                                    () =>
                                    {
                                        try
                                        {
                                            eventInfo.RemoveEventHandler(o, d);
                                        }
                                        catch { }
                                    });
                            }
                            catch { }
                        }
                    };
            }

            if (_autoCreateInstance)
            {
                _SetInitialValue();
                collector(Dispose);
            }

            if (!ReferenceEquals(base.Value, null) && _runWhenValueIsChanged.Count == 0)
                _registerEventHandlers(base.Value);
        }

        internal override IColumnStorageSrategy<dataType> _getDefaultStorage()
        {
            return null;
        }

        protected internal override dataType Cast(object value)
        {
            return (dataType)value;
        }

        internal override DisplayTextProvider<dataType> _CreateDisplayTextProvider(string format, string range, string nullDisplayText)
        {
            return new nullDisplayTextProvider<dataType>();
        }

        internal override void CropAndSendTo(object value, Action<dataType> to)
        {
            throw new NotImplementedException();
        }

        internal override Type GetBasicType()
        {
            return typeof(dataType);
        }


        /// <summary>
        /// Disposes the currently stored <see cref="Object"/> if it implements the <see cref="IDisposable"/> interface
        /// </summary>
        public virtual void Dispose()
        {
            if (Value != null)
            {
                Context.Current.InvokeUICommand(
                    () =>
                    {

                        var disposable = Value as IDisposable;
                        if (disposable != null)
                            disposable.Dispose();
                        if (Marshal.IsComObject(Value))
                            Marshal.FinalReleaseComObject(Value);
                    });
            }
            ResetToDefaultValue();
        }

        internal bool ForTestingTreatAsComObject;

        public void SetValueWithoutEventHandling(dataType value) { EVILSetValueWithoutRecomputeOrNothing(value); }
    }

    /// <summary>
    /// Represents a column that contains an ActiveX
    /// </summary>
    /// <typeparam name="activeXType">The ActiveX type.<br/>
    /// This type must be of <see cref="System.Windows.Forms.AxHost"/></typeparam>
    public class ActiveXColumn<activeXType> : ComColumn<activeXType>, ActiveXInterfaceForData
        where activeXType : System.Windows.Forms.Control, new()
    {



        public ActiveXColumn(string caption)
            : base(caption)
        {
        }

        public ActiveXColumn()
        {
        }

        internal override void _SetInitialValue()
        {
            var obj = Value;
            if (obj != null && !obj.IsDisposed) return;

            Context.Current.InvokeUICommand(
                () =>
                {
                    try
                    {
                        obj = new activeXType();
                    }
                    catch
                    {
                    }
                });
            Value = obj;
            if (_ocxState != null)
            {
                var axHost = obj as AxHost;
                if (axHost != null)
                    Context.Current.InvokeUICommand(() => axHost.OcxState = _ocxState);
            }
        }

        bool _inValueGetter;
        public override activeXType Value
        {
            get
            {
                var x = base.Value;
                if (x != null && !x.IsHandleCreated && !x.IsDisposed && !_inValueGetter)
                {
                    Context.Current.InvokeUICommand(
                        () =>
                        {
                            _inValueGetter = true;
                            try
                            {
                                var p = x.Parent;
                                x.Parent = new System.Windows.Forms.Control();
                                x.Parent.Visible = false;
                                var y = x.Handle;
                                x.Parent = p;
                            }
                            catch
                            {
                            }
                            finally
                            {
                                _inValueGetter = false;
                            }
                        });
                }
                return x;
            }
            set
            {
                base.Value = value;
            }
        }

        activeXType GetValueWithoutCreatingControl()
        {
            return base.Value;
        }

        public override void ResetToDefaultValue()
        {
            var x = GetValueWithoutCreatingControl();
            if (x != null && (x.IsHandleCreated && !x.IsDisposed)) return;

            base.ResetToDefaultValue();
        }

        public override void Dispose()
        {
            var x = GetValueWithoutCreatingControl();
            if (x != null && (x.IsDisposed || (x.IsHandleCreated && x.Parent != null))) return;

            base.Dispose();
        }

        System.Windows.Forms.AxHost.State _ocxState = null;

        public AxHost.State OcxState
        {
            get { return _ocxState; }
            set { _ocxState = value; }
        }

        public static implicit operator ActiveXData(ActiveXColumn<activeXType> t)
        {
            return new ActiveXData(delegate (Action<Control> obj)
                                       {
                                           activeXType ax = t.GetValueWithoutCreatingControl();
                                           if (ax != null)
                                               obj(ax);
                                       }, t);
        }
    }


}

namespace Firefly.Box.UnderConstruction
{
    interface ActiveXInterfaceForData
    { }
}
