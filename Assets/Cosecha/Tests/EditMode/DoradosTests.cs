using NUnit.Framework;

namespace Cosecha.Tests
{
    // Dorados y multicolores (24/12): el Abono dorado sube la chance y uno de cada diez especiales sale multicolor (×20).
    public sealed class DoradosTests
    {
        [Test]
        public void Sin_abono_la_chance_es_la_de_siempre()
        {
            var s = new GameState();
            Assert.AreEqual(Economy.GoldChance, Economy.ChanceEspecial(s), 1e-6f);
            Assert.AreEqual(Economy.GoldChance, Economy.ChanceEspecial(null), 1e-6f);
            Assert.AreEqual(Economy.GoldChance * Economy.ArcoParte, Economy.ChanceArco(s), 1e-6f);
        }

        [Test]
        public void Cada_nivel_de_abono_sube_la_chance_hasta_el_diez_por_ciento()
        {
            var s = new GameState(); float antes = Economy.ChanceEspecial(s);
            for (int l = 1; l <= Economy.Up(Economy.Abono).Max; l++)
            {
                s.SetLv(Economy.Abono, l);
                Assert.Greater(Economy.ChanceEspecial(s), antes);
                antes = Economy.ChanceEspecial(s);
            }
            Assert.AreEqual(0.10f, antes, 1e-5f);
            Assert.AreEqual(0.01f, Economy.ChanceArco(s), 1e-5f, "con todo el abono, un multicolor cada cien");
        }

        [Test]
        public void El_multicolor_es_el_mas_raro_despues_viene_el_dorado()
        {
            var s = new GameState();
            Assert.AreEqual(2, Economy.Brote(s, 0f));
            Assert.AreEqual(2, Economy.Brote(s, 0.0024f));
            Assert.AreEqual(1, Economy.Brote(s, 0.0026f));
            Assert.AreEqual(1, Economy.Brote(s, 0.0249f));
            Assert.AreEqual(0, Economy.Brote(s, 0.0251f));
            Assert.AreEqual(0, Economy.Brote(s, 0.999f));
            int dorados = 0, arcos = 0, n = 100000;
            for (int i = 0; i < n; i++) { int e = Economy.Brote(s, (i + 0.5f) / n); if (e == 1) dorados++; else if (e == 2) arcos++; }
            Assert.AreEqual(2250, dorados, 2); Assert.AreEqual(250, arcos, 2);
        }

        [Test]
        public void El_multicolor_vale_veinte_veces_y_el_dorado_ocho()
        {
            var s = new GameState();
            float uno = Economy.ValorCogollo(s, 3);
            Assert.AreEqual(20f, Economy.ArcoMult);
            Assert.AreEqual(uno * 20, Humedad.Valor(s, 3, true, false, true), 1e-3f);
            Assert.AreEqual(uno * Economy.GoldMult, Humedad.Valor(s, 3, true, false), 1e-3f);
            Assert.AreEqual(uno, Humedad.Valor(s, 3, false, false), 1e-3f);
            Assert.AreEqual(Peones.ValorPlanta(s, 3, false) * 20, Peones.ValorPlanta(s, 3, true, true), 1e-3f);
        }

        [Test]
        public void Una_planta_brota_normal_dorada_o_multicolor()
        {
            var p = new Plant();
            PlantField.Brotar(p, null, 0.5f); Assert.IsFalse(p.gold); Assert.IsFalse(p.arco);
            PlantField.Brotar(p, null, 0.01f); Assert.IsTrue(p.gold); Assert.IsFalse(p.arco);
            PlantField.Brotar(p, null, 0.001f); Assert.IsTrue(p.gold); Assert.IsTrue(p.arco, "el multicolor también cuenta como dorado");
            PlantField.Brotar(p, null, 0.9f); Assert.IsFalse(p.gold); Assert.IsFalse(p.arco, "al rebrotar normal se le va");
        }

        [Test]
        public void En_el_tanque_no_puede_haber_mas_multicolores_que_dorados()
        {
            var s = new GameState { bag = 10, gold = 2, arco = 5 };
            Humedad.Acotar(s);
            Assert.AreEqual(2, s.arco);
            s.bag = 1; Humedad.Acotar(s);
            Assert.AreEqual(1, s.gold); Assert.AreEqual(1, s.arco);
        }

        [Test]
        public void El_abono_se_vende_en_el_mostrador_con_su_efecto()
        {
            var s = new GameState();
            Assert.Contains(Economy.Abono, Tienda.Claves(s, Pestana.Herramientas));
            StringAssert.Contains("2,5 %", Economy.Effect(s, Economy.Abono));
            StringAssert.Contains("4 %", Economy.Effect(s, Economy.Abono));
            StringAssert.Contains("×20", Economy.Effect(s, Economy.Abono));
        }
    }
}
