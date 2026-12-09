using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box;
using Firefly.Box.Advanced;

namespace WizardOfOz.Witch.Engine
{
    interface ColumnExpression
    {
        void ExtractRecomputePathButDoNotRecompute(ContextUser contextUser, RecomputeItem identifier);
        void SetTheColumnAcordingToYou(ContextUser contextUser, RecomputeItem identifier);
        void RecomputeBecause(RecomputeItem changed, ContextUser contextUser, RecomputeItem identifier);
    }
    
}
