using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace EchoesNorth.Core
{
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;
        public int Version { get; set; } = CurrentVersion;
        public DateTime SavedAtUtc { get; set; }
        public string Language { get; set; } = "en";
        public string? CurrentMission { get; set; }
        public List<string> CompletedObjectives { get; set; } = new List<string>();
        /// <summary>Small parts of the current mission, such as each box collected. Missing in older saves.</summary>
        public List<string> SmallSteps { get; set; } = new List<string>();
        public List<string> CompletedMissions { get; set; } = new List<string>();
        public List<string> RememberedChoices { get; set; } = new List<string>();
    }

    /// <summary>Turns a save into text and back. Read must throw FormatException if the text is not a valid save.</summary>
    public interface ISaveCodec
    {
        string Write(SaveData data);
        SaveData Read(string text);
    }

    public enum LoadStatus { Loaded, LoadedFromBackup, NoSave, Damaged, FromNewerGame }

    public readonly struct LoadResult
    {
        public LoadResult(LoadStatus status, SaveData? data) { Status = status; Data = data; }
        public LoadStatus Status { get; }
        public SaveData? Data { get; }
    }

    /// <summary>One save slot: a main file, a backup of the previous save and a short-lived temporary file.</summary>
    public sealed class SaveStore
    {
        private readonly ISaveCodec _codec;
        private readonly string _main, _backup, _temp;

        public SaveStore(string folder, int slot, ISaveCodec codec)
        {
            _codec = codec;
            _main = Path.Combine(folder, $"slot{slot}.json");
            _backup = _main + ".bak";
            _temp = _main + ".tmp";
        }

        public void Save(SaveData data)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_main)!);
            var bytes = new UTF8Encoding(false).GetBytes(_codec.Write(data));
            using (var file = new FileStream(_temp, FileMode.Create, FileAccess.Write))
            {
                file.Write(bytes, 0, bytes.Length);
                file.Flush(true);
            }
            // Only a readable main file may become the backup, so damage never replaces a good backup.
            if (File.Exists(_main) && TryRead(_main).Status != LoadStatus.Damaged) File.Replace(_temp, _main, _backup);
            else
            {
                File.Delete(_main);
                File.Move(_temp, _main);
            }
        }

        public LoadResult Load()
        {
            var main = TryRead(_main);
            if (main.Status == LoadStatus.Loaded || main.Status == LoadStatus.FromNewerGame) return main;
            var backup = TryRead(_backup);
            if (backup.Status == LoadStatus.Loaded) return new LoadResult(LoadStatus.LoadedFromBackup, backup.Data);
            if (backup.Status == LoadStatus.FromNewerGame) return backup;
            return main.Status == LoadStatus.Damaged ? main : backup;
        }

        private LoadResult TryRead(string path)
        {
            if (!File.Exists(path)) return new LoadResult(LoadStatus.NoSave, null);
            try
            {
                var data = _codec.Read(File.ReadAllText(path, Encoding.UTF8));
                if (data.Version > SaveData.CurrentVersion) return new LoadResult(LoadStatus.FromNewerGame, null);
                return new LoadResult(data.Version < 1 ? LoadStatus.Damaged : LoadStatus.Loaded, data.Version < 1 ? null : data);
            }
            catch (FormatException)
            {
                return new LoadResult(LoadStatus.Damaged, null);
            }
        }
    }
}
