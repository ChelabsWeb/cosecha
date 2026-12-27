// El Gordo con esqueleto: los gestos (GestosGordo.cs) y el modelo de verdad (Gordo.fbx).
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Cosecha.Tests
{
    public class GestosGordoTests
    {
        GameObject go;
        [TearDown] public void Limpiar() { if (go) Object.DestroyImmediate(go); }

        [Test]
        public void Cada_frase_tiene_un_gesto_y_los_enojos_no_revolean_la_mano()
        {
            for (int i = -3; i < 12; i++)
            {
                Assert.AreEqual(GestoGordo.Golpe, GestosGordo.De("mostrador", i)); Assert.AreEqual(GestoGordo.Senala, GestosGordo.De("dorado", i));
                Assert.AreNotEqual(GestoGordo.Revolea, GestosGordo.De("lento", i)); Assert.AreNotEqual(GestoGordo.Revolea, GestosGordo.De("cuota_vencida", i));
                Assert.DoesNotThrow(() => GestosGordo.De(null, i));
            }
            Assert.AreNotEqual(GestosGordo.De("lento", 0), GestosGordo.De("lento", 1), "el azar cambia");
        }

        [Test]
        public void El_golpe_sube_y_llega_a_la_mesa_justo_cuando_pega()
        {
            Assert.AreEqual(0f, GestosGordo.AltoGolpe(0), 1e-4f);
            foreach (float g in GestosGordo.Golpes)
            {
                Assert.AreEqual(0f, GestosGordo.AltoGolpe(g), 0.002f, "apoyado al pegar"); Assert.Greater(GestosGordo.AltoGolpe(g - GestosGordo.Baja), GestosGordo.Alza * 0.9f, "y arriba un instante antes");
                Assert.IsTrue(GestosGordo.Pega(g - 0.01f, g + 0.01f)); Assert.IsFalse(GestosGordo.Pega(g + 0.01f, g + 0.02f));
            }
            Assert.AreEqual(0f, GestosGordo.AltoGolpe(3));
        }

        [Test]
        public void Las_manos_van_adelante_y_al_senalar_apuntan_al_jugador()
        {
            foreach (GestoGordo x in System.Enum.GetValues(typeof(GestoGordo)))
                for (float t = 0; t < 3; t += 0.05f)
                {
                    var m = GestosGordo.Mano(x, t, 1, Vector3.forward);
                    if (m.apoyada) { Assert.GreaterOrEqual(m.pos.y, 0f); continue; }
                    Assert.Greater(m.pos.z, 0.25f, x + ": delante de la panza"); Assert.Less(m.pos.magnitude, 0.75f, "le da el brazo"); Assert.AreEqual(1f, m.dir.magnitude, 0.02f);
                }
            Assert.Greater(GestosGordo.Mano(GestoGordo.Senala, 0, 0, new Vector3(0.5f, 0, 0.8f)).dir.x, 0.3f);
            Assert.Less(GestosGordo.Mano(GestoGordo.Senala, 0, 0, new Vector3(-0.5f, 0, 0.8f)).dir.x, -0.3f);
        }

        [Test]
        public void El_mate_sube_se_queda_y_baja()
        {
            Assert.AreEqual(0f, GestosGordo.Mate(-1)); Assert.AreEqual(0f, GestosGordo.Mate(0)); Assert.AreEqual(0f, GestosGordo.Mate(GestosGordo.Sorbo), 1e-4f);
            Assert.AreEqual(1f, GestosGordo.Mate(GestosGordo.Lleva + 0.5f), 1e-4f);
            Assert.Greater(GestosGordo.Espera(0), 5f); Assert.Less(GestosGordo.Espera(1), 30f);
        }

        Transform H(string n) { var t = PlantField.FindDeep(go.transform, n); Assert.IsNotNull(t, "falta " + n); return t; }
        void Poner() { var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Cosecha/Art/Models/Gordo.fbx"); Assert.IsNotNull(pf); go = Object.Instantiate(pf); }

        [Test]
        public void El_modelo_es_una_sola_piel_con_sus_huesos_y_los_rasgos_se_achican_para_abajo()
        {
            Poner();
            Assert.AreEqual(1, go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length); Assert.AreEqual(0, go.GetComponentsInChildren<MeshRenderer>(true).Length);
            foreach (var n in new[] { "Cuerpo", "Barriga", "Pecho", "Cabeza", "Ojos", "Boca", "CejaL", "CejaR", "Bigote", "HombroR", "HombroL", "BrazoR", "BrazoL", "AnteR", "AnteL", "ManoR", "ManoL", "Mate", "Bombilla", "Frente" }) H(n);
            Assert.AreEqual(1.63f, H("Cabeza").position.y, 0.01f, "el pivote del cuello: de ahí cuelgan el gorro y la barba del primo");
            foreach (var n in new[] { "Ojos", "Boca" }) Assert.Less(Vector3.Angle(H(n).up, Vector3.up), 2f, n + ": el alto es su eje Y");
        }

        [Test]
        public void Llevada_a_su_reposo_la_mano_deja_el_brazo_como_vino()
        {
            Poner();
            foreach (var l in new[] { "R", "L" })
            {
                Transform s = H("Brazo" + l), i = H("Ante" + l), m = H("Mano" + l);
                Quaternion qs = s.rotation, qi = i.rotation, qm = m.rotation; Vector3 pi = i.position;
                var b = new Miembro(s, i, m, m.position + (m.position - i.position), l == "R" ? 1 : -1, false, Vector3.zero, Vector3.up);
                b.Leer(); b.Alcanzar(m.position, i.position - (s.position + m.position) * 0.5f, qm, 1, 0);
                Assert.Less(Vector3.Distance(pi, i.position), 0.01f, l); Assert.Less(Quaternion.Angle(qs, s.rotation), 2f, l); Assert.Less(Quaternion.Angle(qi, i.rotation), 2f, l);
            }
        }
    }
}
