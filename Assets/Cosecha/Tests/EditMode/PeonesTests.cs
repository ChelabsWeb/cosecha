using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    public class PeonesTests
    {
        static Peones.Cand C(float x, float z, float valor = 1, bool lista = true, bool libre = true) =>
            new Peones.Cand { x = x, z = z, valor = valor, lista = lista, libre = libre };

        [Test]
        public void Elegir_sin_plantas_maduras_devuelve_menos_uno()
        {
            Assert.AreEqual(-1, Peones.Elegir(new List<Peones.Cand>(), 0, 0));
            Assert.AreEqual(-1, Peones.Elegir(new[] { C(1, 1, lista: false), C(2, 2, libre: false) }, 0, 0));
        }

        [Test]
        public void Elegir_va_a_la_mas_cercana_si_pagan_lo_mismo()
        {
            var c = new[] { C(10, 0), C(2, 0), C(-6, 0) };
            Assert.AreEqual(1, Peones.Elegir(c, 0, 0));
        }

        [Test]
        public void Elegir_camina_un_poco_mas_por_una_raza_que_paga_mucho_mas()
        {
            var c = new[] { C(2, 0, valor: 1), C(6, 0, valor: 5) };
            Assert.AreEqual(1, Peones.Elegir(c, 0, 0));
        }

        [Test]
        public void Elegir_saltea_las_que_tiene_otro()
        {
            var c = new[] { C(1, 0, libre: false), C(5, 0) };
            Assert.AreEqual(1, Peones.Elegir(c, 0, 0));
        }

        [Test]
        public void El_tiro_de_Curri_cae_justo_en_la_tolva()
        {
            var desde = new Vector3(-12, 2.1f, 8); var aro = new Vector3(4.4f, 1.35f, -7.8f);
            foreach (float t in new[] { 0.7f, 1.1f, 1.7f })
            {
                var v = Peones.Tiro(desde, aro, t);
                var llega = Peones.Donde(desde, v, t);
                Assert.That(Vector3.Distance(llega, aro), Is.LessThan(1e-3f), $"t = {t}");
                Assert.Greater(v.y, 0, "sale para arriba, en arco");
            }
        }

        [Test]
        public void El_arco_sube_por_encima_de_los_dos_extremos()
        {
            var desde = new Vector3(0, 2, 0); var aro = new Vector3(20, 1.4f, 0);
            float t = Peones.Vuelo(20);
            var v = Peones.Tiro(desde, aro, t);
            var medio = Peones.Donde(desde, v, t / 2);
            Assert.Greater(medio.y, 3.5f);
        }

        [Test]
        public void Los_tiros_largos_vuelan_mas_tiempo_pero_con_tope()
        {
            Assert.Less(Peones.Vuelo(5), Peones.Vuelo(20));
            Assert.AreEqual(0.7f, Peones.Vuelo(0), 1e-5f);
            Assert.AreEqual(1.7f, Peones.Vuelo(500), 1e-5f);
        }

        [TestCase(4f, "Bandeja"), TestCase(12f, "¡De tres!"), TestCase(21.9f, "¡De tres!"), TestCase(22f, "¡Desde la mitad de la cancha!")]
        public void El_grito_depende_de_la_distancia(float d, string esperado) => Assert.AreEqual(esperado, Peones.Grito(d));

        [Test]
        public void Curri_erra_poco()
        {
            Assert.IsTrue(Peones.Erra(0f));
            Assert.IsFalse(Peones.Erra(Peones.Ladrillo));
            Assert.IsFalse(Peones.Erra(0.99f));
            Assert.Less(Peones.Ladrillo, 0.15f);
        }

        [Test]
        public void Festejos_y_errados_nunca_se_salen_de_la_lista()
        {
            foreach (float r in new[] { 0f, 0.5f, 0.999f, 1f })
            {
                Assert.IsNotEmpty(Peones.Festejo(r));
                Assert.IsNotEmpty(Peones.Errado(r));
            }
        }

        [Test]
        public void Desde_la_mitad_de_la_cancha_Curri_siempre_manda_a_dormir()
        {
            for (float r = 0; r < 1f; r += 0.05f)
            {
                Assert.AreEqual(Peones.NocheNoche, Peones.FestejoCurri(Peones.MitadDeCancha, r));
                Assert.IsTrue(Peones.Duerme(Peones.FestejoCurri(Peones.MitadDeCancha + 10, r)));
            }
        }

        [Test]
        public void De_mas_cerca_Curri_manda_a_dormir_una_de_cada_cinco()
        {
            int duerme = 0, n = 1000;
            for (int i = 0; i < n; i++) if (Peones.Duerme(Peones.FestejoCurri(Peones.Triple, (i + 0.5f) / n))) duerme++;
            Assert.AreEqual(n / 5, duerme);
            Assert.IsFalse(Peones.Duerme("Splash"));
            Assert.IsFalse(Peones.Duerme(null));
        }

        [Test]
        public void El_brinco_de_la_valla_sale_del_piso_llega_arriba_a_la_mitad_y_vuelve_al_piso()
        {
            Assert.AreEqual(0f, Peones.Brinco(0));
            Assert.AreEqual(0f, Peones.Brinco(-1));
            Assert.AreEqual(Peones.BrincoAlto, Peones.Brinco(Peones.BrincoDura / 2), 1e-4f);
            Assert.AreEqual(0f, Peones.Brinco(Peones.BrincoDura));
            Assert.AreEqual(0f, Peones.Brinco(Peones.BrincoDura + 1));
            for (float t = 0.02f; t < Peones.BrincoDura - 0.01f; t += 0.05f)
            {
                Assert.Greater(Peones.Brinco(t), 0f);
                Assert.LessOrEqual(Peones.Brinco(t), Peones.BrincoAlto + 1e-4f);
            }
        }

        [Test]
        public void Cada_nivel_contrata_a_uno_con_nombre_propio()
        {
            var s = new GameState();
            Assert.AreEqual(0, Peones.Cuantos(s));
            s.SetLv("emp", 3);
            Assert.AreEqual(3, Peones.Cuantos(s));
            s.SetLv("emp", 99);
            Assert.AreEqual(Peones.Plantel.Length, Peones.Cuantos(s));
            var nombres = new HashSet<string>();
            foreach (var a in Peones.Plantel) Assert.IsTrue(nombres.Add(a.Nombre), a.Nombre);
            Assert.AreEqual(Economy.Upgrades[System.Array.FindIndex(Economy.Upgrades, u => u.Key == "emp")].Max, Peones.Plantel.Length);
        }

        [Test]
        public void De_da_la_vuelta_con_cualquier_indice()
        {
            Assert.AreEqual(Peones.Plantel[0].Nombre, Peones.De(Peones.Plantel.Length).Nombre);
            Assert.AreEqual(Peones.Plantel[Peones.Plantel.Length - 1].Nombre, Peones.De(-1).Nombre);
        }

        [Test]
        public void Una_planta_de_peon_paga_el_rinde_y_el_dorado()
        {
            var s = new GameState();
            float una = Economy.ValorCogollo(s, 0);
            Assert.AreEqual(una * Economy.YieldP(0), Peones.ValorPlanta(s, 0, false), 1e-4f);
            Assert.AreEqual(una * Economy.YieldP(0) * Economy.GoldMult, Peones.ValorPlanta(s, 0, true), 1e-4f);
            s.SetLv("rinde", 2);
            Assert.AreEqual(una * Economy.YieldP(2), Peones.ValorPlanta(s, 0, false), 1e-4f);
        }
    }
}
