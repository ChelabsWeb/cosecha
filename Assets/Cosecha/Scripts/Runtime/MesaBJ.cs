// La mesa de blackjack en números (ROADMAP §8.11): dónde va cada carta y cada pila de fichas, en metros y en el espacio de
// la mesa (origen en el centro del borde recto, a la altura del paño; x a la derecha del jugador, z hacia el Gordo), y qué
// pedazo de Cartas.png / Fichas.png lleva cada cara. Las medidas del paño salen de casa.py (BJ_*, BR); las texturas, de
// cosecha-assets/texturas/casino.py. Pura: la usa BlackjackVista y la prueban los tests.
using UnityEngine;

namespace Cosecha
{
    public static class MesaBJ
    {
        // ---------- piezas ----------
        // un 25 % más grandes que las de verdad: sentado a la mesa se tienen que leer
        public const float CartaAncho = 0.1125f, CartaLargo = 0.156f, CartaGrosor = 0.0014f, CartaRadio = 0.01f;
        public const float FichaRadio = 0.025f, FichaAlto = 0.0055f;
        public const float PanoRadio = 0.98f;                     // donde empieza la baranda

        // ---------- lugares ----------
        public const float GordoZ = -0.305f;                       // la fila de cartas del Gordo
        public const float ManoZ = -0.64f;                        // tus cartas
        public const float ApuestaZ = -0.86f;                     // el círculo
        public const float EntreManos = 0.24f;                    // separación entre manos separadas
        public const float PasoGordo = 0.07f;                    // cartas del Gordo, una al lado de otra
        public static readonly Vector2 PasoMano = new Vector2(0.03f, 0.038f);   // tus cartas, escalonadas hacia el Gordo
        public const float AlLado = 0.058f;                       // el doble y el premio, a los costados de la apuesta

        // Centro de la mano i de n (separadas, de izquierda a derecha).
        public static Vector2 Mano(int i, int n) => new Vector2((i - (n - 1) * 0.5f) * EntreManos, ManoZ);
        // La carta k de una mano, desde la primera.
        public static Vector2 EnMano(int i, int n, int k) => Mano(i, n) + PasoMano * k - PasoMano * 0.5f;
        // La carta k de n del Gordo, centradas.
        public static Vector2 EnGordo(int k, int n) => new Vector2((k - (n - 1) * 0.5f) * PasoGordo, GordoZ);

        public static Vector2 Apuesta(int i, int n) => new Vector2(Mano(i, n).x, ApuestaZ);
        public static Vector2 Doble(int i, int n) => Apuesta(i, n) + new Vector2(AlLado, 0);
        public static Vector2 Premio(int i, int n) => Apuesta(i, n) + new Vector2(-AlLado, 0);

        // Tus fichas: una pila por valor sobre un arco a tu izquierda, cerca de la baranda (la de $5 más cerca del círculo).
        public const float BancaRadio = 0.9f, BancaDesde = -0.62f, BancaHasta = -1.1f;
        public static Vector2 Banca(int ficha)
        {
            int n = Fichas.Valores.Length;
            float a = Mathf.Lerp(BancaDesde, BancaHasta, n <= 1 ? 0 : ficha / (float)(n - 1));
            return new Vector2(BancaRadio * Mathf.Sin(a), -BancaRadio * Mathf.Cos(a));
        }
        public const int TopeBanca = 20;   // fichas por pila a la vista (lo demás no entra en la mesa)

        // La bandeja del Gordo: un compartimento por ficha a lo ancho, contra su borde.
        public const float RackAncho = 0.64f, RackZ = -0.13f;
        public static Vector2 Rack(int ficha)
        {
            int n = Fichas.Valores.Length;
            return new Vector2(-RackAncho / 2 + RackAncho * (ficha + 0.5f) / n, RackZ);
        }
        public const int RackPila = 12;

        public static readonly Vector2 Seguro = new Vector2(0.3f, -0.47f);

        // La vista de arriba (Tab): la cámara sobre tu lado del paño, casi a pique, mirando hacia el Gordo.
        public static readonly Vector2 ArribaOjo = new Vector2(0, -0.86f), ArribaMira = new Vector2(0, -0.58f);
        public const float ArribaAlto = 0.8f;

        // ---------- texturas ----------
        public const int CartasW = 4096, CartasH = 2048, CeldaW = 296, CeldaH = 408;
        public const int FichasH = 640, FichaCelda = 512;
        public static int FichasW => FichaCelda * Fichas.Valores.Length;   // una celda por ficha (casino.py)

        // Celda del atlas de cartas (columna = valor - 1, fila = palo; el dorso en la fila 4), en UV (v crece hacia arriba).
        public static Rect Celda(int col, int fila)
            => new Rect(col * CeldaW / (float)CartasW, 1f - (fila + 1) * CeldaH / (float)CartasH, CeldaW / (float)CartasW, CeldaH / (float)CartasH);
        public static Rect Cara(int valor, int palo) => Celda(valor - 1, palo);
        public static Rect Dorso => Celda(0, 4);

        // Un punto de la cara de una ficha (x, y en -1..1 sobre el disco) y del canto (u 0..1 alrededor, v 0..1 de abajo a arriba).
        public static Vector2 FichaCara(int ficha, float x, float y)
        {
            float cx = ficha * FichaCelda + FichaCelda * 0.5f, cy = FichaCelda * 0.5f, r = FichaCelda * 0.49f;
            return new Vector2((cx + x * r) / FichasW, 1f - (cy - y * r) / FichasH);
        }
        public static Vector2 FichaCanto(int ficha, float u, float v)
        {
            float px = ficha * FichaCelda + u * FichaCelda, py = FichasH - v * (FichasH - FichaCelda);
            return new Vector2(px / FichasW, 1f - py / FichasH);
        }

        // ---------- cómo se dicen los puntos ----------
        // «16», «7 o 17» con As blando, «Blackjack», «24 · te pasaste» (del Gordo: «24 · se pasó»).
        public static string Puntos(System.Collections.Generic.IList<Carta> mano, bool esBlackjack, bool gordo = false)
        {
            if (mano.Count == 0) return "";
            int p = Blackjack.Puntos(mano, out bool blanda);
            if (esBlackjack) return "Blackjack";
            if (p > 21) return gordo ? $"{p} · se pasó" : $"{p} · te pasaste";
            if (blanda && p < 21) return $"{p - 10} o {p}";
            return p.ToString();
        }
    }
}
