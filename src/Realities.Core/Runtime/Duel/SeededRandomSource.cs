#nullable enable
using System;
using System.Collections.Generic;

namespace Realities.Core.Duel
{
    public sealed class SeededRandomSource : IRandomSource
    {
        private readonly Random _random;

        public SeededRandomSource(int seed)
        {
            Seed = seed;
            _random = new Random(seed);
        }

        public int Seed { get; }

        public int Next(int maxValue)
        {
            return _random.Next(maxValue);
        }

        public static void Shuffle<T>(IList<T> items, IRandomSource random)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            for (var i = items.Count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                var temp = items[i];
                items[i] = items[j];
                items[j] = temp;
            }
        }
    }
}
