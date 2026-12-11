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
        public float earned;
        public bool won;
        public long seen;
        public List<string> tools = new List<string>();
        public List<string> lvKeys = new List<string>();
        public List<int> lvVals = new List<int>();
        public int mayor;                                                       // escalón de venta por mayor
        public int timba;                                                       // tiradas de d20 en la timba
        public float timbaNeto;                                                 // lo ganado (o perdido) en la timba
        public int catas;                                                       // razas fumadas alguna vez (un bit por raza)
        public int[] plantas = { Economy.PlantasInicio, 0, 0, 0, 0, 0 };   // plantas por corral (0 = cerrado)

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
            s.gold = Mathf.Min(s.gold, s.bag);
            if (s.plantas == null || s.plantas.Length != Razas.Count) { var p = new int[Razas.Count]; if (s.plantas != null) System.Array.Copy(s.plantas, p, Mathf.Min(p.Length, s.plantas.Length)); s.plantas = p; }
            if (s.plantas[0] < Economy.PlantasInicio) s.plantas[0] = Economy.PlantasInicio;
            s.mayor = Mathf.Clamp(s.mayor, 0, Economy.Mayor.Length - 1);
            return s;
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
