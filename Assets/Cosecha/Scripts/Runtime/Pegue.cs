// Lo que se ve y se oye con cada pegue (Fumar.Pegues). Un Volume global por raza, armado en tiempo de juego,
// con peso = intensidad del pegue, más los toques que no son de posproceso: FOV, cámara ladeada, plantas que bailan,
// el Gordo cabezón, la voz finita y la tos. Nada de esto cambia la economía ni el control.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Cosecha
{
    public sealed class Pegue : MonoBehaviour
    {
        Volume[] vols;
        ColorAdjustments mandarina;
        float baseSat = 8, baseCon = 12;

        // lo que lee el resto del juego en cada cuadro
        public float Fov { get; private set; }
        public float Roll { get; private set; }
        public float Danza { get; private set; }
        public float Cabezon { get; private set; }
        public float VozAguda { get; private set; }

        void Awake()
        {
            // los valores de base del posproceso de la escena, para sumarles encima en vez de pisarlos
            var base_ = FindAnyObjectByType<Volume>();
            if (base_ && base_.sharedProfile && base_.sharedProfile.TryGet(out ColorAdjustments ca))
            {
                if (ca.saturation.overrideState) baseSat = ca.saturation.value;
                if (ca.contrast.overrideState) baseCon = ca.contrast.value;
            }
            vols = new Volume[Razas.Count];
            for (int i = 0; i < Razas.Count; i++)
            {
                var go = new GameObject("Pegue_" + Razas.Keys[i]); go.transform.SetParent(transform, false);
                var v = go.AddComponent<Volume>(); v.isGlobal = true; v.priority = 10; v.weight = 0;
                var p = ScriptableObject.CreateInstance<VolumeProfile>(); v.sharedProfile = p;
                Armar(i, p);
                vols[i] = v;
            }
        }

        void Armar(int raza, VolumeProfile p)
        {
            var ca = p.Add<ColorAdjustments>();
            var vg = p.Add<Vignette>();
            switch (raza)
            {
                case 0:   // Zorrino Default: el de siempre, colores un cambio arriba
                    ca.saturation.Override(baseSat + 55); ca.contrast.Override(baseCon + 6);
                    break;
                case 1:   // Dame Más Gasolina: todo va a mil
                    p.Add<ChromaticAberration>().intensity.Override(1f);
                    p.Add<LensDistortion>().intensity.Override(-0.45f);
                    ca.saturation.Override(baseSat + 30); ca.contrast.Override(baseCon + 12); ca.colorFilter.Override(new Color(0.88f, 1f, 0.97f));
                    vg.intensity.Override(0.4f); vg.color.Override(new Color(0.05f, 0.12f, 0.1f));
                    break;
                case 2:   // Mandarina Tóxica: el mundo cambia de tono (el matiz se anima en Update)
                    ca.saturation.Override(baseSat + 40); ca.hueShift.Override(0);
                    mandarina = ca;
                    break;
                case 3:   // Cof Cof Frutilla: viñeta rosada y un filtro frutilla
                    vg.intensity.Override(0.5f); vg.smoothness.Override(0.6f); vg.color.Override(new Color(1f, 0.38f, 0.52f));
                    ca.colorFilter.Override(new Color(1f, 0.9f, 0.93f));
                    break;
                case 4:   // Abuelo Sigma: película vieja
                    // sepia clásico con el mezclador de canales (la saturación va después y borraría un filtro de color)
                    var cm = p.Add<ChannelMixer>();
                    cm.redOutRedIn.Override(39); cm.redOutGreenIn.Override(77); cm.redOutBlueIn.Override(19);
                    cm.greenOutRedIn.Override(35); cm.greenOutGreenIn.Override(69); cm.greenOutBlueIn.Override(17);
                    cm.blueOutRedIn.Override(27); cm.blueOutGreenIn.Override(53); cm.blueOutBlueIn.Override(13);
                    var smh = p.Add<ShadowsMidtonesHighlights>();
                    smh.shadows.Override(new Vector4(0.9f, 0.78f, 0.62f, -0.05f));
                    smh.midtones.Override(new Vector4(1.06f, 0.98f, 0.86f, 0f));
                    smh.highlights.Override(new Vector4(1.04f, 1f, 0.92f, 0f));
                    ca.saturation.Override(baseSat + 12); ca.contrast.Override(baseCon + 10);
                    vg.intensity.Override(0.45f); vg.color.Override(new Color(0.12f, 0.07f, 0.03f));
                    var fg = p.Add<FilmGrain>(); fg.type.Override(FilmGrainLookup.Medium3); fg.intensity.Override(0.8f);
                    break;
                default:  // Mono con Navaja: verde selva
                    ca.saturation.Override(baseSat + 25); ca.colorFilter.Override(new Color(0.94f, 1f, 0.9f));
                    break;
            }
        }

        // raza < 0: sin pegue. k: intensidad 0..1 (Game.PegueIntensidad).
        public void Aplicar(int raza, float k, float t)
        {
            if (vols == null) return;
            // el de la raza va con k; si cambiaste de raza, el anterior se funde en vez de cortarse de golpe
            float baja = Time.deltaTime / Fumar.Fundido;
            for (int i = 0; i < vols.Length; i++) vols[i].weight = i == raza ? k : Mathf.Max(0, vols[i].weight - baja);
            Fov = Roll = Danza = Cabezon = VozAguda = 0;
            if (raza < 0 || k <= 0) return;
            switch (raza)
            {
                case 0: Fov = Mathf.Sin(t * 1.3f) * 2.5f * k; break;
                case 1: Fov = (10f + 4f * Mathf.Sin(t * 8f)) * k; VozAguda = 0.5f * k; break;   // late como el corazón
                case 2: if (mandarina != null) mandarina.hueShift.value = Mathf.Sin(t * 0.55f) * 150f; break;
                case 4: Cabezon = 1.1f * k; break;
                case 5: Danza = 0.22f * k; Roll = Mathf.Sin(t * 1.7f) * 6f * k; break;
            }
        }
    }
}
