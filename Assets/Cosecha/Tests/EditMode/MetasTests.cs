using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // Las metas de cogollos (26/12, ROADMAP §9 tanda G3): los escalones, el premio, el cartel de la plaza y la ficha del HUD.
    public sealed class MetasTests
    {
        static GameState Con(int vendidos, float ganado = 0, int metas = 0) => new GameState { sold = vendidos, earned = ganado, metas = metas };

        // ---------- los escalones ----------
        [TestCase(0, 100)]
        [TestCase(1, 250)]
        [TestCase(2, 500)]
        [TestCase(3, 1000)]
        [TestCase(6, 10000)]
        [TestCase(8, 50000)]
        [TestCase(12, 1000000)]
        [TestCase(21, 1000000000)]
        [TestCase(-3, 100)]
        [TestCase(99, 1000000000)]
        public void Cuantos_cogollos_pide(int meta, int pide) => Assert.AreEqual(pide, Metas.Cogollos(meta));

        [Test]
        public void Cada_meta_pide_mas_que_la_anterior_y_ninguna_se_va_de_rango()
        {
            for (int i = 1; i < Metas.Cuantas; i++)
            {
                Assert.Greater(Metas.Cogollos(i), Metas.Cogollos(i - 1));
                Assert.LessOrEqual(Metas.Cogollos(i) / (float)Metas.Cogollos(i - 1), 2.5f, "sin saltos largos");
            }
        }

        [Test]
        public void Partida_nueva_apunta_a_la_primera()
        {
            var s = new GameState();
            Assert.AreEqual(0, Metas.Cumplidas(s)); Assert.AreEqual(100, Metas.Proxima(s)); Assert.IsFalse(Metas.Llego(s)); Assert.AreEqual(0f, Metas.Avance(s));
            s.sold = 25; Assert.AreEqual(0.25f, Metas.Avance(s), 1e-5f);
            s.sold = 5000; Assert.AreEqual(1f, Metas.Avance(s), "nunca se pasa de la barra");
        }

        [TestCase(0, 0)]
        [TestCase(99, 0)]
        [TestCase(100, 1)]
        [TestCase(21487, 7)]
        [TestCase(int.MaxValue, Metas.Cuantas)]
        public void Pasadas(int vendidos, int metas) => Assert.AreEqual(metas, Metas.Pasadas(vendidos));

        // ---------- cumplirlas ----------
        [Test]
        public void Al_llegar_paga_la_parte_de_lo_ganado_una_sola_vez()
        {
            var s = Con(99, 200); s.money = 50;
            Assert.AreEqual(-1, Metas.Cumplir(s, out float premio)); Assert.AreEqual(0f, premio); Assert.AreEqual(50f, s.money);
            s.sold = 100;
            Assert.IsTrue(Metas.Llego(s));
            Assert.AreEqual(0, Metas.Cumplir(s, out premio));
            Assert.AreEqual(200 * Metas.Parte, premio, 1e-4f); Assert.AreEqual(50 + premio, s.money, 1e-4f); Assert.AreEqual(200 + premio, s.earned, 1e-4f);
            Assert.AreEqual(1, s.metas); Assert.AreEqual(250, Metas.Proxima(s));
            Assert.AreEqual(-1, Metas.Cumplir(s, out _), "la misma no se cobra dos veces");
        }

        [Test]
        public void Una_venta_enorme_cumple_varias()
        {
            var s = Con(1200, 1000); var l = new List<int>();
            for (int i = Metas.Cumplir(s, out _); i >= 0; i = Metas.Cumplir(s, out _)) l.Add(i);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, l); Assert.AreEqual(2500, Metas.Proxima(s));
        }

        [Test]
        public void Despues_de_la_ultima_no_hay_mas()
        {
            var s = Con(1000000000, 1e12f, Metas.Cuantas - 1);
            Assert.AreEqual(Metas.Cuantas - 1, Metas.Cumplir(s, out _));
            Assert.IsTrue(Metas.Todas(s)); Assert.AreEqual(0, Metas.Proxima(s)); Assert.IsFalse(Metas.Llego(s)); Assert.AreEqual(1f, Metas.Avance(s)); Assert.AreEqual(0f, Metas.Premio(s));
            Assert.AreEqual("", Metas.Dato(s)); StringAssert.Contains("Todas", Metas.Cartel(s));
            Assert.IsFalse(Admin.Meta(s));
        }

        [Test]
        public void Sin_partida_no_rompe()
        {
            Assert.AreEqual(0, Metas.Cumplidas(null)); Assert.IsFalse(Metas.Llego(null)); Assert.AreEqual(0f, Metas.Avance(null)); Assert.AreEqual(0f, Metas.Premio(null)); Assert.AreEqual("", Metas.Dato(null));
            Assert.AreEqual(-1, Metas.Cumplir(null, out _));
        }

        [TestCase(0f, 1f)]
        [TestCase(0.4f, 1f)]
        [TestCase(6.4f, 6f)]
        [TestCase(64.4f, 64f)]
        [TestCase(384.7f, 380f)]
        [TestCase(11582f, 12000f)]
        [TestCase(453669f, 450000f)]
        [TestCase(float.NaN, 1f)]
        public void El_premio_va_con_dos_cifras(float v, float espera) => Assert.AreEqual(espera, Metas.Redondo(v), espera * 1e-5f);

        // El premio ayuda, no paga la deuda: con lo que se gana en la chacra entera no llega ni a un cuarto de la última cuota.
        [Test]
        public void El_premio_mas_grande_de_la_chacra_no_paga_la_ultima_cuota() =>
            Assert.Less(Metas.Premio(Con(50000, Deuda.Total * 2, 8)), Deuda.Monto[Deuda.Cuotas - 1] / 4);

        // ---------- el guardado ----------
        [Test]
        public void Las_partidas_de_antes_no_cobran_de_golpe_las_que_ya_pasaron()
        {
            var s = GameState.FromJson("{\"money\":10,\"sold\":21487,\"earned\":184108}");
            Assert.AreEqual(7, s.metas); Assert.AreEqual(25000, Metas.Proxima(s)); Assert.IsFalse(Metas.Llego(s)); Assert.AreEqual(10f, s.money);
        }

        [Test]
        public void Se_guardan_con_la_partida()
        {
            var s = GameState.FromJson(JsonUtility.ToJson(Con(1200, 900, 2)));
            Assert.AreEqual(2, s.metas); Assert.IsTrue(Metas.Llego(s), "la que quedó sin cobrar se cobra al volver");
            Assert.AreEqual(Metas.Cuantas, GameState.FromJson("{\"sold\":5,\"metas\":900}").metas); Assert.AreEqual(0, GameState.FromJson("{\"sold\":5,\"metas\":-4}").metas);
        }

        // ---------- textos ----------
        [Test]
        public void Lo_que_dicen_el_cartel_el_aviso_y_el_HUD()
        {
            var s = Con(642, 0, 3);
            Assert.AreEqual("642 de 1.000", Metas.Dato(s)); Assert.AreEqual("Próxima meta: 1.000", Metas.Cartel(s));
            Assert.AreEqual("Meta cumplida: 1.000 cogollos vendidos. Cobraste $380.", Metas.Aviso(3, 380));
            Assert.AreEqual("¡Llegaste a 2,5 M!", Metas.Festejo(13));
            Assert.AreEqual("1,2 M de 2,5 M", Metas.Dato(Con(1204000, 0, 13)));
        }

        // ---------- la ficha del HUD ----------
        [Test]
        public void La_ficha_aparece_con_la_primera_venta_y_va_ultima()
        {
            Assert.AreEqual(1, Pendientes.Lista(new GameState(), false).Count);
            var s = Con(1); s.money = 1000; s.encRaza = 1; s.encPide = 10; s.encResta = 90;
            var l = Pendientes.Lista(s, false);
            Assert.AreEqual(3, l.Count); Assert.AreEqual(Pendientes.Tipo.Meta, l[2].Tipo); Assert.AreEqual(Pendientes.Estado.Normal, l[2].Estado);
            s.cuotas = Deuda.Cuotas; s.encRaza = 0;
            Assert.AreEqual(Pendientes.Tipo.Meta, Pendientes.Lista(s, false)[0].Tipo, "saldada la deuda, la meta sigue");
            s.metas = Metas.Cuantas; Assert.AreEqual(0, Pendientes.Lista(s, false).Count);
        }

        [Test]
        public void La_ficha_deja_su_lugar_si_hay_tres_cosas_mas()
        {
            var s = Con(500); s.SetLv(Macetas.KeyLuz(0), 1); s.humedad[0] = 0.9f; s.encRaza = 1; s.encPide = 10; s.encResta = 90;
            Assert.AreEqual(4, Pendientes.Todos(s, true).Count);
            foreach (var f in Pendientes.Lista(s, true)) Assert.AreNotEqual(Pendientes.Tipo.Meta, f.Tipo);
        }

        // ---------- el cartel ----------
        [Test]
        public void El_cartel_se_lee_desde_el_club_el_corral_1_los_locales_y_el_norte()
        {
            foreach (var p in new[] { Pueblo.Mostrador(Local.Club), Corrales.Tranquera(0), Pueblo.Mostrador(Local.Vivero), Pueblo.Mostrador(Local.Taller), new Vector2(0, 44f) })
                Assert.Greater(Mathf.Abs(Vector2.Dot((p - Pueblo.Isla).normalized, Pueblo.MetasFrente)), 0.45f, $"de frente o casi desde {p}");
        }

        [Test]
        public void Desde_el_club_la_tabla_queda_por_encima_del_cartel_del_taller()
        {
            const float Ojos = 1.65f, TopeTaller = 4.6f;   // el borde de arriba del cartel de un local (SceneBuilder.Pueblo)
            Vector2 club = new Vector2(0, -5.6f);
            float tabla = (Pueblo.MetasTabla - Pueblo.MetasAlto / 2 - Ojos) / Vector2.Distance(club, Pueblo.Isla);
            float taller = (TopeTaller - Ojos) / Vector2.Distance(club, Pueblo.OrigenDe(Local.Taller));
            Assert.Greater(tabla, taller);
        }

        [Test]
        public void El_cartel_no_tapa_el_paso()
        {
            Assert.IsTrue(Pueblo.Ocupa(Pueblo.Isla, 0)); Assert.IsFalse(Pueblo.Ocupa(Pueblo.Isla + new Vector2(1.2f, 0), 0.4f));
            Assert.Less(Pueblo.MetasBase / 2, Pueblo.IslaR, "entra en el cantero");
            Assert.IsFalse(Bloqueos.Libre(Pueblo.Isla, Pueblo.Cajas(), 0));
            foreach (var l in Pueblo.Nuevos) Assert.IsFalse(Pueblo.Corta(Pueblo.MetasPlanta, 0.4f, Pueblo.Mostrador(Local.Club), Pueblo.Mostrador(l)), "del club a " + l + " se va derecho");
        }

        [Test]
        public void El_cogollo_crece_con_cada_meta()
        {
            for (int i = 1; i <= Metas.Cuantas; i++) Assert.Greater(Metas.Alto(i), Metas.Alto(i - 1));
            Assert.AreEqual(Metas.Alto(Metas.Cuantas), Metas.Alto(500)); Assert.Less(Metas.Alto(Metas.Cuantas), 3.5f);
            Assert.AreEqual(0f, MetasVista.Rebote(0), 1e-4f); Assert.AreEqual(1f, MetasVista.Rebote(1), 1e-4f); Assert.Greater(MetasVista.Rebote(0.7f), 1f, "se pasa un poco y vuelve");
        }

        // ---------- el admin ----------
        [Test]
        public void El_admin_deja_lo_vendido_justo_en_la_meta()
        {
            var s = Con(40);
            Assert.IsTrue(Admin.Meta(s)); Assert.AreEqual(100, s.sold); Assert.AreEqual(0, s.metas, "se cumple jugando");
            Assert.IsTrue(Metas.Llego(s));
        }
    }
}
