// Mezcla clips por código: cada cuadro se dice cuánto pesa cada uno y en qué segundo está, y Evaluar mueve los huesos en ese
// momento (así lo que va arriba, manos al manubrio o la mirada, se aplica después en el mismo LateUpdate). Lo usa CuerpoVista.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Cosecha
{
    public sealed class Animador
    {
        PlayableGraph grafo; AnimationMixerPlayable mezcla;
        readonly Dictionary<string, int> cual = new Dictionary<string, int>();
        readonly AnimationClipPlayable[] clips; readonly float[] pesos, largos;

        public Animador(Animator quien, AnimationClip[] que)
        {
            quien.runtimeAnimatorController = null; quien.applyRootMotion = false; quien.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            grafo = PlayableGraph.Create("Animador " + quien.name);
            grafo.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mezcla = AnimationMixerPlayable.Create(grafo, que.Length);
            clips = new AnimationClipPlayable[que.Length]; pesos = new float[que.Length]; largos = new float[que.Length];
            for (int i = 0; i < que.Length; i++)
            {
                clips[i] = AnimationClipPlayable.Create(grafo, que[i]);
                clips[i].SetApplyFootIK(false); clips[i].SetSpeed(0);
                grafo.Connect(clips[i], 0, mezcla, i);
                cual[que[i].name] = i; largos[i] = que[i].length;
            }
            AnimationPlayableOutput.Create(grafo, "cuerpo", quien).SetSourcePlayable(mezcla);
            grafo.Play();
        }

        public bool Tiene(string clip) => cual.ContainsKey(clip);
        public float Largo(string clip) => cual.TryGetValue(clip, out int i) ? largos[i] : 0;

        public void Limpiar() { for (int i = 0; i < pesos.Length; i++) pesos[i] = 0; }

        // t en segundos; vueltas = el clip sigue desde el principio al terminar (si no, se queda en el último cuadro).
        public void Poner(string clip, float peso, float t, bool vueltas = true)
        {
            if (peso <= 0.0005f || !cual.TryGetValue(clip, out int i)) return;
            pesos[i] += peso;
            clips[i].SetTime(vueltas ? Mathf.Repeat(t, largos[i]) : Mathf.Clamp(t, 0, largos[i] - 0.001f));
        }

        public void Evaluar()
        {
            float suma = 0; foreach (var p in pesos) suma += p;
            if (suma <= 0 || !grafo.IsValid()) return;
            for (int i = 0; i < pesos.Length; i++) mezcla.SetInputWeight(i, pesos[i] / suma);
            grafo.Evaluate(0);
        }

        public void Soltar() { if (grafo.IsValid()) grafo.Destroy(); }
    }
}
