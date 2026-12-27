// Cosecha · la cuadrilla: los empleados que contratás en la chacra. Cada uno trae su modelo (Aspecto.Modelo).
// Sin rig: cada pieza del FBX (Cuerpo, Cabeza, BrazoL/R, PiernaL/R) gira sobre su pivote, como el Gordo.
// Curri además tiene codos (AnteL/R, colgados del brazo) y párpados para el «noche, noche».
// Los peones caminan en línea recta, saltan las vallas de un brinco, cosechan y llevan el canasto a la tolva.
// Curri (el primero que contratás) tira cada planta a la tolva desde donde esté; antes de que entre ya se dio vuelta.
// Los demás juntan el canasto y cierran cada uno a su manera (Peones.Golpe): tiro libre, bombazo, volea, volcada, pique o saque.
// Cada uno puede tener su zona (Peones.Zona: uno o varios corrales) y su ritmo propio; lo que cobra va a su $/s (Tasa).
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public sealed class Cuadrilla : MonoBehaviour
    {
        public GameObject peonPrefab;                 // el peón genérico: entra si a alguno le falta su modelo
        public GameObject[] modelos;                  // uno por empleado, en el orden del plantel
        // Las piezas que tiene que traer cada modelo: las que giran sobre su pivote y el empty que marca el frente.
        public static readonly string[] Piezas = { "Cuerpo", "Cabeza", "BrazoL", "BrazoR", "PiernaL", "PiernaR", "Frente" };
        // Las que trae solo el que dobla los codos y cierra los ojos (hoy, Curri).
        public static readonly string[] Codos = { "AnteL", "AnteR", "Parpados" };

        public static GameObject PrefabDe(GameObject[] modelos, GameObject peon, int i)
            => modelos != null && i >= 0 && i < modelos.Length && modelos[i] ? modelos[i] : peon;
        public Transform spawn;                       // de dónde salen al contratarlos (la tolva si falta)

        readonly List<Peon> peones = new List<Peon>();     // en el orden del plantel: el 0 es el Chef Churri
        readonly HashSet<Plant> tomadas = new HashSet<Plant>();
        readonly List<Peones.Cand> cands = new List<Peones.Cand>();
        readonly List<Plant> candPlants = new List<Plant>();
        Game g;

        public int Contratados => peones.Count;
        public bool HayCurri => Curri != null;
        public IReadOnlyList<Peon> Lista => peones;
        public Peon Curri { get { foreach (var p in peones) if (p && p.EsCurri) return p; return null; } }
        public Peon De(int i) => i >= 0 && i < peones.Count ? peones[i] : null;

        // Alinea la cuadrilla con lo comprado. 'avisar' = recién comprado (toast y entrada en escena).
        public void Sync(Game game, bool avisar)
        {
            g = game;
            int quiero = Peones.Cuantos(g.S);
            while (peones.Count < quiero)
            {
                var p = Crear(peones.Count);
                if (!p) break;
                peones.Add(p);
                if (avisar) g.hud?.Toast(p.EsCurri ? "Llegó el Chef Churri. No camina hasta el club: tira de tres. Con Tab ves la cuadrilla."
                                                   : $"Contrataste a {p.Nombre}. {Peones.De(p.Indice).Remate}", 5f);
            }
            while (peones.Count > quiero) { Destroy(peones[peones.Count - 1].gameObject); peones.RemoveAt(peones.Count - 1); }
        }

        Peon Crear(int i)
        {
            var a = Peones.De(i);
            var prefab = PrefabDe(modelos, peonPrefab, i);
            if (!prefab) return null;
            var root = new GameObject(a.Curri ? a.Nombre : "Peon " + a.Nombre);
            root.transform.SetParent(transform, false);
            var modelo = Instantiate(prefab, root.transform);
            modelo.name = "Modelo";
            var p = root.AddComponent<Peon>();
            p.Armar(this, modelo.transform, i, a, Salida(i), g.S.time);
            return p;
        }

        // Cobró algo (canasto volcado o tiro que entró): para lo hecho y el $/s del HUD.
        public void Cobro(int i, float v)
        {
            if (!g || v <= 0) return;
            Peones.Cobrar(g.S, i, v);
            var p = De(i); if (p) p.Tasa.Sumar(g.S.time, v);
        }

        Vector3 Salida(int i)
        {
            Vector3 c = spawn ? spawn.position : Tolva;
            float a = i * 1.3f;
            c += new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.6f;
            c.y = GroundShape.Height(c.x, c.z);
            return c;
        }

        public Vector3 Tolva => g ? g.HopperPos : new Vector3(4.4f, 1.4f, -7.8f);
        public Vector3 TolvaPara(Vector3 desde) => g ? g.DescargaPara(desde) : Tolva;   // el pistaccio más cercano, o el acoplado estacionado (Game.Acoplado.cs)
        public bool AlAcoplado(Vector3 boca) => g && g.EsAcoplado(boca);
        public GameState Estado => g ? g.S : null;

        public void Tick(float dt)
        {
            if (!g) return;
            foreach (var p in peones) p.Tick(dt, g);
        }

        // ---------- plantas ----------
        public Plant Buscar(Vector3 desde, int zona)
        {
            cands.Clear(); candPlants.Clear();
            foreach (var p in g.field.plants)
            {
                float v = Economy.ValorCogollo(g.S, p.raza) * Economy.MultEspecial(p.gold, p.arco);
                foreach (var o in tomadas) { float dx = o.x - p.x, dz = o.z - p.z; if (dx * dx + dz * dz < 4f) { v *= Peones.Amontonado; break; } }
                cands.Add(new Peones.Cand
                {
                    x = p.x, z = p.z, lista = p.g >= 1, libre = p.res == null && !tomadas.Contains(p), valor = v, corral = p.raza
                });
                candPlants.Add(p);
            }
            int i = Peones.Elegir(cands, desde.x, desde.z, zona);
            if (i < 0) return null;
            tomadas.Add(candPlants[i]);
            return candPlants[i];
        }

        public void Soltar(Plant p) { if (p != null) tomadas.Remove(p); }

        // Las plantas que el empleado corta de paso con la suya: las maduras y libres de al lado (Peones.Manojo).
        readonly List<int> vecinas = new List<int>();
        public void Manojo(Plant centro, List<Plant> salida)
        {
            salida.Clear();
            if (Peones.Manojo <= 1) return;
            cands.Clear(); candPlants.Clear(); int yo = -1;
            foreach (var p in g.field.plants)
            {
                if (p.raza != centro.raza) continue;
                if (p == centro) yo = cands.Count;
                cands.Add(new Peones.Cand { x = p.x, z = p.z, lista = p.g >= 1, libre = p.res == null && !tomadas.Contains(p), corral = p.raza });
                candPlants.Add(p);
            }
            Peones.Vecinas(cands, yo, Peones.Manojo - 1, Peones.RadioManojo, vecinas);
            foreach (int i in vecinas) salida.Add(candPlants[i]);
        }

        // Separación: que no caminen uno adentro del otro.
        public Vector3 Empuje(Peon yo)
        {
            Vector3 f = Vector3.zero, a = yo.transform.position;
            void Uno(Peon o)
            {
                if (!o || o == yo) return;
                Vector3 d = a - o.transform.position; d.y = 0; float m = d.magnitude;
                if (m < 1.2f && m > 1e-3f) f += d / m * (1.2f - m);
            }
            foreach (var o in peones) Uno(o);
            return f;
        }
    }

    public sealed class Peon : MonoBehaviour
    {
        enum Fase { Quieto, Va, Cosecha, Vuelve, Vuelca, Tira, Festeja, Aguarda, Prepara, Volcada, Pose, Sienta }

        public string Nombre { get; private set; }
        public int Indice { get; private set; }
        public bool EsCurri { get; private set; }
        public Tasa Tasa { get; private set; }
        public int Viajes { get; private set; }
        public int Tiros { get; private set; }
        public int Cortadas { get; private set; }      // plantas, para medir (-autoshot-mapa-peones)
        public readonly float[] EnFase = new float[System.Enum.GetValues(typeof(Fase)).Length];   // segundos en cada fase
        public static string FaseNombre(int i) => ((Fase)i).ToString();
        public bool Tirando => fase == Fase.Tira;
        public bool Festejando => fase == Fase.Festeja;
        public bool Durmiendo => fase == Fase.Festeja && !erro && Peones.Duerme(festejo);
        public bool Cosechando => fase == Fase.Cosecha;
        public Golpe Golpe { get; private set; }
        public bool Rematando => fase == Fase.Prepara || fase == Fase.Volcada || fase == Fase.Pose;
        // Desde que arrancó el remate (para las capturas): sigue contando en el festejo y en el sentado.
        public float Tiempo => fase == Fase.Festeja ? Golpea + 0.3f + faseT : fase == Fase.Sienta ? 1.4f + faseT : faseT;
        public int Remates { get; private set; }
        public bool Saltando => hopT >= 0;

        Cuadrilla cq;
        Vector3 boca;                                  // la tolva a la que va a descargar: la andando más cercana
        bool alAcoplado;                               // esa boca es la del acoplado, que se puede ir
        Transform modelo, cuerpo, cabeza, brazoL, brazoR, anteL, anteR, parpados, piernaL, piernaR, canasto;
        Quaternion qCuerpo, qCabeza, qBrazoL, qBrazoR, qAnteL, qAnteR, qPiernaL, qPiernaR;
        Vector3 posModelo;

        Fase fase = Fase.Quieto;
        Plant meta; float faseT, paso, yaw, hopT = -1, esperaT;
        int carga; float valorCarga;
        Vector3 hacia; string grito; bool erro; float distTiro;
        string festejo;                                // lo que va a decir Curri si entra: se elige al soltar, porque decide la pose
        // Para las capturas: el tiro entra y festeja con esta frase. No se serializa: Unity guardaría "" en vez de null.
        [System.NonSerialized] public string FestejoFijo;
        float rango;                                   // a cuántos metros de la tolva se planta para tirar
        LooseBud pelota; int pelotaId; bool golpeo;    // el canasto que está por patear o sacar
        bool camino;                                   // si en este tick avanzó caminando (el brinco de la valla va con el paso)
        Transform raqueta;
        float alto;                                    // la volcada: cuánto sube del piso
        readonly System.Random rnd = new System.Random();
        float Rnd => (float)rnd.NextDouble();

        public void Armar(Cuadrilla c, Transform m, int indice, Aspecto a, Vector3 pos, float ahora)
        {
            bool curri = a.Curri;
            cq = c; boca = c.Tolva; modelo = m; Indice = indice; EsCurri = curri; Nombre = a.Nombre; Golpe = a.Golpe; Tasa = new Tasa(ahora);
            transform.position = pos;
            // el FBX mira hacia "Frente": lo giro para que el frente del peón sea +Z de la raíz
            var fr = PlantField.FindDeep(m, "Frente");
            if (fr)
            {
                Vector3 f = fr.position - m.position; f.y = 0;
                m.RotateAround(m.position, Vector3.up, Vector3.SignedAngle(f, Vector3.forward, Vector3.up));
            }
            posModelo = m.localPosition;
            Transform F(string n) => PlantField.FindDeep(m, n);
            cuerpo = F("Cuerpo"); cabeza = F("Cabeza"); brazoL = F("BrazoL"); brazoR = F("BrazoR");
            piernaL = F("PiernaL"); piernaR = F("PiernaR"); canasto = F("Canasto");
            anteL = F("AnteL"); anteR = F("AnteR"); parpados = F("Parpados");
            foreach (var n in new[] { "Boina", "Sombrero", "Gorra", "Bigote" }) { var t = F(n); if (t && cabeza) t.SetParent(cabeza, true); }
            foreach (var n in new[] { "NumeroFrente", "NumeroDorso" }) { var t = F(n); if (t && cuerpo) t.SetParent(cuerpo, true); }
            if (canasto && cuerpo) canasto.SetParent(cuerpo, true);
            Quaternion R(Transform t) => t ? Quaternion.Inverse(transform.rotation) * t.rotation : Quaternion.identity;
            qCuerpo = R(cuerpo); qCabeza = R(cabeza); qBrazoL = R(brazoL); qBrazoR = R(brazoR); qPiernaL = R(piernaL); qPiernaR = R(piernaR);
            // el antebrazo cuelga del brazo (trae la mano y la muñequera) y los párpados de la cabeza, apagados
            qAnteL = R(anteL); qAnteR = R(anteR);
            if (anteL && brazoL) anteL.SetParent(brazoL, true);
            if (anteR && brazoR) anteR.SetParent(brazoR, true);
            if (parpados) { if (cabeza) parpados.SetParent(cabeza, true); parpados.gameObject.SetActive(false); }
            if (!curri)
            {
                void Ver(string n, bool on) { var t = F(n); if (t) t.gameObject.SetActive(on); }
                Ver("Boina", a.Sombrero == Sombrero.Boina); Ver("Sombrero", a.Sombrero == Sombrero.Paja); Ver("Gorra", a.Sombrero == Sombrero.Gorra);
                Ver("Bigote", a.Bigote);
                Tenir(m, a);
            }
            if (canasto) canasto.gameObject.SetActive(false);
            if (a.Golpe == Golpe.Saque)
            {
                // la raqueta viene en el modelo, en la mano derecha; si falta (el peón genérico), se arma con cilindros
                raqueta = F("Raqueta");
                if (raqueta && brazoR) raqueta.SetParent(brazoR, true); else if (!raqueta) raqueta = Raqueta(m);
            }
            foreach (var r in m.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            yaw = Rnd * 360f; paso = Rnd * 6f;
            esperaT = 0.4f + Rnd;
        }

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        // La raqueta de repuesto: mango y cabeza ovalada, colgando de la mano derecha. Usa el material de la ropa para no salir rosa.
        Transform Raqueta(Transform m)
        {
            if (!brazoR) return null;
            Material baseMat = null;
            foreach (var r in m.GetComponentsInChildren<Renderer>(true))
                foreach (var x in r.sharedMaterials) if (x && x.name.StartsWith("M_PeonCamisa")) { baseMat = x; break; }
            var armR = brazoR.GetComponentInChildren<Renderer>();
            Vector3 mano = armR ? new Vector3(armR.bounds.center.x, armR.bounds.min.y, armR.bounds.center.z) : brazoR.position + Vector3.down * 0.55f;
            var root = new GameObject("Raqueta").transform;
            root.position = mano; root.rotation = transform.rotation;
            Transform Pieza(PrimitiveType t, Vector3 pos, Quaternion rot, Vector3 esc, string hex)
            {
                var go = GameObject.CreatePrimitive(t);
                var col = go.GetComponent<Collider>(); if (col) Destroy(col);
                go.transform.SetParent(root, false);
                go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = esc;
                var rr = go.GetComponent<Renderer>();
                if (baseMat) { var mt = new Material(baseMat); ColorUtility.TryParseHtmlString(hex, out var cc); mt.SetColor(BaseColor, cc); rr.sharedMaterial = mt; }
                return go.transform;
            }
            Pieza(PrimitiveType.Cylinder, new Vector3(0, -0.12f, 0), Quaternion.identity, new Vector3(0.045f, 0.12f, 0.045f), "#2a2a30");
            var marco = Pieza(PrimitiveType.Cylinder, new Vector3(0, -0.46f, 0), Quaternion.Euler(90, 0, 0), new Vector3(0.3f, 0.018f, 0.38f), "#d8382f");
            Pieza(PrimitiveType.Cylinder, new Vector3(0, -0.46f, 0), Quaternion.Euler(90, 0, 0), new Vector3(0.26f, 0.022f, 0.33f), "#f4f0dc");
            root.SetParent(brazoR, true);
            return root;
        }
        static void Tenir(Transform m, Aspecto a)
        {
            var mpb = new MaterialPropertyBlock();
            foreach (var r in m.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i]) continue;
                    string n = mats[i].name;
                    Color? c = n.StartsWith("M_PeonCamisa") ? a.Camisa : n.StartsWith("M_PeonPantalon") ? a.Pantalon : n.StartsWith("M_PeonSombrero") ? a.Gorro : (Color?)null;
                    if (c == null) continue;
                    r.GetPropertyBlock(mpb, i); mpb.SetColor(BaseColor, c.Value); r.SetPropertyBlock(mpb, i);
                }
            }
        }

        // ---------- cerebro ----------
        public void Tick(float dt, Game g)
        {
            faseT += dt; EnFase[(int)fase] += dt;
            camino = false;
            switch (fase)
            {
                case Fase.Quieto:
                    if ((esperaT -= dt) <= 0)
                    {
                        meta = cq.Buscar(transform.position, g.ZonaPeon(Indice));   // la suya, o el corral al que lo llamaste (Game.Chacra.cs)
                        int corral = CorralDeEspera(g);
                        if (meta != null) Cambiar(Fase.Va);
                        else if (carga > 0) IrATolva();
                        else if (corral >= 0 && Lejos(Peones.Espera(corral), 1.6f)) Cambiar(Fase.Aguarda);
                        else esperaT = 1f + Rnd;
                    }
                    break;
                case Fase.Aguarda:
                    // su zona sin nada maduro: va a esperar adentro del corral más cercano, al lado de la tranquera
                    {
                        int corral = CorralDeEspera(g);
                        if (corral < 0) { Cambiar(Fase.Quieto); esperaT = 0.2f; break; }
                        var e = Peones.Espera(corral);
                        if (Caminar(dt, new Vector3(e.x, 0, e.y), 0.9f) || faseT > 2.5f) { Cambiar(Fase.Quieto); esperaT = 0.3f; }
                    }
                    break;
                case Fase.Va:
                    if (meta == null || meta.g < 1 || (meta.res != null && meta.res != (object)this)) { cq.Soltar(meta); meta = null; Cambiar(Fase.Quieto); esperaT = 0.2f; break; }
                    if (Caminar(dt, new Vector3(meta.x, 0, meta.z), 0.75f)) { meta.res = this; Cambiar(Fase.Cosecha); }
                    break;
                case Fase.Cosecha:
                    Mirar(new Vector3(meta.x, 0, meta.z), dt);
                    if (meta.g < 1) { Liberar(); Cambiar(Fase.Quieto); break; }
                    meta.tug = Mathf.Max(meta.tug, 0.5f + 0.5f * Mathf.Sin(faseT * 18f));
                    if (faseT >= Peones.Cosecha(g.S, Indice)) Cosechar(g);
                    break;
                case Fase.Vuelve:
                    if (alAcoplado != g.EsAcoplado(boca)) { IrATolva(); break; }   // se lo llevaron (o ya se llenó): busca otra boca
                    if (Peones.Tira(Golpe) && !EsCurri && TiraDesdeAca()) { Cambiar(Fase.Prepara); golpeo = false; pelota = null; break; }
                    if (Caminar(dt, boca, Golpe == Golpe.Volcada ? 1.15f : 1.5f)) Cambiar(Golpe == Golpe.Volcada ? Fase.Volcada : Fase.Vuelca);
                    break;
                case Fase.Prepara:
                    Mirar(boca, dt);
                    Preparar(g);
                    break;
                case Fase.Volcada:
                    // salta, la clava con las dos manos y se queda un toque colgado
                    Mirar(boca, dt);
                    {
                        float t = faseT;
                        alto = t < 0.25f ? 0 : t < 0.6f ? Mathf.Sin((t - 0.25f) / 0.35f * Mathf.PI * 0.5f) * 1.35f : t < 1.0f ? 1.2f : Mathf.Max(0, 1.2f - (t - 1.0f) * 6f);
                        if (t >= 0.6f && valorCarga > 0)
                        {
                            g.VentaPeon(Indice, valorCarga, carga * Economy.YieldP(g.S.Lv("rinde")), boca);
                            carga = 0; valorCarga = 0; Viajes++; Remates++;
                            if (canasto) canasto.gameObject.SetActive(false);
                            g.hud?.FloatText(transform.position + Vector3.up * 3f, Peones.Grito(Golpe, 0), new Color(1f, 0.95f, 0.8f));
                            g.sfx?.Thud();
                            if (g.player && Vector3.Distance(g.player.transform.position, transform.position) < 12f) g.player.shake = Mathf.Max(g.player.shake, 0.25f);
                        }
                        if (t >= 1.25f) { alto = 0; grito = "x"; erro = false; distTiro = 0; Cambiar(Fase.Festeja); }
                    }
                    break;
                case Fase.Pose:
                    // la pose del rayo, mirando a la tribuna
                    if (faseT >= 1.4f) Cambiar(Fase.Sienta);
                    break;
                case Fase.Sienta:
                    if (faseT >= 3f) { Cambiar(Fase.Quieto); esperaT = 0.2f; }
                    break;
                case Fase.Vuelca:
                    Mirar(boca, dt);
                    if (faseT >= 0.7f)
                    {
                        g.VentaPeon(Indice, valorCarga, carga * Economy.YieldP(g.S.Lv("rinde")), boca);
                        carga = 0; valorCarga = 0; Viajes++;
                        if (canasto) canasto.gameObject.SetActive(false);
                        if (Golpe == Golpe.Pique)
                        {
                            Remates++;
                            g.hud?.FloatText(transform.position + Vector3.up * 2.4f, Peones.Grito(Golpe, 0), new Color(1f, 0.95f, 0.8f));
                            Cambiar(Fase.Pose);
                        }
                        else { Cambiar(Fase.Quieto); esperaT = 0.2f; }
                    }
                    break;
                case Fase.Tira:
                    Mirar(boca, dt);
                    if (faseT >= 0.42f && valorCarga > 0) Soltar(g);
                    if (faseT >= 0.62f) { Cambiar(Fase.Festeja); }
                    break;
                case Fase.Festeja:
                    // Curri, de espaldas a la tolva: ni mira si entró. Los demás la miran entrar.
                    if (EsCurri) Mirar(transform.position + (transform.position - boca), dt * 0.6f);
                    else Mirar(boca, dt);
                    {
                        float vuelo = distTiro > 0 ? Peones.VueloDe(Golpe, distTiro) : 0f;
                        if (faseT >= vuelo + 0.1f && grito != null)
                        {
                            g.hud?.FloatText(transform.position + Vector3.up * 2.3f, erro ? Peones.Errado(Golpe, Rnd) : EsCurri && festejo != null ? festejo : Peones.Festejo(Golpe, Rnd), erro ? new Color(0.95f, 0.55f, 0.5f) : new Color(1f, 0.85f, 0.3f));
                            grito = null;
                        }
                        if (faseT >= vuelo + 1.1f) { Cambiar(Fase.Quieto); esperaT = 0.1f; }
                    }
                    break;
            }
            // Si dejó de caminar en el aire (le sacaron la planta, se cansó de esperar), el brinco termina igual: cae donde está.
            if (hopT >= 0 && !camino)
            {
                var p = transform.position;
                p.y = GroundShape.Height(p.x, p.z) + Brincar(dt);
                transform.position = p;
            }
            Animar(dt);
        }

        void Cambiar(Fase f) { fase = f; faseT = 0; }

        // Para las capturas: lo planta en un lugar, mirando hacia 'a', y lo deja quieto.
        public void Posar(Vector3 pos, Vector3 a)
        {
            Liberar();
            transform.position = pos;
            Vector3 d = a - pos;
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            Cambiar(Fase.Quieto); esperaT = 1e6f; carga = 0; valorCarga = 0;
            if (canasto) canasto.gameObject.SetActive(false);
        }

        // Después de Posar: vuelve a trabajar.
        public void Seguir() => esperaT = 0.1f;

        void Liberar() { if (meta != null) { if (meta.res == (object)this) meta.res = null; cq.Soltar(meta); } meta = null; }
        readonly List<Plant> manojo = new List<Plant>();

        void Cosechar(Game g)
        {
            var p = meta;
            float val = Peones.ValorPlanta(g.S, p.raza, p.gold, p.arco);
            g.CosechaPeon(p);
            Liberar();
            valorCarga += val; carga++;
            // el manojo: de paso corta las maduras de al lado
            cq.Manojo(p, manojo);
            foreach (var v in manojo) { valorCarga += Peones.ValorPlanta(g.S, v.raza, v.gold, v.arco); carga++; g.CosechaPeon(v); }
            Cortadas += 1 + manojo.Count;
            if (EsCurri) { ElegirBoca(); Cambiar(Fase.Tira); hacia = boca; return; }
            if (canasto) canasto.gameObject.SetActive(true);
            if (carga >= Peones.CargaDe(Indice)) IrATolva();
            else { Cambiar(Fase.Quieto); esperaT = 0.15f; }
        }

        void Soltar(Game g)
        {
            Vector3 mano = (brazoR ? brazoR.position : transform.position + Vector3.up * 1.5f) + Vector3.up * 0.55f + transform.forward * 0.2f;
            Vector3 aro = boca + Vector3.down * 0.05f;
            Vector3 d = aro - mano; d.y = 0; distTiro = d.magnitude;
            erro = FestejoFijo == null && Peones.Erra(Rnd);
            festejo = FestejoFijo ?? Peones.FestejoCurri(distTiro, Rnd);
            if (erro) aro = Errada(g, aro);
            float t = Peones.Vuelo(distTiro);
            g.TiroCurri(Indice, mano, Peones.Tiro(mano, aro, t), t, valorCarga, carga * Economy.YieldP(g.S.Lv("rinde")), erro, alAcoplado);
            grito = Peones.Grito(distTiro);
            if (distTiro >= Peones.Triple || Rnd < 0.3f) g.hud?.FloatText(transform.position + Vector3.up * 2.1f, grito, new Color(1f, 0.95f, 0.8f));
            g.sfx?.Swish();
            carga = 0; valorCarga = 0; Tiros++;
        }

        // Dónde cae el tiro errado: en el pasto, a la vista. Nunca adentro del club ni abajo del mostrador.
        Vector3 Errada(Game g, Vector3 aro)
        {
            var c = Peones.Errada(new Vector2(aro.x, aro.z), Rnd, Rnd, g.budBlockers);
            return new Vector3(c.x, GroundShape.Height(c.x, c.y) + 0.1f, c.y);
        }

        // Se planta a tirar dentro de su rango, pero no pegado a la tolva: ahí la vuelca como cualquiera.
        bool TiraDesdeAca()
        {
            var t = new Vector2(boca.x, boca.z);
            return Lejos(t, 4f) && !Lejos(t, rango);
        }

        void ElegirBoca() { boca = cq.TolvaPara(transform.position); alAcoplado = cq.AlAcoplado(boca); }

        void IrATolva()
        {
            ElegirBoca();
            rango = Peones.Alcance(Golpe) * (0.7f + 0.3f * Rnd);
            Cambiar(Fase.Vuelve);
        }

        // ---------- el remate de los que tiran de lejos ----------
        // Tiro libre y bombazo: la apoya en el pasto, toma carrera corta y le pega. Volea: la tira para arriba y le pega en el aire.
        // Saque: la tira para arriba con la izquierda y le pega arriba de la cabeza.
        public float Golpea => Golpe == Golpe.Volea ? 0.78f : Golpe == Golpe.Saque ? 0.52f : 0.72f;

        void Preparar(Game g)
        {
            Vector3 fwd = transform.forward, der = transform.right, pie = transform.position;
            if (pelota == null && !golpeo)
            {
                if (valorCarga <= 0) { Cambiar(Fase.Quieto); esperaT = 0.2f; return; }
                int n = carga * Economy.YieldP(g.S.Lv("rinde"));
                switch (Golpe)
                {
                    case Golpe.Volea: pelota = g.Preparar(Indice, pie + Vector3.up * 1.3f + fwd * 0.5f, fwd * 1.1f + Vector3.up * 4.6f, valorCarga, n); break;
                    case Golpe.Saque: pelota = g.Preparar(Indice, pie + Vector3.up * 1.5f + fwd * 0.35f - der * 0.2f, Vector3.up * 5.3f + fwd * 0.25f, valorCarga, n); break;
                    default: pelota = g.Preparar(Indice, pie + fwd * 0.75f + Vector3.up * 0.4f, Vector3.zero, valorCarga, n); break;
                }
                pelotaId = pelota.id;
                if (canasto) canasto.gameObject.SetActive(false);
            }
            if (!golpeo && faseT >= Golpea)
            {
                golpeo = true;
                bool viva = pelota != null && pelota.id == pelotaId && !pelota.dead;
                float yld = carga * Economy.YieldP(g.S.Lv("rinde"));
                if (!viva) g.VentaPeon(Indice, valorCarga, (int)yld, boca);   // si el pool la reusó, igual cobra
                else
                {
                    Vector3 desde = pelota.p, aro = boca + Vector3.down * 0.05f;
                    Vector3 d = aro - desde; d.y = 0; distTiro = d.magnitude;
                    erro = Peones.Erra(Golpe, Rnd);
                    if (erro) aro = Errada(g, aro);
                    float t = Peones.VueloDe(Golpe, distTiro);
                    Vector3 extra = Golpe == Golpe.TiroLibre ? Peones.Comba(desde, aro, true) : Vector3.zero;
                    Vector3 eje = Vector3.Cross(Vector3.up, d.normalized);
                    float bamb = Golpe == Golpe.Bombazo ? Peones.Jabulani : 0f;
                    g.Golpear(pelota, Peones.Tiro(desde, aro, t, extra), extra, eje, bamb, t, erro, alAcoplado);
                    grito = "x";
                    g.hud?.FloatText(transform.position + Vector3.up * 2.4f, Peones.Grito(Golpe, distTiro), new Color(1f, 0.95f, 0.8f));
                }
                if (Golpe == Golpe.Saque) g.sfx?.Raqueta(); else g.sfx?.Patada();
                pelota = null; carga = 0; valorCarga = 0; Tiros++; Remates++;
            }
            if (golpeo && faseT >= Golpea + 0.3f) { if (grito == null) { Cambiar(Fase.Quieto); esperaT = 0.2f; } else Cambiar(Fase.Festeja); }
        }

        // ---------- moverse ----------
        bool Caminar(float dt, Vector3 a, float llegar)
        {
            Vector3 p = transform.position, d = a - p; d.y = 0;
            float m = d.magnitude;
            if (m <= llegar && hopT < 0) return true;
            // si en el medio hay un local del pueblo, lo rodea
            var via = Pueblo.Rumbo(new Vector2(p.x, p.z), new Vector2(a.x, a.z));
            if (via.x != a.x || via.y != a.z) { a = new Vector3(via.x, 0, via.y); d = a - p; d.y = 0; m = d.magnitude; }
            Vector3 dir = d / Mathf.Max(m, 1e-4f);
            Mirar(a, dt);
            float v = Peones.PasoDe(cq.Estado, Indice);
            // la valla se salta de un brinco
            if (hopT < 0 && Physics.Raycast(p + Vector3.up * 0.55f, dir, out var hit, 0.75f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.name == "Choque")
            hopT = 0;
            Vector3 mv = dir * v + cq.Empuje(this) * 2f;
            p += mv * dt;
            p.y = GroundShape.Height(p.x, p.z) + (hopT >= 0 ? Brincar(dt) : 0);
            transform.position = p;
            paso += dt * v * 2.4f;
            camino = true;
            return false;
        }

        // Avanza el brinco y devuelve a qué altura del piso va; al caer lo da por terminado.
        float Brincar(float dt)
        {
            hopT += dt;
            if (hopT >= Peones.BrincoDura) { hopT = -1; return 0; }
            return Peones.Brinco(hopT);
        }

        // El corral de su zona donde le toca esperar (el más cercano); -1 si está libre.
        int CorralDeEspera(Game g) { var p = transform.position; return Peones.CorralDeEspera(g.ZonaPeon(Indice), new Vector2(p.x, p.z)); }

        bool Lejos(Vector2 a, float r) { var p = transform.position; float dx = a.x - p.x, dz = a.y - p.z; return dx * dx + dz * dz > r * r; }

        void Mirar(Vector3 a, float dt)
        {
            Vector3 d = a - transform.position; d.y = 0;
            if (d.sqrMagnitude < 1e-4f) return;
            float target = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            yaw = Mathf.MoveTowardsAngle(yaw, target, 540f * dt);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        // ---------- animación ----------
        Peones.Pose pose;                                    // brazos, codos y cabeza, ya suavizados
        float piernaA, patadaL, patadaR, cuerpoA;
        float kL, kR, cA;                                    // lo que piden las fases: patada de cada pierna e inclinación del cuerpo

        void Animar(float dt)
        {
            bool camina = (fase == Fase.Va || fase == Fase.Vuelve || fase == Fase.Aguarda) && hopT < 0;
            float s = Mathf.Sin(paso), k = 1 - Mathf.Exp(-14f * dt);
            float bL = 0, bR = 0, zL = 0, zR = 0, pA = 0, hA = 0, hZ = 0, bob = 0;
            float tL = 0, tR = 0, cL = -8, cR = -8;         // el giro del brazo y el codo (solo los usa el que tiene antebrazo)
            bool ojos = false;
            kL = kR = cA = 0;
            if (camina) { bL = s * 24; bR = -s * 24; pA = s * 30; bob = Mathf.Abs(Mathf.Cos(paso)) * 0.045f; hA = 3; cL = -28 + s * 14; cR = -28 - s * 14; }
            if (hopT >= 0) { bL = bR = -70; pA = 0; hA = -8; cL = cR = -40; }
            switch (fase)
            {
                case Fase.Cosecha:
                    float w = Mathf.Sin(faseT * 14f);
                    bL = -65 + w * 14; bR = -65 - w * 14; hA = 22; bob = -0.04f; cL = -30 + w * 12; cR = -30 - w * 12; break;
                case Fase.Vuelve when carga > 0 && !EsCurri:
                    bL = bR = -55; break;
                case Fase.Vuelca:
                    bL = bR = -55 - 50 * Mathf.Sin(Mathf.Clamp01(faseT / 0.7f) * Mathf.PI); hA = 10; break;
                case Fase.Tira:
                    float u = Mathf.Clamp01(faseT / 0.42f);
                    bR = Mathf.Lerp(-40, -175, u); bL = Mathf.Lerp(-40, -150, u) * (faseT < 0.42f ? 1 : 0.4f);
                    hA = Mathf.Lerp(0, -18, u); bob = -0.08f * Mathf.Sin(u * Mathf.PI) + (faseT > 0.42f ? 0.12f * Mathf.Exp(-(faseT - 0.42f) * 8) : 0);
                    // el tiro en suspensión: sube con el codo doblado y lo estira al soltar; la izquierda acompaña
                    cR = Mathf.Lerp(-105, 0, u * u); cL = Mathf.Lerp(-80, -20, u);
                    break;
                case Fase.Festeja:
                    float e = Mathf.Clamp01(faseT / 0.25f);
                    switch (Golpe)
                    {
                        case Golpe.TiroLibre:   // los dos índices al cielo
                            bL = -175 * e; bR = -175 * e; zL = 6 * e; zR = -6 * e; hA = -22 * e; bob = 0.06f * Mathf.Abs(Mathf.Sin(faseT * 6f)) * e; break;
                        case Golpe.Bombazo:     // puño cerrado, para arriba y para abajo
                            bR = -110 - 45 * Mathf.Sin(faseT * 13f); zR = -12; bL = -25; hA = -8 * e; break;
                        case Golpe.Volea:       // el arquero: un brazo apunta, el otro tensa la cuerda
                            bL = -88 * e; zL = 8 * e; bR = -95 * e; zR = -55 * e; hZ = 6 * e; cA = -6 * e; break;
                        case Golpe.Volcada:     // saca músculo
                            bL = -15 * e; bR = -15 * e; zL = 82 * e; zR = -82 * e; hA = -12 * e; cA = -8 * e; bob = -0.05f * e; break;
                        case Golpe.Saque:       // abre los brazos a la tribuna
                            bL = -70 * e; bR = -70 * e; zL = 70 * e; zR = -70 * e; hA = -14 * e; cA = -5 * e; break;
                        default:
                            if (Durmiendo && anteL && anteR)
                            {
                                // Curri, «noche, noche»: de espaldas a la tolva, las manos juntas contra el cachete, la cabeza
                                // apoyada y los ojos cerrados
                                var n = Peones.PoseNoche;
                                bL = n.bL * e; zL = n.zL * e; tL = n.tL * e; cL = n.cL * e; bR = n.bR * e; zR = n.zR * e; tR = n.tR * e; cR = n.cR * e;
                                hA = n.hA * e; hZ = n.hZ * e; bob = -0.02f * e;
                                ojos = faseT > 0.16f;
                                break;
                            }
                            // Curri: de espaldas a la tolva, los dos brazos arriba en V y un saltito
                            bL = -165 * e; bR = -165 * e; zL = 28 * e; zR = -28 * e; hZ = 10 * Mathf.Sin(faseT * 5); hA = -10 * e; cL = cR = 0;
                            bob = 0.1f * Mathf.Abs(Mathf.Sin(faseT * 7f)) * e; break;
                    }
                    break;
                case Fase.Prepara:
                    {
                        float gT = Golpea, ida = Mathf.Clamp01(faseT / (gT - 0.08f)), vuelta = Mathf.Clamp01((faseT - gT + 0.08f) / 0.16f);
                        switch (Golpe)
                        {
                            case Golpe.Saque:
                                // la izquierda tira para arriba; la derecha (la raqueta) va atrás de la cabeza y baja de golpe
                                bL = faseT < 0.35f ? Mathf.Lerp(-30, -170, faseT / 0.35f) : -170 + 120 * Mathf.Clamp01((faseT - 0.45f) / 0.3f);
                                bR = vuelta <= 0 ? Mathf.Lerp(-40, -215, ida) : Mathf.Lerp(-215, -45, vuelta);
                                hA = -25 * ida * (1 - vuelta); cA = -10 * ida * (1 - vuelta) + 8 * vuelta;
                                bob = vuelta > 0 && vuelta < 1 ? 0.08f : 0; break;
                            case Golpe.Volea:
                                // abre los brazos, se tira para atrás y la pierna derecha sube a buscarla
                                bL = -60 * ida; bR = -40 * ida; zL = 60 * ida; zR = -60 * ida; cA = -8 * ida;
                                kR = vuelta <= 0 ? 25 * ida : Mathf.Lerp(25, -105, vuelta); hA = -10 * ida; break;
                            default:
                                // tiro libre (zurda) y bombazo (derecha): la pierna atrás y después el latigazo
                                float pat = vuelta <= 0 ? 48 * ida : Mathf.Lerp(48, -82, vuelta);
                                if (Golpe == Golpe.TiroLibre) kL = pat; else kR = pat;
                                bool zurda = Golpe == Golpe.TiroLibre;
                                bL = zurda ? 20 : -45; bR = zurda ? -45 : 20; zL = 35; zR = -35; hA = 18; cA = 6 + 6 * vuelta; break;
                        }
                    }
                    break;
                case Fase.Volcada:
                    {
                        float c = faseT < 0.25f ? faseT / 0.25f : 0;
                        bL = bR = faseT < 0.25f ? -40 : faseT < 1.0f ? -172 : Mathf.Lerp(-172, -20, (faseT - 1.0f) / 0.25f);
                        bob = -0.18f * Mathf.Sin(c * Mathf.PI); hA = faseT > 0.25f && faseT < 1.0f ? -15 : 0;
                        kL = kR = faseT > 0.3f && faseT < 1.0f ? -25 : 0;
                    }
                    break;
                case Fase.Pose:
                    // el rayo: el brazo izquierdo apunta al cielo en diagonal, el derecho doblado atrás
                    bL = -145; zL = 30; bR = -40; zR = -45; hA = -15; hZ = 12; cA = -8; break;
                case Fase.Sienta:
                    // "después se sienta": en el piso, piernas estiradas, se apoya en las manos
                    {
                        float a = Mathf.Clamp01(faseT / 0.35f) * (1 - Mathf.Clamp01((faseT - 2.7f) / 0.3f));
                        bob = -0.55f * a; kL = kR = -85 * a; bL = bR = 30 * a; zL = 12 * a; zR = -12 * a; hA = -6 * a; cA = -8 * a;
                    }
                    break;
            }
            pose = Peones.Pose.Lerp(pose, new Peones.Pose { bL = bL, zL = zL, tL = tL, cL = cL, bR = bR, zR = zR, tR = tR, cR = cR, hA = hA, hZ = hZ }, k);
            piernaA = Mathf.Lerp(piernaA, pA, k);
            Aplicar(pose);
            if (parpados && parpados.gameObject.activeSelf != ojos) parpados.gameObject.SetActive(ojos);

            var root = transform.rotation;
            void Rot(Transform t, Quaternion rest, float x, float z) { if (t) t.rotation = root * Peones.Giro(z, x) * rest; }
            float k2 = 1 - Mathf.Exp(-34f * dt);             // las patadas son latigazos
            patadaL = Mathf.Lerp(patadaL, kL, k2); patadaR = Mathf.Lerp(patadaR, kR, k2);
            cuerpoA = Mathf.Lerp(cuerpoA, (fase == Fase.Cosecha ? 8 : 0) + cA, k);
            Rot(piernaL, qPiernaL, -piernaA + patadaL, 0); Rot(piernaR, qPiernaR, piernaA + patadaR, 0);
            Rot(cuerpo, qCuerpo, cuerpoA, 0);
            float breathe = Mathf.Sin(Time.time * 2.1f + paso) * 0.008f;
            modelo.localPosition = posModelo + Vector3.up * (bob + breathe + alto);
        }

        // Pone los brazos, los codos y la cabeza en una pose, sin suavizar. El antebrazo dobla sobre el eje «derecha»
        // del brazo ya girado; como cuelga de él, la posición la hereda sola. El giro del brazo sobre su eje solo sirve
        // para orientar el codo: al que no tiene antebrazo no se le aplica.
        public void Aplicar(in Peones.Pose p)
        {
            var root = transform.rotation;
            Quaternion gL = root * Peones.Giro(p.zL, p.bL, anteL ? p.tL : 0), gR = root * Peones.Giro(p.zR, p.bR, anteR ? p.tR : 0);
            if (brazoL) brazoL.rotation = gL * qBrazoL;
            if (brazoR) brazoR.rotation = gR * qBrazoR;
            if (anteL) anteL.rotation = gL * Peones.Giro(0, p.cL) * qAnteL;
            if (anteR) anteR.rotation = gR * Peones.Giro(0, p.cR) * qAnteR;
            if (cabeza) cabeza.rotation = root * Peones.Giro(p.hZ, p.hA) * qCabeza;
        }

        void OnDestroy() { Liberar(); }
    }
}
