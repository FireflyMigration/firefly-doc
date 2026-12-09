using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using WizardOfOz.Witch.Printing;

namespace WizardOfOz.Witch.UI
{
    class RightToLeftAdvancedPrinter: RightToLeftAdapter, AdvancedPrinter
    {
        AdvancedPrinter _rootPrinter;

        public RightToLeftAdvancedPrinter(AdvancedPrinter rootPrinter, Rectangle border):base(border)
        {
            _rootPrinter = rootPrinter;
        }

        public void Add(Rectangle area, int heightAddedToOriginalArea, SplittablePrintableItem item)
        {
            _rootPrinter.Add(Translate(area), heightAddedToOriginalArea, item);
        }

        public ItemInPrintCommand Add(Rectangle area, PrintableItemDelegate item)
        {
            return Add(area, item, false);
        }

        public ItemInPrintCommand Add(Rectangle area, PrintableItemDelegate item, bool resizeToFitInContainer)
        {
            return _rootPrinter.Add(Translate(area), (writer, rectangle) => item(new RightToLeftPrinterWriter(rectangle, writer), rectangle), resizeToFitInContainer);
        }

        public StringMeasurer GetStringMeasurer()
        {
            return _rootPrinter.GetStringMeasurer();
        }

        public bool SupportsResize
        {
            get { return _rootPrinter.SupportsResize; }
        }
    }
}
