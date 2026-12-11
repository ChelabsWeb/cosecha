// Los temas de Audio/Musica se leen del disco mientras suenan (streaming): un tema de 5 minutos descomprimido ocupa ~55 MB.
using UnityEditor;
using UnityEngine;

namespace Cosecha.EditorTools
{
    public sealed class MusicaImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Audio/Musica/")) return;
            var imp = (AudioImporter)assetImporter;
            var s = imp.defaultSampleSettings;
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            imp.defaultSampleSettings = s;
            imp.loadInBackground = true;
        }
    }
}
