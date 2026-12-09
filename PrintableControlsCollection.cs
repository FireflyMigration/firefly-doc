using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace WizardOfOz.Witch.Printing
{
    class PrintableControlsCollection : IEnumerable<PrintableControl>
    {
        List<PrintableControl> _items = new List<PrintableControl>();

        public PrintableControlsCollection(PrintableControlsCollection source)
        {
            _items = new List<PrintableControl>(source._items);
        }
        public PrintableControlsCollection() 
        {
        }
        public void Add(PrintableControl edit)
        {
            _items.Add(edit);
        }
        bool _sorted = false;
        public IEnumerator GetEnumerator()
        {
            return ((IEnumerable<PrintableControl>)this).GetEnumerator();
        }

        IEnumerator<PrintableControl> IEnumerable<PrintableControl>.GetEnumerator()
        {
            /*if (!_sorted)
            {
                _items.Sort(delegate(PrintableControl x, PrintableControl y)
                                {
                                    int compareTop = x.GetTop().CompareTo(y.GetTop());
                                    if (compareTop != 0) return compareTop;
                                    return x.GetLeft().CompareTo(y.GetLeft());
                                });
                _sorted = true;
            }*/
            return _items.GetEnumerator();
        }
    }
}
