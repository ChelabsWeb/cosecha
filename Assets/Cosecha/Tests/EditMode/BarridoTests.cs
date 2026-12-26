using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // Línea chacra, tanda 2 (25/12/26): cosechar de a muchas.
    public sealed class BarridoTests
    {
        [Test]
        public void Un_corte_chico_larga_todos_los_cogollos_sueltos()
        {
            Assert.AreEqual(1, Barrido.Bultos(1, 1, 0));
            Assert.AreEqual(4, Barrido.Bultos(4, 1, 0));
            Assert.AreEqual(4, Barrido.Bultos(4, 8, 0));
            Assert.AreEqual(4, Barrido.Bultos(4, Barrido.PorCorte / 4, 0), "justo lo que entra");
            Assert.AreEqual(0, Barrido.Bultos(0, 3, 0));
        }

        [Test]
        public void Un_corte_grande_junta_los_cogollos_en_menos_bultos()
        {
            int plantas = 40, y = 8;
            int b = Barrido.Bultos(y, plantas, 0);
            Assert.Less(b, y);
            Assert.GreaterOrEqual(b, 1);
            Assert.LessOrEqual(b * plantas, Barrido.PorCorte);
        }

        [Test]
        public void Con_el_aire_lleno_cada_planta_larga_uno_solo()
        {
            Assert.AreEqual(1, Barrido.Bultos(5, 24, Barrido.Tope));
            Assert.AreEqual(1, Barrido.Bultos(5, 24, Barrido.Tope + 50));
            Assert.AreEqual(1, Barrido.Bultos(5, 24, Barrido.Tope - 10), "queda lugar para menos de uno por planta");
        }

        [Test]
        public void Los_bultos_se_reparten_todos_los_cogollos()
        {
            for (int y = 1; y <= 12; y++)
                for (int b = 1; b <= y; b++)
                {
                    int suma = 0, antes = int.MaxValue;
                    for (int i = 0; i < b; i++)
                    {
                        int n = Barrido.Parte(y, b, i);
                        Assert.GreaterOrEqual(n, 1);
                        Assert.LessOrEqual(n, antes, "los primeros llevan el resto");
                        Assert.AreEqual(suma, Barrido.Desde(y, b, i));
                        suma += n; antes = n;
                    }
                    Assert.AreEqual(y, suma, $"{y} cogollos en {b} bultos");
                }
            Assert.AreEqual(0, Barrido.Parte(5, 2, 2));
            Assert.AreEqual(0, Barrido.Parte(5, 2, -1));
            Assert.AreEqual(0, Barrido.Parte(5, 0, 0));
        }

        [Test]
        public void El_aviso_flotante_sale_con_cortes_de_varias_plantas()
        {
            Assert.IsFalse(Barrido.Avisa(1));
            Assert.IsFalse(Barrido.Avisa(Barrido.Aviso - 1));
            Assert.IsTrue(Barrido.Avisa(Barrido.Aviso));
            Assert.Greater(Barrido.EntreTragos, 0);
        }

        [Test]
        public void El_bulto_de_varios_cogollos_se_ve_mas_grande_sin_pasarse()
        {
            Assert.AreEqual(1f, Barrido.Escala(1));
            Assert.AreEqual(1f, Barrido.Escala(0));
            Assert.AreEqual(1.22f, Barrido.Escala(2), 1e-4f);
            Assert.Greater(Barrido.Escala(4), Barrido.Escala(2));
            Assert.AreEqual(Barrido.EscalaMax, Barrido.Escala(500));
        }

        // ---------- los escalones ----------
        static GameState Con(params string[] cosas) { var s = new GameState(); foreach (var c in cosas) s.Give(c); return s; }

        [Test]
        public void Cada_escalon_de_herramienta_corta_mas_plantas_que_el_anterior()
        {
            var escalones = new[]
            {
                Con(), Con("tijeras"), Con("tijeras", "podar"), Con("tijeras", "podar", Economy.Guadana),
                Con("tijeras", "aspi"), Con("tijeras", "aspi", "boq"), Con("tijeras", "aspi", "boq", "moto"), Con("tijeras", "aspi", "boq", "moto", Economy.Ciclon),
            };
            int antes = 0;
            for (int i = 0; i < escalones.Length; i++)
            {
                var r = Economy.GetReach(escalones[i]);
                if (i != 4) Assert.Greater(r.N, antes, $"escalón {i}");   // la aspiradora recién arreglada corta menos que la guadaña, pero de lejos
                antes = r.N;
            }
            Assert.AreEqual(1, Economy.GetReach(Con()).N);
            Assert.GreaterOrEqual(Economy.GetReach(escalones[7]).N, Corrales.Plantas / 4, "el último escalón se lleva un cuarto de corral");
            Assert.Greater(Economy.GetReach(escalones[4]).R, Economy.GetReach(escalones[3]).R);
        }

        [Test]
        public void En_el_abanico_de_cada_escalon_entran_las_plantas_que_promete()
        {
            // con las plantas cada Paso metros, en un abanico de ángulo a y alcance r entran más o menos a × r² / Paso²
            foreach (var s in new[] { Con("tijeras", "podar", Economy.Guadana), Con("tijeras", "aspi"), Con("tijeras", "aspi", "boq"), Con("tijeras", "aspi", "boq", "moto"), Con("tijeras", "aspi", "boq", "moto", Economy.Ciclon) })
            {
                var r = Economy.GetReach(s);
                float entran = r.Cone * r.R * r.R / (Corrales.Paso * Corrales.Paso);
                Assert.That(entran, Is.InRange(r.N * 0.75f, r.N * 1.5f), $"N {r.N}, alcance {r.R}, abanico {r.Cone}");
            }
        }

        [Test]
        public void La_guadana_y_el_ciclon_se_compran_despues_de_su_escalon_anterior()
        {
            var s = Con("tijeras"); s.money = 1e6f;
            Assert.IsFalse(Economy.CanBuy(s, Economy.Guadana, out _, out string b1)); Assert.IsNotNull(b1);
            s.Give("podar");
            Assert.IsTrue(Economy.CanBuy(s, Economy.Guadana, out float c1, out _)); Assert.AreEqual(Economy.Tool(Economy.Guadana).Cost, c1);
            var a = Con("tijeras", "aspi", "boq"); a.money = 1e7f;
            Assert.IsFalse(Economy.CanBuy(a, Economy.Ciclon, out _, out string b2)); Assert.IsNotNull(b2);
            a.Give("moto");
            Assert.IsTrue(Economy.TryBuy(a, Economy.Ciclon));
            CollectionAssert.Contains(Economy.HerrOrder, Economy.Guadana);
            CollectionAssert.Contains(Economy.HerrOrder, Economy.Ciclon);
        }

        [Test]
        public void El_tanque_y_el_canasto_crecen_con_los_corrales()
        {
            var t = Con("tijeras");
            Assert.AreEqual(Economy.Canasto, Economy.Capacity(t));
            t.Give("carret"); Assert.AreEqual(Economy.Carretilla, Economy.Capacity(t));
            var a = Con("tijeras", "aspi");
            Assert.AreEqual(Economy.TanqueBase, Economy.Capacity(a));
            a.SetLv("moch", 8); a.Give("carre");
            Assert.AreEqual((Economy.TanqueBase + 8 * Economy.TanquePaso) * 3, Economy.Capacity(a));
            // el tanque del final aguanta varias aspiradas del último escalón con el rinde al tope
            a.Give("boq"); a.Give("moto"); a.Give(Economy.Ciclon);
            int porAspirada = Economy.GetReach(a).N * Economy.YieldP(Economy.Up("rinde").Max);
            Assert.GreaterOrEqual(Economy.Capacity(a), 5 * porAspirada);
        }

        // ───────── corral barrido: dejar un corral entero sin una planta madura ─────────
        [Test]
        public void La_racha_de_un_corral_dura_lo_que_tarda_en_rebrotar()
        {
            Assert.IsTrue(Barrido.SigueRacha(0, 15));
            Assert.IsTrue(Barrido.SigueRacha(15, 15));
            Assert.IsFalse(Barrido.SigueRacha(15.1f, 15), "lo primero que cortaste ya volvió a crecer");
            Assert.IsFalse(Barrido.SigueRacha(-1, 15));
        }

        [Test]
        public void Un_corral_queda_barrido_sin_maduras_y_con_tu_parte_cortada()
        {
            int todas = Economy.PlantasMax, parte = Mathf.CeilToInt(todas * Barrido.ParteLimpio);
            Assert.IsTrue(Barrido.Limpio(todas, todas, 0));
            Assert.IsTrue(Barrido.Limpio(parte, todas, 0), "el resto lo cortó la cuadrilla");
            Assert.IsFalse(Barrido.Limpio(parte - 1, todas, 0), "cortaste menos que tu parte");
            Assert.IsFalse(Barrido.Limpio(todas, todas, 1), "queda una madura");
            Assert.IsFalse(Barrido.Limpio(Barrido.MinimoLimpio - 1, Barrido.MinimoLimpio - 1, 0), "con muy pocas plantas no cuenta");
            Assert.IsTrue(Barrido.Limpio(Economy.PlantasInicio, Economy.PlantasInicio, 0), "el corral del arranque sí");
            Assert.IsTrue(Barrido.Limpio(Economy.PlantasNuevo, Economy.PlantasNuevo, 0), "y uno recién abierto (64 plantas), también");
        }

        [Test]
        public void El_premio_son_doradas_seguras_en_el_rebrote_segun_el_tamano_del_corral()
        {
            Assert.AreEqual(0, Barrido.Doradas(Barrido.PlantasPorDorada - 1));
            Assert.AreEqual(1, Barrido.Doradas(Barrido.PlantasPorDorada));
            Assert.AreEqual(Economy.PlantasMax / Barrido.PlantasPorDorada, Barrido.Doradas(Economy.PlantasMax));
            Assert.AreEqual(0, Barrido.Doradas(-5));
            // menos de una de cada diez plantas: el premio se nota sin ser la cosecha
            Assert.LessOrEqual(Barrido.Doradas(Economy.PlantasMax) * 10, Economy.PlantasMax);
        }

        // ───────── revisión del 25/12 a la noche (vuelta 2, tanda 0) ─────────
        [Test]
        public void La_ultima_madura_la_puede_cortar_un_empleado_y_el_barrido_sale_igual()
        {
            int todas = Economy.PlantasMax; float reb = 15;
            var r = new Rachas(Razas.Count);
            r.Corte(2, todas - 4, 10, reb);                                 // vos cortás todas menos 4
            Assert.IsFalse(r.Cierra(2, todas, 4, 10, reb));
            Assert.AreEqual(todas - 4, r.De(2));
            Assert.IsTrue(r.Cierra(2, todas, 0, 12, reb), "las 4 que faltaban las sacó la cuadrilla");
            Assert.AreEqual(0, r.De(2), "la racha se cierra con el premio");
            Assert.IsFalse(r.Cierra(2, todas, 0, 12.5f, reb), "no se cobra dos veces");
        }

        [Test]
        public void Sin_racha_tuya_la_cuadrilla_sola_no_barre_el_corral()
        {
            var r = new Rachas(Razas.Count);
            Assert.IsFalse(r.Cierra(0, Economy.PlantasMax, 0, 5, 15));
            r.Corte(0, Mathf.CeilToInt(Economy.PlantasMax * Barrido.ParteLimpio) - 1, 5, 15);
            Assert.IsFalse(r.Cierra(0, Economy.PlantasMax, 0, 6, 15), "cortaste menos que tu parte");
            Assert.IsFalse(r.Cierra(-1, Economy.PlantasMax, 0, 6, 15));
            Assert.IsFalse(r.Cierra(99, Economy.PlantasMax, 0, 6, 15));
            r.Corte(99, 5, 6, 15); r.Corte(0, 0, 6, 15);
            Assert.AreEqual(0, r.De(99));
        }

        [Test]
        public void La_racha_vencida_arranca_de_cero_y_no_cierra()
        {
            int todas = Economy.PlantasMax; float reb = 15;
            var r = new Rachas(Razas.Count);
            r.Corte(1, 30, 0, reb);
            r.Corte(1, 10, 20, reb);                                        // pasó el rebrote: las 30 primeras ya crecieron
            Assert.AreEqual(10, r.De(1));
            r.Corte(1, todas, 21, reb);
            Assert.IsFalse(r.Cierra(1, todas, 0, 60, reb), "el corte fue hace más que un rebrote");
            Assert.AreEqual(0, r.De(1));
        }

        [Test]
        public void Regada_o_con_aspersor_la_racha_dura_lo_que_tarda_la_planta_mas_rapida()
        {
            float reb = Economy.RebroteBase[0];
            Assert.AreEqual(reb, Barrido.Ventana(reb, Riego.Velocidad(false, false)));
            Assert.AreEqual(reb / Riego.MultMojada, Barrido.Ventana(reb, Riego.Velocidad(true, false)), 1e-4f);
            Assert.AreEqual(reb * Riego.RebroteAspersor, Barrido.Ventana(reb, Riego.Velocidad(false, true)), 1e-4f);
            Assert.AreEqual(reb, Barrido.Ventana(reb, 0), "nunca más larga que el rebrote");
            // el caso que fallaba: con el corral regado, cortar dos veces las mismas 16 no suma 32
            int todas = Economy.PlantasMax; float ventana = Barrido.Ventana(reb, Riego.Velocidad(true, true));
            var r = new Rachas(Razas.Count);
            r.Corte(0, 16, 0, ventana);
            r.Corte(0, 16, ventana + 0.1f, ventana);                        // rebrotaron y las volviste a cortar
            Assert.AreEqual(16, r.De(0), "son las mismas plantas: la racha vieja ya venció");
            Assert.IsFalse(r.Cierra(0, todas, 0, ventana + 0.2f, ventana));
        }

        [Test]
        public void La_planta_premiada_brota_dorada_y_no_multicolor()
        {
            foreach (int abono in new[] { 0, Economy.Up(Economy.Abono).Max })
            {
                var s = new GameState(); s.SetLv(Economy.Abono, abono);
                float r = Barrido.Suerte(true, 0.99f, Economy.ChanceArco(s));
                Assert.AreEqual(1, Economy.Brote(s, r), "dorada");
                Assert.AreEqual(0.99f, Barrido.Suerte(false, 0.99f, Economy.ChanceArco(s)), "sin premio, el azar de siempre");
                Assert.AreEqual(0, Economy.Brote(s, Barrido.Suerte(false, 0.99f, Economy.ChanceArco(s))));
            }
        }
    }
}
