using System;
using Firefly.Box.UI;

namespace WizardOfOz.Witch.Engine
{
    interface GridRows 
    {
        void IterateRows(RunForEachRow runForEachRow);
        int ParkedRowIndex { get; }
        int GetLastRowIndex();
    }

    delegate void RunForEachRow(bool markedRow);
}
