// Luz ambiente fija (cielo / horizonte / suelo) cargada directo en los armónicos esféricos: el shader toon la lee con SampleSH.
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosecha
{
    [ExecuteAlways]
    public sealed class AmbientSetup : MonoBehaviour
    {
        public Color sky = new Color(0.62f, 0.72f, 0.95f);
        public Color horizon = new Color(0.95f, 0.82f, 0.64f);
        public Color ground = new Color(0.5f, 0.4f, 0.27f);
        [Range(0, 3)] public float intensity = 1f;

        void OnEnable() => Apply();
        void OnValidate() => Apply();

        public void Apply()
        {
            var sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(horizon * 0.35f * intensity);
            sh.AddDirectionalLight(Vector3.up, sky * 1.1f * intensity, 1f);
            sh.AddDirectionalLight(Vector3.down, ground * 0.7f * intensity, 1f);
            RenderSettings.ambientMode = AmbientMode.Custom;
            RenderSettings.ambientProbe = sh;
            RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = horizon; RenderSettings.ambientGroundColor = ground;
        }
    }
}
