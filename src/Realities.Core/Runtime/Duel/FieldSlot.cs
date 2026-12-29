#nullable enable
using System;

namespace Realities.Core.Duel
{
    public readonly struct FieldSlot : IEquatable<FieldSlot>
    {
        private FieldSlot(bool isActive, int index)
        {
            IsActive = isActive;
            Index = index;
        }

        public bool IsActive { get; }
        public bool IsBench => !IsActive;
        public int Index { get; }
        public int ActiveIndex => IsActive ? Index : -1;
        public int BenchIndex => IsActive ? -1 : Index;

        public static FieldSlot Active(int index = 0)
        {
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(index),
                    "Active index cannot be negative."
                );
            }

            return new FieldSlot(true, index);
        }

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
            return IsActive == other.IsActive && Index == other.Index;
        }

        public override bool Equals(object? obj)
        {
            return obj is FieldSlot other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (IsActive ? 1 : 0) * 397 ^ Index;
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
            return IsActive ? $"Active[{Index}]" : $"Bench[{Index}]";
        }
    }
}
