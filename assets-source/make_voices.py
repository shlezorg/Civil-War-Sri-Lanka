"""Makes the Sinhala voices of the game from the texts in content/localization/si.json.

The speakers are open voice models: SinhalaVITS-TTS M1 and F1 by Dialog Axiata PLC and the
Dialog-UoM Research Lab (MPL-2.0), https://huggingface.co/dialoglk. Tamil is spoken by the open model of
AI4Bharat Indic-TTS (MIT), https://github.com/AI4Bharat/Indic-TTS. No real person of the story is imitated.

    python make_voices.py <folder with M1, F1 and ta> <output folder> [key or model ...]

Needs: pip install coqui-tts torch torchaudio torchcodec soundfile pyworld. Run it again after a text has changed.
"""
import json, re, sys
from pathlib import Path

import numpy as np
import pyworld
import soundfile
import torch

ROOT = Path(__file__).resolve().parent.parent
RATE = 22050
# Voice model, middle pitch in Hz, size of the speaker (above 1 is a bigger body and a darker voice),
# roughness from 0 to 1, and how slowly they speak.
# All the men use M1, because a speech recogniser understands it much better than M2.
CAST = {
    "": ("F1", 200, 1.0, 0, 1.10),            # the narrator
    "nimal": ("M1", 122, 1.03, 0.30, 1.08),   # young, but a soldier
    "asela": ("M1", 98, 1.13, 0.35, 1.10),    # an officer, calm and low
    "ruwan": ("M1", 112, 1.08, 0.65, 1.02),   # hoarse
    "soldier": ("M1", 90, 1.18, 0.80, 1.0),
    "yogarani": ("F1", 225, 0.96, 0, 1.05),
    "arul": ("M1", 114, 0.98, 0.20, 1.08),    # exact and quiet
    "gunapala": ("M1", 104, 1.05, 0.55, 1.20),  # old
    "teacher": ("F1", 208, 1.05, 0, 1.05),
    # These people are heard only in Tamil.
    "kamala": ("female", 185, 1.04, 0, 1.12),
    "husband": ("male", 118, 1.02, 0.25, 1.05),
    "baker": ("male", 100, 1.12, 0.45, 1.08),
    "fish": ("male", 108, 1.07, 0.60, 1.02),
    "bride": ("female", 232, 0.97, 0, 1.08),
    "wife": ("female", 192, 1.06, 0, 1.05),
    "kugan": ("female", 262, 0.88, 0, 1.08),  # a boy of fifteen or so
}
FILES = {"M1": "Sanjaya_170000.pth", "M2": "Roshan_270000.pth", "F1": "Nipunika_210000.pth"}
# Numbers are written in digits on the screen, and must be written as words to be spoken.
SPOKEN = [("1983 ජූලි 24", "එක්දහස් නවසිය අසූතුනේ, ජූලි විසිහතර"), ("1983 ජූලි 25", "එක්දහස් නවසිය අසූතුනේ, ජූලි විසිපහ"),
          ("1984 නොවැම්බර්", "එක්දහස් නවසිය අසූහතරේ, නොවැම්බර්"),
          ("1983 ජූලි", "එක්දහස් නවසිය අසූතුනේ, ජූලි"),
          ("ජූලි 23 වෙනිදා", "ජූලි විසිතුන්වෙනිදා")]
