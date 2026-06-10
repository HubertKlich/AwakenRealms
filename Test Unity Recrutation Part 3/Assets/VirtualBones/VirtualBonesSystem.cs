using System;
using UnityEngine;

namespace Recruitment.VirtualBones
{
    public sealed class VirtualBonesSystem
    {
        private readonly int[] skeletonFirstBone;
        private readonly int[] skeletonBoneCount;
        private readonly int[] skeletonGeneration;
        private readonly bool[] skeletonAlive;
        private readonly bool[] skeletonDirty;
        private readonly Matrix4x4[] skeletonRootWorld;
        private readonly int[] freeSkeletonIndices;

        private readonly int[] parentIndices;
        private readonly Matrix4x4[] localMatrices;
        private readonly Matrix4x4[] worldMatrices;

        private int skeletonCount;
        private int freeSkeletonCount;
        private int usedBoneCount;

        public VirtualBonesSystem(int maxSkeletons, int maxBones)
        {
            if (maxSkeletons <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxSkeletons));
            }

            if (maxBones <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxBones));
            }

            skeletonFirstBone = new int[maxSkeletons];
            skeletonBoneCount = new int[maxSkeletons];
            skeletonGeneration = new int[maxSkeletons];
            skeletonAlive = new bool[maxSkeletons];
            skeletonDirty = new bool[maxSkeletons];
            skeletonRootWorld = new Matrix4x4[maxSkeletons];
            freeSkeletonIndices = new int[maxSkeletons];

            parentIndices = new int[maxBones];
            localMatrices = new Matrix4x4[maxBones];
            worldMatrices = new Matrix4x4[maxBones];
        }

        public int SkeletonCount => skeletonCount - freeSkeletonCount;
        public int UsedBoneCount => usedBoneCount;
        public int MaxSkeletons => skeletonAlive.Length;
        public int MaxBones => localMatrices.Length;

        public VirtualSkeletonHandle AddSkeleton(int[] parents, Matrix4x4[] initialLocalMatrices, Matrix4x4 rootLocalToWorld)
        {
            if (parents == null)
            {
                throw new ArgumentNullException(nameof(parents));
            }

            if (initialLocalMatrices == null)
            {
                throw new ArgumentNullException(nameof(initialLocalMatrices));
            }

            if (parents.Length == 0)
            {
                throw new ArgumentException("Skeleton must contain at least one bone.", nameof(parents));
            }

            if (parents.Length != initialLocalMatrices.Length)
            {
                throw new ArgumentException("Parents and local matrices arrays must have the same length.");
            }

            ValidateHierarchy(parents);

            if (usedBoneCount + parents.Length > localMatrices.Length)
            {
                throw new InvalidOperationException($"VirtualBones bone capacity exceeded. Capacity: {localMatrices.Length}.");
            }

            int skeletonIndex = AllocateSkeletonIndex();
            int firstBone = usedBoneCount;

            Array.Copy(parents, 0, parentIndices, firstBone, parents.Length);
            Array.Copy(initialLocalMatrices, 0, localMatrices, firstBone, initialLocalMatrices.Length);

            skeletonFirstBone[skeletonIndex] = firstBone;
            skeletonBoneCount[skeletonIndex] = parents.Length;
            skeletonRootWorld[skeletonIndex] = rootLocalToWorld;
            skeletonAlive[skeletonIndex] = true;
            skeletonDirty[skeletonIndex] = true;
            usedBoneCount += parents.Length;

            return new VirtualSkeletonHandle(skeletonIndex, skeletonGeneration[skeletonIndex]);
        }

        public bool RemoveSkeleton(VirtualSkeletonHandle handle)
        {
            if (!IsAlive(handle))
            {
                return false;
            }

            int skeletonIndex = handle.Index;
            int firstBone = skeletonFirstBone[skeletonIndex];
            int boneCount = skeletonBoneCount[skeletonIndex];
            int moveStart = firstBone + boneCount;
            int moveCount = usedBoneCount - moveStart;

            if (moveCount > 0)
            {
                Array.Copy(parentIndices, moveStart, parentIndices, firstBone, moveCount);
                Array.Copy(localMatrices, moveStart, localMatrices, firstBone, moveCount);
                Array.Copy(worldMatrices, moveStart, worldMatrices, firstBone, moveCount);
                FixMovedSkeletonOffsets(moveStart, boneCount);
            }

            Array.Clear(parentIndices, usedBoneCount - boneCount, boneCount);
            Array.Clear(localMatrices, usedBoneCount - boneCount, boneCount);
            Array.Clear(worldMatrices, usedBoneCount - boneCount, boneCount);
            usedBoneCount -= boneCount;

            skeletonAlive[skeletonIndex] = false;
            skeletonDirty[skeletonIndex] = false;
            skeletonFirstBone[skeletonIndex] = 0;
            skeletonBoneCount[skeletonIndex] = 0;
            skeletonRootWorld[skeletonIndex] = Matrix4x4.identity;
            skeletonGeneration[skeletonIndex]++;
            freeSkeletonIndices[freeSkeletonCount++] = skeletonIndex;
            return true;
        }

        public void MoveSkeleton(VirtualSkeletonHandle handle, Matrix4x4 rootLocalToWorld)
        {
            Validate(handle);
            skeletonRootWorld[handle.Index] = rootLocalToWorld;
            skeletonDirty[handle.Index] = true;
        }

        public VirtualBoneLocalSlice GetLocalTransforms(VirtualSkeletonHandle handle)
        {
            Validate(handle);
            return new VirtualBoneLocalSlice(this, handle, skeletonFirstBone[handle.Index], skeletonBoneCount[handle.Index]);
        }

        public VirtualBoneWorldSlice GetLocalToWorldMatrices(VirtualSkeletonHandle handle)
        {
            Validate(handle);
            UpdateSkeletonWorldMatrices(handle.Index);
            return new VirtualBoneWorldSlice(worldMatrices, skeletonFirstBone[handle.Index], skeletonBoneCount[handle.Index]);
        }

        public void UpdateAllWorldMatrices()
        {
            for (int i = 0; i < skeletonCount; i++)
            {
                if (skeletonAlive[i] && skeletonDirty[i])
                {
                    UpdateSkeletonWorldMatrices(i);
                }
            }
        }

        public bool IsAlive(VirtualSkeletonHandle handle)
        {
            return handle.Index >= 0
                && handle.Index < skeletonAlive.Length
                && skeletonAlive[handle.Index]
                && skeletonGeneration[handle.Index] == handle.Generation;
        }

        internal void Validate(VirtualSkeletonHandle handle)
        {
            if (!IsAlive(handle))
            {
                throw new InvalidOperationException($"Invalid or stale skeleton handle: {handle}.");
            }
        }

        internal Matrix4x4 GetLocalMatrix(VirtualSkeletonHandle handle, int boneIndex)
        {
            Validate(handle);
            ValidateBoneIndex(handle.Index, boneIndex);
            return localMatrices[skeletonFirstBone[handle.Index] + boneIndex];
        }

        internal void SetLocalMatrix(VirtualSkeletonHandle handle, int boneIndex, Matrix4x4 matrix)
        {
            Validate(handle);
            ValidateBoneIndex(handle.Index, boneIndex);
            localMatrices[skeletonFirstBone[handle.Index] + boneIndex] = matrix;
            skeletonDirty[handle.Index] = true;
        }

        internal ref Matrix4x4 GetLocalMatrixRefByGlobalIndex(int globalBoneIndex)
        {
            return ref localMatrices[globalBoneIndex];
        }

        internal void MarkDirty(VirtualSkeletonHandle handle)
        {
            Validate(handle);
            skeletonDirty[handle.Index] = true;
        }

        private int AllocateSkeletonIndex()
        {
            if (freeSkeletonCount > 0)
            {
                return freeSkeletonIndices[--freeSkeletonCount];
            }

            if (skeletonCount == skeletonAlive.Length)
            {
                throw new InvalidOperationException($"VirtualBones skeleton capacity exceeded. Capacity: {skeletonAlive.Length}.");
            }

            return skeletonCount++;
        }

        private void UpdateSkeletonWorldMatrices(int skeletonIndex)
        {
            int firstBone = skeletonFirstBone[skeletonIndex];
            int boneCount = skeletonBoneCount[skeletonIndex];
            Matrix4x4 rootWorld = skeletonRootWorld[skeletonIndex];

            for (int i = 0; i < boneCount; i++)
            {
                int globalBoneIndex = firstBone + i;
                int parent = parentIndices[globalBoneIndex];
                worldMatrices[globalBoneIndex] = parent < 0
                    ? rootWorld * localMatrices[globalBoneIndex]
                    : worldMatrices[firstBone + parent] * localMatrices[globalBoneIndex];
            }

            skeletonDirty[skeletonIndex] = false;
        }

        private void FixMovedSkeletonOffsets(int movedFromBone, int removedBoneCount)
        {
            for (int i = 0; i < skeletonCount; i++)
            {
                if (skeletonAlive[i] && skeletonFirstBone[i] >= movedFromBone)
                {
                    skeletonFirstBone[i] -= removedBoneCount;
                }
            }
        }

        private void ValidateBoneIndex(int skeletonIndex, int boneIndex)
        {
            if ((uint)boneIndex >= (uint)skeletonBoneCount[skeletonIndex])
            {
                throw new ArgumentOutOfRangeException(nameof(boneIndex));
            }
        }

        private static void ValidateHierarchy(int[] parents)
        {
            for (int i = 0; i < parents.Length; i++)
            {
                int parent = parents[i];
                if (parent >= i || parent < -1)
                {
                    throw new ArgumentException("Parent indices must be -1 for roots or point to an earlier bone.", nameof(parents));
                }
            }
        }
    }
}
