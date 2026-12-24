using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // Los d20 de verdad de la mesa del brujo (ROADMAP §8.24): la forma del dado y qué cara queda arriba.
    public class DadoFisicoTests
    {
        const float Inradio = 0.0318f;

        [Test]
        public void El_d20_tiene_veinte_caras_y_las_opuestas_suman_21()
        {
            var cara = DadoFisico.Canonico(Inradio);
            Assert.AreEqual(Brujo.Caras + 1, cara.Length, "se indexa por número: la 0 no se usa");
            for (int k = 1; k <= Brujo.Caras; k++)
            {
                Assert.AreEqual(Inradio, cara[k].magnitude, 1e-5, $"el centro de la cara {k} está a un inradio del centro");
                Assert.Less(Vector3.Dot(cara[k].normalized, cara[21 - k].normalized), -0.999f, $"la {k} y la {21 - k} son opuestas");
                for (int j = k + 1; j <= Brujo.Caras; j++) Assert.Less(Vector3.Dot(cara[k].normalized, cara[j].normalized), 0.8f, $"la {k} y la {j} son caras distintas");
            }
        }

        [Test]
        public void El_numero_que_sale_es_el_de_la_cara_que_mira_arriba()
        {
            var cara = DadoFisico.Canonico(Inradio);
            for (int k = 1; k <= Brujo.Caras; k++)
            {
                var rot = Quaternion.AngleAxis(k * 37f, Vector3.up) * Quaternion.FromToRotation(cara[k], Vector3.up);
                Assert.AreEqual(k, DadoFisico.Arriba(rot, cara, out float plano));
                Assert.Greater(plano, 0.999f, "apoyado en una cara, la de arriba queda derecha");
                Assert.IsTrue(DadoFisico.Apoyado(plano));
            }
        }

        [Test]
        public void Un_dado_montado_sobre_un_canto_no_cuenta_como_apoyado()
        {
            var cara = DadoFisico.Canonico(Inradio);
            // a mitad de camino entre dos caras vecinas: está parado sobre una arista
            int vecina = 0; float mejor = -1;
            for (int j = 2; j <= Brujo.Caras; j++) { float d = Vector3.Dot(cara[1].normalized, cara[j].normalized); if (d > mejor) { mejor = d; vecina = j; } }
            var medio = (cara[1].normalized + cara[vecina].normalized).normalized;
            var rot = Quaternion.FromToRotation(medio, Vector3.up);
            DadoFisico.Arriba(rot, cara, out float plano);
            Assert.IsFalse(DadoFisico.Apoyado(plano));
        }

        [Test]
        public void La_malla_de_choque_es_el_icosaedro_de_esas_caras()
        {
            var cara = DadoFisico.Canonico(Inradio);
            var m = DadoFisico.Malla(cara);
            try
            {
                Assert.AreEqual(12, m.vertexCount, "doce vértices");
                Assert.AreEqual(20 * 3, m.triangles.Length, "veinte triángulos");
                float circun = Inradio * 1.2584f;   // radio a los vértices de un icosaedro, medido en inradios
                foreach (var v in m.vertices) Assert.AreEqual(circun, v.magnitude, 1e-4);
                // cada triángulo mira hacia afuera y cae justo sobre una cara
                var vs = m.vertices; var ts = m.triangles;
                for (int i = 0; i < ts.Length; i += 3)
                {
                    Vector3 a = vs[ts[i]], b = vs[ts[i + 1]], c = vs[ts[i + 2]];
                    var n = Vector3.Cross(b - a, c - a).normalized; var centro = (a + b + c) / 3f;
                    Assert.Greater(Vector3.Dot(n, centro.normalized), 0.999f, "la normal sale del centro");
                    Assert.AreEqual(Inradio, centro.magnitude, 1e-4);
                }
            }
            finally { Object.DestroyImmediate(m); }
        }
    }
}
