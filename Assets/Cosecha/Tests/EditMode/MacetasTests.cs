using NUnit.Framework;

namespace Cosecha.Tests
{
    // 16/12: la cueva, tandas 2 y 3 (CAPITULO2.md): macetas bajo lámparas y el montacargas como tolva.
    public sealed class MacetasTests
    {
        static GameState Rico(float plata = 1e9f)
        {
            var s = new GameState { money = plata };
            for (int c = 0; c < Razas.Count; c++) s.plantas[c] = 4;
            return s;
        }

        // ───────── grupos y luz ─────────

        [Test] public void El_aviso_de_llegada_no_pide_lamparas_si_ya_hay_una()
        {
            var s = new GameState();
            StringAssert.Contains("esperan sus lámparas", Macetas.AvisoLlegada(s));
            s.SetLv(Macetas.KeyLuz(0), 1);
            StringAssert.DoesNotContain("lámparas", Macetas.AvisoLlegada(s));
        }

        [Test]
        public void Noventa_y_seis_macetas_en_seis_grupos_de_dieciseis()
        {
            Assert.AreEqual(6, Macetas.Grupos);
            Assert.AreEqual(16, Macetas.PorGrupo);
            Assert.AreEqual(96, Macetas.Total);
            Assert.GreaterOrEqual(Macetas.Total, 60, "el pedido: por lo menos sesenta");
            Assert.AreEqual(0, Macetas.Grupo(0));
            Assert.AreEqual(0, Macetas.Grupo(15));
            Assert.AreEqual(1, Macetas.Grupo(16));
            Assert.AreEqual(5, Macetas.Grupo(95));
            Assert.AreEqual(5, Macetas.Grupo(400), "fuera de rango, el último");
        }

        [Test]
        public void Cada_grupo_tiene_sus_precios_y_el_siguiente_sale_mas_caro()
        {
            var s = Rico();
            float antes = 0;
            for (int g = 0; g < Macetas.Grupos; g++)
            {
                Assert.IsTrue(Macetas.CanBuy(s, Macetas.KeyLuz(g), out float c, out _), $"grupo {g + 1}");
                Assert.Greater(c, antes, $"grupo {g + 1}");
                antes = c;
                for (int l = 0; l < Macetas.LuzMax; l++) Assert.IsTrue(Macetas.TryBuy(s, Macetas.KeyLuz(g)), $"grupo {g + 1}, nivel {l + 1}");
            }
            for (int g = 0; g < Macetas.Grupos; g++) Assert.AreEqual(Macetas.LuzMax, Macetas.Luz(s, g));
        }

        [Test]
        public void La_tarjeta_de_la_lampara_dice_cuantas_macetas_prende()
        {
            StringAssert.Contains(Macetas.PorGrupo + " macetas", Macetas.Efecto(new GameState(), Macetas.KeyLuz(0)));
        }

        [Test]
        public void Sin_lampara_no_crece_nada()
        {
            var s = Rico();
            for (int g = 0; g < Macetas.Grupos; g++)
            {
                Assert.IsFalse(Macetas.Activa(s, g));
                Assert.IsTrue(float.IsPositiveInfinity(Macetas.Rebrote(s, g)));
            }
        }

        [Test]
        public void La_primera_lampara_arranca_con_la_raza_de_cueva_mas_cara_abierta()
        {
            var s = new GameState { money = 1e9f };
            s.plantas[0] = 8; s.plantas[1] = 4; s.plantas[2] = 4;   // lo de arriba ya no cuenta abajo
            Assert.IsTrue(Macetas.TryBuy(s, Macetas.KeySemilla(1)));
            Assert.IsTrue(Macetas.TryBuy(s, Macetas.KeySemilla(2)));
            Assert.IsTrue(Macetas.TryBuy(s, Macetas.KeyLuz(0)));
            Assert.AreEqual(1, Macetas.Luz(s, 0));
            Assert.AreEqual(Razas.PrimeraCueva + 2, Macetas.Raza(s, 0));
            Assert.IsTrue(Macetas.Activa(s, 0));
        }

