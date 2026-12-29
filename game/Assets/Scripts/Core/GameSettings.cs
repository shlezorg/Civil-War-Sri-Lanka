namespace EchoesNorth.Core
{
    /// <summary>Choices about the game itself. They are kept apart from the save, so a new game does not reset them.</summary>
    public sealed class GameSettings
    {
        /// <summary>From 0 (silent) to 10.</summary>
        public int Volume { get; set; } = 8;
        /// <summary>The language of the text on the screen. The voices are always Sinhala.</summary>
        public string Language { get; set; } = "si";
    }
}
