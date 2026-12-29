// La llegada en bote (ROADMAP §9.6, punto 3): una partida nueva arranca en el mar, con la isla adelante. El bote sigue un
// recorrido hasta el muelle: W lo acelera, S lo frena, A y D lo corren unos metros, y atraca solo. Funciones puras: las usan
// el juego (Game.Bote.cs), el armado de la escena y los tests. Cómo se ve está en BoteVista.cs.
using UnityEngine;

namespace Cosecha
{
    public enum FaseBote { Espera, Navega, Atraca, Salta, Llego }

    public static class Bote
    {
        public const float Flota = 0.24f;                       // de la quilla a la línea de flotación (isla.py)
        public const float Largo = 4.1f, Manga = 1.6f;
        public const float Paseo = 5.2f, AFondo = 9f, Despacio = 2.4f;   // m/s: sin tocar nada, con W y con S
        public const float Acelera = 2.6f, Frena = 1.7f;        // m/s²
        public const float CostadoMax = 7f, CostadoVel = 2.6f;  // cuánto se puede correr del recorrido y a qué velocidad
        public const float Derecho = 30f;                       // en los últimos metros vuelve solo al recorrido
        public const float AtracaDura = 0.7f, SaltaDura = 0.75f, SaltaAlto = 0.55f;

        // Donde queda amarrado: del lado norte del muelle, con la proa hacia la isla. Y dónde caés vos.
        public static readonly Vector2 Amarra = new Vector2(-56.4f, Isla.MuelleDesde.y + Isla.MuelleMedio + 1.17f);
        public const float AmarraRumbo = Mathf.PI / 2;
        public static readonly Vector2 Baja = new Vector2(-55.4f, Isla.MuelleDesde.y + 0.15f);

        static readonly Vector2[] Puntos = { new Vector2(-176f, -84f), new Vector2(-150f, -66f), new Vector2(-118f, -42f), new Vector2(-90f, -17f), new Vector2(-71f, -4.6f), Amarra, Amarra + new Vector2(12f, 0) };

        // El recorrido, muestreado parejo: una curva suave que pasa por todos los puntos menos el primero y el último.
        const float Paso = 0.5f;
        static readonly Vector2[] Tabla = Armar();
        static Vector2[] Armar()
        {
            var fino = new System.Collections.Generic.List<Vector2>();
            for (int i = 1; i + 2 < Puntos.Length; i++)
                for (int k = 0; k < 60; k++) fino.Add(Curva(Puntos[i - 1], Puntos[i], Puntos[i + 1], Puntos[i + 2], k / 60f));
            fino.Add(Amarra);
            var t = new System.Collections.Generic.List<Vector2> { fino[0] }; float falta = Paso;
            for (int i = 1; i < fino.Count; i++)
            {
                Vector2 a = fino[i - 1]; float d = Vector2.Distance(a, fino[i]);
                while (d >= falta) { a = Vector2.MoveTowards(a, fino[i], falta); d -= falta; falta = Paso; t.Add(a); }
                falta -= d;
            }
            if (Vector2.Distance(t[t.Count - 1], Amarra) > 0.05f) t.Add(Amarra);
            return t.ToArray();
        }
        static Vector2 Curva(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t) =>
            0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);

        public static float Recorrido => (Tabla.Length - 2) * Paso + Vector2.Distance(Tabla[Tabla.Length - 2], Tabla[Tabla.Length - 1]);
        // El punto a s metros de la salida y hacia dónde va ahí.
        public static Vector2 En(float s, out Vector2 hacia)
        {
            s = Mathf.Clamp(s, 0, Recorrido); float k = s / Paso; int i = Mathf.Min((int)k, Tabla.Length - 2);
            float largo = Mathf.Max(Vector2.Distance(Tabla[i], Tabla[i + 1]), 1e-4f);
            Vector2 A(int j) { j = Mathf.Clamp(j, 0, Tabla.Length - 2); return (Tabla[j + 1] - Tabla[j]).normalized; }
            float f = Mathf.Clamp01((s - i * Paso) / largo);
            hacia = Vector2.Lerp(A(i), A(i + 1), f).normalized;
            return Vector2.Lerp(Tabla[i], Tabla[i + 1], f);
        }
        // Cuánto se puede correr a esa altura del viaje.
        public static float Ancho(float s) => CostadoMax * Paisaje.Escalon(Derecho * 0.35f, Derecho * 1.7f, Recorrido - s);
        // La velocidad con la que todavía llega a frenar.
        public static float Tope(float s) => Mathf.Sqrt(2 * Frena * 0.8f * Mathf.Max(0, Recorrido - s)) + 0.25f;

