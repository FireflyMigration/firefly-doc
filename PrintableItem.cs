
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using Firefly.Box;
using Firefly.Box.Printing.Advanced;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.Printing.Advanced
{
    
}

namespace WizardOfOz.Witch.Printing
{
    interface PrintableForm
    {
        void WriteTo(FormPrinter formPrinter);
    }

    interface Printer
    {
        ItemInPrintCommand Add(Rectangle area, PrintableItem item);
        StringMeasurer GetStringMeasurer();
    }

    interface FormPrinter
    {
        StringMeasurer GetStringMeasurer();
        void Print(PrinterWriterPrintCommand command);
        double HeightUntilEndOfPage { get;}
        double HeightFromStartOfPage { get; }
        bool AutoNewPage { get;  }
        void NewPage();
        void PrintGridRow(object gridRowContext, PrintGridRowAndReturnStateToStore printTheRowAndReturnStateToStore);
        void EndCurrentPageWithoutStartingANewOne();
        void AboutToPrint(double sectionHeight, Action newPageStartedDueToLackOfSpace);
    }

    delegate object PrintGridRowAndReturnStateToStore(object currentState);

    interface AdvancedPrinter 
    {
        bool SupportsResize { get; }
        void Add(Rectangle area, int heightAddedToOriginalArea, SplittablePrintableItem item);
        ItemInPrintCommand Add(Rectangle area, PrintableItemDelegate item);
        ItemInPrintCommand Add(Rectangle area, PrintableItemDelegate item, bool resizeToFitInContainer);
        StringMeasurer GetStringMeasurer();
    }


    delegate ItemInPrintCommand AddItemToPrintCommandAndReturnItemInPrintCommand(Rectangle area, PrintableItemDelegate item, bool resizeToFitInContainer);
    delegate void AddItemToPrintCommand(Rectangle area, PrintableItemDelegate item);

    interface PrintableItem
    {
        void PrintTo(IPrinterWriter p, Rectangle area);
    }

    interface ItemInPrintCommand
    {
        void SetHeight(int height);
        Rectangle Area { get; }
        void OffsetTop(int offest);
    }
    class DummyItemInPrintCommand : ItemInPrintCommand
    {
        System.Drawing.Rectangle _area;
        public DummyItemInPrintCommand(System.Drawing.Rectangle area)
        {
            _area = area;
        }

        public void SetHeight(int height)
        {
        }

        public System.Drawing.Rectangle Area
        {
            get { return _area; }
        }

        public void OffsetTop(int offest)
        {
            _area.Offset(0, offest);
        }
    }


    interface SplittablePrintableItem : PrintableItem
    {
        void SplitBetween(Printer currentPage, PrintableControlsCollection nextPage, Rectangle areaToPrintOn, int heightUntilEndOfPage);
    }

    delegate void BeforePaint(Rectangle areaAboutToBePainted, Action<Rectangle> paintToThisArea);

    delegate void PrintableItemDelegate(IPrinterWriter w, Rectangle area);
    class DelegateBridgToItem : PrintableItem
    {
        PrintableItemDelegate _del;
        public DelegateBridgToItem(PrintableItemDelegate del)
        {
            _del = del;
            
        }

        public void PrintTo(IPrinterWriter p, Rectangle area)
        {
            _del(p, area);
            
        }
    }

    interface PrintableControl
    {
        bool CanBeExpandedDuringPrinting { get;  }

        void AddItemTo(AdvancedPrinter p);
        void AddItemTo(AdvancedPrinter p, GridRowPainting gridRowPainting, Action<Rectangle, GridHotSpot> sendGridHotSpot);
        void ForceRecalculationAndUpdateYourState(Suspended suspendManager, bool refreshData);
        void BeginGridPaintingState();
        void EndGridPaintingState();
        int GetPreferedColumnWidth(AdvancedPrinter p);
        void YouAreBeingPrinted();
        void ResizeToFitInContainerWhilePrinting(int containerWidth, Action print);
        ControlBase GetControlBase();
        bool BoundsIntersectWith(Rectangle bounds);
    }

