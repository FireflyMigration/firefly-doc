using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using Firefly.Box;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI;

namespace WizardOfOz.Witch.Printing
{
    class AdvancedPrinterClass : AdvancedPrinter
    {
        int _mostBottom = 0;
        int _mostTop = 0;
        bool _anyControl = false;
        StringMeasurer _p;
        double _heightUntilEndOfPage;
        PrintableControlsCollection _controlsForNextPage = new PrintableControlsCollection();
        public IEnumerable<PrintableControl> NextPageControls { get { return _controlsForNextPage; } }
        bool _supportsResize;
        bool _splitOnPageBreak;
        int _baseOfset;

        AddItemToPrintCommandAndReturnItemInPrintCommand _addItemToPrintCommand;

        public AdvancedPrinterClass(StringMeasurer p, double heightUntilEndOfPage, bool supportsResize, bool splitOnPageBreak, Func<Rectangle, PrintableItemDelegate, ItemInPrintCommand> addItemToPrintCommand)
            : this(p, heightUntilEndOfPage, supportsResize, splitOnPageBreak, 0, (area, item, container) => addItemToPrintCommand(area, item)){}

        public AdvancedPrinterClass(StringMeasurer p, double heightUntilEndOfPage, bool supportsResize, bool splitOnPageBreak, AddItemToPrintCommandAndReturnItemInPrintCommand addItemToPrintCommand)
            : this(p, heightUntilEndOfPage, supportsResize, splitOnPageBreak, 0, addItemToPrintCommand)
        {
        }
        public AdvancedPrinterClass(StringMeasurer p, double heightUntilEndOfPage, bool supportsResize, bool splitOnPageBreak, int ofset, AddItemToPrintCommandAndReturnItemInPrintCommand addItemToPrintCommand)
        {
            _p = p;
            _heightUntilEndOfPage = heightUntilEndOfPage + ofset;
            _supportsResize = supportsResize;
            _splitOnPageBreak = splitOnPageBreak;
            _baseOfset = ofset;
            _addItemToPrintCommand = addItemToPrintCommand;
        }

        List<myItem> _printedItems = new List<myItem>();

        class myItem
        {
            public ItemInPrintCommand ItemInPrintCommand;
            public int OriginalTop;

            public myItem(ItemInPrintCommand itemInPrintCommand, int originalTop)
            {
                ItemInPrintCommand = itemInPrintCommand;
                OriginalTop = originalTop;
            }
        }

        ItemInPrintCommand AddNewPrintedItem(Rectangle area, PrintableItemDelegate item, bool resizeToFitContainer, int originalTop)
        {
            var x = _addItemToPrintCommand(area, item, resizeToFitContainer);
            _printedItems.Add(new myItem(x, originalTop));
            return x;
        }

        public bool SupportsResize
        {
            get
            {
                return _supportsResize;
            }
        }

        public int HeightOfSet
        {
            get
            {
                return GetOfsetFor(int.MaxValue);
            }
        }

        List<OffSets> _ofsets = new List<OffSets>();
        class OffSets
        {
            int _bottom = 0;
            int _ofset = 0;
            public OffSets(int bottom, int ofset)
            {
                _bottom = bottom;
                _ofset = ofset;
            }

            public int Ofset
            {
                get { return _ofset; }
            }

            public int Bottom
            {
                get { return _bottom; }
            }
        }

        void AddOffset(OffSets ofset)
        {
            _ofsets.Add(ofset);
            foreach (var printedItem in _printedItems)
            {
                if (printedItem.OriginalTop < ofset.Bottom) continue;
                var o = GetOfsetFor(printedItem.OriginalTop);
                if (o > printedItem.ItemInPrintCommand.Area.Y - printedItem.OriginalTop)
                    printedItem.ItemInPrintCommand.OffsetTop(o - printedItem.ItemInPrintCommand.Area.Y + printedItem.OriginalTop);
            }
        }

        public int GetOfsetFor(int top)
        {
            int ofset = _baseOfset;
            bool first = true;
            foreach (OffSets o in _ofsets)
            {
                if (top >= o.Bottom)
                {
                    if (o.Ofset > ofset || first)
                        ofset = o.Ofset;
                    first = false;
                }
            }
            return ofset;
        }
        Rectangle OfsetArea(Rectangle area)
        {

            area.Offset(0, GetOfsetFor(area.Top));
            if (_mostBottom < area.Bottom)
                _mostBottom = area.Bottom;
            if (_mostTop > area.Top || !_anyControl)
                _mostTop = area.Top;
            _anyControl = true;
            return area;
        }
        class myPrinter : Printer
        {
            StringMeasurer _printer;
            AddItemToPrintCommandAndReturnItemInPrintCommand _addItem;

            public myPrinter(StringMeasurer printer, AddItemToPrintCommandAndReturnItemInPrintCommand addItem)
            {
                _printer = printer;
                _addItem = addItem;
            }

            public ItemInPrintCommand Add(Rectangle area, PrintableItem item)
            {
                return _addItem(area, delegate(IPrinterWriter w, Rectangle area2)
                                         {
                                             item.PrintTo(w, area2);
                                         }, false);
            }

