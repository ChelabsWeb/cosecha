// El acoplado en la escena (Acoplado.cs): va enganchado al cuatri, las ruedas giran lo que avanza, la caja se vuelca y el
// montón de cogollos sube con la carga. Lo arma SceneBuilder.Movil.cs con Acoplado.fbx y lo mueve VehiculosVista.cs.
using UnityEngine;

namespace Cosecha
{
    public sealed class AcopladoVista : MonoBehaviour
    {
        [Tooltip("Lo que rebota al cargar: el modelo entero.")]
        public Transform cuerpo;
        [Tooltip("La caja: gira sobre el borde de atrás del piso. El portón cuelga de ella.")]
        public Transform caja, porton;
        public Transform[] ruedas;
        [Tooltip("El centro del piso de la caja: de ahí para arriba va el montón.")]
        public Transform carga;
        public Material relleno;
        public Collider choque;

        // el montón: una losa que sube y, arriba, cogollos grandes en una grilla despareja
        public const float HuecoAncho = 0.9f, HuecoLargo = 1.8f, Hondo = 0.5f;
        const int Col = 4, Fil = 7; const float Bola = 0.36f;

        Quaternion cajaRest, portonRest; Vector3 cajaEje, portonEje;
        Quaternion[] ruedaRest; Vector3[] ruedaEje;
        Vector2 eje, bochaAntes; float rumbo, rodado, salto = -1; bool listo, puesto;
        Transform monton, losa; MeshFilter[] mf; Renderer[] rs; float[] alturas; int razaVista = -1, cargaVista = -1;
        float nivel;

        public float Rumbo => rumbo;
        public Vector3 Boca => transform.position + Vector3.up * Acoplado.BocaAlto + transform.forward * Acoplado.Atras;
        // Por donde sale la carga al volcar: el borde de atrás de la caja.
        public Vector3 Salida => (caja ? caja.position : transform.position) + Vector3.up * 0.6f;

        void Awake() => Medir();

        void Medir()
        {
            if (listo) return;
            listo = true;
            if (caja) { cajaRest = caja.localRotation; cajaEje = caja.InverseTransformDirection(transform.right); }
            if (porton) { portonRest = porton.localRotation; portonEje = porton.InverseTransformDirection(transform.right); }
            int n = ruedas != null ? ruedas.Length : 0;
            ruedaRest = new Quaternion[n]; ruedaEje = new Vector3[n];
            for (int i = 0; i < n; i++) if (ruedas[i]) { ruedaRest[i] = ruedas[i].localRotation; ruedaEje[i] = ruedas[i].InverseTransformDirection(transform.right); }
        }

        static Vector2 Planta(Vector3 p) => new Vector2(p.x, p.z);

        // Derecho detrás del cuatri: al comprarlo, al traerlo o si apareció en otro lado.
        public void Enderezar(VehiculoVista c)
        {
            if (!c) return;
            Medir();
            rumbo = c.Rumbo; bochaAntes = Acoplado.Bocha(Planta(c.Pos), rumbo); eje = Acoplado.Eje(bochaAntes, rumbo);
            puesto = true;
            if (choque) choque.enabled = false;
            Poner();
        }

        public void Saltito() => salto = 0;
        public void Volcar(float grados)
        {
            Medir();
            if (caja) caja.localRotation = cajaRest * Quaternion.AngleAxis(-grados, cajaEje);
            if (porton) porton.localRotation = portonRest * Quaternion.AngleAxis(grados * 1.7f, portonEje);   // cuelga y además se abre
        }

        // Cada cuadro, después de que se movió el cuatri.
        public void Seguir(VehiculoVista c, PlayerController pl, float dt)
        {
            if (!c) return;
            Medir();
            var bocha = Acoplado.Bocha(Planta(c.Pos), c.Rumbo);
            if (!puesto || (bocha - bochaAntes).sqrMagnitude > 4f) { Enderezar(c); return; }
            rumbo = Acoplado.Seguir(eje, bocha, c.Rumbo);
            var e = Acoplado.Eje(bocha, rumbo);
            rodado += Vector2.Dot(e - eje, Vehiculos.Rumbo(rumbo));
            eje = e; bochaAntes = bocha;
            if (salto >= 0) { salto += dt; if (salto > 1f) salto = -1; }
            if (cuerpo) cuerpo.localPosition = Vector3.up * (salto >= 0 ? Mathf.Abs(Mathf.Sin(salto * 11f)) * 0.06f * Mathf.Exp(-salto * 6f) : 0);
            Poner();
            for (int i = 0; i < ruedaRest.Length; i++)
                if (ruedas[i]) ruedas[i].localRotation = ruedaRest[i] * Quaternion.AngleAxis(Vehiculos.GiroRueda(rodado, Vehiculos.Perfil(Vehiculo.Cuatri).Rueda), ruedaEje[i]);
            if (!choque) return;
            if (c.Montado) choque.enabled = false;
            else if (!choque.enabled && pl)
            {
                // como el del cuatri: vuelve a chocar cuando el jugador salió del bulto
                var q = transform.InverseTransformPoint(pl.transform.position);
                float dx = Mathf.Max(Mathf.Abs(q.x) - Acoplado.Ancho * 0.5f, 0), dz = Mathf.Max(Mathf.Abs(q.z - Acoplado.Atras) - Acoplado.Largo * 0.5f, 0);
                if (dx * dx + dz * dz > VehiculoVista.LibreParaChocar * VehiculoVista.LibreParaChocar || Mathf.Abs(q.y) > 3f) choque.enabled = true;
            }
        }

