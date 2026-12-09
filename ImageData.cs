using System;
using System.CodeDom;
using System.ComponentModel;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.UI.Advanced;
using WizardOfOz.Witch.Types;
using WizardOfOz.Witch.UI.Designer;
using TextColumn=Firefly.Box.Data.TextColumn;

namespace Firefly.Box.UI.Advanced
{
    /// <summary>
    /// Represents an image source. Used to bind properties and references to a <see cref="PictureBox"/>'s <see cref="PictureBox.Data"/> property
    /// </summary>
    [System.ComponentModel.DefaultValue(null)]
    [WizardOfOz.Witch.UI.Designer.DataCategory]
#if NET6_0_OR_GREATER
    [Editor(nameof(ImageSourceDesigner), typeof(System.Drawing.Design.UITypeEditor))]
#else
    [Editor(typeof(ImageSourceDesigner), typeof(System.Drawing.Design.UITypeEditor))]
#endif
    [ControlDataType(typeof(ImageSourceForDesigner))]
    public class ImageData : ControlData
    {
        Func<DisplaysImage> _getImageProvider = delegate { return NullDisplaysImage.Instance; };

        public ImageData(ByteArrayColumn column)
            : base(column)
        {
            _getImageProvider = () => new DisplaysImageUsingBytes(column.Value);
        }
        public ImageData(TextColumn column)
            : base(column)
        {
            _getImageProvider = () => new DisplaysImageUsingPath(column.Value);
        }
        public ImageData(System.Func<Text> expression)
        {
            _getImageProvider = () => new DisplaysImageUsingPath(expression());
        }
        public static ImageData FromText(Func<Text> expression)
        {
            return new ImageData(expression);
        }
        public static ImageData FromByteArray(Func<byte[]> expresion)
        {
            return new ImageData(() => new DisplaysImageUsingBytes(expresion()));
        }


        ImageData(Func<DisplaysImage> getImageProvider)
        {
            _getImageProvider = getImageProvider;
        }
        internal class ImageSourceForDesigner : ImageData, DesignerControlData
        {
            DesignerValueHelper _helper;

            public ImageSourceForDesigner(CodeExpression expression)
            {
                _helper = new DesignerValueHelper(expression);

            }

            public override string ToString()
            {
                return _helper.ToString();
            }

            public bool IsNull()
            {
                return _helper.IsNull();
            }

            public void SaveExpressionTo(Action<CodeExpression> saveExpression)
            {
                _helper.SaveExpressionTo(saveExpression);
            }

            public string GetFullPath()
            {
                return _helper.GetFullPath();
            }
        }

        ImageData()
        {
        }

        internal static new ImageData Null = new NullImageSource();



        internal override string StringToDisplay()
        {
            return base.ToString();
        }

        class NullImageSource : ImageData
        {
            public override string ToString()
            {
                return string.Empty;
            }
        }

        internal DisplaysImage GetImageProvider()
        {
            return _getImageProvider();
        }
        public static implicit operator ImageData(ByteArrayColumn column)
        {
            return new ImageData(column);
        }

        
        public static implicit operator ImageData(TextColumn v)
        {
            return new ImageData(v);
        }
        
        internal class ImageSourceDesigner : ControlDataUITypeEditor<ImageData.ImageSourceForDesigner>
        {
            internal override void SelectAndSendTo(SelectTypeHelper selector)
            {
                selector.MethodAsStaticFactoryBasedOnTypeOf(typeof(ImageData), typeof(Text),typeof(byte[]));
                selector.SaveColumnIfTypeMatches(typeof(TextColumn), typeof(ByteArrayColumn));
            }
        }
    }

    class DisplaysImageUsingBytes : DisplaysImage, IComparable
    {
        byte[] _bytes;

        public DisplaysImageUsingBytes(byte[] bytes)
        {
            _bytes = bytes;
        }

        public void DisplayOn(ImageUser user)
        {
            user.SetImageBytes(_bytes);
        }

        public int CompareTo(object obj)
        {
            var x = obj as DisplaysImageUsingBytes;
            return x == null ? 1 : Comparer.Compare(_bytes, x._bytes);
        }
    }

    class DisplaysImageUsingPath : DisplaysImage, IComparable
    {
        string _path;

        public DisplaysImageUsingPath(string path)
        {
            _path = path;
        }

        public void DisplayOn(ImageUser user)
        {
            user.SetImagePath(_path);
        }

        public int CompareTo(object obj)
        {
            var x = obj as DisplaysImageUsingPath;
            return x == null ? 1 : StringComparer.InvariantCultureIgnoreCase.Compare(_path, x._path);
        }
    }
}