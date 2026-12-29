// Ajustes de importación de los modelos y texturas de Cosecha.
using UnityEditor;
using UnityEngine;

namespace Cosecha.EditorTools
{
    public sealed class CosechaImport : AssetPostprocessor
    {
        public override uint GetVersion() => 3;      // subirlo cuando cambia algo de acá: Unity reimporta los modelos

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
            bool rigged = assetPath.Contains("/ArmR") || assetPath.Contains("/ArmL") || assetPath.Contains("Quaternius/Characters") || ConClips || assetPath.EndsWith("/Gordo.fbx");
            mi.animationType = rigged ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            mi.importAnimation = assetPath.Contains("Quaternius/Characters") || ConClips;
            if (ConClips) { mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; mi.animationCompression = ModelImporterAnimationCompression.Optimal; mi.maxBonesPerVertex = 4; }
            mi.optimizeGameObjects = false;
            mi.preserveHierarchy = ConClips || assetPath.EndsWith("/Gordo.fbx") || assetPath.Contains("/GorroBrujo") || assetPath.Contains("/BarbaBrujo");   // un solo objeto: sin esto se colapsa en la raíz y se pierde el pivote del cuello
            if (assetPath.Contains("/ArmR") || assetPath.Contains("/ArmL")) mi.isReadable = true;   // el guante se arma leyendo la malla de la mano (Guante.cs)
        }

        // Personajes con esqueleto y clips propios (rasta.py, plantel.py). Los clips vienen con el nombre «Esqueleto|Camina»: queda «Camina».
        static readonly string[] DeUnaVez = { "Salta", "Cae" };
        static readonly string[] ConEsqueleto = { "Rasta", "Gordo", "Curri", "Pepsi", "Porlan", "Canabbani", "Lebrote", "Bong", "Porrovic" };
        bool ConClips => assetPath.StartsWith("Assets/Cosecha/Art/Models/") && System.Array.IndexOf(ConEsqueleto, System.IO.Path.GetFileNameWithoutExtension(assetPath)) >= 0;

        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith("Assets/Cosecha/Art") || !ConClips) return;
            var mi = (ModelImporter)assetImporter;
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1);
                c.loopTime = System.Array.IndexOf(DeUnaVez, c.name) < 0;
            }
            mi.clipAnimations = clips;
        }

        // Con clips adentro, Unity deja los huesos parados en el primer cuadro de uno. Los volvemos a la postura en la que se
        // modeló la piel: CuerpoVista y CuerpoPeon miden todo desde ahí.
        void OnPostprocessModel(GameObject go)
        {
            if (!assetPath.StartsWith("Assets/Cosecha/Art") || !ConClips) return;
            foreach (var piel in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var suya = new System.Collections.Generic.Dictionary<Transform, Matrix4x4>();
                for (int i = 0; i < piel.bones.Length; i++) if (piel.bones[i]) suya[piel.bones[i]] = piel.transform.localToWorldMatrix * piel.sharedMesh.bindposes[i].inverse;
                foreach (var h in go.GetComponentsInChildren<Transform>(true))      // los padres primero
                    if (suya.TryGetValue(h, out var m)) h.SetPositionAndRotation(m.GetColumn(3), m.rotation);
            }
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
