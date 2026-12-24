// Lo que se ve del dron (Dron.cs): da vueltas arriba de los corrales abiertos y, cuando queda un cogollo tirado, va,
// baja la garra colgada de un cable, lo engancha, lo sube y lo suelta arriba de la boca más cercana (una tolva o el caño).
// Las hélices giran y el cuerpo se inclina para donde acelera. Qué cogollo y a qué boca lo
// decide el juego (Game.DronBuscar / DestinoDron); acá se vuela con el DronPiloto.
using UnityEngine;

namespace Cosecha
{
    public sealed class DronVista : MonoBehaviour
    {
        public GameObject dronPrefab;
        public Material cableMaterial;
        public float escala = 1.3f;

        Transform cuerpo, garra, gancho;
        Transform[] helices;
        Quaternion[] heliceRest;
        Quaternion garraRest = Quaternion.identity;   // el giro de la garra relativo al dron, como vino en el modelo
        LineRenderer cable;
        Vector3 garraOff;                 // del origen de la garra al gancho (en el mundo, con la garra derecha)
        float pop = 1, yaw, buscar, t, giroHelice;
        Vector3 garraVel, garraPos;
        public DronPiloto Piloto { get; private set; }
        LooseBud carga; int cargaId;
        bool armado;

        public bool Volando => gameObject.activeSelf && cuerpo;
        public Vector3 Pos => Piloto != null ? Piloto.Pos : transform.position;
        public FaseDron Fase => Piloto != null ? Piloto.Fase : FaseDron.Ronda;
        public Vector3 GanchoPos => gancho ? gancho.position : garraPos;

