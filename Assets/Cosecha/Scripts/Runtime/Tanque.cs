// Línea cueva (enjambre, vuelta 2): la cuenta del tanque de la aspiradora (y de la mano) para que no se pase del tope.
// Antes se elegían las plantas mirando solo lo que había adentro: lo cortado que todavía venía volando no contaba, ni
// lo que suman las lámparas de abajo. Desde la vagoneta, que te aleja de lo que cortaste, el tanque quedaba en 370 de 360.
// Lógica pura, sin escena: Game.PickTargets y Game.PopPlant la usan.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public static class Tanque
    {
        // El lugar de verdad: al tope le sacás lo que hay adentro y lo cortado que viene volando (eso entra sí o sí).
        public static int Lugar(int tope, int adentro, int enVuelo) => Mathf.Max(0, tope - adentro - Mathf.Max(0, enVuelo));

        // Cogollos que larga una planta al cortarla: los del rinde, los que suma la lámpara (abajo) y el del corte
        // justo, todo por lo que multiplique el Subidón.
        public static int Rinde(int porPlanta, int deLaLuz, int delJusto, int mult) =>
            Mathf.Max(0, porPlanta + deLaLuz + delJusto) * Mathf.Max(1, mult);

        // De las candidatas, en orden, cuántas se cortan: las que hacen falta para llenar el lugar. La última puede dar
        // de más; se recorta al cortarla (Recortar).
        public static int Plantas(IReadOnlyList<int> rindes, int lugar)
        {
            int n = 0, suma = 0;
            while (rindes != null && n < rindes.Count && suma < lugar) { suma += Mathf.Max(0, rindes[n]); n++; }
            return n;
        }

        // Lo que da de verdad una planta al cortarla: nunca más que el lugar que queda. Con 0 no se corta.
        public static int Recortar(int rinde, int lugar) => Mathf.Clamp(rinde, 0, Mathf.Max(0, lugar));

        // La altura del medio de la planta, donde también vale apuntar. Antes era «punta × 0,62», que da bien con el
        // pie en el suelo del campo y cualquier cosa 60 m abajo (el punto quedaba 23 m arriba de la maceta).
        public const float MedioDeLaPlanta = 0.62f;
        public static float Medio(float pie, float punta) => pie + (punta - pie) * MedioDeLaPlanta;
    }
}
