using NUnit.Framework;

namespace Cosecha.Tests
{
    // Precios y reglas de ECONOMIA.md (aprobados el 10/12/26).
    public sealed class EconomyTests
    {
        [Test]
        public void Partida_nueva_arranca_con_medio_corral_1_y_los_demas_cerrados()
        {
            var s = new GameState();
            Assert.AreEqual(Economy.PlantasMax / 2, s.Plantas(0));
            Assert.AreEqual(0, s.Plantas(0) % Economy.Compra, "compras enteras");
            for (int i = 1; i < Razas.Count; i++) Assert.AreEqual(0, s.Plantas(i), $"corral {i + 1}");
        }

        [Test]
        public void Las_plantas_se_compran_de_a_un_surco_y_cada_surco_sale_mas_caro()
        {
            var s = new GameState { money = 1e6f };
            Assert.IsTrue(Economy.CanBuy(s, Economy.KeyPlanta(0), out float c1, out _));
            Assert.AreEqual(Economy.PlantaBase[0], c1);
            Economy.TryBuy(s, Economy.KeyPlanta(0));
            Assert.AreEqual(Economy.PlantasInicio + Economy.Compra, s.Plantas(0), "entran dos surcos enteros");
            Assert.AreEqual(1e6f - c1, s.money);
            Economy.CanBuy(s, Economy.KeyPlanta(0), out float c2, out _);
            Assert.AreEqual(UnityEngine.Mathf.Round(Economy.PlantaBase[0] * Economy.PlantaMult), c2);
            Assert.Greater(c2, c1);
        }

        [Test]
        public void El_ultimo_surco_llena_el_corral()
        {
            var s = new GameState { money = 1e9f };
            s.plantas[0] = Economy.PlantasMax - Economy.Compra;
            Economy.CanBuy(s, Economy.KeyPlanta(0), out float ultimo, out _);
            int comprados = Economy.Compras(Economy.PlantasMax - Economy.Compra) - Economy.Compras(Economy.PlantasInicio);
            Assert.AreEqual(UnityEngine.Mathf.Round(Economy.PlantaBase[0] * UnityEngine.Mathf.Pow(Economy.PlantaMult, comprados)), ultimo);
            Assert.IsTrue(Economy.TryBuy(s, Economy.KeyPlanta(0)));
            Assert.IsFalse(Economy.CanBuy(s, Economy.KeyPlanta(0), out _, out string blocked));
            Assert.AreEqual("Corral lleno", blocked);
            Assert.IsFalse(Economy.TryBuy(s, Economy.KeyPlanta(0)));
            Assert.AreEqual(Economy.PlantasMax, s.Plantas(0));
        }

        [Test]
        public void Un_corral_con_un_surco_a_medias_no_se_pasa_del_tope()
        {
            var s = new GameState { money = 1e9f };
            s.plantas[0] = Economy.PlantasMax - 3;
            Assert.IsTrue(Economy.TryBuy(s, Economy.KeyPlanta(0)));
            Assert.AreEqual(Economy.PlantasMax, s.Plantas(0));
        }

        [Test]
        public void El_corral_tiene_surcos_enteros_y_las_proporciones_de_antes()
        {
            Assert.AreEqual(Corrales.Plantas, Economy.PlantasMax);
            Assert.AreEqual(2 * Corrales.PorFila, Economy.Compra, "se compran de a dos surcos");
            Assert.AreEqual(256, Economy.PlantasMax, "16 × 16");
            Assert.AreEqual(0, Economy.PlantasInicio % Economy.Compra);
            Assert.AreEqual(0, Economy.PlantasNuevo % Economy.Compra);
            Assert.AreEqual(6, (Economy.PlantasMax - Economy.PlantasNuevo) / Economy.Compra, "seis compras para llenar un corral nuevo, como con 64");
            Assert.AreEqual(Corrales.Filas, Economy.Surcos(Economy.PlantasMax));
            Assert.AreEqual(Economy.PlantasMax / 2, Economy.PlantasInicio, "antes 8 de 16");
            Assert.AreEqual(Economy.PlantasMax / 4, Economy.PlantasNuevo, "antes 4 de 16");
        }

