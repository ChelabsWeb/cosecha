// Línea movil: lo que el HUD dice de la bici y el cuatriciclo (Vehiculos.cs): la indicación de la E y la fila del admin.
// Hud.cs y HudAdmin.cs solo llaman a MovilPrompt y AdminMovil.
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Hud
    {
        const float QuietoParaBajar = 1.2f;   // m/s: más despacio que esto aparece «bajarte»

        // La indicación de abajo. Devuelve true si la puso (o la dejó vacía a propósito, yendo rápido).
        bool MovilPrompt()
        {
            var v = g.EnVehiculo;
            if (v == Vehiculo.Ninguno)
            {
                var c = g.VehiculoCerca;
                if (c != Vehiculo.Ninguno) { SetPrompt("E", Vehiculos.Subirte(c)); return true; }
                var t = g.VehiculoParaTraer;
                if (t != Vehiculo.Ninguno) { SetPrompt("E", Vehiculos.Traer(t)); return true; }
                return false;
            }
            // arriba, la E es bajarte: frente a lo que se hace de a pie, dice por qué
            if (g.NearTrampilla && Cueva.Abierta(g.S)) SetPrompt("E", Vehiculos.BajartePara(v, "a la cueva"));
            else if (g.NearPuertaCasa && Casa.Abierta(g.S)) SetPrompt("E", Vehiculos.BajartePara(v, "a la casa"));
            else if (g.shopSpot && Vector3.Distance(g.player.transform.position, g.shopSpot.position) < 2.6f) SetPrompt("E", Vehiculos.BajartePara(v, "al mostrador"));
            else if (g.S.bag > 0 && g.DistTolva < 4f) SetPrompt("Clic der.", g.HopEsCano ? "Tirá al caño" : "Tirá a la tolva");
            else if (g.player.marcha.rapidez < QuietoParaBajar) SetPrompt("E", Vehiculos.Bajarte(v));
            else SetPrompt("", "");
            return true;
        }

        // La fila del panel de admin (va en «En el momento»).
        void AdminMovil()
        {
            AdminFila("Vehículos", "Te deja la bici o el cuatri adelante, los tengas o no. Con E te subís.", null,
                      ("Bici acá", () => g.AdminVehiculo(Vehiculo.Bici)), ("Cuatri acá", () => g.AdminVehiculo(Vehiculo.Cuatri))).AddToClassList("item--grupo");
        }
    }
}
