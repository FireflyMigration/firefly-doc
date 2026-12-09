using System;
using System.Drawing;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Printing.Advanced;
using Firefly.Box.UI;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.UI;


namespace WizardOfOz.Witch.Printing
{
    class TextDrawer
    {
        string _text;
        Func<string> _textValue;

        bool _allowExpantionOfControl;
        Font _font;
        Color _color;
        StringDrawingProperties _stringDrawingProperties;
        bool _enabled = true;
        bool _fitTextInsideBorder;
        bool _drawDisabledWhiteContour;
        public TextDrawer(string text, bool right2Left, bool rigthToLeftLayout, bool multiline, Font font, Color color, ContentAlignment alignment, bool enabled, bool useMnemonic, bool drawDisabledWhiteContour)
            : this(text, right2Left, rigthToLeftLayout, multiline, font, color, alignment, delegate { return text; }, false, enabled, useMnemonic, 0, false, true, false, drawDisabledWhiteContour)
        {
        }
        public TextDrawer(string text, bool right2Left, bool rigthToLeftLayout, bool multiline, Font font, Color color, ContentAlignment alignment, Func<string> textValue, bool allowExpantionOfControl, bool enabled, bool useMnemonic, int angle, bool useTextEndEllipsis, bool fitTextInsideBorder, bool noWrap, bool drawDisabledWhiteContour)
        {
            _enabled = enabled;
            _drawDisabledWhiteContour = drawDisabledWhiteContour;
            _text = text;
            bool multilineForReal = multiline && (angle == 0);
            if (!multilineForReal)
                _text = _text.Replace("\n", "").Replace("\r", "");
            _font = font;
            if (_font == null)
                throw new System.NullReferenceException();
            _color = color;
            _textValue = textValue;
            _allowExpantionOfControl = allowExpantionOfControl;
            _fitTextInsideBorder = fitTextInsideBorder;
            _stringDrawingProperties = new StringDrawingProperties(alignment, right2Left, rigthToLeftLayout, multilineForReal, angle, useMnemonic, false, useTextEndEllipsis, noWrap);
        }

        public void DoOnHorizontal(Action left, Action center, Action right, bool flipOnRightToLeft)
        {
            _stringDrawingProperties.DoOnHorizontal(left, center, right, flipOnRightToLeft);
        }


        public void DrawText(IPrinterWriter p, Rectangle area)
        {
            DrawText(p, _text, area);
        }

        void DrawText(IPrinterWriter w, string text, Rectangle area)
        {
            if (_enabled)
                w.DrawString(text, _font, _color, area, _stringDrawingProperties);
            else
            {
                if (_drawDisabledWhiteContour)
                {
                    Rectangle area2 = area;
                    area2.Offset(1, 1);
                    w.DrawString(text, _font, System.Drawing.Color.White, area2, _stringDrawingProperties);
                }
                w.DrawString(text, _font, System.Drawing.SystemColors.GrayText, area, _stringDrawingProperties);
            }
        }
        void DrawTextWithBorders(IPrinterWriter w, string text, Rectangle area, BorderAnd3dDrawer border)
        {
            if (_fitTextInsideBorder)
                border.DrawInBorder(w, area, new PrintTextPrintableItem(this, text));
            else
            {
                border.DrawInBorder(w, area, new DelegateBridgToItem((writer, rectangle) => { }));
                DrawText(w, text, area);
            }
        }
        class PrintTextPrintableItem : PrintableItem
        {
            TextDrawer _parent;
            string _text;

            public PrintTextPrintableItem(TextDrawer parent, string text)
            {
                _parent = parent;
                _text = text;
            }

            public void PrintTo(IPrinterWriter p, Rectangle area)
            {
                _parent.DrawText(p, _text, area);
            }
        }
        Size MeasureString(AdvancedPrinter p, string text, int width)
        {
            return p.GetStringMeasurer().MeasureString(text, _font, width, _stringDrawingProperties);
        }
        public Size MeasureString(AdvancedPrinter p, int width)
        {
            return MeasureString(p, width, false);
        }
        public Size MeasureString(AdvancedPrinter p, int width, bool trimEnd)
        {
            return MeasureString(p, trimEnd ? _text.TrimEnd(' ') : _text, width);
        }
        public Size MeasureString(IPrinterWriter w, int width)
        {
            var result = Size.Empty;
            w.ProvideAdvancedGUIItems(x => result = x.MeasureString(_text, _font, width, _stringDrawingProperties));
            return result;
        }
        public int MeasureStringAndReturnNumberOfCharsThatFit(Printer p, string text, int width, int height)
        {
            return p.GetStringMeasurer().MeasureStringAndReturnNumberOfCharsThatFit(text, _font, width, height, _stringDrawingProperties);
        }
        public void DrawTextToAdvancedPrinter(AdvancedPrinter p, Rectangle area, BorderAnd3dDrawer border, bool reizeToFitInsideContainer)
        {
            mySplittablePrintableItem printableItem = new mySplittablePrintableItem(_text, _textValue, 0, area, border, area.Height, this);
            if (p.SupportsResize && _allowExpantionOfControl)
            {
                printableItem.AddItemTo(p);
            }
            else
                p.Add(area, printableItem.PrintTo, reizeToFitInsideContainer);
        }

