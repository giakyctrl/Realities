#nullable enable
using System;

namespace Realities.Core.Duel
{
    public readonly struct FieldSlot : IEquatable<FieldSlot>
    {
        private FieldSlot(bool isActive, int benchIndex)
        {
            IsActive = isActive;
            BenchIndex = benchIndex;
        }

        public bool IsActive { get; }
        public bool IsBench => !IsActive;
        public int BenchIndex { get; }

        public static FieldSlot Active => new FieldSlot(true, -1);

        public static FieldSlot Bench(int index)
        {
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(index),
                    "Bench index cannot be negative."
                );
            }

            return new FieldSlot(false, index);
        }

        public bool Equals(FieldSlot other)
        {
            return IsActive == other.IsActive && BenchIndex == other.BenchIndex;
        }

        public override bool Equals(object? obj)
        {
            return obj is FieldSlot other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (IsActive ? 1 : 0) * 397 ^ BenchIndex;
            }
        }

        public static bool operator ==(FieldSlot left, FieldSlot right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(FieldSlot left, FieldSlot right)
        {
            return !left.Equals(right);
        }

        public override string ToString()
        {
            return IsActive ? "Active" : $"Bench[{BenchIndex}]";
        }
    }
}
