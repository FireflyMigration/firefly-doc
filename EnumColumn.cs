using System;
using System.Text;
using Firefly.Box.Data.Advanced;
using Firefly.Box.Data.DataProvider;

namespace Firefly.Box.Data
{
    public class EnumColumn<enumType> : CustomColumnBase<enumType>
    {
        public EnumColumn()
            : this(null)
        {
        }

        public EnumColumn(string name)
            : base(name, default(enumType))
        {
            Init();
        }
        public EnumColumn(string name, string caption)
            : base(name, null, caption, default(enumType))
        {
            Init();
        }
        void Init()
        {
            if (!typeof(enumType).IsEnum)
                throw new InvalidOperationException("enum Type must be an enum");
            var sb = new StringBuilder();
            foreach (var name in System.Enum.GetNames(typeof(enumType)))
            {
                if (sb.Length != 0)
                    sb.Append(", ");
                sb.Append(name);
                if (name.Length > _maxLength)
                    _maxLength = name.Length;
            }
            InputRange = sb.ToString();
        }

        int _maxLength = -1;


        protected override enumType DefaultValueWhenNullIsNotAllowed
        {
            get { return default(enumType); }
        }


        protected override int MaxLength
        {
            get { return _maxLength; }
        }

        protected override void SaveValueToDatabase(enumType value, IValueSaver saver)
        {
            if (ReferenceEquals(value, null))
                saver.SaveNull();
            else
                saver.SaveInt(int.Parse(System.Enum.Format(typeof(enumType), value, "d")));
        }

        protected override enumType LoadFromDatabase(IValueLoader loader)
        {
            if (loader.IsNull())
                return default(enumType);
            return (enumType)System.Enum.Parse(typeof(enumType), loader.GetNumber().ToString());
        }

        protected override string ToString(enumType value)
        {
            return value.ToString();
        }

        protected override enumType Parse(string value)
        {
            try
            {
                return (enumType)System.Enum.Parse(typeof(enumType), value, true);
            }
            catch
            {
                value = value.Trim();
                foreach (var v in System.Enum.GetValues(typeof(enumType)))
                {
                    if (v.ToString().StartsWith(value, StringComparison.InvariantCultureIgnoreCase))
                        return (enumType)v;
                }
                throw;
            }
        }
    }
}