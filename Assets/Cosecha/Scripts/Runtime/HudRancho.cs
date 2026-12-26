// El rancho de la cueva en el HUD (CAPITULO2 tanda 5, Rancho.cs).
// - El pedido del pizarrón es una ficha de lo pendiente (Pendientes.cs, HudPendientes.cs): la raza, cuánto llevás de
//   lo que pide, una barra y cuántas noches le quedan. Solo abajo y con un pedido corriendo.
// - El sueño: sobre el negro, una línea chica que dice que pasa la noche.
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        VisualElement suenoBox;

        // Va arriba del negro de la puerta (BuildBrujo): se arma después.
        void BuildSueno(VisualElement r)
        {
            suenoBox = new VisualElement(); suenoBox.AddToClassList("sueno"); suenoBox.pickingMode = PickingMode.Ignore; r.Add(suenoBox);
            suenoBox.Add(L("sueno-text", "Pasa la noche en el rancho"));
            suenoBox.style.display = DisplayStyle.None;
        }

        public void Sueno(bool on) { if (suenoBox != null) suenoBox.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; }

        void SuenoTick()
        {
            // el texto del sueño aparece con el negro y se va antes de que vuelva la luz
            if (suenoBox != null && suenoBox.style.display == DisplayStyle.Flex) suenoBox.style.opacity = Mathf.Clamp01((g.Negro - 0.6f) / 0.4f);
        }
    }
}
