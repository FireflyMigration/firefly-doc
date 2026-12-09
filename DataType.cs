using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box;
using Firefly.Box.Advanced;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.Advanced
{
    /// <summary>
    /// The base type of any type in Firefly.Box
    /// </summary>
    [Firefly.Box.UI.Advanced.IsData]
    public abstract class DataTypeBase : IComparable,IFormattable
    {
        internal DataTypeBase()
        {
        }
        internal abstract DataType GetDataType();

        public abstract int CompareTo(object obj);
        internal class ToStringDoc:Doc.DocumentationAttribute
        {
            protected override void DocumentMethod(Firefly.Box.Doc.DocumentItem item, System.Reflection.MethodBase method, Firefly.Box.Doc.SpecialMethodTools tools)
            {
                
                    item.SetSummary(
                        "Returns a {0} that represents the {1}."+(method.GetParameters().Length>0? " The result string is formatted using the format provided in the <paramref name=\"format\"/> parameter.":"")
                        , typeof (System.String),
                        method.GetParameters().Length == 2 ? "value specified in <par_0/>" : "current <This/>");
                    tools.Param("format", "The required format for the result string.");
                    tools.Param(0, "The value to translate to string");
                
            }
        }
        [ToStringDoc]
        public abstract string ToString(string format);

        public virtual string ToString(string format, IFormatProvider formatProvider)
        {
            return ToString(format);
        }
    }
}
namespace WizardOfOz.Witch.Types
{
    interface DisplaysImage
    {
        void DisplayOn(ImageUser user);
    }

    class NullDisplaysImage : DisplaysImage
    {
        public static NullDisplaysImage Instance = new NullDisplaysImage();

        NullDisplaysImage()
        {
            
        }
        public void DisplayOn(ImageUser user)
        {
            user.SetImagePath("");
        }
    }

    interface DataType : System.IComparable
    {
        object ConvertTo(Type type);
        string ToString(string format);
        bool AreYouAnInputRangeThatFits(DataType data, bool secondPass, bool forListSource);
        void DisplayOn(DataDisplayer display, string usingThisFormat);
        bool IsSpecialNullValue();
    }

    interface ButtonSource 
    {
        void DisplayImageOn(ImageUser user);
        void DisplayOn(DataDisplayer display, string usingThisFormat);
    }
    class TextButtonSource : ButtonSource, IComparable
    {
        Text _value;

        public TextButtonSource(Text value)
        {
            _value = value ?? string.Empty;
        }

        public void DisplayImageOn(ImageUser user)
        {
            user.SetImagePath(_value);
        }

        public void DisplayOn(DataDisplayer display, string usingThisFormat)
        {
            ((DataType)_value).DisplayOn(display, usingThisFormat);
        }

        public int CompareTo(object obj)
        {
            var x = obj as TextButtonSource;
            return x == null ? 1 : Comparer.Compare(_value, x._value);
        }
    }

    interface ImageUser
    {
        void SetImagePath(string path);
        void NoImageToDisplay();
        void SetImageBytes(byte[] image);
    }
    class ImageUserThatFiltersRepeatingValuesAndTranslatesPath : ImageUser
    {
        ImageUser _original;

        public ImageUserThatFiltersRepeatingValuesAndTranslatesPath(ImageUser original)
        {
            _original = original;
        }

        string _lastValue = null;

        public void SetImagePath(string path)
        {
            if (string.IsNullOrEmpty(path))
                NoImageToDisplay();
            else
            {
                if (_lastValue == path)
                    return;
                _lastValue = path;
                string currentImagePath = path;
                if (string.IsNullOrEmpty(currentImagePath))
                    NoImageToDisplay();
                else
                    _original.SetImagePath(currentImagePath);
            }
        }

        public void NoImageToDisplay()
        {
            _lastValue = null;
            _lastImage = null;
            _original.NoImageToDisplay();
        }

        byte[] _lastImage;
        public void SetImageBytes(byte[] image)
        {
            if (image == null || image.Length == 0)
            {
                NoImageToDisplay();
                return;
            }

            if (_lastImage!=null&&image!=null&& _lastImage.Length==image.Length)
                {
                    bool same = true;
                    for (int i = 0; i < _lastImage.Length; i++)
                    {
                        if (_lastImage[i]!=image[i])
                        {
                            same = false;
                            break;
                        }
                    }
                    if (same)
                    {
                        return;
                    }
                }
            _original.SetImageBytes(image);
            _lastImage = image;
            _lastValue = null;
            
        }
    }
    
}

    


