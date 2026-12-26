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
            bool subio = Barrido.SumarBarrido(S, c);
            PremioBarrido(c);
            if (subio) { hud?.Toast(Barrido.CurtidoAviso(c, Barrido.CurtidoNivel(S, c)), 6); S.Save(); }
        }

        // ---------- cuántas plantas listas tiene cada corral (dato para el contador de la línea hud) ----------
        readonly int[] madurasCorral = new int[Razas.Count], plantasCorral = new int[Razas.Count];
        float contadasT = -1f;
        void ContarCorrales()
        {
            if (Time.unscaledTime - contadasT < 0.25f && contadasT >= 0) return;
            contadasT = Time.unscaledTime;
            Barrido.Contar(field ? field.plants : null, madurasCorral, plantasCorral);
        }
        // Plantas listas para cosechar en el corral c, y cuántas tiene en total. Se recuentan como mucho 4 veces por segundo.
        public int MadurasEn(int c) { ContarCorrales(); return c >= 0 && c < madurasCorral.Length ? madurasCorral[c] : 0; }
        public int PlantasEn(int c) { ContarCorrales(); return c >= 0 && c < plantasCorral.Length ? plantasCorral[c] : 0; }

        // ---------- llamar a la cuadrilla (Llamado.cs) ----------
        int llamadoCorral = -1;
        float llamadoHasta = -1f, llamadoLibre = -1f;   // en Time.time: hasta cuándo se quedan y desde cuándo se los puede volver a llamar
        public float LlamadoQueda => llamadoCorral >= 0 ? Mathf.Max(0, llamadoHasta - Time.time) : 0;
        public float LlamadoEspera => Mathf.Max(0, llamadoLibre - Time.time);
        public int LlamadoCorral => LlamadoQueda > 0 ? llamadoCorral : -1;

        // La zona de un empleado: la suya, o el corral al que lo llamaste mientras dura el llamado (lo usa Cuadrilla.cs).
        public int ZonaPeon(int i)
        {
            if (llamadoCorral >= 0 && Time.time >= llamadoHasta)
            {
                llamadoCorral = -1;
                hud?.Toast(Llamado.Vuelven, 3);
            }
            return Llamado.Zona(Peones.Zona(S, i), llamadoCorral, LlamadoQueda);
        }

        // Con C: la cuadrilla viene al corral donde estás.
        public void LlamarCuadrilla()
        {
            if (S == null || player == null) return;
            var pos = player.transform.position;
            int corral = Llamado.CorralDe(new Vector2(pos.x, pos.z), S);
            var r = Llamado.Puede(cuadrilla ? cuadrilla.Contratados : 0, corral, LlamadoQueda, LlamadoEspera);
            hud?.Toast(Llamado.Texto(r, r == Llamado.Res.YaEstan ? llamadoCorral : corral, LlamadoQueda, LlamadoEspera), 4);
            if (r != Llamado.Res.Ok) return;
            llamadoCorral = corral; llamadoHasta = Time.time + Llamado.Dura; llamadoLibre = llamadoHasta + Llamado.Espera;
            sfx?.Pluma();   // un silbido corto: el sonido propio queda para después
        }

        // Panel de admin: los llama ya, sin esperar, al corral abierto más cercano.
        public void AdminLlamar()
        {
            if (S == null || player == null) return;
            var pos = player.transform.position; int mejor = -1; float cerca = float.MaxValue;
            for (int c = 0; c < Razas.Count; c++)
            {
                if (S.Plantas(c) <= 0) continue;
                float d = (Corrales.CentroDe(c) - new Vector2(pos.x, pos.z)).sqrMagnitude;
                if (d < cerca) { cerca = d; mejor = c; }
            }
            if (mejor < 0) return;
            llamadoCorral = mejor; llamadoHasta = Time.time + Llamado.Dura; llamadoLibre = llamadoHasta;
            hud?.Toast(Llamado.Texto(Llamado.Res.Ok, mejor, Llamado.Dura, 0), 4);
            hud?.RefreshAdmin();
        }

        // Panel de admin: la tierra de todos los corrales abiertos, un nivel más (o de vuelta a cero).
        public void AdminCurtir(bool subir)
        {
            for (int c = 0; c < Razas.Count; c++)
                if (S.Plantas(c) > 0) Barrido.CurtirA(S, c, subir ? Barrido.CurtidoNivel(S, c) + 1 : 0);
            S.Save(); hud?.RefreshShop(); hud?.RefreshAdmin();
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
