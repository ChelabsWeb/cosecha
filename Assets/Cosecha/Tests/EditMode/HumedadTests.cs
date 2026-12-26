using NUnit.Framework;

namespace Cosecha.Tests
{
    // 16/12: la cueva, tanda 4 (CAPITULO2.md): humedad por grupo, moho y ventiladores.
    // Decidido por el usuario: el moho no mata, deja cogollos que valen la mitad; se combate con un ventilador por grupo
    // (y después un extractor); los cogollos con moho se venden igual, más baratos.
    public sealed class HumedadTests
    {
        static GameState Rico(float plata = 1e9f)
        {
            var s = new GameState { money = plata };
            for (int c = 0; c < Razas.Count; c++) s.plantas[c] = 4;
            return s;
        }

        static void Luz(GameState s, int g, int nivel) { while (Macetas.Luz(s, g) < nivel) Assert.IsTrue(Macetas.TryBuy(s, Macetas.KeyLuz(g))); }

        static void Correr(GameState s, float segundos) { for (float t = 0; t < segundos; t += 0.5f) Humedad.Tick(s, 0.5f); }

        // ───────── el medidor ─────────

        [Test]
        public void Arranca_seca_y_sin_plantas_no_sube()
        {
            var s = Rico();
            Correr(s, 600);
            for (int g = 0; g < Macetas.Grupos; g++) Assert.AreEqual(0f, Humedad.Nivel(s, g));
        }

        [Test]
        public void Con_plantas_creciendo_sube_y_se_queda_entre_cero_y_uno()
        {
            var s = Rico();
            Luz(s, 0, 3);
            Correr(s, 60);
            float a = Humedad.Nivel(s, 0);
            Assert.Greater(a, 0f);
            Correr(s, 3000);
            Assert.LessOrEqual(Humedad.Nivel(s, 0), 1f);
            Assert.Greater(Humedad.Nivel(s, 0), a);
            Assert.AreEqual(0f, Humedad.Nivel(s, 1), "cada grupo tiene su medidor");
        }

        [Test]
        public void Se_acerca_al_equilibrio_de_su_lampara_y_su_ventilacion()
        {
            var s = Rico();
            Luz(s, 0, 1);
            Correr(s, 4000);
            Assert.AreEqual(Humedad.Equilibrio(s, 0), Humedad.Nivel(s, 0), 0.01f);
        }

        [Test]
        public void Un_paso_grande_da_lo_mismo_que_muchos_chicos()
        {
            // la cama (tanda 5) va a pasar el tiempo de un saque: el medidor no puede depender del paso
            var a = Rico(); var b = Rico();
            Luz(a, 0, 2); Luz(b, 0, 2);
            Correr(a, 200);
            Humedad.Tick(b, 200);
            Assert.AreEqual(Humedad.Nivel(a, 0), Humedad.Nivel(b, 0), 0.01f);
        }

        [Test]
        public void Al_apagar_el_grupo_se_seca_solo()
        {
            var s = Rico();
            Luz(s, 0, 3);
            Correr(s, 600);
            s.SetLv(Macetas.KeyLuz(0), 0);   // como si no tuviera lámpara
            float antes = Humedad.Nivel(s, 0);
            Correr(s, 600);
            Assert.Less(Humedad.Nivel(s, 0), antes * 0.2f);
        }

        // ───────── el reparto: cada lámpara pide su ventilación ─────────

        [Test]
        public void Sin_ventilacion_el_sodio_pasa_el_umbral_despacio()
        {
            var s = Rico();
            Luz(s, 0, 1);
            Assert.Greater(Humedad.Equilibrio(s, 0), Humedad.Umbral);
            Correr(s, 120);
            Assert.Less(Humedad.Nivel(s, 0), Humedad.Umbral, "los primeros dos minutos no hay moho");
        }

        [Test]
        public void El_ventilador_alcanza_para_sodio_y_LED_pero_no_para_el_sol()
        {
            var s = Rico();
            Luz(s, 0, 1);
            Assert.IsTrue(Macetas.TryBuy(s, Humedad.KeyVent(0)));
            Assert.AreEqual(1, Humedad.Vent(s, 0));
            Assert.Less(Humedad.Equilibrio(s, 0), Humedad.Umbral, "sodio");
            Luz(s, 0, 2);
            Assert.Less(Humedad.Equilibrio(s, 0), Humedad.Umbral, "LED");
            Luz(s, 0, 3);
            Assert.Greater(Humedad.Equilibrio(s, 0), Humedad.Umbral, "sol");
        }