        [Test]
        public void Mas_luz_rebrota_mas_rapido_y_da_mas_cogollos()
        {
            var s = Rico();
            float antes = float.PositiveInfinity; int extra = -1;
            for (int l = 1; l <= Macetas.LuzMax; l++)
            {
                Assert.IsTrue(Macetas.TryBuy(s, Macetas.KeyLuz(0)));
                float r = Macetas.Rebrote(s, 0);
                Assert.Less(r, antes, $"nivel {l}");
                Assert.GreaterOrEqual(Macetas.Extra[l], extra);
                antes = r; extra = Macetas.Extra[l];
            }
            // con sodio rebrota lo que dice la tabla de la raza; con el sol, lo que diga Vel (el abono de arriba no cuenta)
            Assert.AreEqual(Macetas.RebroteBase(Macetas.Raza(s, 0)) / Macetas.Vel[Macetas.LuzMax], Macetas.Rebrote(s, 0), 1e-3f);
            Assert.IsFalse(Macetas.CanBuy(s, Macetas.KeyLuz(0), out _, out string b));
            Assert.AreEqual("Al máximo", b);
        }

        [Test]
        public void Los_grupos_se_prenden_en_orden()
        {
            var s = Rico();
            Assert.IsFalse(Macetas.CanBuy(s, Macetas.KeyLuz(1), out _, out string b));
            StringAssert.Contains("grupo 1", b);
            Macetas.TryBuy(s, Macetas.KeyLuz(0));
            Assert.IsTrue(Macetas.CanBuy(s, Macetas.KeyLuz(1), out float c1, out _));
            Macetas.CanBuy(s, Macetas.KeyLuz(0), out float c0, out _);
            Assert.Greater(c1, 0);
        }

        [Test]
        public void Los_precios_suben_con_el_grupo_y_el_nivel_y_cobran()
        {
            var s = Rico(Macetas.CostoLuz[0][0] + 40000f);
            Assert.IsTrue(Macetas.CanBuy(s, Macetas.KeyLuz(0), out float c, out _));
            Assert.AreEqual(Macetas.CostoLuz[0][0], c);
            Macetas.TryBuy(s, Macetas.KeyLuz(0));
            Assert.AreEqual(40000f, s.money, 1e-3f);
            Assert.IsFalse(Macetas.CanBuy(s, Macetas.KeyLuz(0), out float c2, out string b), "no alcanza para el LED");
            Assert.IsNull(b);
            Assert.Greater(c2, c);
            Macetas.CanBuy(s, Macetas.KeyLuz(1), out float g1, out _);
            Assert.Greater(g1, c);
        }

        [Test]
        public void Se_elige_solo_una_raza_de_cueva_abierta_y_con_lampara()
        {
            int c0 = Razas.PrimeraCueva;
            var s = new GameState { money = 1e9f };
            s.plantas[0] = 8; s.plantas[1] = 4;
            Macetas.TryBuy(s, Macetas.KeySemilla(1));
            Assert.IsFalse(Macetas.Elegir(s, 0, c0), "sin lámpara no");
            Macetas.TryBuy(s, Macetas.KeyLuz(0));
            Assert.AreEqual(c0 + 1, Macetas.Raza(s, 0));
            Assert.IsFalse(Macetas.Elegir(s, 0, c0 + 1), "ya es esa");
            Assert.IsFalse(Macetas.Elegir(s, 0, c0 + 4), "cerrada");
            Assert.IsFalse(Macetas.Elegir(s, 0, 1), "las de la chacra no crecen abajo");
            Assert.IsTrue(Macetas.Elegir(s, 0, c0));
            Assert.AreEqual(c0, Macetas.Raza(s, 0));
            Assert.IsFalse(Macetas.Elegir(s, Macetas.Grupos, c0));
            Assert.IsFalse(Macetas.Elegir(s, 0, -1));
            Assert.IsFalse(Macetas.Elegir(s, 0, Razas.Total));
        }

        [Test]
        public void Las_claves_del_tablero()
        {
            Assert.IsTrue(Macetas.Es("luz0"));
            Assert.IsTrue(Macetas.Es("luz5"));
            Assert.IsFalse(Macetas.Es("luz6"));
            Assert.IsTrue(Macetas.Es(Macetas.KeyCarga));
            Assert.IsTrue(Macetas.Es(Macetas.KeyNivel));
            Assert.IsFalse(Macetas.Es("tost"));
            Assert.IsFalse(Macetas.Es(null));
        }

