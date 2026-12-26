using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // 25/12 (línea cueva del enjambre): la vagoneta que da la vuelta a la galería.
    public sealed class VagonetaTests
    {
        // Un circuito redondo de radio r en el piso, con n marcas.
        static Via Redonda(float r = 10f, int n = 28)
        {
            var m = new List<Vector3>();
            for (int i = 0; i < n; i++) { float a = 2 * Mathf.PI * i / n; m.Add(new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r)); }
            return new Via(m);
        }

        [Test]
        public void La_via_es_cerrada_y_mide_lo_que_el_circulo()
        {
            var v = Redonda();
            Assert.AreEqual(2 * Mathf.PI * 10f, v.Largo, 0.3f);
            Assert.Less(Vector3.Distance(v.Pos(0), v.Pos(v.Largo)), 1e-3f, "al dar la vuelta vuelve al principio");
            Assert.Less(Vector3.Distance(v.Pos(-1f), v.Pos(v.Largo - 1f)), 1e-3f, "para atrás también");
            Assert.AreEqual(28 * 8, v.Tramos);
        }

        [Test]
        public void Pasa_por_las_marcas_y_no_se_va_de_la_curva()
        {
            var v = Redonda();
            Assert.Less(Vector3.Distance(v.Pos(0), new Vector3(0, 0, 10)), 1e-3f);
            for (float s = 0; s < v.Largo; s += 0.7f) Assert.AreEqual(10f, v.Pos(s).magnitude, 0.06f, "s = " + s);
        }

        [Test]
        public void La_direccion_es_tangente_y_de_largo_uno()
        {
            var v = Redonda();
            for (float s = 0; s < v.Largo; s += 1.3f)
            {
                var d = v.Dir(s); var p = v.Pos(s);
                Assert.AreEqual(1f, d.magnitude, 1e-3f);
                Assert.AreEqual(0f, Vector3.Dot(d, p.normalized), 0.03f, "perpendicular al radio");
            }
        }

        [Test]
        public void Encuentra_el_metro_mas_cercano_a_un_punto()
        {
            var v = Redonda();
            float s = 17.3f;
            var p = v.Pos(s);
            Assert.AreEqual(s, v.Cerca(p * 1.2f), 0.05f, "desde afuera");
            Assert.AreEqual(s, v.Cerca(p * 0.7f + Vector3.up * 3), 0.05f, "desde adentro y de arriba");
            Assert.AreEqual(2f, v.Distancia(p * 1.2f), 0.06f);
        }

        [Test]
        public void Una_via_sin_marcas_no_rompe_nada()
        {
            var v = new Via(new List<Vector3> { Vector3.one });
            Assert.AreEqual(0, v.Largo);
            Assert.AreEqual(Vector3.one, v.Pos(5));
            Assert.AreEqual(Vector3.forward, v.Dir(5));
            Assert.AreEqual(0, v.Cerca(Vector3.zero));
            Assert.AreEqual(0, v.Mod(3));
            Assert.AreEqual(0, new Via(null).Largo);
            Assert.AreEqual(0, new Carro().Tick(1, 1, 0));
        }

        [Test]
        public void Arriba_W_la_acelera_hasta_el_tope_y_S_la_frena_y_la_hace_ir_para_atras()
        {
            var c = new Carro(); float largo = 60f;
            Assert.IsTrue(c.Subir()); Assert.IsFalse(c.Subir(), "ya estás arriba");
            for (int i = 0; i < 300; i++) c.Tick(0.02f, 1, largo);
            Assert.AreEqual(Vagoneta.VelMax, c.v, 1e-3f);
            float v0 = c.v; c.Tick(0.1f, -1, largo);
            Assert.Less(c.v, v0);
            for (int i = 0; i < 400; i++) c.Tick(0.02f, -1, largo);
            Assert.AreEqual(-Vagoneta.VelMax, c.v, 1e-3f);
        }

        [Test]
        public void Sola_sigue_rodando_y_pierde_de_a_poco()
        {
            var c = new Carro { montado = true, v = 4f };
            float d = c.Tick(1f, 0, 60f);
            Assert.AreEqual(4f - Vagoneta.Roce, c.v, 1e-3f);
            Assert.Greater(d, 3f);
            Assert.AreEqual(d, c.s, 1e-3f);
        }

        [Test]
        public void Vacia_frena_sola_hasta_quedar_quieta()
        {
            var c = new Carro { montado = true, v = 5f };
            Assert.IsTrue(c.Bajar()); Assert.IsFalse(c.Bajar());
            for (int i = 0; i < 100; i++) c.Tick(0.02f, 1, 60f);   // el mando ya no cuenta
            Assert.AreEqual(0, c.v);
            float s = c.s; c.Tick(1, 0, 60f);
            Assert.AreEqual(s, c.s);
        }

        [Test]
        public void Da_la_vuelta_y_sigue_y_para_atras_tambien()
        {
            var c = new Carro { montado = true, v = 5f, s = 58f };
            c.Tick(1f, 1, 60f);
            Assert.Less(c.s, 10f); Assert.GreaterOrEqual(c.s, 0f);
            c.v = -6f; c.s = 1f; c.Tick(1f, -1, 60f);
            Assert.Greater(c.s, 50f); Assert.Less(c.s, 60f);
        }

        [Test]
        public void La_vagoneta_va_mas_rapido_que_a_pie()
        {
            Assert.Greater(Vagoneta.VelMax, 5f);
            Assert.Greater(Vagoneta.Freno, Vagoneta.Roce);
        }
    }
}
