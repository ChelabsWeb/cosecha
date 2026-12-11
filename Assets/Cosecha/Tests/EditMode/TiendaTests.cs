using NUnit.Framework;

namespace Cosecha.Tests
{
    // El mostrador en tres pestañas (Herramientas · Razas · Venta), aprobado el 10/12/26.
    public sealed class TiendaTests
    {
        static GameState Nueva(float plata = 0) { var s = new GameState(); s.money = plata; return s; }

        // ───────── pestañas ─────────
        [Test]
        public void Tab_avanza_y_da_la_vuelta()
        {
            Assert.AreEqual(Pestana.Razas, Tienda.Siguiente(Pestana.Herramientas, false));
            Assert.AreEqual(Pestana.Venta, Tienda.Siguiente(Pestana.Razas, false));
            Assert.AreEqual(Pestana.Herramientas, Tienda.Siguiente(Pestana.Venta, false));
        }

        [Test]
        public void Mayus_tab_vuelve()
        {
            Assert.AreEqual(Pestana.Venta, Tienda.Siguiente(Pestana.Herramientas, true));
            Assert.AreEqual(Pestana.Herramientas, Tienda.Siguiente(Pestana.Razas, true));
        }

        [Test]
        public void Herramientas_muestra_solo_las_de_la_herramienta_actual()
        {
            var s = Nueva();
            var k = Tienda.Claves(s, Pestana.Herramientas);
            CollectionAssert.Contains(k, "guantes");
            CollectionAssert.Contains(k, "tijeras");
            CollectionAssert.DoesNotContain(k, "filo");      // es de las tijeras
            CollectionAssert.DoesNotContain(k, "boq");       // es de la aspiradora
        }

        [Test]
        public void Lo_ya_comprado_no_vuelve_a_aparecer()
        {
            var s = Nueva(); s.Give("guantes");
            CollectionAssert.DoesNotContain(Tienda.Claves(s, Pestana.Herramientas), "guantes");
        }

        [Test]
        public void Empleados_y_dron_quedan_fuera_de_la_demo()
        {
            var s = Nueva(); s.Give("tijeras"); s.Give("aspi");
            var k = Tienda.Claves(s, Pestana.Herramientas);
            CollectionAssert.DoesNotContain(k, "emp");
            CollectionAssert.DoesNotContain(k, "dron");
            CollectionAssert.Contains(k, "campo");
        }

        [Test]
        public void Razas_lista_las_seis_en_orden()
        {
            var k = Tienda.Claves(Nueva(), Pestana.Razas);
            Assert.AreEqual(6, k.Count);
            for (int i = 0; i < 6; i++) Assert.AreEqual(Economy.KeyCorral(i), k[i]);
        }

        [Test]
        public void Venta_tiene_la_venta_por_mayor()
        {
            CollectionAssert.AreEqual(new[] { Economy.KeyMayor }, Tienda.Claves(Nueva(), Pestana.Venta));
        }

        [Test]
        public void El_contador_de_la_pestana_cuenta_lo_que_te_alcanza()
        {
            var s = Nueva(13);                                 // guantes $5 y bolso $12 sí; tijeras $25 no
            Assert.AreEqual(2, Tienda.Alcanzan(s, Pestana.Herramientas));
            Assert.AreEqual(0, Tienda.Alcanzan(s, Pestana.Razas));   // el corral 2 sale $100
            s.money = 150;
            Assert.AreEqual(1, Tienda.Alcanzan(s, Pestana.Razas));
            Assert.AreEqual(1, Tienda.Alcanzan(s, Pestana.Venta));   // el puñado sale $150
        }

        // ───────── razas ─────────
        [Test]
        public void Estado_de_cada_raza()
        {
            var s = Nueva();
            Assert.AreEqual(EstadoRaza.Abierta, Tienda.Raza(s, 0));
            Assert.AreEqual(EstadoRaza.ALaVenta, Tienda.Raza(s, 1));
            Assert.AreEqual(EstadoRaza.Bloqueada, Tienda.Raza(s, 2));
            s.money = 100; Economy.TryBuy(s, Economy.KeyCorral(1));
            Assert.AreEqual(EstadoRaza.Abierta, Tienda.Raza(s, 1));
            Assert.AreEqual(EstadoRaza.ALaVenta, Tienda.Raza(s, 2));
        }

        // ───────── escalera de la venta por mayor ─────────
        [Test]
        public void Escalones_hechos_actual_siguiente_y_bloqueados()
        {
            var s = Nueva(); s.mayor = 1;                       // tiene el puñado
            Assert.AreEqual(EstadoEscalon.Hecho, Tienda.Escalon(s, 0));
            Assert.AreEqual(EstadoEscalon.Actual, Tienda.Escalon(s, 1));
            Assert.AreEqual(EstadoEscalon.Siguiente, Tienda.Escalon(s, 2));
            Assert.AreEqual(EstadoEscalon.Bloqueado, Tienda.Escalon(s, 3));
            Assert.AreEqual(EstadoEscalon.Bloqueado, Tienda.Escalon(s, 4));
        }

        // ───────── el Gordo ─────────
        [Test]
        public void Lo_proximo_es_lo_mas_barato_de_todas_las_pestanas()
        {
            var s = Nueva();
            Assert.IsTrue(Tienda.Proximo(s, out string nombre, out float costo));
            Assert.AreEqual("Guantes", nombre); Assert.AreEqual(5f, costo);
        }

        [Test]
        public void Para_una_raza_el_Gordo_dice_su_nombre()
        {
            var s = Nueva(); s.Give("guantes"); s.Give("bolso"); s.Give("tijeras"); s.Give("justo"); s.Give("podar"); s.Give("carret");
            s.SetLv("filo", 4); s.SetLv("zap", 5); s.SetLv("fert", 6); s.mayor = 4;
            // queda: aspiradora $300, corral 2 $100 → el corral
            Assert.IsTrue(Tienda.Proximo(s, out string nombre, out float costo));
            Assert.AreEqual("Dame Más Gasolina", nombre); Assert.AreEqual(100f, costo);
        }
    }
}
