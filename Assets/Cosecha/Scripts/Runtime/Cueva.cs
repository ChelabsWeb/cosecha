// La cueva, tanda 1 (CAPITULO2.md, ROADMAP §8.17): el pozo con el montacargas y el nivel 1, en la misma escena,
// 60 m abajo del costado del club. Se baja por la trampilla cuando la deuda está saldada. La roca, el piso y los
// detalles los arma SceneBuilder.BuildCueva con Cueva.fbx (cueva.py); CuevaVista los mueve. Acá, solo cuentas puras.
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

    // El montacargas: dónde está (profundidad desde la boca: 0 arriba, Espera guardado, Hondo en el nivel 1) y el viaje.
    public sealed class Montacargas
    {
        public readonly float Hondo;
        public float Prof { get; private set; }
        public bool Viajando => t >= 0;
        public bool Bajando { get; private set; }
        public bool Arriba => !Viajando && Prof <= 0.01f;
        public bool Abajo => !Viajando && Prof >= Hondo - 0.01f;
        public bool Guardado => !Viajando && Mathf.Abs(Prof - Cueva.Espera) < 0.01f;
        public float Destino => Viajando ? hasta : Prof;
        float t = -1, desde, hasta;

        public Montacargas(float hondo = Cueva.Hondo) { Hondo = hondo; Prof = Cueva.Espera; }

        // Arriba, o yendo a la boca, o saliendo de ella y todavía cerca: las tapas tienen que estar abiertas.
        public bool PorLaBoca => Arriba || (Viajando && (hasta <= 0.01f || desde <= 0.01f) && Prof < Cueva.TapaHasta);

        // Arranca hacia una profundidad (después de Cueva.Subida). Falso si ya viaja o ya está ahí.
        public bool Ir(float destino)
        {
            if (Viajando) return false;
            destino = Mathf.Clamp(destino, 0, Hondo);
            if (Mathf.Abs(destino - Prof) < 0.01f) return false;
            desde = Prof; hasta = destino; Bajando = destino > Prof; t = 0;
            return true;
        }
        public bool Viajar(bool bajar) => Ir(bajar ? Hondo : 0);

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

        public void Reset() { Prof = Cueva.Espera; t = -1; Bajando = false; }
    }
}
