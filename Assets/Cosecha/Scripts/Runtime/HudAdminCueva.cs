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
            if (g.vagoneta)
                AdminFila("Vagoneta", "Te sube a la vagoneta de la galería: W acelera, S frena o va para atrás, E te baja. Hay que estar abajo.",
                          g.EnVagoneta ? "Arriba" : null, ("Subirme", g.AdminVagoneta));
            if (g.geodas)
                AdminFila("Geodas", $"{g.geodas.Huecos - Geodas.Rotas(S, g.geodas.Huecos)} de {g.geodas.Huecos} enteras en la pared. Partiste {S.geodas}. Se parten con E, a los {Geodas.Golpes} golpes.",
                          null, ("Reponer todas", g.AdminGeodas));
            if (g.murcielagos)
                AdminFila("Murciélagos", $"{g.murcielagos.Cantidad} colgados del techo de las dos galerías. Se largan solos cuando pasás por debajo o pasa la vagoneta.",
                          g.murcielagos.Volando > 0 ? $"{g.murcielagos.Volando} volando" : null, ("Espantarlos", g.AdminMurcielagos));
        }

        // Las indicaciones de abajo que son de esta línea. Verdadero si puso una.
        bool PromptLineaCueva()
        {
            if (g.EnVagoneta) { SetPrompt(Teclas.Usar, "Bajarte · W acelera · S frena"); return true; }
            if (g.NearMontacargas || g.NearTablero || g.NearCama) return false;
            if (g.NearVagoneta) { SetPrompt(Teclas.Usar, "Subirte a la vagoneta"); return true; }
            if (g.GeodaCerca >= 0) { SetPrompt(Teclas.Usar, Geodas.Frase(g.GeodaFaltan)); return true; }
            return false;
        }
    }
}
