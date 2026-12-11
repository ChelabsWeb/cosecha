// Las tranqueras de los corrales: cerradas mientras el corral está cerrado; al abrirlo, la hoja gira y queda
// apoyada contra la valla del lado del camino.
using UnityEngine;

namespace Cosecha
{
    public sealed class CorralesVista : MonoBehaviour
    {
        [Tooltip("Pivote de la hoja de cada tranquera, uno por corral (Razas.Count).")]
        public Transform[] hojas;
        [Tooltip("Textos de los carteles: su material usa la textura de la fuente dinámica, que se rehace en juego.")]
        public TextMesh[] textos;
        public Material textoMat;
        public const float Abierta = 168f;   // grados: la hoja queda casi pegada a la valla, del lado de afuera

        float[] ang, objetivo, signo;

        void Ensure()
        {
            if (ang != null || hojas == null) return;
            ang = new float[hojas.Length]; objetivo = new float[hojas.Length]; signo = new float[hojas.Length];
            for (int c = 0; c < hojas.Length; c++) signo[c] = -Corrales.HaciaCamino(c);   // la hoja cuelga hacia -z desde la bisagra norte
        }

        // anim = false salta directo al estado final (al cargar la partida)
        public void Sync(GameState S, bool anim)
        {
            Ensure(); if (hojas == null) return;
            for (int c = 0; c < hojas.Length; c++)
            {
                objetivo[c] = S.Plantas(c) > 0 ? Abierta : 0;
                if (!anim) { ang[c] = objetivo[c]; Apply(c); }
            }
        }

        void Start() { TomarTextura(null); Font.textureRebuilt += TomarTextura; }
        void OnDestroy() { Font.textureRebuilt -= TomarTextura; }
        void TomarTextura(Font f)
        {
            if (!textoMat || textos == null || textos.Length == 0 || !textos[0]) return;
            var font = textos[0].font;
            if (f == null || f == font) textoMat.mainTexture = font.material.mainTexture;
        }

        void Update()
        {
            if (ang == null) return;
            float dt = Time.deltaTime;
            for (int c = 0; c < hojas.Length; c++)
            {
                if (Mathf.Abs(ang[c] - objetivo[c]) < 0.05f) continue;
                // arranca rápido y frena al llegar
                ang[c] = Mathf.MoveTowards(ang[c], objetivo[c], dt * Mathf.Lerp(40, 260, Mathf.Clamp01(Mathf.Abs(objetivo[c] - ang[c]) / 60f)));
                Apply(c);
            }
        }

        void Apply(int c) { if (hojas[c]) hojas[c].localRotation = Quaternion.Euler(0, signo[c] * ang[c], 0); }
    }
}
