using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using Firefly.Box;
using Firefly.Box.Advanced;
using WizardOfOz.Witch.UI;

namespace Firefly.Box.Printing.Advanced
{
    public interface IPageContent
    {
        void PrintContent(IPageDrawer drawer, IPrintingUnitConvertor converter);
    }
    public interface IPrintJob
    {
        void CreatePage(IPageContent printContent, bool lastPage);
        int PageHeight { get; }
        Size MeasureString(string text, Font font, int width, StringDrawingProperties stringDrawingProperties);
        int MeasureStringAndReturnNumberOfCharsThatFit(string text, Font font, int width, int height, StringDrawingProperties stringDrawingProperties);
        Size MeasureRTFString(string rtf, Font font, int width, bool rightToLeft, bool useVersion41);
    }

    public interface IPrintingUnitConvertor
    {
        int ScaleHorizontal(float val);
        int ScaleVertical(float val);
        Rectangle ScaleForFill(RectangleF rect);
        Rectangle ScaleForString(RectangleF rect);
        float ScaleFontSize(float val);
    }

    public interface IPageDrawer
    {
        IPen CreatePen(Color color, int penWidth, DashStyle dashStyle);
        void DrawString(string text, Font font, Color foreGround, Rectangle area, StringDrawingProperties stringDrawingProperties);
        void DrawImage(Image image, Rectangle sourceRectangle, Rectangle targetRectangle);
        IBrush CreateBrush(Color color);
        void DrawRTFString(string rtf, Rectangle rectangle, Font font, Color color, Color backColor, bool rightToLeft, HorizontalAlignment alignment, bool useVersion41);
        int GetAverageCharWidth(Font font);
    }

    public interface IBrush : IDisposable
    {
        void FillPolygon(Point[] points);
        void FillRectangle(Rectangle area);
    }

    class FillRectangle : IAction<IBrush>
    {
        Rectangle _area;

        public FillRectangle(Rectangle area)
        {
            _area = area;
        }

        public void Do(IBrush on)
        {
            on.FillRectangle(_area);
        }
    }


    public interface IPen : IDisposable
    {
        void DrawLines(PointF[] pointS);
        void DrawRectangle(Rectangle rectangle);
        void DrawEllipse(Rectangle area);
        void DrawAndFillEllipse(Rectangle area, Color fillColor);
        void DrawAndFillRectangleWithCurveEdges(Rectangle area, Point[] points, Color fillColor);
        void DrawArc(Rectangle area, int startAngle, int sweepAngle);
        void DrawRoundRectangle(Rectangle area);
        void DrawAndFillRoundRectangle(Rectangle area, Color fillColor);
    }
    static class PenExtentions
    {
        public static void DrawLine(this IPen pen, float x1, float y1, float x2, float y2)
        {
            pen.DrawLines(new[] { new PointF(x1, y1), new PointF(x2, y2) });
        }
    }


    [Serializable]
    public class StringDrawingProperties
    {
        readonly ContentAlignment _alignment;
        readonly bool _right2Left;
        readonly bool _multiline;
        readonly int _fontAngle;

        public int Angle
        {
            get { return _fontAngle; }
        }

        readonly bool _showMnemonic;
        readonly bool _hideMnemonic;
        readonly bool _useEndEllipsis;
        readonly bool _noWrap;

