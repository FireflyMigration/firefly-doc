using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using Firefly.Box;
using WizardOfOz.Witch.DataAccess;

namespace Firefly.Box.Data.Advanced
{
    /// <summary>
    /// Represents a <see cref="Sort"/> collection
    /// </summary>
    [DebuggerDisplay("Count = {Count}")]
    [DebuggerTypeProxy(typeof(SortOptionsForDebugger))]
    public class SortCollection : IEnumerable<Sort>
    {
        internal SortCollection()
        {
        }

        class SortOptionsForDebugger
        {
            SortCollection _parent;


            public SortOptionsForDebugger(SortCollection parent)
            {
                _parent = parent;
            }
            [DebuggerBrowsable(DebuggerBrowsableState.RootHidden)]
            [Obfuscation]
            public Sort[] Keys
            {
                get { return _parent._keys.ToArray(); }
            }
        }
        List<Sort> _keys = new List<Sort>();
        /// <summary>
        /// Adds a <see cref="Sort"/> to the collection
        /// </summary>
        /// <param name="orderBy"></param>
        public void Add(params Sort[] orderBy)
        {
            _keys.AddRange(orderBy);
        }
        ///<summary>Returns the <see cref="Sort"/> at the specified <paramref name="index"/></summary>
        /// <param name="index">The index of the <see cref="Sort"/> to be returned</param>
        /// <returns>The <see cref="Sort"/> at the specified <paramref name="index"/></returns>
        public Sort this[int index]
        {
            get
            {
                if (index < 0 || index > _keys.Count) return new Sort();
                return _keys[index];
            }
        }
        /// <summary>
        /// Returns the index of the specified sort
        /// </summary>
        /// <param name="item">the item to look for</param>
        /// <returns>The index for the specified item, or -1 if the item was not found.</returns>
        public int IndexOf(Sort item)
        {
            return _keys.IndexOf(item);
        }

        [Obfuscation]
        public int Count { get { return _keys.Count; } }
        public IEnumerator<Sort> GetEnumerator()
        {
            return _keys.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return _keys.GetEnumerator();
        }

        internal void IncrementalSearchOn(ColumnBase column, Action<Sort> changeOrderBy)
        {
            
            Sort result = null;
            int rank = int.MaxValue;
            foreach (Sort key in _keys)
            {
                if (rank == 0)
                    break;
                int i = 0;
                foreach (var seg in key.Segments)
                {
                    if (seg.Column==column&&i<rank)
                    {
                        rank = i;
                        result = key;
                        continue;
                    }
                    i++;
                }
            }
            if (result!=null)
                changeOrderBy(result);
        }

        public void Clear()
        { 
            _keys.Clear();
        }
    }
}