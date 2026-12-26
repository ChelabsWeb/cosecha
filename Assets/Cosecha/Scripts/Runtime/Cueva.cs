// La cueva, tanda 1 (CAPITULO2.md, ROADMAP §8.17): el pozo con el montacargas y el nivel 1, en la misma escena,
// 60 m abajo del costado del club. Se baja por la trampilla cuando la deuda está saldada. La roca, el piso y los
// detalles los arma SceneBuilder.BuildCueva con Cueva.fbx (cueva.py); CuevaVista los mueve. Acá, solo cuentas puras.
// 25/12: el montacargas tiene paradas. Arriba, las macetas a 60 m y, cuando se abre con la compra del tablero
// (Macetas.KeyNivel), la galería de hongos a 95 m (Hongos.cs). En el piso de las macetas hay una reja que tapa el
// agujero del pozo y se abre solo mientras la jaula lo cruza.
using UnityEngine;

namespace Cosecha
{
    public static class Cueva
    {
        // Centro del pozo en el plano: al costado izquierdo del club, cerca del fondo (adentro del círculo de juego,
        // y la galería de abajo también).
        public static readonly Vector2 Trampilla = new Vector2(-7.4f, -13.5f);
        public const float Hondo = 60f;            // del suelo del campo al piso del nivel 1
        public const float Lado = 2.15f;           // lado del agujero (el cuello cuadrado del pozo)
        public const float Plat = 1.8f;            // lado de la plataforma
        public const float Piso = 0.1f;            // grueso del piso de la plataforma: abajo apoya, arriba queda a ras
        public const float AlcanceArriba = 2.1f;   // del centro de la trampilla, para la E
        public const float AlcanceAbajo = 1.9f;    // del centro de la plataforma, abajo
        public const float Umbral = 4f;            // más hondo que esto ya estás «en la cueva»
        public const float Vmax = 15f;             // m/s
        public const float Acel = 7.5f;            // m/s²
        public const float Subida = 0.45f;         // lo que tarda el jugador en subirse antes de arrancar
        public const float TapaHasta = 6f;         // con la plataforma más arriba que esto, las tapas se abren
        public const float TapaTarda = 0.6f;       // segundos para abrir o cerrar del todo
        public const float SolHasta = 14f;         // a esta profundidad ya no llega nada de afuera
        public const float Espera = 3f;            // sin usar, la plataforma queda guardada acá, con las tapas cerradas arriba
        public const float Guardar = 3.5f;         // alejándote más que esto de la boca, se vuelve a guardar

        // ---------- las paradas ----------
        public const float HondoHongos = 95f;      // del suelo del campo al piso de la galería de hongos
        public const int ParadaCampo = 0, ParadaMacetas = 1, ParadaHongos = 2;
        public const float RejaAntes = 7f;         // la reja de las macetas se abre con la jaula a esto de llegarle…
        public const float RejaDespues = 8f;       // …y se cierra cuando ya pasó esto más abajo
        public const float RejaTarda = 0.35f;      // segundos para abrir o cerrar del todo (a 15 m/s, RejaAntes da 0,47 s)

