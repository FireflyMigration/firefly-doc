using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using Firefly.Box.UI.GDI;

namespace WizardOfOz.Witch.Printing
{
    class PrinterWriterPrintCommandClass : PrinterWriterPrintCommand, FormPrintingCommand
    {
        Color _backColor;
        int _width;

        public PrinterWriterPrintCommandClass(Color backColor, int width)
        {
            _backColor = backColor;
            _width = width;
        }

        double _height;

        public void PrintTo(IPrinterWriter writer)
        {
            writer.FillRectangle(_backColor, new Rectangle(0, 0, _width, (int)Math.Round(_height)));
            foreach (myItemInPrintCommand p in _printCommands)
                p.PrintTo(writer);
        }

        public double Height
        {
            get { return _height; }
        }
        public void SetFormHeight(double height)
        {
            _height = height;
        }

        public ItemInPrintCommand Add(Rectangle area, PrintableItemDelegate item, bool resizeToFitInContainer)
        {
            myItemInPrintCommand result = new myItemInPrintCommand(area, item, resizeToFitInContainer, this);
            _printCommands.Add(result);
            return result;
        }
        class myItemInPrintCommand : ItemInPrintCommand
        {
            Rectangle _original;
            Rectangle _area;
            PrintableItemDelegate _item;
            bool _resizeToFitInContainer;
            PrinterWriterPrintCommandClass _parent;

            public myItemInPrintCommand(Rectangle area, PrintableItemDelegate item, bool resizeToFitInContainer, PrinterWriterPrintCommandClass parent)
            {
                _original = area;
                _area = area;
                _item = item;
                _parent = parent;
                _resizeToFitInContainer = resizeToFitInContainer;
            }

            public void PrintTo(IPrinterWriter writer)
            {
                if (_resizeToFitInContainer && _area.Bottom > _parent._height)
                    _area.Height = (int)Math.Round(_parent._height) - _area.Top;
                writer.Print(_area, _item);
            }

            public void SetHeight(int height)
            {
                var heightDelta = height - _area.Height;
                if (height > _original.Height)
                    _parent._height += heightDelta - Math.Max(0, _original.Height - _area.Height);
                _area = new Rectangle(_area.Left, _area.Top, _area.Width, height);
                foreach (myItemInPrintCommand command in _parent._printCommands)
                {
                    if (command._original.Top >= _original.Bottom)
                    {
                        command._area.Offset(0, heightDelta);
                    }
                }
            }
            public Rectangle Area
            {
                get { return _area; }
            }

            public void OffsetTop(int offest)
            {
                _area.Offset(0, offest);
            }
        }
        List<myItemInPrintCommand> _printCommands = new List<myItemInPrintCommand>();
    }
    delegate PrinterWriterPrintCommandClass PrinterWriterPrintCommandClassCreator();

    interface FormPrintingCommand : PrinterWriterPrintCommand
    {
        ItemInPrintCommand Add(Rectangle area, PrintableItemDelegate item, bool resizeToFitInContainer);
        void SetFormHeight(double height);
    }

    delegate FormPrintingCommand CreateFormPrintingCommand();
}
