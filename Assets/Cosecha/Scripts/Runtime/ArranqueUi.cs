// Una carrera de Unity al arrancar (vista el 26/12, una vez en unas cien corridas): UI Toolkit guarda los nombres de estilo en una
// tabla común, y si el hilo que carga la escena y el principal la agrandan a la vez, UIDocument queda roto y el juego
// arranca sin interfaz. Acá esas clases se inicializan antes de que empiece a cargar la escena, en un solo hilo.
using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public static class ArranqueUi
    {
        public static readonly Type[] Clases =
        {
            typeof(VisualElement), typeof(TextElement), typeof(Label), typeof(Button), typeof(Image), typeof(ScrollView),
            typeof(Slider), typeof(PanelSettings), typeof(StyleSheet), typeof(UIDocument),
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Preparar()
        {
            foreach (var t in Clases) RuntimeHelpers.RunClassConstructor(t.TypeHandle);
        }
    }
}