        [Test]
        public void El_extractor_aguanta_el_sol()
        {
            var s = Rico();
            Luz(s, 0, 3);
            Assert.IsTrue(Macetas.TryBuy(s, Humedad.KeyVent(0)));
            Assert.IsTrue(Macetas.TryBuy(s, Humedad.KeyVent(0)));
            Assert.AreEqual(Humedad.VentMax, Humedad.Vent(s, 0));
            Assert.Less(Humedad.Equilibrio(s, 0), Humedad.Umbral);
        }

        // ───────── el moho ─────────

        [Test]
        public void Debajo_del_umbral_no_hay_moho()
        {
            Assert.AreEqual(0f, Humedad.ProbMoho(0f));
            Assert.AreEqual(0f, Humedad.ProbMoho(Humedad.Umbral));
        }

        [Test]
        public void Pasado_el_umbral_el_moho_crece_con_la_humedad_sin_llegar_a_todos()
        {
            float a = Humedad.ProbMoho(Humedad.Umbral + 0.1f), b = Humedad.ProbMoho(0.95f), c = Humedad.ProbMoho(1f);
            Assert.Greater(a, 0f);
            Assert.Greater(b, a);
            Assert.GreaterOrEqual(c, b);
            Assert.Less(c, 1f, "sin castigar fuerte: siempre se salva una parte");
        }

        [Test]
        public void Un_cogollo_con_moho_vale_la_mitad()
        {
            Assert.AreEqual(0.5f, Humedad.MohoMult);
            var s = Rico();
            Assert.AreEqual(Economy.ValorCogollo(s, 2) * 0.5f, Humedad.Valor(s, 2, false, true), 0.001f);
            Assert.AreEqual(Economy.ValorCogollo(s, 2) * Economy.GoldMult, Humedad.Valor(s, 2, true, false), 0.001f);
            Assert.AreEqual(Economy.ValorCogollo(s, 2), Humedad.Valor(s, 2, false, false), 0.001f);
        }

        [Test]
        public void El_moho_avanza_sobre_la_planta_madura_que_no_cosechaste()
        {
            Assert.AreEqual(0f, Humedad.Contagio(Humedad.Umbral, 1f));
            Assert.Greater(Humedad.Contagio(1f, 1f), 0f);
            Assert.Less(Humedad.Contagio(1f, 1f), Humedad.ProbMoho(1f), "avanza de a poco, no de golpe");
        }

        // ───────── la tienda (el tablero) ─────────

        [Test]
        public void El_ventilador_se_vende_en_el_tablero_y_pide_el_grupo_prendido()
        {
            var s = Rico();
            string k = Humedad.KeyVent(1);
            Assert.IsTrue(Macetas.Es(k));
            Assert.IsFalse(Macetas.CanBuy(s, k, out _, out string porQue));
            StringAssert.Contains("grupo 2", porQue);
            Luz(s, 0, 1); Luz(s, 1, 1);
            Assert.IsTrue(Macetas.CanBuy(s, k, out float costo, out _));
            Assert.Greater(costo, 0f);
            Assert.AreEqual("Ventilador", Macetas.Nombre(s, k));
            Assert.IsTrue(Macetas.TryBuy(s, k));
            Assert.AreEqual("Extractor", Macetas.Nombre(s, k));
            Assert.IsTrue(Macetas.TryBuy(s, k));
            Assert.IsFalse(Macetas.CanBuy(s, k, out _, out string max));
            Assert.AreEqual("Al máximo", max);
            Assert.AreEqual(0, Humedad.Vent(s, 0), "cada grupo el suyo");
        }

        [Test]
        public void El_extractor_cuesta_mas_que_el_ventilador_y_los_grupos_de_atras_mas()
        {
            var s = Rico();
            for (int g = 0; g < Macetas.Grupos; g++) Luz(s, g, 1);
            float antes = 0;
            for (int g = 0; g < Macetas.Grupos; g++)
            {
                Assert.IsTrue(Macetas.CanBuy(s, Humedad.KeyVent(g), out float v, out _));
                Assert.Greater(v, antes);
                antes = v;
                Assert.IsTrue(Macetas.TryBuy(s, Humedad.KeyVent(g)));
                Assert.IsTrue(Macetas.CanBuy(s, Humedad.KeyVent(g), out float e, out _));
                Assert.Greater(e, v);
            }
        }

