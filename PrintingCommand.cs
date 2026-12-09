using System;
//using System.Collections.Generic;
using System.Text;

namespace WizardOfOz.Witch.Printing
{
    interface PrintingCommand<printCommandType>
        where printCommandType:PrintCommand
    {
        int HeightRequiredForPrinting { get;}
        void Print(APrinter<printCommandType> printer);
    }
}
