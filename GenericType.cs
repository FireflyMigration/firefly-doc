using System;
using Firefly.Box.Data.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.Advanced
{
    interface ReferenceForFilter<BaseType>
    {
        BaseType Value { get;}
        ColumnFilterValue GetColumnValue(TypedColumnBase<BaseType> originalColumn);
        bool CanYouBeQueried();
        BaseType GetValueWithoutCheckAndRecompute();
    }
    delegate void SupplyRangeInformationDelegate(string range, AddRangeValue value,Action invalidRange);
    
}