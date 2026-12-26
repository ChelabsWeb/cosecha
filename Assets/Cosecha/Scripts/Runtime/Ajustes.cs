// Las cuentas de las opciones (HudOpciones.cs las muestra, Game.Hud.cs las aplica): lógica pura, con tests.
// Cada valor que entra de un archivo viejo o roto se acomoda acá: nada de lo que se lee de Opciones se usa sin pasar por estas.
// Los números son provisorios: están como constantes con nombre para tocarlos en un solo lado.
using UnityEngine;

namespace Cosecha
{
    public static class Ajustes
    {
        // ───────── sonido ─────────
        public const float VolPaso = 0.05f;
        // Un volumen siempre entre 0 y 1, de a pasos de 5 %.
        public static float Vol(float v) => float.IsNaN(v) ? 1f : Mathf.Round(Mathf.Clamp01(v) / VolPaso) * VolPaso;
        // Lo que suena un grupo: el general por el suyo. Musica y Sfx multiplican su volumen por esto.
        public static float Suena(float general, float grupo) => Vol(general) * Vol(grupo);
        public static string Pct(float v) => Mathf.RoundToInt(Vol(v) * 100f) + "\u00a0%";

        // ───────── mouse ─────────
        public const float SensMin = 0.3f, SensMax = 2.5f, SensPaso = 0.1f, SensBase = 1f;
        public static float Sens(float v) => float.IsNaN(v) || v <= 0 ? SensBase : Mathf.Round(Mathf.Clamp(v, SensMin, SensMax) / SensPaso) * SensPaso;
        public static string SensTexto(float v) => Sens(v).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
        // El mouse para arriba mira para arriba, salvo que se invierta.
        public static float MirarY(float dy, bool invertir) => invertir ? -dy : dy;

        // ───────── cámara ─────────
        public const float FovMin = 60f, FovMax = 95f, FovPaso = 5f, FovBase = 70f;
        public static float Fov(float v) => float.IsNaN(v) || v <= 0 ? FovBase : Mathf.Round(Mathf.Clamp(v, FovMin, FovMax) / FovPaso) * FovPaso;
        public static string FovTexto(float v) => Mathf.RoundToInt(Fov(v)) + "°";

        // ───────── menos movimiento ─────────
        // El vaivén del pegue, el sacudón y el golpe de zoom: con «menos movimiento» no hay ninguno.
        public static float Movimiento(float v, bool menos) => menos ? 0f : v;

        // ───────── tamaño de la interfaz ─────────
        public static readonly float[] Tamanos = { 1f, 1.15f, 1.3f };
        public const int SinElegir = -1;
        public const int AltoChico = 900;          // con menos alto que esto la interfaz arranca un paso más grande
        public const int AnchoBase = 1920, AltoBase = 1080;
        public static int TamanoInicial(int altoPantalla) => altoPantalla > 0 && altoPantalla < AltoChico ? 1 : 0;
        // El paso que vale: el que eligió el jugador o, si nunca eligió, el que le toca a su pantalla.
        public static int Tamano(int elegido, int altoPantalla) => elegido >= 0 && elegido < Tamanos.Length ? elegido : TamanoInicial(altoPantalla);
        public static string TamanoTexto(int paso) => Mathf.RoundToInt(Tamanos[Mathf.Clamp(paso, 0, Tamanos.Length - 1)] * 100f) + "\u00a0%";
        // El lienzo sobre el que se dibuja la interfaz: achicarlo agranda todo lo que va adentro.
        public static Vector2Int Lienzo(int paso)
        {
            float k = Tamanos[Mathf.Clamp(paso, 0, Tamanos.Length - 1)];
            return new Vector2Int(Mathf.RoundToInt(AnchoBase / k), Mathf.RoundToInt(AltoBase / k));
        }
        // Cuánto hay que achicar una pieza para que entre en lo que queda de pantalla (1 = entra como está).
        public static float Encaje(float ancho, float alto, float lugarAncho, float lugarAlto)
        {
            if (!(ancho > 0) || !(alto > 0) || !(lugarAncho > 0) || !(lugarAlto > 0)) return 1f;   // así también cae lo que no es un número
            return Mathf.Min(1f, Mathf.Min(lugarAncho / ancho, lugarAlto / alto));
        }

        // ───────── pantalla y calidad ─────────
        public const int Completa = 0, Ventana = 1;
        public static readonly string[] Modos = { "Completa", "Ventana" };
        public static int Modo(int v) => v == Ventana ? Ventana : Completa;
        // La ventana, cuando no es pantalla completa: 16:9, cuatro quintos del alto del monitor y nunca menos de 720.
        public const int VentanaMinAlto = 720; public const float VentanaParte = 0.8f;
        public static Vector2Int VentanaDe(int anchoMonitor, int altoMonitor)
        {
            if (anchoMonitor <= 0 || altoMonitor <= 0) return new Vector2Int(1280, VentanaMinAlto);
            int alto = Mathf.Min(altoMonitor, Mathf.Max(VentanaMinAlto, Mathf.RoundToInt(altoMonitor * VentanaParte / 2f) * 2));
            int ancho = Mathf.Min(anchoMonitor, Mathf.RoundToInt(alto * 16f / 9f / 2f) * 2);
            return new Vector2Int(ancho, alto);
        }
        public const int Automatica = 0, Liviana = 1, Nitida = 2;
        public static readonly string[] Calidades = { "Automática", "Liviana", "Nítida" };
        public static int CalidadDe(int v) => v == Liviana || v == Nitida ? v : Automatica;
        // La escala del dibujo que queda fija, o -1 si la decide el juego según los cuadros por segundo (Calidad.cs).
        public static float EscalaFija(int calidad) => CalidadDe(calidad) == Liviana ? Calidad.Min : CalidadDe(calidad) == Nitida ? Calidad.Max : -1f;

        // ───────── cosechar: mantener o alternar ─────────
        // ¿Está cosechando? Manteniendo: mientras aprieta. Alternando: un toque prende y otro apaga;
        // se apaga solo cuando no se puede cosechar (un menú, la pausa, las manos ocupadas).
        public static bool Gatillo(bool alternar, bool prendido, bool toque, bool apretado, bool puede)
        {
            if (!puede) return false;
            if (!alternar) return apretado;
            return toque ? !prendido : prendido;
        }

        // ───────── la pausa: dónde estabas ─────────
        public static string Jugado(float seg)
        {
            int min = Mathf.FloorToInt(Mathf.Max(0, seg) / 60f);
            if (min < 1) return "menos de un minuto";
            if (min == 1) return "1 minuto";
            if (min < 60) return min + " minutos";
            int h = min / 60, m = min % 60;
            return m == 0 ? h + " h" : h + " h " + m + " min";
        }
        public static string Guardada(float seg)
        {
            if (seg < 0 || float.IsInfinity(seg) || float.IsNaN(seg)) return "sin guardar";
            if (seg < 1) return "recién guardada";
            if (seg < 60) return "guardada hace " + Mathf.FloorToInt(seg) + " s";
            return "guardada hace " + Mathf.FloorToInt(seg / 60f) + " min";
        }
    }
}
