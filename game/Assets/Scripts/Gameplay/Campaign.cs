using System;
using System.Linq;

namespace EchoesNorth.Gameplay
{
    /// <summary>The playable missions in story order, with the scene and the content file of each.</summary>
    public static class Campaign
    {
        public static readonly (string Id, string Scene, string File)[] Missions =
        {
            ("m01", "Camp", "mission-01.json"),
            ("m02", "Lane", "mission-02.json"),
            ("m03", "Causeway", "mission-03.json"),
            // A trial scene from the time of Mission 3. It is not one of the 30 missions.
            ("p01", "Checkpoint", "checkpoint.json")
        };

        public static string First => Missions[0].Id;
        public static bool Has(string? id) => Missions.Any(m => m.Id == id);
        public static (string Id, string Scene, string File) Find(string id) => Missions.Single(m => m.Id == id);

        public static string? After(string id)
        {
            var next = Array.FindIndex(Missions, m => m.Id == id) + 1;
            return next < Missions.Length ? Missions[next].Id : null;
        }
    }
}
