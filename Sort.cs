using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using Firefly.Box;
using Firefly.Box.Advanced;
using Firefly.Box.Data;
using Firefly.Box.Data.Advanced;
using WizardOfOz.Witch.DataAccess;
using WizardOfOz.Witch.Types;

namespace Firefly.Box.Advanced
{
    public class SortSegmentCollection : IEnumerable<SortSegment>
    {
        List<SortSegment> _segments = new List<SortSegment>();
        public SortSegment this[int index] { get { return _segments[index]; } }
        public int Count
        {
            get { return _segments.Count; }
        }

        public bool Contains(SortSegment segment)
        {
            return _segments.Contains(segment);
        }
        public bool Contains(ColumnBase column)
        {
            foreach (var segment in _segments)
            {
                if (segment.Column == column)
                    return true;
            }
            return false;
        }
        public void Add(params ColumnBase[] columns)
        {
            foreach (var column in columns)
            {
                Add(column, SortDirection.Ascending);
            }
        }
        public void Add(ColumnBase column, SortDirection direction)
        {
            _segments.Add(new SortSegment(column, direction));
        }
        public void Add(SortSegment segment)
        {
            _segments.Add(segment);
        }

        public IEnumerator<SortSegment> GetEnumerator()
        {
            return _segments.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return _segments.GetEnumerator();
        }
        public void Clear()
        {
            _segments.Clear();
        }

        public void Insert(int index, SortSegment sortSegment)
        {
            _segments.Insert(index, sortSegment);
        }
    }
}

namespace Firefly.Box
{
    /// <summary>
    /// Specifies the direction in which to sort rows.
    /// </summary>
    public enum SortDirection
    {
        /// <summary>
        /// Sort from smallest to largest. For example, from A to Z.
        /// </summary>
        Ascending,
        /// <summary>
        /// Sort from largest to smallest. For example, from Z to A.
        /// </summary>
        Descending
    }
    /// <summary>
    /// Represents a definition of how to sort rows
    /// </summary>
    /// <MYEXAMPLE code="DemoOrderBy"></MYEXAMPLE>
    //[DebuggerTypeProxy(typeof(SortForDebugger))]
    [DebuggerDisplay("{ToDebugString()}")]
    public class Sort
    {
        string _caption;
        bool _unique = false;


        public Sort(params ColumnBase[] columns)
        {
            _unique = false;
            Segments.Add(columns);
            string caption = "";
            bool first = true;
            foreach (ColumnBase columnBase in columns)
            {
                if (first)
                    first = false;
                else
                    caption += ",";
                caption += columnBase.Caption;
            }
            _caption = caption;
        }
        public void Clear()
        {
            Segments.Clear();
        }
        public virtual Sort Clone()
        {
            var result = new Sort();
            PopulateClone(result);
            return result;
        }
        internal Sort CreateReversedSortBySegment()
        {
            var result = new Sort();
            foreach (SortSegment column in this.Segments)
            {
                result.Segments.Add(column.Column, column.Direction == SortDirection.Descending ? SortDirection.Ascending : SortDirection.Descending);
            }
            return result;
        }
        protected virtual void PopulateClone(Sort result)
        {
            foreach (var column in this.Segments)
            {
                result.Segments.Add(column.Column, column.Direction);
            }
            result.Reversed = this.Reversed;
            result.Unique = this.Unique;
        }

        [Doc.PropertyDocumentation(" the {1} {0}s", typeof(SortSegment), typeof(Sort))]
        public SortSegmentCollection Segments
        {
            get { return _sortColumns; }
        }

        SortSegmentCollection _sortColumns = new SortSegmentCollection();


        public void Add(params ColumnBase[] columns)
        {
            foreach (var column in columns)
            {
                Add(column, SortDirection.Ascending);
            }
        }
        public void Add(ColumnBase column, SortDirection direction)
        {
            Segments.Add(column, direction);
        }
        public void Add(SortSegment segment)
        {
            Segments.Add(segment);
        }


        public string Caption
        {
            get { return _caption; }
            set { _caption = value; }
        }
        string _name;
        public string Name
        {
            get { return _name; }
            set
            {
                _name = value;
                if (string.IsNullOrEmpty(Caption))
                    Caption = value;
            }
        }

        [Doc.PropertyDocumentation("if the combination of columns represent a unique row")]
        public bool Unique
        {
            get { return _unique; }
            set { _unique = value; }
        }

        bool _reveresed = false;

        [Doc.PropertyDocumentation("wether to reverse the order of the rows returned by the task",
            CodeSample = "ReversedSort")]
        public bool Reversed
        {
            get { return _reveresed; }
            set { _reveresed = value; }
        }




        [Obfuscation]
        string ToDebugString()
        {
            if (_sortColumns.Count == 0)
                return "none";
            else
            {
                string caption = Caption;
                if (caption == null || caption.Length == 0)
                {
                    caption = "(";
                    foreach (SortSegment column in _sortColumns)
                    {
                        if (caption.Length > 1)
                            caption += ", ";
                        caption += column.ToString();
                    }
                    caption += ")";
                }
                return string.Format("{0}, {1}, Count = {2}",
                                     caption, Unique ? "Unique" : "Non-Unique", _sortColumns.Count);
            }
        }
        public override string ToString()
        {
            return ToDebugString();
        }


        internal void AppendSortToCommand(Action<string> setResult, IdentifierProvider identifierProvider, bool reverseActualOrderByOnReverse)
        {
            bool first = true;
            var result = new StringBuilder();
            foreach (var segment in Segments)
            {
                if (identifierProvider.Contains(segment.Column))
                {

                    if (first)
                    {

                        first = false;
                    }
                    else
                    {
                        result.Append(", ");
                    }
                    result.Append("["+segment.Column.Name+"]");
                    if (Reversed && reverseActualOrderByOnReverse)
                        result.Append((segment.Direction == SortDirection.Ascending ? " desc " : " asc "));
                    else
                        result.Append((segment.Direction == SortDirection.Descending ? " desc " : " asc "));

                };
            }
            if (!first)
                setResult(result.ToString());
        }


    }

    /// <summary>
    /// Represents a segment in a <see cref="Sort"/>
    /// </summary>
    /// <MYEXAMPLE code="DemoOrderBy"></MYEXAMPLE>
    /// <MYEXAMPLE code="ReversedSort"></MYEXAMPLE>
    public class SortSegment
    {
        ColumnBase _Column;
        SortDirection _direction;

        /// <summary>
        /// Gets the <ReturnType/> of this <This/>
        /// </summary>
        public ColumnBase Column
        {
            get { return _Column; }
        }
        [Doc.PropertyDocumentation("the <this/>'s direction")]
        public SortDirection Direction
        {
            get { return _direction; }
        }

        public SortSegment(ColumnBase column, SortDirection direction)
        {
            _Column = column;
            _direction = direction;
        }



        internal void ApplyReverseTo(Sort result)
        {
            result.Segments.Add(new SortSegment(_Column, _direction == SortDirection.Descending ? SortDirection.Ascending : SortDirection.Descending));
        }



        public override string ToString()
        {
            return _Column.Caption + " - " + (_direction == SortDirection.Descending ? "Descending" : "Ascending");
        }
    }
}
