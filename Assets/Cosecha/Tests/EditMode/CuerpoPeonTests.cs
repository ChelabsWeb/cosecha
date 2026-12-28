// El plantel con esqueleto: los siete modelos de verdad (sus huesos y sus clips), las poses de cada fase (PosesPeon.cs) y el
// cuerpo que las dibuja (CuerpoPeon.cs): que las manos y los pies lleguen a donde tienen que llegar.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Cosecha.Tests
{
    public sealed class CuerpoPeonTests
    {
        static readonly string[] Modelos = { "Curri", "Pepsi", "Porlan", "Canabbani", "Lebrote", "Bong", "Porrovic" };
        static string Fbx(string m) => "Assets/Cosecha/Art/Models/" + m + ".fbx";
        static GameObject Prefab(string m) { var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx(m)); Assert.IsNotNull(pf, "falta " + m + ".fbx"); return pf; }

        GameObject raiz; Peon peon;

        [TearDown]
        public void Limpiar() { peon?.Cuerpo?.Soltar(); if (raiz) Object.DestroyImmediate(raiz); raiz = null; peon = null; }

        // El empleado parado en el origen, mirando a +Z.
        CuerpoPeon Armar(string modelo, bool conClips = false)
        {
            int i = System.Array.FindIndex(Peones.Plantel, a => a.Modelo == modelo);
            raiz = new GameObject("cuadrilla de prueba");
            var cq = raiz.AddComponent<Cuadrilla>();
            var root = new GameObject(modelo); root.transform.SetParent(raiz.transform, false);
            peon = root.AddComponent<Peon>();
            peon.Armar(cq, Object.Instantiate(Prefab(modelo), root.transform).transform, conClips ? AssetDatabase.LoadAllAssetsAtPath(Fbx(modelo)).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToArray() : null, i, Peones.De(i), Vector3.zero, 0f);
            peon.transform.rotation = Quaternion.identity;
            return peon.Cuerpo;
        }
        Transform H(string n) { var t = PlantField.FindDeep(peon.transform, n); Assert.IsNotNull(t, "falta " + n); return t; }
        static void Poner(CuerpoPeon c, in PosePeon p, bool apoyado = false) => c.Mover(p, 0, 0, 0, Vector3.zero, 0, apoyado, 0.02f);

        // ---------- los modelos ----------
        [Test]
        public void Cada_modelo_trae_sus_huesos_en_una_sola_piel([ValueSource(nameof(Modelos))] string m)
        {
            var pf = Prefab(m);
            foreach (var h in CuerpoPeon.Huesos) Assert.IsNotNull(PlantField.FindDeep(pf.transform, h), m + " sin " + h);
            var pieles = pf.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Assert.AreEqual(1, pieles.Length, "una sola piel");
            int tris = 0; for (int i = 0; i < pieles[0].sharedMesh.subMeshCount; i++) tris += (int)pieles[0].sharedMesh.GetIndexCount(i) / 3;
            Assert.Less(tris, 18000, m);
            Assert.AreEqual(m != "Curri", PlantField.FindDeep(pf.transform, "Canasto") != null, "el canasto: todos menos Curri");
            Assert.AreEqual(m == "Porrovic", PlantField.FindDeep(pf.transform, "Raqueta") != null, "la raqueta: solo el que saca");
            Assert.AreEqual(m == "Porlan" || m == "Canabbani", PlantField.FindDeep(pf.transform, "PeloA") != null, "la melena: los de pelo largo");
        }

        [Test]
        public void Cada_modelo_trae_sus_clips([ValueSource(nameof(Modelos))] string m)
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(Fbx(m)).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).Select(c => c.name).ToArray();
            CollectionAssert.AreEquivalent(CuerpoPeon.Clips, clips);
        }

        [Test]
        public void El_plantel_es_el_de_los_modelos_con_esqueleto() => CollectionAssert.AreEqual(Modelos, Peones.Plantel.Select(a => a.Modelo).ToArray());

        [Test]
        public void Arranca_con_los_ojos_abiertos_y_el_canasto_guardado([ValueSource(nameof(Modelos))] string m)
        {
            Armar(m);
            Assert.AreEqual(0f, H("ParpadoL").localScale.y, 1e-4f); Assert.AreEqual(0f, H("ParpadoR").localScale.y, 1e-4f);
            if (peon.Cuerpo.Canasto) Assert.IsFalse(peon.Cuerpo.Canasto.gameObject.activeSelf);
            Assert.IsFalse(peon.Durmiendo);
            Vector3 f = H("Frente").position; f.y = 0;
            Assert.Less(Vector3.Angle(f, Vector3.forward), 1f, "mira a donde mira la raíz");
        }

        // ---------- fumar con vos (PosesPeon.Fuma.cs) ----------
        static PosePeon Convida(CuerpoPeon c, float tiende, float boca) => PosesPeon.Convida(tiende, boca, true, c.EnPecho(c.Boca), 0, 0, 0, 0);

        [Test]
        public void Al_pitar_las_yemas_quedan_en_los_labios([ValueSource(nameof(Modelos))] string m)
        {
            var c = Armar(m);
            for (int i = 0; i < 60; i++) Poner(c, Convida(c, 0, 1));    // los dedos se cierran de a poco
            Assert.Less(Vector3.Distance(c.Yemas, c.Boca), 0.11f, $"yemas {c.Yemas}, boca {c.Boca}");
            Assert.Greater(c.Yemas.z, c.Boca.z - 0.02f, "adelante de la cara, no adentro");
        }

        [Test]
        public void Para_agarrarlo_estira_la_mano_hacia_adelante([ValueSource(nameof(Modelos))] string m)
        {
            var c = Armar(m);
            for (int i = 0; i < 60; i++) Poner(c, Convida(c, 1, 0));
            Assert.Greater(c.Yemas.z, 0.45f, "adelante"); Assert.Less(Mathf.Abs(c.Yemas.x), 0.25f, "al medio");
            Assert.That(c.Yemas.y, Is.InRange(H("Cadera").position.y + 0.1f, c.Boca.y), "entre la cintura y la cara");
        }

        [Test]
        public void Palido_se_sienta_en_el_pasto_y_se_levanta([ValueSource(nameof(Modelos))] string m)
        {
            var c = Armar(m); float parado = H("Cadera").position.y;
            Poner(c, PosesPeon.Palido(5, 16));
            Assert.Less(H("Cadera").position.y, parado * 0.35f, "sentado"); Assert.Greater(H("Cadera").position.y, 0.02f, "no se entierra");
            Assert.Less(H("PieL").position.y, 0.35f); Assert.Greater(H("PieL").position.y, -0.02f);
            Poner(c, PosesPeon.Palido(16, 16)); Assert.AreEqual(parado, H("Cadera").position.y, 0.03f, "de pie");
        }

        [Test]
        public void Cada_pegue_se_nota_y_sin_pegue_no_cambia_nada()
        {
            var nada = new PosePeon(); PosesPeon.ConPegue(ref nada, 2, 0, 3f, true); Assert.AreEqual(new PosePeon(), nada);
            for (int e = 0; e < Razas.Count; e++)
            {
                float mueve = 0;
                for (float t = 0; t < 4; t += 0.1f) { var p = new PosePeon(); PosesPeon.ConPegue(ref p, e, 1, t, true); mueve = Mathf.Max(mueve, Mathf.Abs(p.cabeza) + Mathf.Abs(p.cabezaLado) + Mathf.Abs(p.adelante) + Mathf.Abs(p.lado)); }
                Assert.Greater(mueve, 5f, "pegue " + e);
            }
        }

        // ---------- el «noche, noche» ----------
        [Test]
        public void En_el_noche_noche_las_manos_de_Curri_quedan_juntas_contra_la_cara_del_lado_donde_apoya_la_cabeza()
        {
            var c = Armar("Curri");
            c.Posar(new Peones.Pose());
            float hombro = H("BrazoL").position.y;
            Assert.Less(c.ManoL.y, hombro - 0.4f, "sin pose, la mano cuelga"); Assert.Less(Mathf.Abs(c.ManoL.x - H("BrazoL").position.x), 0.12f, "pegada al cuerpo");

            c.Posar(Peones.PoseNoche);
            Vector3 mL = c.ManoL, mR = c.ManoR, cuello = H("Cabeza").position, cab = cuello + c.Mirada * new Vector3(0, 0.15f, 0);
            Assert.Less(Vector3.Distance(mL, mR), 0.12f, $"las manos juntas: {mL} y {mR}");
            Assert.Less(Vector3.Distance(mL, cab), 0.32f, $"la izquierda contra la cara: {mL}, cabeza {cab}");
            Assert.Less(Vector3.Distance(mR, cab), 0.32f, $"la derecha contra la cara: {mR}, cabeza {cab}");
            float lado = Mathf.Sign(cab.x - cuello.x);
            Assert.Greater((mL.x - cab.x) * lado, 0.08f, "la izquierda del lado donde cae la cabeza");
            Assert.Greater((mR.x - cab.x) * lado, 0.08f, "la derecha del lado donde cae la cabeza");
            Assert.Greater(Mathf.Min(mL.y, mR.y), hombro + 0.08f, "arriba de los hombros");
            Assert.Greater(Mathf.Min(mL.z, mR.z), cuello.z - 0.02f, "no atrás de la nuca");
        }

        [Test]
        public void En_el_noche_noche_cierra_los_ojos_cuando_ya_apoyo_la_cabeza()
        {
            Assert.AreEqual(0f, PosesPeon.Noche(0.1f).ojos, 1e-4f); Assert.AreEqual(1f, PosesPeon.Noche(0.5f).ojos, 1e-4f);
            var c = Armar("Curri");
            for (int i = 0; i < 3; i++) Poner(c, PosesPeon.Noche(1f));
            Assert.AreEqual(1f, H("ParpadoL").localScale.y, 0.01f);
        }

        // ---------- le pegan a la pelota ----------
        // Dónde está la pelota a los t segundos, con lo que le da Peon.Preparar.
        static Vector3 Pelota(Vector3 p, Vector3 v, float t) => p + v * t + 0.5f * Peones.Gravedad * t * t * Vector3.down;
        PosePeon Golpe(string m)
        {
            float t = peon.Golpea;
            return m == "Canabbani" ? PosesPeon.Volea(t) : m == "Porrovic" ? PosesPeon.Saque(t) : PosesPeon.Patea(0, m == "Pepsi", m == "Porlan" ? 1.35f : 1f);
        }

        [TestCase("Pepsi", "PuntaL", "PuntaR"), TestCase("Porlan", "PuntaR", "PuntaL")]
        public void El_pie_llega_a_la_pelota_y_el_otro_esta_apoyado(string m, string pega, string apoyo)
        {
            var c = Armar(m); Poner(c, Golpe(m));
            Vector3 pie = H(pega).position;
            Assert.AreEqual(0.75f, pie.z, 0.2f, "a la distancia de la pelota"); Assert.Less(pie.y, 0.35f); Assert.Less(Mathf.Abs(pie.x), 0.15f);
            Assert.Less(H(apoyo).position.y, 0.07f, "el otro, en el piso");
        }

        [Test]
        public void La_volea_le_pega_en_el_aire()
        {
            var c = Armar("Canabbani"); Poner(c, Golpe("Canabbani"));
            Vector3 b = Pelota(new Vector3(0, 1.3f, 0.5f), new Vector3(0, 4.6f, 1.1f), peon.Golpea), pie = H("PuntaR").position;
            Assert.Less(Vector3.Distance(b, pie), 0.35f, $"pelota {b}, pie {pie}");
        }

        [Test]
        public void El_saque_le_pega_con_el_encordado_bien_arriba()
        {
            var c = Armar("Porrovic"); c.Empunar(true); Poner(c, Golpe("Porrovic"));
            var r = H("Raqueta").GetComponent<Renderer>();
            Vector3 b = Pelota(new Vector3(-0.2f, 1.5f, 0.35f), new Vector3(0, 5.3f, 0.25f), peon.Golpea);
            Assert.Greater(r.bounds.max.y, 2.4f, "bien arriba"); Assert.Less(Vector3.Distance(r.bounds.ClosestPoint(b), b), 0.3f, $"pelota {b}, raqueta {r.bounds}");
        }

        [Test]
        public void La_raqueta_va_en_la_espalda_y_vuelve_a_la_mano()
        {
            var c = Armar("Porrovic"); Poner(c, PosesPeon.Lleva(0));
            var r = H("Raqueta");
            Assert.AreEqual("Pecho", r.parent.name); Assert.Less(r.GetComponent<Renderer>().bounds.center.z, -0.1f, "atrás");
            c.Empunar(true); Assert.AreEqual("ManoR", r.parent.name);
            Assert.Less(Vector3.Distance(r.position, H("AgarreR").position), 0.02f, "el mango en el puño");
        }

        [Test]
        public void Curri_suelta_con_la_mano_arriba_de_la_cabeza()
        {
            var c = Armar("Curri"); Poner(c, PosesPeon.Tira(PosesPeon.Suelta3 + 0.02f));
            Assert.Greater(c.ManoR.y, H("Cabeza").position.y + 0.3f);
        }

        // ---------- el canasto ----------
        [Test]
        public void El_canasto_va_entre_las_manos_y_queda_en_el_piso_mientras_cosecha()
        {
            var c = Armar("Pepsi"); c.Canasto.gameObject.SetActive(true);
            Poner(c, PosesPeon.Lleva(0));
            Vector3 medio = (c.ManoL + c.ManoR) * 0.5f;
            Assert.Less(Vector3.Distance(c.Canasto.position, medio), 0.05f); Assert.Greater(medio.z, 0.2f, "adelante del cuerpo");
            Assert.AreEqual(0.33f, Vector3.Distance(c.ManoL, c.ManoR), 0.06f, "las manos a los costados del canasto");
            for (int i = 0; i < 20; i++) Poner(c, PosesPeon.Cosecha(0), true);
            Assert.Less(c.Canasto.position.y, 0.2f, "en el piso");
        }

        // ---------- las poses ----------
        static IEnumerable<(string nombre, System.Func<float, PosePeon> f, float dura)> Todas()
        {
            yield return ("lleva", PosesPeon.Lleva, 1f); yield return ("vuelca", PosesPeon.Vuelca, 0.7f); yield return ("cosecha", PosesPeon.Cosecha, 2.5f); yield return ("tira", PosesPeon.Tira, 1f);
            yield return ("noche", PosesPeon.Noche, 1.5f); yield return ("lamenta", PosesPeon.Lamenta, 1.5f); yield return ("volea", PosesPeon.Volea, 1.1f); yield return ("saque", PosesPeon.Saque, 0.85f);
            yield return ("volcada", PosesPeon.Volcada, 1.3f); yield return ("rayo", PosesPeon.Rayo, 1.4f); yield return ("sienta", PosesPeon.Sienta, PosesPeon.SientaDura);
            yield return ("tiro libre", t => PosesPeon.Patea(t - 0.72f, true, 1f), 1.05f); yield return ("bombazo", t => PosesPeon.Patea(t - 0.72f, false, 1.35f), 1.05f);
            foreach (Golpe g in System.Enum.GetValues(typeof(Golpe))) { var q = g; yield return ("festeja " + g, t => PosesPeon.Festeja(q, t), 1.1f); }
        }

        [Test]
        public void Las_poses_no_pegan_saltos_y_ningun_pie_se_entierra()
        {
            const float dt = 0.005f;
            foreach (var (nombre, f, dura) in Todas())
            {
                var a = f(0);
                for (float t = 0; t <= dura; t += dt)
                {
                    var p = f(t); string cual = $"{nombre} a los {t:0.00} s";
                    Assert.GreaterOrEqual(Mathf.Min(p.pieL.y, p.pieR.y), -1e-3f, cual);
                    // lo más rápido que hay es el latigazo de una patada: unos 20 m/s
                    Assert.Less(Vector3.Distance(a.pieL, p.pieL), 22f * dt + 1e-3f, cual); Assert.Less(Vector3.Distance(a.pieR, p.pieR), 22f * dt + 1e-3f, cual);
                    Assert.Less(Vector3.Distance(a.cadera, p.cadera), 6f * dt + 1e-3f, cual); Assert.Less(Mathf.Abs(a.adelante - p.adelante), 700f * dt, cual);
                    foreach (var (x, y) in new[] { (a.L, p.L), (a.R, p.R) }) { Assert.Less(Vector3.Distance(x.mano, y.mano), 14f * dt + 1e-3f, cual); Assert.Less(Vector3.Angle(x.dedos, y.dedos), 1500f * dt + 1f, cual); }
                    a = p;
                }
            }
        }

        [Test]
        public void Ninguna_pose_rompe_el_esqueleto_de_nadie([ValueSource(nameof(Modelos))] string m)
        {
            var c = Armar(m); if (c.Canasto) c.Canasto.gameObject.SetActive(true);
            foreach (var (nombre, f, dura) in Todas())
                for (float t = 0; t <= dura; t += dura / 12f)
                {
                    Poner(c, f(t));
                    foreach (var h in CuerpoPeon.Huesos)
                    {
                        var x = H(h); Vector3 q = x.position;
                        Assert.IsFalse(float.IsNaN(q.x + q.y + q.z + x.rotation.w), $"{m}: {h} en {nombre}"); Assert.Less(q.magnitude, 3.4f, $"{m}: {h} en {nombre}");
                    }
                    Assert.Greater(Mathf.Min(H("PuntaL").position.y, H("PuntaR").position.y), -0.02f, $"{m}: un pie bajo el piso en {nombre} a los {t:0.00} s");
                    Assert.Greater(Mathf.Min(c.ManoL.y, c.ManoR.y), -0.02f, $"{m}: una mano bajo el piso en {nombre} a los {t:0.00} s");
                }
        }

        [Test]
        public void Se_sienta_en_el_pasto_y_se_levanta()
        {
            var c = Armar("Bong"); Poner(c, PosesPeon.Sienta(1.5f));
            Assert.AreEqual(0.17f, H("Cadera").position.y, 0.08f); Assert.Greater(H("PieL").position.z, 0.6f, "las piernas estiradas");
            Assert.Less(Mathf.Min(c.ManoL.y, c.ManoR.y), 0.16f, "apoyado en las manos"); Assert.Less(c.ManoL.z, -0.1f);
            Assert.AreEqual(0f, PosesPeon.Sienta(PosesPeon.SientaDura).cadera.y, 1e-3f);
        }

        [Test]
        public void Al_pasar_de_una_pose_a_otra_llega()
        {
            var a = PosesPeon.Rayo(0); var b = PosesPeon.Lleva(0);
            var m = PosePeon.Lerp(a, b, 1, 1);
            Assert.Less(Vector3.Distance(m.L.mano, b.L.mano), 1e-4f); Assert.AreEqual(b.pies, m.pies, 1e-5f); Assert.AreEqual(b.R.usa, m.R.usa, 1e-5f);
            // desde el braceo del clip, el brazo entra ya en su pose: no cruza el cuerpo buscándola
            var n = PoseBrazo.Lerp(default, b.L, 0.3f);
            Assert.AreEqual(0.3f, n.usa, 1e-5f); Assert.Less(Vector3.Distance(n.mano, b.L.mano), 1e-4f); Assert.AreEqual(1f, n.ik, 1e-5f);
        }

        [Test]
        public void El_pie_que_apoya_no_patina([ValueSource(nameof(Modelos))] string m, [Values(1.1f, 2.4f, 3.4f)] float v)
        {
            var c = Armar(m, true); var pies = new[] { H("PuntaL"), H("PuntaR") };
            const float dt = 0.01f; float corrido = 0, andado = 0;
            for (int i = 0; i < 30; i++) c.Mover(default, v, 0, 0, Vector3.zero, 0, false, dt);
            for (int i = 0; i < 300; i++)
            {
                int cual = pies[0].position.y < pies[1].position.y ? 0 : 1; float antes = pies[cual].position.z;
                peon.transform.position += Vector3.forward * v * dt; c.Mover(default, v, 0, 0, Vector3.zero, 0, false, dt);
                corrido += Mathf.Abs(pies[cual].position.z - antes); andado += v * dt;
            }
            Assert.Less(corrido / andado, 0.45f, "lo que patina el pie más bajo, por metro andado");
        }
    }
}
