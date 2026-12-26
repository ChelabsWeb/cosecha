using System.Collections.Generic;
using NUnit.Framework;
using E = Cosecha.Pendientes.Estado;
using T = Cosecha.Pendientes.Tipo;

namespace Cosecha.Tests
{
    // Lo pendiente del HUD: qué fichas se ven, en qué estado y en qué orden (Pendientes.cs).
    public sealed class PendientesTests
    {
        static GameState Nueva() => new GameState();

        // Una partida con la deuda saldada y los grupos pedidos prendidos (lámpara de sodio).
        static GameState Cueva(params int[] grupos)
        {
            var s = Nueva(); s.cuotas = Deuda.Cuotas;
            foreach (int g in grupos) s.SetLv(Macetas.KeyLuz(g), 1);
            return s;
        }

        static void Encargo(GameState s, float resta, int pide = 10, int lleva = 3) { s.encRaza = 1; s.encPide = pide; s.encLleva = lleva; s.encResta = resta; }
        static void Pedido(GameState s, int noches, int pide = 130) { s.ranRaza = 1; s.ranPide = pide; s.ranNoches = noches; }
        static T[] Tipos(List<Pendientes.Ficha> l) { var r = new T[l.Count]; for (int i = 0; i < r.Length; i++) r[i] = l[i].Tipo; return r; }

        // ───────── la cuota: cuatro estados ─────────
        [TestCase(false, false, false, E.Normal)]
        [TestCase(false, false, true, E.Lista)]
        [TestCase(false, true, false, E.Aviso)]
        [TestCase(false, true, true, E.Aviso)]
        [TestCase(true, true, false, E.Urgente)]
        [TestCase(true, true, true, E.Urgente)]
        public void Cuota_estado(bool vencida, bool apuro, bool alcanza, E espera) => Assert.AreEqual(espera, Pendientes.Cuota(vencida, apuro, alcanza));

        [Test]
        public void Cuota_corriendo_muestra_el_reloj_y_la_barra()
        {
            var s = Nueva();
            Assert.AreEqual(E.Normal, Pendientes.Cuota(s));
            Assert.AreEqual(Encargos.Reloj(Deuda.Plazo[0]), Pendientes.CuotaDato(s));
            Assert.IsTrue(Pendientes.CuotaConBarra(s));
        }

        [Test]
        public void Cuota_lista_manda_al_mostrador_y_ya_no_lleva_barra()
        {
            var s = Nueva(); s.money = Deuda.Proxima(s);
            Assert.AreEqual(E.Lista, Pendientes.Cuota(s));
            Assert.AreEqual("pagala en el mostrador", Pendientes.CuotaDato(s));
            Assert.IsFalse(Pendientes.CuotaConBarra(s));
        }

        [Test]
        public void Cuota_por_vencer_avisa_en_el_ultimo_minuto()
        {
            var s = Nueva(); s.cuotaT = Deuda.Plazo[0] - 45;
            Assert.AreEqual(E.Aviso, Pendientes.Cuota(s));
            Assert.AreEqual("vence en 0:45", Pendientes.CuotaDato(s));
            Assert.IsTrue(Pendientes.CuotaConBarra(s));
            s.cuotaT = Deuda.Plazo[0] - Deuda.Apuro - 1;
            Assert.AreEqual(E.Normal, Pendientes.Cuota(s));
        }

        [Test]
        public void Cuota_por_vencer_con_la_plata_junta_apura_a_pagar()
        {
            var s = Nueva(); s.cuotaT = Deuda.Plazo[0] - 45; s.money = 5000;
            Assert.AreEqual(E.Aviso, Pendientes.Cuota(s));
            Assert.AreEqual("pagala ya · 0:45", Pendientes.CuotaDato(s));
            Assert.IsFalse(Pendientes.CuotaConBarra(s));
        }

        [Test]
        public void Cuota_vencida_dice_cuando_suma_el_proximo_recargo()
        {
            var s = Nueva(); s.cuotaT = Deuda.Plazo[0] + 40; Deuda.Tick(s, 0);
            Assert.AreEqual(E.Urgente, Pendientes.Cuota(s));
            Assert.AreEqual(1, s.recargos);
            Assert.AreEqual("vencida · suma 10 % en 1:20", Pendientes.CuotaDato(s));
            Assert.IsFalse(Pendientes.CuotaConBarra(s));
            s.recargos = Deuda.MaxRecargos;
            Assert.AreEqual("vencida", Pendientes.CuotaDato(s));
        }

