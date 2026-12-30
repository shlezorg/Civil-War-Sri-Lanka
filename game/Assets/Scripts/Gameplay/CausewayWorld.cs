using System.Collections.Generic;
using System.Linq;
using EchoesNorth.Core;
using UnityEngine;

namespace EchoesNorth.Gameplay
{
    /// <summary>
    /// Mission 3: Arul interprets between a queue that speaks Tamil and soldiers who speak Sinhala.
    /// The hero is Arul, and Nimal walks with him from one traveller to the next.
    /// </summary>
    public sealed class CausewayWorld : MissionWorld
    {
        [Header("People")]
        public Transform nimal = null!;
        public Transform tableSoldier = null!, yogarani = null!, kugan = null!, patient = null!;
        [Tooltip("Fish seller, bride and wife of the sick man, in the order in which they are heard.")]
        public Transform[] travellers = System.Array.Empty<Transform>();
        [Tooltip("Everybody else who takes the bus, and the things they carry.")]
        public GameObject[] queue = System.Array.Empty<GameObject>();
        [Header("Places")]
        public Transform post = null!;
        public Transform shade = null!, besideShade = null!, table = null!, tableSpot = null!, afterTable = null!, wordsArul = null!, wordsYogarani = null!, endSpot = null!, talkSpot = null!;
        [Header("Barrier and bus")]
        public Transform barrierArm = null!;
        public Transform bus = null!;
        public GameObject passengers = null!;
        public AudioSource barrierSound = null!, paper = null!;
        [Header("Cameras")]
        public GameObject menuView = null!;
        public GameObject talkView = null!, queueView = null!, tableView = null!, wordsView = null!, endView = null!;
        public OpeningFilm film = null!;
        public Transform filmWalk = null!;

        private static readonly string[] Talks = { "fish", "bride", "wife" };
        private const float BusSpeed = 6, BusWay = 60;
        // The arm points left from its post, so a negative turn lifts it.
        private static readonly Quaternion Raised = Quaternion.Euler(0, 0, -75f);

        private readonly Followers _followers = new Followers();
        private readonly ScreenFade _fade = new ScreenFade();
        private readonly Dictionary<Transform, (Vector3 At, Quaternion Turn)> _places = new Dictionary<Transform, (Vector3, Quaternion)>();
        private Vector3 _busStart;
        private string _talk = "";
        private float _ending = -1, _busPace;
        private bool _inMenu, _said, _sitsDown;

        public override string? Opening => "film";
        public override string? Film => "film";
        public override float EndingSeconds => 17;
        public override bool HoldsPlayer => _fade.Running || _ending >= 0;
        public override float Darkness => film.Running ? film.Darkness : _fade.Darkness;

        private static string Step(int talk) => "talk" + talk;
        private int Heard => Enumerable.Range(0, Talks.Length).Count(i => Game.Done(Step(i)));
        /// <summary>True while the sick man walks behind Arul.</summary>
        public bool PatientFollowing => _followers.People.Contains(patient);
        public bool BarrierOpen => Quaternion.Angle(barrierArm.localRotation, Raised) < 1;

        private void Awake()
        {
            _busStart = bus.position;
            foreach (var who in travellers.Append(patient).Append(yogarani).Append(kugan).Append(tableSoldier)) _places[who] = (who.position, who.rotation);
        }

        public override void Show(bool inMenu)
        {
            _inMenu = inMenu;
            _talk = "";
            _ending = -1;
            _busPace = 0;
            _said = _sitsDown = false;
            _followers.Stop();
            _fade.Stop();
            film.Stop();
            foreach (var (who, place) in _places) who.SetPositionAndRotation(place.At, place.Turn);
            nimal.SetPositionAndRotation(post.position, post.rotation);
            if (Game.Done("o02")) Settle();
            else patient.GetComponent<Person>().Seated = false;
            if (Game.Done("o03")) yogarani.SetPositionAndRotation(wordsYogarani.position, wordsYogarani.rotation);
            Board(Game.Done("o04"));
            bus.position = _busStart + (Game.Done("o04") ? Vector3.forward * BusWay : Vector3.zero);
            barrierArm.localRotation = Game.Done("o04") ? Raised : Quaternion.identity;
            // A game that is continued in the middle of the first objective has Nimal beside the player.
            if (!inMenu && !Game.Done("o01") && Heard > 0) _followers.Begin(new[] { nimal }, Game.PlayerPosition, 2.4f);
            Look();
        }

