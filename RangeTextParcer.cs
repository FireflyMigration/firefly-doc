using System;
using System.Collections.Generic;
using System.Text;

namespace WizardOfOz.Witch.Types
{
    interface RangeTextParserClient
    {
        void Add(string value, bool startsWithSlashSpace);
        void Add(string fromValue, string toValue);
    }
    static class RangeTextParser
    {
        class myRangeTextParserClient : RangeTextParserClient
        {
            public List<string> Result = new List<string>();



            public void Add(string value, bool startsWithSlashSpace)
            {
                if (Result != null)
                    Result.Add(value);
            }

            public void Add(string fromValue, string toValue)
            {
                Result = null;
            }
        }
        public static void Parse(string rangeString, System.Action<IEnumerable<string>> addTo)
        {
            var x = new myRangeTextParserClient();
            Parse(rangeString, x, false);
            if (x.Result != null)
                addTo(x.Result);
        }
        public static void ParseAndIgnoreRange(string rangeString, System.Action<IEnumerable<string>> addTo)
        {
            var x = new myRangeTextParserClient();
            Parse(rangeString, x, true);
            if (x.Result != null)
                addTo(x.Result);
        }
        public static void Parse(string rangeString, RangeTextParserClient client, bool ignoreRange)
        {
            if (rangeString == null)
                return;
            StringBuilder fromValue = new StringBuilder();
            StringBuilder a = new StringBuilder();
            bool afterSeparator = false;
            bool isRange = false;
            bool startsWithSlashAndSpace = false;
            using (System.IO.StringReader sr = new System.IO.StringReader(rangeString))
            {
                int c;
                while ((c = sr.Read()) != -1)
                {
                    switch (c)
                    {
                        case ',':
                            {
                                if (isRange)
                                    client.Add(fromValue.ToString(), a.ToString());
                                else
                                    client.Add(a.ToString(), startsWithSlashAndSpace);
                                isRange = false;
                                startsWithSlashAndSpace = false;
                                fromValue = new StringBuilder();
                                a = new StringBuilder();
                                afterSeparator = true;
                            }
                            break;

                        case '-':
                            if (!ignoreRange)
                            {

                                fromValue = a;
                                a = new StringBuilder();
                                isRange = true;
                            }
                            else
                                a.Append((char)c);
                            break;
                        case '\\':
                            afterSeparator = false;
                            int i = sr.Read();
                            if (i > 0)
                            {
                                if (i == ' ' && a.Length == 0)
                                    startsWithSlashAndSpace = true;
                                a.Append((char)i);

                            }
                            else
                                a.Append(" ");
                            break;
                        case ' ':
                            if (!afterSeparator)
                                a.Append((char)c);
                            break;
                        default:
                            afterSeparator = false;
                            a.Append((char)c);
                            break;
                    }
                }
            }
            if (a.Length != 0 || afterSeparator)
            {
                if (isRange)
                    client.Add(fromValue.ToString(), a.ToString());
                else
                    client.Add(a.ToString(), startsWithSlashAndSpace);
            }
        }
    }
}
