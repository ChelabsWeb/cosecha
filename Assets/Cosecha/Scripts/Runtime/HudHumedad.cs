// La humedad de la cueva en el HUD (CAPITULO2 tanda 4, Humedad.cs): una píldora de papel en la columna de la
// izquierda, solo abajo y con algún grupo prendido. Un renglón por grupo: su número, una barra con la raya del umbral
// y el porcentaje. Pasado el umbral la barra se pone gris moho y el renglón dice «moho».
// En el tablero, la misma barra va en la tarjeta de ventilación de cada grupo.
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        VisualElement humBox; readonly VisualElement[] humFila = new VisualElement[Macetas.Grupos], humFill = new VisualElement[Macetas.Grupos];
        readonly Label[] humPct = new Label[Macetas.Grupos];

        void BuildHumedad(VisualElement izq)
        {
            humBox = new VisualElement(); humBox.AddToClassList("humedad"); humBox.pickingMode = PickingMode.Ignore; izq.Add(humBox);
            humBox.Add(L("humedad-titulo", "Humedad"));
            for (int gr = 0; gr < Macetas.Grupos; gr++)
            {
                var f = new VisualElement(); f.AddToClassList("hum-fila"); f.pickingMode = PickingMode.Ignore; humBox.Add(f);
                f.Add(L("hum-num", (gr + 1).ToString()));
                f.Add(Medidor(0, out humFill[gr]));
                humPct[gr] = L("hum-pct", ""); f.Add(humPct[gr]);
                humFila[gr] = f;
            }
            humBox.style.display = DisplayStyle.None;
        }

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

        void HumedadTick()
        {
            if (humBox == null) return;
            var S = g.S;
            int prendidos = 0;
            for (int gr = 0; gr < Macetas.Grupos; gr++) if (Macetas.Luz(S, gr) > 0) prendidos++;
            bool ver = g.EnCueva && !g.EnCasa && prendidos > 0;
            humBox.style.display = ver ? DisplayStyle.Flex : DisplayStyle.None;
            if (!ver) return;
            for (int gr = 0; gr < Macetas.Grupos; gr++)
            {
                bool on = Macetas.Luz(S, gr) > 0;
                humFila[gr].style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
                if (!on) continue;
                float h = Humedad.Nivel(S, gr);
                Llenar(humFill[gr], h);
                humPct[gr].text = h > Humedad.Umbral ? Humedad.Pct(h) + " · moho" : Humedad.Pct(h);
                humFila[gr].EnableInClassList("is-moho", h > Humedad.Umbral);
            }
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
