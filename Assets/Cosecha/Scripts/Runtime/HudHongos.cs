// Línea hongos (25/12): lo que el HUD muestra de la galería de hongos.
// - Las indicaciones del montacargas con sus paradas (E el viaje de siempre, H la otra parada, R manda la carga).
// - La canasta: una píldora de papel en la columna de la izquierda, solo abajo. Cuántos llevás y cuántos entran, una
//   barra, un punto de color por especie con su cuenta, lo que vale y la humedad de la galería.
// - La sección «Hongos» del tablero y las tarjetas del panel de admin.
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        VisualElement canBox, canFill, canChips; Label canCuenta, canValor, canHum;
        readonly VisualElement[] canChip = new VisualElement[Hongos.Especies];
        readonly Label[] canChipN = new Label[Hongos.Especies];
        int canVisto = -1, canFirma = -1; float canGolpe;

        void BuildHongos(VisualElement izq)
        {
            canBox = new VisualElement(); canBox.AddToClassList("humedad"); canBox.AddToClassList("canasta"); canBox.pickingMode = PickingMode.Ignore; izq.Add(canBox);
            var top = new VisualElement(); top.AddToClassList("canasta-top"); top.pickingMode = PickingMode.Ignore; canBox.Add(top);
            top.Add(L("humedad-titulo", "Canasta"));
            canCuenta = L("canasta-cuenta", "0/60"); top.Add(canCuenta);
            var track = new VisualElement(); track.AddToClassList("hum-track"); track.AddToClassList("canasta-track"); track.pickingMode = PickingMode.Ignore; canBox.Add(track);
            canFill = new VisualElement(); canFill.AddToClassList("hum-fill"); canFill.AddToClassList("canasta-fill"); canFill.pickingMode = PickingMode.Ignore; track.Add(canFill);
            canChips = new VisualElement(); canChips.AddToClassList("canasta-chips"); canChips.pickingMode = PickingMode.Ignore; canBox.Add(canChips);
            for (int e = 0; e < Hongos.Especies; e++)
            {
                var chip = new VisualElement(); chip.AddToClassList("canasta-chip"); chip.pickingMode = PickingMode.Ignore; canChips.Add(chip);
                var punto = new VisualElement(); punto.AddToClassList("canasta-punto"); punto.pickingMode = PickingMode.Ignore; punto.style.backgroundColor = Hongos.Colores[e]; chip.Add(punto);
                canChipN[e] = L("canasta-n", "0"); chip.Add(canChipN[e]);
                chip.style.display = DisplayStyle.None;
                canChip[e] = chip;
            }
            canValor = L("canasta-valor", ""); canBox.Add(canValor);
            canHum = L("canasta-hum", ""); canBox.Add(canHum);
            canBox.style.display = DisplayStyle.None;
        }

        // Va después de HumedadTick: en la galería de hongos no se muestra la humedad de las macetas (acá es otra cosa).
        void HongosHudTick(float dt)
        {
            if (canBox == null) return;
            var S = g.S;
            bool abajo = g.EnHongos && !g.EnCasa;
            if (abajo && humBox != null) humBox.style.display = DisplayStyle.None;
            int n = Hongos.Abierto(S) ? Hongos.EnCanasta(S) : 0;
            bool ver = abajo || (n > 0 && g.EnCueva && !g.EnCasa);
            canBox.style.display = ver ? DisplayStyle.Flex : DisplayStyle.None;
            if (!ver) { canVisto = -1; canFirma = -1; return; }
            int cap = Hongos.Cap(S);
            if (n > canVisto && canVisto >= 0) canGolpe = 1;
            canGolpe = Mathf.MoveTowards(canGolpe, 0, dt * 6f);
            canBox.style.scale = new Scale(Vector3.one * (1 + 0.05f * canGolpe));
            canVisto = n;
            // se vuelve a escribir solo si cambió algo: la cuenta, el tope de la canasta o el riego
            int firma = n + cap * 1009 + Hongos.Riego(S) * 1000003 + S.canastaRaros * 7919;
            if (firma == canFirma) return;
            canFirma = firma;
            canCuenta.text = $"{n}/{cap}";
            canFill.style.width = Length.Percent(Mathf.Clamp01(n / (float)cap) * 100);
            bool llena = n >= cap;
            canBox.EnableInClassList("is-llena", llena);
            for (int e = 0; e < Hongos.Especies; e++)
            {
                int c = S.canasta[e];
                canChip[e].style.display = c > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                if (c > 0) canChipN[e].text = c.ToString();
            }
            canChips.style.display = n > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            canValor.text = n == 0 ? $"{Teclas.Cosechar} apretado: juntá" : llena ? $"{Cifras.Hud(S.canastaValor)} · llena, a la jaula" : S.canastaRaros > 0 ? $"{Cifras.Hud(S.canastaValor)} · {S.canastaRaros} {(S.canastaRaros == 1 ? "raro" : "raros")}" : Cifras.Hud(S.canastaValor);
            canHum.text = $"Humedad {Hongos.Pct(Hongos.Humedad(S))} · {Hongos.Riegos[Hongos.Riego(S)].ToLowerInvariant()}";
        }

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
