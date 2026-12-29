// Dónde está el Gordo mientras te corre (Corrida.cs): su cara en una medalla. Va arriba de su cabeza; si no lo tenés a la vista, se
// queda en el borde de la pantalla con la punta hacia su lado. El aro es el aire que le queda: cuando se vacía, bufa.
// Roja, te ve; amarilla, te busca; celeste, está recuperando el aire.
using UnityEngine;
using UnityEngine.UIElements;

namespace Cosecha
{
    public sealed partial class Hud
    {
        VisualElement medalla, medallaCara, medallaAro; Label medallaDato; Vector2 medallaXY; float medallaRumbo, medallaK, medallaLate; bool medallaBorde;
        static readonly Color MedRojo = new Color32(0xd9, 0x41, 0x2f, 255), MedAmarillo = new Color32(0xf2, 0xb5, 0x2c, 255), MedCeleste = new Color32(0x3f, 0x9b, 0xd8, 255);

        void BuildCorrida()
        {
            medalla = Caja("medalla"); medalla.style.display = DisplayStyle.None; root.Add(medalla);
            medallaAro = Caja("medalla-aro"); medallaAro.generateVisualContent += DibujarMedalla; medalla.Add(medallaAro);
            medallaCara = Caja("medalla-cara"); medalla.Add(medallaCara);
            medallaDato = L("medalla-dato", ""); medalla.Add(medallaDato);
        }

        // Dónde está escrito lo que dice ahora (el globo o el subtítulo), en el lienzo.
        Rect Dicho()
        {
            var e = bubble.style.opacity.value > 0 ? bubble : say.style.opacity.value > 0 ? say[0] : null;
            if (e == null || float.IsNaN(e.layout.width) || e.layout.width < 1) return default;
            if (e == bubble) return new Rect(e.style.left.value.value - e.layout.width / 2, e.style.top.value.value - e.layout.height - 12, e.layout.width, e.layout.height + 12);   // 12: la etiqueta con el nombre
            return root.WorldToLocal(e.worldBound);
        }

        Color MedallaColor => g.Corrida.fase == Corrida.Fase.Bufa ? MedCeleste : g.Corrida.ve ? MedRojo : MedAmarillo;

        void CorridaTick(float dt)
        {
            if (medalla == null) return;
            var c = g.Corrida; bool ver = c != null && c.fase >= Corrida.Fase.Corre && c.fase <= Corrida.Fase.Busca && !g.ui.Any && root.panel != null;
            medallaK = Mathf.MoveTowards(medallaK, ver ? 1 : 0, dt / 0.18f);
            medalla.style.display = medallaK > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (medallaK <= 0 || !ver) { medalla.style.opacity = medallaK; return; }
            var cam = g.player.cam.transform; var size = root.layout.size;
            Vector3 en = new Vector3(c.p.x, GroundShape.Height(c.p.x, c.p.y) + 2.75f + c.alto, c.p.y);
            medallaXY = HudLogic.EnBorde(g.player.cam.WorldToViewportPoint(en), cam.InverseTransformPoint(en), size, 96f, out medallaBorde, out medallaRumbo);
            if (!medallaBorde) medallaXY.y = Mathf.Max(72f, medallaXY.y - 58f);      // de lejos él es chico: la medalla va arriba, no encima
            medallaXY = HudLogic.SinPisar(medallaXY, Dicho(), medallaBorde ? 84f : 72f, size, 72f);
            float dist = Vector2.Distance(c.p, new Vector2(g.player.transform.position.x, g.player.transform.position.z));
            bool cerca = !medallaBorde && dist < 7f;      // encima tuyo no hace falta: se lo ve
            medallaLate += dt * Mathf.Lerp(12f, 4f, dist / 20f);
            float late = c.ve && !Opciones.Actual.menosMovimiento ? 1 + 0.07f * Mathf.Max(0, Mathf.Sin(medallaLate)) : 1;
            medalla.style.left = medallaXY.x; medalla.style.top = medallaXY.y;
            medalla.style.scale = new Scale(Vector3.one * (late * (medallaBorde ? 1.15f : 1f)));
            medalla.style.opacity = Mathf.MoveTowards(medalla.resolvedStyle.opacity, cerca ? 0 : 1, dt * 6f);
            string dato = c.fase == Corrida.Fase.Bufa ? "sin aire" : c.fase == Corrida.Fase.Busca ? "te busca" : Mathf.RoundToInt(dist) + " m";
            if (medallaDato.text != dato) medallaDato.text = dato;
            medallaAro.MarkDirtyRepaint();
        }

        void DibujarMedalla(MeshGenerationContext ctx)
        {
            if (g == null || g.Corrida == null) return;
            var p = ctx.painter2D; var c = ctx.visualElement.contentRect.center; float r = 41f; var color = MedallaColor;
            if (medallaBorde)
            {
                // la punta, hacia donde está
                Vector2 d = new Vector2(Mathf.Cos(medallaRumbo), Mathf.Sin(medallaRumbo)), n = new Vector2(-d.y, d.x);
                p.fillColor = color; p.strokeColor = color; p.lineWidth = 5; p.lineJoin = LineJoin.Round;
                p.BeginPath(); p.MoveTo(c + d * (r + 23)); p.LineTo(c + d * (r - 4) + n * 21); p.LineTo(c + d * (r - 4) - n * 21); p.ClosePath(); p.Fill(); p.Stroke();
            }
            p.fillColor = new Color32(0x4a, 0x2a, 0x17, 255); p.BeginPath(); p.Arc(c, r + 5, 0, 360); p.Fill();
            p.lineWidth = 9; p.lineCap = LineCap.Butt;
            p.strokeColor = new Color(1, 0.95f, 0.86f, 0.35f); p.BeginPath(); p.Arc(c, r - 1, 0, 360); p.Stroke();
            p.strokeColor = color; p.BeginPath(); p.Arc(c, r - 1, -90, -90 + 360 * Mathf.Clamp01(g.Corrida.AireParte)); p.Stroke();
        }
    }
}
