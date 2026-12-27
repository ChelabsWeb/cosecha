// El panel de admin (F1, Admin.cs): atajos para probar. La misma crema ancha del mostrador, sin el Gordo ni las
// pestañas: una grilla de tarjetas con el botón a la derecha. Nada de lo que se aprieta acá se cobra.
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        VisualElement adminScrim, adminList; Label adminMoney; ScrollView adminScroll;

        void BuildAdmin(VisualElement r)
        {
            adminScrim = new VisualElement(); adminScrim.AddToClassList("scrim"); adminScrim.AddToClassList("scrim--crema");
            adminScrim.AddToClassList("mostrador"); adminScrim.AddToClassList("admin");
            adminScrim.style.display = DisplayStyle.None; r.Add(adminScrim);
            var caja = Caja(true, out var inner); adminScrim.Add(caja);
            var head = new VisualElement(); head.AddToClassList("cabecera"); inner.Add(head);
            head.Add(L("tablero-titulo", "Admin"));
            head.Add(L("admin-sub", "Atajos para probar. Nada de esto se cobra."));
            var gap = new VisualElement(); gap.style.flexGrow = 1; head.Add(gap);
            adminMoney = L("shop-money", "$0"); head.Add(adminMoney);
            head.Add(CloseButton(() => g.OpenAdmin(false)));

            var body = new VisualElement(); body.AddToClassList("mostrador-cuerpo"); inner.Add(body);
            adminScroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, mouseWheelScrollSize = 90 };
            adminScroll.AddToClassList("grilla-scroll"); body.Add(adminScroll);
            adminList = adminScroll.contentContainer; adminList.AddToClassList("grilla");
            inner.Add(Pie((new[] { "Clic" }, "aplicar"), (new[] { "F1", "Esc" }, "cerrar")));
        }

        public void ShowAdmin(bool open)
        {
            if (adminScrim == null) return;
            bool was = adminScrim.style.display == DisplayStyle.Flex;
            adminScrim.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            if (open && !was) { RefreshAdmin(); adminScroll.scrollOffset = Vector2.zero; }
        }

        // Para las capturas: baja la lista.
        public void AdminBajar(float y) { if (adminScroll != null) adminScroll.scrollOffset = new Vector2(0, y); }

        // El botón chico del mostrador, con el ancho según el texto (el botón no lo calcula solo: ver UpdateShop).
        static Button AdminBtn(string texto, System.Action accion, params string[] cls)
        {
            var b = Btn(texto, accion, cls); b.AddToClassList("btn--small");
            b.style.minWidth = Mathf.Max(116, 44 + 17 * texto.Length);
            return b;
        }

        // Una tarjeta: nombre y una línea; a la derecha la etiqueta (si no hay nada para hacer) o los botones.
        VisualElement AdminFila(string nombre, string desc, string hecho, params (string texto, System.Action accion)[] botones)
        {
            var row = Row(nombre, desc, out _);
            if (hecho != null) { row.AddToClassList("is-max"); row.Add(L("item-tag", hecho)); }
            else foreach (var (texto, accion) in botones) row.Add(AdminBtn(texto, accion));
            adminList.Add(row);
            return row;
        }

        // La tarjeta de algo que se compra (herramienta, mejora, aspersor, lámpara): la misma lectura que el mostrador.
        void AdminClave(string k)
        {
            var S = g.S; var up = Economy.Up(k); var tool = Economy.Tool(k);
            g.CanBuy(k, out _, out string bloqueado);
            bool tope = bloqueado == "Al máximo", tengo = bloqueado == "Comprado" || bloqueado == "Instalado";
            bool trabado = bloqueado != null && !tope && !tengo;
            bool cueva = Macetas.Es(k); int asp = Riego.CorralDe(k);
            string nombre = cueva ? Macetas.Nombre(S, k) : Tienda.Nombre(k, S);
            string desc = trabado ? bloqueado
                        : tool != null ? tool.Desc
                        : cueva ? Macetas.Efecto(S, k)
                        : asp >= 0 ? "Ese corral rebrota más rápido, para siempre."
                        : Economy.Effect(S, k);
            var row = Row(nombre, desc, out var tx);
            row.EnableInClassList("is-max", tope || tengo); row.EnableInClassList("is-locked", trabado);
            int max = up != null ? up.Max : Macetas.GrupoDe(k) >= 0 ? Macetas.LuzMax : 0;
            if (max > 0)
            {
                var pips = new VisualElement(); pips.AddToClassList("pips"); tx[0].Add(pips);
                for (int i = 0; i < max; i++) { var pip = new VisualElement(); pip.AddToClassList("pip"); pip.EnableInClassList("pip--on", i < S.Lv(k)); pips.Add(pip); }
            }
            if (tope) row.Add(L("item-tag", "Completo"));
            else if (tengo) row.Add(L("item-tag", "Lo tenés"));
            else if (trabado) row.Add(L("item-tag", "Bloqueado"));
            else if (tool != null || asp >= 0 || Macetas.SemillaDe(k) >= 0) row.Add(AdminBtn("Dar", () => g.AdminComprar(k)));
            else
            {
                row.Add(AdminBtn("+1", () => g.AdminComprar(k)));
                row.Add(AdminBtn("Al máximo", () => g.AdminAlMaximo(k), "btn--choco"));
            }
            adminList.Add(row);
        }

        public void RefreshAdmin()
        {
            if (adminList == null || g == null || adminScrim.style.display != DisplayStyle.Flex) return;
            var S = g.S;
            adminList.Clear();
            adminMoney.text = Economy.Money(S.money);

            // arriba de todo, para que quien entra a probar lo encuentre sin buscar
            adminList.Add(L("section", "Todo junto"));
            AdminFila("Desbloquear todo", "El juego entero: la deuda saldada, la casa del Gordo, la cueva y todo comprado. O solo la chacra, que deja la deuda: siguen las cuotas y los encargos.",
                      null, ("Todo el juego", g.AdminTodoElJuego), ("Solo la chacra", g.AdminTodo)).AddToClassList("item--grupo");

            adminList.Add(L("section", "Plata"));
            var plata = AdminFila("Sumar plata", "Se suma a la que tenés. No cuenta como plata ganada.", null);
            plata.AddToClassList("item--grupo");
            foreach (float m in Admin.Montos) { float mm = m; plata.Add(AdminBtn("+" + Economy.Money(m), () => g.AdminPlata(mm))); }

            adminList.Add(L("section", "Avance"));
            if (Deuda.Saldada(S)) AdminFila("Deuda saldada", "La trampilla de la cueva ya no tiene candado.", "Hecho");
            else AdminFila(Deuda.Nombre(S), "La da por pagada. La última cuota abre la cueva.", null,
                           ("Pagar", () => g.AdminComprar(Deuda.Key)), ("Saldar todo", g.AdminSaldar));
            if (!Deuda.Saldada(S))
                AdminFila("Reloj de la cuota", Deuda.Vencida(S) ? $"Vencida, con {S.recargos} de {Deuda.MaxRecargos} recargos." : $"Vence en {Encargos.Reloj(Deuda.Vence(S))}. Vencida, el Gordo le suma 10 % cada 2 minutos.", null,
                          ("Dejarle 1:05", () => g.AdminPlazo(65)), ("Vencerla", () => g.AdminPlazo(0)));
            AdminFila("Metas de cogollos", Metas.Todas(S) ? "Las cumpliste todas." : $"Llevás {Metas.Dato(S)}. Lo deja justo en la meta: el premio llega al cerrar el panel.",
                      Metas.Todas(S) ? "Hecho" : Metas.Llego(S) ? "Cerrá el panel" : null, ("Llegar", g.AdminMeta));
            int c = Admin.ProximoCorral(S);
            if (c < 0) AdminFila("Razas", "Los seis corrales están abiertos.", "Hecho");
            else AdminFila("Abrir " + Razas.Nombres[c], "El próximo corral, con su tarjeta de raza nueva.", null, ("Abrir", () => g.AdminComprar(Economy.KeyCorral(c))));
            bool llenos = true; for (int i = 0; i < Razas.Count; i++) if (S.Plantas(i) > 0 && S.Plantas(i) < Economy.PlantasMax) llenos = false;
            AdminFila("Llenar los corrales", $"Los corrales abiertos pasan a {Economy.PlantasMax} plantas.", llenos ? "Hecho" : null, ("Llenar", g.AdminLlenar));
            if (S.mayor + 1 >= Economy.Mayor.Length) AdminFila("Venta por " + Economy.Escalon(S).Nombre, "El escalón más alto de la venta por mayor.", "Hecho");
            else { var e = Economy.Mayor[S.mayor + 1]; AdminFila("Venta por " + e.Nombre, $"Junta de a {e.Junta} y paga ×{Economy.Num(e.Mult, 1)}.", null, ("Subir", () => g.AdminComprar(Economy.KeyMayor))); }
            AdminFila("La casa del Gordo", "La puerta del club: la mesa del brujo y el blackjack.", Casa.Abierta(S) ? "Abierta" : null, ("Abrir", g.AdminCasa));
            AdminFila("Papel de armar", "El Gordo lo tira a los 3 minutos de partida. Con G te armás uno.", S.papel > 0 ? "Lo tenés" : null, ("Dar", g.AdminPapel));
            if (Peones.Cuantos(S) > 0)
                AdminFila("Ritmo de la cuadrilla", $"Cada empleado contratado pasa al nivel {Peones.RitmoMax} de ritmo.", Admin.RitmoFalta(S) ? null : "Hecho", ("Al máximo", g.AdminRitmo));
            // línea chacra, vuelta 2: la tierra curtida (el premio que queda por barrer el mismo corral)
            AdminFila("Tierra curtida", $"Barrer curte el corral: {Barrido.CurtidoPorciento(1)} más por nivel. Hoy, {Admin.CurtidoResumen(S)}.", null,
                      ("Subir", () => g.AdminCurtir(true)), ("A cero", () => g.AdminCurtir(false)));

            adminList.Add(L("section", "En el momento"));
            AdminFila("Madurar las plantas", "Todas listas para cosechar, las de arriba y las de la cueva.", null, ("Madurar", g.AdminMadurar));
            if (Peones.Cuantos(S) > 0)   // línea chacra, vuelta 2
                AdminFila("Llamar a la cuadrilla", $"Todos al corral más cercano por {Llamado.Dura:0} segundos. Jugando, con C.", null, ("Llamarlos", g.AdminLlamar));
            if (Cotorras.Activas(S)) AdminFila("Cotorras", "Baja la bandada ya, a un corral con plantas maduras.", null, ("Llamarlas", g.AdminCotorras));
            AdminFila("Cogollos especiales", $"Todas las plantas maduran con el de arriba dorado (×{Economy.Num(Economy.GoldMult, 0)}) o multicolor (×{Economy.Num(Economy.ArcoMult, 0)}).", null,
                      ("Dorados", () => g.AdminEspecial(false)), ("Multicolores", () => g.AdminEspecial(true))).AddToClassList("item--grupo");
            AdminFila("Llenar el tanque", "Lo que llevás encima, hasta el tope, de la mejor raza que tengas.", null, ("Llenar", g.AdminTanque));
            AdminFila("Hallazgos", "Aparece uno al lado de una planta.", null,
                      (Hallazgos.Nombre(Hallazgo.Copo), () => g.AdminHallazgo(Hallazgo.Copo)), (Hallazgos.Nombre(Hallazgo.Barra), () => g.AdminHallazgo(Hallazgo.Barra))).AddToClassList("item--grupo");
            AdminMovil();
            AdminPistaccio();   // línea mascota (al final de este archivo)

            if (Encargos.Activos(S))
                AdminFila("Encargo del Gordo", Encargos.Hay(S) ? Encargos.Frase(S) + "." : "Te lo pide ya, sin esperar el reloj. Dura mientras haya deuda.",
                          Encargos.Hay(S) ? "En curso" : null, ("Pedir uno", g.AdminEncargo));
            if (Rancho.Abierto(S))
            {
                AdminFila("Pedido del pizarrón", Rancho.Hay(S) ? Rancho.Frase(S) + "." : "Aparece escrito en el rancho de la cueva, sin dormir.",
                          Rancho.Hay(S) ? "Escrito" : null, ("Escribir uno", g.AdminPedido));
                AdminFila("Humedad de la cueva", "Llena el medidor de los grupos prendidos: lo que está maduro se va llenando de moho.", null, ("Al tope", g.AdminHumedad));
                AdminCueva();   // línea cueva: razas, vagoneta y geodas (HudAdminCueva.cs)
            }

            AdminInterfaz();   // línea hud (HudAdminInterfaz.cs): plata grande y tanque casi lleno

            adminList.Add(L("section", "Herramientas"));
            foreach (var k in Admin.Herramientas()) AdminClave(k);
            adminList.Add(L("section", "Mejoras"));
            foreach (var k in Admin.Mejoras()) AdminClave(k);
            if (Riego.Tiene(S))
            {
                adminList.Add(L("section", "Aspersores"));
                foreach (var k in Admin.Aspersores()) AdminClave(k);
            }
            if (Cueva.Abierta(S))
            {
                adminList.Add(L("section", "La cueva"));
                foreach (var k in Admin.DeLaCueva()) AdminClave(k);
            }
            AdminHongos();   // línea hongos (HudHongos.cs)
        }

        // ---- línea mascota: Pistaccio (Game.Pistaccio.cs). Un botón por reacción; arranca cuando se cierra el panel. ----
        VisualElement filaPistaccio;
        public void AdminVerPistaccio() { if (adminScroll != null && filaPistaccio != null) adminScroll.ScrollTo(filaPistaccio); }
        void AdminPistaccio()
        {
            if (!g.pistaccio) return;
            filaPistaccio = AdminFila("Pistaccio", Pistaccio.Estado(g.Pista) + " Elegí una reacción y cerrá el panel para verla.", null,
                      (Pistaccio.Nombre(Reaccion.Habla), () => g.AdminPistaccio(Reaccion.Habla)), (Pistaccio.Nombre(Reaccion.Contento), () => g.AdminPistaccio(Reaccion.Contento)),
                      (Pistaccio.Nombre(Reaccion.Susto), () => g.AdminPistaccio(Reaccion.Susto)), (Pistaccio.Nombre(Reaccion.Dormido), () => g.AdminPistaccio(Reaccion.Dormido)));
            filaPistaccio.AddToClassList("item--grupo");
        }
    }
}
