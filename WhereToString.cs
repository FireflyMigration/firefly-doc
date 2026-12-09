using System;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Types;

namespace WizardOfOz.Witch.DataAccess
{


    interface IdentifierProvider
    {
        bool Contains(ColumnBase column);
    }
    class DummyIdentifierProvider : IdentifierProvider
    {
        Func<ColumnBase, bool> _contains;
        public DummyIdentifierProvider(Func<ColumnBase, bool> contains = null)
        {
            _contains = contains;
        }

        public bool Contains(ColumnBase column)
        {
            if (_contains == null)
                return false;
            return _contains(column);
        }

        public static IdentifierProvider Instance = new DummyIdentifierProvider();
    }



    interface ColumnFilterValue : WhereMeaningfullItem
    {
        int CompareToCurrentValueOfColumn();
        bool IsEqualToCurrentValueOfColumn(bool ignoreCase);
        bool CompareIfCurrentValueStartsWithYourValue(bool ignoreCase);
        int CompareTo(object value);
        int CompareTo(ColumnFilterValue value);
        bool DoesValuesStartsWithYou(string s);
        void FixYourValue();
        bool IsNull();
        void Visit(ColumnFilterValueVisitor visitor);
        void IfYouBelongTo(Entity referenceEntity, Action<ColumnBase, ColumnFilterValue> call);
    }
    interface ColumnFilterValueVisitor
    {
        void AestricText(Text value, bool endsWithAestric);
    }
    interface FilterItemSaver : IValueSaver
    {
        void Column(ColumnBase column);
    }
    interface FilterItem
    {
        void SaveTo(FilterItemSaver saver);
    }

    interface WhereMeaningfullItem
    {
        ColumnBase SendIdentifierTo(IdentifierProvider provider);
        void SaveYourValueToDb(IValueSaver handler);
    }




    interface DataConverterToString
    {
        string Convert(IFilterItem item);
    }
}
