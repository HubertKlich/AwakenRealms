using UnityEngine;

namespace Recruitment.VirtualBones
{
    public sealed class VirtualBonesExample : MonoBehaviour
    {
        private void Start()
        {
            var system = new VirtualBonesSystem(maxSkeletons: 8, maxBones: 64);

            int[] parents =
            {
                -1,
                0,
                1
            };

            Matrix4x4[] locals =
            {
                Matrix4x4.Translate(new Vector3(0f, 0f, 0f)),
                Matrix4x4.Translate(new Vector3(0f, 1f, 0f)),
                Matrix4x4.Translate(new Vector3(0f, 1f, 0f))
            };

            VirtualSkeletonHandle skeleton = system.AddSkeleton(parents, locals, Matrix4x4.identity);

            VirtualBoneLocalSlice animationBones = system.GetLocalTransforms(skeleton);
            animationBones[2] = Matrix4x4.TRS(new Vector3(0f, 1f, 0f), Quaternion.Euler(0f, 0f, 35f), Vector3.one);

            system.MoveSkeleton(skeleton, Matrix4x4.Translate(new Vector3(5f, 0f, 0f)));
            system.UpdateAllWorldMatrices();

            VirtualBoneWorldSlice renderBones = system.GetLocalToWorldMatrices(skeleton);
            Debug.Log($"VirtualBones example: skeletons={system.SkeletonCount}, bones={system.UsedBoneCount}, renderMatrices={renderBones.Length}");

            system.RemoveSkeleton(skeleton);
            Debug.Log($"VirtualBones after remove: skeletons={system.SkeletonCount}, bones={system.UsedBoneCount}");
        }
    }
}
