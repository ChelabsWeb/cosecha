// Línea hongos (25/12): lo que el HUD muestra de la galería de hongos.
// - Las indicaciones del montacargas con sus paradas (E el viaje de siempre, H la otra parada, R manda la carga).
// - La canasta ya no tiene tarjeta propia: en la galería es «la carga» del HUD, con la misma forma que el tanque
//   (HudPendientes.cs, CargaTick), y lo que vale va al lado.
// - La sección «Hongos» del tablero y las tarjetas del panel de admin.
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        // Una indicación con varias teclas: «[E] Subir al campo · [H] Subir a las macetas».
        void SetPromptTeclas(params string[] teclaTexto)
        {
            string id = "teclas|" + string.Join("|", teclaTexto);
            if (id == promptKey) return;
            promptKey = id; promptBox.Clear();
            var chip = new VisualElement(); chip.AddToClassList("prompt-chip"); chip.pickingMode = PickingMode.Ignore;
            for (int i = 0; i + 1 < teclaTexto.Length; i += 2)
            {
                if (!string.IsNullOrEmpty(teclaTexto[i])) chip.Add(Key(teclaTexto[i]));
                var t = L("prompt-text", teclaTexto[i + 1]);
                if (i + 3 < teclaTexto.Length) t.AddToClassList("prompt-text--sep");
                chip.Add(t);
            }
            promptBox.Add(chip);
        }

        static string NombreParada(int p) => p == Cueva.ParadaCampo ? "al campo" : p == Cueva.ParadaMacetas ? "a las macetas" : "a los hongos";

        // Las indicaciones de la línea hongos. Verdadero si puso la suya (y entonces el resto de la cadena no corre).
        bool HongosPrompt()
        {
            if (g.Montado || !g.cueva) return false;
            var S = g.S;
            bool tres = Cueva.HongosAbiertos(S);
            if (g.EnCueva)
            {
                if (g.NearMontacargas && tres)
                {
                    if (!g.McAca) { SetPrompt(Teclas.Usar, "Llamar el montacargas"); return true; }
                    int nivel = g.NivelJugador, otra = g.OtraParadaDestino;
                    string h = (otra > nivel ? "Bajar " : "Subir ") + NombreParada(otra);
                    int canasta = nivel == Cueva.ParadaHongos ? Hongos.EnCanasta(S) : 0, lleva = g.Carga.N + canasta;
                    if (lleva > 0) SetPromptTeclas(Teclas.Usar, "Subir al campo", Teclas.Parada, h, Teclas.Otra, canasta > 0 ? $"Mandar la canasta ({lleva})" : $"Mandar la carga ({lleva})");
                    else SetPromptTeclas(Teclas.Usar, "Subir al campo", Teclas.Parada, h);
                    return true;
                }
                if (g.EnHongos)
                {
                    if (g.NearMontacargas) return false;   // sin tres paradas no se llega acá; por las dudas, la de siempre
                    if (g.NearTableroHongos) SetPrompt(Teclas.Usar, "Tablero de los hongos");
                    else if (Hongos.Llena(S)) SetPrompt("", "Canasta llena · volcala en la jaula");
                    else if (g.Carga.Enviada) SetPrompt("", "La jaula está arriba, vendiendo");
                    else if (S.hongos < 40 && !g.Juntando && g.Cultivo.Maduros(S) > 0) SetPrompt(Teclas.Cosechar, "Mantené y caminá: la canasta junta lo maduro");
                    else SetPrompt("", "");
                    return true;
                }
                return false;
            }
            if (g.NearTrampilla && tres && Cueva.Abierta(S) && !g.Mc.Viajando)
            {
                SetPromptTeclas(Teclas.Usar, "Bajar a las macetas", Teclas.Parada, "Bajar a los hongos");
                return true;
            }
            return false;
        }

        // ───────── el tablero: la sección «Hongos» ─────────

        void TableroHongos()
        {
            var S = g.S;
            if (!Hongos.Abierto(S)) return;
            shopList.Add(L("section", "Hongos"));
            for (int e = 0; e < Hongos.Especies; e++)
            {
                string k = Hongos.KeyEspecie(e);
                g.CanBuy(k, out _, out string blocked);
                bool max = blocked == "Al máximo", locked = blocked != null && !max;
                var row = Row(Hongos.Nombres[e], locked ? blocked : Hongos.Efecto(S, k), out var tx);
                row.EnableInClassList("is-max", max); row.EnableInClassList("is-locked", locked);
                var punto = new VisualElement(); punto.AddToClassList("hongo-punto"); punto.style.backgroundColor = Hongos.Colores[e]; tx[0].Insert(0, punto);
                var pips = new VisualElement(); pips.AddToClassList("pips"); tx[0].Add(pips);
                if (!locked) for (int i = 0; i < Hongos.CanterosMax; i++) { var pip = new VisualElement(); pip.AddToClassList("pip"); pip.EnableInClassList("pip--on", i < Hongos.Canteros(S, e)); pips.Add(pip); }
                AddBuy(row, tx, k, Hongos.Nombres[e], max ? "Completo" : locked ? "Bloqueado" : null);
            }
            shopList.Add(L("section", "Riego y canasta"));
            foreach (var k in new[] { Hongos.KeyRiego, Hongos.KeyCanasta, Hongos.KeyAbanico })
            {
                g.CanBuy(k, out _, out string blocked);
                bool max = blocked == "Al máximo";
                string name = Hongos.Nombre(S, k);
                var row = Row(name, Hongos.Efecto(S, k), out var tx);
                row.EnableInClassList("is-max", max);
                var pips = new VisualElement(); pips.AddToClassList("pips"); tx[0].Add(pips);
                for (int i = 0; i < Hongos.NivelMax(k); i++) { var pip = new VisualElement(); pip.AddToClassList("pip"); pip.EnableInClassList("pip--on", i < S.Lv(k)); pips.Add(pip); }
                AddBuy(row, tx, k, name, max ? "Completo" : null);
            }
        }

        // Lo que dice el tablero cuando lo abrís en la galería.
        string HongosDice()
        {
            var S = g.S;
            int n = Hongos.Plantados(S);
            if (Hongos.Llena(S)) return "La canasta no da más. Volcala en la jaula con R y mandala arriba: se vende sola.";
            if (n <= Hongos.PorCantero) return "Un cantero de Champiñón vino con la galería. Cada cantero nuevo son 12 hongos más; cada especie nueva paga mejor que la anterior.";
            return $"Hay {n} hongos plantados. Si no se te escapa ninguno, la galería da {Economy.Money(Hongos.Rinde(S))} por segundo. Acá la humedad juega a favor: el riego los apura.";
        }

        // ───────── el panel de admin: la galería de hongos ─────────

        void AdminHongos()
        {
            var S = g.S;
            if (!Cueva.Abierta(S)) return;
            adminList.Add(L("section", "Los hongos"));
            AdminClave(Macetas.KeyNivel);
            if (!Hongos.Abierto(S)) return;
            AdminFila("Madurar los hongos", "Todo lo plantado, listo para juntar.", null, ("Madurar", g.AdminHongosMaduros));
            AdminFila("Llenar la canasta", "Hasta el tope, con la mejor especie abierta. Se vende por el montacargas.", Hongos.Llena(S) ? "Llena" : null, ("Llenar", g.AdminCanastaLlena));
            AdminFila("Hongos raros", $"Un dorado (×{Economy.Num(Hongos.DoradoMult, 0)}) y un gigante (×{Economy.Num(Hongos.GiganteMult, 0)}) en el primer cantero.", null, ("Poner", g.AdminHongosRaros));
            foreach (var k in Hongos.Compras)
            {
                g.CanBuy(k, out _, out string bloqueado);
                bool tope = bloqueado == "Al máximo", trabado = bloqueado != null && !tope;
                var row = Row(Hongos.Nombre(S, k), trabado ? bloqueado : Hongos.Efecto(S, k), out var tx);
                row.EnableInClassList("is-max", tope); row.EnableInClassList("is-locked", trabado);
                int e = Hongos.EspecieDe(k), max = e >= 0 ? Hongos.CanterosMax : Hongos.NivelMax(k), tengo = e >= 0 ? Hongos.Canteros(S, e) : S.Lv(k);
                var pips = new VisualElement(); pips.AddToClassList("pips"); tx[0].Add(pips);
                for (int i = 0; i < max; i++) { var pip = new VisualElement(); pip.AddToClassList("pip"); pip.EnableInClassList("pip--on", i < tengo); pips.Add(pip); }
                string kk = k;
                if (tope) row.Add(L("item-tag", "Completo"));
                else if (trabado) row.Add(L("item-tag", "Bloqueado"));
                else
                {
                    row.Add(AdminBtn("+1", () => g.AdminComprar(kk)));
                    row.Add(AdminBtn("Al máximo", () => g.AdminAlMaximo(kk), "btn--choco"));
                }
                adminList.Add(row);
            }
        }
    }
}