        class mySplittablePrintableItem : SplittablePrintableItem, PrintableControl
        {
            string _text;
            Func<string> _textValue;
            int _printFromChar;
            Rectangle _originalArea;
            BorderAnd3dDrawer _border;
            int _minimumHeight;
            TextDrawer _parent;

            public bool CanBeExpandedDuringPrinting
            {
                get
                {
                    return true;
                }
            }

            public mySplittablePrintableItem(string text, Func<string> textValue, int printFromChar, Rectangle originalArea, BorderAnd3dDrawer border, int minimumHeight, TextDrawer parent)
            {
                _text = text;
                _textValue = textValue;
                _printFromChar = printFromChar;
                _originalArea = originalArea;
                _border = border;
                _minimumHeight = minimumHeight;
                _parent = parent;
            }


            public void SplitBetween(Printer currentPage, PrintableControlsCollection nextPage, Rectangle areaToPrintOn, int heightUntilEndOfPage)
            {
                if (areaToPrintOn.Top >= heightUntilEndOfPage)
                {
                    _originalArea = areaToPrintOn;
                    _originalArea.Offset(0, -heightUntilEndOfPage);
                    return;
                }

                int numOfCharsThatFit = _parent.MeasureStringAndReturnNumberOfCharsThatFit(
                    currentPage, _text.Substring(_printFromChar), areaToPrintOn.Width, heightUntilEndOfPage - areaToPrintOn.Top);
                Rectangle firstPartArea = new Rectangle(areaToPrintOn.Left, areaToPrintOn.Top, areaToPrintOn.Width, heightUntilEndOfPage - areaToPrintOn.Top);
                currentPage.Add(firstPartArea, new DelegateBridgToItem(delegate (IPrinterWriter w, Rectangle area)
                       {
                           _parent.DrawTextWithBorders(w, _text.Substring(_printFromChar, numOfCharsThatFit), area, _border);
                       }));
                if (numOfCharsThatFit + _printFromChar >= _text.Length)
                    return;
                Rectangle secondPartArea = new Rectangle(areaToPrintOn.Left, 0, areaToPrintOn.Width, areaToPrintOn.Height - heightUntilEndOfPage + areaToPrintOn.Top);
                nextPage.Add(new mySplittablePrintableItem(_text, _textValue, numOfCharsThatFit + _printFromChar, secondPartArea, _border, 0, _parent));
            }


            public void PrintTo(IPrinterWriter p, Rectangle area)
            {
                var s = _text;
                if (_printFromChar > 0)
                    s = _text.Substring(_printFromChar);
                _parent.DrawTextWithBorders(p, s, area, _border);
            }

            public void AddItemTo(AdvancedPrinter p)
            {
                _text = _textValue();
                var newArea = _originalArea;
                var r = _border.FitRectangleAcordingToBorderAndStyle(new ThinBorderForRectangleFitting(), new Rectangle(0, 0, 100, 100));
                newArea.Height = System.Math.Max(_minimumHeight, _parent.MeasureString(p, _text.Substring(_printFromChar), _originalArea.Width).Height + 100 - r.Height);
                p.Add(newArea, newArea.Height - _originalArea.Height, this);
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
                return _originalArea.IntersectsWith(bounds);
            }
        }

        public void DrawTextWithSelection(IPrinterWriter w, Rectangle area, bool drawSelectionRectangle, Rectangle selection)
        {
            if (drawSelectionRectangle)
                w.ProvideAdvancedGUIItems(x => x.DrawFocusRectangle(selection));
            DrawText(w, area); ;
        }

        public bool HasText()
        {
            return _text != null && _text.Length > 0;
        }

        public int GetAverageCharWidth(IPrinterWriter w)
        {
            return w.GetAverageCharWidth(_font);
        }
    }
}