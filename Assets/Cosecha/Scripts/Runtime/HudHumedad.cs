// La humedad de la cueva (CAPITULO2 tanda 4, Humedad.cs). En el HUD va por excepción: una ficha y una marca sobre el
// grupo solo cuando alguno se acerca al moho (Pendientes.cs, HudPendientes.cs). Acá queda el detalle de los seis: en
// el tablero, la tarjeta de ventilación de cada grupo lleva su barra con la raya del umbral y el porcentaje.
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        // Una barra con la raya del umbral; fill queda para moverla después.
        VisualElement Medidor(float h, out VisualElement fill)
        {
            var track = new VisualElement(); track.AddToClassList("hum-track"); track.pickingMode = PickingMode.Ignore;
            fill = new VisualElement(); fill.AddToClassList("hum-fill"); fill.pickingMode = PickingMode.Ignore; track.Add(fill);
            var raya = new VisualElement(); raya.AddToClassList("hum-umbral"); raya.pickingMode = PickingMode.Ignore; track.Add(raya);
            raya.style.left = Length.Percent(Humedad.Umbral * 100);
            Llenar(fill, h);
            return track;
        }

        static void Llenar(VisualElement fill, float h)
        {
            fill.style.width = Length.Percent(Mathf.Clamp01(h) * 100);
            fill.EnableInClassList("is-moho", h > Humedad.Umbral);
        }

        // ---------- en el tablero: una tarjeta por grupo con su ventilación ----------
        void VentRow(int gr)
        {
            var S = g.S; string k = Humedad.KeyVent(gr);
            g.CanBuy(k, out _, out string blocked);
            bool max = blocked == "Al máximo", locked = blocked != null && !max;
            int v = Humedad.Vent(S, gr);
            var row = Row($"Grupo {gr + 1} · {Humedad.Vents[v]}", locked ? blocked : Humedad.Efecto(S, gr), out var tx);
            row.AddToClassList("item--tablero");
            row.EnableInClassList("is-max", max); row.EnableInClassList("is-locked", locked);
            if (Macetas.Luz(S, gr) > 0)
            {
                // el medidor del grupo, en su renglón: «Humedad ▭▭▭ 72 % · moho»
                float h = Humedad.Nivel(S, gr);
                var linea = new VisualElement(); linea.AddToClassList("hum-linea"); linea.pickingMode = PickingMode.Ignore; tx.Add(linea);
                linea.Add(L("hum-rotulo", "Humedad"));
                var m = Medidor(h, out _); m.AddToClassList("hum-track--tablero"); linea.Add(m);
                var p = L("hum-pct", h > Humedad.Umbral ? Humedad.Pct(h) + " · moho" : Humedad.Pct(h)); p.AddToClassList("hum-pct--tablero"); p.EnableInClassList("is-moho", h > Humedad.Umbral); linea.Add(p);
            }
            AddBuy(row, tx, k, Humedad.Nombre(S, gr), max ? "Completo" : locked ? "Bloqueado" : null);
        }
    }
}
