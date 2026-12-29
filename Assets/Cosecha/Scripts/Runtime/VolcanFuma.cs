// El volcán también fuma: cada tanto larga una ronda de anillos que suben, se abren y se deshacen, y entre medio le queda un
// hilito. Es de fondo: se ve desde todo el camino y desde el bote.
using UnityEngine;

namespace Cosecha
{
    public sealed class VolcanFuma : MonoBehaviour
    {
        public Material material;
        public const float Cada = 52f, Primera = 7f, Entre = 2.6f;   // segundos entre rondas, hasta la primera y entre anillos
        public const int PorRonda = 3, Bocanadas = 34;
        ParticleSystem ps; float reloj, hilo;

        // Cuántos anillos salen entre dos momentos.
        public static int Salen(float antes, float ahora)
        {
            int n = 0;
            for (int r = Mathf.Max(0, Mathf.FloorToInt((antes - Primera) / Cada) - 1); Primera + r * Cada <= ahora; r++)
                for (int k = 0; k < PorRonda; k++) { float t = Primera + r * Cada + k * Entre; if (t > antes && t <= ahora) n++; }
            return n;
        }

        void Start()
        {
            ps = gameObject.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.playOnAwake = false; m.loop = false; m.maxParticles = 400; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startSpeed = 0;
            var e = ps.emission; e.enabled = false; var s = ps.shape; s.enabled = false;
            var c = ps.colorOverLifetime; c.enabled = true; var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.12f), new GradientAlphaKey(0.75f, 0.55f), new GradientAlphaKey(0, 1) });
            c.color = g;
            var z = ps.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 0.7f, 1, 1.9f));
            var l = ps.limitVelocityOverLifetime; l.enabled = true; l.limit = 100; l.dampen = 0; l.drag = 0.10f; l.multiplyDragByParticleSize = false; l.multiplyDragByParticleVelocity = false;
            var r = GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = material; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = 0.6f;
            ps.Play();
        }

        void Update()
        {
            var g = Game.I; if (!ps || (g && g.EnCueva)) return;
            float dt = Time.deltaTime, antes = reloj; reloj += dt;
            for (int i = Salen(antes, reloj); i > 0; i--) Anillo();
            hilo -= dt; if (hilo > 0) return;
            hilo = 0.9f;
            var ep = new ParticleSystem.EmitParams { position = transform.position + Random.insideUnitSphere * 1.6f, velocity = new Vector3(-0.5f, 1.7f, -0.3f) + Random.insideUnitSphere * 0.3f, startColor = new Color(1, 0.97f, 0.93f, 0.20f), startSize = Random.Range(3.5f, 5f), startLifetime = Random.Range(9f, 12f), rotation = Random.Range(0, 360f) };
            ps.Emit(ep, 1);
        }

        public void Anillo()
        {
            float fase = Random.value * Mathf.PI * 2;
            for (int i = 0; i < Bocanadas; i++)
            {
                float a = fase + 2 * Mathf.PI * i / Bocanadas; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var ep = new ParticleSystem.EmitParams { position = transform.position + d * 4.5f, velocity = Vector3.up * 4.6f + d * 0.95f + new Vector3(-0.4f, 0, -0.25f), startColor = new Color(1, 0.98f, 0.93f, 0.85f), startSize = Random.Range(3.6f, 4.4f), startLifetime = Random.Range(12.5f, 14f), rotation = Random.Range(0, 360f) };
                ps.Emit(ep, 1);
            }
        }
    }
}
