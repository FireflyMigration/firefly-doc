using System;
using Firefly.Box;
using Firefly.Box.Advanced;

namespace WizardOfOz.Witch.Engine
{
    interface TriggerForCheck
    {
        void CheckTriggerApplies(Trigger trigger, bool ignoreEnabled, Action<Command> callIfHandledAndPossiblySwitchCommand, object[] args);
    }
}