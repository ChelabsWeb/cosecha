using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // 15/12: la manguera y los aspersores (PROGRESION.md, tanda 1).
    public sealed class RiegoTests
    {
        // 26/12: un corral de 21 m no se riega con uno solo en el medio.
        [Test]
        public void Los_aspersores_cubren_el_corral_y_no_pisan_ninguna_planta()
        {
            for (int c = 0; c < Razas.Count; c++)
                for (int i = 0; i < Riego.AspersoresPorCorral; i++)
                {
                    var a = Riego.LugarAspersor(c, i);
                    Assert.AreEqual(c, Corrales.En(a), "adentro de su corral");
                    for (int j = 0; j < i; j++) Assert.Greater(Vector2.Distance(a, Riego.LugarAspersor(c, j)), Corrales.Ancho / 3);
                }
            for (int k = 0; k < Corrales.Plantas; k++)
            {
                float cerca = float.MaxValue;
                for (int i = 0; i < Riego.AspersoresPorCorral; i++) cerca = Mathf.Min(cerca, Vector2.Distance(Corrales.Planta(2, k), Riego.LugarAspersor(2, i)));
                Assert.Greater(cerca, Corrales.Paso * 0.6f, $"planta {k}: el aspersor va entre plantas");
                Assert.Less(cerca, 7f, $"planta {k}: le llega");
            }
        }

        static GameState ConTijeras(float plata = 100000)
        {
            var s = new GameState(); s.Give("tijeras"); s.money = plata;
            return s;
        }

        [Test]
        public void Mojada_rebrota_al_doble_y_el_aspersor_un_tercio_mas_rapido()
        {
            Assert.AreEqual(1f, Riego.Velocidad(false, false), 1e-5f);
            Assert.AreEqual(2f, Riego.Velocidad(true, false), 1e-5f);
            Assert.AreEqual(4f / 3f, Riego.Velocidad(false, true), 1e-4f);
            Assert.AreEqual(8f / 3f, Riego.Velocidad(true, true), 1e-4f);
        }

        // 23/12, pedido del usuario: «que el efecto de la manguera se quede activo por un rato, como 1 min o más».
        [Test]
        public void Lo_regado_sigue_mojado_pasado_el_minuto_y_despues_se_seca()
        {
            float moja = Riego.Secar(Riego.Mojada, 60f);
            Assert.Greater(moja, 0f, "al minuto todavía rebrota al doble");
            Assert.AreEqual(0f, Riego.Secar(moja, Riego.Mojada), 1e-6f, "no queda mojada para siempre");
            Assert.AreEqual(0f, Riego.Secar(0f, 1f), 1e-6f, "lo seco sigue seco");
        }

        [Test]
        public void La_manguera_dice_en_el_mostrador_cuanto_dura_lo_mojado()
        {
            foreach (var t in Economy.Tools)
                if (t.Key == Riego.Item) { StringAssert.Contains(Riego.DuraTexto, t.Desc); return; }
            Assert.Fail("la manguera no está en las herramientas");
        }

        [Test]
        public void La_duracion_se_dice_en_minutos_cuando_pasa_el_minuto()
        {
            Assert.AreEqual("20 s", Riego.Dura(20f));
            Assert.AreEqual("1 min", Riego.Dura(60f));
            Assert.AreEqual("1 min y medio", Riego.Dura(90f));
            Assert.AreEqual("2 min", Riego.Dura(120f));
            Assert.AreEqual("75 s", Riego.Dura(75f));
        }

        [Test]
        public void El_anillo_muestra_el_rebrote_que_queda_de_verdad()
        {
            Assert.AreEqual(6f, Riego.RebroteVisto(12f, true, false), 1e-4f);
            Assert.AreEqual(9f, Riego.RebroteVisto(12f, false, true), 1e-4f);
            Assert.AreEqual(12f, Riego.RebroteVisto(12f, false, false), 1e-4f);
        }

        [Test]
        public void Cada_aspersor_sale_el_triple_que_el_anterior()
        {
            for (int c = 0; c < Razas.Count; c++) Assert.AreEqual(Riego.CostoAspersorBase * Mathf.Pow(3f, c), Riego.CostoAspersor(c), 0.01f);
            Assert.AreEqual(3f, Riego.CostoAspersorMult);
        }

        [Test]
        public void La_clave_del_aspersor_dice_su_corral()
        {
            for (int c = 0; c < Razas.Count; c++) Assert.AreEqual(c, Riego.CorralDe(Riego.KeyAspersor(c)));
            Assert.AreEqual(-1, Riego.CorralDe("aspersor9"));
            Assert.AreEqual(-1, Riego.CorralDe("aspersorx"));
            Assert.AreEqual(-1, Riego.CorralDe(Riego.Item));
            Assert.AreEqual(-1, Riego.CorralDe(null));
        }

        [Test]
        public void La_manguera_pide_las_tijeras_y_se_cobra()
        {
            var s = new GameState(); s.money = 1000;
            Assert.IsFalse(Economy.CanBuy(s, Riego.Item, out _, out string blocked));
            Assert.IsNotNull(blocked);
            s.Give("tijeras");
            Assert.IsTrue(Economy.CanBuy(s, Riego.Item, out float cost, out blocked));
            Assert.IsNull(blocked); Assert.AreEqual(Riego.Costo, cost);
            Assert.IsTrue(Economy.TryBuy(s, Riego.Item));
            Assert.IsTrue(Riego.Tiene(s)); Assert.AreEqual(1000f - Riego.Costo, s.money, 0.01f);
        }

        [Test]
        public void El_aspersor_pide_la_manguera_y_el_corral_abierto()
        {
            var s = ConTijeras();
            Assert.IsFalse(Economy.CanBuy(s, Riego.KeyAspersor(0), out _, out string blocked));
            Assert.AreEqual("Primero comprá la manguera", blocked);
            s.Give(Riego.Item);
            Assert.IsFalse(Economy.CanBuy(s, Riego.KeyAspersor(1), out _, out blocked));
            Assert.AreEqual("Corral cerrado", blocked);
            Assert.IsTrue(Economy.CanBuy(s, Riego.KeyAspersor(0), out float cost, out blocked));
            Assert.AreEqual(Riego.CostoAspersorBase, cost);
            Assert.IsTrue(Economy.TryBuy(s, Riego.KeyAspersor(0)));
            Assert.IsTrue(Riego.ConAspersor(s, 0));
            Assert.IsFalse(Economy.CanBuy(s, Riego.KeyAspersor(0), out _, out blocked));
            Assert.AreEqual("Instalado", blocked);
        }

        [Test]
        public void El_aspersor_sin_plata_no_se_compra()
        {
            var s = ConTijeras(100); s.Give(Riego.Item);
            Assert.IsFalse(Economy.TryBuy(s, Riego.KeyAspersor(0)));
            Assert.IsFalse(Riego.ConAspersor(s, 0));
            Assert.AreEqual(100f, s.money, 0.01f);
        }

        [Test]
        public void El_cartel_ofrece_el_aspersor_solo_cuando_corresponde()
        {
            var s = ConTijeras();
            Assert.IsNull(Riego.OfertaCartel(s, 0), "sin manguera");
            s.Give(Riego.Item);
            Assert.AreEqual(Riego.KeyAspersor(0), Riego.OfertaCartel(s, 0));
            Assert.IsNull(Riego.OfertaCartel(s, 1), "corral cerrado");
            s.Give(Riego.KeyAspersor(0));
            Assert.IsNull(Riego.OfertaCartel(s, 0), "ya instalado");
            Assert.IsNull(Riego.OfertaCartel(null, 0));
        }

        [Test]
        public void El_chorro_moja_lo_que_tenes_adelante_y_no_lo_de_al_lado()
        {
            Vector3 o = Vector3.zero, f = Vector3.forward;
            Assert.IsTrue(Riego.EnElChorro(o, f, new Vector3(0, 0, 5)));
            Assert.IsFalse(Riego.EnElChorro(o, f, new Vector3(0, 0, 8)), "más lejos que el alcance");
            Assert.IsFalse(Riego.EnElChorro(o, f, new Vector3(5, 0, 0)), "al costado");
            Assert.IsFalse(Riego.EnElChorro(o, f, new Vector3(0, 0, -3)), "atrás");
            Assert.IsTrue(Riego.EnElChorro(o, f, new Vector3(0, 0, -0.4f)), "pegada a la boca la moja igual");
            Vector3 en(float grados, float m) => Quaternion.Euler(0, grados, 0) * Vector3.forward * m;
            Assert.IsTrue(Riego.EnElChorro(o, f, en(10, 3)));
            Assert.IsFalse(Riego.EnElChorro(o, f, en(25, 3)));
            Assert.IsTrue(Riego.EnElChorro(o, f, en(20, 1.2f)), "de cerca el chorro abierto agarra más");
        }

        [Test]
        public void La_canilla_te_llama_solo_si_no_tenes_la_manguera()
        {
            var s = ConTijeras(); var can = new Vector3(Riego.Canilla.x, 0, Riego.Canilla.y);
            Assert.IsTrue(Riego.CercaCanilla(s, can + new Vector3(1.5f, 1.7f, 0), can));
            Assert.IsFalse(Riego.CercaCanilla(s, can + new Vector3(3f, 0, 0), can));
            s.Give(Riego.Item);
            Assert.IsFalse(Riego.CercaCanilla(s, can + new Vector3(1.5f, 0, 0), can));
        }

        [Test]
        public void La_canilla_queda_afuera_de_los_corrales_y_lejos_de_los_carteles()
        {
            Assert.AreEqual(-1, Corrales.En(Riego.Canilla, 0.4f));
            for (int c = 0; c < Razas.Count; c++)
                Assert.Greater(Vector2.Distance(Riego.Canilla, Corrales.Cartel(c)), Riego.AlcanceCanilla + 0.5f);
        }

        [Test]
        public void El_Gordo_te_manda_a_la_canilla()
        {
            // lo barato del mostrador ya comprado (como en AspiRotaTests): la manguera sale menos que la aspiradora
            var s = ConTijeras(140); s.Give("guantes"); s.Give("bolso"); s.Give("justo"); s.Give("podar"); s.Give("carret"); s.Give(Economy.Guadana);
            s.SetLv("filo", 4); s.SetLv("zap", 5); s.SetLv("fert", 6); s.mayor = 4;
            for (int c = 0; c < Razas.Count; c++) s.plantas[c] = Economy.PlantasMax;
            Assert.IsTrue(Tienda.Proximo(s, out string nombre, out float costo, out string clave));
            Assert.AreEqual(Riego.Item, clave); Assert.AreEqual(Riego.Costo, costo); Assert.AreEqual("Manguera", nombre);
            StringAssert.Contains("canilla", Tienda.Donde(clave));
            s.Give(Riego.Item);
            Tienda.Proximo(s, out _, out _, out clave);
            Assert.AreEqual(Riego.KeyAspersor(0), clave);
            StringAssert.Contains("cartel", Tienda.Donde(clave));
        }

        [Test]
        public void Los_aspersores_se_guardan_con_la_partida()
        {
            var s = ConTijeras(); s.Give(Riego.Item); s.Give(Riego.KeyAspersor(0));
            var t = JsonUtility.FromJson<GameState>(JsonUtility.ToJson(s));
            Assert.IsTrue(Riego.Tiene(t)); Assert.IsTrue(Riego.ConAspersor(t, 0)); Assert.IsFalse(Riego.ConAspersor(t, 1));
        }
    }
}
