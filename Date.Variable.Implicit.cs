using System;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Testing;
using WizardOfOz.Witch;
using WizardOfOz.Witch.Types;
using Firefly.Box.Data.DataAccess;

namespace Firefly.Box.Data
{
    public partial class DateColumn 
    {
        public static implicit operator Date(DateColumn column)
        {
            if (ReferenceEquals(column, null))
                return null;
            return column.Value;
        }
        public static implicit operator DateTime(DateColumn column)
        {
            return column.Value;
        }
        public static Date operator +(Number days,DateColumn date)
        {
            if (object.ReferenceEquals(date, null) || object.ReferenceEquals(days, null))
                return null;
            return date.Value + days;
        }
        public static Date operator +(DateColumn date, Number days)
        {
            if (object.ReferenceEquals(date, null) || object.ReferenceEquals(days, null))
                return null;
            return date.Value + days;
        }
        public static Date operator -(DateColumn date, Number days)
        {
            if (object.ReferenceEquals(date, null) || object.ReferenceEquals(days, null))
                return null;
            return date.Value - days;
        }
        public static Number operator -(DateColumn a,DateColumn b)
        {
            if (object.ReferenceEquals(a, null) || object.ReferenceEquals(b, null))
                return null;
            return a.Value - b.Value;
        }
        Bool _isDateTime = null;
        internal bool IsDateTime()
        {
            if (_isDateTime != null)
                return _isDateTime;
            var dtc = new DateTimeCheckFilterItemSaver();
            Storage.SaveTo(new Box.Date(1976, 6, 16),dtc);
            _isDateTime = dtc.hasDateTime;
            return _isDateTime;
                    
        }
    }
}
