using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // 25/12 (línea cueva del enjambre): las geodas de la pared, que se parten a golpes y sueltan plata.
    public sealed class GeodasTests
    {
        const int Huecos = 17;
        static GameState Nueva() => new GameState { money = 100f };

        [Test]
        public void Se_parte_al_tercer_golpe_y_cambiar_de_geoda_empieza_de_nuevo()
        {
            var p = new Picada();
            Assert.AreEqual(Geodas.Golpes, p.Faltan(4));
            Assert.IsFalse(p.Golpe(4));
            Assert.AreEqual(Geodas.Golpes - 1, p.Faltan(4));
            Assert.AreEqual(Geodas.Golpes, p.Faltan(5), "otra geoda está entera");
            Assert.IsFalse(p.Golpe(5), "cambió: vuelve a contar");
            Assert.IsFalse(p.Golpe(5));
            Assert.IsTrue(p.Golpe(5));
            Assert.AreEqual(Geodas.Golpes, p.Faltan(5), "la siguiente arranca de cero");
        }

        [Test]
        public void Partirla_paga_una_vez_y_deja_el_hueco_vacio()
        {
            var s = Nueva();
            float premio = Geodas.Romper(s, 3, 0.5f, 0.9f, out bool dorada);
            Assert.IsFalse(dorada);
            Assert.Greater(premio, 0);
            Assert.AreEqual(100f + premio, s.money); Assert.AreEqual(premio, s.earned);
            Assert.IsTrue(Geodas.Rota(s, 3)); Assert.IsFalse(Geodas.Rota(s, 2));
            Assert.AreEqual(1, s.geodas); Assert.AreEqual(1, Geodas.Rotas(s, Huecos));
            Assert.AreEqual(0, Geodas.Romper(s, 3, 0.5f, 0.9f, out _), "ya estaba rota");
            Assert.AreEqual(0, Geodas.Romper(s, -1, 0.5f, 0.9f, out _));
            Assert.AreEqual(0, Geodas.Romper(s, Geodas.Max, 0.5f, 0.9f, out _));
            Assert.AreEqual(100f + premio, s.money);
        }

        [Test]
        public void Paga_en_cogollos_de_tu_mejor_raza_de_cueva()
        {
            var s = Nueva();
            float valor = Economy.ValorCogollo(s, Razas.PrimeraCueva);
            Assert.AreEqual(Mathf.Round(Geodas.PagaMin * valor), Geodas.Premio(s, 0, false));
            Assert.AreEqual(Mathf.Round(Geodas.PagaMax * valor), Geodas.Premio(s, 1, false));
            Assert.AreEqual(Geodas.Premio(s, 1, false), Geodas.Premio(s, 7, false), "el azar se recorta");
            float antes = Geodas.Premio(s, 0.5f, false);
            s.SetLv(Macetas.KeySemilla(1), 1);
            Assert.Greater(Geodas.Premio(s, 0.5f, false), antes, "con una raza mejor abierta, paga más");
        }

        [Test]
        public void Una_de_cada_ocho_sale_dorada_y_paga_seis_veces()
        {
            int doradas = 0;
            for (int i = 0; i < 800; i++) if (Geodas.EsDorada(i / 800f)) doradas++;
            Assert.AreEqual(800 / Geodas.DoradaCada, doradas);
            var s = Nueva();
            Assert.AreEqual(Geodas.Premio(s, 0.3f, false) * Geodas.Dorada, Geodas.Premio(s, 0.3f, true), 1f);
            Geodas.Romper(s, 0, 0.3f, 0.01f, out bool dorada);
            Assert.IsTrue(dorada);
        }

        [Test]
        public void Con_el_tiempo_los_huecos_vuelven_a_tener_geoda_de_a_uno()
        {
            var s = Nueva();
            Assert.AreEqual(-1, Geodas.Tick(s, 1000f, Huecos), "sin huecos vacíos el reloj no corre");
            Assert.AreEqual(0, s.geoT);
            Geodas.Romper(s, 5, 0.5f, 0.9f, out _); Geodas.Romper(s, 2, 0.5f, 0.9f, out _);
            Assert.AreEqual(-1, Geodas.Tick(s, Geodas.Vuelve - 1, Huecos));
            Assert.AreEqual(2, Geodas.Tick(s, 1.5f, Huecos), "vuelve la de número más bajo");
            Assert.IsFalse(Geodas.Rota(s, 2)); Assert.IsTrue(Geodas.Rota(s, 5));
            Assert.AreEqual(0, s.geoT);
            Assert.AreEqual(5, Geodas.Tick(s, Geodas.Vuelve, Huecos));
            Assert.AreEqual(0, Geodas.Rotas(s, Huecos));
            Assert.AreEqual(2, s.geodas, "las partidas siguen contando");
        }

        [Test]
        public void El_admin_las_repone_todas()
        {
            var s = Nueva();
            for (int i = 0; i < 6; i++) Geodas.Romper(s, i, 0.5f, 0.9f, out _);
            s.geoT = 40;
            Assert.AreEqual(6, Geodas.Reponer(s, Huecos));
            Assert.AreEqual(0, Geodas.Rotas(s, Huecos)); Assert.AreEqual(0, s.geoT);
            Assert.AreEqual(0, Geodas.Reponer(s, Huecos));
        }

        [Test]
        public void La_indicacion_dice_cuantos_golpes_faltan()
        {
            Assert.AreEqual("Picar la geoda", Geodas.Frase(Geodas.Golpes));
            Assert.AreEqual("2 golpes más", Geodas.Frase(2));
            Assert.AreEqual("Un golpe más", Geodas.Frase(1));
        }

        [Test]
        public void Las_geodas_rotas_se_guardan_con_la_partida()
        {
            var s = Nueva();
            Geodas.Romper(s, 9, 0.5f, 0.9f, out _); s.geoT = 12.5f;
            var c = GameState.FromJson(JsonUtility.ToJson(s));
            Assert.IsTrue(Geodas.Rota(c, 9)); Assert.AreEqual(1, c.geodas); Assert.AreEqual(12.5f, c.geoT);
            var vieja = GameState.FromJson("{\"money\":5}");
            Assert.AreEqual(0, Geodas.Rotas(vieja, Huecos), "una partida de antes arranca con todas enteras");
        }
    }
}