    interface GridRowPainting
    {
        bool IncludeUICues();
        bool UseOriginalControlColors();
        void AdjustForeColorForControls(Action<Color> adjust);
        void AdjustBackColorForControls(Color originalColor, Action<Color> adjust);
        void AdjustForeColorForColumns(Action<Color> adjust);
        void AdjustBackColorForColumns(Action<Color> adjust);
        bool IsHovered(ControlBase controlBase);
    }

    class NormalGridRowPainting : GridRowPainting
    {
        public bool IncludeUICues()
        {
            return false;
        }

        public bool UseOriginalControlColors()
        {
            return true;
        }

        public void AdjustForeColorForControls(Action<Color> adjust)
        {
            
        }

        public void AdjustBackColorForControls(Color originalColor, Action<Color> adjust)
        {
            
        }

        public void AdjustForeColorForColumns(Action<Color> adjust)
        {
        }

        public void AdjustBackColorForColumns(Action<Color> adjust)
        {
        }

        public bool IsHovered(ControlBase controlBase)
        {
            return false;
        }
    }

    interface IPrinterWriter : ForRectangleFitting, StringDrawer
    {
        void Print(Rectangle area, PrintableItem item);
        void Print(Rectangle area, PrintableItemDelegate item);
        IPen DoOnPen(Color c, int widthMultiplier);
        IPen DoOnPen(Color c, int widthMultiplier, DashStyle dashStyle);
        void DrawImage(Image image, Rectangle sourceRectangle, Rectangle targetRectangle);
        void FillRectangle(Color color, Rectangle area);
        void DrawRectangle(Color color, int widthMultiplier, Rectangle rectangle);
        void DrawLines(Color color, int widthMultiplier, params PointF[] pointFS);
        void DoOnBrush(Color color, IAction<IBrush> whatToDo);
        void DrawLine(Color color, float x1, float y1, float x2, float y2);
        void Invert(Rectangle area);
        void ProvideAdvancedGUIItems(Action<AdvancedGUIItems> to);
        void DrawRTFString(string rtf, Rectangle rectangle, Font font, Color color, Color backColor, bool rightToLeft, HorizontalAlignment alignment, bool useVersion41);
        int GetAverageCharWidth(Font font);
        void DrawImageTiled(Image image, Rectangle sourceRectangle, Rectangle targetRectangle);
    }
    static class PrinterWriterExtentions
    {
        static public void DoInAdvanced(this IPrinterWriter  p, bool condition,Action<AdvancedGUIItems> advanced,Action doElse)
        {
            bool runned = false;
            if (condition)
                p.ProvideAdvancedGUIItems(x =>
                                              {
                                                  runned = true;
                                                  advanced(x);
                                              });
            if (!runned)
                doElse();
        }
    }
    interface AdvancedGUIItems
    {
        void DrawTabPage(Rectangle area, Color backColor);
        void DrawControl3DBorder(Rectangle rectangle, Border3DStyle border3DStyle);
        void DrawButton(Rectangle area, PushButtonState buttonState, bool focused);
        void DrawCheckBox(Rectangle area, CheckBoxState checkBoxState);
        void DrawFocusRectangle(Rectangle rectangle);
        void DrawRadioButton(Rectangle area, RadioButtonState radioButtonState);
        void DrawTabItem(Rectangle area, string text, Font font, StringDrawingProperties stringDrawingProperties, Image image, Rectangle imageArea, bool focused, TabItemState tabItemState, TabHeaderPosition position, Color backColor, Color foreColor);
        void DrawGDIOnly(Action<Graphics> draw);
        Size MeasureString(string text, Font font, int width, StringDrawingProperties stringDrawingProperties);