CAPTIONS = ["m01.n03", "m01.n06", "m01.n10", "m02.l01", "m02.l02", "m02.l03", "m02.r01", "m02.r02", "m02.r03", "m02.r04", "m02.n05", "m02.n06", "m03.n02", "m03.n03"]
# An action of the player, not something that is said. The title is only shown.
SILENT = {"m01.c08", "m01.title", "m02.title", "m03.title"}
# Lines for which another take was clearer than take 7, judged by a speech recogniser.
TAKES = {
    "m01.c01": 1, "m01.c02": 1, "m01.c03": 1, "m01.c04": 1, "m01.c05": 1, "m01.c06": 1, "m01.c07": 1,
    "m01.d01": 1, "m01.d02": 2, "m01.d03": 1, "m01.d04": 1, "m01.d05": 4, "m01.d06": 4, "m01.d07": 3,
    "m01.d08": 2, "m01.d09": 1, "m01.d10": 1, "m01.d11": 3, "m01.d12": 2, "m01.d13": 1, "m01.d14": 1,
    "m01.d15": 1, "m01.d16": 1, "m01.d17": 1, "m01.d18": 1, "m01.d19": 1, "m01.d20": 1, "m01.d21": 2,
    "m01.d22": 2, "m01.d23": 1, "m01.d24": 1, "m01.d25": 2, "m01.d26": 1, "m01.d27": 4, "m01.d28": 1,
    "m01.d29": 1, "m01.i01": 3, "m01.i02": 2, "m01.i03": 3, "m01.i04": 1, "m01.i05": 3, "m01.i06": 4,
    "m01.n01": 1, "m01.n02": 7, "m01.n03": 3, "m01.n04": 1, "m01.n05": 7, "m01.n06": 4, "m01.n07": 2,
    "m01.n08": 3, "m01.n09": 3, "m01.n10": 1, "m02.c03": 1, "m02.c04": 1, "m02.c05": 3, "m02.c06": 7,
    "m02.c07": 1, "m02.c08": 3, "m02.d02": 1, "m02.d03": 1, "m02.d04": 1, "m02.d08": 1, "m02.d09": 3,
    "m02.d10": 1, "m02.d11": 2, "m02.d12": 1, "m02.d18": 1, "m02.d19": 1, "m02.d20": 1, "m02.d21": 1,
    "m02.d22": 2, "m02.d24": 4, "m02.i01": 1, "m02.i02": 1, "m02.i03": 4, "m02.i04": 1, "m02.i05": 5,
    "m02.i06": 1, "m02.l01": 2, "m02.l02": 3, "m02.l03": 6, "m02.n01": 3, "m02.n02": 5, "m02.n03": 2,
    "m02.n04": 1, "m02.n05": 4, "m02.n06": 2, "m02.n07": 1, "m02.r01": 5, "m02.r02": 5, "m02.r03": 4,
    "m02.r04": 2, "m03.c01": 1, "m03.c02": 5, "m03.c03": 4, "m03.c05": 1, "m03.c06": 1, "m03.c07": 1,
    "m03.c08": 1, "m03.d02": 2, "m03.d03": 1, "m03.d04": 1, "m03.d05": 1, "m03.d07": 1, "m03.d08": 1,
    "m03.d10": 1, "m03.d11": 1, "m03.d14": 1, "m03.d15": 1, "m03.d17": 1, "m03.d18": 5, "m03.d19": 1,
    "m03.d20": 1, "m03.d21": 1, "m03.d22": 1, "m03.d24": 2, "m03.d26": 4, "m03.d27": 2, "m03.d28": 4,
    "m03.d29": 1, "m03.i01": 1, "m03.i02": 2, "m03.i03": 5, "m03.i04": 5, "m03.i05": 1, "m03.i06": 2,
    "m03.n01": 2, "m03.n02": 1, "m03.n03": 4, "p01.c01": 1, "p01.c02": 1, "p01.d01": 2, "p01.d02": 5, "p01.d03": 4,
    "p01.d04": 1, "p01.d05": 3,
}

LETTERS = dict(zip("ඛඨඝඡඣඦඪඬථධඵභඹඳඟඥකගචජඤටඩණතදනපබමයරලවශෂසහළෆ",
                   "kh ṭh gh ch jh ñj ḍh ṇḍ th dh ph bh mb ṉd ṉg gn k g c j ñ ṭ ḍ ṇ t d n p b m y r l v ś ş s h ḷ f".split()))
SIGNS = dict(zip("්ාැෑිීුූෙේෛොෝෞෘෲ", ["", "ā", "æ", "ǣ", "i", "ī", "u", "ū", "e", "ē", "ai", "o", "ō", "au", "ṛ", "ṝ"]))
VOWELS = dict(zip("අආඇඈඉඊඋඌඍඑඒඓඔඕඖංඃ", ["a", "ā", "æ", "ǣ", "i", "ī", "u", "ū", "ṛ", "e", "ē", "ai", "o", "ō", "au", "ṁ", "ḥ"]))