        /// <summary>The people of the queue stand on the road, or sit in the bus.</summary>
        private void Board(bool aboard)
        {
            foreach (var person in queue) person.SetActive(!aboard);
            foreach (var person in travellers.Append(patient).Append(kugan).Append(yogarani)) person.gameObject.SetActive(!aboard);
            passengers.SetActive(aboard);
            if (!aboard) return;
            foreach (var person in passengers.GetComponentsInChildren<Person>()) person.Seated = true;
        }

        private void Settle()
        {
            patient.SetPositionAndRotation(shade.position, shade.rotation);
            patient.GetComponent<Person>().Seated = true;
            travellers[2].SetPositionAndRotation(besideShade.position, besideShade.rotation);
        }

        public override Thing? Near(Transform player)
        {
            if (Game.Available("o01")) return InReach(player, travellers[Heard].position, 2.6f) ? new Thing(Talks[Heard], "ui.prompt.listen") : null;
            if (Game.Available("o02")) return !PatientFollowing && !_sitsDown && InReach(player, patient.position, 2.6f) ? new Thing("patient", "ui.prompt.help") : null;
            if (Game.Available("o03")) return InReach(player, table.position, 2.8f) ? new Thing("books", "ui.prompt.listen") : null;
            if (Game.Available("o04")) return InReach(player, nimal.position, 2.6f) ? new Thing("words", "ui.prompt.talk") : null;
            return null;
        }

        public override void Use(string thing, Transform player)
        {
            if (thing == "patient")
            {
                // They go round the front of the bus on the path that Arul takes. His wife stands ahead of him, so she goes first.
                _followers.Begin(new[] { travellers[2], patient }, player.position, 1.75f);
                return;
            }
            StartTalk(thing);
        }

        private void StartTalk(string dialogue)
        {
            _talk = dialogue;
            var talk = System.Array.IndexOf(Talks, dialogue);
            if (talk >= 0) StandTogether(travellers[talk].position);
            if (dialogue == "books")
            {
                Game.MovePlayer(tableSpot);
                paper.Play();
            }
            if (dialogue == "words")
            {
                _followers.Stop();
                Game.MovePlayer(wordsArul);
                nimal.SetPositionAndRotation(post.position, post.rotation);
                yogarani.SetPositionAndRotation(wordsYogarani.position, wordsYogarani.rotation);
            }
            if (dialogue == "opening") FrameTalk(talkView, start, nimal);
            Game.Talk(dialogue);
        }

        /// <summary>The traveller in the middle, with Arul on one side and Nimal on the other, so that all three faces are seen.</summary>
        private void StandTogether(Vector3 traveller)
        {
            _followers.Stop();
            void Stand(Transform who, float side)
            {
                var at = new Vector3(traveller.x + 1.25f, 0.02f, traveller.z + side);
                who.SetPositionAndRotation(at, Quaternion.LookRotation(Flat(traveller - at) + new Vector3(0.35f, 0, -side * 0.6f)));
            }
            Stand(talkSpot, 0.95f);
            Game.MovePlayer(talkSpot);
            Stand(nimal, -0.95f);
            var from = new Vector3(traveller.x + 3.9f, 1.62f, traveller.z + 0.1f);
            queueView.transform.SetPositionAndRotation(from, Quaternion.LookRotation(new Vector3(traveller.x, 1.12f, traveller.z) - from));
        }

        public override void ConversationEnded(string dialogue)
        {
            _talk = "";
            switch (dialogue)
            {
                case "film":
                    film.Stop();
                    Game.MovePlayer(start);
                    StartTalk("opening");
                    break;
                case "opening":
                    _followers.Begin(new[] { nimal }, Game.PlayerPosition, 2.4f);
                    break;
                case "books":
                    // Behind the table there is no way out between the pupils.
                    Game.MovePlayer(afterTable);
                    break;
                case "words":
                    _fade.Begin(() =>
                    {
                        Board(true);
                        Game.MovePlayer(endSpot);
                        _ending = 0;
                        Look();
                    });
                    break;
                default:
                    var talk = System.Array.IndexOf(Talks, dialogue);
                    if (talk < 0) break;
                    Game.Step(Step(talk));
                    if (Heard == Talks.Length) Game.Complete("o01");
                    else _followers.Begin(new[] { nimal }, Game.PlayerPosition, 2.4f);
                    break;
            }
            Look();
        }

