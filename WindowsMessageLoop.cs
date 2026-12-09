using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Firefly.Box.Interop.UI;
using Microsoft.Win32.SafeHandles;
using WizardOfOz.Witch.Engine;

namespace WizardOfOz.Witch.UI
{
    class DefaultMessageHandler : WindowsMessageLoop.MessageHandler
    {
        public void HandleMouseDown(Control control, bool leftButtonWasUsed, Point location, Action dispatchToWindows, Action sendMouseUp)
        {
            dispatchToWindows();
        }

        public void HandleKeyboard(System.Windows.Forms.Control control, Keys keyData, Action dispatchToWindows)
        {
            dispatchToWindows();
        }

        public void HandleLeftDoubleClick(System.Windows.Forms.Control controlClicked, Point location, Action dispatchToWindows)
        {
            dispatchToWindows();
        }

        public void HandleChar(char c, Action dispatchToWindows)
        {
            dispatchToWindows();
        }

        public void HandleLeftMouseUp(Control controlClicked)
        {
        }
    }

    delegate void HandleMouseHit(System.Windows.Forms.Control control, Action dispatchToWindows, Action sendMouseUp);
    class WindowsMessageLoop
    {
        [Serializable, System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct MSG
        {
            public IntPtr hwnd;
            public int message;
            public IntPtr wParam;
            public IntPtr lParam;
            public int time;
            public int pt_x;
            public int pt_y;
        }
        [DllImport("User32.Dll", EntryPoint = "PostMessageA")]
        static extern bool PostMessage(IntPtr hWnd, uint msg, int wParam, int lParam);
        internal static void ClickOnWindow(IntPtr hwnd)
        {
            PostMessage(hwnd, WM_LBUTTONDOWN, 0, 0);
            PostMessage(hwnd, WM_LBUTTONUP, 0, 0);
        }

        private const int WM_LBUTTONDOWN = 0x201;
        private const int WM_LBUTTONUP = 0x202;
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
        static extern bool PeekMessage([System.Runtime.InteropServices.In, System.Runtime.InteropServices.Out] ref MSG msg, System.Runtime.InteropServices.HandleRef hwnd, int msgMin, int msgMax, int remove);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto, ExactSpelling = true)]
        static extern bool IsWindowUnicode(System.Runtime.InteropServices.HandleRef hWnd);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, ExactSpelling = true)]
        static extern bool GetMessageW([System.Runtime.InteropServices.In, System.Runtime.InteropServices.Out] ref MSG msg, System.Runtime.InteropServices.HandleRef hWnd, int uMsgFilterMin, int uMsgFilterMax);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Ansi, ExactSpelling = true)]
        static extern bool GetMessageA([System.Runtime.InteropServices.In, System.Runtime.InteropServices.Out] ref MSG msg, System.Runtime.InteropServices.HandleRef hWnd, int uMsgFilterMin, int uMsgFilterMax);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto, ExactSpelling = true)]
        static extern bool TranslateMessage([System.Runtime.InteropServices.In, System.Runtime.InteropServices.Out] ref MSG msg);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, ExactSpelling = true)]
        static extern IntPtr DispatchMessageW([System.Runtime.InteropServices.In] ref MSG msg);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Ansi, ExactSpelling = true)]
        static extern IntPtr DispatchMessageA([System.Runtime.InteropServices.In] ref MSG msg);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto, ExactSpelling = true)]
        static extern void WaitMessage();
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto, ExactSpelling = true)]
        static extern IntPtr GetAncestor(System.Runtime.InteropServices.HandleRef hWnd, int flags);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto, ExactSpelling = true)]
        static extern bool IsDialogMessage(System.Runtime.InteropServices.HandleRef hWndDlg, [System.Runtime.InteropServices.In, System.Runtime.InteropServices.Out] ref MSG msg);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern uint MsgWaitForMultipleObjectsEx(int nCount, IntPtr[] pHandles, uint dwMilliseconds, uint dwWakeMask, uint dwFlags);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto, ExactSpelling = true)]
        public static extern bool UpdateWindow(System.Runtime.InteropServices.HandleRef hWnd);

        public delegate bool StopLoop();

        static System.Runtime.InteropServices.HandleRef NullHandleRef = new System.Runtime.InteropServices.HandleRef(null, IntPtr.Zero);
        internal interface MessageLoop
        {
            void ProcessNextMessage(Action<Message> howToProcessIt, int waitMS, Action<Action<IntPtr>> addWaitHandles);
            void UpdateAllWindows();
            void WrapRunFirstMessageLoop(Action run);
        }

        internal class DummyMessageLoop : MessageLoop
        {
            public void ProcessNextMessage(Action<Message> howToProcessIt, int waitMS, Action<Action<IntPtr>> addWaitHandles)
            {
            }

            public void UpdateAllWindows()
            {
            }

            public void WrapRunFirstMessageLoop(Action run)
            {
                run();
            }
        }

        internal interface Message
        {
            void DispatchMessage(MessageHandler messageHandler, Action<Action, object> doOnUiThread);
            object GetContext();
        }
        internal interface MessageHandler
        {
            void HandleMouseDown(System.Windows.Forms.Control control, bool leftButtonWasUsed, Point location, Action dispatchToWindows, Action sendMouseUp);
            void HandleKeyboard(System.Windows.Forms.Control control, Keys keyData, Action dispatchToWindows);
            void HandleLeftDoubleClick(System.Windows.Forms.Control controlClicked, Point location, Action dispatchToWindows);
            void HandleChar(char c, Action dispatchToWindows);
            void HandleLeftMouseUp(System.Windows.Forms.Control controlClicked);
        }

        class WindowsEvilMessage : Message
        {
            MSG _msg;
            Action _dispatch;
            Action<MessageHandler, Action> _doIt;
            bool _dispatched;

            public WindowsEvilMessage(MSG msg, Action dispatch)
            {
                _msg = msg;
                _dispatch =
                    () =>
                    {
                        dispatch();
                        _dispatched = true;
                    };
                System.Windows.Forms.Control control = System.Windows.Forms.Control.FromChildHandle(_msg.hwnd);

                if (IsMouseDownMessage())
                {
                    var location = new System.Drawing.Point(_msg.pt_x, _msg.pt_y);
                    if (control != null)
                    {
                        location = control.PointToClient(location);
                        Firefly.Box.UI.Form.SetLastClicked(control, location, true);
                    }
                    _doIt = (messageHandler, x) =>
                    messageHandler.HandleMouseDown(control, IsLeftButtonDownMessage(), location,
                        x, delegate
                               {
                                   SendMessage(new System.Runtime.InteropServices.HandleRef(control, _msg.hwnd), 0x202,
                                               _msg.wParam, _msg.lParam);
                               });
                }
                else if (IsLeftDoubleClick())
                {
                    var location = new System.Drawing.Point(_msg.pt_x, _msg.pt_y);
                    if (control != null)
                        location = control.PointToClient(location);
                    _doIt = (messageHandler, x) =>
                    messageHandler.HandleLeftDoubleClick(control, location, x);
                }
                else if (_msg.message == 0x202)
                {
                    _doIt = (messageHandler, x) =>
                    {
                        x();
                        messageHandler.HandleLeftMouseUp(control);
                    };
                }
                else if ((_msg.message == 0x100) || (_msg.message == 0x104))
                {
                    var keys = ((Keys)((int)_msg.wParam));
                    var keysWithModifiers = ((Keys)((int)_msg.wParam)) | System.Windows.Forms.Control.ModifierKeys;
                    _doIt = (messageHandler, x) =>
                                {
                                    messageHandler.HandleKeyboard(control, keysWithModifiers, x);
                                    if (keys == Keys.F1 && !_dispatched)
                                    {
                                        MSG m = new MSG();
                                        do ;
                                        while (PeekMessage(ref m, NullHandleRef, 0x4d, 0x4d, 1));
                                    }
                                };
                }
                else if (_msg.message == 0x102)
                {
                    _doIt = (messageHandler, x) =>
                    messageHandler.HandleChar((char)((ushort)((long)_msg.wParam)), x);
                }
                else
                {
                    _doIt = (messageHandler, x) =>
                    x();
                }
            }

            bool IsMouseDownMessage()
            {
                return _msg.message == 0x201 ||
                       _msg.message == 0x204 ||
                       _msg.message == 0x207;
            }

            bool IsLeftDoubleClick()
            {
                return _msg.message == 0x203;
            }

            bool IsLeftButtonDownMessage()
            {
                return _msg.message == 0x201;
            }

            public void DispatchMessage(MessageHandler messageHandler, Action<Action, object> doOnUIThread)
            {
                Action x = () => doOnUIThread(_dispatch, GetContext());
                _doIt(messageHandler, x);

            }

            public object GetContext()
            {
                System.Windows.Forms.Control control = System.Windows.Forms.Control.FromChildHandle(_msg.hwnd);
                if (control == null)
                    return null;
                Firefly.Box.UI.Form f = control as Firefly.Box.UI.Form;
                while (control.Parent != null && f == null)
                {
                    control = control.Parent;
                    f = control as Firefly.Box.UI.Form;
                }
                if (f == null)
                {
                    var cm = control as ContextMenuStrip;
                    if (cm != null && cm.SourceControl != null)
                        f = cm.SourceControl.FindForm() as Firefly.Box.UI.Form;
                }
                if (f == null)
                    return null;
                return f.GetContext();

            }
        }

        static int SignedHIWORD(IntPtr n)
        {
            return (short)((((int)((long)n)) >> 0x10) & 0xffff);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto, SetLastError = false)]
        static extern IntPtr SendMessage(System.Runtime.InteropServices.HandleRef hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        public class WindowsEvilMessageLoop : MessageLoop
        {
            void HandleNextMessage(MSG peekedMessage, Action<MSG, Action> handle)
            {
                var msg = new MSG();
                Action dispatch = () => { };
                var messageFound = false;
                if ((peekedMessage.hwnd != IntPtr.Zero) && IsWindowUnicode(new System.Runtime.InteropServices.HandleRef(null, peekedMessage.hwnd)))
                {
                    if (GetMessageW(ref msg, NullHandleRef, 0, 0))
                    {
                        dispatch = delegate { DispatchMessageW(ref msg); };
                        messageFound = true;
                    }
                }
                else
                {
                    if (GetMessageA(ref msg, NullHandleRef, 0, 0))
                    {
                        dispatch = delegate { DispatchMessageA(ref msg); };
                        messageFound = true;
                    }
                }
                if (!messageFound) return;
                System.Windows.Forms.Message message = System.Windows.Forms.Message.Create(msg.hwnd, msg.message, msg.wParam, msg.lParam);
                if (System.Windows.Forms.Application.FilterMessage(ref message) && !(msg.message == 0x100 && msg.wParam.ToInt32() == 0x70) /* W11312 */)
                    return;
                msg.hwnd = message.HWnd;
                msg.message = message.Msg;
                msg.wParam = message.WParam;
                msg.lParam = message.LParam;
                handle(msg,
                    delegate
                    {
                        if (!PreTranslateMessage(ref msg))
                        {
                            TranslateMessage(ref msg);
                            dispatch();
                        }
                    });
            }

            bool PeekMsg(ref MSG msg)
            {
                while (PeekMessage(ref msg, NullHandleRef, 0, 0, 0))
                {
                    if (msg.message >= 0x8000)
                        HandleNextMessage(msg, (msg1, dispatch) => new WindowsEvilMessage(msg1, dispatch).DispatchMessage(new DefaultMessageHandler(), (action, o) => action()));
                    else
                        return true;
                }
                return false;
            }

            int _threadId = 0;
            int _processId = 0;

            void StealFocusFromOtherThreads()
            {
                if (_threadId == 0)
                    _threadId = GetCurrentThreadId();
                if (_processId == 0)
                    _processId = GetCurrentProcessId();
                var h = GetFocus();
                if (h == IntPtr.Zero) return;
                int processId;
                if (GetWindowThreadProcessId(h, out processId) == _threadId) return;
                if (processId != _processId) return;
                var c = Control.FromChildHandle(h);
                if (c == null) return;
                var f = c.FindForm();
                if (f != null && f.ActiveControl != null && f.ActiveControl != c)
                {
                    if (f.InvokeRequired)
                        f.BeginInvoke(new Action(() => f.ActiveControl.Focus()));
                    else
                        f.ActiveControl.Focus();
                }
            }

            public void ProcessNextMessage(Action<Message> howToProcessIt, int waitMs, Action<Action<IntPtr>> addWaitHandles)
            {
                var msg = new MSG();

                bool thereIsAMessageToHandle;
                if (!(thereIsAMessageToHandle = PeekMsg(ref msg)) && waitMs > 0)
                {
                    System.Windows.Forms.Application.RaiseIdle(EventArgs.Empty);
                    if (Firefly.Box.UI.Form.StealKeyboardFocusFromForeignWindows)
                        StealFocusFromOtherThreads();
                    var handles = new List<IntPtr>();
                    addWaitHandles(handles.Add);
                    MsgWaitForMultipleObjectsEx(handles.Count, handles.ToArray(), (uint)waitMs, 0x04BF | 0x0040, 0x0004);
                    thereIsAMessageToHandle = PeekMsg(ref msg);
                }
                if (thereIsAMessageToHandle)
                {
                    HandleNextMessage(msg,
                        (msg1, dispatch) =>
                        {
                            var x = new WindowsEvilMessage(msg1, dispatch);
                            howToProcessIt(x);
                        });
                }
            }

            [DllImport("user32.dll")]
            static extern IntPtr GetFocus();

            [DllImport("user32.dll", CharSet = CharSet.Auto)]
            static extern int GetWindowThreadProcessId(IntPtr hWnd, out int lpdwProcessId);

            [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
            extern static int GetCurrentThreadId();

            [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
            extern static int GetCurrentProcessId();

            public void UpdateAllWindows()
            {
                var msg = new MSG();
                while (PeekMessage(ref msg, NullHandleRef, 15, 15, 1))
                    UpdateWindow(new System.Runtime.InteropServices.HandleRef(null, msg.hwnd));
            }

            public void WrapRunFirstMessageLoop(Action run)
            {
                var ac = new ApplicationContext();
                var idle = new System.EventHandler(delegate { });
                idle = new System.EventHandler(delegate
                {
                    Application.Idle -= idle;
                    try
                    {
                        run();
                    }
                    finally
                    {
                        ac.ExitThread();
                    }
                });
                Application.Idle += idle;
                Application.Run(ac);
            }
        }

        [Flags]
        public enum PeekMessageParams
        {
            PM_NOREMOVE = 0x0000,
            PM_REMOVE = 0x0001,
            PM_NOYIELD = 0x0002,
            PM_QS_INPUT = QueueStatusFlags.QS_INPUT << 16,

            PM_QS_POSTMESSAGE = (QueueStatusFlags.QS_POSTMESSAGE | QueueStatusFlags.QS_HOTKEY | QueueStatusFlags.QS_TIMER) << 16,
            PM_QS_PAINT = QueueStatusFlags.QS_PAINT << 16,
            PM_QS_SENDMESSAGE = QueueStatusFlags.QS_SENDMESSAGE << 16
        }

        [Flags]
        public enum QueueStatusFlags
        {
            QS_KEY = 0x0001,
            QS_MOUSEMOVE = 0x0002,
            QS_MOUSEBUTTON = 0x0004,
            QS_POSTMESSAGE = 0x0008,
            QS_TIMER = 0x0010,
            QS_PAINT = 0x0020,
            QS_SENDMESSAGE = 0x0040,
            QS_HOTKEY = 0x0080,
            QS_ALLPOSTMESSAGE = 0x0100,
            QS_RAWINPUT = 0x0400,
            QS_MOUSE = QS_MOUSEMOVE | QS_MOUSEBUTTON,
            QS_INPUT = QS_MOUSE | QS_KEY | QS_RAWINPUT,
            QS_ALLEVENTS = QS_INPUT | QS_POSTMESSAGE | QS_TIMER | QS_PAINT | QS_HOTKEY,
            QS_ALLINPUT = QS_INPUT | QS_POSTMESSAGE | QS_TIMER | QS_PAINT | QS_HOTKEY | QS_SENDMESSAGE
        }

        static bool PreTranslateMessage(ref MSG msg)
        {
            if ((msg.message >= 0x100) && (msg.message <= 0x108))
            {
                if (msg.message == 0x102)
                {
                    int num1 = 0x1460000;
                    if (((((int)msg.wParam) == 3) && ((((int)msg.lParam) & num1) == num1)) && System.Diagnostics.Debugger.IsAttached)
                    {
                        System.Diagnostics.Debugger.Break();
                    }
                }
                System.Windows.Forms.Control control1 = System.Windows.Forms.Control.FromChildHandle(msg.hwnd);
                bool flag2 = false;
                System.Windows.Forms.Message message1 = System.Windows.Forms.Message.Create(msg.hwnd, msg.message, msg.wParam, msg.lParam);
                if (control1 != null)
                {
                    if (control1.PreProcessControlMessage(ref message1) == System.Windows.Forms.PreProcessControlState.MessageProcessed)
                    {
                        flag2 = true;
                    }
                }
                else
                {
                    IntPtr ptr1 = GetAncestor(new System.Runtime.InteropServices.HandleRef(null, msg.hwnd), 2);
                    if ((ptr1 != IntPtr.Zero) && IsDialogMessage(new System.Runtime.InteropServices.HandleRef(null, ptr1), ref msg))
                    {
                        return true;
                    }
                }
                msg.wParam = message1.WParam;
                msg.lParam = message1.LParam;
                if (flag2)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
