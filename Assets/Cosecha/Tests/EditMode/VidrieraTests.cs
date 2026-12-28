using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // Los estantes de cada local (Vidriera.cs), lo que queda elegido, la libreta del fiado y el encuadre (CamaraLocal.cs).
    public sealed class VidrieraTests
    {
        static GameState Nueva(float plata = 0, params string[] tiene) { var s = new GameState(); s.money = plata; foreach (var k in tiene) s.Give(k); return s; }
        static Producto P(GameState s, Pestana p, string id) => Vidriera.Buscar(Vidriera.De(s, p), id);
        static readonly Pestana[] ConEstantes = { Pestana.Venta, Pestana.Herramientas, Pestana.Razas, Pestana.Riego, Pestana.Taller };

        // Tres momentos de la partida: a mano, con tijeras y con la aspiradora, los corrales abiertos y todo a la vista.
        static IEnumerable<GameState> Momentos()
        {
            yield return Nueva();
            yield return Nueva(500, "guantes", "bolso", "tijeras");
            var s = Nueva(1e9f, "guantes", "bolso", "tijeras", "aspi", Riego.Item, Cotorras.Gomera);
            for (int c = 0; c < Razas.Count; c++) s.plantas[c] = Economy.PlantasNuevo;
            yield return s;
        }

        [Test]
        public void Todo_lo_que_se_vende_esta_en_un_estante()
        {
            foreach (var s in Momentos())
                foreach (var p in ConEstantes)
                {
                    var claves = new HashSet<string>();
                    foreach (var e in Vidriera.De(s, p)) foreach (var x in e.Productos) if (x.Clave != null) claves.Add(x.Clave);
                    foreach (var k in Tienda.Claves(s, p))
                        if (!k.StartsWith("corral")) CollectionAssert.Contains(claves, k, p.ToString());   // una raza abierta vende surcos, no el corral
                }
        }

        [Test]
        public void Ningun_producto_se_repite()
        {
            foreach (var s in Momentos())
                foreach (var p in ConEstantes)
                {
                    var ids = new List<string>();
                    foreach (var e in Vidriera.De(s, p)) foreach (var x in e.Productos) ids.Add(x.Id);
                    CollectionAssert.AllItemsAreUnique(ids, p.ToString());
                }
        }

        [Test]
        public void Cada_producto_tiene_dibujo_nombre_y_para_que_sirve()
        {
            string ui = Path.Combine(Application.dataPath, "Cosecha", "UI"), uss = File.ReadAllText(Path.Combine(ui, "Hud.uss"));
            foreach (var s in Momentos())
                foreach (var p in ConEstantes)
                    foreach (var e in Vidriera.De(s, p))
                        foreach (var x in e.Productos)
                        {
                            Assert.IsNotEmpty(x.Nombre, x.Id); Assert.IsNotEmpty(x.Desc, x.Id);
                            if (x.Icono == null) { Assert.IsTrue(x.Raza >= 0 || x.Cara >= 0, x.Id + " no tiene dibujo ni foto"); continue; }
                            FileAssert.Exists(Path.Combine(ui, "Local", "Ic_" + x.Icono + ".png"));
                            StringAssert.Contains($".ic--{x.Icono} ", uss);
                        }
        }

        [Test]
        public void El_estado_sigue_a_la_plata()
        {
            Assert.AreEqual(EstadoProd.Falta, P(Nueva(4), Pestana.Herramientas, "guantes").Estado);
            Assert.AreEqual(EstadoProd.Alcanza, P(Nueva(5), Pestana.Herramientas, "guantes").Estado);
            Assert.AreEqual("$5", P(Nueva(5), Pestana.Herramientas, "guantes").Etiqueta);
        }

        [Test]
        public void Lo_trabado_dice_por_que()
        {
            var g = P(Nueva(1e6f, "tijeras"), Pestana.Herramientas, Economy.Guadana);
            Assert.AreEqual(EstadoProd.Trabado, g.Estado);
            Assert.AreEqual("Necesita la Tijera de podar", g.Motivo);
            Assert.IsFalse(g.SeCompra);
        }

        [Test]
        public void Una_mejora_al_tope_queda_a_la_vista_y_completa()
        {
            var s = Nueva(1e6f, "tijeras"); s.SetLv("filo", 4);
            var f = P(s, Pestana.Herramientas, "filo");
            Assert.AreEqual(EstadoProd.Completo, f.Estado); Assert.AreEqual("Completo", f.Etiqueta);
            Assert.AreEqual(4, f.Nivel); Assert.AreEqual(4, f.Tope); Assert.IsFalse(f.SeCompra);
        }

        [Test]
        public void La_venta_por_mayor_se_compra_de_a_un_escalon()
        {
            var s = Nueva(1e9f); s.mayor = 1;
            Assert.AreEqual("Lo tenés", P(s, Pestana.Venta, "mayor1").Etiqueta);
            Assert.AreEqual(Economy.KeyMayor, P(s, Pestana.Venta, "mayor2").Clave);
            var ladrillo = P(s, Pestana.Venta, "mayor3");
            Assert.IsNull(ladrillo.Clave); Assert.AreEqual(EstadoProd.Trabado, ladrillo.Estado);
            Assert.AreEqual("Primero comprá el paquete", ladrillo.Motivo);
            s.mayor = 0;
            Assert.AreEqual("Primero comprá la bolsita", P(s, Pestana.Venta, "mayor2").Motivo);
        }

        [Test]
        public void La_raza_conserva_su_lugar_al_abrirse_y_al_llenarse()
        {
            var s = Nueva(1e9f); s.plantas[1] = 0;
            Assert.AreEqual(Economy.KeyCorral(1), P(s, Pestana.Razas, "raza1").Clave);
            Assert.AreEqual(EstadoProd.Trabado, P(s, Pestana.Razas, "raza2").Estado);
            s.plantas[1] = Economy.PlantasNuevo;
            Assert.AreEqual(Economy.KeyPlanta(1), P(s, Pestana.Razas, "raza1").Clave);
            s.plantas[1] = Economy.PlantasMax;
            var lleno = P(s, Pestana.Razas, "raza1");
            Assert.IsNull(lleno.Clave); Assert.AreEqual("Completo", lleno.Etiqueta);
        }

        [Test]
        public void El_empleado_muestra_la_cara_del_proximo()
        {
            var s = Nueva(0, "tijeras", "aspi");
            Assert.AreEqual(0, P(s, Pestana.Venta, "emp").Cara);
            s.SetLv("emp", 3); Assert.AreEqual(3, P(s, Pestana.Venta, "emp").Cara);
            s.SetLv("emp", 7); Assert.AreEqual(6, P(s, Pestana.Venta, "emp").Cara, "con todos contratados, el último");
            Assert.AreEqual("Cuadrilla completa", P(s, Pestana.Venta, "emp").Nombre);
            s.SetLv("emp", 1); var leo = P(s, Pestana.Venta, "emp");
            Assert.AreEqual(Peones.De(1).Nombre, leo.Nombre); Assert.AreEqual("Contratar", leo.Verbo);
        }

        [Test]
        public void En_un_mismo_local_no_hay_dos_cosas_con_el_mismo_nombre_en_un_estante()
        {
            foreach (var s in Momentos())
                foreach (var p in ConEstantes)
                    foreach (var e in Vidriera.De(s, p))
                        CollectionAssert.AllItemsAreUnique(e.Productos.ConvertAll(x => x.Nombre), p + " · " + e.Titulo);
        }

        [Test]
        public void La_etiqueta_de_una_raza_dice_que_se_paga()
        {
            var s = Nueva(1e9f); s.plantas[1] = 0;
            Assert.AreEqual("Abrir · $100", P(s, Pestana.Razas, "raza1").Etiqueta); Assert.AreEqual("Abrir", P(s, Pestana.Razas, "raza1").Verbo);
            s.plantas[1] = Economy.PlantasNuevo;
            StringAssert.StartsWith("2 surcos · $", P(s, Pestana.Razas, "raza1").Etiqueta); Assert.AreEqual("Comprar", P(s, Pestana.Razas, "raza1").Verbo);
        }

        [Test]
        public void Al_abrir_queda_elegido_lo_mas_barato_y_nunca_la_cuota()
        {
            Assert.AreEqual("guantes", Vidriera.Elegida(Vidriera.De(Nueva(1000), Pestana.Herramientas)));
            Assert.AreEqual("guantes", Vidriera.Elegida(Vidriera.De(Nueva(0), Pestana.Herramientas)));
            Assert.AreEqual("mayor1", Vidriera.Elegida(Vidriera.De(Nueva(1e6f), Pestana.Venta)), "la cuota sale menos, pero no es una compra");
            Assert.IsNull(Vidriera.Elegida(new List<Estante>()));
            Assert.IsNull(Vidriera.Buscar(Vidriera.De(Nueva(), Pestana.Venta), null));
        }

        [Test]
        public void La_timba_no_tiene_estantes() { Assert.AreEqual(0, Vidriera.De(Nueva(), Pestana.Timba).Count); Assert.AreEqual(0, Vidriera.De(null, Pestana.Venta).Count); }

        [TestCase(1, 2, 1)] [TestCase(3, 3, 1)] [TestCase(4, 4, 1)] [TestCase(5, 5, 1)] [TestCase(6, 3, 2)] [TestCase(7, 4, 2)] [TestCase(11, 4, 3)]
        public void Columnas_y_filas(int n, int columnas, int filas) { Assert.AreEqual(columnas, Vidriera.Columnas(n)); Assert.AreEqual(filas, Vidriera.Filas(n)); }

        [Test]
        public void Solos_en_el_mueble_se_ven_mas_grandes() { Assert.AreEqual(2, Vidriera.Columnas(4, true)); Assert.AreEqual(2, Vidriera.Filas(4, true)); Assert.AreEqual(3, Vidriera.Columnas(5, true)); Assert.AreEqual(0, Vidriera.Filas(0)); }

        [Test]
        public void La_foto_se_achica_para_que_entre_todo_y_tiene_piso()
        {
            foreach (var s in Momentos())
                foreach (var p in ConEstantes)
                {
                    var e = Vidriera.De(s, p); float f = Vidriera.Foto(e, 640f);
                    Assert.That(f, Is.InRange(Vidriera.FotoMin, Vidriera.FotoMax));
                    Assert.AreEqual(Vidriera.FotoMin, Vidriera.Foto(e, 0f));
                }
            Assert.AreEqual(Vidriera.FotoMax, Vidriera.Foto(new List<Estante>(), 640f));
            Assert.AreEqual(100f, Vidriera.FotoMedida(3, 600f, 300f)); Assert.AreEqual(Vidriera.FotoMin, Vidriera.FotoMedida(3, 300f, 300f)); Assert.AreEqual(Vidriera.FotoMax, Vidriera.FotoMedida(0, 600f, 0f));
        }

        [Test]
        public void El_mueble_siempre_deja_ver_quien_atiende()
        {
            Assert.AreEqual(Vidriera.AnchoMueble, Vidriera.Ancho(1920f));
            foreach (float w in new[] { 1240f, 1477f, 1670f, 1920f, 2560f })
            {
                Assert.GreaterOrEqual(Vidriera.Libre(w), 0.3f, w.ToString());
                Assert.AreEqual(w, Vidriera.Ancho(w) + Vidriera.Libre(w) * w, 0.1f);
            }
            Assert.Greater(Vidriera.Libre(0), 0f, "antes del primer dibujo");
        }

        // ───────── la libreta ─────────
        [Test]
        public void La_libreta_cuenta_lo_que_queda()
        {
            var s = Nueva();
            Assert.AreEqual("Quedan $4.000.000 en 8 cuotas", Vidriera.LibretaResta(s));
            StringAssert.StartsWith("La cuota 1 es de $200. Vence en ", Vidriera.LibretaCuota(s));
            s.cuotas = 7; StringAssert.EndsWith("en 1 cuota", Vidriera.LibretaResta(s));
            s.cuotas = 8; Assert.AreEqual("Saldada", Vidriera.LibretaResta(s)); Assert.AreEqual("No le debés nada al Gordo.", Vidriera.LibretaCuota(s));
        }

        [Test]
        public void La_libreta_avisa_las_multas_y_el_vencimiento()
        {
            var s = Nueva(); s.multa = 30; StringAssert.Contains("La cuota 1 es de $230, con $30 de multas", Vidriera.LibretaCuota(s));
            s.cuotaT = Deuda.Plazo[0] + 1; StringAssert.Contains("Está vencida. El Gordo le suma", Vidriera.LibretaCuota(s));
            s.recargos = Deuda.MaxRecargos; StringAssert.EndsWith("Está vencida.", Vidriera.LibretaCuota(s));
        }

        [Test]
        public void Las_cuotas_de_la_libreta()
        {
            var s = Nueva(); s.cuotas = 2;
            Assert.AreEqual(EstadoEscalon.Hecho, Vidriera.Cuota(s, 1)); Assert.AreEqual(EstadoEscalon.Actual, Vidriera.Cuota(s, 2)); Assert.AreEqual(EstadoEscalon.Bloqueado, Vidriera.Cuota(s, 3));
        }

        // ───────── el encuadre ─────────
        [TestCase(0.44f, 1.778f)] [TestCase(0.32f, 1.778f)] [TestCase(0.4f, 1.6f)]
        public void El_foco_cae_en_el_medio_de_lo_que_queda_libre(float libre, float aspecto)
        {
            foreach (var l in new[] { Local.Club, Local.Ferreteria, Local.Vivero, Local.Riego, Local.Taller })
            {
                Vector3 ojo = CamaraLocal.Mundo(l, CamaraLocal.Ojo(l), 0), foco = CamaraLocal.Mundo(l, CamaraLocal.Foco(l), 0);
                var v = Quaternion.Inverse(CamaraLocal.Mira(ojo, foco, libre, aspecto)) * (foco - ojo);
                float x = 0.5f + 0.5f * v.x / v.z / (Mathf.Tan(CamaraLocal.Fov * 0.5f * Mathf.Deg2Rad) * aspecto);
                Assert.AreEqual(libre * 0.5f, x, 0.012f, l.ToString());
            }
        }

        [Test]
        public void Sin_mueble_la_camara_mira_derecho() => Assert.AreEqual(0f, CamaraLocal.Giro(0.5f, 1.778f), 1e-4f);

        [Test]
        public void La_camara_queda_del_lado_de_afuera_del_mostrador()
        {
            foreach (Local l in System.Enum.GetValues(typeof(Local)))
                if (l != Local.Ninguno) Assert.Greater(CamaraLocal.Ojo(l).z, Pueblo.MostradorHasta, l.ToString());
        }
    }
}
