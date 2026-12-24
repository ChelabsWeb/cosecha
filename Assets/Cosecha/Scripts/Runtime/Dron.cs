// El dron (PROGRESION.md, tanda 4). Se compra en el mostrador ($9.000, pide un empleado) y sigue duplicando el ritmo de los
// empleados (Economy.EmpPeriod). Desde el 15/12 además se ve: da vueltas arriba de los corrales y, cuando queda un cogollo
// tirado en el pasto (un tiro que erraste, un ladrillo que Curri tiró afuera), baja, lo engancha con la garra, lo sube y lo
// suelta en la boca más cercana: una tolva o, si tenés el caño, la boca del corral.
// Funciones puras y el piloto (máquina de estados sin Unity adentro): los usan DronVista y los tests.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public enum FaseDron { Ronda, Va, Baja, Sube, Lleva, Suelta }
    public enum EventoDron { Nada, Engancha, Suelta, Pierde }

    public static class Dron
    {
        public const string Item = "dron";
        public const float Crucero = 4.6f;          // altura a la que viaja
        public const float Vel = 7.5f, Acel = 10f;  // m/s · m/s²
        public const float Sobre = 1.8f;            // para enganchar se para a esto arriba del cogollo
        public const float SobreBoca = 1.5f;        // y para soltar, a esto arriba de la boca
        public const float Garra = 0.22f;           // del cuerpo a la garra con el cable recogido
        public const float Carrete = 2.6f;          // m/s a los que baja y sube el cable
        public const float Quieto = 3f;             // segundos que tiene que estar quieto el cogollo para ir a buscarlo
        public const float Lejos = 4f;              // lo que está a menos de esto tuyo lo vas a levantar vos
        public const float Llegada = 0.18f;         // a cuánto de la meta cuenta como llegado
        public const float Soltando = 0.55f;        // lo que tarda en abrir la garra y largarlo
        public const float RadioRonda = 3.4f, GiroRonda = 0.32f;   // la vuelta arriba de los corrales (m, rad/s)
        public const float InclinaMax = 24f;        // grados que se inclina a toda velocidad

        public static bool Tiene(GameState s) => s != null && s.Has(Item);

        // El cogollo listo más cerca del dron (en planta), o -1.
        public static int Elegir(IReadOnlyList<Vector3> pos, IReadOnlyList<float> quieto, Vector3 desde)
        {
            int best = -1; float bd = float.MaxValue;
            for (int i = 0; i < pos.Count; i++)
            {
                if (quieto[i] < Quieto) continue;
                Vector3 d = pos[i] - desde; d.y = 0;
                float m = d.sqrMagnitude;
                if (m < bd) { bd = m; best = i; }
            }
            return best;
        }

        // Vuela hacia la meta: acelera hasta la velocidad de crucero y frena llegando, sin pasarse.
        public static void Volar(ref Vector3 pos, ref Vector3 vel, Vector3 meta, float dt)
        {
            Vector3 d = meta - pos; float m = d.magnitude;
            Vector3 quiere = m > 1e-4f ? d / m * Mathf.Min(Vel, Mathf.Sqrt(2f * Acel * 0.8f * m)) : Vector3.zero;
            vel = Vector3.MoveTowards(vel, quiere, Acel * dt);
            Vector3 paso = vel * dt;
            if (paso.sqrMagnitude > m * m && Vector3.Dot(paso, d) > 0) { pos = meta; vel *= 0.5f; }
            else pos += paso;
        }

        // Dónde quiere estar mientras no tiene nada que hacer: dando vueltas arriba del centro, con un leve sube y baja.
        public static Vector3 Ronda(Vector3 centro, float t) =>
            new Vector3(centro.x + Mathf.Cos(t * GiroRonda) * RadioRonda, Crucero + 0.25f * Mathf.Sin(t * 1.3f), centro.z + Mathf.Sin(t * GiroRonda) * RadioRonda);

        // Inclinación por la velocidad: el frente baja cuando acelera para adelante, de costado se ladea.
        public static Vector2 Inclina(Vector3 vel, float yaw)
        {
            float s = Mathf.Sin(yaw), c = Mathf.Cos(yaw);
            float adelante = vel.x * s + vel.z * c, costado = vel.x * c - vel.z * s;
            float k = InclinaMax / Vel;
            return new Vector2(Mathf.Clamp(adelante * k, -InclinaMax, InclinaMax), Mathf.Clamp(-costado * k, -InclinaMax, InclinaMax));
        }
    }

    // El piloto: qué hace el dron en cada momento. Afuera se elige el cogollo y se decide a qué boca va;
    // acá se vuela, se baja el cable, se engancha, se lleva y se suelta.
    public sealed class DronPiloto
    {
        public FaseDron Fase { get; private set; } = FaseDron.Ronda;
        public Vector3 Pos, Vel;
        public float Cable;             // cuánto cable está afuera (m), además de Dron.Garra
        public float T { get; private set; }   // segundos en la fase
        public Vector3 Blanco { get; private set; }
        public Vector3 Destino { get; private set; }
        public bool Cargado => Fase == FaseDron.Sube || Fase == FaseDron.Lleva || Fase == FaseDron.Suelta && T < Dron.Soltando * 0.5f;
        public bool Libre => Fase == FaseDron.Ronda;
        public Vector3 GarraPos => Pos + Vector3.down * (Dron.Garra + Cable);

        public DronPiloto(Vector3 pos) { Pos = pos; }

        void Pasar(FaseDron f) { Fase = f; T = 0; }

        // Ir a buscar un cogollo que está en 'blanco' para llevarlo a 'destino' (la boca de una tolva o del caño).
        public bool Ir(Vector3 blanco, Vector3 destino)
        {
            if (Fase != FaseDron.Ronda) return false;
            Blanco = blanco; Destino = destino; Pasar(FaseDron.Va);
            return true;
        }

        // vivo: el cogollo sigue ahí, quieto (si lo aspiraste o se lo tragó algo, el dron desiste).
        public EventoDron Tick(float dt, bool vivo, Vector3 ronda)
        {
            T += dt;
            switch (Fase)
            {
                case FaseDron.Ronda:
                    Cable = Mathf.MoveTowards(Cable, 0, Dron.Carrete * dt);
                    Dron.Volar(ref Pos, ref Vel, ronda, dt);
                    return EventoDron.Nada;
                case FaseDron.Va:
                {
                    if (!vivo) { Pasar(FaseDron.Ronda); return EventoDron.Pierde; }
                    Vector3 arriba = new Vector3(Blanco.x, Mathf.Max(Pos.y, Blanco.y + Dron.Sobre), Blanco.z);
                    Vector3 d = arriba - Pos; d.y = 0;
                    // viaja alto y baja recién cuando está encima
                    Vector3 meta = d.magnitude > 0.8f ? new Vector3(Blanco.x, Mathf.Max(Dron.Crucero, Blanco.y + Dron.Sobre), Blanco.z)
                                                      : new Vector3(Blanco.x, Blanco.y + Dron.Sobre, Blanco.z);
                    Dron.Volar(ref Pos, ref Vel, meta, dt);
                    if (d.magnitude <= 0.8f && (Pos - meta).magnitude < Dron.Llegada) Pasar(FaseDron.Baja);
                    return EventoDron.Nada;
                }
                case FaseDron.Baja:
                {
                    if (!vivo) { Pasar(FaseDron.Ronda); return EventoDron.Pierde; }
                    Dron.Volar(ref Pos, ref Vel, new Vector3(Blanco.x, Blanco.y + Dron.Sobre, Blanco.z), dt);
                    float falta = Pos.y - Dron.Garra - Blanco.y;
                    Cable = Mathf.MoveTowards(Cable, Mathf.Max(0, falta), Dron.Carrete * dt);
                    if (Cable >= falta - 0.02f) { Pasar(FaseDron.Sube); return EventoDron.Engancha; }
                    return EventoDron.Nada;
                }
                case FaseDron.Sube:
                    Cable = Mathf.MoveTowards(Cable, 0, Dron.Carrete * dt);
                    Dron.Volar(ref Pos, ref Vel, new Vector3(Pos.x, Dron.Crucero, Pos.z), dt);
                    if (Cable <= 0.01f && Pos.y > Dron.Crucero - 0.6f) Pasar(FaseDron.Lleva);
                    return EventoDron.Nada;
                case FaseDron.Lleva:
                {
                    Vector3 sobre = Destino + Vector3.up * Dron.SobreBoca;
                    Vector3 d = sobre - Pos; d.y = 0;
                    Vector3 meta = d.magnitude > 0.8f ? new Vector3(sobre.x, Mathf.Max(Dron.Crucero, sobre.y), sobre.z) : sobre;
                    Dron.Volar(ref Pos, ref Vel, meta, dt);
                    if (d.magnitude <= 0.8f && (Pos - sobre).magnitude < Dron.Llegada) Pasar(FaseDron.Suelta);
                    return EventoDron.Nada;
                }
                case FaseDron.Suelta:
                    Dron.Volar(ref Pos, ref Vel, Destino + Vector3.up * Dron.SobreBoca, dt);
                    if (T >= Dron.Soltando * 0.5f && T - dt < Dron.Soltando * 0.5f) return EventoDron.Suelta;
                    if (T >= Dron.Soltando) Pasar(FaseDron.Ronda);
                    return EventoDron.Nada;
            }
            return EventoDron.Nada;
        }

        // Para las capturas y el reinicio: vuelve a dar vueltas sin nada.
        public void Reset(Vector3 pos) { Pos = pos; Vel = Vector3.zero; Cable = 0; Pasar(FaseDron.Ronda); }
    }
}
