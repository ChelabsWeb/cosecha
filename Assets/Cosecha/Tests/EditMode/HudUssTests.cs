using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // Lee Hud.uss y cuida los cimientos de lectura (HUD_PASADA.md, H4, H12 y H13): la escala de seis tamaños con piso
    // de 20 px, los fondos de estado como tokens y el papel sobre celeste solo en letra grande.
    public sealed class HudUssTests
    {
        public static readonly int[] Escala = { 20, 22, 26, 30, 38, 52 };
        public const int Piso = 20, GrandeSobreCeleste = 26;
        // Fuera de la escala, y solo para las letras pintadas de un cartel de madera y el nombre de la raza nueva.
        public const int Cartel = 72;
        static bool EsCartel(string sel) => sel.EndsWith(".letrero") || sel == ".nueva-nombre";

        static string Uss() => File.ReadAllText(Path.Combine(Application.dataPath, "Cosecha", "UI", "Hud.uss"));

        // Las reglas del archivo: selector y cuerpo (sin los comentarios).
        static List<(string sel, string cuerpo)> Reglas()
        {
            string t = Regex.Replace(Uss(), @"/\*.*?\*/", "", RegexOptions.Singleline);
            var l = new List<(string, string)>();
            foreach (Match m in Regex.Matches(t, @"([^{}]+)\{([^{}]*)\}")) l.Add((m.Groups[1].Value.Trim(), m.Groups[2].Value));
            return l;
        }

        [Test]
        public void El_archivo_se_lee_y_tiene_reglas() => Assert.Greater(Reglas().Count, 300);

        [Test]
        public void Todos_los_tamanos_de_letra_son_de_la_escala()
        {
            int vistos = 0;
            foreach (var (sel, cuerpo) in Reglas())
                foreach (Match m in Regex.Matches(cuerpo, @"font-size:\s*([^;]+);"))
                {
                    vistos++;
                    var px = Regex.Match(m.Groups[1].Value.Trim(), @"^(\d+)px$");
                    Assert.IsTrue(px.Success, $"{sel}: «font-size: {m.Groups[1].Value}» no está en px enteros");
                    int n = int.Parse(px.Groups[1].Value);
                    if (n == Cartel && EsCartel(sel)) continue;
                    Assert.Contains(n, Escala, $"{sel}: {n} px está fuera de la escala 20 · 22 · 26 · 30 · 38 · 52");
                }
            Assert.Greater(vistos, 100);
        }

        [Test]
        public void Ningun_texto_baja_del_piso()
        {
            // a 1366 × 768 la interfaz mide 0,711: el piso de 20 px queda en 14 px reales
            foreach (var (sel, cuerpo) in Reglas())
                foreach (Match m in Regex.Matches(cuerpo, @"font-size:\s*(\d+)px"))
                    Assert.GreaterOrEqual(int.Parse(m.Groups[1].Value), Piso, sel);
            Assert.GreaterOrEqual(Piso * 768f / 1080f, 14f);
        }

        [Test]
        public void La_escala_esta_ordenada_y_arranca_en_el_piso()
        {
            Assert.AreEqual(6, Escala.Length);
            Assert.AreEqual(Piso, Escala[0]);
            for (int i = 1; i < Escala.Length; i++) Assert.Greater(Escala[i], Escala[i - 1]);
        }

        [Test]
        public void Todas_las_imagenes_que_pide_existen()
        {
            string ui = Path.Combine(Application.dataPath, "Cosecha", "UI"); int vistas = 0;
            foreach (Match m in Regex.Matches(Uss(), @"url\(""([^""]+)""\)")) { vistas++; FileAssert.Exists(Path.Combine(ui, m.Groups[1].Value)); }
            Assert.Greater(vistas, 40);
        }

        [TestCase("club")] [TestCase("ferreteria")] [TestCase("vivero")] [TestCase("riego")] [TestCase("taller")] [TestCase("tablero")]
        public void Cada_lugar_tiene_su_color(string tema)
        {
            StringAssert.IsMatch(@"\.tema--" + tema + @" \.mueble-cuerpo \{ background-color", Uss());
            StringAssert.IsMatch(@"\.tema--" + tema + @" \.tablon-tabla \{ background-color", Uss());
        }

        [TestCase("--pistacho")]
        [TestCase("--aviso-fondo")]
        [TestCase("--urgente-fondo")]
        [TestCase("--gana-fondo")]
        [TestCase("--celeste-hondo")]
        public void Los_tokens_de_estado_existen(string token) => StringAssert.IsMatch(Regex.Escape(token) + @":\s*rgb", Uss());

        [TestCase("rgb(246, 206, 192)")]
        [TestCase("rgb(196, 232, 150)")]
        [TestCase("rgb(204, 186, 164)")]
        [TestCase("rgb(212, 230, 244)")]
        public void Los_fondos_de_estado_no_van_escritos_a_mano(string color)
        {
            foreach (var (sel, cuerpo) in Reglas())
                if (sel != ":root") StringAssert.DoesNotContain(color, cuerpo, sel);
        }

        [Test]
        public void Sobre_celeste_el_papel_va_en_letra_grande()
        {
            // H13: papel sobre --celeste da 3,9:1. En la misma regla, fondo celeste y letra de menos de 26 px no van juntos.
            foreach (var (sel, cuerpo) in Reglas())
            {
                if (!Regex.IsMatch(cuerpo, @"background-color:\s*var\(--celeste\)\s*;")) continue;
                var fs = Regex.Match(cuerpo, @"font-size:\s*(\d+)px");
                if (fs.Success) Assert.GreaterOrEqual(int.Parse(fs.Groups[1].Value), GrandeSobreCeleste, sel);
            }
        }

        [TestCase(".pz-ficha", 44)]
        [TestCase(".pz-carga", 46)]
        [TestCase(".pz-marca-caja", 38)]
        public void Las_tres_recetas_tienen_su_alto(string receta, int alto)
        {
            foreach (var (sel, cuerpo) in Reglas())
                if (sel == receta) { StringAssert.IsMatch(@"height:\s*" + alto + "px", cuerpo, sel); return; }
            Assert.Fail("falta la receta " + receta);
        }

        [Test]
        public void Las_teclas_chicas_tienen_una_sola_medida()
        {
            // antes había teclas de 26, 28, 30 y 32 px con letra de 14 a 16
            foreach (var (sel, cuerpo) in Reglas())
            {
                if (!sel.EndsWith(".key") || sel == ".key") continue;
                var h = Regex.Match(cuerpo, @"(?<!-)height:\s*(\d+)px");
                if (h.Success) Assert.AreEqual(34, int.Parse(h.Groups[1].Value), sel);
            }
        }
    }
}
