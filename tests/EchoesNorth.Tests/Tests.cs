using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using EchoesNorth.Content;
using EchoesNorth.Core;
using Xunit;

namespace EchoesNorth.Tests
{
    public static class Repo
    {
        public static string Content
        {
            get
            {
                var dir = new DirectoryInfo(AppContext.BaseDirectory);
                while (dir != null && !File.Exists(Path.Combine(dir.FullName, "content", "sources.json"))) dir = dir.Parent;
                return Path.Combine(dir!.FullName, "content");
            }
        }
        public static PlayableMission Prototype => JsonContent.LoadMission(Path.Combine(Content, "prototype", "checkpoint.json"));
        public static Localizer Languages => JsonContent.LoadLanguages(Path.Combine(Content, "localization"));
    }

    public class MissionTests
    {
        private static MissionAuthority New() => new MissionAuthority(Repo.Prototype.Mission);

        [Fact]
        public void Objectives_complete_once_and_in_order()
        {
            var m = New();
            var events = new List<MissionEvent>();
            m.Changed += events.Add;
            Assert.Equal(CommandResult.RequirementsMissing, m.CompleteObjective("barrier"));
            Assert.Equal(CommandResult.Accepted, m.CompleteObjective("talk"));
            Assert.Equal(CommandResult.AlreadyComplete, m.CompleteObjective("talk"));
            Assert.Equal(CommandResult.UnknownObjective, m.CompleteObjective("nothing"));
            m.CompleteObjective("patient");
            Assert.False(m.IsComplete);
            m.CompleteObjective("barrier");
            Assert.True(m.IsComplete);
            Assert.Equal(new[] { "talk", "patient", "barrier", "p01" }, events.Select(e => e.Id));
            Assert.Equal(MissionEventKind.MissionCompleted, events.Last().Kind);
        }

        [Fact]
        public void A_listener_can_send_the_next_command_and_the_mission_still_ends_once()
        {
            var m = New();
            var endings = 0;
            m.Changed += e =>
            {
                if (e.Id == "talk") m.CompleteObjective("patient");
                if (e.Id == "patient") m.CompleteObjective("barrier");
                if (e.Kind == MissionEventKind.MissionCompleted) endings++;
            };
            m.CompleteObjective("talk");
            Assert.Equal(1, endings);
        }

        [Fact]
        public void Circular_requirements_are_rejected()
        {
            var bad = new MissionDefinition { Id = "x", Objectives = {
                new ObjectiveDefinition { Id = "a", Requires = { "b" } }, new ObjectiveDefinition { Id = "b", Requires = { "a" } } } };
            Assert.Throws<ArgumentException>(() => new MissionAuthority(bad));
        }
    }

    public class DialogueTests
    {
        [Theory, InlineData(0, "p01.d03", "p01.listened"), InlineData(1, "p01.d04", "p01.followed_rules")]
        public void Each_answer_leads_to_its_own_reply_and_then_the_objective(int answer, string reply, string remembered)
        {
            var d = new DialogueRunner(Repo.Prototype.Dialogues.Single());
            string? objective = null, choice = null;
            d.ObjectiveReached += o => objective = o;
            d.ChoiceRemembered += c => choice = c;
            d.Advance();
            Assert.Throws<InvalidOperationException>(() => d.Advance());
            Assert.Throws<ArgumentOutOfRangeException>(() => d.Choose(2));
            d.Choose(answer);
            Assert.Equal(reply, d.Current!.Key);
            d.Advance();
            Assert.Null(objective);
            d.Advance();
            Assert.True(d.IsFinished);
            Assert.Equal("talk", objective);
            Assert.Equal(remembered, choice);
        }

        [Fact]
        public void A_link_to_a_missing_line_is_rejected()
        {
            var bad = new DialogueDefinition { Id = "x", Start = "a", Nodes = { new DialogueNode { Id = "a", Next = "gone" } } };
            Assert.Throws<ArgumentException>(() => new DialogueRunner(bad));
        }
    }

    public class LanguageTests
    {
        [Fact]
        public void Untranslated_text_falls_back_to_English_and_says_so()
        {
            var l = Repo.Languages;
            l.Language = "ta";
            Assert.False(l.Get("ui.menu.new_game").IsFallback);
            var line = l.Get("p01.d01");
            Assert.True(line.IsFallback);
            Assert.Equal("en", line.Language);
            Assert.Equal("[[no.such.key]]", l.Get("no.such.key").Text);
        }