        public StringDrawingProperties(ContentAlignment alignment, bool right2Left, bool rigthToLeftLayout, bool multiline, int fontAngle, bool showMnemonic, bool hideMnemonic, bool useEndEllipsis, bool noWrap)
        {
            if (right2Left && rigthToLeftLayout)
            {
                int i = 0;
                switch (alignment)
                {
                    case System.Drawing.ContentAlignment.BottomLeft:
                    case System.Drawing.ContentAlignment.MiddleLeft:
                    case System.Drawing.ContentAlignment.TopLeft:
                        i = 4;
                        break;
                    case System.Drawing.ContentAlignment.BottomCenter:
                    case System.Drawing.ContentAlignment.MiddleCenter:
                    case System.Drawing.ContentAlignment.TopCenter:
                        i = 2;
                        break;
                    case System.Drawing.ContentAlignment.BottomRight:
                    case System.Drawing.ContentAlignment.MiddleRight:
                    case System.Drawing.ContentAlignment.TopRight:
                        i = 1;
                        break;
                    default:
                        throw new Error.DidNotAnticipateThis();
                }
                switch (alignment)
                {
                    case System.Drawing.ContentAlignment.TopRight:
                    case System.Drawing.ContentAlignment.TopLeft:
                    case System.Drawing.ContentAlignment.TopCenter:

                        break;
                    case System.Drawing.ContentAlignment.MiddleCenter:
                    case System.Drawing.ContentAlignment.MiddleLeft:
                    case System.Drawing.ContentAlignment.MiddleRight:
                        i = i * 0x10;
                        break;
                    case System.Drawing.ContentAlignment.BottomCenter:
                    case System.Drawing.ContentAlignment.BottomLeft:
                    case System.Drawing.ContentAlignment.BottomRight:
                        i = i * 0x100;
                        break;
                    default:
                        throw new Error.DidNotAnticipateThis();
                }



                _alignment = (ContentAlignment)i;
            }
            else
            {
                _alignment = alignment;
            }
            _right2Left = right2Left;
            _multiline = multiline;
            _fontAngle = fontAngle;
            _showMnemonic = showMnemonic;
            _hideMnemonic = hideMnemonic;
            _useEndEllipsis = useEndEllipsis;
            _noWrap = noWrap;
        }
        public override bool Equals(object obj)
        {
            var y = obj as StringDrawingProperties;
            if (y == null)
                return false;
            return _alignment == y._alignment &&
                   _right2Left == y._right2Left &&
                   _multiline == y._multiline &&
                   _fontAngle == y._fontAngle &&
                   _showMnemonic == y._showMnemonic &&
                   _hideMnemonic == y._hideMnemonic &&
                   _noWrap == y._noWrap;
        }
        public override int GetHashCode()
        {
            return ("" + _alignment + _right2Left + _multiline + _fontAngle + _showMnemonic + _hideMnemonic + _noWrap).GetHashCode();
        }
        public ContentAlignment Alignment { get { return _alignment; } }

        internal void DoOnHorizontal(Action left, Action center, Action right, bool flipOnRightToLeft)
        {
            switch (_alignment)
            {
                case System.Drawing.ContentAlignment.BottomLeft:
                case System.Drawing.ContentAlignment.MiddleLeft:
                case System.Drawing.ContentAlignment.TopLeft:
                    if (_right2Left && flipOnRightToLeft)
                        right();
                    else
                        left();
                    break;
                case System.Drawing.ContentAlignment.BottomCenter:
                case System.Drawing.ContentAlignment.MiddleCenter:
                case System.Drawing.ContentAlignment.TopCenter:
                    center();
                    break;
                case System.Drawing.ContentAlignment.BottomRight:
                case System.Drawing.ContentAlignment.MiddleRight:
                case System.Drawing.ContentAlignment.TopRight:
                    if (_right2Left && flipOnRightToLeft)
                        left();
                    else
                        right();
                    break;
                default:
                    throw new Error.DidNotAnticipateThis();
            }
        }

        internal float GetAngle()
        {
            return _fontAngle;
        }

        internal void PrepareDrawString(Rectangle area, StringActualDrawer drawer)
        {
            Rectangle resultArea = area;
            if (_fontAngle != 0)
            {
                drawer.DrawRotatedString(AdjustRectangleForAngledText(area, drawer), _fontAngle, resultArea, _showMnemonic);
            }
            else
            {
                drawer.DrawTheString(resultArea, _fontAngle, GetTextFormatFlags());
            }
        }

        internal Point AdjustRectangleForAngledText(Rectangle area, StringActualDrawer measureString)
        {
            Point[] pointsOfRotetRectangle = GetPointsOfRotetSize(measureString.Measure());

            Rectangle RectangleThatBoxingRotetRectangle = GetRectangleThatBoxingRotetRectangle(pointsOfRotetRectangle);

            Point positionFromWhereTextWillStartInBoxingRectangle =
                new Point(pointsOfRotetRectangle[0].X - RectangleThatBoxingRotetRectangle.Left,
                          pointsOfRotetRectangle[0].Y - RectangleThatBoxingRotetRectangle.Top);

            Size theSizeOfRotetRectangle =
                new Size(RectangleThatBoxingRotetRectangle.Width - RectangleThatBoxingRotetRectangle.X,
                         RectangleThatBoxingRotetRectangle.Height - RectangleThatBoxingRotetRectangle.Y);

            int left = 0, top = 0;

            switch (_alignment)
            {
                case System.Drawing.ContentAlignment.BottomLeft:
                case System.Drawing.ContentAlignment.MiddleLeft:
                case System.Drawing.ContentAlignment.TopLeft:
                    left = positionFromWhereTextWillStartInBoxingRectangle.X;
                    break;
                case System.Drawing.ContentAlignment.BottomCenter:
                case System.Drawing.ContentAlignment.MiddleCenter:
                case System.Drawing.ContentAlignment.TopCenter:
                    left = ((area.Width - theSizeOfRotetRectangle.Width) / 2) + positionFromWhereTextWillStartInBoxingRectangle.X;
                    break;
                case System.Drawing.ContentAlignment.BottomRight:
                case System.Drawing.ContentAlignment.MiddleRight:
                case System.Drawing.ContentAlignment.TopRight:
                    left = area.Width - theSizeOfRotetRectangle.Width + positionFromWhereTextWillStartInBoxingRectangle.X;
                    break;
                default:
                    throw new Error.DidNotAnticipateThis();
            }

            switch (_alignment)
            {
                case System.Drawing.ContentAlignment.TopRight:
                case System.Drawing.ContentAlignment.TopLeft:
                case System.Drawing.ContentAlignment.TopCenter:
                    top = positionFromWhereTextWillStartInBoxingRectangle.Y;
                    break;
                case System.Drawing.ContentAlignment.MiddleCenter:
                case System.Drawing.ContentAlignment.MiddleLeft:
                case System.Drawing.ContentAlignment.MiddleRight:
                    top = ((area.Height - theSizeOfRotetRectangle.Height) / 2) + positionFromWhereTextWillStartInBoxingRectangle.Y;
                    break;
                case System.Drawing.ContentAlignment.BottomCenter:
                case System.Drawing.ContentAlignment.BottomLeft:
                case System.Drawing.ContentAlignment.BottomRight:
                    top = area.Height - theSizeOfRotetRectangle.Height + positionFromWhereTextWillStartInBoxingRectangle.Y;
                    break;
                default:
                    throw new Error.DidNotAnticipateThis();
            }


            return new Point(area.Left + left, area.Top + top);
        }