            public StringMeasurer GetStringMeasurer()
            {
                return _printer;
            }
        }
        public void Add(Rectangle area, int heightAddedToOriginalArea, SplittablePrintableItem item)
        {
            var ofsettedArea = OfsetArea(area);
            AddOffset(new OffSets(area.Bottom - heightAddedToOriginalArea, ofsettedArea.Top - area.Top + heightAddedToOriginalArea));
            if (ofsettedArea.Bottom > _heightUntilEndOfPage && _splitOnPageBreak)
            {
                item.SplitBetween(new myPrinter(_p, (rectangle, printableItemDelegate, resizeToFitInContainer) => AddNewPrintedItem(rectangle, printableItemDelegate, resizeToFitInContainer, area.Top)), 
                    _controlsForNextPage, ofsettedArea,(int)Math.Round( _heightUntilEndOfPage));
            }
            else
                AddNewPrintedItem(ofsettedArea, delegate(IPrinterWriter w, Rectangle a)
                                                       {
                                                           item.PrintTo(w, a);
                                                       }, false, area.Top);
        }

        public StringMeasurer GetStringMeasurer()
        {
            return _p;
        }

        public ItemInPrintCommand Add(Rectangle area, PrintableItemDelegate item)
        {
            return Add(area, item, false);
        }

        public ItemInPrintCommand Add(Rectangle area, PrintableItemDelegate item, bool resizeToFitInContainer)
        {
            var offsettedArea = OfsetArea(area);
            if (offsettedArea.Bottom > _heightUntilEndOfPage && _splitOnPageBreak)
            {
                int itemTopOnNewPage = offsettedArea.Top - (int)Math.Round( _heightUntilEndOfPage);
                if (itemTopOnNewPage < 0)
                {
                    AddOffset(new OffSets(offsettedArea.Top, -itemTopOnNewPage));
                    itemTopOnNewPage = 0;
                }
                _controlsForNextPage.Add(new printableItemBridgeToPrintableControl(
                    new Rectangle(offsettedArea.Left, itemTopOnNewPage, offsettedArea.Width, offsettedArea.Height)
                    , item));
                return null;
            }
            return AddNewPrintedItem(offsettedArea, delegate(IPrinterWriter w, Rectangle area2)
            {
                item(w, area2);
            }, resizeToFitInContainer, area.Top);
        }
        class printableItemBridgeToPrintableControl : PrintableControl
        {
            Rectangle _area;
            PrintableItemDelegate _item;

            public bool CanBeExpandedDuringPrinting
            {
                get
                {
                    return false;
                }
            }

            public printableItemBridgeToPrintableControl(Rectangle area, PrintableItemDelegate item)
            {
                _area = area;
                _item = item;
            }
            public void AddItemTo(AdvancedPrinter p)
            {
                p.Add(_area, _item);
            }

            public void AddItemTo(AdvancedPrinter p, GridRowPainting gridRowPainting, Action<Rectangle, GridHotSpot> sendGridHotSpot)
            {
                AddItemTo(p);
            }

            public void ForceRecalculationAndUpdateYourState(Suspended suspendManager, bool refreshData)
            {
            }

            public void BeginGridPaintingState()
            {
            }

            public void EndGridPaintingState()
            {
            }

            public int GetPreferedColumnWidth(AdvancedPrinter p)
            {
                return 0;
            }

            public void YouAreBeingPrinted()
            {

            }

            public void ResizeToFitInContainerWhilePrinting(int containerWidth, Action print)
            {
                print();
            }

            public ControlBase GetControlBase()
            {
                return null;
            }

            public bool BoundsIntersectWith(Rectangle bounds)
            {
                return _area.IntersectsWith(bounds);
            }
        }

    }
    class OfsettedAdvancedPrinter : AdvancedPrinter
    {
        AdvancedPrinter _printer;
        int _horizontalOfset;
        int _verticalOfset;

        public OfsettedAdvancedPrinter(AdvancedPrinter printer, int horizontalOfset, int verticalOfset)
        {
            _printer = printer;
            _horizontalOfset = horizontalOfset;
            _verticalOfset = verticalOfset;
        }

        public void Add(Rectangle area, int heightAddedToOriginalArea, SplittablePrintableItem item)
        {
            _printer.Add(OfsetArea(area), heightAddedToOriginalArea, item);
        }
        Rectangle OfsetArea(Rectangle area)
        {
            return new Rectangle(area.X + _horizontalOfset, area.Y + _verticalOfset, area.Width, area.Height);
        }

        public ItemInPrintCommand Add(Rectangle area, PrintableItemDelegate item)
        {
            return _printer.Add(OfsetArea(area), item);
        }

        public ItemInPrintCommand Add(Rectangle area, PrintableItemDelegate item, bool resizeToFitInContainer)
        {
            return _printer.Add(OfsetArea(area), item, resizeToFitInContainer);
        }

        public StringMeasurer GetStringMeasurer()
        {
            return _printer.GetStringMeasurer();
        }
        public bool SupportsResize
        {
            get { return _printer.SupportsResize; }
        }
    }
}
