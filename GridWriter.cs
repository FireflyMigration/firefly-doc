using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using WizardOfOz.Witch.Printing;

namespace Firefly.Box.UI
{
    interface GridWriter
    {
        void DrawBorder(Rectangle area, Color color, int lineWidth, int rightAndBottomOfset, int layer);
        void DrawHorizontalLine(Color color, int left, int top, int length, int layer);
        void FillBackground(Rectangle area, Color color, int layer);
        void FillBackground(int left, int top, int width, int height, Color color, int layer);
        void DrawVerticalLine(Color color, int left, int top, int length, int layer);
        void Print(Rectangle r, PrintableItemDelegate item, int layer);
        void DrawLinesOnTopLayerEvenOverOtherControls(Rectangle area, Color color, params Point[] points);
        void InvertRect(Rectangle rectangle, int topLayer);
        void DrawFocusBorder(Rectangle area, int layer);
    }
}
