using System;
using System.Collections.Generic;
using System.Text;
using Firefly.Box;
using WizardOfOz.Witch.Types;

namespace WizardOfOz.Witch
{
    class CachedFactory<Item>
    {
        public delegate Item ItemFactoryDelegate(string key);
        ItemFactoryDelegate _factory;
        Dictionary<string, Item> _cache = new Dictionary<string, Item>();
         
        Item _itemForNull;
        public CachedFactory(ItemFactoryDelegate factory)
        {
            _factory = factory;
        } 
        public Item GetItemFor(string key)                                                 
        {
            if (key == null)
                key = "";
            key = Text.SpeedTrimEndAll(key);
            Item result;
            
            if (!_cache.TryGetValue(key, out result))
            {
                lock (_cache)
                {
                    if (!_cache.TryGetValue(key, out result))
                    {
                        result = _factory(key);
                        _cache.Add(key??"", result);
                    }
                }
            }
            return result;
        }

        public void Add(string format, Item date)
        {
            _cache.Add(format, date);
        }

        public void Clear()
        {
            _cache.Clear();
        }
    }
}
