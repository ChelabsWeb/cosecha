// La mesa de blackjack en la interfaz (ROADMAP §8.11): un panel chico abajo, como el del brujo, para que se vea la mesa.
// A la izquierda lo que podés hacer ahora (fichas para armar la apuesta, el seguro o las jugadas, cada una con su tecla);
// a la derecha la tarjeta de pino con la mano y el resultado. Arriba de cada mano, en la mesa, sus puntos en una píldora;
// arriba de las cartas del Gordo, los suyos; en el círculo, lo que hay apostado.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        VisualElement bjPanel, bjAcciones;
        Label bjVistaTxt;
        Label bjExplica, bjResTitulo, bjResTexto, bjResNeto, bjResCuenta;
        readonly List<Label> bjManoTags = new List<Label>();
        Label bjGordoTag, bjApuestaTag;
        string bjKey;

        static readonly string[] FichaClase = { "bj-ficha--5", "bj-ficha--10", "bj-ficha--50", "bj-ficha--250", "bj-ficha--1000", "bj-ficha--5000", "bj-ficha--25000" };

        void BuildBlackjack(VisualElement r)
        {
            for (int i = 0; i < Blackjack.MaxManos; i++) { var t = L("bj-tag", ""); t.style.display = DisplayStyle.None; root.Add(t); bjManoTags.Add(t); }
            bjGordoTag = L("bj-tag", ""); bjGordoTag.AddToClassList("bj-tag--gordo"); bjGordoTag.style.display = DisplayStyle.None; root.Add(bjGordoTag);
            bjApuestaTag = L("bj-tag", ""); bjApuestaTag.AddToClassList("bj-tag--apuesta"); bjApuestaTag.style.display = DisplayStyle.None; root.Add(bjApuestaTag);

            bjPanel = new VisualElement(); bjPanel.AddToClassList("brujo"); bjPanel.AddToClassList("bj"); r.Add(bjPanel);
            var centro = new VisualElement(); centro.AddToClassList("bj-centro"); bjPanel.Add(centro);
            bjExplica = L("brujo-explica", ""); centro.Add(bjExplica);
            bjAcciones = new VisualElement(); bjAcciones.AddToClassList("bj-acciones"); centro.Add(bjAcciones);
            var pie = new VisualElement(); pie.AddToClassList("brujo-pie"); pie.pickingMode = PickingMode.Ignore; centro.Add(pie);
            pie.Add(Key("E")); pie.Add(L("brujo-pie-txt", "levantarte"));
            pie.Add(Key("Tab")); bjVistaTxt = L("brujo-pie-txt", "ver de arriba"); pie.Add(bjVistaTxt);
            pie.Add(L("brujo-pie-txt", $"Mínima {Economy.Money(Blackjack.Minimo)} · máxima {Economy.Money(Blackjack.Maximo)}"));

            var res = new VisualElement(); res.AddToClassList("brujo-res"); res.pickingMode = PickingMode.Ignore; bjPanel.Add(res);
            bjResTitulo = L("brujo-res-titulo", ""); res.Add(bjResTitulo);
            bjResTexto = L("brujo-res-dados", ""); res.Add(bjResTexto);
            bjResNeto = L("brujo-res-neto", ""); res.Add(bjResNeto);
            bjResCuenta = L("brujo-res-cuenta", ""); res.Add(bjResCuenta);
            bjPanel.style.display = DisplayStyle.None;
        }

        public void ShowBlackjack(bool on)
        {
            if (bjPanel == null) return;
            bjPanel.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (on) { bjKey = null; BjCambio(); }
        }

        // Se llama con cada jugada; el panel se rehace solo si cambió lo que se puede hacer.
        public void BjCambio()
        {
            if (bjPanel == null || g == null || !g.BjOpen) return;
            bjVistaTxt.text = g.BjArriba ? "ver sentado" : "ver de arriba";
            var b = g.Bj; var S = g.S;
            string momento = BjMomento();
            string key = momento + "|" + b.Activa + "|" + b.Manos.Count + "|" + g.BjArmada + "|" + g.BjUltima + "|" + (int)(S.money / 5);
            if (key != bjKey)
            {
                bjKey = key; bjAcciones.Clear();
                switch (momento)
                {
                    case "apuesta": AccionesApuesta(); break;
                    case "seguro": AccionesSeguro(); break;
                    case "juega": AccionesJuega(); break;
                    default: bjExplica.text = momento == "gordo" ? "Juega el Gordo" : "El Gordo cobra y paga"; break;
                }
            }
            BjResultado();
        }

        string BjMomento()
        {
            var b = g.Bj;
            if (b.Fase == FaseBJ.Seguro) return "seguro";
            if (b.Fase == FaseBJ.Juega) return "juega";
            if (b.Fase == FaseBJ.Gordo || (b.Fase == FaseBJ.Fin && !g.BjResultadoALaVista)) return "gordo";
            return g.BjListo ? "apuesta" : "cobra";
        }

        void AccionesApuesta()
        {
            var S = g.S; float armada = g.BjArmada;
            bjExplica.text = armada > 0 ? $"En el círculo: {Economy.Money(armada)}" : "Poné fichas en el círculo";
            var fichas = new VisualElement(); fichas.AddToClassList("bj-fichas"); bjAcciones.Add(fichas);
            for (int i = Fichas.PrimeraApostable; i < Fichas.Valores.Length; i++)
            {
                int f = i;
                var btn = new Button(() => g.BjFicha(f)) { text = "" }; btn.focusable = false;
                btn.AddToClassList("bj-ficha"); btn.AddToClassList(FichaClase[f]);
                btn.Add(L("bj-ficha-valor", FichaCorta(Fichas.Valores[f])));
                btn.Add(Key((f - Fichas.PrimeraApostable + 1).ToString()));
                btn.SetEnabled(Fichas.PuedeSumar(armada, f, S.money));
                fichas.Add(btn);
            }
            var fila = new VisualElement(); fila.AddToClassList("bj-fila"); bjAcciones.Add(fila);
            float a = armada > 0 ? armada : g.BjUltima;
            string txt = armada > 0 ? "Repartir" : g.BjUltima > 0 ? $"Repetir {Economy.Money(g.BjUltima)}" : "Repartir";
            fila.Add(Accion("Espacio", txt, () => g.BjRepartir(), a >= Blackjack.Minimo && S.money >= a, true));
            fila.Add(Accion("Borrar", "Sacar las fichas", () => g.BjBorrar(), armada > 0, false));
            if (S.money < Blackjack.Minimo && armada <= 0) bjExplica.text = "Con menos de $10 el Gordo no te reparte.";
        }

        void AccionesSeguro()
        {
            var b = g.Bj;
            if (b.PagoParejo)
            {
                bjExplica.text = "Tenés blackjack y el Gordo muestra un As.";
                var fila = new VisualElement(); fila.AddToClassList("bj-fila"); bjAcciones.Add(fila);
                fila.Add(Accion("1", $"Cobrar parejo {Economy.Money(b.Manos[0].Apuesta * 2)}", () => g.BjSeguro(true), true, true));
                fila.Add(Accion("2", "Seguir por el 3 a 2", () => g.BjSeguro(false), true, false));
            }
            else
            {
                bjExplica.text = "El Gordo muestra un As. ¿Seguro contra su blackjack?";
                var fila = new VisualElement(); fila.AddToClassList("bj-fila"); bjAcciones.Add(fila);
                fila.Add(Accion("1", $"Asegurar {Economy.Money(b.CostoSeguro)}", () => g.BjSeguro(true), b.PuedeAsegurar(g.S), false));
                fila.Add(Accion("2", "No, gracias", () => g.BjSeguro(false), true, true));
            }
        }

        void AccionesJuega()
        {
            var b = g.Bj; var S = g.S; var m = b.ManoActiva;
            bjExplica.text = b.Manos.Count > 1 ? $"Mano {b.Activa + 1} de {b.Manos.Count}: {MesaBJ.Puntos(m.Cartas, false)}" : $"Tenés {MesaBJ.Puntos(m.Cartas, false)}";
            var fila = new VisualElement(); fila.AddToClassList("bj-fila"); fila.AddToClassList("bj-fila--juega"); bjAcciones.Add(fila);
            fila.Add(Accion("1", "Pedir", () => g.BjPedir(), true, true));
            fila.Add(Accion("2", "Plantarse", () => g.BjPlantarse(), true, false));
            fila.Add(Accion("3", "Doblar", () => g.BjDoblar(), b.PuedeDoblar(S), false));
            fila.Add(Accion("4", "Separar", () => g.BjSeparar(), b.PuedeSeparar(S), false));
            fila.Add(Accion("5", "Rendirse", () => g.BjRendirse(), b.PuedeRendirse, false));
        }

        Button Accion(string tecla, string texto, System.Action alClic, bool puede, bool principal)
        {
            var btn = new Button(alClic) { text = "" }; btn.focusable = false;
            btn.AddToClassList("modo"); btn.AddToClassList("bj-accion");
            if (principal) btn.AddToClassList("is-on");
            btn.Add(Key(tecla)); btn.Add(L("modo-nombre", texto));
            btn.SetEnabled(puede);
            return btn;
        }

        static string FichaCorta(float v) => v >= 1000 ? "$" + Economy.Num(v / 1000, 0) + " mil" : "$" + Economy.Num(v, 0);

        void BjResultado()
        {
            var b = g.Bj; var S = g.S;
            bjResNeto.EnableInClassList("is-gana", false); bjResNeto.EnableInClassList("is-pierde", false);
            bjResNeto.style.display = DisplayStyle.None;
            if (g.BjResultadoALaVista && b.Manos.Count > 0)
            {
                float neto = b.Pago - b.Puesto;
                bjResTitulo.text = b.PagoSeguro > 0 && neto >= 0 && Blackjack.Paga(b.Resultado) < 1 ? "Te salvó el seguro" : Blackjack.Titulo(b.Resultado);
                bjResTexto.text = $"Vos {Resumen(b)} · Gordo {(b.PuntosGordo > 21 ? b.PuntosGordo + ", se pasó" : MesaBJ.Puntos(b.Gordo, Blackjack.EsBlackjack(b.Gordo), true))}";
                if (b.Seguro > 0) bjResTexto.text += b.PagoSeguro > 0 ? " · el seguro pagó" : " · el seguro se perdió";
                bjResNeto.text = neto > 0 ? "+" + Economy.Money(neto) : neto < 0 ? "−" + Economy.Money(-neto) : "Sin cambio";
                if (neto != 0) bjResNeto.EnableInClassList(neto > 0 ? "is-gana" : "is-pierde", true);
                bjResNeto.style.display = DisplayStyle.Flex;
            }
            else if (b.EnMano || b.Fase == FaseBJ.Fin)
            {
                bjResTitulo.text = b.Fase == FaseBJ.Seguro ? "Seguro" : b.Fase == FaseBJ.Gordo || b.Fase == FaseBJ.Fin ? "Juega el Gordo" : "Tu mano";
                bjResTexto.text = $"En juego {Economy.Money(b.Puesto)}";
            }
            else { bjResTitulo.text = "Blackjack"; bjResTexto.text = "Seis mazos. Paga 3 a 2 y el Gordo se planta con 17."; }
            bjResCuenta.text = S.bj > 0 ? $"{S.bj} {(S.bj == 1 ? "mano" : "manos")} · {(S.bjNeto >= 0 ? "ganás" : "perdés")} {Economy.Money(Mathf.Abs(S.bjNeto))}" : "";
        }

        static string Resumen(Blackjack b)
        {
            if (b.Manos.Count == 1) { var m = b.Manos[0]; return m.Rendida ? "te rendiste" : MesaBJ.Puntos(m.Cartas, m.EsBlackjack); }
            var s = new System.Text.StringBuilder();
            foreach (var m in b.Manos) { if (s.Length > 0) s.Append(", "); s.Append(m.Puntos); }
            return s.ToString();
        }

        // Cada cuadro: las píldoras de la mesa y el panel (las fichas se habilitan según la plata, que puede subir con los peones).
        void BlackjackTick()
        {
            var v = g.casa ? g.casa.bj : null;
            bool ver = g.EnCasa && v && !g.Paused && !g.Fundiendo;
            var b = g.Bj; var cam = g.player.cam;
            int n = b.Manos.Count;
            for (int i = 0; i < bjManoTags.Count; i++)
            {
                var t = bjManoTags[i];
                if (!ver || i >= n || b.Manos[i].Cartas.Count == 0 || (v.Ocupada && b.Fase != FaseBJ.Gordo)) { t.style.display = DisplayStyle.None; continue; }
                var m = b.Manos[i];
                t.style.display = DisplayStyle.Flex;
                t.text = m.Rendida ? "Rendida" : MesaBJ.Puntos(m.Cartas, m.EsBlackjack);
                t.EnableInClassList("is-activa", b.Fase == FaseBJ.Juega && b.Activa == i && n > 1);
                bool fin = g.BjResultadoALaVista;
                t.EnableInClassList("is-gana", fin && Blackjack.Paga(m.Resultado) > 1);
                t.EnableInClassList("is-pierde", (fin && Blackjack.Paga(m.Resultado) < 1) || m.SePaso);
                Place(t, cam, v.PosMano(i, n, m.Cartas.Count), 1);
            }
            if (ver && b.Gordo.Count >= 2 && !(v.Ocupada && b.Fase != FaseBJ.Gordo))
            {
                bjGordoTag.style.display = DisplayStyle.Flex;
                bjGordoTag.text = b.Tapada ? Blackjack.ValorDe(b.Gordo[0]) == 11 ? "As" : Blackjack.ValorDe(b.Gordo[0]).ToString() : MesaBJ.Puntos(b.Gordo, Blackjack.EsBlackjack(b.Gordo), true);
                Place(bjGordoTag, cam, v.PosGordo, 1);
            }
            else bjGordoTag.style.display = DisplayStyle.None;
            float enCirculo = g.BjListo ? g.BjArmada : 0;
            if (ver && g.BjOpen && enCirculo > 0)
            {
                bjApuestaTag.style.display = DisplayStyle.Flex;
                bjApuestaTag.text = Economy.Money(enCirculo);
                Place(bjApuestaTag, cam, v.PosApuesta(0, 1) + Vector3.up * 0.05f, 1);
            }
            else bjApuestaTag.style.display = DisplayStyle.None;
            // sentado a la mesa, el subtítulo del Gordo va pegado arriba: abajo taparía el círculo y más abajo, su cara
            if (g.BjOpen) { BjCambio(); float h = root.layout.height; if (!float.IsNaN(h) && h > 0) say.style.bottom = h - 68; }
        }
    }
}
