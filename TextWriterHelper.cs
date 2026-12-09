using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web;
using Firefly.Box.Advanced;
using Firefly.Box.Data;

using Firefly.Box.Printing;
using Firefly.Box.UI;
using WizardOfOz.Witch;
using WizardOfOz.Witch.Engine;
using WizardOfOz.Witch.Engine.Streams;


namespace Firefly.Box.IO
{
    

    internal delegate string ProcessControlData(string s, bool rightToLeft);

    internal delegate string ProcessLine(string s);


    internal class DummyFileWriter : FileWriterBase
    {
        public void CloseAllYourResources()
        {

        }

        public void Write(string s)
        {

        }

        public int Line
        {
            get { return 0; }
        }

        public void WriteWithoutLine(string s)
        {

        }


        
    }

    internal interface FileWriterBase 
    {
        void CloseAllYourResources();
        void Write(string s);
        int Line { get; }
        void WriteWithoutLine(string s);
    }

    
}
