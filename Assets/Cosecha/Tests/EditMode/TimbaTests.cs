using NUnit.Framework;

namespace Cosecha.Tests
{
    // Timba con d20 (ROADMAP punto 5).
    public sealed class TimbaTests
    {
        [Test]
        public void Cada_cara_cae_en_su_jugada()
        {
            Assert.AreEqual(Jugada.Pifia, Timba.Leer(1));
            Assert.AreEqual(Jugada.Pierde, Timba.Leer(2));
            Assert.AreEqual(Jugada.Pierde, Timba.Leer(12));
            Assert.AreEqual(Jugada.Empata, Timba.Leer(13));
            Assert.AreEqual(Jugada.Gana, Timba.Leer(14));
            Assert.AreEqual(Jugada.Gana, Timba.Leer(18));
            Assert.AreEqual(Jugada.Grande, Timba.Leer(19));
            Assert.AreEqual(Jugada.Critico, Timba.Leer(20));
        }

        [Test]
        public void La_casa_gana_un_poco()
        {
            float vuelve = 0;
            for (int d = 1; d <= Timba.Caras; d++) vuelve += Timba.Devuelve(d, 1f);
            float media = vuelve / Timba.Caras;
            Assert.Less(media, 1f, "la timba no puede ser una forma de hacer plata");
            Assert.Greater(media, 0.9f, "pero tampoco un robo");
        }

        [Test]
        public void Paga_segun_la_jugada()
        {
            Assert.AreEqual(0f, Timba.Devuelve(1, 50));
            Assert.AreEqual(0f, Timba.Devuelve(7, 50));
            Assert.AreEqual(50f, Timba.Devuelve(13, 50));
            Assert.AreEqual(100f, Timba.Devuelve(15, 50));
            Assert.AreEqual(150f, Timba.Devuelve(19, 50));
            Assert.AreEqual(250f, Timba.Devuelve(20, 50));
        }

        [Test]
        public void Se_abre_con_la_plata_ganada()
        {
            var s = new GameState { earned = Timba.AbreCon - 1 };
            Assert.IsFalse(Timba.Abierta(s));
            s.earned = Timba.AbreCon;
            Assert.IsTrue(Timba.Abierta(s));
        }

        [Test]
        public void Solo_se_apuesta_lo_que_tenes()
        {
            var s = new GameState { earned = 1000, money = 60 };
            Assert.IsTrue(Timba.Puede(s, 50));
            Assert.IsFalse(Timba.Puede(s, 250));
            Assert.IsFalse(Timba.Puede(s, 0));
            s.earned = 0;
            Assert.IsFalse(Timba.Puede(s, 10), "cerrada no se juega");
        }

        [Test]
        public void Las_apuestas_son_las_fijas_que_alcanzan_y_la_mitad()
        {
            var into = new float[4];
            var s = new GameState { money = 60 };
            int n = Timba.Apuestas(s, into);
            Assert.AreEqual(3, n);
            Assert.AreEqual(new[] { 10f, 50f, 30f }, new[] { into[0], into[1], into[2] });

            s.money = 15;
            Assert.AreEqual(1, Timba.Apuestas(s, into));     // la mitad ($7) no llega a $20

            s.money = 100;                                    // la mitad ($50) ya está entre las fijas
            Assert.AreEqual(2, Timba.Apuestas(s, into));
        }

        [Test]
        public void Cada_jugada_tiene_titulo_y_frase()
        {
            foreach (Jugada j in System.Enum.GetValues(typeof(Jugada)))
            {
                Assert.IsFalse(string.IsNullOrEmpty(Timba.Titulo(j)));
                Assert.IsFalse(string.IsNullOrEmpty(Timba.Frase(j, 0)));
                Assert.AreNotEqual(Timba.Frase(j, 0), Timba.Frase(j, 1), j.ToString());
            }
        }

        [Test]
        public void La_pestana_aparece_solo_con_la_timba_abierta()
        {
            var s = new GameState();
            Assert.AreEqual(Pestana.Herramientas, Tienda.Siguiente(Pestana.Venta, false, s));
            Assert.AreEqual(Pestana.Venta, Tienda.Siguiente(Pestana.Herramientas, true, s));
            s.earned = Timba.AbreCon;
            Assert.AreEqual(Pestana.Timba, Tienda.Siguiente(Pestana.Venta, false, s));
            Assert.AreEqual(Pestana.Herramientas, Tienda.Siguiente(Pestana.Timba, false, s));
            Assert.AreEqual(Pestana.Timba, Tienda.Siguiente(Pestana.Herramientas, true, s));
            Assert.AreEqual(0, Tienda.Alcanzan(s, Pestana.Timba));
        }
    }
}
