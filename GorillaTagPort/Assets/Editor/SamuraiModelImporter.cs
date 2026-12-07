using UnityEditor;
using UnityEngine;

internal sealed class SamuraiModelImporter : AssetPostprocessor
{
    private bool IsSamuraiModel => assetPath is
        "Assets/Port/ArtModels/DojoRoof.obj" or
        "Assets/Port/ArtModels/DojoPavilion.obj" or
        "Assets/Port/ArtModels/DojoBamboo.obj";

    private void OnPreprocessModel()
    {
        if (IsSamuraiModel)
            ((ModelImporter)assetImporter).materialImportMode = ModelImporterMaterialImportMode.None;
    }

    private void OnPreprocessTexture()
    {
        if (assetPath != "Assets/Port/ArtModels/DojoDusk.png") return;
        var importer = (TextureImporter)assetImporter;
        importer.textureShape = TextureImporterShape.TextureCube;
        importer.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
    }

    private void OnPostprocessModel(GameObject root)
    {
        if (!IsSamuraiModel) return;
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            PortArt.BakeDirectionalShade(filter.sharedMesh);
    }
}


