using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Testing;
using Firefly.Box.UI.Advanced;

namespace WizardOfOz.Witch.UI
{
    interface Suspended
    {
        bool isSuspended { get; }
        void AddCommandForResume(Action command);
        void AddCommandForResume(Action command, SuspendedCommandStillValid commandStillValid, bool ignoreInForcePaint);
        void AddSuspendedCommandWithId(IComparable id, Action action);
        void AddSuspendedCommandWithId(IComparable id, Action action, SuspendedCommandStillValid commandStillValid);
        void WithdrawSuspendedCommand(IComparable commandId);
        LayoutManager Layout { get; }
        void AddCommandForAfterResume(Action command);
        void AddCommandForAfterResume(Action command, bool ignoreInForcePaint);
        void AddSuspendedCommandWithId(IComparable commandId, Action action, SuspendedCommandStillValid commandStillValid, bool ignoreInForcePaint);
    }
    interface SuspendManager : Suspended
    {
        void Suspend();
        void Resume();
        void Flush(bool whileBusy);
        void AssertLessThan(int thisManySuspendedCommands);
        void AssertOnResumeIfOver10Commands(Action whileRunningThis);
        void Resume(bool forForcePaint);
    }

    class SuspendedCommandClass
    {
        Func<Suspended> _suspendManager;
        Action _command;
        Guid _commandId = Guid.NewGuid();
        bool _setToRunOnResume = false;
        bool _ignoreInForcedPaint = false;

        public SuspendedCommandClass(Func<Suspended> suspendManager, Action command) : this(suspendManager, command, false)
        {

        }
        public SuspendedCommandClass(Func<Suspended> suspendManager, Action command, bool ignoreInForcedPaint)
        {
            _suspendManager = suspendManager;
            _command = command;
            _ignoreInForcedPaint = ignoreInForcedPaint;
        }

        public void SetToRunOnResume()
        {
            _setToRunOnResume = true;
            _suspendManager().AddSuspendedCommandWithId(_commandId,
                delegate
                {
                    _command();
                    _setToRunOnResume = false;
                });
        }

        public void RunIfSetToRunOnResume()
        {
            if (_setToRunOnResume)
            {
                _suspendManager().WithdrawSuspendedCommand(_commandId);
                _command();
            }
        }
    }

    delegate bool SuspendedCommandStillValid();
    class DummySuspendManager : SuspendManager
    {
        public static readonly DummySuspendManager Instance = new DummySuspendManager();

        public LayoutManager Layout
        {
            get { return DummyLayoutManager.Instance; }
        }

        public void Suspend()
        {
        }

        public void Resume()
        {
        }

        public void AddCommandForAfterResume(Action command)
        {
            command();
        }

        public void AddSuspendedCommandWithId(IComparable commandId, Action action, SuspendedCommandStillValid commandStillValid, bool ignoreInForcePaint)
        {
            if (commandStillValid())
                action();
        }

        public void Flush(bool whileBusy)
        {
        }

        public void AssertLessThan(int numberOfCommands)
        {
            throw new NotImplementedException();
        }

        public void AssertOnResumeIfOver10Commands(Action action)
        {
            throw new NotImplementedException();
        }

        public void Resume(bool forForcePaint)
        {
        }

        public void AddCommandForResume(Action command, SuspendedCommandStillValid commandStillValid, bool ignoreInForcePaint)
        {
        }

        public void AddSuspendedCommandWithId(IComparable id, Action action)
        {
            action();
        }

        public void AddSuspendedCommandWithId(IComparable id, Action action, SuspendedCommandStillValid commandStillValid)
        {
            if (commandStillValid()) action();
        }

        public void WithdrawSuspendedCommand(IComparable commandId)
        {
        }

        public bool isSuspended
        {
            get { return false; ; }
        }

        public void AddCommandForResume(Action command)
        {
            command();
        }

        public void AddCommandForAfterResume(Action command, bool ignoreInForcePaint)
        {
            command();
        }
    }

    class DisablingSuspendManager : Suspended
    {

        public void AddCommandForResume(Action command)
        {
        }

        public void AddCommandForResume(Action command, SuspendedCommandStillValid commandStillValid, bool ignoreInForcePaint)
        {
        }

        public void AddSuspendedCommandWithId(IComparable id, Action action,
                                              SuspendedCommandStillValid commandStillValid)
        {
        }

        public void AddSuspendedCommandWithId(IComparable id, Action action)
        {
        }

        public bool isSuspended
        {
            get { return true; }
        }

        public void WithdrawSuspendedCommand(IComparable commandId)
        {
        }

        public LayoutManager Layout
        {
            get { return new DisablingLayoutManager(); }
        }

        public void AddCommandForAfterResume(Action command)
        {

        }

        public void AddSuspendedCommandWithId(IComparable commandId, Action action, SuspendedCommandStillValid commandStillValid, bool ignoreInForcePaint)
        {
        }

        public void AddCommandForAfterResume(Action command, bool ignoreInForcePaint)
        {
        }

        class DisablingLayoutManager : LayoutManager
        {
            public void SetBounds(System.Windows.Forms.Control control, int x, int y, int width, int height,
                                  BoundsSpecified specified, Action doDefault)
            {
            }

            public void DoUpdate(ControlBase controlBase)
            {
            }

            public void SetBounds(System.Windows.Forms.Control control, int x, int y, int width, int height,
                                  Action doDefault)
            {
            }

            public void SetVisible(System.Windows.Forms.Control control, bool visible)
            {
            }
        }
    }
}