        // Las partidas de antes del 25/12 tenían corrales de 16: pasan en proporción, a compras enteras.
        [TestCase(0, 0), TestCase(4, 16), TestCase(8, 32), TestCase(12, 48), TestCase(16, 64), TestCase(5, 24), TestCase(1, 8), TestCase(15, 64), TestCase(40, 64)]
        public void Las_plantas_de_una_partida_vieja_pasan_en_proporcion(int viejas, int nuevas)
        {
            Assert.AreEqual(nuevas * Economy.PlantasMax / 64, Economy.MigrarPlantas(viejas, 0));
        }

        // Las del 25 y 26/12 (v0.4) tenían corrales de 64.
        [TestCase(0, 0), TestCase(8, 32), TestCase(16, 64), TestCase(32, 128), TestCase(40, 160), TestCase(64, 256), TestCase(3, 32), TestCase(90, 256)]
        public void Las_plantas_de_una_partida_de_la_v04_pasan_en_proporcion(int viejas, int nuevas)
        {
            Assert.AreEqual(nuevas, Economy.MigrarPlantas(viejas, 1));
        }

        [Test]
        public void Una_partida_de_la_v04_agranda_los_corrales_una_sola_vez_y_no_toca_la_cuota()
        {
            var s = GameState.FromJson("{\"money\":900,\"corralV\":1,\"cuotas\":2,\"cuotaT\":120,\"plantas\":[64,32,16,0,0,0],\"tools\":[\"tijeras\"]}");
            CollectionAssert.AreEqual(new[] { 256, 128, 64, 0, 0, 0 }, s.plantas);
            Assert.AreEqual(900, s.money); Assert.AreEqual(120, s.cuotaT, "el reloj de la cuota sigue donde estaba");
            Assert.AreEqual(Economy.CorralV, s.corralV);
            var otra = GameState.FromJson(UnityEngine.JsonUtility.ToJson(s));
            CollectionAssert.AreEqual(s.plantas, otra.plantas);
        }

        [Test]
        public void Una_partida_vieja_carga_con_los_corrales_en_proporcion_y_una_nueva_no_se_toca()
        {
            // así guardaba la v0.3.1: sin corralV
            var vieja = GameState.FromJson("{\"money\":900,\"plantas\":[16,8,4,0,0,0],\"tools\":[\"tijeras\"]}");
            Assert.AreEqual(Economy.PlantasMax, vieja.Plantas(0));
            Assert.AreEqual(Economy.PlantasMax / 2, vieja.Plantas(1));
            Assert.AreEqual(Economy.PlantasMax / 4, vieja.Plantas(2));
            Assert.AreEqual(0, vieja.Plantas(3));
            Assert.AreEqual(900, vieja.money);
            Assert.AreEqual(Economy.CorralV, vieja.corralV);
            // guardada otra vez, ya no se vuelve a multiplicar
            var otra = GameState.FromJson(UnityEngine.JsonUtility.ToJson(vieja));
            Assert.AreEqual(Economy.PlantasMax / 2, otra.Plantas(1));
            Assert.AreEqual(Economy.PlantasMax / 4, otra.Plantas(2));
        }

        // Vuelta 2, tanda 0: una partida de la v0.3.1 a mitad de camino conserva la plata y lo comprado, pero encuentra
        // las cuotas de ahora. El plazo de la cuota en curso arranca de cero: si no, cargaba vencida o por vencer y el
        // recargo del 10 % ya se calculaba sobre el monto nuevo.
        [Test]
        public void Una_partida_vieja_a_mitad_de_camino_arranca_la_cuota_en_curso_con_el_plazo_entero()
        {
            var vieja = GameState.FromJson("{\"money\":7900,\"cuotas\":5,\"cuotaT\":415,\"recargos\":0,\"multa\":0,\"plantas\":[16,16,12,8,0,0],\"tools\":[\"tijeras\",\"aspi\"]}");
            Assert.AreEqual(5, Deuda.Pagadas(vieja));
            Assert.AreEqual(Deuda.Monto[5], Deuda.Proxima(vieja), "la cuota que sigue es la de ahora");
            Assert.AreEqual(0, vieja.cuotaT);
            Assert.AreEqual(Deuda.Plazo[5], Deuda.Vence(vieja));
            Assert.AreEqual(0, Deuda.Tick(vieja, 30), "en el primer medio minuto no hay recargo");
            Assert.AreEqual(7900, vieja.money);

            // una que ya estaba vencida: conserva la multa que traía (en la escala vieja) y no suma otra al cargar
            var vencida = GameState.FromJson("{\"money\":50,\"cuotas\":6,\"cuotaT\":900,\"recargos\":3,\"multa\":9000,\"plantas\":[16,16,16,16,4,0]}");
            Assert.AreEqual(0, vencida.recargos);
            Assert.IsFalse(Deuda.Vencida(vencida));
            Assert.AreEqual(Deuda.Monto[6] + 9000, Deuda.Proxima(vencida));
            Assert.AreEqual(0, Deuda.Tick(vencida, 1));

            // guardada con el juego de ahora, el reloj de la cuota sigue donde estaba
            vieja.cuotaT = 200; vieja.recargos = 0;
            var otra = GameState.FromJson(UnityEngine.JsonUtility.ToJson(vieja));
            Assert.AreEqual(200, otra.cuotaT);
        }

