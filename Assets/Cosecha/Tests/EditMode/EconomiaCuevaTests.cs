using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // Vuelta 2 (26/12), línea cueva: la economía de abajo rehecha con sim/cueva.py (el porqué, en ECONOMIA_CUEVA.md).
    // Estos tests no fijan precios: leen las constantes y cuidan las relaciones que el simulador necesita para que el
    // nivel 2 dure lo que tiene que durar. Si alguno falla después de tocar un número, correr el simulador de nuevo.
    public sealed class EconomiaCuevaTests
    {
        // Lo que deja la chacra terminada por segundo, según sim/economia.py (jugador bueno). No sale del código.
        const float ChacraAlFinal = 37600f;
        // Lo que se pierde de chacra por bajar a las macetas y volver: dos viajes de montacargas, caminar y la vuelta.
        const float Viaje = 45f;

        // La partida de alguien que terminó la chacra y recién abre la trampilla.
        static GameState Arriba()
        {
            var s = new GameState();
            s.mayor = Economy.Mayor.Length - 1;
            s.SetLv("tost", 5); s.SetLv("rinde", 3); s.SetLv("fert", 6);
            return s;
        }

        // Con todo lo de abajo comprado y la mejor raza en todos los grupos.
        static GameState Todo()
        {
            var s = Arriba();
            for (int i = 1; i < Razas.Cueva; i++) s.SetLv(Macetas.KeySemilla(i), 1);
            for (int g = 0; g < Macetas.Grupos; g++)
            {
                s.SetLv(Macetas.KeyLuz(g), Macetas.LuzMax); s.SetLv(Humedad.KeyVent(g), Humedad.VentMax);
                Macetas.Elegir(s, g, Macetas.MejorRaza(s));
            }
            s.SetLv(Macetas.KeyCarga, Macetas.Capacidad.Length - 1); s.SetLv(Macetas.KeyNivel, 1);
            foreach (var k in Hongos.Compras) s.SetLv(k, Hongos.NivelMax(k));
            return s;
        }

        static GameState Grupos(int n)
        {
            var s = Arriba();
            for (int g = 0; g < n; g++) { s.SetLv(Macetas.KeyLuz(g), 1); Macetas.Elegir(s, g, Razas.PrimeraCueva); }
            return s;
        }

        // Lo que paga la jaula por una cosecha entera de un grupo, sin dorados ni moho.
        static float Cosecha(GameState s, int g) =>
            Macetas.Activa(s, g) ? Macetas.PorGrupo * (Economy.YieldP(s.Lv("rinde")) + Macetas.Extra[Macetas.Luz(s, g)]) * Economy.ValorCogollo(s, Macetas.Raza(s, g)) : 0;
        static float Cosecha(GameState s) { float v = 0; for (int g = 0; g < Macetas.Grupos; g++) v += Cosecha(s, g); return v; }
        // $ por segundo de las macetas si levantás todo apenas madura.
        static float RindeMacetas(GameState s) { float v = 0; for (int g = 0; g < Macetas.Grupos; g++) if (Macetas.Activa(s, g)) v += Cosecha(s, g) / Macetas.Rebrote(s, g); return v; }
        static float GeodaMedia(GameState s) => Geodas.Premio(s, 0.5f, false) * (1 + (Geodas.Dorada - 1) / Geodas.DoradaCada);

        // ───────── el ritmo: una ronda de minuto y medio ─────────

        [Test]
        public void Abajo_el_fertilizante_de_la_chacra_no_apura_las_macetas()
        {
            var con = Grupos(1); var sin = Grupos(1); sin.SetLv("fert", 0);
            Assert.AreEqual(Macetas.Rebrote(sin, 0), Macetas.Rebrote(con, 0), 1e-4f);
            Assert.AreEqual(Macetas.RebroteCueva[0] / Macetas.Vel[1], Macetas.Rebrote(con, 0), 1e-4f);
            Assert.Less(Economy.Rebrote(con, 5), Economy.Rebrote(sin, 5), "arriba sí cuenta");
        }

        [Test]
        public void Nada_de_abajo_madura_en_menos_de_un_minuto_ni_en_mas_de_dos()
        {
            for (int r = 0; r < Razas.Cueva; r++)
                for (int l = 1; l <= Macetas.LuzMax; l++)
                    Assert.That(Macetas.RebroteCueva[r] / Macetas.Vel[l], Is.InRange(60f, 120f), $"raza {r}, lámpara {l}");
            for (int e = 0; e < Hongos.Especies; e++)
                for (int k = 0; k < Hongos.RiegoVel.Length; k++)
                    Assert.That(Hongos.Crece[e] / Hongos.RiegoVel[k], Is.InRange(60f, 120f), $"especie {e}, riego {k}");
        }

        [Test]
        public void Las_macetas_y_los_hongos_tardan_parecido()
        {
            // Si una galería madura mucho antes que la otra, conviene quedarse en esa y la otra pasa a ser decorado.
            var s = Todo();
            float macetas = Macetas.Rebrote(s, 0), hongos = Hongos.Tarda(s, Hongos.Especies - 1);
            Assert.That(macetas / hongos, Is.InRange(0.75f, 1.35f));
        }

        [Test]
        public void La_lampara_mejor_suma_mas_por_los_cogollos_que_por_el_apuro()
        {
            for (int l = 2; l <= Macetas.LuzMax; l++)
            {
                float porApuro = Macetas.Vel[l] / Macetas.Vel[l - 1];
                float porCogollos = (4f + Macetas.Extra[l]) / (4f + Macetas.Extra[l - 1]);
                Assert.Greater(porCogollos, porApuro, $"lámpara {l}");
                Assert.Greater(Macetas.Vel[l], Macetas.Vel[l - 1]);
            }
        }

        // ───────── que ninguna de las dos galerías sea decorado ─────────

        [Test]
        public void Con_todo_comprado_las_dos_galerias_pesan_parecido()
        {
            var s = Todo();
            float macetas = RindeMacetas(s), hongos = Hongos.Rinde(s);
            Assert.That(macetas / hongos, Is.InRange(0.5f, 2f), $"macetas {macetas:0} $/s, hongos {hongos:0} $/s");
        }

        [Test]
        public void El_primer_cantero_de_hongos_ya_rinde_como_un_grupo_de_macetas()
        {
            // Al abrir la galería de hongos no puede pasar lo del arranque viejo: pagar el nivel y que no deje nada.
            var s = Grupos(1); s.SetLv(Macetas.KeyNivel, 1);
            Assert.That(Hongos.Rinde(s) / RindeMacetas(s), Is.InRange(0.5f, 2f));
        }

        // ───────── el arranque ─────────

        [Test]
        public void El_primer_grupo_cuesta_menos_que_un_minuto_de_chacra()
        {
            Assert.Less(Macetas.CostoLuz[0][0], 60 * ChacraAlFinal);
        }

        [Test]
        public void Con_tres_grupos_prendidos_bajar_ya_paga_el_viaje()
        {
            Assert.Greater(Cosecha(Grupos(3)), Viaje * ChacraAlFinal);
            float tres = Macetas.CostoLuz[0][0] + Macetas.CostoLuz[1][0] + Macetas.CostoLuz[2][0];
            Assert.Less(tres, 120 * ChacraAlFinal, "y los tres se compran con dos minutos de chacra");
        }

        [Test]
        public void Prender_un_grupo_se_paga_en_pocas_cosechas()
        {
            float cosecha = Cosecha(Grupos(1), 0);
            for (int g = 0; g < Macetas.Grupos; g++) Assert.Less(Macetas.CostoLuz[g][0], 6 * cosecha, $"grupo {g + 1}");
        }

        // ───────── las tablas ─────────

        [Test]
        public void Los_precios_suben_con_el_grupo_y_con_el_nivel()
        {
            for (int g = 0; g < Macetas.Grupos; g++)
            {
                for (int l = 1; l < Macetas.LuzMax; l++) Assert.Greater(Macetas.CostoLuz[g][l], Macetas.CostoLuz[g][l - 1]);
                Assert.Greater(Humedad.Costo[g][1], Humedad.Costo[g][0]);
                if (g == 0) continue;
                for (int l = 0; l < Macetas.LuzMax; l++) Assert.Greater(Macetas.CostoLuz[g][l], Macetas.CostoLuz[g - 1][l]);
                for (int v = 0; v < Humedad.VentMax; v++) Assert.Greater(Humedad.Costo[g][v], Humedad.Costo[g - 1][v]);
            }
            for (int i = 1; i < Razas.Cueva; i++)
            {
                Assert.Greater(Macetas.CostoSemilla[i], Macetas.CostoSemilla[i - 1]);
                Assert.Greater(Macetas.ValorCueva[i], Macetas.ValorCueva[i - 1]);
            }
            for (int e = 0; e < Hongos.Especies; e++)
            {
                for (int n = 1; n < Hongos.CanterosMax; n++) Assert.Greater(Hongos.CostoCantero[e][n], Hongos.CostoCantero[e][n - 1]);
                if (e == 0) continue;
                Assert.Greater(Hongos.Valor[e], Hongos.Valor[e - 1]);
                Assert.Greater(Hongos.CostoCantero[e][0], Hongos.CostoCantero[e - 1][Hongos.CanterosMax - 1], "abrir la especie que sigue cuesta más que el último cantero de la anterior");
            }
            Assert.AreEqual(0f, Hongos.CostoCantero[0][0], "el primer cantero viene con la galería");
            Assert.AreEqual(0f, Macetas.CostoSemilla[0], "la primera raza viene con la cueva");
        }

        [Test]
        public void La_ventilacion_cuesta_menos_que_la_lampara_que_la_pide()
        {
            for (int g = 0; g < Macetas.Grupos; g++)
                for (int v = 0; v < Humedad.VentMax; v++)
                    Assert.Less(Humedad.Costo[g][v], Macetas.CostoLuz[g][v + 1] * 0.5f, $"grupo {g + 1}, ventilación {v + 1}");
        }

        [Test]
        public void La_escalera_de_razas_es_corta()
        {
            // Lo que más sube el ingreso son los grupos y las lámparas; la semilla acompaña.
            Assert.Less(Macetas.ValorCueva[Razas.Cueva - 1] / Macetas.ValorCueva[0], 4f);
            for (int i = 1; i < Razas.Cueva; i++) Assert.Less(Macetas.ValorCueva[i] / Macetas.ValorCueva[i - 1], 1.5f);
            Assert.Greater(Macetas.ValorCueva[0], 10 * Economy.Valor[Razas.Count - 1], "la peor de abajo vale mucho más que la mejor de arriba");
        }

        [Test]
        public void El_total_de_abajo_entra_en_la_plata_y_ninguna_compra_es_un_muro()
        {
            float total = 0, mayor = 0;
            void Sumar(float c) { total += c; mayor = Mathf.Max(mayor, c); }
            foreach (var fila in Macetas.CostoLuz) foreach (float c in fila) Sumar(c);
            foreach (var fila in Humedad.Costo) foreach (float c in fila) Sumar(c);
            foreach (var fila in Hongos.CostoCantero) foreach (float c in fila) Sumar(c);
            foreach (float c in Macetas.CostoSemilla) Sumar(c);
            foreach (float c in Macetas.CostoCarga) Sumar(c);
            foreach (float c in Hongos.CostoRiego) Sumar(c);
            foreach (float c in Hongos.CostoCanasta) Sumar(c);
            foreach (float c in Hongos.CostoAbanico) Sumar(c);
            Sumar(Macetas.CostoNivel[0]);
            // sim/cueva.py: con unos 1.180 millones en total el jugador bueno tarda 39 minutos
            Assert.That(total, Is.InRange(0.9e9f, 1.5e9f));
            // la plata es un float: por encima de 16 millones ya no cuenta de a un peso, y con mucho más se nota
            Assert.LessOrEqual(mayor, 70e6f);
            // y la más cara se junta en menos de tres minutos con lo que deja todo lo demás
            var s = Todo();
            Assert.Less(mayor, 180 * 0.5f * (RindeMacetas(s) + Hongos.Rinde(s)));
        }

        // ───────── las geodas: un premio, no el negocio ─────────

        [Test]
        public void La_geoda_paga_mas_con_cada_lampara_que_prendes()
        {
            var s = Arriba();
            Assert.AreEqual(1f, Geodas.PorGaleria(s), 1e-5f);
            float antes = GeodaMedia(s);
            for (int g = 0; g < Macetas.Grupos; g++)
                for (int l = 1; l <= Macetas.LuzMax; l++)
                {
                    s.SetLv(Macetas.KeyLuz(g), l);
                    Assert.Greater(GeodaMedia(s), antes);
                    antes = GeodaMedia(s);
                }
            Assert.AreEqual(1 + Geodas.PorLuz * Macetas.Grupos * Macetas.LuzMax, Geodas.PorGaleria(s), 1e-4f);
        }

        [Test]
        public void Una_geoda_vale_la_pena_pero_no_es_la_mejor_fuente_de_plata()
        {
            // vale la pena: partir una (unos cinco segundos) deja más que ese rato de chacra
            Assert.Greater(GeodaMedia(Arriba()), 5 * ChacraAlFinal);
            // no es el negocio: la pared suelta una cada «Vuelve» segundos, y eso es poco al lado de lo que cultivás
            var uno = Grupos(1);
            Assert.Less(GeodaMedia(uno) / Geodas.Vuelve, 0.35f * RindeMacetas(uno), "con un grupo solo");
            var todo = Todo();
            Assert.Less(GeodaMedia(todo) / Geodas.Vuelve, 0.10f * (RindeMacetas(todo) + Hongos.Rinde(todo)), "con todo");
            Assert.Greater(GeodaMedia(todo) / Geodas.Vuelve, 0.02f * (RindeMacetas(todo) + Hongos.Rinde(todo)), "y tampoco se vuelve invisible");
        }

        // ───────── la cama ─────────

        [Test]
        public void La_cama_ofrece_dormir_o_dice_por_que_todavia_no()
        {
            var s = Arriba();
            Assert.AreEqual("Dormir hasta mañana", Rancho.PromptCama(s, out bool conTecla));
            Assert.IsTrue(conTecla);
            Rancho.Dormir(s, 0.3f);
            Assert.AreEqual(Rancho.FraseDesvelo(s), Rancho.PromptCama(s, out conTecla));
            Assert.IsFalse(conTecla, "desvelado no se ofrece la tecla");
            Rancho.Tick(s, Rancho.Desvelo + 1);
            Assert.AreEqual("Dormir hasta mañana", Rancho.PromptCama(s, out conTecla));
            Assert.IsTrue(conTecla);
        }

        [Test]
        public void Despues_de_dormir_no_hay_sueno_hasta_que_pasa_el_desvelo()
        {
            var s = Arriba();
            Assert.IsFalse(Rancho.Desvelado(s));
            Rancho.Dormir(s, 0.3f);
            Assert.IsTrue(Rancho.Desvelado(s));
            Assert.AreEqual(Rancho.Desvelo, s.sinSueno, 1e-4f);
            Rancho.Tick(s, Rancho.Desvelo - 1);
            Assert.IsTrue(Rancho.Desvelado(s), "falta un segundo");
            StringAssert.Contains("sueño", Rancho.FraseDesvelo(s));
            Rancho.Tick(s, 5);
            Assert.IsFalse(Rancho.Desvelado(s));
            Assert.AreEqual(0f, s.sinSueno);
            Rancho.Tick(s, 100); Rancho.Tick(null, 1);
            Assert.AreEqual(0f, s.sinSueno, "no baja de cero");
        }

        [Test]
        public void El_desvelo_se_guarda_y_una_partida_de_antes_puede_dormir()
        {
            var s = Arriba();
            Rancho.Dormir(s, 0.3f); Rancho.Tick(s, 100);
            var s2 = GameState.FromJson(JsonUtility.ToJson(s));
            Assert.AreEqual(Rancho.Desvelo - 100, s2.sinSueno, 1e-3f);
            var vieja = GameState.FromJson("{\"money\":5000,\"noches\":4}");
            Assert.IsFalse(Rancho.Desvelado(vieja));
            Assert.AreEqual(4, vieja.noches);
        }

        [Test]
        public void El_desvelo_dura_mas_que_dos_cosechas()
        {
            // Dormir da una cosecha entera de regalo: si se pudiera cada ronda, sería la mitad de las macetas.
            float rebrote = 0;
            for (int r = 0; r < Razas.Cueva; r++) rebrote = Mathf.Max(rebrote, Macetas.RebroteCueva[r]);
            Assert.GreaterOrEqual(Rancho.Desvelo, 2 * rebrote);
            Assert.GreaterOrEqual(Rancho.Desvelo, Rancho.Noche);
        }

        [Test]
        public void El_aviso_del_desvelo_dice_cuanto_falta()
        {
            var s = Arriba();
            s.sinSueno = 170;
            StringAssert.Contains("3 minutos", Rancho.FraseDesvelo(s));
            s.sinSueno = 40;
            StringAssert.Contains("minuto más", Rancho.FraseDesvelo(s));
        }
    }
}
