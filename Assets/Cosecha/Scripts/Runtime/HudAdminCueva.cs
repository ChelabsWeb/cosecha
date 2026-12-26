// Línea cueva (enjambre, 25/12): las tarjetas del panel de admin para probar lo nuevo de abajo.
// Van aparte de HudAdmin.cs; allá solo queda la llamada.
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        void AdminCueva()
        {
            var S = g.S;
            AdminFila("Razas de cueva", $"{Macetas.Abiertas(S)} de {Razas.Cueva} abiertas. Reparte una distinta en cada grupo prendido, o llena el tanque con la mejor para probar la venta y el porro.",
                      null, ("Una por grupo", g.AdminRazasCueva), ("Tanque de cueva", g.AdminTanqueCueva));
        }
    }
}
