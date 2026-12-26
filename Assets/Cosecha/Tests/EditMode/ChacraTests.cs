using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // Línea chacra (25/12/26): corrales grandes. El dibujo por tandas y el manojo de los empleados.
    public sealed class ChacraTests
    {
        // ---------- niveles de detalle ----------
        [Test]
        public void De_cerca_va_la_malla_entera_y_cada_tramo_baja_un_nivel()
        {
            Assert.AreEqual(0, CampoGpu.Nivel(0));
            Assert.AreEqual(0, CampoGpu.Nivel(CampoGpu.Lejos[0] - 0.01f));
            for (int i = 0; i < CampoGpu.Lejos.Length; i++)
            {
                Assert.AreEqual(i + 1, CampoGpu.Nivel(CampoGpu.Lejos[i]), $"a {CampoGpu.Lejos[i]} m");
                if (i > 0) Assert.Greater(CampoGpu.Lejos[i], CampoGpu.Lejos[i - 1]);
            }
            Assert.AreEqual(CampoGpu.Niveles - 1, CampoGpu.Nivel(500));
        }

        // 26/12: con 1.536 plantas, las de lejos se mueven cada varios cuadros.
        [Test]
        public void Las_plantas_de_cerca_se_mueven_en_cada_cuadro_y_las_de_lejos_cada_tanto()
        {
            Assert.AreEqual(1, CampoGpu.CadaCuantos(0));
            Assert.Greater(CampoGpu.CercaTodo, Economy.AlcCiclon.R + 2, "todo lo que se puede apuntar se mueve siempre");
            int antes = 0;
            foreach (float d in new[] { 1f, CampoGpu.CercaTodo + 1, CampoGpu.CercaMedio + 1 })
            {
                int n = CampoGpu.CadaCuantos(d);
                Assert.Greater(n, antes); antes = n;
            }
            Assert.LessOrEqual(antes, 8, "a 60 cuadros por segundo, por lo menos siete veces por segundo");
        }

        [Test]
        public void El_nivel_no_se_pasa_de_los_que_trae_la_malla()
        {
            Assert.AreEqual(0, CampoGpu.NivelDe(3, 0), "una malla sin niveles");
            Assert.AreEqual(0, CampoGpu.NivelDe(3, 1));
            Assert.AreEqual(2, CampoGpu.NivelDe(2, 5));
            Assert.AreEqual(4, CampoGpu.NivelDe(7, 5));
            Assert.AreEqual(0, CampoGpu.NivelDe(-1, 5));
        }

        [Test]
        public void La_sombra_llega_mas_lejos_que_la_malla_entera_y_usa_una_mas_simple()
        {
            Assert.Greater(CampoGpu.SombraHasta, CampoGpu.Lejos[0]);
            Assert.GreaterOrEqual(CampoGpu.SombraBaja, 1);
            Assert.Less(CampoGpu.BajoTierra, 0);
        }

        [Test]
        public void Solo_se_dibuja_lo_que_toca_el_volumen_de_la_camara()
        {
            // un cubo de 10 m: planos mirando hacia adentro
            var planos = new[]
            {
                new Plane(Vector3.right, new Vector3(-5, 0, 0)), new Plane(Vector3.left, new Vector3(5, 0, 0)),
                new Plane(Vector3.up, new Vector3(0, -5, 0)), new Plane(Vector3.down, new Vector3(0, 5, 0)),
                new Plane(Vector3.forward, new Vector3(0, 0, -5)), new Plane(Vector3.back, new Vector3(0, 0, 5)),
            };
            Assert.IsTrue(CampoGpu.Visible(planos, Vector3.zero, 1));
            Assert.IsTrue(CampoGpu.Visible(planos, new Vector3(6, 0, 0), 1.5f), "asoma por el borde");
            Assert.IsFalse(CampoGpu.Visible(planos, new Vector3(7, 0, 0), 1.5f));
            Assert.IsFalse(CampoGpu.Visible(planos, new Vector3(0, 0, -9), 1.5f), "detrás de la cámara");
        }

        // ---------- el manojo de los empleados ----------
        static List<Peones.Cand> Corral(int corral, int n, bool lista = true)
        {
            var l = new List<Peones.Cand>();
            for (int k = 0; k < n; k++)
            {
                var q = Corrales.Planta(corral, k);
                l.Add(new Peones.Cand { x = q.x, z = q.y, lista = lista, libre = true, corral = corral, valor = 1 });
            }
            return l;
        }

        [Test]
        public void El_canasto_lleva_tres_paradas_y_el_manojo_entra_en_lo_que_alcanza()
        {
            Assert.LessOrEqual(Peones.Manojo, 9, "su planta y las ocho de alrededor");
            Assert.GreaterOrEqual(Peones.Manojo, 8);
            Assert.AreEqual(3 * Peones.Manojo, Peones.Carga);
            Assert.Greater(Peones.RadioManojo, Corrales.Paso * 1.42f, "llega a las de la diagonal");
            Assert.Less(Peones.RadioManojo, Corrales.Paso * 2, "no a las de dos surcos más allá");
        }

        [Test]
        public void El_manojo_son_las_maduras_libres_mas_cercanas_del_mismo_corral()
        {
            var c = Corral(0, Corrales.Plantas);
            int centro = Corrales.PorFila + 3;          // segunda fila, lejos de la valla
            var v = new List<int>();
            Peones.Vecinas(c, centro, Peones.Manojo - 1, Peones.RadioManojo, v);
            Assert.AreEqual(Peones.Manojo - 1, v.Count);
            CollectionAssert.DoesNotContain(v, centro);
            float antes = 0;
            foreach (int i in v)
            {
                float d = new Vector2(c[i].x - c[centro].x, c[i].z - c[centro].z).magnitude;
                Assert.LessOrEqual(d, Peones.RadioManojo);
                Assert.GreaterOrEqual(d, antes - 1e-4f, "de la más cercana a la más lejana");
                antes = d;
            }
            Assert.AreEqual(Corrales.Paso, new Vector2(c[v[0]].x - c[centro].x, c[v[0]].z - c[centro].z).magnitude, 1e-3f, "primero las pegadas");
        }

        [Test]
        public void El_manojo_no_toma_verdes_ni_ocupadas_ni_de_otro_corral()
        {
            var c = Corral(0, Corrales.Plantas);
            int centro = Corrales.PorFila + 3;
            for (int i = 0; i < c.Count; i++)
            {
                var x = c[i];
                if (i == centro + 1) x.lista = false;                 // verde
                if (i == centro - 1) x.libre = false;                 // la tiene otro
                if (i == centro + Corrales.PorFila) x.corral = 1;     // de otro corral
                c[i] = x;
            }
            var v = new List<int>();
            Peones.Vecinas(c, centro, 8, Peones.RadioManojo, v);
            CollectionAssert.DoesNotContain(v, centro + 1);
            CollectionAssert.DoesNotContain(v, centro - 1);
            CollectionAssert.DoesNotContain(v, centro + Corrales.PorFila);
            Assert.AreEqual(5, v.Count, "de las ocho de alrededor quedan cinco");
        }

        [Test]
        public void Sin_vecinas_maduras_el_manojo_es_la_planta_sola()
        {
            var c = Corral(0, Corrales.Plantas, lista: false);
            var v = new List<int> { 99 };
            Peones.Vecinas(c, 5, Peones.Manojo - 1, Peones.RadioManojo, v);
            Assert.AreEqual(0, v.Count);
            Peones.Vecinas(c, -1, 3, Peones.RadioManojo, v); Assert.AreEqual(0, v.Count);
            Peones.Vecinas(c, 5, 0, Peones.RadioManojo, v); Assert.AreEqual(0, v.Count);
        }
    }
}
