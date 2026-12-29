// Los primeros pasos en el HUD (Tutorial.cs): una tarjeta de papel en la columna de la izquierda, debajo de la cuota.
// Arriba, la etiqueta de chocolate con «Paso 2 de 6»; después qué hay que hacer, la tecla dibujada como tecla con una
// línea de ayuda (de A Short Hike: pocas palabras) y, si el paso es de juntar plata, cuánto falta (de Stardew, como las
// filas del mostrador). Abajo, siempre a la vista, la T que lo saltea. Late al pasar de paso, como la cuota.
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        VisualElement tutBox, tutTecla;
        Label tutCuenta, tutTitulo, tutTexto, tutFalta;
        int tutPaso = -1;
        float tutPulso;
        const string TutListo = "Ya sabés lo básico. Lo demás se descubre jugando.";

        void BuildTutorial(VisualElement izq)
        {
            tutBox = new VisualElement(); tutBox.AddToClassList("tuto"); tutBox.pickingMode = PickingMode.Ignore; izq.Add(tutBox);
            tutCuenta = L("etiqueta", ""); tutBox.Add(tutCuenta);
            tutTitulo = L("tuto-titulo", ""); tutBox.Add(tutTitulo);
            var fila = new VisualElement(); fila.AddToClassList("tuto-fila"); fila.pickingMode = PickingMode.Ignore; tutBox.Add(fila);
            tutTecla = new VisualElement(); tutTecla.AddToClassList("tuto-tecla"); tutTecla.pickingMode = PickingMode.Ignore; fila.Add(tutTecla);
            tutTexto = L("tuto-texto", ""); fila.Add(tutTexto);
            tutFalta = L("tuto-falta", ""); tutBox.Add(tutFalta);
            var pie = new VisualElement(); pie.AddToClassList("tuto-pie"); pie.pickingMode = PickingMode.Ignore; tutBox.Add(pie);
            pie.Add(Key(Tutorial.TeclaSaltear)); pie.Add(L("tuto-saltear", "saltear"));
            tutBox.style.display = DisplayStyle.None;
        }

        // Llegando en bote no hay plata ni cuota que mirar: solo la tarjeta, con cómo se lo maneja y la T que lo saltea.
        const int PasoBote = -2;
        bool EnBoteTick()
        {
            bool si = g.EnBote;
            if (si == (tutPaso == PasoBote)) { if (si) tutBox.style.display = DisplayStyle.Flex; return si; }
            foreach (var e in new[] { filaPlata, filaCarga, pendBox, cross }) e.style.display = si ? DisplayStyle.None : DisplayStyle.Flex;
            if (!si) { tutPaso = -1; return false; }
            tutPaso = PasoBote; tutPulso = 0;
            tutCuenta.text = "La isla"; tutTitulo.text = "Llevá el bote al muelle"; tutTexto.text = "Acelera. Con A y D lo corrés.";
            tutTecla.Clear(); tutTecla.Add(Key("W")); tutFalta.style.display = DisplayStyle.None; tutBox.style.display = DisplayStyle.Flex;
            return true;
        }

        void TutorialTick(float dt)
        {
            if (tutBox == null) return;
            if (EnBoteTick()) return;
            var S = g.S;
            int paso = Tutorial.Paso(S);
            if (paso != tutPaso)
            {
                // avanzó jugando (no al cargar ni al empezar de cero): late, o se despide si era el último
                if (tutPaso >= 0 && paso > tutPaso && !S.tutoFuera)
                {
                    if (paso >= Tutorial.Total) Toast(TutListo, 5f); else tutPulso = Pulso;
                }
                tutPaso = paso;
                tutCuenta.text = Tutorial.Cuenta(S);
                tutTitulo.text = Tutorial.Titulo(S);
                tutTexto.text = Tutorial.Texto(S);
                tutTecla.Clear();
                string tecla = Tutorial.Tecla(S);
                if (tecla.Length > 0) tutTecla.Add(Key(tecla));
            }
            bool ver = Tutorial.Visible(S);
            tutBox.style.display = ver ? DisplayStyle.Flex : DisplayStyle.None;
            if (ver)
            {
                string falta = Tutorial.FaltaTexto(S);
                if (tutFalta.text != falta) tutFalta.text = falta;
                tutFalta.style.display = falta.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }
            tutPulso = Mathf.Max(0, tutPulso - dt);
            Latir(tutBox, tutPulso);
        }
    }
}
