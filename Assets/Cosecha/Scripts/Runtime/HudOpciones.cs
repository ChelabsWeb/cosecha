// Línea hud (25/12, tanda 6): Opciones en cinco pestañas (Juego, Sonido, Pantalla, Controles, Accesibilidad) y, en la
// pausa, la tarjeta de «dónde estabas». Tres piezas: el interruptor (Hud.Opcion), el grupo de opciones que se excluyen
// («100 % · 115 % · 130 %») y el deslizador. Las cuentas van en Ajustes.cs; lo que cambia en el juego, en Game.Hud.cs.
// La lista de teclas sale de la tabla única (Teclas.cs).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        // ───────── la lista de teclas ─────────
        VisualElement teclasIzq, teclasDer; string teclasFirma;
        readonly List<Teclas.Fila> teclasLista = new List<Teclas.Fila>();

        VisualElement ListaTeclas()
        {
            var caja = new VisualElement(); caja.AddToClassList("teclas"); caja.pickingMode = PickingMode.Ignore;
            teclasIzq = new VisualElement(); teclasIzq.AddToClassList("teclas-col"); teclasIzq.AddToClassList("teclas-col--izq"); teclasIzq.pickingMode = PickingMode.Ignore; caja.Add(teclasIzq);
            teclasDer = new VisualElement(); teclasDer.AddToClassList("teclas-col"); teclasDer.pickingMode = PickingMode.Ignore; caja.Add(teclasDer);
            teclasFirma = null;
            return caja;
        }

        // Se rehace solo si cambió lo que figura: sin fumar la G no va, y sin primeros pasos la T ya no saltea nada.
        void RefrescarTeclas()
        {
            if (teclasIzq == null) return;
            bool fumar = Opciones.Actual.fumar, tutorial = g != null && Tutorial.Visible(g.S);
            string firma = fumar + "|" + tutorial;
            if (firma == teclasFirma) return;
            teclasFirma = firma;
            Teclas.Lista(fumar, tutorial, teclasLista);
            teclasIzq.Clear(); teclasDer.Clear();
            int mitad = (teclasLista.Count + 1) / 2;
            for (int i = 0; i < teclasLista.Count; i++)
            {
                var f = teclasLista[i]; var col = i < mitad ? teclasIzq : teclasDer;
                var fila = new VisualElement(); fila.AddToClassList("tecla-fila"); fila.pickingMode = PickingMode.Ignore; col.Add(fila);
                if (i == mitad - 1 || i == teclasLista.Count - 1) fila.AddToClassList("tecla-fila--ultima");
                fila.Add(L("tecla-nombre", f.Nombre));
                if (f.Tambien != null) fila.Add(L("tecla-nota", "o " + f.Tambien));
                foreach (var t in f.Dibujo) fila.Add(Key(t));
            }
        }

        // ───────── las cinco pestañas ─────────
        public const int OpJuego = 0, OpSonido = 1, OpPantalla = 2, OpControles = 3, OpAcceso = 4;
        static readonly string[] OpPestanas = { "Juego", "Sonido", "Pantalla", "Controles", "Accesibilidad" };
        VisualElement opcionesScrim;
        readonly Button[] opTabs = new Button[OpPestanas.Length]; readonly VisualElement[] opPaneles = new VisualElement[OpPestanas.Length];
        int opTab;
        Button opInvertir, opFormas, opMenos;
        Desliz dzGeneral, dzMusica, dzEfectos, dzSens, dzFov;
        Segm sgTamano, sgModo, sgCalidad, sgCosechar;

        void BuildOpciones(VisualElement r)
        {
            opcionesScrim = new VisualElement(); opcionesScrim.AddToClassList("scrim"); opcionesScrim.AddToClassList("scrim--crema");
            opcionesScrim.style.display = DisplayStyle.None; r.Add(opcionesScrim);
            var caja = Caja(true, out var inner); opcionesScrim.Add(caja);
            var head = new VisualElement(); head.AddToClassList("cabecera"); inner.Add(head);
            head.Add(Img("rotulo-opciones"));
            var tabs = new VisualElement(); tabs.AddToClassList("tabs"); tabs.AddToClassList("tabs--opciones"); head.Add(tabs);
            for (int i = 0; i < OpPestanas.Length; i++)
            {
                int p = i;
                var b = new Button(() => OpcionesTab(p)) { text = "" }; b.AddToClassList("tab"); b.focusable = false; tabs.Add(b);
                b.Add(L("tab-label", OpPestanas[i])); opTabs[i] = b;
            }
            var gap = new VisualElement(); gap.style.flexGrow = 1; head.Add(gap);
            head.Add(CloseButton(() => g.OpenOpciones(false)));
            var body = new VisualElement(); body.AddToClassList("opciones-cuerpo"); inner.Add(body);
            for (int i = 0; i < OpPestanas.Length; i++)
            {
                opPaneles[i] = new VisualElement(); opPaneles[i].AddToClassList("opciones-panel"); body.Add(opPaneles[i]);
            }

            // Juego
            var ops = Tarjeta(Columna(opPaneles[OpJuego], "Partida"));
            opFumar = Opcion(ops, "Fumar", "Armarte uno con G y el pegue", () => g.SetFumar(!Opciones.Actual.fumar));
            opTimba = Opcion(ops, "Timba", "El d20 contra el Gordo en el mostrador", () => g.SetTimba(!Opciones.Actual.timba));
            ops = Tarjeta(Columna(opPaneles[OpJuego], "Ayuda"));
            opTuto = Opcion(ops, "Primeros pasos", TutoDesc, () => g.SetTutorial(!Tutorial.Visible(g.S)));

            // Sonido
            ops = Tarjeta(Columna(opPaneles[OpSonido], "Volumen")); ops.AddToClassList("opciones--parejas");   // los tres rieles arrancan en la misma línea
            dzGeneral = Deslizador(ops, "General", "Todo lo que suena", 0, 1, Ajustes.VolPaso, () => Opciones.Actual.volGeneral, v => Opciones.Actual.volGeneral = v, Ajustes.Pct);
            dzMusica = Deslizador(ops, "Música", "Los temas de fondo", 0, 1, Ajustes.VolPaso, () => Opciones.Actual.volMusica, v => Opciones.Actual.volMusica = v, Ajustes.Pct);
            dzEfectos = Deslizador(ops, "Efectos", "La aspiradora, Pistaccio, los avisos", 0, 1, Ajustes.VolPaso, () => Opciones.Actual.volEfectos, v => Opciones.Actual.volEfectos = v, Ajustes.Pct);
            Columna(opPaneles[OpSonido], null);   // la mitad derecha queda libre: los deslizadores no se estiran de punta a punta

            // Pantalla
            ops = Tarjeta(Columna(opPaneles[OpPantalla], "Pantalla"));
            sgModo = Segmento(ops, "Modo", "Pantalla completa o en una ventana", Ajustes.Modos, i => g.SetPantalla(i));
            sgCalidad = Segmento(ops, "Calidad", "Automática baja el detalle solo si el juego se traba", Ajustes.Calidades, i => g.Ajustar(o => o.calidad = i));
            ops = Tarjeta(Columna(opPaneles[OpPantalla], "Cámara"));
            dzFov = Deslizador(ops, "Campo de visión", "Cuánto se ve a los costados", Ajustes.FovMin, Ajustes.FovMax, Ajustes.FovPaso, () => Opciones.Actual.fov, v => Opciones.Actual.fov = v, Ajustes.FovTexto);
            MovilOpciones(ops);   // HudMovil.cs: tercera persona

            // Controles
            var izq = Columna(opPaneles[OpControles], "Mouse");
            ops = Tarjeta(izq);
            dzSens = Deslizador(ops, "Sensibilidad", null, Ajustes.SensMin, Ajustes.SensMax, Ajustes.SensPaso, () => Opciones.Actual.sensibilidad, v => Opciones.Actual.sensibilidad = v, Ajustes.SensTexto);
            opInvertir = Opcion(ops, "Invertir arriba y abajo", null, () => g.Ajustar(o => o.invertirY = !o.invertirY));
            var manos = L("section", "Manos"); manos.AddToClassList("section--otra"); izq.Add(manos);
            ops = Tarjeta(izq);
            sgCosechar = Segmento(ops, "Cosechar", "Mantener, o un toque prende y otro apaga", new[] { "Mantener", "Alternar" }, i => g.Ajustar(o => o.alternar = i == 1));
            var der = Columna(opPaneles[OpControles], "Teclas"); der.AddToClassList("opciones-col--teclas");
            der.Add(ListaTeclas());

            // Accesibilidad
            ops = Tarjeta(Columna(opPaneles[OpAcceso], "Leer"));
            sgTamano = Segmento(ops, "Tamaño de la interfaz", "Agranda todo: fichas, indicaciones y menús",
                                new[] { Ajustes.TamanoTexto(0), Ajustes.TamanoTexto(1), Ajustes.TamanoTexto(2) }, i => g.Ajustar(o => o.interfaz = i));
            opFormas = Opcion(ops, "Formas además de colores", "Cada raza lleva su sigla en el tanque y en la canasta", () => g.Ajustar(o => o.formas = !o.formas));
            ops = Tarjeta(Columna(opPaneles[OpAcceso], "Moverse"));
            opMenos = Opcion(ops, "Menos movimiento", "Sin vaivén del pegue ni sacudones de cámara", () => g.Ajustar(o => o.menosMovimiento = !o.menosMovimiento));

            // el modo de pantalla lo recuerda Unity: al arrancar, la opción muestra el que hay
            Opciones.Actual.pantalla = Screen.fullScreenMode == FullScreenMode.Windowed ? Ajustes.Ventana : Ajustes.Completa;
            OpcionesTab(opTab);
            RefreshOpciones();
            inner.Add(Pie((new[] { Teclas.Cuadrilla }, "pestaña"), (new[] { Teclas.Pausa }, "volver")));
        }

        static VisualElement Columna(VisualElement panel, string titulo)
        {
            var col = new VisualElement(); col.AddToClassList("opciones-col"); panel.Add(col);
            if (titulo != null) col.Add(L("section", titulo));
            return col;
        }
        static VisualElement Tarjeta(VisualElement col)
        {
            var t = new VisualElement(); t.AddToClassList("opciones"); col.Add(t); return t;
        }

        public void OpcionesTab(int i)
        {
            opTab = Mathf.Clamp(i, 0, OpPestanas.Length - 1);
            for (int k = 0; k < OpPestanas.Length; k++)
            {
                opTabs[k]?.EnableInClassList("is-on", k == opTab);
                if (opPaneles[k] != null) opPaneles[k].style.display = k == opTab ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        public void ShowOpciones(bool open)
        {
            if (opcionesScrim == null) return;
            opcionesScrim.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            if (open) RefreshOpciones();
            if (pauseScrim != null) pauseScrim.style.visibility = open ? Visibility.Hidden : Visibility.Visible;
        }

        // Con Opciones abierto, Tab pasa a la pestaña que sigue (y vuelve a la primera).
        void OpcionesTick()
        {
            if (opcionesScrim == null || opcionesScrim.resolvedStyle.display == DisplayStyle.None) return;
            var kb = Keyboard.current;
            if (kb != null && kb.tabKey.wasPressedThisFrame) OpcionesTab((opTab + 1) % OpPestanas.Length);
        }

        public void RefreshOpciones()
        {
            var o = Opciones.Actual;
            opFumar?.EnableInClassList("is-on", o.fumar);
            opTimba?.EnableInClassList("is-on", o.timba);
            opInvertir?.EnableInClassList("is-on", o.invertirY);
            opFormas?.EnableInClassList("is-on", o.formas);
            opMenos?.EnableInClassList("is-on", o.menosMovimiento);
            MovilRefreshOpciones();
            RefrescarTeclas();   // sin fumar la G no figura; sin primeros pasos, la T tampoco
            Pintar(dzGeneral); Pintar(dzMusica); Pintar(dzEfectos); Pintar(dzSens); Pintar(dzFov);
            Marcar(sgTamano, Ajustes.Tamano(o.interfaz, Screen.height));
            Marcar(sgModo, Ajustes.Modo(o.pantalla));
            Marcar(sgCalidad, Ajustes.CalidadDe(o.calidad));
            Marcar(sgCosechar, o.alternar ? 1 : 0);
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

        // ───────── pieza: opciones que se excluyen ─────────
        sealed class Segm { public Button[] ops; }

        static Segm Segmento(VisualElement into, string nombre, string desc, string[] textos, System.Action<int> elegir)
        {
            var fila = new VisualElement(); fila.AddToClassList("opcion"); fila.AddToClassList("opcion--fija"); into.Add(fila);
            var tx = new VisualElement(); tx.AddToClassList("opcion-txt"); tx.pickingMode = PickingMode.Ignore; fila.Add(tx);
            tx.Add(L("opcion-nombre", nombre)); if (desc != null) tx.Add(L("opcion-desc", desc));
            var seg = new VisualElement(); seg.AddToClassList("seg"); fila.Add(seg);
            var s = new Segm { ops = new Button[textos.Length] };
            for (int i = 0; i < textos.Length; i++)
            {
                int k = i;
                var b = new Button(() => elegir(k)) { text = textos[i] }; b.AddToClassList("seg-op"); b.focusable = false; seg.Add(b); s.ops[i] = b;
            }
            return s;
        }
        static void Marcar(Segm s, int cual)
        {
            if (s == null) return;
            for (int i = 0; i < s.ops.Length; i++) s.ops[i].EnableInClassList("is-on", i == cual);
        }

        // ───────── pieza: deslizador ─────────
        // Un riel fino con lo elegido en celeste y una perilla de papel. Se arrastra o se toca en cualquier punto.
        // Sin anillo de foco y sin pintar el fondo al pasar el mouse.
        sealed class Desliz
        {
            public VisualElement zona, lleno, perilla; public Label valor;
            public float min, max, paso; public System.Func<float> lee; public System.Action<float> pone; public System.Func<float, string> texto;
            public bool agarrado;
        }
        const float DeslizMargen = 16f;   // media perilla: el riel empieza y termina adentro de la zona que toma el mouse

        Desliz Deslizador(VisualElement into, string nombre, string desc, float min, float max, float paso,
                          System.Func<float> lee, System.Action<float> pone, System.Func<float, string> texto)
        {
            var d = new Desliz { min = min, max = max, paso = paso, lee = lee, pone = pone, texto = texto };
            var fila = new VisualElement(); fila.AddToClassList("opcion"); fila.AddToClassList("opcion--fija"); fila.AddToClassList("opcion--desliz"); into.Add(fila);
            var tx = new VisualElement(); tx.AddToClassList("opcion-txt"); tx.pickingMode = PickingMode.Ignore; fila.Add(tx);
            tx.Add(L("opcion-nombre", nombre)); if (desc != null) tx.Add(L("opcion-desc", desc));
            d.zona = new VisualElement(); d.zona.AddToClassList("desliz"); fila.Add(d.zona);
            var riel = new VisualElement(); riel.AddToClassList("desliz-riel"); riel.pickingMode = PickingMode.Ignore; d.zona.Add(riel);
            d.lleno = new VisualElement(); d.lleno.AddToClassList("desliz-lleno"); d.lleno.pickingMode = PickingMode.Ignore; riel.Add(d.lleno);
            d.perilla = new VisualElement(); d.perilla.AddToClassList("desliz-perilla"); d.perilla.pickingMode = PickingMode.Ignore; riel.Add(d.perilla);
            d.valor = L("desliz-valor", ""); fila.Add(d.valor);
            d.zona.RegisterCallback<PointerDownEvent>(e =>
            {
                d.agarrado = true; d.zona.CapturePointer(e.pointerId); d.zona.AddToClassList("is-agarrado");
                Mover(d, e.localPosition.x); e.StopPropagation();
            });
            d.zona.RegisterCallback<PointerMoveEvent>(e => { if (d.agarrado) Mover(d, e.localPosition.x); });
            d.zona.RegisterCallback<PointerUpEvent>(e => Soltar(d, e.pointerId));
            d.zona.RegisterCallback<PointerCaptureOutEvent>(_ => { d.agarrado = false; d.zona.RemoveFromClassList("is-agarrado"); });
            return d;
        }

        void Mover(Desliz d, float x)
        {
            float ancho = d.zona.resolvedStyle.width - 2 * DeslizMargen;
            if (float.IsNaN(ancho) || ancho <= 1) return;
            float v = Mathf.Lerp(d.min, d.max, Mathf.Clamp01((x - DeslizMargen) / ancho));
            v = Mathf.Clamp(Mathf.Round(v / d.paso) * d.paso, d.min, d.max);
            if (Mathf.Approximately(v, d.lee())) return;
            d.pone(v); g.AplicarAjustes(); Pintar(d);   // se oye y se ve mientras se arrastra; se guarda al soltar
        }
        void Soltar(Desliz d, int pointerId)
        {
            if (!d.agarrado) return;
            d.agarrado = false; d.zona.RemoveFromClassList("is-agarrado");
            if (d.zona.HasPointerCapture(pointerId)) d.zona.ReleasePointer(pointerId);
            g.Ajustar(null);
        }
        static void Pintar(Desliz d)
        {
            if (d == null) return;
            float v = d.lee(), t = Mathf.InverseLerp(d.min, d.max, v) * 100f;
            d.lleno.style.width = Length.Percent(t); d.perilla.style.left = Length.Percent(t);
            d.valor.text = d.texto(v);
        }
        // ───────── el tamaño de la interfaz ─────────
        // La interfaz se dibuja sobre un lienzo de 1920 × 1080 que se estira a la pantalla: achicar el lienzo agranda todo.
        // Se mira cada cuadro (es una comparación): si la ventana cambia de alto y el jugador nunca eligió, el paso cambia solo.
        int tamanoPuesto = -1; UIDocument docUi;
        public void AplicarTamano()
        {
            int paso = Ajustes.Tamano(Opciones.Actual.interfaz, Screen.height);
            if (paso == tamanoPuesto) return;
            if (!docUi)
            {
                docUi = GetComponent<UIDocument>(); if (!docUi || !docUi.panelSettings) return;
                // en el editor el archivo de ajustes del panel es el del proyecto: se trabaja sobre una copia para no ensuciarlo
                if (Application.isEditor) docUi.panelSettings = Instantiate(docUi.panelSettings);
            }
            tamanoPuesto = paso;
            docUi.panelSettings.referenceResolution = Ajustes.Lienzo(paso);
        }

        // El lienzo de ahora, en unidades de interfaz (las capturas lo anotan).
        public Vector2 Lienzo => root != null ? root.layout.size : Vector2.zero;

        // Las cajas de crema anchas (mostrador, opciones, mesas) nunca se cortan: si el lienzo quedó más chico que la
        // parte plana de la crema (interfaz al 130 % en una pantalla casi cuadrada), la caja se achica lo justo.
        const float CajaAncho = 1400f + 2 * 30f, CajaAlto = 730f + 2 * 20f;   // la parte plana de .caja-ancha-in, con un aire
        // La parte plana no está al medio de la imagen (350 px de borde a la izquierda, 290 a la derecha): con el lienzo
        // más angosto que la crema, la caja se corre hasta 30 px para que el contenido quede centrado en la pantalla.
        const float CajaCorrida = 30f;
        Vector2 encajeVisto;
        void EncajarCajas()
        {
            var lugar = root.layout.size;
            if (float.IsNaN(lugar.x) || lugar.x <= 0 || lugar == encajeVisto) return;
            encajeVisto = lugar;
            float k = Ajustes.Encaje(CajaAncho, CajaAlto, lugar.x, lugar.y);
            float corre = CajaCorrida * Mathf.Clamp01((Ajustes.AnchoBase - lugar.x) / (Ajustes.AnchoBase - Ajustes.Lienzo(Ajustes.Tamanos.Length - 1).x));
            root.parent.Query<VisualElement>(className: "caja-ancha").ForEach(c =>
            {
                if (k < 1f) c.style.scale = new Scale(new Vector3(k, k, 1)); else c.style.scale = StyleKeyword.Null;
                if (corre > 0.5f) c.style.translate = new Translate(-corre, 0); else c.style.translate = StyleKeyword.Null;
            });
        }

        // ───────── la pausa: dónde estabas ─────────
        VisualElement donde; Label dondeCuota, dondeCuotaDato, dondeDeuda, dondePartida; VisualElement dondeCuotaFila;

        void BuildDonde(VisualElement scrim)
        {
            donde = new VisualElement(); donde.AddToClassList("donde"); donde.pickingMode = PickingMode.Ignore; scrim.Add(donde);
            dondeCuotaFila = DondeFila("", out dondeCuota, out dondeCuotaDato);
            DondeFila("Deuda", out _, out dondeDeuda);
            var ult = DondeFila("Partida", out _, out dondePartida); ult.AddToClassList("donde-fila--ultima");
        }
        VisualElement DondeFila(string titulo, out Label nombre, out Label dato)
        {
            var f = new VisualElement(); f.AddToClassList("donde-fila"); f.pickingMode = PickingMode.Ignore; donde.Add(f);
            nombre = L("donde-nombre", titulo); f.Add(nombre);
            dato = L("donde-dato", ""); f.Add(dato);
            return f;
        }

        // Se llena al abrir la pausa (el juego está quieto: no hace falta seguirla cuadro a cuadro).
        void RefrescarDonde(bool ver)
        {
            if (donde == null) return;
            ver = ver && g != null && g.S != null && g.S.time > 0;
            donde.style.display = ver ? DisplayStyle.Flex : DisplayStyle.None;
            pauseScrim.EnableInClassList("con-donde", ver);
            if (!ver) return;
            var S = g.S; bool saldada = Deuda.Saldada(S);
            dondeCuotaFila.style.display = saldada ? DisplayStyle.None : DisplayStyle.Flex;
            if (!saldada)
            {
                dondeCuota.text = Deuda.Nombre(S);
                dondeCuotaDato.text = Economy.Money(Deuda.Proxima(S)) + " · " + Pendientes.CuotaPausa(S);
                dondeCuotaDato.EnableInClassList("es-urgente", Deuda.Vencida(S));
            }
            dondeDeuda.text = saldada ? "Saldada" : "Quedan " + Economy.Money(Deuda.Resta(S));
            dondePartida.text = Ajustes.Jugado(S.time) + " · " + Ajustes.Guardada(g.DesdeGuardado);
        }
    }
}