        public override void Speaking(DialogueNode? line, Transform player)
        {
            // The opening is started by the game itself.
            if (line != null && _talk == "") _talk = "film";
            if (line == null) _talk = "";
            if (_talk == "film") film.Play(int.Parse(line!.Id.Substring(1)) - 1, Game.LineSeconds);
            var speaker = line?.Speaker switch
            {
                "arul" => player, "nimal" => nimal, "soldier" => tableSoldier, "yogarani" => yogarani, "kugan" => kugan,
                "fish" => travellers[0], "bride" => travellers[1], "wife" => travellers[2], _ => null
            };
            foreach (var who in travellers.Append(nimal).Append(tableSoldier).Append(yogarani).Append(kugan).Append(player).Where(p => p.gameObject.activeInHierarchy))
            {
                who.GetComponent<Person>().Talking = who == speaker;
                who.GetComponent<Face>().Speaking = who == speaker;
            }
            Look();
        }

        private void Look()
        {
            menuView.SetActive(_inMenu || _talk == "film");
            talkView.SetActive(_talk == "opening");
            queueView.SetActive(Talks.Contains(_talk));
            tableView.SetActive(_talk == "books");
            wordsView.SetActive(_talk == "words");
            endView.SetActive(_ending >= 0);
        }

        public override (int Done, int Of)? Progress => Game.Available("o01") ? (Heard, Talks.Length) : ((int, int)?)null;

        public override IEnumerable<Vector3> Targets
        {
            get
            {
                if (Game.Available("o01")) yield return travellers[Heard].position;
                else if (Game.Available("o02")) yield return PatientFollowing || _sitsDown ? shade.position : patient.position;
                else if (Game.Available("o03")) yield return table.position;
                else if (Game.Available("o04")) yield return nimal.position;
            }
        }

        public override void Tick(Transform player)
        {
            if (film.Running)
            {
                WalkInFilm(player);
                return;
            }
            _fade.Tick();
            if (_talk == "opening") TurnTo(nimal, player.position);
            if (Talks.Contains(_talk)) TurnTo(travellers[System.Array.IndexOf(Talks, _talk)], player.position + Vector3.back * 0.9f);
            if (Game.State != GameState.Playing) return;
            _followers.Tick(player.position);
            if (Game.Done("o01") && _ending < 0) WalkBack();
            if (PatientFollowing && InReach(player, shade.position, 4.2f) && InReach(patient, player.position, 3.4f))
            {
                _followers.Stop();
                _sitsDown = true;
            }
            if (_sitsDown) SitDown();
            if (_ending >= 0) TickEnding();
        }

        /// <summary>The last steps to the bench, with his wife beside him.</summary>
        private void SitDown()
        {
            var beside = WalkTo(travellers[2], besideShade.position, 1.4f);
            if (!WalkTo(patient, shade.position, 1.2f, 0.1f) || !beside) return;
            _sitsDown = false;
            Settle();
            Game.Complete("o02");
            Game.Caption("m03.n02", 6);
        }

        /// <summary>Nimal goes back to his post, and later Yogarani comes to him.</summary>
        private void WalkBack()
        {
            if (WalkTo(nimal, post.position, 1.5f)) nimal.rotation = Quaternion.RotateTowards(nimal.rotation, post.rotation, 180 * Time.deltaTime);
            if (Game.Done("o03") && WalkTo(yogarani, wordsYogarani.position, 1.4f))
                yogarani.rotation = Quaternion.RotateTowards(yogarani.rotation, wordsYogarani.rotation, 180 * Time.deltaTime);
        }

        /// <summary>In the film, Arul is away until the shot in which he comes along the road.</summary>
        private void WalkInFilm(Transform player)
        {
            if (film.Current != 5 || film.Seconds < Time.deltaTime * 1.5f) Game.MovePlayer(filmWalk);
            else player.position += filmWalk.forward * (1.3f * Time.deltaTime);
        }

        /// <summary>The barrier goes up and the bus drives on.</summary>
        private void TickEnding()
        {
            if (_ending == 0) barrierSound.Play();
            _ending += Time.deltaTime;
            barrierArm.localRotation = Quaternion.RotateTowards(barrierArm.localRotation, Raised, 32 * Time.deltaTime);
            if (!_said && _ending > 4)
            {
                _said = true;
                Game.Caption("m03.n03", 7);
            }
            if (!BarrierOpen) return;
            _busPace = Mathf.MoveTowards(_busPace, BusSpeed, 1.4f * Time.deltaTime);
            bus.position = Vector3.MoveTowards(bus.position, _busStart + Vector3.forward * BusWay, _busPace * Time.deltaTime);
        }
    }
}
