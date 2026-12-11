// Partículas: hojitas al cosechar, monedas/oro en la tolva, chispas del cogollo dorado y estela de la succión.
using UnityEngine;

namespace Cosecha
{
    public sealed class Fx : MonoBehaviour
    {
        public Material particleMaterial;   // URP Particles/Unlit con textura redonda suave
        public Material leafMaterial;       // opcional: textura de hojita

        public static readonly Color[] LeafColors = { new Color32(0x3f, 0x8a, 0x3c, 255), new Color32(0x6f, 0xb0, 0x45, 255), new Color32(0x9f, 0xd0, 0x5a, 255) };
        public static readonly Color[] GoldColors = { new Color32(0xff, 0xcc, 0x3d, 255), new Color32(0xff, 0xe0, 0x8a, 255), new Color32(0xff, 0xf4, 0xcf, 255) };
        public static readonly Color[] CoinColors = { new Color32(0xff, 0xcc, 0x3d, 255), new Color32(0xff, 0xe0, 0x8a, 255) };

        ParticleSystem bits, glow, streak, humo, aros;
        float sparkAcc, streakAcc, humoAcc, llamaAcc, exhalaAcc;

        void Awake()
        {
            bits = Make("Bits", leafMaterial ? leafMaterial : particleMaterial, 600, 7f, true);
            glow = Make("Brillos", particleMaterial, 400, 0f, false);
            streak = Make("Succion", particleMaterial, 500, 0f, false, true);
            // humo: crece, se frena y se enrula con un poco de ruido
            humo = Make("Humo", particleMaterial, 600, -0.25f, false);
            var sz = humo.sizeOverLifetime; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 0.45f, 1, 2.8f));
            var lim = humo.limitVelocityOverLifetime; lim.limit = 100; lim.drag = 1.1f; lim.multiplyDragByParticleSize = false; lim.multiplyDragByParticleVelocity = false;
            Enrular(humo, 0.16f);
            var hc = humo.colorOverLifetime; var hg = new Gradient();
            hg.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                       new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.12f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0, 1) });
            hc.color = hg;
            // anillos: bocanadas en ronda que se abren y se frenan
            aros = Make("Anillos", particleMaterial, 600, 0f, false);
            var az = aros.sizeOverLifetime; az.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1f, 1, 2.6f));
            var al = aros.limitVelocityOverLifetime; al.limit = 100; al.drag = 1.25f; al.multiplyDragByParticleSize = false; al.multiplyDragByParticleVelocity = false;
            Enrular(aros, 0.05f);
            var ac = aros.colorOverLifetime; var ag = new Gradient();
            ag.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                       new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.08f), new GradientAlphaKey(0.75f, 0.55f), new GradientAlphaKey(0, 1) });
            ac.color = ag;
        }

        static void Enrular(ParticleSystem ps, float fuerza)
        {
            var n = ps.noise; n.enabled = true; n.strength = fuerza; n.frequency = 1.4f; n.scrollSpeed = 0.35f; n.damping = true; n.octaveCount = 2; n.quality = ParticleSystemNoiseQuality.Medium;
        }

        // ───────── fumar ─────────
        static readonly Color[] Chispa = { new Color(1.8f, 0.9f, 0.3f), new Color(1.6f, 0.6f, 0.15f), new Color(2f, 1.3f, 0.5f) };

        public void Chispas(Vector3 at, int n = 10)
        {
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < n; i++)
            {
                ep.position = at; ep.velocity = Random.onUnitSphere * Random.Range(0.25f, 0.7f) + Vector3.up * 0.35f;
                ep.startColor = Chispa[Random.Range(0, Chispa.Length)]; ep.startSize = Random.Range(0.004f, 0.009f); ep.startLifetime = Random.Range(0.18f, 0.4f);
                glow.Emit(ep, 1);
            }
        }

        // llama del encendedor: lengüitas que suben rápido y se apagan
        static readonly Color[] Fuego = { new Color(2.2f, 1.5f, 0.55f), new Color(2.4f, 1.1f, 0.3f), new Color(1.6f, 1.7f, 2.2f) };
        public void Llama(Vector3 at, float dt)
        {
            llamaAcc += dt * 90;
            var ep = new ParticleSystem.EmitParams();
            while (llamaAcc >= 1)
            {
                llamaAcc -= 1;
                bool base_ = Random.value < 0.18f;   // el azulcito de abajo
                ep.position = at + Random.insideUnitSphere * 0.0015f;
                ep.velocity = new Vector3(Random.Range(-0.02f, 0.02f), base_ ? 0.03f : Random.Range(0.16f, 0.26f), Random.Range(-0.02f, 0.02f));
                ep.startColor = base_ ? Fuego[2] : Fuego[Random.Range(0, 2)];
                ep.startSize = base_ ? 0.009f : Random.Range(0.011f, 0.016f); ep.startLifetime = base_ ? 0.07f : Random.Range(0.08f, 0.13f);
                glow.Emit(ep, 1);
            }
        }

        // hilo de humo de la brasa: sube finito, se ensancha y se enrula. k: cuánto humea (brasa).
        public void Humo(Vector3 at, float dt, float k = 1f)
        {
            humoAcc += dt * 26f * k;
            var ep = new ParticleSystem.EmitParams();
            while (humoAcc >= 1)
            {
                humoAcc -= 1;
                ep.position = at + Random.insideUnitSphere * 0.002f;
                ep.velocity = new Vector3(Random.Range(-0.02f, 0.02f), Random.Range(0.16f, 0.26f), Random.Range(-0.02f, 0.02f));
                float g = Random.Range(0.82f, 0.92f); ep.startColor = new Color(g, g * 1.02f, g * 1.08f, 0.46f);   // humo de la punta: azulado
                ep.startSize = Random.Range(0.011f, 0.017f); ep.startLifetime = Random.Range(1.5f, 2.2f);
                ep.rotation = Random.Range(0, 360f);
                humo.Emit(ep, 1);
            }
        }

        // largar el humo: un chorro que sale de la boca durante la exhalación (lo llama Game cuadro a cuadro)
        public void Exhalar(Vector3 at, Vector3 fwd, float dt, float k = 1f)
        {
            exhalaAcc += dt * 55f * k;
            var ep = new ParticleSystem.EmitParams();
            while (exhalaAcc >= 1)
            {
                exhalaAcc -= 1;
                ep.position = at + Random.insideUnitSphere * 0.012f;
                ep.velocity = fwd * Random.Range(0.7f, 1.2f) * (0.4f + 0.6f * k) + Random.insideUnitSphere * 0.1f + Vector3.up * 0.06f;
                float g = Random.Range(0.9f, 1f); ep.startColor = new Color(g, g * 0.985f, g * 0.96f, 0.4f);   // humo de la boca: más blanco
                ep.startSize = Random.Range(0.03f, 0.05f); ep.startLifetime = Random.Range(1.3f, 2f);
                ep.rotation = Random.Range(0, 360f);
                humo.Emit(ep, 1);
            }
        }

        // bocanada: la nube de golpe al toser
        public void Bocanada(Vector3 at, Vector3 fwd, int n = 26, float fuerza = 1f)
        {
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < n; i++)
            {
                ep.position = at + Random.insideUnitSphere * 0.04f;
                ep.velocity = (fwd * Random.Range(0.8f, 1.8f) + Random.insideUnitSphere * 0.5f + Vector3.up * 0.15f) * fuerza;
                float g = Random.Range(0.88f, 1f); ep.startColor = new Color(g, g * 0.98f, g * 0.95f, 0.38f);
                ep.startSize = Random.Range(0.04f, 0.08f); ep.startLifetime = Random.Range(1.1f, 1.9f);
                ep.rotation = Random.Range(0, 360f);
                humo.Emit(ep, 1);
            }
        }

        // anillo de humo: una ronda de bocanadas chiquitas que avanza y se abre. right/up: el plano del anillo.
        public const int PorAnillo = 44;
        public void Anillo(Vector3 at, Vector3 fwd, Vector3 right, Vector3 up, float velocidad = 1.5f)
        {
            var ep = new ParticleSystem.EmitParams();
            float fase = Random.value * Mathf.PI * 2;
            for (int i = 0; i < PorAnillo; i++)
            {
                float a = fase + 2 * Mathf.PI * i / PorAnillo;
                Vector3 d = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                ep.position = at + d * 0.022f;
                ep.velocity = fwd * velocidad * Random.Range(0.97f, 1.03f) + d * 0.34f + Vector3.up * 0.05f;
                ep.startColor = new Color(0.96f, 0.95f, 0.93f, 0.4f);
                ep.startSize = Random.Range(0.026f, 0.032f); ep.startLifetime = Random.Range(1.9f, 2.2f);
                ep.rotation = Random.Range(0, 360f);
                aros.Emit(ep, 1);
            }
        }

        ParticleSystem Make(string name, Material m, int max, float gravity, bool spin, bool stretch = false)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.playOnAwake = false; main.loop = false; main.maxParticles = max; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity / 9.81f; main.startSpeed = 0; main.startLifetime = 1;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = gr;
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, 0.2f));
            var limit = ps.limitVelocityOverLifetime; limit.enabled = !stretch; limit.dampen = 0.15f; limit.limit = 30;
            if (spin) { var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-6, 6); }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.renderMode = stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (stretch) { r.velocityScale = 0.04f; r.lengthScale = 1.5f; }
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        public void Burst(Vector3 at, int n, Color[] colors, float speed)
        {
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < n; i++)
            {
                ep.position = at + Random.insideUnitSphere * 0.12f;
                var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * 1.2f + 0.3f;
                ep.velocity = d * speed * Random.Range(0.5f, 1.1f);
                ep.startColor = colors[Random.Range(0, colors.Length)];
                ep.startSize = Random.Range(0.035f, 0.07f);
                ep.startLifetime = Random.Range(0.6f, 1.2f);
                ep.rotation = Random.Range(0, 360f);
                bits.Emit(ep, 1);
            }
        }

        public void Sparkle(Vector3 at, float dt)
        {
            sparkAcc += dt * 6;
            var ep = new ParticleSystem.EmitParams();
            while (sparkAcc >= 1)
            {
                sparkAcc -= 1;
                ep.position = at + Random.insideUnitSphere * 0.13f;
                ep.velocity = new Vector3(0, 0.35f, 0);
                ep.startColor = new Color(1.6f, 1.25f, 0.45f);
                ep.startSize = Random.Range(0.02f, 0.04f);
                ep.startLifetime = Random.Range(0.6f, 1f);
                glow.Emit(ep, 1);
            }
        }

        // aire que entra a la boquilla: partículas que nacen en el cono y corren hacia la boca
        public void SuckStreaks(float dt, Vector3 camPos, Quaternion camRot, Reach R, Vector3 nozzle)
        {
            streakAcc += dt * 70;
            var ep = new ParticleSystem.EmitParams();
            while (streakAcc >= 1)
            {
                streakAcc -= 1;
                float d = Random.Range(1f, R.R), ang = Random.Range(0, Mathf.PI * 2), rr = d * Mathf.Tan(R.Cone) * Random.Range(0.3f, 1.3f);
                Vector3 p = camPos + camRot * new Vector3(Mathf.Cos(ang) * rr, Mathf.Sin(ang) * rr, d);
                float life = Random.Range(0.18f, 0.32f);
                ep.position = p;
                ep.velocity = (nozzle - p) / life;
                ep.startColor = new Color(1f, 0.97f, 0.86f, 0.55f);
                ep.startSize = Random.Range(0.012f, 0.022f);
                ep.startLifetime = life;
                streak.Emit(ep, 1);
            }
        }
    }
}
