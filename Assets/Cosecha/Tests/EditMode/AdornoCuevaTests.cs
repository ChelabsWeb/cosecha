// Línea cueva (vuelta 2): el adorno de abajo que se mueve y el piso repintado (Goteras.cs, Murcielagos.cs,
// CuevaAdorno.cs). Nada de esto toca la plata: se prueba que se porte bien y que no estorbe.
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    public class AdornoCuevaTests
    {
        // ---------- goteras ----------
        [Test]
        public void La_gota_espera_cae_y_pega_una_sola_vez()
        {
            var g = new Gotera(4.9f, 0.5f);
            Assert.IsFalse(g.EnElAire);
            int pegadas = 0; float t = 0, tSuelta = -1, tPega = -1;
            while (t < 12f && pegadas == 0)
            {
                bool antes = g.EnElAire;
                if (g.Tick(0.02f, 0.5f)) { pegadas++; tPega = t; }
                if (!antes && g.EnElAire) tSuelta = t;
                t += 0.02f;
            }
            Assert.AreEqual(1, pegadas);
            Assert.GreaterOrEqual(tSuelta, 0);
            Assert.AreEqual(Goteras.Dura(4.9f), tPega - tSuelta, 0.05f, "cae lo que tarda en caer 4,9 m: un segundo");
            Assert.AreEqual(1f, Goteras.Dura(4.9f), 0.01f);
            Assert.IsFalse(g.EnElAire, "después de pegar vuelve a colgar");
            Assert.That(g.Espera, Is.InRange(Goteras.EsperaMin, Goteras.EsperaMax));
        }

        [Test]
        public void La_gota_nunca_baja_mas_que_el_alto()
        {
            var g = new Gotera(3f, 0f);
            for (int i = 0; i < 2000; i++)
            {
                g.Tick(0.013f, (i % 10) / 10f);
                Assert.That(g.Caida, Is.InRange(0f, 3f));
            }
        }

        [Test]
        public void La_gota_se_oye_fuerte_al_lado_y_nada_de_lejos()
        {
            Assert.AreEqual(1f, Goteras.Volumen(0), 1e-4f);
            Assert.Greater(Goteras.Volumen(2f), Goteras.Volumen(8f));
            Assert.AreEqual(0f, Goteras.Volumen(Goteras.Oye), 1e-4f);
            Assert.AreEqual(0f, Goteras.Volumen(60f), 1e-4f);
            Assert.Less(Goteras.Oye, Cueva.HondoHongos - Cueva.Hondo, "desde una galería no se oyen las gotas de la otra");
            Assert.Less(Goteras.Despierta, Cueva.HondoHongos - Cueva.Hondo, "ni se mueven las de la otra galería");
        }

        // ---------- murciélagos ----------
        static Murcielago Bicho(float demora = 0) => new Murcielago(new Vector3(0, 6, 0), new Vector3(0, 4, 0), 2.4f, 1.3f, demora);

        [Test]
        public void Sin_nadie_cerca_el_murcielago_no_se_mueve()
        {
            var b = Bicho();
            for (int i = 0; i < 500; i++) Assert.IsFalse(b.Tick(0.02f, false));
            Assert.AreEqual(global::Cosecha.Bicho.Colgado, b.Estado);
            Assert.AreEqual(b.percha, b.Pos);
        }

        [Test]
        public void Se_asusta_da_vueltas_y_vuelve_a_colgarse_en_su_lugar()
        {
            var b = Bicho(0.3f);
            int salidas = 0; bool volo = false; float t = 0;
            // pasás por debajo dos segundos y seguís de largo
            while (t < 30f)
            {
                if (b.Tick(0.02f, t < 2f)) salidas++;
                if (b.Estado == global::Cosecha.Bicho.Volando) volo = true;
                t += 0.02f;
                if (volo && b.Estado == global::Cosecha.Bicho.Colgado) break;
            }
            Assert.AreEqual(1, salidas, "avisa una sola vez que se soltó");
            Assert.IsTrue(volo);
            Assert.AreEqual(global::Cosecha.Bicho.Colgado, b.Estado);
            Assert.AreEqual(b.percha, b.Pos);
            Assert.That(t, Is.InRange(Murcielagos.Vuelo, Murcielagos.Vuelo + Murcielagos.Salida + Murcielagos.Vuelta + 1f));
        }

        [Test]
        public void El_vuelo_no_pega_saltos_ni_se_sale_de_su_ronda()
        {
            var b = Bicho(0.2f);
            var antes = b.Pos; float t = 0;
            while (t < 25f)
            {
                b.Tick(0.02f, t < 9f);
                Assert.Less(Vector3.Distance(antes, b.Pos), 0.35f, $"a los {t:0.00} s pegó un salto");
                Assert.LessOrEqual(b.Pos.y, b.percha.y + 0.01f, "nunca más alto que el techo del que cuelga");
                Assert.GreaterOrEqual(b.Pos.y, b.centro.y - Murcielagos.Baja - 0.01f, "nunca más bajo que la ronda");
                float dx = b.Pos.x - b.centro.x, dz = b.Pos.z - b.centro.z;
                Assert.LessOrEqual(Mathf.Sqrt(dx * dx + dz * dz), b.radio + 0.01f, "nunca más lejos que su radio");
                antes = b.Pos; t += 0.02f;
            }
        }

        [Test]
        public void Si_te_quedas_abajo_igual_se_cansan_y_no_vuelven_a_salir_enseguida()
        {
            var b = Bicho();
            float t = 0; int salidas = 0; float tVuelve = -1;
            while (t < Murcielagos.VueloMax + Murcielagos.Vuelta + Murcielagos.Calma - 0.5f)
            {
                if (b.Tick(0.02f, true)) salidas++;
                if (tVuelve < 0 && salidas == 1 && b.Estado == global::Cosecha.Bicho.Colgado && t > 1f) tVuelve = t;
                t += 0.02f;
            }
            Assert.Greater(tVuelve, Murcielagos.VueloMax, "con vos abajo aguantan hasta el tope");
            Assert.AreEqual(1, salidas, "recién colgados tienen un rato de calma");
        }

        [Test]
        public void El_susto_mira_de_arriba_y_no_cruza_de_una_galeria_a_la_otra()
        {
            var percha = new Vector3(10, -54, 20);
            Assert.IsTrue(Murcielagos.Asusta(percha, new Vector3(12, -60, 21)));
            Assert.IsFalse(Murcielagos.Asusta(percha, new Vector3(10 + Murcielagos.Susto + 0.1f, -60, 20)));
            Assert.IsFalse(Murcielagos.Asusta(percha, new Vector3(10, -95, 20)), "el que anda por los hongos no asusta a los de las macetas");
            Assert.IsFalse(Murcielagos.Asusta(percha, new Vector3(10, 0, 20)), "ni el que anda por la chacra");
        }

        [Test]
        public void Espantar_los_larga_aunque_no_haya_nadie()
        {
            var b = Bicho();
            b.Espantar();
            b.Tick(0.02f, false); b.Tick(0.02f, false);
            Assert.AreNotEqual(global::Cosecha.Bicho.Colgado, b.Estado);
        }

        // ---------- el piso ----------
        [Test]
        public void El_tinte_no_cambia_nada_si_no_hay_nada_y_oscurece_lo_pisado_y_mas_lo_mojado()
        {
            var c = new Color(0.58f, 0.47f, 0.36f, 1f);
            var igual = CuevaAdorno.Tinte(c, 0, 0, 0);
            Assert.AreEqual(c.r, igual.r, 1e-5f); Assert.AreEqual(c.g, igual.g, 1e-5f); Assert.AreEqual(c.b, igual.b, 1e-5f);
            var pisado = CuevaAdorno.Tinte(c, 1, 0, 0); var mojado = CuevaAdorno.Tinte(c, 0, 1, 0);
            Assert.Less(pisado.r, c.r); Assert.Less(pisado.g, c.g); Assert.Less(pisado.b, c.b);
            Assert.Less(mojado.r + mojado.g + mojado.b, pisado.r + pisado.g + pisado.b, "lo mojado es más oscuro que lo pisado");
            Assert.Greater(mojado.b / mojado.r, c.b / c.r, "y más frío");
            var claro = CuevaAdorno.Tinte(c, 0, 0, 1); var oscuro = CuevaAdorno.Tinte(c, 0, 0, -1);
            Assert.Greater(claro.r, c.r); Assert.Less(oscuro.r, c.r);
            var tope = CuevaAdorno.Tinte(Color.white, -3, 9, 5);
            Assert.That(tope.r, Is.InRange(0f, 1f)); Assert.That(tope.g, Is.InRange(0f, 1f)); Assert.That(tope.b, Is.InRange(0f, 1f));
        }

        [Test]
        public void Los_senderos_de_las_macetas_pasan_por_donde_se_camina()
        {
            Assert.Greater(CuevaAdorno.PisadoMacetas(0.3f, 6.8f), 0.9f, "el paso de la parada");
            Assert.Greater(CuevaAdorno.PisadoMacetas(7.5f, 21f - CuevaAdorno.RondaAdentro), 0.9f, "la vuelta a la columna");
            Assert.Greater(CuevaAdorno.PisadoMacetas(7.5f, 21f - 6.6f), 0.9f, "el pasillo entre dos grupos (a 270°)");
            // el medio de cada grupo de macetas (a 0°, 60°, 120°... de la columna, a 6,6 m) no es sendero
            for (int g = 0; g < Macetas.Grupos; g++)
            {
                float a = g * 60f * Mathf.Deg2Rad;
                Assert.Less(CuevaAdorno.PisadoMacetas(7.5f + Mathf.Cos(a) * 6.6f, 21f + Mathf.Sin(a) * 6.6f), 0.05f, $"el grupo a {g * 60}°");
            }
            Assert.Less(CuevaAdorno.PisadoMacetas(19f, 31f), 0.05f, "un rincón contra la pared");
        }

        [Test]
        public void Los_senderos_de_los_hongos_van_por_los_pasillos_y_no_por_los_canteros()
        {
            Assert.Greater(CuevaAdorno.PisadoHongos(8f, 18f), 0.9f, "el pasillo del medio");
            Assert.Greater(CuevaAdorno.PisadoHongos(3.25f, 14f), 0.9f, "el que cruza entre dos zonas");
            Assert.Less(CuevaAdorno.PisadoHongos(8f, 13.6f), 0.05f, "el medio de una zona de canteros");
            Assert.Less(CuevaAdorno.PisadoHongos(-9f, 30f), 0.05f);
        }

        [Test]
        public void Los_charcos_nuevos_no_caen_en_la_via_ni_en_las_macetas_ni_en_los_senderos()
        {
            foreach (var c in CuevaAdorno.CharcosMacetas)
            {
                float dx = c.x - CuevaAdorno.Salon.x, dz = c.y - CuevaAdorno.Salon.y;
                // la vía es un óvalo de 10 × 11 m (hasta 3,5 % más): el charco entero queda por afuera
                float k = Mathf.Sqrt(dx * dx / (10f * 10f) + dz * dz / (11f * 11f));
                Assert.Greater(k * 10f - 0.9f * c.z, 10f * 1.035f + 0.6f, $"el charco de ({c.x}, {c.y}) pisa la vía");
                Assert.Less(CuevaAdorno.PisadoMacetas(c.x, c.y), 0.05f, $"el charco de ({c.x}, {c.y}) quedó en un sendero");
                Assert.AreEqual(1f, CuevaAdorno.MojadoEn(c.x, c.y, CuevaAdorno.CharcosMacetas), 1e-4f);
            }
            foreach (var c in CuevaAdorno.CharcosHongos)
            {
                Assert.Less(CuevaAdorno.PisadoHongos(c.x, c.y), 0.05f);
                Assert.IsTrue(c.y < 13.6f - 2.3f - 1.2f, "antes de la primera fila de canteros");
            }
            Assert.AreEqual(0f, CuevaAdorno.MojadoEn(7.5f, 21f, CuevaAdorno.CharcosMacetas), 1e-4f, "en el medio del salón está seco");
        }

        [Test]
        public void Las_colonias_tienen_bichos_y_no_son_una_plaga()
        {
            int n = 0;
            foreach (var c in CuevaAdorno.ColoniasMacetas) { Assert.That(c.z, Is.InRange(3f, 7f)); n += (int)c.z; }
            foreach (var c in CuevaAdorno.ColoniasHongos) { Assert.That(c.z, Is.InRange(3f, 7f)); n += (int)c.z; }
            Assert.That(n, Is.InRange(12, 30), "entre las dos galerías");
        }
    }
}
