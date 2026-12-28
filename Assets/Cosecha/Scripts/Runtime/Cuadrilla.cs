// Cosecha · la cuadrilla: los empleados que contratás en la chacra. Cada uno trae su modelo (Aspecto.Modelo), de una sola piel con
// esqueleto y clips (plantel.py). Acá está qué hacen; cómo se mueven, en Peon.Cuerpo.cs, CuerpoPeon.cs y PosesPeon.cs.
// Caminan en línea recta, saltan las vallas de un brinco, cosechan y llevan el canasto a la tolva.
// Curri (el primero que contratás) tira cada planta a la tolva desde donde esté; antes de que entre ya se dio vuelta.
// Los demás juntan el canasto y cierran cada uno a su manera (Peones.Golpe): tiro libre, bombazo, volea, volcada, pique o saque.
// Cada uno puede tener su zona (Peones.Zona: uno o varios corrales) y su ritmo propio; lo que cobra va a su $/s (Tasa).
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public sealed class Cuadrilla : MonoBehaviour
    {
        [System.Serializable] public sealed class ClipsDe { public AnimationClip[] clips; }

        public GameObject[] modelos;                  // uno por empleado, en el orden del plantel
        public ClipsDe[] clips;                       // y los clips que trae cada modelo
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
            var prefab = modelos != null && i < modelos.Length ? modelos[i] : null;
            if (!prefab) return null;
            var root = new GameObject(a.Curri ? a.Nombre : "Peon " + a.Nombre);
            root.transform.SetParent(transform, false);
            var modelo = Instantiate(prefab, root.transform);
            modelo.name = "Modelo";
            var p = root.AddComponent<Peon>();
            p.Armar(this, modelo.transform, clips != null && i < clips.Length ? clips[i].clips : null, i, a, Salida(i), g.S.time);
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
        public void Manojo(Plant centro, List<Plant> salida, float mas = 1f)
        {
            salida.Clear();
            int cuantas = Mathf.RoundToInt(Peones.Manojo * mas);
            if (cuantas <= 1) return;
            cands.Clear(); candPlants.Clear(); int yo = -1;
            foreach (var p in g.field.plants)
            {
                if (p.raza != centro.raza) continue;
                if (p == centro) yo = cands.Count;
                cands.Add(new Peones.Cand { x = p.x, z = p.z, lista = p.g >= 1, libre = p.res == null && !tomadas.Contains(p), corral = p.raza });
                candPlants.Add(p);
            }
            Peones.Vecinas(cands, yo, cuantas - 1, Peones.RadioManojo * Mathf.Sqrt(mas), vecinas);
            foreach (int i in vecinas) salida.Add(candPlants[i]);
        }

        // ¿Tiene cerca a uno que baila? (Convite.cs; el que baila no se contagia a sí mismo)
        public bool Contagiado(Peon yo)
        {
            if (yo.Colocon.Efecto == 5 || yo.Colocon.Palido) return false;
            foreach (var o in peones) if (o && o != yo && o.Colocon.Efecto == 5 && (o.transform.position - yo.transform.position).sqrMagnitude < Convite.Contagia * Convite.Contagia) return true;
            return false;
        }
        public void CortarPegues() { foreach (var p in peones) if (p) p.Colocon.Cortar(); }
        // Al que le ofrecés el porro: el más centrado en la mira de los que tenés cerca.
        public Peon ParaConvidar(Vector3 ojos, Vector3 mira)
        {
            Peon mejor = null; float m = 0;
            foreach (var p in peones) if (p && p.PuedeFumar && Convite.AlAlcance(ojos, mira, p.transform.position, out float c) && c > m) { m = c; mejor = p; }
            return mejor;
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

    public sealed partial class Peon : MonoBehaviour
    {
        enum Fase { Quieto, Va, Cosecha, Vuelve, Vuelca, Tira, Festeja, Aguarda, Prepara, Volcada, Pose, Sienta, Convida, Palida }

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
        public bool Caminando => fase == Fase.Va || fase == Fase.Vuelve || fase == Fase.Aguarda;
        public Golpe Golpe { get; private set; }
        public bool Rematando => fase == Fase.Prepara || fase == Fase.Volcada || fase == Fase.Pose;
        // Desde que arrancó el remate (para las capturas): sigue contando en el festejo y en el sentado.
        public float Tiempo => fase == Fase.Festeja ? Golpea + 0.3f + faseT : fase == Fase.Sienta ? 1.4f + faseT : faseT;
        public int Remates { get; private set; }
        public bool Saltando => hopT >= 0;

        Cuadrilla cq;
        Vector3 boca;                                  // la tolva a la que va a descargar: la andando más cercana
        bool alAcoplado;                               // esa boca es la del acoplado, que se puede ir
        Transform canasto;                             // el del modelo: se ve cuando lleva algo

        Fase fase = Fase.Quieto;
        Plant meta; float faseT, yaw, hopT = -1, esperaT;
        int carga; float valorCarga;
        Vector3 hacia; string grito; bool erro; float distTiro;
        string festejo;                                // lo que va a decir Curri si entra: se elige al soltar, porque decide la pose
        // Para las capturas: el tiro entra, y Curri festeja con esta frase. No se serializa: Unity guardaría "" en vez de null.
        [System.NonSerialized] public string FestejoFijo;
        float rango;                                   // a cuántos metros de la tolva se planta para tirar
        LooseBud pelota; int pelotaId; bool golpeo;    // el canasto que está por patear o sacar
        bool camino;                                   // si en este tick avanzó caminando (el brinco de la valla va con el paso)
        float alto;                                    // la volcada: cuánto sube del piso
        readonly System.Random rnd = new System.Random();
        float Rnd => (float)rnd.NextDouble();

        public void Armar(Cuadrilla c, Transform m, AnimationClip[] clips, int indice, Aspecto a, Vector3 pos, float ahora)
        {
            cq = c; boca = c.Tolva; Indice = indice; EsCurri = a.Curri; Nombre = a.Nombre; Golpe = a.Golpe; Tasa = new Tasa(ahora);
            transform.position = pos;
            ArmarCuerpo(m, clips);
            yaw = Rnd * 360f;
            esperaT = 0.4f + Rnd;
        }

        // ---------- cerebro ----------
        public void Tick(float dt, Game g)
        {
            faseT += dt; EnFase[(int)fase] += dt;
            camino = false;
            PegueTick(dt, g);                              // Peon.Fuma.cs
            switch (fase)
            {
                case Fase.Quieto:
                    if ((esperaT -= dt) <= 0)
                    {
                        if (carga >= Peones.CargaDe(Indice)) { IrATolva(); break; }    // lo cortaste en el camino para convidarlo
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
                    if (faseT >= Peones.Cosecha(g.S, Indice) / Corte) Cosechar(g);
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
                        alto = t < 0.25f ? 0 : t < 0.6f ? Mathf.Sin((t - 0.25f) / 0.35f * Mathf.PI * 0.5f) * 0.9f : t < 1.0f ? Mathf.Lerp(0.9f, 0.75f, (t - 0.6f) / 0.1f) : Mathf.Max(0, 0.75f - (t - 1.0f) * 5f);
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
                case Fase.Convida: ConviteTick(dt, g); break;
                case Fase.Palida:
                    if (!Colocon.Palido) { Cambiar(Fase.Quieto); Descansa(); }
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

        // Para las capturas: con el canasto lleno (Curri, con una planta), a la tolva; si ya está a tiro, remata.
        public void Cargar()
        {
            carga = Peones.CargaDe(Indice); valorCarga = 1; esperaT = 0;
            if (EsCurri) { ElegirBoca(); hacia = boca; Cambiar(Fase.Tira); return; }
            if (canasto) canasto.gameObject.SetActive(true);
            IrATolva();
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
            float paga = Colocon.Trabajo.Paga;             // el pegue: elige mejor (Convite.cs)
            valorCarga += val * paga; carga++;
            // el manojo: de paso corta las maduras de al lado
            cq.Manojo(p, manojo, Colocon.Trabajo.Manojo);
            foreach (var v in manojo) { valorCarga += Peones.ValorPlanta(g.S, v.raza, v.gold, v.arco) * paga; carga++; g.CosechaPeon(v); }
            Cortadas += 1 + manojo.Count;
            if (EsCurri) { ElegirBoca(); Cambiar(Fase.Tira); hacia = boca; return; }
            if (canasto) canasto.gameObject.SetActive(true);
            if (carga >= Peones.CargaDe(Indice)) IrATolva();
            else { Cambiar(Fase.Quieto); esperaT = 0.15f; }
        }

        void Soltar(Game g)
        {
            Vector3 mano = SaleDeLaMano;
            Vector3 aro = boca + Vector3.down * 0.05f;
            Vector3 d = aro - mano; d.y = 0; distTiro = d.magnitude;
            erro = FestejoFijo == null && Peones.Erra(DadoErra);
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
                    erro = FestejoFijo == null && Peones.Erra(Golpe, DadoErra);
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
            if (tosiendo > 0 && hopT < 0) return false;     // frenó a toser
            // si en el medio hay un local del pueblo, lo rodea
            var via = Pueblo.Rumbo(new Vector2(p.x, p.z), new Vector2(a.x, a.z));
            if (via.x != a.x || via.y != a.z) { a = new Vector3(via.x, 0, via.y); d = a - p; d.y = 0; m = d.magnitude; }
            Vector3 dir = d / Mathf.Max(m, 1e-4f);
            Mirar(a, dt);
            float v = Peones.PasoDe(cq.Estado, Indice) * Colocon.Trabajo.Paso;
            // la valla se salta de un brinco
            if (hopT < 0 && Physics.Raycast(p + Vector3.up * 0.55f, dir, out var hit, 0.75f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.name == "Choque")
            hopT = 0;
            Vector3 mv = dir * v + cq.Empuje(this) * 2f;
            p += mv * dt;
            p.y = GroundShape.Height(p.x, p.z) + (hopT >= 0 ? Brincar(dt) : 0);
            transform.position = p;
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

        void OnDestroy() { Liberar(); cuerpo?.Soltar(); }
    }
}
