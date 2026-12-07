using System;
using UnityEditor;

internal sealed class CoopMagneticModelImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(CoopMagneticArt.Folder + "/", StringComparison.Ordinal))
            return;
        var importer = (ModelImporter)assetImporter;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.isReadable = true;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importAnimation = false;
        importer.addCollider = false;
    }
}