def roman(text):
    """The letters the voice models were taught with."""
    for shown, said in SPOKEN:
        text = text.replace(shown, said)
    text, out, i = text.replace("\u200d", ""), "", 0
    while i < len(text):
        c = text[i]
        if c in LETTERS:
            sign = text[i + 1] if i + 1 < len(text) and text[i + 1] in SIGNS else None
            out += LETTERS[c] + (SIGNS[sign] if sign else "a")
            i += 1 if sign else 0
        else:
            out += VOWELS.get(c, c)
        i += 1
    bad = set(re.findall(r"[^ !'(),\-.:;=?a-zæñāēīōśşūǣḍḥḷṁṅṇṉṛṝṭ]", out))
    if bad:
        raise SystemExit(f"Cannot be spoken: {bad} in {text}")
    return out


def lines(language="si"):
    """Every line that is said aloud in a language, with its speaker."""
    found = {}
    for file in sorted((ROOT / "content" / "prototype").glob("*.json")):
        mission = json.loads(file.read_text("utf-8"))
        for talk in mission["Dialogues"]:
            for node in talk["Nodes"]:
                spoken = node.get("Spoken", "si")
                if spoken == language:
                    found[node["Key"]] = node["Speaker"]
                for choice in node.get("Choices", []):
                    if choice.get("Spoken", spoken) == language:
                        found[choice["Key"]] = mission.get("Hero", "nimal")
    if language == "si":
        found.update({key: "" for key in CAPTIONS})
    return {k: v for k, v in found.items() if k not in SILENT}


def shape(wave, pitch, size, rough):
    """Gives a voice another pitch, body and roughness. The words and their melody stay the same."""
    wave = wave.astype(np.float64)
    f0, when = pyworld.harvest(wave, RATE, f0_floor=60, f0_ceil=420)
    envelope, breath = pyworld.cheaptrick(wave, f0, when, RATE), pyworld.d4c(wave, f0, when, RATE)
    voiced = f0 > 0
    middle = np.exp(np.mean(np.log(f0[voiced])))
    # Men in this game speak with a flatter melody than the readers of the voice models.
    f0[voiced] = pitch * (f0[voiced] / middle) ** (0.85 if rough else 1)
    bins = np.arange(envelope.shape[1])
    envelope = np.array([np.exp(np.interp(bins * size, bins, np.log(e))) for e in envelope])
    if rough:
        # A hoarse voice has uneven beats and more breath between them.
        rng = np.random.default_rng(3)
        f0[voiced] *= 1 + 0.022 * rough * rng.standard_normal(voiced.sum())
        low = np.clip(bins * RATE / 2 / bins[-1] / 5000, 0, 1)
        breath = np.clip(breath + 0.30 * rough * low * (1 - breath), 0, 1)
    out = pyworld.synthesize(f0, np.ascontiguousarray(envelope), breath, RATE)
    if rough:
        # Every second beat of the voice is weaker, as in a throat that has shouted a lot.
        beat = np.cumsum(np.interp(np.arange(len(out)) / RATE, when, f0)) / RATE
        out *= 1 + 0.34 * rough * np.cos(np.pi * beat)
        out = np.tanh(out * 2.2 / np.abs(out).max())
        # A little more chest.
        chest = np.fft.rfft(out)
        hz = np.fft.rfftfreq(len(out), 1 / RATE)
        chest *= 1 + 0.5 * np.exp(-((hz - 190) / 130) ** 2) - 0.25 * np.clip((hz - 5000) / 3000, 0, 1)
        out = np.fft.irfft(chest * (hz > 55), len(out))
    return out


def finish(wave):
    """Cuts silence at both ends and brings every line to the same loudness."""
    size = 256
    level = np.array([np.sqrt(np.mean(wave[i:i + size] ** 2)) for i in range(0, len(wave) - size, size)])
    loud = np.where(level > level.max() * 0.03)[0]
    wave = wave[max(0, loud[0] * size - 900):loud[-1] * size + 3000].copy()
    speech = level[level > level.max() * 0.15]
    wave *= 0.11 / np.sqrt(np.mean(speech ** 2))
    wave = np.tanh(wave * 1.1) / 1.1
    wave[:200] *= np.linspace(0, 1, 200)
    wave[-1200:] *= np.linspace(1, 0, 1200)
    return wave.astype(np.float32)


