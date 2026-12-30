using System.Collections;
using System.Linq;
using EchoesNorth.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace EchoesNorth.PlayTests
{
    /// <summary>Plays Mission 3 at the checkpoint on the causeway.</summary>
    public class CausewayTests : PlayTest
    {
        private CausewayWorld _world;

        protected override string SceneName => "Causeway";
        protected override void Loaded() => _world = Object.FindAnyObjectByType<CausewayWorld>();

        private IEnumerator Begin()
        {
            _game.StartMission("m03");
            yield return null;
            if (_game.InFilm) _game.SkipFilm();
            yield return Read(0);
        }

        private IEnumerator Talk(string id, int choice, params (string, string)[] pictures)
        {
            Assert.AreEqual(id, _game.Nearby?.Id);
            yield return Tap(Key.E);
            Assert.AreEqual(GameState.Dialogue, _game.State);
            yield return Read(choice, pictures);
        }

        /// <summary>Fails when the head of somebody in a talk is behind the text or outside the picture.</summary>
        private static void SeesFaces(params Transform[] people)
        {
            foreach (var who in people)
            {
                var head = Camera.main.WorldToViewportPoint(who.position + Vector3.up * 1.6f);
                Assert.IsTrue(head.z > 0 && head.x > 0.08f && head.x < 0.92f && head.y > 0.5f && head.y < 0.97f, $"The head of {who.name} is at {head}.");
            }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Mission_3_can_be_played_from_start_to_results()
        {
            yield return Picture("m03-01-menu");
            _game.StartMission("m03");
            yield return null;
            _game.SkipFilm();
            yield return new WaitForSeconds(1.5f);
            SeesFaces(_nimal, _world.nimal);
            yield return Picture("m03-02-opening");
            yield return Read(0);
            Assert.AreEqual(GameState.Playing, _game.State);

            // Two careless translations, which are both put right.
            yield return Go(At(5.2f, 3.4f), At(4.1f, 2.6f));
            yield return Picture("m03-03-queue");
            yield return Tap(Key.E);
            yield return new WaitForSeconds(1.5f);
            SeesFaces(_nimal, _world.nimal, _world.travellers[0]);
            yield return Read(1, ("b", "m03-04-fish"));
            yield return Go(At(4.2f, 0.9f));
            yield return Talk("bride", 1, ("b", "m03-05-bride"));
            Assert.IsFalse(_game.Done("o01"));
            yield return Go(At(4.0f, -1.0f));
            yield return Talk("wife", 0, ("b", "m03-06-wife"));
            Assert.IsTrue(_game.Done("o01"));

            Assert.AreEqual("patient", _game.Nearby?.Id);
            yield return Tap(Key.E);
            Assert.IsTrue(_world.PatientFollowing);
            yield return Go(At(3.8f, 2.6f), At(1.2f, 3.6f), At(-3.6f, 3.0f));
            yield return Picture("m03-07-patient");
            yield return Go(At(-5.6f, -1.0f));
            for (var until = Time.time + 20; !_game.Done("o02") && Time.time < until;) yield return null;
            Assert.IsTrue(_game.Done("o02"), $"Arul is at {_nimal.position}, the sick man at {_world.patient.position}, following: {_world.PatientFollowing}, and his wife at {_world.travellers[2].position}.");
            yield return new WaitForSeconds(1.5f);
            yield return Picture("m03-08-shade");

            yield return Go(At(-3.6f, 3.0f), At(1.2f, 3.6f), At(3.9f, 2.4f), At(4.0f, -0.4f));
            yield return Go(At(5.4f, -0.9f));
            yield return Tap(Key.E);
            yield return new WaitForSeconds(1.5f);
            SeesFaces(_nimal, _world.tableSoldier, _world.yogarani);
            yield return Read(0, ("b", "m03-09-books"));
            Assert.IsTrue(_game.Done("o03"));

            yield return Go(At(4.1f, -0.6f), At(4.6f, 1.6f));
            for (var until = Time.time + 12; _game.Nearby == null && Time.time < until;) yield return null;
            yield return Tap(Key.E);
            yield return new WaitForSeconds(1.5f);
            SeesFaces(_nimal, _world.nimal, _world.yogarani);
            // Both words are wrong, and the lesson goes on.
            yield return Read(1, ("b", "m03-10-lesson"));
            Assert.IsTrue(_game.Done("o04"));
            for (var until = Time.time + 12; !_world.BarrierOpen && Time.time < until;) yield return null;
            Assert.IsTrue(_world.BarrierOpen);
            yield return new WaitForSeconds(3.2f);
            yield return Picture("m03-11-bus");
            for (var until = Time.time + 25; _game.State != GameState.Results && Time.time < until;) yield return null;
            Assert.AreEqual(GameState.Results, _game.State);
            yield return Picture("m03-12-results");
            CollectionAssert.AreEquivalent(new[] { "m03.fish_short", "m03.bride_order", "m03.sick_all", "m03.book_world" }, _game.RememberedChoices.ToArray());
        }

        [UnityTest]
        public IEnumerator Every_line_of_mission_3_has_a_voice()
        {
            _game.StartMission("m03");
            yield return null;
            var silent = _game.Content.Dialogues.SelectMany(d => d.Nodes).SelectMany(n => n.Choices.Select(c => c.Key).Append(n.Key))
                .Concat(new[] { "m03.n02", "m03.n03" }).Where(k => !_game.Voice.Has(k));
            CollectionAssert.AreEquivalent(new[] { "m03.title" }, silent);
        }

        [UnityTest]
        public IEnumerator Mission_3_continues_after_two_conversations()
        {
            yield return Begin();
            _game.Step("talk0");
            _game.Step("talk1");
            _world.Show(false);
            yield return null;
            Assert.AreEqual((2, 3), _world.Progress);
            Assert.AreEqual(_world.travellers[2].position, _world.Targets.Single());
            _game.MovePlayer(_world.wordsArul);
            for (var until = Time.time + 6; (_world.nimal.position - _nimal.position).magnitude > 2 && Time.time < until;) yield return null;
            Assert.Less((_world.nimal.position - _nimal.position).magnitude, 2, "Nimal comes along.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator The_film_of_mission_3_shows_every_shot()
        {
            _game.StartMission("m03");
            yield return null;
            for (var shot = 1; shot <= 7; shot++)
            {
                Assert.IsTrue(_game.InFilm);
                yield return new WaitForSeconds(shot == 6 ? 3 : 1.8f);
                yield return Picture($"m03-film-{shot}");
                _game.AdvanceDialogue();
            }
            Assert.IsFalse(_game.InFilm);
            Assert.Less((_nimal.position - _world.start.position).magnitude, 1, "Arul stands at the start after the film.");
        }
    }
}
