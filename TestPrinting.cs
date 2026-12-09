using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using Firefly.Box.Testing;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.UI;

namespace WizardOfOz.Witch.Engine.Streams
{
    /*
    [TestFixture]
    class TestPrinting
    {
        myGraphicsSource source;
        IPrinterWriter io;
        class myGraphicsSource : GraphicsIOSourceBridgeToPagePrinterClass, GraphicsIOSource
        {
            List<object> _pages;
            public void CloseAllYourResources()
            {
                _pages = new List<object>();
                System.Collections.IEnumerator p = _printer.GetPages();
                while (p.MoveNext())
                {
                    _pages.Add(p.Current);
                }
            }

            public void SetPageUnit(UnitOfMeasurement unit)
            {
                _printer.SetPageHeight(30);
            }
            public int MeasureStringAndReturnNumberOfCharsThatFit(string text, Font font, float width, float maximumHeight, StringFormat format, UnitOfMeasurement unit)
            {
                return (int)maximumHeight;
            }

            public Size MeasureString(string text, Font font, float width, StringFormat format, UnitOfMeasurement unitOfMeasurement)
            {
                return new Size(width, text.Length);
            }

            public void AssertPages(int totalNumberOfPages)
            {
                Init();
                Assert.Equal(totalNumberOfPages, _pages.Count, "Num of pages");
            }

            public void AssertPageHeight(int pageNumber, double numberOfPrintCommands, double totalPageHeight)
            {
                Init();
                float _totalHeight = 0;
                int i = 0;
                foreach (PrintCommand c in (System.Collections.IEnumerable)_pages[pageNumber - 1])
                {
                    i++;
                    _totalHeight += c.Height;
                }
                Assert.Equal(numberOfPrintCommands, i, "Number of print commands");
                Assert.Equal(totalPageHeight, _totalHeight, "Total height");
            }

            public void AssertPrintCommand(int pageNumber, int formNumber, PrinterForm pf)
            {
                Init();
            }
            GraphicsIO _io;
            public void SetIO(GraphicsIO io)
            {
                _io = io;
            }
            void Init()
            {
                if (_pages == null)
                    _io.CloseAllYourResources();
            }

            public void AssertHeightsInPage(int pageNumber, params double[] commandsHeights)
            {
                Init();
                System.Collections.ArrayList commands = (System.Collections.ArrayList)_pages[pageNumber - 1];
                int i = 0;
                foreach (double h in commandsHeights)
                {
                    Assert.Equal(h, ((PrintCommand)commands[i++]).Height, string.Format("command {0} in page {1}", i, pageNumber));
                }
                Assert.Equal(commandsHeights.Length, commands.Count, "num of commands in page " + pageNumber.ToString());
            }
        }
        [SetUp]
        public void setup()
        {
            source = new myGraphicsSource();
            io = new GraphicsIO(source);
            source.SetIO(io);
        }
        [Test]
        public void Test1()
        {
            PrinterForm pf = new PrinterForm();
            pf.Height = 10;
            pf.WriteTo(io);
            pf.WriteTo(io);
            source.AssertPages(1);
            source.AssertPageHeight(1, 2, 20);
            source.AssertPrintCommand(1, 1, pf);
        }
        [Test]
        public void TestPageHeader()
        {
            PrinterForm pageHeader = new PrinterForm();
            PrinterForm pf = new PrinterForm();
            pageHeader.Height = 1.5;
            pf.Height = 20;
            io.PageHeader = pageHeader;
            pf.WriteTo(io);
            pf.WriteTo(io);
            source.AssertPages(2);
            source.AssertPageHeight(1, 2, 21.5);
            source.AssertPageHeight(2, 2, 21.5);
            source.AssertPrintCommand(1, 1, pageHeader);
            source.AssertPrintCommand(1, 2, pf);
            source.AssertPrintCommand(2, 1, pageHeader);
            source.AssertPrintCommand(2, 2, pf);
        }
        [Test]
        public void TestNewPageHeaders()
        {
            PrinterForm pageHeader = new PrinterForm();
            PrinterForm newPageHeader = new PrinterForm();
            PrinterForm secondNewPageHeader = new PrinterForm();
            PrinterForm pf = new PrinterForm();

             io.NewPageStartedDueToLackOfSpace += delegate(PrintableForm form, GraphicsIO i)
                                {
                                    newPageHeader.WriteTo(i);
                                    secondNewPageHeader.WriteTo(i);
                                    return false;
                                };
            pageHeader.Height = 1;
            io.PageHeader = pageHeader;
            newPageHeader.Height = 1.5;
            secondNewPageHeader.Height = 2.3;
            pf.Height = 10;
            pf.WriteTo(io);
            pf.WriteTo(io);
            pf.WriteTo(io);
            source.AssertPages(2);
            source.AssertHeightsInPage(1, 1, 10, 10);
            source.AssertHeightsInPage(2, 1, 1.5, 2.3, 10);
        }
        [Test]
        public void TestGridWithOneRow()
        {
            PrinterForm gridForm = new PrinterForm();
            PrintableGrid grid = new PrintableGrid();
            grid.RowHeight = 0.5;
            grid.HeaderHeight = 0.5;
            grid.Height = 1;
            gridForm.Height = 1.5;
            gridForm.AddGrid(grid);
            gridForm.WriteTo(io);
            source.AssertHeightsInPage(1, 1.5);
        }
        [Test]
        public void TestGridWithFewRow()
        {
            PrinterForm gridForm = new PrinterForm();
            PrintableGrid grid = new PrintableGrid();
            grid.RowHeight = 0.5;
            grid.TitleHeight = 0.5;
            grid.Height = 1;
            gridForm.Height = 1.5;
            gridForm.AddGrid(grid);
            for (int i = 0; i < 20; i++)
                gridForm.WriteTo(io);
            source.AssertHeightsInPage(1, 11);
        }
        [Test]
        public void TestGridWithFewPages()
        {
            PrinterForm gridForm = new PrinterForm();
            PrintableGrid grid = new PrintableGrid();
            grid.RowHeight = 0.5;
            grid.TitleHeight = 0.5;
            grid.Height = 1;
            gridForm.Height = 1.5;
            gridForm.AddGrid(grid);
            for (int i = 0; i < 200; i++)
                gridForm.WriteTo(io);
            source.AssertHeightsInPage(1, 30);
            source.AssertHeightsInPage(2, 30);
            source.AssertHeightsInPage(3, 30);
            source.AssertHeightsInPage(4, 14);
        }
        [Test]
        public void TestGridWithFewPagesAndPageFooter()
        {
            PrinterForm gridForm = new PrinterForm();
            PrintableGrid grid = new PrintableGrid();
            grid.RowHeight = 0.5;
            grid.TitleHeight = 0.5;
            grid.Height = 1;
            gridForm.Height = 1.5;
            gridForm.AddGrid(grid);
            PrinterForm pageFooter = new PrinterForm();
            pageFooter.Height = 2;
            io.PageFooter = pageFooter;
            for (int i = 0; i < 200; i++)
                gridForm.WriteTo(io);
            source.AssertHeightsInPage(1, 28, 2);
            source.AssertHeightsInPage(2, 28, 2);
            source.AssertHeightsInPage(3, 28, 2);
            source.AssertHeightsInPage(4, 20, 8, 2);
        }
        [Test]
        public void TestGridWithFewPagesAndPageFooterAndHeader()
        {
            PrinterForm gridForm = new PrinterForm();
            PrintableGrid grid = new PrintableGrid();
            grid.RowHeight = 0.5;
            grid.TitleHeight = 0.5;
            grid.Height = 1;
            gridForm.Height = 1.5;
            gridForm.AddGrid(grid);
            PrinterForm pageFooter = new PrinterForm();
            pageFooter.Height = 2;
            io.PageFooter = pageFooter;
            PrinterForm pageHeader = new PrinterForm();
            pageHeader.Height = 3;
            io.PageHeader = pageHeader;
            for (int i = 0; i < 200; i++)
                gridForm.WriteTo(io);
            source.AssertHeightsInPage(1, 3, 25, 2);
            source.AssertHeightsInPage(2, 3, 25, 2);
            source.AssertHeightsInPage(3, 3, 25, 2);
            source.AssertHeightsInPage(4, 3, 25, 2);
            source.AssertHeightsInPage(5, 3, 5, 20, 2);
        }
        [Test]
        public void TestGridWithFewPagesAndPageFooterAndHeaderAndNewPageHeaders()
        {
            PrinterForm gridForm = new PrinterForm();
            PrintableGrid grid = new PrintableGrid();
            grid.RowHeight = 0.5;
            grid.TitleHeight = 0.5;
            grid.Height = 1;
            gridForm.Height = 1.5;
            gridForm.AddGrid(grid);
            PrinterForm pageFooter = new PrinterForm();
            pageFooter.Height = 2;
            io.PageFooter = pageFooter;
            PrinterForm pageHeader = new PrinterForm();
            pageHeader.Height = 3;
            io.PageHeader = pageHeader;
            PrinterForm newPageHeader = new PrinterForm();
            newPageHeader.Height = 2.3;
            PrinterForm secondNewPageHeader = new PrinterForm();
            secondNewPageHeader.Height = 1.7;
            io.NewPageStartedDueToLackOfSpace += delegate(PrintableForm form, GraphicsIO i)
                                {
                                    newPageHeader.WriteTo(i);
                                    secondNewPageHeader.WriteTo(i);
                                    return false;
                                };
            for (int i = 0; i < 200; i++)
                gridForm.WriteTo(io);
            source.AssertHeightsInPage(1, 3, 25, 2);
            source.AssertHeightsInPage(2, 3, 2.3, 1.7, 21, 2);
            source.AssertHeightsInPage(3, 3, 2.3, 1.7, 21, 2);
            source.AssertHeightsInPage(4, 3, 2.3, 1.7, 21, 2);
            source.AssertHeightsInPage(5, 3, 2.3, 1.7, 17, 4, 2);
        }
        [Test]
        public void TestSplipAmongPages()
        {
            PrinterForm f = new PrinterForm();
            f.SplitForPageBreak = true;
            f.Height = 42;
            PrintableLabel l = new PrintableLabel();
            l.Height = 20;
            f.AddControl(l);

            PrintableLabel l2 = new PrintableLabel();
            l2.Height = 20;
            l2.Top = 21;
            f.AddControl(l2);

            f.WriteTo(io);
            source.AssertHeightsInPage(1, 30);
            source.AssertHeightsInPage(2, 21);
        }
        [Test]
        public void TestSplipAmongPages2()
        {
            PrinterForm f = new PrinterForm();
            f.SplitForPageBreak = true;
            f.Height = 72;
            PrintableLabel l = new PrintableLabel();
            l.Height = 20;
            f.AddControl(l);

            PrintableLabel l2 = new PrintableLabel();
            l2.Height = 20;
            l2.Top = 21;
            f.AddControl(l2);

            f.WriteTo(io);
            source.AssertPages(3);
            source.AssertHeightsInPage(1, 30);
            source.AssertHeightsInPage(2, 30);
            source.AssertHeightsInPage(3, 21);
            
        }
    }
     */ 
}
