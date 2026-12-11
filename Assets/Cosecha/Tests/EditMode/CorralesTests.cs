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
        public void Las_16_plantas_de_un_corral_quedan_adentro_de_la_valla_y_separadas()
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
            Assert.AreEqual(0, Corrales.CartelMirado(pos, (a - pos).normalized, 2.2f));
            Assert.AreEqual(1, Corrales.CartelMirado(pos, (b - pos).normalized, 2.2f));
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
