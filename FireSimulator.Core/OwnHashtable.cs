using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class OwnHashtable<TKey, TValue> where TKey : notnull
    {
        private List<KeyValuePair<TKey, TValue>>[] buckets;
        public int Count { get; private set; }
        public OwnHashtable()
        {
            buckets = new List<KeyValuePair<TKey, TValue>>[8];

            for (int i = 0; i < buckets.Length; i++)
            {
                buckets[i] = new List<KeyValuePair<TKey, TValue>>();
            }
        }

        private int GetBucketIndex(TKey key)
        {
            int hash = key.GetHashCode();
            int positiveHash = (hash & 0x7FFFFFFF);
            return positiveHash % buckets.Length;
        }

        public void Add(TKey key, TValue value)
        {
            int bucketIndex = GetBucketIndex(key);
            List<KeyValuePair<TKey, TValue>> bucket = buckets[bucketIndex];

            foreach (KeyValuePair<TKey, TValue> entry in bucket)
            {
                if (EqualityComparer<TKey>.Default.Equals(entry.Key, key))
                {
                    throw new System.ArgumentException("They key already exists", nameof(key));
                }
            }
            bucket.Add(new KeyValuePair<TKey, TValue>(key, value));
            Count++;

            if (Count > buckets.Length * 0.75)
            {
                Resize();
            }
        }

        public void Resize()
        {
            List<KeyValuePair<TKey, TValue>>[] oldBuckets = buckets;
            buckets = new List<KeyValuePair<TKey, TValue>>[oldBuckets.Length * 2];

            for (int i = 0; i < buckets.Length; i++)
            {
                buckets[i] = new List<KeyValuePair<TKey, TValue>>();
            }

            foreach (List<KeyValuePair<TKey, TValue>> oldBucket in oldBuckets)
            {
                foreach (KeyValuePair<TKey, TValue> entry in oldBucket)
                {
                    int newIndex = GetBucketIndex(entry.Key);
                    buckets[newIndex].Add(entry);
                }
            }
        }

        public bool TryGetValue(TKey key, out TValue value)
        {
            int bucketIndex = GetBucketIndex(key);
            List<KeyValuePair<TKey, TValue>> bucket = buckets[bucketIndex];

            foreach (KeyValuePair<TKey, TValue> entry in bucket)
            {
                if (EqualityComparer<TKey>.Default.Equals(entry.Key, key))
                {
                    value = entry.Value;
                    return true;
                }
            }

            value = default(TValue);
            return false;
        }

        public bool ContainsKey(TKey key)
        {
            TValue value;
            return TryGetValue(key, out value);
        }

        public TValue this[TKey key]
        {
            get
            {
                TValue value;

                if (TryGetValue(key, out value))
                {
                    return value;
                }
                else throw new KeyNotFoundException("The key wasnt found");
            }

            set
            {
                int bucketIndex = GetBucketIndex(key);
                List<KeyValuePair<TKey, TValue>> bucket = buckets[bucketIndex];

                for (int i = 0; i < bucket.Count; i++)
                {
                    if (EqualityComparer<TKey>.Default.Equals(bucket[i].Key, key))
                    {
                        bucket[i] = new KeyValuePair<TKey, TValue>(key, value);
                        return;
                    }
                }
                Add(key, value);
            }
        }
    }
}
