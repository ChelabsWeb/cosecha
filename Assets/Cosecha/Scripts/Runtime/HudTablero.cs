// El tablero eléctrico de la cueva (Macetas.cs): el mismo mostrador crema, sin el Gordo ni las pestañas.
// Una tarjeta por grupo de macetas con su lámpara y la raza que crece ahí; abajo, la jaula y los niveles.
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        VisualElement shopRotulo, shopTabs, gordoPic, shopPie; Label gordoNombre, tableroTitulo;

        void ModoTablero(bool on)
        {
            var si = DisplayStyle.Flex; var no = DisplayStyle.None;
            if (shopRotulo != null) shopRotulo.style.display = on ? no : si;
            if (tableroTitulo != null) tableroTitulo.style.display = on ? si : no;
            if (shopTabs != null) shopTabs.style.display = on ? no : si;
            if (gordoPic != null) gordoPic.style.display = on ? no : si;
            if (gordoNombre != null) gordoNombre.style.display = on ? no : si;
            if (shopPie != null && shopPie.childCount > 0) shopPie[0].style.display = on ? no : si;   // sin pestañas, sin «Tab»
        }

        void TableroRefresh()
        {
            var S = g.S;
            if (g.EnHongos) TableroHongos();   // línea hongos: abajo, lo de los hongos va primero
            shopList.Add(L("section", "Lámparas"));
            for (int gr = 0; gr < Macetas.Grupos; gr++) GrupoRow(gr);
            if (Macetas.Luz(S, 0) > 0)
            {
                shopList.Add(L("section", "Ventilación"));
                for (int gr = 0; gr < Macetas.Grupos; gr++) VentRow(gr);
            }
            shopList.Add(L("section", "Montacargas"));
            foreach (var k in new[] { Macetas.KeyCarga, Macetas.KeyNivel })
            {
                g.CanBuy(k, out _, out string blocked);
                bool max = blocked == "Al máximo", locked = blocked != null && !max;
                string name = Macetas.Nombre(S, k);
                var row = Row(name, locked && k != Macetas.KeyNivel ? blocked : Macetas.Efecto(S, k), out var tx);
                row.EnableInClassList("is-max", max); row.EnableInClassList("is-locked", locked);
                AddBuy(row, tx, k, name, max ? "Completo" : k == Macetas.KeyNivel && locked ? "Próxima tanda" : locked ? "Bloqueado" : null);
            }
            if (!g.EnHongos) TableroHongos();  // línea hongos: en las macetas, al final
        }

        void GrupoRow(int gr)
        {
            var S = g.S; string k = Macetas.KeyLuz(gr);
            int luz = Macetas.Luz(S, gr), raza = Macetas.Raza(S, gr);
            g.CanBuy(k, out _, out string blocked);
            bool max = blocked == "Al máximo", locked = blocked != null && !max;
            string titulo = $"Grupo {gr + 1} · {Macetas.Luces[luz]}";
            string desc = locked ? blocked : Macetas.Efecto(S, k);
            var row = Row(titulo, desc, out var tx);
            row.AddToClassList("item--grupo");
            row.EnableInClassList("is-max", max); row.EnableInClassList("is-locked", locked);
            var pips = new VisualElement(); pips.AddToClassList("pips"); tx[0].Add(pips);
            for (int i = 0; i < Macetas.LuzMax; i++) { var pip = new VisualElement(); pip.AddToClassList("pip"); pip.EnableInClassList("pip--on", i < luz); pips.Add(pip); }
            if (luz > 0)
            {
                // la raza que crece en el grupo: las fotos de las seis, las cerradas apagadas
                var chips = new VisualElement(); chips.AddToClassList("chips-raza"); tx.Add(chips);
                for (int c = 0; c < Razas.Count; c++)
                {
                    int cc = c; bool abierta = S.Plantas(c) > 0;
                    var b = new Button(() => g.ElegirRazaCueva(gr, cc)) { text = "" };
                    b.AddToClassList("chip-raza"); b.focusable = false;
                    b.EnableInClassList("is-on", c == raza);
                    b.SetEnabled(abierta);
                    b.tooltip = Razas.Nombres[c];
                    b.Add(RazaPic(c, 40, 3, 0, !abierta));
                    chips.Add(b);
                }
                if (raza >= 0) chips.Add(L("chip-nombre", Razas.Nombres[raza]));
            }
            AddBuy(row, tx, k, Macetas.Nombre(S, k), max ? "Completo" : locked ? "Bloqueado" : null);
        }

        string TableroDice()
        {
            var S = g.S;
            if (g.EnHongos) return HongosDice();
            int prendidos = 0; for (int gr = 0; gr < Macetas.Grupos; gr++) if (Macetas.Activa(S, gr)) prendidos++;
            if (prendidos == 0) return "Cada llave prende las lámparas de un grupo de cinco macetas. Sin luz, abajo no crece nada.";
            for (int gr = 0; gr < Macetas.Grupos; gr++)
                if (Macetas.Activa(S, gr) && Humedad.Nivel(S, gr) > Humedad.Umbral)
                    return $"El grupo {gr + 1} está pasado de humedad: los cogollos salen con moho y valen la mitad. Un ventilador lo baja.";
            return $"Tirá la cosecha a la jaula del montacargas y mandala arriba con R: se vende sola. Esta lleva {Macetas.Cap(S)} cogollos por viaje.";
        }
    }
}
