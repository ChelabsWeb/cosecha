// Las cotorras y la gomera (PROGRESION.md, tanda 3). Funciones puras: las usan el juego, el HUD y los tests.
// Desde que abrís Mandarina (el corral 3), cada minuto y medio, más o menos, baja una bandada de cotorras a un corral
// con plantas maduras y se las come. Si pasás cerca, la que está ahí se corre a otra planta, pero sigue comiendo.
// Con la gomera (tecla 3) les tirás piedras: una que pega cerca espanta a toda la bandada, que tarda más en volver,
// y la que recibe la pedrada suelta una pluma, que se vende.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public enum FaseBandada { Lejos, Llegan, Comen, SeVan }
    public enum EventoBandada { Nada, Llegan, SeVan }

    public static class Cotorras
    {
        public const int DesdeCorral = 2;          // bajan cuando abrís Mandarina
        public const int Bandada = 12;             // 25/12 (línea chacra): eran 5 para corrales de 16 plantas; con 64, una bandada de 5 no se notaba. PROVISORIO
        public const float PrimeraEspera = 25f;    // la primera llega al rato de abrir Mandarina
        public const float EsperaMin = 70f, EsperaMax = 110f;
        public const float Castigo = 35f;          // después de una pedrada tardan más en volver
        public const float Reintento = 10f;        // no había corral con comida: prueban de nuevo
        public const float Vuelo = 2.6f;           // lo que tardan en llegar o en irse
        public const float Estadia = 30f;          // si nadie las espanta, se van llenas después de esto
        public const float Picoteo = 6.5f;         // lo que tarda una en pelar una planta
        public const int MinMaduras = 3;           // un corral con menos plantas maduras no les interesa
        public const float SustoPie = 3f;          // pasás a menos de esto y la cotorra se corre de planta
        public const float SustoPiedra = 1.8f;     // una piedra que cae a menos de esto de una espanta a todas
        public const float Golpe = 0.3f;           // radio de la cotorra para la pedrada
        public const float PrecioPluma = 12f;      // en cogollos de la mejor raza, con el Tostadero encima
        public const float PlumaDura = 45f;        // si no la levantás, se la lleva el viento
        public const float AlcancePluma = 1.6f;    // pasás por al lado y la levantás

        public const string Gomera = "gomera";
        public const float CostoGomera = 4500;

        public static bool Activas(GameState s) => s != null && s.Plantas(DesdeCorral) > 0;
        public static bool TieneGomera(GameState s) => s != null && s.Has(Gomera);
        public static float Espera(float r01) => Mathf.Lerp(EsperaMin, EsperaMax, Mathf.Clamp01(r01));

        // A qué corral bajan: al azar entre los que tienen al menos MinMaduras plantas maduras, con más chance el que
        // tiene más. -1 si ninguno les interesa.
        public static int ElegirCorral(IReadOnlyList<int> maduras, float r01)
        {
            int total = 0;
            for (int c = 0; c < maduras.Count; c++) if (maduras[c] >= MinMaduras) total += maduras[c];
            if (total == 0) return -1;
            float x = Mathf.Clamp01(r01) * total;
            int ultimo = -1;
            for (int c = 0; c < maduras.Count; c++)
            {
                if (maduras[c] < MinMaduras) continue;
                ultimo = c;
                if (x < maduras[c]) return c;
                x -= maduras[c];
            }
            return ultimo;
        }

        // A qué planta se pasa una cotorra: la libre más lejos del jugador. -1 si no queda ninguna.
        public static int ElegirPlanta(IReadOnlyList<Vector2> plantas, IReadOnlyList<bool> libres, Vector2 jugador)
        {
            int mejor = -1; float lejos = -1;
            for (int i = 0; i < plantas.Count; i++)
            {
                if (!libres[i]) continue;
                float d = (plantas[i] - jugador).sqrMagnitude;
                if (d > lejos) { lejos = d; mejor = i; }
            }
            return mejor;
        }

        public static bool Asusta(Vector2 cotorra, Vector2 jugador) => (cotorra - jugador).sqrMagnitude < SustoPie * SustoPie;

        // Lo que paga una pluma: como 12 cogollos de la mejor raza que tengas, con el Tostadero (la venta por mayor no cuenta).
        public static float Precio(GameState s) => PrecioPluma * Economy.Valor[Hallazgos.MejorRaza(s)] * Economy.TostMult(s.Lv("tost"));
    }

    // La gomera: cuánto estirás, con qué fuerza sale la piedra y si le pega a algo.
    public static class Gomera
    {
        public const float Estirar = 0.55f;          // segundos hasta estirarla del todo
        public const float TensionMin = 0.15f;       // un toquecito no tira
        public const float VelMin = 14f, VelMax = 34f;
        public const float Gravedad = 9.8f;
        public const float Recarga = 0.35f;          // entre una piedra y la siguiente
        public const float VidaPiedra = 3f;

        public static float Tension(float apretado) => Mathf.Clamp01(apretado / Estirar);
        public static bool Sale(float tension) => tension >= TensionMin;
        // Estirada a medias sale floja; la curva premia aguantar hasta el final.
        public static float Velocidad(float tension) => Mathf.Lerp(VelMin, VelMax, Mathf.Clamp01(tension) * Mathf.Clamp01(tension));

        // Un paso de la piedra en el aire (devuelve dónde estaba, para probar el golpe en el tramo).
        public static Vector3 Paso(ref Vector3 pos, ref Vector3 vel, float dt)
        {
            var antes = pos;
            vel.y -= Gravedad * dt;
            pos += vel * dt;
            return antes;
        }

        // ¿El tramo a→b pasa a menos de r del punto c? (la piedra va rápido: se prueba el tramo, no el punto)
        public static bool Pega(Vector3 a, Vector3 b, Vector3 c, float r)
        {
            Vector3 ab = b - a; float l2 = ab.sqrMagnitude;
            float t = l2 > 1e-8f ? Mathf.Clamp01(Vector3.Dot(c - a, ab) / l2) : 0;
            return (a + ab * t - c).sqrMagnitude <= r * r;
        }

        // La bolsa (0 suelta, 1 estirada del todo): mientras se estira sigue a la mano; al soltar sale para adelante,
        // se pasa y vuelve (un resorte). La mueven igual la gomera de mano y la automática.
        public static void Resorte(ref float tiron, ref float vel, float want, float dt)
        {
            if (want > tiron) { tiron = Mathf.Lerp(tiron, want, 1 - Mathf.Exp(-22 * dt)); vel = 0; }
            else { vel += ((want - tiron) * 700f - vel * 16f) * dt; tiron += vel * dt; }
        }

        // Estirada, la goma es más finita: por cuánto se multiplica su ancho.
        public static float Afina(float tiron) => Mathf.Lerp(1f, 0.6f, Mathf.Clamp01(tiron));
    }

    // La gomera automática (24/12, pedido): una gomera grande arriba de un poste, entre los corrales. Cuando las cotorras
    // se posan, apunta sola y tira. La piedra que pasa cerca de una espanta a la bandada aunque caiga lejos (Roza); cuando
    // además le pega a una, cae la pluma, que hay que ir a levantar. Precio provisorio.
    public static class AutoGomera
    {
        public const string Item = "autogomera";
        public const float Costo = 15000;
        public const float Demora = 3.5f;          // desde que se posan hasta que empieza a estirar
        public const float Estira = 0.9f;          // lo que tarda en estirar
        public const float Cadencia = 1.2f;        // entre un tiro y el siguiente, si siguen ahí
        public const float Vel = 24f;              // la piedra
        public const float Error = 0.7f;           // a cuánto del blanco puede apuntar: a veces le pega y a veces cae al lado

        public static bool Tiene(GameState s) => s != null && s.Has(Item);

        // Dónde va parada para cuidar el corral c: al borde del camino, pasando su valla. Con una parcela cada 36 m no llega a
        // todas desde un solo lugar: atiende la que atacan (AutoGomeraVista.Mudar).
        public static Vector2 Lugar(int c) =>
            new Vector2(-Corrales.HaciaCamino(c) * (Corrales.MedioCamino - 0.35f), Corrales.Valla(c).yMax + 2.4f);

        // La velocidad con la que hay que soltar una piedra desde «desde» para que caiga en «a» (el tiro tendido).
        // false si no llega.
        public static bool Apuntar(Vector3 desde, Vector3 a, float vel, out Vector3 v)
        {
            Vector3 d = a - desde; float y = d.y; d.y = 0;
            float x = d.magnitude, g = Gomera.Gravedad, v2 = vel * vel;
            v = Vector3.zero;
            if (x < 1e-4f) { v = Vector3.up * (y >= 0 ? vel : -vel); return true; }
            float disc = v2 * v2 - g * (g * x * x + 2 * y * v2);
            if (disc < 0) return false;
            float tan = (v2 - Mathf.Sqrt(disc)) / (g * x);
            float ang = Mathf.Atan(tan);
            v = d / x * (vel * Mathf.Cos(ang)) + Vector3.up * (vel * Mathf.Sin(ang));
            return true;
        }

        // El tiro de la torreta es tendido: la piedra que erra por poco sigue de largo y cae cuatro o cinco metros más
        // allá, así que mirar dónde cae no alcanza. Roza si el tramo antes→ahora pasa a menos de un susto de la cotorra;
        // cuándo espanta lo decide Roce.
        public static bool Roza(Vector3 antes, Vector3 ahora, Vector3 cotorra) => Gomera.Pega(antes, ahora, cotorra, Cotorras.SustoPiedra);

        // El susto del roce se guarda hasta que la piedra pasa de largo: empieza a rozar casi dos metros antes de
        // llegar, y si espantara ahí la bandada ya estaría huyendo cuando llega (a las que huyen no se les pega y no
        // caería nunca una pluma). Si en el camino le pega a una, la piedra termina ahí y el susto es el de la pedrada.
        public struct Roce
        {
            public bool Rozo { get; private set; }
            bool asusto;

            // roza: en este paso pasa a menos de un susto de alguna. fin: en este paso la piedra termina sin pegarle
            // a ninguna (cayó, chocó o se le acabó el vuelo). Devuelve true una sola vez: cuando toca espantar.
            public bool Paso(bool roza, bool fin)
            {
                if (asusto) return false;
                Rozo |= roza;
                if (!Rozo || (roza && !fin)) return false;
                asusto = true;
                return true;
            }
        }

        // Dónde apunta: el blanco corrido hasta Error metros en el plano (r01a el ángulo, r01d la distancia).
        public static Vector3 ConError(Vector3 blanco, float r01a, float r01d)
        {
            float a = r01a * Mathf.PI * 2, d = Error * Mathf.Sqrt(Mathf.Clamp01(r01d));
            return blanco + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
        }
    }

    // El reloj de la gomera automática: espera, estira y suelta.
    public sealed class AutoGomeraReloj
    {
        public float Espera { get; private set; } = AutoGomera.Demora;
        public float Carga { get; private set; }       // 0..1: cuánto lleva estirado
        public int Tiros { get; private set; }

        // hayBlanco: hay cotorras posadas. Devuelve true en el paso en que suelta la piedra.
        public bool Tick(float dt, bool hayBlanco)
        {
            if (!hayBlanco) { Espera = AutoGomera.Demora; Carga = Mathf.Max(0, Carga - dt * 4); return false; }
            if (Espera > 0) { Espera -= dt; return false; }
            Carga += dt / AutoGomera.Estira;
            if (Carga < 1) return false;
            Carga = 0; Espera = AutoGomera.Cadencia; Tiros++;
            return true;
        }
    }

    // Lo que llevás en la mano además de la herramienta de cosechar: 1 la herramienta, 2 la manguera, 3 la gomera;
    // la rueda pasa por las que tenés, en ese orden.
    public enum Extra { Nada, Manguera, Gomera }

    public static class Extras
    {
        public static bool Tiene(GameState s, Extra e) =>
            e == Extra.Nada || (e == Extra.Manguera && Riego.Tiene(s)) || (e == Extra.Gomera && Cotorras.TieneGomera(s));

        public static bool Alguna(GameState s) => Tiene(s, Extra.Manguera) || Tiene(s, Extra.Gomera);

        public static Extra Siguiente(GameState s, Extra actual, bool atras = false)
        {
            var e = actual;
            for (int i = 0; i < 3; i++)
            {
                e = (Extra)(((int)e + (atras ? 2 : 1)) % 3);
                if (Tiene(s, e)) return e;
            }
            return actual;
        }

        public static ToolKind Kind(Extra e, ToolKind herramienta) =>
            e == Extra.Manguera ? ToolKind.Manguera : e == Extra.Gomera ? ToolKind.Gomera : herramienta;
    }

    // Reloj de la bandada: cuándo llega, a qué corral, cuánto se queda y cuándo vuelve.
    // Los números al azar entran por parámetro (0..1) para que los tests sean deterministas.
    public sealed class BandadaReloj
    {
        public FaseBandada Fase { get; private set; }
        public float T { get; private set; }           // segundos en la fase
        public float Espera { get; private set; }      // segundos hasta la próxima (cuando están lejos)
        public int Corral { get; private set; } = -1;
        public int Visitas { get; private set; }
        public int Espantadas { get; private set; }

        public bool EnElCorral => Fase == FaseBandada.Llegan || Fase == FaseBandada.Comen;
        public bool Comen => Fase == FaseBandada.Comen;

        public BandadaReloj() { Espera = Cotorras.PrimeraEspera; }

        // activas: Mandarina abierta y vos en el campo. Mientras no lo estén, la primera espera no corre.
        public EventoBandada Tick(float dt, bool activas, IReadOnlyList<int> maduras, float r01)
        {
            T += dt;
            switch (Fase)
            {
                case FaseBandada.Lejos:
                    if (!activas) { Espera = Mathf.Max(Espera, Cotorras.PrimeraEspera); return EventoBandada.Nada; }
                    Espera -= dt;
                    if (Espera > 0) return EventoBandada.Nada;
                    int c = Cotorras.ElegirCorral(maduras, r01);
                    if (c < 0) { Espera = Cotorras.Reintento; return EventoBandada.Nada; }
                    Corral = c; Fase = FaseBandada.Llegan; T = 0; Visitas++;
                    return EventoBandada.Llegan;
                case FaseBandada.Llegan:
                    if (T >= Cotorras.Vuelo) { Fase = FaseBandada.Comen; T = 0; }
                    return EventoBandada.Nada;
                case FaseBandada.Comen:
                    return T >= Cotorras.Estadia ? Irse(r01, false) : EventoBandada.Nada;
                default:
                    if (T >= Cotorras.Vuelo) { Fase = FaseBandada.Lejos; T = 0; Corral = -1; }
                    return EventoBandada.Nada;
            }
        }

        // Se van: llenas (se terminó la estadía o no quedó qué comer) o espantadas por una pedrada.
        public EventoBandada Irse(float r01, bool pedrada)
        {
            if (!EnElCorral) return EventoBandada.Nada;
            Fase = FaseBandada.SeVan; T = 0;
            Espera = Cotorras.Espera(r01) + (pedrada ? Cotorras.Castigo : 0);
            if (pedrada) Espantadas++;
            return EventoBandada.SeVan;
        }

        // Para las capturas: que bajen ya.
        public void Llamar() { if (Fase == FaseBandada.Lejos) Espera = 0; }
    }
}