        void DrawVisualStyleBackground(Rectangle area, VisualStyleElement visualStyleElement, bool rightToLeft);
    }

    interface ForRectangleFitting
    {
        int GetNormalLineWidth();
    }

    class ThinBorderForRectangleFitting : ForRectangleFitting
    {
        public int GetNormalLineWidth()
        {
            return 1;
        }
    }

    class ForRectangleFittingPrinterWriterAdapter : ForRectangleFitting
    {
        IPrinterWriter _writer;

        public ForRectangleFittingPrinterWriterAdapter(IPrinterWriter writer)
        {
            _writer = writer;
        }

        public int GetNormalLineWidth()
        {
            return _writer.GetNormalLineWidth();
        }
    }

    class PrinterWriterDelegator :IPrinterWriter
    {
        IPrinterWriter _printerWriterBase;

        public PrinterWriterDelegator(IPrinterWriter printerWriterBase)
        {
            _printerWriterBase = printerWriterBase;
        }

        public virtual void Print(Rectangle area, PrintableItem item)
        {
            Print(area, item.PrintTo);
        }

        public virtual void Print(Rectangle area, PrintableItemDelegate item)
        {
            _printerWriterBase.Print(area,item);
        }

        public virtual void DrawString(string text, Font font, Color foreGround, Rectangle area,
                               StringDrawingProperties stringDrawingProperties)
        {
            _printerWriterBase.DrawString(text, font, foreGround, area, stringDrawingProperties);
        }

        public virtual void DrawImage(Image image, Rectangle sourceRectangle, Rectangle targetRectangle)
        {
            _printerWriterBase.DrawImage(image, sourceRectangle, targetRectangle);
        }

        public void FillRectangle(Color color, Rectangle area)
        {
            _printerWriterBase.FillRectangle(color, area);
        }

        public void DrawRectangle(Color color, int widthMultiplier, Rectangle rectangle)
        {
            _printerWriterBase.DrawRectangle(color, widthMultiplier, rectangle);
        }

        public void DrawLines(Color color, int widthMultiplier, params PointF[] pointFS)
        {
            _printerWriterBase.DrawLines(color, widthMultiplier, pointFS);
        }

        public void DoOnBrush(Color color, IAction<IBrush> whatToDo)
        {
            _printerWriterBase.DoOnBrush(color, whatToDo);
        }

        public void DrawLine(Color color, float x1, float y1, float x2, float y2)
        {
            _printerWriterBase.DrawLine(color, x1, y1, x2, y2);
        }

        public virtual int GetNormalLineWidth()
        {
            return _printerWriterBase.GetNormalLineWidth();
        }

        public IPen DoOnPen(Color c, int widthMultiplier)
        {
            return _printerWriterBase.DoOnPen(c, widthMultiplier);
        }

        public IPen DoOnPen(Color c, int widthMultiplier, DashStyle dashStyle)
        {
            return _printerWriterBase.DoOnPen(c, widthMultiplier, dashStyle);
        }


        public void Invert(Rectangle area)
        {
            _printerWriterBase.Invert(area);
        }

        public void ProvideAdvancedGUIItems(Action<AdvancedGUIItems> to)
        {
            _printerWriterBase.ProvideAdvancedGUIItems(to);
        }

        public void DrawRTFString(string rtf, Rectangle rectangle, Font font, Color color, Color backColor, bool rightToLeft, HorizontalAlignment alignment, bool useVersion41)
        {
            _printerWriterBase.DrawRTFString(rtf, rectangle, font, color, backColor, rightToLeft, alignment, useVersion41);
        }

        public int GetAverageCharWidth(Font font)
        {
            return _printerWriterBase.GetAverageCharWidth(font);
        }

        public void DrawImageTiled(Image image, Rectangle sourceRectangle, Rectangle targetRectangle)
        {
            _printerWriterBase.DrawImageTiled(image, sourceRectangle, targetRectangle);
        }
    }