        internal Rectangle GetRectangleThatBoxingRotetRectangle(Point[] points)
        {
            int left = points[0].X, right = points[0].X, top = points[0].Y, bottom = points[0].Y;
            for (int i = 1; i < points.Length; i++)
            {
                left = Math.Min(points[i].X, left);
                right = Math.Max(points[i].X, right);
                top = Math.Min(points[i].Y, top);
                bottom = Math.Max(points[i].Y, bottom);
            }
            return new Rectangle(left, top, right, bottom);
        }


        internal Point[] GetPointsOfRotetSize(Size size)
        {
            float angle = _fontAngle % 360;
            Point p1 = new Point(), p2 = new Point(), p3 = new Point(), p4 = new Point();
            p1 = new Point(0, 0);
            p2 = new Point(GetPoint(size.Width, 90 - angle), -GetPoint(size.Width, angle));
            p4 = new Point(GetPoint(size.Height, angle), GetPoint(size.Height, 90 - angle));
            p3 = new Point(p2.X + p4.X, p2.Y + p4.Y);
            return new Point[] { p1, p2, p3, p4 };
        }

        static Number GetPoint(Number length, Number angle)
        {
            return length * Math.Sin(angle * Math.PI / 180);
        }

        StringFormat DecorateStringFormat(StringFormat rootStringFormat)
        {
            StringFormat sf = rootStringFormat;
            sf.FormatFlags = 0;


            switch (_alignment)
            {
                case System.Drawing.ContentAlignment.BottomLeft:
                case System.Drawing.ContentAlignment.MiddleLeft:
                case System.Drawing.ContentAlignment.TopLeft:
                    if (_right2Left)
                        sf.Alignment = StringAlignment.Far;
                    else
                        sf.Alignment = StringAlignment.Near;
                    break;
                case System.Drawing.ContentAlignment.BottomCenter:
                case System.Drawing.ContentAlignment.MiddleCenter:
                case System.Drawing.ContentAlignment.TopCenter:
                    sf.Alignment = StringAlignment.Center;
                    break;
                case System.Drawing.ContentAlignment.BottomRight:
                case System.Drawing.ContentAlignment.MiddleRight:
                case System.Drawing.ContentAlignment.TopRight:
                    if (_right2Left)
                        sf.Alignment = StringAlignment.Near;
                    else
                        sf.Alignment = StringAlignment.Far;
                    break;
                default:
                    throw new Error.DidNotAnticipateThis();
            }

            if (_right2Left)
                sf.FormatFlags = sf.FormatFlags | StringFormatFlags.DirectionRightToLeft;

            if (!_multiline)
            {
                sf.FormatFlags = sf.FormatFlags | StringFormatFlags.NoWrap;
            }
            else
            {
                sf.FormatFlags = sf.FormatFlags | StringFormatFlags.LineLimit;
            }
            switch (_alignment)
            {
                case System.Drawing.ContentAlignment.TopRight:
                case System.Drawing.ContentAlignment.TopLeft:
                case System.Drawing.ContentAlignment.TopCenter:
                    sf.LineAlignment = StringAlignment.Near;
                    break;
                case System.Drawing.ContentAlignment.MiddleCenter:
                case System.Drawing.ContentAlignment.MiddleLeft:
                case System.Drawing.ContentAlignment.MiddleRight:
                    sf.LineAlignment = StringAlignment.Center;
                    break;
                case System.Drawing.ContentAlignment.BottomCenter:
                case System.Drawing.ContentAlignment.BottomLeft:
                case System.Drawing.ContentAlignment.BottomRight:
                    sf.LineAlignment = StringAlignment.Far;
                    break;
                default:
                    throw new Error.DidNotAnticipateThis();
            }

            //sf = StringFormat.GenericTypographic;
            return sf;
        }
        public void UseMeasuringStringFormat(Action<StringFormat> use)
        {
            using (StringFormat format = DecorateStringFormat(StringFormat.GenericTypographic))
            {
                format.FormatFlags = format.FormatFlags | StringFormatFlags.LineLimit;
                format.Trimming = StringTrimming.Word;
                format.HotkeyPrefix = _showMnemonic
                    ? format.HotkeyPrefix = System.Drawing.Text.HotkeyPrefix.Show :
                    (_hideMnemonic ? format.HotkeyPrefix = System.Drawing.Text.HotkeyPrefix.Hide : format.HotkeyPrefix = HotkeyPrefix.None);
                use(format);
            }
        }
        internal void DoOnPrintingStringFormat(Action<StringFormat> whatToDo)
        {
            using (StringFormat format = DecorateStringFormat(StringFormat.GenericTypographic))
            {
                format.Trimming = _useEndEllipsis ? StringTrimming.EllipsisCharacter : StringTrimming.None;
                format.HotkeyPrefix = format.HotkeyPrefix = System.Drawing.Text.HotkeyPrefix.None;
                whatToDo(format);
            }
        }
        internal TextFormatFlags CreateTextFormatWithoutAlignment()
        {
            TextFormatFlags result = TextFormatFlags.NoPadding
                                     | TextFormatFlags.NoFullWidthCharacterBreak
                                     | TextFormatFlags.PreserveGraphicsTranslateTransform
                                     | TextFormatFlags.PreserveGraphicsClipping
                                     | TextFormatFlags.TextBoxControl
                                     | TextFormatFlags.ExpandTabs;
            if (_useEndEllipsis)
                result |= TextFormatFlags.EndEllipsis;
            if (!_showMnemonic)
                if (_hideMnemonic)
                    result |= TextFormatFlags.HidePrefix;
                else
                    result |= TextFormatFlags.NoPrefix;
            if (_right2Left)
                result = result | TextFormatFlags.RightToLeft;
            if (!_multiline)
                result = result | TextFormatFlags.SingleLine;
            else
            {
                if (!_noWrap)
                    result = result | TextFormatFlags.WordBreak;
            }
            return result;
        }
        public TextFormatFlags GetTextFormatFlags()
        {
            TextFormatFlags result = CreateTextFormatWithoutAlignment();

            switch (_alignment)
            {
                case System.Drawing.ContentAlignment.BottomLeft:
                case System.Drawing.ContentAlignment.MiddleLeft:
                case System.Drawing.ContentAlignment.TopLeft:
                    result = result | TextFormatFlags.Left;
                    break;
                case System.Drawing.ContentAlignment.BottomCenter:
                case System.Drawing.ContentAlignment.MiddleCenter:
                case System.Drawing.ContentAlignment.TopCenter:
                    result = result | TextFormatFlags.HorizontalCenter;
                    break;
                case System.Drawing.ContentAlignment.BottomRight:
                case System.Drawing.ContentAlignment.MiddleRight:
                case System.Drawing.ContentAlignment.TopRight:
                    result = result | TextFormatFlags.Right;
                    break;
                default:
                    throw new Error.DidNotAnticipateThis();
            }


            switch (_alignment)
            {
                case System.Drawing.ContentAlignment.TopRight:
                case System.Drawing.ContentAlignment.TopLeft:
                case System.Drawing.ContentAlignment.TopCenter:
                    result = result | TextFormatFlags.Top;
                    break;
                case System.Drawing.ContentAlignment.MiddleCenter:
                case System.Drawing.ContentAlignment.MiddleLeft:
                case System.Drawing.ContentAlignment.MiddleRight:
                    result = result | TextFormatFlags.VerticalCenter;
                    break;
                case System.Drawing.ContentAlignment.BottomCenter:
                case System.Drawing.ContentAlignment.BottomLeft:
                case System.Drawing.ContentAlignment.BottomRight:
                    result = result | TextFormatFlags.Bottom;
                    break;
                default:
                    throw new Error.DidNotAnticipateThis();
            }




            return result;

        }

        public bool Multiline
        {
            get { return _multiline; }
        }

        public bool RightToLeft
        {
            get { return _right2Left; }
        }
    }
}