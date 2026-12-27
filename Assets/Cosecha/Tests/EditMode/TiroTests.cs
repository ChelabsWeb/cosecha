using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // 13/12: la animación del tiro a la tolva (ROADMAP §8.7): salida con rebote, trago y golpe de la tolva.
    public sealed class TiroTests
    {
        [Test]
        public void La_salida_arranca_chica_se_pasa_y_se_asienta()
        {
            Assert.AreEqual(Tiro.SalidaDesde, Tiro.Salida(0), 1e-5f);
            Assert.AreEqual(Tiro.SalidaDesde, Tiro.Salida(-1), 1e-5f);
            Assert.AreEqual(1f, Tiro.Salida(Tiro.SalidaDur), 1e-5f);
            Assert.AreEqual(1f, Tiro.Salida(5), 1e-5f);
            float max = 0;
            for (float t = 0; t <= Tiro.SalidaDur; t += 0.002f) max = Mathf.Max(max, Tiro.Salida(t));
            Assert.Greater(max, 1.08f, "tiene que pasarse de tamaño para que se note el rebote");
            Assert.Less(max, 1.2f, "sin pasarse tanto que parezca otro bulto");
        }

        [Test]
        public void La_salida_es_continua()
        {
            float antes = Tiro.Salida(0);
            for (float t = 0.001f; t <= Tiro.SalidaDur + 0.01f; t += 0.001f)
            {
                float ahora = Tiro.Salida(t);
                Assert.Less(Mathf.Abs(ahora - antes), 0.05f, $"salto en t={t}");
                antes = ahora;
            }
        }

        [TestCase(30f)] [TestCase(40f)] [TestCase(60f)] [TestCase(144f)]
        public void La_cadencia_no_depende_de_los_cuadros_por_segundo(float fps)
        {
            float dt = 1f / fps, falta = 0; int tiros = 0;
            for (int i = 0; i < Mathf.RoundToInt(10 * fps); i++)
            {
                falta -= dt;
                if (falta <= 1e-5f) { tiros++; falta = Tiro.Proximo(falta, 1 / 30f, dt); }
            }
            Assert.AreEqual(300, tiros, 3, "30 por segundo durante 10 segundos");
        }

        [Test]
        public void Despues_de_un_rato_sin_tirar_no_sale_una_rafaga()
        {
            Assert.AreEqual(1 / 30f - 0.02f, Tiro.Proximo(-50f, 1 / 30f, 0.02f), 1e-5f);
        }

        [Test]
        public void La_estela_dura_solo_el_principio_del_vuelo()
        {
            Assert.IsTrue(Tiro.ConEstela(0.1f, false));
            Assert.IsFalse(Tiro.ConEstela(0.1f, true));
            Assert.IsFalse(Tiro.ConEstela(Tiro.EstelaDur + 0.01f, false));
        }

        [Test]
        public void El_trago_achica_y_baja_hasta_desaparecer()
        {
            Assert.AreEqual(1f, Tiro.TragoEscala(0), 1e-5f);
            Assert.AreEqual(0f, Tiro.TragoEscala(Tiro.TragoDur), 1e-5f);
            Assert.AreEqual(0f, Tiro.TragoAvance(0), 1e-5f);
            Assert.AreEqual(1f, Tiro.TragoAvance(Tiro.TragoDur), 1e-5f);
            Assert.IsFalse(Tiro.TragoListo(Tiro.TragoDur * 0.5f));
            Assert.IsTrue(Tiro.TragoListo(Tiro.TragoDur));
            for (float t = 0.01f; t < Tiro.TragoDur; t += 0.01f)
            {
                Assert.LessOrEqual(Tiro.TragoEscala(t), Tiro.TragoEscala(t - 0.01f));
                Assert.GreaterOrEqual(Tiro.TragoAvance(t), Tiro.TragoAvance(t - 0.01f));
            }
        }

        [Test]
        public void El_bulto_grande_pega_mas_fuerte()
        {
            Assert.AreEqual(Tiro.FuerzaMin, Tiro.Fuerza(0), 1e-5f);
            Assert.AreEqual(Tiro.FuerzaMin, Tiro.Fuerza(1), 1e-5f);
            Assert.AreEqual(1f, Tiro.Fuerza(500), 1e-5f);
            Assert.AreEqual(1f, Tiro.Fuerza(100000), 1e-5f);
            int[] ns = { 1, 5, 25, 100, 500 };
            for (int i = 1; i < ns.Length; i++) Assert.Greater(Tiro.Fuerza(ns[i]), Tiro.Fuerza(ns[i - 1]));
        }

        [Test]
        public void La_tolva_se_aplasta_ensanchandose()
        {
            var e = Tiro.Escala(-0.1f);
            Assert.Less(e.y, 1); Assert.Greater(e.x, 1); Assert.AreEqual(e.x, e.z, 1e-6f);
            Assert.AreEqual(Vector3.one, Tiro.Escala(0));
        }

        [Test]
        public void El_resorte_se_hunde_rebota_y_se_queda_quieto()
        {
            var r = new Resorte(); r.Golpe(1);
            float min = 0, max = 0;
            for (int i = 0; i < 240; i++) { r.Step(1f / 120f); min = Mathf.Min(min, r.x); max = Mathf.Max(max, r.x); }
            Assert.Less(min, -0.06f, "primero se aplasta");
            Assert.Greater(max, 0.005f, "después se estira de rebote");
            for (int i = 0; i < 240; i++) r.Step(1f / 60f);
            Assert.IsTrue(r.Quieto, $"a los 6 s está quieta (x={r.x}, v={r.v})");
        }

        [Test]
        public void El_resorte_no_se_pasa_del_tope_ni_explota_con_cuadros_largos()
        {
            var r = new Resorte();
            for (int i = 0; i < 300; i++) { r.Golpe(1); r.Step(1f / 30f); Assert.LessOrEqual(Mathf.Abs(r.x), Resorte.Tope + 1e-5f); }
            r.Step(10f);   // una pausa: no simula 10 s de golpe
            for (int i = 0; i < 50; i++) { r.Step(0.2f); Assert.IsFalse(float.IsNaN(r.x)); Assert.LessOrEqual(Mathf.Abs(r.x), Resorte.Tope + 1e-5f); }
        }

        [Test]
        public void Rafaga_de_cogollos_la_deja_hundida_sin_tocar_el_tope()
        {
            var r = new Resorte();
            for (int i = 0; i < 60; i++) { r.Golpe(Tiro.Fuerza(1)); r.Step(1f / 30f); }
            Assert.Less(r.x, -0.02f);
            Assert.Greater(r.x, -Resorte.Tope);
        }

        // ───────── el embudo de la tolva (24/12: lo que tirás no pasa de largo) ─────────
        static readonly Vector3 Boca = new Vector3(4.4f, 1.4f, -7.8f);

        [Test]
        public void Un_tiro_que_pasa_por_arriba_de_la_boca_queda_en_el_embudo()
        {
            // rápido: de un cuadro al otro saltó de un lado al otro de la tolva
            Vector3 antes = Boca + new Vector3(-0.3f, 0.8f, 3f), ahora = Boca + new Vector3(0.3f, 0.7f, -3f);
            Assert.IsTrue(Tiro.Embudo(antes, ahora, Boca, out var punto));
            Assert.Less(new Vector2(punto.x - Boca.x, punto.z - Boca.z).magnitude, 0.31f, "lo frena donde pasó más cerca del centro");
            Assert.AreEqual(Boca.y + 0.75f, punto.y, 0.02f);
        }

        [Test]
        public void El_embudo_no_agarra_lo_que_pasa_lejos_ni_muy_alto_ni_por_abajo()
        {
            Assert.IsFalse(Tiro.Embudo(Boca + new Vector3(2, 1, 3), Boca + new Vector3(2, 1, -3), Boca, out _), "a dos metros de costado");
            Assert.IsFalse(Tiro.Embudo(Boca + new Vector3(0, Tiro.EmbudoAlto + 0.5f, 3), Boca + new Vector3(0, Tiro.EmbudoAlto + 0.5f, -3), Boca, out _), "muy por arriba");
            Assert.IsFalse(Tiro.Embudo(Boca + new Vector3(0, -0.6f, 0.4f), Boca + new Vector3(0, -0.7f, 0.3f), Boca, out _), "por abajo de la boca");
            Assert.IsFalse(Tiro.Embudo(Boca + new Vector3(0, 1, 5), Boca + new Vector3(0, 1, 4), Boca, out _), "todavía no llegó");
        }

        [Test]
        public void Adentro_del_embudo_va_al_centro_y_no_sigue_subiendo()
        {
            Vector3 p = Boca + new Vector3(0.6f, 1f, -0.4f);
            var v = Tiro.EmbudoVel(p, new Vector3(3, 9, -14), Boca);
            Assert.Less(v.x, 0); Assert.Greater(v.z, 0);
            Assert.AreEqual(Tiro.EmbudoSube, v.y);
            Assert.AreEqual(-5f, Tiro.EmbudoVel(p, new Vector3(0, -5, 0), Boca).y, "si viene cayendo, sigue cayendo");
        }

        [Test]
        public void Lo_que_entra_al_embudo_termina_adentro_de_la_boca()
        {
            // desde el borde de la columna, apenas arriba de la boca y con todo el envión: la misma cuenta que hace Game
            Vector3 p = Boca + new Vector3(Tiro.EmbudoRadio - 0.02f, 0.25f, 0), v = new Vector3(-2, 6, -15);
            const float dt = 1 / 60f; bool entro = false;
            for (int i = 0; i < 240 && !entro; i++)
            {
                Vector3 antes = p;
                v.y -= 12 * dt; p += v * dt;
                if (Tiro.Embudo(antes, p, Boca, out var e)) { p = e; v = Tiro.EmbudoVel(e, v, Boca); }
                float plano = new Vector2(p.x - Boca.x, p.z - Boca.z).magnitude;
                entro = plano < 0.66f && p.y < Boca.y + 0.12f && p.y > Boca.y - 0.7f;   // la boca, como la mide Game
                Assert.Less(plano, Tiro.EmbudoRadio + 0.01f, "no se escapa de la columna");
            }
            Assert.IsTrue(entro);
        }
    }
}
