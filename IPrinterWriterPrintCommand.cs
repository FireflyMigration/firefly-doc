using System;
//using System.Collections.Generic;
using System.Text;

namespace WizardOfOz.Witch.Printing
{
    interface IPrinterWriterPrintCommand:PrintCommand
    {
        void Print(IPrinterWriter g);
    }
}
