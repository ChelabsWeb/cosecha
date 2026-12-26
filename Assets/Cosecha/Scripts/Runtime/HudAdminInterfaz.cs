// Línea hud (25/12): la sección «Interfaz» del panel de admin, para forzar los estados del HUD sin jugarlos.
namespace Cosecha
{
    public sealed partial class Hud
    {
        UnityEngine.UIElements.VisualElement adminInterfazSec;

        // Para las capturas: baja la lista hasta la sección «Interfaz».
        public void AdminIrAInterfaz() { if (adminScroll != null && adminInterfazSec != null) adminScroll.ScrollTo(adminInterfazSec); }

        void AdminInterfaz()
        {
            adminInterfazSec = L("section", "Interfaz"); adminList.Add(adminInterfazSec);
            var plata = AdminFila("Plata grande", "Deja la plata justo en ese monto, para ver cómo se abrevia arriba desde el millón.", null);
            plata.AddToClassList("item--grupo");
            foreach (float m in Game.AdminPlatas) { float mm = m; plata.Add(AdminBtn(Cifras.Hud(m), () => g.AdminPlataJusta(mm))); }
            AdminFila("Tanque casi lleno y lleno", $"Lo que llevás encima al {HudLogic.Pct(HudLogic.CasiLleno)} % (avisa en naranja) o al tope (rojo).", null,
                      ($"Al {HudLogic.Pct(HudLogic.CasiLleno)} %", () => g.AdminTanqueA(HudLogic.CasiLleno)), ("Al tope", () => g.AdminTanqueA(1f))).AddToClassList("item--grupo");
            AdminFila("Todo pendiente a la vez", "Cuota vencida y encargo; con la cueva abierta, también pedido, moho y canasta llena. La columna no pasa de cinco piezas. Ojo: vuelve a deber la última cuota.", null,
                      ("Forzar", g.AdminTodoPendiente));
        }
    }
}
