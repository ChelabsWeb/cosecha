// Línea cueva (vuelta 2): las cuentas de lo que se ve en la galería de hongos, sacadas de HongosVista para poder
// probarlas sin escena. Qué tamaño tiene cada hongo según lo que creció y si es raro, el saltito al madurar, el vuelo
// a la canasta, cuánto asoma de la canasta, qué canteros se ven y qué dice el cartel de cada zona.
using UnityEngine;

namespace Cosecha
{
    public static class HongosForma
    {
        public const float VueloDura = 0.24f, PopDura = 0.3f, GiganteEscala = 1.75f, DoradoEscala = 1.3f;
        public const float Boton = 0.08f;          // recién cortado no desaparece: queda un botón
        public const float AntesDeMadurar = 0.92f; // justo antes de madurar le falta un pelo, para que el salto se note
        public const float SaltoAlto = 0.28f, VueloAlto = 0.45f, VueloChico = 0.25f;

        public static float Escala(int tipo) => tipo == Hongos.Gigante ? GiganteEscala : tipo == Hongos.Dorado ? DoradoEscala : 1f;

        // De un botón a su tamaño: crece rápido al principio y se asienta. Maduro, su tamaño entero.
        public static float Tamano(float g, int tipo) =>
            Escala(tipo) * (g >= 1f ? 1f : (Boton + (1 - Boton) * Mathf.Sin(Mathf.Clamp01(g) * Mathf.PI * 0.5f)) * AntesDeMadurar);

        // El saltito de recién maduro: u va de 0 a 1 en PopDura segundos.
        public static float Salto(float u, int tipo) => Escala(tipo) * (1 + SaltoAlto * Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI));

        // El vuelo a la canasta (u de 0 a 1): arranca despacio, hace un arco y llega chico.
        public static Vector3 Vuelo(Vector3 desde, Vector3 boca, float u)
        {
            u = Mathf.Clamp01(u);
            return Vector3.Lerp(desde, boca, u * u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * VueloAlto);
        }
        public static float VueloTamano(float u, int tipo) => Escala(tipo) * Mathf.Lerp(1f, VueloChico, Mathf.Clamp01(u));

        // Cuántas de las piezas del colmo asoman con la canasta llena hasta «llena» (0..1): con un hongo ya asoma una.
        public static int Colmo(float llena, int piezas) => llena <= 0 || piezas <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(llena * piezas), 1, piezas);

        // El cantero i de la escena ([especie * 4 + cantero]) se ve si ya está armado.
        public static bool CanteroALaVista(GameState s, int i) => i >= 0 && i % Hongos.CanterosMax < Hongos.Canteros(s, i / Hongos.CanterosMax);

        // Lo que dice el cartelito de la zona.
        public static string Cartel(GameState s, int e) => Hongos.Desbloqueada(s, e) ? Hongos.Nombres[e] : Hongos.Nombres[e] + "\nse arma en el tablero";

        // Al dorado se le cambia solo el sombrero (M_Hongo_<clave>; el de la Gota Azul es M_Glow_Azul entero): el pie
        // queda como es. Un hongo de un solo material se pinta entero.
        public static bool EsSombrero(string material, int especie, int cuantos) =>
            cuantos == 1 || (material != null && (material.StartsWith("M_Hongo_") || (especie == 1 && material.StartsWith("M_Glow_Azul"))));
    }
}
