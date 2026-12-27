using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Cosecha.Tests
{
    // La cuadrilla del 12/12: Curri primero, cada uno con su remate, corral fijo, mejora de ritmo y $/s en el HUD.
    public sealed class EquipoTests
    {
        static GameState Con(int empleados, float plata = 0)
        {
            var s = new GameState { money = plata };
            s.Give("tijeras"); s.Give("aspi");
            s.SetLv("emp", empleados);
            return s;
        }

        // ───────── plantel ─────────
        [Test]
        public void Curri_es_el_primero_que_se_contrata()
        {
            Assert.IsTrue(Peones.Plantel[0].Curri);
            Assert.AreEqual("Chef Churri", Peones.Plantel[0].Nombre);
            for (int i = 1; i < Peones.Plantel.Length; i++) Assert.IsFalse(Peones.Plantel[i].Curri, Peones.Plantel[i].Nombre);
            Assert.IsTrue(Peones.EsCurri(0));
            Assert.IsFalse(Peones.EsCurri(1));
        }

        [Test]
        public void Leo_Pepsi_esta_en_el_plantel()
        {
            Assert.IsTrue(System.Array.Exists(Peones.Plantel, a => a.Nombre == "Leo Pepsi"));
            Assert.IsFalse(System.Array.Exists(Peones.Plantel, a => a.Nombre == "Lionel Pesci"));
        }

        // 24/12, pedido del usuario: «los otros players también tienen que ser como ellos en serio».
        // Cada empleado tiene su modelo, no un peón teñido.
        [Test]
        public void Cada_empleado_tiene_su_modelo_propio()
        {
            var vistos = new HashSet<string>();
            foreach (var a in Peones.Plantel)
            {
                Assert.IsFalse(string.IsNullOrEmpty(a.Modelo), a.Nombre);
                Assert.IsTrue(vistos.Add(a.Modelo), "modelo repetido: " + a.Modelo);
            }
            Assert.AreEqual("Curri", Peones.Plantel[0].Modelo);
        }

        // En el HUD cada uno va con su cara: la foto está en UI y el USS tiene la clase que la pone.
        [Test]
        public void Cada_empleado_tiene_su_retrato_en_el_HUD()
        {
            string uss = System.IO.File.ReadAllText("Assets/Cosecha/UI/Hud.uss");
            foreach (var a in Peones.Plantel)
            {
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Cosecha/UI/Emp_" + a.Modelo + ".png"), "falta el retrato de " + a.Nombre);
                StringAssert.Contains("." + HudLogic.ClaseRetrato(a.Modelo) + " ", uss);
            }
            Assert.AreEqual("emp-pic--Pepsi", HudLogic.ClaseRetrato("Pepsi"));
            Assert.AreEqual("emp-pic--Peon", HudLogic.ClaseRetrato(null));
        }

        [Test]
        public void Cada_uno_tiene_su_remate()
        {
            var vistos = new HashSet<string>();
            foreach (var a in Peones.Plantel)
            {
                Assert.IsFalse(string.IsNullOrEmpty(a.Remate), a.Nombre);
                Assert.IsTrue(vistos.Add(a.Remate), "remate repetido: " + a.Remate);
            }
        }

        [Test]
        public void Curri_ya_no_se_compra_aparte_en_el_mostrador()
        {
            Assert.IsNull(Economy.Tool("curri"));
            CollectionAssert.DoesNotContain(Economy.ChacOrder, "curri");
            CollectionAssert.DoesNotContain(Tienda.Claves(Con(2, 1e6f), Pestana.Venta), "curri");
        }

        [Test]
        public void El_mostrador_avisa_quien_viene_despues()
        {
            StringAssert.Contains("Chef Churri", Economy.Effect(Con(0), "emp"));
            StringAssert.Contains("Leo Pepsi", Economy.Effect(Con(1), "emp"));
        }

        // ───────── partidas de antes ─────────
        [Test]
        public void Una_partida_con_Curri_comprado_aparte_suma_un_empleado()
        {
            var vieja = Con(2); vieja.Give("curri");
            var s = GameState.FromJson(JsonUtility.ToJson(vieja));
            Assert.AreEqual(3, s.Lv("emp"));
            Assert.IsFalse(s.Has("curri"));
        }

        [Test]
        public void Con_el_plantel_lleno_Curri_no_pasa_del_tope()
        {
            int lleno = Peones.Plantel.Length;
            var vieja = Con(lleno); vieja.Give("curri");
            var s = GameState.FromJson(JsonUtility.ToJson(vieja));
            Assert.AreEqual(lleno, s.Lv("emp"));
        }

        [Test]
        public void Una_partida_sin_cuadrilla_guardada_arranca_libre_y_sin_mejoras()
        {
            var s = GameState.FromJson("{\"money\":10}");
            for (int i = 0; i < Peones.Plantel.Length; i++)
            {
                Assert.IsTrue(Peones.Libre(s, i));
                Assert.AreEqual(0, Peones.Ritmo(s, i));
                Assert.AreEqual(0, Peones.Hecho(s, i));
            }
        }

        [Test]
        public void Lo_de_cada_empleado_se_guarda()
        {
            var s = Con(3, 1e6f); s.plantas[1] = 4;
            Assert.IsTrue(Peones.Asignar(s, 2, 1));
            Assert.IsTrue(Peones.MejorarRitmo(s, 1));
            Peones.Cobrar(s, 0, 12.5f);
            var t = GameState.FromJson(JsonUtility.ToJson(s));
            Assert.IsTrue(Peones.Marcado(t, 2, 1));
            Assert.IsFalse(Peones.Marcado(t, 2, 0));
            Assert.AreEqual(1, Peones.Ritmo(t, 1));
            Assert.AreEqual(12.5f, Peones.Hecho(t, 0), 1e-4f);
        }

        // ───────── la zona: los corrales que le marcás (23/12, pedido del usuario: «asignarle una zona al empleado») ─────────
        [Test]
        public void La_zona_puede_tener_varios_corrales()
        {
            var s = Con(2); s.plantas[1] = 4; s.plantas[2] = 4;
            Assert.IsTrue(Peones.Libre(s, 0));
            Assert.IsTrue(Peones.Alternar(s, 0, 0));
            Assert.IsTrue(Peones.Alternar(s, 0, 2));
            Assert.IsTrue(Peones.Marcado(s, 0, 0));
            Assert.IsFalse(Peones.Marcado(s, 0, 1));
            Assert.IsTrue(Peones.Marcado(s, 0, 2));
            Assert.IsFalse(Peones.Libre(s, 0));
            Assert.IsTrue(Peones.Libre(s, 1), "la zona es de cada uno");
        }

        [Test]
        public void Desmarcar_el_ultimo_corral_lo_deja_libre()
        {
            var s = Con(1); s.plantas[1] = 4;
            Peones.Alternar(s, 0, 0); Peones.Alternar(s, 0, 1);
            Assert.IsTrue(Peones.Alternar(s, 0, 0));
            Assert.IsFalse(Peones.Marcado(s, 0, 0));
            Assert.IsFalse(Peones.Libre(s, 0));
            Assert.IsTrue(Peones.Alternar(s, 0, 1));
            Assert.IsTrue(Peones.Libre(s, 0));
        }

        [Test]
        public void No_se_marca_un_corral_cerrado_ni_a_alguien_sin_contratar()
        {
            var s = Con(1);
            Assert.IsFalse(Peones.Alternar(s, 0, 3), "cerrado");
            Assert.IsFalse(Peones.Alternar(s, 0, 99));
            Assert.IsFalse(Peones.Alternar(s, 0, -1));
            Assert.IsFalse(Peones.Alternar(s, 1, 0), "sin contratar");
            Assert.IsTrue(Peones.Libre(s, 0));
        }

        [Test]
        public void Con_zona_solo_elige_plantas_de_sus_corrales()
        {
            var c = new[] { C(1, 0, 0, valor: 50), C(9, 0, 2), C(4, 0, 3), C(2, 0, 1, valor: 30) };
            Assert.AreEqual(0, Peones.Elegir(c, 0, 0), "libre: la que más paga");
            Assert.AreEqual(2, Peones.Elegir(c, 0, 0, zona: (1 << 2) | (1 << 3)), "de las de su zona, la que más rinde por metro");
            Assert.AreEqual(1, Peones.Elegir(c, 20, 0, zona: (1 << 2) | (1 << 3)));
            Assert.AreEqual(-1, Peones.Elegir(c, 0, 0, zona: 1 << 5), "nada maduro en su zona: espera");
        }

        [Test]
        public void Sin_nada_maduro_espera_en_el_corral_de_su_zona_que_le_queda_mas_cerca()
        {
            int zona = (1 << 0) | (1 << 5);
            Assert.AreEqual(0, Peones.CorralDeEspera(zona, Corrales.Tranquera(0) + new Vector2(1, 1)));
            Assert.AreEqual(5, Peones.CorralDeEspera(zona, Corrales.Tranquera(5) + new Vector2(1, 1)));
            Assert.AreEqual(5, Peones.CorralDeEspera(1 << 5, Corrales.Tranquera(0)), "con uno solo, ese");
            Assert.AreEqual(-1, Peones.CorralDeEspera(0, Vector2.zero), "libre no espera en ningún corral");
        }

        [Test]
        public void La_ficha_dice_la_zona_con_los_nombres_de_los_corrales()
        {
            var s = Con(1); s.plantas[1] = 4; s.plantas[2] = 4;
            StringAssert.Contains("cualquier corral", Peones.ZonaTexto(s, 0));
            Peones.Alternar(s, 0, 1);
            Assert.AreEqual($"Fijo en {Razas.Nombres[1]}. Si no hay nada maduro, espera ahí.", Peones.ZonaTexto(s, 0));
            Peones.Alternar(s, 0, 0);
            Assert.AreEqual($"Su zona: {Razas.Nombres[0]} y {Razas.Nombres[1]}. Si no hay nada maduro, espera en el más cercano.", Peones.ZonaTexto(s, 0));
            Peones.Alternar(s, 0, 2);
            StringAssert.Contains($"{Razas.Nombres[0]}, {Razas.Nombres[1]} y {Razas.Nombres[2]}", Peones.ZonaTexto(s, 0));
        }

        [Test]
        public void Una_partida_con_corral_fijo_pasa_a_una_zona_de_ese_corral()
        {
            // así se guardaba hasta el 23/12: un solo corral por empleado, -1 = libre
            var s = GameState.FromJson("{\"lvKeys\":[\"emp\"],\"lvVals\":[3],\"plantas\":[4,4,4,0,0,0],\"corralDe\":[2,-1,0,-1,-1,-1,-1]}");
            Assert.IsTrue(Peones.Marcado(s, 0, 2));
            Assert.IsFalse(Peones.Marcado(s, 0, 0));
            Assert.IsTrue(Peones.Libre(s, 1));
            Assert.IsTrue(Peones.Marcado(s, 2, 0));
            // y al volver a guardar y leer no se vuelve a pisar lo que cambiaste
            Peones.Alternar(s, 0, 2); Peones.Alternar(s, 0, 1);
            var t = GameState.FromJson(JsonUtility.ToJson(s));
            Assert.IsFalse(Peones.Marcado(t, 0, 2));
            Assert.IsTrue(Peones.Marcado(t, 0, 1));
        }

        // ───────── asignar: un solo corral, o libre ─────────
        [Test]
        public void Se_asigna_a_un_corral_abierto_o_a_libre()
        {
            var s = Con(2); s.plantas[1] = 1;
            Peones.Alternar(s, 0, 0);
            Assert.IsTrue(Peones.Asignar(s, 0, 1));
            Assert.IsTrue(Peones.Marcado(s, 0, 1));
            Assert.IsFalse(Peones.Marcado(s, 0, 0), "asignar lo deja solo en ese");
            Assert.IsTrue(Peones.Asignar(s, 0, -1));
            Assert.IsTrue(Peones.Libre(s, 0));
        }

        [Test]
        public void No_se_asigna_a_un_corral_cerrado_ni_a_uno_que_no_existe()
        {
            var s = Con(2);
            Assert.IsFalse(Peones.Asignar(s, 0, 3));          // cerrado
            Assert.IsFalse(Peones.Asignar(s, 0, 99));
            Assert.IsFalse(Peones.Asignar(s, 0, -2));
            Assert.IsTrue(Peones.Libre(s, 0));
        }

        [Test]
        public void No_se_asigna_a_alguien_que_no_esta_contratado()
        {
            var s = Con(1);
            Assert.IsFalse(Peones.Asignar(s, 1, 0));
            Assert.IsFalse(Peones.Asignar(s, -1, 0));
        }

        static Peones.Cand C(float x, float z, int corral, float valor = 1) =>
            new Peones.Cand { x = x, z = z, valor = valor, lista = true, libre = true, corral = corral };

        [Test]
        public void Con_corral_fijo_solo_elige_plantas_de_ese_corral()
        {
            var c = new[] { C(1, 0, 0, valor: 50), C(9, 0, 2) };
            Assert.AreEqual(0, Peones.Elegir(c, 0, 0));
            Assert.AreEqual(1, Peones.Elegir(c, 0, 0, zona: 1 << 2));
        }

        [Test]
        public void Con_corral_fijo_y_nada_maduro_ahi_se_queda_esperando()
        {
            var c = new[] { C(1, 0, 0) };
            Assert.AreEqual(-1, Peones.Elegir(c, 0, 0, zona: 1 << 1));
        }

        [Test]
        public void Espera_adentro_de_su_corral()
        {
            for (int k = 0; k < Razas.Count; k++) Assert.AreEqual(k, Corrales.En(Peones.Espera(k)), $"corral {k}");
        }

        // ───────── mejora de ritmo ─────────
        [Test]
        public void El_ritmo_cuesta_mas_en_cada_nivel_y_mas_en_los_ultimos_contratados()
        {
            var s = Con(3, 1e7f);
            float a = Peones.CostoRitmo(s, 0);
            Assert.Greater(a, 0);
            Peones.MejorarRitmo(s, 0);
            Assert.Greater(Peones.CostoRitmo(s, 0), a);
            Assert.Greater(Peones.CostoRitmo(s, 2), Peones.CostoRitmo(new GameState(), 0));
        }

        [Test]
        public void Mejorar_el_ritmo_cobra_y_acelera_la_cosecha()
        {
            var s = Con(1, 1000);
            float costo = Peones.CostoRitmo(s, 0), antes = Peones.Cosecha(s, 0);
            Assert.IsTrue(Peones.MejorarRitmo(s, 0));
            Assert.AreEqual(1000 - costo, s.money, 1e-3f);
            Assert.Less(Peones.Cosecha(s, 0), antes);
            Assert.Greater(Peones.PasoDe(s, 0), Peones.PasoDe(Con(1), 0));
        }

        [Test]
        public void Sin_plata_no_se_mejora()
        {
            var s = Con(1, 1);
            Assert.IsFalse(Peones.MejorarRitmo(s, 0));
            Assert.AreEqual(0, Peones.Ritmo(s, 0));
            Assert.AreEqual(1, s.money, 1e-5f);
        }

        [Test]
        public void El_ritmo_tiene_tope()
        {
            var s = Con(1, 1e9f);
            for (int i = 0; i < Peones.RitmoMax; i++) Assert.IsTrue(Peones.MejorarRitmo(s, 0), $"nivel {i}");
            Assert.IsFalse(Peones.MejorarRitmo(s, 0));
            Assert.AreEqual(Peones.RitmoMax, Peones.Ritmo(s, 0));
            Assert.IsTrue(float.IsPositiveInfinity(Peones.CostoRitmo(s, 0)));
        }

        [Test]
        public void No_se_mejora_a_alguien_que_no_esta_contratado()
        {
            var s = Con(1, 1e9f);
            Assert.IsFalse(Peones.MejorarRitmo(s, 1));
        }

        [Test]
        public void Todos_cosechan_igual_de_entrada_y_el_dron_acelera_a_todos()
        {
            var s = Con(6);
            Assert.AreEqual(Peones.Cosecha(s, 0), Peones.Cosecha(s, 3), 1e-5f);
            float antes = Peones.Cosecha(s, 2);
            s.Give("dron");
            Assert.Less(Peones.Cosecha(s, 2), antes);
        }

        [Test]
        public void Usain_Bong_camina_mas_rapido_que_el_resto()
        {
            var s = Con(6);
            int bong = System.Array.FindIndex(Peones.Plantel, a => a.Nombre == "Usain Bong");
            Assert.GreaterOrEqual(bong, 0);
            Assert.Greater(Peones.PasoDe(s, bong), Peones.PasoDe(s, 1));
        }

        // ───────── plata por segundo ─────────
        [Test]
        public void Cobrar_suma_a_lo_hecho_por_cada_uno()
        {
            var s = Con(2);
            Peones.Cobrar(s, 1, 10); Peones.Cobrar(s, 1, 5); Peones.Cobrar(s, 0, 2);
            Assert.AreEqual(15, Peones.Hecho(s, 1), 1e-5f);
            Assert.AreEqual(2, Peones.Hecho(s, 0), 1e-5f);
            Peones.Cobrar(s, 9, 100);                         // fuera de rango: no rompe
        }

        [Test]
        public void La_tasa_arranca_en_cero()
        {
            Assert.AreEqual(0, new Tasa(5).PorSegundo(5), 1e-6f);
        }

        [Test]
        public void La_tasa_promedia_los_ultimos_60_segundos()
        {
            var t = new Tasa(0);
            for (int s = 10; s <= 120; s += 10) t.Sumar(s, 30);
            // en (60, 120] entraron 6 cobros de 30
            Assert.AreEqual(180f / 60f, t.PorSegundo(120), 1e-4f);
        }

        [Test]
        public void La_tasa_no_se_dispara_con_el_primer_cobro()
        {
            var t = new Tasa(100);
            t.Sumar(102, 40);
            Assert.AreEqual(40f / Tasa.Minimo, t.PorSegundo(102), 1e-4f);
        }

        [Test]
        public void La_tasa_baja_si_deja_de_cobrar()
        {
            var t = new Tasa(0);
            t.Sumar(30, 60);
            float antes = t.PorSegundo(60);
            Assert.Greater(antes, 0);
            Assert.AreEqual(0, t.PorSegundo(200), 1e-6f);
        }

        [TestCase(0f, "$0/s"), TestCase(2.44f, "$2,4/s"), TestCase(37.8f, "$38/s"), TestCase(1234.6f, "$1.235/s")]
        public void La_tasa_se_lee_corta(float v, string esperado) => Assert.AreEqual(esperado, HudLogic.PorSegundo(v));
    }
}
