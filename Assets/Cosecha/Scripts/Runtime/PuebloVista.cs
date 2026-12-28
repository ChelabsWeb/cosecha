// Los locales del pueblo en la escena (Pueblo.cs): el segundo renglón de cada cartel dice el rubro o cuántas cosas te alcanzan
// ahí, así desde el camino se ve a cuál conviene entrar. Lo arma SceneBuilder.Pueblo.cs.
using UnityEngine;

namespace Cosecha
{
    public sealed class PuebloVista : MonoBehaviour
    {
        public Game game;
        public Transform ferreteria;             // la raíz de la ferretería: en su mostrador van la guadaña y el ciclón de muestra
        [Tooltip("El renglón de abajo de cada cartel, en el orden de Pueblo.Nuevos (el nombre va en relieve en el modelo). Su material usa la textura de la fuente dinámica, que se rehace en juego.")]
        public TextMesh[] renglones;
        public Material textoMat;
        public const float LetraRenglon = 0.03f, AnchoTexto = 4.1f;
        public static readonly Color Crema = new Color(1f, 0.95f, 0.84f), Dorado = new Color(1f, 0.86f, 0.36f);
        const float Cada = 0.5f;                 // segundos entre dos miradas a la plata

        float t;

        void Start() { TomarTextura(null); Font.textureRebuilt += TomarTextura; }
        void OnDestroy() { Font.textureRebuilt -= TomarTextura; }
        void TomarTextura(Font f)
        {
            if (!textoMat || renglones == null || renglones.Length == 0 || !renglones[0]) return;
            var font = renglones[0].font;
            if (font && (f == null || f == font)) textoMat.mainTexture = font.material.mainTexture;
        }

        void Update()
        {
            if ((t -= Time.deltaTime) > 0 || !game || game.S == null || renglones == null) return;
            t = Cada;
            for (int i = 0; i < renglones.Length; i++)
            {
                if (!renglones[i]) continue;
                int n = Tienda.Alcanzan(game.S, Pueblo.Nuevos[i]);
                Escribir(renglones[i], Pueblo.Cartel(Pueblo.Nuevos[i], n), LetraRenglon);
                renglones[i].color = n > 0 ? Dorado : Crema;
            }
        }

        // Escribe el renglón y, si no entra en la tabla, lo achica.
        public static void Escribir(TextMesh tm, string texto, float letra, float entra = AnchoTexto)
        {
            if (tm.text == texto) return;
            tm.text = texto; tm.characterSize = letra;
            var b = tm.GetComponent<MeshRenderer>().bounds.size;
            float ancho = Mathf.Sqrt(b.x * b.x + b.z * b.z);   // el texto es plano: la diagonal de su caja, vista de arriba, es su ancho mire a donde mire
            if (ancho > entra) tm.characterSize *= entra / ancho;
        }
    }
}
