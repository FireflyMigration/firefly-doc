using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using Firefly.Box.Advanced;
using Firefly.Box.Data.Advanced;
using Firefly.Box.UI.Advanced;
using Firefly.Box.UI.Designer;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Printing;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.UI
{
    /// <summary>
    /// Represents a Windows picture box control for displaying an image.
    /// </summary>
    [System.ComponentModel.ToolboxItem(true)]
    [ToolboxBitmap(typeof(System.Windows.Forms.PictureBox))]
#if NET6_0_OR_GREATER
    [System.ComponentModel.Designer(nameof(PictureBox.ImageDesigner))]
#else
    [System.ComponentModel.Designer(typeof(PictureBox.ImageDesigner))]
#endif
    public class PictureBox : InputControlBase
    {
        class ImageDesigner : InputControlDataDesigner
        {
            public override void BuildDesigner(IDesignerBuilder builder)
            {
                base.BuildDesigner(builder);
                PictureBox.BuildDesigner(builder);
            }
        }

        internal static void BuildDesigner(IDesignerBuilder builder)
        {
            builder.AddProperty("ImageLocation", "ImageLocation");
        }

        ImageUser _myImageUser;

        protected virtual Image GetImage(string imageLocation)
        {
            var ms = new MemoryStream(File.ReadAllBytes(imageLocation));
                return Image.FromStream(ms);
            return Image.FromStream(new MemoryStream(File.ReadAllBytes(imageLocation)));
        }

        internal override bool _IsSelectable()
        {
            return true;
        }

        public bool GdiPlusRendering { get; set; }

        class myImageUser : ImageUser
        {
            PictureBox _parent;

            public myImageUser(PictureBox parent)
            {
                _parent = parent;
            }

            public void SetImagePath(string path)
            {

                _parent.SetPrint(
                    delegate(Action<PrintableItemDelegate> paint, PaintingHelper paintingHelper)
                    {
                        try
                        {
                            Image image;
                            if (!_parent._imageCache.TryGetValue(path, out image))
                            {
                                image = _parent.GetImage(path);
                                if (image != null)
                                    _parent._imageCache.Add(path, image);

                            }
                            if (image == null)
                                NoImageToDisplay();
                            else
                                SetPrintDelegateToPrintOfImage(image, path.ToUpper(CultureInfo.InvariantCulture).EndsWith("BMP"));
                        }
                        catch
                        {
                            NoImageToDisplay();
                        }

                        _parent._print(paint, paintingHelper);

                    });
                ;
            }

            Image _cachePrintedImage, _cachedPrintedSourceImage;


            void SetPrintDelegateToPrintOfImage(System.Drawing.Image image, bool isBitmap)
            {
                _parent.SetPrint(
                    delegate(Action<PrintableItemDelegate> paint1, PaintingHelper paintingHelper)
                    {
                        BorderAnd3dDrawer border = _parent.GetBorderDrawer(paintingHelper);

                        paint1(
                            delegate(IPrinterWriter w, Rectangle area)
                            {
                                border.DrawStyleBorder(w, area);
                                area = border.FitRectangleAcordingToBorderAndStyle(
                                    new ForRectangleFittingPrinterWriterAdapter(w), area);

                                Action<Image> paint = i => new ImagePainterWithLayout(i, _parent._imageLayout, area, !_parent.ClipBottom && (!_parent.ClipBottomOfNonBitmapImages || isBitmap), w, _parent._IsPrinting(), _parent.GdiPlusRendering).Paint();

                                if (_parent.DesignMode && paintingHelper.GetColor().BackColor != Color.Transparent)
                                {
                                    if (_cachedPrintedSourceImage == image)
                                    {
                                        paint(_cachePrintedImage);
                                    }
                                    else
                                    {
                                        _cachedPrintedSourceImage = image;
                                        _cachePrintedImage = new System.Drawing.Bitmap(image.Width, image.Height);
                                        var bmpGraphics = (Graphics)null;
                                        try
                                        {
                                            bmpGraphics = Graphics.FromImage(_cachePrintedImage);
                                            bmpGraphics.Clear(paintingHelper.GetColor().BackColor);
                                            bmpGraphics.DrawImage(image, 0, 0, _cachePrintedImage.Width,
                                                                  _cachePrintedImage.Height);
                                        }
                                        finally
                                        {
                                            if (bmpGraphics != null)
                                                bmpGraphics.Dispose();
                                        }
                                        paint(_cachePrintedImage);
                                    }
                                }
                                else
                                {
                                    border.DrawBackgroundColor(w, area);
                                    paint(image);
                                }
                            });
                    });
            }

            public void NoImageToDisplay()
            {

                _parent.SetPrint(

                    delegate(Action<PrintableItemDelegate> paint, PaintingHelper paintingHelper)
                    {
                        BorderAnd3dDrawer border = _parent.GetBorderDrawer(paintingHelper);

                        paint(
                            delegate(IPrinterWriter w, Rectangle area)
                            {
                                border.DrawBackgroundColor(w, area);
                                border.DrawStyleBorder(w, area);

                                if (_parent.DesignMode)
                                {
                                    _parent.GetTextDrawer("Image(" +
                                                          (_parent._data == ImageData.Null
                                                               ?
                                                           _parent.ImageLocation
                                                               :
                                                           _parent._data.ToString()) + ")", paintingHelper).DrawText(w, area);
                                }
                            });

                    });
            }

            public void SetImageBytes(byte[] imageBytes)
            {
                _parent.SetPrint(
                    delegate(Action<PrintableItemDelegate> paint, PaintingHelper paintingHelper)
                    {
                        try
                        {
                            Image image;

                            var m = new MemoryStream(imageBytes);
                            image = System.Drawing.Image.FromStream(m);

                            SetPrintDelegateToPrintOfImage(image, true);
                        }
                        catch
                        {
                            NoImageToDisplay();
                        }
                        _parent._print(paint, paintingHelper);
                    });
                ;
            }
        }

        public static bool ConvertPrintedImagesToBitmap;

        internal void _SetImageUser(ImageUser user)
        {
            _myImageUser = new ImageUserThatFiltersRepeatingValuesAndTranslatesPath(user);
        }

        LimitedDictionary<string, Image> _imageCache =
            new LimitedDictionary<string, Image>(10);

        public PictureBox()
        {
            _SetImageUser(new myImageUser(this));
            _myImageUser.NoImageToDisplay();
            _dataMonitor = new DataRecomputeMonitor<DisplaysImage>(
                delegate(DisplaysImage obj)
                {
                    _lastDisplayForTesting = obj;
                    DoInvalidate();
                }, NullDisplaysImage.Instance);
            ImageLocation = null;

        }
        

        DisplaysImage _lastDisplayForTesting;

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && !_IsPrinting())
            {
                foreach (Image image in _imageCache.Values)
                {
                    image.Dispose();
                }
            }
        }


        protected override void OnPaint(System.Windows.Forms.PaintEventArgs e)
        {
            base.OnPaint(e);
            if (DesignMode)
            {
                using (Brush brush = new SolidBrush(SystemColors.ControlDark))
                {
                    using (Pen pen = new Pen(brush))
                    {
                        pen.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
                        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                    }
                }
            }
        }

        Print _print = delegate { };

        delegate void Print(Action<PrintableItemDelegate> paint, PaintingHelper paintingHelper);
        void SetPrint(Print print)
        {
            _print = print;
        }

        internal override void _InternalAddItemTo(AdvancedPrinter p, Rectangle a, PaintingHelper paintingHelper)
        {
            _ForceImageUpdate();
            _print(delegate(PrintableItemDelegate obj)
                       {
                           p.Add(a, obj);
                       }, paintingHelper);
        }

        string _imageLocation = "";
        /// <summary>
        /// The path to the filename that contains the image to display in this <This/>
        /// </summary>
        [System.ComponentModel.DefaultValue("")]
        [WizardOfOz.Witch.UI.Designer.AppearanceCategory]
        [Editor(typeof(System.Windows.Forms.Design.FileNameEditor), typeof(System.Drawing.Design.UITypeEditor))]
        public string ImageLocation
        {
            set
            {
                _imageLocation = value ?? "";
                if (_data == ImageData.Null || DesignMode)
                {
                    _dataMonitor.SetValue(_data,
                        delegate()
                        {
                            return new ImageData(delegate { return _imageLocation; }).GetImageProvider();
                        });
                    _dataMonitor.ForceRecalculationAndUpdate();
                }

            }
            get
            {
                return _imageLocation;
            }
        }
        internal override void _BindProperties(WizardOfOz.Witch.UI.PropertyBinder binder)
        {
            binder.BindProperties(_dataMonitor);
            base._BindProperties(binder);
        }

        internal override void RefreshData()
        {
            _dataMonitor.ForceRecalculationAndUpdate();
        }

        ImageLayout _imageLayout;
        [System.ComponentModel.DefaultValue(UI.ImageLayout.None)]
        [WizardOfOz.Witch.UI.Designer.LayoutCategory]
        public ImageLayout ImageLayout
        {
            get { return _imageLayout; }
            set { _imageLayout = value; DoInvalidate(); }
        }
        protected override System.Drawing.Size DefaultSize
        {
            get { return new System.Drawing.Size(100, 50); }
        }
        internal override ControlStyle _GetDefaultControlStyle()
        {
            return ControlStyle.Flat;
        }

        ImageData _data = ImageData.Null;
        DataRecomputeMonitor<DisplaysImage> _dataMonitor;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]

        public ImageData Data
        {
            get
            {
                return _data;
            }
            set
            {
                _data = value ?? ImageData.Null;
                SetData(_data);
                if (!DesignMode)
                    _dataMonitor.SetValue(_data, delegate { return _data.GetImageProvider(); });
            }
        }

        public bool ClipBottomOfNonBitmapImages { get; set; }
        public bool ClipBottom { get; set; }

        internal override void InternalForceRecalculationAndUpdateYourState()
        {
            _dataMonitor.ForceRecalculationAndUpdate();
        }

        internal void _ForceImageUpdate()
        {
            _lastDisplayForTesting.DisplayOn(_myImageUser);
        }

        internal override bool _ShouldExpandOnDoubleClick()
        {
            return true;
        }

        internal override void ClearDefaultData()
        {
            if (_data != ControlData.Null)
                _lastDisplayForTesting = NullDisplaysImage.Instance;
        }

        internal override void YouHaveDataAndRemoveDisplayedDataFromYourControl()
        {
            _lastDisplayForTesting = NullDisplaysImage.Instance;
        }

        public void ReloadImage()
        {
            _imageCache.Clear();
            _SetImageUser(new myImageUser(this));
            DoInvalidate();
        }
    }
}