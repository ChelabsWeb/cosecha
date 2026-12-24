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
