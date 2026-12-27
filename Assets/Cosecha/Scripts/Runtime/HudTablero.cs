// El tablero eléctrico de la cueva (Macetas.cs): el mismo mostrador crema, sin el Gordo ni las pestañas. Los locales del
// pueblo (Pueblo.cs) se dibujan igual, con su nombre de título.
// Una tarjeta por grupo de macetas con su lámpara y la raza que crece ahí; abajo, la jaula y los niveles.
// Con seis grupos (25/12) las tarjetas van de a dos por renglón y la ventilación solo muestra los grupos prendidos.
// Las razas de cueva tienen su sección: se abren acá, en orden, y cada grupo elige entre las abiertas.
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        VisualElement shopRotulo, shopTabs, gordoPic, gordoCola, shopPie; Label gordoNombre, tableroTitulo;

        void ModoTablero(bool on)
        {
            var si = DisplayStyle.Flex; var no = DisplayStyle.None;
            if (shopRotulo != null) shopRotulo.style.display = on ? no : si;
            if (tableroTitulo != null) tableroTitulo.style.display = on ? si : no;
            if (shopTabs != null) shopTabs.style.display = on ? no : si;
            if (gordoPic != null) gordoPic.style.display = on ? no : si;
            if (gordoNombre != null) gordoNombre.style.display = on ? no : si;
            if (gordoCola != null) gordoCola.style.display = on ? no : si;   // sin retrato, el globo no sale de nadie
            if (shopPie != null && shopPie.childCount > 0) shopPie[0].style.display = on ? no : si;   // sin pestañas, sin «Tab»
        }

        // Las capturas automáticas: deja una sección del tablero arriba de todo.
        public void ShopA(string seccion)
        {
            if (shopScroll == null) return;
            foreach (var el in shopList.Children())
                if (el is Label l && l.text == seccion) { shopScroll.scrollOffset = new Vector2(0, Mathf.Max(0, l.layout.y - 6)); return; }
        }

        void TableroRefresh()
        {
            var S = g.S;
            if (g.EnHongos) TableroHongos();   // línea hongos: abajo, lo de los hongos va primero
            shopList.Add(L("section", "Lámparas"));
            for (int gr = 0; gr < Macetas.Grupos; gr++) GrupoRow(gr);
            shopList.Add(L("section", "Razas de cueva"));
            for (int i = 0; i < Razas.Cueva; i++) SemillaRow(i);
            if (Macetas.Luz(S, 0) > 0)
            {
                shopList.Add(L("section", "Ventilación"));
                for (int gr = 0; gr < Macetas.Grupos; gr++) if (Macetas.Luz(S, gr) > 0) VentRow(gr);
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
            row.AddToClassList("item--tablero");
            row.EnableInClassList("is-max", max); row.EnableInClassList("is-locked", locked);
            var pips = new VisualElement(); pips.AddToClassList("pips"); tx[0].Add(pips);
            for (int i = 0; i < Macetas.LuzMax; i++) { var pip = new VisualElement(); pip.AddToClassList("pip"); pip.EnableInClassList("pip--on", i < luz); pips.Add(pip); }
            if (luz > 0)
            {
                // la raza que crece en el grupo: las fotos de las seis de cueva, las cerradas apagadas
                var chips = new VisualElement(); chips.AddToClassList("chips-raza"); tx.Add(chips);
                for (int c = Razas.PrimeraCueva; c < Razas.Total; c++)
                {
                    int cc = c; bool abierta = Macetas.Abierta(S, c);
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

        // Una raza de cueva: la foto, lo que vale y lo que tarda, y el botón para abrirla (van en orden).
        void SemillaRow(int i)
        {
            var S = g.S; string k = Macetas.KeySemilla(i); int raza = Razas.PrimeraCueva + i;
            g.CanBuy(k, out _, out string blocked);
            bool abierta = Macetas.Abierta(S, raza), locked = blocked != null && !abierta;
            var row = Row(Razas.Nombres[raza], locked ? blocked : i == 0 ? "Viene con la cueva · " + Macetas.Efecto(S, k) : Macetas.Efecto(S, k), out var tx);
            row.AddToClassList("item--tablero");
            row.EnableInClassList("is-max", abierta); row.EnableInClassList("is-locked", locked);
            row.Insert(0, RazaPic(raza, 60, 4, 0, locked));
            AddBuy(row, tx, k, Razas.Nombres[raza], abierta ? "Abierta" : locked ? "Bloqueada" : null);
        }

        string TableroDice()
        {
            var S = g.S;
            if (g.EnHongos) return HongosDice();
            int prendidos = 0; for (int gr = 0; gr < Macetas.Grupos; gr++) if (Macetas.Activa(S, gr)) prendidos++;
            if (prendidos == 0) return $"Cada llave prende la lámpara de un grupo de {Macetas.PorGrupo} macetas. Sin luz, abajo no crece nada.";
            for (int gr = 0; gr < Macetas.Grupos; gr++)
                if (Macetas.Activa(S, gr) && Humedad.Nivel(S, gr) > Humedad.Umbral)
                    return $"El grupo {gr + 1} está pasado de humedad: los cogollos salen con moho y valen la mitad. Un ventilador lo baja.";
            return $"Tirá la cosecha a la jaula del montacargas y mandala arriba con R: se vende sola. Esta lleva {Macetas.Cap(S)} cogollos por viaje.";
        }
    }
}
