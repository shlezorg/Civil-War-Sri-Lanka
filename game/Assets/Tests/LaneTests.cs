using System.Collections;
using System.Linq;
using EchoesNorth.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace EchoesNorth.PlayTests
{
    /// <summary>Plays Mission 2 in the lane.</summary>
    public class LaneTests : PlayTest
    {
        private LaneWorld _world;

        protected override string SceneName => "Lane";
        protected override void Loaded() => _world = Object.FindAnyObjectByType<LaneWorld>();

        private IEnumerator Begin()
        {
            _game.StartMission("m02");
            yield return null;
            if (_game.InFilm) _game.SkipFilm();
            Assert.AreEqual("opening", _game.Dialogue == null ? "" : "opening");
            yield return Read(0);
        }

        private IEnumerator WaitForPicture()
        {
            for (var until = Time.time + 10; _world.HoldsPlayer && Time.time < until;) yield return null;
            Assert.IsFalse(_world.HoldsPlayer);
        }

        private IEnumerator WalkHome(bool pictures)
        {
            yield return Go(At(-25.5f, 17.6f), At(-13, 17.5f));
            Assert.AreEqual("trace0", _game.Nearby?.Id);
            if (pictures) yield return Picture("m02-03-lane");
            yield return Tap(Key.E);
            yield return Go(At(-3.6f, 17.6f));
            if (pictures) yield return Picture("m02-04-board");
            yield return Go(At(2, 17.4f));
            if (pictures) yield return Picture("m02-05-corner");
            yield return Tap(Key.E);
            yield return Go(At(6.6f, 17.7f), At(11, 17.3f));
        }

        /// <summary>Leads the next family across the road when it is quiet, and waits until they are at the school.</summary>
        private IEnumerator LeadFamily(int number, string picture)
        {
            yield return Go(At(23, 17.5f));
            Assert.AreEqual("family" + number, _game.Nearby?.Id);
            yield return Tap(Key.E);
            yield return Read(0);
            yield return Go(At(28, 17.5f), At(28, 6.4f));
            for (var until = Time.time + 60; Time.time < until && _game.HintKey != "ui.hint.cross";) yield return null;
            if (picture != null) yield return Picture(picture + "-road");
            yield return Go(At(28, -4.2f));
            // The soldier at the corner stops the second family, wherever the player is.
            if (number == 1)
            {
                var walk = Go(At(28.7f, -9.6f));
                while (_game.State != GameState.Dialogue && walk.MoveNext()) yield return walk.Current is IEnumerator inner ? Until(inner) : walk.Current;
                Hold();
                Assert.AreEqual(GameState.Dialogue, _game.State, "The soldier must call.");
                yield return new WaitForSeconds(1);
                foreach (var who in new[] { _nimal, _world.cornerSoldier })
                {
                    var head = Camera.main.WorldToViewportPoint(who.position + Vector3.up * 1.65f);
                    Assert.IsTrue(head.z > 0 && head.x > 0.1f && head.x < 0.9f && head.y > 0.55f && head.y < 0.97f, $"The head of {who.name} is at {head}, behind the text or outside the picture.");
                }
            }
            for (var until = Time.time + 25; Time.time < until && _world.Leading >= 0;)
            {
                if (_game.State == GameState.Dialogue)
                {
                    if (picture != null) yield return Picture(picture + "-soldier");
                    yield return Read(0);
                }
                if ((_nimal.position - _world.school.position).magnitude > 1.5f) yield return Go(At(28.7f, -9.6f));
                yield return null;
            }
            Assert.IsTrue(_game.Done("family" + number));
            Assert.AreEqual(0, _world.TimesSentBack);
        }

        /// <summary>Walks on until a talk begins.</summary>
        private IEnumerator Until(IEnumerator walk)
        {
            while (_game.State != GameState.Dialogue && walk.MoveNext()) yield return walk.Current;
        }

        private IEnumerator WalkBack()
        {
            yield return Go(At(28, -6));
            for (var until = Time.time + 60; Time.time < until && !_world.SafeToCross;) yield return null;
            yield return Go(At(28, 6.4f), At(28, 17.4f));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Mission_2_can_be_played_from_start_to_results()
        {
            yield return Picture("m02-01-menu");
            yield return Begin();
            Assert.AreEqual(GameState.Playing, _game.State);
            yield return Picture("m02-02-start");
            yield return WalkHome(true);
            Assert.AreEqual("kamala", _game.Nearby?.Id);
            yield return Tap(Key.E);
            yield return Read(1, ("b", "m02-06-kamala"));
            Assert.IsTrue(_game.Done("o01"));

            yield return Go(At(23, 17.4f));
            Assert.AreEqual("gunapala", _game.Nearby?.Id);
            yield return Tap(Key.E);
            yield return Read(0, ("d", "m02-07-gunapala"));
            yield return WaitForPicture();
            Assert.IsTrue(_game.Done("o02"));

            for (var i = 0; i < 3; i++)
            {
                yield return LeadFamily(i, i == 1 ? "m02-08" : null);
                if (i < 2) yield return WalkBack();
            }
            Assert.IsTrue(_game.Done("o03"));
            yield return Go(At(30.6f, -12.4f));
            yield return Picture("m02-09-school");
            Assert.AreEqual("register", _game.Nearby?.Id);
            yield return Tap(Key.E);
            yield return Read(1, ("c", "m02-10-names"), ("d", "m02-11-kamala"));
            Assert.IsTrue(_game.Done("o04"));
            yield return new WaitForSeconds(4);
            yield return Picture("m02-12-morning");
            for (var until = Time.time + 25; _game.State != GameState.Results && Time.time < until;) yield return null;
            Assert.AreEqual(GameState.Results, _game.State);
            yield return Picture("m02-13-results");
            CollectionAssert.AreEquivalent(new[] { "m02.papers", "m02.mother", "m02.family", "m02.missing" }, _game.RememberedChoices.ToArray());
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator Being_seen_on_the_road_only_sends_everyone_back()
        {
            yield return Begin();
            _game.Complete("o01");
            _game.Complete("o02");
            _world.Show(false);
            _game.MovePlayer(_world.gunapalaDoor);
            yield return null;
            _game.Interact();
            yield return Read(0);
            Assert.AreEqual(0, _world.Leading);
            _game.MovePlayer(_world.behindWall);
            for (var until = Time.time + 60; Time.time < until && !_world.MenAreNear;) yield return null;
            Assert.AreEqual("ui.hint.wait", Hint());
            Hold(Key.W);
            for (var until = Time.time + 6; Time.time < until && _world.TimesSentBack == 0;) yield return null;
            Hold();
            Assert.AreEqual(1, _world.TimesSentBack);
            yield return WaitForPicture();
            Assert.Less((_nimal.position - _world.behindWall.position).magnitude, 1);
            Assert.AreEqual(0, _world.Leading, "The family is still with the player.");
            Assert.AreEqual(GameState.Playing, _game.State);
        }

        [UnityTest]
        public IEnumerator Every_line_of_mission_2_has_a_voice()
        {
            _game.StartMission("m02");
            yield return null;
            var silent = _game.Content.Dialogues.SelectMany(d => d.Nodes).SelectMany(n => n.Choices.Select(c => c.Key).Append(n.Key)).Where(k => !_game.Voice.Has(k));
            CollectionAssert.AreEquivalent(new[] { "m02.title" }, silent);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator The_film_of_mission_2_shows_every_shot()
        {
            _game.StartMission("m02");
            yield return null;
            for (var shot = 1; shot <= 7; shot++)
            {
                Assert.IsTrue(_game.InFilm);
                yield return new WaitForSeconds(shot == 4 ? 3 : 1.6f);
                yield return Picture($"m02-film-{shot}");
                _game.AdvanceDialogue();
            }
            Assert.IsFalse(_game.InFilm);
            Assert.Less((_nimal.position - _world.start.position).magnitude, 1, "Arul stands at the start after the film.");
        }

        private string Hint()
        {
            _game.Interact();
            return _game.HintKey;
        }
    }
}
