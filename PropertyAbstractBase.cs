using System;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Types;


namespace WizardOfOz.Witch.Types
{
    interface DisplayTextProvider<BaseType>
    {
        void ParseDataAndSendItTo(string inputData, BaseType defaultValue, Action<BaseType> valueHandler, bool performRangeValidations, Action whatToDoIfFails);
        void DisplayOn(DataDisplayer display, BaseType val, bool useEmptyValue);
        void SendAllRangeItemsTo(Action<string> collector, Action invalidRange);
        FormatInfo GetFormatInfo();
        Text ToText(BaseType value);
    }



    interface DataDisplayer
    {
        void SetRight2Left(bool value);
        void SetDataText(string data, bool autoSkip);
        void SetNumberText(string data, bool autoSkip, bool emptyValue);
        void SetMaskProvider(MaskProvider provider);
        void SetImeMode(ImeMode imeMode);
    }
    
    interface DisplayTo
    {
        void DisplayOn(DataDisplayer display, string usingThisFormat);
    }
    class DummyDisplayTo : DisplayTo
    {
        public static DisplayTo Instance = new DummyDisplayTo();
        public void DisplayOn(DataDisplayer display, string usingThisFormat)
        {

        }
    }
    class EmptyTextDisplayTo:DisplayTo
    {
        public static DisplayTo Instance = new EmptyTextDisplayTo();
        public void DisplayOn(DataDisplayer display, string usingThisFormat)
        {
            display.SetDataText("", false);

        }
    }


    interface MaskProvider
    {
        void ProvideMaskTo(MaskCollector collector);
    }

    interface MaskCollector
    {
        void AddDigit(int length);
        void AddChar(int length);
        void AddConstant(string _constant);
        void AddUpperCase(int length);
        void AddLowerCase(int length);
        void AddRestricted(Predicate<char> rull,int length);
        void MarkAsNumeric();
        void ChangingTheString();
    }

    delegate void AddRangeValue(object key, string displayString);

    interface DataTypeVisitor
    {
        void Integer();
        void Decimal();
        void Float();
        void String();
    }
}
