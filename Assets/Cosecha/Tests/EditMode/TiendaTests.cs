using NUnit.Framework;

namespace Cosecha.Tests
{
    // Lo que muestra cada pestaña. Desde el 26/12 cada una es de un local del pueblo (PuebloTests) y Tab solo gira en el club.
    public sealed class TiendaTests
    {
        static GameState Nueva(float plata = 0) { var s = new GameState(); s.money = plata; return s; }

        // ───────── pestañas ─────────
        [Test]
        public void Tab_avanza_y_da_la_vuelta()
        {
            var s = Nueva(); s.earned = Timba.AbreCon;
            Assert.AreEqual(Pestana.Timba, Tienda.Siguiente(Pestana.Venta, false, s));
            Assert.AreEqual(Pestana.Venta, Tienda.Siguiente(Pestana.Timba, false, s));
        }

        [Test]
        public void Mayus_tab_vuelve()
        {
            var s = Nueva(); s.earned = Timba.AbreCon;
            Assert.AreEqual(Pestana.Venta, Tienda.Siguiente(Pestana.Timba, true, s));
            Assert.AreEqual(Pestana.Razas, Tienda.Siguiente(Pestana.Razas, true, s), "el vivero tiene una sola");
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
        public void Empleados_y_dron_entran_en_la_demo_y_el_cano_espera_a_Frutilla()
        {
            var s = Nueva(); s.Give("tijeras"); s.Give("aspi");
            var k = Tienda.Claves(s, Pestana.Venta);
            CollectionAssert.Contains(k, "emp");
            CollectionAssert.Contains(Tienda.Claves(s, Pestana.Taller), "dron");     // desde el 15/12 tiene modelo (tanda 4)
            CollectionAssert.DoesNotContain(Tienda.Claves(s, Pestana.Riego), Cano.Item);
            CollectionAssert.DoesNotContain(k, "campo");   // desde el 15/12 la chacra la cierra la última cuota
            Assert.AreEqual(Deuda.Key, k[0]);
        }

        [Test]
        public void Razas_lista_las_seis_en_orden()
        {
            var k = Tienda.Claves(Nueva(), Pestana.Razas);
            CollectionAssert.AreEqual(new[] { "fert", Economy.Abono, "rinde" }, k.GetRange(6, k.Count - 6), "y abajo, lo de la tierra");
            for (int i = 0; i < 6; i++) Assert.AreEqual(Economy.KeyCorral(i), k[i]);
        }

        [Test]
        public void Venta_tiene_la_venta_por_mayor()
        {
            CollectionAssert.Contains(Tienda.Claves(Nueva(), Pestana.Venta), Economy.KeyMayor);
        }

        [Test]
        public void El_contador_de_la_pestana_cuenta_lo_que_te_alcanza()
        {
            var s = Nueva(13);                                 // guantes $5 y bolso $12 sí; tijeras $25 no
            Assert.AreEqual(2, Tienda.Alcanzan(s, Pestana.Herramientas));
            Assert.AreEqual(0, Tienda.Alcanzan(s, Pestana.Razas));   // el corral 2 sale más que eso
            s.money = UnityEngine.Mathf.Max(Economy.Desbloqueo[1], Economy.Mayor[1].Costo);
            Assert.AreEqual(2, Tienda.Alcanzan(s, Pestana.Razas));   // el corral 2 y el fertilizante
            Assert.AreEqual(2, Tienda.Alcanzan(s, Pestana.Venta));   // la cuota y la bolsita
        }

        // ───────── razas ─────────
        [Test]
        public void Estado_de_cada_raza()
        {
            var s = Nueva();
            Assert.AreEqual(EstadoRaza.Abierta, Tienda.Raza(s, 0));
            Assert.AreEqual(EstadoRaza.ALaVenta, Tienda.Raza(s, 1));
            Assert.AreEqual(EstadoRaza.Bloqueada, Tienda.Raza(s, 2));
            s.money = Economy.Desbloqueo[1]; Economy.TryBuy(s, Economy.KeyCorral(1));
            Assert.AreEqual(EstadoRaza.Abierta, Tienda.Raza(s, 1));
            Assert.AreEqual(EstadoRaza.ALaVenta, Tienda.Raza(s, 2));
        }

        // ───────── escalera de la venta por mayor ─────────
        [Test]
        public void Escalones_hechos_actual_siguiente_y_bloqueados()
        {
            var s = Nueva(); s.mayor = 1;                       // tiene la bolsita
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
            var s = Nueva(); s.Give("guantes"); s.Give("bolso"); s.Give("tijeras"); s.Give("justo"); s.Give("podar"); s.Give("carret"); s.Give(Economy.Guadana);
            s.SetLv("filo", 4); s.SetLv("zap", 5); s.SetLv("fert", 6); s.mayor = 4;
            // queda: la aspiradora, la manguera y el corral 2, que es lo más barato
            Assert.IsTrue(Tienda.Proximo(s, out string nombre, out float costo));
            Assert.AreEqual("Dame Más Gasolina", nombre); Assert.AreEqual(Economy.Desbloqueo[1], costo);
        }
    }
}
