using System.Drawing;

namespace Firefly.Box.UI
{
    internal class RectangleTools
    {
        public static Rectangle Move(Rectangle rect, int x, int y)
        {
            return new Rectangle(rect.Left + x, rect.Top + y, rect.Width, rect.Height);
        }

        public static Rectangle Size(Rectangle rect, int sizeX, int sizeY)
        {
            return new Rectangle(rect.Left, rect.Top, rect.Width + sizeX, rect.Height + sizeY);
        }

        public static Rectangle MoveAndSize(Rectangle rect, int x, int y, int sizeX, int sizeY)
        {
            return new Rectangle(rect.Left + x, rect.Top + y, rect.Width + sizeX, rect.Height + sizeY);
        }

        public static Rectangle Clone(Rectangle rectangle)
        {
            return new Rectangle(rectangle.Left, rectangle.Top, rectangle.Width, rectangle.Height);
        }
    }
}