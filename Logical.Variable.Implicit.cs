using System;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.Data
{
    public partial class BoolColumn
    {
        public static implicit operator bool(BoolColumn v)
        {
            return v.Value;
        }
        public static implicit operator Bool(BoolColumn v)
        {
            if (ReferenceEquals(v, null))
                return null;
            return v.Value;
        }
        public static Bool operator !  (BoolColumn v)
    {
            if (ReferenceEquals(v,null)||ReferenceEquals(v.Value,null))
                return null;
            return !v.Value;
    }

        internal override Bool GetDefaultValueInsteadOfNullWhenNoNullIsAllowed()
        {
            return false;
        }

            
    }
}
