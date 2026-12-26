// Línea hongos (25/12): lo que el HUD muestra de la galería de hongos. Las indicaciones del montacargas con sus
// paradas (E y H) y, más abajo, el contador de la canasta.
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        // Una indicación con varias teclas: «[E] Subir al campo · [H] A las macetas».
        void SetPromptTeclas(params string[] teclaTexto)
        {
            string id = "teclas|" + string.Join("|", teclaTexto);
            if (id == promptKey) return;
            promptKey = id; promptBox.Clear();
            var chip = new VisualElement(); chip.AddToClassList("prompt-chip"); chip.pickingMode = PickingMode.Ignore;
            for (int i = 0; i + 1 < teclaTexto.Length; i += 2)
            {
                if (!string.IsNullOrEmpty(teclaTexto[i])) chip.Add(Key(teclaTexto[i]));
                var t = L("prompt-text", teclaTexto[i + 1]);
                if (i + 3 < teclaTexto.Length) t.AddToClassList("prompt-text--sep");
                chip.Add(t);
            }
            promptBox.Add(chip);
        }

        static string NombreParada(int p) => p == Cueva.ParadaCampo ? "al campo" : p == Cueva.ParadaMacetas ? "a las macetas" : "a los hongos";

        // Las indicaciones de la línea hongos. Verdadero si puso la suya (y entonces el resto de la cadena no corre).
        bool HongosPrompt()
        {
            if (g.Montado || !g.cueva) return false;
            bool tres = Cueva.HongosAbiertos(g.S);
            if (g.EnCueva)
            {
                if (g.NearMontacargas && tres)
                {
                    if (!g.McAca) { SetPrompt("E", "Llamar el montacargas"); return true; }
                    int nivel = g.NivelJugador, otra = g.OtraParadaDestino;
                    const string e = "Subir al campo";
                    string h = (otra > nivel ? "Bajar " : "Subir ") + NombreParada(otra);
                    if (g.Carga.N > 0) SetPromptTeclas("E", e, "H", h, "R", $"Mandar la carga ({g.Carga.N})");
                    else SetPromptTeclas("E", e, "H", h);
                    return true;
                }
                if (g.EnHongos)
                {
                    if (g.NearMontacargas) return false;   // sin tres paradas no se llega acá; por las dudas, la de siempre
                    SetPrompt("", "");
                    return true;
                }
                return false;
            }
            if (g.NearTrampilla && tres && Cueva.Abierta(g.S) && !g.Mc.Viajando)
            {
                SetPromptTeclas("E", "Bajar a las macetas", "H", "Bajar a los hongos");
                return true;
            }
            return false;
        }
    }
}
