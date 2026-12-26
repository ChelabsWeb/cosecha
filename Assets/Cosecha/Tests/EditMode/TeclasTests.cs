using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Cosecha.Tests
{
    // La tabla única de teclas (Teclas.cs): de ahí sale la lista de controles de Opciones.
    public sealed class TeclasTests
    {
        [Test]
        public void Cada_accion_tiene_una_sola_fila()
        {
            var vistas = new HashSet<Accion>();
            foreach (var f in Teclas.Tabla) Assert.IsTrue(vistas.Add(f.Accion), "repetida: " + f.Accion);
            foreach (Accion a in System.Enum.GetValues(typeof(Accion))) Assert.IsTrue(vistas.Contains(a), "sin fila: " + a);
        }

        [Test]
        public void Ninguna_tecla_hace_dos_cosas()
        {
            var vistas = new Dictionary<string, Accion>();
            foreach (var f in Teclas.Tabla)
                foreach (var t in f.Dibujo)
                {
                    Assert.IsFalse(vistas.ContainsKey(t), $"{t} está en {f.Accion} y en {(vistas.ContainsKey(t) ? vistas[t] : f.Accion)}");
                    vistas[t] = f.Accion;
                }
        }

        [Test]
        public void Los_nombres_entran_en_la_tarjeta()
        {
            foreach (var f in Teclas.Tabla)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(f.Nombre), f.Accion.ToString());
                Assert.LessOrEqual(f.Nombre.Length, Teclas.MaxNombre, f.Nombre);
                Assert.IsTrue(f.Dibujo != null && f.Dibujo.Length > 0, f.Nombre);
                foreach (var t in f.Dibujo) Assert.IsFalse(string.IsNullOrWhiteSpace(t), f.Nombre);
            }
        }

        [Test]
        public void Los_nombres_van_en_sentence_case_y_sin_flechas()
        {
            foreach (var f in Teclas.Tabla)
            {
                Assert.IsTrue(char.IsUpper(f.Nombre[0]), f.Nombre);
                Assert.AreNotEqual(f.Nombre.ToUpperInvariant(), f.Nombre, f.Nombre);
                foreach (char c in f.Nombre) Assert.IsFalse(c >= '←' && c <= '⇿', f.Nombre);
                foreach (var t in f.Dibujo) foreach (char c in t) Assert.IsFalse(c >= '←' && c <= '⇿', t);
            }
        }

        [Test]
        public void Tecla_devuelve_la_primera_que_se_dibuja()
        {
            Assert.AreEqual("E", Teclas.Usar);
            Assert.AreEqual("R", Teclas.Otra);
            Assert.AreEqual("H", Teclas.Parada);
            Assert.AreEqual("Clic izq.", Teclas.Cosechar);
            Assert.AreEqual("Clic der.", Teclas.Tirar);
            Assert.AreEqual("1", Teclas.Mano);
            Assert.AreEqual("G", Teclas.Fumar);
            Assert.AreEqual("Tab", Teclas.Cuadrilla);
            Assert.AreEqual("Esc", Teclas.Pausa);
            Assert.AreEqual("F1", Teclas.Admin);
            Assert.AreEqual("W", Teclas.Tecla(Accion.Caminar));
            Assert.AreEqual("", Teclas.Tecla((Accion)999));
        }

        [Test]
        public void La_tecla_de_saltear_es_la_del_tutorial() => Assert.AreEqual(Tutorial.TeclaSaltear, Teclas.Tecla(Accion.Saltear));

        [Test]
        public void Sin_fumar_la_G_no_figura()
        {
            Assert.IsTrue(Teclas.Lista(true, true).Exists(f => f.Accion == Accion.Fumar));
            Assert.IsFalse(Teclas.Lista(false, true).Exists(f => f.Accion == Accion.Fumar));
            Assert.AreEqual(Teclas.Tabla.Length, Teclas.Lista(true, true).Count);
        }

        [Test]
        public void Sin_primeros_pasos_la_T_no_figura()
        {
            Assert.IsTrue(Teclas.Lista(true, true).Exists(f => f.Accion == Accion.Saltear));
            Assert.IsFalse(Teclas.Lista(true, false).Exists(f => f.Accion == Accion.Saltear));
            Assert.AreEqual(Teclas.Tabla.Length - 2, Teclas.Lista(false, false).Count);
        }

        [Test]
        public void Lista_reusa_la_que_le_pasan()
        {
            var l = new List<Teclas.Fila> { default };
            Assert.AreSame(l, Teclas.Lista(true, true, l));
            Assert.AreEqual(Teclas.Tabla.Length, l.Count);
        }

        [Test]
        public void La_lista_va_agrupada()
        {
            // los grupos no se mezclan: una vez que se pasa al siguiente no vuelve el anterior
            var cerrados = new HashSet<GrupoTecla>(); GrupoTecla actual = Teclas.Tabla[0].Grupo;
            foreach (var f in Teclas.Tabla)
            {
                if (f.Grupo != actual) { cerrados.Add(actual); actual = f.Grupo; }
                Assert.IsFalse(cerrados.Contains(f.Grupo), f.Nombre);
            }
            foreach (GrupoTecla g in System.Enum.GetValues(typeof(GrupoTecla))) Assert.IsNotEmpty(Teclas.Titulo(g));
        }

        // Lo que el juego lee del teclado (InputSystem) → la acción que lo explica. Las de adentro de un menú
        // (Enter, las fichas del blackjack, borrar) se explican en el pie de ese menú, no en la lista.
        static readonly Dictionary<string, Accion> Lee = new Dictionary<string, Accion>
        {
            { "w", Accion.Caminar }, { "a", Accion.Caminar }, { "s", Accion.Caminar }, { "d", Accion.Caminar },
            { "upArrow", Accion.Caminar }, { "downArrow", Accion.Caminar }, { "leftArrow", Accion.Caminar }, { "rightArrow", Accion.Caminar },
            { "space", Accion.Saltar }, { "v", Accion.Camara },
            { "f", Accion.Cosechar }, { "q", Accion.Tirar }, { "e", Accion.Usar }, { "r", Accion.Otra }, { "h", Accion.Parada },
            { "digit1", Accion.Mano }, { "digit2", Accion.Manguera }, { "digit3", Accion.Gomera }, { "g", Accion.Fumar },
            { "tab", Accion.Cuadrilla }, { "c", Accion.Llamar }, { "t", Accion.Saltear }, { "m", Accion.Sonido }, { "n", Accion.Tema },
            { "escape", Accion.Pausa }, { "f1", Accion.Admin },
        };
        static readonly HashSet<string> DeMenu = new HashSet<string> { "enter", "numpadEnter", "shift", "digit4", "digit5", "digit6", "delete", "backspace" };

        [Test]
        public void Cubre_las_que_lee_el_juego()
        {
            string dir = Path.Combine(Application.dataPath, "Cosecha", "Scripts", "Runtime");
            var re = new Regex(@"\.(\w+)Key\.(wasPressedThisFrame|isPressed|wasReleasedThisFrame)");
            int leidas = 0;
            foreach (var archivo in Directory.GetFiles(dir, "*.cs"))
                foreach (Match m in re.Matches(File.ReadAllText(archivo)))
                {
                    string k = m.Groups[1].Value; leidas++;
                    Assert.IsTrue(Lee.ContainsKey(k) || DeMenu.Contains(k), $"{Path.GetFileName(archivo)} lee «{k}» y Teclas.cs no la tiene");
                }
            Assert.Greater(leidas, 20, "no encontró las lecturas del teclado: ¿cambió la forma de leerlo?");
            // y al revés: cada tecla de la lista existe en la tabla con su acción
            foreach (var par in Lee) Assert.IsNotNull(Teclas.De(par.Value).Dibujo, par.Key);
        }

        [Test]
        public void Las_alternativas_de_cosechar_y_tirar_estan_dichas()
        {
            CollectionAssert.AreEqual(new[] { "Clic izq.", "F" }, Teclas.De(Accion.Cosechar).Dibujo);
            CollectionAssert.AreEqual(new[] { "Clic der.", "Q" }, Teclas.De(Accion.Tirar).Dibujo);
            Assert.AreEqual("flechas", Teclas.De(Accion.Caminar).Tambien);
            Assert.AreEqual("rueda", Teclas.De(Accion.Manguera).Tambien);
            Assert.IsNull(Teclas.De(Accion.Usar).Tambien);
        }
    }
}
