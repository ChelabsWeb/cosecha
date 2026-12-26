using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // Los pistaccios donde se deposita (ROADMAP §8.49): cuándo abren la boca, cómo tragan, mastican y qué festejan.
    public sealed class ComilonTests
    {
        static int Pasa(ref Bocado b, bool quiere, float seg, float paso = 1f / 60f)
        {
            int listo = 0;
            for (float t = 0; t < seg - 1e-4f; t += paso) listo += Comilon.Tick(ref b, quiere, paso);
            return listo;
        }

        // ---------- abrir la boca ----------
        [Test]
        public void Abre_solo_si_venis_cargado_y_es_la_boca_que_te_toca()
        {
            Assert.IsTrue(Comilon.Quiere(true, 5, 3f, false));
            Assert.IsFalse(Comilon.Quiere(true, 0, 3f, false), "sin carga no hay nada que comer");
            Assert.IsFalse(Comilon.Quiere(false, 5, 3f, false), "le vas a tirar a otro");
            Assert.IsFalse(Comilon.Quiere(true, 5, Comilon.AbreDesde + 0.1f, false), "de lejos espera");
        }

        [Test]
        public void El_borde_no_titila()
        {
            float medio = (Comilon.AbreDesde + Comilon.CierraDesde) / 2;
            Assert.IsFalse(Comilon.Quiere(true, 5, medio, false));
            Assert.IsTrue(Comilon.Quiere(true, 5, medio, true));
        }

        [Test]
        public void La_boca_se_abre_rapido_y_se_cierra_si_te_vas()
        {
            var b = new Bocado();
            Pasa(ref b, true, 0.4f);
            Assert.Greater(b.abre, 0.9f);
            Pasa(ref b, false, 0.6f);
            Assert.Less(b.abre, 0.05f);
        }

        // ---------- tragar y masticar ----------
        [Test]
        public void Traga_mientras_siga_entrando_y_recien_despues_mastica()
        {
            var b = new Bocado();
            int listo = 0;
            for (int i = 0; i < 10; i++) { Comilon.Come(ref b, 3, true); listo += Pasa(ref b, false, Comilon.Espera * 0.6f); }
            Assert.AreEqual(0, listo, "todavía no terminó de comer");
            Assert.AreEqual(0f, b.mastica);
            Assert.Greater(b.abre, 0.9f, "la boca sigue abierta");
            listo = Pasa(ref b, false, Comilon.Espera);
            Assert.AreEqual(30, listo, "junta todo lo que entró en un solo festejo");
            Assert.Greater(b.mastica, 0f);
        }

        [Test]
        public void Lo_que_le_dan_los_empleados_lo_mastica_pero_no_lo_festeja()
        {
            var b = new Bocado();
            Comilon.Come(ref b, 40, false);
            int listo = Pasa(ref b, false, Comilon.Espera + 0.05f);
            Assert.AreEqual(0, listo);
            Assert.Greater(b.mastica, 0f);
            // mezclado: festeja solo lo tuyo
            b = new Bocado(); Comilon.Come(ref b, 40, false); Comilon.Come(ref b, 7, true);
            Assert.AreEqual(7, Pasa(ref b, false, Comilon.Espera + 0.05f));
        }

        [Test]
        public void Mastica_mas_rato_cuanto_mas_entro_y_termina()
        {
            Assert.Greater(Comilon.MasticaDe(500), Comilon.MasticaDe(1) * 1.5f);
            Assert.AreEqual(Comilon.MasticaDe(500), Comilon.MasticaDe(9999), 1e-4f, "con tope");
            var b = new Bocado(); Comilon.Come(ref b, 1, true);
            Pasa(ref b, false, Comilon.Espera + Comilon.MasticaDe(1) + 0.1f);
            Assert.AreEqual(0f, b.mastica);
            Assert.IsFalse(b.comiendo);
        }

        [Test]
        public void Masticando_cierra_la_boca_aunque_te_quede_carga_y_despues_la_vuelve_a_abrir()
        {
            var b = new Bocado(); Comilon.Come(ref b, 1, true);
            Pasa(ref b, true, Comilon.Espera + 0.3f);
            Assert.Greater(b.mastica, 0f); Assert.Less(b.abre, 0.2f);
            Pasa(ref b, true, 1.5f);
            Assert.Greater(b.abre, 0.9f);
        }

        [Test]
        public void Un_bocado_nuevo_corta_la_masticada()
        {
            var b = new Bocado(); Comilon.Come(ref b, 1, true);
            Pasa(ref b, false, Comilon.Espera + 0.1f);
            Assert.Greater(b.mastica, 0f);
            Comilon.Come(ref b, 1, true);
            Assert.AreEqual(0f, b.mastica); Assert.IsTrue(b.comiendo);
            Assert.GreaterOrEqual(b.abre, Comilon.AbreGolpe, "abre de golpe: si no, entra por la cáscara");
        }

        [Test]
        public void Nada_no_cuenta()
        {
            var b = new Bocado(); Comilon.Come(ref b, 0, true); Comilon.Come(ref b, -3, true);
            Assert.IsFalse(b.comiendo);
            Assert.AreEqual(0, Comilon.Tick(ref b, false, 0f));
        }

        // ---------- la pose ----------
        static PistaEstado Quieto() { var e = Pistaccio.Nuevo(); e.lejos = 0; return e; }

        [Test]
        public void Con_la_boca_abierta_se_le_ve_la_cara_y_no_salta()
        {
            var e = Quieto(); Pistaccio.Forzar(ref e, Reaccion.Contento, 1f); e.t = 0.2f;
            var p = Pistaccio.Pose(e, 0f, 1f);
            Assert.Greater(p.sube, 0.1f);
            Comilon.Poner(ref p, new Bocado { abre = 1f, comiendo = true }, false);
            Assert.AreEqual(Comilon.BocaAbre, p.boca, 0.01f);
            Assert.LessOrEqual(p.boca, Pistaccio.BocaTope);
            Assert.AreEqual(0f, p.sube, 1e-4f, "saltando se le escapan");
            Assert.AreEqual(0f, p.parpado, 1e-3f, "con los ojos bien abiertos");
            Assert.Greater(p.ojo, 1.1f);
            Assert.LessOrEqual(p.inclina, Pistaccio.InclinaTope);
            Assert.LessOrEqual(p.mandibula, Pistaccio.MandibulaTope + 1e-4f);
            var q = Pistaccio.Pose(Quieto(), 0f, 1f); Comilon.Poner(ref q, new Bocado { abre = 1f }, false);
            Assert.Less(q.boca - q.inclina, 18f, "los ojos no miran al cielo");
        }

        [Test]
        public void Masticando_mueve_la_boca_con_los_ojos_achinados()
        {
            float min = 99f, max = -99f; float dura = Comilon.MasticaDe(100);
            for (float t = 0.2f; t < dura - 0.25f; t += 0.02f)
            {
                var p = Pistaccio.Pose(Quieto(), 0f, 1f);
                Comilon.Poner(ref p, new Bocado { mastica = dura - t, masticaDura = dura }, false);
                min = Mathf.Min(min, p.boca); max = Mathf.Max(max, p.boca);
                Assert.AreEqual(Pistaccio.ParpadoContento, p.parpado, 1f);
            }
            Assert.Greater(max - min, 6f, "se tiene que notar");
            Assert.Less(max, Comilon.BocaAbre * 0.5f, "con la boca casi cerrada");
        }

        [Test]
        public void Dormido_come_sin_abrir_los_ojos()
        {
            var e = Quieto(); Pistaccio.Forzar(ref e, Reaccion.Dormido); e.t = 5f;
            var p = Pistaccio.Pose(e, 0f, 0f);
            Comilon.Poner(ref p, new Bocado { abre = 1f, comiendo = true }, true);
            Assert.AreEqual(Pistaccio.ParpadoDormido, p.parpado, 0.5f);
            Comilon.Poner(ref p, new Bocado { mastica = 0.5f, masticaDura = 1f }, true);
            Assert.AreEqual(Pistaccio.ParpadoDormido, p.parpado, 0.5f);
        }

        [Test]
        public void Sin_comer_la_pose_queda_igual()
        {
            var a = Pistaccio.Pose(Quieto(), 1.3f, 1f); var b = a;
            Comilon.Poner(ref b, new Bocado(), false);
            Assert.AreEqual(a, b);
        }
    }
}
