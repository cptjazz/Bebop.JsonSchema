using System.Buffers;

namespace Bebop.JsonSchema
{
    internal static class Pool
    {
        internal struct PoolRental<T>(T[] array) : IDisposable
        {
            private int _position = 0;

            public void Add(T item)
            {
                array[_position++] = item;
            }

            public void Add(ReadOnlySpan<T> items)
            {
                items.CopyTo(array.AsSpan(_position));
                _position += items.Length;
            }

            public void Dispose()
            {
                ArrayPool<T>.Shared.Return(array);
            }

#if NET9_0_OR_GREATER
            public readonly ReadOnlySpan<T> AsReadOnlySpan()
            {
                return array.AsSpan(0, _position);
            }
#else
            public readonly T[] AsReadOnlySpan()
            {
                return array.AsSpan(0, _position).ToArray();
            }
#endif
        }

        public static PoolRental<T> RentArray<T>(int minimumLength)
        {
            return new (ArrayPool<T>.Shared.Rent(minimumLength));
        }
    }
}
