// Línea hud (25/12, HUD_PASADA.md tanda 2): la columna de la izquierda, en tres zonas fijas.
// 1) La plata y, al lado, los estados chicos (el pegue y los power ups).
// 2) La carga: una sola píldora para «lo que llevás». Arriba y en las macetas es el tanque, con un tramo por raza; en
//    la galería de hongos es la canasta, con la misma forma y un tramo por especie. Avisa en naranja desde el 85 % y en
//    rojo, con la palabra, cuando ya no entra nada. Al lado va lo que vale la canasta.
// 3) Lo pendiente: hasta tres fichas ordenadas por apuro (Pendientes.cs): la cuota con sus cuatro estados, el encargo
//    del Gordo, el pedido del pizarrón, la humedad, que aparece solo cuando un grupo se acerca al moho, y la meta.
// Debajo quedan, por ahora, los primeros pasos (HudTutorial.cs). La esquina de abajo a la izquierda queda libre.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        VisualElement colIzq, filaPlata, estados, filaCarga, carga, cargaLado, pendBox;
        Label cargaNombre, cargaNum, cargaDe, cargaLadoText;
        int cargaFirma = -1, canVisto = -1; float canGolpe;

        sealed class FichaUi
        {
            public VisualElement el, pic, track, fill; public Label titulo, dato, cola, monto;
            public int raza = -1; public float pulso;
        }
        readonly FichaUi[] fichas = new FichaUi[6];
        readonly List<Pendientes.Ficha> pendLista = new List<Pendientes.Ficha>();
        int pendOrden = -1; float pendT;
        const float Pulso = 0.5f;

        static VisualElement Caja(string cls)
        {
            var e = new VisualElement(); e.AddToClassList(cls); e.pickingMode = PickingMode.Ignore; return e;
        }

        void BuildColumna()
        {
            colIzq = Caja("hud-col"); root.Add(colIzq);

            // 1) la plata y los estados chicos
            filaPlata = Caja("hud-fila"); colIzq.Add(filaPlata);
            money = L("money", "$0"); filaPlata.Add(money);
            estados = Caja("hud-estados"); filaPlata.Add(estados);
            pegueBox = Caja("pegue"); estados.Add(pegueBox);
            pegueText = L("pegue-text", ""); pegueBox.Add(pegueText);
            var pk = Caja("pegue-key"); pegueBox.Add(pk);
            pk.Add(Key(Teclas.Fumar)); pegueKeyText = L("pegue-key-text", "cortar"); pk.Add(pegueKeyText);
            pegueTirar = Caja("pegue-key"); pegueBox.Add(pegueTirar);
            pegueTirar.Add(Key("Clic")); pegueTirar.Add(L("pegue-key-text", "tirar"));
            poderAzucar = Poder("hallazgo-pic--copo", out poderAzucarText); estados.Add(poderAzucar);
            poderDubai = Poder("hallazgo-pic--barra", out poderDubaiText); estados.Add(poderDubai);

            // 2) la carga
            filaCarga = Caja("hud-fila"); colIzq.Add(filaCarga);
            carga = Caja("pz-carga"); filaCarga.Add(carga);
            cargaNombre = L("pz-carga-nombre", "Tanque"); carga.Add(cargaNombre);
            bagTrack = Caja("pz-carga-track"); carga.Add(bagTrack);
            cargaNum = L("pz-carga-num", "0"); carga.Add(cargaNum);
            cargaDe = L("pz-carga-de", "/10"); carga.Add(cargaDe);
            bagFull = L("pz-carga-lleno", "Lleno"); carga.Add(bagFull);
            cargaLado = Caja("pz-ficha"); cargaLado.AddToClassList("sin-monto"); cargaLado.AddToClassList("hud-lado"); filaCarga.Add(cargaLado);
            cargaLadoText = L("pz-dato", ""); cargaLado.Add(cargaLadoText);
            cargaLado.style.display = DisplayStyle.None;

            // 3) lo pendiente
            pendBox = Caja("hud-pend"); colIzq.Add(pendBox);
            fichas[(int)Pendientes.Tipo.Cuota] = Ficha(false, true, true, "pz-fill");
            fichas[(int)Pendientes.Tipo.Encargo] = Ficha(true, true, false, "pz-fill--hoja");
            fichas[(int)Pendientes.Tipo.Pedido] = Ficha(true, true, false, "pz-fill--hoja");
            var moho = fichas[(int)Pendientes.Tipo.Moho] = Ficha(false, false, false, null);
            var gota = Caja("pz-gota"); gota.generateVisualContent += DibujarGota; moho.el.Insert(0, gota); moho.pic = gota;

            fichas[(int)Pendientes.Tipo.Acoplado] = Ficha(false, true, false, "pz-fill--hoja");
            fichas[(int)Pendientes.Tipo.Acoplado].cola.style.display = DisplayStyle.None;
            fichas[(int)Pendientes.Tipo.Meta] = Ficha(false, true, false, "pz-fill--oro");
            fichas[(int)Pendientes.Tipo.Meta].cola.style.display = DisplayStyle.None;

            BuildTutorial(colIzq);   // HudTutorial.cs: los primeros pasos, hasta que los termina o los saltea con T
        }

        // Una ficha de pendiente: [foto] título · dato · [barra] · cola · [monto]. Lo que no lleva, no se arma.
        FichaUi Ficha(bool conFoto, bool conBarra, bool conMonto, string fill)
        {
            var f = new FichaUi { el = Caja("pz-ficha") };
            if (conFoto) f.el.AddToClassList("con-foto");
            if (!conMonto) f.el.AddToClassList("sin-monto");
            f.titulo = L("pz-titulo", ""); f.el.Add(f.titulo);
            f.dato = L("pz-dato", ""); f.el.Add(f.dato);
            if (conBarra)
            {
                f.track = Caja("pz-track"); f.el.Add(f.track);
                f.fill = Caja("pz-fill"); if (fill != "pz-fill") f.fill.AddToClassList(fill); f.track.Add(f.fill);
                f.cola = L("pz-dato", ""); f.cola.AddToClassList("pz-dato--cola"); f.el.Add(f.cola);
            }
            if (conMonto) { f.monto = L("pz-monto", ""); f.el.Add(f.monto); }
            return f;
        }

        // La gota de la humedad, dibujada (no hay ícono en el proyecto): toma el color del estado.
        void DibujarGota(MeshGenerationContext ctx)
        {
            var r = ctx.visualElement.contentRect; var p = ctx.painter2D;
            float w = r.width, h = r.height, cx = w * 0.5f, rad = w * 0.5f;
            p.fillColor = ctx.visualElement.resolvedStyle.color;
            p.BeginPath();
            p.MoveTo(new Vector2(cx, 0));
            p.BezierCurveTo(new Vector2(cx + rad * 0.2f, h * 0.3f), new Vector2(w, h * 0.42f), new Vector2(w, h - rad));
            p.Arc(new Vector2(cx, h - rad), rad, 0, 180);
            p.BezierCurveTo(new Vector2(0, h * 0.42f), new Vector2(cx - rad * 0.2f, h * 0.3f), new Vector2(cx, 0));
            p.ClosePath(); p.Fill();
        }

        public void CuotaPulso() => fichas[(int)Pendientes.Tipo.Cuota].pulso = Pulso;
        public void EncargoPulso() => fichas[(int)Pendientes.Tipo.Encargo].pulso = Pulso;
        public void PedidoPulso() => fichas[(int)Pendientes.Tipo.Pedido].pulso = Pulso;

        public void AcopladoPulso() => fichas[(int)Pendientes.Tipo.Acoplado].pulso = Pulso;
        public void MetaPulso() => fichas[(int)Pendientes.Tipo.Meta].pulso = Pulso;

        // Crece a 1,08 y vuelve, como el latido de la plata pero más chico.
        static void Latir(VisualElement e, float t)
        {
            float u = 1 - t / Pulso, s = t > 0 && !Opciones.Actual.menosMovimiento ? 1 + 0.08f * Mathf.Sin(u * Mathf.PI) : 1;
            e.style.scale = new Scale(new Vector2(s, s));
        }

        // ───────── 2) la carga ─────────
        const float CargaAnchoFormas = 320f, SiglaAncho = 40f;   // con las siglas el riel se ensancha (Hud.uss: .pz-carga.con-formas)
        void CargaTick(float dt)
        {
            var S = g.S;
            bool galeria = g.EnHongos && !g.EnCasa;
            int enCanasta = Hongos.Abierto(S) ? Hongos.EnCanasta(S) : 0;
            int llevo = galeria ? enCanasta : S.bag, cap = galeria ? Hongos.Cap(S) : Economy.Capacity(S);

            bool formas = Opciones.Actual.formas;
            carga.EnableInClassList("con-formas", formas);
            // los tramos: por raza en el tanque (en el orden en que entraron), por especie en la canasta
            if (galeria)
            {
                tramos.Clear();
                for (int e = 0; e < Hongos.Especies && cap > 0; e++) if (S.canasta[e] > 0) tramos.Add(new HudLogic.Tramo(e, S.canasta[e] / (float)cap));
            }
            else HudLogic.Tramos(g.Tank, cap, HudLogic.MaxTramos, tramos);
            int segs = 0;
            foreach (var t in tramos)
            {
                if (segs >= bagSegs.Count) { var e = Caja("bag-seg"); bagTrack.Add(e); bagSegs.Add(e); }
                var seg = bagSegs[segs++];
                seg.style.display = DisplayStyle.Flex;
                seg.style.width = Length.Percent(100f * t.frac);
                Color color = galeria ? Hongos.Colores[t.raza] : Razas.TanqueColor(t.raza);
                seg.style.backgroundColor = color;
                // formas además de colores (Opciones → Accesibilidad): la sigla de la raza, si el tramo es ancho como para leerla
                bool sigla = formas && t.frac * CargaAnchoFormas >= SiglaAncho;
                var letra = seg.childCount > 0 ? seg[0] as Label : null;
                if (sigla && letra == null) { letra = L("bag-sigla", ""); seg.Add(letra); }
                if (letra != null)
                {
                    letra.style.display = sigla ? DisplayStyle.Flex : DisplayStyle.None;
                    if (sigla)
                    {
                        string s = HudLogic.Sigla(galeria ? Hongos.Nombres[t.raza] : Razas.Nombres[t.raza]);
                        if (letra.text != s) letra.text = s;
                        letra.EnableInClassList("sobre-oscuro", HudLogic.EsOscuro(color));
                    }
                }
            }
            for (int i = segs; i < bagSegs.Count; i++) bagSegs[i].style.display = DisplayStyle.None;

            // el golpe de la canasta al juntar (de a muchos)
            if (galeria && enCanasta > canVisto && canVisto >= 0) canGolpe = 1;
            canVisto = galeria ? enCanasta : -1;
            canGolpe = Mathf.MoveTowards(canGolpe, 0, dt * 6f);
            carga.style.scale = new Scale(Vector3.one * (1 + 0.05f * canGolpe));

            // los textos, solo si cambió algo
            bool conCanasta = !galeria && enCanasta > 0 && g.EnCueva && !g.EnCasa;
            int firma = llevo + cap * 1009 + (galeria ? 1 : 0) * 7 + (int)g.Tool * 131 + enCanasta * 1000003 + S.canastaRaros * 7919 + (conCanasta ? 3 : 0) + Mathf.RoundToInt(S.canastaValor) * 17;
            if (firma == cargaFirma) return;
            cargaFirma = firma;
            cargaNombre.text = galeria ? "Canasta" : Economy.BagName(g.Tool);
            cargaNum.text = Economy.Num(llevo, 0);
            cargaDe.text = "/" + Economy.Num(cap, 0);
            var estado = HudLogic.EstadoCarga(llevo, cap);
            carga.EnableInClassList("es-casi", estado == HudLogic.Carga.Casi);
            carga.EnableInClassList("es-lleno", estado == HudLogic.Carga.Llena);
            bagFull.style.display = estado == HudLogic.Carga.Llena ? DisplayStyle.Flex : DisplayStyle.None;
            bagFull.text = galeria ? "Llena" : "Lleno";

            string lado = HudLogic.LadoCanasta(galeria, conCanasta, enCanasta, estado == HudLogic.Carga.Llena, S.canastaValor, S.canastaRaros);
            cargaLado.style.display = lado.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            cargaLadoText.text = lado;
        }

        // ───────── 3) lo pendiente ─────────
        void PendientesTick(float dt)
        {
            if (pendBox == null) return;
            var S = g.S;
            bool abajo = g.EnCueva && !g.EnCasa;
            Pendientes.Lista(S, abajo, pendLista);
            int orden = 0; foreach (var f in pendLista) orden = orden * 7 + (int)f.Tipo + 1;
            if (orden != pendOrden)
            {
                pendOrden = orden; pendT = 0;
                foreach (var f in fichas) f.el.RemoveFromHierarchy();
                foreach (var f in pendLista) pendBox.Add(fichas[(int)f.Tipo].el);
            }
            foreach (var f in fichas) { f.pulso = Mathf.Max(0, f.pulso - dt); Latir(f.el, f.pulso); }
            if ((pendT -= dt) > 0) return;
            pendT = 0.2f;   // los relojes van en segundos: no hace falta escribirlos en cada cuadro
            foreach (var p in pendLista)
            {
                var f = fichas[(int)p.Tipo];
                f.el.EnableInClassList("es-lista", p.Estado == Pendientes.Estado.Lista);
                f.el.EnableInClassList("es-aviso", p.Estado == Pendientes.Estado.Aviso);
                f.el.EnableInClassList("es-urgente", p.Estado == Pendientes.Estado.Urgente);
                switch (p.Tipo)
                {
                    case Pendientes.Tipo.Cuota:
                        f.titulo.text = Deuda.Nombre(S);
                        f.dato.text = Pendientes.CuotaDato(S);
                        bool barra = Pendientes.CuotaConBarra(S);
                        f.track.style.display = barra ? DisplayStyle.Flex : DisplayStyle.None;
                        if (barra) f.fill.style.width = Length.Percent(Deuda.Avance(S) * 100);
                        f.cola.style.display = DisplayStyle.None;
                        f.monto.text = Cifras.Hud(Deuda.Proxima(S));
                        f.monto.EnableInClassList("is-multa", S.multa > 0);
                        break;
                    case Pendientes.Tipo.Encargo:
                        Foto(f, Encargos.Raza(S));
                        f.titulo.text = Pendientes.EncargoTitulo(S);
                        f.dato.text = Pendientes.EncargoCuenta(S);
                        f.fill.style.width = Length.Percent(Encargos.Avance(S) * 100);
                        f.cola.text = Encargos.Reloj(S.encResta);
                        break;
                    case Pendientes.Tipo.Pedido:
                        Foto(f, Rancho.Raza(S));
                        f.titulo.text = Rancho.Frase(S);
                        f.dato.text = Rancho.Cuenta(S);
                        f.fill.style.width = Length.Percent(Rancho.Avance(S) * 100);
                        f.cola.text = Rancho.Queda(S);
                        break;
                    case Pendientes.Tipo.Moho:
                        var gr = Pendientes.Humedades(S);
                        f.titulo.text = Pendientes.MohoTitulo(gr);
                        f.dato.text = Pendientes.MohoDato(gr);
                        f.pic.MarkDirtyRepaint();
                        break;
                    case Pendientes.Tipo.Acoplado:
                        f.titulo.text = "Acoplado";
                        f.dato.text = p.Estado == Pendientes.Estado.Lista ? "lleno, volcalo" : Acoplado.Cuenta(S);
                        f.fill.style.width = Length.Percent(Acoplado.Avance(S) * 100);
                        break;
                    case Pendientes.Tipo.Meta:
                        f.titulo.text = "Meta";
                        f.dato.text = Metas.Dato(S);
                        f.fill.style.width = Length.Percent(Metas.Avance(S) * 100);
                        break;
                }
            }
        }

        // La foto de la raza a la izquierda de la ficha; se rehace solo si cambió la raza.
        void Foto(FichaUi f, int raza)
        {
            if (raza == f.raza || raza < 0) return;
            f.raza = raza;
            f.pic?.RemoveFromHierarchy();
            f.pic = RazaPic(raza, 26, 3, 2); f.el.Insert(0, f.pic);
        }

        // ───────── la humedad en el mundo: una marca sobre cada grupo en problemas ─────────
        VisualElement marcasBox; readonly VisualElement[] marcas = new VisualElement[Macetas.Grupos];
        readonly Label[] marcaDato = new Label[Macetas.Grupos];
        readonly Vector3[] marcaPos = new Vector3[Macetas.Grupos]; readonly int[] marcaN = new int[Macetas.Grupos];
        readonly Vector2[] marcaXY = new Vector2[Macetas.Grupos]; readonly bool[] marcaVe = new bool[Macetas.Grupos];
        const float MarcaAncho = 250f, MarcaLargo = 50f;   // lo que ocupa una marca en pantalla, con aire, para no encimarlas
        int marcaCuenta = -1; bool marcasALaVista;
        const float MarcaAlto = 1.7f;   // metros sobre las macetas del grupo

        void MarcasTick()
        {
            bool ver = g.EnCueva && !g.EnCasa && !g.EnHongos && !g.Montado && !g.ui.Any && g.field != null && g.field.cueva != null && root.panel != null;
            var gr = ver ? Pendientes.Humedades(g.S) : default;
            if (!ver || gr.Estado == Pendientes.Estado.Normal)
            {
                if (marcasALaVista) { marcasALaVista = false; foreach (var m in marcas) if (m != null) m.style.display = DisplayStyle.None; }
                return;
            }
            marcasALaVista = true;
            if (g.field.cueva.Count != marcaCuenta)
            {
                // dónde está cada grupo: el promedio de sus macetas plantadas
                marcaCuenta = g.field.cueva.Count;
                for (int i = 0; i < Macetas.Grupos; i++) { marcaPos[i] = Vector3.zero; marcaN[i] = 0; }
                foreach (var p in g.field.cueva) { int i = Macetas.Grupo(p.maceta); if (i < 0 || i >= Macetas.Grupos) continue; marcaPos[i] += p.root.position; marcaN[i]++; }
                for (int i = 0; i < Macetas.Grupos; i++) if (marcaN[i] > 0) marcaPos[i] /= marcaN[i];
            }
            if (marcasBox == null)
            {
                marcasBox = Caja("hud-marcas"); root.Insert(1, marcasBox);   // arriba de los anillos, debajo de todo lo demás
            }
            var cam = g.player.cam; var size = root.layout.size;
            bool moho = gr.Estado == Pendientes.Estado.Urgente;
            for (int i = 0; i < Macetas.Grupos; i++)
            {
                bool on = gr.Tiene(i) && marcaN[i] > 0;
                Vector3 vp = on ? cam.WorldToViewportPoint(marcaPos[i] + Vector3.up * MarcaAlto) : default;
                marcaVe[i] = on && vp.z > 0.5f && vp.x > 0.04f && vp.x < 0.96f && vp.y > 0.1f && vp.y < 0.92f;
                marcaXY[i] = new Vector2(vp.x * size.x, (1 - vp.y) * size.y);
            }
            HudLogic.Desencimar(marcaXY, marcaVe, MarcaAncho, MarcaLargo);
            for (int i = 0; i < Macetas.Grupos; i++)
            {
                if (!marcaVe[i]) { if (marcas[i] != null) marcas[i].style.display = DisplayStyle.None; continue; }
                if (marcas[i] == null)
                {
                    var m = marcas[i] = Caja("pz-marca"); marcasBox.Add(m);
                    var caja = Caja("pz-marca-caja"); m.Add(caja);
                    caja.Add(L("pz-titulo", "Grupo " + (i + 1)));
                    marcaDato[i] = L("pz-dato", ""); caja.Add(marcaDato[i]);
                    m.Add(Caja("pz-marca-punta"));
                }
                marcas[i].style.display = DisplayStyle.Flex;
                marcas[i].style.left = marcaXY[i].x; marcas[i].style.top = marcaXY[i].y;
                marcas[i].EnableInClassList("es-urgente", moho); marcas[i].EnableInClassList("es-aviso", !moho);
                string dato = moho ? "moho" : "casi moho";
                if (marcaDato[i].text != dato) marcaDato[i].text = dato;
            }
        }

        // ───────── los avisos de arriba no se enciman con la columna ─────────
        // Si una fila de la columna llega hasta donde empiezan los avisos (el pegue y dos power ups a la vez, o lo que
        // vale la canasta), los avisos bajan hasta pasarla.
        void AcomodarAvisos()
        {
            if (toasts == null || colIzq == null) return;
            float izq = toasts.layout.xMin - 12, top = AvisosTop;
            if (!float.IsNaN(izq) && izq > 0)
            {
                Vector2 o = colIzq.layout.position;
                foreach (var fila in colIzq.Children())
                {
                    if (fila.resolvedStyle.display == DisplayStyle.None) continue;
                    if (fila == pendBox)
                    {
                        foreach (var f in pendBox.Children())
                            if (o.x + fila.layout.xMin + f.layout.xMax > izq) top = Mathf.Max(top, o.y + fila.layout.yMin + f.layout.yMax + 8);
                    }
                    else if (fila != tutBox && o.x + fila.layout.xMax > izq) top = Mathf.Max(top, o.y + fila.layout.yMax + 4);
                }
            }
            if (Mathf.Abs(top - avisosTop) > 0.5f) { avisosTop = top; toasts.style.top = top; }
        }
        const float AvisosTop = 24;
        float avisosTop = AvisosTop;
    }
}
