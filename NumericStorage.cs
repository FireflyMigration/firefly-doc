using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.DataAccess;

namespace WizardOfOz.Witch.Types
{
    interface NumericStorage
    {
        void SaveValueTo(Number value, IValueSaver saver);
        Number LoadValueFrom(IValueLoader loader);
    }

    class UnFormattedNumericStorage : NumericStorage
    {
        public void SaveValueTo(Number value, IValueSaver saver)
        {
            if (ReferenceEquals(value, null))
                saver.SaveNull();
            else
                value.SaveTo(saver);


        }

        public Number LoadValueFrom(IValueLoader loader)
        {
            return loader.GetNumber();
        }
    }
}
