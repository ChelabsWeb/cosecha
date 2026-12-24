using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // 16/12: la cueva, tanda 1 (CAPITULO2.md, ROADMAP §8.17): la trampilla, el viaje del montacargas y la luz de abajo.
    public sealed class CuevaTests
    {
        // ───────── la trampilla ─────────

        [Test]
        public void La_trampilla_se_abre_al_saldar_la_deuda()
        {
            var s = new GameState();
            Assert.IsFalse(Cueva.Abierta(s));
            s.cuotas = Deuda.Cuotas - 1;
            Assert.IsFalse(Cueva.Abierta(s));
            s.cuotas = Deuda.Cuotas;
            Assert.IsTrue(Cueva.Abierta(s));
        }

        [Test]
        public void La_cueva_entra_en_el_circulo_de_juego()
        {
            // la galería llega hasta ~14 m del pozo hacia el campo y ~7 m de costado: todo adentro del límite
            Vector2 lejos = Cueva.Trampilla + new Vector2(7.4f, 23.6f);
            Assert.Less((Cueva.Trampilla - GroundShape.PlayC).magnitude, GroundShape.PlayR - 3f);
            Assert.Less((lejos - GroundShape.PlayC).magnitude, GroundShape.PlayR - 3f);
            Assert.Less((Cueva.Trampilla + new Vector2(-6.4f, 9.8f) - GroundShape.PlayC).magnitude, GroundShape.PlayR - 3f);
        }

        static void Hasta(Montacargas mc, System.Func<bool> listo, float tope = 30f)
        {
            for (float t = 0; t < tope && !listo(); t += 0.02f) mc.Tick(0.02f);
        }

        [Test]
        public void Guardado_bajo_las_tapas_cerradas()
        {
            var mc = new Montacargas(59.9f);
            Assert.IsTrue(mc.Guardado);
            Assert.AreEqual(Cueva.Espera, mc.Prof, 1e-5f);
            Assert.IsFalse(mc.PorLaBoca);
            Assert.IsFalse(Cueva.TapaAbierta(true, mc));
            // la jaula mide 2,35 m: guardado, el techo queda bajo el suelo
            Assert.Greater(Cueva.Espera, 2.35f + 0.3f);
        }

        [Test]
        public void Las_tapas_se_abren_cuando_sube_y_se_cierran_cuando_baja_lejos()
        {
            var mc = new Montacargas(59.9f);
            Assert.IsTrue(mc.Viajar(false));                 // sube a la boca
            Assert.IsTrue(Cueva.TapaAbierta(true, mc), "abren mientras sube");
            Assert.IsFalse(Cueva.TapaAbierta(false, mc), "con candado nunca");
            Hasta(mc, () => mc.Arriba);
            Assert.IsTrue(Cueva.TapaAbierta(true, mc));
            mc.Viajar(true);                                 // baja al nivel 1
            Hasta(mc, () => mc.Prof > Cueva.TapaHasta - 0.5f);
            Assert.IsTrue(Cueva.TapaAbierta(true, mc), "abiertas mientras la jaula pasa");
            Hasta(mc, () => mc.Prof > Cueva.TapaHasta + 0.1f);
            Assert.IsFalse(Cueva.TapaAbierta(true, mc), "cerradas con la jaula abajo");
            Hasta(mc, () => mc.Abajo);
            Assert.IsFalse(Cueva.TapaAbierta(true, mc));
            // desde abajo, subiendo: abren al acercarse
            mc.Viajar(false);
            Hasta(mc, () => mc.Prof < Cueva.TapaHasta - 0.1f);
            Assert.IsTrue(Cueva.TapaAbierta(true, mc));
        }

        [Test]
        public void Al_guardarse_las_tapas_quedan_abiertas_hasta_que_llega()
        {
            var mc = new Montacargas(59.9f);
            mc.Viajar(false); Hasta(mc, () => mc.Arriba);
            Assert.IsTrue(mc.Ir(Cueva.Espera));
            Hasta(mc, () => mc.Prof > 2.5f);
            Assert.IsTrue(Cueva.TapaAbierta(true, mc), "la jaula todavía asoma");
            Hasta(mc, () => mc.Guardado);
            Assert.IsFalse(Cueva.TapaAbierta(true, mc));
        }

        [Test]
        public void El_angulo_de_las_tapas()
        {
            Assert.AreEqual(0f, Cueva.AnguloTapa(0), 1e-4f);
            Assert.AreEqual(105f, Cueva.AnguloTapa(1), 1e-4f);
            Assert.AreEqual(105f, Cueva.AnguloTapa(3), 1e-4f);
        }

        [Test]
        public void Cerca_mide_en_el_plano()
        {
            var c = Cueva.Trampilla;
            Assert.IsTrue(Cueva.Cerca(new Vector3(c.x + 1f, -55f, c.y), c, 1.5f));
            Assert.IsFalse(Cueva.Cerca(new Vector3(c.x + 1f, 0, c.y + 1.2f), c, 1.5f));
        }

        // ───────── el viaje ─────────

        [Test]
        public void Bajar_al_nivel_1_tarda_seis_segundos()
        {
            // 2 s acelerando a 7,5 m/s² hasta 15 m/s (15 m), 2 s parejo (30 m) y 2 s frenando (15 m)
            Assert.AreEqual(6f, Cueva.Duracion(60f), 1e-4f);
            Assert.AreEqual(6f, Cueva.Duracion(-60f), 1e-4f);
            Assert.AreEqual(0f, Cueva.Duracion(0f), 1e-4f);
        }

        [Test]
        public void Un_viaje_corto_es_un_triangulo()
        {
            // 15 m: no llega al tope (necesitaría 30 m entre acelerar y frenar)
            float T = Cueva.Duracion(15f);
            Assert.AreEqual(2f * Mathf.Sqrt(15f / Cueva.Acel), T, 1e-4f);
            Assert.AreEqual(7.5f, Cueva.Recorrido(15f, T / 2), 1e-3f);
            Assert.Less(Cueva.Velocidad(15f, T / 2), Cueva.Vmax);
        }

        [Test]
        public void El_recorrido_avanza_siempre_y_termina_justo()
        {
            float d = 59.9f, T = Cueva.Duracion(d), antes = -1;
            for (float t = -0.5f; t <= T + 0.5f; t += 0.05f)
            {
                float r = Cueva.Recorrido(d, t);
                Assert.GreaterOrEqual(r, antes - 1e-4f);
                Assert.That(r, Is.InRange(0f, d));
                antes = r;
            }
            Assert.AreEqual(d, Cueva.Recorrido(d, T), 1e-4f);
            Assert.AreEqual(0f, Cueva.Velocidad(d, 0), 1e-4f);
            Assert.AreEqual(Cueva.Vmax, Cueva.Velocidad(d, T / 2), 1e-3f);
            Assert.AreEqual(0f, Cueva.Velocidad(d, T), 1e-4f);
        }

        [Test]
        public void La_velocidad_es_la_derivada_del_recorrido()
        {
            float d = 60f, T = Cueva.Duracion(d), h = 0.001f;
            foreach (float t in new[] { 0.5f, 1.9f, 3f, 4.2f, 5.5f })
            {
                float num = (Cueva.Recorrido(d, t + h) - Cueva.Recorrido(d, t - h)) / (2 * h);
                Assert.AreEqual(num, Cueva.Velocidad(d, t), 0.05f, $"t = {t} de {T}");
            }
        }

        [Test]
        public void El_montacargas_baja_y_avisa_una_vez_al_llegar()
        {
            var mc = new Montacargas(59.9f);
            mc.Viajar(false); Hasta(mc, () => mc.Arriba);
            Assert.IsTrue(mc.Arriba);
            Assert.IsFalse(mc.Viajar(false), "ya está arriba");
            Assert.IsTrue(mc.Viajar(true));
            Assert.IsFalse(mc.Viajar(true), "no se pide dos veces");
            int llegadas = 0; float t = 0;
            while (t < 20f) { if (mc.Tick(0.02f)) llegadas++; t += 0.02f; }
            Assert.AreEqual(1, llegadas);
            Assert.IsTrue(mc.Abajo);
            Assert.AreEqual(59.9f, mc.Prof, 1e-4f);
            Assert.AreEqual(0f, mc.Velocidad);
        }

        [Test]
        public void Espera_a_que_te_subas_antes_de_arrancar()
        {
            var mc = new Montacargas(59.9f);
            mc.Viajar(true);
            mc.Tick(Cueva.Subida * 0.9f);
            Assert.AreEqual(Cueva.Espera, mc.Prof, 1e-5f);
            Assert.Less(mc.Acomodo, 1f);
            mc.Tick(Cueva.Subida * 0.2f + 0.5f);
            Assert.Greater(mc.Prof, Cueva.Espera);
            Assert.AreEqual(1f, mc.Acomodo);
            Assert.IsTrue(mc.Bajando);
        }

        [Test]
        public void Sube_desde_abajo_hasta_la_boca()
        {
            var mc = new Montacargas(59.9f);
            mc.Viajar(true);
            for (int i = 0; i < 1000 && !mc.Abajo; i++) mc.Tick(0.02f);
            Assert.IsTrue(mc.Viajar(false));
            float total = 0; bool llego = false;
            while (!llego && total < 20f) { llego = mc.Tick(0.02f); total += 0.02f; }
            Assert.IsTrue(llego);
            Assert.IsTrue(mc.Arriba);
            Assert.AreEqual(Cueva.Subida + Cueva.Duracion(59.9f), total, 0.03f);
            mc.Reset();
            Assert.IsTrue(mc.Guardado);
            Assert.AreEqual(Cueva.Espera, mc.Destino, 1e-5f);
        }

        // ───────── la luz ─────────

        [Test]
        public void La_luz_de_afuera_se_va_con_la_profundidad()
        {
            Assert.AreEqual(0f, Cueva.Hundido(0f));
            Assert.AreEqual(0f, Cueva.Hundido(1.5f));
            Assert.AreEqual(1f, Cueva.Hundido(Cueva.SolHasta));
            Assert.AreEqual(1f, Cueva.Hundido(60f));
            float a = Cueva.Hundido(4f), b = Cueva.Hundido(8f);
            Assert.That(a, Is.InRange(0.01f, b));
            Assert.Less(b, 1f);
        }

        [Test]
        public void La_casa_del_brujo_no_cuenta_como_cueva()
        {
            // el interior de la casa está a -40 m: por altura parecería la cueva, y la E no sacaba de la casa
            Assert.IsFalse(Cueva.Dentro(Casa.Origen.y + 0.05f, 0f, enCasa: true));
            Assert.IsTrue(Cueva.Dentro(-Cueva.Hondo, 0f, enCasa: false));
            Assert.IsFalse(Cueva.Dentro(0f, 0f, enCasa: false));
        }
    }
}
