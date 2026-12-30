using System;
using System.Collections.Generic;
using System.Linq;
using EchoesNorth.Core;
using UnityEngine;

namespace EchoesNorth.Gameplay
{
    /// <summary>
    /// Mission 2: a lane in Wellawatte on 25 July 1983. Arul goes home behind the houses, a neighbour opens his
    /// door, and three families cross the road to a school while groups of men pass. Nobody is shown being hurt,
    /// and being seen only sends everyone back behind the wall.
    /// </summary>
    public sealed class LaneWorld : MissionWorld
    {
        [Serializable]
        public struct Family
        {
            public Transform[] people;
            public float speed;
        }

        [Header("On the way home")]
        public Transform[] traces = Array.Empty<Transform>();
        public Transform kamalaDoor = null!, gunapalaDoor = null!;
        [Header("People")]
        public Transform kamala = null!;
        public Transform gunapala = null!, cornerSoldier = null!, teacher = null!;
        public Family[] families = Array.Empty<Family>();
        public GameObject[] schoolCrowd = Array.Empty<GameObject>();
        [Header("Places")]
        public Transform kamalaAtHome = null!;
        public Transform kamalaWaits = null!, gunapalaInside = null!, gunapalaOutside = null!, behindWall = null!, knocking = null!, calledBack = null!, school = null!, register = null!;
        public Transform[] waiting = Array.Empty<Transform>(), arrived = Array.Empty<Transform>();
        [Header("Doors that open in the story")]
        public GameObject yardShut = null!;
        public GameObject yardOpen = null!, passageShut = null!, passageOpen = null!, schoolOpen = null!, schoolShut = null!;
        [Header("The road")]
        public Transform men = null!;
        public Vector2 menFromTo = new Vector2(70, -14);
        public float menSpeed = 3, quietSeconds = 14, roadHalf = 3.4f;
        [Header("Views")]
        public GameObject menuView = null!;
        public GameObject talkView = null!, gateView = null!, cornerView = null!, tableView = null!, morningView = null!;
        public OpeningFilm film = null!;
        public Transform filmWalk = null!;
        [Header("Light")]
        public Light sun = null!;
        public Cubemap daySky = null!, morningSky = null!;
        [Header("Sound")]
        public AudioSource hands = null!;
        public AudioSource pencil = null!, roadCrowd = null!;
        public AudioClip knock = null!, doorOpen = null!, doorShut = null!, bookOpen = null!, bookClose = null!;

        private const int FamilyWithSoldier = 1;
        private readonly Followers _followers = new Followers();
        private readonly ScreenFade _fade = new ScreenFade();
        private Material _sky = null!;
        private Transform? _other;
        private string _talk = "";
        private int _leading = -1, _sentBack;
        private float _menTime, _ending = -1;
        private bool _inMenu, _morning, _noted;

        public override string? Opening => "film";
        public override string? Film => "film";
        public override float EndingSeconds => 15;
        public override bool HoldsPlayer => _fade.Running || _ending >= 0;
        public override float Darkness => film.Running ? film.Darkness : _fade.Darkness;

        private static string FamilyStep(int i) => "family" + i;
        private int FamiliesDone => Enumerable.Range(0, families.Length).Count(i => Game.Done(FamilyStep(i)));
        private int NextFamily => Enumerable.Range(0, families.Length).First(i => !Game.Done(FamilyStep(i)));
        /// <summary>The family that is walking behind the player, or -1.</summary>
        public int Leading => _leading;
        public int TimesSentBack => _sentBack;

        private void Awake()
        {
            // A copy, so that playing in the editor does not change the file.
            _sky = new Material(RenderSettings.skybox);
            RenderSettings.skybox = _sky;
        }

        private void OnDestroy() => Destroy(_sky);

        public override void Show(bool inMenu)
        {
            _inMenu = inMenu;
            _leading = -1;
            _ending = -1;
            _sentBack = 0;
            _menTime = 0;
            _noted = false;
            _followers.Stop();
            _fade.Stop();
            film.Stop();
            ShowTime(Game.Done("o04"));
            Arrange();
            Look();
        }

