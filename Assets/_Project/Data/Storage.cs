using System;
using System.IO;
using Ceniza.Domain;
using UnityEngine;

namespace Ceniza.Data
{
    [Serializable] public sealed class SavedGame
    {
        public Record record = new();
        public Journey journey;
        public int version = 1;
    }

    public static class Storage
    {
        public static Catalog ReadCatalog()
        {
            var asset = Resources.Load<TextAsset>("Content/catalogo");
            if (asset == null) throw new InvalidOperationException("Falta el catálogo offline.");
            return JsonUtility.FromJson<Catalog>(asset.text);
        }

        public static SavedGame Load(string directory = null)
        {
            var file = Path.Combine(directory ?? Application.persistentDataPath, "ceniza.json");
            foreach (var candidate in new[] { file, file + ".bak" })
            {
                if (!File.Exists(candidate)) continue;
                try
                {
                    var save = JsonUtility.FromJson<SavedGame>(File.ReadAllText(candidate));
                    if (save?.record == null || save.version != 1) continue;
                    if (save.journey?.random == null || string.IsNullOrEmpty(save.journey.ruler)) save.journey = null;
                    return save;
                }
                catch (Exception error) when (error is IOException || error is ArgumentException)
                {
                    Debug.LogWarning("No se pudo leer el guardado. Se probará la copia anterior.");
                }
            }
            return new SavedGame();
        }

        public static void Save(Expedition game, string directory = null)
        {
            directory ??= Application.persistentDataPath;
            Directory.CreateDirectory(directory);
            var file = Path.Combine(directory, "ceniza.json");
            var temporary = file + ".tmp";
            var backup = file + ".bak";
            File.WriteAllText(temporary, JsonUtility.ToJson(new SavedGame { record = game.Record, journey = game.Run }));
            if (File.Exists(file)) File.Replace(temporary, file, backup);
            else File.Move(temporary, file);
        }
    }
}