        void Poner()
        {
            float pe = GroundShape.Height(eje.x, eje.y), pb = GroundShape.Height(bochaAntes.x, bochaAntes.y);
            transform.SetPositionAndRotation(new Vector3(eje.x, pe, eje.y), Quaternion.Euler(-Mathf.Atan2(pb - pe, Acoplado.Lanza) * Mathf.Rad2Deg, rumbo * Mathf.Rad2Deg, 0));
        }

        // ---------- el montón ----------
        void ArmarMonton()
        {
            monton = new GameObject("Monton").transform; monton.SetParent(carga, false);
            monton.rotation = Quaternion.LookRotation(transform.forward, transform.up);
            var l = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(l.GetComponent<Collider>()); l.name = "Losa";
            losa = l.transform; losa.SetParent(monton, false);
            var lr = l.GetComponent<Renderer>(); if (relleno) lr.sharedMaterial = relleno;
            int n = Col * Fil; mf = new MeshFilter[n]; rs = new Renderer[n]; alturas = new float[n];
            var rnd = new System.Random(7); float R() => (float)rnd.NextDouble();
            for (int i = 0; i < n; i++)
            {
                var g = new GameObject("Cogollo"); g.transform.SetParent(monton, false);
                mf[i] = g.AddComponent<MeshFilter>(); rs[i] = g.AddComponent<MeshRenderer>();
                float u = (i % Col + 0.5f) / Col - 0.5f, v = (i / Col + 0.5f) / Fil - 0.5f;
                // más alto al medio, como un montón
                alturas[i] = 0.13f * (1 - 3.2f * (u * u + v * v)) + 0.05f * R();
                g.transform.localPosition = new Vector3(u * (HuecoAncho - 0.1f) + (R() - 0.5f) * 0.06f, 0, v * (HuecoLargo - 0.12f) + (R() - 0.5f) * 0.08f);
                g.transform.localRotation = Quaternion.Euler(R() * 360, R() * 360, R() * 360);
            }
        }

        // Cuánto lleva y de qué: sube y baja suave.
        public void Mostrar(GameState s)
        {
            if (!carga || s == null) return;
            int n = Acoplado.Carga(s);
            float quiero = Acoplado.Avance(s);
            if (n == cargaVista && Mathf.Abs(nivel - quiero) < 1e-4f) return;
            if (!monton) ArmarMonton();
            nivel = cargaVista < 0 ? quiero : Mathf.MoveTowards(nivel, quiero, Time.deltaTime * 0.9f);
            cargaVista = n;
            if (n > 0 && s.acoRaza != razaVista && Game.I && Game.I.MallaRaza(s.acoRaza, out var malla, out var mats))
            {
                razaVista = s.acoRaza;
                float esc = Bola / Mathf.Max(0.01f, malla.bounds.size.magnitude / 1.7f);
                for (int i = 0; i < mf.Length; i++) { mf[i].sharedMesh = malla; rs[i].sharedMaterials = mats; mf[i].transform.localScale = Vector3.one * esc; }
            }
            bool ver = nivel > 0.0005f;
            if (monton.gameObject.activeSelf != ver) monton.gameObject.SetActive(ver);
            if (!ver) return;
            float alto = nivel * Hondo;
            losa.localScale = new Vector3(HuecoAncho, Mathf.Max(0.005f, alto), HuecoLargo); losa.localPosition = Vector3.up * alto * 0.5f;
            // con poca carga se ven pocos, sueltos en el piso
            int cuantos = Mathf.Clamp(Mathf.CeilToInt(nivel * 8f * mf.Length), 1, mf.Length);
            for (int i = 0; i < mf.Length; i++)
            {
                int k = i * 11 % mf.Length;   // salteados, que no se llene por filas
                rs[k].enabled = i < cuantos;
                var p = mf[k].transform.localPosition; p.y = alto + alturas[k] * Mathf.Min(1, nivel * 6f) + 0.03f; mf[k].transform.localPosition = p;
            }
        }
    }
}
