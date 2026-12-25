using NUnit.Framework;

namespace Cosecha.Tests
{
    // El panel de admin (F1): los atajos para probar pasan por las reglas de la tienda y no tocan la plata.
    public sealed class AdminTests
    {
        static GameState Nueva(float plata = 0) { Opciones.Actual = new Opciones(); var s = new GameState(); s.money = plata; return s; }

        [Test]
        public void La_plata_se_suma_y_no_baja_de_cero()
        {
            var s = Nueva(50);
            Admin.Plata(s, 1000);
            Assert.AreEqual(1050f, s.money);
            Admin.Plata(s, -5000);
            Assert.AreEqual(0f, s.money);
            Assert.AreEqual(0f, s.earned, "no cuenta como plata ganada");
        }

        [Test]
        public void Gratis_compra_sin_tocar_la_plata()
        {
            var s = Nueva(3);
            Assert.IsTrue(Admin.Gratis(s, "tijeras"));
            Assert.IsTrue(s.Has("tijeras"));
            Assert.AreEqual(3f, s.money);
            var rico = Nueva(100000);
            Assert.IsTrue(Admin.Gratis(rico, "tijeras"));
            Assert.AreEqual(100000f, rico.money, "al que le alcanza tampoco se la cobra");
        }

        [Test]
        public void Gratis_respeta_lo_que_la_tienda_bloquea()
        {
            var s = Nueva();
            Assert.IsFalse(Admin.Gratis(s, "aspi"), "sin tijeras no hay aspiradora");
            Assert.IsFalse(Admin.Gratis(s, Economy.KeyCorral(2)), "los corrales se abren en orden");
            Assert.IsTrue(Admin.Gratis(s, "guantes"));
            Assert.IsFalse(Admin.Gratis(s, "guantes"), "lo que ya tenés no se compra dos veces");
            Assert.AreEqual(0f, s.money);
        }

        [Test]
        public void Una_mejora_sube_hasta_su_tope()
        {
            var s = Nueva();
            Assert.AreEqual(Economy.Up("zap").Max, Admin.AlMaximo(s, "zap"));
            Assert.AreEqual(Economy.Up("zap").Max, s.Lv("zap"));
            Assert.AreEqual(0, Admin.AlMaximo(s, "zap"));
        }

        [Test]
        public void La_cuota_se_paga_sola_y_saldar_abre_la_cueva()
        {
            var s = Nueva(7);
            Assert.IsTrue(Admin.Cuota(s));
            Assert.AreEqual(1, Deuda.Pagadas(s));
            Assert.AreEqual(7f, s.money);
            Assert.AreEqual(Deuda.Cuotas - 1, Admin.Saldar(s));
            Assert.IsTrue(Deuda.Saldada(s));
            Assert.IsTrue(Cueva.Abierta(s));
            Assert.AreEqual(7f, s.money);
            Assert.IsFalse(Admin.Cuota(s), "saldada, no hay más cuotas");
        }

        [Test]
        public void El_proximo_corral_es_el_primero_cerrado()
        {
            var s = Nueva();
            Assert.AreEqual(1, Admin.ProximoCorral(s));
            Assert.IsTrue(Admin.Gratis(s, Economy.KeyCorral(1)));
            Assert.AreEqual(2, Admin.ProximoCorral(s));
            Admin.Todo(s);
            Assert.AreEqual(-1, Admin.ProximoCorral(s));
        }

        [Test]
        public void Llenar_los_corrales_solo_toca_los_abiertos()
        {
            var s = Nueva();
            Admin.Gratis(s, Economy.KeyCorral(1));
            int sumo = Admin.LlenarCorrales(s);
            Assert.AreEqual(Economy.PlantasMax, s.Plantas(0));
            Assert.AreEqual(Economy.PlantasMax, s.Plantas(1));
            Assert.AreEqual(0, s.Plantas(2));
            Assert.AreEqual(2 * Economy.PlantasMax - Economy.PlantasInicio - Economy.PlantasNuevo, sumo);
            Assert.AreEqual(0, Admin.LlenarCorrales(s));
        }

        [Test]
        public void La_casa_abre_sin_dar_plata()
        {
            var s = Nueva();
            Assert.IsFalse(Casa.Abierta(s));
            Assert.IsTrue(Admin.AbrirCasa(s));
            Assert.IsTrue(Casa.Abierta(s));
            Assert.AreEqual(0f, s.money);
            Assert.IsFalse(Admin.AbrirCasa(s));
        }

