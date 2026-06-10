using UnityEngine;

namespace Recruitment.RuntimeMeshData
{
    public sealed class RuntimeMeshDataExample : MonoBehaviour
    {
        [SerializeField] private MeshFilter meshFilter;

        private void Start()
        {
            if (meshFilter == null)
            {
                meshFilter = GetComponent<MeshFilter>();
            }

            if (meshFilter == null || meshFilter.sharedMesh == null)
            {
                Debug.LogWarning("RuntimeMeshDataExample needs a MeshFilter with a mesh.");
                return;
            }

            RuntimeMeshDataReader.Request(meshFilter.sharedMesh, OnMeshDataReady);
        }

        private static void OnMeshDataReady(RuntimeMeshDataRequest request)
        {
            if (!request.Succeeded)
            {
                Debug.LogError(request.Error);
                return;
            }

            RuntimeMeshData data = request.Data;
            Debug.Log($"Mesh data ready: {data.SourceMesh.name}, positions={data.Positions.Length}, indices={data.Indices.Length}");
        }
    }
}
