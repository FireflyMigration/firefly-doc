using System;

namespace Firefly.Box.Engine
{
    delegate void AddLeaveControlAction(Command command, CommandToRunAfterLeavingControl commandToRunAfterLeavingControl);

    delegate void CommandToRunAfterLeavingControl();

    interface LeaveControlAction
    {
        void AddTo(AddLeaveControlAction me);
    }
}