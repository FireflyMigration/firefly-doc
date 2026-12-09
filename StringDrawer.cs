using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Printing.Advanced;
using Firefly.Box.UI;

namespace WizardOfOz.Witch.UI
{
    interface StringDrawer 
    {
        void DrawString(string text, Font font, Color color, Rectangle area, StringDrawingProperties stringDrawingProperties);
    }
    interface StringMeasurer
    {
        Size MeasureString(string text, Font font, int width, StringDrawingProperties stringDrawingProperties);
        int MeasureStringAndReturnNumberOfCharsThatFit(string text, Font font, int width, int height, StringDrawingProperties stringDrawingProperties);
        Size MeasureRTFString(string rtf, Font font, int width, bool rightToLeft, HorizontalAlignment alignment, bool useVersion41);
    }
    
    interface StringActualDrawer
    {
        Size Measure();
        void DrawTheString(Rectangle inThisArea, float withThisFontEscapement, TextFormatFlags andTheseFormatFlags);
        void DrawRotatedString(Point location, int fontAngle, Rectangle clippingRectangle, bool hidePrefix);
    }
 
    
}
