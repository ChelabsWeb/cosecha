using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // 12/12: la aspiradora rota está en un banco al costado del club y se arregla ahí con E (ROADMAP §8.6).
    public sealed class AspiRotaTests
    {
        static readonly Vector3 Banco = new Vector3(-4.7f, 0, -7.5f);

        [Test]
        public void Arranca_rota()
        {
            Assert.IsTrue(AspiRota.Rota(new GameState()));
            Assert.IsTrue(AspiRota.Rota(null));
            var s = new GameState(); s.Give(AspiRota.Item);
            Assert.IsFalse(AspiRota.Rota(s));
        }

        [Test]
        public void El_arreglo_aparece_solo_al_lado_del_banco()
        {
            var s = new GameState();
            Assert.IsTrue(AspiRota.Cerca(s, Banco + new Vector3(0.4f, 1.6f, 1.6f), Banco));
            Assert.IsFalse(AspiRota.Cerca(s, Banco + new Vector3(0, 0, 2.5f), Banco));
            s.Give(AspiRota.Item);
            Assert.IsFalse(AspiRota.Cerca(s, Banco, Banco));
        }

        [Test]
        public void Con_el_mostrador_al_alcance_gana_el_mas_cercano()
        {
            Assert.IsTrue(AspiRota.GanaAlMostrador(1.0f, 9f, 2.6f));    // el mostrador lejos
            Assert.IsTrue(AspiRota.GanaAlMostrador(1.0f, 2.0f, 2.6f));  // los dos al alcance, el banco más cerca
            Assert.IsFalse(AspiRota.GanaAlMostrador(2.1f, 1.5f, 2.6f)); // el mostrador más cerca
        }

        [Test]
        public void El_banco_va_del_lado_opuesto_a_la_tolva_y_lejos_del_mostrador()
        {
            var a = AspiRota.Lugar(4.4f); var b = AspiRota.Lugar(-4.4f);
            Assert.Less(a.x, 0); Assert.Greater(b.x, 0);
            var mostrador = new Vector2(0, -6.7f);
            Assert.Greater(Vector2.Distance(a, mostrador), 2.6f + AspiRota.Alcance * 0.5f);
            Assert.Greater(Vector2.Distance(a, new Vector2(4.4f, -7.8f)), 6f);   // y de la tolva
        }

        [Test]
        public void Sale_del_mostrador_pero_sigue_costando_300_y_pidiendo_las_tijeras()
        {
            CollectionAssert.DoesNotContain(Economy.HerrOrder, AspiRota.Item);
            var s = new GameState { money = 1e6f }; s.Give("tijeras");
            foreach (Pestana p in System.Enum.GetValues(typeof(Pestana)))
                CollectionAssert.DoesNotContain(Tienda.Claves(s, p), AspiRota.Item);
            var t = new GameState { money = Economy.Tool(AspiRota.Item).Cost + 700 };
            Assert.IsFalse(Economy.CanBuy(t, AspiRota.Item, out float cost, out string blocked));
            Assert.AreEqual(Economy.Tool(AspiRota.Item).Cost, cost); Assert.AreEqual("Primero comprá las tijeras", blocked);
            t.Give("tijeras");
            Assert.IsTrue(Economy.TryBuy(t, AspiRota.Item));
            Assert.AreEqual(ToolKind.Aspiradora, Economy.CurrentTool(t));
            Assert.AreEqual(700, t.money, 1e-3);
        }

        [Test]
        public void El_Gordo_te_la_recomienda_y_te_manda_al_banco()
        {
            var s = new GameState(); s.Give("guantes"); s.Give("bolso"); s.Give("tijeras"); s.Give("justo"); s.Give("podar"); s.Give("carret"); s.Give(Economy.Guadana);
            s.SetLv("filo", 4); s.SetLv("zap", 5); s.SetLv("fert", 6); s.mayor = 4;
            for (int c = 0; c < Razas.Count; c++) s.plantas[c] = Economy.PlantasMax;
            // el riego (manguera y aspersores) también se compra afuera y es más barato: ya lo tiene
            s.Give(Riego.Item); for (int c = 0; c < Razas.Count; c++) s.Give(Riego.KeyAspersor(c));
            Assert.IsTrue(Tienda.Proximo(s, out string nombre, out float costo, out bool afuera));
            Assert.AreEqual(Economy.Tool(AspiRota.Item).Cost, costo); Assert.IsTrue(afuera);
            StringAssert.Contains("banco", HudLogic.GordoFrase(null, 0, 10, 100, nombre, costo, afuera));
            s.Give(AspiRota.Item);
            Tienda.Proximo(s, out _, out _, out string clave);
            Assert.AreNotEqual(AspiRota.Item, clave);
        }

        [Test]
        public void Sin_tijeras_el_Gordo_no_la_recomienda()
        {
            var s = new GameState();
            Tienda.Proximo(s, out string nombre, out _, out string clave);
            Assert.AreNotEqual(AspiRota.Item, clave); Assert.AreNotEqual("Arreglo de la aspiradora", nombre);
        }
    }
}
