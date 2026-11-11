using System;
using System.Collections.Generic;
using System.Text;

namespace FireSimulator.Core
{
    public class OwnPriorityQueue<TElement, TPriority> where TPriority : IComparable<TPriority>
    {
        private class Entry
        {
            public TElement Element;
            public TPriority Priority;

            public Entry(TElement element, TPriority priority)
            {
                Element = element;
                Priority = priority;
            }
        }

        private List<Entry> heap = new List<Entry>();
        public int Count { get { return heap.Count; } }

        public void Enqueue(TElement element, TPriority priority)
        {
            Entry newEntry = new Entry(element, priority);
            heap.Add(newEntry);

            int index = heap.Count - 1;

            while (index > 0)
            {
                int parentIndex = (index - 1) / 2;
                if (heap[index].Priority.CompareTo(heap[parentIndex].Priority) >= 0)
                {
                    break;
                }
                Swap(index, parentIndex);
                index = parentIndex;
            }
        }

        public TElement Dequeue()
        {
            if (heap.Count == 0)
            {
                throw new InvalidOperationException("The priority queue is currently empty");
            }

            TElement result = heap[0].Element;
            heap[0] = heap[heap.Count - 1];
            heap.RemoveAt(heap.Count - 1);

            int index = 0;
            int leftItemIndex = (2 * index) + 1;

            while (leftItemIndex < heap.Count)
            {
                int smallerItemIndex = leftItemIndex;
                int rightItemIndex = leftItemIndex + 1;

                if (rightItemIndex < heap.Count)
                {
                    TPriority leftPriority = heap[leftItemIndex].Priority;
                    TPriority rightPriority = heap[rightItemIndex].Priority;

                    if (rightPriority.CompareTo(leftPriority) < 0)
                    {
                        smallerItemIndex = rightItemIndex;
                    }
                }

                TPriority childPriority = heap[smallerItemIndex].Priority;
                TPriority currentPriority = heap[index].Priority;

                if (childPriority.CompareTo(currentPriority) >= 0)
                {
                    break;
                }

                Swap(index, smallerItemIndex);
                index = smallerItemIndex;
                leftItemIndex = (2 * index) + 1;
            }
            return result;
        }

        private void Swap(int firstIndex, int secondIndex)
        {
            Entry temp = heap[firstIndex];
            heap[firstIndex] = heap[secondIndex];
            heap[secondIndex] = temp;
        }
    }
}
