using System;
using System.Drawing;
using Firefly.Box;
using Firefly.Box.UI;
using WizardOfOz.Witch.Printing;

namespace WizardOfOz.Witch.UI
{
    interface PositionTranslator
    {
        Rectangle Translate(Rectangle source);
    }
    class SimplePositionTranslator : PositionTranslator
    {
        SimplePositionTranslator()
        {
        }
        public static readonly PositionTranslator Instance = new SimplePositionTranslator();
        public Rectangle Translate(Rectangle source)
        {
            return source;
        }
    }
    class RightToLeftAdapter : PositionTranslator
    {
        protected Rectangle _border;

        public RightToLeftAdapter(Rectangle border)
        {
            _border = border;
        }

        public Rectangle Translate(Rectangle source)
        {
            if (_border.Width < 2) return source;
            return new Rectangle(_border.Left+_border.Left+ _border.Width - source.Left - source.Width, source.Top, source.Width, source.Height);
        }
    }
    class RightToLeftPrinterWriter:PrinterWriterDelegator
    {
        IPrinterWriter _parent;
        RightToLeftAdapter _rightToLeftAdapter;

        public RightToLeftPrinterWriter(Rectangle border, IPrinterWriter parent):base(parent)
        {
            _rightToLeftAdapter = new RightToLeftAdapter(border);
            _parent = parent;
        }

        public override void Print(Rectangle area, PrintableItemDelegate item)
        {
            _parent.Print(_rightToLeftAdapter.Translate(area), item);
        }
    }
}