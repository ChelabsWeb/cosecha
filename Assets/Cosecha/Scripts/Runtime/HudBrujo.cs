// La casa del Gordo en la interfaz (ROADMAP §8.10): el fundido de la puerta, las indicaciones de adentro, el panel
// chico de la mesa del brujo (abajo, para que se vea la mesa: modos, apuestas y el último resultado) y el número
// arriba de cada dado cuando quedan quietos.
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        VisualElement negro, brujoPanel, brujoApuestas, brujoNetoBox;
        Label brujoExplica, brujoChance, brujoResTitulo, brujoResDados, brujoResNeto, brujoResCuenta, brujoVistaTxt;
        readonly Button[] modoBtns = new Button[4];
        readonly System.Collections.Generic.List<Button> brujoBtns = new System.Collections.Generic.List<Button>();
        readonly float[] brujoMontos = new float[4];
        readonly Label[] dadoTags = new Label[3];
        string brujoApuestasKey; float brujoT; bool casaVista;

        void BuildBrujo(VisualElement r)
        {
            for (int i = 0; i < 3; i++)
            {
                var t = L("dado-tag", ""); if (i == 2) t.AddToClassList("dado-tag--brujo");
                t.style.display = DisplayStyle.None; root.Add(t); dadoTags[i] = t;
            }

            brujoPanel = new VisualElement(); brujoPanel.AddToClassList("brujo"); r.Add(brujoPanel);
            var modos = new VisualElement(); modos.AddToClassList("brujo-modos"); brujoPanel.Add(modos);
            for (int i = 0; i < 4; i++)
            {
                var m = (Modo)i;
                var b = new Button(() => g.ElegirModo(m)) { text = "" }; b.AddToClassList("modo"); b.focusable = false;
                b.Add(Key((i + 1).ToString())); b.Add(L("modo-nombre", Brujo.Nombre(m))); b.Add(L("modo-paga", "×" + Economy.Num(Brujo.Paga(m), 1)));
                modos.Add(b); modoBtns[i] = b;
            }

            var centro = new VisualElement(); centro.AddToClassList("brujo-centro"); brujoPanel.Add(centro);
            brujoExplica = L("brujo-explica", ""); centro.Add(brujoExplica);
            brujoChance = L("brujo-chance", ""); centro.Add(brujoChance);
            brujoApuestas = new VisualElement(); brujoApuestas.AddToClassList("brujo-apuestas"); centro.Add(brujoApuestas);
            var pie = new VisualElement(); pie.AddToClassList("brujo-pie"); pie.pickingMode = PickingMode.Ignore; centro.Add(pie);
            pie.Add(Key("Espacio")); pie.Add(L("brujo-pie-txt", "repetir"));
            pie.Add(Key("Tab")); brujoVistaTxt = L("brujo-pie-txt", "quedarte arriba"); pie.Add(brujoVistaTxt);
            pie.Add(Key("E")); pie.Add(L("brujo-pie-txt", "levantarte"));

            var res = new VisualElement(); res.AddToClassList("brujo-res"); res.pickingMode = PickingMode.Ignore; brujoPanel.Add(res);
            brujoResTitulo = L("brujo-res-titulo", ""); res.Add(brujoResTitulo);
            brujoResDados = L("brujo-res-dados", ""); res.Add(brujoResDados);
            brujoResNeto = L("brujo-res-neto", ""); res.Add(brujoResNeto);
            brujoResCuenta = L("brujo-res-cuenta", ""); res.Add(brujoResCuenta);
            brujoPanel.style.display = DisplayStyle.None;

            // el negro de la puerta, arriba de todo
            negro = new VisualElement(); negro.AddToClassList("negro"); negro.pickingMode = PickingMode.Ignore; r.Add(negro);
        }

        public void ShowBrujo(bool on)
        {
            if (brujoPanel == null) return;
            brujoPanel.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (on) { brujoApuestasKey = null; BrujoCambio(); }
        }

        public void CasaCambio()
        {
            promptKey = null;
            if (g.EnCasa && !casaVista) { casaVista = true; Toast("La casa del Gordo: dados con su primo, el brujo, y pasando el arco, blackjack con el Gordo.", 5); }
            foreach (var t in dadoTags) if (t != null) t.style.display = DisplayStyle.None;
        }

        // Modo elegido, apuestas y resultado: se llama al elegir, al tirar y cuando caen los dados.
        public void BrujoCambio()
        {
            if (brujoPanel == null || g == null) return;
            var S = g.S; var m = g.BrujoModo; bool rueda = g.BrujoRueda > 0;
            for (int i = 0; i < 4; i++) { modoBtns[i].EnableInClassList("is-on", (int)m == i); modoBtns[i].SetEnabled(!rueda); }
            brujoExplica.text = Brujo.Explica(m);
            brujoVistaTxt.text = g.BrujoArriba ? "vista sentada" : "quedarte arriba";
            brujoChance.text = $"Ganás {Mathf.RoundToInt((float)Brujo.Chance(m) * 100)} de cada 100 tiradas";
            ApuestasBrujo(true);

            var u = g.BrujoUltima;
            brujoResNeto.EnableInClassList("is-gana", false); brujoResNeto.EnableInClassList("is-pierde", false);
            if (rueda) { brujoResTitulo.text = "Rodando…"; brujoResDados.text = "Sale lo que quede arriba."; brujoResNeto.style.display = DisplayStyle.None; }
            else if (u.HasValue)
            {
                var t = u.Value;
                brujoResTitulo.text = t.Gano ? (t.Modo == Modo.TodoONada ? "¡Veinte natural!" : "Ganaste") : (t.Modo != Modo.TodoONada && t.Tuyo == t.Gordo ? "Empate: de la casa" : "Perdiste");
                brujoResDados.text = t.Modo == Modo.TodoONada ? $"Sacaste {t.A}" + (t.Gano ? "" : " · hacía falta 20")
                                   : Brujo.Dados(t.Modo) == 2 ? $"Vos {t.A} y {t.B}, cuenta el {t.Tuyo} · brujo {t.Gordo}"
                                   : $"Vos {t.A} · brujo {t.Gordo}";
                float neto = t.Pago - t.Apuesta;
                brujoResNeto.text = neto > 0 ? "+" + Economy.Money(neto) : "−" + Economy.Money(-neto);
                brujoResNeto.EnableInClassList(neto > 0 ? "is-gana" : "is-pierde", true);
                brujoResNeto.style.display = DisplayStyle.Flex;
            }
            else { brujoResTitulo.text = "Tu turno"; brujoResDados.text = "Elegí cuánto ponés y tirás."; brujoResNeto.style.display = DisplayStyle.None; }
            brujoResCuenta.text = S.brujo > 0 ? $"{S.brujo} {(S.brujo == 1 ? "tirada" : "tiradas")} · {(S.brujoNeto >= 0 ? "ganás" : "perdés")} {Economy.Money(Mathf.Abs(S.brujoNeto))}" : "";
        }

        // Los botones de apuesta se rehacen solo si cambió lo que te alcanza.
        void ApuestasBrujo(bool forzar)
        {
            var S = g.S; int n = Timba.Apuestas(S, brujoMontos);
            string key = n.ToString(); for (int i = 0; i < n; i++) key += "|" + brujoMontos[i];
            bool rueda = g.BrujoRueda > 0;
            if (key != brujoApuestasKey || forzar)
            {
                brujoApuestasKey = key; brujoApuestas.Clear(); brujoBtns.Clear();
                for (int i = 0; i < n; i++)
                {
                    float a = brujoMontos[i];
                    var b = Btn(Economy.Money(a), () => g.BrujoTirar(a), "apuesta");
                    b.style.minWidth = Mathf.Max(86, 36 + 14 * b.text.Length);   // el botón no se ensancha solo con el texto («$30.014»)
                    b.EnableInClassList("is-ultima", Mathf.Approximately(a, g.BrujoApuesta));
                    brujoApuestas.Add(b); brujoBtns.Add(b);
                }
                if (n == 0) brujoApuestas.Add(L("brujo-chance", "Con menos de $10 el brujo no te deja jugar."));
            }
            foreach (var b in brujoBtns) b.SetEnabled(!rueda);
        }

        // Cada cuadro: el negro de la puerta y, adentro, los números arriba de los dados quietos.
        void CasaTick(float dt)
        {
            if (negro != null) { float k = g.Negro; negro.style.opacity = k; negro.style.display = k > 0.001f ? DisplayStyle.Flex : DisplayStyle.None; }
            if (g.BrujoOpen && (brujoT -= dt) <= 0) { brujoT = 0.25f; ApuestasBrujo(false); }
            var casa = g.casa;
            bool mostrar = g.EnCasa && casa && g.BrujoUltima.HasValue && g.BrujoRueda <= 0 && !g.Paused;
            var u = g.BrujoUltima; var cam = g.player.cam;
            int fuera = mostrar ? Casa.Descartado(u.Value.Modo, u.Value.A, u.Value.B) : -1;
            for (int i = 0; i < 3; i++)
            {
                var t = dadoTags[i]; if (t == null) continue;
                if (!mostrar || !casa.DadoVisible(i) || !casa.DadoQuieto(i)) { t.style.display = DisplayStyle.None; continue; }
                t.style.display = DisplayStyle.Flex;
                t.text = casa.DadoNum(i).ToString();
                bool cuenta = i == 2 || i != fuera;
                bool gana = cuenta && (i == 2 ? !u.Value.Gano : u.Value.Gano);
                t.EnableInClassList("is-gana", gana);
                // la etiqueta va «arriba» del dado en la pantalla, así tampoco lo tapa en la vista de arriba
                Place(t, cam, casa.DadoPos(i) + cam.transform.up * (casa.DadoRadio * 1.3f + 0.012f), cuenta ? 1f : 0.45f);
            }
            // el subtítulo del Gordo no puede quedar abajo del panel de la mesa
            if (g.BrujoOpen) say.style.bottom = 260;
        }
    }
}
