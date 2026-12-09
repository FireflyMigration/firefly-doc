using System;

namespace WizardOfOz.Witch.Engine
{
    internal interface UserFlowItem
    {
        void ActivateFlow(UserFlowItemActivationResult result);
    }
}