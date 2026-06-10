using System;
using System.Collections.Generic;

namespace Recruitment.SingletonStore
{
    public sealed class SingletonStore
    {
        private readonly Dictionary<Type, int> indicesByType;
        private readonly Type[] types;
        private readonly Slot[] slots;
        private int count;

        public SingletonStore(int maxSingletons)
        {
            if (maxSingletons <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxSingletons), maxSingletons, "Capacity must be greater than zero.");
            }

            indicesByType = new Dictionary<Type, int>(maxSingletons);
            types = new Type[maxSingletons];
            slots = new Slot[maxSingletons];
        }

        public int Count => count;
        public int Capacity => slots.Length;

        public void AddOrUpdate<T>(T singleton) where T : struct, ISingletonData
        {
            Type type = typeof(T);
            if (indicesByType.TryGetValue(type, out int index))
            {
                ((Slot<T>)slots[index]).Value = singleton;
                return;
            }

            if (count == slots.Length)
            {
                throw new InvalidOperationException($"SingletonStore capacity exceeded. Capacity: {slots.Length}.");
            }

            indicesByType.Add(type, count);
            types[count] = type;
            slots[count] = new Slot<T>(singleton);
            count++;
        }

        public bool Has<T>() where T : struct, ISingletonData
        {
            return indicesByType.ContainsKey(typeof(T));
        }

        public bool Value<T>(out T value) where T : struct, ISingletonData
        {
            if (indicesByType.TryGetValue(typeof(T), out int index))
            {
                value = ((Slot<T>)slots[index]).Value;
                return true;
            }

            value = default;
            return false;
        }

        public bool Remove<T>() where T : struct, ISingletonData
        {
            Type type = typeof(T);
            if (!indicesByType.TryGetValue(type, out int index))
            {
                return false;
            }

            int lastIndex = count - 1;
            indicesByType.Remove(type);

            if (index != lastIndex)
            {
                Type movedType = types[lastIndex];
                types[index] = movedType;
                slots[index] = slots[lastIndex];
                indicesByType[movedType] = index;
            }

            types[lastIndex] = null;
            slots[lastIndex] = null;
            count--;
            return true;
        }

        private abstract class Slot
        {
        }

        private sealed class Slot<T> : Slot where T : struct, ISingletonData
        {
            public T Value;

            public Slot(T value)
            {
                Value = value;
            }
        }
    }
}
