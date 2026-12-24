// El guante de jardín que se ve en la mano cuando lo comprás. Se arma en el juego a partir de la malla de la mano
// (ArmR/HandR): la misma piel inflada unos milímetros y cortada un poco arriba de la muñeca, con los mismos huesos,
// así se mueve con cada dedo y tapa las uñas. Dedos y palma en goma verde pistacho, dorso de tela y puño frambuesa.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public enum ZonaGuante { Dedo, Mano, Antebrazo }

    public static class GuanteMalla
    {
        public const float Grosor = 0.0028f;     // m sobre la piel (las uñas sobresalen ~1 mm)
        public const float Puño = 0.075f;        // m de antebrazo que cubre, desde la muñeca (caña larga, llega a la manga)
        public const float BandaDesde = 0.016f;  // el puño frambuesa arranca a esta distancia de la muñeca, hacia el codo
        public const float PuñoExtra = 0.0022f;  // el puño queda un poco más holgado

        public static readonly Color Goma = new Color32(0x9c, 0xc6, 0x5e, 0xff);     // pistacho
        public static readonly Color Tela = new Color32(0xd9, 0xc1, 0x8e, 0xff);     // lona cruda
        public static readonly Color Banda = new Color32(0xc4, 0x2e, 0x6a, 0xff);    // frambuesa

        // muñeca = distancia (m) desde la muñeca a lo largo del antebrazo: 0 en la muñeca, negativa hacia el codo.
        public static bool Cubre(ZonaGuante z, float muñeca) => z != ZonaGuante.Antebrazo || muñeca >= -Puño;

        public static float Inflado(ZonaGuante z, float muñeca)
        {
            if (z != ZonaGuante.Antebrazo) return Grosor;
            float k = Mathf.InverseLerp(-Puño * 0.3f, -Puño, muñeca);   // se abre hacia la boca del puño
            return Grosor + PuñoExtra * k;
        }

        // palmar = coseno entre la normal y la palma (1 = mira para la palma).
        public static Color ColorDe(ZonaGuante z, float muñeca, float palmar)
        {
            if (muñeca <= -BandaDesde) return Banda;   // corte parejo: un plano, no el borde de los pesos
            if (z == ZonaGuante.Dedo) return Goma;
            if (z == ZonaGuante.Mano && palmar > 0.15f) return Goma;
            return Tela;
        }

        // Arma la funda: vértices inflados, solo los triángulos con los tres vértices cubiertos, y el mapa
        // vértice viejo → nuevo (-1 si quedó afuera).
        public static int[] Armar(Vector3[] v, Vector3[] n, ZonaGuante[] zona, float[] muñeca, float[] palmar, int[] tris,
                                  List<Vector3> outV, List<Vector3> outN, List<Color> outC, List<int> outT)
        {
            var mapa = new int[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                if (!Cubre(zona[i], muñeca[i])) { mapa[i] = -1; continue; }
                mapa[i] = outV.Count;
                outV.Add(v[i] + n[i] * Inflado(zona[i], muñeca[i]));
                outN.Add(n[i]);
                outC.Add(ColorDe(zona[i], muñeca[i], palmar[i]));
            }
            for (int t = 0; t + 2 < tris.Length; t += 3)
            {
                int a = mapa[tris[t]], b = mapa[tris[t + 1]], c = mapa[tris[t + 2]];
                if (a < 0 || b < 0 || c < 0) continue;
                outT.Add(a); outT.Add(b); outT.Add(c);
            }
            return mapa;
        }

        public static ZonaGuante ZonaDeHueso(string hueso)
        {
            if (string.IsNullOrEmpty(hueso)) return ZonaGuante.Antebrazo;
            if (hueso.StartsWith("Thumb") || hueso.StartsWith("Index") || hueso.StartsWith("Middle") || hueso.StartsWith("Ring") || hueso.StartsWith("Pinky")) return ZonaGuante.Dedo;
            if (hueso == "Hand") return ZonaGuante.Mano;
            return ZonaGuante.Antebrazo;
        }
    }

    // Se cuelga del brazo en primera persona y prende o apaga el guante.
    public sealed class Guante : MonoBehaviour
    {
        SkinnedMeshRenderer funda;
        public bool Puesto => funda && funda.enabled;

        public static Guante Armar(Transform brazo, Shader shader)
        {
            var piel = BuscarPiel(brazo);
            if (!piel || !piel.sharedMesh) return null;
            var g = brazo.gameObject.AddComponent<Guante>();
            g.funda = Construir(piel, shader);
            if (g.funda) g.funda.enabled = false;
            return g;
        }

        public void Poner(bool si) { if (funda && funda.enabled != si) funda.enabled = si; }

        static SkinnedMeshRenderer BuscarPiel(Transform brazo)
        {
            foreach (var r in brazo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.name.StartsWith("Hand")) return r;
            return null;
        }

        static SkinnedMeshRenderer Construir(SkinnedMeshRenderer piel, Shader shader)
        {
            var m = piel.sharedMesh;
            if (!m.isReadable) { Debug.LogWarning("[Cosecha] La malla de la mano no es legible: no hay guante."); return null; }
            var bones = piel.bones; var bind = m.bindposes;
            int iMano = -1, iAnte = -1;
            for (int b = 0; b < bones.Length; b++) { if (!bones[b]) continue; if (bones[b].name == "Hand") iMano = b; else if (bones[b].name == "Forearm") iAnte = b; }
            if (iMano < 0 || iAnte < 0) return null;

            // espacio de la malla (pose de atadura): muñeca, eje del antebrazo y hacia dónde mira la palma
            var manoM = bind[iMano].inverse; var anteM = bind[iAnte].inverse;
            Vector3 muñecaP = manoM.GetColumn(3), codoP = anteM.GetColumn(3);
            Vector3 eje = (muñecaP - codoP).normalized;
            Vector3 palma = manoM.MultiplyVector(Vector3.forward).normalized;   // Z local de los huesos = lado palmar (manos.py)

            var v = m.vertices; var nrm = m.normals; var pesos = m.boneWeights;
            int nV = v.Length;
            var zona = new ZonaGuante[nV]; var muñeca = new float[nV]; var palmar = new float[nV];
            for (int i = 0; i < nV; i++)
            {
                int dueño = pesos[i].boneIndex0;
                zona[i] = GuanteMalla.ZonaDeHueso(dueño >= 0 && dueño < bones.Length && bones[dueño] ? bones[dueño].name : null);
                muñeca[i] = Vector3.Dot(v[i] - muñecaP, eje);
                if (zona[i] == ZonaGuante.Antebrazo && muñeca[i] > 0) zona[i] = ZonaGuante.Mano;   // piel de la muñeca pesada al antebrazo
                palmar[i] = Vector3.Dot(nrm[i], palma);
            }
            // solo la piel (submalla 0); las uñas quedan tapadas
            var tris = m.GetTriangles(0);
            var oV = new List<Vector3>(); var oN = new List<Vector3>(); var oC = new List<Color>(); var oT = new List<int>();
            var mapa = GuanteMalla.Armar(v, nrm, zona, muñeca, palmar, tris, oV, oN, oC, oT);
            var oW = new BoneWeight[oV.Count];
            for (int i = 0; i < nV; i++) if (mapa[i] >= 0) oW[mapa[i]] = pesos[i];

            var malla = new Mesh { name = "Guante" };
            malla.SetVertices(oV); malla.SetNormals(oN); malla.SetColors(oC); malla.SetTriangles(oT, 0);
            malla.boneWeights = oW; malla.bindposes = bind;
            malla.RecalculateBounds();

            var go = new GameObject("Guante"); go.layer = piel.gameObject.layer;
            go.transform.SetParent(piel.transform.parent, false);
            go.transform.localPosition = piel.transform.localPosition; go.transform.localRotation = piel.transform.localRotation; go.transform.localScale = piel.transform.localScale;
            var r = go.AddComponent<SkinnedMeshRenderer>();
            r.bones = bones; r.rootBone = piel.rootBone; r.sharedMesh = malla;
            r.localBounds = piel.localBounds; r.updateWhenOffscreen = true;
            r.shadowCastingMode = piel.shadowCastingMode; r.receiveShadows = piel.receiveShadows; r.lightProbeUsage = piel.lightProbeUsage;
            var mat = new Material(shader ? shader : piel.sharedMaterial.shader) { name = "M_Guante" };
            if (piel.sharedMaterial) mat.CopyPropertiesFromMaterial(piel.sharedMaterial);
            mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_VertexColorStrength")) mat.SetFloat("_VertexColorStrength", 1f);
            if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", 0.2f);
            r.sharedMaterial = mat;
            return r;
        }
    }
}