        [Test]
        public void Cuota_saldada_no_dice_nada()
        {
            var s = Cueva();
            Assert.AreEqual("", Pendientes.CuotaDato(s));
            Assert.AreEqual("", Pendientes.CuotaDato(null));
            Assert.IsFalse(Pendientes.CuotaConBarra(s));
            Assert.IsFalse(Pendientes.CuotaConBarra(null));
        }

        // ───────── encargo y pedido ─────────
        [TestCase(90f, E.Normal)]
        [TestCase(20f, E.Normal)]
        [TestCase(19.9f, E.Aviso)]
        [TestCase(0f, E.Aviso)]
        public void Encargo_avisa_en_los_ultimos_segundos(float resta, E espera) => Assert.AreEqual(espera, Pendientes.Encargo(resta));

        [TestCase(3, E.Normal)]
        [TestCase(2, E.Normal)]
        [TestCase(1, E.Aviso)]
        [TestCase(0, E.Aviso)]
        public void Pedido_avisa_la_ultima_noche(int noches, E espera) => Assert.AreEqual(espera, Pendientes.Pedido(noches));

        [Test]
        public void Encargo_titulo_y_cuenta()
        {
            var s = Nueva();
            Assert.AreEqual("", Pendientes.EncargoTitulo(s));
            Assert.AreEqual("", Pendientes.EncargoCuenta(s));
            Encargo(s, 60, 10, 3);
            Assert.AreEqual("10 de " + Razas.Nombres[0], Pendientes.EncargoTitulo(s));
            Assert.AreEqual("3/10", Pendientes.EncargoCuenta(s));
            s.encLleva = 14;
            Assert.AreEqual("10/10", Pendientes.EncargoCuenta(s));
            StringAssert.DoesNotContain("Traeme", Pendientes.EncargoTitulo(s));
        }

        // ───────── la humedad, por excepción ─────────
        [TestCase(0f, E.Normal)]
        [TestCase(0.5f, E.Normal)]
        [TestCase(0.52f, E.Aviso)]
        [TestCase(0.6f, E.Aviso)]
        [TestCase(0.61f, E.Urgente)]
        [TestCase(1f, E.Urgente)]
        public void Humedad_de_un_grupo(float h, E espera) => Assert.AreEqual(espera, Pendientes.DeHumedad(h));

        [Test]
        public void Sin_grupos_en_problemas_no_hay_ficha()
        {
            var s = Cueva(0, 1, 2);
            s.humedad[0] = 0.13f; s.humedad[1] = 0.3f; s.humedad[2] = 0.5f;
            var g = Pendientes.Humedades(s);
            Assert.AreEqual(E.Normal, g.Estado);
            Assert.AreEqual(-1, g.Peor);
            Assert.AreEqual("", Pendientes.MohoTitulo(g));
            Assert.AreEqual("", Pendientes.MohoDato(g));
            Assert.AreEqual(0, Pendientes.Todos(s, true).Count);
        }

        [Test]
        public void Un_grupo_con_moho_se_nombra_con_su_porcentaje()
        {
            var s = Cueva(0, 1, 2);
            s.humedad[1] = 0.78f;
            var g = Pendientes.Humedades(s);
            Assert.AreEqual(E.Urgente, g.Estado);
            Assert.AreEqual(1, g.Peor);
            Assert.AreEqual("Grupo 2", Pendientes.MohoTitulo(g));
            Assert.AreEqual(Humedad.Pct(0.78f) + " · moho", Pendientes.MohoDato(g));
            Assert.IsTrue(g.Tiene(1)); Assert.IsFalse(g.Tiene(0));
        }

        [Test]
        public void Un_grupo_cerca_del_umbral_avisa_antes()
        {
            var s = Cueva(3);
            s.humedad[3] = 0.55f;
            var g = Pendientes.Humedades(s);
            Assert.AreEqual(E.Aviso, g.Estado);
            Assert.AreEqual("Grupo 4", Pendientes.MohoTitulo(g));
            Assert.AreEqual(Humedad.Pct(0.55f) + " · casi moho", Pendientes.MohoDato(g));
        }

        [Test]
        public void Varios_con_moho_van_en_una_sola_ficha()
        {
            var s = Cueva(0, 1, 2, 3);
            s.humedad[0] = 0.7f; s.humedad[1] = 0.95f; s.humedad[3] = 0.65f; s.humedad[2] = 0.55f;
            var g = Pendientes.Humedades(s);
            Assert.AreEqual(E.Urgente, g.Estado);
            Assert.AreEqual(1, g.Peor);
            Assert.AreEqual("Moho", Pendientes.MohoTitulo(g));
            Assert.AreEqual("grupos 1, 2 y 4", Pendientes.MohoDato(g));
            Assert.IsFalse(g.Tiene(2), "el que solo está cerca no se nombra si hay otros con moho");
        }

