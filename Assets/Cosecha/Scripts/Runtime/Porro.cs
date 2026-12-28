// El porro y el encendedor como objetos: medirlos, achicarlo a medida que se fuma, pintar la brasa, largar la colilla y armar
// el encendedor. Los usan la mano de primera persona (ViewModel) y el cuerpo de tercera (CuerpoVista).
using UnityEngine;

namespace Cosecha
{
    public sealed class Porro
    {
        public readonly Transform raiz, punta; public readonly Renderer brasa;
        public readonly Vector3 Eje; public readonly float Largo;      // en su propio espacio: del filtro (el origen) a la punta
        readonly Transform papel; readonly Renderer papelR;
        readonly Vector3 puntaRest, brasaRest, papelRest; readonly int ejeIdx, ejePapel, ceniza;
        readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), EmissionId = Shader.PropertyToID("_EmissionColor");

        public Porro(Transform raiz, Transform punta, Renderer brasa)
        {
            this.raiz = raiz; this.punta = punta; this.brasa = brasa;
            papel = PlantField.FindDeep(raiz, "Porro_Papel");
            puntaRest = punta.localPosition; Eje = puntaRest.normalized; Largo = puntaRest.magnitude * 0.096f / 0.1f;
            ejeIdx = MayorEje(Eje); ceniza = -1;
            if (brasa) brasaRest = brasa.transform.localPosition;
            if (papel) { papelRest = papel.localScale; ejePapel = MayorEje(Quaternion.Inverse(papel.localRotation) * Eje); papelR = papel.GetComponent<Renderer>(); ceniza = ViewModel.IndiceCeniza(papelR); }
        }

        static int MayorEje(Vector3 v) { v = new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); return v.x >= v.y && v.x >= v.z ? 0 : v.y >= v.z ? 1 : 2; }

        // Se consume desde la punta: el papel se achica hacia el filtro y la brasa lo sigue. Y pinta la brasa y la ceniza.
        public void Pintar(Fumada f) => Pintar(f.Largo, f.Encendido ? f.Brasa : 0);
        public void Pintar(float largo, float b)
        {
            Acortar(largo);
            if (brasa) ViewModel.PintarBrasa(brasa, b, mpb);
            ViewModel.PintarCeniza(papelR, ceniza, b, mpb);
        }

        void Acortar(float largo)
        {
            if (!papel) return;
            var sc = papelRest; sc[ejePapel] *= largo; papel.localScale = sc;
            Vector3 corr = -Eje * Largo * (1 - largo);
            punta.localPosition = puntaRest + corr;
            if (brasa) brasa.transform.localPosition = brasaRest + corr;
        }

        // Lo copia al mundo, con física, y lo larga. De lo que queda se encarga Colilla.
        public void Largar(Vector3 pos, Vector3 vel, Vector3 giro, float queda, Fx fx, Collider ignorar)
        {
            if (!raiz.gameObject.activeInHierarchy) return;
            var go = Object.Instantiate(raiz.gameObject, pos, raiz.rotation);
            go.name = "Colilla";
            go.transform.localScale = raiz.lossyScale;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
            float len = Largo * queda;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = Eje * len / 2;
            var size = Vector3.one * Largo * 0.18f; size[ejeIdx] = len; bc.size = size;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.01f; rb.linearDamping = 0.15f; rb.angularDamping = 0.4f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.linearVelocity = vel; rb.angularVelocity = giro;
            if (ignorar) Physics.IgnoreCollision(bc, ignorar);
            var c = go.AddComponent<Colilla>();
            var br = PlantField.FindDeep(go.transform, "Porro_Brasa"); if (br) c.brasa = br.GetComponent<Renderer>();
            c.punta = PlantField.FindDeep(go.transform, "Porro_Punta"); c.fx = fx;
            var pa = PlantField.FindDeep(go.transform, "Porro_Papel"); if (pa) { c.papel = pa.GetComponent<Renderer>(); c.ceniza = ViewModel.IndiceCeniza(c.papel); }
        }

        // El encendedor: tres piezas de color y una luz apagada. El origen queda justo debajo de la llama.
        public static Transform Encendedor(Transform padre, Material mat, int capa, out Light luz)
        {
            var enc = new GameObject("Encendedor").transform; enc.SetParent(padre, false);
            Pieza(enc, PrimitiveType.Cube, new Vector3(0, -0.026f, 0), new Vector3(0.017f, 0.05f, 0.0105f), new Color(0.86f, 0.2f, 0.16f), mat, Vector3.zero);    // cuerpo
            Pieza(enc, PrimitiveType.Cube, new Vector3(0, 0.0045f, 0), new Vector3(0.0172f, 0.011f, 0.011f), new Color(0.74f, 0.75f, 0.78f), mat, Vector3.zero); // capuchón
            Pieza(enc, PrimitiveType.Cylinder, new Vector3(0.002f, 0.0065f, -0.0045f), new Vector3(0.0075f, 0.003f, 0.0075f), new Color(0.3f, 0.3f, 0.32f), mat, new Vector3(0, 0, 90)); // ruedita
            luz = new GameObject("Luz").AddComponent<Light>(); luz.transform.SetParent(enc, false);
            luz.transform.localPosition = new Vector3(0, 0.02f, 0);
            luz.type = LightType.Point; luz.range = 0.7f; luz.color = new Color(1f, 0.62f, 0.3f); luz.shadows = LightShadows.None; luz.enabled = false;
            foreach (var t in enc.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = capa;
            return enc;
        }

        static void Pieza(Transform padre, PrimitiveType tipo, Vector3 pos, Vector3 escala, Color color, Material baseMat, Vector3 euler)
        {
            var go = GameObject.CreatePrimitive(tipo); Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(padre, false); go.transform.localPosition = pos; go.transform.localScale = escala; go.transform.localRotation = Quaternion.Euler(euler);
            var m = new Material(baseMat); m.SetColor(BaseColorId, color); m.SetColor(EmissionId, Color.black);
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }
    }
}
