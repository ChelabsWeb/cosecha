// Línea hud (25/12): atajos del admin para forzar los estados del HUD (la plata abreviada, el tanque casi lleno y
// lleno). Nada de esto se cobra ni cuenta como plata ganada.
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Game
    {
        // Montos para ver cómo se abrevia la plata arriba: en millones y en miles de millones.
        public static readonly float[] AdminPlatas = { 5970000f, 1898980000f };

        // Deja la plata justo en ese monto (no la suma).
        public void AdminPlataJusta(float v) { S.money = Mathf.Max(0, v); S.Save(); hud?.RefreshAdmin(); }

        // Lo que llevás encima a esa parte del tope (0,85: casi lleno; 1: lleno), de la mejor raza que tengas.
        public void AdminTanqueA(float parte)
        {
            int raza = 0; for (int c = 0; c < Razas.Count; c++) if (S.Plantas(c) > 0) raza = c;
            int quiero = HudLogic.Cuantos(Economy.Capacity(S), parte);
            if (S.bag > quiero) VaciarTanque();
            if (quiero > S.bag) TankAdd(raza, quiero - S.bag);
            hud?.RefreshAdmin();
        }

        // Todo lo pendiente a la vez (Pendientes.Forzar) y, si la galería está abierta, la canasta llena: para ver que
        // la columna de la izquierda no pasa de cinco piezas.
        public void AdminTodoPendiente()
        {
            Pendientes.Forzar(S, Random.value);
            if (Hongos.Abierto(S)) { int e = 0; for (int i = 0; i < Hongos.Especies; i++) if (Hongos.Desbloqueada(S, i)) e = i; while (Hongos.Guardar(S, e, Hongos.Normal)) { } }
            hud?.CuotaPulso(); hud?.EncargoPulso(); hud?.PedidoPulso();
            S.Save(); hud?.RefreshAdmin();
        }
    }
}
