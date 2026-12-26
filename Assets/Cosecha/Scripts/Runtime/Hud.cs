// HUD con UI Toolkit armado por código: plata (con jugo al cobrar), tanque por raza, anillo de progreso, avisos,
// textos flotantes, anillos de rebrote sobre las plantas, pausa y tienda del mostrador con el Gordo.
// Menús en el estilo crema (inicio, pausa, opciones, mostrador, raza nueva): panel de crema de pistacho a pantalla completa, DynaPuff, celeste + chocolate.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    [RequireComponent(typeof(UIDocument))]
    public sealed partial class Hud : MonoBehaviour
    {
        public StyleSheet style;
        Game g;
        VisualElement root, bagTrack, cross, toasts, pauseScrim, shop, shopList, promptBox;
        Label money, bagLabel, bagFull, shopMoney, gordoText;
        readonly List<VisualElement> bagSegs = new List<VisualElement>();
        float shownMoney = -1, cobroT;                 // plata que rueda hacia la real; latido al cobrar
        const float Cobro = 0.24f;                     // t-festejo
        string boughtName; float boughtT;              // lo último que compraste, para que el Gordo lo comente
        Button go, reset, opFumar, opTimba, opTuto;
        VisualElement ctrlFumar;
        bool resetArmed;
        string promptKey;
        float shopTick;
        readonly List<(Label l, Vector3 w, float t)> floats = new List<(Label, Vector3, float)>();
        readonly List<(Label l, float t)> toastList = new List<(Label, float)>();
        readonly List<ItemRow> rows = new List<ItemRow>();

        sealed class ItemRow { public string key, name; public VisualElement el; public Button buy; public Label need; }
        Pestana tab = Pestana.Herramientas;
        ScrollView shopScroll;
        public void ShopAlFinal() { if (shopScroll != null) shopScroll.scrollOffset = new Vector2(0, 100000); }   // las capturas automáticas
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
            var izq = new VisualElement(); izq.AddToClassList("hud-izq"); izq.pickingMode = PickingMode.Ignore; root.Add(izq);   // pegue y power ups, apilados bajo el canasto
            BuildDeuda(izq);   // HudDeuda.cs: la cuota y el encargo, arriba de la columna
            BuildTutorial(izq);   // HudTutorial.cs: los primeros pasos, hasta que los termina o los saltea con T
            BuildPedido(izq);  // HudRancho.cs: el pedido del pizarrón del rancho, solo en la cueva
            BuildHumedad(izq); // HudHumedad.cs: la humedad de cada grupo de macetas, solo en la cueva
            BuildHongos(izq);  // HudHongos.cs: la canasta de la galería de hongos
            pegueBox = new VisualElement(); pegueBox.AddToClassList("pegue"); pegueBox.pickingMode = PickingMode.Ignore; izq.Add(pegueBox);
            pegueText = L("pegue-text", ""); pegueBox.Add(pegueText);
            var pk = new VisualElement(); pk.AddToClassList("pegue-key"); pk.pickingMode = PickingMode.Ignore; pegueBox.Add(pk);
            pk.Add(Key("G")); pegueKeyText = L("pegue-key-text", "cortar"); pk.Add(pegueKeyText);
            pegueTirar = new VisualElement(); pegueTirar.AddToClassList("pegue-key"); pegueTirar.pickingMode = PickingMode.Ignore; pegueBox.Add(pegueTirar);
            pegueTirar.Add(Key("Clic")); pegueTirar.Add(L("pegue-key-text", "tirar"));
            poderes = new VisualElement(); poderes.AddToClassList("poderes"); poderes.pickingMode = PickingMode.Ignore; izq.Add(poderes);
            poderAzucar = Poder("hallazgo-pic--copo", out poderAzucarText); poderes.Add(poderAzucar);
            poderDubai = Poder("hallazgo-pic--barra", out poderDubaiText); poderes.Add(poderDubai);

            cross = new VisualElement(); cross.AddToClassList("cross"); cross.pickingMode = PickingMode.Ignore;
            cross.generateVisualContent += DrawCross; root.Add(cross);
            promptBox = new VisualElement(); promptBox.AddToClassList("prompt"); promptBox.pickingMode = PickingMode.Ignore; root.Add(promptBox);
            toasts = new VisualElement(); toasts.AddToClassList("toasts"); toasts.pickingMode = PickingMode.Ignore; root.Add(toasts);
            rings = new VisualElement(); rings.pickingMode = PickingMode.Ignore; rings.style.position = Position.Absolute;
            rings.style.left = 0; rings.style.top = 0; rings.style.right = 0; rings.style.bottom = 0; root.Insert(0, rings);

            // lo que dice el Gordo
            bubble = new VisualElement(); bubble.AddToClassList("speech"); bubble.pickingMode = PickingMode.Ignore; root.Add(bubble);
            bubbleText = L("speech-text", ""); bubble.Add(bubbleText);
            bubbleName = L("etiqueta", "Gordo"); bubble.Add(bubbleName);
            var tail = new VisualElement(); tail.AddToClassList("speech-tail"); tail.pickingMode = PickingMode.Ignore; bubble.Add(tail);
            say = new VisualElement(); say.AddToClassList("say"); say.pickingMode = PickingMode.Ignore; root.Add(say);
            var pill = new VisualElement(); pill.AddToClassList("say-pill"); pill.pickingMode = PickingMode.Ignore; say.Add(pill);
            sayName = L("say-name", "Gordo"); pill.Add(sayName); sayText = L("say-text", ""); pill.Add(sayText);
            bubble.style.opacity = 0; say.style.opacity = 0;

            BuildEquipo();
            BuildPause(r);
            BuildOpciones(r);
            BuildShop(r);
            BuildAdmin(r);      // HudAdmin.cs: el panel de pruebas (F1); la tarjeta de raza nueva le pasa por arriba
            BuildNuevaRaza(r);
            BuildBlackjack(r);  // HudBlackjack.cs: la mesa de blackjack (abajo, como la del brujo)
            BuildBrujo(r);      // HudBrujo.cs: la mesa del brujo y el negro de la puerta, arriba de todo
            BuildSueno(r);      // HudRancho.cs: la línea que va sobre el negro mientras dormís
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

        static VisualElement Img(string cls)
        {
            var e = new VisualElement(); e.AddToClassList(cls); e.pickingMode = PickingMode.Ignore; return e;
        }

        // Caja del tamaño de la imagen de crema (con su sombra), centrada por el scrim. La crema va atrás
        // y el contenido en «in», un contenedor absoluto con los márgenes de la parte plana de la crema.
        static VisualElement Caja(bool ancha, out VisualElement inner)
        {
            var caja = new VisualElement(); caja.AddToClassList(ancha ? "caja-ancha" : "caja"); caja.pickingMode = PickingMode.Ignore;
            caja.Add(Img(ancha ? "crema-ancha" : "crema"));
            inner = new VisualElement(); inner.AddToClassList(ancha ? "caja-ancha-in" : "caja-in"); caja.Add(inner);
            return caja;
        }

        static Button CloseButton(System.Action onClick)
        {
            var b = new Button(onClick) { text = "", tooltip = "Cerrar (Esc)" }; b.AddToClassList("close");
            b.focusable = false;
            var glyph = new VisualElement(); glyph.AddToClassList("close-glyph"); glyph.pickingMode = PickingMode.Ignore;
            glyph.generateVisualContent += ctx =>
            {
                var rc = ctx.visualElement.contentRect; var c = rc.center; float h = 10f;
                var p = ctx.painter2D; p.lineWidth = 6.5f; p.lineCap = LineCap.Round; p.strokeColor = new Color(0.988f, 0.953f, 0.918f);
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

        // Botón con canto abajo y un brillo arriba (celeste lo principal, chocolate lo secundario).
        static Button Btn(string text, System.Action onClick, params string[] cls)
        {
            var b = new Button(onClick) { text = text }; b.AddToClassList("btn"); b.focusable = false;
            foreach (var c in cls) b.AddToClassList(c);
            b.Insert(0, Img("btn-brillo"));
            return b;
        }

        // Teclas con lo que hacen, en una fila: [Tab] pestaña   [E] [Esc] cerrar
        static VisualElement Pie(params (string[] teclas, string texto)[] partes)
        {
            var pie = new VisualElement(); pie.AddToClassList("pie"); pie.pickingMode = PickingMode.Ignore;
            foreach (var (teclas, texto) in partes)
            {
                var p = new VisualElement(); p.AddToClassList("pie-parte"); p.pickingMode = PickingMode.Ignore; pie.Add(p);
                foreach (var t in teclas) p.Add(Key(t));
                p.Add(L("foot-text", texto));
            }
            return pie;
        }

        // ───────── inicio y pausa ─────────
        // Una sola pantalla con dos caras: el inicio (crema que chorrea, título, mascota; Jugar · Opciones · Salir)
        // y la pausa (solo el panel, «En pausa»; Seguir · Opciones · Salir al inicio). Arranca en el inicio.
        bool inicio = true;
        VisualElement chorreado, tituloInicio, rotuloPausa, mascota, escSeguir;
        Button salir;

        void BuildPause(VisualElement r)
        {
            pauseScrim = new VisualElement(); pauseScrim.AddToClassList("scrim"); pauseScrim.AddToClassList("pausa"); r.Add(pauseScrim);
            chorreado = Img("chorreado"); pauseScrim.Add(chorreado);
            tituloInicio = Img("titulo-pistaccio"); pauseScrim.Add(tituloInicio);
            var caja = Caja(false, out var col); pauseScrim.Add(caja);
            rotuloPausa = Img("rotulo-en-pausa"); col.Add(rotuloPausa);
            go = Btn("Seguir", () => g.SetPaused(false), "btn--menu", "btn--grande"); col.Add(go);
            col.Add(Btn("Opciones", () => g.OpenOpciones(true), "btn--menu", "btn--choco"));
            salir = Btn("Salir al inicio", OnSalir, "btn--menu", "btn--choco"); col.Add(salir);
            mascota = Img("mascota"); caja.Add(mascota);
            // borrar la partida queda afuera del panel y chico: se usa poco y no se toca sin querer
            reset = Btn("Empezar de cero", OnReset, "btn--ghost"); pauseScrim.Add(reset);
            escSeguir = Pie((new[] { "Esc" }, "seguir")); escSeguir.AddToClassList("esc-seguir"); pauseScrim.Add(escSeguir);
            // el panel de pruebas también se abre de acá: en las notebooks F1 suele ser una tecla de brillo o de volumen
            var admin = new Button(() => g.ToggleAdmin()) { text = "" }; admin.AddToClassList("admin-atajo"); admin.focusable = false;
            admin.Add(Key("F1")); admin.Add(L("foot-text", "admin")); pauseScrim.Add(admin);
        }

        void OnSalir()
        {
            if (inicio) { Application.Quit(); return; }
            inicio = true; ShowPause(true);
        }

        // Opciones: los controles y los interruptores (fumar, timba), arriba de la pausa.
        VisualElement opcionesScrim;

        void BuildOpciones(VisualElement r)
        {
            opcionesScrim = new VisualElement(); opcionesScrim.AddToClassList("scrim"); opcionesScrim.AddToClassList("scrim--crema");
            opcionesScrim.style.display = DisplayStyle.None; r.Add(opcionesScrim);
            var caja = Caja(true, out var inner); opcionesScrim.Add(caja);
            var head = new VisualElement(); head.AddToClassList("cabecera"); inner.Add(head);
            head.Add(Img("rotulo-opciones"));
            var gap = new VisualElement(); gap.style.flexGrow = 1; head.Add(gap);
            head.Add(CloseButton(() => g.OpenOpciones(false)));
            var body = new VisualElement(); body.AddToClassList("opciones-cuerpo"); inner.Add(body);

            var izq = new VisualElement(); izq.AddToClassList("opciones-col"); izq.AddToClassList("opciones-col--controles"); body.Add(izq);
            izq.Add(L("section", "Controles"));
            var controls = new VisualElement(); controls.AddToClassList("controls"); izq.Add(controls);
            controls.Add(Control("Caminar", "W", "A", "S", "D"));
            controls.Add(Control("Mirar", "Mouse"));
            controls.Add(Control("Cosechar", "Clic izq."));
            controls.Add(Control("Tirar a la tolva", "Clic der."));
            controls.Add(Control("Mostrador", "E"));
            controls.Add(Control("Pausa", "Esc"));
            controls.Add(Control("Saltar", "Espacio"));
            controls.Add(Control("Manguera · gomera · volver", "2", "3", "1"));
            ctrlFumar = Control("Fumar", "G"); controls.Add(ctrlFumar);
            controls.Add(Control("Sonido", "M"));
            controls.Add(Control("Otro tema", "N"));   // provisorio: mientras se elige la música

            var der = new VisualElement(); der.AddToClassList("opciones-col"); body.Add(der);
            der.Add(L("section", "Juego"));
            var ops = new VisualElement(); ops.AddToClassList("opciones"); der.Add(ops);
            opFumar = Opcion(ops, "Fumar", "Armarte uno con G y el pegue", () => g.SetFumar(!Opciones.Actual.fumar));
            opTimba = Opcion(ops, "Timba", "El d20 contra el Gordo en el mostrador", () => g.SetTimba(!Opciones.Actual.timba));
            opTuto = Opcion(ops, "Primeros pasos", TutoDesc, () => g.SetTutorial(!Tutorial.Visible(g.S)));
            MovilOpciones(controls, ops);
            RefreshOpciones();
            inner.Add(Pie((new[] { "Esc" }, "volver")));
        }

        public void ShowOpciones(bool open)
        {
            if (opcionesScrim == null) return;
            opcionesScrim.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            if (open) RefreshOpciones();
            if (pauseScrim != null) pauseScrim.style.visibility = open ? Visibility.Hidden : Visibility.Visible;
        }

        // Una fila entera es el botón: nombre y para qué sirve a la izquierda, el interruptor a la derecha.
        static Button Opcion(VisualElement into, string nombre, string desc, System.Action onClick)
        {
            var b = new Button(onClick) { text = "" }; b.AddToClassList("opcion"); b.focusable = false; into.Add(b);
            var tx = new VisualElement(); tx.AddToClassList("opcion-txt"); tx.pickingMode = PickingMode.Ignore; b.Add(tx);
            tx.Add(L("opcion-nombre", nombre)); tx.Add(L("opcion-desc", desc));
            var sw = new VisualElement(); sw.AddToClassList("switch"); sw.pickingMode = PickingMode.Ignore; b.Add(sw);
            var knob = new VisualElement(); knob.AddToClassList("switch-knob"); knob.pickingMode = PickingMode.Ignore; sw.Add(knob);
            return b;
        }

        public void RefreshOpciones()
        {
            var o = Opciones.Actual;
            opFumar?.EnableInClassList("is-on", o.fumar);
            opTimba?.EnableInClassList("is-on", o.timba);
            MovilRefreshOpciones();
            if (ctrlFumar != null) ctrlFumar.style.display = o.fumar ? DisplayStyle.Flex : DisplayStyle.None;
            // los primeros pasos van con la partida (Tutorial.cs): con todos hechos la fila lo dice y no hay nada que prender
            if (opTuto != null && g != null)
            {
                bool completo = Tutorial.Completo(g.S);
                opTuto.EnableInClassList("is-on", Tutorial.Visible(g.S));
                opTuto.SetEnabled(!completo);
                opTuto.Q<Label>(className: "opcion-desc").text = completo ? "Ya hiciste todos los pasos" : TutoDesc;
            }
        }
        const string TutoDesc = "La tarjeta que te guía al empezar · T la saltea";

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
            if (!p) { DisarmReset(); inicio = false; return; }
            bool started = g != null && g.S.time > 0;
            var si = DisplayStyle.Flex; var no = DisplayStyle.None;
            pauseScrim.EnableInClassList("es-inicio", inicio);
            tituloInicio.style.display = mascota.style.display = inicio ? si : no;
            chorreado.style.display = no;   // 12/12: el inicio va sin la crema chorreada (pedido del usuario)
            rotuloPausa.style.display = escSeguir.style.display = inicio ? no : si;
            go.text = inicio ? "Jugar" : "Seguir";
            salir.text = inicio ? "Salir" : "Salir al inicio";
            // en el navegador no hay de dónde salir
            salir.style.display = inicio && Application.platform == RuntimePlatform.WebGLPlayer ? no : si;
            reset.style.display = started ? si : no;
        }

        // ───────── mostrador ─────────

        // Pantalla completa: la crema ancha al medio, el club se asoma por los bordes. Arriba: rótulo, pestañas,
        // plata y X. A la izquierda el Gordo con su globo; a la derecha la grilla de dos columnas.
        void BuildShop(VisualElement r)
        {
            shop = new VisualElement(); shop.AddToClassList("scrim"); shop.AddToClassList("scrim--crema"); shop.AddToClassList("mostrador");
            shop.style.display = DisplayStyle.None; r.Add(shop);
            var caja = Caja(true, out var inner); shop.Add(caja);
            var head = new VisualElement(); head.AddToClassList("cabecera"); inner.Add(head);
            shopRotulo = Img("rotulo-mostrador"); head.Add(shopRotulo);
            tableroTitulo = L("tablero-titulo", "Tablero"); tableroTitulo.style.display = DisplayStyle.None; head.Add(tableroTitulo);
            // pestañas: Herramientas · Razas · Venta (· Timba), con un contador de lo que te alcanza
            var tabs = new VisualElement(); tabs.AddToClassList("tabs"); head.Add(tabs); shopTabs = tabs;
            for (int i = 0; i < Tienda.Pestanas; i++)
            {
                var p = (Pestana)i;
                var b = new Button(() => SetTab(p)) { text = "" }; b.AddToClassList("tab"); b.focusable = false; tabs.Add(b);
                b.Add(L("tab-label", Tienda.Titulos[i]));
                var n = L("tab-count", ""); b.Add(n);
                tabButtons.Add(b); tabCounts.Add(n);
            }
            var gap = new VisualElement(); gap.style.flexGrow = 1; head.Add(gap);
            shopMoney = L("shop-money", "$0"); head.Add(shopMoney);
            head.Add(CloseButton(() => g.OpenShop(false)));

            var body = new VisualElement(); body.AddToClassList("mostrador-cuerpo"); inner.Add(body);
            // el Gordo atiende: retrato grande, su nombre y una frase que cambia según lo que tenés (de Stardew)
            var gordo = new VisualElement(); gordo.AddToClassList("gordo"); gordo.pickingMode = PickingMode.Ignore; body.Add(gordo);
            gordoPic = Img("gordo-pic"); gordo.Add(gordoPic);
            gordoNombre = L("gordo-nombre", "Gordo"); gordo.Add(gordoNombre);
            var dice = new VisualElement(); dice.AddToClassList("gordo-dice"); dice.pickingMode = PickingMode.Ignore; gordo.Add(dice);
            dice.Add(Img("gordo-cola"));
            gordoText = L("gordo-text", ""); dice.Add(gordoText);

            var sv = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, mouseWheelScrollSize = 90 };
            sv.AddToClassList("grilla-scroll"); body.Add(sv);
            shopScroll = sv; shopList = sv.contentContainer; shopList.AddToClassList("grilla");
            shopPie = Pie((new[] { "Tab" }, "pestaña"), (new[] { "Clic" }, "comprar"), (new[] { "E", "Esc" }, "cerrar"));
            inner.Add(shopPie);
        }

        // Con un menú abierto, la plata, el tanque y la mira no se asoman por detrás de la crema.
        public void ShowHud(bool visible)
        {
            if (root != null) root.style.visibility = visible ? Visibility.Visible : Visibility.Hidden;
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
            ModoTablero(g.EnTablero);
            if (g.EnTablero) { TableroRefresh(); UpdateShop(); return; }
            if (!Tienda.Visible(g.S, tab)) tab = Pestana.Herramientas;   // p. ej. la timba recién apagada
            for (int i = 0; i < tabButtons.Count; i++) tabButtons[i].EnableInClassList("is-on", (int)tab == i);
            var S = g.S;
            switch (tab)
            {
                case Pestana.Herramientas:
                    var claves = Tienda.Claves(S, Pestana.Herramientas);
                    Section("La deuda", claves.FindAll(k => k == Deuda.Key));
                    Section("Herramientas", claves.FindAll(k => System.Array.IndexOf(Economy.HerrOrder, k) >= 0));
                    Section("La chacra", claves.FindAll(k => System.Array.IndexOf(Economy.HerrOrder, k) < 0 && k != Deuda.Key));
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
            row.Insert(0, RazaPic(c, 60, 4, 0, est == EstadoRaza.Bloqueada));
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
                // los precios de millones no entraban en el botón (el ancho no se recalcula al cambiar el texto)
                row.buy.style.minWidth = Mathf.Max(116, 44 + 17 * row.buy.text.Length);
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
            gordoText.text = g.EnTablero ? TableroDice() : GordoDice();
        }

        // Lo que dice el Gordo en el mostrador: lo último que compraste, el tanque lleno o lo próximo que te alcanza.
        string GordoDice()
        {
            var S = g.S;
            bool hay = Tienda.Proximo(S, out string nombre, out float costo, out string afuera);
            return HudLogic.GordoFrase(boughtT > 0 ? boughtName : null, S.bag, Economy.Capacity(S), S.money, hay ? nombre : null, costo, Tienda.Donde(afuera), afuera == AspiRota.Item);
        }

        // ───────── raza nueva: la única celebración ─────────
        VisualElement nuevaScrim, nuevaBody, nuevaRotulo; Label nuevaNum; Label[] nuevaStats;

        void BuildNuevaRaza(VisualElement r)
        {
            nuevaScrim = new VisualElement(); nuevaScrim.AddToClassList("scrim"); nuevaScrim.AddToClassList("scrim--fuerte"); nuevaScrim.style.display = DisplayStyle.None; r.Add(nuevaScrim);
            var caja = Caja(true, out var body); nuevaScrim.Add(caja);
            body.AddToClassList("nueva");
            nuevaBody = body;
            body.Add(new VisualElement()); // lugar de la foto (se reemplaza en ShowNuevaRaza)
            nuevaNum = L("raza-num", ""); body.Add(nuevaNum);
            nuevaRotulo = Img("rotulo-raza"); body.Add(nuevaRotulo);
            body.Add(L("body-text", "La tranquera de su corral ya está abierta."));
            var stats = new VisualElement(); stats.AddToClassList("stats"); body.Add(stats);
            nuevaStats = new Label[3];
            string[] subs = { "por cogollo", "en rebrotar", "plantas para arrancar" };
            for (int i = 0; i < 3; i++)
            {
                var st = new VisualElement(); st.AddToClassList("stat"); st.pickingMode = PickingMode.Ignore; stats.Add(st);
                nuevaStats[i] = L("stat-b", ""); st.Add(nuevaStats[i]); st.Add(L("stat-s", subs[i]));
            }
            body.Add(Btn("Seguir", () => g.CloseNuevaRaza(), "btn--menu", "btn--grande"));
            body.Add(Pie((new[] { "Enter", "Esc" }, "también siguen")));
        }

        public void ShowNuevaRaza(int c)
        {
            if (nuevaScrim == null) return;
            if (c < 0) { nuevaScrim.style.display = DisplayStyle.None; return; }
            var S = g.S;
            nuevaBody.RemoveAt(0); nuevaBody.Insert(0, RazaPic(c, 180, 10, 0));
            nuevaBody[0].AddToClassList("nueva-pic");
            nuevaNum.text = $"Raza nueva · {c + 1} de {Razas.Count}";
            foreach (var k in Razas.Keys) nuevaRotulo.RemoveFromClassList("rotulo-raza--" + k);
            nuevaRotulo.AddToClassList("rotulo-raza--" + Razas.Keys[c]);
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
            if (!string.IsNullOrEmpty(key)) chip.Add(Key(key)); else chip.AddToClassList("prompt-chip--texto");
            chip.Add(L("prompt-text", text));
            promptBox.Add(chip);
        }

        // ───────── hallazgos (Hallazgos.cs) ─────────
        VisualElement poderes, poderAzucar, poderDubai; Label poderAzucarText, poderDubaiText;

        static VisualElement Poder(string pic, out Label text)
        {
            var box = new VisualElement(); box.AddToClassList("poder"); box.pickingMode = PickingMode.Ignore;
            var p = new VisualElement(); p.AddToClassList("hallazgo-pic"); p.AddToClassList(pic); p.pickingMode = PickingMode.Ignore; box.Add(p);
            text = L("poder-text", ""); box.Add(text);
            box.style.display = DisplayStyle.None;
            return box;
        }

        void PoderesTick()
        {
            var r = g.RelojHallazgos;
            PoderTick(poderAzucar, poderAzucarText, Hallazgos.Azucar, r.Azucar);
            PoderTick(poderDubai, poderDubaiText, Hallazgos.Subidon, r.Dubai);
        }

        static void PoderTick(VisualElement box, Label text, string nombre, float quedan)
        {
            box.style.display = quedan > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (quedan <= 0) return;
            text.text = Hallazgos.Rotulo(nombre, quedan);
            box.style.opacity = quedan < 3 ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(quedan * 6f)) : 1f;   // titila al terminarse
        }

        // Al lado del hallazgo: comerlo (E) o vendérselo al Gordo (R).
        void HallazgoPrompt()
        {
            var h = g.RelojHallazgos.Actual; float v = Hallazgos.Precio(g.S, h);
            string id = $"hallazgo|{h}|{v}";
            if (id == promptKey) return;
            promptKey = id; promptBox.Clear();
            var chip = new VisualElement(); chip.AddToClassList("prompt-chip"); chip.AddToClassList("prompt-chip--texto"); chip.pickingMode = PickingMode.Ignore;
            var nombre = L("prompt-text", Hallazgos.Nombre(h)); nombre.AddToClassList("prompt-text--sep"); chip.Add(nombre);
            var comer = L("prompt-text", "comer (" + Hallazgos.Efecto(h) + ")"); comer.AddToClassList("prompt-text--sep");
            chip.Add(Key("E")); chip.Add(comer);
            chip.Add(Key("R")); chip.Add(L("prompt-text", "vender " + Economy.Money(v)));
            promptBox.Add(chip);
        }

        // Frente al cartel de un corral: tarjeta con la raza, qué se compra ahí, el precio y la E.
        void CartelPrompt(int c)
        {
            var S = g.S; var k = Economy.OfertaCartel(S, c); int n = S.Plantas(c);
            float cost = 0; bool falta = false;
            if (k != null) { Economy.CanBuy(S, k, out cost, out _); falta = S.money < cost; }
            string sub = k != null ? (n > 0 ? $"Surco nuevo · {Economy.Surcos(n) + 1} de {Corrales.Filas} · {Economy.Surco} plantas" : "Abrir el corral")
                       : n >= Economy.PlantasMax ? $"Corral lleno · {n} plantas"
                       : c > 0 ? $"Se abre después de {Razas.Nombres[c - 1]}" : "";
            string need = falta ? "Te faltan " + Economy.Money(cost - S.money) : "";
            // el aspersor del corral va en un renglón aparte, con R (pide la manguera)
            var ka = Riego.OfertaCartel(S, c); float ac = ka != null ? Riego.CostoAspersor(c) : 0;
            bool aFalta = ka != null && S.money < ac, conAsp = Riego.ConAspersor(S, c);
            string id = $"cartel|{c}|{sub}|{cost}|{need}|{ka}|{aFalta}|{conAsp}";
            if (id == promptKey) return;
            promptKey = id; promptBox.Clear();
            var card = new VisualElement(); card.AddToClassList("cartel"); card.pickingMode = PickingMode.Ignore;
            card.Add(RazaPic(c, 58, 4, 3, apagada: k == null && n == 0));
            var tx = new VisualElement(); tx.AddToClassList("cartel-txt"); tx.pickingMode = PickingMode.Ignore; card.Add(tx);
            tx.Add(L("cartel-nombre", Razas.Nombres[c]));
            if (sub.Length > 0) tx.Add(L("cartel-sub", sub));
            if (falta) tx.Add(L("cartel-need", need));
            if (ka != null)
            {
                var fila = new VisualElement(); fila.AddToClassList("cartel-fila"); fila.pickingMode = PickingMode.Ignore;
                fila.Add(Key("R"));
                var al = L("cartel-aspersor", "Aspersor " + Economy.Money(ac)); al.EnableInClassList("is-short", aFalta); fila.Add(al);
                tx.Add(fila);
            }
            else if (conAsp) tx.Add(L("cartel-sub", "Con aspersor · rebrota más rápido"));
            if (k != null)
            {
                var precio = L("cartel-precio", Economy.Money(cost)); precio.EnableInClassList("is-short", falta); card.Add(precio);
                card.Add(Key("E"));
            }
            else tx.style.marginRight = 10;
            promptBox.Add(card);
        }

        // Al lado de la tolva rota del fondo: la misma tarjeta del cartel, con lo que cuesta arreglarla.
        void TolvaRotaPrompt()
        {
            var S = g.S; float cost = Tolvas.Costo; bool falta = S.money < cost;
            string need = falta ? "Te faltan " + Economy.Money(cost - S.money) : "";
            string id = $"tolva|{need}";
            if (id == promptKey) return;
            promptKey = id; promptBox.Clear();
            var card = new VisualElement(); card.AddToClassList("cartel"); card.pickingMode = PickingMode.Ignore;
            var tx = new VisualElement(); tx.AddToClassList("cartel-txt"); tx.pickingMode = PickingMode.Ignore; card.Add(tx);
            tx.style.marginLeft = 12;
            tx.Add(L("cartel-nombre", "Tolva rota"));
            tx.Add(L("cartel-sub", "Arreglala y descargá acá"));
            if (falta) tx.Add(L("cartel-need", need));
            var precio = L("cartel-precio", Economy.Money(cost)); precio.EnableInClassList("is-short", falta); card.Add(precio);
            card.Add(Key("E"));
            promptBox.Add(card);
        }

        // Al lado del banco de la aspiradora rota: la misma tarjeta, con el arreglo (o lo que falta para poder pagarlo).
        void AspiRotaPrompt()
        {
            var S = g.S; Economy.CanBuy(S, AspiRota.Item, out float cost, out string blocked);
            bool pide = blocked != null;                               // no es plata: le faltan las tijeras
            bool falta = !pide && S.money < cost;
            string need = pide ? blocked : falta ? "Te faltan " + Economy.Money(cost - S.money) : "";
            string id = $"aspi|{need}|{cost}";
            if (id == promptKey) return;
            promptKey = id; promptBox.Clear();
            var card = new VisualElement(); card.AddToClassList("cartel"); card.pickingMode = PickingMode.Ignore;
            var tx = new VisualElement(); tx.AddToClassList("cartel-txt"); tx.pickingMode = PickingMode.Ignore; card.Add(tx);
            tx.style.marginLeft = 12;
            tx.Add(L("cartel-nombre", "Aspiradora rota"));
            tx.Add(L("cartel-sub", "El Gordo te la arregla"));
            if (need.Length > 0) tx.Add(L("cartel-need", need));
            var precio = L("cartel-precio", Economy.Money(cost)); precio.EnableInClassList("is-short", falta || pide); card.Add(precio);
            if (!pide) card.Add(Key("E"));
            promptBox.Add(card);
        }

        // Al lado de la canilla: la manguera colgada, con su precio.
        void CanillaPrompt()
        {
            var S = g.S; Economy.CanBuy(S, Riego.Item, out float cost, out string blocked);
            bool pide = blocked != null;
            bool falta = !pide && S.money < cost;
            string need = pide ? blocked : falta ? "Te faltan " + Economy.Money(cost - S.money) : "";
            string id = $"canilla|{need}|{cost}";
            if (id == promptKey) return;
            promptKey = id; promptBox.Clear();
            var card = new VisualElement(); card.AddToClassList("cartel"); card.pickingMode = PickingMode.Ignore;
            var tx = new VisualElement(); tx.AddToClassList("cartel-txt"); tx.pickingMode = PickingMode.Ignore; card.Add(tx);
            tx.style.marginLeft = 12;
            tx.Add(L("cartel-nombre", "Manguera"));
            tx.Add(L("cartel-sub", "Planta mojada rebrota al doble"));
            if (need.Length > 0) tx.Add(L("cartel-need", need));
            var precio = L("cartel-precio", Economy.Money(cost)); precio.EnableInClassList("is-short", falta || pide); card.Add(precio);
            if (!pide) card.Add(Key("E"));
            promptBox.Add(card);
        }

        // ───────── cuadrilla (Tab) ─────────
        // Arriba a la derecha, una píldora por empleado con su $/s del último minuto. Con Tab se suelta el mouse,
        // las píldoras se cliquean y al costado se abre la ficha: lo hecho, el ritmo (mejora) y el corral fijo.
        VisualElement equipo, equipoCol, ficha;
        sealed class EmpChip { public VisualElement el, corral; public Label tasa; public int zonaVista = -1; }
        readonly List<EmpChip> empChips = new List<EmpChip>();
        int elegido; string fichaKey; Label fichaTasa, fichaHecho; float equipoT; bool cuadrillaAbierta;

        void BuildEquipo()
        {
            equipo = new VisualElement(); equipo.AddToClassList("equipo"); equipo.pickingMode = PickingMode.Ignore; root.Add(equipo);
            ficha = new VisualElement(); ficha.AddToClassList("ficha"); equipo.Add(ficha);
            ficha.style.display = DisplayStyle.None;
            equipoCol = new VisualElement(); equipoCol.AddToClassList("equipo-col"); equipoCol.pickingMode = PickingMode.Ignore; equipo.Add(equipoCol);
            var head = new VisualElement(); head.AddToClassList("equipo-head"); head.pickingMode = PickingMode.Ignore; equipoCol.Add(head);
            head.Add(L("equipo-titulo", "Cuadrilla")); head.Add(Key("Tab"));
            equipo.style.display = DisplayStyle.None;
        }

        static VisualElement Punto(int i, float size)
        {
            var d = Img("emp-dot");
            d.style.width = size; d.style.height = size;
            d.style.borderTopLeftRadius = d.style.borderTopRightRadius = d.style.borderBottomLeftRadius = d.style.borderBottomRightRadius = size / 2;
            d.style.backgroundColor = Peones.De(i).Camisa;
            d.AddToClassList(HudLogic.ClaseRetrato(Peones.De(i).Modelo));     // su cara (UI/Emp_<Modelo>.png); el color queda de fondo
            return d;
        }

        void EquipoSync()
        {
            int n = g.cuadrilla ? g.cuadrilla.Contratados : 0;
            if (n == empChips.Count) return;
            foreach (var c in empChips) c.el.RemoveFromHierarchy();
            empChips.Clear();
            for (int i = 0; i < n; i++)
            {
                int k = i;
                var c = new EmpChip { el = new VisualElement() };
                c.el.AddToClassList("emp");
                c.el.Add(Punto(i, 36));
                c.el.Add(L("emp-nombre", Peones.De(i).Nombre));
                c.corral = new VisualElement(); c.corral.AddToClassList("emp-corral"); c.corral.pickingMode = PickingMode.Ignore; c.el.Add(c.corral);
                c.tasa = L("emp-tasa", HudLogic.PorSegundo(0)); c.el.Add(c.tasa);
                c.el.RegisterCallback<ClickEvent>(_ => { if (!cuadrillaAbierta) return; elegido = k; fichaKey = null; equipoT = 0; });
                equipoCol.Add(c.el); empChips.Add(c);
            }
            equipo.style.display = n > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            fichaKey = null;
        }

        public void ElegirEmpleado(int i) { elegido = i; fichaKey = null; equipoT = 0; }

        public void ShowCuadrilla(bool open)
        {
            if (equipo == null) return;
            cuadrillaAbierta = open;
            equipo.EnableInClassList("is-abierta", open);
            ficha.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            fichaKey = null; equipoT = 0;
        }

        void EquipoTick(float dt)
        {
            EquipoSync();
            if (empChips.Count == 0 || (equipoT -= dt) > 0) return;
            equipoT = 0.25f;
            var S = g.S;
            elegido = Mathf.Clamp(elegido, 0, empChips.Count - 1);
            for (int i = 0; i < empChips.Count; i++)
            {
                var c = empChips[i]; var p = g.cuadrilla.De(i);
                c.tasa.text = HudLogic.PorSegundo(p ? p.Tasa.PorSegundo(S.time) : 0);
                c.el.EnableInClassList("is-elegido", cuadrillaAbierta && i == elegido);
                // la zona: la foto de cada corral marcado (más chicas si son varias, para que la píldora no se estire)
                int zona = Peones.Zona(S, i);
                if (zona != c.zonaVista)
                {
                    c.zonaVista = zona; c.corral.Clear();
                    int n = 0; for (int k = 0; k < Razas.Count; k++) if (Peones.Marcado(S, i, k)) n++;
                    c.corral.EnableInClassList("emp-corral--varios", n > 1);
                    for (int k = 0; k < Razas.Count; k++) if (Peones.Marcado(S, i, k)) c.corral.Add(RazaPic(k, n > 2 ? 16 : 22, 2, 2));
                }
            }
            if (cuadrillaAbierta) FichaTick();
        }

        void FichaTick()
        {
            var S = g.S; int i = elegido; var a = Peones.De(i);
            int lv = Peones.Ritmo(S, i), zona = Peones.Zona(S, i);
            float cost = Peones.CostoRitmo(S, i);
            bool max = lv >= Peones.RitmoMax, falta = !max && S.money < cost;
            int abiertos = 0; for (int c = 0; c < Razas.Count; c++) if (S.Plantas(c) > 0) abiertos |= 1 << c;
            string key = $"{i}|{lv}|{falta}|{zona}|{abiertos}|{S.Has("dron")}";
            if (key != fichaKey)
            {
                fichaKey = key; ficha.Clear();
                var head = new VisualElement(); head.AddToClassList("ficha-head"); head.pickingMode = PickingMode.Ignore; ficha.Add(head);
                head.Add(Punto(i, 72));
                var ht = new VisualElement(); ht.AddToClassList("ficha-head-txt"); ht.pickingMode = PickingMode.Ignore; head.Add(ht);
                ht.Add(L("ficha-nombre", a.Nombre)); ht.Add(L("ficha-remate", a.Remate));

                var stats = new VisualElement(); stats.AddToClassList("ficha-stats"); stats.pickingMode = PickingMode.Ignore; ficha.Add(stats);
                VisualElement Stat(out Label num, string txt, bool ult)
                {
                    var st = new VisualElement(); st.AddToClassList("ficha-stat"); if (ult) st.AddToClassList("ficha-stat--ult"); st.pickingMode = PickingMode.Ignore;
                    num = L("ficha-num", ""); st.Add(num); st.Add(L("ficha-num-txt", txt));
                    return st;
                }
                stats.Add(Stat(out fichaTasa, "por segundo", false));
                stats.Add(Stat(out fichaHecho, "hecho en total", true));

                var ritmo = new VisualElement(); ritmo.AddToClassList("ficha-sec"); ritmo.pickingMode = PickingMode.Ignore; ficha.Add(ritmo);
                ritmo.Add(L("ficha-label", $"Ritmo {lv} de {Peones.RitmoMax}"));
                float ahora = Peones.Cosecha(S, i);
                ritmo.Add(L("ficha-sub", $"{Economy.Num(ahora, 1)} s por planta" + (max ? "" : $" → {Economy.Num(ahora * Peones.RitmoCosecha, 1)} s")));
                var fila = new VisualElement(); fila.AddToClassList("ficha-fila"); fila.pickingMode = PickingMode.Ignore; ritmo.Add(fila);
                var mejorar = Btn(max ? "Al máximo" : "Mejorar · " + Economy.Money(cost), () => { if (g.MejorarEmpleado(i)) fichaKey = null; });
                mejorar.SetEnabled(!max && !falta);
                fila.Add(mejorar);
                if (falta) fila.Add(L("cartel-need", "Te faltan " + Economy.Money(cost - S.money)));

                var donde = new VisualElement(); donde.AddToClassList("ficha-sec"); donde.pickingMode = PickingMode.Ignore; ficha.Add(donde);
                donde.Add(L("ficha-label", "Zona"));
                var opciones = new VisualElement(); opciones.AddToClassList("ficha-corrales"); opciones.pickingMode = PickingMode.Ignore; donde.Add(opciones);
                void Opcion(int c)
                {
                    var o = new VisualElement(); o.AddToClassList("opc");
                    if (c < 0) { o.AddToClassList("opc-libre"); o.Add(L("opc-libre-txt", "Libre")); }
                    else { var pic = RazaPic(c, 38, 3, 2); pic.style.marginRight = 0; o.Add(pic); o.tooltip = Razas.Nombres[c]; }
                    // Libre los desmarca a todos; cada corral se marca y se desmarca por separado
                    o.EnableInClassList("is-elegido", c < 0 ? zona == 0 : Peones.Marcado(S, i, c));
                    o.RegisterCallback<ClickEvent>(_ => { if (c < 0 ? g.AsignarEmpleado(i, -1) : g.AlternarZona(i, c)) { fichaKey = null; equipoT = 0; } });
                    opciones.Add(o);
                }
                Opcion(-1);
                for (int c = 0; c < Razas.Count; c++) if (S.Plantas(c) > 0) Opcion(c);
                donde.Add(L("ficha-sub", Peones.ZonaTexto(S, i)));
                if (abiertos != 1) donde.Add(L("ficha-sub", "Podés marcar más de un corral."));

                ficha.Add(Pie((new[] { "Tab" }, "cerrar")));
            }
            var p = g.cuadrilla.De(i);
            fichaTasa.text = HudLogic.PorSegundo(p ? p.Tasa.PorSegundo(S.time) : 0);
            fichaHecho.text = Economy.Money(Peones.Hecho(S, i));
        }

        public void Toast(string msg, float secs)
        {
            if (toasts == null) return;
            foreach (var t in toastList) if (t.l.text == msg) return;
            var l = L("toast", msg); toasts.Add(l); toastList.Add((l, secs));
            if (toastList.Count > 3) { toastList[0].l.RemoveFromHierarchy(); toastList.RemoveAt(0); }
        }

        VisualElement bubble, say; Label bubbleText, sayText, bubbleName, sayName;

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
        public void Speech(string full, int shown, Vector3 anchor, Vector3 gordoFwd, float alpha, string quien = "Gordo")
        {
            if (root == null || bubble == null) return;
            if (string.IsNullOrEmpty(full) || alpha <= 0) { bubble.style.opacity = 0; say.style.opacity = 0; return; }
            shown = Mathf.Clamp(shown, 0, full.Length);
            if (bubbleName.text != quien) { bubbleName.text = quien; sayName.text = quien; }
            string txt = full.Substring(0, shown) + (shown < full.Length ? "<alpha=#00>" + full.Substring(shown) : "");
            var cam = g.player.cam;
            Vector3 vp = cam.WorldToViewportPoint(anchor);
            float dist = Vector3.Distance(cam.transform.position, anchor);
            bool inFront = Vector3.Dot(cam.transform.position - anchor, gordoFwd) > 0;
            bool near = inFront && vp.z > 0 && dist < 18f && vp.x > 0.12f && vp.x < 0.88f && vp.y > 0.25f && vp.y < 1.02f && !g.ShopOpen;
            if (near)
            {
                var size = root.layout.size;
                // el globo cuelga arriba del punto: con la cabeza cerca del borde de arriba, baja hasta que entra entero
                float bh = bubble.resolvedStyle.height; if (float.IsNaN(bh) || bh < 1) bh = 90f;
                bubble.style.left = vp.x * size.x; bubble.style.top = Mathf.Max(Mathf.Max(70f, bh + 16f), (1 - vp.y) * size.y);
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
            PoderesTick();
            DeudaTick(dt);
            TutorialTick(dt);
            HumedadTick();
            PedidoTick(dt);
            HongosHudTick(dt);
            EquipoTick(dt);
            TimbaTick(dt);

            if (g.ui.Any || g.Fundiendo) SetPrompt("", "");
            else if (g.EnCasa)
            {
                if (g.NearSalida) SetPrompt("E", "Salir al campo");
                else if (g.NearSilla) SetPrompt("E", "Sentarse con el brujo");
                else if (g.NearSillaBJ) SetPrompt("E", "Sentarse a la mesa de blackjack");
                else SetPrompt("", "");
            }
            else if (HongosPrompt()) { }   // línea hongos: el montacargas con paradas y la galería (HudHongos.cs)
            else if (g.Montado) SetPrompt("", "");
            else if (MovilPrompt()) { }
            else if (g.EnCueva)
            {
                if (PromptLineaCueva()) { }   // línea cueva: la vagoneta y las geodas (HudAdminCueva.cs)
                else if (g.NearMontacargas) SetPrompt("E", g.Carga.N > 0 ? $"Subir al campo · R manda la carga ({g.Carga.N}/{Macetas.Cap(S)})" : "Subir al campo");
                else if (g.NearTablero) SetPrompt("E", "Tablero");
                else if (g.NearCama) SetPrompt("E", "Dormir hasta mañana");
                else if (g.NearPizarron) SetPrompt("", Rancho.Hay(S) ? $"Pedido: {Rancho.Frase(S)} · {Rancho.Cuenta(S)} · {Rancho.Queda(S)}" : Rancho.Abierto(S) ? "Pedidos · mañana hay más" : "Pedidos · prendé un grupo de macetas");
                else if (S.bag > 0 && g.JaulaToma && Vector3.Distance(g.player.transform.position, g.JaulaBoca) < 5f) SetPrompt("Clic der.", "Tirá a la jaula");
                else if (g.Carga.Enviada) SetPrompt("", "La jaula está arriba, vendiendo");
                else SetPrompt("", "");
            }
            else if (g.NearTrampilla) { if (Cueva.Abierta(S)) { if (g.Mc.Viajando) SetPrompt("", ""); else SetPrompt("E", "Bajar a la cueva"); } else SetPrompt("", "La trampilla · tiene candado"); }
            else if (g.NearPuertaCasa) { if (Casa.Abierta(S)) SetPrompt("E", "Entrar a la casa"); else SetPrompt("", "La casa del Gordo · todavía no te invitó"); }
            else if (g.NearHallazgo) HallazgoPrompt();
            else if (PromptRadio()) { }   // HudRadio.cs: mismo orden que la E en Game.Update
            else if (g.NearAspiRota) AspiRotaPrompt();
            else if (g.NearCanilla) CanillaPrompt();
            else if (g.shopSpot && Vector3.Distance(g.player.transform.position, g.shopSpot.position) < 2.6f) SetPrompt("E", "Mostrador");
            else if (g.NearCartel >= 0) CartelPrompt(g.NearCartel);
            else if (g.NearTolvaRota) TolvaRotaPrompt();
            else if (g.ConManguera) SetPrompt("1", g.regando ? "Guardar la manguera" : "Clic izq. riega · 1 guarda la manguera");
            else if (g.ConGomera) SetPrompt("1", g.Tension > 0 ? "Soltá para tirar" : "Mantené el clic para estirar · 1 guarda la gomera");
            else if (S.bag > 0 && g.DistTolva < 4f) SetPrompt("Clic der.", g.HopEsCano ? "Tirá al caño" : "Tirá a la tolva");
            else SetPrompt("", "");
            // el subtítulo del Gordo va arriba de la indicación: la tarjeta del cartel llega a tener tres renglones
            float ph = promptBox.childCount > 0 ? promptBox.resolvedStyle.height : 0;
            say.style.bottom = Mathf.Max(118f, 30f + (float.IsNaN(ph) ? 0 : ph) + 14f);
            CasaTick(dt);
            BlackjackTick();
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
        sealed class Ring { public VisualElement el, ring; public Label t; public float g; public bool moja; }
        readonly List<Ring> ringPool = new List<Ring>();
        readonly List<(float d, Plant p, Vector3 vp)> near = new List<(float, Plant, Vector3)>();
        readonly List<Vector2> placed = new List<Vector2>();
        const int MaxRings = 24;
        static readonly Color RingRiel = new Color(0.114f, 0.071f, 0.035f, 0.55f), RingHecho = new Color(1f, 0.965f, 0.886f), RingMojada = new Color(0.55f, 0.85f, 1f);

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
                p.lineWidth = 3.5f; p.lineCap = LineCap.Round; p.strokeColor = r.moja ? RingMojada : RingHecho;   // celeste mientras está mojada
                p.BeginPath(); p.Arc(c, 11, Angle.Degrees(-90), Angle.Degrees(-90 + 360 * Mathf.Clamp01(r.g))); p.Stroke();
            };
            r.t = L("rebrote-t", ""); r.el.Add(r.t);
            ringPool.Add(r); return r;
        }

        void RingsTick()
        {
            int used = 0;
            if (!g.ui.Any && !g.Abajo && g.field != null && root.panel != null)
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
                    r.g = p.g; r.moja = p.moja > 0; r.ring.MarkDirtyRepaint();
                    r.t.style.display = cerca && used <= Barrido.AnillosConTexto ? DisplayStyle.Flex : DisplayStyle.None;   // tras un corte grande, los segundos solo en los más cercanos
                    if (cerca) r.t.text = HudLogic.RingSegundos(p.g, Riego.RebroteVisto(Economy.Rebrote(S, p.raza), p.moja > 0, Riego.ConAspersor(S, p.raza))) + " s";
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