    interface PrinterWriterPrintCommand
    {
        void PrintTo(IPrinterWriter w);
        double Height { get; }
    }

    class PrinterWriterDummy : IPrinterWriter
    {
        public int GetNormalLineWidth()
        {
            return 1;
        }

        public void DrawString(string text, Font font, Color color, Rectangle area, StringDrawingProperties stringDrawingProperties)
        {
        }

        public void Print(Rectangle area, PrintableItem item)
        {
        }

        public void Print(Rectangle area, PrintableItemDelegate item)
        {
        }

        class myPen : IPen
        {
            public void Dispose()
            {
            }

            public void DrawLines(PointF[] pointS)
            {
            }

            public void DrawRectangle(Rectangle rectangle)
            {
            }

            public void DrawEllipse(Rectangle area)
            {
            }

            public void DrawAndFillEllipse(Rectangle area, Color fillColor)
            {
            }

            public void DrawAndFillRectangleWithCurveEdges(Rectangle area, Point[] points, Color fillColor)
            {
            }

            public void DrawArc(Rectangle area, int startAngle, int sweepAngle)
            {
            }

            public void DrawRoundRectangle(Rectangle area)
            {
            }

            public void DrawAndFillRoundRectangle(Rectangle area, Color fillColor)
            {
            }
        }

        public IPen DoOnPen(Color c, int widthMultiplier)
        {
           return new myPen();
        }

        public IPen DoOnPen(Color c, int widthMultiplier, DashStyle dashStyle)
        {
            return new myPen();
        }

        public void DrawImage(Image image, Rectangle sourceRectangle, Rectangle targetRectangle)
        {
        }

        public void FillRectangle(Color color, Rectangle area)
        {
        }

        public void DrawRectangle(Color color, int widthMultiplier, Rectangle rectangle)
        {
        }

        public void DrawLines(Color color, int widthMultiplier, params PointF[] pointFS)
        {
        }

        public void DoOnBrush(Color color, IAction<IBrush> whatToDo)
        {
        }

        public void DrawLine(Color color, float x1, float y1, float x2, float y2)
        {
        }

        public void Invert(Rectangle area)
        {
        }

        class myAdvancedGUIItems : AdvancedGUIItems
        {
            public void DrawTabPage(Rectangle area, Color backColor)
            {
            }

            public void DrawControl3DBorder(Rectangle rectangle, Border3DStyle border3DStyle)
            {
            }

            public void DrawButton(Rectangle area, PushButtonState buttonState, bool focused)
            {
            }

            public void DrawCheckBox(Rectangle area, CheckBoxState checkBoxState)
            {
            }

            public void DrawFocusRectangle(Rectangle rectangle)
            {
            }

            public void DrawRadioButton(Rectangle area, RadioButtonState radioButtonState)
            {
            }

            public void DrawTabItem(Rectangle area, string text, Font font, StringDrawingProperties stringDrawingProperties, Image image,
                                    Rectangle imageArea, bool focused, TabItemState tabItemState, TabHeaderPosition position, Color backColor, Color foreColor)
            {
            }

            public void DrawGDIOnly(Action<Graphics> draw)
            {
            }

            public Size MeasureString(string text, Font font, int width, StringDrawingProperties stringDrawingProperties)
            {
                return Size.Empty;
            }

            public void DrawVisualStyleBackground(Rectangle area, VisualStyleElement visualStyleElement, bool rightToLeft)
            {
            }
        }

        public void ProvideAdvancedGUIItems(Action<AdvancedGUIItems> to)
        {
        }

        public void DrawRTFString(string rtf, Rectangle rectangle, Font font, Color color, Color backColor, bool rightToLeft, HorizontalAlignment alignment, bool useVersion41)
        {
        }

        public int GetAverageCharWidth(Font font)
        {
            return 1;
        }

        public void DrawImageTiled(Image image, Rectangle sourceRectangle, Rectangle targetRectangle)
        {
        }
    }
}