class Speakers:
    """Opens each voice model once, when it is first needed."""

    def __init__(self, folder):
        self.folder, self.open = Path(folder), {}

    def model(self, name):
        if name not in self.open:
            from TTS.tts.configs.vits_config import VitsConfig
            from TTS.tts.models.vits import Vits
            # weights_only: a file from the internet may bring numbers, but never code.
            state = torch.load(self.folder / name / FILES[name], map_location="cpu", weights_only=True)
            config = VitsConfig()
            config.load_json(str(next((self.folder / name).glob("*_config.json"))))
            model = Vits.init_from_config(config)
            missing = model.load_state_dict(state["model"], strict=False).missing_keys
            if missing:
                raise SystemExit(f"{name} is not complete: {missing[:5]}")
            self.open[name] = model.eval()
        return self.open[name]

    def say(self, text, speaker, take=7):
        """Every take is a little different. The same number always gives the same take."""
        name, pitch, size, rough, pace = CAST[speaker]
        return finish(shape(self.read(text, name, pace, take), pitch, size, rough))

    def tamil(self):
        if "ta" not in self.open:
            from TTS.config import load_config
            from TTS.tts.models import setup_model
            from TTS.vocoder.models import setup_model as setup_vocoder
            made = []
            for part, setup in (("fastpitch", setup_model), ("hifigan", setup_vocoder)):
                folder = self.folder / "ta" / part
                config = load_config(str(folder / "config.json"))
                if part == "fastpitch":
                    config.speakers_file = config.model_args.speakers_file = str(folder / "speakers.pth")
                    config.d_vector_file = None
                model = setup(config)
                state = torch.load(folder / "best_model.pth", map_location="cpu", weights_only=True)["model"]
                model.load_state_dict(state)
                model.eval()
                if part == "hifigan":
                    model.model_g.remove_weight_norm()
                made.append(model)
            self.open["ta"] = made
        return self.open["ta"]

    def say_tamil(self, text, speaker):
        """The Tamil model has no chance in it, so a line has only one take. Arul keeps his body and pitch."""
        name, pitch, size, rough, pace = CAST[speaker]
        model, vocoder = self.tamil()
        model.length_scale = pace
        # The model knows no marks inside a sentence but these.
        ids = torch.tensor([model.tokenizer.text_to_ids(text)])
        who = torch.tensor([model.speaker_manager.name_to_id["female" if name in ("female", "F1") else "male"]])
        with torch.no_grad():
            mel = model.inference(ids, aux_input={"d_vectors": None, "speaker_ids": who})["model_outputs"]
            wave = vocoder.inference(mel.transpose(1, 2)).squeeze().numpy()
        return finish(shape(wave, pitch, size, rough))

    def read(self, text, name, pace, take):
        """The voice model as it is, before it becomes a character."""
        model = self.model(name)
        model.length_scale = pace
        # Little chance in the voice gives clear words.
        model.inference_noise_scale, model.inference_noise_scale_dp = 0.4, 0.5
        torch.manual_seed(take)
        ids = torch.tensor([model.tokenizer.text_to_ids(roman(text))])
        with torch.no_grad():
            return model.inference(ids)["model_outputs"].squeeze().numpy()


def main():
    speakers, target, only = Speakers(sys.argv[1]), Path(sys.argv[2]), sys.argv[3:]
    target.mkdir(parents=True, exist_ok=True)
    for language in ("si", "ta"):
        texts = json.loads((ROOT / f"content/localization/{language}.json").read_text("utf-8"))["entries"]
        for key, speaker in lines(language).items():
            if only and key not in only and CAST[speaker][0] not in only and language not in only:
                continue
            text = texts[key]["text"]
            wave = speakers.say(text, speaker, TAKES.get(key, 7)) if language == "si" else speakers.say_tamil(text, speaker)
            save(target, key, speaker, wave)


def save(target, key, speaker, wave):
    soundfile.write(target / f"{key}.ogg", wave, RATE, format="OGG", subtype="VORBIS")
    print(f"{key} {speaker or 'narrator'} {len(wave) / RATE:.1f}s", flush=True)


if __name__ == "__main__":
    main()
