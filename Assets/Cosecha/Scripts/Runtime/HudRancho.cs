// El rancho de la cueva en el HUD (CAPITULO2 tanda 5, Rancho.cs).
// - El pedido del pizarrón: la misma píldora de papel que el encargo del Gordo (la raza, cuánto llevás de lo que pide
//   y una barra), pero en vez del reloj dice cuántas noches le quedan. Solo abajo y con un pedido corriendo.
// - El sueño: sobre el negro, una línea chica que dice que pasa la noche.
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        VisualElement pedBox, pedFill, pedPic, suenoBox;
        Label pedText, pedCuenta, pedNoches;
        int pedPicRaza = -1;
        float pedPulso;

        void BuildPedido(VisualElement izq)
        {
            pedBox = new VisualElement(); pedBox.AddToClassList("encargo"); pedBox.AddToClassList("encargo--pedido"); pedBox.pickingMode = PickingMode.Ignore; izq.Add(pedBox);
            var col = new VisualElement(); col.AddToClassList("encargo-col"); col.pickingMode = PickingMode.Ignore; pedBox.Add(col);
            pedText = L("encargo-text", ""); col.Add(pedText);
            var fila = new VisualElement(); fila.AddToClassList("encargo-fila"); fila.pickingMode = PickingMode.Ignore; col.Add(fila);
            pedCuenta = L("encargo-cuenta", ""); fila.Add(pedCuenta);
            var et = new VisualElement(); et.AddToClassList("encargo-track"); et.pickingMode = PickingMode.Ignore; fila.Add(et);
            pedFill = new VisualElement(); pedFill.AddToClassList("encargo-fill"); pedFill.pickingMode = PickingMode.Ignore; et.Add(pedFill);
            pedNoches = L("encargo-reloj", ""); fila.Add(pedNoches);
            pedBox.style.display = DisplayStyle.None;
        }

        // Va arriba del negro de la puerta (BuildBrujo): se arma después.
        void BuildSueno(VisualElement r)
        {
            suenoBox = new VisualElement(); suenoBox.AddToClassList("sueno"); suenoBox.pickingMode = PickingMode.Ignore; r.Add(suenoBox);
            suenoBox.Add(L("sueno-text", "Pasa la noche en el rancho"));
            suenoBox.style.display = DisplayStyle.None;
        }

        public void PedidoPulso() => pedPulso = Pulso;

        public void Sueno(bool on) { if (suenoBox != null) suenoBox.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; }

        void PedidoTick(float dt)
        {
            if (pedBox == null) return;
            var S = g.S;
            bool ver = g.EnCueva && Rancho.Hay(S);
            pedBox.style.display = ver ? DisplayStyle.Flex : DisplayStyle.None;
            if (ver)
            {
                int r = Rancho.Raza(S);
                if (r != pedPicRaza)
                {
                    pedPicRaza = r;
                    pedPic?.RemoveFromHierarchy();
                    pedPic = RazaPic(r, 30, 3, 2); pedBox.Insert(0, pedPic);
                }
                pedText.text = "Pedido: " + Rancho.Frase(S);
                pedCuenta.text = Rancho.Cuenta(S);
                pedFill.style.width = Length.Percent(Rancho.Avance(S) * 100);
                pedNoches.text = Rancho.Queda(S);
                pedNoches.EnableInClassList("is-apuro", S.ranNoches <= 1);
            }
            pedPulso = Mathf.Max(0, pedPulso - dt);
            Latir(pedBox, pedPulso);
            // el texto del sueño aparece con el negro y se va antes de que vuelva la luz
            if (suenoBox != null && suenoBox.style.display == DisplayStyle.Flex) suenoBox.style.opacity = Mathf.Clamp01((g.Negro - 0.6f) / 0.4f);
        }
    }
}