        [Test]
        public void Varios_cerca_sin_moho()
        {
            var s = Cueva(0, 2);
            s.humedad[0] = 0.56f; s.humedad[2] = 0.58f;
            var g = Pendientes.Humedades(s);
            Assert.AreEqual(E.Aviso, g.Estado);
            Assert.AreEqual(2, g.Peor);
            Assert.AreEqual("Humedad", Pendientes.MohoTitulo(g));
            Assert.AreEqual("grupos 1 y 3", Pendientes.MohoDato(g));
        }

        [Test]
        public void Los_grupos_apagados_no_cuentan()
        {
            var s = Cueva(0);
            s.humedad[4] = 1f;
            Assert.AreEqual(E.Normal, Pendientes.Humedades(s).Estado);
            Assert.AreEqual(E.Normal, Pendientes.Humedades(null).Estado);
        }

        [TestCase(0, "")]
        [TestCase(1, "1")]
        [TestCase(0b101, "1 y 3")]
        [TestCase(0b1011, "1, 2 y 4")]
        [TestCase(0b111111, "1, 2, 3, 4, 5 y 6")]
        public void Enumerar(int mascara, string espera) => Assert.AreEqual(espera, Pendientes.Enumerar(mascara));

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(0b101101, 4)]
        public void Cuantos(int mascara, int espera) => Assert.AreEqual(espera, Pendientes.Cuantos(mascara));

        // ───────── cuáles se ven y en qué orden ─────────
        [Test]
        public void Partida_nueva_solo_la_cuota()
        {
            var l = Pendientes.Lista(Nueva(), false);
            CollectionAssert.AreEqual(new[] { T.Cuota }, Tipos(l));
            Assert.AreEqual(E.Normal, l[0].Estado);
            Assert.AreEqual(0, Pendientes.Lista(null, false).Count);
        }

        [Test]
        public void A_igual_estado_va_primero_lo_que_vence_antes()
        {
            var s = Nueva(); Encargo(s, 102);
            CollectionAssert.AreEqual(new[] { T.Encargo, T.Cuota }, Tipos(Pendientes.Lista(s, false)));
            s.cuotaT = Deuda.Plazo[0] - 80;
            CollectionAssert.AreEqual(new[] { T.Cuota, T.Encargo }, Tipos(Pendientes.Lista(s, false)));
        }

        [Test]
        public void Lo_urgente_sube_arriba_de_todo()
        {
            var s = Nueva(); Encargo(s, 15);
            CollectionAssert.AreEqual(new[] { T.Encargo, T.Cuota }, Tipos(Pendientes.Lista(s, false)), "el encargo avisa, la cuota corre");
            s.cuotaT = Deuda.Plazo[0] + 5;
            var l = Pendientes.Lista(s, false);
            CollectionAssert.AreEqual(new[] { T.Cuota, T.Encargo }, Tipos(l), "vencida le gana al aviso");
            Assert.AreEqual(E.Urgente, l[0].Estado);
            Assert.Less(l[0].Segundos, 0);
        }

        [Test]
        public void La_cuota_lista_va_antes_que_lo_que_solo_corre()
        {
            var s = Nueva(); Encargo(s, 30); s.money = 100000;
            CollectionAssert.AreEqual(new[] { T.Cuota, T.Encargo }, Tipos(Pendientes.Lista(s, false)));
        }

        [Test]
        public void El_pedido_y_la_humedad_solo_abajo()
        {
            var s = Cueva(0); Pedido(s, 2); s.humedad[0] = 0.9f;
            Assert.AreEqual(0, Pendientes.Lista(s, false).Count);
            CollectionAssert.AreEqual(new[] { T.Moho, T.Pedido }, Tipos(Pendientes.Lista(s, true)));
        }

        [Test]
        public void Sin_reloj_desempata_el_tipo()
        {
            var s = Cueva(0); Pedido(s, 1); s.humedad[0] = 0.55f;
            CollectionAssert.AreEqual(new[] { T.Pedido, T.Moho }, Tipos(Pendientes.Lista(s, true)), "los dos avisan y ninguno tiene reloj");
        }

