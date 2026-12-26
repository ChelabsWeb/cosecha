using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // 12/12: la tolva rota del fondo (ROADMAP §8.5). Se arregla con E y desde ahí cada uno descarga en la más cercana.
    public sealed class TolvasTests
    {
        static readonly Vector3 Club = new Vector3(4.4f, 1.4f, -7.8f);
        static Vector3 Fondo => new Vector3(Tolvas.Fondo.x, 1.4f, Tolvas.Fondo.y);

        [Test]
        public void Arranca_rota()
        {
            var s = new GameState();
            Assert.IsFalse(Tolvas.Arreglada(s));
            Assert.IsFalse(Tolvas.Arreglada(null));
        }

        [Test]
        public void Rota_todo_va_a_la_del_club_aunque_quede_lejos()
        {
            var s = new GameState();
            Assert.AreEqual(0, Tolvas.Cercana(s, new Vector3(0, 0, 23f), Club, Fondo));
        }

        [Test]
        public void Arreglada_cada_uno_va_a_la_que_tiene_mas_cerca()
        {
            var s = new GameState(); s.Give(Tolvas.Item);
            Vector3 En(int c) => new Vector3(Corrales.CentroDe(c).x, 0, Corrales.CentroDe(c).y);
            Assert.AreEqual(1, Tolvas.Cercana(s, En(4), Club, Fondo));   // corral del fondo
            Assert.AreEqual(1, Tolvas.Cercana(s, En(3), Club, Fondo));   // corral del medio: 22 m contra 27
            Assert.AreEqual(0, Tolvas.Cercana(s, En(0), Club, Fondo));   // corral 1
            Assert.AreEqual(0, Tolvas.Cercana(s, new Vector3(0, 0, -6f), Club, Fondo));       // frente al club
        }

        [Test]
        public void Lo_que_cuenta_es_la_distancia_en_el_piso()
        {
            var s = new GameState(); s.Give(Tolvas.Item);
            Assert.AreEqual(1, Tolvas.Cercana(s, new Vector3(0, 40f, 20f), Club, Fondo));   // saltando, sigue siendo la del fondo
        }

        [Test]
        public void El_arreglo_aparece_solo_al_lado_de_la_rota()
        {
            var s = new GameState();
            Assert.IsTrue(Tolvas.FrenteARota(s, Fondo + new Vector3(0, -1.4f, -2f), Fondo));
            Assert.IsFalse(Tolvas.FrenteARota(s, Fondo + new Vector3(0, 0, -3f), Fondo));
            s.Give(Tolvas.Item);
            Assert.IsFalse(Tolvas.FrenteARota(s, Fondo, Fondo));
        }

        [Test]
        public void Arreglarla_se_cobra_y_se_paga_una_vez()
        {
            var s = new GameState { money = Tolvas.Costo - 1 };
            Assert.IsFalse(Economy.CanBuy(s, Tolvas.Item, out float cost, out _));
            Assert.AreEqual(Tolvas.Costo, cost);
            s.money = Tolvas.Costo + 500;
            Assert.IsTrue(Economy.TryBuy(s, Tolvas.Item));
            Assert.IsTrue(Tolvas.Arreglada(s));
            Assert.AreEqual(500, s.money, 1e-3);
            Assert.IsFalse(Economy.CanBuy(s, Tolvas.Item, out _, out string blocked));
            Assert.AreEqual("Comprado", blocked);
        }

        [Test]
        public void No_aparece_en_el_mostrador()
        {
            var s = new GameState { money = 1e9f };
            CollectionAssert.DoesNotContain(Economy.HerrOrder, Tolvas.Item);
            CollectionAssert.DoesNotContain(Economy.ChacOrder, Tolvas.Item);
            foreach (Pestana p in System.Enum.GetValues(typeof(Pestana)))
                CollectionAssert.DoesNotContain(Tienda.Claves(s, p), Tolvas.Item);
        }

        [Test]
        public void Queda_al_final_del_camino_y_adentro_de_la_zona_de_juego()
        {
            Assert.AreEqual(-1, Corrales.En(Tolvas.Fondo, 0.6f));
            Assert.Greater(Tolvas.Fondo.y, Corrales.Todo.yMax + 1.2f);
            Assert.Less(Vector2.Distance(Tolvas.Fondo, GroundShape.PlayC), GroundShape.PlayR - 3f);
        }

        [Test]
        public void Una_partida_guardada_la_recuerda_arreglada()
        {
            var s = new GameState(); s.Give(Tolvas.Item);
            var r = GameState.FromJson(JsonUtility.ToJson(s));
            Assert.IsTrue(Tolvas.Arreglada(r));
        }
    }
}
