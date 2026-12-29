// Tirarle la cuota en la cara al Gordo (ROADMAP §9.6). En la libreta, al lado de «Pagar»: te quedás con el fajo en la mano, apuntás
// y se lo tirás. La cuota queda paga igual, pegue donde pegue; si le da en la cara, sale a correrte (Corrida.cs).
// Acá está el fajo en la mano, el tiro, los billetes que se le caen y lo que te saca si te agarra. Funciones puras.
using System;
using UnityEngine;

namespace Cosecha
{
    // El fajo en tu mano: sale de abajo, espera el clic, la mano va para atrás, lo suelta y vuelve.
    public sealed class Fajo
    {
        public const float Saca = 0.32f, Suelta = 0.17f, Vuelve = 0.5f;
        public enum Fase { Sacando, EnMano, Tirando, Listo }
        public Fase fase { get; private set; }
        public float t { get; private set; }
        public bool EnLaMano => fase == Fase.Sacando || fase == Fase.EnMano || (fase == Fase.Tirando && t < Suelta);

        public bool Tirar() { if (fase != Fase.EnMano) return false; fase = Fase.Tirando; t = 0; return true; }
        // Devuelve true en el cuadro en que lo suelta.
        public bool Tick(float dt)
        {
            float antes = t; t += dt;
            if (fase == Fase.Sacando && t >= Saca) { fase = Fase.EnMano; t = 0; }
            if (fase != Fase.Tirando) return false;
            if (t >= Vuelve) fase = Fase.Listo;
            return antes < Suelta && t >= Suelta;
        }

        static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
        // La mano fuera de cuadro (1 = abajo del todo): al sacarlo, y al final, cuando cambia por la herramienta.
        public float Oculta => fase == Fase.Sacando ? 1 - S(t / Saca) : fase == Fase.Tirando ? S((t - Suelta - 0.1f) / (Vuelve - Suelta - 0.1f)) : fase == Fase.Listo ? 1 : 0;
        // -1 = el brazo cargado para atrás; 1 = estirado hacia adelante.
        public float Brazo => fase != Fase.Tirando ? 0 : t < Suelta * 0.6f ? -S(t / (Suelta * 0.6f)) : Mathf.Lerp(-1, 1, S((t - Suelta * 0.6f) / (Suelta * 0.55f)));
    }

    public enum Dio { Nada, Cara, Cuerpo }
    public struct Botin { public int cogollos; public float plata; public bool Nada => cogollos <= 0 && plata <= 0; }

    public static class Billetazo
    {
        // ---------- el tiro ----------
        public const float Vel = 13f, Gravedad = 9f, Dura = 1.6f;       // m/s, m/s² y segundos de vuelo como mucho
        public const float RCara = 0.36f, RCuerpo = 0.48f, AltoCuerpo = 1.55f;

        // La velocidad con la que sale para pasar por lo que tapa la cruz a la distancia del Gordo, contando lo que cae.
        public static Vector3 Sale(Vector3 mano, Vector3 ojo, Vector3 mira, float distancia)
        {
            Vector3 d = ojo + mira.normalized * Mathf.Max(1.5f, distancia) - mano; float t = d.magnitude / Vel;
            return d / t + Vector3.up * (0.5f * Gravedad * t);
        }

        // ¿Qué tocó en el tramo antes→ahora? Primero la cara: es a lo que se apunta.
        public static Dio Pega(Vector3 antes, Vector3 ahora, Vector3 cara, Vector3 pies)
        {
            Vector3 s = ahora - antes; float l2 = s.sqrMagnitude;
            Vector3 Cerca(Vector3 p) => antes + s * (l2 < 1e-8f ? 1 : Mathf.Clamp01(Vector3.Dot(p - antes, s) / l2));
            if ((Cerca(cara) - cara).sqrMagnitude < RCara * RCara) return Dio.Cara;
            var eje = pies + Vector3.up * 1f; var q = Cerca(eje);
            return new Vector2(q.x - pies.x, q.z - pies.z).sqrMagnitude < RCuerpo * RCuerpo && q.y > pies.y && q.y < pies.y + AltoCuerpo ? Dio.Cuerpo : Dio.Nada;
        }

        // ---------- los billetes que quedan sueltos ----------
        public const int Sueltos = 8;                       // los que podés juntar
        public const float Parte = 0.12f;                   // entre todos, de la cuota
        public const float Junta = 1.35f;                   // a cuántos metros los levantás
        public static float CadaUno(float cuota) => cuota <= 0 ? 0 : Mathf.Max(1, Mathf.Round(cuota * Parte / Sueltos));

        // Dónde cae el billete i, en la planta del club (x a su derecha, z adelante): en abanico, del otro lado del mostrador, cada vez
        // más lejos. Los de más lejos quedan de pasada para el que ya salió corriendo.
        public static Vector2 Cae(int i, float azar)
        {
            float a = (i * 0.618034f % 1f - 0.5f) * 150f * Mathf.Deg2Rad, r = 1.2f + 0.75f * i + azar * 0.6f;
            return new Vector2(Mathf.Sin(a) * r, 2.7f + Mathf.Cos(a) * r);
        }

        // ---------- lo que te saca ----------
        public const float ParteDeTuPlata = 0.12f, TopeDeLaCuota = 0.5f;
        // Los pistaccios que llevás encima; si no llevás, un poco de plata: hasta la mitad de la cuota que le tiraste.
        public static Botin Saca(GameState s, float cuota)
        {
            var b = new Botin();
            if (s == null) return b;
            if (s.bag > 0) b.cogollos = s.bag;
            else b.plata = Mathf.Floor(Mathf.Min(s.money * ParteDeTuPlata, cuota * TopeDeLaCuota));
            return b;
        }

        // ---------- textos (provisorios, los revisa el usuario) ----------
        public const string Boton = "Tirársela en la cara";
        public const string Corre = "¡Corré! Si te agarra, te saca lo que llevás encima.";
        public const string Erraste = "Le erraste a la cara. La cuota quedó paga igual.";
        public const string Atiende = "El Gordo salió a buscarte: no atiende nadie";
        public const string Vuelve = "El Gordo está volviendo";
        public const string PuertaCerrada = "Es la casa del Gordo. Ahora no es el momento.";
        public static string TeSaco(Botin b) => b.cogollos > 0 ? $"El Gordo te sacó {(b.cogollos == 1 ? "el cogollo que llevabas" : $"los {Economy.Num(b.cogollos, 0)} cogollos que llevabas")}."
                                              : b.plata > 0 ? $"El Gordo te sacó {Economy.Money(b.plata)}." : "Te agarró, pero no tenías nada que sacarte.";
        public static string Zafaste(float juntado) => juntado > 0 ? $"Zafaste. Y juntaste {Economy.Money(juntado)} de lo que le tiraste." : "Zafaste. Al Gordo se le va a pasar.";
    }
}
