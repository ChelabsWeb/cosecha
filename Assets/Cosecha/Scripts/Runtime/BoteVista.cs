// El bote en la escena (Bote.cs): flota, cabecea con las olas y con la velocidad, gira el manubrio y la hélice, y le dice al
// agua (Cosecha/Mar) dónde dibujar la estela. Lleva un VehiculoVista solo para que el cuerpo sepa dónde sentarse y agarrarse.
using UnityEngine;

namespace Cosecha
{
    public sealed class BoteVista : MonoBehaviour
    {
        public VehiculoVista puesto;                 // asiento, puños y pies (no se maneja solo)
        public Transform cuerpo, helice, pies;       // lo que se mece · la hélice · dónde van los pies del jugador
        public Collider choque;                      // amarrado, no se lo atraviesa

        static readonly int IdBote = Shader.PropertyToID("_CosechaBote"), IdEstela = Shader.PropertyToID("_CosechaEstela");
        Quaternion manubrio0; Vector3 manubrioEje, heliceEje; bool medido; float giro, trompa, estela;

        void Medir()
        {
            if (medido) return; medido = true;
            if (puesto && puesto.manillar) { manubrio0 = puesto.manillar.localRotation; manubrioEje = puesto.manillar.InverseTransformDirection(transform.up); }
            if (helice) heliceEje = helice.InverseTransformDirection(transform.forward);
        }

        public void Poner(Vector2 p, float rumbo, float v, float timon, float dt)
        {
            Medir();
            float t = Time.time, corre = Mathf.Clamp01(v / Bote.AFondo), k = 1 - Mathf.Exp(-4f * dt);
            giro = Mathf.Lerp(giro, timon, k); trompa = Mathf.Lerp(trompa, corre, 1 - Mathf.Exp(-2.2f * dt));
            float sube = Mathf.Sin(t * 1.35f) * 0.035f + Mathf.Sin(t * 0.83f + 1.1f) * 0.03f + Mathf.Sin(t * 7.1f) * 0.012f * corre;
            transform.SetPositionAndRotation(new Vector3(p.x, Isla.Mar - Bote.Flota + sube + 0.05f * trompa, p.y), Quaternion.Euler(0, rumbo * Mathf.Rad2Deg, 0));
            float cabecea = -5.5f * trompa + Mathf.Sin(t * 1.1f + 0.6f) * 1.1f, rola = -giro * 7f * Mathf.Clamp01(v / 4f) + Mathf.Sin(t * 0.9f) * 1.5f;
            if (cuerpo) cuerpo.localRotation = Quaternion.Euler(cabecea, 0, rola);
            if (puesto && puesto.manillar) puesto.manillar.localRotation = manubrio0 * Quaternion.AngleAxis(giro * 24f, manubrioEje);
            if (helice) helice.Rotate(heliceEje, v * 160f * dt, Space.Self);
            estela = Mathf.MoveTowards(estela, corre, dt * 0.5f);
            Shader.SetGlobalVector(IdBote, new Vector4(p.x, p.y, Mathf.Sin(rumbo), Mathf.Cos(rumbo)));
            Shader.SetGlobalFloat(IdEstela, estela);
        }

        public void Amarrar() { estela = 0; giro = 0; Poner(Bote.Amarra, Bote.AmarraRumbo, 0, 0, 0); if (choque) choque.enabled = true; }

        // Amarrado se sigue meciendo solo; navegando lo mueve el juego (Game.Bote.cs).
        void Update()
        {
            var g = Game.I;
            if (g && !g.EnBote) Poner(Bote.Amarra, Bote.AmarraRumbo, 0, 0, Time.deltaTime);
        }
    }
}
