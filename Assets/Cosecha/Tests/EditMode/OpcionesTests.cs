using NUnit.Framework;

namespace Cosecha.Tests
{
    // Opciones del jugador: apagar el porro y la timba.
    public sealed class OpcionesTests
    {
        [SetUp, TearDown] public void Limpiar() => Opciones.Actual = new Opciones();

        static GameState ConTodo() => new GameState { earned = Timba.AbreCon, money = 1000, papel = 1, bag = 5, time = Fumar.PapelEn + 1 };

        [Test]
        public void Arranca_con_todo_prendido()
        {
            var o = new Opciones();
            Assert.IsTrue(o.fumar); Assert.IsTrue(o.timba);
        }

        [Test]
        public void Se_guarda_y_se_lee()
        {
            var o = Opciones.FromJson(new Opciones { fumar = false, timba = true }.ToJson());
            Assert.IsFalse(o.fumar); Assert.IsTrue(o.timba);
        }

        [Test]
        public void Lo_que_falta_o_esta_roto_queda_prendido()
        {
            Assert.IsTrue(Opciones.FromJson("{}").fumar);
            Assert.IsTrue(Opciones.FromJson("{\"fumar\":false}").timba);
            var rota = Opciones.FromJson("esto no es json");
            Assert.IsTrue(rota.fumar); Assert.IsTrue(rota.timba);
            Assert.IsTrue(Opciones.FromJson(null).fumar);
        }

        [Test]
        public void Sin_fumar_no_te_armas_uno_ni_te_dan_papel()
        {
            var s = ConTodo(); s.papel = 0;
            Assert.IsTrue(Fumar.TocaPapel(s, cerca: true));
            Opciones.Actual.fumar = false;
            Assert.IsFalse(Fumar.TocaPapel(s, cerca: true));
            s.papel = 1;
            Assert.IsFalse(Fumar.Puede(s, out _));
            Opciones.Actual.fumar = true;
            Assert.IsTrue(Fumar.Puede(s, out _));
        }

        [Test]
        public void Sin_timba_no_se_abre_ni_se_apuesta()
        {
            var s = ConTodo();
            Assert.IsTrue(Timba.Abierta(s)); Assert.IsTrue(Timba.Puede(s, 10));
            Opciones.Actual.timba = false;
            Assert.IsFalse(Timba.Abierta(s)); Assert.IsFalse(Timba.Puede(s, 10));
        }

        [Test]
        public void Sin_timba_la_pestana_no_aparece_y_Tab_la_saltea()
        {
            var s = ConTodo();
            Assert.IsTrue(Tienda.Visible(s, Pestana.Timba));
            Assert.AreEqual(Pestana.Timba, Tienda.Siguiente(Pestana.Venta, false, s));
            Opciones.Actual.timba = false;
            Assert.IsFalse(Tienda.Visible(s, Pestana.Timba));
            Assert.AreEqual(Pestana.Herramientas, Tienda.Siguiente(Pestana.Venta, false, s));
            Assert.AreEqual(Pestana.Venta, Tienda.Siguiente(Pestana.Herramientas, true, s));
        }

        [Test]
        public void Apagar_una_no_toca_la_otra()
        {
            var s = ConTodo();
            Opciones.Actual.fumar = false;
            Assert.IsTrue(Timba.Abierta(s));
            Opciones.Actual.fumar = true; Opciones.Actual.timba = false;
            Assert.IsTrue(Fumar.Puede(s, out _));
        }

        [Test]
        public void Las_opciones_no_viajan_con_la_partida()
        {
            Opciones.Actual.fumar = false;
            var json = UnityEngine.JsonUtility.ToJson(new GameState());
            StringAssert.DoesNotContain("fumar", json);
            StringAssert.DoesNotContain("\"timba\":false", json);
        }
    }
}
