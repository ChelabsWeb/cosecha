// La colilla que tirás al terminar (o con un clic): vuela con física, la brasa se va apagando mientras humea
// y al rato se achica y desaparece. La arma ViewModel.SoltarColilla copiando el porro de la mano.
using UnityEngine;

namespace Cosecha
{
    public sealed class Colilla : MonoBehaviour
    {
        public const float Vida = 9f, Apaga = 5f, Achica = 0.7f;
        public Renderer brasa, papel;
        public int ceniza = -1;
        public Transform punta;
        public Fx fx;
        float age; Vector3 escala;
        MaterialPropertyBlock mpb;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), EmissionId = Shader.PropertyToID("_EmissionColor");

        void Start() { escala = transform.localScale; mpb = new MaterialPropertyBlock(); }

        void Update()
        {
            float dt = Time.deltaTime; age += dt;
            float k = Mathf.Clamp01(1 - age / Apaga);                       // cuánto le queda a la brasa
            if (brasa)
            {
                brasa.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColorId, Color.Lerp(new Color(0.36f, 0.33f, 0.31f), new Color(1f, 0.42f, 0.16f), k));
                mpb.SetColor(EmissionId, new Color(1f, 0.29f, 0.06f) * (1.4f * k * k + 0.2f * k * Mathf.Sin(Time.time * 9)));
                brasa.SetPropertyBlock(mpb);
            }
            ViewModel.PintarCeniza(papel, ceniza, 0.4f * k * k, mpb);
            if (fx && punta && k > 0.02f) fx.Humo(punta.position, dt, 0.45f * k);
            if (age > Vida - Achica) transform.localScale = escala * Mathf.SmoothStep(1, 0, (age - (Vida - Achica)) / Achica);
            if (age > Vida || transform.position.y < -20) Destroy(gameObject);
        }
    }
}
