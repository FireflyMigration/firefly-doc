using System;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Engine;

namespace WizardOfOz.Witch.Types
{
    interface ColumnChangeObserver
    {
        void ValueWasSet(bool supressRowChange, ValueChangedHandler valueChanged, ValueChangedHandler valueHasChangedForRecomputeUse, bool becauseOfBindValue);
    }
    interface ColumnQueryObserver
    {
        void ValueWasQueried();
    }
    class ColumnQueryObserverDummy:ColumnQueryObserver
    {
        public static ColumnQueryObserver Instance = new ColumnQueryObserverDummy();
        public void ValueWasQueried()
        {
            
        }
    }
    
    interface SizeCollector
    {
        void AddSize(int size);
        void AddVariableSize();
    }
}