        [Test]
        public void Todo_desbloquea_la_chacra_entera_y_deja_la_plata_y_la_deuda_como_estaban()
        {
            var s = Nueva(12);
            Assert.Greater(Admin.Todo(s), 0);
            foreach (var t in Economy.Tools) Assert.IsTrue(s.Has(t.Key), "falta " + t.Name);
            foreach (var u in Economy.Upgrades) Assert.AreEqual(u.Max, s.Lv(u.Key), u.Name);
            for (int c = 0; c < Razas.Count; c++)
            {
                Assert.AreEqual(Economy.PlantasMax, s.Plantas(c), Razas.Nombres[c]);
                Assert.IsTrue(Riego.ConAspersor(s, c), "aspersor de " + Razas.Nombres[c]);
            }
            Assert.AreEqual(Economy.Mayor.Length - 1, s.mayor);
            Assert.AreEqual(12f, s.money);
            Assert.AreEqual(0, Deuda.Pagadas(s), "las cuotas van aparte");
            for (int g = 0; g < Macetas.Grupos; g++) Assert.AreEqual(0, Macetas.Luz(s, g), "la cueva sigue cerrada: abajo no se toca nada");
            Assert.AreEqual(0, Admin.Todo(s), "la segunda vez no queda nada por comprar");
        }

        [Test]
        public void Con_la_deuda_saldada_todo_incluye_la_cueva()
        {
            var s = Nueva();
            Admin.Saldar(s);
            Admin.Todo(s);
            for (int g = 0; g < Macetas.Grupos; g++)
            {
                Assert.AreEqual(Macetas.LuzMax, Macetas.Luz(s, g), "lámpara del grupo " + (g + 1));
                Assert.IsTrue(Macetas.Activa(s, g), "el grupo " + (g + 1) + " tiene raza");
                Assert.Greater(Humedad.Vent(s, g), 0, "ventilación del grupo " + (g + 1));
            }
            Assert.AreEqual(Macetas.Capacidad.Length - 1, s.Lv(Macetas.KeyCarga));
            Assert.AreEqual(0f, s.money);
        }

        [Test]
        public void Todo_el_juego_abre_de_un_toque_la_chacra_la_casa_y_la_cueva()
        {
            var s = Nueva(12);
            Assert.Greater(Admin.TodoElJuego(s), 0);
            Assert.IsTrue(Deuda.Saldada(s), "la deuda queda saldada");
            Assert.IsTrue(Cueva.Abierta(s));
            Assert.IsTrue(Casa.Abierta(s));
            foreach (var t in Economy.Tools) Assert.IsTrue(s.Has(t.Key), "falta " + t.Name);
            foreach (var u in Economy.Upgrades) Assert.AreEqual(u.Max, s.Lv(u.Key), u.Name);
            for (int c = 0; c < Razas.Count; c++)
            {
                Assert.AreEqual(Economy.PlantasMax, s.Plantas(c), Razas.Nombres[c]);
                Assert.IsTrue(Riego.ConAspersor(s, c), "aspersor de " + Razas.Nombres[c]);
            }
            Assert.AreEqual(Economy.Mayor.Length - 1, s.mayor);
            for (int g = 0; g < Macetas.Grupos; g++)
            {
                Assert.AreEqual(Macetas.LuzMax, Macetas.Luz(s, g), "lámpara del grupo " + (g + 1));
                Assert.IsTrue(Macetas.Activa(s, g), "el grupo " + (g + 1) + " tiene raza");
                Assert.Greater(Humedad.Vent(s, g), 0, "ventilación del grupo " + (g + 1));
            }
            Assert.AreEqual(Macetas.Capacidad.Length - 1, s.Lv(Macetas.KeyCarga));
            Assert.AreEqual(12f, s.money, "la plata no se toca");
            Assert.AreEqual(0, Admin.TodoElJuego(s), "la segunda vez no queda nada por hacer");
        }

        [Test]
        public void El_papel_de_armar_se_da_una_sola_vez()
        {
            var s = Nueva();
            Assert.IsFalse(Fumar.Puede(s, out _), "partida nueva: sin papel");
            Assert.IsTrue(Admin.Papel(s));
            Assert.AreEqual(1, s.papel);
            Assert.IsFalse(Admin.Papel(s));
        }

