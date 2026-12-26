using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    public class EntradasTests
    {
        static GameState Con(params int[] plantas)
        {
            var s = new GameState();
            for (int c = 0; c < Razas.Count; c++) s.plantas[c] = c < plantas.Length ? plantas[c] : 0;
            return s;
        }

        // ---------- el pizarrón ----------
        [Test]
        public void Abierto_dice_cuantas_plantas_hay()
        {
            Assert.AreEqual(("Plantas", $"128 de {Economy.PlantasMax}"), Entradas.Pizarra(Con(128), 0));
        }

        [Test]
        public void Lleno_lo_dice()
        {
            Assert.AreEqual(("Corral lleno", Economy.PlantasMax + " plantas"), Entradas.Pizarra(Con(Economy.PlantasMax), 0));
        }

        [Test]
        public void Cerrado_y_a_la_venta_dice_el_mismo_precio_que_se_cobra()
        {
            for (int c = 1; c < Razas.Count; c++)
            {
                var plantas = new int[c]; for (int i = 0; i < c; i++) plantas[i] = Economy.PlantasNuevo;
                var s = Con(plantas); s.money = 1e9f;
                Economy.CanBuy(s, Economy.KeyCorral(c), out float cobra, out _);
                Assert.AreEqual(("Se abre con", Economy.Money(cobra)), Entradas.Pizarra(s, c), $"corral {c + 1}");
            }
        }

        [Test]
        public void Si_todavia_no_se_vende_dice_cual_va_antes()
        {
            Assert.AreEqual(("Primero abrí", Razas.Nombres[3]), Entradas.Pizarra(Con(128), 4));
        }

        // ---------- el portón ----------
        [Test]
        public void El_porton_espera_a_que_se_cierre_la_tarjeta_y_despues_abre_entero()
        {
            Assert.AreEqual(0, Entradas.Mover(0, Entradas.Abierta, 0.02f, true));
            float a = 0, seg = 0;
            while (Mathf.Abs(a - Entradas.Abierta) > 0.05f && seg < 5) { float b = Entradas.Mover(a, Entradas.Abierta, 0.02f, false); Assert.Greater(b, a); a = b; seg += 0.02f; }
            Assert.Less(seg, 2.5f, "abre en un rato corto");
            Assert.AreEqual(a, Entradas.Mover(a, Entradas.Abierta, 0.02f, false), "al llegar se queda quieto");
        }

        [Test]
        public void Cerradas_las_dos_hojas_se_juntan_en_el_medio_sin_pisarse()
        {
            for (int c = 0; c < Razas.Count; c++)
            {
                float t = Corrales.Tranquera(c).y;
                float a = Entradas.Punta(c, 0, 0).y, b = Entradas.Punta(c, 1, 0).y;
                Assert.Greater(a, t, $"corral {c + 1}: la del fondo no pasa del medio");
                Assert.Less(b, t, $"corral {c + 1}: la del club tampoco");
                Assert.Less(a - b, 0.15f, $"corral {c + 1}: no queda un agujero");
            }
        }

        [Test]
        public void Abiertas_quedan_adentro_contra_la_valla_y_sin_tocar_las_plantas()
        {
            for (int c = 0; c < Razas.Count; c++)
                for (int h = 0; h < Entradas.Hojas; h++)
                {
                    var p = Entradas.Punta(c, h, Entradas.Abierta); var t = Corrales.Tranquera(c);
                    Assert.AreEqual(c, Corrales.En(p), $"corral {c + 1}, hoja {h}: del lado de adentro");
                    Assert.Greater(Mathf.Abs(p.y - t.y), Corrales.Hueco / 2, $"corral {c + 1}, hoja {h}: deja libre el paso");
                    Assert.Less(Mathf.Abs(p.x - t.x), Corrales.Margen, $"corral {c + 1}, hoja {h}: antes de la primera planta");
                }
        }

        [Test]
        public void El_porton_deja_pasar_al_cuatri()
        {
            Assert.GreaterOrEqual(Corrales.Hueco, 3f);
            Assert.Greater(Corrales.Pilar, Corrales.Hueco / 2);
        }

        [Test]
        public void El_pizarron_y_la_boca_del_cano_no_se_meten_en_los_pilares()
        {
            const float pilar = 0.36f, medioPizarron = 0.78f, medioBoca = 0.38f;
            for (int c = 0; c < Razas.Count; c++)
            {
                float t = Corrales.Tranquera(c).y;
                Assert.Greater(t - Corrales.Cartel(c).y - medioPizarron, Corrales.Pilar + pilar, $"corral {c + 1}: pizarrón");
                Assert.Greater(Cano.Lugar(c).y - t - medioBoca, Corrales.Pilar + pilar - 0.05f, $"corral {c + 1}: boca");
            }
        }
    }
}
