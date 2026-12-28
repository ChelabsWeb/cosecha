using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // El pueblo (26/12, ROADMAP §9 tanda G2): dónde está cada local, que no pise nada, y que cada cosa se venda en uno solo.
    public sealed class PuebloTests
    {
        static readonly Vector2 PistaccioClub = new Vector2(-4.4f, -7.8f);   // en la escena cuelga del lado oeste

        // ---------- lugares ----------
        [Test]
        public void Cada_local_queda_adentro_del_mapa_y_no_pisa_corrales_camino_ni_otros_locales()
        {
            foreach (var l in Pueblo.Nuevos)
            {
                var r = Pueblo.Planta(l); string n = l.ToString();
                Assert.Greater(r.xMin, 4.6f, n + ": deja libre el camino");
                foreach (var e in new[] { r.min, r.max, new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMin) })
                {
                    Assert.Less(GroundShape.Radio(e.x, e.y), GroundShape.PlayLim - 2f, n);
                    Assert.AreEqual(-1, Corrales.En(e, 2f), n);
                }
                foreach (var o in Pueblo.Nuevos)
                    if (o != l) Assert.IsFalse(Pueblo.Corta(Pueblo.Planta(o), 1f, r.min, r.max), $"{l} encima de {o}");
            }
        }

        [Test]
        public void El_mostrador_queda_afuera_del_local_y_al_alcance_de_uno_solo()
        {
            foreach (var l in Pueblo.Nuevos)
            {
                var p = Pueblo.Mostrador(l);
                Assert.IsFalse(Pueblo.Ocupa(p, 0.4f), l + ": hay lugar para pararse");
                Assert.AreEqual(l, Pueblo.Cerca(p));
                foreach (var o in Pueblo.Nuevos) if (o != l) Assert.Greater(Vector2.Distance(p, Pueblo.Mostrador(o)), 2 * Pueblo.Alcance, $"{l} y {o}");
                Assert.Less(Vector2.Distance(p, Pueblo.Mostrador(Local.Club)), 36f, l + ": cerca del club");
            }
            Assert.AreEqual(Local.Ninguno, Pueblo.Cerca(Pueblo.Mostrador(Local.Club)), "el club lo atiende el Gordo");
            Assert.AreEqual(Local.Ninguno, Pueblo.Cerca(Pueblo.Isla));
        }

        [Test]
        public void La_ferreteria_es_la_que_queda_mas_cerca_del_club()
        {
            var club = Pueblo.Mostrador(Local.Club);
            foreach (var l in Pueblo.Nuevos)
                if (l != Local.Ferreteria) Assert.Less(Vector2.Distance(club, Pueblo.Mostrador(Local.Ferreteria)), Vector2.Distance(club, Pueblo.Mostrador(l)));
        }

        [Test]
        public void Punto_gira_con_el_frente()
        {
            var o = Pueblo.OrigenDe(Local.Ferreteria);   // mira al oeste: su derecha es el norte
            Assert.Less(Vector2.Distance(o + new Vector2(-2, 1), Pueblo.Punto(Local.Ferreteria, 1, 2)), 1e-4f);
            Assert.Less(Vector2.Distance(new Vector2(0, -6.7f), Pueblo.Mostrador(Local.Club)), 1e-4f, "el mismo lugar de siempre frente al Gordo");
        }

        [Test]
        public void Las_cajas_empiezan_por_el_club_y_cubren_cada_local()
        {
            var c = Pueblo.Cajas();
            Assert.AreEqual(2 + 2 * Pueblo.Nuevos.Length + 2, c.Length, "y al final el zócalo y el poste de las metas");
            Assert.AreEqual(new Vector3(0, 1.75f, -12.4f), c[0].center);
            foreach (var l in Pueblo.Nuevos)
            {
                var adentro = Pueblo.Punto(l, 0, -Pueblo.Fondo / 2); var mostrador = Pueblo.Punto(l, 0, 1.3f);
                Assert.IsFalse(Bloqueos.Libre(adentro, c, 0), l.ToString()); Assert.IsFalse(Bloqueos.Libre(mostrador, c, 0), l.ToString());
                Assert.IsFalse(Bloqueos.Libre(Pueblo.Punto(l, 2.5f, 1.3f), c, 0), l + ": al costado del mostrador hay mercadería");
                Assert.IsTrue(Bloqueos.Libre(Pueblo.Mostrador(l), c, 0.3f), l.ToString());
            }
        }

        // ---------- la plaza ----------
        [Test]
        public void La_plaza_es_de_tierra_con_un_cantero_y_no_llega_a_los_corrales()
        {
            Assert.AreEqual(1f, Pueblo.Tierra(11f, 10f), 1e-4f);
            Assert.AreEqual(0f, Pueblo.Tierra(Pueblo.Isla.x, Pueblo.Isla.y), 1e-4f);
            Assert.AreEqual(0f, Pueblo.Tierra(30f, 10f)); Assert.AreEqual(0f, Pueblo.Tierra(10f, 60f)); Assert.AreEqual(0f, Pueblo.Tierra(-3f, 10f));
            foreach (var l in Pueblo.Nuevos)
            {
                var p = Pueblo.Mostrador(l);
                Assert.Greater(Pueblo.Tierra(p.x, p.y), 0.9f, l.ToString());
                var o = Pueblo.OrigenDe(l); Assert.AreEqual(0f, GroundShape.GrassMask(o.x, o.y), l + ": sin pasto adentro");
            }
            Assert.Greater(GroundShape.GrassMask(Pueblo.Isla.x + 1.5f, Pueblo.Isla.y), 0.5f, "el cantero tiene pasto alrededor del cartel");
        }

        // ---------- rodearlos ----------
        [Test]
        public void Del_corral_2_al_pistaccio_se_llega_sin_pasar_por_adentro_de_un_local()
        {
            var r = Corrales.Valla(1);
            foreach (var corral in new[] { r.min, r.max, new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMin), r.center })
                foreach (var (de, a) in new[] { (corral, PistaccioClub), (PistaccioClub, corral), (corral, -PistaccioClub * new Vector2(1, -1)), (corral, Tolvas.Fondo) })
                {
                    var p = de; int pasos = 0;
                    while (Vector2.Distance(p, a) > 0.3f && pasos++ < 2000)
                    {
                        p = Vector2.MoveTowards(p, Pueblo.Rumbo(p, a), 0.1f);
                        Assert.IsFalse(Pueblo.Ocupa(p, 0.3f), $"de {de} a {a} pasó por {p}");
                    }
                    Assert.LessOrEqual(Vector2.Distance(p, a), 0.3f, $"de {de} no llegó a {a}");
                }
        }

        [Test]
        public void Con_el_camino_libre_va_derecho()
        {
            var a = Corrales.CentroDe(0);
            Assert.AreEqual(a, Pueblo.Rumbo(PistaccioClub, a));
            Assert.AreEqual(PistaccioClub, Pueblo.Rumbo(Pueblo.Esquina, PistaccioClub));
        }

        [Test]
        public void Corta_mira_el_tramo_y_no_la_recta_entera()
        {
            var r = new Rect(0, 0, 2, 2);
            Assert.IsTrue(Pueblo.Corta(r, 0, new Vector2(-1, 1), new Vector2(3, 1)));
            Assert.IsFalse(Pueblo.Corta(r, 0, new Vector2(-3, 1), new Vector2(-1, 1)), "termina antes");
            Assert.IsFalse(Pueblo.Corta(r, 0, new Vector2(-1, 3), new Vector2(3, 3)), "pasa por al lado");
            Assert.IsTrue(Pueblo.Corta(r, 1.5f, new Vector2(-1, 3), new Vector2(3, 3)), "con margen sí");
            Assert.IsTrue(Pueblo.Corta(r, 0, new Vector2(1, 1), new Vector2(1, 5)), "sale de adentro");
        }

        // ---------- qué vende cada uno ----------
        static GameState Avanzada()
        {
            var s = new GameState { money = 1e9f, earned = 1e9f };
            s.Give("tijeras"); s.Give("aspi"); s.SetLv("emp", 1); s.SetLv("zap", 1); s.Give(Cotorras.Gomera);
            for (int c = 0; c < Razas.Count; c++) s.plantas[c] = Economy.PlantasNuevo;
            return s;
        }

        [Test]
        public void Todo_lo_que_se_compra_esta_en_un_solo_local()
        {
            var s = Avanzada(); var visto = new Dictionary<string, Pestana>();
            foreach (Pestana p in System.Enum.GetValues(typeof(Pestana)))
                foreach (var k in Tienda.Claves(s, p))
                {
                    Assert.IsFalse(visto.ContainsKey(k), $"{k} en {p} y en otro");
                    visto[k] = p;
                    Assert.AreEqual(Tienda.LocalDe(p), Tienda.Vende(k), k);
                }
            foreach (var k in Economy.ChacOrder) if (!s.Has(k)) Assert.IsTrue(visto.ContainsKey(k), k + " no lo vende nadie");
            foreach (var u in Economy.Upgrades) if (Economy.Visible(s, u.Key)) Assert.IsTrue(visto.ContainsKey(u.Key), u.Key + " no lo vende nadie");
            foreach (var t in Economy.Tools) if (t.Key != AspiRota.Item && t.Key != Tolvas.Item) Assert.AreNotEqual(Local.Ninguno, Tienda.Vende(t.Key), t.Key);
            Assert.AreEqual(Local.Ninguno, Tienda.Vende(AspiRota.Item)); Assert.AreEqual(Local.Ninguno, Tienda.Vende(Tolvas.Item));
        }

        [Test]
        public void El_Gordo_se_queda_con_la_deuda_la_venta_y_la_cuadrilla()
        {
            CollectionAssert.AreEqual(new[] { Deuda.Key, Economy.KeyMayor, "tost", "emp" }, Tienda.Claves(Avanzada(), Pestana.Venta));
        }

        [Test]
        public void El_local_de_riego_vende_la_manguera_los_aspersores_y_el_cano()
        {
            var s = Avanzada(); s.plantas[5] = 0;
            var k = Tienda.Claves(s, Pestana.Riego);
            Assert.AreEqual(Riego.Item, k[0]); Assert.AreEqual(Cano.Item, k[k.Count - 1]);
            CollectionAssert.Contains(k, Riego.KeyAspersor(4)); CollectionAssert.DoesNotContain(k, Riego.KeyAspersor(5), "corral cerrado");
            Assert.IsNotEmpty(Economy.Effect(s, Riego.KeyAspersor(0)));
            s.Give(Riego.Item); s.Give(Riego.KeyAspersor(0));
            k = Tienda.Claves(s, Pestana.Riego);
            CollectionAssert.DoesNotContain(k, Riego.Item); CollectionAssert.DoesNotContain(k, Riego.KeyAspersor(0));
        }

        [Test]
        public void Cada_local_abre_en_lo_suyo_y_Tab_no_sale_de_el()
        {
            var s = Avanzada();
            foreach (Local l in System.Enum.GetValues(typeof(Local)))
            {
                if (l == Local.Ninguno) continue;
                var p = Tienda.Primera(l);
                Assert.AreEqual(l, Tienda.LocalDe(p));
                Assert.AreEqual(l, Tienda.LocalDe(Tienda.Siguiente(p, false, s))); Assert.AreEqual(l, Tienda.LocalDe(Tienda.Siguiente(p, true, s)));
            }
        }

        [Test]
        public void El_cartel_cuenta_lo_que_te_alcanza_y_si_no_dice_el_rubro()
        {
            var s = new GameState { money = 0 };
            Assert.AreEqual(0, Tienda.Alcanzan(s, Local.Ferreteria));
            Assert.AreEqual(Pueblo.Rubro(Local.Ferreteria), Pueblo.Cartel(Local.Ferreteria, 0));
            s.money = 13;   // guantes y bolso
            Assert.AreEqual(2, Tienda.Alcanzan(s, Local.Ferreteria));
            StringAssert.Contains("2 cosas", Pueblo.Cartel(Local.Ferreteria, 2)); StringAssert.Contains("una cosa", Pueblo.Cartel(Local.Ferreteria, 1));
        }

        [Test]
        public void El_Gordo_te_manda_al_local_que_lo_vende()
        {
            var s = new GameState();
            Assert.IsTrue(Tienda.Proximo(s, out string nombre, out _, out string clave));
            Assert.AreEqual("Guantes", nombre); StringAssert.Contains("ferretería", Tienda.Donde(clave));
            StringAssert.Contains("vivero", Tienda.Donde("fert")); StringAssert.Contains("taller", Tienda.Donde(Vehiculos.Bici));
            Assert.IsNull(Tienda.Donde("emp"), "eso lo vende él"); Assert.IsNull(Tienda.Donde(null));
        }

        [Test]
        public void Cada_local_recomienda_solo_lo_suyo()
        {
            var s = new GameState { money = 0 };
            Assert.IsTrue(Tienda.ProximoEn(s, Local.Ferreteria, out string nombre, out float costo));
            Assert.AreEqual("Guantes", nombre); Assert.AreEqual(5f, costo);
            StringAssert.Contains("te faltan", HudLogic.LocalFrase(null, 0, nombre, costo));
            StringAssert.Contains("Te alcanza", HudLogic.LocalFrase(null, 5, nombre, costo));
            StringAssert.Contains("Compraste Guantes", HudLogic.LocalFrase("Guantes", 0, nombre, costo));
            Assert.IsFalse(Tienda.ProximoEn(s, Local.Riego, out _, out _), "sin tijeras no hay nada para comprar en riego");
            Assert.IsNotEmpty(HudLogic.LocalFrase(null, 0, null, 0));
        }

        [Test]
        public void Los_vehiculos_quedan_entre_el_taller_y_el_camino()
        {
            foreach (var v in new[] { Vehiculo.Bici, Vehiculo.Cuatri })
            {
                var p = Vehiculos.Lugar(v);
                Assert.IsFalse(Pueblo.Ocupa(p, 0.8f)); Assert.Greater(p.x, 3f); Assert.AreEqual(1f, Pueblo.Tierra(p.x, p.y), 1e-4f, "sobre tierra"); Assert.Less(Vector2.Distance(p, Pueblo.OrigenDe(Local.Taller)), 8f);
                Assert.Greater(Vector2.Distance(p, Pueblo.Mostrador(Local.Taller)), Pueblo.Alcance, "la E del mostrador no compite con la de subirse");
            }
        }
    }
}
