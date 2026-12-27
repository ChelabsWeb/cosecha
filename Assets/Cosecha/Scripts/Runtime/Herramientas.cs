// Cosecha · la guadaña y el ciclón con modelo propio (línea chacra, vuelta 2, 26/12/26). Hasta acá la guadaña se veía como
// las tijeras y el ciclón como la aspiradora. Este componente prende y apaga mallas según lo que compraste, sin tocar
// ViewModel.cs ni CuerpoVista.cs (son de la línea mascota):
//  · la guadaña (Guadana.fbx) cuelga de las tijeras de la primera persona: comparte su pose en la mano. Con la guadaña
//    comprada se esconden las mallas de las tijeras y se ve ella. Al cortar hace el abanico: gira la mano entera alrededor
//    de la culata del cabo, después de que ViewModel la acomodó.
//  · el ciclón es un kit sobre la aspiradora (Ciclon.fbx trae el mismo cuerpo): la campana, la hélice, las turbinas y el
//    escape cuelgan de la aspiradora de la mano (y de la que lleva el cuerpo en tercera persona) y reemplazan a la boquilla.
//  · en tercera persona el cuerpo lleva la guadaña en la mano derecha cuando es lo que tenés en la mano.
//  · en el mostrador hay una de cada una en exhibición mientras no las compraste.
// Lo arma SceneBuilder.Chacra.cs (BuildHerramientas).
using UnityEngine;

namespace Cosecha
{
    [DefaultExecutionOrder(200)]   // después de Game (que mueve la mano) y de CuerpoVista
    public sealed class Herramientas : MonoBehaviour
    {
        public Game game;
        [Header("Primera persona")]
        public Transform mano;                  // la raíz de la primera persona (ViewModel)
        public Transform guadana, guadanaPivot, guadanaHoja, guadanaTrapo;
        public Renderer[] tijerasMallas;        // se esconden cuando se ve la guadaña
        // La pose de la guadaña en la mano. Cuelga de las tijeras, que van paradas; la guadaña va tendida hacia adelante
        // con la hoja a la vista. En vez de otra pose en ViewModel, acá se gira la mano entera (brazo incluido) alrededor
        // del agarre después de que ViewModel la acomodó. Todo en el espacio del padre de la mano (la cámara); lo calcula
        // SceneBuilder.Chacra.cs con la pose de las tijeras ya resuelta.
        public Quaternion giro = Quaternion.identity;   // de cómo queda colgada de las tijeras a cómo tiene que ir
        public Vector3 manoReposo, agarreReposo, agarreQuiero;   // dónde descansa la mano, dónde queda el agarre y dónde tiene que ir
        [Range(0, 1)] public float mezcla = 1f;         // cuánto de esa pose se aplica (para probar en capturas)
        public GameObject[] kit;                // piezas del ciclón sobre la aspiradora de la mano
        public Renderer[] boquilla;             // la boquilla común: se esconde con el kit puesto
        public Transform helice;
        [Header("Tercera persona")]
        public GameObject guadana3;             // la guadaña en la mano del cuerpo
        public GameObject[] kit3;
        public Renderer[] boquilla3;
        public Transform helice3;
        [Header("Mostrador")]
        public GameObject muestraGuadana, muestraCiclon;

        // El abanico (grados alrededor de la culata): se arma a la derecha y termina cruzando el centro.
        public const float AbanicoDesde = 26f, AbanicoHasta = -44f;
        public const float HeliceGiro = 1400f;                       // grados por segundo mientras aspira
        public const float Temblor = 5f;                             // grados que tiembla la hoja al rematar

        public const float AbanicoArma = 0.18f;                      // la primera parte del corte es armar el golpe hacia la derecha
        // Cuántos grados está girada la guadaña respecto del reposo: k de 0 (reposo) a 1 (remate). Primero se arma hacia
        // la derecha y después barre hasta cruzar el centro.
        public static float Abanico(float k)
        {
            k = Mathf.Clamp01(k);
            if (k < AbanicoArma) { float a = k / AbanicoArma; return AbanicoDesde * a * a * (3f - 2f * a); }
            float b = (k - AbanicoArma) / (1f - AbanicoArma);
            return Mathf.Lerp(AbanicoDesde, AbanicoHasta, b * b * (3f - 2f * b));
        }
        // Cuánto del abanico se muestra según el avance del corte: en reposo, nada.
        public static float Avance(bool cortando, float prog) => cortando ? Mathf.Clamp01(prog) : 0f;

