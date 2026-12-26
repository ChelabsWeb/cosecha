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

        // ───────── las paradas (25/12): campo, macetas y hongos ─────────

        const float P1 = Cueva.Hondo - Cueva.Piso, P2 = Cueva.HondoHongos - Cueva.Piso;

        static Montacargas ConHongos(bool abiertos = true)
        {
            var mc = new Montacargas(P1, P2);
            if (abiertos) mc.Abrir(3);
            return mc;
        }

        [Test]
        public void La_parada_de_hongos_se_abre_con_el_nivel_2()
        {
            var s = new GameState();
            Assert.IsFalse(Cueva.HongosAbiertos(s));
            Assert.AreEqual(2, Cueva.Paradas(s));
            s.SetLv(Macetas.KeyNivel, 1);
            Assert.IsTrue(Cueva.HongosAbiertos(s));
            Assert.AreEqual(3, Cueva.Paradas(s));
        }

        [Test]
        public void Sin_abrir_el_montacargas_no_pasa_de_las_macetas()
        {
            var mc = ConHongos(abiertos: false);
            Assert.AreEqual(3, mc.Paradas);
            Assert.AreEqual(2, mc.Abiertas);
            Assert.AreEqual(P1, mc.Hondo, 1e-4f);
            Assert.IsFalse(mc.IrA(Cueva.ParadaHongos), "cerrada");
            Assert.IsTrue(mc.Ir(P2), "pedirle más hondo lo deja en las macetas");
            Hasta(mc, () => !mc.Viajando);
            Assert.AreEqual(Cueva.ParadaMacetas, mc.En);
            Assert.IsFalse(mc.PorLaReja);
        }

        [Test]
        public void Con_los_hongos_abiertos_hay_tres_paradas()
        {
            var mc = ConHongos();
            Assert.AreEqual(3, mc.Abiertas);
            Assert.AreEqual(P2, mc.Hondo, 1e-4f);
            Assert.AreEqual(-1, mc.En, "guardado no es una parada");
            Assert.IsTrue(mc.IrA(Cueva.ParadaCampo)); Hasta(mc, () => mc.Arriba);
            Assert.AreEqual(Cueva.ParadaCampo, mc.En);
            Assert.IsFalse(mc.IrA(Cueva.ParadaCampo), "ya está ahí");
            Assert.IsFalse(mc.IrA(3), "no existe");
            Assert.IsFalse(mc.IrA(-1));
            Assert.IsTrue(mc.IrA(Cueva.ParadaHongos));
            Assert.AreEqual(-1, mc.En, "viajando no está en ninguna");
            Assert.IsTrue(mc.Bajando);
            Assert.IsFalse(mc.IrA(Cueva.ParadaMacetas), "en viaje no cambia de destino");
            Hasta(mc, () => !mc.Viajando);
            Assert.AreEqual(Cueva.ParadaHongos, mc.En);
            Assert.IsTrue(mc.EnParada(Cueva.ParadaHongos));
            Assert.IsFalse(mc.EnParada(Cueva.ParadaMacetas));
            Assert.IsTrue(mc.Abajo);
            Assert.IsFalse(mc.Arriba);
            Assert.AreEqual(P2, mc.Prof, 1e-4f);
            Assert.AreEqual(P2, mc.ProfDe(Cueva.ParadaHongos), 1e-4f);
            Assert.AreEqual(P2, mc.ProfDe(9), 1e-4f, "fuera de rango, la última");
        }

        [Test]
        public void De_los_hongos_se_sube_a_las_macetas_o_derecho_al_campo()
        {
            var mc = ConHongos();
            mc.IrA(Cueva.ParadaHongos); Hasta(mc, () => !mc.Viajando);
            Assert.IsTrue(mc.IrA(Cueva.ParadaMacetas));
            Assert.IsFalse(mc.Bajando);
            Hasta(mc, () => !mc.Viajando);
            Assert.AreEqual(Cueva.ParadaMacetas, mc.En);
            mc.IrA(Cueva.ParadaHongos); Hasta(mc, () => !mc.Viajando);
            Assert.IsTrue(mc.IrA(Cueva.ParadaCampo));
            Hasta(mc, () => !mc.Viajando);
            Assert.IsTrue(mc.Arriba);
            // «Viajar» es el viaje de siempre: a las macetas o a la boca, nunca a los hongos
            Assert.IsTrue(mc.Viajar(true)); Hasta(mc, () => !mc.Viajando);
            Assert.AreEqual(Cueva.ParadaMacetas, mc.En);
        }

        [Test]
        public void El_viaje_del_campo_a_los_hongos_tarda_lo_que_dice_la_cuenta()
        {
            var mc = ConHongos();
            mc.IrA(Cueva.ParadaCampo); Hasta(mc, () => mc.Arriba);
            mc.IrA(Cueva.ParadaHongos);
            float total = 0;
            while (mc.Viajando && total < 30f) { mc.Tick(0.02f); total += 0.02f; }
            Assert.AreEqual(Cueva.Subida + Cueva.Duracion(P2), total, 0.03f);
            Assert.Less(total, 10f, "que no se haga largo");
        }

        [Test]
        public void La_reja_se_abre_solo_cuando_la_jaula_cruza_el_piso_de_las_macetas()
        {
            var mc = ConHongos();
            Assert.IsFalse(mc.PorLaReja, "guardado");
            // del campo a las macetas y vuelta: la jaula apoya encima, la reja no se mueve
            mc.IrA(Cueva.ParadaCampo); Hasta(mc, () => mc.Arriba);
            mc.IrA(Cueva.ParadaMacetas);
            while (mc.Viajando) { mc.Tick(0.02f); Assert.IsFalse(mc.PorLaReja, "bajando a las macetas"); }
            mc.IrA(Cueva.ParadaCampo);
            while (mc.Viajando) { mc.Tick(0.02f); Assert.IsFalse(mc.PorLaReja, "subiendo de las macetas"); }
            // de las macetas a los hongos: abierta desde que arranca, cerrada cuando ya pasó
            mc.IrA(Cueva.ParadaMacetas); Hasta(mc, () => !mc.Viajando);
            Assert.IsFalse(mc.PorLaReja, "parado en las macetas");
            mc.IrA(Cueva.ParadaHongos);
            Assert.IsTrue(mc.PorLaReja, "abre mientras te acomodás");
            Hasta(mc, () => mc.Prof > P1 + Cueva.RejaDespues + 0.2f);
            Assert.IsFalse(mc.PorLaReja, "cerrada con la jaula lejos, abajo");
            Hasta(mc, () => !mc.Viajando);
            Assert.IsFalse(mc.PorLaReja, "parado en los hongos");
            // de los hongos al campo, de un tirón: abre al acercarse y cierra cuando ya subió
            mc.IrA(Cueva.ParadaCampo);
            Assert.IsFalse(mc.PorLaReja, "todavía lejos");
            Hasta(mc, () => mc.Prof < P1 + Cueva.RejaDespues - 0.3f);
            Assert.IsTrue(mc.PorLaReja);
            Hasta(mc, () => mc.Prof < P1 - Cueva.RejaAntes - 0.3f);
            Assert.IsFalse(mc.PorLaReja);
            Hasta(mc, () => mc.Arriba);
            // del campo a los hongos sin parar: abre antes de llegarle
            mc.IrA(Cueva.ParadaHongos);
            Hasta(mc, () => mc.Prof > P1 - Cueva.RejaAntes + 0.3f);
            Assert.IsTrue(mc.PorLaReja);
            // a 15 m/s, lo que falta para llegarle alcanza para abrirla del todo
            Assert.Greater(Cueva.RejaAntes / Cueva.Vmax, Cueva.RejaTarda);
            Assert.Greater(Cueva.Subida, Cueva.RejaTarda, "saliendo de las macetas se abre mientras te acomodás");
        }

        [Test]
        public void Un_montacargas_de_dos_paradas_no_tiene_reja()
        {
            var mc = new Montacargas(P1);
            Assert.AreEqual(2, mc.Paradas);
            mc.Abrir(3);
            Assert.AreEqual(2, mc.Abiertas);
            mc.Viajar(false);
            while (mc.Viajando) { mc.Tick(0.02f); Assert.IsFalse(mc.PorLaReja); }
            // con la tercera profundidad más chica que la segunda, tampoco hay parada de hongos
            Assert.AreEqual(2, new Montacargas(P1, 10f).Paradas);
        }

        [Test]
        public void Cerrar_los_hongos_con_la_jaula_abajo_no_la_deja_encerrada()
        {
            var mc = ConHongos();
            mc.IrA(Cueva.ParadaHongos);
            mc.Abrir(2);
            Assert.AreEqual(3, mc.Abiertas, "va para abajo: sigue abierta");
            Hasta(mc, () => !mc.Viajando);
            mc.Abrir(2);
            Assert.AreEqual(3, mc.Abiertas, "está abajo: sigue abierta");
            mc.IrA(Cueva.ParadaMacetas); Hasta(mc, () => !mc.Viajando);
            mc.Abrir(2);
            Assert.AreEqual(2, mc.Abiertas);
            mc.Reset();
            Assert.AreEqual(2, mc.Abiertas);
            Assert.IsTrue(mc.Guardado);
        }

        [Test]
        public void El_viaje_cruza_las_profundidades_del_medio()
        {
            var mc = ConHongos();
            Assert.IsFalse(mc.Cruza(10f), "quieto no cruza nada");
            mc.IrA(Cueva.ParadaCampo); Hasta(mc, () => mc.Arriba);
            mc.IrA(Cueva.ParadaHongos);
            Assert.IsTrue(mc.Cruza(P1));
            Assert.IsTrue(mc.Cruza(0f));
            Assert.IsTrue(mc.Cruza(P2));
            Hasta(mc, () => !mc.Viajando);
            mc.IrA(Cueva.ParadaMacetas);
            Assert.IsTrue(mc.Cruza(P1));
            Assert.IsFalse(mc.Cruza(P1 - 5f));
        }

        [Test]
        public void El_nivel_sale_de_la_profundidad()
        {
            Assert.AreEqual(Cueva.ParadaCampo, Cueva.Nivel(0f));
            Assert.AreEqual(Cueva.ParadaCampo, Cueva.Nivel(Cueva.Umbral - 0.1f));
            Assert.AreEqual(Cueva.ParadaMacetas, Cueva.Nivel(Cueva.Hondo));
            Assert.AreEqual(Cueva.ParadaMacetas, Cueva.Nivel(Cueva.Hondo - 5f), "arriba del rancho");
            Assert.AreEqual(Cueva.ParadaHongos, Cueva.Nivel(Cueva.HondoHongos));
            Assert.AreEqual(Cueva.ParadaHongos, Cueva.Nivel(Cueva.HondoHongos - 9f), "en el techo de la galería");
        }

        [Test]
        public void La_luz_de_los_hongos_entra_al_bajar_de_las_macetas()
        {
            Assert.AreEqual(0f, Cueva.HundidoHongos(Cueva.Hondo));
            Assert.AreEqual(0f, Cueva.HundidoHongos(Cueva.Hondo - 3f), "en las macetas no cambia nada");
            Assert.AreEqual(1f, Cueva.HundidoHongos(Cueva.HondoHongos));
            Assert.AreEqual(1f, Cueva.HundidoHongos(Cueva.HondoHongos - 8f), "en el techo de la galería ya es toda la luz de abajo");
            Assert.That(Cueva.HundidoHongos(75f), Is.InRange(0.05f, 0.95f));
        }

        [Test]
        public void El_angulo_de_la_reja()
        {
            Assert.AreEqual(0f, Cueva.AnguloReja(0), 1e-4f);
            Assert.AreEqual(88f, Cueva.AnguloReja(1), 1e-4f);
            Assert.AreEqual(88f, Cueva.AnguloReja(4), 1e-4f);
            Assert.That(Cueva.AnguloReja(0.5f), Is.InRange(30f, 60f));
        }

        [Test]
        public void La_galeria_de_hongos_entra_en_el_circulo_de_juego()
        {
            // cueva_hongos.py: la sala es un elipsoide de 19 × 17 m con el centro a (8, 18) del pozo (en la escena:
            // +x a la derecha, +z hacia el campo), más cuatro lóbulos de 5 m. Todo adentro de donde camina el jugador.
            Vector2 sala = Cueva.Trampilla + new Vector2(8f, 18f);
            foreach (var p in new[] { sala + new Vector2(19f, 0), sala + new Vector2(-19f, 0), sala + new Vector2(0, 17f), sala + new Vector2(0, -17f),
                                      Cueva.Trampilla + new Vector2(20f, 24f) + new Vector2(3.5f, 3.5f), Cueva.Trampilla + new Vector2(-3f, 28f) + new Vector2(-3.5f, 3.5f),
                                      Cueva.Trampilla + new Vector2(23f, 11f) + new Vector2(5f, 0), Cueva.Trampilla + new Vector2(-8f, 12f) + new Vector2(-5f, 0) })
                Assert.Less((p - GroundShape.PlayC).magnitude, GroundShape.PlayLim, p.ToString());
        }
    }
}
