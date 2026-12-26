// Cosecha · lo que suma la línea «chacra» al juego (25/12/26): cosechar de a muchas.
using System.Collections.Generic;
using UnityEngine;

namespace Cosecha
{
    public sealed partial class Game
    {
        int corteN = 1;          // de cuántas plantas es el corte que se está haciendo (para Barrido.Bultos)
        float ultimoTrago;

        // El sonido de un cogollo entrando al tanque: con decenas por corte, como mucho uno cada Barrido.EntreTragos.
        void Trago()
        {
            if (Time.unscaledTime - ultimoTrago < Barrido.EntreTragos) return;
            ultimoTrago = Time.unscaledTime;
            sfx?.Gulp((float)S.bag / Economy.Capacity(S));
        }

        // Un corte de varias plantas: el «+N» de lo que cayó, flotando sobre la primera.
        void AvisoBarrido(int plantas, int cogollos, Vector3 donde)
        {
            if (!Barrido.Avisa(plantas) || cogollos <= 0) return;
            hud?.FloatText(donde + Vector3.up * 0.45f, "+" + Economy.Num(cogollos, 0), new Color(1f, 0.965f, 0.886f));
        }

        // ---------- corral barrido (Barrido.cs): dejar un corral entero sin una planta madura ----------
        readonly int[] rachaCorral = new int[Razas.Count], cortadasCorral = new int[Razas.Count];
        readonly float[] rachaDesde = new float[Razas.Count];
        public int Barridos { get; private set; }   // corrales barridos desde que arrancó el juego (lo mira AutoShot)

        // Después de cada corte tuyo: suma a la racha de cada corral lo que cortaste ahí y mira si quedó limpio.
        void RachaCorral(List<Plant> cortadas)
        {
            if (field == null) return;
            System.Array.Clear(cortadasCorral, 0, cortadasCorral.Length);
            foreach (var p in cortadas) if (p.maceta < 0 && p.raza >= 0 && p.raza < cortadasCorral.Length) cortadasCorral[p.raza]++;
            for (int c = 0; c < cortadasCorral.Length; c++)
            {
                if (cortadasCorral[c] == 0) continue;
                if (rachaCorral[c] == 0 || !Barrido.SigueRacha(Time.time - rachaDesde[c], Economy.Rebrote(S, c))) { rachaCorral[c] = 0; rachaDesde[c] = Time.time; }
                rachaCorral[c] += cortadasCorral[c];
                int maduras = 0;
                foreach (var p in field.plants) if (p.raza == c && p.maceta < 0 && p.g >= 1) maduras++;
                if (!Barrido.Limpio(rachaCorral[c], S.Plantas(c), maduras)) continue;
                rachaCorral[c] = 0; Barridos++;
                PremioBarrido(c);
            }
        }

        // El premio: plantas al azar del corral que salen doradas cuando rebroten, y el aviso.
        void PremioBarrido(int c)
        {
            int n = Barrido.Doradas(S.Plantas(c));
            var delCorral = field.plants.FindAll(p => p.raza == c && p.maceta < 0 && !p.premio);
            for (int i = 0; i < n && delCorral.Count > 0; i++)
            {
                int k = Random.Range(0, delCorral.Count);
                delCorral[k].premio = true; delCorral.RemoveAt(k);
            }
            var r = Corrales.Valla(c);
            var centro = new Vector3(r.center.x, GroundShape.Height(r.center.x, r.center.y) + 1.2f, r.center.y);
            fx?.Burst(centro, 18, Fx.GoldColors, 3);
            sfx?.Campanita();
            var ojo = player.cam.transform;
            hud?.FloatText(ojo.position + ojo.forward * 3f + Vector3.up * 0.4f, "Corral barrido", new Color(1f, 0.8f, 0.24f));
            if (n > 0) hud?.Toast(n == 1 ? "Corral barrido: una planta sale dorada cuando rebrote." : $"Corral barrido: {n} plantas salen doradas cuando rebroten.", 4);
        }
    }
}
