// El Gordo sale a correrte (ROADMAP §9.6, «tipo Hello Neighbor»). La cadena entera: el fajo en la cara, se enoja, se tira de panza por
// arriba del mostrador, te corre, bufa, te busca donde te vio por última vez, te agarra o se cansa, y vuelve a su lugar.
// Corre más rápido que vos, pero le falta aire, dobla mal y salta las vallas con esfuerzo. Lo perdés poniendo un local en el
// medio o metiéndote entre las plantas, si no está cerca. Todo puro: posiciones en planta (x, z); lo dibuja Gordo.Corre.cs.
using System;
using UnityEngine;

namespace Cosecha
{
    public sealed class Corrida
    {
        public enum Fase { Nada, Golpe, Enojo, Salto, Corre, Bufa, Busca, Agarra, Vuelve, Entra }
        [Flags] public enum Evento { Nada = 0, SeEnoja = 1, SeTira = 2, Sale = 4, TeVe = 8, TePierde = 16, Bufa = 32, Arranca = 64, Agarra = 128, Saca = 256, Suelta = 512, SeCansa = 1024, Zafaste = 2048, Llega = 4096, Valla = 8192, Cae = 16384, Busca = 32768 }

        // Lo que ve del mundo este cuadro.
        public struct Mundo
        {
            public Vector2 yo; public float vel;    // dónde estás y a cuánto caminás (m/s)
            public bool escondido;                  // entre las plantas
            public bool intocable;                  // en el aire, saltando una valla
            public bool aSalvo;                     // en la cueva o en la casa
        }

        // ---------- cuánto dura cada cosa (s) ----------
        public const float GolpeDura = 0.8f, EnojoDura = 1.3f, SaltoDura = 1.15f, BufaDura = 2.6f, BuscaDura = 10f, AgarraDura = 2.2f, SacaEn = 0.95f, EntraDura = 1.35f;
        public static readonly float[] Aire = { 9f, 7.5f, 6f, 4.5f };   // cada tirón, más corto que el anterior; después del último se cansa
        // ---------- cómo se mueve ----------
        public const float MasRapido = 1.3f;        // sobre tu velocidad caminando
        public const float Acelera = 9f;            // m/s²: vos doblás en el lugar, él se pasa de largo
        public const float Pique = 0.7f;            // segundos hasta ir a fondo
        public const float Alcance = 1.15f;         // a esta distancia te agarra
        public const float AlVolver = 4.6f;         // m/s
        public const float VallaDura = 0.62f, VallaAlto = 1.35f, VallaLargo = 2.5f, VallaFrena = 0.45f;
        // ---------- qué ve ----------
        public const float Olfato = 2.2f, EntrePlantasVe = 3.2f, CercaVe = 5.5f, LejosVe = 60f, BuscandoVe = 24f, Memoria = 0.7f;
        public const float Radio = 0.45f;           // lo ancho que es, para no rozar las paredes

        public Fase fase { get; private set; }
        public float t { get; private set; }        // segundos en la fase
        public Vector2 p, v;                        // dónde está y a cuánto va
        public float yaw { get; private set; }      // hacia dónde mira el cuerpo (radianes, 0 = +z)
        public float alto { get; private set; }     // lo que levanta los pies del piso
        public float cabeceo { get; private set; }  // grados: 0 parado, 84 acostado de panza
        public float aire { get; private set; }
        public int tiron { get; private set; }
        public bool ve { get; private set; }
        public bool Activa => fase != Fase.Nada;
        public bool EnLaCalle => fase >= Fase.Salto;                        // no atiende
        public bool TeCorre => fase >= Fase.Golpe && fase <= Fase.Agarra;
        public bool Valla => vallaT >= 0;
        public float AireParte => fase == Fase.Bufa ? Mathf.Clamp01(t / BufaDura) : tiron < Aire.Length ? Mathf.Clamp01(aire / Aire[tiron]) : 0;
        public Vector2 Meta { get; private set; }
        public bool cansado { get; private set; }

        readonly Vector2 adentro, afuera; readonly Camino camino; readonly System.Random azar; readonly Func<int, bool> abierto;
        Vector2 ultimo, punto; float sinVer, rumboT, vallaT = -1, puntoT; Vector2 vallaDe, vallaA, rumbo; bool zafo;

