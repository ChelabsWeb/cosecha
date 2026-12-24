// La deuda y los encargos en el HUD (PROGRESION.md, tanda 5): dos píldoras de papel en la columna de la izquierda,
// debajo del tanque. Arriba, la próxima cuota con su reloj (rojo en el último minuto y «Vencida» después) y una barra
// que se llena con la plata que tenés; abajo, el encargo
// que corre: la raza, cuánto llevás de lo que pide y el reloj (rojo en los últimos 20 s). Las dos laten al cambiar.
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        VisualElement deudaBox, deudaFill, encBox, encFill, encPic;
        Label deudaText, deudaMonto, deudaReloj, encText, encCuenta, encReloj;
        int encPicRaza = -1;
        float cuotaPulso, encPulso;
        const float Pulso = 0.5f;

        void BuildDeuda(VisualElement izq)
        {
            deudaBox = new VisualElement(); deudaBox.AddToClassList("deuda"); deudaBox.pickingMode = PickingMode.Ignore; izq.Add(deudaBox);
            deudaText = L("deuda-text", "Cuota 1 de 8"); deudaBox.Add(deudaText);
            deudaReloj = L("deuda-reloj", ""); deudaBox.Add(deudaReloj);
            var track = new VisualElement(); track.AddToClassList("deuda-track"); track.pickingMode = PickingMode.Ignore; deudaBox.Add(track);
            deudaFill = new VisualElement(); deudaFill.AddToClassList("deuda-fill"); deudaFill.pickingMode = PickingMode.Ignore; track.Add(deudaFill);
            deudaMonto = L("deuda-monto", "$100"); deudaBox.Add(deudaMonto);

            encBox = new VisualElement(); encBox.AddToClassList("encargo"); encBox.pickingMode = PickingMode.Ignore; izq.Add(encBox);
            var col = new VisualElement(); col.AddToClassList("encargo-col"); col.pickingMode = PickingMode.Ignore; encBox.Add(col);
            encText = L("encargo-text", ""); col.Add(encText);
            var fila = new VisualElement(); fila.AddToClassList("encargo-fila"); fila.pickingMode = PickingMode.Ignore; col.Add(fila);
            encCuenta = L("encargo-cuenta", ""); fila.Add(encCuenta);
            var et = new VisualElement(); et.AddToClassList("encargo-track"); et.pickingMode = PickingMode.Ignore; fila.Add(et);
            encFill = new VisualElement(); encFill.AddToClassList("encargo-fill"); encFill.pickingMode = PickingMode.Ignore; et.Add(encFill);
            encReloj = L("encargo-reloj", ""); fila.Add(encReloj);
            encBox.style.display = DisplayStyle.None;
        }

        public void CuotaPulso() => cuotaPulso = Pulso;
        public void EncargoPulso() => encPulso = Pulso;

        void DeudaTick(float dt)
        {
            if (deudaBox == null) return;
            var S = g.S;
            bool saldada = Deuda.Saldada(S);
            deudaBox.style.display = saldada ? DisplayStyle.None : DisplayStyle.Flex;
            if (!saldada)
            {
                deudaText.text = Deuda.Nombre(S);
                deudaMonto.text = Economy.Money(Deuda.Proxima(S));
                deudaMonto.EnableInClassList("is-multa", S.multa > 0);
                deudaReloj.text = Deuda.Reloj(S);
                deudaReloj.EnableInClassList("is-apuro", Deuda.ConApuro(S));
                deudaBox.EnableInClassList("is-vencida", Deuda.Vencida(S));
                float av = Deuda.Avance(S);
                deudaFill.style.width = Length.Percent(av * 100);
                deudaBox.EnableInClassList("is-lista", av >= 1);
            }
            cuotaPulso = Mathf.Max(0, cuotaPulso - dt);
            Latir(deudaBox, cuotaPulso);

            bool hay = Encargos.Hay(S);
            encBox.style.display = hay ? DisplayStyle.Flex : DisplayStyle.None;
            if (hay)
            {
                int r = Encargos.Raza(S);
                if (r != encPicRaza)
                {
                    encPicRaza = r;
                    encPic?.RemoveFromHierarchy();
                    encPic = RazaPic(r, 30, 3, 2); encBox.Insert(0, encPic);
                }
                encText.text = Encargos.Frase(S);
                encCuenta.text = $"{Mathf.Min(S.encLleva, S.encPide)}/{S.encPide}";
                encFill.style.width = Length.Percent(Encargos.Avance(S) * 100);
                encReloj.text = Encargos.Reloj(S.encResta);
                encReloj.EnableInClassList("is-apuro", S.encResta < 20);
            }
            encPulso = Mathf.Max(0, encPulso - dt);
            Latir(encBox, encPulso);
        }

        // Crece a 1,08 y vuelve, como el latido de la plata pero más chico.
        static void Latir(VisualElement e, float t)
        {
            float u = 1 - t / Pulso, s = t > 0 ? 1 + 0.08f * Mathf.Sin(u * Mathf.PI) : 1;
            e.style.scale = new Scale(new Vector2(s, s));
        }
    }
}
