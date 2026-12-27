// Los cuerpos con esqueleto: las cuentas del paso (Paso.cs) y el rasta de verdad (Rasta.fbx) con sus huesos y sus clips.
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Cosecha.Tests
{
    public class PasoTests
    {
        const string Fbx = "Assets/Cosecha/Art/Models/Rasta.fbx";
        GameObject cuerpo; Animador anim;

        [TearDown]
        public void Limpiar() { anim?.Soltar(); anim = null; if (cuerpo) Object.DestroyImmediate(cuerpo); }

        static AnimationClip[] Clips() => AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToArray();
        Transform H(string n) { var t = PlantField.FindDeep(cuerpo.transform, n); Assert.IsNotNull(t, "falta " + n); return t; }

        // El modelo parado en el origen, mirando a +Z, en su postura de reposo.
        void Poner()
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx); Assert.IsNotNull(pf, "falta Rasta.fbx");
            cuerpo = new GameObject("Cuerpo");
            var m = Object.Instantiate(pf, cuerpo.transform); m.transform.localPosition = Vector3.zero;
            Vector3 f = H("Frente").position; f.y = 0;
            m.transform.RotateAround(Vector3.zero, Vector3.up, Vector3.SignedAngle(f, Vector3.forward, Vector3.up));
        }
        void Animar(string clip, float t)
        {
            if (anim == null) anim = new Animador(cuerpo.GetComponentInChildren<Animator>(), Clips());
            anim.Limpiar(); anim.Poner(clip, 1, t); anim.Evaluar();
        }

        // ---------- las cuentas ----------
        [Test]
        public void La_mezcla_suma_uno_y_cambia_de_a_poco()
        {
            float antes = -1; var a = Paso.Mezcla(0);
            Assert.AreEqual(1f, a.quieto, 1e-5f);
            for (float v = 0; v < 12f; v += 0.05f)
            {
                var m = Paso.Mezcla(v);
                Assert.AreEqual(1f, m.Suma, 1e-4f, $"a {v:0.0} m/s");
                float cual = m.camina + 2 * m.trota + 3 * m.corre;
                Assert.GreaterOrEqual(cual, antes - 1e-4f, "más rápido nunca vuelve al clip de antes"); Assert.Less(cual - Mathf.Max(antes, 0), 0.2f, "sin saltos");
                antes = cual;
            }
            Assert.AreEqual(1f, Paso.Mezcla(Paso.VelCamina).camina, 0.01f); Assert.AreEqual(1f, Paso.Mezcla(Paso.VelTrota).trota, 0.01f); Assert.AreEqual(1f, Paso.Mezcla(20f).corre, 0.01f);
        }

        [Test]
        public void A_la_velocidad_de_cada_clip_el_ciclo_dura_lo_que_dura_el_clip()
        {
            Poner(); var c = Clips();
            float L(string n) => c.First(x => x.name == n).length;
            Assert.AreEqual(L("Camina"), Paso.Ciclo(Paso.VelCamina) / Paso.VelCamina, 0.03f);
            Assert.AreEqual(L("Trota"), Paso.Ciclo(Paso.VelTrota) / Paso.VelTrota, 0.03f);
            Assert.AreEqual(L("Corre"), Paso.Ciclo(Paso.VelCorre) / Paso.VelCorre, 0.03f);
            float f = 0; for (int i = 0; i < 100; i++) f += Paso.Avanza(0, 4f, 0.01f);
            Assert.AreEqual(4f / Paso.Ciclo(4f), f, 1e-3f); Assert.AreEqual(0.3f, Paso.Avanza(0.3f, 0, 0.1f), 1e-5f, "quieto no avanza");
        }

        [Test]
        public void La_caida_entra_de_golpe_y_se_va_y_corriendo_se_nota_menos()
        {
            Assert.AreEqual(0f, Paso.Cae(-1, 0)); Assert.AreEqual(0f, Paso.Cae(Paso.CaeDura, 0)); Assert.AreEqual(0f, Paso.Cae(99, 0));
            Assert.Greater(Paso.Cae(0.1f, 0), 0.7f); Assert.Less(Paso.Cae(0.1f, 6), 0.35f);
            Assert.Less(Paso.Cae(0.45f, 0), 0.1f);
        }

        [Test]
        public void El_pase_arranca_y_termina_en_su_lugar_y_cruza_la_pierna_de_alla()
        {
            Assert.AreEqual(0f, Paso.Pase(0)); Assert.AreEqual(1f, Paso.Pase(1));
            Assert.AreEqual(0f, Paso.Arco(0, 1), 1e-5f); Assert.AreEqual(1f, Paso.Arco(0.5f, 1), 1e-5f); Assert.AreEqual(0f, Paso.Arco(1, 1), 1e-5f);
            Assert.IsTrue(Paso.CruzaDerecha(-1), "viniendo de la izquierda pasa la derecha"); Assert.IsFalse(Paso.CruzaDerecha(1));
        }

        [Test]
        public void El_resorte_llega_y_no_explota_con_cuadros_largos()
        {
            foreach (float dt in new[] { 0.005f, 0.016f, 0.05f, 0.2f })
            {
                float x = 0, v = 0, max = 0;
                for (float t = 0; t < 3; t += dt) { Paso.Resorte(ref x, ref v, 1, 160, 14, dt); max = Mathf.Max(max, Mathf.Abs(x)); }
                Assert.AreEqual(1f, x, 0.01f, $"dt {dt}"); Assert.Less(max, 1.6f);
            }
        }

        [Test]
        public void El_parpadeo_es_corto_y_cada_tanto()
        {
            int cerrado = 0, n = 0; for (float t = 0; t < 60; t += 0.01f) { n++; if (Paso.Parpadeo(t) > 0.5f) cerrado++; Assert.That(Paso.Parpadeo(t), Is.InRange(0f, 1f)); }
            Assert.That(cerrado / (float)n, Is.InRange(0.01f, 0.08f));
        }

        // ---------- el modelo ----------
        [Test]
        public void El_rasta_es_una_sola_piel_con_todos_sus_huesos()
        {
            Poner();
            var pieles = cuerpo.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Assert.AreEqual(1, pieles.Length); Assert.AreEqual(0, cuerpo.GetComponentsInChildren<MeshRenderer>(true).Length);
            Assert.Less(pieles[0].sharedMesh.triangles.Length / 3, 14000);
            foreach (var n in new[] { "Raiz", "Cadera", "Torso", "Pecho", "Cuello", "Cabeza", "Labios", "Soplo", "ParpadoL", "ParpadoR", "Boca", "Espalda", "Rasta0A", "Rasta8B" }) H(n);
            foreach (var l in "LR") foreach (var n in new[] { "Hombro", "Brazo", "Ante", "Mano", "Indice1", "Indice2", "Dedos1", "Dedos2", "Pulgar1", "Pulgar2", "Agarre", "Pierna", "Pant", "Pie", "Punta" }) H(n + l);
            Assert.AreEqual(0.92f, H("Cadera").position.y, 0.01f, "en metros y parado: " + H("Cadera").position);
            Assert.Less(H("BrazoL").position.x, -0.15f, "mirando a +Z, su izquierda es -X"); Assert.Greater(H("BrazoR").position.x, 0.15f);
            Assert.AreEqual("ManoR", H("AgarreR").parent.name); Assert.Less(Vector3.Distance(H("AgarreR").position, H("ManoR").position), 0.16f);
            Assert.Greater(H("Boca").position.z, 0.1f); Assert.That(H("Boca").position.y, Is.InRange(1.5f, 1.65f));
        }

        [Test]
        public void Trae_los_clips_y_solo_el_salto_y_la_caida_no_dan_vueltas()
        {
            var c = Clips();
            foreach (var n in new[] { "Quieto", "Camina", "Trota", "Corre", "Salta", "Aire", "Cae", "Sentado" })
            {
                var x = c.FirstOrDefault(k => k.name == n); Assert.IsNotNull(x, "falta el clip " + n);
                Assert.Greater(x.length, 0.5f); Assert.AreEqual(n != "Salta" && n != "Cae", x.isLooping, n);
            }
        }

        [Test]
        public void Caminando_los_pies_se_alternan_y_uno_siempre_pisa()
        {
            Poner(); float largo = Clips().First(c => c.name == "Camina").length, sepMax = 0, sepMin = 0;
            for (int i = 0; i < 16; i++)
            {
                Animar("Camina", largo * i / 16);
                Vector3 l = H("PuntaL").position, r = H("PuntaR").position;
                float sep = l.z - r.z; sepMax = Mathf.Max(sepMax, sep); sepMin = Mathf.Min(sepMin, sep);
                Assert.Less(Mathf.Min(l.y, r.y), 0.08f, "siempre hay un pie en el piso"); Assert.Greater(Mathf.Min(l.y, r.y), -0.03f, "y no se hunde");
                Assert.Greater(H("Cabeza").position.y, 1.35f);
            }
            Assert.Greater(sepMax, 0.25f); Assert.Less(sepMin, -0.25f);
        }

        [Test]
        public void Sentado_dobla_las_rodillas_y_el_clip_vuelve_igual_a_dar_lo_mismo()
        {
            Poner(); Animar("Sentado", 0);
            Vector3 cad = H("Cadera").position, rod = H("PantL").position; Assert.Greater(rod.z - cad.z, 0.25f, "los muslos adelante");
            Animar("Corre", 0.2f); Animar("Sentado", 0);
            Assert.Less(Vector3.Distance(cad, H("Cadera").position), 1e-3f); Assert.Less(Vector3.Distance(rod, H("PantL").position), 1e-3f);
        }

        // ---------- los miembros ----------
        Miembro Brazo(string l, float lado) => new Miembro(H("Brazo" + l), H("Ante" + l), H("Mano" + l), H("Dedos1" + l).position, lado, false, Vector3.forward, Vector3.forward);
        Miembro Pierna(string l, float lado) => new Miembro(H("Pierna" + l), H("Pant" + l), H("Pie" + l), H("Punta" + l).position, lado, true, Vector3.forward, Vector3.up);

        [Test]
        public void La_mano_llega_adonde_se_le_pide_con_el_codo_para_atras_y_el_pulgar_arriba()
        {
            Poner();
            foreach (var (l, lado) in new[] { ("L", -1f), ("R", 1f) })
            {
                var b = Brazo(l, lado); b.Leer();
                Vector3 meta = b.sup.position + new Vector3(0, -0.1f, 0.38f);
                b.Alcanzar(meta, new Vector3(lado * 0.3f, -1, -0.3f), b.Punta(Vector3.forward, Vector3.up), 1);
                Assert.Less(Vector3.Distance(meta, b.punta.position), 0.005f, l);
                Assert.Less(b.inf.position.y, Mathf.Min(b.sup.position.y, meta.y), "el codo abajo");
                Vector3 pulgar = H("Pulgar2" + l).position - H("Dedos1" + l).position;
                Assert.Greater(pulgar.y, 0.02f, "el pulgar queda arriba"); Assert.Greater((H("Dedos1" + l).position - b.punta.position).z, 0.05f, "los dedos adelante");
                b.Leer(); var antes = b.sup.rotation; b.Alcanzar(meta + Vector3.up, Vector3.down, b.punta.rotation, 0); Assert.AreEqual(antes, b.sup.rotation, "sin peso no toca el clip");
            }
        }

        [Test]
        public void Estirado_llega_mas_lejos_y_la_mano_no_crece()
        {
            Poner(); var b = Brazo("R", 1); Vector3 meta = b.sup.position + new Vector3(0, -0.1f, (b.lSup + b.lInf) * 1.3f);
            b.Leer(); b.Alcanzar(meta, Vector3.down, b.punta.rotation, 1); Assert.Greater(Vector3.Distance(meta, b.punta.position), 0.1f, "sin estirar no llega");
            b.Estirar(1.4f); b.Alcanzar(meta, Vector3.down, b.punta.rotation, 1);
            Assert.Less(Vector3.Distance(meta, b.punta.position), 0.005f); Assert.AreEqual(1f, b.punta.lossyScale.x, 1e-3f);
        }

        [Test]
        public void El_brazo_apuntado_deja_el_antebrazo_en_esa_direccion()
        {
            Poner(); var b = Brazo("R", 1); b.Leer();
            Vector3 d = new Vector3(0.1f, 0.3f, 1).normalized;
            b.Apuntar(Vector3.down, d, Vector3.right, 1);
            Assert.Less(Vector3.Angle(d, b.punta.position - b.inf.position), 1f); Assert.Less(Vector3.Angle(Vector3.down, b.inf.position - b.sup.position), 1f);
        }

        [Test]
        public void La_pierna_llega_al_pedal_con_la_rodilla_para_adelante()
        {
            Poner(); var p = Pierna("L", -1); p.Leer();
            Vector3 meta = p.sup.position + new Vector3(0, -0.45f, 0.35f);
            p.Alcanzar(meta, Vector3.forward + Vector3.up * 0.4f, p.punta.rotation, 1, 0);
            Assert.Less(Vector3.Distance(meta, p.punta.position), 0.005f); Assert.Greater(p.inf.position.z, p.sup.position.z + 0.2f);
        }

        [Test]
        public void Cerrar_los_dedos_los_lleva_hacia_la_palma()
        {
            Poner();
            foreach (var (l, lado) in new[] { ("L", -1f), ("R", 1f) })
            {
                var d = new Dedos(H, l, lado, Vector3.forward);
                float Al() => Vector3.Distance(H("Indice2" + l).position, H("Agarre" + l).position);
                d.Cerrar(Vector3.zero, 1); float abierta = Al(); d.Cerrar(new Vector3(60, 60, 20), 1);
                Assert.Less(Al(), abierta - 0.004f, $"{l}: de {abierta:0.000} a {Al():0.000}");
            }
        }

        [Test]
        public void La_rasta_se_queda_atras_y_vuelve_sin_pasarse_del_tope()
        {
            Poner(); Transform cab = H("Cabeza"), a = H("Rasta0A"), b = H("Rasta0B");
            Vector3 d0 = cab.InverseTransformDirection(b.position - a.position);
            var c = new Colgante(a, b, b.position + (b.position - a.position).normalized * 0.09f);
            for (int i = 0; i < 90; i++) c.Mover(0.016f);
            Vector3 quieta = b.position; float max = 0;
            for (int i = 0; i < 20; i++) { cuerpo.transform.position += Vector3.forward * 0.12f; c.Mover(0.016f); max = Mathf.Max(max, Vector3.Angle(cab.TransformDirection(d0), b.position - a.position)); }
            Assert.Greater(max, 5f, "corriendo se mueve"); Assert.LessOrEqual(max, Colgante.Tope + 1f);
            for (int i = 0; i < 150; i++) c.Mover(0.016f);
            Assert.Less(Vector3.Distance(quieta + cuerpo.transform.position, b.position), 0.01f, "y vuelve a su lugar");
        }
    }
}