        [Test]
        public void El_ritmo_sube_solo_a_los_contratados_y_no_cobra()
        {
            var s = Nueva(9);
            Assert.AreEqual(0, Admin.RitmoAlMaximo(s), "sin empleados no hay nada que subir");
            Admin.Gratis(s, "tijeras"); Admin.Gratis(s, "aspi");
            Admin.Gratis(s, "emp"); Admin.Gratis(s, "emp");
            Assert.AreEqual(2 * Peones.RitmoMax, Admin.RitmoAlMaximo(s));
            Assert.AreEqual(Peones.RitmoMax, Peones.Ritmo(s, 0));
            Assert.AreEqual(Peones.RitmoMax, Peones.Ritmo(s, 1));
            Assert.AreEqual(0, Peones.Ritmo(s, 2), "al que no está contratado no se lo toca");
            Assert.AreEqual(9f, s.money);
            Assert.IsFalse(Admin.RitmoFalta(s));
            Assert.AreEqual(0, Admin.RitmoAlMaximo(s));
        }

        [Test]
        public void Todo_deja_el_papel_y_la_cuadrilla_al_maximo()
        {
            var s = Nueva(12);
            Admin.Todo(s);
            Assert.AreEqual(1, s.papel, "el papel de armar");
            for (int i = 0; i < Peones.Cuantos(s); i++) Assert.AreEqual(Peones.RitmoMax, Peones.Ritmo(s, i), Peones.De(i).Nombre);
            Assert.AreEqual(Peones.Plantel.Length, Peones.Cuantos(s));
            Assert.AreEqual(12f, s.money);
        }

        [Test]
        public void El_encargo_se_pide_solo_con_la_deuda_en_pie_y_de_a_uno()
        {
            var s = Nueva();
            Assert.IsFalse(Admin.Encargo(s, 0.5f), "sin la aspiradora el Gordo no encarga");
            Admin.Gratis(s, "tijeras"); Admin.Gratis(s, "aspi");
            Assert.IsTrue(Admin.Encargo(s, 0.5f));
            Assert.IsTrue(Encargos.Hay(s));
            Assert.Greater(s.encPide, 0);
            Assert.IsFalse(Admin.Encargo(s, 0.5f), "con uno en curso no arma otro");
            var libre = Nueva();
            Admin.TodoElJuego(libre);
            Assert.IsFalse(Admin.Encargo(libre, 0.5f), "con la deuda saldada no hay encargos");
        }

        [Test]
        public void El_pedido_del_pizarron_necesita_un_grupo_prendido()
        {
            var s = Nueva();
            Assert.IsFalse(Admin.Pedido(s, 0.5f), "sin la cueva no hay pizarrón");
            Admin.TodoElJuego(s);
            Assert.IsTrue(Admin.Pedido(s, 0.5f));
            Assert.IsTrue(Rancho.Hay(s));
            Assert.IsFalse(Admin.Pedido(s, 0.5f), "con uno escrito no arma otro");
        }

        [Test]
        public void Humedecer_llena_el_medidor_de_los_grupos_prendidos()
        {
            var s = Nueva();
            Assert.AreEqual(0, Admin.Humedecer(s), "sin grupos prendidos no moja nada");
            Admin.Saldar(s);
            Admin.Gratis(s, Macetas.KeyLuz(0));
            Assert.AreEqual(1, Admin.Humedecer(s));
            Assert.AreEqual(1f, Humedad.Nivel(s, 0));
            Assert.AreEqual(0f, Humedad.Nivel(s, 1), "el grupo apagado queda seco");
            Assert.Greater(Humedad.ProbMoho(Humedad.Nivel(s, 0)), 0f, "con el medidor lleno sale moho");
            Admin.TodoElJuego(s);
            Assert.AreEqual(Macetas.Grupos, Admin.Humedecer(s), "con la ventilación comprada también se puede mojar");
        }

        [Test]
        public void La_partida_desbloqueada_se_guarda_y_se_vuelve_a_leer_igual()
        {
            var s = Nueva();
            Admin.Saldar(s); Admin.Todo(s);
            var t = GameState.FromJson(UnityEngine.JsonUtility.ToJson(s));
            Assert.AreEqual(s.tools.Count, t.tools.Count);
            Assert.AreEqual(s.Lv("emp"), t.Lv("emp"));
            Assert.AreEqual(s.Plantas(5), t.Plantas(5));
            Assert.AreEqual(0, Admin.Todo(t));
        }
    }
}
