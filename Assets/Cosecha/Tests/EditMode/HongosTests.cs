using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    public class HongosTests
    {
        // Una partida con la galería abierta y plata de sobra.
        static GameState Abierta(float plata = 1e9f)
        {
            var s = new GameState { money = plata };
            s.SetLv(Macetas.KeyNivel, 1);
            return s;
        }

        static GameState Todo()
        {
            var s = Abierta();
            foreach (var k in Hongos.Compras) s.SetLv(k, Hongos.NivelMax(k));
            return s;
        }

        // Una grilla cualquiera: los 288 hongos separados medio metro, en filas de 24.
        static Vector2[] Grilla()
        {
            var l = new Vector2[Hongos.Total];
            for (int i = 0; i < l.Length; i++) l[i] = new Vector2(i % 24 * 0.5f, i / 24 * 0.5f);
            return l;
        }

        // ───────── las especies y lo que se abre ─────────

        [Test]
        public void Son_seis_especies_con_su_clave_del_contrato()
        {
            Assert.AreEqual(6, Hongos.Especies);
            CollectionAssert.AreEqual(new[] { "champi", "gota", "oreja", "sombrero", "melena", "rey" }, Hongos.Claves);
            Assert.AreEqual(6, Hongos.Nombres.Length);
            Assert.AreEqual(6, Hongos.Frases.Length);
            Assert.AreEqual(6, Hongos.Colores.Length);
            Assert.AreEqual("Rey del Sótano", Hongos.Nombres[5]);
            Assert.AreEqual(288, Hongos.Total);
            Assert.Greater(Hongos.Total, 100, "con todo abierto, más de cien hongos a la vista");
        }

        [Test]
        public void De_la_mas_barata_a_la_mas_cara()
        {
            for (int e = 1; e < Hongos.Especies; e++)
            {
                Assert.Greater(Hongos.Valor[e], Hongos.Valor[e - 1]);
                Assert.Greater(Hongos.Crece[e], Hongos.Crece[e - 1]);
                Assert.Greater(Hongos.Valor[e] / Hongos.Crece[e], Hongos.Valor[e - 1] / Hongos.Crece[e - 1], "cada especie rinde más por segundo que la anterior");
            }
        }

        [Test]
        public void Sin_el_nivel_no_hay_nada()
        {
            var s = new GameState { money = 1e9f };
            Assert.IsFalse(Hongos.Abierto(s));
            for (int e = 0; e < Hongos.Especies; e++) Assert.AreEqual(0, Hongos.Canteros(s, e));
            Assert.AreEqual(0, Hongos.Plantados(s));
            Assert.AreEqual(0f, Hongos.Rinde(s));
            foreach (var k in Hongos.Compras)
            {
                Assert.IsFalse(Hongos.CanBuy(s, k, out _, out string b), k);
                StringAssert.Contains("galería", b);
                Assert.IsFalse(Hongos.TryBuy(s, k));
            }
        }

        [Test]
        public void Al_abrir_el_nivel_viene_un_cantero_de_champinon()
        {
            var s = Abierta();
            Assert.IsTrue(Hongos.Abierto(s));
            Assert.AreEqual(1, Hongos.Canteros(s, 0));
            Assert.IsTrue(Hongos.Desbloqueada(s, 0));
            for (int e = 1; e < Hongos.Especies; e++) { Assert.AreEqual(0, Hongos.Canteros(s, e)); Assert.IsFalse(Hongos.Desbloqueada(s, e)); }
            Assert.AreEqual(Hongos.PorCantero, Hongos.Plantados(s));
            Assert.AreEqual(0, Hongos.Canteros(s, -1));
            Assert.AreEqual(0, Hongos.Canteros(s, 6));
        }

        [Test]
        public void Las_especies_se_abren_en_orden()
        {
            var s = Abierta();
            Assert.IsFalse(Hongos.CanBuy(s, Hongos.KeyEspecie(2), out _, out string b));
            StringAssert.Contains(Hongos.Nombres[1], b);
            Assert.IsTrue(Hongos.CanBuy(s, Hongos.KeyEspecie(1), out float c, out b));
            Assert.IsNull(b);
            Assert.AreEqual(Hongos.CostoCantero[1][0], c);
            float antes = s.money;
            Assert.IsTrue(Hongos.TryBuy(s, Hongos.KeyEspecie(1)));
            Assert.AreEqual(antes - c, s.money);
            Assert.AreEqual(1, Hongos.Canteros(s, 1));
            Assert.IsTrue(Hongos.CanBuy(s, Hongos.KeyEspecie(2), out _, out _));
        }

        [Test]
        public void Cada_especie_llega_a_cuatro_canteros_y_cada_uno_cuesta_mas()
        {
            var s = Abierta();
            for (int e = 0; e < Hongos.Especies; e++)
            {
                string k = Hongos.KeyEspecie(e); float anterior = -1;
                while (Hongos.CanBuy(s, k, out float c, out _))
                {
                    Assert.Greater(c, anterior);
                    anterior = c;
                    Assert.IsFalse(Hongos.AlMaximo(s, k));
                    Assert.IsTrue(Hongos.TryBuy(s, k));
                }
                Assert.AreEqual(Hongos.CanterosMax, Hongos.Canteros(s, e), Hongos.Nombres[e]);
                Assert.IsTrue(Hongos.AlMaximo(s, k));
                Assert.AreEqual(Hongos.NivelMax(k), s.Lv(k));
                Hongos.CanBuy(s, k, out _, out string b);
                Assert.AreEqual("Al máximo", b);
            }
            Assert.AreEqual(Hongos.Total, Hongos.Plantados(s));
        }

        [Test]
        public void Sin_plata_no_se_compra_pero_no_esta_bloqueado()
        {
            var s = Abierta(100f);
            Assert.IsFalse(Hongos.CanBuy(s, Hongos.KeyEspecie(0), out float c, out string b));
            Assert.AreEqual(Hongos.CostoCantero[0][1], c);
            Assert.IsNull(b);
            Assert.IsFalse(Hongos.TryBuy(s, Hongos.KeyEspecie(0)));
            Assert.AreEqual(100f, s.money);
            Assert.IsFalse(Hongos.CanBuy(s, Hongos.KeyRiego, out c, out b));
            Assert.Greater(c, 0f);
            Assert.IsNull(b);
        }

        [Test]
        public void Las_claves_de_la_tienda()
        {
            Assert.IsTrue(Hongos.Es("hongo0"));
            Assert.IsTrue(Hongos.Es("hongo5"));
            Assert.IsFalse(Hongos.Es("hongo6"));
            Assert.IsFalse(Hongos.Es("hongo"));
            Assert.IsFalse(Hongos.Es("hongo12"));
            Assert.IsTrue(Hongos.Es(Hongos.KeyRiego));
            Assert.IsTrue(Hongos.Es(Hongos.KeyCanasta));
            Assert.IsTrue(Hongos.Es(Hongos.KeyAbanico));
            Assert.IsFalse(Hongos.Es("luz0"));
            Assert.IsFalse(Hongos.Es(null));
            Assert.AreEqual(3, Hongos.EspecieDe("hongo3"));
            Assert.AreEqual(-1, Hongos.EspecieDe(Hongos.KeyRiego));
            Assert.AreEqual(9, Hongos.Compras.Length);
            foreach (var k in Hongos.Compras) { Assert.IsTrue(Hongos.Es(k)); Assert.IsFalse(Macetas.Es(k), "no choca con el tablero de las macetas"); }
            Assert.IsFalse(Hongos.CanBuy(Abierta(), "cualquiera", out _, out string b));
            Assert.AreEqual("No existe", b);
            Assert.AreEqual(0, Hongos.NivelMax("cualquiera"));
            Assert.IsFalse(Hongos.AlMaximo(Abierta(), "cualquiera"));
            Assert.AreEqual("cualquiera", Hongos.Nombre(Abierta(), "cualquiera"));
            Assert.AreEqual("", Hongos.Efecto(Abierta(), "cualquiera"));
        }

        [Test]
        public void Las_compras_pasan_por_la_tienda_general()
        {
            var s = Abierta();
            Assert.IsTrue(Economy.CanBuy(s, Hongos.KeyCanasta, out float c, out _));
            Assert.AreEqual(Hongos.CostoCanasta[0], c);
            Assert.IsTrue(Economy.TryBuy(s, Hongos.KeyCanasta));
            Assert.AreEqual(150, Hongos.Cap(s));
            Assert.IsTrue(Economy.TryBuy(s, Hongos.KeyEspecie(0)));
            Assert.AreEqual(2, Hongos.Canteros(s, 0));
        }

        // ───────── el riego: acá la humedad es buena ─────────

        [Test]
        public void El_riego_sube_la_humedad_y_apura_el_crecimiento()
        {
            var s = Abierta();
            Assert.AreEqual(0, Hongos.Riego(s));
            Assert.AreEqual(Hongos.Crece[0], Hongos.Tarda(s, 0), 1e-4f);
            float humedad = Hongos.Humedad(s), tarda = Hongos.Tarda(s, 5);
            for (int l = 1; l <= 3; l++)
            {
                Assert.IsTrue(Hongos.TryBuy(s, Hongos.KeyRiego));
                Assert.AreEqual(l, Hongos.Riego(s));
                Assert.Greater(Hongos.Humedad(s), humedad); humedad = Hongos.Humedad(s);
                Assert.Less(Hongos.Tarda(s, 5), tarda); tarda = Hongos.Tarda(s, 5);
            }
            Assert.AreEqual(Hongos.Crece[5] / Hongos.RiegoVel[3], Hongos.Tarda(s, 5), 1e-4f);
            Assert.LessOrEqual(Hongos.Humedad(s), 1f);
            Assert.IsFalse(Hongos.TryBuy(s, Hongos.KeyRiego), "al máximo");
            Assert.IsTrue(Hongos.AlMaximo(s, Hongos.KeyRiego));
            Assert.AreEqual("70 %", Hongos.Pct(0.7f));
        }

        // ───────── la canasta ─────────

        [Test]
        public void La_canasta_cuenta_por_especie_y_suma_lo_que_vale()
        {
            var s = Abierta();
            Assert.AreEqual(60, Hongos.Cap(s));
            Assert.AreEqual(0, Hongos.EnCanasta(s));
            Assert.IsTrue(Hongos.Guardar(s, 0, Hongos.Normal));
            Assert.IsTrue(Hongos.Guardar(s, 0, Hongos.Normal));
            Assert.IsTrue(Hongos.Guardar(s, 3, Hongos.Normal));
            Assert.AreEqual(3, Hongos.EnCanasta(s));
            Assert.AreEqual(2, s.canasta[0]);
            Assert.AreEqual(1, s.canasta[3]);
            Assert.AreEqual(2 * Hongos.Valor[0] + Hongos.Valor[3], s.canastaValor);
            Assert.AreEqual(3, s.hongos);
            Assert.AreEqual(0, s.canastaRaros);
            Assert.IsFalse(Hongos.Guardar(s, -1, Hongos.Normal));
            Assert.IsFalse(Hongos.Guardar(s, 6, Hongos.Normal));
        }

        [Test]
        public void El_gigante_y_el_dorado_valen_mucho_mas()
        {
            var s = Abierta();
            Assert.AreEqual(Hongos.Valor[1], Hongos.ValorDe(1, Hongos.Normal));
            Assert.AreEqual(Hongos.Valor[1] * 4, Hongos.ValorDe(1, Hongos.Gigante));
            Assert.AreEqual(Hongos.Valor[1] * 20, Hongos.ValorDe(1, Hongos.Dorado));
            Hongos.Guardar(s, 1, Hongos.Gigante);
            Hongos.Guardar(s, 5, Hongos.Dorado);
            Assert.AreEqual(2, s.canastaRaros);
            Assert.AreEqual(1, s.hongosGig);
            Assert.AreEqual(1, s.hongosOro);
            Assert.AreEqual(Hongos.Valor[1] * 4 + Hongos.Valor[5] * 20, s.canastaValor);
        }

        [Test]
        public void Llena_no_entra_ni_uno_mas()
        {
            var s = Abierta();
            for (int i = 0; i < 60; i++) Assert.IsTrue(Hongos.Guardar(s, 0, Hongos.Normal));
            Assert.IsTrue(Hongos.Llena(s));
            float valor = s.canastaValor;
            Assert.IsFalse(Hongos.Guardar(s, 0, Hongos.Dorado));
            Assert.AreEqual(60, Hongos.EnCanasta(s));
            Assert.AreEqual(valor, s.canastaValor);
            // la canasta más grande destraba
            s.SetLv(Hongos.KeyCanasta, 1);
            Assert.IsFalse(Hongos.Llena(s));
            Assert.IsTrue(Hongos.Guardar(s, 0, Hongos.Normal));
        }

        [Test]
        public void Vaciar_devuelve_cuantos_eran_y_cuanto_valen()
        {
            var s = Abierta();
            Hongos.Guardar(s, 0, Hongos.Normal); Hongos.Guardar(s, 2, Hongos.Gigante); Hongos.Guardar(s, 4, Hongos.Normal);
            float esperado = Hongos.Valor[0] + Hongos.Valor[2] * 4 + Hongos.Valor[4];
            Assert.AreEqual(3, Hongos.Vaciar(s, out float v));
            Assert.AreEqual(esperado, v);
            Assert.AreEqual(0, Hongos.EnCanasta(s));
            Assert.AreEqual(0f, s.canastaValor);
            Assert.AreEqual(0, s.canastaRaros);
            Assert.AreEqual(3, s.hongos, "lo juntado no se borra");
            Assert.AreEqual(0, Hongos.Vaciar(s, out v));
            Assert.AreEqual(0f, v);
        }

        [Test]
        public void La_canasta_y_el_abanico_se_agrandan_con_cada_compra()
        {
            var s = Abierta();
            int cap = Hongos.Cap(s); float radio = Hongos.Radio(s), medio = Hongos.MedioAngulo(s);
            for (int l = 0; l < 3; l++)
            {
                Assert.IsTrue(Hongos.TryBuy(s, Hongos.KeyCanasta));
                Assert.Greater(Hongos.Cap(s), cap); cap = Hongos.Cap(s);
                Assert.IsTrue(Hongos.TryBuy(s, Hongos.KeyAbanico));
                Assert.Greater(Hongos.Radio(s), radio); radio = Hongos.Radio(s);
                Assert.Greater(Hongos.MedioAngulo(s), medio); medio = Hongos.MedioAngulo(s);
            }
            Assert.AreEqual(1000, cap);
            Assert.IsFalse(Hongos.TryBuy(s, Hongos.KeyCanasta));
            Assert.IsFalse(Hongos.TryBuy(s, Hongos.KeyAbanico));
            Assert.Less(medio, 90f, "nunca junta lo de atrás");
        }

        [Test]
        public void Una_partida_vieja_carga_con_la_canasta_vacia()
        {
            // un guardado de antes de los hongos no trae la canasta
            var s = GameState.FromJson("{\"money\":1234,\"lvKeys\":[\"nivelcueva\"],\"lvVals\":[1]}");
            Assert.IsNotNull(s.canasta);
            Assert.AreEqual(Hongos.Especies, s.canasta.Length);
            Assert.AreEqual(0, Hongos.EnCanasta(s));
            Assert.IsTrue(Hongos.Abierto(s));
            Assert.IsTrue(Hongos.Guardar(s, 5, Hongos.Normal));
            // y una con la canasta de otro largo se acomoda sin perder lo que traía
            s = GameState.FromJson("{\"canasta\":[3,2],\"canastaValor\":26000}");
            Assert.AreEqual(Hongos.Especies, s.canasta.Length);
            Assert.AreEqual(5, Hongos.EnCanasta(s));
            Assert.AreEqual(26000f, s.canastaValor);
            // ida y vuelta
            var t = Abierta(); Hongos.Guardar(t, 4, Hongos.Dorado);
            var u = GameState.FromJson(JsonUtility.ToJson(t));
            Assert.AreEqual(1, u.canasta[4]);
            Assert.AreEqual(t.canastaValor, u.canastaValor);
            Assert.AreEqual(1, u.hongosOro);
            // a mano, sin canasta
            var v = new GameState { canasta = null };
            Assert.AreEqual(0, Hongos.EnCanasta(v));
        }

        // ───────── el abanico ─────────

        [Test]
        public void El_abanico_junta_lo_de_adelante_y_cerca()
        {
            Vector2 pies = new Vector2(10, 10), mira = new Vector2(0, 1);
            Assert.IsTrue(Hongos.EnAbanico(pies, mira, new Vector2(10, 12), 2.2f, 35));
            Assert.IsFalse(Hongos.EnAbanico(pies, mira, new Vector2(10, 12.3f), 2.2f, 35), "lejos");
            Assert.IsFalse(Hongos.EnAbanico(pies, mira, new Vector2(10, 8.5f), 2.2f, 35), "atrás");
            Assert.IsTrue(Hongos.EnAbanico(pies, mira, new Vector2(11, 11.5f), 2.2f, 35), "a 34° del frente");
            Assert.IsFalse(Hongos.EnAbanico(pies, mira, new Vector2(11.5f, 11f), 2.2f, 35), "a 56°");
            Assert.IsTrue(Hongos.EnAbanico(pies, mira, new Vector2(11.5f, 11f), 2.2f, 70), "con el abanico abierto, sí");
            Assert.IsTrue(Hongos.EnAbanico(pies, mira, new Vector2(10.2f, 9.8f), 2.2f, 35), "lo que pisás entra aunque quede atrás");
            Assert.IsFalse(Hongos.EnAbanico(pies, Vector2.zero, new Vector2(10, 11.5f), 2.2f, 35), "sin dirección no hay abanico");
            Assert.IsTrue(Hongos.EnAbanico(pies, mira * 7f, new Vector2(10, 12), 2.2f, 35), "la mirada no necesita venir normalizada");
        }

        // ───────── el cultivo ─────────

        [Test]
        public void Los_indices_del_cultivo()
        {
            Assert.AreEqual(0, Cultivo.Especie(0));
            Assert.AreEqual(0, Cultivo.Especie(47));
            Assert.AreEqual(1, Cultivo.Especie(48));
            Assert.AreEqual(5, Cultivo.Especie(287));
            Assert.AreEqual(0, Cultivo.Cantero(11));
            Assert.AreEqual(1, Cultivo.Cantero(12));
            Assert.AreEqual(3, Cultivo.Cantero(47));
            Assert.AreEqual(0, Cultivo.Cantero(48));
            Assert.AreEqual(48 * 2 + 12 * 3 + 5, Cultivo.Indice(2, 3, 5));
            int marca = 77 | (Hongos.Dorado << 16);
            Assert.AreEqual(77, Cultivo.Cual(marca));
            Assert.AreEqual(Hongos.Dorado, Cultivo.Tipo(marca));
        }

        [Test]
        public void Solo_estan_activos_los_de_los_canteros_armados()
        {
            var s = Abierta(); var c = new Cultivo();
            Assert.IsTrue(c.Activo(s, 0));
            Assert.IsTrue(c.Activo(s, 11));
            Assert.IsFalse(c.Activo(s, 12), "el segundo cantero no está");
            Assert.IsFalse(c.Activo(s, 48), "la Gota no está abierta");
            Assert.IsFalse(c.Activo(s, -1));
            Assert.IsFalse(c.Activo(s, Hongos.Total));
            Assert.AreEqual(12, c.Maduros(s), "arranca todo maduro");
            s.SetLv(Hongos.KeyEspecie(0), 1);
            Assert.IsTrue(c.Activo(s, 12));
            Assert.AreEqual(24, c.Maduros(s));
            Assert.AreEqual(0, c.Maduros(new GameState()));
        }

        [Test]
        public void Juntar_lo_manda_a_la_canasta_y_vuelve_a_brotar()
        {
            var s = Abierta(); var c = new Cultivo();
            Assert.IsTrue(c.Juntar(s, 3));
            Assert.AreEqual(0f, c.g[3]);
            Assert.IsFalse(c.Maduro(3));
            Assert.AreEqual(1, s.canasta[0]);
            Assert.IsFalse(c.Juntar(s, 3), "recién cortado no se junta");
            Assert.IsFalse(c.Juntar(s, 12), "cantero sin armar");
            Assert.IsFalse(c.Juntar(s, 100), "especie cerrada");
            Assert.AreEqual(1, Hongos.EnCanasta(s));
        }

        [Test]
        public void Crece_en_lo_que_tarda_su_especie_y_el_riego_lo_apura()
        {
            var s = Todo(); s.SetLv(Hongos.KeyRiego, 0);
            var c = new Cultivo();
            int champi = 0, rey = Cultivo.Indice(5, 0, 0);
            c.Juntar(s, champi); c.Juntar(s, rey);
            float medio = Hongos.Crece[0] / 2;
            c.Tick(s, medio);
            Assert.AreEqual(0.5f, c.g[champi], 1e-4f);
            Assert.AreEqual(medio / Hongos.Crece[5], c.g[rey], 1e-4f);
            c.Tick(s, medio + 0.01f);
            Assert.IsTrue(c.Maduro(champi));
            Assert.IsFalse(c.Maduro(rey));
            c.Tick(s, 1000f);
            Assert.AreEqual(1f, c.g[rey], "no pasa de maduro");
            c.Tick(s, 0f); c.Tick(s, -1f);
            // con lluvia fina, lo que diga RiegoVel
            s.SetLv(Hongos.KeyRiego, 3);
            Hongos.Vaciar(s, out _);
            c.Juntar(s, rey);
            c.Tick(s, 10f);
            Assert.AreEqual(10f * Hongos.RiegoVel[3] / Hongos.Crece[5], c.g[rey], 1e-4f);
        }

        [Test]
        public void Lo_que_no_esta_armado_no_crece_ni_se_junta()
        {
            var s = Abierta(); var c = new Cultivo();
            c.g[12] = 0; c.g[60] = 0;
            c.Tick(s, 100f);
            Assert.AreEqual(0f, c.g[12]);
            Assert.AreEqual(0f, c.g[60]);
        }

        [Test]
        public void El_abanico_barre_de_a_muchos()
        {
            var s = Todo(); var c = new Cultivo(); var l = Grilla();
            var cuales = new List<int>();
            // parado en una esquina de la grilla mirando en diagonal, con el abanico más grande
            int n = c.Barrer(s, l, new Vector2(-0.3f, -0.3f), new Vector2(1, 1), cuales);
            Assert.Greater(n, 20, "de un saque entran decenas");
            Assert.AreEqual(n, cuales.Count);
            Assert.AreEqual(n, Hongos.EnCanasta(s));
            foreach (int m in cuales)
            {
                int i = Cultivo.Cual(m);
                Assert.Less((l[i] - new Vector2(-0.3f, -0.3f)).magnitude, Hongos.Radio(s) + 1e-3f);
                Assert.AreEqual(0f, c.g[i]);
                Assert.AreEqual(Hongos.Normal, Cultivo.Tipo(m));
            }
            // otra pasada en el mismo lugar: ya no queda nada maduro ahí
            Assert.AreEqual(0, c.Barrer(s, l, new Vector2(-0.3f, -0.3f), new Vector2(1, 1)));
            // con el abanico chico entran menos
            var s2 = Todo(); s2.SetLv(Hongos.KeyAbanico, 0);
            int n2 = new Cultivo().Barrer(s2, l, new Vector2(-0.3f, -0.3f), new Vector2(1, 1));
            Assert.That(n2, Is.InRange(1, n - 1));
        }

        [Test]
        public void El_abanico_corta_cuando_la_canasta_se_llena()
        {
            var s = Todo(); s.SetLv(Hongos.KeyCanasta, 0);
            var c = new Cultivo(); var l = Grilla();
            for (int i = 0; i < 55; i++) Hongos.Guardar(s, 0, Hongos.Normal);
            int n = c.Barrer(s, l, new Vector2(-0.3f, -0.3f), new Vector2(1, 1));
            Assert.AreEqual(5, n);
            Assert.IsTrue(Hongos.Llena(s));
            Assert.AreEqual(0, c.Barrer(s, l, new Vector2(-0.3f, -0.3f), new Vector2(1, 1)));
            Assert.Greater(c.Maduros(s), 200, "lo que no entró sigue en su lugar");
        }

        [Test]
        public void El_abanico_no_toca_canteros_sin_armar_ni_lugares_que_no_existen()
        {
            var s = Abierta(); var c = new Cultivo(); var l = Grilla();
            s.SetLv(Hongos.KeyAbanico, 3);
            int n = c.Barrer(s, l, new Vector2(2.5f, 0f), new Vector2(0, 1));
            Assert.That(n, Is.InRange(1, 12), "solo el cantero de champiñón que vino con el nivel");
            for (int i = 12; i < Hongos.Total; i++) Assert.AreEqual(1f, c.g[i]);
            // con menos lugares que hongos no revienta
            Assert.AreEqual(0, new Cultivo().Barrer(Todo(), new Vector2[0], Vector2.zero, Vector2.up));
        }

        [Test]
        public void Los_raros_salen_al_rebrotar_y_el_abanico_avisa_cual_era()
        {
            var s = Todo(); var c = new Cultivo(); var l = Grilla();
            c.Poner(0, Hongos.Dorado); c.Poner(1, Hongos.Gigante); c.Poner(-1, Hongos.Dorado); c.Poner(9999, Hongos.Dorado);
            var cuales = new List<int>();
            s.SetLv(Hongos.KeyAbanico, 0);
            c.Barrer(s, l, new Vector2(0.25f, -0.4f), new Vector2(0, 1), cuales);
            Assert.IsTrue(cuales.Contains(0 | (Hongos.Dorado << 16)));
            Assert.IsTrue(cuales.Contains(1 | (Hongos.Gigante << 16)));
            Assert.AreEqual(1, s.hongosOro);
            Assert.AreEqual(1, s.hongosGig);
            Assert.AreEqual(2, s.canastaRaros);
            // el sorteo: casi todos normales, alguno gigante, muy de vez en cuando uno dorado
            Assert.AreEqual(Hongos.Dorado, Hongos.Sortear(0.0));
            Assert.AreEqual(Hongos.Dorado, Hongos.Sortear(0.0059));
            Assert.AreEqual(Hongos.Gigante, Hongos.Sortear(0.007));
            Assert.AreEqual(Hongos.Gigante, Hongos.Sortear(0.0359));
            Assert.AreEqual(Hongos.Normal, Hongos.Sortear(0.037));
            Assert.AreEqual(Hongos.Normal, Hongos.Sortear(0.999));
            // en 20.000 cosechas salen de los dos, y pocos
            var t = Todo(); t.SetLv(Hongos.KeyCanasta, 3); var d = new Cultivo(11);
            int gig = 0, oro = 0;
            for (int v = 0; v < 20000; v++)
            {
                d.g[0] = 1f;
                if (d.raro[0] == Hongos.Gigante) gig++; else if (d.raro[0] == Hongos.Dorado) oro++;
                Assert.IsTrue(d.Juntar(t, 0));
                Hongos.Vaciar(t, out _);
            }
            Assert.That(gig, Is.InRange(400, 800));
            Assert.That(oro, Is.InRange(60, 200));
        }

        [Test]
        public void Madurar_y_reiniciar()
        {
            var s = Todo(); var c = new Cultivo();
            for (int i = 0; i < Hongos.Total; i++) { c.g[i] = 0.3f; c.Poner(i, Hongos.Gigante); }
            Assert.AreEqual(0, c.Maduros(s));
            c.Madurar();
            Assert.AreEqual(Hongos.Total, c.Maduros(s));
            Assert.AreEqual(Hongos.Gigante, c.raro[5], "madurar no cambia lo que son");
            c.g[7] = 0; c.Reset();
            Assert.AreEqual(Hongos.Total, c.Maduros(s));
            Assert.AreEqual(Hongos.Normal, c.raro[5]);
        }

        // ───────── cuánto rinde ─────────

        [Test]
        public void La_galeria_rinde_mas_con_cada_cantero_y_con_el_riego()
        {
            // (26/12: cuánto pesa al lado de las macetas lo cuida EconomiaCuevaTests, leyendo las constantes)
            var s = Abierta();
            float uno = Hongos.Rinde(s);
            Assert.AreEqual(12 * Hongos.Valor[0] / Hongos.Crece[0] * Hongos.RaroMedio, uno, 1f);
            s.SetLv(Hongos.KeyEspecie(0), 3);
            Assert.AreEqual(4 * uno, Hongos.Rinde(s), 4f);
            s.SetLv(Hongos.KeyRiego, 1);
            Assert.AreEqual(4 * uno * Hongos.RiegoVel[1], Hongos.Rinde(s), 4f);
            float todo = Hongos.Rinde(Todo());
            Assert.Greater(todo, 20 * uno);
            Assert.Greater(Hongos.RaroMedio, 1.1f);
            Assert.Less(Hongos.RaroMedio, 1.5f, "los raros suman, no mandan");
        }

        // ───────── los textos del tablero ─────────

        [Test]
        public void Los_nombres_y_efectos_del_tablero()
        {
            var s = Abierta();
            Assert.AreEqual("Champiñón Tímido · otro cantero", Hongos.Nombre(s, Hongos.KeyEspecie(0)));
            Assert.AreEqual("Gota Azul", Hongos.Nombre(s, Hongos.KeyEspecie(1)), "cerrada: el nombre solo");
            StringAssert.Contains("12 → 24 hongos", Hongos.Efecto(s, Hongos.KeyEspecie(0)));
            StringAssert.Contains(Economy.Money(Hongos.Valor[0]), Hongos.Efecto(s, Hongos.KeyEspecie(0)));
            StringAssert.Contains($"{Hongos.Crece[0]:0} s", Hongos.Efecto(s, Hongos.KeyEspecie(0)));
            StringAssert.Contains(Hongos.Frases[1], Hongos.Efecto(s, Hongos.KeyEspecie(1)));
            Assert.AreEqual("Rociador", Hongos.Nombre(s, Hongos.KeyRiego));
            StringAssert.Contains("55 % → 70 %", Hongos.Efecto(s, Hongos.KeyRiego));
            Assert.AreEqual("Canasta honda", Hongos.Nombre(s, Hongos.KeyCanasta));
            StringAssert.Contains("60 → 150", Hongos.Efecto(s, Hongos.KeyCanasta));
            Assert.AreEqual("Brazo más largo", Hongos.Nombre(s, Hongos.KeyAbanico));
            StringAssert.Contains("2,2 → 3 m", Hongos.Efecto(s, Hongos.KeyAbanico));
            s.SetLv(Hongos.KeyEspecie(1), 1); s.SetLv(Hongos.KeyEspecie(2), 1);
            Assert.AreEqual("Oreja de Gordo · más troncos", Hongos.Nombre(s, Hongos.KeyEspecie(2)));
            var t = Todo();
            Assert.AreEqual("Rey del Sótano", Hongos.Nombre(t, Hongos.KeyEspecie(5)));
            StringAssert.StartsWith("48 hongos", Hongos.Efecto(t, Hongos.KeyEspecie(5)));
            Assert.AreEqual("Lluvia fina", Hongos.Nombre(t, Hongos.KeyRiego));
            StringAssert.Contains("98 %", Hongos.Efecto(t, Hongos.KeyRiego));
            StringAssert.Contains("×" + Economy.Num(Hongos.RiegoVel[3], 1), Hongos.Efecto(t, Hongos.KeyRiego));
            Assert.AreEqual("Canasto del Gordo", Hongos.Nombre(t, Hongos.KeyCanasta));
            StringAssert.Contains("1000", Hongos.Efecto(t, Hongos.KeyCanasta));
            StringAssert.Contains("5,2 m", Hongos.Efecto(t, Hongos.KeyAbanico));
            StringAssert.Contains("140°", Hongos.Efecto(t, Hongos.KeyAbanico));
        }

        // ───────── el panel de admin ─────────

        [Test]
        public void El_admin_lista_lo_de_los_hongos_con_la_cueva_abierta()
        {
            var s = new GameState();
            CollectionAssert.DoesNotContain(Admin.Compras(s), Macetas.KeyNivel, "sin la cueva, lo de abajo no figura");
            Admin.Saldar(s);
            var l = Admin.Compras(s);
            CollectionAssert.Contains(l, Macetas.KeyNivel);
            foreach (var k in Hongos.Compras) CollectionAssert.Contains(l, k);
            Assert.AreEqual(Macetas.KeyNivel, Admin.DeLosHongos()[0], "primero la parada: sin ella no se vende nada de abajo");
            Assert.AreEqual(1 + Hongos.Compras.Length, Admin.DeLosHongos().Count);
        }

        [Test]
        public void Todo_el_juego_abre_la_galeria_y_compra_todo_lo_de_los_hongos()
        {
            var s = new GameState { money = 12 };
            Assert.Greater(Admin.TodoElJuego(s), 0);
            Assert.IsTrue(Hongos.Abierto(s), "la parada de los hongos");
            for (int e = 0; e < Hongos.Especies; e++) Assert.AreEqual(Hongos.CanterosMax, Hongos.Canteros(s, e), Hongos.Nombres[e]);
            Assert.AreEqual(Hongos.Total, Hongos.Plantados(s));
            foreach (var k in new[] { Hongos.KeyRiego, Hongos.KeyCanasta, Hongos.KeyAbanico }) Assert.AreEqual(Hongos.NivelMax(k), s.Lv(k), k);
            Assert.AreEqual(12f, s.money, "la plata no se toca");
            Assert.AreEqual(0, Admin.TodoElJuego(s), "la segunda vez no queda nada por hacer");
        }

        [Test]
        public void El_admin_abre_las_especies_de_a_una_y_en_orden()
        {
            var s = new GameState();
            Admin.Saldar(s);
            Assert.IsFalse(Admin.Gratis(s, Hongos.KeyEspecie(1)), "sin la galería no hay hongos");
            Assert.IsTrue(Admin.Gratis(s, Macetas.KeyNivel));
            Assert.IsFalse(Admin.Gratis(s, Hongos.KeyEspecie(2)), "la Oreja pide la Gota");
            Assert.IsTrue(Admin.Gratis(s, Hongos.KeyEspecie(1)));
            Assert.AreEqual(Hongos.CanterosMax - 1, Admin.AlMaximo(s, Hongos.KeyEspecie(1)));
            Assert.AreEqual(0f, s.money);
        }
    }
}