        // ¿Queda jugable? Con cualquier cantidad de cuotas pagadas, la partida vieja tiene plantas que dan plata y una
        // cuota con monto y plazo; la última no pide más que lo que queda de la deuda de ahora.
        [Test]
        public void Una_partida_vieja_no_queda_trabada_en_ninguna_cuota()
        {
            for (int pagadas = 0; pagadas <= Deuda.Cuotas; pagadas++)
            {
                var s = GameState.FromJson("{\"money\":0,\"cuotas\":" + pagadas + ",\"cuotaT\":5000,\"recargos\":5,\"plantas\":[8,0,0,0,0,0]}");
                Assert.GreaterOrEqual(s.Plantas(0), Economy.PlantasInicio, "siempre hay un corral que rinde");
                if (pagadas == Deuda.Cuotas) { Assert.IsTrue(Deuda.Saldada(s)); continue; }
                Assert.Greater(Deuda.Proxima(s), 0);
                Assert.Greater(Deuda.Vence(s), 0, $"cuota {pagadas + 1}: el plazo corre de nuevo");
                Assert.LessOrEqual(Deuda.Resta(s), Deuda.Total);
                s.money = Deuda.Proxima(s);
                Assert.IsTrue(Economy.TryBuy(s, Deuda.Key), $"la cuota {pagadas + 1} se puede pagar con la plata justa");
            }
        }

        [Test]
        public void Desbloquear_el_corral_2_se_cobra_y_lo_abre_con_un_cuarto_de_las_plantas()
        {
            var s = new GameState { money = Economy.Desbloqueo[1] + 50 };
            Assert.IsTrue(Economy.TryBuy(s, Economy.KeyCorral(1)));
            Assert.AreEqual(50, s.money);
            Assert.AreEqual(Economy.PlantasNuevo, s.Plantas(1));
            Assert.IsFalse(Economy.CanBuy(s, Economy.KeyCorral(1), out _, out string blocked));
            Assert.AreEqual("Abierto", blocked);
        }

        [TestCase(1, 100), TestCase(2, 4000), TestCase(3, 45000), TestCase(4, 400000), TestCase(5, 1500000)]
        public void Precio_de_desbloqueo_de_cada_corral(int corral, float precio)
        {
            var s = new GameState();
            for (int i = 0; i < corral; i++) s.plantas[i] = 4;
            Economy.CanBuy(s, Economy.KeyCorral(corral), out float cost, out string blocked);
            Assert.AreEqual(precio, cost);
            Assert.IsNull(blocked);
        }

        [TestCase(1), TestCase(2), TestCase(3), TestCase(4), TestCase(5)]
        public void El_primer_surco_extra_de_un_corral_nuevo_cuesta_su_base(int corral)
        {
            var s = new GameState();
            s.plantas[corral] = Economy.PlantasNuevo;
            Economy.CanBuy(s, Economy.KeyPlanta(corral), out float cost, out _);
            Assert.AreEqual(Economy.PlantaBase[corral], cost);
            Assert.Greater(Economy.PlantaBase[corral], Economy.PlantaBase[corral - 1], "cada raza más cara que la anterior");
        }

        [Test]
        public void Un_corral_se_desbloquea_solo_si_el_anterior_esta_abierto()
        {
            var s = new GameState { money = 1e6f };
            Assert.IsFalse(Economy.CanBuy(s, Economy.KeyCorral(2), out _, out string blocked));
            Assert.AreEqual("Primero abrí Dame Más Gasolina", blocked);
            Assert.IsFalse(Economy.TryBuy(s, Economy.KeyCorral(2)));
            Assert.AreEqual(0, s.Plantas(2));
        }

        [Test]
        public void No_se_compran_plantas_de_un_corral_cerrado()
        {
            var s = new GameState { money = 1e6f };
            Assert.IsFalse(Economy.CanBuy(s, Economy.KeyPlanta(1), out _, out string blocked));
            Assert.AreEqual("Corral cerrado", blocked);
        }

