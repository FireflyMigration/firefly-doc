using System;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;

namespace WizardOfOz.Witch.UI
{
    delegate void LayoutCommand(LayoutManager manager);
    interface LayoutManager
    {
        void SetVisible(System.Windows.Forms.Control control, bool visible);
        void SetBounds(System.Windows.Forms.Control control, int x, int y, int width, int height, Action doDefault);
        void SetBounds(System.Windows.Forms.Control control, int x, int y, int width, int height, BoundsSpecified specified, Action doDefault);
        void DoUpdate(ControlBase controlBase);
    }
    class DummyLayoutManager : LayoutManager
    {
        public static readonly DummyLayoutManager Instance = new DummyLayoutManager();
        public void SetVisible(System.Windows.Forms.Control control, bool visible)
        {
            control.Visible = visible;
        }

        public void SetBounds(System.Windows.Forms.Control control, int x, int y, int width, int height, Action doDefault)
        {
            doDefault();
        }

        public void SetBounds(System.Windows.Forms.Control control, int x, int y, int width, int height, BoundsSpecified specified, Action doDefault)
        {
            doDefault();
        }

        public void DoUpdate(ControlBase controlBase)
        {
            controlBase.DoUpdate();
        }
    }
    class LayoutTransaction
    {
        public void RunWithin(LayoutCommand command, int numberOfCommands)
        {
            LayoutManagerClass lm = new LayoutManagerClass(numberOfCommands, false);
            try
            {
                command(lm);
            }
            finally
            {
                lm.Commit();
            }
        }
        public void RunWithNoRedraw(LayoutCommand command)
        {
            LayoutManagerClass lm = new LayoutManagerClass(100, true);
            try
            {
                command(lm);
            }
            finally
            {
                lm.Commit();
            }
        }
        class LayoutManagerClass : LayoutManager
        {
            [System.Runtime.InteropServices.DllImport("user32.dll")]
            static extern System.IntPtr DeferWindowPos(System.IntPtr hWinPosInfo, System.IntPtr hWnd, System.IntPtr hWndInsertAfter,
                                                int x, int y, int cx, int cy, uint uFlags);
            [System.Runtime.InteropServices.DllImport("user32.dll")]
            static extern System.IntPtr BeginDeferWindowPos(int nNumWindows);

            [System.Runtime.InteropServices.DllImport("user32.dll")]
            static extern bool EndDeferWindowPos(System.IntPtr hWinPosInfo);

            System.IntPtr _handle = System.IntPtr.Zero;
            bool _noRedraw;
            public LayoutManagerClass(int numberOfCommands, bool noRedraw)
            {
                _handle = BeginDeferWindowPos(numberOfCommands);
                _noRedraw = noRedraw;
            }
            public void SetVisible(System.Windows.Forms.Control control, bool visible)
            {
                _handle = DeferWindowPos(_handle, control.Handle, System.IntPtr.Zero, 0, 0, 0, 0,
                               (uint) (0x17 | (visible ? 0x40 : 0x80)));
            }

            public void SetBounds(System.Windows.Forms.Control control, int x, int y, int width, int height, Action doDefault)
            {
                if (!control.IsHandleCreated)
                {
                    doDefault();
                    return;
                }
                _handle = DeferWindowPos(_handle, control.Handle, System.IntPtr.Zero, x, y, width, height, 0x14|0x100|(uint)(_noRedraw ? 8 : 0));
            }

            public void SetBounds(System.Windows.Forms.Control control, int x, int y, int width, int height, BoundsSpecified specified, Action doDefault)
            {
                SetBounds(control, x, y, width, height, doDefault);
            }

            public void DoUpdate(ControlBase controlBase)
            {
                controlBase.DoUpdate();
            }

            public void Commit()
            {
                if (!EndDeferWindowPos(_handle))
                    throw new Error.DidNotAnticipateThis();
            }
        }
    }
}