        // adentro: donde atiende; afuera: del otro lado del mostrador. abierto(c): ¿la tranquera del corral c está abierta?
        public Corrida(Vector2 adentro, Vector2 afuera, Camino camino, Func<int, bool> abierto = null, int semilla = 7)
        {
            this.adentro = adentro; this.afuera = afuera; this.camino = camino; this.abierto = abierto ?? (_ => true); azar = new System.Random(semilla);
            Reset();
        }

        public void Reset() { fase = Fase.Nada; t = 0; p = adentro; v = Vector2.zero; yaw = Mirando(afuera - adentro); alto = cabeceo = 0; ve = zafo = cansado = false; vallaT = -1; }

        // Le dio en la cara.
        public void Empezar(Vector2 yo) { Reset(); fase = Fase.Golpe; ultimo = yo; tiron = 0; aire = Aire[0]; ve = true; }

        static float Mirando(Vector2 d) => Mathf.Atan2(d.x, d.y);
        static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
        void Pasar(Fase f) { fase = f; t = 0; }

        public Evento Tick(float dt, in Mundo m)
        {
            if (fase == Fase.Nada) return Evento.Nada;
            var e = Evento.Nada; t += dt;
            // te metiste en la cueva: se queda afuera y se vuelve
            if (m.aSalvo && (fase == Fase.Corre || fase == Fase.Bufa || fase == Fase.Busca) && vallaT < 0) { e |= Zafar(); Pasar(Fase.Vuelve); }
            switch (fase)
            {
                case Fase.Golpe: ultimo = m.yo; if (t >= GolpeDura) { Pasar(Fase.Enojo); e |= Evento.SeEnoja; } break;
                case Fase.Enojo: Ver(dt, m, LejosVe, false); if (t >= EnojoDura) { Pasar(Fase.Salto); e |= Evento.SeTira; } break;   // desde el mostrador ve para dónde salís
                case Fase.Salto:
                    Ver(dt, m, LejosVe, false);
                    Panzazo(t / SaltoDura, adentro, afuera, out p, out float a, out float c); alto = a; cabeceo = c;
                    if (t >= SaltoDura) { alto = cabeceo = 0; p = afuera; v = (afuera - adentro).normalized * 2f; Pasar(Fase.Corre); e |= Evento.Sale; }
                    break;
                case Fase.Corre: e |= Corre(dt, m); break;
                case Fase.Bufa:
                    v = Vector2.MoveTowards(v, Vector2.zero, Acelera * dt); Caminar(dt); Mirar(m.yo - p, dt, 3f); Ver(dt, m, LejosVe, false);
                    if (t < BufaDura) break;
                    if (cansado) { Pasar(Fase.Vuelve); break; }
                    aire = Aire[tiron]; Pasar(Fase.Corre); e |= Evento.Arranca;
                    break;
                case Fase.Busca: e |= Buscar(dt, m); break;
                case Fase.Agarra:
                    // te tiene de frente, a un brazo de distancia
                    Vector2 d = p - m.yo; if (d.sqrMagnitude < 1e-4f) d = -Hacia(yaw);
                    p = Vector2.Lerp(p, m.yo + d.normalized * 0.82f, 1 - Mathf.Exp(-10 * dt)); v = Vector2.zero; Mirar(m.yo - p, dt, 14f);
                    if (t - dt < SacaEn && t >= SacaEn) e |= Evento.Saca;
                    if (t >= AgarraDura) { Pasar(Fase.Vuelve); e |= Evento.Suelta; }
                    break;
                case Fase.Vuelve:
                    // si quedó lejos de todo y nadie lo ve, aparece cerca: nadie va a mirar cómo cruza doscientos metros
                    if (t > 3f && Vector2.Distance(p, afuera) > 32f && Vector2.Distance(p, m.yo) > 40f && vallaT < 0) p = camino.Sacar(afuera + new Vector2(2f, 24f));
                    e |= Ir(dt, afuera, t < 0.8f ? 0 : cansado ? AlVolver * 0.6f : AlVolver);
                    if (Vector2.Distance(p, afuera) < 0.45f && vallaT < 0) { v = Vector2.zero; Pasar(Fase.Entra); e |= Evento.SeTira; }
                    break;
                case Fase.Entra:
                    float k = t / EntraDura, k1 = k / 0.82f;
                    Panzazo(k1, afuera, adentro, out p, out float a2, out float c2); alto = a2; cabeceo = c2;
                    float ida = Mirando(adentro - afuera); yaw = ida + Mathf.PI * S((k - 0.8f) / 0.2f);       // adentro, se da vuelta
                    if (k >= 1) { Reset(); e |= Evento.Llega; }
                    break;
            }
            return e;
        }

