using System;
using System.Collections.Generic;
using System.Text;

namespace Firefly.Box.UI
{
    abstract class OurTypeConverter<myType> : System.ComponentModel.TypeConverter
        where myType:class
    {
        public override bool CanConvertTo(System.ComponentModel.ITypeDescriptorContext context, Type destinationType)
        {
            if (destinationType == typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor))
                return true;
            return base.CanConvertTo(context, destinationType);
        }
        
        public override object ConvertTo(System.ComponentModel.ITypeDescriptorContext context,
                System.Globalization.CultureInfo culture, object value, Type destinationType)
        {
            myType sa = value as myType;
            if (destinationType == typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor))
            {
                return CreateInstanceDescriptor(sa);
            }
            if (destinationType == typeof(string)&&sa!=null)
                return GetDescription(sa);
            return base.ConvertTo(context, culture, value, destinationType);
        }
        public override System.ComponentModel.PropertyDescriptorCollection GetProperties(
                System.ComponentModel.ITypeDescriptorContext context, object value, Attribute[] attributes)
        {
            return System.ComponentModel.TypeDescriptor.GetProperties(typeof(myType),
                attributes).Sort(GetSortedPropertiesNames());
        }
        public override bool GetPropertiesSupported(System.ComponentModel.ITypeDescriptorContext context)
        {
            return GetSortedPropertiesNames().Length > 0;
        }
        public override bool GetCreateInstanceSupported(System.ComponentModel.ITypeDescriptorContext context)
        {
            return true;
        }

        protected abstract System.ComponentModel.Design.Serialization.InstanceDescriptor CreateInstanceDescriptor(myType item);
        protected abstract string GetDescription(myType item);
        protected abstract string[] GetSortedPropertiesNames();
        
    }
}
