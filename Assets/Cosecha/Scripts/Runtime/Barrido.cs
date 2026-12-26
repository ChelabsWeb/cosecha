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

        // El bulto de varios cogollos se ve un poco más grande que uno solo (sin pasarse: sigue siendo un cogollo).
        public const float EscalaMax = 1.7f;
        public static float Escala(int cogollos) => cogollos <= 1 ? 1f : Mathf.Min(EscalaMax, 1f + 0.22f * Mathf.Log(cogollos, 2f));
    }
}