        [Test]
        public void El_tablero_pasa_por_la_tienda_general()
        {
            var s = Rico(Macetas.CostoLuz[0][0]);
            Assert.IsTrue(Economy.CanBuy(s, "luz0", out float c, out _));
            Assert.AreEqual(Macetas.CostoLuz[0][0], c);
            Assert.IsTrue(Economy.TryBuy(s, "luz0"));
            Assert.AreEqual(1, Macetas.Luz(s, 0));
        }

        [Test]
        public void El_nivel_2_se_vende_y_el_3_se_ve_pero_todavia_no()
        {
            // 25/12: el nivel 2 es la galería de hongos (Hongos.cs) y ya se construyó; el 3 sigue en el cartel.
            var s = Rico();
            s.money = Macetas.CostoNivel[0] - 100;   // de a uno no: la plata es un float y a 20 millones un peso no se nota
            Assert.IsFalse(Macetas.CanBuy(s, Macetas.KeyNivel, out float c, out string b));
            Assert.AreEqual(Macetas.CostoNivel[0], c);
            Assert.IsNull(b, "falta plata, nada más");
            s.money = Macetas.CostoNivel[0];
            Assert.IsTrue(Macetas.TryBuy(s, Macetas.KeyNivel));
            Assert.AreEqual(0f, s.money);
            Assert.AreEqual(2, Macetas.Niveles(s));
            s.money = 1e12f;
            Assert.IsFalse(Macetas.CanBuy(s, Macetas.KeyNivel, out c, out b));
            Assert.AreEqual(Macetas.CostoNivel[1], c);
            StringAssert.Contains("próxima tanda", b);
            Assert.IsFalse(Macetas.TryBuy(s, Macetas.KeyNivel));
            Assert.AreEqual(2, Macetas.Niveles(s));
            StringAssert.Contains("hongos", Macetas.Nombre(new GameState(), Macetas.KeyNivel));
            StringAssert.Contains("nivel 3", Macetas.Nombre(s, Macetas.KeyNivel));
        }

        // ───────── el montacargas como tolva ─────────

        [Test]
        public void La_capacidad_sube_con_la_mejora()
        {
            var s = Rico();
            Assert.AreEqual(80, Macetas.Cap(s));
            for (int i = 1; i < Macetas.Capacidad.Length; i++)
            {
                Assert.IsTrue(Macetas.TryBuy(s, Macetas.KeyCarga));
                Assert.AreEqual(Macetas.Capacidad[i], Macetas.Cap(s));
            }
            Assert.IsFalse(Macetas.CanBuy(s, Macetas.KeyCarga, out _, out string b));
            Assert.AreEqual("Al máximo", b);
        }

        [Test]
        public void Entra_mientras_no_este_llena_aunque_el_ultimo_bulto_se_pase()
        {
            var s = Rico(); var c = new Carga();
            Assert.IsTrue(c.Cargar(s, 70, 700));
            Assert.IsTrue(c.Cargar(s, 25, 250), "a 70 de 80 entra el paquete entero");
            Assert.AreEqual(95, c.N);
            Assert.IsTrue(c.Lleno(s));
            Assert.IsFalse(c.Cargar(s, 1, 10), "llena, rebota");
            Assert.AreEqual(950f, c.Valor, 1e-3f);
        }

        [Test]
        public void Mandada_no_entra_nada_y_al_llegar_se_vende_todo()
        {
            var s = Rico(); var c = new Carga();
            Assert.IsFalse(c.Mandar(), "vacía no se manda");
            c.Cargar(s, 12, 600);
            Assert.IsTrue(c.Mandar());
            Assert.IsFalse(c.Mandar(), "ya va");
            Assert.IsFalse(c.Cargar(s, 1, 50), "mientras viaja no se carga");
            float v = c.Vender(out int n);
            Assert.AreEqual(600f, v, 1e-3f); Assert.AreEqual(12, n);
            Assert.AreEqual(0, c.N);
            Assert.IsFalse(c.Entra(s), "hasta que vuelve");
            c.Volvio();
            Assert.IsTrue(c.Entra(s));
        }
    }
}
