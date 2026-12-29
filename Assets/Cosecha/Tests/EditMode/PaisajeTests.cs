// El paisaje de la chacra (línea chacra, vuelta 2): hitos, capas de sierras, datos del suelo, pasto y charcos.
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    public class PaisajeTests
    {
        static float Lejos(Vector2 p) => GroundShape.Radio(p.x, p.y);

        // ---------- pasto ----------
        [Test]
        public void El_pasto_cubre_toda_la_zona_de_juego_de_punta_a_punta()
        {
            const float lado = 8f, alcance = GroundShape.PlayR + 6f;
            var baldosas = Paisaje.BaldosasPasto(lado, alcance);
            bool Cubre(float x, float z) { foreach (var b in baldosas) if (x >= b.x && x < b.x + lado && z >= b.y && z < b.y + lado) return true; return false; }
            for (float a = 0; a < 1; a += 0.004f)
                for (float r = 0; r <= alcance - 0.5f; r += 1.5f)
                {
                    var p = Mapa.Contorno(a, r);
                    Assert.IsTrue(Cubre(p.x, p.y), $"sin pasto en ({p.x:0.0}, {p.y:0.0})");
                }
        }

        [Test]
        public void Las_baldosas_de_pasto_no_se_repiten_ni_sobran_lejos()
        {
            const float lado = 8f, alcance = GroundShape.PlayR + 6f;
            var baldosas = Paisaje.BaldosasPasto(lado, alcance);
            var vistas = new System.Collections.Generic.HashSet<Vector2>();
            foreach (var b in baldosas)
            {
                Assert.IsTrue(vistas.Add(b), "baldosa repetida");
                Assert.Less(Lejos(b + new Vector2(lado, lado) / 2), alcance + lado, "baldosa que no toca la zona");
            }
        }

        [Test]
        public void Las_manchas_del_pasto_van_de_0_a_1_y_el_seco_no_se_pisa_con_el_lozano()
        {
            int secos = 0, lozanos = 0, treboles = 0, flores = 0, n = 0;
            for (float x = -30; x <= 30; x += 1.3f)
                for (float z = -18; z <= 42; z += 1.3f)
                {
                    float s = Paisaje.Seco(x, z), l = Paisaje.Lozano(x, z), t = Paisaje.Trebol(x, z);
                    Assert.That(s, Is.InRange(0f, 1f)); Assert.That(l, Is.InRange(0f, 1f)); Assert.That(t, Is.InRange(0f, 1f));
                    Assert.Less(s * l, 0.26f); Assert.Less(s * t, 0.26f);
                    n++; if (s > 0.5f) secos++; if (l > 0.5f) lozanos++; if (t > 0.5f) treboles++;
                    if (Paisaje.Flores(x, z, 0) > 0.5f || Paisaje.Flores(x, z, 1) > 0.5f) flores++;
                }
            // hay de todo, pero son manchas: el pasto común sigue siendo la mayoría
            Assert.Greater(secos, n / 50); Assert.Greater(lozanos, n / 50); Assert.Greater(treboles, n / 100); Assert.Greater(flores, n / 200);
            Assert.Less(secos + lozanos + treboles, n * 0.55f);
            Assert.Less(flores, n * 0.2f, "las flores van en grupos, no por todos lados");
        }

        [Test]
        public void Junto_a_la_valla_el_pasto_crece_mas_solo_del_lado_de_afuera()
        {
            var v = Corrales.Valla(2);
            Assert.AreEqual(0f, Paisaje.JuntoAValla(v.center.x, v.center.y), "adentro del corral no");
            Assert.Greater(Paisaje.JuntoAValla(v.xMin - 0.1f, v.center.y), 0.9f);
            Assert.Greater(Paisaje.JuntoAValla(v.center.x, v.yMax + 0.3f), 0.5f);
            Assert.AreEqual(0f, Paisaje.JuntoAValla(v.xMin - 1.2f, v.center.y), 1e-4f);
        }

        // ---------- datos del suelo ----------
        [Test]
        public void La_grilla_del_suelo_cae_en_enteros_justo_en_cada_planta()
        {
            for (int c = 0; c < Razas.Count; c++)
                foreach (int k in new[] { 0, 7, 27, 36, Corrales.Plantas - 1 })
                {
                    var p = Corrales.Planta(c, k);
                    var g = Paisaje.Grilla(p.x, p.y);
                    Assert.AreEqual(k % Corrales.PorFila, g.x, 1e-3f, $"corral {c} planta {k}");
                    Assert.AreEqual(k / Corrales.PorFila, g.y, 1e-3f, $"corral {c} planta {k}");
                    // el camellón de la malla (GroundShape.Furrow) está en el mismo lugar que el surco del shader
                    Assert.AreEqual(1f, GroundShape.Furrow(p.x, p.y), 1e-3f);
                }
        }

        [Test]
        public void Donde_cambia_la_grilla_de_un_corral_al_otro_no_hay_tierra()
        {
            // el shader usa la grilla solo donde hay tierra de corral: en el medio del camino y de cada paso tiene que ser pasto o camino
            for (float z = -2; z < Corrales.ZFondo + 2; z += 0.25f) Assert.AreEqual(0f, GroundShape.FieldMask(0, z, 0.9f), $"eje del camino z={z}");
            for (int p = 0; p < Corrales.Huecos; p++)
                for (float x = -14; x <= 14; x += 0.25f) Assert.AreEqual(0f, GroundShape.FieldMask(x, Corrales.ZHueco(p), 0.9f), $"paso {p} x={x}");
        }

        [Test]
        public void Las_huellas_se_marcan_en_el_camino_y_se_apagan_en_las_puntas()
        {
            Assert.AreEqual(0f, Paisaje.Huella(0, -7f).y, "la explanada del club no tiene huellas");
            Assert.AreEqual(0f, Paisaje.Huella(0, Mapa.CaminoHasta).y, "ni el claro del final");
            Assert.AreEqual(1f, Paisaje.Huella(0, 10f).y);
            Assert.AreEqual(1f, Paisaje.Huella(0, Corrales.ZFondo - 3f).y);
            // entre los corrales el camino es derecho: el eje está en x = 0
            Assert.AreEqual(0.4f, Paisaje.Huella(0.4f, 12f).x, 1e-4f);
            Assert.AreEqual(0f, Paisaje.EjeCamino(5f), 1e-5f);
            // las dos huellas entran en el camino, con lugar para el lomo del medio
            Assert.Greater(GroundShape.PathRaw(Paisaje.HuellaEje + Paisaje.HuellaAncho, 12f), 0.99f);
            Assert.Greater(Paisaje.HuellaEje - Paisaje.HuellaAncho, 0.3f);
        }

        [Test]
        public void El_camino_con_el_borde_comido_sale_del_camino_crudo()
        {
            foreach (var p in new[] { new Vector2(0, 5), new Vector2(1.3f, 12), new Vector2(-3, -6.5f), new Vector2(9, Corrales.ZHueco(0)), new Vector2(20, 20), new Vector2(1, 170) })
            {
                float n = GroundShape.Fbm(p.x * 0.9f, p.y * 0.9f, 3);
                Assert.AreEqual(Mathf.Clamp01(GroundShape.PathRaw(p.x, p.y) * 1.25f - (n - 0.5f) * 0.6f), GroundShape.PathMask(p.x, p.y), 1e-6f);
                Assert.That(GroundShape.PathRaw(p.x, p.y), Is.InRange(0f, 1f));
            }
            Assert.AreEqual(0f, GroundShape.PathRaw(20, 20));
            Assert.AreEqual(1f, GroundShape.PathRaw(0, 5));
        }

        [Test]
        public void Lejos_de_los_corrales_y_del_camino_el_color_del_suelo_es_el_del_pasto()
        {
            // (el color de antes le mezclaba un poco de camino a todo el pasto: por eso no son iguales, pero casi)
            var a = GroundShape.GroundColor(-24, 6); var b = GroundShape.GrassColor(-24, 6);
            Assert.AreEqual(b.r, a.r, 0.06f); Assert.AreEqual(b.g, a.g, 0.06f); Assert.AreEqual(b.b, a.b, 0.06f);
            Assert.AreEqual(0f, Paisaje.Escalon(2, 4, 1)); Assert.AreEqual(1f, Paisaje.Escalon(2, 4, 5)); Assert.AreEqual(0.5f, Paisaje.Escalon(2, 4, 3), 1e-5f);
            var c = Paisaje.ColorPasto(3, 20);
            Assert.AreEqual(1f, c.a);
            Assert.Greater(c.g, c.r, "en el corral el vértice también lleva pasto: la tierra la pone el shader");
        }

        // ---------- hitos ----------
        [Test]
        public void Los_hitos_quedan_afuera_del_alambrado_y_cada_uno_en_su_rumbo()
        {
            float alambrado = GroundShape.PlayLim + GroundShape.AlambradoAfuera;
            Assert.Greater(Lejos(Paisaje.Molino), alambrado + 6f);
            Assert.Greater(Lejos(Paisaje.Tanque) - 3.5f, alambrado + 3f, "el tanque entero queda del otro lado");
            Assert.Greater(Vector2.Distance(Paisaje.Molino, Paisaje.Tanque), 5f, "y no se pisa con el molino");
            Assert.Greater(Lejos(Paisaje.Tajamar) - Paisaje.TajamarRadio * 1.18f, alambrado + 2f, "el agua no llega al alambrado");
            Assert.Greater(Lejos(Paisaje.Monte), alambrado + 20f);
            Assert.Greater(Lejos(Paisaje.Cerro) - Paisaje.CerroAncho, alambrado + 5f);
            // repartidos: entre dos hitos cualesquiera hay por lo menos 25° (sirven para orientarse)
            float[] rumbos = { Paisaje.RumboMolino, Paisaje.RumboTajamar, Paisaje.RumboMonte, Paisaje.RumboCerro };
            for (int i = 0; i < rumbos.Length; i++)
                for (int j = i + 1; j < rumbos.Length; j++)
                    Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(rumbos[i], rumbos[j])), 25f);
            Assert.AreEqual(Paisaje.RumboMolino, Paisaje.Rumbo(Paisaje.Molino.x, Paisaje.Molino.y), 1e-3f);
            Assert.AreEqual(Paisaje.RumboTajamar, Paisaje.Rumbo(Paisaje.Tajamar.x, Paisaje.Tajamar.y), 1e-3f);
            // el molino y el tajamar están cerca: el monte del borde les deja un claro; el cerro y los eucaliptos se ven por arriba
            Assert.IsTrue(Paisaje.EnClaro(Paisaje.RumboMolino)); Assert.IsTrue(Paisaje.EnClaro(Paisaje.RumboTajamar));
            Assert.IsTrue(Paisaje.EnClaro(Paisaje.Rumbo(Paisaje.Tanque.x, Paisaje.Tanque.y)), "el tanque se ve por el mismo claro que el molino");
            Assert.IsFalse(Paisaje.EnClaro(Paisaje.RumboCerro)); Assert.IsFalse(Paisaje.EnClaro(270f));
        }

        [Test]
        public void El_cerro_y_el_tajamar_no_tocan_el_terreno_de_la_zona_de_juego()
        {
            for (float a = 0; a < 1; a += 0.003f)
                for (float r = 0; r <= GroundShape.PlayLim + GroundShape.AlambradoAfuera; r += 0.8f)
                {
                    var p = Mapa.Contorno(a, r);
                    Assert.AreEqual(0f, Paisaje.AlturaCerro(p.x, p.y));
                    Assert.AreEqual(3.21f, Paisaje.AlturaTajamar(p.x, p.y, 3.21f, -5f), $"({p.x:0}, {p.y:0})");
                    Assert.IsFalse(Paisaje.EnElAgua(p.x, p.y, 2f));
                }
        }

        [Test]
        public void El_volcan_tiene_boca_baja_hasta_la_costa_y_se_ve_desde_el_club()
        {
            Vector2 c = Paisaje.Cerro; float boca = Paisaje.CerroAncho * Paisaje.CerroBoca;
            for (float a = 0; a < 6.28f; a += 0.2f)
            {
                var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float labio = Paisaje.AlturaCerro(c.x + u.x * boca, c.y + u.y * boca);
                Assert.Greater(labio, Paisaje.AlturaCerro(c.x, c.y) + 3f, "la boca está hundida");
                Assert.That(labio, Is.InRange(Paisaje.CerroAlto * 0.92f, Paisaje.CerroAlto * 1.001f));
                // baja siempre hacia afuera, sin escalones
                float antes = labio;
                for (float d = boca; d <= Paisaje.CerroAncho; d += 0.5f)
                {
                    float h = Paisaje.AlturaCerro(c.x + u.x * d, c.y + u.y * d);
                    Assert.LessOrEqual(h, antes + 0.35f, $"rumbo {a:0.0} a {d:0} m"); Assert.Less(antes - h, 1.6f, $"rumbo {a:0.0} a {d:0} m"); antes = h;
                }
                Assert.AreEqual(0f, Paisaje.AlturaCerro(c.x + u.x * Paisaje.CerroAncho, c.y + u.y * Paisaje.CerroAncho), 1e-3f);
                Assert.AreEqual(0f, Paisaje.RocaCerro(c.x + u.x * Paisaje.CerroAncho * 0.9f, c.y + u.y * Paisaje.CerroAncho * 0.9f), 1e-3f, "al pie es verde");
            }
            Assert.Greater(Paisaje.RocaCerro(c.x, c.y), 0.9f, "la boca es de piedra");
            // desde la puerta del club asoma por arriba de cualquier árbol del borde (unos 9 m, a 200 m para el fondo)
            float lejos = Vector2.Distance(c, new Vector2(0, -6));
            Assert.Greater(Paisaje.CerroAlto / lejos, 9f / 225f * 2f);
            Assert.Less(lejos, Paisaje.NieblaHasta * 0.75f, "y la niebla no se lo come");
        }

        [Test]
        public void El_tajamar_tiene_el_fondo_bajo_el_agua_y_la_orilla_arriba()
        {
            float agua = GroundShape.AguaTajamar;
            Vector2 t = Paisaje.Tajamar;
            Assert.Less(GroundShape.Height(t.x, t.y), agua - 0.5f, "en el medio hay agua de verdad");
            for (float a = 0; a < 360; a += 5)
            {
                float R = Paisaje.RadioTajamar(a);
                Assert.That(R, Is.InRange(Paisaje.TajamarRadio * 0.82f - 1e-3f, Paisaje.TajamarRadio * 1.18f + 1e-3f));
                Vector2 d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                // el borde del espejo (donde termina la malla del agua) queda enterrado: no se ve el canto del agua en el aire
                Vector2 borde = t + d * R;
                Assert.Greater(GroundShape.Height(borde.x, borde.y), agua + 0.05f, $"rumbo {a}");
                Vector2 adentro = t + d * R * 0.5f;
                Assert.Less(GroundShape.Height(adentro.x, adentro.y), agua, $"rumbo {a}");
                Assert.IsTrue(Paisaje.EnElAgua(adentro.x, adentro.y)); Assert.IsFalse(Paisaje.EnElAgua(borde.x, borde.y));
                // y el primer metro de orilla sigue arriba del agua
                for (float m = 0; m <= 1f; m += 0.25f)
                {
                    Vector2 p = t + d * (R + m);
                    Assert.Greater(GroundShape.Height(p.x, p.y), agua, $"rumbo {a}, a {m} m de la orilla");
                }
            }
            // la altura no depende de en qué orden se pregunte
            float h1 = GroundShape.Height(t.x + 3, t.y - 2); Assert.AreEqual(h1, GroundShape.Height(t.x + 3, t.y - 2));
        }

        [Test]
        public void El_monte_del_borde_deja_huecos_pero_no_queda_pelado()
        {
            int aire = 0, cambios = 0; bool antes = Paisaje.Aire(0);
            for (int g = 0; g < 360; g++)
            {
                bool a = Paisaje.Aire(g);
                if (a) aire++;
                if (a != antes) cambios++;
                antes = a;
            }
            Assert.That(aire, Is.InRange(30, 160), "entre un décimo y dos quintos de la vuelta");
            Assert.That(cambios, Is.InRange(2, 24), "huecos anchos, no un árbol sí y uno no");
            Assert.AreEqual(Paisaje.Aire(0), Paisaje.Aire(360));
        }

        // ---------- charcos ----------
        [Test]
        public void Los_charcos_del_camino_suben_al_regar_y_se_secan_despacio()
        {
            Assert.AreEqual(0f, Paisaje.CharcoMeta(0, 64, false));
            Assert.AreEqual(0f, Paisaje.CharcoMeta(5, 0, true), "corral sin plantas: nada que regar");
            Assert.AreEqual(1f, Paisaje.CharcoMeta(64, 64, false));
            Assert.AreEqual(1f, Paisaje.CharcoMeta(13, 64, false), "con un quinto del corral mojado ya está lleno");
            Assert.Greater(Paisaje.CharcoMeta(6, 64, false), Paisaje.CharcoMeta(3, 64, false));
            Assert.AreEqual(Paisaje.CharcoConAspersor, Paisaje.CharcoMeta(0, 64, true), "el aspersor solo lo mantiene a medias");
            Assert.AreEqual(1f, Paisaje.CharcoMeta(64, 64, true));
            // sube en CharcoSube segundos, se seca en CharcoSeca, y no se pasa de la meta
            float n = 0; for (int i = 0; i < 10; i++) n = Paisaje.CharcoPaso(n, 1, Paisaje.CharcoSube / 10f);
            Assert.AreEqual(1f, n, 1e-4f);
            n = Paisaje.CharcoPaso(1, 0, Paisaje.CharcoSeca / 2f); Assert.AreEqual(0.5f, n, 1e-4f);
            Assert.AreEqual(0.3f, Paisaje.CharcoPaso(0.29f, 0.3f, 5f));
            Assert.AreEqual(0.4f, Paisaje.CharcoPaso(0.4f, 1f, -3f), "el tiempo no va para atrás");
            Assert.Greater(Paisaje.CharcoSeca, Paisaje.CharcoSube * 4f);
        }

        [Test]
        public void Cada_charco_cae_en_la_huella_del_lado_de_su_corral()
        {
            for (int c = 0; c < Razas.Count; c++)
                for (int i = 0; i < Paisaje.CharcosPorCorral; i++)
                {
                    var p = Paisaje.Charco(c, i); var v = Corrales.Valla(c);
                    Assert.Greater(GroundShape.PathRaw(p.x, p.y), 0.99f, "en el camino");
                    Assert.AreEqual(Paisaje.HuellaEje, Mathf.Abs(Paisaje.Huella(p.x, p.y).x), 1e-4f, "en la huella");
                    Assert.AreEqual(1f, Paisaje.Huella(p.x, p.y).y, "donde las huellas se marcan");
                    Assert.That(p.y, Is.InRange(v.yMin, v.yMax), "frente a su corral");
                    Assert.AreEqual(Mathf.Sign(v.center.x), Mathf.Sign(p.x), "del lado de su corral");
                    for (int j = 0; j < i; j++) Assert.Greater(Mathf.Abs(Paisaje.Charco(c, j).y - p.y), 1.5f, "no se pisan");
                }
        }
    }
}
