using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // 25/12 (línea cueva del enjambre): las seis razas de cueva. Abajo no crecen las de la chacra: crecen seis propias
    // (Razas 6 a 11), que se abren en el tablero en orden y de la más barata a la más cara. Los corrales siguen siendo
    // seis y usan las razas 0 a 5.
    public sealed class RazasCuevaTests
    {
        static GameState Rico() { var s = new GameState { money = 1e12f }; for (int c = 0; c < Razas.Count; c++) s.plantas[c] = 4; return s; }

        // ───────── la tabla ─────────

        [Test]
        public void Hay_doce_razas_seis_de_chacra_y_seis_de_cueva()
        {
            Assert.AreEqual(6, Razas.Count, "los corrales siguen siendo seis");
            Assert.AreEqual(6, Razas.Cueva);
            Assert.AreEqual(12, Razas.Total);
            Assert.AreEqual(Razas.Count, Razas.PrimeraCueva);
            foreach (var t in new[] { Razas.Keys, Razas.Nombres, Razas.Cuerpo, Razas.Pelitos, Razas.Escarcha, Razas.Tanque })
                Assert.AreEqual(Razas.Total, t.Length);
            CollectionAssert.AllItemsAreUnique(Razas.Keys);
            CollectionAssert.AllItemsAreUnique(Razas.Nombres);
            CollectionAssert.AllItemsAreUnique(Razas.Tanque);
        }

        [Test]
        public void Las_de_cueva_tienen_su_clave_del_contrato_en_orden()
        {
            CollectionAssert.AreEqual(new[] { "murcielago", "chicle", "menta", "lava", "neon", "petroleo" },
                                      new System.ArraySegment<string>(Razas.Keys, Razas.PrimeraCueva, Razas.Cueva));
        }

        [Test]
        public void Se_sabe_cual_es_de_cueva()
        {
            for (int i = 0; i < Razas.Total; i++) Assert.AreEqual(i >= 6, Razas.EsDeCueva(i), Razas.Nombres[i]);
            Assert.IsFalse(Razas.EsDeCueva(-1));
            Assert.IsFalse(Razas.EsDeCueva(Razas.Total));
        }

        [Test]
        public void Cada_raza_de_cueva_pega_como_la_de_arriba_que_le_toca_en_orden()
        {
            for (int i = 0; i < Razas.Count; i++)
            {
                Assert.AreEqual(i, Razas.Efecto(i), "las de arriba, la suya");
                Assert.AreEqual(i, Razas.Efecto(Razas.PrimeraCueva + i), Razas.Nombres[Razas.PrimeraCueva + i]);
            }
            Assert.AreEqual(-1, Razas.Efecto(-1), "sin fumar no hay efecto");
        }

        [Test]
        public void El_tanque_tiene_un_color_por_raza_tambien_para_las_de_cueva()
        {
            for (int i = 0; i < Razas.Total; i++) Assert.AreEqual(Razas.Hex(Razas.Tanque[i]), Razas.TanqueColor(i), Razas.Nombres[i]);
            Assert.AreEqual(Razas.TanqueColor(0), Razas.TanqueColor(-1), "fuera de rango cae en la primera");
            Assert.AreEqual(Razas.TanqueColor(Razas.Total - 1), Razas.TanqueColor(99));
        }

        // ───────── lo que valen y lo que tardan ─────────

        [Test]
        public void Valen_mas_que_cualquiera_de_arriba_y_cada_una_mas_que_la_anterior()
        {
            var s = Rico();
            float antes = Economy.ValorCogollo(s, Razas.Count - 1);
            for (int r = Razas.PrimeraCueva; r < Razas.Total; r++)
            {
                float v = Economy.ValorCogollo(s, r);
                Assert.Greater(v, antes, Razas.Nombres[r]);
                Assert.AreEqual(Macetas.ValorBase(r), v, 1e-3f, "sin mejoras vale lo de la tabla");
                antes = v;
            }
        }

        [Test]
        public void El_valor_y_el_rebrote_llevan_los_mismos_multiplicadores_que_arriba()
        {
            var s = Rico();
            int r = Razas.PrimeraCueva + 3;
            float valor = Economy.ValorCogollo(s, r), rebrote = Economy.Rebrote(s, r);
            Assert.AreEqual(Macetas.RebroteBase(r), rebrote, 1e-3f);
            s.SetLv("fert", 2); s.SetLv("tost", 1);
            Assert.AreEqual(Macetas.RebroteBase(r) * Economy.FertMult(2), Economy.Rebrote(s, r), 1e-3f);
            Assert.AreEqual(valor * Economy.TostMult(1), Economy.ValorCogollo(s, r), 1e-2f);
            // las de arriba no cambiaron
            var limpio = Rico();
            for (int c = 0; c < Razas.Count; c++)
            {
                Assert.AreEqual(Economy.Valor[c], Economy.ValorCogollo(limpio, c), 1e-3f);
                Assert.AreEqual(Economy.RebroteBase[c], Economy.Rebrote(limpio, c), 1e-3f);
            }
        }

        [Test]
        public void Las_mas_caras_tardan_mas_en_rebrotar()
        {
            for (int i = 1; i < Razas.Cueva; i++) Assert.GreaterOrEqual(Macetas.RebroteCueva[i], Macetas.RebroteCueva[i - 1]);
            Assert.AreEqual(Macetas.ValorCueva[0], Macetas.ValorBase(2), "una raza de arriba cae en la primera de la tabla");
            Assert.AreEqual(Macetas.RebroteCueva[Razas.Cueva - 1], Macetas.RebroteBase(99));
        }

        // ───────── abrirlas en el tablero ─────────

        [Test]
        public void La_primera_viene_con_la_cueva_y_las_demas_estan_cerradas()
        {
            var s = Rico();
            Assert.IsTrue(Macetas.Abierta(s, Razas.PrimeraCueva));
            for (int r = Razas.PrimeraCueva + 1; r < Razas.Total; r++) Assert.IsFalse(Macetas.Abierta(s, r), Razas.Nombres[r]);
            for (int c = 0; c < Razas.Count; c++) Assert.IsFalse(Macetas.Abierta(s, c), "las de la chacra no son de abajo");
            Assert.AreEqual(1, Macetas.Abiertas(s));
            Assert.AreEqual(Razas.PrimeraCueva, Macetas.MejorRaza(s));
            Assert.IsFalse(Macetas.CanBuy(s, Macetas.KeySemilla(0), out _, out string b));
            Assert.AreEqual("Al máximo", b);
        }

        [Test]
        public void Se_abren_en_orden_y_cada_una_sale_mas_cara()
        {
            var s = Rico();
            Assert.IsFalse(Macetas.CanBuy(s, Macetas.KeySemilla(2), out _, out string b));
            StringAssert.Contains(Razas.Nombres[Razas.PrimeraCueva + 1], b);
            float antes = 0;
            for (int i = 1; i < Razas.Cueva; i++)
            {
                string k = Macetas.KeySemilla(i);
                Assert.IsTrue(Macetas.Es(k));
                Assert.AreEqual(i, Macetas.SemillaDe(k));
                Assert.IsTrue(Macetas.CanBuy(s, k, out float costo, out _), k);
                Assert.Greater(costo, antes);
                Assert.AreEqual(Macetas.CostoSemilla[i], costo);
                float plata = s.money;
                Assert.IsTrue(Macetas.TryBuy(s, k));
                Assert.AreEqual(plata - costo, s.money);
                Assert.IsTrue(Macetas.Abierta(s, Razas.PrimeraCueva + i));
                Assert.AreEqual(Razas.PrimeraCueva + i, Macetas.MejorRaza(s));
                Assert.IsFalse(Macetas.CanBuy(s, k, out _, out b));
                Assert.AreEqual("Al máximo", b);
                antes = costo;
            }
            Assert.AreEqual(Razas.Cueva, Macetas.Abiertas(s));
        }

        [Test]
        public void Sin_plata_no_se_abre()
        {
            var s = new GameState { money = Macetas.CostoSemilla[1] - 1 };
            Assert.IsFalse(Macetas.CanBuy(s, Macetas.KeySemilla(1), out float c, out string b));
            Assert.IsNull(b); Assert.AreEqual(Macetas.CostoSemilla[1], c);
            Assert.IsFalse(Macetas.TryBuy(s, Macetas.KeySemilla(1)));
            Assert.IsFalse(Macetas.Abierta(s, Razas.PrimeraCueva + 1));
        }

        [Test]
        public void Las_claves_que_no_son_de_semillas_no_se_confunden()
        {
            Assert.AreEqual(-1, Macetas.SemillaDe("semilla"));
            Assert.AreEqual(-1, Macetas.SemillaDe("semilla6"));
            Assert.AreEqual(-1, Macetas.SemillaDe("semillaX"));
            Assert.AreEqual(-1, Macetas.SemillaDe("luz0"));
            Assert.AreEqual(-1, Macetas.SemillaDe(null));
            Assert.AreEqual(3, Macetas.SemillaDe("semilla3"));
        }

        [Test]
        public void La_tarjeta_dice_el_nombre_y_cuanto_vale_y_tarda()
        {
            var s = Rico();
            string k = Macetas.KeySemilla(4);
            Assert.AreEqual(Razas.Nombres[Razas.PrimeraCueva + 4], Macetas.Nombre(s, k));
            StringAssert.Contains(Economy.Money(Macetas.ValorCueva[4]), Macetas.Efecto(s, k));
            StringAssert.Contains("rebrota", Macetas.Efecto(s, k));
        }

        [Test]
        public void La_tienda_las_vende_por_el_mismo_camino_que_las_lamparas()
        {
            var s = Rico();
            string k = Macetas.KeySemilla(1);
            Assert.IsTrue(Economy.CanBuy(s, k, out float costo, out _));
            Assert.AreEqual(Macetas.CostoSemilla[1], costo);
            Assert.IsTrue(Economy.TryBuy(s, k));
            Assert.IsTrue(Macetas.Abierta(s, Razas.PrimeraCueva + 1));
        }

        // ───────── los grupos ─────────

        [Test]
        public void Una_partida_de_antes_con_razas_de_la_chacra_en_los_grupos_pasa_a_la_primera_de_cueva()
        {
            var s = Rico();
            Macetas.TryBuy(s, Macetas.KeyLuz(0)); Macetas.TryBuy(s, Macetas.KeyLuz(1));
            s.SetLv("raza0", 5 + 1); s.SetLv("raza1", 2 + 1);          // así guardaba la v0.3.1: Mono con Navaja y Mandarina
            Assert.AreEqual(Razas.PrimeraCueva, Macetas.Raza(s, 0), "aun sin migrar se lee como de cueva");
            Assert.AreEqual(2, Macetas.Migrar(s));
            Assert.AreEqual(Razas.PrimeraCueva, Macetas.Raza(s, 0));
            Assert.AreEqual(Razas.PrimeraCueva, Macetas.Raza(s, 1));
            Assert.AreEqual(-1, Macetas.Raza(s, 2), "el grupo apagado sigue sin raza");
            Assert.IsTrue(Macetas.Activa(s, 0));
            Assert.AreEqual(0, Macetas.Migrar(s), "la segunda vez no toca nada");
        }

        [Test]
        public void Repartir_pone_una_raza_distinta_en_cada_grupo_prendido_si_esta_abierta()
        {
            var s = Rico();
            for (int g = 0; g < Macetas.Grupos; g++) Macetas.TryBuy(s, Macetas.KeyLuz(g));
            Assert.AreEqual(0, Macetas.Repartir(s), "con una sola abierta no hay qué repartir");
            for (int i = 1; i < Razas.Cueva; i++) Macetas.TryBuy(s, Macetas.KeySemilla(i));
            Assert.Greater(Macetas.Repartir(s), 0);
            for (int g = 0; g < Macetas.Grupos; g++) Assert.AreEqual(Razas.PrimeraCueva + g % Razas.Cueva, Macetas.Raza(s, g));
        }

        [Test]
        public void El_rebrote_del_grupo_sale_de_la_tabla_de_cueva()
        {
            var s = Rico();
            Macetas.TryBuy(s, Macetas.KeySemilla(1));
            Macetas.TryBuy(s, Macetas.KeyLuz(0));
            Assert.AreEqual(Macetas.RebroteCueva[1], Macetas.Rebrote(s, 0), 1e-3f, "con sodio, lo de la tabla");
        }

        // ───────── fumar ─────────

        [Test]
        public void Cada_raza_de_cueva_tiene_su_pegue_con_nombre_y_nota_propios()
        {
            Assert.AreEqual(Razas.Total, Fumar.Pegues.Length);
            for (int i = 0; i < Razas.Total; i++)
            {
                Assert.IsFalse(string.IsNullOrEmpty(Fumar.Pegues[i].Nombre), Razas.Nombres[i]);
                Assert.IsFalse(string.IsNullOrEmpty(Fumar.Pegues[i].Nota), Razas.Nombres[i]);
                for (int j = 0; j < i; j++) Assert.AreNotEqual(Fumar.Pegues[j].Nombre, Fumar.Pegues[i].Nombre);
            }
        }

        [Test]
        public void La_cata_de_una_raza_de_cueva_se_anota_aparte_de_la_de_arriba()
        {
            var s = Rico();
            int lava = Razas.PrimeraCueva + 3;
            Assert.IsTrue(Fumar.PrimeraDe(s, lava));
            Fumar.Probada(s, lava);
            Assert.IsFalse(Fumar.PrimeraDe(s, lava));
            Assert.IsTrue(Fumar.PrimeraDe(s, 3), "fumar la de cueva no cuenta como probar Cof Cof Frutilla");
        }

        [Test]
        public void La_que_hereda_el_pegue_de_Cof_Cof_Frutilla_tambien_hace_toser()
        {
            Assert.IsTrue(new Fumada(Razas.PrimeraCueva + 3, false).Tose(2));
            Assert.IsFalse(new Fumada(Razas.PrimeraCueva + 1, false).Tose(2));
        }

        // ───────── el panel de admin ─────────

        [Test]
        public void Todo_el_juego_abre_las_seis_y_deja_una_en_cada_grupo()
        {
            var s = new GameState();
            Admin.TodoElJuego(s);
            Assert.AreEqual(Razas.Cueva, Macetas.Abiertas(s));
            for (int g = 0; g < Macetas.Grupos; g++)
            {
                Assert.IsTrue(Macetas.Activa(s, g));
                Assert.AreEqual(Razas.PrimeraCueva + g % Razas.Cueva, Macetas.Raza(s, g), "grupo " + (g + 1));
            }
        }

        [Test]
        public void La_lista_de_la_cueva_del_admin_trae_las_semillas_antes_que_las_lamparas()
        {
            var l = Admin.DeLaCueva();
            for (int i = 1; i < Razas.Cueva; i++) Assert.Contains(Macetas.KeySemilla(i), l);
            Assert.Less(l.IndexOf(Macetas.KeySemilla(Razas.Cueva - 1)), l.IndexOf(Macetas.KeyLuz(0)), "así el primer grupo ya arranca con la mejor");
            CollectionAssert.DoesNotContain(l, Macetas.KeySemilla(0));
        }

        // ───────── partidas guardadas ─────────

        [Test]
        public void Una_partida_guardada_de_la_v031_carga_con_las_razas_de_cueva()
        {
            var vieja = Rico();
            Macetas.TryBuy(vieja, Macetas.KeyLuz(0));
            vieja.SetLv("raza0", 4 + 1);
            vieja.ranRaza = 2 + 1; vieja.ranPide = 30; vieja.ranNoches = 2; vieja.ranPremio = 99f;
            vieja.catas = 0b101;
            var s = GameState.FromJson(JsonUtility.ToJson(vieja));
            Assert.AreEqual(Razas.PrimeraCueva, Macetas.Raza(s, 0));
            Assert.AreEqual(Razas.PrimeraCueva, Rancho.Raza(s));
            Assert.AreEqual(30, s.ranPide);
            Assert.AreEqual(0b101, s.catas, "las catas de arriba se conservan");
            Assert.AreEqual(Razas.Count, s.plantas.Length, "los corrales siguen siendo seis");
        }
    }
}
