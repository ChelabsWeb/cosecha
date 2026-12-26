// Línea chacra, vuelta 2: lo que quedaba de la referencia. Tierra curtida (el premio permanente por barrer el mismo corral),
// llamar a la cuadrilla y el contador de plantas listas por corral.
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    public class CurtidoTests
    {
        static GameState Abierta(int corrales = 6)
        {
            var s = new GameState();
            for (int c = 0; c < corrales; c++) s.plantas[c] = Economy.PlantasMax;
            return s;
        }

        // ---------- tierra curtida ----------
        [Test]
        public void La_tierra_sube_de_nivel_en_cada_umbral_y_tiene_tope()
        {
            Assert.AreEqual(0, Barrido.CurtidoNivel(0));
            int antes = 0;
            for (int i = 0; i < Barrido.CurtidoUmbral.Length; i++)
            {
                int u = Barrido.CurtidoUmbral[i];
                Assert.Greater(u, antes, "cada nivel pide más barridos que el anterior"); antes = u;
                Assert.AreEqual(i, Barrido.CurtidoNivel(u - 1));
                Assert.AreEqual(i + 1, Barrido.CurtidoNivel(u));
            }
            Assert.AreEqual(Barrido.CurtidoMax, Barrido.CurtidoNivel(100000));
            Assert.AreEqual(1f, Barrido.CurtidoMult(0));
            Assert.AreEqual(1f + Barrido.CurtidoPaso * Barrido.CurtidoMax, Barrido.CurtidoMult(Barrido.CurtidoMax), 1e-6f);
            Assert.AreEqual(Barrido.CurtidoMult(Barrido.CurtidoMax), Barrido.CurtidoMult(99), "el nivel no pasa del tope");
            Assert.LessOrEqual(Barrido.CurtidoMult(Barrido.CurtidoMax), 1.25f, "es un premio chico: como mucho un cuarto más");
            Assert.AreEqual(Barrido.CurtidoUmbral[0], Barrido.CurtidoFalta(0));
            Assert.AreEqual(1, Barrido.CurtidoFalta(Barrido.CurtidoUmbral[1] - 1));
            Assert.AreEqual(0, Barrido.CurtidoFalta(Barrido.BarridosTope));
        }

        [Test]
        public void Cada_barrido_suma_en_su_corral_y_avisa_solo_cuando_sube_de_nivel()
        {
            var s = Abierta();
            int subidas = 0;
            for (int i = 0; i < Barrido.BarridosTope + 20; i++) if (Barrido.SumarBarrido(s, 2)) subidas++;
            Assert.AreEqual(Barrido.CurtidoMax, subidas, "una vez por nivel");
            Assert.AreEqual(Barrido.BarridosTope, s.barridos[2], "con tope: no sigue contando");
            Assert.AreEqual(Barrido.CurtidoMax, Barrido.CurtidoNivel(s, 2));
            Assert.AreEqual(0, Barrido.CurtidoNivel(s, 1), "los otros corrales no se enteran");
            Assert.IsFalse(Barrido.SumarBarrido(s, -1)); Assert.IsFalse(Barrido.SumarBarrido(s, 6)); Assert.IsFalse(Barrido.SumarBarrido(null, 0));
            Assert.AreEqual(0, Barrido.BarridosDe(s, 9)); Assert.AreEqual(0, Barrido.BarridosDe(null, 0));
        }

        [Test]
        public void Los_cogollos_del_corral_curtido_valen_mas_y_los_demas_igual()
        {
            var s = Abierta();
            float antes2 = Economy.ValorCogollo(s, 2), antes3 = Economy.ValorCogollo(s, 3);
            float cueva = Economy.ValorCogollo(s, Razas.PrimeraCueva);
            Barrido.CurtirA(s, 2, 3);
            Assert.AreEqual(antes2 * (1f + 3 * Barrido.CurtidoPaso), Economy.ValorCogollo(s, 2), 1e-4f);
            Assert.AreEqual(antes3, Economy.ValorCogollo(s, 3));
            Assert.AreEqual(cueva, Economy.ValorCogollo(s, Razas.PrimeraCueva), "las razas de la cueva no tienen corral");
            // se multiplica con lo demás (la venta por mayor, el tostadero)
            s.mayor = 2; s.SetLv("tost", 2);
            Assert.AreEqual(Economy.Valor[2] * Barrido.CurtidoMult(3) * Economy.Mayor[2].Mult * Economy.TostMult(2), Economy.ValorCogollo(s, 2), 1e-3f);
            Assert.IsTrue(Barrido.CurtirA(s, 2, 0)); Assert.AreEqual(antes2 * Economy.Mayor[2].Mult * Economy.TostMult(2), Economy.ValorCogollo(s, 2), 1e-3f);
            Assert.IsFalse(Barrido.CurtirA(s, 2, 0), "ya estaba en cero");
        }

        [Test]
        public void La_tierra_curtida_se_guarda_y_las_partidas_viejas_arrancan_sin_curtir()
        {
            var vieja = GameState.FromJson("{\"money\":900,\"corralV\":" + Economy.CorralV + ",\"plantas\":[64,32,16,0,0,0],\"tools\":[\"tijeras\"]}");
            Assert.AreEqual(Razas.Count, vieja.barridos.Length);
            foreach (int b in vieja.barridos) Assert.AreEqual(0, b);
            Assert.AreEqual(900, vieja.money); Assert.AreEqual(32, vieja.plantas[1], "lo demás queda como estaba");
            // se guarda y vuelve
            for (int i = 0; i < 12; i++) Barrido.SumarBarrido(vieja, 1);
            var otra = GameState.FromJson(JsonUtility.ToJson(vieja));
            Assert.AreEqual(12, otra.barridos[1]); Assert.AreEqual(2, Barrido.CurtidoNivel(otra, 1));
            // un archivo tocado a mano: de más, de menos o negativo
            var rara = GameState.FromJson("{\"corralV\":" + Economy.CorralV + ",\"barridos\":[5,-3,99999]}");
            Assert.AreEqual(Razas.Count, rara.barridos.Length);
            Assert.AreEqual(5, rara.barridos[0]); Assert.AreEqual(0, rara.barridos[1]); Assert.AreEqual(Barrido.BarridosTope, rara.barridos[2]);
        }

        [Test]
        public void El_panel_de_admin_deja_la_tierra_curtida_al_tope_en_los_corrales_abiertos()
        {
            var s = new GameState(); s.plantas[1] = 16;
            Assert.AreEqual(2, Admin.Curtir(s), "los dos abiertos");
            Assert.AreEqual(Barrido.CurtidoMax, Barrido.CurtidoNivel(s, 0)); Assert.AreEqual(Barrido.CurtidoMax, Barrido.CurtidoNivel(s, 1));
            Assert.AreEqual(0, Barrido.CurtidoNivel(s, 2), "el cerrado no");
            Assert.AreEqual(0, Admin.Curtir(s), "la segunda vez no cambia nada");
            var todo = new GameState();
            Admin.TodoElJuego(todo);
            for (int c = 0; c < Razas.Count; c++) Assert.AreEqual(Barrido.CurtidoMax, Barrido.CurtidoNivel(todo, c), $"corral {c + 1}");
            Assert.AreEqual(0, Admin.TodoElJuego(todo), "y queda todo hecho");
        }

        [Test]
        public void Los_textos_de_la_tierra_curtida_dicen_el_nivel_y_lo_que_falta()
        {
            var s = Abierta();
            StringAssert.Contains("sin curtir", Barrido.CurtidoTexto(s, 0));
            StringAssert.Contains($"Faltan {Barrido.CurtidoUmbral[0]} barridos", Barrido.CurtidoTexto(s, 0));
            for (int i = 0; i < Barrido.CurtidoUmbral[1] - 1; i++) Barrido.SumarBarrido(s, 0);
            StringAssert.Contains("1 de " + Barrido.CurtidoMax, Barrido.CurtidoTexto(s, 0));
            StringAssert.Contains("Falta 1 barrido ", Barrido.CurtidoTexto(s, 0));
            Barrido.CurtirA(s, 0, Barrido.CurtidoMax);
            StringAssert.DoesNotContain("Falta", Barrido.CurtidoTexto(s, 0));
            StringAssert.Contains("20 %", Barrido.CurtidoTexto(s, 0));
            StringAssert.Contains(Razas.Nombres[3], Barrido.CurtidoAviso(3, 2));
            StringAssert.Contains("8 %", Barrido.CurtidoAviso(3, 2));
        }

        // ---------- contador de plantas listas por corral ----------
        [Test]
        public void El_contador_separa_las_listas_de_cada_corral_y_no_cuenta_las_macetas()
        {
            var l = new List<Plant>();
            Plant P(int raza, float g, int maceta = -1) { var p = new Plant { raza = raza, g = g, maceta = maceta }; l.Add(p); return p; }
            P(0, 1); P(0, 1); P(0, 0.4f); P(2, 1); P(2, 0); P(5, 0.99f);
            P(Razas.PrimeraCueva, 1, 3); P(1, 1, 0);   // en macetas: no son de ningún corral
            l.Add(null);
            int[] maduras = new int[Razas.Count], total = new int[Razas.Count];
            maduras[4] = 7; total[4] = 9;   // lo que hubiera de antes se pisa
            Barrido.Contar(l, maduras, total);
            Assert.AreEqual(new[] { 2, 0, 1, 0, 0, 0 }, maduras);
            Assert.AreEqual(new[] { 3, 0, 2, 0, 0, 1 }, total);
            Barrido.Contar(null, maduras, total);
            Assert.AreEqual(new[] { 0, 0, 0, 0, 0, 0 }, maduras);
        }

        // ---------- llamar a la cuadrilla ----------
        [Test]
        public void Mientras_dura_el_llamado_la_zona_de_todos_es_ese_corral()
        {
            int propia = (1 << 0) | (1 << 4);
            Assert.AreEqual(1 << 2, Llamado.Zona(propia, 2, 10f));
            Assert.AreEqual(1 << 2, Llamado.Zona(0, 2, 0.1f), "el que estaba libre también viene");
            Assert.AreEqual(propia, Llamado.Zona(propia, 2, 0f), "se terminó: vuelve a la suya");
            Assert.AreEqual(0, Llamado.Zona(0, 2, 0f));
            Assert.AreEqual(propia, Llamado.Zona(propia, -1, 10f));
            Assert.AreEqual(propia, Llamado.Zona(propia, 6, 10f));
            // y con esa zona, los empleados solo miran las plantas de ese corral (Peones.EnZona)
            Assert.IsTrue(Peones.EnZona(Llamado.Zona(propia, 2, 10f), 2)); Assert.IsFalse(Peones.EnZona(Llamado.Zona(propia, 2, 10f), 0));
        }

        [Test]
        public void Se_llama_desde_un_corral_abierto_o_pegado_a_su_valla()
        {
            var s = new GameState(); s.plantas[1] = 16;   // abiertos el 1 y el 2
            Assert.AreEqual(0, Llamado.CorralDe(Corrales.CentroDe(0), s));
            Assert.AreEqual(1, Llamado.CorralDe(Corrales.CentroDe(1), s));
            Assert.AreEqual(-1, Llamado.CorralDe(Corrales.CentroDe(3), s), "cerrado");
            var v = Corrales.Valla(0);
            Assert.AreEqual(0, Llamado.CorralDe(new Vector2(v.xMin - Llamado.Cerca + 0.2f, v.center.y), s), "pegado a la valla, del lado de afuera");
            Assert.AreEqual(-1, Llamado.CorralDe(new Vector2(v.xMin - Llamado.Cerca - 0.5f, v.center.y), s));
            Assert.AreEqual(-1, Llamado.CorralDe(new Vector2(0, -12f), s), "en el club no hay corral");
            Assert.AreEqual(-1, Llamado.CorralDe(Corrales.CentroDe(0), null));
            // en el medio del camino, entre los dos primeros: el que queda más cerca
            Assert.AreEqual(1, Llamado.CorralDe(new Vector2(0.4f, v.center.y), s));
            Assert.AreEqual(0, Llamado.CorralDe(new Vector2(-0.4f, v.center.y), s));
        }

        [Test]
        public void El_llamado_pide_cuadrilla_corral_y_haber_esperado()
        {
            Assert.AreEqual(Llamado.Res.Ok, Llamado.Puede(3, 1, 0, 0));
            Assert.AreEqual(Llamado.Res.SinCuadrilla, Llamado.Puede(0, 1, 0, 0));
            Assert.AreEqual(Llamado.Res.YaEstan, Llamado.Puede(3, 1, 20, 110));
            Assert.AreEqual(Llamado.Res.Esperando, Llamado.Puede(3, 1, 0, 40));
            Assert.AreEqual(Llamado.Res.FueraDeCorral, Llamado.Puede(3, -1, 0, 0));
            Assert.AreEqual(Llamado.Res.Esperando, Llamado.Puede(3, -1, 0, 40), "primero avisa que hay que esperar");
            Assert.Greater(Llamado.Espera, Llamado.Dura, "no se puede tenerlos llamados todo el tiempo");
            foreach (Llamado.Res r in System.Enum.GetValues(typeof(Llamado.Res)))
                Assert.IsNotEmpty(Llamado.Texto(r, 1, 12.3f, 40.2f));
            StringAssert.Contains(Razas.Nombres[1], Llamado.Texto(Llamado.Res.Ok, 1, 0, 0));
            StringAssert.Contains("viene al corral de", Llamado.Texto(Llamado.Res.Ok, 1, 0, 0));
            StringAssert.Contains("en el corral de", Llamado.Texto(Llamado.Res.YaEstan, 1, 12.3f, 0));
            StringAssert.Contains("13 segundos", Llamado.Texto(Llamado.Res.YaEstan, 1, 12.3f, 0));
            StringAssert.Contains("41 segundos", Llamado.Texto(Llamado.Res.Esperando, 1, 0, 40.2f));
        }
    }
}