        /// <summary>Puts people and doors where this part of the story needs them.</summary>
        private void Arrange()
        {
            var home = Game.Done("o01");
            var open = Game.Done("o02");
            var over = Game.Done("o03");
            Put(kamala, home ? kamalaWaits : kamalaAtHome);
            Put(gunapala, open ? gunapalaOutside : gunapalaInside);
            yardShut.SetActive(!open);
            yardOpen.SetActive(open);
            passageShut.SetActive(!open);
            passageOpen.SetActive(open);
            schoolOpen.SetActive(!over);
            schoolShut.SetActive(over);
            for (int i = 0, place = 0; i < families.Length; i++)
                foreach (var person in families[i].people)
                {
                    var there = Game.Done(FamilyStep(i));
                    // Kamala stays with her son until the first family leaves.
                    if (there || open || person != kamala) Put(person, there ? arrived[place] : waiting[place]);
                    person.gameObject.SetActive(open || person == kamala);
                    place++;
                }
            foreach (var person in schoolCrowd) person.SetActive(_morning);
        }

        private static void Put(Transform who, Transform place) => who.SetPositionAndRotation(place.position, place.rotation);

        public override Thing? Near(Transform player)
        {
            if (Game.Available("o01"))
            {
                if (InReach(player, kamalaDoor.position)) return new Thing("kamala", "ui.prompt.knock");
                for (var i = 0; i < traces.Length; i++)
                    if (!Game.Done("trace" + i) && InReach(player, traces[i].position)) return new Thing("trace" + i, "ui.prompt.look");
            }
            else if (Game.Available("o02")) return InReach(player, gunapalaDoor.position) ? new Thing("gunapala", "ui.prompt.knock") : null;
            else if (Game.Available("o03") && _leading < 0)
                return InReach(player, gunapalaDoor.position, 3) ? new Thing(FamilyStep(NextFamily), "ui.prompt.guide") : null;
            else if (Game.Available("o04")) return InReach(player, register.position) ? new Thing("register", "ui.prompt.register") : null;
            return null;
        }

        public override void Use(string thing, Transform player)
        {
            if (thing.StartsWith("trace"))
            {
                Game.Step(thing);
                Game.Caption("m02.l0" + (int.Parse(thing.Substring(5)) + 1));
                return;
            }
            if (thing is "kamala" or "gunapala")
            {
                hands.transform.position = player.position;
                hands.PlayOneShot(knock);
            }
            if (thing == "kamala") Put(kamala, kamalaWaits);
            if (thing == "gunapala") Game.MovePlayer(knocking);
            if (thing == "register")
            {
                Game.MovePlayer(register);
                hands.PlayOneShot(bookOpen);
            }
            if (thing.StartsWith("family")) _leading = NextFamily;
            StartTalk(thing);
            if (_other != null) FrameTalk(talkView, player, _other);
        }

        private void StartTalk(string dialogue)
        {
            _talk = dialogue;
            _other = dialogue switch
            {
                "kamala" => kamala, "gunapala" => gunapala, "corner" => cornerSoldier, "register" => teacher,
                _ => dialogue.StartsWith("family") ? families[_leading].people[0] : null
            };
            Game.Talk(dialogue);
        }

        public override void ConversationEnded(string dialogue)
        {
            _talk = "";
            _other = null;
            switch (dialogue)
            {
                case "film":
                    film.Stop();
                    Game.MovePlayer(start);
                    StartTalk("opening");
                    break;
                case "kamala": _followers.Begin(new[] { kamala }, Game.PlayerPosition, 2.5f); break;
                case "gunapala":
                    hands.PlayOneShot(doorOpen);
                    _followers.Stop();
                    _fade.Begin(Arrange);
                    break;
                case "corner": Game.Step("corner"); break;
                case "register":
                    _fade.Begin(() =>
                    {
                        ShowTime(true);
                        Arrange();
                        _ending = 0;
                        Look();
                        Game.Caption("m02.n05", 6);
                    });
                    break;
                default:
                    if (dialogue.StartsWith("family")) _followers.Begin(families[_leading].people, Game.PlayerPosition, families[_leading].speed, gunapalaDoor.position + Vector3.back * 1.5f);
                    break;
            }
            Look();
        }

