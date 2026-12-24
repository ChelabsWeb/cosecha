using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // La gomera automática (24/12): se vende con la gomera comprada, apunta sola y tira mientras hay cotorras posadas.
    public sealed class AutoGomeraTests
    {
        static GameState ConMandarina() { var s = new GameState(); s.plantas[Cotorras.DesdeCorral] = 4; return s; }

        [Test]
        public void Se_ve_en_el_mostrador_recien_con_la_gomera_comprada()
        {
            var s = ConMandarina();
            CollectionAssert.DoesNotContain(Tienda.Claves(s, Pestana.Herramientas), AutoGomera.Item);
            s.Give(Cotorras.Gomera);
            CollectionAssert.Contains(Tienda.Claves(s, Pestana.Herramientas), AutoGomera.Item);
            s.money = AutoGomera.Costo;
            Assert.IsTrue(Economy.TryBuy(s, AutoGomera.Item));
            Assert.IsTrue(AutoGomera.Tiene(s));
            CollectionAssert.DoesNotContain(Tienda.Claves(s, Pestana.Herramientas), AutoGomera.Item);
        }

        [Test]
        public void Sin_la_gomera_no_se_puede_comprar()
        {
            var s = ConMandarina(); s.money = 99999;
            Assert.IsFalse(Economy.CanBuy(s, AutoGomera.Item, out _, out string por));
            StringAssert.Contains("Gomera", por);
        }

        [Test]
        public void El_tiro_que_calcula_pasa_por_el_blanco()
        {
            var desde = new Vector3(1.15f, 3.3f, 7.15f);
            Vector3[] blancos = { new Vector3(2.4f, 1.6f, 5.3f), new Vector3(-6.6f, 1.7f, 21.1f), new Vector3(6.6f, 1.4f, 1.1f), new Vector3(-2.4f, 2.1f, 13.2f) };
            foreach (var b in blancos)
            {
                Assert.IsTrue(AutoGomera.Apuntar(desde, b, AutoGomera.Vel, out var v), "llega a " + b);
                Assert.AreEqual(AutoGomera.Vel, v.magnitude, 1e-2f);
                Vector3 p = desde; bool pego = false;
                for (int i = 0; i < 400 && !pego; i++) { var antes = Gomera.Paso(ref p, ref v, 1f / 60f); pego = Gomera.Pega(antes, p, b, 0.2f); }
                Assert.IsTrue(pego, "la piedra pasa a menos de 20 cm de " + b);
            }
        }

        [Test]
        public void Si_no_llega_lo_dice()
        {
            Assert.IsFalse(AutoGomera.Apuntar(Vector3.zero, new Vector3(500, 0, 0), AutoGomera.Vel, out _));
        }

        [Test]
        public void El_error_nunca_pasa_del_radio()
        {
            var b = new Vector3(3, 1.5f, 4);
            for (int i = 0; i <= 10; i++)
                for (int j = 0; j <= 10; j++)
                {
                    var a = AutoGomera.ConError(b, i / 10f, j / 10f);
                    Assert.LessOrEqual(Vector3.Distance(a, b), AutoGomera.Error + 1e-4f);
                    Assert.AreEqual(b.y, a.y, 1e-5f);
                }
            Assert.Less(AutoGomera.Error, Cotorras.SustoPiedra, "aunque no le pegue, la piedra cae cerca y las espanta");
        }

        [Test]
        public void Espera_estira_y_suelta()
        {
            var r = new AutoGomeraReloj(); float dt = 0.05f, t = 0; bool tiro = false;
            while (!tiro && t < 20) { tiro = r.Tick(dt, true); t += dt; }
            Assert.IsTrue(tiro);
            Assert.AreEqual(AutoGomera.Demora + AutoGomera.Estira, t, 0.15f);
            Assert.AreEqual(1, r.Tiros); Assert.AreEqual(0, r.Carga);
            // si siguen ahí, el segundo sale más rápido
            tiro = false; float t2 = 0;
            while (!tiro && t2 < 20) { tiro = r.Tick(dt, true); t2 += dt; }
            Assert.AreEqual(AutoGomera.Cadencia + AutoGomera.Estira, t2, 0.15f);
        }

        [Test]
        public void Sin_cotorras_no_tira_y_afloja()
        {
            var r = new AutoGomeraReloj();
            for (int i = 0; i < 80; i++) r.Tick(0.05f, true);   // 4 s: ya está estirando
            Assert.Greater(r.Carga, 0f);
            for (int i = 0; i < 400; i++) Assert.IsFalse(r.Tick(0.05f, false));
            Assert.AreEqual(0, r.Carga); Assert.AreEqual(0, r.Tiros);
            Assert.AreEqual(AutoGomera.Demora, r.Espera, 1e-4f, "cuando vuelvan, espera otra vez");
        }

        // 24/12 (noche): el tiro de la torreta es tendido. La piedra que erra por poco sigue de largo y cae varios
        // metros más allá, así que «cayó cerca» no alcanzaba y la bandada seguía comiendo. Ahora espanta al pasar.
        static bool Vuelo(Vector3 boca, Vector3 apunta, Vector3 cotorra, out Vector3 cae)
        {
            Assert.IsTrue(AutoGomera.Apuntar(boca, apunta, AutoGomera.Vel, out var v));
            Vector3 p = boca; bool roza = false;
            for (int i = 0; i < 600 && p.y > 0; i++)
            {
                var antes = Gomera.Paso(ref p, ref v, 1 / 60f);
                roza |= AutoGomera.Roza(antes, p, cotorra);
            }
            cae = p;
            return roza;
        }

        [Test]
        public void La_piedra_que_erra_por_poco_cae_lejos_pero_espanta_al_pasar()
        {
            Vector3 boca = new Vector3(0.8f, 3.17f, 7f), cotorra = new Vector3(-11.7f, 1.3f, 1f);
            for (int k = 0; k < 12; k++)
            {
                var apunta = AutoGomera.ConError(cotorra, k / 12f, 1f);   // lo más lejos que puede errar
                Assert.IsTrue(Vuelo(boca, apunta, cotorra, out var cae), $"ángulo {k}: pasa a menos de un susto");
                if (k == 6) Assert.Greater(Vector3.Distance(cae, cotorra), Cotorras.SustoPiedra, "pero cae lejos: por eso no alcanzaba con mirar dónde cae");
            }
        }

        // 24/12 (más tarde): espantar apenas roza dejaba a la bandada huyendo antes de que la piedra llegara, y a las
        // que huyen no se les pega: la torreta no acertaba nunca y no caía ninguna pluma. Ahora el susto del roce se
        // guarda hasta que la piedra pasa de largo (AutoGomera.Roce); si antes pega, es una pedrada.
        [Test]
        public void El_roce_espanta_recien_cuando_la_piedra_pasa_de_largo()
        {
            var r = new AutoGomera.Roce();
            Assert.IsFalse(r.Paso(false, false), "todavía lejos");
            Assert.IsFalse(r.Paso(true, false), "rozando: espera, capaz que le pega");
            Assert.IsFalse(r.Paso(true, false));
            Assert.IsTrue(r.Rozo);
            Assert.IsTrue(r.Paso(false, false), "pasó de largo: ahora sí");
            Assert.IsFalse(r.Paso(false, false), "una sola vez");
            Assert.IsFalse(r.Paso(true, true));
        }

        [Test]
        public void El_roce_espanta_si_la_piedra_termina_mientras_roza()
        {
            var r = new AutoGomera.Roce();
            Assert.IsFalse(r.Paso(true, false));
            Assert.IsTrue(r.Paso(true, true), "chocó contra algo al lado de las cotorras");
            var lejos = new AutoGomera.Roce();
            Assert.IsFalse(lejos.Paso(false, true), "la que termina lejos no espanta por roce");
            Assert.IsFalse(lejos.Rozo);
        }

        [Test]
        public void La_piedra_que_va_derecho_le_pega_antes_de_espantar()
        {
            Vector3 boca = new Vector3(0.8f, 3.17f, 7f), cotorra = new Vector3(-11.7f, 1.3f, 1f);
            foreach (float dt in new[] { 1 / 144f, 1 / 60f, 1 / 30f })
            {
                Assert.IsTrue(AutoGomera.Apuntar(boca, cotorra, AutoGomera.Vel, out var v));
                Vector3 p = boca; var roce = new AutoGomera.Roce(); bool pego = false, rozoAntes = false;
                for (int i = 0; i < 600 && !pego && p.y > 0; i++)
                {
                    var antes = Gomera.Paso(ref p, ref v, dt);
                    pego = Gomera.Pega(antes, p, cotorra, Cotorras.Golpe);
                    if (pego) break;
                    bool roza = AutoGomera.Roza(antes, p, cotorra);
                    rozoAntes |= roza;
                    Assert.IsFalse(roce.Paso(roza, false), $"dt {dt}: no espanta antes de llegar");
                }
                Assert.IsTrue(pego, $"dt {dt}: le pega");
                if (dt < 0.02f) Assert.IsTrue(rozoAntes, "venía rozando desde antes: por eso espantar al primer roce le sacaba el golpe");
            }
        }

        [Test]
        public void La_piedra_que_erra_espanta_una_sola_vez_y_antes_de_caer()
        {
            Vector3 boca = new Vector3(0.8f, 3.17f, 7f), cotorra = new Vector3(-11.7f, 1.3f, 1f);
            for (int k = 0; k < 12; k++)
            {
                Assert.IsTrue(AutoGomera.Apuntar(boca, AutoGomera.ConError(cotorra, k / 12f, 1f), AutoGomera.Vel, out var v));
                Vector3 p = boca; var roce = new AutoGomera.Roce(); int sustos = 0; float alto = 0;
                for (int i = 0; i < 600 && p.y > 0; i++)
                {
                    var antes = Gomera.Paso(ref p, ref v, 1 / 60f);
                    if (roce.Paso(AutoGomera.Roza(antes, p, cotorra), p.y <= 0)) { sustos++; alto = Vector3.Distance(p, cotorra); }
                }
                Assert.AreEqual(1, sustos, $"ángulo {k}");
                Assert.Less(alto, Cotorras.SustoPiedra + AutoGomera.Vel / 60f + 0.6f, $"ángulo {k}: espanta apenas la pasa");
            }
        }

        [Test]
        public void La_piedra_que_pasa_lejos_no_espanta()
        {
            Vector3 boca = new Vector3(0.8f, 3.17f, 7f), cotorra = new Vector3(-11.7f, 1.3f, 1f);
            Assert.IsFalse(Vuelo(boca, cotorra + new Vector3(3f, 0, -5f), cotorra, out _));
            Assert.IsFalse(AutoGomera.Roza(new Vector3(0, 5, 0), new Vector3(0.4f, 5, 0), new Vector3(0, 5 - Cotorras.SustoPiedra - 0.1f, 0)));
            Assert.IsTrue(AutoGomera.Roza(new Vector3(0, 5, 0), new Vector3(0.4f, 5, 0), new Vector3(0, 5 - Cotorras.SustoPiedra + 0.1f, 0)));
        }
    }
}
