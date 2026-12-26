// Cosecha · resolución automática (línea chacra, 25/12/26). Con la placa integrada el juego no llega a 60 cuadros por
// segundo a 1080p con todo prendido: lo que frena es la cantidad de píxeles, no las plantas. Cuando los cuadros caen,
// se dibuja a un poco menos de resolución y se estira (la interfaz no cambia); cuando sobran, vuelve a subir.
// Los números son puros y tienen tests; CalidadAuto es el que mide y aplica. Con -autoshot no corre: las capturas
// salen siempre a resolución completa (salvo que se pida con -calidad-auto).
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Cosecha
{
    public static class Calidad
    {
        public const float Baja = 50f;       // con menos cuadros por segundo que esto, baja un paso
        public const float Sube = 72f;       // con más que esto, sube un paso (de 0,8 a 0,9 son 27 % más de píxeles: 72 quedan en 57)
        public const float Min = 0.7f, Max = 1f, Paso = 0.1f;
        public const float Ventana = 2f;     // segundos que promedia antes de decidir
        public const float Reposo = 3f;      // después de un cambio, lo que espera para volver a medir
        public const float Arranque = 4f;    // los primeros segundos no cuentan (carga)

        // La escala que toca con estos cuadros por segundo: un paso para abajo, uno para arriba o la misma.
        public static float Ajustar(float escala, float fps)
        {
            float e = fps < Baja ? escala - Paso : fps > Sube ? escala + Paso : escala;
            return Mathf.Round(Mathf.Clamp(e, Min, Max) * 100f) / 100f;
        }

        // ¿Corre? No en las capturas automáticas, salvo que se pida.
        public static bool Corre(string[] args)
        {
            bool autoshot = false, pedida = false;
            if (args != null) foreach (var a in args) { if (a == null) continue; if (a.StartsWith("-autoshot")) autoshot = true; if (a == "-calidad-auto") pedida = true; }
            return pedida || !autoshot;
        }
    }

    public sealed class CalidadAuto : MonoBehaviour
    {
        public static CalidadAuto I { get; private set; }
        public float Escala { get; private set; } = 1f;
        public float Fps { get; private set; }
        float t, espera = Calidad.Arranque; int cuadros;
        UniversalRenderPipelineAsset urp;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Instalar()
        {
            if (Application.isEditor || !Calidad.Corre(System.Environment.GetCommandLineArgs())) return;
            var go = new GameObject("CalidadAuto"); DontDestroyOnLoad(go);
            I = go.AddComponent<CalidadAuto>();
        }

        void Awake()
        {
            urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp) Escala = urp.renderScale;
        }

        void Update()
        {
            if (!urp || !Application.isFocused) { t = 0; cuadros = 0; return; }
            // línea hud: Opciones → Pantalla → Calidad. Liviana y Nítida dejan la escala fija; Automática sigue como siempre.
            float fija = Ajustes.EscalaFija(Opciones.Actual.calidad);
            if (fija > 0)
            {
                if (!Mathf.Approximately(fija, Escala)) { Escala = fija; urp.renderScale = fija; Debug.Log($"[Cosecha] Calidad fija: se dibuja al {fija * 100:0} %"); }
                t = 0; cuadros = 0; return;
            }
            float dt = Time.unscaledDeltaTime;
            if (espera > 0) { espera -= dt; return; }
            t += dt; cuadros++;
            if (t < Calidad.Ventana) return;
            Fps = cuadros / t; t = 0; cuadros = 0;
            float nueva = Calidad.Ajustar(Escala, Fps);
            if (Mathf.Approximately(nueva, Escala)) return;
            Escala = nueva; urp.renderScale = nueva; espera = Calidad.Reposo;
            Debug.Log($"[Cosecha] Calidad: {Fps:0} cuadros por segundo → se dibuja al {nueva * 100:0} %");
        }
    }
}
