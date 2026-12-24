using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // 12/12: cada empleado cierra a su manera (pedido del usuario: Canabbani de volea, un tenista que saca).
    public sealed class RemateTests
    {
        static int Quien(string nombre) => System.Array.FindIndex(Peones.Plantel, a => a.Nombre == nombre);

        [Test]
        public void Cada_uno_tiene_un_golpe_distinto()
        {
            var vistos = new HashSet<Golpe>();
            foreach (var a in Peones.Plantel) Assert.IsTrue(vistos.Add(a.Golpe), "golpe repetido: " + a.Golpe);
        }

        [TestCase("Chef Churri", Golpe.Triple)]
        [TestCase("Leo Pepsi", Golpe.TiroLibre)]
        [TestCase("Diego Porlán", Golpe.Bombazo)]
        [TestCase("Edinson Canabbani", Golpe.Volea)]
        [TestCase("Lebrote James", Golpe.Volcada)]
        [TestCase("Usain Bong", Golpe.Pique)]
        [TestCase("Novak Porrovic", Golpe.Saque)]
        public void El_golpe_de_cada_uno(string nombre, Golpe g)
        {
            int i = Quien(nombre);
            Assert.GreaterOrEqual(i, 0, nombre);
            Assert.AreEqual(g, Peones.GolpeDe(i));
        }

        [Test]
        public void El_tenista_es_el_septimo_y_el_mostrador_lo_vende()
        {
            Assert.AreEqual(6, Quien("Novak Porrovic"));
            var emp = System.Array.Find(Economy.Upgrades, u => u.Key == "emp");
            Assert.AreEqual(Peones.Plantel.Length, emp.Max);
            Assert.AreEqual(Peones.Plantel.Length, GameState.CuadrillaMax);
        }

        [Test]
        public void Curri_es_el_unico_que_tira_planta_por_planta()
        {
            for (int i = 0; i < Peones.Plantel.Length; i++)
                Assert.AreEqual(Peones.EsCurri(i) ? 1 : Peones.Carga, Peones.CargaDe(i), Peones.De(i).Nombre);
        }

        [Test]
        public void Los_que_patean_o_sacan_tiran_desde_lejos_y_los_otros_van_hasta_la_tolva()
        {
            Assert.IsTrue(float.IsPositiveInfinity(Peones.Alcance(Golpe.Triple)));
            Assert.AreEqual(0, Peones.Alcance(Golpe.Volcada));
            Assert.AreEqual(0, Peones.Alcance(Golpe.Pique));
            foreach (var g in new[] { Golpe.TiroLibre, Golpe.Bombazo, Golpe.Volea, Golpe.Saque })
            {
                Assert.Greater(Peones.Alcance(g), 6f, g.ToString());
                Assert.Less(Peones.Alcance(g), 40f, g.ToString());
                Assert.IsTrue(Peones.Tira(g), g.ToString());
            }
            Assert.IsFalse(Peones.Tira(Golpe.Volcada));
            Assert.IsFalse(Peones.Tira(Golpe.Pique));
            Assert.Greater(Peones.Alcance(Golpe.Saque), Peones.Alcance(Golpe.Volea));
        }

        [Test]
        public void La_volcada_y_el_pique_no_se_erran()
        {
            Assert.IsFalse(Peones.Erra(Golpe.Volcada, 0f));
            Assert.IsFalse(Peones.Erra(Golpe.Pique, 0f));
            Assert.IsTrue(Peones.Erra(Golpe.Saque, 0f));
            Assert.IsFalse(Peones.Erra(Golpe.Saque, 0.99f));
            Assert.AreEqual(Peones.Erra(0.01f), Peones.Erra(Golpe.Triple, 0.01f));
        }

        [Test]
        public void El_saque_y_la_volea_vuelan_mas_rapido_que_el_triple()
        {
            foreach (float d in new[] { 8f, 15f, 25f })
            {
                Assert.Less(Peones.VueloDe(Golpe.Saque, d), Peones.VueloDe(Golpe.Triple, d), "d=" + d);
                Assert.Less(Peones.VueloDe(Golpe.Volea, d), Peones.VueloDe(Golpe.Triple, d), "d=" + d);
            }
            Assert.AreEqual(Peones.Vuelo(12), Peones.VueloDe(Golpe.Triple, 12), 1e-5f);
            foreach (Golpe g in System.Enum.GetValues(typeof(Golpe)))
                Assert.LessOrEqual(Peones.VueloDe(g, 5), Peones.VueloDe(g, 30), g.ToString());
        }

        [Test]
        public void El_tiro_con_comba_igual_llega_al_aro()
        {
            var desde = new Vector3(-6, 0.2f, 10);
            var aro = new Vector3(4.4f, 1.35f, -7.8f);
            var extra = Peones.Comba(desde, aro, true);
            float t = Peones.VueloDe(Golpe.TiroLibre, Vector3.Distance(desde, aro));
            var v = Peones.Tiro(desde, aro, t, extra);
            var llega = Peones.Donde(desde, v, t, extra);
            Assert.Less(Vector3.Distance(llega, aro), 1e-3f);
            // y por el medio se abre: no va en línea recta
            var medio = Peones.Donde(desde, v, t / 2, extra);
            var recta = Vector3.Lerp(desde, aro, 0.5f); recta.y = medio.y;
            Assert.Greater(Vector3.Distance(medio, recta), 0.5f);
        }

        [Test]
        public void La_comba_es_de_costado_y_cambia_con_el_pie()
        {
            var desde = new Vector3(0, 0, 0); var aro = new Vector3(0, 1, 10);
            var zurda = Peones.Comba(desde, aro, true);
            var diestra = Peones.Comba(desde, aro, false);
            Assert.AreEqual(0, zurda.y, 1e-5f);
            Assert.AreEqual(0, Vector3.Dot(zurda, Vector3.forward), 1e-4f);
            Assert.AreEqual(Peones.CombaFuerza, zurda.magnitude, 1e-4f);
            Assert.Less(Vector3.Dot(zurda, diestra), 0);
        }

        [Test]
        public void Sin_extra_el_tiro_es_el_de_siempre()
        {
            var a = new Vector3(1, 2, 3); var b = new Vector3(9, 1, -4);
            Assert.Less(Vector3.Distance(Peones.Tiro(a, b, 1.1f), Peones.Tiro(a, b, 1.1f, Vector3.zero)), 1e-5f);
        }

        [Test]
        public void El_bamboleo_arranca_y_termina_en_cero()
        {
            Assert.AreEqual(0, Peones.Bamboleo(0, 1.2f, 0.5f), 1e-5f);
            Assert.AreEqual(0, Peones.Bamboleo(1.2f, 1.2f, 0.5f), 1e-4f);
            Assert.AreEqual(0, Peones.Bamboleo(3f, 1.2f, 0.5f), 1e-5f);
            Assert.AreEqual(0, Peones.Bamboleo(-1f, 1.2f, 0.5f), 1e-5f);
            float max = 0;
            for (float t = 0; t < 1.2f; t += 0.01f) max = Mathf.Max(max, Mathf.Abs(Peones.Bamboleo(t, 1.2f, 0.5f)));
            Assert.Greater(max, 0.3f);
            Assert.LessOrEqual(max, 0.5f + 1e-4f);
        }

        [Test]
        public void Un_tiro_rapido_no_atraviesa_la_tolva_sin_contar()
        {
            var aro = new Vector3(0, 1.4f, 0);
            // de un cuadro al siguiente pasó de largo, pero la cruzó
            Assert.IsTrue(Peones.Entra(new Vector3(-1, 1.4f, 0), new Vector3(1, 1.4f, 0), aro, 0.7f));
            Assert.IsTrue(Peones.Entra(new Vector3(0.2f, 1.5f, 0), new Vector3(0.2f, 1.5f, 0), aro, 0.7f));
            Assert.IsFalse(Peones.Entra(new Vector3(-1, 3f, 0), new Vector3(1, 3f, 0), aro, 0.7f));
            Assert.IsFalse(Peones.Entra(new Vector3(-3, 1.4f, 0), new Vector3(-2, 1.4f, 0), aro, 0.7f));
        }

        [Test]
        public void Cada_golpe_tiene_grito_festejo_y_errado()
        {
            foreach (Golpe g in System.Enum.GetValues(typeof(Golpe)))
                for (float r = 0; r < 1f; r += 0.07f)
                {
                    Assert.IsNotEmpty(Peones.Grito(g, 15f), g.ToString());
                    Assert.IsNotEmpty(Peones.Festejo(g, r), g.ToString());
                    Assert.IsNotEmpty(Peones.Errado(g, r), g.ToString());
                }
            Assert.AreEqual(Peones.Grito(25f), Peones.Grito(Golpe.Triple, 25f));
        }

        [Test]
        public void Una_partida_de_seis_empleados_suma_el_lugar_del_septimo()
        {
            var viejo = new GameState();
            viejo.corralDe = new[] { 2, -1, -1, -1, -1, -1 };
            viejo.ritmo = new[] { 1, 0, 0, 0, 0, 3 };
            viejo.hecho = new float[] { 5, 0, 0, 0, 0, 0 };
            var s = GameState.FromJson(JsonUtility.ToJson(viejo));
            Assert.AreEqual(7, s.zonaDe.Length);
            Assert.IsTrue(Peones.Marcado(s, 0, 2), "el corral fijo de antes pasa a ser su zona");
            Assert.AreEqual(0, s.zonaDe[6]);
            Assert.AreEqual(3, s.ritmo[5]);
            Assert.AreEqual(0, s.ritmo[6]);
            Assert.AreEqual(5, s.hecho[0], 1e-5f);
            Assert.AreEqual(0, new GameState().zonaDe[6]);
        }
    }
}
