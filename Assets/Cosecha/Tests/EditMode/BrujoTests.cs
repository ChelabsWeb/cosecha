using NUnit.Framework;

namespace Cosecha.Tests
{
    public class BrujoTests
    {
        [Test]
        public void Con_ventaja_te_quedas_con_el_mejor_y_con_desventaja_con_el_peor()
        {
            Assert.AreEqual(15, Brujo.Tuyo(Modo.Ventaja, 4, 15));
            Assert.AreEqual(4, Brujo.Tuyo(Modo.Desventaja, 4, 15));
            Assert.AreEqual(4, Brujo.Tuyo(Modo.Normal, 4, 15));
            Assert.AreEqual(1, Brujo.Dados(Modo.Normal)); Assert.AreEqual(2, Brujo.Dados(Modo.Ventaja)); Assert.AreEqual(2, Brujo.Dados(Modo.Desventaja)); Assert.AreEqual(1, Brujo.Dados(Modo.TodoONada));
        }

        [Test]
        public void Gana_el_mas_alto_y_el_empate_es_de_la_casa()
        {
            Assert.IsTrue(Brujo.Gana(Modo.Normal, 12, 0, 11));
            Assert.IsFalse(Brujo.Gana(Modo.Normal, 11, 0, 11));
            Assert.IsFalse(Brujo.Gana(Modo.Normal, 3, 0, 11));
        }

        [Test]
        public void A_todo_o_nada_solo_gana_el_veinte_natural_aunque_el_Gordo_saque_veinte()
        {
            Assert.IsTrue(Brujo.Gana(Modo.TodoONada, 20, 0, 20));
            Assert.IsFalse(Brujo.Gana(Modo.TodoONada, 19, 0, 2));
        }

        [TestCase(Modo.Normal, 0.475, 2f)]
        [TestCase(Modo.Ventaja, 0.64125, 1.5f)]
        [TestCase(Modo.Desventaja, 0.30875, 3f)]
        [TestCase(Modo.TodoONada, 0.05, 18f)]
        public void Chances_y_pagos_de_cada_modo(Modo m, double chance, float paga)
        {
            Assert.AreEqual(chance, Brujo.Chance(m), 1e-9);
            Assert.AreEqual(paga, Brujo.Paga(m));
            double rtp = Brujo.Chance(m) * Brujo.Paga(m);
            Assert.That(rtp, Is.InRange(0.89, 0.97), $"retorno {rtp:P1}");   // la casa gana un poco, como la timba
        }

        [Test]
        public void Jugar_cobra_paga_y_lleva_la_cuenta()
        {
            var s = new GameState { money = 100, earned = 1000 };
            Assert.IsTrue(Brujo.Puede(s, 50));
            var r = Brujo.Resolver(s, Modo.Normal, 50, 17, 0, 9);
            Assert.IsTrue(r.Gano); Assert.AreEqual(17, r.Tuyo);
            Assert.AreEqual(150, s.money, 1e-3);
            Assert.AreEqual(1, s.brujo); Assert.AreEqual(50, s.brujoNeto, 1e-3);
            r = Brujo.Resolver(s, Modo.Desventaja, 50, 18, 3, 9);
            Assert.IsFalse(r.Gano); Assert.AreEqual(3, r.Tuyo);
            Assert.AreEqual(100, s.money, 1e-3);
            Assert.AreEqual(0, s.brujoNeto, 1e-3);
        }

        [Test]
        public void No_se_juega_sin_plata_ni_antes_de_que_el_Gordo_te_invite()
        {
            Assert.IsFalse(Brujo.Puede(new GameState { money = 10, earned = 1000 }, 50));
            Assert.IsFalse(Brujo.Puede(new GameState { money = 1000, earned = 0 }, 50));
        }

        [Test]
        public void Cada_modo_tiene_nombre_explicacion_y_frases()
        {
            foreach (Modo m in System.Enum.GetValues(typeof(Modo)))
            {
                Assert.IsFalse(string.IsNullOrEmpty(Brujo.Nombre(m)));
                Assert.IsFalse(string.IsNullOrEmpty(Brujo.Explica(m)));
            }
            Assert.IsFalse(string.IsNullOrEmpty(Brujo.Frase(true, 2)));
            Assert.IsFalse(string.IsNullOrEmpty(Brujo.Frase(false, 5)));
        }
    }
}
