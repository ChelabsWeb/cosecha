// La gomera automática (Cotorras.cs: AutoGomera): una gomera grande arriba de un poste, entre los corrales.
// Mientras hay cotorras posadas gira hacia una, estira y suelta; la piedra es una más de CotorrasVista: pega y
// hace caer plumas igual que las tuyas, y además espanta al pasar cerca (AutoGomera.Roce). Se arma en
// SceneBuilder.BuildAutoGomera y está apagada hasta que la comprás.
using UnityEngine;

namespace Cosecha
{
    public sealed class AutoGomeraVista : MonoBehaviour
    {
        public Transform cabeza;                       // gira hacia el blanco: la piedra sale hacia su +Z
        public Transform bolsa, bolsaI, bolsaD, piedra, puntaI, puntaD;
        public LineRenderer gomaI, gomaD;
        public float tiron = 0.5f;                     // metros que retrocede la bolsa cuando está estirada
        public float anchoGoma = 0.034f;

        readonly AutoGomeraReloj reloj = new AutoGomeraReloj();
        Vector3 bolsaRest; bool armada;
        float tir, tirV;
        Quaternion mira = Quaternion.identity;

        public int Tiros => reloj.Tiros;
        public float Carga => reloj.Carga;
        public Vector3 Boca => puntaI && puntaD ? (puntaI.position + puntaD.position) * 0.5f : transform.position + Vector3.up * 3f;

        public void Sync(GameState s)
        {
            bool on = AutoGomera.Tiene(s);
            if (gameObject.activeSelf != on) gameObject.SetActive(on);
        }

        void Armar()
        {
            if (armada) return;
            armada = true;
            if (cabeza && bolsa) bolsaRest = cabeza.InverseTransformPoint(bolsa.position);
            if (cabeza) mira = cabeza.rotation;
        }

        // La para al lado del corral que atacan. El cartel mira siempre al camino.
        int corral;
        public void Mudar(int c)
        {
            if (c < 0 || c == corral) return;
            corral = c;
            var l = AutoGomera.Lugar(c);
            transform.SetPositionAndRotation(new Vector3(l.x, GroundShape.Height(l.x, l.y), l.y), Quaternion.Euler(0, Corrales.HaciaCamino(c) == Corrales.HaciaCamino(0) ? 0 : 180, 0));
        }

        public void Tick(float dt, Game g)
        {
            if (!gameObject.activeSelf || !cabeza) return;
            Armar();
            if (g.cotorras) Mudar(g.cotorras.Corral);
            Vector3 blanco = default;
            bool hay = g.cotorras && g.cotorras.Blanco(out blanco);
            bool suelta = reloj.Tick(dt, hay);
            Vector3 boca = Boca;
            if (hay && AutoGomera.Apuntar(boca, blanco, AutoGomera.Vel, out var hacia)) mira = Quaternion.LookRotation(hacia.normalized, Vector3.up);
            else if (!hay)
            {
                // sin cotorras vuelve a quedar derecha, mirando para donde quedó
                Vector3 f = mira * Vector3.forward; f.y = 0;
                if (f.sqrMagnitude > 1e-4f) mira = Quaternion.LookRotation(f.normalized, Vector3.up);
            }
            cabeza.rotation = Quaternion.Slerp(cabeza.rotation, mira, 1 - Mathf.Exp(-9 * dt));

            if (suelta)
            {
                Vector3 a = AutoGomera.ConError(blanco, Random.value, Random.value);
                if (AutoGomera.Apuntar(boca, a, AutoGomera.Vel, out var v))
                {
                    g.cotorras.Tirar(boca, v, true);
                    g.sfx?.Gomera(0.8f);
                    g.S.piedras++;
                }
            }

            // la bolsa: va para atrás mientras estira; al soltar sale para adelante, se pasa y vuelve (un resorte)
            Gomera.Resorte(ref tir, ref tirV, reloj.Carga, dt);
            if (bolsa) bolsa.position = cabeza.TransformPoint(bolsaRest + Vector3.back * (tiron * tir));
            if (piedra) piedra.gameObject.SetActive(reloj.Carga > 0.05f);
            float ancho = anchoGoma * Gomera.Afina(tir);
            if (gomaI && puntaI && bolsa) { gomaI.SetPosition(0, puntaI.position); gomaI.SetPosition(1, bolsaI ? bolsaI.position : bolsa.position); gomaI.widthMultiplier = ancho; }
            if (gomaD && puntaD && bolsa) { gomaD.SetPosition(0, puntaD.position); gomaD.SetPosition(1, bolsaD ? bolsaD.position : bolsa.position); gomaD.widthMultiplier = ancho; }
        }
    }
}