        public override void Speaking(DialogueNode? line, Transform player)
        {
            // The opening is started by the game itself.
            if (line != null && _talk == "") _talk = "film";
            if (line == null) _talk = "";
            if (_talk == "film")
            {
                // Lines of the film are numbered from f1, and each has its own shot.
                film.Play(int.Parse(line!.Id.Substring(1)) - 1, Game.LineSeconds);
            }
            var speaker = line == null || line.Speaker == "" ? null : line.Speaker == Game.Content.Hero ? player : line.Speaker == "kamala" ? kamala : _other;
            foreach (var who in families.SelectMany(f => f.people).Append(gunapala).Append(cornerSoldier).Append(teacher).Append(player).Where(p => p.gameObject.activeInHierarchy))
            {
                who.GetComponent<Person>().Talking = who == speaker;
                who.GetComponent<Face>().Speaking = who == speaker;
            }
            var writes = _talk == "register" && line != null && line.Speaker == "";
            player.GetComponent<Person>().Writing = writes;
            if (writes && !pencil.isPlaying) pencil.Play();
            Look();
        }

        /// <summary>Chooses the camera. Without a view of its own, a moment is seen from behind the player.</summary>
        private void Look()
        {
            menuView.SetActive(_inMenu || _talk == "film");
            tableView.SetActive(_talk == "register");
            morningView.SetActive(_ending >= 0);
            gateView.SetActive(_talk == "gunapala");
            cornerView.SetActive(_talk == "corner");
            talkView.SetActive(_other != null && !(_talk is "register" or "gunapala" or "corner"));
        }

        public override (int Done, int Of)? Progress => Game.Available("o03") ? (FamiliesDone, families.Length) : ((int, int)?)null;

        public override string? HintKey => _leading < 0 || !BeforeRoad(Game.PlayerPosition) ? null : SafeToCross ? "ui.hint.cross" : "ui.hint.wait";

        private bool BeforeRoad(Vector3 at) => at.z > roadHalf && at.z < behindWall.position.z + 5 && Mathf.Abs(at.x - behindWall.position.x) < 4;