        [Test]
        public void Sin_plata_no_se_compra()
        {
            var s = Rico();
            Luz(s, 0, 1);
            s.money = 10;
            Assert.IsFalse(Macetas.TryBuy(s, Humedad.KeyVent(0)));
            Assert.AreEqual(0, Humedad.Vent(s, 0));
        }

        [Test]
        public void El_efecto_dice_hasta_donde_baja()
        {
            var s = Rico();
            Luz(s, 0, 1);
            StringAssert.Contains("%", Macetas.Efecto(s, Humedad.KeyVent(0)));
        }

        // ───────── el tanque: los cogollos con moho viajan contados, como los dorados ─────────

        [Test]
        public void El_moho_del_tanque_nunca_pasa_de_lo_que_no_es_dorado()
        {
            var s = new GameState { bag = 10, gold = 3, moho = 9 };
            Humedad.Acotar(s);
            Assert.AreEqual(7, s.moho);
            s.bag = 2; Humedad.Acotar(s);
            Assert.AreEqual(2, s.gold);
            Assert.AreEqual(0, s.moho);
        }

        [Test]
        public void La_partida_guarda_la_humedad_y_la_de_antes_arranca_seca()
        {
            var s = Rico();
            Luz(s, 0, 3);
            Correr(s, 300);
            s.moho = 2; s.bag = 5;
            var t = GameState.FromJson(UnityEngine.JsonUtility.ToJson(s));
            Assert.AreEqual(Humedad.Nivel(s, 0), Humedad.Nivel(t, 0), 1e-4f);
            Assert.AreEqual(2, t.moho);
            var vieja = GameState.FromJson("{\"money\":5,\"bag\":3,\"gold\":1}");
            Assert.AreEqual(0f, Humedad.Nivel(vieja, 0));
            Assert.AreEqual(0, vieja.moho);
        }

        // 25/12: la galería grande pasó de tres grupos a seis. Una partida de la v0.3.1 trae tres medidores.
        [Test]
        public void Una_partida_de_tres_grupos_carga_con_seis_medidores_y_conserva_los_suyos()
        {
            var vieja = GameState.FromJson("{\"money\":5,\"humedad\":[0.25,0.5,0.75],\"lvKeys\":[\"luz0\",\"luz1\",\"vent0\"],\"lvVals\":[2,1,1]}");
            Assert.AreEqual(Macetas.Grupos, vieja.humedad.Length);
            Assert.AreEqual(0.25f, Humedad.Nivel(vieja, 0), 1e-5f);
            Assert.AreEqual(0.75f, Humedad.Nivel(vieja, 2), 1e-5f);
            Assert.AreEqual(0f, Humedad.Nivel(vieja, 5));
            Assert.AreEqual(2, Macetas.Luz(vieja, 0), "las lámparas compradas siguen");
            Assert.AreEqual(1, Humedad.Vent(vieja, 0));
            Assert.AreEqual(0, Macetas.Luz(vieja, 3), "los grupos nuevos arrancan apagados");
            Humedad.Tick(vieja, 1f);
            Assert.AreEqual(Macetas.Grupos, vieja.humedad.Length);
        }

        [Test]
        public void Los_seis_grupos_tienen_su_ventilacion_con_precio()
        {
            var s = Rico();
            float antes = 0;
            for (int g = 0; g < Macetas.Grupos; g++)
            {
                Luz(s, g, 1);
                Assert.IsTrue(Humedad.CanBuy(s, g, out float c, out _), "grupo " + (g + 1));
                Assert.Greater(c, antes);
                antes = c;
                Assert.IsTrue(Humedad.TryBuy(s, g)); Assert.IsTrue(Humedad.TryBuy(s, g));
                Assert.AreEqual(Humedad.VentMax, Humedad.Vent(s, g));
            }
            Assert.AreEqual(Macetas.Grupos - 1, Humedad.GrupoDe("vent" + (Macetas.Grupos - 1)));
            Assert.AreEqual(-1, Humedad.GrupoDe("vent" + Macetas.Grupos));
        }
    }
}
