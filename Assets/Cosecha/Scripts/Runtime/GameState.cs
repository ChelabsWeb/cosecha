// Estado de la partida + guardado en JSON (persistentDataPath).
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Cosecha
{
    [Serializable]
    public sealed class GameState
    {
        public float money;
        public float time;
        public int bag, gold, cuts, sold, papel, smoked, jn;
        public int arco;                                                        // de los dorados del tanque, cuántos son multicolor (Economy.Brote)
        public float earned;
        public bool won;
        public long seen;
        public List<string> tools = new List<string>();
        public List<string> lvKeys = new List<string>();
        public List<int> lvVals = new List<int>();
        public int mayor;                                                       // escalón de venta por mayor
        public int timba;                                                       // tiradas de d20 en la timba
        public float timbaNeto;                                                 // lo ganado (o perdido) en la timba
        public int bj;                                                          // manos de blackjack con el Gordo
        public float bjNeto;                                                    // lo ganado (o perdido) en el blackjack
        public int brujo;                                                       // tiradas en la mesa del brujo (la casa)
        public float brujoNeto;                                                 // lo ganado (o perdido) en la mesa del brujo
        public int saltos;                                                      // vallas saltadas con las Zapatillas con resorte
        public int peon, triples;                                               // plantas que cosecharon los peones · tiros de Curri que entraron
        public int convidadas;                                                  // pitadas que les diste a los empleados (Convite.cs)
        public int catas;                                                       // razas fumadas alguna vez (un bit por raza)
        public int comidas, piedras, pedradas, espantadas, plumas;              // cotorras: plantas que se comieron · piedras tiradas · las que pegaron · bandadas espantadas · plumas levantadas
        // la deuda (Deuda.cs): cuotas pagadas y multas de encargos que se suman a la cuota en curso
        public int cuotas;
        public float multa;
        public float cuotaT;                                                    // segundos de juego que lleva la cuota en curso (Deuda.Plazo)
        public int recargos;                                                    // recargos que ya se le sumaron por vencida
        // encargos del Gordo (Encargos.cs): raza+1 del que corre (0 = ninguno) y la del anterior, cuánto pide y lleva,
        // segundos que le quedan, premio, espera hasta el próximo, cumplidos, vencidos y tu ritmo en cogollos por segundo
        public int encRaza, encUltima, encPide, encLleva, encHechos, encFallados;
        public float encResta, encPremio, encEspera, encRitmo;
        public int billetazos, zafadas;                                         // cuotas que le tiraste en la cara al Gordo · veces que no te agarró (Billetazo.cs)
        public int metas;                                                       // metas de cogollos cumplidas (Metas.cs)
        // el acoplado del cuatri (Acoplado.cs): cuántos lleva, lo que valen sin el premio, la mejor raza y cuáles juntaste vos
        public int acoN, acoRaza; public float acoValor;
        public int[] acoTuyos = new int[Acoplado.Lugares];
        public int canos, dronados;                                             // tiros que entraron por el caño · cogollos que juntó el dron
        // la cueva (Humedad.cs): el medidor de cada grupo de macetas y los cogollos con moho del tanque
        public float[] humedad = new float[Macetas.Grupos];
        public int moho;
        // el rancho de la cueva (Rancho.cs): el pedido del pizarrón (raza+1, 0 = ninguno, y la del anterior), cuánto pide
        // y lleva, noches que le quedan, premio, cumplidos y vencidos; y las noches dormidas en la cama
        public int ranRaza, ranUltima, ranPide, ranLleva, ranNoches, ranHechos, ranFallados, noches;
        public float ranPremio;
        public float sinSueno;   // línea cueva: segundos que faltan para poder dormir de nuevo (Rancho.Desvelo)
        // línea hongos (Hongos.cs): la canasta de la galería de hongos (cuántos de cada especie, lo que valen y cuántos
        // raros lleva) y las cuentas de siempre: juntados, vendidos, gigantes y dorados
        public int[] canasta = new int[Hongos.Especies];
        public float canastaValor;
        public int canastaRaros, hongos, hongosVendidos, hongosGig, hongosOro;
        // Línea cueva (enjambre, 25/12) · las geodas de la galería (Geodas.cs): huecos vacíos (un bit por hueco), el
        // reloj para que vuelva una y cuántas partiste
        public int geoRotas, geodas;
        public float geoT;
        // Línea cueva (vuelta 2) · lo que antes se perdía al cerrar: cuánto creció cada hongo (un byte, 255 = maduro;
        // las partidas de antes no lo traen y arrancan con todo maduro) y si salió raro, y la carga de la jaula
        public byte[] hongoG, hongoRaro;
        public int cargaN, cargaHongos;
        public float cargaValor;
        public bool llego;                                                      // ya llegó a la isla (Bote.cs): si no, la partida arranca en el mar
        public bool tutoFuera;                                                  // salteó los primeros pasos (Tutorial.cs)
        public int[] plantas = { Economy.PlantasInicio, 0, 0, 0, 0, 0 };   // plantas por corral (0 = cerrado)
        // --- línea chacra (25/12): corrales grandes ---
        public int corralV = Economy.CorralV;                                   // con qué tamaño de corral se guardó (las de antes no lo traen: FromJson las pasa)
        public int[] barridos = new int[6];                                     // vuelta 2: corrales barridos, por corral (tierra curtida, Barrido.cs)
        // --- fin línea chacra ---
        // Por empleado, en el orden del plantel (Peones.Plantel): nivel de ritmo, zona (un bit por corral marcado; 0 = libre)
        // y plata hecha. corralDe es de las partidas de antes del 23/12 (un solo corral, -1 = libre): se lee y pasa a zonaDe.
        public int[] ritmo = new int[CuadrillaMax];
        public int[] zonaDe = new int[CuadrillaMax];
        public int[] corralDe = { -1, -1, -1, -1, -1, -1, -1 };
        public float[] hecho = new float[CuadrillaMax];
        public const int CuadrillaMax = 7;

        public int Plantas(int corral) => plantas != null && corral >= 0 && corral < plantas.Length ? plantas[corral] : 0;

        public bool Has(string tool) => tools.Contains(tool);
        public void Give(string tool) { if (!tools.Contains(tool)) tools.Add(tool); }

        public int Lv(string k) { int i = lvKeys.IndexOf(k); return i < 0 ? 0 : lvVals[i]; }
        public void SetLv(string k, int v) { int i = lvKeys.IndexOf(k); if (i < 0) { lvKeys.Add(k); lvVals.Add(v); } else lvVals[i] = v; }

        const string File_ = "cosecha-v1.json";
        public static bool NoSave;   // las pruebas automáticas no tocan la partida del jugador
        static string PathOf => Path.Combine(Application.persistentDataPath, File_);

        public static GameState Load()
        {
            try { if (File.Exists(PathOf)) { var s = FromJson(File.ReadAllText(PathOf)); if (s != null) return s; } }
            catch (Exception e) { Debug.LogWarning("No se pudo leer la partida: " + e.Message); }
            return new GameState();
        }

        // Lee una partida y la pone al día (las de antes de los corrales no traen plantas).
        public static GameState FromJson(string json)
        {
            var s = JsonUtility.FromJson<GameState>(json);
            if (s == null) return null;
            if (s.humedad == null || s.humedad.Length != Macetas.Grupos) { var h = new float[Macetas.Grupos]; if (s.humedad != null) Array.Copy(s.humedad, h, Mathf.Min(h.Length, s.humedad.Length)); s.humedad = h; }
            Humedad.Acotar(s);
            if (s.plantas == null || s.plantas.Length != Razas.Count) { var p = new int[Razas.Count]; if (s.plantas != null) System.Array.Copy(s.plantas, p, Mathf.Min(p.Length, s.plantas.Length)); s.plantas = p; }
            // línea chacra: las partidas de antes del 25/12 (corrales de 16) no traen corralV: sus plantas pasan en proporción
            // (una todavía más vieja, sin corrales, tampoco trae "plantas": esa ya arranca con el corral 1 de ahora)
            // las del 25 y 26/12 (corrales de 64) traen corralV = 1: también en proporción
            int version = json.Contains("\"corralV\"") ? s.corralV : 0;
            if (json.Contains("\"plantas\"")) for (int c = 0; c < s.plantas.Length; c++) s.plantas[c] = Economy.MigrarPlantas(s.plantas[c], version);
            if (version == 0)
            {
                // la cuota en curso cambió de monto con la economía nueva (Deuda.Monto): su plazo arranca de cero, así una
                // partida vieja no carga con la cuota a punto de vencer y un recargo calculado sobre el monto nuevo
                s.cuotaT = 0; s.recargos = 0;
            }
            s.corralV = Economy.CorralV;
            if (!json.Contains("\"llego\"")) s.llego = true;   // las partidas de antes de la isla ya estaban en el club
            // línea chacra, vuelta 2: las partidas de antes no traen los barridos por corral (arrancan en cero)
            if (s.barridos == null || s.barridos.Length != Razas.Count) { var b = new int[Razas.Count]; if (s.barridos != null) Array.Copy(s.barridos, b, Mathf.Min(b.Length, s.barridos.Length)); s.barridos = b; }
            for (int c = 0; c < s.barridos.Length; c++) s.barridos[c] = Mathf.Clamp(s.barridos[c], 0, Barrido.BarridosTope);
            for (int c = 0; c < s.plantas.Length; c++) s.plantas[c] = Mathf.Clamp(s.plantas[c], 0, Economy.PlantasMax);
            if (s.plantas[0] < Economy.PlantasInicio) s.plantas[0] = Economy.PlantasInicio;
            s.mayor = Mathf.Clamp(s.mayor, 0, Economy.Mayor.Length - 1);
            // Hasta el 12/12 el Chef Churri se compraba aparte; ahora es el primero del plantel: suma un empleado.
            if (s.tools.Remove("curri")) s.SetLv("emp", Mathf.Min(s.Lv("emp") + 1, CuadrillaMax));
            // las partidas de antes no traen las metas: las que ya pasaron quedan cumplidas, sin cobrarlas todas juntas
            s.metas = json.Contains("\"metas\"") ? Metas.Cumplidas(s) : Metas.Pasadas(s.sold);
            Hongos.AlDia(s);   // línea hongos: las partidas de antes no traen canasta
            Acoplado.AlDia(s);
            s.ritmo = Medida(s.ritmo, 0);
            s.zonaDe = Medida(s.zonaDe, 0);
            s.corralDe = Medida(s.corralDe, -1);
            for (int i = 0; i < CuadrillaMax; i++)
            {
                if (s.corralDe[i] >= 0 && s.corralDe[i] < Razas.Count) s.zonaDe[i] |= 1 << s.corralDe[i];
                s.corralDe[i] = -1;
            }
            if (s.hecho == null || s.hecho.Length != CuadrillaMax) { var h = new float[CuadrillaMax]; if (s.hecho != null) Array.Copy(s.hecho, h, Mathf.Min(h.Length, s.hecho.Length)); s.hecho = h; }
            // Línea cueva (25/12): abajo ahora crecen las razas de cueva. Los grupos y el pedido del pizarrón que traían
            // una raza de la chacra pasan a la primera de cueva.
            Macetas.Migrar(s); Rancho.Migrar(s);
            return s;
        }

        static int[] Medida(int[] a, int relleno)
        {
            if (a != null && a.Length == CuadrillaMax) return a;
            var b = new int[CuadrillaMax];
            for (int i = 0; i < b.Length; i++) b[i] = a != null && i < a.Length ? a[i] : relleno;
            return b;
        }

        public void Save()
        {
            if (NoSave) return;
            seen = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            try { File.WriteAllText(PathOf, JsonUtility.ToJson(this)); } catch (Exception e) { Debug.LogWarning("No se pudo guardar: " + e.Message); }
        }

        public static void Wipe() { if (NoSave) return; try { if (File.Exists(PathOf)) File.Delete(PathOf); } catch { } }
    }
}
