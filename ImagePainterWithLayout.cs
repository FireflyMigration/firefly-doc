using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Security.Cryptography;
using System.Windows.Forms.VisualStyles;
using WizardOfOz.Witch.Printing;

namespace Firefly.Box.UI
{
    class ImagePainterWithLayout
    {
        System.Drawing.Image _image;
        ImageLayout _imageLayout;
        System.Drawing.Rectangle _area;
        bool _clipTop;
        IPrinterWriter _w;
        bool _isPrinting = false;
        bool _gdiPlusRendering;

        public ImagePainterWithLayout(Image image, ImageLayout imageLayout, Rectangle area, bool clipTop, IPrinterWriter w, bool isPrinting, bool gdiPlusRendering)
        {
            _isPrinting = isPrinting;
            _gdiPlusRendering = gdiPlusRendering;
            _image = image;
            _imageLayout = imageLayout;
            _area = area;
            _clipTop = clipTop;
            _w = w;
        }

        public void Paint()
        {
            lock (_image)
            {
                Size imageSize = _image.Size;
                if (_isPrinting)
                {
                    imageSize = new Size(imageSize.Width * 96 / 100, imageSize.Height * 96 / 100);
                }

                if (imageSize.Width == 0 || imageSize.Height == 0 || _area.Width == 0 || _area.Height == 0)
                    return;

                float imageWidth = imageSize.Width, imageHeight = imageSize.Height;

                Action<RectangleF> paint =
                    delegate(RectangleF obj)
                    {
                        lock (_image)
                        {
                            Rectangle src = new Rectangle(Point.Empty, _image.Size);
                            Rectangle dest = Rectangle.Truncate(obj);

                            if (!_area.IntersectsWith(dest)) return;
                            Rectangle intersection = _area;
                            intersection.Intersect(dest);

                            if (intersection != dest)
                            {
                                float widthRatio = (float)dest.Width / src.Width;
                                float heightRatio = (float)dest.Height / src.Height;

                                src.X += (int)Math.Round((intersection.X - dest.X) / widthRatio);
                                src.Width = (int)Math.Round(intersection.Width / widthRatio);
                                src.Y += (int)Math.Round((intersection.Y - dest.Y) / heightRatio);
                                src.Height = (int)Math.Round(intersection.Height / heightRatio);

                                if (src.Width == 0 && intersection.Width > 0) src.Width = 1;
                                if (src.Height == 0 && intersection.Height > 0) src.Height = 1;

                                dest = intersection;
                            }

                            _w.DoInAdvanced(_gdiPlusRendering && (src.Width != dest.Width || src.Height != dest.Height) && !(dest.Width / src.Width > 20 || dest.Height / src.Height > 20),
                                items => items.DrawGDIOnly(
                                    graphics =>
                                    {
                                        
                                        graphics.SmoothingMode = SmoothingMode.HighQuality;
                                        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                                        
                                        graphics.DrawImage(_image, dest, src, GraphicsUnit.Pixel);
                                    }),
                                () => _w.DrawImage(_image, src, dest));
                        }
                    };

                switch (_imageLayout)
                {
                    case UI.ImageLayout.None:
                        var targetY = (float)_area.Y;
                        if (imageHeight > _area.Height && _clipTop)
                            targetY -= imageHeight - _area.Height;
                        paint(new RectangleF(_area.X, targetY, imageWidth, imageHeight));
                        break;
                    case UI.ImageLayout.Tile:
                        lock (_image)
                        {
                            _w.DrawImageTiled(_image, new Rectangle(Point.Empty, _image.Size), _area);
                        }
                        break;
                    case UI.ImageLayout.Stretch:
                        paint(_area);
                        break;
                    case UI.ImageLayout.ScaleToFill:
                        {
                            if (imageWidth / imageHeight > (float)_area.Width / _area.Height)
                                paint(new RectangleF(_area.X, _area.Y,
                                                     _area.Height * imageWidth / imageHeight,
                                                     _area.Height));
                            else
                                paint(new RectangleF(_area.X, _area.Y,
                                                     _area.Width,
                                                     _area.Width * imageHeight / imageWidth));


                        }
                        break;
                    case UI.ImageLayout.ScaleToFit:
                        {
                            if (imageWidth / imageHeight < (float)_area.Width / _area.Height)
                                paint(new RectangleF(_area.X, _area.Y,
                                                     _area.Height * imageWidth / imageHeight,
                                                     _area.Height));
                            else
                                paint(new RectangleF(_area.X, _area.Y,
                                                     _area.Width,
                                                     _area.Width * imageHeight / imageWidth));

                        }
                        break;
                    default:
                        break;
                }
            }
        }
    }
}
