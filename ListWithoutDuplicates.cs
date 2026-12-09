using System;
using System.Collections.Generic;
using WizardOfOz.Witch.DataAccess;

namespace Firefly.Box.Engine
{
    class ListWithoutDuplicates<T>
    {
        List<T> _list = new List<T>();
        HashSet<T> _hashSet;

        public ListWithoutDuplicates(IEqualityComparer<T> comparer)
        {
            _hashSet = new HashSet<T>(comparer);
        }

        public int Count
        {
            get { return _list.Count; }
        }

        public int IndexOf(T item)
        {
            return _list.IndexOf(item);
        }

        public T this[int index]
        {
            get { return _list[index]; }
        }

        public void Clear()
        {
            _list.Clear();
            _hashSet.Clear();
        }

        public void Add(T item)
        {
            if (!TryAdd(item))
                throw new Exception("Duplicated item not allowd");
        }

        public void RemoveAt(int index)
        {
            _hashSet.Remove(_list[index]);
            _list.RemoveAt(index);
        }

        public int FindLastIndex(int startAt, Predicate<T> match)
        {
            return _list.FindLastIndex(startAt, match);
        }

        public int FindIndex(int startAt, Predicate<T> match)
        {
            return _list.FindIndex(startAt, match);
        }

        public bool TryInsert(int index, T item)
        {
            if (_hashSet.Contains(item)) return false;
            _hashSet.Add(item);
            _list.Insert(index, item);
            return true;
        }

        public bool TryAdd(T item)
        {
            if (_hashSet.Contains(item)) return false;
            _hashSet.Add(item);
            _list.Add(item);
            return true;
        }

        public void Insert(int index, T item)
        {
            if (!TryInsert(index, item))
                throw new Exception("Duplicated item not allowd");
        }
    }
}
