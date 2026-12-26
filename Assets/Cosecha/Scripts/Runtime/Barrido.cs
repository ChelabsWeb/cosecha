// Cosecha · cosechar de a muchas (línea chacra, 25/12/26, tanda 2). Funciones puras: las usa Game y tienen tests.
// Con los corrales de 64 plantas, los escalones de arriba cortan de a decenas. Para que eso no sean cientos de
// cogollos sueltos por corte, cuando el corte es grande cada planta larga menos objetos y cada uno lleva varios
// cogollos (en el tanque entran todos: no se pierde nada).
using UnityEngine;

namespace Cosecha
{
    public static class Barrido
    {
        public const int PorCorte = 96;        // cogollos sueltos nuevos por corte, como mucho
        public const int Tope = 300;           // con más que esto volando, cada planta larga uno solo
        public const int Aviso = 4;            // desde cuántas plantas de un corte aparece el «+N» flotando
        public const float EntreTragos = 0.03f;   // el sonido de tragar, como mucho uno cada tanto
        public const int HojasHasta = 8;          // un corte de más plantas que esto larga la mitad de hojas por planta
        public const int AnillosConTexto = 5;     // anillos de rebrote que muestran los segundos (los más cercanos); el resto, solo el anillo

        // Cuántos objetos larga una planta que da 'cogollos', en un corte de 'plantas', con 'sueltos' ya en el aire.
        public static int Bultos(int cogollos, int plantas, int sueltos)
        {
            if (cogollos <= 0) return 0;
            int lugar = Mathf.Min(PorCorte, Tope - sueltos);
            return Mathf.Clamp(lugar / Mathf.Max(1, plantas), 1, cogollos);
        }

        // Cuántos cogollos lleva el bulto i (0..bultos-1): parejo, los primeros con el resto.
        public static int Parte(int cogollos, int bultos, int i)
        {
            if (bultos <= 0 || i < 0 || i >= bultos) return 0;
            return cogollos / bultos + (i < cogollos % bultos ? 1 : 0);
        }

        // El primer slot que cubre el bulto i (para saber de dónde sale y qué cogollos con moho lleva).
        public static int Desde(int cogollos, int bultos, int i)
        {
            int d = 0;
            for (int k = 0; k < i; k++) d += Parte(cogollos, bultos, k);
            return d;
        }

        public static bool Avisa(int plantas) => plantas >= Aviso;

        // ---------- corral barrido (tanda «referencia», 25/12) ----------
        // Dejar un corral entero sin una planta madura, de una pasada, tiene premio: cuando rebrota, algunas plantas salen
        // doradas seguro. Es la recompensa por limpiar el campo completo en vez de picar acá y allá. PROVISORIO: el
        // simulador no lo cuenta (son, como mucho, 2 cogollos dorados cada 64 plantas).
        public const int MinimoLimpio = 32;       // con menos plantas que esto el corral no cuenta (un corral recién abierto tiene 16)
        public const float ParteLimpio = 0.5f;    // de las plantas del corral, cuántas tuviste que cortar vos (el resto, la cuadrilla)
        public const int PlantasPorDorada = 32;   // una dorada segura por cada tantas plantas del corral

        // La racha de un corral dura lo que tarda en rebrotar: pasado eso, lo primero que cortaste ya volvió a crecer.
        public static bool SigueRacha(float segundos, float rebrote) => segundos >= 0 && segundos <= rebrote;

        // Lo que dura la racha: el rebrote de la planta más rápida del corral (regada o con aspersor rebrota antes).
        // Con el rebrote sin regar, una planta mojada volvía a crecer dentro de la racha y se contaba dos veces.
        public static float Ventana(float rebrote, float velocidad) => rebrote / Mathf.Max(1f, velocidad);

        // racha: plantas del corral que cortaste en la racha; maduras: las que quedan listas después del corte.
        public static bool Limpio(int racha, int plantas, int maduras) =>
            plantas >= MinimoLimpio && maduras == 0 && racha >= Mathf.CeilToInt(plantas * ParteLimpio);

        public static int Doradas(int plantas) => Mathf.Max(0, plantas) / PlantasPorDorada;

        // El número con el que brota una planta (Economy.Brote): la premiada cae justo arriba de la chance del
        // multicolor, así que sale dorada; las demás, con el azar de siempre.
        public static float Suerte(bool premio, float azar, float chanceArco) => premio ? chanceArco : azar;

        // El bulto de varios cogollos se ve un poco más grande que uno solo (sin pasarse: sigue siendo un cogollo).
        public const float EscalaMax = 1.7f;
        public static float Escala(int cogollos) => cogollos <= 1 ? 1f : Mathf.Min(EscalaMax, 1f + 0.22f * Mathf.Log(cogollos, 2f));
    }

    // La cuenta de la racha de cada corral: cuántas plantas cortaste vos desde que arrancó y cuándo arrancó. Estado puro
    // (el reloj viene de afuera): lo lleva Game.Chacra.cs y tiene tests.
    public sealed class Rachas
    {
        readonly int[] n; readonly float[] desde;
        public Rachas(int corrales) { n = new int[Mathf.Max(0, corrales)]; desde = new float[n.Length]; }
        public int De(int c) => c >= 0 && c < n.Length ? n[c] : 0;

        // Cortaste 'cortadas' plantas del corral c. Si la racha anterior ya venció, arranca una nueva.
        public void Corte(int c, int cortadas, float ahora, float ventana)
        {
            if (c < 0 || c >= n.Length || cortadas <= 0) return;
            if (n[c] == 0 || !Barrido.SigueRacha(ahora - desde[c], ventana)) { n[c] = 0; desde[c] = ahora; }
            n[c] += cortadas;
        }

        // Después de un corte en el corral c, tuyo o de un empleado: ¿quedó barrido? Si quedó, la racha vuelve a cero.
        public bool Cierra(int c, int plantas, int maduras, float ahora, float ventana)
        {
            if (De(c) == 0) return false;
            if (!Barrido.SigueRacha(ahora - desde[c], ventana)) { n[c] = 0; return false; }
            if (!Barrido.Limpio(n[c], plantas, maduras)) return false;
            n[c] = 0;
            return true;
        }
    }
}
