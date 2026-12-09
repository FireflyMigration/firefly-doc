using System;
using System.Collections.Generic;
using System.Text;

namespace WizardOfOz.Witch.UI
{
    interface ToolbarGroupManagerClient<Type> where Type:class
    {
        Type InsertSeparator(int index);
        void RemoveItemIfYouHaveIt(Type item);
        void Insert(int i, Type item);
        int IndexOf(Type type);
        int Count { get; }
    }
    class ToolbarGroupManager<Type> where Type:class
    {
        ToolbarGroupManagerClient<Type> _client;
        Dictionary<int, Type> _groupsSeparators = new Dictionary<int, Type>();
        List<int> _groups = new List<int>();
        public ToolbarGroupManager(ToolbarGroupManagerClient<Type> client)
        {
            _client = client;
        }

        public void Add(Type item, int group)
        {
            _client.RemoveItemIfYouHaveIt(item);
            if (group < 0) return;
            if (!_groups.Contains(group))
            {
                if (_groups.Count == 0)
                {
                    _groupsSeparators.Add(group, null);
                }
                else if (_groups[0] > group)
                {
                    _groupsSeparators[_groups[0]] = _client.InsertSeparator(0);
                    _groupsSeparators.Add(group, null);
                }
                else
                {
                    _groupsSeparators.Add(group, _client.InsertSeparator(FindNextGroupStartPosition(group)));
                }
                _groups.Add(group);

            }
            _client.Insert(FindNextGroupStartPosition(group), item);

        }

        int FindNextGroupStartPosition(int group)
        {
            _groups.Sort();
            foreach (int groupNumber in _groups)
            {
                if (groupNumber > group)
                {
                    return _client.IndexOf(_groupsSeparators[groupNumber]);
                }
            }
            return _client.Count;
        }

    }
}
