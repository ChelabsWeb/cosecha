// Pila de paneles de la interfaz. Esc cierra el de arriba; si no hay ninguno abierto, abre la pausa.
// Los menús nuevos (corrales, timba…) se suman al enum y entran solos en esta regla.
using System.Collections.Generic;

namespace Cosecha
{
    public enum UiPanel { Pausa, Mostrador, NuevaRaza, Opciones, Cuadrilla, Brujo, Blackjack, Admin }

    public sealed class UiStack
    {
        readonly List<UiPanel> open = new List<UiPanel>();

        public bool Any => open.Count > 0;
        public UiPanel? Top => open.Count > 0 ? open[open.Count - 1] : (UiPanel?)null;
        public bool IsOpen(UiPanel p) => open.Contains(p);
        // La cuadrilla y las mesas de la casa sueltan el mouse sobre el HUD: son los únicos paneles que no lo tapan.
        public bool HudVisible => !Any || Top == UiPanel.Cuadrilla || Top == UiPanel.Brujo || Top == UiPanel.Blackjack;

        public void Open(UiPanel p) { open.Remove(p); open.Add(p); }
        public void Close(UiPanel p) => open.Remove(p);
        public void Set(UiPanel p, bool abierto) { if (abierto) Open(p); else Close(p); }
        // Abre o cierra; devuelve si quedó abierto.
        public bool Toggle(UiPanel p) { bool abrir = !IsOpen(p); Set(p, abrir); return abrir; }

        // El admin (F1 o el atajo de la pausa): se abre jugando o desde la pausa, y la pausa se va con él, así al
        // cerrarlo volvés derecho a jugar. Con otro menú arriba no hace nada. Devuelve si cambió algo.
        public bool ToggleAdmin()
        {
            if (Top == UiPanel.Admin) { Close(UiPanel.Admin); return true; }
            if (Any && Top != UiPanel.Pausa) return false;
            Close(UiPanel.Pausa); Open(UiPanel.Admin);
            return true;
        }

        // Devuelve qué panel cambió y si quedó abierto.
        public (UiPanel panel, bool abierto) Escape()
        {
            if (Top is UiPanel t) { Close(t); return (t, false); }
            Open(UiPanel.Pausa);
            return (UiPanel.Pausa, true);
        }
    }
}
