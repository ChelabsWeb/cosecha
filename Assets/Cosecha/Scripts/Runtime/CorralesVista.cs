// Las entradas de los corrales en la escena: el portón de dos hojas (cerrado, con cadena y candado, mientras el corral está
// cerrado; al abrirlo las hojas giran hacia adentro) y el pizarrón de al lado, con el precio o cuántas plantas hay.
// La cuenta y los textos están en Entradas.cs.
using UnityEngine;

namespace Cosecha
{
    public sealed class CorralesVista : MonoBehaviour
    {
        [Tooltip("Pivotes de las hojas: dos por corral (Entradas.Hojas), corral por corral.")]
        public Transform[] hojas;
        [Tooltip("La cadena con el candado de cada corral: se ve solo mientras está cerrado.")]
        public GameObject[] candados;
        [Tooltip("Los dos renglones de cada pizarrón. Su material usa la textura de la fuente dinámica, que se rehace en juego.")]
        public TextMesh[] arriba, datos;
        public Material textoMat;
        public const float LetraArriba = 0.02f, LetraDato = 0.034f, AnchoTexto = 1.12f;

        [System.NonSerialized] public bool espera;   // la tarjeta de raza nueva está abierta: el portón arranca al cerrarla

        float[] ang, objetivo;

        void Ensure()
        {
            if (ang != null || hojas == null) return;
            ang = new float[Razas.Count]; objetivo = new float[Razas.Count];
        }

        // anim = false salta directo al estado final (al cargar la partida)
        public void Sync(GameState S, bool anim)
        {
            Ensure(); if (hojas == null) return;
            for (int c = 0; c < Razas.Count; c++)
            {
                bool abierto = S.Plantas(c) > 0;
                objetivo[c] = abierto ? Entradas.Abierta : 0;
                if (!anim) { ang[c] = objetivo[c]; Apply(c); }
                if (candados != null && c < candados.Length && candados[c]) candados[c].SetActive(!abierto);
                if (arriba == null || c >= arriba.Length || !arriba[c] || !datos[c]) continue;
                var (a, d) = Entradas.Pizarra(S, c);
                Escribir(arriba[c], a, LetraArriba); Escribir(datos[c], d, LetraDato);
            }
        }

        // Escribe el renglón y, si no entra en la pizarra, lo achica.
        public static void Escribir(TextMesh t, string texto, float letra)
        {
            if (t.text == texto) return;
            t.text = texto; t.characterSize = letra;
            var b = t.GetComponent<MeshRenderer>().bounds.size;
            float ancho = Mathf.Max(b.x, b.z);   // el pizarrón mira a lo largo de un eje: el otro lado es el grosor
            if (ancho > AnchoTexto) t.characterSize *= AnchoTexto / ancho;
        }

        void Start() { TomarTextura(null); Font.textureRebuilt += TomarTextura; }
        void OnDestroy() { Font.textureRebuilt -= TomarTextura; }
        void TomarTextura(Font f)
        {
            if (!textoMat || datos == null || datos.Length == 0 || !datos[0]) return;
            var font = datos[0].font;
            if (f == null || f == font) textoMat.mainTexture = font.material.mainTexture;
        }

        void Update()
        {
            if (ang == null) return;
            float dt = Time.deltaTime;
            for (int c = 0; c < ang.Length; c++)
            {
                float a = Entradas.Mover(ang[c], objetivo[c], dt, espera);
                if (a == ang[c]) continue;
                ang[c] = a; Apply(c);
            }
        }

        void Apply(int c)
        {
            for (int h = 0; h < Entradas.Hojas; h++)
            {
                int i = c * Entradas.Hojas + h;
                if (i < hojas.Length && hojas[i]) hojas[i].localRotation = Quaternion.Euler(0, Entradas.Giro(c, h, ang[c]), 0);
            }
        }
    }
}
