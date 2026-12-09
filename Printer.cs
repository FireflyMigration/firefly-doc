using System;
//using System.Collections.Generic;
using System.Text;

namespace WizardOfOz.Witch.Printing
{
    interface APrinter<printCommandType>
        where printCommandType:PrintCommand
    {
        void Print(printCommandType command);
        void NewPage();

        int HeightUntilEndOfPage { get;}
    }
}