        [Fact]
        public void Sinhala_comes_with_small_English_words_and_English_does_not()
        {
            var l = Repo.Languages;
            Assert.Null(l.Subtitle("p01.d01"));
            l.Language = "si";
            Assert.StartsWith("There is a sick man", l.Subtitle("p01.d01"));
            // Without a translation the line is English already.
            l.Language = "ta";
            Assert.Null(l.Subtitle("p01.d01"));
        }

        [Fact]
        public void Everything_on_the_screen_has_Sinhala_text()
        {
            var l = Repo.Languages;
            var keys = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo.Content, "localization", "en.json"))).RootElement.GetProperty("entries")
                .EnumerateObject().Select(e => e.Name).Where(k => k.StartsWith("m01.") || k.StartsWith("m02.") || k.StartsWith("m03.") || k.StartsWith("p01.") || k.StartsWith("ui."));
            l.Language = "si";
            Assert.All(keys, k => Assert.False(l.Get(k).IsFallback, k));
        }

        [Fact]
        public void Every_prototype_key_has_English_text()
        {
            var p = Repo.Prototype;
            var l = Repo.Languages;
            var nodes = p.Dialogues.SelectMany(d => d.Nodes).ToList();
            var keys = p.Mission.Objectives.Select(o => o.Key).Append(p.Mission.TitleKey)
                .Concat(nodes.Select(n => n.Key)).Concat(nodes.SelectMany(n => n.Choices).Select(c => c.Key));
            Assert.All(keys, k => Assert.DoesNotContain("[[", l.Get(k).Text));
            var objectives = p.Mission.Objectives.Select(o => o.Id).ToList();
            Assert.All(nodes.Where(n => n.CompletesObjective != null), n => Assert.Contains(n.CompletesObjective, objectives));
        }
    }

    public sealed class SaveTests : IDisposable
    {
        private readonly string _folder = Path.Combine(Path.GetTempPath(), "echoes-" + Guid.NewGuid());
        private SaveStore Store => new SaveStore(_folder, 1, new JsonSaveCodec());
        private string Main => Path.Combine(_folder, "slot1.json");
        private static SaveData With(string mission) => new SaveData { CurrentMission = mission, Language = "si" };
        public void Dispose() { if (Directory.Exists(_folder)) Directory.Delete(_folder, true); }

        [Fact]
        public void No_save_is_reported() => Assert.Equal(LoadStatus.NoSave, Store.Load().Status);

        [Fact]
        public void A_half_finished_mission_can_be_continued()
        {
            var before = new MissionAuthority(Repo.Prototype.Mission);
            before.CompleteObjective("talk");
            var data = With("p01");
            data.CompletedObjectives.AddRange(before.Completed);
            data.RememberedChoices.Add("p01.listened");
            Store.Save(data);

            var loaded = Store.Load();
            Assert.Equal(LoadStatus.Loaded, loaded.Status);
            Assert.Equal("si", loaded.Data!.Language);
            Assert.Equal(new[] { "p01.listened" }, loaded.Data.RememberedChoices);
            var after = new MissionAuthority(Repo.Prototype.Mission, loaded.Data.CompletedObjectives);
            Assert.Equal(CommandResult.AlreadyComplete, after.CompleteObjective("talk"));
            Assert.Equal(CommandResult.Accepted, after.CompleteObjective("patient"));
        }

        [Theory, InlineData(""), InlineData("{ \"Version\": 1, \"Compl"), InlineData("[]"), InlineData("null"), InlineData("{}"),
         InlineData("{\"Version\":1,\"CompletedObjectives\":null}"), InlineData("{\"Version\":99999999999999}")]
        public void A_damaged_save_uses_the_backup(string damage)
        {
            Store.Save(With("first"));
            Store.Save(With("second"));
            File.WriteAllText(Main, damage);
            var r = Store.Load();
            Assert.Equal(LoadStatus.LoadedFromBackup, r.Status);
            Assert.Equal("first", r.Data!.CurrentMission);
        }

        [Fact]
        public void Saving_over_damage_keeps_the_good_backup()
        {
            Store.Save(With("first"));
            Store.Save(With("second"));
            File.WriteAllText(Main, "broken");
            Store.Save(With("third"));
            Assert.Equal("third", Store.Load().Data!.CurrentMission);
            File.WriteAllText(Main, "broken again");
            Assert.Equal("first", Store.Load().Data!.CurrentMission);
        }

        [Fact]
        public void Damage_without_a_backup_is_reported()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(Main, "broken");
            Assert.Equal(LoadStatus.Damaged, Store.Load().Status);
        }

        [Fact]
        public void A_save_from_a_newer_game_is_not_opened()
        {
            Store.Save(new SaveData { Version = SaveData.CurrentVersion + 1 });
            Assert.Equal(LoadStatus.FromNewerGame, Store.Load().Status);
        }
    }

    /// <summary>
    /// Mission 1 follows the deaths of thirteen real soldiers. None of them may be named, and nobody else either,
    /// except the three invented characters. A new word with a capital letter fails until a person has looked at it.
    /// </summary>
    public class MissionTextTests
    {
        private const string Known = @"
            Nimal Asela Ruwan Lieutenant Sir July Jaffna Thirunelveli LTTE Tamil Palm One Two
            Across After An And Answer By Collect Come Find First Give Go He Headquarters Hold If It Keep
            Lamps Learn Letters Listening Many Men My Names Nineteen No Nobody Nor Not Only Open Outside Put
            Radio So Somebody Stand Take That The Their Then There These They Thirteen We What When Who Write
            Yes You Sri Lanka Thirty Sinhala Language Land Education Work Politics Behind But On This";

        private static string KnownIn(string mission) => mission == "m01" ? Known : Known + @"
            Arul Kamala Gunapala Selvam Amma Mister Black Wellawatte Colombo Borella Monday Muslim Mother Gunapala Anti August
            A Groups Some Others For Go Is It Nor Two The Then Three Slowly Stay Yesterday Today People Nobody That Tell
            Witnesses Nothing Morning Of Leave Reports How In At Hundreds Hey Which Please Everyone Good Is Mother Papers Add Reach Persuade
            Guide Record Whose Too Come Why By Sinhalese Reported I He
            All Because Everybody Half Help Her His Interpret Kaathirungal Let Mannik Mannikkavum Maps Nandri Neither Newspapers
            Northern November Now On Orders Pogalam Province Say Settle She Since Sinhala So Take Teach Thanneer There These
            They Twice Water We What Hindu October When Word You Your";

        [Theory, InlineData("m01"), InlineData("m02"), InlineData("m03")]
        public void Nobody_real_is_named(string mission)
        {
            var known = KnownIn(mission).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).ToHashSet();
            var file = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo.Content, "localization", "en.json")));
            var unknown = file.RootElement.GetProperty("entries").EnumerateObject()
                .Where(e => e.Name.StartsWith(mission + ".") || e.Name.StartsWith("ui.results." + mission))
                .SelectMany(e => Regex.Matches(e.Value.GetProperty("text").GetString()!, @"\b[A-Z][A-Za-z]+").Select(m => m.Value))
                .Where(w => !known.Contains(w));
            Assert.Empty(unknown);
        }

        [Theory, InlineData("mission-01.json"), InlineData("mission-02.json"), InlineData("mission-03.json")]
        public void Every_line_of_the_mission_has_a_text(string file)
        {
            var mission = JsonContent.LoadMission(Path.Combine(Repo.Content, "prototype", file));
            var keys = mission.Dialogues.SelectMany(d => d.Nodes).SelectMany(n => n.Choices.Select(c => c.Key).Append(n.Key))
                .Concat(mission.Mission.Objectives.Select(o => o.Key))
                .Concat(mission.Dialogues.SelectMany(d => d.Nodes).SelectMany(n => n.Choices).Where(c => c.Remember != null).Select(c => "ui.results." + c.Remember));
            var entries = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo.Content, "localization", "en.json"))).RootElement.GetProperty("entries");
            Assert.All(keys, k => Assert.True(entries.TryGetProperty(k, out _), k));
        }

        [Theory, InlineData("mission-02.json"), InlineData("mission-03.json")]
        public void A_line_that_is_spoken_in_Tamil_has_Tamil_words(string file)
        {
            var tamil = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo.Content, "localization", "ta.json"))).RootElement.GetProperty("entries");
            var mission = JsonContent.LoadMission(Path.Combine(Repo.Content, "prototype", file));
            Assert.Equal("arul", mission.Hero);
            var spoken = mission.Dialogues.SelectMany(d => d.Nodes)
                .SelectMany(n => n.Choices.Select(c => (c.Key, Spoken: c.Spoken ?? n.Spoken)).Append((n.Key, n.Spoken))).Where(l => l.Spoken == "ta").Select(l => l.Key).ToList();
            Assert.NotEmpty(spoken);
            Assert.All(spoken, k => Assert.Matches(@"[\u0B80-\u0BFF]", tamil.GetProperty(k).GetProperty("text").GetString()!));
        }
    }
}
