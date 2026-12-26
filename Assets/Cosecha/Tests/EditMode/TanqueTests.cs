using System.Collections.Generic;
using NUnit.Framework;

namespace Cosecha.Tests
{
    // Línea cueva (vuelta 2): el tanque no se pasa del tope (antes, desde la vagoneta, quedaba en 370 de 360).
    public sealed class TanqueTests
    {
        [Test]
        public void El_lugar_descuenta_lo_que_viene_volando()
        {
            Assert.AreEqual(60, Tanque.Lugar(360, 300, 0));
            Assert.AreEqual(18, Tanque.Lugar(360, 300, 42), "lo cortado que todavía no llegó ya tiene su lugar tomado");
            Assert.AreEqual(0, Tanque.Lugar(360, 300, 80), "nunca negativo");
            Assert.AreEqual(0, Tanque.Lugar(360, 370, 0), "un tanque que ya venía pasado no tiene lugar");
            Assert.AreEqual(60, Tanque.Lugar(360, 300, -5), "una cuenta rota de lo que vuela no regala lugar");
        }

        [Test]
        public void El_rinde_cuenta_la_lampara_el_justo_y_el_subidon()
        {
            Assert.AreEqual(4, Tanque.Rinde(4, 0, 0, 1));
            Assert.AreEqual(6, Tanque.Rinde(4, 2, 0, 1), "la luz de sol suma dos por planta");
            Assert.AreEqual(7, Tanque.Rinde(4, 2, 1, 1), "y el corte justo, uno más");
            Assert.AreEqual(14, Tanque.Rinde(4, 2, 1, 2), "con el Subidón, el doble de todo");
            Assert.AreEqual(4, Tanque.Rinde(4, 0, 0, 0), "un multiplicador en cero no borra la cosecha");
        }

        [Test]
        public void Se_cortan_las_plantas_justas_para_llenar_el_lugar()
        {
            var seis = new List<int> { 6, 6, 6, 6, 6, 6 };
            Assert.AreEqual(0, Tanque.Plantas(seis, 0));
            Assert.AreEqual(1, Tanque.Plantas(seis, 1));
            Assert.AreEqual(1, Tanque.Plantas(seis, 6));
            Assert.AreEqual(2, Tanque.Plantas(seis, 7), "la segunda entra recortada");
            Assert.AreEqual(6, Tanque.Plantas(seis, 500), "con lugar de sobra, todas");
            Assert.AreEqual(0, Tanque.Plantas(null, 10));
        }

        [Test]
        public void La_ultima_planta_da_solo_lo_que_entra()
        {
            Assert.AreEqual(6, Tanque.Recortar(6, 10));
            Assert.AreEqual(4, Tanque.Recortar(6, 4));
            Assert.AreEqual(0, Tanque.Recortar(6, 0), "sin lugar no se corta");
            Assert.AreEqual(0, Tanque.Recortar(6, -3));
        }

        // El caso del informe: tanque de 360, luz de sol (+2), rinde 4, y lo cortado tarda en llegar porque la
        // vagoneta te aleja. Corte tras corte, sin que entre nada hasta el final, la suma no pasa el tope.
        [Test]
        public void Desde_la_vagoneta_el_tanque_termina_justo_en_el_tope()
        {
            const int tope = 360;
            int adentro = 301, enVuelo = 0;
            for (int corte = 0; corte < 40; corte++)
            {
                var rindes = new List<int>();
                for (int i = 0; i < 9; i++) rindes.Add(Tanque.Rinde(4, 2, 0, 1));
                int n = Tanque.Plantas(rindes, Tanque.Lugar(tope, adentro, enVuelo));
                for (int i = 0; i < n; i++) enVuelo += Tanque.Recortar(Tanque.Rinde(4, 2, 1, 1), Tanque.Lugar(tope, adentro, enVuelo));   // con corte justo
                if (corte % 3 == 2) { adentro += enVuelo; enVuelo = 0; }   // llegan de a tandas
                Assert.LessOrEqual(adentro + enVuelo, tope, "corte " + corte);
            }
            adentro += enVuelo;
            Assert.AreEqual(tope, adentro, "se llena entero, ni uno de más");
        }

        [Test]
        public void El_medio_de_la_planta_queda_en_la_planta_tambien_abajo()
        {
            Assert.AreEqual(1.24f, Tanque.Medio(0f, 2f), 1e-4f, "en el campo, lo de siempre");
            float pie = -59.5f, punta = -58.3f;
            float m = Tanque.Medio(pie, punta);
            Assert.Greater(m, pie); Assert.Less(m, punta);
            Assert.AreEqual(-58.756f, m, 1e-3f, "en la cueva queda entre la maceta y la punta (antes daba 36 m bajo tierra, a 23 de la planta)");
        }
    }
}
