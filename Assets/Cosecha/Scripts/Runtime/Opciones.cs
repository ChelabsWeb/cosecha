// Opciones del jugador, en la pausa: apagar el porro y la timba (para quien no quiera esa parte, o para una demo).
// Se guardan en un archivo aparte de la partida, así «Empezar de cero» no las borra.
// Fumar.cs y Timba.cs leen Opciones.Actual; Game.AplicarOpciones corta lo que esté pasando y guarda.
using System;
using System.IO;
using UnityEngine;

namespace Cosecha
{
    [Serializable]
    public sealed class Opciones
    {
        public bool fumar = true;
        public bool timba = true;
        public bool tercera;          // línea movil: la vista en tercera persona (Tercera.cs). Arranca apagada; con V se cambia

        public static Opciones Actual = new Opciones();

        const string File_ = "cosecha-opciones.json";
        static string PathOf => Path.Combine(Application.persistentDataPath, File_);

        public string ToJson() => JsonUtility.ToJson(this);

        // Lo que falta o no se puede leer queda prendido.
        public static Opciones FromJson(string json)
        {
            var o = new Opciones();
            if (string.IsNullOrEmpty(json)) return o;
            try { JsonUtility.FromJsonOverwrite(json, o); } catch (Exception) { o = new Opciones(); }
            return o;
        }

        public static Opciones Load()
        {
            if (GameState.NoSave) return new Opciones();
            try { if (File.Exists(PathOf)) return FromJson(File.ReadAllText(PathOf)); }
            catch (Exception e) { Debug.LogWarning("No se pudieron leer las opciones: " + e.Message); }
            return new Opciones();
        }

        public void Save()
        {
            if (GameState.NoSave) return;
            try { File.WriteAllText(PathOf, ToJson()); } catch (Exception e) { Debug.LogWarning("No se pudieron guardar las opciones: " + e.Message); }
        }
    }
}
