// Los pistaccios comen (ROADMAP §8.49): la boca donde se deposita la cosecha es la de un pistaccio. Tres tiempos:
//   abre:    cuando llegás cargado (o le viene algo volando) abre la boca y la deja abierta mientras le entra;
//   traga:   cada bocado lo sacude (el Resorte de Tiro.cs, lo lleva la vista);
//   mastica: cuando deja de entrar cierra, mastica con los ojos achinados y festeja lo que le diste vos.
// Funciones puras: cuándo abre, cuánto mastica y qué le agregan a la pose de Pistaccio.Pose. Las corre PistaccioVista.
using UnityEngine;

namespace Cosecha
{
    public struct Bocado
    {
        public float abre;          // 0 cerrada · 1 abierta del todo
        public bool comiendo;       // le está entrando
        public float desde;         // segundos desde el último bocado
        public float mastica, masticaDura;   // lo que le falta masticar, y lo que dura en total
        public int total, tuyos;    // cogollos de esta comida, y cuántos se los diste vos
    }

    public static class Comilon
    {
        public const float AbreDesde = 6f, CierraDesde = 7f;   // metros (el tiro asistido llega a 3,6)
        public const float Espera = 0.45f;          // segundos sin que entre nada para dar la comida por terminada
        public const float Viene = 3.5f;            // metros: algo volando hacia la boca, más cerca que esto, se la abre
        public const float BocaAbre = 34f;          // grados
        public const float AbreGolpe = 0.75f;       // si el bocado lo agarra cerrado, abre esto de una
        const float RitmoAbre = 9f, RitmoCierra = 13f;   // 1/s
        const float Mordidas = 3.4f;                // por segundo
        const float MasticaMin = 0.8f, MasticaMas = 1.2f;

        // ¿Abre esperando tu carga? Solo la boca a la que le tirarías ahora.
        public static bool Quiere(bool esLaTuya, int carga, float distancia, bool estaba) =>
            esLaTuya && carga > 0 && distancia < (estaba ? CierraDesde : AbreDesde);

        public static float MasticaDe(int n) => MasticaMin + MasticaMas * Mathf.Clamp01(Mathf.Log(Mathf.Max(1, n)) / Mathf.Log(Pistaccio.CargaGrande));

        public static void Come(ref Bocado b, int n, bool tuyo)
        {
            if (n <= 0) return;
            b.comiendo = true; b.desde = 0; b.mastica = 0; b.total += n; if (tuyo) b.tuyos += n;
            b.abre = Mathf.Max(b.abre, AbreGolpe);
        }

        // Cada cuadro. Devuelve cuántos cogollos tuyos festejar, en el cuadro en que termina de comer (si no, 0).
        public static int Tick(ref Bocado b, bool quiere, float dt)
        {
            if (dt <= 0) return 0;
            int listo = 0; b.desde += dt;
            if (b.comiendo)
            {
                if (b.desde >= Espera) { b.comiendo = false; b.mastica = b.masticaDura = MasticaDe(b.total); listo = b.tuyos; b.total = b.tuyos = 0; }
            }
            else b.mastica = Mathf.Max(0f, b.mastica - dt);
            float meta = b.mastica > 0 ? 0f : quiere || b.comiendo ? 1f : 0f;
            b.abre = Mathf.Lerp(b.abre, meta, 1f - Mathf.Exp(-(meta > b.abre ? RitmoAbre : RitmoCierra) * dt));
            if (meta == 0f && b.abre < 0.005f) b.abre = 0f;
            return listo;
        }

        static float Suave(float k) { k = Mathf.Clamp01(k); return k * k * (3 - 2 * k); }

        // Lo que comer le cambia a la pose. Dormido come igual, sin abrir los ojos.
        public static void Poner(ref PistaPose p, in Bocado b, bool dormido)
        {
            if (b.abre > 0f)
            {
                float k = b.abre, antes = Mathf.Max(0f, p.boca);
                p.boca = Mathf.Lerp(p.boca, BocaAbre, k);
                // igual que en Pistaccio.Pose: lo que abre se reparte entre la mandíbula y el cuerpo, para no perderle la cara
                p.inclina = Mathf.Min(Pistaccio.InclinaTope, p.inclina + Mathf.Max(0f, p.boca - antes) * Pistaccio.Compensa);
                p.mandibula = Mathf.Lerp(p.mandibula, Pistaccio.MandibulaTope, k);
                p.frutoX = Mathf.Lerp(p.frutoX, -3f, k); p.hojaX = Mathf.Lerp(p.hojaX, 16f, k);
                p.ojo *= 1f + 0.15f * k; p.sube *= 1f - k;
                if (!dormido) p.parpado = Mathf.Lerp(p.parpado, 0f, k);
            }
            if (b.mastica > 0f && b.masticaDura > 0f)
            {
                float t = b.masticaDura - b.mastica, k = Suave(t / 0.12f) * Suave(b.mastica / 0.18f);
                float muerde = 0.5f - 0.5f * Mathf.Cos(t * Mordidas * 2f * Mathf.PI);
                p.boca = Mathf.Lerp(p.boca, 1f + 10f * muerde, k); p.mandibula = Mathf.Lerp(p.mandibula, 1f + 2f * muerde, k);
                p.ladea += 3.5f * Mathf.Sin(t * Mordidas * Mathf.PI) * k;
                p.alto += (0.03f * muerde - 0.02f) * k; p.ancho += (0.03f - 0.03f * muerde) * k;
                if (!dormido) p.parpado = Mathf.Lerp(p.parpado, Pistaccio.ParpadoContento, k);
            }
        }
    }
}
