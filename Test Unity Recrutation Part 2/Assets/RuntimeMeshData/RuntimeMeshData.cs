using UnityEngine;
using UnityEngine.Rendering;

namespace Recruitment.RuntimeMeshData
{
    public readonly struct RuntimeMeshData
    {
        public readonly Mesh SourceMesh;
        public readonly Vector3[] Positions;
        public readonly int[] Indices;
        public readonly IndexFormat IndexFormat;

        public RuntimeMeshData(Mesh sourceMesh, Vector3[] positions, int[] indices, IndexFormat indexFormat)
        {
            SourceMesh = sourceMesh;
            Positions = positions;
            Indices = indices;
            IndexFormat = indexFormat;
        }
    }
}
