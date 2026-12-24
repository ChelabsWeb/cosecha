using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    public class MesaBJTests
    {
        static bool EnElPano(Vector2 p, float margen) => p.y < 0 && p.magnitude + margen <= MesaBJ.PanoRadio;

        [Test]
        public void Las_manos_separadas_quedan_centradas_y_sin_pisarse()
        {
            for (int n = 1; n <= Blackjack.MaxManos; n++)
            {
                float suma = 0;
                for (int i = 0; i < n; i++)
                {
                    suma += MesaBJ.Mano(i, n).x;
                    if (i > 0) Assert.Greater(MesaBJ.Mano(i, n).x - MesaBJ.Mano(i - 1, n).x, MesaBJ.CartaAncho + 0.1f);
                    // con seis cartas la mano sigue en el paño y no llega a la fila del Gordo
                    var ultima = MesaBJ.EnMano(i, n, 5);
                    Assert.IsTrue(EnElPano(ultima, MesaBJ.CartaLargo / 2), $"mano {i} de {n}");
                    Assert.Less(ultima.y + MesaBJ.CartaLargo / 2, MesaBJ.GordoZ - MesaBJ.CartaLargo / 2);
                    Assert.IsTrue(EnElPano(MesaBJ.Apuesta(i, n), MesaBJ.FichaRadio));
                }
                Assert.AreEqual(0, suma, 1e-4);
            }
        }

        [Test]
        public void Tus_fichas_van_en_el_pano_a_tu_izquierda_y_no_tocan_las_apuestas()
        {
            for (int f = 0; f < Fichas.Valores.Length; f++)
            {
                var b = MesaBJ.Banca(f);
                Assert.IsTrue(EnElPano(b, MesaBJ.FichaRadio), $"pila {f}");
                Assert.Less(b.x, 0);
                if (f > 0) Assert.Greater((b - MesaBJ.Banca(f - 1)).magnitude, 2 * MesaBJ.FichaRadio + 0.01f);
                for (int n = 1; n <= Blackjack.MaxManos; n++)
                    for (int i = 0; i < n; i++)
                        Assert.Greater((b - MesaBJ.Premio(i, n)).magnitude, 2 * MesaBJ.FichaRadio, $"pila {f}, mano {i} de {n}");
            }
        }

        [Test]
        public void La_bandeja_del_Gordo_tiene_un_lugar_por_ficha()
        {
            for (int f = 1; f < Fichas.Valores.Length; f++)
                Assert.Greater(MesaBJ.Rack(f).x - MesaBJ.Rack(f - 1).x, 2 * MesaBJ.FichaRadio);
            Assert.AreEqual(-MesaBJ.Rack(0).x, MesaBJ.Rack(Fichas.Valores.Length - 1).x, 1e-4);
        }

        [Test]
        public void Cada_carta_tiene_su_celda_y_todas_entran_en_la_textura()
        {
            var vistas = new System.Collections.Generic.HashSet<Rect>();
            for (int p = 0; p < 4; p++)
                for (int v = 1; v <= 13; v++)
                {
                    var r = MesaBJ.Cara(v, p);
                    Assert.IsTrue(r.xMin >= 0 && r.xMax <= 1 && r.yMin >= 0 && r.yMax <= 1, $"{v} de {p}");
                    Assert.IsTrue(vistas.Add(r));
                }
            Assert.IsTrue(vistas.Add(MesaBJ.Dorso));
            Assert.AreEqual(1f, MesaBJ.Cara(1, 0).yMax, 1e-5);                    // el As de pica, arriba a la izquierda
            Assert.AreEqual(MesaBJ.CeldaW / (float)MesaBJ.CartasW, MesaBJ.Cara(2, 0).xMin, 1e-5);
        }

        [Test]
        public void La_cara_y_el_canto_de_cada_ficha_caen_en_su_celda()
        {
            for (int f = 0; f < Fichas.Valores.Length; f++)
            {
                float u0 = f * MesaBJ.FichaCelda / (float)MesaBJ.FichasW, u1 = (f + 1) * MesaBJ.FichaCelda / (float)MesaBJ.FichasW;
                foreach (var uv in new[] { MesaBJ.FichaCara(f, -1, 0), MesaBJ.FichaCara(f, 1, 0), MesaBJ.FichaCara(f, 0, 1), MesaBJ.FichaCara(f, 0, -1) })
                {
                    Assert.That(uv.x, Is.InRange(u0, u1));
                    Assert.That(uv.y, Is.InRange(1f - MesaBJ.FichaCelda / (float)MesaBJ.FichasH, 1f));   // el disco, arriba
                }
                foreach (var uv in new[] { MesaBJ.FichaCanto(f, 0, 0), MesaBJ.FichaCanto(f, 1, 1) })
                {
                    Assert.That(uv.x, Is.InRange(u0, u1));
                    Assert.That(uv.y, Is.InRange(0f, 1f - MesaBJ.FichaCelda / (float)MesaBJ.FichasH + 1e-5f));   // la tira, abajo
                }
            }
        }

        [Test]
        public void Los_puntos_se_dicen_como_en_la_mesa()
        {
            Carta C(int v) => new Carta(v, 0);
            Assert.AreEqual("16", MesaBJ.Puntos(new[] { C(10), C(6) }, false));
            Assert.AreEqual("7 o 17", MesaBJ.Puntos(new[] { C(1), C(6) }, false));
            Assert.AreEqual("21", MesaBJ.Puntos(new[] { C(1), C(6), C(4) }, false));
            Assert.AreEqual("Blackjack", MesaBJ.Puntos(new[] { C(1), C(13) }, true));
            Assert.AreEqual("24 · te pasaste", MesaBJ.Puntos(new[] { C(10), C(6), C(8) }, false));
            Assert.AreEqual("", MesaBJ.Puntos(new Carta[0], false));
            Assert.AreEqual("23 · se pasó", MesaBJ.Puntos(new[] { C(10), C(6), C(7) }, false, true));
        }
    }
}
