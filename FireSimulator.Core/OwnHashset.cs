using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class OwnHashset<T> where T : notnull
    {
        private OwnHashtable<T, bool> items = new OwnHashtable<T, bool>();
        public bool Add(T item)
        {
            if (items.ContainsKey(item))
            {
                return false;
            }

            items.Add(item, true);
            return true;
        }

        public bool Contains(T item)
        {
            return items.ContainsKey(item);
        }
    }
}
