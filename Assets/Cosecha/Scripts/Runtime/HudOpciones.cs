// Línea hud (25/12): Opciones. Por ahora, la lista de teclas, que sale de la tabla única (Teclas.cs): nombre a la
// izquierda y las teclas dibujadas a la derecha, en dos columnas con una raya fina entre renglones.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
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
    }
}
