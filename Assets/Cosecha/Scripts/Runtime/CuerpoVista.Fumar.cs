// El cuerpo fumando (tercera persona), con las mismas curvas que la mano de primera persona (Fumar.cs): las dos manos lo arman
// contra la panza, la derecha lo lleva a la boca, la izquierda acerca el encendedor, y después cada pitada sube y baja. Larga
// el humo mirando para arriba, tose doblándose, y al final tira la colilla. Y la cara: párpados, boca y rastas.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class CuerpoVista
    {
        public const float MasGrande = 1.7f;    // el porro y el encendedor, más grandes que en la mano de primera persona: se ven de lejos
        public const float PinzaEn = 0.3f;      // dónde lo agarran los dedos: esta parte del largo, desde el filtro

        Porro pucho; Transform encendedor; Light luz;
        Transform indice, pulgar; Vector3 yemaIndice, yemaPulgar;       // la última falange de cada dedo de la pinza y dónde le queda la yema
        float fuma;             // la derecha tiene el porro, 0..1
        float suelta;           // largando el humo, 0..1

        // Para el humo (Game.FumarTick): la boca de la cara, hacia dónde mira, la brasa y la llama.
        public Vector3 BocaPos => bocaCara ? bocaCara.position : transform.position + Vector3.up * 1.6f;
        public Vector3 Cara => Mirada * Vector3.forward;
        public Vector3 PorroPuntaPos => pucho != null ? pucho.punta.position : BocaPos;
        public Vector3 LlamaPos => encendedor ? encendedor.position + encendedor.up * 0.012f * MasGrande : PorroPuntaPos;
        public void SoltarColilla(Vector3 vel, Vector3 giro, float queda, Fx fx, Collider ignorar) => pucho?.Largar(porro.position, vel, giro, queda, fx, ignorar);

        void ArmarPorro()
        {
            Transform Yema(string dedo, out Vector3 yema)
            {
                Transform a = PlantField.FindDeep(modelo, dedo + "1R"), b = PlantField.FindDeep(modelo, dedo + "2R");
                yema = b.InverseTransformPoint(b.position + (b.position - a.position) * 0.95f);
                return b;
            }
            indice = Yema("Indice", out yemaIndice); pulgar = Yema("Pulgar", out yemaPulgar);
            if (!porro) return;
            var br = PlantField.FindDeep(porro, "Porro_Brasa");
            porro.SetParent(transform, true); porro.localScale *= MasGrande;
            pucho = new Porro(porro, PlantField.FindDeep(porro, "Porro_Punta"), br ? br.GetComponent<Renderer>() : null);
            porro.gameObject.SetActive(false);
        }

        static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
        Vector3 EntreYemas => (indice.TransformPoint(yemaIndice) + pulgar.TransformPoint(yemaPulgar)) * 0.5f;

        void FumaTick(Fumada fu, float dt)
        {
            bool tiene = fu != null && !(fu.estado == Fumada.Estado.Tirando && fu.t > Fumada.Suelta + 0.12f);
            fuma = Mathf.MoveTowards(fuma, tiene ? 1 : 0, dt / 0.2f);
        }

        // Lo que hacen la cabeza y el torso: se agacha a la llama, sube la cara al largar el humo, se dobla al toser, y con el pegue
        // se hamaca. Devuelve los grados de la cabeza (positivo = abajo).
        static float Cabeceo(Fumada fu, float pegue, ref float lado, ref float adelante)
        {
            float t = Time.time, cabeza = Mathf.Sin(t * 1.9f) * 3.5f * pegue;
            lado += Mathf.Sin(t * 0.95f) * 4f * pegue;
            if (fu == null) return cabeza;
            if (fu.estado == Fumada.Estado.Armando)
            {
                float mira = S(fu.t / 0.25f) * (1 - S((fu.t - 1.6f) / 0.35f));        // mira lo que arma y después la llama
                cabeza += 20f * mira * (1 - S((fu.t - 0.5f) / 0.3f)) + 7f * mira;
            }
            else if (fu.estado == Fumada.Estado.Pitando)
            {
                adelante -= 5f * fu.Inhalando;                                      // infla el pecho
                float sale = S((fu.t - Fumada.Chupa) / 0.15f) * (1 - S((fu.t - 1.5f) / 0.33f));
                if (fu.t < Fumada.Chupa || !fu.Tose(fu.pitadas)) cabeza -= 17f * sale;
                else { float tos = Mathf.Abs(Mathf.Sin((fu.t - Fumada.Chupa) * 13f)) * sale; adelante += 13f * tos; cabeza += 16f * tos; }
            }
            return cabeza;
        }

        void Fumando(Fumada fu, Quaternion t, float r)
        {
            bool hay = fu != null && fu.ConPorro && pucho != null;
            if (porro && porro.gameObject.activeSelf != hay) porro.gameObject.SetActive(hay);
            float enc = fu?.Encendedor ?? 0;
            if (encendedor && encendedor.gameObject.activeSelf != enc > 0.01f) encendedor.gameObject.SetActive(enc > 0.01f);
            if (fuma <= 0) return;
            dedosD.Cerrar(Pinza, r);

            Quaternion h = Mirada;
            bool arma = fu != null && fu.estado == Fumada.Estado.Armando;
            float lia = arma ? S(fu.t / 0.22f) * (1 - S((fu.t - 0.5f) / 0.3f)) : 0;                     // las dos manos juntas
            float k = fu == null ? 0 : arma ? S((fu.t - 0.5f) / 0.32f) * (1 - S((fu.t - 1.58f) / 0.38f)) : fu.Boca;
            float tiro = fu?.Tiro ?? 0;
            Vector3 panza = pecho.position + t * new Vector3(0.02f, -0.15f, 0.35f);
            Vector3 frota = t * new Vector3(Mathf.Sin(Time.time * 17f) * 0.012f, Mathf.Cos(Time.time * 17f) * 0.008f, 0);
            float pinzaEn = (pucho != null ? pucho.Largo * porro.lossyScale.x : 0.15f) * PinzaEn;

            // el eje del porro (del filtro a la brasa), hacia dónde van los dedos y el punto donde lo pinza: en reposo y en la boca
            Vector3 eje0 = Vector3.Slerp(t * new Vector3(0.55f, 0.1f, 0.8f), t * new Vector3(0.95f, 0.05f, 0.3f), lia), eje1 = h * new Vector3(-0.42f, -0.16f, 1f).normalized;
            Vector3 dir0 = Vector3.Slerp(t * new Vector3(-0.72f, 0.3f, 0.6f), t * new Vector3(-0.35f, 0.25f, 0.9f), lia), dir1 = h * new Vector3(-0.66f, 0.72f, 0.1f);
            Vector3 p0 = Vector3.Lerp(brazoD.sup.position + t * new Vector3(-0.02f, -0.25f, 0.29f), panza + frota, lia) + t * new Vector3(0.22f, 0.12f, 0.16f) * tiro + t * new Vector3(-0.14f, 0.1f, 0.33f) * (fu?.Ofrece ?? 0);
            Vector3 p1 = BocaPos + eje1 * pinzaEn;
            Vector3 eje = Vector3.Slerp(eje0, eje1, k).normalized, dir = Quaternion.AngleAxis(tiro * 40f, t * Vector3.up) * Vector3.Slerp(dir0, dir1, k);
            dir = (dir - eje * Vector3.Dot(dir, eje)).normalized;
            Vector3 pinza = Vector3.Lerp(p0, p1, k) + t * new Vector3(0.05f, -0.03f, 0.05f) * Mathf.Sin(k * Mathf.PI);
            Quaternion q = brazoD.Punta(dir, Vector3.Cross(-eje, dir));       // la palma mira para el lado del filtro
            // los dedos ya están doblados: se mide dónde quedan las yemas respecto de la mano y se lleva ese punto a la pinza
            Vector3 corre = Quaternion.Inverse(brazoD.punta.rotation) * (EntreYemas - brazoD.punta.position);
            brazoD.Alcanzar(pinza - q * corre, t * new Vector3(0.75f, -1f, 0.05f), q, S(fuma), 0.6f);
            if (hay)
            {
                porro.rotation = Quaternion.FromToRotation(porro.TransformDirection(pucho.Eje), eje) * porro.rotation;
                porro.position = EntreYemas - eje * pinzaEn;
                pucho.Pintar(fu);
            }

            // la izquierda: arma junto a la otra y después trae el encendedor hasta la brasa
            if (lia > 0.01f)
            {
                Quaternion qi = brazoI.Punta(t * new Vector3(0.55f, 0.2f, 0.8f), t * new Vector3(-0.2f, 1f, 0));
                brazoI.Alcanzar(panza - frota + t * new Vector3(-0.07f, -0.02f, 0f) - qi * agarreI, t * new Vector3(-0.75f, -1f, 0.05f), qi, lia);
                dedosI.Cerrar(Pinza, 1);
            }
            if (enc <= 0.01f || !hay) return;
            if (!encendedor && Application.isPlaying && pucho.brasa)
            {
                encendedor = Porro.Encendedor(transform, pucho.brasa.sharedMaterial, gameObject.layer, out luz);
                encendedor.localScale = Vector3.one * MasGrande; luz.range = 1.1f;
            }
            Vector3 donde = pucho.punta.position - Vector3.up * (0.05f + 0.3f * (1 - enc));
            Quaternion qe = brazoI.Punta(t * new Vector3(0.8f, 0.3f, 0.35f), Vector3.up);
            brazoI.Alcanzar(donde - Vector3.up * 0.045f - qe * agarreI, t * new Vector3(-0.75f, -1f, 0.05f), qe, S(enc * 1.6f));
            dedosI.Cerrar(Puno * 0.8f, 1);
            if (!encendedor) return;
            encendedor.SetPositionAndRotation(manoI.position + Vector3.up * 0.045f, Quaternion.LookRotation(t * Vector3.forward, Vector3.up));
            luz.enabled = fu.Llama;
            if (fu.Llama) luz.intensity = 0.06f * (0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 18f, 0.7f));
        }

        // Los párpados (parpadeo, y a media asta con el pegue), la boca al chupar y al largar el humo, y las rastas.
        void CaraYPelo(Fumada fu, float pegue, float dt)
        {
            bool larga = fu != null && fu.estado == Fumada.Estado.Pitando && fu.t > Fumada.Chupa;
            suelta = Mathf.MoveTowards(suelta, larga ? 1 : 0, dt / 0.25f);
            float chupa = fu?.Inhalando ?? 0;
            float ojo = Mathf.Max(Mathf.Lerp(Paso.Abierto, Paso.Drogado, Mathf.Max(pegue, chupa * 0.8f, suelta * 0.7f)), Paso.Parpadeo(Time.time));
            Parpado(parpI, ojo); Parpado(parpD, ojo);
            // la sonrisa se achica mientras crece la boca redonda
            float o = S(Mathf.Max(suelta, chupa * 0.75f));
            if (labios) labios.localScale = Vector3.one * (1 - S(o * 2));
            if (soplo) soplo.localScale = Vector3.one * S(o * 2 - 0.6f) * Mathf.Lerp(0.7f, 1.15f, o);
            foreach (var r in rastas) r.Mover(dt);
        }

        void Parpado(Transform p, float alto) { if (p) p.localScale = Vector3.one + Eje(p, Vector3.up) * (alto - 1); }

        // El eje propio del hueso que mira hacia «dir» de la cara (los tres van alineados con ella, cada uno a su manera).
        Vector3 Eje(Transform t, Vector3 dir)
        {
            Vector3 l = t.InverseTransformDirection(Mirada * dir); l = new Vector3(Mathf.Abs(l.x), Mathf.Abs(l.y), Mathf.Abs(l.z));
            return l.x >= l.y && l.x >= l.z ? Vector3.right : l.y >= l.z ? Vector3.up : Vector3.forward;
        }
    }
}
