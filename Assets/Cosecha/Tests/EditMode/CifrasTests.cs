using NUnit.Framework;

namespace Cosecha.Tests
{
    // La plata corta del HUD (Cifras.cs): entera hasta el millón, en millones después.
    public sealed class CifrasTests
    {
        [TestCase(0f, "$0")]
        [TestCase(12.5f, "$12,5")]
        [TestCase(12480f, "$12.480")]
        [TestCase(999999f, "$999.999")]
        public void Por_debajo_del_millon_va_entera(float v, string esperado) => Assert.AreEqual(esperado, Cifras.Hud(v));

        [Test]
        public void Por_debajo_del_millon_es_la_misma_cifra_del_mostrador()
        {
            foreach (float v in new[] { 0f, 7f, 99.99f, 100f, 4000f, 738000f, 999999f })
                Assert.AreEqual(Economy.Money(v), Cifras.Hud(v));
        }

        [TestCase(1000000f, "$1 M")]
        [TestCase(1250000f, "$1,25 M")]
        [TestCase(5970000f, "$5,97 M")]
        [TestCase(9999999f, "$9,99 M")]
        public void Hasta_diez_millones_lleva_dos_decimales(float v, string esperado) => Assert.AreEqual(esperado, Cifras.Hud(v));

        [TestCase(-5, "0")]
        [TestCase(642, "642")]
        [TestCase(999999, "999.999")]
        [TestCase(1000000, "1 M")]
        [TestCase(1259999, "1,25 M")]
        [TestCase(1000000000, "1.000 M")]
        public void Las_cantidades_siguen_la_misma_regla_sin_el_signo(int n, string esperado) => Assert.AreEqual(esperado, Cifras.Cantidad(n));

        [TestCase(10000000f, "$10 M")]
        [TestCase(695500000f, "$695,5 M")]
        [TestCase(20000000f, "$20 M")]
        [TestCase(999940000f, "$999,9 M")]
        public void Hasta_mil_millones_lleva_un_decimal(float v, string esperado) => Assert.AreEqual(esperado, Cifras.Hud(v));

        [TestCase(1000000000f, "$1.000 M")]
        [TestCase(1899000000f, "$1.899 M")]
        [TestCase(1899400000f, "$1.899 M")]
        [TestCase(250000000000f, "$250.000 M")]
        public void Los_miles_de_millones_van_sin_decimales_y_con_punto(float v, string esperado) => Assert.AreEqual(esperado, Cifras.Hud(v));

        [Test]
        public void Nunca_dice_mas_de_lo_que_hay()
        {
            // 1.898.980.000 son 1.898 millones y pico: no llega a 1.899
            Assert.AreEqual("$1.898 M", Cifras.Hud(1898980000f));
            Assert.AreEqual("$1,99 M", Cifras.Hud(1999000f));
            Assert.AreEqual("$99,9 M", Cifras.Hud(99990000f));
        }

        [Test]
        public void La_plata_negativa_o_rota_no_rompe()
        {
            Assert.AreEqual("$0", Cifras.Hud(-50f));
            Assert.DoesNotThrow(() => Cifras.Hud(float.NaN));
            Assert.DoesNotThrow(() => Cifras.Hud(float.MaxValue));
        }

        [Test]
        public void Los_decimales_bajan_con_el_tamano()
        {
            Assert.AreEqual(2, Cifras.Decimales(1));
            Assert.AreEqual(2, Cifras.Decimales(9.99));
            Assert.AreEqual(1, Cifras.Decimales(10));
            Assert.AreEqual(1, Cifras.Decimales(999.9));
            Assert.AreEqual(0, Cifras.Decimales(1000));
        }

        [Test]
        public void Por_segundo_usa_la_misma_regla()
        {
            Assert.AreEqual(HudLogic.PorSegundo(2.4f), Cifras.PorSegundo(2.4f));
            Assert.AreEqual(HudLogic.PorSegundo(1235f), Cifras.PorSegundo(1235f));
            Assert.AreEqual("$1,25 M/s", Cifras.PorSegundo(1250000f));
        }

        [Test]
        public void Entra_en_el_ancho_de_la_pildora()
        {
            // la cifra más larga que puede salir con un float razonable no pasa de doce letras («$999.999,9 M» no existe)
            foreach (float v in new[] { 999999f, 9999999f, 999940000f, 1899000000f, 99999000000f })
                Assert.LessOrEqual(Cifras.Hud(v).Length, 11, Cifras.Hud(v));
        }
    }
}
