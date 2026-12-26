// Línea cueva (enjambre, 25/12): lo que la galería grande y las razas de cueva le suman a Game.
// Va aparte de Game.cs; allá solo quedan las llamadas.
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Game
    {
        // ---------- panel de admin ----------
        // Una raza de cueva distinta en cada grupo prendido (solo las abiertas).
        public void AdminRazasCueva()
        {
            int n = Macetas.Repartir(S);
            hud?.Toast(n > 0 ? "Una raza de cueva en cada grupo. Arrancan de cero." : "Ya estaban repartidas, o falta prender grupos y abrir razas.", 4);
            if (n > 0) AdminSync();
        }

        // Llena lo que llevás encima con la raza de cueva más cara que tengas abierta.
        public void AdminTanqueCueva()
        {
            int n = Economy.Capacity(S) - S.bag;
            if (n > 0) TankAdd(Macetas.MejorRaza(S), n);
            hud?.RefreshAdmin();
        }
    }
}
