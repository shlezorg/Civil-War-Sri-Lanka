using System;
using System.Collections.Generic;
using System.Linq;
using EchoesNorth.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace EchoesNorth.Gameplay
{
    /// <summary>
    /// Mission 1: a small army camp in the last hours before dawn. The player walks the night round, carries the
    /// radio log to the lieutenant, collects thirteen boxes, writes thirteen names, and stands at the gate.
    /// </summary>
    public sealed class CampWorld : MissionWorld
    {
        public const int Boxes = 13;
        // Ruwan sits beside the last box, so it is collected by talking to him.
        private const int RuwansBox = Boxes - 1;
        private const float FadeSeconds = 0.9f, DarkSeconds = 1.6f;

        [Header("Round: generator, water tank, gate")]
        public Transform[] round = Array.Empty<Transform>();
        [Header("People")]
        public Transform asela = null!;
        public Transform ruwan = null!;
        public GameObject[] crowd = Array.Empty<GameObject>();
        [Header("Where people are in each part of the story")]
        public Transform[] aselaPlaces = Array.Empty<Transform>();
        public Transform[] ruwanPlaces = Array.Empty<Transform>();
        public Transform gateAsela = null!, gateNimal = null!, writing = null!;
        [Header("Boxes")]
        public Transform[] boxes = Array.Empty<Transform>();
        public Transform[] tablePlaces = Array.Empty<Transform>();
        [Header("Views")]
        public GameObject radioView = null!;
        public GameObject ledgerView = null!, gateView = null!, villageView = null!, talkView = null!;
        public OpeningFilm film = null!;
        [Header("Light")]
        public Light moon = null!;
        public Cubemap nightSky = null!, dawnSky = null!;
        public GameObject[] villageLights = Array.Empty<GameObject>();
        [Header("Sound")]
        public AudioSource hands = null!;
        public AudioSource pencil = null!;
        public AudioClip pickUp = null!, putDown = null!, bookOpen = null!, bookClose = null!, doorShut = null!;
        public SceneSound background = null!;
        public AudioClip[] dawnCalls = Array.Empty<AudioClip>();

        private static readonly string[] RoundSteps = { "round-generator", "round-tank", "round-gate" };
        private static readonly string[] RoundPrompts = { "ui.prompt.generator", "ui.prompt.tank", "ui.prompt.gate" };

        private readonly List<(Vector3 Place, Quaternion Turn)> _boxStart = new List<(Vector3, Quaternion)>();
        private Material _sky = null!;
        private Transform? _speaker, _listener;
        private string _talk = "";
        private Action? _whenDark;
        private string _fadeCaption = "";
        private float _fade = -1, _dawn, _ending = -1;
        private int _lightsOut;
        private bool _inMenu, _aselaWalks;

        public override string? Opening => "film";
        public override string? Film => "film";
        public override float EndingSeconds => 12;
        public override bool HoldsPlayer => _fade >= 0 || _ending >= 0;
        public override float Darkness => film.Running ? film.Darkness : _fade < 0 ? 0
            : Mathf.Clamp01(Mathf.Min(_fade / FadeSeconds, (2 * FadeSeconds + DarkSeconds - _fade) / FadeSeconds));

        private void Awake()
        {
            foreach (var box in boxes) _boxStart.Add((box.position, box.rotation));
            // A copy, so that playing in the editor does not change the file.
            _sky = new Material(RenderSettings.skybox);
            RenderSettings.skybox = _sky;
        }

        private void OnDestroy() => Destroy(_sky);

        private int Part => Game.Done("o03") ? 3 : Game.Done("o02") ? 2 : Game.Done("o01") ? 1 : 0;
        private static string BoxStep(int i) => "box" + i;
        private int BoxesDone => Enumerable.Range(0, Boxes).Count(i => Game.Done(BoxStep(i)));

        public override void Show(bool inMenu)
        {
            _inMenu = inMenu;
            _fade = _ending = -1;
            _lightsOut = 0;
            _whenDark = null;
            film.Stop();
            Arrange();
            for (var i = 0; i < Boxes; i++) PutBox(i, Game.Done(BoxStep(i)));
            foreach (var light in villageLights) light.SetActive(true);
            _dawn = DawnGoal;
            ShowDawn();
            Look();
        }

        /// <summary>Puts people where this part of the story needs them.</summary>
        private void Arrange()
        {
            var part = Part;
            PutPerson(asela, aselaPlaces[part], false);
            PutPerson(ruwan, ruwanPlaces[part], part < 3);
            foreach (var man in crowd) man.SetActive(part == 3);
            background.calls = part == 3 ? dawnCalls : Array.Empty<AudioClip>();
            _aselaWalks = Game.Done("found");
        }

        private static void PutPerson(Transform who, Transform place, bool seated)
        {
            who.SetPositionAndRotation(place.position, place.rotation);
            who.GetComponent<Person>().Seated = seated;
        }

        private void PutBox(int i, bool onTable)
        {
            var (place, turn) = onTable ? (tablePlaces[i].position, tablePlaces[i].rotation) : _boxStart[i];
            boxes[i].SetPositionAndRotation(place, turn);
        }

        public override Thing? Near(Transform player)
        {
            if (Game.Available("o01"))
            {
                for (var i = 0; i < round.Length; i++)
                    if (!Game.Done(RoundSteps[i]) && InReach(player, round[i].position)) return new Thing(RoundSteps[i], RoundPrompts[i]);
            }
            else if (Game.Available("o02"))
            {
                if (!Game.Done("log")) return InReach(player, ruwan.position) ? new Thing("radio", "ui.prompt.talk") : null;
                if (InReach(player, asela.position)) return new Thing("asela", "ui.prompt.talk");
            }
            else if (Game.Available("o03"))
            {
                if (BoxesDone == Boxes) return InReach(player, writing.position, 1.8f) ? new Thing("ledger", "ui.prompt.write") : null;
                var box = NearestBox(player.position);
                if (box >= 0 && InReach(player, boxes[box].position, 2.1f)) return new Thing(BoxStep(box), "ui.prompt.box");
                if (!Game.Done(BoxStep(RuwansBox)) && InReach(player, ruwan.position, 1.8f)) return new Thing("ruwan", "ui.prompt.talk");
            }
            else if (Game.Available("o04") && !Game.Done("found") && InReach(player, asela.position)) return new Thing("find", "ui.prompt.talk");
            return null;
        }

        private int NearestBox(Vector3 from) => Enumerable.Range(0, RuwansBox).Where(i => !Game.Done(BoxStep(i)))
            .OrderBy(i => (boxes[i].position - from).sqrMagnitude).DefaultIfEmpty(-1).First();

        public override void Use(string thing, Transform player)
        {
            var stop = Array.IndexOf(RoundSteps, thing);
            if (stop >= 0)
            {
                Game.Step(thing);
                Game.Caption("m01.r0" + (stop + 1));
                if (RoundSteps.All(Game.Done)) Game.Complete("o01");
            }
            else if (thing.StartsWith("box")) TakeBox(int.Parse(thing.Substring(3)));
            else
            {
                if (thing == "ledger")
                {
                    Game.MovePlayer(writing);
                    hands.PlayOneShot(bookOpen);
                }
                StartTalk(thing);
                if (thing != "ledger") FrameTalk(player, thing is "asela" or "find" ? asela : ruwan);
            }
        }

        private void TakeBox(int i)
        {
            hands.transform.position = boxes[i].position;
            hands.PlayOneShot(pickUp);
            hands.PlayOneShot(putDown, 0.6f);
            PutBox(i, true);
            Game.Step(BoxStep(i));
            if (i != RuwansBox) Game.Caption($"m01.b{i + 1:00}", 6);
        }

        /// <summary>Puts the camera beside two people who talk, on the side with more room, so that both faces are seen.</summary>
        private void FrameTalk(Transform player, Transform other)
        {
            var along = Flat(other.position - player.position).normalized;
            var middle = Flat(other.position + player.position) / 2;
            var eyes = middle + Vector3.up * 1.45f;
            var best = Vector3.zero;
            foreach (var side in new[] { 1f, -1f })
            {
                var way = (Vector3.Cross(Vector3.up, along) * side - along * 0.35f).normalized;
                var room = Physics.Raycast(eyes, way, out var hit, 2.7f) ? hit.distance : 2.7f;
                if (room > best.magnitude + 0.1f) best = way * room;
            }
            var far = Mathf.Max(best.magnitude - 0.25f, 0.9f);
            var from = eyes + best.normalized * far;
            talkView.transform.SetPositionAndRotation(from, Quaternion.LookRotation(middle + Vector3.up * 1.08f - from));
            talkView.GetComponent<CinemachineCamera>().Lens.FieldOfView = Mathf.Clamp(2 * Mathf.Atan(0.92f / far) * Mathf.Rad2Deg, 34, 66);
        }

        private void StartTalk(string dialogue)
        {
            _talk = dialogue;
            Game.Talk(dialogue);
        }

        public override void ConversationEnded(string dialogue)
        {
            _talk = "";
            switch (dialogue)
            {
                case "film":
                    film.Stop();
                    _dawn = DawnGoal;
                    ShowDawn();
                    StartTalk("opening");
                    break;
                case "radio": Game.Step("log"); break;
                case "ruwan": TakeBox(RuwansBox); break;
                case "asela": Fade("m01.n03", Arrange); break;
                case "ledger": Fade("m01.n06", Arrange); break;
                case "find":
                    Game.Step("found");
                    _aselaWalks = true;
                    break;
                case "gate":
                    _ending = 0;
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
                ShowDawn();
            }
            Person? Who(string? id) => id switch { "nimal" => player.GetComponent<Person>(), "asela" => asela.GetComponent<Person>(), "ruwan" => ruwan.GetComponent<Person>(),
                "soldier" => crowd[0].GetComponent<Person>(), _ => null };
            var speaker = Who(line?.Speaker);
            foreach (var id in new[] { "nimal", "asela", "ruwan", "soldier" }) 
            {
                var person = Who(id)!;
                person.Talking = person == speaker;
                person.GetComponent<Face>().Speaking = person == speaker;
            }
            var writes = _talk == "ledger" && line != null;
            player.GetComponent<Person>().Writing = writes;
            if (writes && line!.Speaker == "" && !pencil.isPlaying) pencil.Play();
            _listener = line == null || _talk == "ledger" || _talk == "gate" ? null : player;
            _speaker = _talk is "asela" or "find" ? asela : ruwan;
            Look();
        }

        /// <summary>Chooses the camera. Without a view of its own, a moment is seen from behind the player.</summary>
        private void Look()
        {
            radioView.SetActive(_inMenu || _talk is "opening" or "film");
            ledgerView.SetActive(_talk == "ledger");
            gateView.SetActive(_talk == "gate");
            villageView.SetActive(_ending >= 0);
            talkView.SetActive(_talk is "radio" or "asela" or "ruwan" or "find");
        }

        private void Fade(string captionKey, Action whenDark)
        {
            _fade = 0;
            _fadeCaption = captionKey;
            _whenDark = whenDark;
        }

        public override (int Done, int Of)? Progress => Game.Available("o01") ? (RoundSteps.Count(Game.Done), RoundSteps.Length)
            : Game.Available("o03") ? (BoxesDone, Boxes) : ((int, int)?)null;

        public override string? HintKey => !Game.Available("o01") ? null
            : Game.SecondsWalked < 1 ? "ui.hint.walk" : Game.DegreesTurned < 60 ? "ui.hint.look" : RoundSteps.Any(Game.Done) ? null : "ui.hint.use";

        public override IEnumerable<Vector3> Targets
        {
            get
            {
                if (Game.Available("o01"))
                {
                    for (var i = 0; i < round.Length; i++)
                        if (!Game.Done(RoundSteps[i])) yield return round[i].position;
                }
                else if (Game.Available("o02")) yield return Game.Done("log") ? asela.position : ruwan.position;
                else if (Game.Available("o03"))
                {
                    if (BoxesDone == Boxes)
                    {
                        yield return writing.position;
                        yield break;
                    }
                    var box = NearestBox(Game.PlayerPosition);
                    yield return box >= 0 ? boxes[box].position + Vector3.down * 0.9f : ruwan.position + Vector3.down * 0.4f;
                }
                else if (Game.Available("o04")) yield return Game.Done("found") ? gateAsela.position : asela.position;
            }
        }

        public override void Tick(Transform player)
        {
            if (_listener != null && _speaker != null)
            {
                if (_speaker == asela) TurnTo(asela, _listener.position);
                TurnTo(_listener, _speaker.position);
            }
            if (_aselaWalks && _ending < 0) LeadToGate(player);
            TickFade();
            if (!film.Running) _dawn = Mathf.MoveTowards(_dawn, DawnGoal, Time.deltaTime * 0.05f);
            ShowDawn();
            if (_ending >= 0) TickEnding();
        }

        private void LeadToGate(Transform player)
        {
            if (Game.State == GameState.Playing && WalkTo(asela, gateAsela.position, 1.9f))
            {
                asela.rotation = Quaternion.RotateTowards(asela.rotation, gateAsela.rotation, 200 * Time.deltaTime);
                if (Game.Available("o04") && InReach(player, gateAsela.position, 4))
                {
                    Game.MovePlayer(gateNimal);
                    StartTalk("gate");
                }
            }
        }

        private void TickFade()
        {
            if (_fade < 0) return;
            _fade += Time.deltaTime;
            if (_fade > FadeSeconds && _whenDark != null)
            {
                _whenDark();
                _whenDark = null;
                _dawn = DawnGoal;
                Game.Caption(_fadeCaption, DarkSeconds + 1);
            }
            if (_fade > 2 * FadeSeconds + DarkSeconds) _fade = -1;
        }

        /// <summary>The lights of the village go out one by one, and the ledger is closed.</summary>
        private void TickEnding()
        {
            var before = _ending;
            _ending += Time.deltaTime;
            while (_lightsOut < villageLights.Length && _ending > 1.8f + _lightsOut * 0.75f)
            {
                villageLights[_lightsOut].SetActive(false);
                hands.transform.position = villageLights[_lightsOut].transform.position;
                hands.PlayOneShot(doorShut, 0.7f);
                _lightsOut++;
            }
            if (before < 9.2f && _ending >= 9.2f)
            {
                hands.transform.position = Camera.main.transform.position;
                hands.PlayOneShot(bookClose);
                Game.Caption("m01.n10", 10);
            }
        }

        private float DawnGoal => Part switch { 0 => 0f, 1 => 0.08f, 2 => 0.3f, _ => 0.62f };

        private void ShowDawn()
        {
            if (film.Running) _dawn = film.Light;
            Color Between(Color night, Color day) => Color.Lerp(night, day, _dawn);
            RenderSettings.ambientSkyColor = Between(new Color(0.13f, 0.17f, 0.27f), new Color(0.44f, 0.50f, 0.62f));
            RenderSettings.ambientEquatorColor = Between(new Color(0.10f, 0.12f, 0.18f), new Color(0.46f, 0.41f, 0.41f));
            RenderSettings.ambientGroundColor = Between(new Color(0.06f, 0.055f, 0.055f), new Color(0.22f, 0.18f, 0.16f));
            RenderSettings.fogColor = Between(new Color(0.045f, 0.065f, 0.115f), new Color(0.47f, 0.45f, 0.50f));
            RenderSettings.reflectionIntensity = Mathf.Lerp(0.5f, 0.8f, _dawn);
            moon.color = Between(new Color(0.55f, 0.68f, 1f), new Color(1f, 0.80f, 0.66f));
            // Seen from the air, the land needs more light than the camp at the same hour.
            moon.intensity = Mathf.Lerp(0.32f, 0.75f, _dawn) * (film.Running ? 1.3f + 1.1f * _dawn : 1);
            // The change from one sky to the other happens while the screen is black.
            var light = _dawn > 0.5f;
            _sky.SetTexture("_Tex", light ? dawnSky : nightSky);
            RenderSettings.customReflectionTexture = light ? dawnSky : nightSky;
            _sky.SetFloat("_Exposure", light ? 0.8f : Mathf.Lerp(1.3f, 2.4f, _dawn / 0.3f));
        }
    }
}
