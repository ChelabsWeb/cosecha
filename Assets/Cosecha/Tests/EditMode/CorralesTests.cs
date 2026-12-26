using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // Dónde va cada corral, sus plantas, la tranquera y el cartel.
    public sealed class CorralesTests
    {
        [Test]
        public void Cada_corral_nuevo_queda_igual_o_mas_lejos_de_la_tolva()
        {
            for (int i = 1; i < Razas.Count; i++)
                Assert.GreaterOrEqual(Corrales.DistanciaTolva(i), Corrales.DistanciaTolva(i - 1) - 0.01f, $"corral {i + 1}");
            Assert.Greater(Corrales.DistanciaTolva(Razas.Count - 1), Corrales.DistanciaTolva(0) + 8);
        }

        [Test]
        public void Las_plantas_de_un_corral_quedan_adentro_de_la_valla_y_separadas()
        {
            for (int c = 0; c < Razas.Count; c++)
            {
                var r = Corrales.Valla(c);
                for (int k = 0; k < Economy.PlantasMax; k++)
                {
                    var p = Corrales.Planta(c, k);
                    Assert.IsTrue(r.Contains(p), $"corral {c + 1}, planta {k + 1}");
                    Assert.Greater(Mathf.Min(p.x - r.xMin, r.xMax - p.x, p.y - r.yMin, r.yMax - p.y), 0.6f, "aire hasta la valla");
                    for (int j = 0; j < k; j++) Assert.Greater(Vector2.Distance(p, Corrales.Planta(c, j)), 1.2f);
                }
            }
        }

        // 25/12: corrales grandes. Por lo menos 8 × 8, surcos enteros a lo ancho y unas 400 plantas con los seis abiertos.
        [Test]
        public void Cada_corral_tiene_por_lo_menos_64_plantas_en_surcos_enteros()
        {
            Assert.GreaterOrEqual(Corrales.PorFila, 8);
            Assert.GreaterOrEqual(Corrales.Filas, 8);
            Assert.AreEqual(Corrales.PorFila * Corrales.Filas, Corrales.Plantas);
            Assert.GreaterOrEqual(Corrales.Plantas * Razas.Count, 380);
            for (int c = 0; c < Razas.Count; c++)
                for (int f = 0; f < Corrales.Filas; f++)
                {
                    // un surco: la misma z, de valla a valla en x
                    float z = Corrales.Planta(c, f * Corrales.PorFila).y;
                    for (int i = 1; i < Corrales.PorFila; i++)
                    {
                        var p = Corrales.Planta(c, f * Corrales.PorFila + i);
                        Assert.AreEqual(z, p.y, 1e-4f, $"corral {c + 1}, surco {f + 1}");
                        Assert.AreEqual(Corrales.Paso, p.x - Corrales.Planta(c, f * Corrales.PorFila + i - 1).x, 1e-4f);
                    }
                    if (f > 0) Assert.Greater(z, Corrales.Planta(c, (f - 1) * Corrales.PorFila).y, "cada surco más lejos del club");
                }
        }

        [Test]
        public void Los_pares_van_a_los_lados_del_camino_y_dejan_calle_para_pasar()
        {
            for (int c = 0; c < Razas.Count; c++)
            {
                var r = Corrales.Valla(c);
                Assert.AreEqual(c % 2 == 0, r.center.x < 0, $"corral {c + 1}: los pares de cada fila, uno de cada lado");
                Assert.GreaterOrEqual(Mathf.Min(Mathf.Abs(r.xMin), Mathf.Abs(r.xMax)), Corrales.MedioCamino - 1e-4f, "el camino queda libre");
                if (c % 2 == 1) Assert.AreEqual(Corrales.Valla(c - 1).center.y, r.center.y, 1e-4f, "enfrentados");
            }
            Assert.GreaterOrEqual(Corrales.MedioCamino * 2, 3.5f, "entra un cuatriciclo");
            for (int p = 0; p < Corrales.Pares - 1; p++)
            {
                float z = Corrales.ZHueco(p);
                Assert.AreEqual(-1, Corrales.En(new Vector2(6, z), 0.9f), "el paso entre pares queda libre");
                Assert.Greater(z, Corrales.Valla(p * 2).yMax);
                Assert.Less(z, Corrales.Valla(p * 2 + 2).yMin);
            }
            Assert.AreEqual(Corrales.Todo.yMax, Corrales.ZFondo, 1e-3f);
        }

        // El club, la casa del Gordo y la trampilla de la cueva son de otras líneas: el terreno de ahí no cambia de altura
        // por haber agrandado la chacra (valores medidos con el terreno de la v0.3.1).
        [TestCase(0f, -12.4f), TestCase(-7.4f, -13.5f), TestCase(4.4f, -7.8f), TestCase(6.4f, -8.6f), TestCase(-9f, -15f), TestCase(7f, -16f)]
        public void El_terreno_del_club_y_de_la_trampilla_queda_como_antes(float x, float z)
        {
            // la fórmula de antes: llano de 16 m alrededor de (0, 2), sin sierras ni corrales por ahí
            float rc = Mathf.Sqrt(x * x + (z - 2) * (z - 2));
            float h = (GroundShape.Fbm(x * 0.045f + 3, z * 0.045f + 7) - 0.5f) * 1.4f;
            h *= Mathf.Lerp(1, 0.15f, Mathf.Clamp01(1 - (rc - 16) / 10f));
            h -= GroundShape.PathMask(x, z) * 0.03f;
            Assert.AreEqual(h, GroundShape.Height(x, z), 1e-4f);
        }

        [Test]
        public void Los_corrales_no_se_pisan_y_dejan_paso_entre_ellos()
        {
            for (int a = 0; a < Razas.Count; a++)
                for (int b = a + 1; b < Razas.Count; b++)
                {
                    var ra = Corrales.Valla(a); var rb = Corrales.Valla(b);
                    float gx = Mathf.Max(rb.xMin - ra.xMax, ra.xMin - rb.xMax), gz = Mathf.Max(rb.yMin - ra.yMax, ra.yMin - rb.yMax);
                    Assert.Greater(Mathf.Max(gx, gz), 1.8f, $"corrales {a + 1} y {b + 1}");
                }
        }

        [Test]
        public void Todo_queda_adentro_de_la_zona_de_juego()
        {
            for (int c = 0; c < Razas.Count; c++)
            {
                var r = Corrales.Valla(c);
                foreach (var q in new[] { r.min, r.max, new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMin) })
                    Assert.Less(Vector2.Distance(q, GroundShape.PlayC), GroundShape.PlayR - 4, $"corral {c + 1}");
            }
        }

        [Test]
        public void La_tranquera_esta_en_la_valla_del_lado_del_camino_y_el_cartel_afuera()
        {
            for (int c = 0; c < Razas.Count; c++)
            {
                var r = Corrales.Valla(c); var t = Corrales.Tranquera(c); var s = Corrales.Cartel(c);
                bool enBorde = Mathf.Abs(t.x - r.xMin) < 0.01f || Mathf.Abs(t.x - r.xMax) < 0.01f;
                Assert.IsTrue(enBorde, $"corral {c + 1}: la tranquera va sobre la valla");
                Assert.Less(Mathf.Abs(t.x), Mathf.Abs(r.center.x), "del lado del camino central");
                Assert.IsFalse(r.Contains(s), "el cartel queda afuera");
                Assert.Less(Vector2.Distance(s, t), 3f, "el cartel queda al lado de la tranquera");
            }
        }

        [Test]
        public void El_cartel_queda_paralelo_a_la_valla_del_camino_y_mira_al_camino()
        {
            for (int c = 0; c < Razas.Count; c++)
            {
                var f = Corrales.CartelFrente(c); var s = Corrales.Cartel(c);
                Assert.AreEqual(1f, f.magnitude, 1e-4f, $"corral {c + 1}: dirección unitaria");
                Assert.AreEqual(0f, f.y, 1e-4f, $"corral {c + 1}: la valla del camino corre en z, la tabla también");
                Assert.Greater(f.x * (0 - s.x), 0f, $"corral {c + 1}: el frente da al camino");
            }
        }

        [Test]
        public void Entre_dos_carteles_enfrentados_se_elige_el_que_se_mira()
        {
            // parado en el camino, más cerca del cartel 2 pero mirando el 1
            var a = Corrales.Cartel(0); var b = Corrales.Cartel(1);
            var pos = new Vector2(b.x - 0.4f, a.y - 0.6f);
            Assert.Less(Vector2.Distance(pos, b), Vector2.Distance(pos, a), "el de enfrente está más cerca");
            Assert.AreEqual(0, Corrales.CartelMirado(pos, (a - pos).normalized, 2.9f));
            Assert.AreEqual(1, Corrales.CartelMirado(pos, (b - pos).normalized, 2.9f));
            // desde el medio del camino los dos quedan al alcance de siempre (2,2 m)
            var medio = new Vector2(0, a.y - 0.6f);
            Assert.AreEqual(0, Corrales.CartelMirado(medio, (a - medio).normalized, 2.2f));
            Assert.AreEqual(1, Corrales.CartelMirado(medio, (b - medio).normalized, 2.2f));
        }

        [Test]
        public void Sin_cartel_al_alcance_no_hay_cartel_mirado()
        {
            Assert.AreEqual(-1, Corrales.CartelMirado(new Vector2(0, -6), Vector2.up, 2.2f));
            // de espaldas a todos, igual vale el más cercano: no hace falta apuntar fino
            var a = Corrales.Cartel(0);
            Assert.AreEqual(0, Corrales.CartelMirado(a + new Vector2(-0.3f, -0.5f), Vector2.down, 2.2f));
        }

        [Test]
        public void Las_plantas_se_suman_empezando_por_la_fila_mas_cercana_a_la_tolva()
        {
            for (int c = 0; c < Razas.Count; c++)
                Assert.Less(Corrales.Planta(c, 0).y, Corrales.Planta(c, Economy.PlantasMax - 1).y);
        }
    }
}
