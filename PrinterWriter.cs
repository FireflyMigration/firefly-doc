using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Threading;
using System.Windows.Forms;
using ENV.IO.Advanced.Internal;
using Firefly.Box;


using Firefly.Box.Printing.Advanced;
using WizardOfOz.Witch;
using WizardOfOz.Witch.Engine.Streams;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;
using DialogResult = System.Windows.Forms.DialogResult;

namespace Firefly.Box.Printing
{
    public delegate void EndPageDelegate(bool lastPage);
    /// <summary>
    /// Used to write reports to a graphical windows printer. 
    /// </summary>
    /// <seealso cref="ReportSection"/> <seealso cref="ReportLayout"/>
    public class PrinterWriter : FormPrinter, IDisposable
    {
        Lazy<PrintDocumentSource> _source;

        public event Action StartPage,BeforeStartPage;
        public event EndPageDelegate EndPage;
        
        public virtual string FileName
        {
            get { return _fileName; }
            set { _fileName = value; }
        }

        string _fileName = null;

        bool _cancelPrinting = false;
        [Doc.PropertyDocumentation("if the printing job is canceled")]
        public bool CancelPrinting
        {
            get { return _cancelPrinting; }
            set { _cancelPrinting = value; }
        }
        
        public PrinterWriter()
        {
            AutoNewPage = true;
            _source = new Lazy<PrintDocumentSource>(
                               delegate()
                               {
                                   return new PrintDocumentSource(_cancelPrinting,
                                       _pageHeader, _pageFooter, CreatePrintJob, this, () =>
                                                                                       {
                                                                                           if (BeforeStartPage != null)
                                                                                               BeforeStartPage();
                                                                                       }, () =>
                                                                                         {
                                                                                             if (StartPage != null)
                                                                                                 StartPage();
                                                                                         },()=>AutoNewPage,lastPage=>
                                                                                                               {
                                                                                                                   if (EndPage != null)
                                                                                                                       EndPage
                                                                                                                           (lastPage);
                                                                                                               });
                               });
        }

        

        public bool NewPageOnNextWrite
        {
            get {
                return _source.Instance.NewPageOnNextWrite;
            }
            set
            {
                _source.Instance.NewPageOnNextWrite=value;
                if (value)
                    _gpm.NewPage();
            }
        }

        string _name = null;
        public virtual string Name
        {
            get { return _name ?? (_name = (System.Reflection.Assembly.GetEntryAssembly() ?? System.Reflection.Assembly.GetExecutingAssembly()).GetName().Name); }
            set { _name = value; }
        }
        protected virtual IPrintJob CreatePrintJob()
        {
            return PrintDocumentPrintJob.Create(this, new List<Action<PrintDocumentPrintJob.AddSaveAs>>(), new List<Action<PrintDocumentPrintJob.AddSaveAs>>(), RightToLeft.No,new PreviewTerms(),GetPaperSize());
        }

        ReportSection _pageHeader;
        internal class PageHeaderAndFooter : Doc.PropertyDocumentationAttribute
        {
            protected override void SendPropertyDescriptionTo(Firefly.Box.Doc.DocumentItem item, System.Reflection.PropertyInfo p, WriteSummaryForProperty to)
            {
                to(
                    string.Format("the <returnType/> to be used as this <This/>'s {0}",
                                  ExtractReadableStringFromMethodName(p.Name)));
            }
        }
        [PageHeaderAndFooter]
        public Firefly.Box.Printing.ReportSection PageHeader
        {
            set
            {
                _pageHeader = value;
            }
            get
            {
                return _pageHeader;
            }
        }




        ReportSection _pageFooter;
        [PageHeaderAndFooter]
        public Firefly.Box.Printing.ReportSection PageFooter
        {
            set
            {
                _pageFooter = value;
            }
            get
            {
                return _pageFooter;
            }
        }

        public virtual void Dispose()
        {
            _source.Dispose();
        }

        StringMeasurer FormPrinter.GetStringMeasurer()
        {
            return _source.Instance.GetStringMeasurer();
        }

        void FormPrinter.Print(PrinterWriterPrintCommand command)
        {
            _source.Instance.Print(new printerWriterPrintCommandBridgeToGraphicsCommand(command));
            _gpm.AnotherFormWasPrinted();
        }

        class printerWriterPrintCommandBridgeToGraphicsCommand : WizardOfOz.Witch.Printing.IPrinterWriterPrintCommand
        {
            PrinterWriterPrintCommand _command;

            public printerWriterPrintCommandBridgeToGraphicsCommand(PrinterWriterPrintCommand command)
            {
                _command = command;
            }
            public void Print(IPrinterWriter g)
            {
                _command.PrintTo(g);
            }

            public double Height
            {
                get { return _command.Height; }
            }
        }

        double FormPrinter.HeightUntilEndOfPage
        {
            get { return _source.Instance.HeightUntilEndOfPage; }
        }
        /// <summary>
        /// Returns the height in pixels until the end of the current page
        /// </summary>
        public double HeightUntilEndOfPage
        {
            get { return _source.Instance.HeightUntilEndOfPage; }
        }
        [Obsolete("Had a spelling mistake and was replaced with HeightUntilEndOfPage")]
        public double HeightUntillEndOfPage
        {
            get { return _source.Instance.HeightUntilEndOfPage; }
        }
        /// <summary>
        /// Return the height in pixels from the start of the current page
        /// </summary>
        public double HeightFromStartOfPage
        {
            get
            {
                double result = 0;
                _source.DoIfInstanciated(x => result = x.HeightFromStartOfPage);

                return result;

            }
        }

        public bool AutoNewPage { get; set; }