        [TestCase(0, 1f), TestCase(1, 3f), TestCase(2, 8f), TestCase(3, 20f), TestCase(4, 50f), TestCase(5, 120f)]
        public void El_cogollo_vale_lo_de_su_raza(int raza, float valor)
        {
            Assert.AreEqual(valor, Economy.ValorCogollo(new GameState(), raza), 1e-4f);
        }

        [TestCase(0, 15f), TestCase(1, 22f), TestCase(2, 28f), TestCase(3, 32f), TestCase(4, 36f), TestCase(5, 40f)]
        public void Cada_raza_rebrota_a_su_ritmo(int raza, float segundos)
        {
            Assert.AreEqual(segundos, Economy.Rebrote(new GameState(), raza), 1e-4f);
        }

        [Test]
        public void El_fertilizante_acorta_el_rebrote_un_15_por_ciento_por_nivel()
        {
            var s = new GameState();
            s.SetLv("fert", 2);
            Assert.AreEqual(40f * 0.85f * 0.85f, Economy.Rebrote(s, 5), 1e-3f);
        }

        [Test]
        public void La_venta_arranca_de_a_uno_y_sube_por_escalones_hasta_el_frasco()
        {
            var s = new GameState { money = 1e6f };
            Assert.AreEqual(1, Economy.Junta(s));
            var esperado = new[] { (5, 1.2f, 300f), (25, 1.5f, 7500f), (100, 2f, 75000f), (500, 3f, 450000f) };
            foreach (var (junta, mult, costo) in esperado)
            {
                float antes = s.money;
                Assert.IsTrue(Economy.TryBuy(s, Economy.KeyMayor));
                Assert.AreEqual(costo, antes - s.money);
                Assert.AreEqual(junta, Economy.Junta(s));
                Assert.AreEqual(3f * mult, Economy.ValorCogollo(s, 1), 1e-4f);
            }
            Assert.IsFalse(Economy.CanBuy(s, Economy.KeyMayor, out _, out string blocked));
            Assert.AreEqual("Al máximo", blocked);
        }

        [Test]
        public void La_genetica_ya_no_se_vende()
        {
            Assert.IsNull(Economy.Up("gen"));
            CollectionAssert.DoesNotContain(Economy.ChacOrder, "gen");
        }

        [TestCase("aspi", 750f), TestCase("carre", 5000f), TestCase("moto", 12000f), TestCase("dron", 30000f)]
        public void Precios_nuevos_de_las_herramientas(string key, float precio)
        {
            Assert.AreEqual(precio, Economy.Tool(key).Cost);
        }

        [TestCase("fert", 120f, 1.95f, 6), TestCase("rinde", 2000f, 4.3f, 3), TestCase("emp", 600f, 2.1f, 7)]
        public void Precios_nuevos_de_las_mejoras(string key, float base_, float mult, int max)
        {
            var u = Economy.Up(key);
            Assert.AreEqual(base_, u.Base); Assert.AreEqual(mult, u.Mult, 1e-4f); Assert.AreEqual(max, u.Max);
        }

        [Test]
        public void El_rinde_pide_la_aspiradora()
        {
            var s = new GameState { money = 1e6f };
            s.Give("tijeras");
            Assert.IsFalse(Economy.CanBuy(s, "rinde", out _, out string blocked));
            Assert.AreEqual("Primero arreglá la aspiradora", blocked);
            s.Give("aspi");
            Assert.IsTrue(Economy.CanBuy(s, "rinde", out _, out _));
        }

        [Test]
        public void Una_partida_de_antes_de_los_corrales_carga_con_el_corral_1()
        {
            var s = GameState.FromJson("{\"money\":42,\"tools\":[\"tijeras\"]}");
            Assert.AreEqual(42, s.money);
            Assert.AreEqual(Economy.PlantasInicio, s.Plantas(0));
            Assert.AreEqual(0, s.Plantas(1));
            Assert.AreEqual(0, s.mayor);
        }

        [Test]
        public void Guardar_y_cargar_conserva_corrales_y_venta()
        {
            var s = new GameState { mayor = 2 };
            s.plantas[0] = Economy.PlantasInicio + Economy.Compra; s.plantas[1] = Economy.PlantasNuevo;
            var t = GameState.FromJson(UnityEngine.JsonUtility.ToJson(s));
            Assert.AreEqual(Economy.PlantasInicio + Economy.Compra, t.Plantas(0));
            Assert.AreEqual(Economy.PlantasNuevo, t.Plantas(1));
            Assert.AreEqual(2, t.mayor);
        }

