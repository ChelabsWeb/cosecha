// HUD con UI Toolkit armado por código: plata (con jugo al cobrar), tanque por raza, anillo de progreso, avisos,
// textos flotantes, anillos de rebrote sobre las plantas, pausa y tienda del mostrador con el Gordo.
// Los componentes (panel de cuero, X, tecla, fila de compra) siguen el sistema de diseño (UI_DESIGN.md).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class Hud : MonoBehaviour
    {
        public StyleSheet style;
        Game g;
        VisualElement root, bagTrack, cross, toasts, pauseScrim, pauseClose, shop, shopList, promptBox;
        Label money, bagLabel, bagFull, shopMoney, pauseTitle, gordoText;
        readonly List<VisualElement> bagSegs = new List<VisualElement>();
        float shownMoney = -1, cobroT;                 // plata que rueda hacia la real; latido al cobrar
        const float Cobro = 0.24f;                     // t-festejo
        string boughtName; float boughtT;              // lo último que compraste, para que el Gordo lo comente
        Button go, reset;
        bool resetArmed;
        string promptKey;
        float shopTick;
        readonly List<(Label l, Vector3 w, float t)> floats = new List<(Label, Vector3, float)>();
        readonly List<(Label l, float t)> toastList = new List<(Label, float)>();
        readonly List<ItemRow> rows = new List<ItemRow>();

        sealed class ItemRow { public string key, name; public VisualElement el; public Button buy; public Label need; }
        Pestana tab = Pestana.Herramientas;
        ScrollView shopScroll;
        readonly List<Button> tabButtons = new List<Button>();
        readonly List<Label> tabCounts = new List<Label>();

        public void Bind(Game game)
        {
            g = game;
            var doc = GetComponent<UIDocument>();
            var r = doc.rootVisualElement; r.Clear();
            if (style) r.styleSheets.Add(style);
            root = new VisualElement(); root.AddToClassList("root"); root.pickingMode = PickingMode.Ignore; r.Add(root);

            money = L("money", "$0"); root.Add(money);
            var bag = new VisualElement(); bag.AddToClassList("bag"); root.Add(bag);
            bagLabel = L("bag-label", "Bolso 0/10"); bag.Add(bagLabel);
            bagTrack = new VisualElement(); bagTrack.AddToClassList("bag-track"); bag.Add(bagTrack);
            bagFull = L("bag-full", "Lleno"); bag.Add(bagFull);
            pegueBox = new VisualElement(); pegueBox.AddToClassList("pegue"); pegueBox.pickingMode = PickingMode.Ignore; root.Add(pegueBox);
            pegueText = L("pegue-text", ""); pegueBox.Add(pegueText);
            var pk = new VisualElement(); pk.AddToClassList("pegue-key"); pk.pickingMode = PickingMode.Ignore; pegueBox.Add(pk);
            pk.Add(Key("G")); pegueKeyText = L("pegue-key-text", "cortar"); pk.Add(pegueKeyText);
            pegueTirar = new VisualElement(); pegueTirar.AddToClassList("pegue-key"); pegueTirar.pickingMode = PickingMode.Ignore; pegueBox.Add(pegueTirar);
            pegueTirar.Add(Key("Clic")); pegueTirar.Add(L("pegue-key-text", "tirar"));

            cross = new VisualElement(); cross.AddToClassList("cross"); cross.pickingMode = PickingMode.Ignore;
            cross.generateVisualContent += DrawCross; root.Add(cross);
            promptBox = new VisualElement(); promptBox.AddToClassList("prompt"); promptBox.pickingMode = PickingMode.Ignore; root.Add(promptBox);
            toasts = new VisualElement(); toasts.AddToClassList("toasts"); toasts.pickingMode = PickingMode.Ignore; root.Add(toasts);
            rings = new VisualElement(); rings.pickingMode = PickingMode.Ignore; rings.style.position = Position.Absolute;
            rings.style.left = 0; rings.style.top = 0; rings.style.right = 0; rings.style.bottom = 0; root.Insert(0, rings);

            // lo que dice el Gordo
            bubble = new VisualElement(); bubble.AddToClassList("speech"); bubble.pickingMode = PickingMode.Ignore; root.Add(bubble);
            bubbleText = L("speech-text", ""); bubble.Add(bubbleText);
            bubble.Add(L("etiqueta", "Gordo"));
            var tail = new VisualElement(); tail.AddToClassList("speech-tail"); tail.pickingMode = PickingMode.Ignore; bubble.Add(tail);
            say = new VisualElement(); say.AddToClassList("say"); say.pickingMode = PickingMode.Ignore; root.Add(say);
            var pill = new VisualElement(); pill.AddToClassList("say-pill"); pill.pickingMode = PickingMode.Ignore; say.Add(pill);
            pill.Add(L("say-name", "Gordo")); sayText = L("say-text", ""); pill.Add(sayText);
            bubble.style.opacity = 0; say.style.opacity = 0;

            BuildPause(r);
            BuildShop(r);
            BuildNuevaRaza(r);
        }

        // ───────── componentes ─────────

        static Label L(string cls, string text) { var l = new Label(text); l.AddToClassList(cls); l.pickingMode = PickingMode.Ignore; return l; }

        // Una tecla dibujada como tecla: Esc, E, Clic der.
        static VisualElement Key(string text)
        {
            var k = new VisualElement(); k.AddToClassList("key"); k.pickingMode = PickingMode.Ignore;
            if (text.Length > 1) k.AddToClassList("key--wide");
            k.Add(L("key-label", text));
            return k;
        }

        // Tapa de cuero verde cosida con título y, si hay onClose, la X redonda en la esquina.
        // El degradé y el grano vienen de Cuero.png; la costura punteada se dibuja acá (USS no tiene bordes punteados).
        static VisualElement Panel(string cls, string title, System.Action onClose, out Label titleLabel, out VisualElement head, out VisualElement body, out VisualElement foot, out VisualElement close)
        {
            var p = new VisualElement(); p.AddToClassList("panel"); p.AddToClassList(cls);
            var st = new VisualElement(); st.AddToClassList("stitch"); st.pickingMode = PickingMode.Ignore;
            st.generateVisualContent += ctx => Stitch(ctx, 18f); p.Add(st);
            head = new VisualElement(); head.AddToClassList("panel-head"); p.Add(head);
            titleLabel = L("panel-title", title); head.Add(titleLabel);
            body = new VisualElement(); body.AddToClassList("panel-body"); p.Add(body);
            foot = new VisualElement(); foot.AddToClassList("panel-foot"); p.Add(foot);
            foot.generateVisualContent += Seam;
            close = null;
            if (onClose != null) { close = CloseButton(onClose); p.Add(close); }
            return p;
        }

        static readonly Color Costura = new Color(1f, 0.839f, 0.886f, 0.55f);

        // Costura punteada a lo largo de un rectángulo redondeado: trazos de 6 px cada 11 px.
        static void Stitch(MeshGenerationContext ctx, float r)
        {
            var rc = ctx.visualElement.contentRect; if (rc.width < 2 * r || rc.height < 2 * r) return;
            var p = ctx.painter2D; p.lineWidth = 2f; p.lineCap = LineCap.Butt; p.strokeColor = Costura;
            float w = rc.width, h = rc.height, sx = w - 2 * r, sy = h - 2 * r, arc = Mathf.PI * r / 2f;
            float total = 2 * sx + 2 * sy + 4 * arc;
            Vector2 At(float s)
            {
                s = Mathf.Repeat(s, total);
                if (s < sx) return new Vector2(r + s, 0); s -= sx;
                if (s < arc) { float a = -90 + 90 * s / arc; return Arc(w - r, r, a); } s -= arc;
                if (s < sy) return new Vector2(w, r + s); s -= sy;
                if (s < arc) { float a = 90 * s / arc; return Arc(w - r, h - r, a); } s -= arc;
                if (s < sx) return new Vector2(w - r - s, h); s -= sx;
                if (s < arc) { float a = 90 + 90 * s / arc; return Arc(r, h - r, a); } s -= arc;
                if (s < sy) return new Vector2(0, h - r - s); s -= sy;
                { float a = 180 + 90 * s / arc; return Arc(r, r, a); }
            }
            Vector2 Arc(float cx, float cy, float deg) { float t = deg * Mathf.Deg2Rad; return new Vector2(cx + Mathf.Cos(t) * r, cy + Mathf.Sin(t) * r); }
            const float dash = 6f, step = 11f;
            int n = Mathf.Max(1, Mathf.RoundToInt(total / step)); float k = total / n;
            for (int i = 0; i < n; i++)
            {
                float s0 = i * k;
                p.BeginPath(); p.MoveTo(At(s0));
                for (float d = 2f; d < dash; d += 2f) p.LineTo(At(s0 + d));
                p.LineTo(At(s0 + dash)); p.Stroke();
            }
        }

        // La costura recta arriba del pie del panel.
        static void Seam(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D; p.lineWidth = 2f; p.strokeColor = Costura;
            float x0 = 0, x1 = ctx.visualElement.layout.width, y = 1;      // el origen es la esquina del elemento, no del contenido
            for (float x = x0; x < x1; x += 11f) { p.BeginPath(); p.MoveTo(new Vector2(x, y)); p.LineTo(new Vector2(Mathf.Min(x + 6f, x1), y)); p.Stroke(); }
        }

        static Button CloseButton(System.Action onClick)
        {
            var b = new Button(onClick) { text = "", tooltip = "Cerrar (Esc)" }; b.AddToClassList("close");
            b.focusable = false;
            var glyph = new VisualElement(); glyph.AddToClassList("close-glyph"); glyph.pickingMode = PickingMode.Ignore;
            glyph.generateVisualContent += ctx =>
            {
                var rc = ctx.visualElement.contentRect; var c = rc.center; float h = 9f;
                var p = ctx.painter2D; p.lineWidth = 4.5f; p.lineCap = LineCap.Round; p.strokeColor = new Color(1f, 0.965f, 0.886f);
                p.BeginPath(); p.MoveTo(c + new Vector2(-h, -h)); p.LineTo(c + new Vector2(h, h)); p.Stroke();
                p.BeginPath(); p.MoveTo(c + new Vector2(h, -h)); p.LineTo(c + new Vector2(-h, h)); p.Stroke();
            };
            b.Add(glyph);
            return b;
        }

        static VisualElement Control(string text, params string[] keys)
        {
            var c = new VisualElement(); c.AddToClassList("control"); c.pickingMode = PickingMode.Ignore;
            foreach (var k in keys) c.Add(Key(k));
            c.Add(L("control-text", text));
            return c;
        }

        static Button Btn(string text, System.Action onClick, params string[] cls)
        {
            var b = new Button(onClick) { text = text }; b.AddToClassList("btn"); b.focusable = false;
            foreach (var c in cls) b.AddToClassList(c);
            return b;
        }

        // ───────── pausa ─────────

        void BuildPause(VisualElement r)
        {
            pauseScrim = new VisualElement(); pauseScrim.AddToClassList("scrim"); r.Add(pauseScrim);
            var p = Panel("pause", "Cosecha", () => g.SetPaused(false), out pauseTitle, out _, out var body, out var foot, out pauseClose);
            pauseScrim.Add(p);
            body.Add(L("pause-sub", "Te endeudaste con el club. El Gordo dice que la deuda se paga cosechando."));
            var controls = new VisualElement(); controls.AddToClassList("controls"); body.Add(controls);
            controls.Add(Control("Caminar", "W", "A", "S", "D"));
            controls.Add(Control("Mirar", "Mouse"));
            controls.Add(Control("Cosechar", "Clic izq."));
            controls.Add(Control("Tirar a la tolva", "Clic der."));
            controls.Add(Control("Mostrador", "E"));
            controls.Add(Control("Pausa", "Esc"));
            controls.Add(Control("Saltar", "Espacio"));
            controls.Add(Control("Fumar", "G"));
            controls.Add(Control("Sonido", "M"));
            controls.Add(Control("Otro tema", "N"));   // provisorio: mientras se elige la música
            go = Btn("Jugar", () => g.SetPaused(false)); foot.Add(go);
            reset = Btn("Empezar de cero", OnReset, "btn--ghost"); foot.Add(reset);
        }

        // Borrar la partida pide un segundo clic: el primero arma el botón por 3 s.
        void OnReset()
        {
            if (!resetArmed)
            {
                resetArmed = true; reset.text = "Tocá de nuevo para borrar todo"; reset.AddToClassList("is-armed");
                reset.schedule.Execute(DisarmReset).ExecuteLater(3000);
                return;
            }
            DisarmReset();
            g.ResetGame();
            g.SetPaused(false);
            Toast("Partida nueva. La deuda sigue ahí.", 3);
        }

        void DisarmReset()
        {
            resetArmed = false;
            if (reset == null) return;
            reset.text = "Empezar de cero"; reset.RemoveFromClassList("is-armed");
        }

        public void ShowPause(bool p)
        {
            if (pauseScrim == null) return;
            pauseScrim.style.display = p ? DisplayStyle.Flex : DisplayStyle.None;
            bool started = g != null && g.S.time > 0;
            go.text = started ? "Seguir" : "Jugar";
            pauseTitle.text = started ? "En pausa" : "Cosecha";
            pauseClose.style.display = started ? DisplayStyle.Flex : DisplayStyle.None;
            if (!p) DisarmReset();
        }

        // ───────── mostrador ─────────

        void BuildShop(VisualElement r)
        {
            shop = Panel("shop", "Mostrador", () => g.OpenShop(false), out _, out var head, out var body, out var foot, out _);
            shop.style.display = DisplayStyle.None; r.Add(shop);
            shopMoney = L("shop-money", "$0"); head.Add(shopMoney);
            // el Gordo atiende: retrato y una frase que cambia según lo que tenés (de Stardew)
            var gordo = new VisualElement(); gordo.AddToClassList("gordo"); gordo.pickingMode = PickingMode.Ignore; body.Add(gordo);
            var pic = new VisualElement(); pic.AddToClassList("gordo-pic"); pic.pickingMode = PickingMode.Ignore; gordo.Add(pic);
            var dice = new VisualElement(); dice.AddToClassList("gordo-dice"); dice.pickingMode = PickingMode.Ignore; gordo.Add(dice);
            var cola = new VisualElement(); cola.AddToClassList("gordo-cola"); cola.pickingMode = PickingMode.Ignore; dice.Add(cola);
            gordoText = L("gordo-text", ""); dice.Add(gordoText);
            dice.Add(L("etiqueta", "Gordo"));
            // pestañas: Herramientas · Razas · Venta, con un contador de lo que te alcanza
            var tabs = new VisualElement(); tabs.AddToClassList("tabs"); body.Add(tabs);
            for (int i = 0; i < Tienda.Pestanas; i++)
            {
                var p = (Pestana)i;
                var b = new Button(() => SetTab(p)) { text = "" }; b.AddToClassList("tab"); b.focusable = false; tabs.Add(b);
                b.Add(L("tab-label", Tienda.Titulos[i]));
                var n = L("tab-count", ""); b.Add(n);
                tabButtons.Add(b); tabCounts.Add(n);
            }
            var sv = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, mouseWheelScrollSize = 90 }; sv.style.flexGrow = 1; body.Add(sv);
            shopScroll = sv; shopList = sv.contentContainer;
            foot.Add(Key("Tab")); foot.Add(L("foot-text", "pestaña"));
            var gap = new VisualElement(); gap.style.width = 28; foot.Add(gap);
            foot.Add(Key("E")); foot.Add(Key("Esc")); foot.Add(L("foot-text", "cerrar"));
        }

        public void ShowShop(bool open)
        {
            if (shop == null) return;
            bool was = shop.style.display == DisplayStyle.Flex;
            shop.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            if (open && !was) RefreshShop();
        }

        public Pestana Tab => tab;
        public void SetTab(Pestana p)
        {
            if (tab == p) return;
            tab = p; RefreshShop();
            if (shopScroll != null) shopScroll.scrollOffset = Vector2.zero;
        }
        public void NextTab(bool atras) => SetTab(Tienda.Siguiente(tab, atras, g?.S));

        public void RefreshShop()
        {
            if (shopList == null || g == null) return;
            shopList.Clear(); rows.Clear();
            for (int i = 0; i < tabButtons.Count; i++) tabButtons[i].EnableInClassList("is-on", (int)tab == i);
            var S = g.S;
            switch (tab)
            {
                case Pestana.Herramientas:
                    var claves = Tienda.Claves(S, Pestana.Herramientas);
                    Section("Herramientas", claves.FindAll(k => System.Array.IndexOf(Economy.HerrOrder, k) >= 0));
                    Section("La chacra", claves.FindAll(k => System.Array.IndexOf(Economy.HerrOrder, k) < 0));
                    break;
                case Pestana.Razas:
                    for (int c = 0; c < Razas.Count; c++) RazaRow(c);
                    break;
                case Pestana.Venta:
                    VentaTab();
                    break;
                default:
                    TimbaTab();
                    break;
            }
            for (int i = 0; i < tabButtons.Count; i++) tabButtons[i].style.display = Tienda.Visible(S, (Pestana)i) ? DisplayStyle.Flex : DisplayStyle.None;
            UpdateShop();
        }

        VisualElement Row(string name, string desc, out VisualElement tx)
        {
            var row = new VisualElement(); row.AddToClassList("item");
            tx = new VisualElement(); tx.AddToClassList("item-text"); row.Add(tx);
            var top = new VisualElement(); top.AddToClassList("item-top"); tx.Add(top);
            top.Add(L("item-name", name));
            tx.Add(L("item-desc", desc));
            return row;
        }

        void Section(string title, List<string> keys)
        {
            if (keys.Count == 0) return;
            shopList.Add(L("section", title));
            foreach (var k in keys)
            {
                var up = Economy.Up(k); var tool = Economy.Tool(k);
                g.CanBuy(k, out _, out string blocked);
                bool max = blocked == "Al máximo", locked = blocked != null && !max;
                string name = Tienda.Nombre(k, g.S);
                var row = Row(name, locked ? blocked : tool != null ? tool.Desc : Economy.Effect(g.S, k), out var tx);
                row.EnableInClassList("is-max", max); row.EnableInClassList("is-locked", locked);
                if (up != null)
                {
                    var pips = new VisualElement(); pips.AddToClassList("pips"); tx[0].Add(pips);
                    for (int i = 0; i < up.Max; i++) { var pip = new VisualElement(); pip.AddToClassList("pip"); pip.EnableInClassList("pip--on", i < g.S.Lv(k)); pips.Add(pip); }
                }
                AddBuy(row, tx, k, name, max ? "Completo" : locked ? "Bloqueado" : null);
            }
        }

        // Precio con botón, o la etiqueta si no se puede comprar; la fila queda registrada para actualizarse sola.
        void AddBuy(VisualElement row, VisualElement tx, string k, string name, string tag)
        {
            var need = L("item-need", ""); tx.Add(need);
            var item = new ItemRow { key = k, name = name, el = row, need = need };
            if (tag != null) row.Add(L("item-tag", tag));
            else { item.buy = Btn("", () => { if (g.Buy(k)) { boughtName = name; boughtT = 4f; } }, "btn--small"); row.Add(item.buy); }
            rows.Add(item); shopList.Add(row);
        }

        // Foto redonda del cogollo con el aro del color de la raza (FichaRaza del sistema de diseño).
        static VisualElement RazaPic(int c, float size, float aro, float borde, bool apagada = false)
        {
            var ring = new VisualElement(); ring.AddToClassList("raza-ring"); ring.pickingMode = PickingMode.Ignore;
            float outer = size + 2 * aro;
            ring.style.width = outer; ring.style.height = outer;
            ring.style.borderTopLeftRadius = ring.style.borderTopRightRadius = ring.style.borderBottomLeftRadius = ring.style.borderBottomRightRadius = outer / 2;
            ring.style.paddingLeft = ring.style.paddingRight = ring.style.paddingTop = ring.style.paddingBottom = aro;
            ring.style.backgroundColor = apagada ? new Color(0, 0, 0, 0) : Razas.Hex(Razas.Cuerpo[c]);
            var pic = new VisualElement(); pic.AddToClassList("raza-pic"); pic.AddToClassList("raza-pic--" + Razas.Keys[c]); pic.pickingMode = PickingMode.Ignore;
            pic.style.borderLeftWidth = pic.style.borderRightWidth = pic.style.borderTopWidth = pic.style.borderBottomWidth = borde;
            pic.style.borderTopLeftRadius = pic.style.borderTopRightRadius = pic.style.borderBottomLeftRadius = pic.style.borderBottomRightRadius = size / 2;
            if (apagada) { pic.style.unityBackgroundImageTintColor = new Color(0.5f, 0.47f, 0.44f); pic.style.opacity = 0.85f; }
            ring.Add(pic);
            return ring;
        }

        void RazaRow(int c)
        {
            var S = g.S; var est = Tienda.Raza(S, c);
            string k = Economy.KeyCorral(c), name = Razas.Nombres[c];
            string desc = est == EstadoRaza.Bloqueada ? "Primero abrí " + Razas.Nombres[c - 1]
                : $"Cogollo {Economy.Money(Economy.Valor[c])} · rebrota en {Economy.Num(Economy.Rebrote(S, c), 0)} s";
            var row = Row(name, desc, out var tx);
            row.AddToClassList("item--raza");
            row.EnableInClassList("is-max", est == EstadoRaza.Abierta); row.EnableInClassList("is-locked", est == EstadoRaza.Bloqueada);
            row.Insert(0, RazaPic(c, 56, 4, 3, est == EstadoRaza.Bloqueada));
            AddBuy(row, tx, k, name, est == EstadoRaza.Abierta ? "Abierta" : est == EstadoRaza.Bloqueada ? "Bloqueada" : null);
        }

        static string ConArticulo(string escalon) => (escalon == "Bolsita" ? "la " : "el ") + escalon.ToLowerInvariant();

        void VentaTab()
        {
            var S = g.S;
            shopList.Add(L("section", "Venta por mayor"));
            var card = new VisualElement(); card.AddToClassList("tarjeta"); card.AddToClassList("ladder-card"); shopList.Add(card);
            var ladder = new VisualElement(); ladder.AddToClassList("ladder"); card.Add(ladder);
            int nEsc = Economy.Mayor.Length;
            for (int i = 1; i < nEsc; i++)            // las líneas van primero para quedar detrás de los círculos
            {
                var line = new VisualElement(); line.AddToClassList("step-line"); line.pickingMode = PickingMode.Ignore;
                line.style.left = Length.Percent((i - 0.5f) * 100f / nEsc); line.style.width = Length.Percent(100f / nEsc);
                line.EnableInClassList("on", Tienda.Escalon(S, i) <= EstadoEscalon.Actual);
                ladder.Add(line);
            }
            for (int i = 0; i < nEsc; i++)
            {
                var e = Economy.Mayor[i]; var est = Tienda.Escalon(S, i);
                var step = new VisualElement(); step.AddToClassList("step"); step.pickingMode = PickingMode.Ignore; ladder.Add(step);
                string cls = est == EstadoEscalon.Hecho ? "done" : est == EstadoEscalon.Actual ? "cur" : est == EstadoEscalon.Bloqueado ? "locked" : "next";
                step.AddToClassList(cls);
                var dot = new VisualElement(); dot.AddToClassList("step-dot"); dot.pickingMode = PickingMode.Ignore; step.Add(dot);
                dot.Add(L("step-n", Economy.Num(e.Junta, 0)));
                step.Add(L("step-name", e.Nombre));
                step.Add(L("step-sub", est <= EstadoEscalon.Actual ? "×" + Economy.Num(e.Mult, 1) : est == EstadoEscalon.Siguiente ? Economy.Money(e.Costo) : "Bloqueado"));
            }
            if (S.mayor + 1 >= Economy.Mayor.Length) { shopList.Add(L("section", "Ya vendés por frasco: el escalón más alto")); return; }
            shopList.Add(L("section", "Siguiente escalón"));
            var n = Economy.Mayor[S.mayor + 1];
            var row = Row(n.Nombre, $"Tiros de {n.Junta} cogollos y todo vale ×{Economy.Num(n.Mult, 1)}", out var tx);
            AddBuy(row, tx, Economy.KeyMayor, n.Nombre, null);
            for (int i = S.mayor + 2; i < Economy.Mayor.Length; i++)
            {
                var locked = Row(Economy.Mayor[i].Nombre, "Primero comprá " + ConArticulo(Economy.Mayor[i - 1].Nombre), out var ltx);
                locked.AddToClassList("is-locked");
                locked.Add(L("item-tag", "Bloqueado"));
                shopList.Add(locked);
            }
        }

        // Precios y faltantes se actualizan solos mientras la tienda está abierta.
        void UpdateShop()
        {
            var S = g.S;
            shopMoney.text = Economy.Money(S.money);
            foreach (var row in rows)
            {
                if (row.buy == null) continue;
                bool ok = g.CanBuy(row.key, out float cost, out _);
                row.buy.text = Economy.Money(cost);
                row.buy.SetEnabled(ok);
                row.el.EnableInClassList("is-short", !ok);
                if (!ok) row.need.text = "Te faltan " + Economy.Money(cost - S.money);
            }
            for (int i = 0; i < tabCounts.Count; i++)
            {
                int n = (int)tab == i ? 0 : Tienda.Alcanzan(S, (Pestana)i);
                tabCounts[i].text = n.ToString();
                tabCounts[i].style.display = n > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }
            gordoText.text = GordoDice();
        }

        // Lo que dice el Gordo en el mostrador: lo último que compraste, el tanque lleno o lo próximo que te alcanza.
        string GordoDice()
        {
            var S = g.S;
            bool hay = Tienda.Proximo(S, out string nombre, out float costo);
            return HudLogic.GordoFrase(boughtT > 0 ? boughtName : null, S.bag, Economy.Capacity(S), S.money, hay ? nombre : null, costo);
        }

        // ───────── raza nueva: la única celebración ─────────
        VisualElement nuevaScrim, nuevaBody; Label nuevaNum, nuevaName; Label[] nuevaStats;

        void BuildNuevaRaza(VisualElement r)
        {
            nuevaScrim = new VisualElement(); nuevaScrim.AddToClassList("scrim"); nuevaScrim.AddToClassList("scrim--fuerte"); nuevaScrim.style.display = DisplayStyle.None; r.Add(nuevaScrim);
            var p = Panel("nueva", "", null, out _, out var head, out var body, out var foot, out _);
            head.style.display = DisplayStyle.None; nuevaScrim.Add(p);
            nuevaBody = body;
            nuevaNum = L("raza-num", ""); nuevaName = L("titulo-grande", "");
            body.Add(new VisualElement()); // lugar de la foto (se reemplaza en ShowNuevaRaza)
            body.Add(nuevaNum); body.Add(nuevaName);
            body.Add(L("body-text", "La tranquera de su corral ya está abierta."));
            var stats = new VisualElement(); stats.AddToClassList("stats"); body.Add(stats);
            nuevaStats = new Label[3];
            string[] subs = { "por cogollo", "en rebrotar", "plantas para arrancar" };
            for (int i = 0; i < 3; i++)
            {
                var st = new VisualElement(); st.AddToClassList("stat"); st.pickingMode = PickingMode.Ignore; stats.Add(st);
                nuevaStats[i] = L("stat-b", ""); st.Add(nuevaStats[i]); st.Add(L("stat-s", subs[i]));
            }
            foot.Add(Btn("Seguir", () => g.CloseNuevaRaza(), "btn--seguir"));
            var keys = new VisualElement(); keys.AddToClassList("nueva-keys"); keys.pickingMode = PickingMode.Ignore; foot.Add(keys);
            keys.Add(Key("Enter")); keys.Add(Key("Esc")); keys.Add(L("foot-text", "también siguen"));
        }

        public void ShowNuevaRaza(int c)
        {
            if (nuevaScrim == null) return;
            if (c < 0) { nuevaScrim.style.display = DisplayStyle.None; return; }
            var S = g.S;
            nuevaBody.RemoveAt(0); nuevaBody.Insert(0, RazaPic(c, 220, 12, 5));
            nuevaBody[0].AddToClassList("nueva-pic");
            nuevaNum.text = $"Raza nueva · {c + 1} de {Razas.Count}";
            nuevaName.text = Razas.Nombres[c];
            nuevaStats[0].text = Economy.Money(Economy.ValorCogollo(S, c));
            nuevaStats[1].text = Economy.Num(Economy.Rebrote(S, c), 0) + " s";
            nuevaStats[2].text = S.Plantas(c).ToString();
            nuevaScrim.style.display = DisplayStyle.Flex;
        }

        void SetPrompt(string key, string text)
        {
            string id = key + "|" + text;
            if (id == promptKey) return;
            promptKey = id; promptBox.Clear();
            if (string.IsNullOrEmpty(text)) return;
            var chip = new VisualElement(); chip.AddToClassList("prompt-chip"); chip.pickingMode = PickingMode.Ignore;
            if (!string.IsNullOrEmpty(key)) chip.Add(Key(key));
            chip.Add(L("prompt-text", text));
            promptBox.Add(chip);
        }

        // Frente al cartel de un corral: qué se compra ahí y cuánto sale.
        void CartelPrompt(int c)
        {
            var S = g.S; var k = Economy.OfertaCartel(S, c);
            if (k == null)
            {
                SetPrompt("", S.Plantas(c) >= Economy.PlantasMax ? $"{Razas.Nombres[c]} · corral lleno" : $"{Razas.Nombres[c]} · se abre después de {Razas.Nombres[c - 1]}");
                return;
            }
            Economy.CanBuy(S, k, out float cost, out _);
            string t = S.Plantas(c) > 0 ? $"Planta nueva ({S.Plantas(c) + 1} de {Economy.PlantasMax}) · {Economy.Money(cost)}" : $"{Economy.NombreCompra(k, S)} · {Economy.Money(cost)}";
            if (S.money < cost) t += $" · te faltan {Economy.Money(cost - S.money)}";
            SetPrompt("E", t);
        }

        public void Toast(string msg, float secs)
        {
            if (toasts == null) return;
            foreach (var t in toastList) if (t.l.text == msg) return;
            var l = L("toast", msg); toasts.Add(l); toastList.Add((l, secs));
            if (toastList.Count > 3) { toastList[0].l.RemoveFromHierarchy(); toastList.RemoveAt(0); }
        }

        VisualElement bubble, say; Label bubbleText, sayText;

        // ───────── timba ─────────
        VisualElement dado; Label dadoNum, timbaTitulo, timbaFrase, timbaNeto;
        readonly List<Button> apuestaBtns = new List<Button>();
        readonly float[] apuestas = new float[4];
        int dadoCara = 20; float dadoT, dadoGiro, dadoPunch; Jugada? ultima; float ultimoNeto;

        void TimbaTab()
        {
            var S = g.S;
            var card = new VisualElement(); card.AddToClassList("timba"); shopList.Add(card);
            dado = new VisualElement(); dado.AddToClassList("dado"); dado.pickingMode = PickingMode.Ignore;
            dado.generateVisualContent += DibujarDado; card.Add(dado);
            dadoNum = L("dado-num", dadoCara.ToString()); dado.Add(dadoNum);
            var txt = new VisualElement(); txt.AddToClassList("timba-txt"); card.Add(txt);
            timbaTitulo = L("timba-titulo", ultima.HasValue ? Timba.Titulo(ultima.Value) : "Un d20 contra el Gordo"); txt.Add(timbaTitulo);
            timbaFrase = L("timba-frase", ultima.HasValue ? Timba.Frase(ultima.Value, S.timba) : "Sacá 14 o más y te llevás el doble. Con 20, cinco veces lo que pusiste."); txt.Add(timbaFrase);
            timbaNeto = L("timba-neto", ""); txt.Add(timbaNeto);
            PintarResultado();

            shopList.Add(L("section", "Cuánto ponés"));
            var fila = new VisualElement(); fila.AddToClassList("apuestas"); shopList.Add(fila);
            apuestaBtns.Clear();
            int n = Timba.Apuestas(S, apuestas);
            for (int i = 0; i < n; i++)
            {
                float a = apuestas[i];
                var b = new Button(() => { if (g.Timbear(a)) { ultima = null; dadoGiro = 0; PintarResultado(); } }) { text = Economy.Money(a) };
                b.AddToClassList("btn"); b.AddToClassList("apuesta"); b.focusable = false; fila.Add(b); apuestaBtns.Add(b);
            }
            if (n == 0) fila.Add(L("body-text", "Con menos de $10 el Gordo no te deja jugar."));

            shopList.Add(L("section", "La tabla"));
            var tabla = new VisualElement(); tabla.AddToClassList("tabla"); shopList.Add(tabla);
            void Celda(string caras, string paga, string cls) { var c = new VisualElement(); c.AddToClassList("celda"); if (cls != null) c.AddToClassList(cls); c.Add(L("celda-caras", caras)); c.Add(L("celda-paga", paga)); tabla.Add(c); }
            Celda("1", "pifia", "is-pifia"); Celda("2 a 12", "perdés", null); Celda("13", "empate", null);
            Celda("14 a 18", "×2", "is-gana"); Celda("19", "×3", "is-gana"); Celda("20", "×5", "is-critico");
            if (S.timba > 0) shopList.Add(L("timba-cuenta", $"{S.timba} {(S.timba == 1 ? "tirada" : "tiradas")} · {(S.timbaNeto >= 0 ? "ganás" : "perdés")} {Economy.Money(Mathf.Abs(S.timbaNeto))} en total"));
        }

        void PintarResultado()
        {
            if (dado == null) return;
            foreach (var c in new[] { "is-pifia", "is-gana", "is-critico", "is-pierde" }) dado.RemoveFromClassList(c);
            if (ultima.HasValue)
            {
                var j = ultima.Value;
                dado.AddToClassList(j == Jugada.Pifia ? "is-pifia" : j == Jugada.Critico ? "is-critico" : j >= Jugada.Gana ? "is-gana" : "is-pierde");
                timbaNeto.text = ultimoNeto > 0 ? "+" + Economy.Money(ultimoNeto) : ultimoNeto < 0 ? "−" + Economy.Money(-ultimoNeto) : "Te devolvió lo tuyo";
                timbaNeto.EnableInClassList("is-gana", ultimoNeto > 0);
            }
            else timbaNeto.text = "";
            dado.MarkDirtyRepaint();
        }

        public void TimbaCae(Jugada j, float neto)
        {
            ultima = j; ultimoNeto = neto; dadoCara = g.TimbaDado; dadoPunch = 1;
            if (dadoNum != null) dadoNum.text = dadoCara.ToString();
            if (g.ShopOpen && tab == Pestana.Timba) RefreshShop();   // las apuestas cambian con la plata
        }

        void TimbaTick(float dt)
        {
            if (dado == null || dado.panel == null) return;
            bool gira = g.TimbaGira > 0;
            foreach (var b in apuestaBtns) b.SetEnabled(!gira);
            if (gira && ultima.HasValue) { ultima = null; PintarResultado(); }   // el resultado anterior se borra apenas tirás
            if (gira)
            {
                // gira rápido y frena: cada cara dura más que la anterior (el ritmo de Balatro)
                float k = 1 - g.TimbaGira / Timba.Rueda;
                dadoT -= dt;
                if (dadoT <= 0)
                {
                    dadoT = Mathf.Lerp(0.035f, 0.2f, k * k);
                    int c; do c = Random.Range(1, Timba.Caras + 1); while (c == dadoCara);
                    dadoCara = c; dadoNum.text = c.ToString(); g.sfx?.DadoTick(k);
                }
                dadoGiro += dt * Mathf.Lerp(900f, 60f, k);
                timbaTitulo.text = "Rodando…"; timbaFrase.text = "El Gordo no le saca los ojos de encima.";
            }
            else dadoGiro = Mathf.Lerp(dadoGiro, Mathf.Round(dadoGiro / 360f) * 360f, 1 - Mathf.Exp(-12 * dt));
            dadoPunch = Mathf.Max(0, dadoPunch - dt * 3.5f);
            float sc = 1 + 0.22f * Mathf.Sin(dadoPunch * Mathf.PI) * dadoPunch;
            dado.style.rotate = new Rotate(dadoGiro % 360f);
            dado.style.scale = new Scale(new Vector3(sc, sc, 1));
            dadoNum.style.rotate = new Rotate(-(dadoGiro % 360f));
        }

        // Un d20 visto de frente: hexágono con el triángulo de la cara de adelante y sus aristas.
        void DibujarDado(MeshGenerationContext ctx)
        {
            var r = dado.contentRect; if (r.width < 4) return;
            var p = ctx.painter2D; var c = r.center; float R = Mathf.Min(r.width, r.height) * 0.5f - 3;
            var hex = new Vector2[6]; for (int i = 0; i < 6; i++) { float a = Mathf.Deg2Rad * (90 + 60 * i); hex[i] = c + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * R; }
            var tri = new Vector2[3]; for (int i = 0; i < 3; i++) { float a = Mathf.Deg2Rad * (90 + 120 * i); tri[i] = c + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * R * 0.56f; }
            Color cara = dado.ClassListContains("is-critico") ? new Color(1f, 0.83f, 0.3f) : dado.ClassListContains("is-pifia") ? new Color(0.92f, 0.42f, 0.36f) : dado.ClassListContains("is-gana") ? new Color(0.62f, 0.85f, 0.45f) : new Color(0.98f, 0.95f, 0.88f);
            Color borde = new Color(0.16f, 0.1f, 0.05f), arista = new Color(0.16f, 0.1f, 0.05f, 0.45f);
            p.fillColor = cara; p.strokeColor = borde; p.lineWidth = 4; p.lineJoin = LineJoin.Round;
            p.BeginPath(); p.MoveTo(hex[0]); for (int i = 1; i < 6; i++) p.LineTo(hex[i]); p.ClosePath(); p.Fill(); p.Stroke();
            p.strokeColor = arista; p.lineWidth = 2;
            p.BeginPath(); p.MoveTo(tri[0]); p.LineTo(tri[1]); p.LineTo(tri[2]); p.ClosePath(); p.Stroke();
            // cada vértice del triángulo va a dos vértices del hexágono
            int[][] ar = { new[] { 0, 1, 5 }, new[] { 2, 1, 3 }, new[] { 4, 3, 5 } };
            p.BeginPath();
            for (int i = 0; i < 3; i++) foreach (int h in ar[i]) { p.MoveTo(tri[i]); p.LineTo(hex[h]); }
            p.Stroke();
        }

        // ───────── pegue ─────────
        VisualElement pegueBox, peguePic, pegueTirar; Label pegueText, pegueKeyText; int pegueRaza = -1; float pegueAlpha;

        // Con el porro en la mano: raza y pitadas que quedan, «G pitar · Clic tirar».
        // Después, el pegue con su cuenta atrás y «G cortar». Aparece y se va fundido.
        void PegueTick()
        {
            var fu = g.FumadaActual;
            bool mano = fu != null && fu.Encendido && (fu.EnLaMano || fu.estado == Fumada.Estado.Pitando);
            int r = g.PegueRaza, raza = r >= 0 ? r : mano ? fu.raza : -1;
            float objetivo = mano ? 1 : r >= 0 ? g.PegueIntensidad : 0;
            pegueAlpha = Mathf.MoveTowards(pegueAlpha, objetivo, Time.unscaledDeltaTime * 4f);
            pegueBox.style.opacity = pegueAlpha;
            pegueBox.style.display = raza >= 0 || pegueAlpha > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (raza < 0) return;
            if (raza != pegueRaza)
            {
                pegueRaza = raza;
                peguePic?.RemoveFromHierarchy();
                peguePic = RazaPic(raza, 26, 3, 2); pegueBox.Insert(0, peguePic);
            }
            string nombre = r >= 0 ? Fumar.Pegues[r].Nombre : Razas.Nombres[raza];
            pegueText.text = mano ? $"{nombre} · {fu.Quedan} {(fu.Quedan == 1 ? "pitada" : "pitadas")}" : $"{nombre} · {Mathf.CeilToInt(g.PegueRestante)} s";
            pegueKeyText.text = mano ? "pitar" : "cortar";
            pegueTirar.style.display = mano ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // full: la frase entera; shown: cuántas letras ya salieron (el resto ocupa lugar pero no se ve,
        // así el globo no cambia de tamaño mientras escribe). Globo si el Gordo está a la vista y cerca;
        // si no, subtítulo abajo.
        public void Speech(string full, int shown, Vector3 anchor, Vector3 gordoFwd, float alpha)
        {
            if (root == null || bubble == null) return;
            if (string.IsNullOrEmpty(full) || alpha <= 0) { bubble.style.opacity = 0; say.style.opacity = 0; return; }
            shown = Mathf.Clamp(shown, 0, full.Length);
            string txt = full.Substring(0, shown) + (shown < full.Length ? "<alpha=#00>" + full.Substring(shown) : "");
            var cam = g.player.cam;
            Vector3 vp = cam.WorldToViewportPoint(anchor);
            float dist = Vector3.Distance(cam.transform.position, anchor);
            bool inFront = Vector3.Dot(cam.transform.position - anchor, gordoFwd) > 0;
            bool near = inFront && vp.z > 0 && dist < 18f && vp.x > 0.12f && vp.x < 0.88f && vp.y > 0.25f && vp.y < 1.02f && !g.ShopOpen;
            if (near)
            {
                var size = root.layout.size;
                bubble.style.left = vp.x * size.x; bubble.style.top = Mathf.Max(70f, (1 - vp.y) * size.y);
                bubbleText.text = txt; bubble.style.opacity = alpha; say.style.opacity = 0;
            }
            else { sayText.text = txt; say.style.opacity = alpha; bubble.style.opacity = 0; }
        }

        public void FloatText(Vector3 world, string text, Color c)
        {
            if (root == null) return;
            var l = L("float", text); l.style.color = c; root.Add(l); floats.Add((l, world, 1.2f));
        }

        VisualElement saleBox; Label saleLabel, multLabel; float saleLife;
        // Cada cobro en la tolva: la plata que flota suma, crece pasando los $100 y lleva el multiplicador
        // de la venta por mayor en su color; la plata del HUD late (de Balatro).
        public void SaleFloat(Vector3 world, float acc)
        {
            if (root == null) return;
            if (saleBox == null)
            {
                saleBox = new VisualElement(); saleBox.AddToClassList("sale"); saleBox.pickingMode = PickingMode.Ignore; root.Add(saleBox);
                saleLabel = L("float", ""); saleBox.Add(saleLabel); multLabel = L("mult", ""); saleBox.Add(multLabel);
            }
            saleLabel.text = "+" + Economy.Money(acc); saleLife = 1.6f; saleWorld = world;
            saleLabel.EnableInClassList("grande", acc >= 100);
            float m = Economy.Escalon(g.S).Mult;
            multLabel.text = m > 1 ? "×" + Economy.Num(m, 1) : "";
            multLabel.style.display = m > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            cobroT = Cobro;
        }
        Vector3 saleWorld;

        public void Tick(float dt)
        {
            if (g == null || root == null) return;
            var S = g.S; var T = g.Tool;
            MoneyTick(dt);
            int cap = Economy.Capacity(S);
            bagLabel.text = $"{Economy.BagName(T)} {S.bag}/{cap}";
            TankTick(cap);
            cross.MarkDirtyRepaint();
            boughtT = Mathf.Max(0, boughtT - dt);
            RingsTick();
            PegueTick();
            TimbaTick(dt);

            if (g.ui.Any) SetPrompt("", "");
            else if (g.shopSpot && Vector3.Distance(g.player.transform.position, g.shopSpot.position) < 2.6f) SetPrompt("E", "Mostrador");
            else if (g.NearCartel >= 0) CartelPrompt(g.NearCartel);
            else if (S.bag > 0 && g.hopperMouth && Vector3.Distance(g.player.transform.position, g.hopperMouth.position) < 4f) SetPrompt("Clic der.", "Tirá a la tolva");
            else SetPrompt("", "");
            if (g.ShopOpen && (shopTick -= dt) <= 0) { shopTick = 0.2f; UpdateShop(); }

            for (int i = toastList.Count - 1; i >= 0; i--)
            {
                var (l, t) = toastList[i]; t -= dt; toastList[i] = (l, t);
                l.style.opacity = Mathf.Clamp01(t / 0.3f);
                if (t <= 0) { l.RemoveFromHierarchy(); toastList.RemoveAt(i); }
            }
            var cam = g.player.cam;
            for (int i = floats.Count - 1; i >= 0; i--)
            {
                var (l, w, t) = floats[i]; t -= dt; w += Vector3.up * dt * 0.6f; floats[i] = (l, w, t);
                Place(l, cam, w, Mathf.Clamp01(t / 0.4f));
                if (t <= 0) { l.RemoveFromHierarchy(); floats.RemoveAt(i); }
            }
            if (saleBox != null)
            {
                saleLife -= dt; saleWorld += Vector3.up * dt * 0.25f;
                Place(saleBox, cam, saleWorld, Mathf.Clamp01(saleLife / 0.4f));
            }
        }

        // La plata sube rodando (~300 ms) y, al cobrar, late: crece a 1,16, se tuerce y vuelve, pintada de gold.
        void MoneyTick(float dt)
        {
            float real = g.S.money;
            if (shownMoney < 0 || real < shownMoney) shownMoney = real;          // al gastar, baja de una
            else shownMoney = Mathf.MoveTowards(shownMoney, real, Mathf.Max(1f, (real - shownMoney) * dt / 0.1f));
            if (real - shownMoney < 0.01f) shownMoney = real;
            money.text = Economy.Money(shownMoney);
            cobroT = Mathf.Max(0, cobroT - dt);
            float t = 1 - cobroT / Cobro, s = 1, a = 0;
            if (cobroT > 0)
            {
                if (t < 0.35f) { float u = t / 0.35f; s = Mathf.Lerp(1, 1.16f, u); a = Mathf.Lerp(0, -3, u); }
                else if (t < 0.65f) { float u = (t - 0.35f) / 0.3f; s = Mathf.Lerp(1.16f, 0.97f, u); a = Mathf.Lerp(-3, 1.5f, u); }
                else { float u = (t - 0.65f) / 0.35f; s = Mathf.Lerp(0.97f, 1, u); a = Mathf.Lerp(1.5f, 0, u); }
            }
            money.style.scale = new Scale(new Vector2(s, s));
            money.style.rotate = new Rotate(Angle.Degrees(a));
            money.EnableInClassList("is-cobro", cobroT > 0 || shownMoney < real);
        }

        // El tanque por raza: un tramo por tanda seguida de la misma raza, en su color y en el orden en que entraron.
        readonly List<HudLogic.Tramo> tramos = new List<HudLogic.Tramo>();
        void TankTick(int cap)
        {
            HudLogic.Tramos(g.Tank, cap, HudLogic.MaxTramos, tramos);
            int segs = 0;
            foreach (var t in tramos)
            {
                if (segs >= bagSegs.Count) { var e = new VisualElement(); e.AddToClassList("bag-seg"); e.pickingMode = PickingMode.Ignore; bagTrack.Add(e); bagSegs.Add(e); }
                var seg = bagSegs[segs++];
                seg.style.display = DisplayStyle.Flex;
                seg.style.width = Length.Percent(100f * t.frac);
                seg.style.backgroundColor = Razas.TanqueColor(t.raza);
            }
            for (int i = segs; i < bagSegs.Count; i++) bagSegs[i].style.display = DisplayStyle.None;
            bool full = g.S.bag >= cap;
            bagTrack.EnableInClassList("full", full); bagFull.EnableInClassList("on", full);
        }

        // ───────── rebrote: anillos sobre las plantas que vuelven a crecer ─────────
        VisualElement rings;
        sealed class Ring { public VisualElement el, ring; public Label t; public float g; }
        readonly List<Ring> ringPool = new List<Ring>();
        readonly List<(float d, Plant p, Vector3 vp)> near = new List<(float, Plant, Vector3)>();
        readonly List<Vector2> placed = new List<Vector2>();
        const int MaxRings = 24;
        static readonly Color RingRiel = new Color(0.114f, 0.071f, 0.035f, 0.55f), RingHecho = new Color(1f, 0.965f, 0.886f);

        Ring NewRing()
        {
            var r = new Ring();
            r.el = new VisualElement(); r.el.AddToClassList("rebrote"); r.el.pickingMode = PickingMode.Ignore; rings.Add(r.el);
            r.ring = new VisualElement(); r.ring.AddToClassList("rebrote-ring"); r.ring.pickingMode = PickingMode.Ignore; r.el.Add(r.ring);
            r.ring.generateVisualContent += ctx =>
            {
                var p = ctx.painter2D; var c = new Vector2(15, 15);
                p.lineWidth = 6; p.strokeColor = RingRiel;
                p.BeginPath(); p.Arc(c, 11, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
                p.lineWidth = 3.5f; p.lineCap = LineCap.Round; p.strokeColor = RingHecho;
                p.BeginPath(); p.Arc(c, 11, Angle.Degrees(-90), Angle.Degrees(-90 + 360 * Mathf.Clamp01(r.g))); p.Stroke();
            };
            r.t = L("rebrote-t", ""); r.el.Add(r.t);
            ringPool.Add(r); return r;
        }

        void RingsTick()
        {
            int used = 0;
            if (!g.ui.Any && g.field != null && root.panel != null)
            {
                var cam = g.player.cam; var eye = cam.transform.position; var S = g.S;
                near.Clear();
                foreach (var p in g.field.plants)
                {
                    if (p.g >= 1) continue;
                    var top = p.Top + Vector3.up * 0.35f;
                    float d = Vector3.Distance(eye, top); if (d > HudLogic.RingLejos) continue;
                    var vp = cam.WorldToViewportPoint(top);
                    if (vp.z <= 0 || vp.x < -0.05f || vp.x > 1.05f || vp.y < -0.05f || vp.y > 1.05f) continue;
                    near.Add((d, p, vp));
                }
                near.Sort((a, b) => a.d.CompareTo(b.d));
                var size = root.layout.size; placed.Clear();
                for (int i = 0; i < near.Count && used < MaxRings; i++)
                {
                    var (d, p, vp) = near[i];
                    float x = vp.x * size.x, y = (1 - vp.y) * size.y;
                    if (HudLogic.RingTapado(placed, new Vector2(x, y))) continue;   // dos plantas en línea: queda la más cercana
                    placed.Add(new Vector2(x, y));
                    var r = used < ringPool.Count ? ringPool[used] : NewRing(); used++;
                    bool cerca = HudLogic.RingCercano(d);
                    float alpha = HudLogic.RingAlpha(d, Vector2.Distance(new Vector2(x, y), size * 0.5f));   // no tapa la mira
                    r.el.style.display = DisplayStyle.Flex;
                    r.el.style.left = x; r.el.style.top = y; r.el.style.opacity = alpha;
                    float sc = cerca ? 1 : 0.7f; r.el.style.scale = new Scale(new Vector2(sc, sc));
                    r.g = p.g; r.ring.MarkDirtyRepaint();
                    r.t.style.display = cerca ? DisplayStyle.Flex : DisplayStyle.None;
                    if (cerca) r.t.text = HudLogic.RingSegundos(p.g, Economy.Rebrote(S, p.raza)) + " s";
                }
            }
            for (int i = used; i < ringPool.Count; i++) ringPool[i].el.style.display = DisplayStyle.None;
        }

        void Place(VisualElement l, Camera cam, Vector3 w, float alpha)
        {
            Vector3 sp = cam.WorldToViewportPoint(w);
            if (sp.z < 0 || root.panel == null) { l.style.opacity = 0; return; }
            var size = root.layout.size;
            l.style.left = sp.x * size.x; l.style.top = (1 - sp.y) * size.y; l.style.opacity = alpha;
        }

        void DrawCross(MeshGenerationContext ctx)
        {
            if (g == null) return;
            var p = ctx.painter2D; var c = new Vector2(32, 32);
            bool active = g.targets.Count > 0;
            // punto central
            p.fillColor = new Color(1, 0.97f, 0.9f, active || g.candidate != null ? 0.95f : 0.6f);
            p.BeginPath(); p.Arc(c, active || g.candidate != null ? 3.5f : 2.5f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            if (!active) return;
            p.lineWidth = 4; p.lineCap = LineCap.Round;
            p.strokeColor = new Color(0.16f, 0.1f, 0.05f, 0.35f);
            p.BeginPath(); p.Arc(c, 20, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
            if (g.Tool != ToolKind.Mano && g.S.Has("justo"))
            {
                p.strokeColor = new Color(1, 1, 1, 0.85f);
                p.BeginPath(); p.Arc(c, 20, Angle.Degrees(-90 + 360 * Economy.Justo), Angle.Degrees(270)); p.Stroke();
            }
            p.strokeColor = new Color(1f, 0.8f, 0.24f, 1);
            p.BeginPath(); p.Arc(c, 20, Angle.Degrees(-90), Angle.Degrees(-90 + 360 * Mathf.Clamp01(g.prog))); p.Stroke();
        }
    }
}
