using System;

namespace Recruitment.VirtualBones
{
    public readonly struct VirtualSkeletonHandle : IEquatable<VirtualSkeletonHandle>
    {
        public readonly int Index;
        public readonly int Generation;

        public VirtualSkeletonHandle(int index, int generation)
        {
            Index = index;
            Generation = generation;
        }

        public bool IsValid => Index >= 0;

        public bool Equals(VirtualSkeletonHandle other)
        {
            return Index == other.Index && Generation == other.Generation;
        }

        public override bool Equals(object obj)
        {
            return obj is VirtualSkeletonHandle other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Index * 397) ^ Generation;
            }
        }

        public override string ToString()
        {
            return $"Skeleton(Index={Index}, Generation={Generation})";
        }
    }
}