        public override IEnumerable<Vector3> Targets
        {
            get
            {
                if (Game.Available("o01")) yield return kamalaDoor.position;
                else if (Game.Available("o02")) yield return gunapalaDoor.position;
                else if (Game.Available("o03")) yield return _leading < 0 ? gunapalaDoor.position : school.position;
                else if (Game.Available("o04")) yield return register.position;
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
            if (_other != null)
            {
                TurnTo(_other, player.position);
                TurnTo(player, _other.position);
            }
            if (Game.State != GameState.Playing) return;
            MoveMen();
            _followers.Tick(player.position);
            if (Game.Available("o03") && !_fade.Running) Cross(player);
            if (_ending >= 0) TickEnding();
        }

        /// <summary>In one shot of the film, Arul walks home along the railway.</summary>
        private void WalkInFilm(Transform player)
        {
            if (film.Current != 5) return;
            if (film.Seconds < Time.deltaTime * 1.5f) Game.MovePlayer(filmWalk);
            player.position += filmWalk.forward * (1.25f * Time.deltaTime);
        }

        /// <summary>A group of men passes on the road, and then the road is quiet for a while. Each time the player is sent back, it stays quiet for longer.</summary>
        private void MoveMen()
        {
            var there = Game.Available("o03") || _inMenu;
            _menTime = there ? (_menTime + Time.deltaTime) % Round : 0;
            var passes = there && _menTime < PassSeconds;
            if (men.gameObject.activeSelf != passes) men.gameObject.SetActive(passes);
            men.position = new Vector3(Mathf.MoveTowards(menFromTo.x, menFromTo.y, _menTime * menSpeed), 0, 0);
            roadCrowd.volume = Mathf.MoveTowards(roadCrowd.volume, passes ? 0.55f : 0.12f, Time.deltaTime * 0.3f);
        }

        private const float SeenBefore = 30, SeenAfter = 14, SecondsToCross = 9;
        private float PassSeconds => Mathf.Abs(menFromTo.y - menFromTo.x) / menSpeed;
        private float Round => PassSeconds + quietSeconds + 5 * _sentBack;

        /// <summary>True when the road is empty and even a slow family has time to reach the other side.</summary>
        public bool SafeToCross
        {
            get
            {
                var nearFrom = (menFromTo.x - behindWall.position.x - SeenBefore) / menSpeed;
                var left = _menTime < nearFrom ? nearFrom - _menTime : Round - _menTime + nearFrom;
                return !MenAreNear && left > SecondsToCross;
            }
        }

        /// <summary>True when somebody on the road at the crossing would be seen.</summary>
        public bool MenAreNear
        {
            get
            {
                if (!men.gameObject.activeSelf) return false;
                var ahead = men.position.x - behindWall.position.x;
                return ahead < SeenBefore && ahead > -SeenAfter;
            }
        }

        private bool OnRoad(Vector3 at) => Mathf.Abs(at.z) < roadHalf;

        /// <summary>Watches the road, and brings a family to the end of its way.</summary>
        private void Cross(Transform player)
        {
            if (MenAreNear && (OnRoad(player.position) || _followers.People.Any(p => OnRoad(p.position))))
            {
                _sentBack++;
                _fade.Begin(() =>
                {
                    Game.MovePlayer(behindWall);
                    if (_leading >= 0) _followers.Gather(behindWall.position, Vector3.forward);
                    Game.Caption("m02.r01", ScreenFade.DarkSeconds + 2);
                });
                return;
            }
            if (_leading < 0) return;
            // The soldier calls when the whole family is off the road, so that nobody walks past this moment.
            if (_leading == FamilyWithSoldier && !Game.Done("corner"))
            {
                if (player.position.z > -roadHalf || _followers.People.Any(p => p.position.z > -roadHalf + 0.6f)) return;
                Game.MovePlayer(calledBack);
                cornerSoldier.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(calledBack.position - cornerSoldier.position, Vector3.up));
                StartTalk("corner");
                return;
            }
            if (!InReach(player, school.position, 4) || _followers.People.Any(p => p.position.z > school.position.z + 7)) return;
            var family = _leading;
            _leading = -1;
            _followers.Stop();
            Game.Step(FamilyStep(family));
            Arrange();
            Game.Caption("m02.r0" + (family + 2));
            if (FamiliesDone < families.Length) return;
            Game.Complete("o03");
            Arrange();
        }

        /// <summary>The next morning: a crowded yard with one tap, and then the names that are missing.</summary>
        private void TickEnding()
        {
            _ending += Time.deltaTime;
            if (_noted || _ending < 7) return;
            _noted = true;
            hands.transform.position = Camera.main.transform.position;
            hands.PlayOneShot(bookClose);
            Game.Caption("m02.n06", 10);
        }

        private void ShowTime(bool morning)
        {
            _morning = morning;
            RenderSettings.ambientSkyColor = morning ? new Color(0.50f, 0.52f, 0.60f) : new Color(0.52f, 0.54f, 0.56f);
            RenderSettings.ambientEquatorColor = morning ? new Color(0.50f, 0.44f, 0.42f) : new Color(0.50f, 0.46f, 0.41f);
            RenderSettings.ambientGroundColor = morning ? new Color(0.24f, 0.20f, 0.18f) : new Color(0.30f, 0.25f, 0.21f);
            RenderSettings.fogColor = morning ? new Color(0.60f, 0.54f, 0.53f) : new Color(0.62f, 0.59f, 0.55f);
            sun.color = morning ? new Color(1f, 0.78f, 0.60f) : new Color(1f, 0.86f, 0.68f);
            sun.intensity = morning ? 1.0f : 1.55f;
            _sky.SetTexture("_Tex", morning ? morningSky : daySky);
            _sky.SetFloat("_Exposure", morning ? 0.95f : 0.72f);
            RenderSettings.customReflectionTexture = morning ? morningSky : daySky;
        }
    }
}
