using System;
//using System.Collections.Generic;
using System.Text;

namespace WizardOfOz.Witch.Printing
{
    /*
    class PrinterBridgeToPrintDocument
    {
        PageManager<GraphicsPrintCommand> _printer;
        System.Drawing.Printing.PrintDocument _pdc;
        public PrinterBridgeToPrintDocument(System.Drawing.Printing.PrintDocument pdc, PageManager<GraphicsPrintCommand> printer, StoresAllPagesPagePrinterStrategy storePages)
        {
            _printer = printer;
            _pdc = pdc;

            PrintDocumnetPrinter printClass = new PrintDocumnetPrinter(_printer, storePages);
            _pdc.CreatePage += new System.Drawing.Printing.PrintPageEventHandler(printClass.p_PrintPage);
            _pdc.BeginPrint += new System.Drawing.Printing.PrintEventHandler(printClass._pdc_BeginPrint);
        }


        #region PrintDocumnetPrinter
        class PrintDocumnetPrinter
        {
            PageManager<GraphicsPrintCommand> _parent;
            System.Collections.IEnumerator _pages;
            StoresAllPagesPagePrinterStrategy _storePages;
            int i = 0;

            public PrintDocumnetPrinter(PageManager<GraphicsPrintCommand> parent, StoresAllPagesPagePrinterStrategy storePages)
            {
                _parent = parent;
                _storePages = storePages;
            }

            public void _pdc_BeginPrint(object sender, System.Drawing.Printing.PrintEventArgs e)
            {
                _parent.Close();
                _pages = _storePages.GetPages();
                e.Cancel = !_pages.MoveNext();
            }
            public void p_PrintPage(object sender, System.Drawing.Printing.PrintPageEventArgs e)
            {
                i++;
                int y = 0; //e.MarginBounds.Top * 0.254f;
                foreach (GraphicsPrintCommand p in (_pages.Current as System.Collections.IEnumerable))
                {
                    p.Print(e.Graphics, 0, y, i, _parent.PageCount);
                    y += p.Height;
                }
                e.HasMorePages = _pages.MoveNext();
            }
        }
        #endregion
    }
     */ 
}
