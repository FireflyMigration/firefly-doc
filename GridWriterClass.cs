using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using Firefly.Box.Advanced;
using WizardOfOz.Witch.Printing;

namespace Firefly.Box.UI
{
    interface GridWriterClassWriteCommand
    {
        void Write(Rectangle area, PrintableItemDelegate item, int layer);


    }

    class DeferredGridWriterClassWriteCommand : GridWriterClassWriteCommand
    {
        List<int> _layers = new List<int>();

        Dictionary<int, List<System.Action<AddItemToPrintCommand>>> _commands =
            new Dictionary<int, List<Action<AddItemToPrintCommand>>>();

        public void Write(AddItemToPrintCommand drawer)
        {
            _layers.Sort();
            foreach (int i in _layers)
            {
                foreach (Action<AddItemToPrintCommand> c in _commands[i])
                {
                    c(drawer);
                }
            }
        }

        public void Write(Rectangle area, PrintableItemDelegate item, int layer)
        {
            
            List<System.Action<AddItemToPrintCommand>> commands;
            if (!_commands.TryGetValue(layer, out commands))
            {
                commands = new List<Action<AddItemToPrintCommand>>();
                _layers.Add(layer);
                _commands.Add(layer, commands);
            }
            commands.Add(delegate(AddItemToPrintCommand obj)
                           {
                               obj(area, item);
                           });
        }

        public void PaintOnTopOfEverything(IPrinterWriter writer, Rectangle area)
        {
            List<System.Action<AddItemToPrintCommand>> commands;
            if (_commands.TryGetValue(GridWriterClass.TopLayerEvenOverOtherControls, out commands))
                commands.ForEach(action => action((rectangle, print) =>
                                                      {
                                                          rectangle.Offset(area.X, area.Y);
                                                          print(writer, rectangle);
                                                      }));
        }
    }

    class GridWriterClass : GridWriter
    {
        GridWriterClassWriteCommand _draw;
        public static readonly int BackGroundLayer = 0;
        public static readonly int BackgroundUnderLinesLayer = 5;
        public static readonly int ColumnSeparatorLinesLayer = 10;
        public static readonly int BackgroundOverLinesLayer = 15;
        public static readonly int LinesLayer = 20;
        public static readonly int TextLayer = 30;
        public static readonly int ControlsLayer = 50;
        public static readonly int BorderLayer = 100;
        public static readonly int TopLayer = 10000;
        public static readonly int TopLayerEvenOverOtherControls = 20000;

        public GridWriterClass(GridWriterClassWriteCommand draw)
        {
            _draw = draw;
        }

        public void DrawBorder(Rectangle area, Color color, int lineWidth, int rightAndBottomOfset, int layer)
        {
            FillBackground(area.Left, area.Top, area.Width - lineWidth, lineWidth, color, layer);
            FillBackground(area.Left, area.Top, lineWidth, area.Height - lineWidth, color, layer);
            FillBackground(area.Left, area.Bottom - lineWidth, area.Width, lineWidth, color, layer);
            FillBackground(area.Right - lineWidth, area.Top, lineWidth, area.Height - lineWidth, color, layer);
        }

        public void DrawHorizontalLine(Color color, int left, int top, int length, int layer)
        {
            FillBackground(left, top, length, 1, color, layer);
        }


        public void FillBackground(Rectangle area, Color color, int layer)
        {
            _draw.Write(area, delegate(IPrinterWriter w2, Rectangle area2)
                   {
                       w2.FillRectangle(color, area2);
                   }, layer);
        }

        public void FillBackground(int left, int top, int width, int height, Color color, int layer)
        {
            FillBackground(new Rectangle(left, top, width, height), color, layer);
        }

        public void DrawVerticalLine(Color color, int left, int top, int length, int layer)
        {
            FillBackground(left, top, 1, length, color, layer);
        }

        public void Print(Rectangle r, PrintableItemDelegate item, int layer)
        {
            _draw.Write(r, item, layer);
        }

        public void DrawLinesOnTopLayerEvenOverOtherControls(Rectangle area, Color color, params Point[] points)
        {
            if(points.Length == 1) points = new Point[] {points[0], points[0]};

            _draw.Write(area,
                delegate(IPrinterWriter w, Rectangle draeArea)
                    {
                        w.DrawLines(color, 1, Array.ConvertAll(points, input => PointF.Add(input, new Size(draeArea.X - area.X, draeArea.Y - area.Y))));
                    }, GridWriterClass.TopLayerEvenOverOtherControls);
        }

        public void InvertRect(Rectangle rectangle, int layer)
        {
            _draw.Write(rectangle,
                (w,area) => w.Invert(area), layer);
        }

        public void DrawFocusBorder(Rectangle area, int layer)
        {
            _draw.Write(area, (w, area1) => 
                w.DoInAdvanced(true, agi => agi.DrawFocusRectangle(area1),
                    () => new LineDrawer(SystemColors.ControlText, 1, System.Drawing.Drawing2D.DashStyle.Dot).DoOnPen(w, p => p.DrawRectangle(area1))), layer);
        }
    }
}
