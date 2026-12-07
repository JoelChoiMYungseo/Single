using System;
using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

[ScriptedImporter(1, "fightmesh")]
internal sealed class FightingTrainingMeshImporter : ScriptedImporter
{
    [Serializable]
    private sealed class MeshData
    {
        public Vector3[] positions;
        public Vector3[] normals;
        public Color[] colors;
        public int[] indices;
    }

    public override void OnImportAsset(AssetImportContext context)
    {
        var data = JsonUtility.FromJson<MeshData>(File.ReadAllText(context.assetPath));
        if (data == null || data.positions.Length != data.normals.Length ||
            data.positions.Length != data.colors.Length || data.indices.Length % 3 != 0)
            throw new InvalidDataException("Invalid Fighting Training mesh: " + context.assetPath);

        var mesh = new Mesh
        {
            name = Path.GetFileNameWithoutExtension(context.assetPath),
            indexFormat = data.positions.Length > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16,
            vertices = data.positions,
            normals = data.normals,
            colors = data.colors,
            triangles = data.indices
        };
        mesh.RecalculateBounds();
        context.AddObjectToAsset("mesh", mesh);
        context.SetMainObject(mesh);
    }
}