        // El salto del asiento al muelle: k de 0 a 1.
        public static Vector3 Salto(Vector3 de, Vector3 a, float k)
        {
            k = Mathf.Clamp01(k); float s = k * k * (3 - 2 * k);
            return Vector3.Lerp(de, a, s) + Vector3.up * (4 * k * (1 - k) * SaltaAlto);
        }
    }

    // Un viaje en curso.
    public sealed class Viaje
    {
        public FaseBote fase = FaseBote.Espera;
        public float s, v, costado, vCostado, timon, t;         // metros, m/s, metros a la derecha del recorrido, timón -1..1, segundos en la fase
        public Vector2 pos; public float rumbo;                 // radianes, 0 = norte

        public Viaje() => Ubicar(-1);

        public void Largar() { if (fase == FaseBote.Espera) Pasar(FaseBote.Navega); }
        void Pasar(FaseBote f) { fase = f; t = 0; }

        void Ubicar(float dt)
        {
            var p = Bote.En(s, out var h); var der = new Vector2(h.y, -h.x);
            pos = p + der * costado;
            Vector2 d = h * Mathf.Max(v, 1.5f) + der * vCostado;
            float r = Mathf.Atan2(d.x, d.y);
            rumbo = dt < 0 ? r : rumbo + Mathf.DeltaAngle(rumbo * Mathf.Rad2Deg, r * Mathf.Rad2Deg) * Mathf.Deg2Rad * (1 - Mathf.Exp(-3.5f * dt));   // la proa tarda en acompañar
        }

        // gas: 1 = W, -1 = S. giro: 1 = D, -1 = A. Devuelve true el cuadro en el que toca el muelle.
        public bool Tick(float gas, float giro, float dt)
        {
            t += dt; timon = Mathf.MoveTowards(timon, fase == FaseBote.Navega ? Mathf.Clamp(giro, -1, 1) : 0, dt * 3.5f);
            if (fase == FaseBote.Atraca && t >= Bote.AtracaDura) Pasar(FaseBote.Salta);
            else if (fase == FaseBote.Salta && t >= Bote.SaltaDura) Pasar(FaseBote.Llego);
            if (fase != FaseBote.Navega) return false;
            float quiere = gas > 0.1f ? Bote.AFondo : gas < -0.1f ? Bote.Despacio : Bote.Paseo;
            v = Mathf.MoveTowards(v, quiere, (quiere > v ? Bote.Acelera : Bote.Frena) * dt);
            v = Mathf.Min(v, Bote.Tope(s));
            s += v * dt;
            // de costado: hasta donde da el recorrido, y al final vuelve solo
            float ancho = Bote.Ancho(s), quiereC = timon * Bote.CostadoVel * Mathf.Clamp01(v / Bote.Paseo);
            if (quiereC * costado > 0) quiereC *= Mathf.Clamp01((ancho - Mathf.Abs(costado)) / 1.6f);   // llegando al tope afloja: no pega contra una pared
            float antes = costado;
            vCostado = Mathf.Lerp(vCostado, quiereC, 1 - Mathf.Exp(-3f * dt));
            costado = Mathf.Clamp(costado + vCostado * dt, -ancho, ancho);
            if (dt > 0) vCostado = (costado - antes) / dt;
            bool llega = s >= Bote.Recorrido - 0.04f;
            if (llega) { s = Bote.Recorrido; v = 0; costado = vCostado = 0; Pasar(FaseBote.Atraca); }
            Ubicar(dt);
            return llega;
        }

        // Saltear: el bote, amarrado, y vos por saltar.
        public void Ya() { s = Bote.Recorrido; v = costado = vCostado = timon = 0; Ubicar(-1); Pasar(FaseBote.Salta); t = Bote.SaltaDura; }
    }
}
