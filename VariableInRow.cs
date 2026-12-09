using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.Types;

namespace WizardOfOz.Witch.DataAccess
{
    interface ColumnDataInRow:IValue
    {
        void SetColumnAcordingToYourValue(bool updateUI);
        void IfYouWereUpdatedAddColumnsTo(UpdateHelper helper);
        void SaveCurrentValuesAsOriginalValues();
        bool IsEqualTo(ColumnDataInRow value);
        void AddInfoTo(RowWasChangedHelper ex, ColumnDataInRow columnDataInRow);
        void AddEqualToColumn(ColumnBase column, InternalFilterCollector collector);
        int CompareValueTo(ColumnFilterValue to);
        bool ValueStartsWith(ColumnFilterValue to);
        bool IsSubstringLessOrEqualTo(Text value);
        
    }
    interface UpdateHelper
    {
        void AddChangedColumn(ColumnBase column);
        void AddValueToSetToOriginalAfterSave(ColumnDataInRow data);
    }
}
