using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Recruitment.RuntimeMeshData
{
    public static class RuntimeMeshDataReader
    {
        public static void Request(Mesh mesh, Action<RuntimeMeshDataRequest> completed)
        {
            if (completed == null)
            {
                throw new ArgumentNullException(nameof(completed));
            }

            if (mesh == null)
            {
                completed(RuntimeMeshDataRequest.Failure("Mesh is null."));
                return;
            }

            if (!TryGetPositionAttribute(mesh, out VertexAttributeDescriptor position, out int positionOffset))
            {
                completed(RuntimeMeshDataRequest.Failure($"Mesh '{mesh.name}' does not contain a position attribute."));
                return;
            }

            if (position.format != VertexAttributeFormat.Float32 || position.dimension != 3)
            {
                completed(RuntimeMeshDataRequest.Failure(
                    $"Mesh '{mesh.name}' uses unsupported position format: {position.format} x {position.dimension}. This sample supports Float32 x 3."));
                return;
            }

            GraphicsBuffer vertexBuffer = mesh.GetVertexBuffer(position.stream);
            GraphicsBuffer indexBuffer = mesh.GetIndexBuffer();
            int vertexCount = mesh.vertexCount;
            IndexFormat indexFormat = mesh.indexFormat;

            AsyncGPUReadback.Request(vertexBuffer, vertexRequest =>
            {
                if (vertexRequest.hasError)
                {
                    vertexBuffer.Dispose();
                    indexBuffer.Dispose();
                    completed(RuntimeMeshDataRequest.Failure($"GPU readback failed for vertex buffer of mesh '{mesh.name}'."));
                    return;
                }

                Vector3[] positions = ExtractPositions(vertexRequest.GetData<byte>(), vertexCount, positionOffset, mesh.GetVertexBufferStride(position.stream));
                vertexBuffer.Dispose();

                AsyncGPUReadback.Request(indexBuffer, indexRequest =>
                {
                    if (indexRequest.hasError)
                    {
                        indexBuffer.Dispose();
                        completed(RuntimeMeshDataRequest.Failure($"GPU readback failed for index buffer of mesh '{mesh.name}'."));
                        return;
                    }

                    int[] indices = ExtractIndices(indexRequest, indexFormat);
                    indexBuffer.Dispose();
                    completed(RuntimeMeshDataRequest.Success(new RuntimeMeshData(mesh, positions, indices, indexFormat)));
                });
            });
        }

        private static bool TryGetPositionAttribute(Mesh mesh, out VertexAttributeDescriptor position, out int offset)
        {
            offset = 0;
            position = default;
            int positionAttributeIndex = -1;

            for (int i = 0; i < mesh.vertexAttributeCount; i++)
            {
                VertexAttributeDescriptor attribute = mesh.GetVertexAttribute(i);

                if (attribute.attribute == VertexAttribute.Position)
                {
                    position = attribute;
                    positionAttributeIndex = i;
                    break;
                }
            }

            if (positionAttributeIndex < 0)
            {
                return false;
            }

            for (int i = 0; i < positionAttributeIndex; i++)
            {
                VertexAttributeDescriptor attribute = mesh.GetVertexAttribute(i);
                if (attribute.stream == position.stream)
                {
                    offset += SizeOf(attribute.format) * attribute.dimension;
                }
            }

            return true;
        }

        private static int SizeOf(VertexAttributeFormat format)
        {
            switch (format)
            {
                case VertexAttributeFormat.Float32:
                case VertexAttributeFormat.UInt32:
                case VertexAttributeFormat.SInt32:
                    return 4;

                case VertexAttributeFormat.Float16:
                case VertexAttributeFormat.UNorm16:
                case VertexAttributeFormat.SNorm16:
                case VertexAttributeFormat.UInt16:
                case VertexAttributeFormat.SInt16:
                    return 2;

                case VertexAttributeFormat.UNorm8:
                case VertexAttributeFormat.SNorm8:
                case VertexAttributeFormat.UInt8:
                case VertexAttributeFormat.SInt8:
                    return 1;

                default:
                    throw new NotSupportedException($"Unsupported vertex attribute format: {format}.");
            }
        }

        private static Vector3[] ExtractPositions(NativeArray<byte> data, int vertexCount, int positionOffset, int stride)
        {
            NativeArray<float> floats = data.Reinterpret<float>(1);
            Vector3[] positions = new Vector3[vertexCount];

            for (int i = 0; i < vertexCount; i++)
            {
                int floatIndex = (i * stride + positionOffset) / sizeof(float);
                positions[i] = new Vector3(floats[floatIndex], floats[floatIndex + 1], floats[floatIndex + 2]);
            }

            return positions;
        }

        private static int[] ExtractIndices(AsyncGPUReadbackRequest request, IndexFormat indexFormat)
        {
            if (indexFormat == IndexFormat.UInt16)
            {
                NativeArray<ushort> source = request.GetData<ushort>();
                int[] indices = new int[source.Length];
                for (int i = 0; i < source.Length; i++)
                {
                    indices[i] = source[i];
                }

                return indices;
            }

            NativeArray<uint> uintSource = request.GetData<uint>();
            int[] uintIndices = new int[uintSource.Length];
            for (int i = 0; i < uintSource.Length; i++)
            {
                uintIndices[i] = checked((int)uintSource[i]);
            }

            return uintIndices;
        }
    }
}
