using System;
using System.Collections.Generic;
using System.Text;

namespace WizardOfOz.Witch.Types
{
    class SeperatedString
    {
        StringBuilder _string = new StringBuilder();
        string _separator;
        bool _started = false;
        public SeperatedString(string separator)
        {
            _separator = separator;
        }
        public SeperatedString() : this(", ")
        {
        }
        public void Add(string s)
        {
            if (_started) 
                _string.Append(_separator);
            else
            _started = true;
            _string.Append(s);
        }
        public override string ToString()
        {
            return _string.ToString();
        }
        public static implicit operator string(SeperatedString s)
        {
            return s._string.ToString() ;
        }
        
    }
}
