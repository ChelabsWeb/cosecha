// El cartel de las metas, en el cantero de la plaza (Metas.cs, Pueblo.Isla): cuántos cogollos vendiste, cuánto falta para la
// próxima y, arriba, un cogollo de oro que crece con cada meta. Se lee de los dos lados. Lo arma SceneBuilder.Metas.cs.
using UnityEngine;

namespace Cosecha
{
    public sealed class MetasVista : MonoBehaviour
    {
        public Game game;
        [Tooltip("Uno por cara del cartel.")]
        public TextMesh[] numeros, renglones;
        public Transform[] barras;               // el origen en la punta izquierda: se estiran en x, de 0 a 1
        public Transform cogollo;                // el pie del cogollo de oro; con escala 1 mide un metro de alto
        public const float LetraTitulo = 0.026f, LetraNumero = 0.07f, LetraRenglon = 0.028f, AnchoTexto = 3f;
        const float Cada = 0.25f, FestejoDura = 6f, CreceDura = 1.1f;

        float t, festejo, crece = CreceDura, altoDe, altoA;
        int vendidos = -1, cumplidas = -1, meta;

        public Vector3 Punta => cogollo ? cogollo.position + Vector3.up * altoA : transform.position + Vector3.up * 4.5f;
        public float AltoCogollo => cogollo ? cogollo.localScale.y : 0;

        public void Festejar(int cual) { festejo = FestejoDura; meta = cual; t = 0; }

        // Del tamaño de antes al nuevo: se pasa un poco y vuelve.
        public static float Rebote(float u) { u = Mathf.Clamp01(u); float v = u - 1; return 1 + v * v * (2.7f * v + 1.7f); }

        void Update()
        {
            if (!game || game.S == null) return;
            float dt = Time.deltaTime;
            bool quieto = Opciones.Actual.menosMovimiento;
            int n = Metas.Cumplidas(game.S);
            if (n != cumplidas)
            {
                // al cargar o empezar de nuevo aparece del tamaño que va; jugando, crece
                bool jugando = cumplidas >= 0 && n > cumplidas;
                altoDe = jugando ? altoA : Metas.Alto(n); altoA = Metas.Alto(n);
                crece = jugando && !quieto ? 0 : CreceDura; cumplidas = n;
                if (!jugando) festejo = 0;
                t = 0; vendidos = -1;
                Crecer();
            }
            if (crece < CreceDura) { crece = Mathf.Min(CreceDura, crece + dt); Crecer(); }
            if (cogollo && !quieto) cogollo.Rotate(0, 14f * dt, 0, Space.Self);

            bool festejaba = festejo > 0;
            festejo = Mathf.Max(0, festejo - dt);
            if (festejaba && festejo <= 0) t = 0;
            if ((t -= dt) > 0) return;
            t = Cada;
            string renglon = festejo > 0 ? Metas.Festejo(meta) : Metas.Cartel(game.S);
            for (int i = 0; i < renglones.Length; i++)
            {
                PuebloVista.Escribir(renglones[i], renglon, LetraRenglon, AnchoTexto);
                renglones[i].color = festejo > 0 ? PuebloVista.Dorado : PuebloVista.Crema;
            }
            if (game.S.sold == vendidos) return;
            vendidos = game.S.sold;
            foreach (var m in numeros) PuebloVista.Escribir(m, Economy.Num(vendidos, 0), LetraNumero, AnchoTexto);
            float avance = Mathf.Max(0.001f, Metas.Avance(game.S));
            foreach (var b in barras) b.localScale = new Vector3(avance, 1, 1);
        }

        void Crecer() { if (cogollo) cogollo.localScale = Vector3.one * Mathf.LerpUnclamped(altoDe, altoA, Rebote(crece / CreceDura)); }
    }
}
