// Línea cueva (enjambre, 25/12): la vagoneta de la galería. Una vía cerrada da la vuelta al salón por afuera de los
// seis grupos de macetas; te subís con E, W la acelera, S la frena o la hace ir para atrás, y sola sigue rodando.
// Arriba de la vagoneta se puede seguir cosechando: la vía pasa a tiro de aspiradora de los seis grupos.
// Acá va la cuenta, sin escena: la vía (una curva cerrada que pasa por las marcas Via<i> de cueva.py) y el carro.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public static class Vagoneta
    {
        // ---------- números provisorios, juntos para ajustarlos de una ----------
        public const float VelMax = 6.5f;      // metros por segundo a fondo (a pie se corre a unos 5)
        public const float Acel = 4.5f;        // lo que gana por segundo con W o S apretada
        public const float Roce = 0.35f;       // lo que pierde por segundo rodando sola
        public const float Freno = 7f;         // lo que pierde por segundo vacía, hasta quedar quieta
        public const float Alcance = 2.6f;     // desde dónde te podés subir
        public const float Piso = 0.54f;       // altura del piso de la batea (cueva_kit.py, zb)
        public const float Bajada = 1.35f;     // a qué distancia del eje de la vía quedás al bajarte
        public const float RadioRueda = 0.156f;
        public const float Trocha = 0.60f;     // entre los dos rieles (cueva_kit.py, TROCHA)
        public const float AlcanceAlto = 2.5f; // y a lo sumo esto de desnivel entre tus pies y el carro

        // ¿Llegás a subirte? Cerca mirando de arriba y en el mismo piso: la galería de hongos queda 35 m justo
        // debajo de la vía, y parado ahí abajo la E te subía a la vagoneta de las macetas.
        public static bool AlAlcance(Vector3 pies, Vector3 carro)
        {
            float dx = pies.x - carro.x, dz = pies.z - carro.z;
            return dx * dx + dz * dz < Alcance * Alcance && Mathf.Abs(pies.y - carro.y) < AlcanceAlto;
        }
    }

    // Una curva cerrada que pasa por todos los puntos, medida en metros.
    public sealed class Via
    {
        readonly Vector3[] p; readonly float[] acum;
        public float Largo { get; }
        public int Tramos => p.Length;

        public Via(IList<Vector3> marcas, int porTramo = 8)
        {
            int n = marcas != null ? marcas.Count : 0;
            if (n < 3) { p = new[] { n > 0 ? marcas[0] : Vector3.zero }; acum = new[] { 0f }; Largo = 0; return; }
            porTramo = Mathf.Max(1, porTramo);
            p = new Vector3[n * porTramo]; acum = new float[p.Length];
            for (int i = 0; i < n; i++)
            {
                Vector3 a = marcas[(i + n - 1) % n], b = marcas[i], c = marcas[(i + 1) % n], d = marcas[(i + 2) % n];
                for (int k = 0; k < porTramo; k++) p[i * porTramo + k] = Curva(a, b, c, d, k / (float)porTramo);
            }
            float l = 0;
            for (int i = 0; i < p.Length; i++) { acum[i] = l; l += Vector3.Distance(p[i], p[(i + 1) % p.Length]); }
            Largo = l;
        }

        // Catmull-Rom: pasa por b (t = 0) y por c (t = 1).
        static Vector3 Curva(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
            0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));

        public float Mod(float s) => Largo <= 0 ? 0 : (s % Largo + Largo) % Largo;

        int Tramo(float s)
        {
            int lo = 0, hi = p.Length - 1;
            while (lo < hi) { int m = (lo + hi + 1) / 2; if (acum[m] <= s) lo = m; else hi = m - 1; }
            return lo;
        }

        public Vector3 Pos(float s)
        {
            if (Largo <= 0) return p[0];
            s = Mod(s); int i = Tramo(s), j = (i + 1) % p.Length;
            float l = (j == 0 ? Largo : acum[j]) - acum[i];
            return Vector3.Lerp(p[i], p[j], l > 1e-6f ? (s - acum[i]) / l : 0);
        }

        // Hacia dónde avanza (de largo uno), promediando un paso para que no salte en las uniones.
        public Vector3 Dir(float s)
        {
            if (Largo <= 0) return Vector3.forward;
            var d = Pos(s + 0.25f) - Pos(s - 0.25f);
            return d.sqrMagnitude > 1e-10f ? d.normalized : Vector3.forward;
        }

        // El metro de la vía que queda más cerca de un punto, mirando de arriba.
        public float Cerca(Vector3 q)
        {
            if (Largo <= 0) return 0;
            float mejor = float.MaxValue, s = 0;
            for (int i = 0; i < p.Length; i++)
            {
                Vector3 a = p[i], b = p[(i + 1) % p.Length];
                float abx = b.x - a.x, abz = b.z - a.z, l2 = abx * abx + abz * abz;
                float t = l2 > 1e-10f ? Mathf.Clamp01(((q.x - a.x) * abx + (q.z - a.z) * abz) / l2) : 0;
                float dx = a.x + abx * t - q.x, dz = a.z + abz * t - q.z, d = dx * dx + dz * dz;
                if (d < mejor) { mejor = d; s = acum[i] + t * Mathf.Sqrt(l2); }
            }
            return Mod(s);
        }

        public float Distancia(Vector3 q) { var c = Pos(Cerca(q)); return new Vector2(c.x - q.x, c.z - q.z).magnitude; }
    }

    // El carro: dónde está en la vía y a qué velocidad va.
    public sealed class Carro
    {
        public float s, v;
        public bool montado;

        // mando: +1 con W, -1 con S, 0 suelta. Devuelve los metros que avanzó (con signo), para girar las ruedas.
        public float Tick(float dt, float mando, float largo)
        {
            if (dt <= 0 || largo <= 0) return 0;
            if (!montado) v = Mathf.MoveTowards(v, 0, Vagoneta.Freno * dt);
            else if (Mathf.Abs(mando) > 0.01f) v = Mathf.Clamp(v + Mathf.Clamp(mando, -1, 1) * Vagoneta.Acel * dt, -Vagoneta.VelMax, Vagoneta.VelMax);
            else v = Mathf.MoveTowards(v, 0, Vagoneta.Roce * dt);
            float d = v * dt;
            s = ((s + d) % largo + largo) % largo;
            return d;
        }

        public bool Subir() { if (montado) return false; montado = true; return true; }
        public bool Bajar() { if (!montado) return false; montado = false; return true; }
    }
}
