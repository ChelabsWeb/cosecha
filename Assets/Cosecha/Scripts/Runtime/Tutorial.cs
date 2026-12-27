// Los primeros pasos (23/12, pedido del usuario: «Tutorial que se pueda skipear»). Funciones puras: las usan el juego,
// el HUD (HudTutorial.cs) y los tests.
// Seis pasos cortos, cada uno atado a algo que el jugador hace de verdad: arrancar, vender, comprar, las tijeras, la
// primera cuota y la aspiradora (el guion sale de «Los primeros diez minutos» del doc de diseño). No se guarda por
// cuál va: el paso se lee de la partida, así una partida avanzada no ve nada y una a medio camino sigue donde le toca.
// Lo único que se guarda es si lo salteó (GameState.tutoFuera); se vuelve a prender desde Opciones.
using System;
using UnityEngine;

namespace Cosecha
{
    public static class Tutorial
    {
        public const string TeclaSaltear = "T";

        sealed class Def
        {
            public string Titulo, Tecla, Texto;
            public Func<GameState, bool> Hecho;
            public Func<GameState, float> Cuesta;   // null: el paso no es de juntar plata
        }

        static bool Compro(GameState s)
        {
            if (s.tools.Count > 0) return true;
            foreach (int v in s.lvVals) if (v > 0) return true;
            return false;
        }

        static readonly Def[] Pasos =
        {
            new Def { Titulo = "Arrancá cogollos", Tecla = "Clic izq.", Texto = "Mantenelo apretado frente a una planta.",
                      Hecho = s => s.bag > 0 || s.sold > 0 || s.earned > 0 || Compro(s) },
            new Def { Titulo = "Tiráselos a Pistaccio", Tecla = "Clic der.", Texto = "Está al lado del club. Lo que come, se cobra.",
                      Hecho = s => s.sold > 0 || s.earned > 0 || Compro(s) },
            new Def { Titulo = "Andá a la ferretería", Tecla = "E", Texto = "Frente al primer corral. Empezá por los guantes.",
                      Hecho = Compro, Cuesta = s => Economy.Tool("guantes").Cost },
            new Def { Titulo = "Comprá las tijeras", Tecla = "E", Texto = "Un tijeretazo corta la planta entera.",
                      Hecho = s => s.Has("tijeras") || s.Has("aspi"), Cuesta = s => Economy.Tool("tijeras").Cost },
            new Def { Titulo = "Pagá la primera cuota", Tecla = "E", Texto = "Se la pagás al Gordo, en el mostrador del club.",
                      Hecho = s => s.cuotas > 0, Cuesta = Deuda.Proxima },
            new Def { Titulo = "Arreglá la aspiradora", Tecla = "E", Texto = "Está rota en el banco, al costado del club.",
                      Hecho = s => s.Has("aspi"), Cuesta = s => Economy.Tool("aspi").Cost },
        };

        public static int Total => Pasos.Length;

        // El primer paso sin hacer (Total si están todos). Comprar las tijeras de entrada cumple también «comprá algo».
        public static int Paso(GameState s)
        {
            if (s == null) return Total;
            for (int i = 0; i < Pasos.Length; i++) if (!Pasos[i].Hecho(s)) return i;
            return Pasos.Length;
        }

        public static bool Completo(GameState s) => Paso(s) >= Total;
        public static bool Visible(GameState s) => s != null && !s.tutoFuera && !Completo(s);

        // Lo apaga. Devuelve si había algo que saltear, para que la tecla no avise de más.
        public static bool Saltear(GameState s)
        {
            if (!Visible(s)) return false;
            s.tutoFuera = true;
            return true;
        }

        // Lo vuelve a prender desde Opciones, en el paso que le toque. Con todo hecho no hay nada que mostrar.
        public static bool Volver(GameState s)
        {
            if (s == null || Completo(s)) return false;
            s.tutoFuera = false;
            return true;
        }

        static Def Def_(GameState s) { int i = Paso(s); return i < Pasos.Length ? Pasos[i] : null; }

        public static string Cuenta(GameState s) => Completo(s) ? "" : $"Paso {Paso(s) + 1} de {Total}";
        public static string Titulo(GameState s) => Def_(s)?.Titulo ?? "";
        public static string Tecla(GameState s) => Def_(s)?.Tecla ?? "";
        public static string Texto(GameState s) => Def_(s)?.Texto ?? "";

        // La plata que falta para el paso; 0 si ya alcanza o si el paso no es de juntar.
        public static float Falta(GameState s)
        {
            var d = Def_(s);
            return d?.Cuesta == null ? 0 : Mathf.Max(0, d.Cuesta(s) - s.money);
        }

        // «Te faltan $13», como las filas del mostrador. Vacío si no falta nada.
        public static string FaltaTexto(GameState s)
        {
            float f = Falta(s);
            return f > 0 ? $"Te faltan {Economy.Money(f)}" : "";
        }
    }
}
