// Ajustes de importación de los modelos y texturas de Cosecha.
using UnityEditor;
using UnityEngine;

namespace Cosecha.EditorTools
{
    public sealed class CosechaImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Cosecha/Art")) return;
            var mi = (ModelImporter)assetImporter;
            mi.importCameras = false; mi.importLights = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.importBlendShapes = false;
            mi.importNormals = ModelImporterNormals.Import;
            mi.importTangents = ModelImporterTangents.None;
            bool rigged = assetPath.Contains("/ArmR") || assetPath.Contains("/ArmL") || assetPath.Contains("Quaternius/Characters");
            mi.animationType = rigged ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            mi.importAnimation = assetPath.Contains("Quaternius/Characters");
            mi.optimizeGameObjects = false;
            mi.preserveHierarchy = assetPath.Contains("/GorroBrujo") || assetPath.Contains("/BarbaBrujo");   // un solo objeto: sin esto se colapsa en la raíz y se pierde el pivote del cuello
            if (assetPath.Contains("/ArmR") || assetPath.Contains("/ArmL")) mi.isReadable = true;   // el guante se arma leyendo la malla de la mano (Guante.cs)
        }

        void OnPreprocessTexture()
        {
            // texturas de la interfaz (cuero, retrato del Gordo): sin mipmaps ni compresión, para que el degradé no haga escalones
            if (assetPath.StartsWith("Assets/Cosecha/UI"))
            {
                var ui = (TextureImporter)assetImporter;
                ui.textureType = TextureImporterType.Default; ui.sRGBTexture = true; ui.alphaIsTransparency = true;
                ui.mipmapEnabled = false; ui.wrapMode = TextureWrapMode.Clamp; ui.npotScale = TextureImporterNPOTScale.None;
                ui.textureCompression = TextureImporterCompression.Uncompressed; ui.filterMode = FilterMode.Bilinear;
                return;
            }
            if (!assetPath.StartsWith("Assets/Cosecha/Art")) return;
            var ti = (TextureImporter)assetImporter;
            string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool foliage = n.StartsWith("Leaves") || n.StartsWith("Leaf") || n == "Flowers" || n == "Grass" || n.StartsWith("Bark_NormalTree");
            if (n.EndsWith("_Normal")) { ti.textureType = TextureImporterType.NormalMap; return; }
            ti.sRGBTexture = true;
            ti.alphaIsTransparency = foliage;
            ti.mipmapEnabled = true;
            if (foliage) { ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.5f; ti.wrapMode = TextureWrapMode.Clamp; }
            ti.anisoLevel = 4;
            ti.maxTextureSize = 2048;
        }
    }
}