        string _printerName;
        public  virtual string PrinterName
        {
            set { _printerName = value; }
            get { return _printerName; }
        }

        PaperKind _paperKind = 0;
        public PaperKind PaperKind
        {
            set { _paperKind = value; }
            get { return _paperKind; }
        }

        protected Size GetPaperSize()
        {
            Size result = new Size(794, 1123);
            try
            {
                switch (PaperKind)
                {
                    case PaperKind.Custom:
                    case PaperKind.A4:
                        result = new Size(793, 1122);
                        break;
                    case PaperKind.A3:
                        result = new Size(1122, 1587);
                        break;
                    case PaperKind.Number9Envelope:
                        result = new Size(372, 852);
                        break;
                    case PaperKind.Legal:
                        result = new Size(816, 1344);
                        break;
                    case PaperKind.Letter:
                        result = new Size(816, 1056);
                        break;
                    default:
                        var pps = new PrinterSettings();
                        foreach (PaperSize ps in pps.PaperSizes)
                        {
                            if (ps.Kind == PaperKind && ps.Width > 0 && ps.Height > 0)
                            {
                                result = new Size(ps.Width * 96 / 100, ps.Height * 96 / 100);
                                break;
                            }
                        }
                        break;
                }
            }
            catch
            {
            }
            if (Landscape)
                return new Size(result.Height, result.Width);
            return result;
        }

        int _copies = 1;


        public int Copies
        {
            set { _copies = Math.Max(1, value); }
            get { return _copies; }
        }

        bool _printDialog = false;
        [Doc.PropertyDocumentation("if a {0} will appear, and will allow the user to choose what printer to write to.",
            typeof(System.Windows.Forms.PrintPreviewDialog))]
        public virtual bool PrintDialog
        {
            set { _printDialog = value; }
            get { return _printDialog; }
        }

        bool _printPreview = false;
        [Doc.PropertyDocumentation("if the print result will be displayed in a {0}", typeof(System.Windows.Forms.PrintPreviewDialog))]
        public virtual bool PrintPreview
        {
            set { _printPreview = value; }
            get { return _printPreview; }
        }

        bool _landscape = false;
        [Doc.PropertyDocumentation("whether the pages are printed in landscape or portrait orientation.")]
        public bool Landscape
        {
            set { _landscape = value; }
            get { return _landscape; }
        }

        public void NewPage()
        {
            _source.Instance.NewPage();
            _gpm.NewPage();
        }

     

        GridPrintManager _gpm = new GridPrintManager();
        
        void FormPrinter.PrintGridRow(object gridRowContext, PrintGridRowAndReturnStateToStore printTheRowAndReturnStateToStore)
        {
            _gpm.PrintGridRow(gridRowContext, printTheRowAndReturnStateToStore);
            
        }

        void FormPrinter.EndCurrentPageWithoutStartingANewOne()
        {
            _source.Instance.EndCurrentPageWithoutStartingANewOne();
        }

        public void EndCurrentPage()
        {
            _source.Instance.EndCurrentPageWithoutStartingANewOne();
            NewPageOnNextWrite = true;
        }
        public bool PageEnded { get { return _source.Instance.PageEnded; } }

        public int Page
        {
            get { return System.Math.Max(1, _source.Instance.PageCount); }
        }
        public void Open()
        {
            _source.Instance.Open();
        }
        /// <summary>
        /// Gets the total height in pixel of the current page
        /// </summary>
        public int PageHeight
        {
            get { return _source.Instance.PageHeight; }
        }
        static PrinterSettings _defaultPrinterSettings = null;
        static PageSettings _defaultPageSettings = null;
        [Doc.PropertyDocumentation("The default printer settings")]
        public static PrinterSettings DefaultPrinterSettings
        {
            get { return _defaultPrinterSettings; }
            set { _defaultPrinterSettings = value; }
        }
        [Doc.PropertyDocumentation("The default page settings")]
        public static PageSettings DefaultPageSettings
        {
            get { return _defaultPageSettings; }
            set { _defaultPageSettings = value; }
        }

        public static string DefaultPrinterName { get; set; }

        public void ShowPrintDialog(PrintDocument document)
        {
            if (!PrintDialog) return;
            if (ShowPrintDialogCore(document) != DialogResult.OK)
                CancelPrinting = true;
        }

        protected virtual DialogResult ShowPrintDialogCore(PrintDocument document)
        {
            Firefly.Box.UI.Form.CompleteUIChanges();
            var result = DialogResult.None;
            Context.Current.InvokeUICommand(
                () =>
                {
                    using (var pDialog = new PrintDialog { Document = document, UseEXDialog = !PrintDocumentPrintJob.UseLegacyPrintDialog })
                        result = pDialog.ShowDialog();
                });
            return result;
        }

        public void AboutToPrint(double sectionHeight, Action newPageStartedDueToLackOfSpace)
        {
            _source.Instance.AboutToPrint(sectionHeight, newPageStartedDueToLackOfSpace,AutoNewPage);
            
        }
    }

    class GridPrintManager
    {
        object _previousGridRowContext = null;
        object _previousGridState;
        public void PrintGridRow(object gridRowContext, PrintGridRowAndReturnStateToStore printTheRowAndReturnStateToStore)
        {
            _previousGridState =  printTheRowAndReturnStateToStore((gridRowContext == null || _previousGridRowContext != gridRowContext)?null:_previousGridState);
            _previousGridRowContext = gridRowContext;
        }

        public void AnotherFormWasPrinted()
        {
            _previousGridRowContext = null;
        }

        public void NewPage()
        {
            _previousGridRowContext = null;
        }
    }
    class PageManagerForTesting : PageManager
    {
        public PageManagerForTesting():base(()=>true)
        {
        }
    }
}