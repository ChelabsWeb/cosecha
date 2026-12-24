using NUnit.Framework;

namespace Cosecha.Tests
{
    // 12/12: lo que se tira según la venta por mayor (aprobado: cogollo 1, bolsita 5, paquete 25, ladrillo 100, fardo 500).
    public sealed class BultoTests
    {
        [Test]
        public void Los_escalones_se_llaman_como_lo_que_se_tira()
        {
            CollectionAssert.AreEqual(new[] { "Cogollo", "Bolsita", "Paquete", "Ladrillo", "Fardo" },
                System.Array.ConvertAll(Economy.Mayor, e => e.Nombre));
            CollectionAssert.AreEqual(new[] { 1, 5, 25, 100, 500 }, System.Array.ConvertAll(Economy.Mayor, e => e.Junta));
        }

        [TestCase(0, 0), TestCase(1, 0), TestCase(4, 0), TestCase(5, 1), TestCase(24, 1), TestCase(25, 2),
         TestCase(99, 2), TestCase(100, 3), TestCase(499, 3), TestCase(500, 4), TestCase(9000, 4)]
        public void El_bulto_depende_de_cuantos_lleva(int n, int bulto) => Assert.AreEqual(bulto, Economy.Bulto(n));

        [Test]
        public void El_mostrador_ofrece_el_siguiente_por_su_nombre()
        {
            var s = new GameState();
            Assert.AreEqual("Venta por Bolsita", Economy.NombreCompra(Economy.KeyMayor, s));
            s.mayor = 3;
            Assert.AreEqual("Venta por Fardo", Economy.NombreCompra(Economy.KeyMayor, s));
        }
    }
}
