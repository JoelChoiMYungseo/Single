using UnityEditor;

internal sealed class CartDownhillModelImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != CartDownhillArt.ModelPath) return;
        var importer = (ModelImporter)assetImporter;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.isReadable = false;
    }

    private void OnPreprocessTexture()
    {
        if (assetPath != CartDownhillArt.SkyPath) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureShape = TextureImporterShape.TextureCube;
        importer.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
        importer.maxTextureSize = 1024;
    }
}