        // La galería de hongos se abre con la compra del tablero («Abrir el nivel 2»).
        public static bool HongosAbiertos(GameState s) => Macetas.Niveles(s) >= 2;
        // Cuántas paradas tiene el montacargas: campo y macetas; con los hongos abiertos, tres.
        public static int Paradas(GameState s) => HongosAbiertos(s) ? 3 : 2;
        // En qué nivel está parado alguien a esa profundidad: 0 el campo, 1 las macetas, 2 los hongos.
        public static int Nivel(float prof) => prof < Umbral ? ParadaCampo : prof < (Hondo + HondoHongos) / 2 ? ParadaMacetas : ParadaHongos;
        // A dónde lleva la H desde el nivel donde estás (-1 si no hay otra parada): del campo y de las macetas, a los
        // hongos; de los hongos, a las macetas. La E hace el viaje de siempre.
        public static int OtraParada(bool hongosAbiertos, int nivel) => !hongosAbiertos ? -1 : nivel == ParadaHongos ? ParadaMacetas : ParadaHongos;
        // Qué tanto manda la galería de hongos sobre la luz de la cueva: 0 en las macetas, 1 llegando abajo.
        public static float HundidoHongos(float prof) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Hondo + 4f, HondoHongos - 8f, prof));
        // Ángulo de cada hoja de la reja (0 cerrada, 88° colgando hacia el pozo) para un avance 0..1.
        public static float AnguloReja(float abre) => 88f * Mathf.SmoothStep(0, 1, Mathf.Clamp01(abre));

        public static bool Abierta(GameState s) => Deuda.Saldada(s);

        // Viaje con aceleración pareja, tope de velocidad y frenada igual (trapecio; triángulo si es corto).
        public static float Duracion(float d)
        {
            d = Mathf.Abs(d);
            float da = Vmax * Vmax / Acel;              // lo que se recorre acelerando y frenando a tope
            if (d <= da) return 2f * Mathf.Sqrt(d / Acel);
            return 2f * Vmax / Acel + (d - da) / Vmax;
        }

        // Cuánto se recorrió a los t segundos (0..d).
        public static float Recorrido(float d, float t)
        {
            d = Mathf.Abs(d);
            float T = Duracion(d);
            if (t <= 0) return 0;
            if (t >= T) return d;
            float ta = Mathf.Min(Vmax / Acel, T / 2), v = Acel * ta;
            if (t < ta) return 0.5f * Acel * t * t;
            float s1 = 0.5f * Acel * ta * ta, tc = T - 2 * ta;
            if (t < ta + tc) return s1 + v * (t - ta);
            float u = T - t;
            return d - 0.5f * Acel * u * u;
        }

        public static float Velocidad(float d, float t)
        {
            d = Mathf.Abs(d);
            float T = Duracion(d);
            if (t <= 0 || t >= T) return 0;
            float ta = Mathf.Min(Vmax / Acel, T / 2);
            if (t < ta) return Acel * t;
            if (t > T - ta) return Acel * (T - t);
            return Acel * ta;
        }

        // Qué tanto manda la cueva sobre la luz y la niebla: 0 en la superficie, 1 a SolHasta metros.
        public static float Hundido(float prof) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.5f, SolHasta, prof));

        // Las tapas abiertas solo con la trampilla abierta y la plataforma en la boca o pasando por ella.
        public static bool TapaAbierta(bool abierta, Montacargas mc) => abierta && mc.PorLaBoca;

        // Ángulo de cada tapa (0 cerrada, 105° abierta) para un avance 0..1.
        public static float AnguloTapa(float abre) => 105f * Mathf.SmoothStep(0, 1, Mathf.Clamp01(abre));

        // En la cueva = más hondo que el umbral. La casa del brujo también está bajo tierra (-40 m),
        // así que adentro de la casa nunca es «la cueva».
        public static bool Dentro(float y, float suelo, bool enCasa) => !enCasa && y < suelo - Umbral;
        public static bool Cerca(Vector3 a, Vector2 b, float r) { float dx = a.x - b.x, dz = a.z - b.y; return dx * dx + dz * dz < r * r; }
    }

    // El montacargas: dónde está (profundidad desde la boca: 0 arriba, Espera guardado, y la de cada parada) y el viaje.
    // Paradas: 0 el campo, 1 las macetas y, si se le pasa una tercera profundidad, 2 los hongos. La tercera arranca
    // cerrada: se abre con Abrir(3) cuando se compra el nivel.
    public sealed class Montacargas
    {
        readonly float[] paradas;
        public int Paradas => paradas.Length;
        public int Abiertas { get; private set; } = 2;                 // hasta cuál se puede ir (2: campo y macetas)
        public float Hondo => paradas[Abiertas - 1];                   // la parada más honda que está abierta
        public float ProfDe(int parada) => paradas[Mathf.Clamp(parada, 0, paradas.Length - 1)];
        public float Prof { get; private set; }
        public bool Viajando => t >= 0;
        public bool Bajando { get; private set; }
        // En qué parada está quieto (-1 viajando, guardado o a mitad de camino).
        public int En
        {
            get
            {
                if (Viajando) return -1;
                for (int i = 0; i < paradas.Length; i++) if (Mathf.Abs(Prof - paradas[i]) < 0.01f) return i;
                return -1;
            }
        }
        public bool EnParada(int parada) => parada >= 0 && En == parada;
        public bool Arriba => En == 0;
        public bool Abajo => En >= 1;                                  // quieto en una parada de la cueva
        public bool Guardado => !Viajando && Mathf.Abs(Prof - Cueva.Espera) < 0.01f;
        public float Destino => Viajando ? hasta : Prof;
        float t = -1, desde, hasta;

        public Montacargas(float hondo = Cueva.Hondo, float hondoHongos = 0)
        {
            paradas = hondoHongos > hondo ? new[] { 0f, hondo, hondoHongos } : new[] { 0f, hondo };
            Prof = Cueva.Espera;
        }

        // Cuántas paradas están abiertas (2 o 3). Con la jaula más abajo de lo que queda abierto, no se cierra.
        public void Abrir(int cuantas)
        {
            cuantas = Mathf.Clamp(cuantas, 2, paradas.Length);
            if (cuantas < Abiertas && (Prof > paradas[cuantas - 1] + 0.01f || (Viajando && hasta > paradas[cuantas - 1] + 0.01f))) return;
            Abiertas = cuantas;
        }

        // Arriba, o yendo a la boca, o saliendo de ella y todavía cerca: las tapas tienen que estar abiertas.
        public bool PorLaBoca => Arriba || (Viajando && (hasta <= 0.01f || desde <= 0.01f) && Prof < Cueva.TapaHasta);

        // El viaje en curso pasa por esa profundidad (las puntas cuentan).
        public bool Cruza(float prof) => Viajando && prof >= Mathf.Min(desde, hasta) - 0.01f && prof <= Mathf.Max(desde, hasta) + 0.01f;

        // La reja del piso de las macetas: abierta solo mientras la jaula cruza ese piso, yendo a los hongos o viniendo
        // de ellos. Un viaje entre el campo y las macetas no la toca: la jaula apoya encima.
        public bool PorLaReja
        {
            get
            {
                if (!Viajando || paradas.Length < 3) return false;
                float p1 = paradas[1];
                if (Mathf.Max(desde, hasta) <= p1 + 0.01f || Mathf.Min(desde, hasta) > p1 + 0.01f) return false;
                return Prof > p1 - Cueva.RejaAntes && Prof < p1 + Cueva.RejaDespues;
            }
        }

        // Arranca hacia una profundidad (después de Cueva.Subida). Falso si ya viaja o ya está ahí.
        public bool Ir(float destino)
        {
            if (Viajando) return false;
            destino = Mathf.Clamp(destino, 0, Hondo);
            if (Mathf.Abs(destino - Prof) < 0.01f) return false;
            desde = Prof; hasta = destino; Bajando = destino > Prof; t = 0;
            return true;
        }
        // A una parada: falso si no existe, está cerrada, ya viaja o ya está ahí.
        public bool IrA(int parada) => parada >= 0 && parada < Abiertas && Ir(paradas[parada]);
        // El viaje de siempre: a las macetas o a la boca.
        public bool Viajar(bool bajar) => IrA(bajar ? Cueva.ParadaMacetas : Cueva.ParadaCampo);

        // Avanza; verdadero el cuadro en que llega.
        public bool Tick(float dt)
        {
            if (t < 0) return false;
            t += dt;
            float d = Mathf.Abs(hasta - desde), u = t - Cueva.Subida;
            if (u >= Cueva.Duracion(d)) { Prof = hasta; t = -1; return true; }
            Prof = desde + Mathf.Sign(hasta - desde) * Cueva.Recorrido(d, u);
            return false;
        }

        // Cuánto va del subirse (0..1): el jugador se acomoda en el centro mientras tanto.
        public float Acomodo => t < 0 ? 1 : Mathf.Clamp01(t / Cueva.Subida);
        public float Velocidad => t < 0 ? 0 : Cueva.Velocidad(Mathf.Abs(hasta - desde), t - Cueva.Subida);

        public void Reset() { Prof = Cueva.Espera; t = -1; Bajando = false; Abiertas = 2; }
    }
}
