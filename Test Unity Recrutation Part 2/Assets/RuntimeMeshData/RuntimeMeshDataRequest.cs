using System;

namespace Recruitment.RuntimeMeshData
{
    public readonly struct RuntimeMeshDataRequest
    {
        public readonly bool Succeeded;
        public readonly RuntimeMeshData Data;
        public readonly string Error;

        private RuntimeMeshDataRequest(bool succeeded, RuntimeMeshData data, string error)
        {
            Succeeded = succeeded;
            Data = data;
            Error = error;
        }

        public static RuntimeMeshDataRequest Success(RuntimeMeshData data)
        {
            return new RuntimeMeshDataRequest(true, data, string.Empty);
        }

        public static RuntimeMeshDataRequest Failure(string error)
        {
            if (string.IsNullOrWhiteSpace(error))
            {
                throw new ArgumentException("Error message cannot be empty.", nameof(error));
            }

            return new RuntimeMeshDataRequest(false, default, error);
        }
    }
}
