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
        readonly Rachas rachas = new Rachas(Razas.Count);
        readonly int[] cortadasCorral = new int[Razas.Count];
        public int Barridos { get; private set; }   // corrales barridos desde que arrancó el juego (lo mira AutoShot)

        // Las plantas listas del corral y lo que dura su racha (Barrido.Ventana: mojadas y con aspersor rebrotan antes).
        (int maduras, float ventana) EstadoCorral(int c)
        {
            int maduras = 0; bool mojada = false;
            foreach (var p in field.plants)
            {
                if (p.raza != c || p.maceta >= 0) continue;
                if (p.g >= 1) maduras++;
                if (p.moja > 0) mojada = true;
            }
            return (maduras, Barrido.Ventana(Economy.Rebrote(S, c), Riego.Velocidad(mojada, Riego.ConAspersor(S, c))));
        }

        // Después de cada corte tuyo: suma a la racha de cada corral lo que cortaste ahí y mira si quedó limpio.
        void RachaCorral(List<Plant> cortadas)
        {
            if (field == null) return;
            System.Array.Clear(cortadasCorral, 0, cortadasCorral.Length);
            foreach (var p in cortadas) if (p.maceta < 0 && p.raza >= 0 && p.raza < cortadasCorral.Length) cortadasCorral[p.raza]++;
            for (int c = 0; c < cortadasCorral.Length; c++)
            {
                if (cortadasCorral[c] == 0) continue;
                var (maduras, ventana) = EstadoCorral(c);
                rachas.Corte(c, cortadasCorral[c], Time.time, ventana);
                CierraBarrido(c, maduras, ventana);
            }
        }

        // Después de que un empleado corta una planta del corral c: la última madura la puede sacar él, y el premio sale
        // igual si vos cortaste tu parte (antes solo se miraba después de un corte tuyo, y ese barrido se perdía).
        void BarridoTrasPeon(int c)
        {
            if (field == null || rachas.De(c) == 0) return;
            var (maduras, ventana) = EstadoCorral(c);
            CierraBarrido(c, maduras, ventana);
        }

        void CierraBarrido(int c, int maduras, float ventana)
        {
            if (!rachas.Cierra(c, S.Plantas(c), maduras, Time.time, ventana)) return;
            Barridos++;
            PremioBarrido(c);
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
