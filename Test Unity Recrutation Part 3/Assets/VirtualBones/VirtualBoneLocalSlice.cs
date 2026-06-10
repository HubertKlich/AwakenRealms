using System;
using UnityEngine;

namespace Recruitment.VirtualBones
{
    public readonly struct VirtualBoneLocalSlice
    {
        private readonly VirtualBonesSystem owner;
        private readonly VirtualSkeletonHandle handle;
        private readonly int start;

        public readonly int Length;

        internal VirtualBoneLocalSlice(VirtualBonesSystem owner, VirtualSkeletonHandle handle, int start, int length)
        {
            this.owner = owner;
            this.handle = handle;
            this.start = start;
            Length = length;
        }

        public Matrix4x4 this[int boneIndex]
        {
            get => owner.GetLocalMatrix(handle, boneIndex);
            set => owner.SetLocalMatrix(handle, boneIndex, value);
        }

        public ref Matrix4x4 GetMatrixRef(int boneIndex)
        {
            if ((uint)boneIndex >= (uint)Length)
            {
                throw new ArgumentOutOfRangeException(nameof(boneIndex));
            }

            owner.Validate(handle);
            owner.MarkDirty(handle);
            return ref owner.GetLocalMatrixRefByGlobalIndex(start + boneIndex);
        }
    }
}
