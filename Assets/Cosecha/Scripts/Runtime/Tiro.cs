// La animación del tiro a la tolva (ROADMAP §8.7). Tres tiempos:
//   salida: el cogollo sale chico de la boquilla, se pasa de tamaño y se asienta (y deja una estela de hojitas);
//   trago:  al entrar, la tolva se lo traga: se achica y baja hacia la garganta;
//   golpe:  la tolva se aplasta y rebota como un resorte, más fuerte cuanto más grande es el bulto.
// Todo puro (curvas y un resorte) para probarlo sin escena; lo dibujan Game y TolvaGolpe.
using UnityEngine;

namespace Cosecha
{
    public static class Tiro
    {
        // ---------- salida ----------
        public const float SalidaDur = 0.22f;
        public const float SalidaDesde = 0.5f;     // escala con la que asoma de la boquilla
        const float Rebote = 3f;                   // easeOutBack: con 3 se pasa un 12 % antes de asentarse

        public static float Salida(float t)
        {
            if (t <= 0) return SalidaDesde;
            if (t >= SalidaDur) return 1;
            float x = t / SalidaDur - 1;
            float e = 1 + (Rebote + 1) * x * x * x + Rebote * x * x;
            return SalidaDesde + (1 - SalidaDesde) * e;
        }

        // ---------- cadencia ----------
        // Cuánto falta para el tiro que sigue. Lo que este cuadro se pasó cuenta para el próximo: sin eso, a 40 cuadros por
        // segundo salían 20 tiros en vez de 30. Después de un rato sin tirar no se junta nada.
        public static float Proximo(float falta, float cada, float dt) => Mathf.Max(falta, -Mathf.Max(0, dt)) + cada;

        // ---------- estela ----------
        public const float EstelaDur = 0.6f;       // segundos de vuelo con hojitas detrás
        public static bool ConEstela(float age, bool enElPiso) => !enElPiso && age < EstelaDur;

        // ---------- trago ----------
        public const float TragoDur = 0.14f;
        public const float TragoHondo = 0.35f;     // cuánto baja dentro de la boca mientras se achica

        public static float TragoEscala(float t)
        {
            float u = Mathf.Clamp01(t / TragoDur);
            return 1 - u * u;
        }

        // 0 = donde entró, 1 = en la garganta (sale rápido y frena)
        public static float TragoAvance(float t)
        {
            float u = Mathf.Clamp01(t / TragoDur);
            return 1 - (1 - u) * (1 - u);
        }

        public static bool TragoListo(float t) => t >= TragoDur;

        // ---------- el embudo ----------
        // 24/12: un tiro tuyo que pasaba por arriba de la tolva seguía de largo. Ahora arriba de la boca hay una
        // columna invisible, más ancha que la boca: lo que la cruza pierde el envión y cae adentro.
        public const float EmbudoRadio = 1.1f, EmbudoAlto = 2.2f, EmbudoBajo = 0.1f;
        public const float EmbudoTiron = 6f;       // qué tan rápido se va al centro de la boca (1/s)
        public const float EmbudoSube = 1f;        // adentro no sube más rápido que esto (m/s)

        // ¿El tramo antes→ahora pasa por la columna? 'punto' es el del tramo más cercano al eje: ahí se lo frena,
        // así un tiro rápido no la atraviesa entre un cuadro y el siguiente.
        public static bool Embudo(Vector3 antes, Vector3 ahora, Vector3 boca, out Vector3 punto)
        {
            Vector2 a = new Vector2(antes.x - boca.x, antes.z - boca.z), s = new Vector2(ahora.x - antes.x, ahora.z - antes.z);
            float l2 = s.sqrMagnitude;
            float u = l2 < 1e-8f ? 1 : Mathf.Clamp01(-Vector2.Dot(a, s) / l2);
            punto = Vector3.Lerp(antes, ahora, u);
            float dx = punto.x - boca.x, dz = punto.z - boca.z;
            return dx * dx + dz * dz < EmbudoRadio * EmbudoRadio && punto.y > boca.y - EmbudoBajo && punto.y < boca.y + EmbudoAlto;
        }

        // La velocidad adentro de la columna: hacia el centro de la boca, sin seguir subiendo.
        public static Vector3 EmbudoVel(Vector3 p, Vector3 v, Vector3 boca) =>
            new Vector3((boca.x - p.x) * EmbudoTiron, Mathf.Min(v.y, EmbudoSube), (boca.z - p.z) * EmbudoTiron);

        // ---------- golpe ----------
        // Un cogollo suelto pega de a poco; un fardo (500) pega con todo.
        public const float FuerzaMin = 0.45f;
        public static float Fuerza(int n)
        {
            if (n <= 1) return FuerzaMin;
            float k = Mathf.Log(n) / Mathf.Log(500);
            return Mathf.Clamp(FuerzaMin + (1 - FuerzaMin) * k, FuerzaMin, 1);
        }

        // Escala de la tolva para un estiramiento x (negativo = aplastada): baja en Y y se ensancha en XZ.
        public static Vector3 Escala(float x) => new Vector3(1 - 0.6f * x, 1 + x, 1 - 0.6f * x);
    }

    // Resorte amortiguado de la tolva. x < 0: aplastada. Con tiros seguidos queda un poco hundida y al soltar se sacude.
    public struct Resorte
    {
        public float x, v;
        public const float K = 260f, C = 9f, Impulso = 3.2f, Tope = 0.18f;
        const float Paso = 1f / 120f;

        // Si ya está hundida, cada golpe empuja menos: una ráfaga la deja comiendo sin aplastarla contra el tope.
        public void Golpe(float fuerza) => v -= Impulso * Mathf.Clamp01(fuerza) * Mathf.Clamp01(1 - Mathf.Max(0, -x) / Tope);

        public void Step(float dt)
        {
            dt = Mathf.Min(dt, 0.25f);   // después de una pausa larga no hay que simular segundos enteros
            while (dt > 1e-6f)
            {
                float h = Mathf.Min(dt, Paso); dt -= h;
                v += (-K * x - C * v) * h;
                x += v * h;
                if (x > Tope) { x = Tope; if (v > 0) v = 0; }
                else if (x < -Tope) { x = -Tope; if (v < 0) v = 0; }
            }
        }

        public bool Quieto => Mathf.Abs(x) < 1e-3f && Mathf.Abs(v) < 1e-2f;
    }
}
