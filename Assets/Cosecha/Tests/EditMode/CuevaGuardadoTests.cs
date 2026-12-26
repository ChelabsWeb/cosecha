using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // Línea cueva (vuelta 2): lo de abajo que antes se perdía o se regalaba al cerrar y abrir el juego, y la E de la
    // vagoneta, que se dejaba apretar desde la galería de hongos.
    public sealed class CuevaGuardadoTests
    {
        static GameState ConHongos()
        {
            var s = new GameState { money = 1e9f };
            s.SetLv(Macetas.KeyNivel, 1);
            foreach (var k in Hongos.Compras) s.SetLv(k, Hongos.NivelMax(k));
            return s;
        }

        // ───────── el cultivo ─────────

        [Test]
        public void El_cultivo_vuelve_como_quedo_despues_de_guardar_y_cargar()
        {
            var s = ConHongos(); var c = new Cultivo(3);
            for (int i = 0; i < Hongos.Total; i++) c.g[i] = i % 7 == 0 ? 1f : (i % 100) / 100f;
            c.Poner(5, Hongos.Dorado); c.Poner(77, Hongos.Gigante);
            c.Guardar(s);
            var json = JsonUtility.ToJson(s);
            var s2 = GameState.FromJson(json);
            var c2 = new Cultivo(9);
            Assert.IsTrue(c2.Cargar(s2));
            for (int i = 0; i < Hongos.Total; i++)
            {
                Assert.AreEqual(c.Maduro(i), c2.Maduro(i), "maduro " + i);
                Assert.AreEqual(c.g[i], c2.g[i], 1f / 255f + 1e-4f, "crecido " + i);
                Assert.LessOrEqual(c2.g[i], c.g[i] + 1e-6f, "guardar nunca regala crecimiento: " + i);
                Assert.AreEqual(c.raro[i], c2.raro[i], "tipo " + i);
            }
            Assert.AreEqual(c.Maduros(s), c2.Maduros(s2));
        }

        [Test]
        public void Recargar_no_regala_una_cosecha()
        {
            var s = ConHongos(); var c = new Cultivo(3);
            var lugares = new Vector2[Hongos.Total];
            for (int i = 0; i < Hongos.Total; i++) c.Juntar(s, i);          // juntaste todo: no queda nada maduro
            Assert.AreEqual(0, c.Maduros(s));
            c.Guardar(s);
            var c2 = new Cultivo(4); c2.Cargar(GameState.FromJson(JsonUtility.ToJson(s)));
            Assert.AreEqual(0, c2.Maduros(s), "antes, al volver a entrar estaban los 288 maduros");
        }

        [Test]
        public void Un_hongo_casi_maduro_no_se_guarda_como_maduro()
        {
            var s = ConHongos(); var c = new Cultivo(1);
            c.g[0] = 0.9999f; c.g[1] = 1f; c.g[2] = 0f;
            c.Guardar(s);
            Assert.Less(s.hongoG[0], Cultivo.MaduroGuardado);
            Assert.AreEqual(Cultivo.MaduroGuardado, s.hongoG[1]);
            Assert.AreEqual(0, s.hongoG[2]);
            var c2 = new Cultivo(1); c2.Cargar(s);
            Assert.IsFalse(c2.Maduro(0)); Assert.IsTrue(c2.Maduro(1)); Assert.AreEqual(0f, c2.g[2]);
        }

        [Test]
        public void Una_partida_de_antes_carga_con_todo_maduro_como_siempre()
        {
            // una v0.3.1 no trae hongoG ni la carga de la jaula
            var vieja = GameState.FromJson("{\"money\":1234,\"bag\":7,\"canasta\":[1,0,0,0,0,0]}");
            Assert.IsNotNull(vieja);
            var c = new Cultivo(1);
            for (int i = 0; i < Hongos.Total; i++) c.g[i] = 0.2f;
            Assert.IsFalse(c.Cargar(vieja));
            for (int i = 0; i < Hongos.Total; i++) { Assert.IsTrue(c.Maduro(i)); Assert.AreEqual(Hongos.Normal, c.raro[i]); }
            Assert.AreEqual(0, vieja.cargaN); Assert.AreEqual(0f, vieja.cargaValor);
            Assert.AreEqual(1234f, vieja.money); Assert.AreEqual(7, vieja.bag);
        }

        [Test]
        public void Un_guardado_roto_no_rompe_el_cultivo()
        {
            var s = ConHongos(); var c = new Cultivo(1);
            s.hongoG = new byte[10];
            Assert.IsFalse(c.Cargar(s), "otro tamaño: como si no viniera");
            s.hongoG = new byte[Hongos.Total]; s.hongoRaro = new byte[Hongos.Total];
            s.hongoRaro[3] = 200;   // un tipo que no existe
            Assert.IsTrue(c.Cargar(s));
            Assert.AreEqual(Hongos.Normal, c.raro[3]);
            s.hongoRaro = null;
            Assert.IsTrue(c.Cargar(s), "sin los tipos, salen todos normales");
            Assert.IsFalse(c.Cargar(null));
        }

        [Test]
        public void Un_cantero_nuevo_arranca_de_cero_y_no_toca_a_los_vecinos()
        {
            var c = new Cultivo(1);
            c.Poner(Cultivo.Indice(2, 1, 4), Hongos.Dorado);
            c.Plantar(2, 1);
            for (int k = 0; k < Hongos.PorCantero; k++) { Assert.AreEqual(0f, c.g[Cultivo.Indice(2, 1, k)]); Assert.AreEqual(Hongos.Normal, c.raro[Cultivo.Indice(2, 1, k)]); }
            Assert.IsTrue(c.Maduro(Cultivo.Indice(2, 0, 11))); Assert.IsTrue(c.Maduro(Cultivo.Indice(2, 2, 0)));
            c.Plantar(-1, 0); c.Plantar(0, 9); c.Plantar(99, 0);   // fuera de rango: nada
            Assert.IsTrue(c.Maduro(0));
        }

        [Test]
        public void El_dorado_que_chispea_es_el_maduro_mas_cercano()
        {
            var s = ConHongos(); var c = new Cultivo(1);
            var l = new Vector2[Hongos.Total];
            for (int i = 0; i < l.Length; i++) l[i] = new Vector2(i, 0);
            Assert.AreEqual(-1, c.DoradoCerca(s, l, Vector2.zero, 14f), "sin dorados");
            c.Poner(10, Hongos.Dorado); c.Poner(4, Hongos.Dorado); c.Poner(2, Hongos.Gigante);
            Assert.AreEqual(4, c.DoradoCerca(s, l, Vector2.zero, 14f));
            c.g[4] = 0.5f;
            Assert.AreEqual(10, c.DoradoCerca(s, l, Vector2.zero, 14f), "el que todavía crece no chispea");
            Assert.AreEqual(-1, c.DoradoCerca(s, l, Vector2.zero, 9f), "lejos, tampoco");
            var cerrada = new GameState();
            Assert.AreEqual(-1, c.DoradoCerca(cerrada, l, Vector2.zero, 14f), "sin la galería abierta no hay canteros");
            Assert.AreEqual(-1, c.DoradoCerca(s, null, Vector2.zero, 14f));
        }

        // ───────── la carga de la jaula ─────────

        [Test]
        public void La_carga_de_la_jaula_vuelve_al_cargar_la_partida()
        {
            var s = new GameState();
            var carga = new Carga();
            carga.Cargar(s, 30, 54000f); carga.Cargar(s, 12, 48000f);
            s.cargaN = carga.N; s.cargaValor = carga.Valor; s.cargaHongos = 12;
            var s2 = GameState.FromJson(JsonUtility.ToJson(s));
            var c2 = new Carga(); c2.Poner(s2.cargaN, s2.cargaValor);
            Assert.AreEqual(42, c2.N); Assert.AreEqual(102000f, c2.Valor, 0.5f);
            Assert.IsFalse(c2.Enviada, "vuelve quieta: se manda con R o se vende al subir");
            Assert.AreEqual(12, Hongos.DeLaCarga(c2.N, s2.cargaHongos));
            float v = c2.Vender(out int n);
            Assert.AreEqual(42, n); Assert.AreEqual(102000f, v, 0.5f);
        }

        [Test]
        public void Una_carga_rota_no_inventa_plata()
        {
            var c = new Carga();
            c.Poner(-5, 9000f); Assert.AreEqual(0, c.N); Assert.AreEqual(0f, c.Valor, "sin bultos no hay valor");
            c.Poner(3, -10f); Assert.AreEqual(3, c.N); Assert.AreEqual(0f, c.Valor);
        }

        [Test]
        public void La_jaula_dice_lo_que_lleva()
        {
            Assert.AreEqual("12 cogollos", Hongos.CargaTexto(12, 0));
            Assert.AreEqual("1 cogollo", Hongos.CargaTexto(1, 0));
            Assert.AreEqual("12 hongos", Hongos.CargaTexto(12, 12));
            Assert.AreEqual("1 hongo", Hongos.CargaTexto(1, 1));
            Assert.AreEqual("9 cogollos y 3 hongos", Hongos.CargaTexto(12, 3));
            Assert.AreEqual("12 hongos", Hongos.CargaTexto(12, 40), "nunca más hongos que bultos");
            Assert.AreEqual(0, Hongos.DeLaCarga(-3, 5)); Assert.AreEqual(0, Hongos.DeLaCarga(5, -2));
        }

        // ───────── el montacargas ─────────

        [Test]
        public void La_H_lleva_a_la_otra_parada()
        {
            Assert.AreEqual(-1, Cueva.OtraParada(false, Cueva.ParadaCampo), "sin los hongos abiertos no hay otra");
            Assert.AreEqual(-1, Cueva.OtraParada(false, Cueva.ParadaMacetas));
            Assert.AreEqual(Cueva.ParadaHongos, Cueva.OtraParada(true, Cueva.ParadaCampo));
            Assert.AreEqual(Cueva.ParadaHongos, Cueva.OtraParada(true, Cueva.ParadaMacetas));
            Assert.AreEqual(Cueva.ParadaMacetas, Cueva.OtraParada(true, Cueva.ParadaHongos));
        }

        // ───────── la vagoneta ─────────

        [Test]
        public void A_la_vagoneta_te_subis_solo_desde_su_piso()
        {
            var carro = new Vector3(-8.8f, -59.9f, 2.1f);
            Assert.IsTrue(Vagoneta.AlAlcance(carro + new Vector3(1.5f, 0.1f, 1.0f), carro));
            Assert.IsFalse(Vagoneta.AlAlcance(carro + new Vector3(3f, 0, 0), carro), "lejos");
            // el caso: parado en la galería de hongos, 35 m justo debajo
            var enHongos = new Vector3(carro.x + 0.5f, carro.y - (Cueva.HondoHongos - Cueva.Hondo), carro.z);
            Assert.IsFalse(Vagoneta.AlAlcance(enHongos, carro), "desde los hongos la E no te sube a la vagoneta de las macetas");
            Assert.IsTrue(Vagoneta.AlAlcance(carro + new Vector3(0, 1.2f, 0), carro), "un desnivel del piso no la esconde");
            Assert.Less(Vagoneta.AlcanceAlto, Cueva.HondoHongos - Cueva.Hondo);
        }
    }
}