        // El lugar libre más cercano a ese punto (para que ningún billete caiga adentro de un local).
        public Vector2 Alcanzable(Vector2 q) => camino.Sacar(q);

        Evento Zafar() { if (zafo) return Evento.Nada; zafo = true; return Evento.Zafaste; }

        static Vector2 Hacia(float yaw) => new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));

        // ¿Te ve? Sin un local en el medio; entre las plantas, solo de cerca; buscando, además, solo para adelante.
        public bool Ve(in Mundo m, float lejos, bool adelante)
        {
            if (m.aSalvo) return false;
            Vector2 d = m.yo - p; float l = d.magnitude;
            if (l < Olfato) return true;
            if (l > lejos || (m.escondido && l > EntrePlantasVe)) return false;
            if (adelante && l > CercaVe && Vector2.Dot(d / l, Hacia(yaw)) < 0.25f) return false;
            return camino.SeVen(p, m.yo);
        }

        void Ver(float dt, in Mundo m, float lejos, bool adelante)
        {
            if (Ve(m, lejos, adelante)) { ve = true; sinVer = 0; ultimo = m.yo; return; }
            sinVer += dt; if (sinVer < Memoria) ultimo = m.yo;      // un instante más sigue sabiendo dónde estás
            else ve = false;
        }

        Evento Corre(float dt, in Mundo m)
        {
            var e = Evento.Nada; bool antes = ve;
            Ver(dt, m, LejosVe, false);
            if (antes && !ve) e |= Evento.TePierde; else if (!antes && ve) e |= Evento.TeVe;
            aire -= dt;
            float r = m.vel * MasRapido * Mathf.Lerp(0.35f, 1f, S(t / Pique)) * (aire < 1f ? Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(aire)) : 1f);
            e |= Ir(dt, ultimo, r);
            if (vallaT >= 0) return e;
            if (!m.intocable && !m.aSalvo && Vector2.Distance(p, m.yo) < Alcance) { Pasar(Fase.Agarra); return e | Evento.Agarra; }
            if (!ve && (Vector2.Distance(p, ultimo) < 1f || sinVer > 6f)) { PonerseABuscar(); return e | Evento.Busca; }
            if (aire > 0) return e;
            if (++tiron >= Aire.Length) { cansado = true; e |= Evento.SeCansa | Zafar(); }
            Pasar(Fase.Bufa); return e | Evento.Bufa;
        }

        void PonerseABuscar() { Pasar(Fase.Busca); punto = ultimo; puntoT = 0; }

        // Mira para los costados donde te perdió y prueba dos o tres lugares cerca. Mientras tanto recupera el aire.
        Evento Buscar(float dt, in Mundo m)
        {
            Ver(dt, m, BuscandoVe, true);
            if (ve) { aire = Mathf.Max(aire, 3.5f); Pasar(Fase.Corre); return Evento.TeVe; }
            aire = Mathf.Min(aire + dt * 0.4f, Aire[Mathf.Min(tiron, Aire.Length - 1)]);
            if (t >= BuscaDura) { Pasar(Fase.Vuelve); return Zafar(); }
            puntoT += dt; var e = Evento.Nada;
            bool llego = Vector2.Distance(p, punto) < 0.7f;
            if (puntoT > 3.2f && llego || puntoT > 5f)
            {
                float a = (float)azar.NextDouble() * 2 * Mathf.PI, r = 4f + 5f * (float)azar.NextDouble();
                punto = camino.Sacar(ultimo + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); puntoT = 0;
            }
            if (!llego) e |= Ir(dt, punto, Mathf.Min(m.vel * 0.6f, 3.4f));
            else { v = Vector2.MoveTowards(v, Vector2.zero, Acelera * dt); Caminar(dt); }
            return e;
        }

        // ---------- moverse ----------
        void Mirar(Vector2 d, float dt, float k) { if (d.sqrMagnitude > 1e-4f) yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, Mirando(d) * Mathf.Rad2Deg, 1 - Mathf.Exp(-k * dt)) * Mathf.Deg2Rad; }

        Evento Ir(float dt, Vector2 meta, float rapidez)
        {
            Meta = meta;
            if (vallaT >= 0) return SaltarValla(dt);
            // el camino no hace falta pensarlo en cada cuadro
            if ((rumboT -= dt) <= 0 || Vector2.Distance(p, rumbo) < 0.3f) { rumbo = camino.Siguiente(p, meta); rumboT = 0.12f; }
            Vector2 d = rumbo - p; float l = d.magnitude;
            Vector2 quiere = l > 0.05f ? d / l * rapidez : Vector2.zero;
            v = Vector2.MoveTowards(v, quiere, Acelera * dt);
            Vector2 antes = p; Caminar(dt);
            if (v.sqrMagnitude > 0.04f) Mirar(v, dt, 9f);
            if (v.sqrMagnitude > 0.5f && Adelante(out Vector2 cae)) { vallaDe = p; vallaA = cae; vallaT = 0; return Evento.Valla; }
            return Evento.Nada;
        }

        void Caminar(float dt)
        {
            p = camino.Sacar(p + v * dt);
            Vector2 eje = GroundShape.Eje(p), o = p - eje; float lim = GroundShape.PlayLim - 0.2f;
            if (o.sqrMagnitude > lim * lim) p = eje + o.normalized * lim;
        }

        // ¿Un paso más adelante hay una valla? La tranquera abierta se pasa caminando.
        bool Adelante(out Vector2 cae)
        {
            Vector2 d = v.normalized, q = p + d * 0.75f; cae = p + d * VallaLargo;
            for (int c = 0; c < Corrales.Cuantos; c++)
            {
                var r = Corrales.Valla(c); bool ya = r.Contains(p);
                if (ya == r.Contains(q)) continue;
                var tr = Corrales.Tranquera(c);
                if (abierto(c) && Mathf.Abs(q.x - tr.x) < 0.9f && Mathf.Abs((p.y + q.y) / 2 - tr.y) < Corrales.Hueco / 2 - 0.2f) continue;
                // cruzada muy de costado, que igual caiga del otro lado
                for (int i = 0; i < 6 && r.Contains(cae) == ya; i++) cae += (ya ? (cae - r.center) : (r.center - cae)).normalized * 0.4f;
                return true;
            }
            return false;
        }

        Evento SaltarValla(float dt)
        {
            vallaT += dt; float k = vallaT / VallaDura;
            p = Vector2.Lerp(vallaDe, vallaA, Mathf.Clamp01(k)); alto = 4 * VallaAlto * Mathf.Clamp01(k) * (1 - Mathf.Clamp01(k)); cabeceo = 18f * Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);
            if (k < 1) return Evento.Nada;
            vallaT = -1; alto = cabeceo = 0; v = (vallaA - vallaDe) / VallaDura * VallaFrena; p = camino.Sacar(p); rumboT = 0;
            return Evento.Cae;
        }

        // El panzazo por arriba del mostrador: se zambulle, se desliza acostado y baja las piernas del otro lado. k de 0 a 1.
        // Entre el mostrador (1,08 m) y el toldo (2,2 m) parado no pasa.
        public const float PanzaAlto = 1.47f, PanzaCabeceo = 84f;
        public static void Panzazo(float k, Vector2 de, Vector2 a, out Vector2 p, out float alto, out float cabeceo)
        {
            k = Mathf.Clamp01(k);
            float av = 0.10f * S(k / 0.38f) + 0.68f * S((k - 0.26f) / 0.46f) + 0.22f * S((k - 0.68f) / 0.28f);
            float sube = S((k - 0.10f) / 0.26f), baja = S((k - 0.72f) / 0.26f);
            p = Vector2.Lerp(de, a, av); alto = PanzaAlto * sube * (1 - baja * baja); cabeceo = PanzaCabeceo * S((k - 0.08f) / 0.28f) * (1 - S((k - 0.70f) / 0.26f));
        }
    }
}
