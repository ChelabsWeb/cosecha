// Cosecha · el campo dibujado con instancing de GPU (línea chacra, 25/12/26; desde el 26/12, corrales de 256 plantas).
// Con 1.536 plantas y miles de cogollos, un MeshRenderer por pieza eran miles de llamadas de dibujo por cuadro (y otras
// tantas en cada pasada de sombras). Acá las plantas de los corrales y sus cogollos comunes se dibujan por tandas:
// una llamada por malla, material y nivel de detalle. Los objetos siguen existiendo (el juego usa sus posiciones);
// lo único que cambia es quién los dibuja.
//  · Detalle: las mallas traen niveles generados al importar (Mesh LOD); cuanto más lejos, más simple.
//  · Lo que queda fuera de cámara no se manda; las plantas cercanas igual tiran sombra aunque estén detrás tuyo.
//  · La sombra usa la malla dos niveles más simple, y los cogollos instanciados no tiran sombra.
//  · Un cogollo que necesita brillo propio (apuntado, dorado, con moho) vuelve a su MeshRenderer: CampoGpu.Cogollo.
// Las plantas de la cueva no pasan por acá.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cosecha
{
    public sealed class CampoGpu
    {
        // ---------- números (puros, con tests) ----------
        // Hasta dónde llega cada nivel de detalle, en metros desde la cámara: 0 = la malla entera, cada nivel la mitad.
        public static readonly float[] Lejos = { 10f, 22f, 55f };   // hasta los 55 m no baja de un cuarto de los triángulos: más simple se veía pelado
        public static int Niveles => Lejos.Length + 1;
        public const float SombraHasta = 18f;      // las plantas a menos de esto tiran sombra
        public const int SombraBaja = 2;           // cuántos niveles más simple es la malla de la sombra
        public const float Radio = 1.7f;           // la esfera que envuelve una planta con sus cogollos
        public const float BajoTierra = -1.5f;     // con la cámara más abajo que esto estás en la cueva: el campo no se dibuja
        public const int PorLlamada = 1023;

        // Apagado, todo vuelve a dibujarse con sus MeshRenderer (para comparar el rendimiento y por si una placa no lo banca).
        public static bool Activo = true;

        public static int Nivel(float distancia)
        {
            for (int i = 0; i < Lejos.Length; i++) if (distancia < Lejos[i]) return i;
            return Lejos.Length;
        }

        // Cada cuántos cuadros se mueve una planta (la brisa y el tamaño de los cogollos) según a qué distancia está del
        // jugador: con 1.536 plantas, moverlas todas en cada cuadro se comía el procesador. Crecer, crecen siempre.
        public const float CercaTodo = 16f, CercaMedio = 40f;
        public static int CadaCuantos(float distancia) => distancia < CercaTodo ? 1 : distancia < CercaMedio ? 2 : 8;

        // El nivel que se le pide a una malla que tiene 'lods' niveles (0 o 1 = no tiene).
        public static int NivelDe(int nivel, int lods) => Mathf.Clamp(nivel, 0, Mathf.Max(1, lods) - 1);

        // ¿La esfera toca el volumen de la cámara? (planos mirando hacia adentro, como los da GeometryUtility)
        public static bool Visible(Plane[] planos, Vector3 centro, float radio)
        {
            for (int i = 0; i < planos.Length; i++) if (planos[i].GetDistanceToPoint(centro) < -radio) return false;
            return true;
        }

        // ---------- tandas ----------
        sealed class Tanda
        {
            public Matrix4x4[] m = new Matrix4x4[64]; public int n;
            public void Sumar(in Matrix4x4 x)
            {
                if (n == m.Length) System.Array.Resize(ref m, m.Length * 2);
                m[n++] = x;
            }
        }

        sealed class Lote
        {
            public Mesh mesh; public Material[] mats; public int lods, capa;
            public readonly Tanda[] vista, sombra;
            public Lote(int niveles)
            {
                vista = new Tanda[niveles]; sombra = new Tanda[niveles];
                for (int i = 0; i < niveles; i++) { vista[i] = new Tanda(); sombra[i] = new Tanda(); }
            }
            public void Vaciar() { foreach (var t in vista) t.n = 0; foreach (var t in sombra) t.n = 0; }
        }

        struct Parte { public Transform t; public Renderer r; public int lote; }
        sealed class Datos { public Parte[] cuerpo; public Parte[][] cogollos; public int propios; }   // propios: un bit por slot con su MeshRenderer prendido

        readonly List<Lote> lotes = new List<Lote>();
        readonly List<Datos> datos = new List<Datos>();
        readonly Plane[] planos = new Plane[6];
        bool apagado;                               // los MeshRenderer están prendidos porque Activo pasó a falso
        public int Llamadas { get; private set; }   // las del último cuadro (para el registro de rendimiento)
        public int Instancias { get; private set; }

        int LoteDe(MeshFilter mf, Renderer r)
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < lotes.Count; i++)
            {
                var l = lotes[i];
                if (l.mesh != mf.sharedMesh || l.mats.Length != mats.Length) continue;
                bool igual = true;
                for (int k = 0; k < mats.Length && igual; k++) igual = l.mats[k] == mats[k];
                if (igual) return i;
            }
            int lods = Mathf.Max(1, mf.sharedMesh.lodCount);   // una tanda por nivel de la malla: la sombra usa niveles más bajos que la vista
            lotes.Add(new Lote(lods) { mesh = mf.sharedMesh, mats = mats, lods = lods, capa = r.gameObject.layer });
            return lotes.Count - 1;
        }

        static bool Sirve(MeshFilter mf, Renderer r)
        {
            if (!mf || !mf.sharedMesh || !r) return false;
            foreach (var m in r.sharedMaterials) if (!m || !m.enableInstancing) return false;
            return true;
        }

        // Anota una planta de corral: su cuerpo pasa a dibujarse por tandas y también sus cogollos.
        // Hay que llamarlo antes de que el juego le cambie el material a ningún cogollo (dorado, moho).
        public void Registrar(Plant p)
        {
            if (p.gpu >= 0 || !p.root) return;
            var d = new Datos { cogollos = new Parte[p.buds.Length][] };
            var cuerpo = new List<Parte>();
            foreach (var r in p.root.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool deCogollo = false;
                foreach (var b in p.buds) if (b && r.transform.IsChildOf(b)) { deCogollo = true; break; }
                if (deCogollo) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (!Sirve(mf, r)) continue;
                cuerpo.Add(new Parte { t = r.transform, r = r, lote = LoteDe(mf, r) });
                r.enabled = false;
            }
            d.cuerpo = cuerpo.ToArray();
            for (int s = 0; s < p.buds.Length; s++)
            {
                var partes = new List<Parte>();
                if (p.buds[s])
                    foreach (var r in p.buds[s].GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var mf = r.GetComponent<MeshFilter>();
                        if (!Sirve(mf, r)) { partes.Clear(); break; }   // un cogollo que no se puede instanciar entero se queda con su MeshRenderer
                        partes.Add(new Parte { t = r.transform, r = r, lote = LoteDe(mf, r) });
                    }
                d.cogollos[s] = partes.ToArray();
                if (partes.Count == 0) d.propios |= 1 << s;
                foreach (var x in partes) x.r.enabled = false;
            }
            p.gpu = datos.Count; datos.Add(d);
        }

        // El cogollo s de la planta: con propio = true lo dibuja su MeshRenderer (para darle brillo o material aparte).
        public void Cogollo(Plant p, int s, bool propio)
        {
            if (p.gpu < 0) return;
            var d = datos[p.gpu];
            if (s >= d.cogollos.Length || d.cogollos[s].Length == 0) return;
            bool era = (d.propios & (1 << s)) != 0;
            if (era == propio) return;
            d.propios = propio ? d.propios | (1 << s) : d.propios & ~(1 << s);
            if (!apagado) foreach (var x in d.cogollos[s]) if (x.r) x.r.enabled = propio;
        }

        // ¿Lo dibuja su MeshRenderer? (los que no están anotados, siempre)
        public bool Propio(Plant p, int s) => p.gpu < 0 || s >= datos[p.gpu].cogollos.Length || (datos[p.gpu].propios & (1 << s)) != 0;

        void Prender(bool todos)
        {
            foreach (var d in datos)
            {
                foreach (var x in d.cuerpo) if (x.r) x.r.enabled = todos;
                for (int s = 0; s < d.cogollos.Length; s++)
                    foreach (var x in d.cogollos[s]) if (x.r) x.r.enabled = todos || (d.propios & (1 << s)) != 0;
            }
            apagado = todos;
        }

        // Una vez por cuadro, con el juego andando o en pausa: arma las tandas con lo que ve la cámara y las manda.
        public void Dibujar(List<Plant> plantas, Camera cam)
        {
            Llamadas = 0; Instancias = 0;
            if (Activo == apagado) Prender(!Activo);
            if (!Activo || !cam) return;
            Vector3 ojo = cam.transform.position;
            if (ojo.y < BajoTierra) return;
            foreach (var l in lotes) l.Vaciar();
            GeometryUtility.CalculateFrustumPlanes(cam, planos);
            Vector3 min = new Vector3(float.MaxValue, 0, float.MaxValue), max = new Vector3(float.MinValue, 0, float.MinValue);
            for (int i = 0; i < plantas.Count; i++)
            {
                var p = plantas[i];
                if (p.gpu < 0 || !p.root) continue;
                var d = datos[p.gpu];
                Vector3 c = p.root.position; c.y += 0.8f;
                float dist = Vector3.Distance(ojo, c);
                bool ve = Visible(planos, c, Radio), sombra = dist < SombraHasta;
                if (!ve && !sombra) continue;
                int nivel = Nivel(dist);
                min = Vector3.Min(min, c); max = Vector3.Max(max, c);
                for (int k = 0; k < d.cuerpo.Length; k++)
                {
                    var x = d.cuerpo[k]; var l = lotes[x.lote]; var m = x.t.localToWorldMatrix;
                    if (ve) l.vista[NivelDe(nivel, l.lods)].Sumar(m);
                    if (sombra) l.sombra[NivelDe(nivel + SombraBaja, l.lods)].Sumar(m);
                }
                if (!ve) continue;
                for (int s = 0; s < d.cogollos.Length; s++)
                {
                    if ((d.propios & (1 << s)) != 0) continue;
                    var b = p.buds[s];
                    if (!b || !b.gameObject.activeSelf) continue;
                    var partes = d.cogollos[s];
                    for (int k = 0; k < partes.Length; k++)
                    {
                        var l = lotes[partes[k].lote];
                        l.vista[NivelDe(nivel, l.lods)].Sumar(partes[k].t.localToWorldMatrix);
                    }
                }
            }
            if (min.x > max.x) return;
            var caja = new Bounds((min + max) * 0.5f + Vector3.up * 0.4f, (max - min) + new Vector3(2 * Radio + 2, 5, 2 * Radio + 2));
            foreach (var l in lotes)
                for (int nivel = 0; nivel < l.vista.Length; nivel++)
                {
                    Mandar(l, l.vista[nivel], nivel, ShadowCastingMode.Off, caja);
                    Mandar(l, l.sombra[nivel], nivel, ShadowCastingMode.ShadowsOnly, caja);
                }
        }

        void Mandar(Lote l, Tanda t, int nivel, ShadowCastingMode sombras, Bounds caja)
        {
            if (t.n == 0) return;
            for (int sub = 0; sub < l.mesh.subMeshCount && sub < l.mats.Length; sub++)
            {
                var rp = new RenderParams(l.mats[sub])
                {
                    layer = l.capa, shadowCastingMode = sombras, receiveShadows = true, worldBounds = caja,
                    lightProbeUsage = LightProbeUsage.Off, forceMeshLod = l.lods > 1 ? nivel : -1,
                };
                for (int desde = 0; desde < t.n; desde += PorLlamada)
                {
                    Graphics.RenderMeshInstanced(rp, l.mesh, sub, t.m, Mathf.Min(PorLlamada, t.n - desde), desde);
                    Llamadas++;
                }
            }
            Instancias += t.n;
        }
    }
}