        [Test]
        public void Con_todo_a_la_vez_se_ven_tres_y_la_columna_no_pasa_de_cinco()
        {
            // el estado que fuerza el admin: cuota vencida, encargo, moho y pedido juntos
            var s = Nueva(); s.SetLv(Macetas.KeyLuz(1), 1); s.humedad[1] = 0.9f;
            s.cuotaT = Deuda.Plazo[0] + 1; Encargo(s, 90); Pedido(s, 3);
            var todos = Pendientes.Todos(s, true);
            CollectionAssert.AreEqual(new[] { T.Cuota, T.Moho, T.Encargo, T.Pedido }, Tipos(todos));
            var l = Pendientes.Lista(s, true);
            Assert.AreEqual(Pendientes.Tope, l.Count);
            CollectionAssert.AreEqual(new[] { T.Cuota, T.Moho, T.Encargo }, Tipos(l));
            Assert.AreEqual(1, Pendientes.Sobran(todos.Count));
            Assert.LessOrEqual(2 + l.Count, 5, "plata, carga y las fichas");
        }

        [Test]
        public void Lo_que_queda_afuera_es_lo_menos_apurado()
        {
            var s = Nueva(); s.SetLv(Macetas.KeyLuz(0), 1); s.humedad[0] = 0.55f;
            Encargo(s, 200); Pedido(s, 1);
            // cuota corriendo (540 s), encargo corriendo (200 s), pedido avisa, humedad avisa
            CollectionAssert.AreEqual(new[] { T.Pedido, T.Moho, T.Encargo }, Tipos(Pendientes.Lista(s, true)));
        }

        [Test]
        public void Forzar_en_la_chacra_deja_la_cuota_vencida_y_un_encargo()
        {
            var s = Nueva(); s.plantas[0] = 8;
            Assert.AreEqual(2, Pendientes.Forzar(s, 0.3f));
            var l = Pendientes.Lista(s, true);
            CollectionAssert.AreEqual(new[] { T.Cuota, T.Encargo }, Tipos(l));
            Assert.AreEqual(E.Urgente, l[0].Estado);
            Assert.AreEqual(1, s.recargos);
            Assert.AreEqual(0, Pendientes.Forzar(null, 0.3f));
        }

        [Test]
        public void Forzar_con_la_cueva_abierta_junta_los_cuatro_y_se_ven_tres()
        {
            var s = Nueva(); Admin.TodoElJuego(s);
            Assert.IsTrue(Deuda.Saldada(s));
            Assert.AreEqual(4, Pendientes.Forzar(s, 0.3f));
            Assert.IsFalse(Deuda.Saldada(s), "vuelve a deber la última cuota");
            CollectionAssert.AreEqual(new[] { T.Cuota, T.Moho, T.Encargo, T.Pedido }, Tipos(Pendientes.Todos(s, true)));
            Assert.AreEqual(Pendientes.Tope, Pendientes.Lista(s, true).Count);
            Assert.AreEqual(4, Pendientes.Forzar(s, 0.7f), "apretarlo dos veces no rompe nada");
        }

        [Test]
        public void Reusa_la_lista_que_le_pasan()
        {
            var l = new List<Pendientes.Ficha> { new Pendientes.Ficha(T.Moho, E.Urgente) };
            Assert.AreSame(l, Pendientes.Lista(Nueva(), false, l));
            Assert.AreEqual(1, l.Count);
            Assert.AreEqual(T.Cuota, l[0].Tipo);
        }

        [Test]
        public void Comparar_es_un_orden()
        {
            var a = new Pendientes.Ficha(T.Cuota, E.Urgente, -3);
            var b = new Pendientes.Ficha(T.Encargo, E.Aviso, 10);
            var c = new Pendientes.Ficha(T.Pedido, E.Aviso);
            var d = new Pendientes.Ficha(T.Moho, E.Aviso);
            Assert.Less(Pendientes.Comparar(a, b), 0);
            Assert.Greater(Pendientes.Comparar(b, a), 0);
            Assert.Less(Pendientes.Comparar(b, c), 0);
            Assert.Less(Pendientes.Comparar(c, d), 0);
            Assert.AreEqual(0, Pendientes.Comparar(c, c));
            Assert.AreEqual(Pendientes.SinReloj, c.Segundos);
        }

        [TestCase(0, 0)]
        [TestCase(3, 0)]
        [TestCase(4, 1)]
        public void Sobran(int cuantas, int espera) => Assert.AreEqual(espera, Pendientes.Sobran(cuantas));
    }
}
