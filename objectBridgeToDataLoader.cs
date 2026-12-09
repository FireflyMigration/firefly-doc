using System;
using Firefly.Box.Data.DataProvider;
using WizardOfOz.Witch.DataAccess;

namespace Firefly.Box.Data
{
    internal class ObjectBridgeToDataLoader : IValueLoader
    {
        object _value;

        public ObjectBridgeToDataLoader(object value)
        {
            _value = value;
        }

        #region IValueLoader Members

        public bool IsNull()
        {
            return _value == null ||_value==System.DBNull.Value;
        }

        public Number GetNumber()
        {
            return Number.Cast(_value);
        }

        public string GetString()
        {
            var x = _value as string;
            if (x != null)
                return x;
            if (_value == DBNull.Value)
                return null;
            return Text.Cast(_value);
        }

        public DateTime GetDateTime()
        {
            return (DateTime)_value;
        }

        public TimeSpan GetTimeSpan()
        {
            return (TimeSpan) _value;
        }

        public bool GetBoolean()
        {
            return Bool.CastFromDb(_value);
        }

        public byte[] GetByteArray()
        {
            return (byte[]) _value;
        }

        #endregion
    }
}