        bool conGuadana, conCiclon, puesto;
        float k, remate;
        Quaternion hojaRest = Quaternion.identity, trapoRest = Quaternion.identity;

        void Awake()
        {
            if (guadanaHoja) hojaRest = guadanaHoja.localRotation;
            if (guadanaTrapo) trapoRest = guadanaTrapo.localRotation;
        }

        void Poner(bool gd, bool cc)
        {
            conGuadana = gd; conCiclon = cc; puesto = true;
            if (guadana) guadana.gameObject.SetActive(gd);
            if (guadana3 && !gd) guadana3.SetActive(false);
            if (tijerasMallas != null) foreach (var r in tijerasMallas) if (r) r.enabled = !gd;
            Kit(kit, boquilla, cc); Kit(kit3, boquilla3, cc);
            if (muestraGuadana) muestraGuadana.SetActive(!gd);
            if (muestraCiclon) muestraCiclon.SetActive(!cc);
        }
        // La boquilla común se tapa con forceRenderingOff y no con «enabled»: ese lo maneja CuerpoVista para esconder el cuerpo
        // entero, y al pisarlo quedaba una boquilla suelta en el origen del mapa jugando en primera persona (26/12).
        public static void Kit(GameObject[] piezas, Renderer[] comun, bool cc)
        {
            if (piezas != null) foreach (var p in piezas) if (p) p.SetActive(cc);
            if (comun != null) foreach (var r in comun) if (r) r.forceRenderingOff = cc;
        }

        void LateUpdate()
        {
            if (!game || game.S == null) return;
            bool gd = game.S.Has(Economy.Guadana), cc = game.S.Has(Economy.Ciclon);
            if (!puesto || gd != conGuadana || cc != conCiclon) Poner(gd, cc);
            float dt = Time.deltaTime;

            if (guadana3)
            {
                bool ver = gd && game.Tool == ToolKind.Tijeras && game.Saco == Extra.Nada && !game.Montado;
                if (guadana3.activeSelf != ver) guadana3.SetActive(ver);
            }
            if (cc && game.sucking)
            {
                if (helice && helice.gameObject.activeInHierarchy) helice.Rotate(0, 0, HeliceGiro * dt, Space.Self);
                if (helice3 && helice3.gameObject.activeInHierarchy) helice3.Rotate(0, 0, HeliceGiro * dt, Space.Self);
            }

            if (!gd || !guadana || !guadana.gameObject.activeInHierarchy || !mano || !guadanaPivot) { k = 0; return; }
            bool cortando = game.EnMano == ToolKind.Tijeras && game.sucking && game.targets.Count > 0;
            float quiero = Avance(cortando, game.prog);
            if (quiero < k - 0.5f) remate = 1f;                               // el corte salió: el avance vuelve a cero de golpe
            k = quiero > k ? quiero : Mathf.Lerp(k, quiero, 1 - Mathf.Exp(-9f * dt));
            remate = Mathf.Max(0, remate - dt * 5f);
            if (mezcla > 0.001f)
            {
                var q = Quaternion.Slerp(Quaternion.identity, giro, mezcla);
                mano.localRotation = q * mano.localRotation;
                mano.localPosition += Vector3.Lerp(agarreReposo, agarreQuiero, mezcla) + q * (manoReposo - agarreReposo) - manoReposo;
            }
            if (k > 0.002f)
            {
                var eje = mano.parent ? mano.parent.up : Vector3.up;
                mano.RotateAround(guadanaPivot.position, eje, Abanico(k));
            }
            float t = remate > 0 ? Mathf.Sin(Time.time * 70f) * Temblor * remate : 0f;
            if (guadanaHoja) guadanaHoja.localRotation = hojaRest * Quaternion.AngleAxis(t, Vector3.forward);
            if (guadanaTrapo) guadanaTrapo.localRotation = trapoRest * Quaternion.AngleAxis(Mathf.Sin(Time.time * 9f) * (3f + 22f * Mathf.Max(k, remate)), Vector3.forward);
        }
    }
}
