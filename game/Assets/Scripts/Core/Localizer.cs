using System;
using System.Collections.Generic;

namespace EchoesNorth.Core
{
    public readonly struct LocalizedText
    {
        public LocalizedText(string text, string language, bool isFallback) { Text = text; Language = language; IsFallback = isFallback; }
        public string Text { get; }
        public string Language { get; }
        /// <summary>True when the requested language has no text yet. The interface must show this.</summary>
        public bool IsFallback { get; }
    }

    public sealed class Localizer
    {
        public const string SourceLanguage = "en";
        private readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> _tables;
        private string _language = SourceLanguage;

        public Localizer(IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> tables)
        {
            if (!tables.ContainsKey(SourceLanguage)) throw new ArgumentException("The English table is required.");
            _tables = tables;
        }

        public event Action? LanguageChanged;

        public string Language
        {
            get => _language;
            set
            {
                if (!_tables.ContainsKey(value)) throw new ArgumentException($"Unknown language '{value}'.");
                if (_language == value) return;
                _language = value;
                LanguageChanged?.Invoke();
            }
        }

        /// <summary>The English text, for small subtitles. Null when the text on the screen is English already.</summary>
        public string? Subtitle(string key) =>
            _language != SourceLanguage && !Get(key).IsFallback && _tables[SourceLanguage].TryGetValue(key, out var text) && text.Length > 0 ? text : null;

        public bool Has(string key) => _tables[SourceLanguage].ContainsKey(key);

        public LocalizedText Get(string key)
        {
            if (_tables[_language].TryGetValue(key, out var text) && text.Length > 0) return new LocalizedText(text, _language, false);
            if (_tables[SourceLanguage].TryGetValue(key, out text) && text.Length > 0) return new LocalizedText(text, SourceLanguage, true);
            return new LocalizedText($"[[{key}]]", SourceLanguage, true);
        }
    }
}