        [Test]
        public void El_cartel_ofrece_abrir_el_corral_siguiente_sumar_plantas_o_nada()
        {
            var s = new GameState();
            Assert.AreEqual(Economy.KeyPlanta(0), Economy.OfertaCartel(s, 0));
            Assert.AreEqual(Economy.KeyCorral(1), Economy.OfertaCartel(s, 1));
            Assert.IsNull(Economy.OfertaCartel(s, 2), "el corral 3 espera a que se abra el 2");
            s.plantas[0] = Economy.PlantasMax;
            Assert.IsNull(Economy.OfertaCartel(s, 0), "corral lleno");
        }

        [Test]
        public void El_texto_de_cada_compra_del_cartel()
        {
            var s = new GameState();
            Assert.AreEqual("Dos surcos nuevos", Economy.NombreCompra(Economy.KeyPlanta(0)));
            Assert.AreEqual("Abrir el corral de Dame Más Gasolina", Economy.NombreCompra(Economy.KeyCorral(1)));
            Assert.AreEqual("Venta por Bolsita", Economy.NombreCompra(Economy.KeyMayor, s));
        }

        [Test]
        public void El_mostrador_describe_el_proximo_escalon_de_venta()
        {
            var s = new GameState();
            Assert.AreEqual("De a uno → de a 5 · paga ×1,2", Economy.Effect(s, Economy.KeyMayor));
            s.mayor = Economy.Mayor.Length - 1;
            Assert.AreEqual("De a 500 · paga ×3", Economy.Effect(s, Economy.KeyMayor));
        }

        [Test]
        public void La_aspiradora_agarra_con_un_abanico_mas_ancho_en_cada_escalon()
        {
            // el cono ×1,5 del 10/12 quedó adentro de los alcances nuevos: ninguno es más angosto que aquel
            var s = new GameState(); s.Give("tijeras"); s.Give("aspi");
            Assert.AreEqual(Economy.AlcAspi.Cone, Economy.GetReach(s).Cone, 1e-4f); Assert.GreaterOrEqual(Economy.AlcAspi.Cone, 0.27f * Economy.AspiCono);
            s.Give("boq"); Assert.AreEqual(Economy.AlcBoq.Cone, Economy.GetReach(s).Cone, 1e-4f); Assert.GreaterOrEqual(Economy.AlcBoq.Cone, 0.33f * Economy.AspiCono);
            s.Give("moto"); Assert.AreEqual(Economy.AlcMoto.Cone, Economy.GetReach(s).Cone, 1e-4f); Assert.GreaterOrEqual(Economy.AlcMoto.Cone, 0.4f * Economy.AspiCono);
        }

        [Test]
        public void El_corte_justo_se_puede_comprar_con_la_aspiradora()
        {
            var s = new GameState { money = 100 }; s.Give("tijeras"); s.Give("aspi");
            Assert.IsTrue(Economy.Visible(s, "justo"));
            Assert.IsTrue(Economy.CanBuy(s, "justo", out _, out _));
        }

        [Test]
        public void El_tostadero_sube_el_precio_de_todas_las_razas()
        {
            var s = new GameState();
            float antes0 = Economy.ValorCogollo(s, 0), antes5 = Economy.ValorCogollo(s, 5);
            s.SetLv("tost", 2);
            Assert.AreEqual(antes0 * 1.21f, Economy.ValorCogollo(s, 0), 1e-4f);
            Assert.AreEqual(antes5 * 1.21f, Economy.ValorCogollo(s, 5), 1e-3f);
        }

        [Test]
        public void El_tostadero_tiene_cinco_niveles_cada_vez_mas_caros()
        {
            var s = new GameState();
            Assert.AreEqual(Economy.Up("tost").Base, Economy.Cost(s, "tost"));
            s.SetLv("tost", 1); Assert.AreEqual(UnityEngine.Mathf.Round(Economy.Up("tost").Base * Economy.Up("tost").Mult), Economy.Cost(s, "tost"));
            Assert.AreEqual(5, Economy.Up("tost").Max);
            Assert.AreEqual(1.61f, Economy.TostMult(5), 0.01f);
            CollectionAssert.Contains(Economy.ChacOrder, "tost");
        }
    }
}