        void Armar()
        {
            if (armado) return;
            armado = true;
            if (!dronPrefab) return;
            var m = Instantiate(dronPrefab, transform);
            m.name = "Dron";
            m.transform.localPosition = Vector3.zero; m.transform.localScale = Vector3.one * escala;
            // que el frente del modelo mire a +Z del contenedor
            var fr = PlantField.FindDeep(m.transform, "Frente");
            if (fr)
            {
                Vector3 f = transform.InverseTransformPoint(fr.position); f.y = 0;
                if (f.sqrMagnitude > 1e-6f) m.transform.localRotation = Quaternion.FromToRotation(f.normalized, Vector3.forward) * m.transform.localRotation;
            }
            cuerpo = m.transform;
            helices = new Transform[4]; heliceRest = new Quaternion[4];
            for (int i = 0; i < 4; i++) { helices[i] = PlantField.FindDeep(m.transform, "Helice" + i); if (helices[i]) heliceRest[i] = helices[i].localRotation; }
            garra = PlantField.FindDeep(m.transform, "Garra");
            gancho = PlantField.FindDeep(m.transform, "Gancho");
            if (garra)
            {
                // la garra cuelga suelta del cable: sale del modelo y se mueve sola
                garraRest = Quaternion.Inverse(transform.rotation) * garra.rotation;
                garra.SetParent(transform.parent, true);
                garra.localScale = Vector3.one * escala;
                garraOff = gancho ? gancho.position - garra.position : Vector3.down * 0.13f;
                garraPos = garra.position;
            }
            foreach (var r in m.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (garra) foreach (var r in garra.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            cable = new GameObject("Cable").AddComponent<LineRenderer>();
            cable.transform.SetParent(transform.parent, false);
            cable.positionCount = 2; cable.widthMultiplier = 0.014f; cable.useWorldSpace = true;
            cable.numCapVertices = 2; cable.sharedMaterial = cableMaterial;
            cable.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Aparece cuando lo comprás (sale de arriba del club con un saltito) y se va si reiniciás.
        public void Sync(GameState s, bool anim, Vector3 desde)
        {
            Armar();
            bool on = Dron.Tiene(s);
            if (on && (Piloto == null || !gameObject.activeSelf))
            {
                Piloto = new DronPiloto(desde);
                pop = anim ? 0 : 1;
                garraPos = desde + Vector3.down * Dron.Garra;
            }
            if (!on) { Soltar(); Piloto = null; }
            gameObject.SetActive(on);
            if (garra) garra.gameObject.SetActive(on);
            if (cable) cable.gameObject.SetActive(on);
        }

        void Soltar()
        {
            if (carga != null && !carga.dead && carga.id == cargaId) carga.dron = false;
            carga = null;
        }

        // Centro de la ronda: el medio de los corrales abiertos.
        static Vector3 CentroRonda(GameState s)
        {
            Vector3 c = Vector3.zero; int n = 0;
            for (int i = 0; i < Razas.Count; i++) if (s.Plantas(i) > 0) { var p = Corrales.CentroDe(i); c += new Vector3(p.x * 0.4f, 0, p.y); n++; }
            return n > 0 ? c / n : new Vector3(0, 0, 3);
        }

        public void Tick(float dt, Game g)
        {
            if (Piloto == null || !gameObject.activeSelf) return;
            t += dt;
            bool vivo = carga != null && !carga.dead && carga.id == cargaId && (carga.rest || carga.dron) && carga.trago < 0;

            // libre: cada tanto mira si quedó algo tirado
            if (Piloto.Libre)
            {
                if (carga != null) Soltar();
                buscar -= dt;
                if (buscar <= 0)
                {
                    buscar = 0.35f;
                    var b = g.DronBuscar(Piloto.Pos);
                    if (b != null)
                    {
                        carga = b; cargaId = b.id;
                        Piloto.Ir(b.p - garraOff + Vector3.up * b.radio * 0.5f, g.DestinoDron(b.p));
                        vivo = true;
                    }
                }
            }
            var e = Piloto.Tick(dt, vivo, Dron.Ronda(CentroRonda(g.S), t));
            if (e == EventoDron.Engancha && vivo) { g.DronEngancha(carga); }
            else if (e == EventoDron.Engancha) carga = null;
            if (e == EventoDron.Pierde) carga = null;
            if (e == EventoDron.Suelta)
            {
                if (carga != null && !carga.dead && carga.id == cargaId) g.DronSuelta(carga, Piloto.Vel);
                carga = null;
            }

            // cuerpo: posición, rumbo para donde va y la inclinación por la velocidad
            Vector3 hv = Piloto.Vel; hv.y = 0;
            if (hv.sqrMagnitude > 0.25f) yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, Mathf.Atan2(hv.x, hv.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-3f * dt)) * Mathf.Deg2Rad;
            var inc = Dron.Inclina(Piloto.Vel, yaw);
            float bob = Mathf.Sin(t * 2.1f) * 0.04f;
            transform.SetPositionAndRotation(Piloto.Pos + Vector3.up * bob,
                Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0) * Quaternion.Euler(inc.x, 0, inc.y));
            if (pop < 1) { pop = Mathf.Min(1, pop + dt * 1.4f); transform.localScale = Vector3.one * Pop(pop); }

            // hélices: rápidas siempre, más con carga
            giroHelice += dt * (Piloto.Cargado ? 2300f : 1900f);
            for (int i = 0; i < helices.Length; i++)
                if (helices[i]) helices[i].localRotation = Quaternion.AngleAxis(giroHelice * (i % 2 == 0 ? 1 : -1) + i * 40, Vector3.up) * heliceRest[i];

            // la garra cuelga del cable con un poco de vaivén; cerrada cuando lleva algo
            Vector3 quiere = Piloto.GarraPos + Vector3.up * bob;
            garraVel += ((quiere - garraPos) * 90f - garraVel * 14f) * dt;
            garraPos += garraVel * dt;
            if ((garraPos - quiere).sqrMagnitude > 1f) { garraPos = quiere; garraVel = Vector3.zero; }
            if (garra)
            {
                Vector3 arriba = transform.position - garraPos;
                var colgada = Quaternion.FromToRotation(Vector3.up, arriba.sqrMagnitude > 1e-4f ? arriba.normalized : Vector3.up);
                garra.SetPositionAndRotation(garraPos, colgada * Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0) * garraRest);
                bool cerrada = carga != null && carga.dron;
                float k = cerrada ? 0.72f : Piloto.Fase == FaseDron.Baja ? 1.12f : 0.92f;
                garra.localScale = Vector3.Lerp(garra.localScale, new Vector3(k, 1, k) * escala, 1 - Mathf.Exp(-10f * dt));
            }
            if (cable)
            {
                cable.SetPosition(0, transform.position + Vector3.down * 0.09f * escala);
                cable.SetPosition(1, garraPos);
            }
            // lo que lleva va colgado del gancho
            if (carga != null && carga.dron && !carga.dead && carga.id == cargaId)
                carga.p = GanchoPos + Vector3.down * carga.radio;

        }

        public void Reset(Vector3 pos) { Soltar(); Piloto?.Reset(pos); garraPos = pos + Vector3.down * Dron.Garra; garraVel = Vector3.zero; }

        static float Pop(float t)
        {
            if (t >= 1) return 1;
            float s = Mathf.Sin(t * Mathf.PI * 2.4f) * (1 - t) * 0.35f;
            return Mathf.Max(0.001f, Mathf.SmoothStep(0, 1, t * 1.6f) + s);
        }
    }
}
