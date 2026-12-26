// Línea hud (25/12): la tabla única de teclas (HUD_PASADA.md, O2). De acá sale la lista de controles de Opciones y
// el rótulo de cada tecla que dibuja el HUD: antes la lista estaba escrita a mano, se salía de la tarjeta y le
// faltaban R, H, T, Tab, V y F1.
// Todavía no manda sobre el teclado: las lecturas siguen en Game*.cs y PlayerController.cs (reasignar teclas queda
// para después de la demo). Si se cambia una tecla allá, se cambia acá: el test TeclasTests.Cubre_las_que_lee_el_juego
// avisa de las que se sabe que existen.
using System.Collections.Generic;

namespace Cosecha
{
    public enum Accion
    {
        Caminar, Mirar, Saltar, Cosechar, Tirar, Usar, Otra, Parada,
        Mano, Manguera, Gomera, Cuadrilla, Llamar, Camara, Fumar, Saltear, Sonido, Tema, Pausa, Admin,
    }

    public enum GrupoTecla { Moverse, Manos, Juego }

    public static class Teclas
    {
        public readonly struct Fila
        {
            public readonly Accion Accion;
            public readonly GrupoTecla Grupo;
            public readonly string Nombre;       // corto: tiene que entrar en media tarjeta (MaxNombre)
            public readonly string[] Dibujo;     // las teclas, como se dibujan (si hay dos, cualquiera sirve)
            public readonly string Tambien;      // otra forma de hacerlo que no es una tecla («flechas», «rueda»), o null
            public Fila(Accion a, GrupoTecla g, string nombre, string tambien, params string[] dibujo)
            { Accion = a; Grupo = g; Nombre = nombre; Tambien = tambien; Dibujo = dibujo; }
        }

        public const int MaxNombre = 22;         // letras: más que esto no entra al lado de las teclas

        // El orden es el de la lista de Opciones.
        public static readonly Fila[] Tabla =
        {
            new Fila(Accion.Caminar,   GrupoTecla.Moverse, "Caminar", "flechas", "W", "A", "S", "D"),
            new Fila(Accion.Mirar,     GrupoTecla.Moverse, "Mirar", null, "Mouse"),
            new Fila(Accion.Saltar,    GrupoTecla.Moverse, "Saltar · timbre", null, "Espacio"),
            new Fila(Accion.Camara,    GrupoTecla.Moverse, "Cambiar la vista", null, "V"),
            new Fila(Accion.Cosechar,  GrupoTecla.Manos,   "Cosechar", null, "Clic izq.", "F"),
            new Fila(Accion.Tirar,     GrupoTecla.Manos,   "Tirarle a Pistaccio", null, "Clic der.", "Q"),
            new Fila(Accion.Usar,      GrupoTecla.Manos,   "Usar · subirte", null, "E"),
            new Fila(Accion.Otra,      GrupoTecla.Manos,   "La otra acción", null, "R"),
            new Fila(Accion.Parada,    GrupoTecla.Manos,   "La otra parada", null, "H"),
            new Fila(Accion.Mano,      GrupoTecla.Manos,   "Volver a cosechar", null, "1"),
            new Fila(Accion.Manguera,  GrupoTecla.Manos,   "Manguera", "rueda", "2"),
            new Fila(Accion.Gomera,    GrupoTecla.Manos,   "Gomera", "rueda", "3"),
            new Fila(Accion.Fumar,     GrupoTecla.Manos,   "Armarte uno", null, "G"),
            new Fila(Accion.Cuadrilla, GrupoTecla.Juego,   "Cuadrilla", null, "Tab"),
            new Fila(Accion.Llamar,    GrupoTecla.Juego,   "Llamar a la cuadrilla", null, "C"),   // línea chacra: vienen todos a tu corral (Game.Chacra.cs)
            new Fila(Accion.Saltear,   GrupoTecla.Juego,   "Saltear los pasos", null, "T"),
            new Fila(Accion.Sonido,    GrupoTecla.Juego,   "Sonido", null, "M"),
            new Fila(Accion.Tema,      GrupoTecla.Juego,   "Otro tema", null, "N"),
            new Fila(Accion.Pausa,     GrupoTecla.Juego,   "Pausa", null, "Esc"),
            new Fila(Accion.Admin,     GrupoTecla.Juego,   "Admin", null, "F1"),
        };

        public static Fila De(Accion a)
        {
            foreach (var f in Tabla) if (f.Accion == a) return f;
            return default;
        }

        // La tecla de una acción como se dibuja en el HUD (la primera, si son varias).
        public static string Tecla(Accion a) { var d = De(a).Dibujo; return d != null && d.Length > 0 ? d[0] : ""; }

        // Las de todos los días, para no repetir De(...) en cada indicación.
        public static string Usar => Tecla(Accion.Usar);
        public static string Otra => Tecla(Accion.Otra);
        public static string Parada => Tecla(Accion.Parada);
        public static string Cosechar => Tecla(Accion.Cosechar);
        public static string Tirar => Tecla(Accion.Tirar);
        public static string Mano => Tecla(Accion.Mano);
        public static string Fumar => Tecla(Accion.Fumar);
        public static string Cuadrilla => Tecla(Accion.Cuadrilla);
        public static string Pausa => Tecla(Accion.Pausa);
        public static string Admin => Tecla(Accion.Admin);

        // ¿Va en la lista? Lo apagado en Opciones no figura (la G sin fumar no hace nada) y la T deja de saltear
        // cuando ya no hay primeros pasos.
        public static bool Visible(Accion a, bool fumar, bool tutorial) =>
            a == Accion.Fumar ? fumar : a != Accion.Saltear || tutorial;

        public static List<Fila> Lista(bool fumar, bool tutorial, List<Fila> en = null)
        {
            var l = en ?? new List<Fila>(); l.Clear();
            foreach (var f in Tabla) if (Visible(f.Accion, fumar, tutorial)) l.Add(f);
            return l;
        }

        public static string Titulo(GrupoTecla g) => g == GrupoTecla.Moverse ? "Moverse" : g == GrupoTecla.Manos ? "Manos" : "Juego";
    }
}
