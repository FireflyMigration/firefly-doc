using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box.Testing;

namespace WizardOfOz.Witch.Types
{
    class FormatReader
    {
        string _format;
        public FormatReader(string format)
        {
            _format = format;
        }
        int _positionInString = 0;
        public int ReadNumber( int minimumValue)
        {
            int result = 0;
            while (char.IsNumber(PeekChar()))
            {
                result = result * 10 + (int)char.GetNumericValue(ReadChar());
                if (result < 0) result= int.MaxValue;
            }
            return System.Math.Max(minimumValue, result);
        }
        public int ReadNumber()
        {
            return ReadNumber(0);
        }
        public bool EndOfFormat { get { return _positionInString == _format.Length; } }
        public char PeekChar()
        {
            if (_positionInString >= _format.Length) return (char)0;
            return _format[_positionInString];
        }
        public bool IsNextCharANumber
        {
            get
            {
                return char.IsDigit(PeekChar());
            }
        }
        public char ReadChar()
        {
            if (_positionInString >= _format.Length) return ' ';
            return _format[_positionInString++];
        }

        public string ReadMetaData()
        {
            string result = "";
            char c;
            while (!EndOfFormat && (c = ReadChar()) != ';')
            {
                result += c;
            }
            return result;
        }


        public int ReadRepeatOf(char c)
        {
            int result = 1;
            while (!EndOfFormat && PeekChar() == c)
            {
                result++;
                ReadChar();
            }
            return result;
        }

        public char WhatNextChar()
        {
            if (_positionInString >= _format.Length) return ' ';
            return _format[_positionInString];
        }
    }
}
