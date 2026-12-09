using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Text;
using System.Windows.Forms;
using ENV.IO.Advanced.Internal;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Printing;
using Firefly.Box.Printing.Advanced;
using Firefly.Box.UI;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;


namespace WizardOfOz.Witch.Engine.Streams
{
    class PrintDocumentSource : IDisposable
    {
        bool _cancelPrinting;
        
        Func<IPrintJob> _createPrintJob;
        
        public PrintDocumentSource(bool cancelPrinting, ReportSection pageHeader, ReportSection pageFooter, Func<IPrintJob> createPrintJob, PrinterWriter printer,Action beforeNewPage, Action onNewPage,Func<bool> autoNewPage,EndPageDelegate endPage)
        {
            _createPrintJob = createPrintJob;
            
            _cancelPrinting = cancelPrinting;
            _pageManager = new PageManager(autoNewPage);
            _pageManager.NewPageEvent+=()=>
                                           {
                                               if (_printStarted)
                                                   EnqueuePage(false);
                                               else
                                                   _printStarted = true;

                                               _pageNumber++;
                                               if (beforeNewPage != null)
                                                   beforeNewPage();
                                               if (pageHeader != null)
                                                   pageHeader.WriteTo(printer);
                                               onNewPage();
                                           }
                ;
            if (pageFooter!=null)
            {
                pageFooter.SplitForPageBreak = false;
                _pageManager.PageEnds += (lastPage) =>
                                             {
                                                 if (_pageManager.HeightUntilEndOfPage > 0)
                                                     new ReportSection {Height =(int) _pageManager.HeightUntilEndOfPage, Width = 0}.
                                                         WriteTo(printer);
                                                 endPage(lastPage);
                                                 var x = printer.AutoNewPage;
                                                 printer.AutoNewPage = false;
                                                 try
                                                 {
                                                     pageFooter.WriteTo(printer);
                                                 }
                                                 finally
                                                 {
                                                     printer.AutoNewPage = x;
                                                 }
                                             };
                _pageManager.PageFooterHeight = pageFooter.Height;
            }
            if (pageHeader != null)
                _pageManager.PageHeaderHeight = pageHeader.Height;
        }
        
        void InitPrinter()
        {
            if (_inited) return;
            _inited = true;
            try
            {
                if (_crashInInitForTesting)
                    throw new Exception("Crashed as requested for testing");
                var job = _createPrintJob();
                
                _pageManager.SetPageHeight(job.PageHeight);
                _job = job;
            }
            catch {
                _job = new CanceledPrintJob(1056);
            }
        }
        internal static bool _crashInInitForTesting = false;
        IPrintJob _job;

        int _pageNumber = 0;

        List<IPrinterWriterPrintCommand> _currentPagePrintingCommands = new List<IPrinterWriterPrintCommand>();

        void EnqueuePage(bool endPrintJob)
        {
            _job.CreatePage(new myContent(_currentPagePrintingCommands), endPrintJob);
            _currentPagePrintingCommands = new List<IPrinterWriterPrintCommand>();
        }
        class myContent : IPageContent
        {
            System.Collections.Generic.List<IPrinterWriterPrintCommand> commands;

            public myContent(List<IPrinterWriterPrintCommand> commands)
            {
                this.commands = commands;
            }

            public void PrintContent(IPageDrawer drawer, IPrintingUnitConvertor converter)
            {
                double offset = 0;
                foreach (IPrinterWriterPrintCommand printCommand in commands)
                {

                    var writer = new PrinterWriterClass(drawer, offset, converter);
                    printCommand.Print(writer);

                    offset += printCommand.Height;
                }
            }
        }



        bool _printStarted = false;

        class IPrintJobBridgeToStringMeasurer : StringMeasurer
        {
            IPrintJob _printJob;

            public IPrintJobBridgeToStringMeasurer(IPrintJob printJob)
            {
                _printJob = printJob;
            }

            public Size MeasureString(string text, Font font, int width, StringDrawingProperties stringDrawingProperties)
            {
                return _printJob.MeasureString(text, font, width, stringDrawingProperties);
            }

            public int MeasureStringAndReturnNumberOfCharsThatFit(string text, Font font, int width, int height, StringDrawingProperties stringDrawingProperties)
            {
                return _printJob.MeasureStringAndReturnNumberOfCharsThatFit(text, font, width, height, stringDrawingProperties);
            }

            public Size MeasureRTFString(string rtf, Font font, int width, bool rightToLeft, HorizontalAlignment alignment, bool useVersion41)
            {
                return _printJob.MeasureRTFString(rtf, font, width, rightToLeft, useVersion41);
            }
        }

        protected PageManager _pageManager;

        public double HeightUntilEndOfPage
        {
            get { InitPrinter(); return _pageManager.HeightUntilEndOfPage; }
        }

        public int PageCount
        {
            get { return _pageManager.PageCount; }
        }

        public int PageHeight
        {
            get
            {
                InitPrinter();
                return _pageManager.PageHeight;
            }
        }

        public double HeightFromStartOfPage
        {
            get
            {
                if (!_inited)
                    return 0;
                InitPrinter(); return _pageManager.Height;
            }
        }

        public void Print(IPrinterWriterPrintCommand command)
        {
            InitPrinter();
            
            _pageManager.Print(()=>command.Height,()=> _currentPagePrintingCommands.Add(command));
        }

        public void NewPage()
        {
            InitPrinter();
            _pageManager.NewPage();
        }

        StringMeasurer _stringDrawer;

        public StringMeasurer GetStringMeasurer()
        {

            if (_stringDrawer != null)
                return _stringDrawer;

            InitPrinter();
            _stringDrawer = new IPrintJobBridgeToStringMeasurer(_job);

            return _stringDrawer;

        }

        bool _inited = false;
        public void Dispose()
        {
            _pageManager.Close();
            if (_inited && !_cancelPrinting&&_pageManager.AnythingWasEverPrinted())
                EnqueuePage(true);
        }

        public void EndCurrentPageWithoutStartingANewOne()
        {
            InitPrinter();
            _pageManager.EndCurrentPageWithoutStartingANewOne();
        }
        public bool PageEnded { get { return _pageManager.PageEnded; } }

        public bool NewPageOnNextWrite
        {
            set
            {
                _pageManager.NewPageOnNextWrite=value;
            }
            get {
                return _pageManager.NewPageOnNextWrite;
            }
        }

        
        internal void AboutToPrint(double sectionHeight, Action newPageStartedDueToLackOfSpace, bool autoNewPage)
        {

            _pageManager.AboutToPrint(sectionHeight, newPageStartedDueToLackOfSpace, autoNewPage);
            
        }

        internal void Open()
        {
            InitPrinter();
        }
    }
}
