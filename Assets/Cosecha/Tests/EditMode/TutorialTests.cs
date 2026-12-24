using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // 23/12, pedido del usuario: «Tutorial que se pueda skipear».
    public sealed class TutorialTests
    {
        [Test]
        public void Una_partida_nueva_arranca_en_el_primer_paso()
        {
            var s = new GameState();
            Assert.IsTrue(Tutorial.Visible(s));
            Assert.AreEqual(0, Tutorial.Paso(s));
            Assert.AreEqual($"Paso 1 de {Tutorial.Total}", Tutorial.Cuenta(s));
        }

        [Test]
        public void Cada_paso_se_cumple_jugando_y_el_ultimo_lo_cierra()
        {
            var s = new GameState();
            s.bag = 1; Assert.AreEqual(1, Tutorial.Paso(s), "arrancó un cogollo");
            s.bag = 0; s.sold = 1; s.money = 2; Assert.AreEqual(2, Tutorial.Paso(s), "lo tiró a la tolva");
            s.Give("guantes"); Assert.AreEqual(3, Tutorial.Paso(s), "compró en el mostrador");
            s.Give("tijeras"); Assert.AreEqual(4, Tutorial.Paso(s), "compró las tijeras");
            s.cuotas = 1; Assert.AreEqual(5, Tutorial.Paso(s), "pagó la primera cuota");
            Assert.IsTrue(Tutorial.Visible(s), "falta la aspiradora");
            s.Give("aspi");
            Assert.IsTrue(Tutorial.Completo(s));
            Assert.IsFalse(Tutorial.Visible(s), "con todo hecho la tarjeta se va");
        }

        [Test]
        public void Vender_todo_no_te_devuelve_al_primer_paso()
        {
            var s = new GameState { sold = 10, earned = 3, bag = 0 };
            Assert.AreEqual(2, Tutorial.Paso(s));
        }

        [Test]
        public void Comprar_las_tijeras_de_entrada_cumple_tambien_el_paso_de_comprar_algo()
        {
            var s = new GameState { sold = 30, earned = 30 };
            s.Give("tijeras");
            Assert.AreEqual(4, Tutorial.Paso(s));
        }

        [Test]
        public void Una_partida_de_antes_ya_avanzada_no_ve_el_tutorial()
        {
            var s = GameState.FromJson("{\"money\":5000,\"sold\":900,\"earned\":9000,\"cuotas\":3,\"tools\":[\"guantes\",\"tijeras\",\"aspi\"]}");
            Assert.IsTrue(Tutorial.Completo(s));
            Assert.IsFalse(Tutorial.Visible(s));
            Assert.AreEqual("", Tutorial.Titulo(s));
        }

        [Test]
        public void Saltearlo_lo_apaga_y_queda_guardado_en_la_partida()
        {
            var s = new GameState { bag = 3 };
            Assert.IsTrue(Tutorial.Saltear(s));
            Assert.IsFalse(Tutorial.Visible(s));
            Assert.IsFalse(Tutorial.Saltear(s), "la segunda vez no hay nada que saltear");
            var vuelta = GameState.FromJson(JsonUtility.ToJson(s));
            Assert.IsFalse(Tutorial.Visible(vuelta), "al volver a abrir el juego sigue apagado");
        }

        [Test]
        public void Desde_opciones_vuelve_en_el_paso_que_toca()
        {
            var s = new GameState { sold = 5, earned = 2 };
            Tutorial.Saltear(s);
            s.Give("guantes");
            Assert.IsTrue(Tutorial.Volver(s));
            Assert.IsTrue(Tutorial.Visible(s));
            Assert.AreEqual(3, Tutorial.Paso(s), "lo que hizo con el tutorial apagado también cuenta");
        }

        [Test]
        public void Con_todo_hecho_no_hay_nada_que_volver_a_mostrar()
        {
            var s = new GameState { sold = 5, earned = 2, cuotas = 1 };
            s.Give("tijeras"); s.Give("aspi");
            Assert.IsFalse(Tutorial.Volver(s));
            Assert.IsFalse(Tutorial.Visible(s));
        }

        [Test]
        public void Los_pasos_de_juntar_plata_dicen_cuanto_falta()
        {
            var s = new GameState { bag = 2 };
            Assert.AreEqual(0f, Tutorial.Falta(s), "tirar a la tolva no cuesta nada");
            Assert.AreEqual("", Tutorial.FaltaTexto(s));
            s.sold = 4; s.earned = 12; s.money = 12; s.Give("guantes");
            float tijeras = Economy.Tool("tijeras").Cost;
            Assert.AreEqual(tijeras - 12, Tutorial.Falta(s), 1e-4f);
            Assert.AreEqual($"Te faltan {Economy.Money(tijeras - 12)}", Tutorial.FaltaTexto(s));
            s.money = tijeras + 5;
            Assert.AreEqual(0f, Tutorial.Falta(s), "cuando alcanza, el aviso se va");
            s.Give("tijeras"); s.money = 40;
            Assert.AreEqual(Deuda.Proxima(s) - 40, Tutorial.Falta(s), 1e-4f, "la cuota, con sus multas");
        }

        [Test]
        public void Cada_paso_trae_titulo_tecla_y_una_linea_que_entran_en_la_tarjeta()
        {
            var s = new GameState();
            var vistos = new System.Collections.Generic.HashSet<string>();
            System.Action[] avanzar = { () => s.bag = 1, () => { s.sold = 1; s.earned = 1; }, () => s.Give("guantes"), () => s.Give("tijeras"), () => s.cuotas = 1, () => s.Give("aspi") };
            for (int i = 0; i < Tutorial.Total; i++)
            {
                Assert.AreEqual(i, Tutorial.Paso(s));
                Assert.IsTrue(vistos.Add(Tutorial.Titulo(s)), $"el paso {i + 1} repite título");
                Assert.LessOrEqual(Tutorial.Titulo(s).Length, 24, Tutorial.Titulo(s));
                Assert.LessOrEqual(Tutorial.Texto(s).Length, 52, Tutorial.Texto(s));
                Assert.IsNotEmpty(Tutorial.Tecla(s));
                avanzar[i]();
            }
            Assert.IsTrue(Tutorial.Completo(s));
        }
    }
}
