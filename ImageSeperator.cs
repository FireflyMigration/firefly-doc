using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;

namespace Firefly.Box.UI
{
    public enum ButtonState
    {
        Normal=3,
        FormsDefaultButton=5,
        Focused=0,
        Hovered=4,
        Clicked=1,
        Disabled=2

    }
    public enum ImageButtonImageStructure
    {
        /// <summary>
        /// The image has four sections: Focused, Clicked, Disabled, Normal
        /// </summary>
        Basic=4,
        /// <summary>
        /// The image has five sections: Focused, Clicked, Disabled, Normal, Hover
        /// </summary>
        Hover=5,
        /// <summary>
        /// The image has five sections: Focused, Clicked, Disabled, Normal, Hover, Forms default button
        /// </summary>
        FormsDefaultButton=6
        
    }
    class ImageSeparator : IDisposable
    {
        System.Collections.Generic.Dictionary<string, Bitmap[]> _bitmapCache = new Dictionary<string, Bitmap[]>();

        Func<string, Image> _getImage;
        public ImageButtonImageStructure ImageButtonImageStructure= ImageButtonImageStructure.Basic;

        public ImageSeparator(Func<string, Image> getImage)
        {
            _getImage = getImage;
        }

        public Bitmap GetButtonImage(string path, ButtonState state, Size scaleImageToSize)
        {
            int index = (int)state;
            var a = GetImages(path, delegate(int imageWidth) { return (int)ImageButtonImageStructure; }, scaleImageToSize);
            if (a.Length > index)
                return a[(int)state];
            if (a.Length > 0)
                return a[a.Length - 1];
            return null;
        }

        delegate int GetImagesCountDelegate(int imageWidth);

        public Bitmap[] GetTabImages(string value, Size scaleImageToSize)
        {
            return GetImages(value, delegate(int imageWidth) { return (int)Math.Round((double)imageWidth / (double)scaleImageToSize.Width); }, scaleImageToSize);
        }

        public bool LoadButtonImageAndReturnTrueIfSucceeded(string path, Size scaleImageToSize)
        {
            return GetImages(path, delegate(int imageWidth) { return (int)ImageButtonImageStructure; }, scaleImageToSize).Length > 0;
        }

        Bitmap[] GetImages(string value, GetImagesCountDelegate getImagesCount, Size scaleImageToSize)
        {
            Bitmap[] images;
            var s = scaleImageToSize;
            if (s.Width <= 0) s.Width = 1;
            if (s.Height <= 0) s.Height = 1;
            if (!_bitmapCache.TryGetValue(value, out images) || (images.Length > 0 && images[0].Size != s))
            {
                Image sourceImage = _getImage(value);
                if (sourceImage == null)
                    return new Bitmap[0];
                var imageCount = getImagesCount(sourceImage.Width);
                var newImages = new Bitmap[imageCount];
                var sourceWidth = (int)Math.Floor((float)sourceImage.Width / imageCount);
                for (int i = 0; i < imageCount; i++)
                {
                    int left = sourceWidth*i;
                    var b = new Bitmap(s.Width, s.Height);
                    var g = System.Drawing.Graphics.FromImage(b);
                    g.DrawImage(sourceImage, new Rectangle(0, 0, b.Width, b.Height),
                                left, 0, Math.Min(sourceImage.Width - left, sourceWidth), 
                                sourceImage.Height, GraphicsUnit.Pixel);
                    newImages[i] = b;
                    g.Dispose();
                }
                if (images != null)
                {
                    foreach (var i in images)
                        i.Dispose();
                }
                _bitmapCache[value] = newImages;
                return newImages;
            }
            return images;
        }

        public void Dispose()
        {
            foreach (KeyValuePair<string, Bitmap[]> pair in _bitmapCache)
            {
                foreach (Bitmap bitmap in pair.Value)
                {
                    bitmap.Dispose();
                }
            }
        }
    }
}
