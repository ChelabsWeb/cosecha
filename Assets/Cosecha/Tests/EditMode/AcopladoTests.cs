using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // El acoplado del cuatri (26/12, ROADMAP §9 tanda G4): la compra, la carga, dónde conviene descargar, el volcado y cómo sigue al cuatri.
    public sealed class AcopladoTests
    {
        static GameState Con(bool acoplado = true)
        {
            var s = new GameState { money = 1e6f };
            foreach (var t in new[] { "tijeras", "aspi", Vehiculos.Bici, Vehiculos.Cuatri }) s.Give(t);
            if (acoplado) s.Give(Acoplado.Item);
            return s;
        }

        // ---------- la compra ----------
        [Test]
        public void Se_compra_en_el_taller_despues_del_cuatri()
        {
            var s = new GameState { money = 1e6f }; s.Give("tijeras"); s.Give("aspi"); s.Give(Vehiculos.Bici);
            CollectionAssert.Contains(Tienda.Claves(s, Pestana.Taller), Acoplado.Item);
            Assert.IsFalse(Economy.CanBuy(s, Acoplado.Item, out float costo, out string trabado));
            Assert.AreEqual(Acoplado.Costo, costo); StringAssert.Contains("Cuatriciclo", trabado);
            s.Give(Vehiculos.Cuatri);
            Assert.IsTrue(Economy.TryBuy(s, Acoplado.Item)); Assert.AreEqual(1e6f - Acoplado.Costo, s.money);
            Assert.IsTrue(Acoplado.Tiene(s)); Assert.AreEqual(Local.Taller, Tienda.Vende(Acoplado.Item));
            CollectionAssert.DoesNotContain(Tienda.Claves(s, Pestana.Taller), Acoplado.Item);
        }

        [Test]
        public void Sin_el_cuatri_no_hay_acoplado()
        {
            var s = new GameState(); s.Give(Acoplado.Item);
            Assert.IsFalse(Acoplado.Tiene(s)); Assert.IsFalse(Acoplado.Tiene(null)); Assert.AreEqual(0, Acoplado.Carga(null));
        }

        [Test]
        public void Lleva_mas_que_cualquier_tanque()
        {
            var s = Con(); s.Give("carre"); s.SetLv("moch", 8);
            Assert.Greater(Acoplado.Cap, 2 * Economy.Capacity(s));
        }

        // ---------- la carga ----------
        [Test]
        public void Lo_tuyo_y_lo_de_los_empleados_se_cuentan_aparte()
        {
            var s = Con();
            Acoplado.Cargar(s, 100, 200f, 1, true); Acoplado.Cargar(s, 50, 400f, 3, false);
            Assert.AreEqual(150, Acoplado.Carga(s)); Assert.AreEqual(600f, s.acoValor, 1e-3f); Assert.AreEqual(100, Acoplado.Tuyos(s));
            Assert.AreEqual(3, s.acoRaza, "se ve la mejor raza que lleva"); Assert.AreEqual(Acoplado.Cap - 150, Acoplado.Lugar(s));
            Assert.AreEqual(150f / Acoplado.Cap, Acoplado.Avance(s), 1e-5f);
            Acoplado.Cargar(s, 0, 50f, 5, true); Acoplado.Cargar(s, -3, 50f, 5, true); Acoplado.Cargar(null, 5, 1, 1, true);
            Assert.AreEqual(150, Acoplado.Carga(s)); Assert.AreEqual(600f, s.acoValor, 1e-3f);
        }

        [Test]
        public void Las_razas_de_la_cueva_tambien_entran()
        {
            var s = Con();
            Acoplado.Cargar(s, 10, 100f, Razas.Count + 2, true);
            Assert.AreEqual(10, Acoplado.Tuyos(s)); Assert.AreEqual(Razas.Count + 2, s.acoRaza);
            var b = Acoplado.Sacar(s, 10, 0);
            Assert.AreEqual(10, b.n); Assert.AreEqual(0, b.delEncargo); Assert.AreEqual(0, Acoplado.Tuyos(s));
        }

        [Test]
        public void Lo_que_venia_volando_entra_aunque_se_pase()
        {
            var s = Con();
            Acoplado.Cargar(s, Acoplado.Cap - 1, 10f, 0, false); Assert.IsFalse(Acoplado.Lleno(s));
            Acoplado.Cargar(s, 96, 10f, 0, false);
            Assert.IsTrue(Acoplado.Lleno(s)); Assert.AreEqual(0, Acoplado.Lugar(s)); Assert.AreEqual(1f, Acoplado.Avance(s));
            Assert.AreEqual(Acoplado.Cap + 95, Acoplado.Carga(s));
        }

        // ---------- volcar ----------
        [Test]
        public void Volcado_entero_paga_todo_mas_el_premio_sin_perder_ninguno()
        {
            foreach (int junta in new[] { 1, 5, 25, 100, 500 })
            {
                var s = Con();
                Acoplado.Cargar(s, 1234, 5678f, 2, true); Acoplado.Cargar(s, 777, 999f, 0, false);
                int tam = Acoplado.Tamano(Acoplado.Carga(s), junta), n = 0, bultos = 0; float v = 0;
                while (Acoplado.Carga(s) > 0 && bultos < 100) { var b = Acoplado.Sacar(s, tam, -1); n += b.n; v += b.valor; bultos++; Assert.LessOrEqual(b.n, tam); }
                Assert.AreEqual(2011, n); Assert.AreEqual((5678f + 999f) * Acoplado.Premio, v, 0.5f);
                Assert.LessOrEqual(bultos, Acoplado.BultosMax + 1, "de a " + junta); Assert.AreEqual(0f, s.acoValor); Assert.AreEqual(0, s.acoRaza); Assert.AreEqual(0, Acoplado.Tuyos(s));
            }
            Assert.Greater(Acoplado.Premio, 1f);
        }

        [Test]
        public void Primero_sale_lo_tuyo_y_de_eso_lo_del_encargo()
        {
            var s = Con();
            Acoplado.Cargar(s, 30, 30f, 1, true); Acoplado.Cargar(s, 20, 20f, 4, true); Acoplado.Cargar(s, 40, 40f, 2, false);
            var b = Acoplado.Sacar(s, 25, 1); Assert.IsTrue(b.tuyo); Assert.AreEqual(25, b.n); Assert.AreEqual(25, b.delEncargo);
            b = Acoplado.Sacar(s, 25, 1); Assert.IsTrue(b.tuyo); Assert.AreEqual(25, b.n); Assert.AreEqual(5, b.delEncargo);
            b = Acoplado.Sacar(s, 25, 1); Assert.IsFalse(b.tuyo, "lo de los empleados no cuenta para el encargo"); Assert.AreEqual(25, b.n); Assert.AreEqual(0, b.delEncargo);
            b = Acoplado.Sacar(s, 25, 1); Assert.AreEqual(15, b.n);
            Assert.AreEqual(0, Acoplado.Sacar(s, 25, 1).n); Assert.AreEqual(0, Acoplado.Sacar(null, 25, 1).n);
        }

        [TestCase(5000, 1, 209)]
        [TestCase(5000, 500, 500)]
        [TestCase(10, 1, 1)]
        [TestCase(0, 0, 1)]
        public void De_a_cuantos_sale(int carga, int junta, int espera) => Assert.AreEqual(espera, Acoplado.Tamano(carga, junta));

        [Test]
        public void El_volcado_sube_suelta_todo_y_baja()
        {
            var v = new Volcado(); Assert.IsFalse(v.Activo); Assert.IsFalse(v.Tick(0.02f, true)); Assert.AreEqual(0f, v.Angulo);
            v.Arrancar(100); Assert.IsTrue(v.Soltando);
            int quedan = 1000, bultos = 0; float t = 0, maximo = 0;
            while (v.Activo && t < 20) { if (v.Tick(0.02f, quedan > 0)) { quedan -= 100; bultos++; v.Salio(100, 5f); } maximo = Mathf.Max(maximo, v.Angulo); t += 0.02f; }
            Assert.AreEqual(10, bultos); Assert.AreEqual(1000, v.Van); Assert.AreEqual(50f, v.Plata, 1e-3f);
            Assert.AreEqual(Volcado.Grados, maximo, 0.5f); Assert.AreEqual(0f, v.Angulo); Assert.IsFalse(v.Activo);
            Assert.Less(t, 3f, "un volcado corto");
        }

        [Test]
        public void Si_te_vas_del_pistaccio_deja_de_volcar_y_no_arranca_dos_veces()
        {
            var v = new Volcado(); v.Arrancar(10);
            for (int i = 0; i < 40; i++) v.Tick(0.02f, true);
            v.Salio(10, 1); v.Arrancar(99); Assert.AreEqual(10, v.Tamano, "ya estaba volcando"); Assert.AreEqual(10, v.Van);
            Assert.IsFalse(v.Tick(0.02f, false)); Assert.IsFalse(v.Soltando); Assert.IsTrue(v.Activo, "todavía baja");
            for (int i = 0; i < 60; i++) Assert.IsFalse(v.Tick(0.02f, true), "bajando no suelta");
            Assert.IsFalse(v.Activo);
            v.Arrancar(7); Assert.AreEqual(0, v.Van); v.Cortar(); Assert.IsFalse(v.Activo); Assert.AreEqual(0f, v.Angulo);
        }

        // ---------- dónde conviene ----------
        [Test]
        public void Conviene_si_esta_quieto_con_lugar_y_mas_cerca_que_el_pistaccio()
        {
            var s = Con(); Vector3 yo = new Vector3(0, 0, 80), aco = new Vector3(4, 1.2f, 83), pista = new Vector3(3.4f, 1.4f, 137);
            Assert.IsTrue(Acoplado.Conviene(s, true, yo, aco, pista));
            Assert.IsFalse(Acoplado.Conviene(s, false, yo, aco, pista), "andando");
            Assert.IsFalse(Acoplado.Conviene(s, true, new Vector3(0, 0, 130), aco, pista), "le queda más cerca el pistaccio");
            Assert.IsFalse(Acoplado.Conviene(Con(false), true, yo, aco, pista), "sin acoplado");
            Acoplado.Cargar(s, Acoplado.Cap, 1, 0, false);
            Assert.IsFalse(Acoplado.Conviene(s, true, yo, aco, pista), "lleno");
        }

        [Test]
        public void Se_vuelca_cerca_del_pistaccio_y_con_carga()
        {
            var s = Con(); Vector3 pista = Vector3.zero, aco = new Vector3(Acoplado.Alcance - 0.1f, 0, 0), yo = aco + Vector3.right * 2;
            Assert.IsFalse(Acoplado.PuedeVolcar(s, yo, aco, pista), "vacío");
            Acoplado.Cargar(s, 10, 1, 0, true);
            Assert.IsTrue(Acoplado.PuedeVolcar(s, yo, aco, pista));
            Assert.IsFalse(Acoplado.PuedeVolcar(s, yo, aco + Vector3.right, pista), "lejos del pistaccio");
            Assert.IsFalse(Acoplado.PuedeVolcar(s, aco + Vector3.right * (Acoplado.DesdeAcoplado + 1), aco, pista), "vos estás lejos");
            // arriba del cuatri, con la boca a tiro (3,6 m), el acoplado siempre llega
            Assert.GreaterOrEqual(Acoplado.Alcance, 3.6f + Acoplado.Enganche + Acoplado.Lanza);
        }

        [Test]
        public void Estacionado_en_cualquier_parcela_no_queda_pegado_a_un_pistaccio()
        {
            for (int c = Bahias.Primera; c < Corrales.Cuantos; c++)
            {
                var p = Acoplado.Eje(Acoplado.Bocha(Bahias.Lugar(c, Vehiculo.Cuatri), Bahias.Rumbo(c)), Bahias.Rumbo(c));
                Assert.Greater(Vector2.Distance(p, Tolvas.Fondo), Acoplado.Alcance, "ahí los empleados no lo cargarían: " + c);
                Assert.Less(Vector2.Distance(p, Corrales.CentroDe(c)), Mathf.Min(Vector2.Distance(Corrales.CentroDe(c), Tolvas.Fondo), Corrales.DistanciaTolva(c)), "le queda más cerca al corral " + c);
            }
        }

        // ---------- cómo sigue al cuatri ----------
        [Test]
        public void Derecho_queda_atras_y_en_linea()
        {
            var cuatri = new Vector2(3, 10); var b = Acoplado.Bocha(cuatri, 0); var e = Acoplado.Eje(b, 0);
            Assert.AreEqual(3f, e.x, 1e-4f); Assert.AreEqual(10 - Acoplado.Enganche - Acoplado.Lanza, e.y, 1e-4f);
            Assert.AreEqual(0f, Acoplado.Seguir(e, b + Vector2.up * 0.3f, 0), 1e-4f);
            Assert.AreEqual(1.2f, Acoplado.Seguir(b, b, 1.2f), 1e-4f, "sin distancia no gira solo");
        }

        [Test]
        public void Doblando_se_abre_y_al_enderezar_vuelve_a_la_linea()
        {
            var m = Vehiculos.Arranque(0); var p = Vehiculos.Perfil(Vehiculo.Cuatri); Vector2 pos = Vector2.zero;
            float r = 0; var eje = Acoplado.Eje(Acoplado.Bocha(pos, 0), 0); float quiebre = 0;
            void Andar(Vector2 deseo, float seg)
            {
                for (float t = 0; t < seg; t += 1 / 60f)
                {
                    pos += Vehiculos.Manejar(ref m, p, deseo, 10f, 1 / 60f) / 60f;
                    var b = Acoplado.Bocha(pos, m.rumbo); r = Acoplado.Seguir(eje, b, m.rumbo); eje = Acoplado.Eje(b, r);
                    float q = Mathf.Abs(Mathf.DeltaAngle(r * Mathf.Rad2Deg, m.rumbo * Mathf.Rad2Deg)); quiebre = Mathf.Max(quiebre, q);
                    Assert.LessOrEqual(q, Acoplado.Quiebre + 0.01f); Assert.AreEqual(Acoplado.Lanza, Vector2.Distance(b, eje), 1e-3f);
                }
            }
            Andar(Vector2.up, 1.5f); Assert.Less(quiebre, 0.1f);
            Andar(Vector2.right, 0.6f); Assert.Greater(quiebre, 15f, "dobla abierto");
            Andar(Vector2.right, 2f); Assert.AreEqual(m.rumbo, r, 0.02f, "vuelve a la línea");
            Andar(Vector2.left, 1.5f); Assert.LessOrEqual(quiebre, Acoplado.Quiebre + 0.01f, "ni dando la vuelta se cruza");
        }

        [Test]
        public void Al_bajarte_con_el_acoplado_la_tercera_opcion_es_adelante()
        {
            var v = new Vector2(3, 4); float l = Vehiculos.Perfil(Vehiculo.Cuatri).Largo * 0.5f + Vehiculos.Aire;
            Assert.AreEqual(4 - l, Vehiculos.Bajada(Vehiculo.Cuatri, v, 0, 2).y, 1e-4f); Assert.AreEqual(4 + l, Vehiculos.Bajada(Vehiculo.Cuatri, v, 0, 2, true).y, 1e-4f);
            Assert.AreEqual(Vehiculos.Bajada(Vehiculo.Cuatri, v, 0, 0), Vehiculos.Bajada(Vehiculo.Cuatri, v, 0, 0, true));
        }

        // ---------- la partida ----------
        [Test]
        public void La_carga_va_y_vuelve_con_la_partida()
        {
            var s = Con(); Acoplado.Cargar(s, 300, 900f, 2, true); Acoplado.Cargar(s, 100, 50f, 0, false);
            var o = GameState.FromJson(JsonUtility.ToJson(s));
            Assert.AreEqual(400, o.acoN); Assert.AreEqual(950f, o.acoValor, 1e-3f); Assert.AreEqual(2, o.acoRaza); Assert.AreEqual(300, Acoplado.Tuyos(o));
        }

        [Test]
        public void Una_partida_de_antes_o_rota_queda_vacia_y_sana()
        {
            var s = GameState.FromJson("{\"money\":50,\"tools\":[\"tijeras\",\"aspi\",\"bici\",\"cuatri\"]}");
            Assert.AreEqual(0, s.acoN); Assert.AreEqual(Acoplado.Lugares, s.acoTuyos.Length); Assert.IsFalse(Acoplado.Tiene(s));
            s = GameState.FromJson("{\"tools\":[\"acoplado\",\"cuatri\"],\"acoN\":10,\"acoValor\":-4,\"acoRaza\":-1,\"acoTuyos\":[50,-3]}");
            Assert.AreEqual(10, s.acoN); Assert.AreEqual(0f, s.acoValor); Assert.AreEqual(0, s.acoRaza); Assert.AreEqual(0, Acoplado.Tuyos(s), "no puede haber más tuyos que carga");
            s = GameState.FromJson("{\"acoN\":10,\"acoValor\":40}");
            Assert.AreEqual(0, s.acoN, "sin acoplado no hay carga"); Assert.AreEqual(0f, s.acoValor);
        }

        // ---------- el HUD y los textos ----------
        [Test]
        public void La_ficha_aparece_con_carga_y_lleno_sube()
        {
            var s = Con(); s.sold = 10;
            List<Pendientes.Tipo> Tipos(bool cueva = false) => Pendientes.Todos(s, cueva).ConvertAll(f => f.Tipo);
            CollectionAssert.DoesNotContain(Tipos(), Pendientes.Tipo.Acoplado);
            Acoplado.Cargar(s, 100, 10, 0, true); s.money = 0;
            CollectionAssert.AreEqual(new[] { Pendientes.Tipo.Cuota, Pendientes.Tipo.Acoplado, Pendientes.Tipo.Meta }, Tipos());
            CollectionAssert.DoesNotContain(Tipos(true), Pendientes.Tipo.Acoplado, "en la cueva no");
            Acoplado.Cargar(s, Acoplado.Cap, 10, 0, true);
            Assert.AreEqual(Pendientes.Tipo.Acoplado, Tipos()[0]); Assert.AreEqual(Pendientes.Estado.Lista, Pendientes.Todos(s, false)[0].Estado);
        }

        [Test]
        public void Los_textos_dicen_los_numeros_de_verdad()
        {
            var s = Con(); Acoplado.Cargar(s, 1240, 10, 0, true);
            Assert.AreEqual("1.240 de 5.000", Acoplado.Cuenta(s));
            StringAssert.Contains("5.000", Acoplado.Desc); StringAssert.Contains("20 %", Acoplado.Desc); StringAssert.Contains("20 %", Acoplado.AvisoLleno);
            StringAssert.Contains("4.000", Acoplado.AvisoVolcado(4000, 96000f)); StringAssert.Contains("$96.000", Acoplado.AvisoVolcado(4000, 96000f));
        }

        [Test]
        public void El_admin_tambien_lo_da() { var s = new GameState(); Admin.Todo(s); Assert.IsTrue(Acoplado.Tiene(s)); }
    }
}
