// El panel de cada local (28/12): a la derecha, el mueble del negocio con su cartel y las cosas en los estantes; a la
// izquierda se ve el local de verdad (la cámara se corre: Game.Tienda.cs) y, en el club, el Gordo con su globo.
// Un clic elige y la ficha de abajo cuenta qué hace; el botón, Enter u otro clic sobre lo prodElegido, lo compra.
// La cuota abre la libreta del fiado. Qué va en cada estante lo decide Vidriera.cs.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        VisualElement tienda, tiendaLienzo, local, vidriera, vidrieraMas, vitrinaFicha, shopTabs, shopPie, globo; Label localLetras, globoText;
        ScrollView vidrieraScroll; string temaPuesto;
        string prodElegido; Producto compro;            // lo prodElegido (Producto.Id) y lo último que compraste si ya no está en el estante
        List<Estante> estantes = new List<Estante>();
        sealed class Celda { public Producto p; public VisualElement el; public Label nombre, precio; }
        readonly List<Celda> celdas = new List<Celda>();
        Button fichaBoton; Label fichaFalta; string fichaFirma;

        static string Tema(Local l) => "tema--" + l.ToString().ToLowerInvariant();
        static string Letrero(Local l) => l == Local.Club ? "Club del Gordo" : Pueblo.Nombre(l);

        void BuildTienda(VisualElement r)
        {
            tienda = new VisualElement(); tienda.AddToClassList("scrim"); tienda.AddToClassList("scrim--local"); tienda.style.display = DisplayStyle.None; r.Add(tienda);
            tiendaLienzo = Img("lienzo"); tiendaLienzo.AddToClassList("lienzo--local"); tiendaLienzo.AddToClassList("mostrador"); tienda.Add(tiendaLienzo);
            tiendaLienzo.Add(Img("velo"));
            shopMoney = L("money", "$0"); shopMoney.AddToClassList("local-plata"); tiendaLienzo.Add(shopMoney);
            globo = Img("globo"); tiendaLienzo.Add(globo);
            globoText = L("globo-text", ""); globo.Add(globoText); globo.Add(Img("globo-cola"));

            local = Img("local"); tiendaLienzo.Add(local);
            local.Add(Mueble(out var fondo));
            vidrieraScroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, mouseWheelScrollSize = 90 };
            vidrieraScroll.AddToClassList("vidriera-scroll"); fondo.Add(vidrieraScroll);
            vidriera = vidrieraScroll.contentContainer; vidriera.AddToClassList("vidriera");
            vidrieraScroll.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => MedirFotos());
            vidriera.RegisterCallback<GeometryChangedEvent>(_ => AjustarFotos());
            vidrieraMas = Img("vidriera-mas"); vidrieraScroll.hierarchy.Add(vidrieraMas);   // la sombra que avisa que hay más abajo
            vitrinaFicha = new VisualElement(); vitrinaFicha.AddToClassList("vitrina-ficha"); fondo.Add(vitrinaFicha);
            BuildLibreta(fondo);

            local.Add(Cartel("", out localLetras, out var barra));
            // las pestañas del local abierto (hoy, solo el club: Venta y Timba), con un contador de lo que te alcanza
            shopTabs = new VisualElement(); shopTabs.AddToClassList("tabs"); shopTabs.AddToClassList("tabs--cartel"); barra.Add(shopTabs);
            for (int i = 0; i < Tienda.Pestanas; i++)
            {
                var p = (Pestana)i;
                var b = new Button(() => SetTab(p)) { text = "" }; b.AddToClassList("tab"); b.focusable = false; shopTabs.Add(b);
                b.Add(L("tab-label", Tienda.Titulos[i]));
                var n = L("tab-count", ""); b.Add(n);
                tabButtons.Add(b); tabCounts.Add(n);
            }
            barra.Add(CloseButton(() => g.OpenShop(false)));
            shopPie = Pie((new[] { "Tab" }, "pestaña"), (new[] { "Enter" }, "comprar"), (new[] { "E", "Esc" }, "cerrar"));
            shopPie.AddToClassList("pie--escena"); local.Add(shopPie);
        }

        public void ShowShop(bool open)
        {
            if (tienda == null) return;
            bool enTablero = open && g.EnTablero, enLocal = open && !g.EnTablero;
            bool nuevo = (enTablero && tablero.style.display != DisplayStyle.Flex) || (enLocal && tienda.style.display != DisplayStyle.Flex);
            tablero.style.display = enTablero ? DisplayStyle.Flex : DisplayStyle.None;
            tienda.style.display = enLocal ? DisplayStyle.Flex : DisplayStyle.None;
            if (!open) { boughtT = 0; libretaAbierta = false; }
            if (nuevo) { Reponer(); RefreshShop(); }
        }

        // Vuelve a elegir desde cero: al abrir un local o cambiar de pestaña.
        void Reponer()
        {
            compro = null; libretaAbierta = false; prodElegido = Vidriera.Elegida(Vidriera.De(g.S, tab));
            if (vidrieraScroll != null) vidrieraScroll.scrollOffset = Vector2.zero;
        }

        public Pestana Tab => tab;
        public void SetTab(Pestana p)
        {
            if (tab == p) return;
            tab = p; Reponer(); RefreshShop();
        }
        public void NextTab(bool atras) => SetTab(Tienda.Siguiente(tab, atras, g?.S));

        public void RefreshShop()
        {
            if (vidriera == null || g == null) return;
            rows.Clear();
            if (g.EnTablero) { shopList.Clear(); TableroRefresh(); UpdateShop(); return; }
            var S = g.S; var donde = Tienda.LocalDe(tab);
            if (!Tienda.Visible(S, tab)) { tab = Tienda.Primera(donde); Reponer(); }   // p. ej. la timba recién apagada
            string tema = Tema(donde);
            if (tema != temaPuesto) { if (temaPuesto != null) tiendaLienzo.RemoveFromClassList(temaPuesto); tiendaLienzo.AddToClassList(tema); temaPuesto = tema; }
            localLetras.text = Letrero(donde);
            for (int i = 0; i < tabButtons.Count; i++)
            {
                tabButtons[i].EnableInClassList("is-on", (int)tab == i);
                tabButtons[i].style.display = Tienda.LocalDe((Pestana)i) == donde && Tienda.Visible(S, (Pestana)i) ? DisplayStyle.Flex : DisplayStyle.None;
            }
            // una sola pestaña no se dibuja, ni la tecla para cambiarla; en la timba no hay nada para comprar con Enter
            bool varias = Tienda.Siguiente(tab, false, S) != tab, timba = tab == Pestana.Timba;
            shopTabs.style.display = varias ? DisplayStyle.Flex : DisplayStyle.None;
            shopPie[0].style.display = varias ? DisplayStyle.Flex : DisplayStyle.None;
            shopPie[1].style.display = timba ? DisplayStyle.None : DisplayStyle.Flex;
            globo.style.display = donde == Local.Club ? DisplayStyle.Flex : DisplayStyle.None;

            vidriera.Clear(); celdas.Clear();
            estantes = Vidriera.De(S, tab);
            if (prodElegido != null && Vidriera.Buscar(estantes, prodElegido) == null) prodElegido = null;
            if (timba) TimbaTab(vidriera);
            else if (estantes.Count == 0) vidriera.Add(L("vidriera-nada", "Ya compraste todo lo de este local"));
            foreach (var e in estantes) DibujarEstante(e);
            MedirFotos();
            UpdateShop();
        }

        void DibujarEstante(Estante e)
        {
            if (estantes.Count > 1) vidriera.Add(L("placa", e.Titulo));
            int cols = Vidriera.Columnas(e.Productos.Count, estantes.Count == 1);
            VisualElement fila = null;
            for (int i = 0; i < e.Productos.Count; i++)
            {
                if (i % cols == 0)
                {
                    fila = new VisualElement(); fila.AddToClassList("renglon"); vidriera.Add(fila);
                    var tabla = Img("estante"); tabla.Add(Img("estante-sombra")); fila.Add(tabla);
                }
                var p = e.Productos[i];
                var b = new Button(() => Tocar(p.Id)) { text = "", focusable = false }; b.AddToClassList("prod"); b.style.width = Length.Percent(100f / cols); fila.Add(b);
                var foto = Img("prod-foto"); b.Add(foto);
                var tag = Img("prod-tag"); b.Add(tag);
                var c = new Celda { p = p, el = b, nombre = L("prod-nombre", p.Nombre), precio = L("prod-precio", "") };
                tag.Add(c.nombre); tag.Add(c.precio);
                celdas.Add(c);
            }
        }

        // El alto de las fotos sale del lugar que hay: con la interfaz grande se achican antes de tener que bajar.
        float fotoAlto;
        void MedirFotos()
        {
            float alto = vidrieraScroll.contentViewport.layout.height; if (float.IsNaN(alto) || alto < 50) alto = 620f;
            ajustes = 0; PonerFotos(Vidriera.Foto(estantes, alto));
        }

        // Ya dibujado se corrige con lo que ocupa de verdad (dos vueltas como mucho: al cambiar la foto se vuelve a medir).
        int ajustes;
        void AjustarFotos()
        {
            float alto = vidrieraScroll.contentViewport.layout.height, todo = vidriera.layout.height;
            if (celdas.Count == 0 || ajustes >= 2 || float.IsNaN(alto) || float.IsNaN(todo) || alto < 50) return;
            int filas = 0; foreach (var e in estantes) filas += Vidriera.Filas(e.Productos.Count, estantes.Count == 1);
            float f = Vidriera.FotoMedida(filas, alto, todo - filas * fotoAlto);
            if (Mathf.Abs(f - fotoAlto) < 1f) return;
            ajustes++; PonerFotos(f);
        }

        void PonerFotos(float alto)
        {
            fotoAlto = alto;
            foreach (var c in celdas)
            {
                var foto = c.el[0]; foto.style.height = fotoAlto; foto.Clear();
                foto.Add(Img("prod-foco")); foto.Add(Foto(c.p, fotoAlto - 6));
                c.el.parent[0].style.top = fotoAlto;
            }
        }

        // Una cosa dibujada para entrar en ese alto: su ícono, el sobre de semillas de una raza o la foto del empleado.
        static VisualElement Foto(Producto p, float alto)
        {
            if (p.Cara >= 0)
            {
                var pol = Img("polaroid"); float lado = Mathf.Min(alto - 22, 138);
                var cara = Img("polaroid-cara"); cara.AddToClassList(HudLogic.ClaseRetrato(Peones.De(p.Cara).Modelo)); cara.style.backgroundColor = Peones.De(p.Cara).Camisa;
                cara.style.width = lado; cara.style.height = lado; pol.Add(cara);
                return pol;
            }
            if (p.Icono == null)
            {
                var sobre = Img("sobre"); sobre.style.height = alto; sobre.style.width = alto * 0.78f; if (p.Estado != EstadoProd.Trabado) sobre.style.backgroundColor = Razas.Hex(Razas.Cuerpo[p.Raza]);
                sobre.Add(Img("sobre-tapa")); sobre.Add(RazaPic(p.Raza, alto * 0.56f, 4, 0, p.Estado == EstadoProd.Trabado));
                return sobre;
            }
            var ic = Img("prod-ic"); ic.AddToClassList("ic--" + p.Icono); ic.style.height = alto;
            if (p.Raza >= 0) { var de = RazaPic(p.Raza, 34, 3, 0); de.AddToClassList("prod-raza"); ic.Add(de); }   // de qué corral es el aspersor
            return ic;
        }

        // ───────── elegir y comprar ─────────
        void Tocar(string id)
        {
            var p = Vidriera.Buscar(estantes, id); if (p == null) return;
            if (p.Clave == Deuda.Key) { VerLibreta(true); return; }
            if (prodElegido == id) { Comprar(p); return; }
            Elegir(id); g.sfx?.Cambio();
        }
        public void Elegir(string id) { prodElegido = id; compro = null; UpdateShop(); }
        // Enter: lo prodElegido, o la cuota si está abierta la libreta.
        public void ComprarElegido()
        {
            if (g.EnTablero) return;
            if (libretaAbierta) PagarCuota(); else Comprar(Vidriera.Buscar(estantes, prodElegido));
        }
        void Comprar(Producto p)
        {
            if (p == null || !p.SeCompra || p.Estado != EstadoProd.Alcanza) return;
            compro = p; boughtName = Tienda.Nombre(p.Clave, g.S); boughtT = 4f;     // antes de comprar: g.Buy ya redibuja
            if (!g.Buy(p.Clave)) { compro = null; boughtT = 0; }
        }

        static readonly string[] Estados = { "is-alcanza", "is-falta", "is-trabado", "is-completo" };

        // Precios y estados se actualizan solos mientras el local está abierto (los empleados siguen vendiendo).
        void UpdateShop()
        {
            var S = g.S;
            if (g.EnTablero) { UpdateTablero(); return; }
            shopMoney.text = Economy.Money(S.money);
            estantes = Vidriera.De(S, tab);
            foreach (var c in celdas)
            {
                c.p = Vidriera.Buscar(estantes, c.p.Id) ?? c.p;
                for (int i = 0; i < Estados.Length; i++) c.el.EnableInClassList(Estados[i], i == (int)c.p.Estado);
                c.el.EnableInClassList("is-elegido", c.p.Id == prodElegido);
                c.nombre.text = c.p.Nombre; c.precio.text = c.p.Etiqueta;
            }
            for (int i = 0; i < tabCounts.Count; i++)
            {
                int n = (int)tab == i ? 0 : Tienda.Alcanzan(S, (Pestana)i);
                tabCounts[i].text = n.ToString();
                tabCounts[i].style.display = n > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }
            FichaUpdate(); LibretaUpdate();
            ((Label)shopPie[1][1]).text = libretaAbierta ? "pagar" : "comprar"; ((Label)shopPie[2][2]).text = libretaAbierta ? "volver" : "cerrar";
            globoText.text = GordoDice();
        }

        void FichaUpdate()
        {
            var S = g.S; var p = Vidriera.Buscar(estantes, prodElegido); bool recien = p == null && compro != null;
            var ver = p ?? compro;
            vitrinaFicha.style.display = tab == Pestana.Timba || ver == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (ver == null) return;
            string firma = $"{ver.Id}|{recien}|{ver.Clave}|{ver.Nivel}|{ver.Desc}|{ver.Motivo}|{ver.Estado <= EstadoProd.Falta}|{ver.Cara}";
            if (firma != fichaFirma)
            {
                fichaFirma = firma; vitrinaFicha.Clear(); fichaBoton = null; fichaFalta = null;
                var pic = Img("vitrina-pic"); pic.Add(Foto(ver, 100)); vitrinaFicha.Add(pic);
                var tx = Img("vitrina-txt"); vitrinaFicha.Add(tx);
                var top = Img("item-top"); tx.Add(top);
                top.Add(L("vitrina-nombre", recien ? "Compraste " + ver.Nombre : ver.Nombre));
                if (ver.Tope > 0 && ver.Raza < 0)
                {
                    var pips = Img("pips"); top.Add(pips);
                    for (int i = 0; i < ver.Tope; i++) { var pip = Img("pip"); pip.EnableInClassList("pip--on", i < ver.Nivel + (recien ? 1 : 0)); pips.Add(pip); }
                }
                var desc = L("vitrina-desc", ver.Desc); desc.EnableInClassList("es-larga", ver.Desc.Length > 78); tx.Add(desc);   // tres renglones: letra un punto más chica
                if (ver.Raza >= 0 && ver.Tope > 0)      // cuánto del corral está plantado
                {
                    var riel = Img("surcos"); tx.Add(riel); var lleno = Img("surcos-lleno"); lleno.style.width = Length.Percent(100f * ver.Nivel / ver.Tope); riel.Add(lleno);
                }
                if (!recien)
                {
                    var der = new VisualElement(); der.AddToClassList("vitrina-der"); vitrinaFicha.Add(der);
                    if (ver.SeCompra)
                    {
                        fichaFalta = L("item-need", ""); fichaFalta.AddToClassList("vitrina-falta"); der.Add(fichaFalta);
                        fichaBoton = Btn("", () => Comprar(Vidriera.Buscar(estantes, prodElegido)), "btn--compra"); der.Add(fichaBoton);
                    }
                    else der.Add(L("vitrina-tag", ver.Estado == EstadoProd.Completo ? ver.Etiqueta : ver.Motivo));
                }
            }
            if (fichaBoton == null) return;
            bool ok = ver.Estado == EstadoProd.Alcanza; string t = ver.Verbo + " " + Economy.Money(ver.Costo);
            if (fichaBoton.text != t) { fichaBoton.text = t; fichaBoton.style.minWidth = 60 + 15 * t.Length; }   // el ancho no se recalcula al cambiar el texto
            fichaBoton.SetEnabled(ok);
            fichaFalta.style.display = ok ? DisplayStyle.None : DisplayStyle.Flex;
            if (!ok) fichaFalta.text = "Te faltan " + Economy.Money(ver.Costo - S.money);
        }

        // Lo que dice el Gordo en el mostrador: lo último que compraste, el tanque lleno o lo próximo que te alcanza.
        string GordoDice()
        {
            var S = g.S;
            bool hay = Tienda.Proximo(S, out string nombre, out float costo, out string afuera);
            return HudLogic.GordoFrase(boughtT > 0 ? boughtName : null, S.bag, Economy.Capacity(S), S.money, hay ? nombre : null, costo, Tienda.Donde(afuera), afuera == AspiRota.Item);
        }

        // La sombra de abajo se ve mientras quede algo sin mostrar.
        public float VidrieraSobra => vidriera.layout.height - vidrieraScroll.contentViewport.layout.height;
        void VidrieraTick()
        {
            if (vidrieraMas == null) return;
            // la barra, solo si de verdad sobra (el resplandor de lo elegido se asoma unos px y la hacía aparecer)
            vidrieraScroll.verticalScrollerVisibility = VidrieraSobra > 2f ? ScrollerVisibility.AlwaysVisible : ScrollerVisibility.Hidden;
            vidrieraMas.style.display = VidrieraSobra - vidrieraScroll.scrollOffset.y > 12f ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // Qué parte del ancho de la pantalla queda libre a la izquierda del mueble (la cámara encuadra ahí).
        public float Libre { get; private set; } = Vidriera.Libre(Ajustes.AnchoBase);

        // El globo va arriba de la cabeza del Gordo y no se mete abajo del mueble ni de la plata.
        public void GloboEn(Vector3 cabeza)
        {
            if (globo == null || tienda.style.display != DisplayStyle.Flex || globo.style.display == DisplayStyle.None) return;
            var vp = g.player.cam.WorldToViewportPoint(cabeza);
            float W = tiendaLienzo.layout.width, H = tiendaLienzo.layout.height, w = globo.layout.width, h = globo.layout.height;
            if (float.IsNaN(W) || float.IsNaN(w) || vp.z <= 0) return;
            float hasta = W - local.layout.width + 4;
            float x = Mathf.Clamp(vp.x * W - w * 0.5f, 28, Mathf.Max(28, hasta - w)), y = Mathf.Max(104, (1 - vp.y) * H - h - 22);
            globo.style.left = x; globo.style.top = y;
            globo[1].style.left = Mathf.Clamp(vp.x * W - x - 13, 24, w - 50);
            globo.style.maxWidth = Mathf.Min(420, hasta - 40);
        }

        // Para las capturas: baja todo.
        public void ShopAlFinal()
        {
            var s = g.EnTablero ? shopScroll : vidrieraScroll;
            if (s != null) s.scrollOffset = new Vector2(0, 100000);
        }

        // ───────── la libreta del fiado ─────────
        VisualElement libreta, libretaCuotas; Label libretaResta, libretaCuota, libretaFalta; Button libretaPagar, libretaTirar; bool libretaAbierta;

        void BuildLibreta(VisualElement fondo)
        {
            libreta = new VisualElement(); libreta.AddToClassList("libreta"); libreta.style.display = DisplayStyle.None; fondo.Add(libreta);
            var hoja = new VisualElement(); hoja.AddToClassList("libreta-hoja"); libreta.Add(hoja);
            hoja.Add(Img("libreta-cuadros")); hoja.Add(Img("libreta-lomo"));
            var izq = new VisualElement(); izq.AddToClassList("libreta-izq"); hoja.Add(izq);
            izq.Add(L("libreta-titulo", "La deuda"));
            libretaResta = L("libreta-text", ""); izq.Add(libretaResta);
            libretaCuota = L("libreta-text", ""); libretaCuota.AddToClassList("libreta-text--cuota"); izq.Add(libretaCuota);
            libretaFalta = L("item-need", ""); libretaFalta.AddToClassList("vitrina-falta"); izq.Add(libretaFalta);
            libretaPagar = Btn("", PagarCuota, "btn--compra"); izq.Add(libretaPagar);
            libretaTirar = Btn(Billetazo.Boton, () => g.SacarFajo(), "libreta-tirar"); izq.Add(libretaTirar);
            izq.Add(Btn("Volver a los estantes", () => VerLibreta(false), "btn--choco", "libreta-volver"));
            libretaCuotas = Img("libreta-cuotas"); hoja.Add(libretaCuotas);
            for (int i = 0; i < Deuda.Cuotas; i++)
            {
                var c = Img("cuota"); libretaCuotas.Add(c);
                c.Add(L("cuota-n", (i + 1).ToString())); c.Add(L("cuota-monto", ""));
            }
        }

        public bool LibretaAbierta => libretaAbierta;
        public void VerLibreta(bool abrir) { if (libretaAbierta == abrir) return; libretaAbierta = abrir; g.sfx?.Cambio(); UpdateShop(); }

        void PagarCuota()
        {
            if (!Deuda.PuedePagar(g.S)) return;
            boughtT = 0; g.Buy(Deuda.Key);
        }

        void LibretaUpdate()
        {
            var S = g.S;
            if (tab != Pestana.Venta) libretaAbierta = false;
            libreta.style.display = libretaAbierta ? DisplayStyle.Flex : DisplayStyle.None;
            if (!libretaAbierta) return;
            bool saldada = Deuda.Saldada(S), puede = Deuda.PuedePagar(S);
            libretaResta.text = Vidriera.LibretaResta(S); libretaCuota.text = Vidriera.LibretaCuota(S);
            for (int i = 0; i < Deuda.Cuotas; i++)
            {
                var c = libretaCuotas[i]; var est = Vidriera.Cuota(S, i);
                c.EnableInClassList("is-pagada", est == EstadoEscalon.Hecho); c.EnableInClassList("is-actual", est == EstadoEscalon.Actual);
                ((Label)c[1]).text = est == EstadoEscalon.Hecho ? "Pagada" : Economy.Money(est == EstadoEscalon.Actual ? Deuda.Proxima(S) : Deuda.Monto[i]);
            }
            libretaPagar.style.display = saldada ? DisplayStyle.None : DisplayStyle.Flex;
            libretaPagar.text = "Pagar " + Economy.Money(Deuda.Proxima(S)); libretaPagar.style.minWidth = 64 + 16 * libretaPagar.text.Length;
            libretaPagar.SetEnabled(puede);
            libretaTirar.style.display = puede ? DisplayStyle.Flex : DisplayStyle.None;
            libretaFalta.style.display = saldada || puede ? DisplayStyle.None : DisplayStyle.Flex;
            libretaFalta.text = "Te faltan " + Economy.Money(Deuda.Proxima(S) - S.money);
        }
    }
}
