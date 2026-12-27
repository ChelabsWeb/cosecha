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
                if (c != Vehiculo.Ninguno) { SetPrompt(Teclas.Usar, Vehiculos.Subirte(c)); return true; }
                var t = g.VehiculoParaTraer;
                if (t != Vehiculo.Ninguno) { SetPrompt(Teclas.Usar, Vehiculos.Traer(t)); return true; }
                return false;
            }
            // arriba, la E es bajarte: frente a lo que se hace de a pie, dice por qué
            if (g.NearTrampilla && Cueva.Abierta(g.S)) SetPrompt(Teclas.Usar, Vehiculos.BajartePara(v, "a la cueva"));
            else if (g.NearPuertaCasa && Casa.Abierta(g.S)) SetPrompt(Teclas.Usar, Vehiculos.BajartePara(v, "a la casa"));
            else if (g.shopSpot && Vector3.Distance(g.player.transform.position, g.shopSpot.position) < 2.6f) SetPrompt(Teclas.Usar, Vehiculos.BajartePara(v, "al mostrador"));
            else if (g.NearLocal != Local.Ninguno) SetPrompt(Teclas.Usar, Vehiculos.BajartePara(v, Pueblo.Nombre(g.NearLocal).ToLowerInvariant()));
            else if (g.PuedeVolcar) SetPrompt(Teclas.Tirar, Acoplado.Volcar);
            else if (g.S.bag > 0 && g.DistTolva < 4f) SetPrompt(Teclas.Tirar, g.TiraleTexto);
            else if (g.player.marcha.rapidez < QuietoParaBajar) SetPrompt(Teclas.Usar, Vehiculos.Bajarte(v));
            else SetPrompt("", "");
            return true;
        }

        // Opciones: la tecla en la lista de controles y el interruptor de la vista.
        UnityEngine.UIElements.Button opTercera;
        void MovilOpciones(UnityEngine.UIElements.VisualElement ops)
        {
            opTercera = Opcion(ops, "Tercera persona", "La cámara detrás del hombro. Jugando se cambia con V", () => g.SetTercera(!Opciones.Actual.tercera));
        }
        void MovilRefreshOpciones() => opTercera?.EnableInClassList("is-on", Opciones.Actual.tercera);

        // Las filas del panel de admin (van en «En el momento»).
        UnityEngine.UIElements.VisualElement filaVehiculos;
        // Baja el panel hasta estas filas (para las capturas).
        public void AdminVerMovil() { if (adminScroll != null && filaVehiculos != null) adminScroll.ScrollTo(filaVehiculos); }
        void AdminMovil()
        {
            AdminFila("Vista", Opciones.Actual.tercera ? "Estás en tercera persona. Jugando se cambia con V." : "Estás en primera persona. Jugando se cambia con V.", null,
                      (Opciones.Actual.tercera ? "Pasar a primera" : "Pasar a tercera", () => { g.CambiarVista(); RefreshAdmin(); }));
            filaVehiculos = AdminFila("Vehículos", "Te deja la bici o el cuatri adelante, los tengas o no. Con E te subís.", null,
                      ("Bici acá", () => g.AdminVehiculo(Vehiculo.Bici)), ("Cuatri acá", () => g.AdminVehiculo(Vehiculo.Cuatri)));
            filaVehiculos.AddToClassList("item--grupo");
            AdminFila("Acoplado", "Te deja el cuatri con el acoplado cargado a tres cuartos. Volcalo al lado de un pistaccio.", null,
                      ("Cargado acá", () => g.AdminAcoplado())).AddToClassList("item--grupo");
        }
    }
}
