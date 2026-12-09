using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;

namespace Firefly.Box.Engine
{
    class EventRegistrator
    {
        static int _i = 0;
        public static void RegisterEvent(System.Type t, object o,string eventName,Action<object[]> whatToCall)
        {
            System.Reflection.EventInfo eInfo = t.GetEvent(eventName);

            Type handlerType = eInfo.EventHandlerType;
            MethodInfo invokeMethod = handlerType.GetMethod("Invoke");
            ParameterInfo[] parms = invokeMethod.GetParameters();
            Type[] parmTypes = new Type[parms.Length];
            for (int i = 0; i < parms.Length; i++)
            {
                parmTypes[i] = parms[i].ParameterType;
            }

            DynamicMethod theMethod =
                new DynamicMethod("myMethod" + _i++, invokeMethod.ReturnType, parmTypes,
                                  typeof (EventRegistrator).GetType().Module);

            
            ILGenerator il = theMethod.GetILGenerator();
            /*il.Emit(OpCodes.Nop);
            il.Emit(OpCodes.Ldarg_3);
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Newarr, typeof (object));*/
            
          //  il.EmitWriteLine("Timer's Elapsed event is raised.");
            il.Emit(OpCodes.Ldstr, "Timer's Elapsed event is raised.");
            Type[] types = new Type[] { typeof(string) };
            MethodInfo method = typeof(Console).GetMethod("WriteLine", types);
            il.Emit(OpCodes.Call, method);

            il.Emit(OpCodes.Ret);
            Delegate d = theMethod.CreateDelegate(handlerType);
            eInfo.AddEventHandler(o, d);
        }
        public static void RegisterEvent2(System.Type t, object o,string eventName,Action<object[]> whatToCall)
        {
            whatToCall(new object[]{});
        }
    }
}
