using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Testing;
using Microsoft.Win32.SafeHandles;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.Engine
{
    internal class MultiThreadedMessageLoop
    {

        Dictionary<object, SonThread> _activeSonThreads = new Dictionary<object, SonThread>();

        Queue<Action> _processOnUIThreadActions = new Queue<Action>();
        object _myContext;
        Action<Action<WizardOfOz.Witch.UI.WindowsMessageLoop.Message>, int, Action<Action<IntPtr>>> _realMessageLoop;
        Func<bool> _isInUIThread;
        public MultiThreadedMessageLoop(object myContext, Action<Action<WizardOfOz.Witch.UI.WindowsMessageLoop.Message>, int, Action<Action<IntPtr>>> realMessageLoop, Func<bool> isInUIThread)
        {
            _myContext = myContext;
            _realMessageLoop = realMessageLoop;
            _isInUIThread = isInUIThread;
        }
        object _currentInvokeContext = null;
        public void ProcessInvokeOnUIThread()
        {
            while (_processOnUIThreadActions.Count > 0)
            {
                Action x = null;
                lock (_processOnUIThreadActions)
                {
                    x = _processOnUIThreadActions.Dequeue();
                }
                if (x != null) x();
            }
        }

        public void ProcessNextUIThreadMessage(Action<WizardOfOz.Witch.UI.WindowsMessageLoop.Message> howToPrecessIt, int msWait)
        {
            ProcessInvokeOnUIThread();
            _realMessageLoop(x =>
                                 {
                                     ProcessInvokeOnUIThread();
                                     var context = x.GetContext();
                                     if (context == _myContext)
                                         howToPrecessIt(x);
                                     else
                                     {
                                         SonThread t;
                                         if (_activeSonThreads.TryGetValue(context, out t))
                                             t.Invoke(x);
                                     }
                                 }, msWait,
                             addHandle =>
                             {
                                 lock (_activeSonThreads)
                                 {
                                     foreach (var activeSonThread in _activeSonThreads.Values)
                                         activeSonThread.AddUIWaitHandleTo(addHandle);
                                 }
                             });
        }
        public void Invoke(Action action, object context)
        {
            if (context == _myContext)
                action();
            else
                _activeSonThreads[context].Invoke(new simpleMessage(action, context));
        }
        class simpleMessage : WindowsMessageLoop.Message
        {
            Action _what;
            object _context;

            public simpleMessage(Action what, object context)
            {
                _what = what;
                _context = context;
            }

            public void DispatchMessage(WindowsMessageLoop.MessageHandler messageHandler, Action<Action, object> doOnUiThread)
            {
                _what();
            }

            public object GetContext()
            {
                return _context;
            }
        }
        public void InvokeOnUIThread(Action action, object callingContext)
        {

            if (callingContext == _myContext || callingContext == null)
                action();
            else
            {

                Exception e = null;
                _activeSonThreads[callingContext].InvokeOnUIThread(
                    () =>
                    {
                        try
                        {
                            action();
                        }
                        catch (Exception ex)
                        {
                            e = ex;
                        }
                    });
                if (e != null)
                    throw new TargetInvocationException(e);
            }
        }
        public void InvokeOnNonUIThread(Action what, object context)
        {
            if (context == _myContext || context == null)
            {
                what();
            }
            else
                _activeSonThreads[context].InvokeOnNonUIThread(what);

        }


        public void ProcessSonThreadMessage(object context, Action<WizardOfOz.Witch.UI.WindowsMessageLoop.Message> howToPrecessIt, int msWait)
        {
            _activeSonThreads[context].RecievedProcessNextMessage(howToPrecessIt, msWait);
        }


        public void AddContext(object context)
        {
            var r = new SonThread(this);
            lock (_activeSonThreads)
                _activeSonThreads.Add(context, r);
        }



        internal void RemoveContext(object callStackClass)
        {
            if (!_activeSonThreads.ContainsKey(callStackClass)) return;
            _activeSonThreads[callStackClass].Dispose();
            lock (_activeSonThreads)
                _activeSonThreads.Remove(callStackClass);
        }




        interface myState
        {
            void RecievedProcessNextMessage(Action<WizardOfOz.Witch.UI.WindowsMessageLoop.Message> howToPrecessIt, int msWait);
            void InvokeCompleted();
            void ProcessMessage(Action<WindowsMessageLoop.Message> howToProcessIt);
            void PostMessageAndWait(WindowsMessageLoop.Message action);
            void Dispose();
            bool ExitInvoke();
            void EnterInvoke();
        }

        class SonThread
        {
            myState _state;
            MultiThreadedMessageLoop _parent;
            myResetEvent _waitOfSonThread = new myResetEvent("SonThread"), _waitOfUIThread = new myResetEvent("waitOfUIThread");
            public SonThread(MultiThreadedMessageLoop loop)
            {
                _parent = loop;
                _state = new Idle(this);
            }

            void SetState(myState s)
            {

                _state = s;
                myResetEvent.Add("Set State " + s.GetType().Name);
            }

            class Idle : myState
            {
                SonThread _parent;

                bool _exitInvoke;

                public Idle(SonThread parent)
                {
                    _parent = parent;
                }

                public void RecievedProcessNextMessage(Action<WindowsMessageLoop.Message> howToPrecessIt, int msWait)
                {
                    _exitInvoke = true;
                    _parent.ProcessInvokeOnNonUIThread();
                    _parent._waitOfSonThread.WaitOne(msWait);
                    _parent._state.ProcessMessage(howToPrecessIt);


                }

                public void InvokeCompleted()
                {
                }

                public void ProcessMessage(Action<WindowsMessageLoop.Message> howToProcessIt)
                {

                }

                public void PostMessageAndWait(WindowsMessageLoop.Message action)
                {
                    new BeforeInvoke(_parent, action).SetToYou();

                }

                public void Dispose()
                {

                }

                public bool ExitInvoke()
                {
                    return _exitInvoke;
                }

                public void EnterInvoke()
                {
                    _exitInvoke = false;
                }
            }

            class BeforeInvoke : myState
            {
                SonThread _parent;


                WindowsMessageLoop.Message _what;


                public BeforeInvoke(SonThread parent, WindowsMessageLoop.Message what)
                {
                    _parent = parent;

                    _what = what;
                }

                public void RecievedProcessNextMessage(Action<WindowsMessageLoop.Message> howToPrecessIt, int msWait)
                {
                    ProcessMessage(howToPrecessIt);
                }

                public void InvokeCompleted()
                {
                }

                public void ProcessMessage(Action<WindowsMessageLoop.Message> howToProcessIt)
                {

                    _parent.SetState(new InInvoke(this));
                    howToProcessIt(_what);
                    _parent._state.InvokeCompleted();
                }

                static Exception ThreadBlockedByUICodeException()
                {
                    return new Exception("Thread blocked by UI code");
                }

                public void PostMessageAndWait(WindowsMessageLoop.Message action)
                {
                    throw ThreadBlockedByUICodeException();
                }

                public void Dispose()
                {
                    _completed = true;
                }

                public bool ExitInvoke()
                {
                    return false;
                }


                class InInvoke : myState
                {
                    BeforeInvoke _parent;

                    public InInvoke(BeforeInvoke parent)
                    {
                        _parent = parent;
                    }

                    public void RecievedProcessNextMessage(Action<WindowsMessageLoop.Message> howToPrecessIt, int msWait)
                    {

                        InvokeCompleted();
                    }

                    public void InvokeCompleted()
                    {
                        _parent._parent.SetState(new Idle(_parent._parent));
                        _parent._completed = true;
                        _parent._parent._waitOfUIThread.Set();
                    }

                    public void ProcessMessage(Action<WindowsMessageLoop.Message> howToProcessIt)
                    {
                        InvokeCompleted();
                    }

                    public void PostMessageAndWait(WindowsMessageLoop.Message action)
                    {
                        throw BeforeInvoke.ThreadBlockedByUICodeException();
                    }

                    public void Dispose()
                    {
                        _parent._completed = true;
                    }

                    public bool ExitInvoke()
                    {
                        return false;
                    }

                    public void EnterInvoke()
                    {
                    }
                }
                bool _completed = false;

                public void SetToYou()
                {
                    _parent.SetState(this);
                    _parent._waitOfSonThread.Set();
                    while (!_completed)
                    {
                        _parent._waitOfUIThread.WaitOne();
                        _parent._parent.ProcessInvokeOnUIThread();
                    }
                }

                public void EnterInvoke()
                {
                }
            }

            public void Invoke(WindowsMessageLoop.Message message)
            {
                _state.PostMessageAndWait(message);
            }

            bool _inInvokeOnUIThread;
            public void InvokeOnUIThread(Action action)
            {
                if (_parent._isInUIThread())
                {
                    action();
                    return;
                }

                var done = false;
                lock (_parent._processOnUIThreadActions)
                {
                    _parent._processOnUIThreadActions.Enqueue(() =>
                                                                  {
                                                                      try
                                                                      {
                                                                          action();
                                                                          done = true;
                                                                      }
                                                                      finally
                                                                      {

                                                                          _waitOfSonThread.Set();
                                                                      }
                                                                  });
                }
                var b = _inInvokeOnUIThread;
                _inInvokeOnUIThread = true;
                try
                {
                    _waitOfUIThread.Set();
                    while (!done)
                    {
                        _waitOfSonThread.WaitOne();
                        ProcessInvokeOnNonUIThread();
                    }
                }
                finally
                {
                    _inInvokeOnUIThread = b;
                }
            }
            Queue<Action> _invokeOnNonUIThreadActions = new Queue<Action>();
            public void InvokeOnNonUIThread(Action what)
            {
                if (!_parent._isInUIThread())
                {
                    what();
                    return;
                }
                if (!_inInvokeOnUIThread)
                {
                    Invoke(new simpleMessage(what, null));
                    return;
                }
                bool done = false;
                _invokeOnNonUIThreadActions.Enqueue(() =>
                                           {
                                               what();
                                               done = true;
                                               _waitOfUIThread.Set();
                                           });
                _waitOfSonThread.Set();
                _state.EnterInvoke();
                while (!done && !_state.ExitInvoke())
                {
                    _waitOfUIThread.WaitOne();
                    _parent.ProcessInvokeOnUIThread();
                }
            }

            void ProcessInvokeOnNonUIThread()
            {
                while (_invokeOnNonUIThreadActions.Count > 0)
                {
                    Action x = null;
                    lock (_invokeOnNonUIThreadActions)
                    {
                        x = _invokeOnNonUIThreadActions.Dequeue();
                    }
                    if (x != null) x();
                }
            }


            public void RecievedProcessNextMessage(Action<WindowsMessageLoop.Message> howToPrecessIt, int msWait)
            {
                _state.RecievedProcessNextMessage(howToPrecessIt, msWait);
            }

            public void Dispose()
            {
                _state.Dispose();
                _state = new KilledState();
                _waitOfSonThread.Set();
                _waitOfUIThread.Set();


            }
            class KilledState : myState
            {
                public void RecievedProcessNextMessage(Action<WindowsMessageLoop.Message> howToPrecessIt, int msWait)
                {

                }

                public void InvokeCompleted()
                {
                }

                public void ProcessMessage(Action<WindowsMessageLoop.Message> howToProcessIt)
                {
                }

                public void PostMessageAndWait(WindowsMessageLoop.Message action)
                {
                }

                public void Dispose()
                {

                }

                public bool ExitInvoke()
                {
                    return true;
                }

                public void EnterInvoke()
                {
                }
            }

            public void AddUIWaitHandleTo(Action<IntPtr> addHandle)
            {
                _waitOfUIThread.AddHandleTo(addHandle);
            }
        }



    }

    class myResetEvent
    {
        AutoResetEvent _x = new AutoResetEvent(false);
        static List<What> _what = new List<What>();
        public static void Clear()
        {
            _what.Clear();
        }

        string _name;

        public myResetEvent(string name)
        {
            _name = name;
        }

        class What
        {



            public string Name;
            public string what;
            public string CallStack;


            public What(string name, string what)
            {
                Name = name;
                this.what = what;
                CallStack = "";
                return;
                var s = System.Environment.StackTrace;
                s = s.Substring(s.IndexOf(" at ") + 4);
                s = s.Substring(s.IndexOf(" at ") + 4);
                s = s.Substring(s.IndexOf(" at ") + 4);
                s = s.Substring(s.IndexOf(" at ") + 4);
                s = s.Substring(s.IndexOf(" at ") + 4);
                s = s.Substring(s.IndexOf(" at ") + 4);
                s = s.Replace("TestFirefly.Box.PeriodicTests.", "").Replace("Firefly.Box.", "");
                CallStack = s;

            }
            public override string ToString()
            {
                return Name + " - " + what + " - " + CallStack.Remove(CallStack.IndexOf('('));
            }
        }
        void AddWhat(string xx)
        {
            return;

            lock (_what)
            {
                _what.Add(new What(_name, xx));
            }
        }

        public void Set()
        {
            AddWhat("set");
            _wasSet = true;
            _x.Set();
        }

        public void Reset()
        {
            AddWhat("reset");
            _x.Reset();
            _wasSet = false;
        }

        [DllImport("kernel32", SetLastError = true, ExactSpelling = true)]
        static extern Int32 WaitForSingleObject(SafeWaitHandle handle, Int32 milliseconds);

        public void WaitOne(int msWait)
        {

            AddWhat("Wait with timer");
            //_x.WaitOne(msWait);
            WaitForSingleObject(_x.SafeWaitHandle, msWait);
            _wasSet = false;
        }
        bool _wasSet = false;
        public void WaitOne()
        {

            AddWhat("wait");
            do
            {
                //_x.WaitOne(10);
                WaitForSingleObject(_x.SafeWaitHandle, 10);
            } while (!_wasSet);
            _wasSet = false;
        }

        public static void Add(string message)
        {
            lock (_what)
            {
                _what.Add(new What(message, ""));
            }

        }


        public void AddHandleTo(Action<IntPtr> addHandle)
        {
            addHandle(_x.SafeWaitHandle.DangerousGetHandle());
        }
    }
}
