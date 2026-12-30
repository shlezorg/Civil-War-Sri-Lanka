using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using EchoesNorth.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EchoesNorth.Content
{
    public sealed class PlayableMission
    {
        [JsonRequired] public MissionDefinition Mission { get; set; } = new MissionDefinition();
        [JsonRequired] public List<DialogueDefinition> Dialogues { get; set; } = new List<DialogueDefinition>();
        /// <summary>The character the player leads.</summary>
        public string Hero { get; set; } = "nimal";
        [JsonRequired] public string ResultsTitleKey { get; set; } = "";
        /// <summary>What is known about the real events, shown after the mission.</summary>
        public List<string> HistoryKeys { get; set; } = new List<string>();
    }

    /// <summary>Reads the files in content/.</summary>
    public static class JsonContent
    {
        public static PlayableMission LoadMission(string path) =>
            JsonConvert.DeserializeObject<PlayableMission>(File.ReadAllText(path, Encoding.UTF8))
            ?? throw new FormatException($"{path} is empty.");

        /// <summary>Damaged or missing settings are never worth stopping the game for, so it starts with the usual ones.</summary>
        public static GameSettings LoadSettings(string path)
        {
            try
            {
                var settings = (File.Exists(path) ? JsonConvert.DeserializeObject<GameSettings>(File.ReadAllText(path, Encoding.UTF8)) : null) ?? new GameSettings();
                settings.Volume = Math.Max(0, Math.Min(10, settings.Volume));
                if (!(settings.Language is "si" or "ta" or "en")) settings.Language = new GameSettings().Language;
                return settings;
            }
            catch (Exception e) when (e is JsonException || e is IOException || e is OverflowException)
            {
                return new GameSettings();
            }
        }

        public static void SaveSettings(string path, GameSettings settings)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonConvert.SerializeObject(settings, Formatting.Indented));
        }

        public static Localizer LoadLanguages(string folder)
        {
            var tables = new Dictionary<string, IReadOnlyDictionary<string, string>>();
            foreach (var path in Directory.GetFiles(folder, "*.json"))
            {
                var root = JObject.Parse(File.ReadAllText(path, Encoding.UTF8));
                tables[(string)root["language"]!] = ((JObject)root["entries"]!).Properties()
                    .ToDictionary(p => p.Name, p => (string?)p.Value["text"] ?? "");
            }
            return new Localizer(tables);
        }
    }

    public sealed class JsonSaveCodec : ISaveCodec
    {
        public string Write(SaveData data) => JsonConvert.SerializeObject(data, Formatting.Indented);

        public SaveData Read(string text)
        {
            try
            {
                var root = JObject.Parse(text);
                if (root["Version"]?.Type != JTokenType.Integer) throw new FormatException("The save has no version.");
                var data = root.ToObject<SaveData>()!;
                if (data.CompletedObjectives == null || data.CompletedMissions == null || data.RememberedChoices == null || data.SmallSteps == null)
                    throw new FormatException("The save has missing lists.");
                return data;
            }
            catch (Exception e) when (e is JsonException || e is OverflowException || e is ArgumentException)
            {
                throw new FormatException("The save cannot be read.", e);
            }
        }
    }
}
