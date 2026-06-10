using System;
using UnityEngine;

namespace Recruitment.VirtualBones
{
    public readonly struct VirtualBoneWorldSlice
    {
        private readonly Matrix4x4[] matrices;
        private readonly int start;

        public readonly int Length;

        internal VirtualBoneWorldSlice(Matrix4x4[] matrices, int start, int length)
        {
            this.matrices = matrices;
            this.start = start;
            Length = length;
        }

        public Matrix4x4 this[int boneIndex]
        {
            get
            {
                if ((uint)boneIndex >= (uint)Length)
                {
                    throw new ArgumentOutOfRangeException(nameof(boneIndex));
                }

                return matrices[start + boneIndex];
            }
        }

        public void CopyTo(Matrix4x4[] destination, int destinationStart = 0)
        {
            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            Array.Copy(matrices, start, destination, destinationStart, Length);
        }
    }
}
