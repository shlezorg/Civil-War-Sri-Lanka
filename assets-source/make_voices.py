"""Makes the Sinhala voices of the game from the texts in content/localization/si.json.

The speakers are open voice models: SinhalaVITS-TTS M1, M2 and F1 by Dialog Axiata PLC and the
Dialog-UoM Research Lab (MPL-2.0), https://huggingface.co/dialoglk. No real person of the story is imitated.

    python make_voices.py <folder with M1, M2 and F1> <output folder> [key or model ...]

Needs: pip install coqui-tts torch torchaudio soundfile. Run it again after a text has changed.
"""
import json, re, sys
from pathlib import Path

import numpy as np
import soundfile
import torch

ROOT = Path(__file__).resolve().parent.parent
RATE = 22050
# Voice model, steps higher or lower (in half tones), and how slowly they speak.
CAST = {
    "": ("F1", -1.0, 1.10),            # the narrator
    "nimal": ("M2", 1.0, 1.0),
    "asela": ("M1", -1.2, 1.08),
    "ruwan": ("M1", 2.2, 0.98),
    "soldier": ("M2", -2.2, 0.95),
    "yogarani": ("F1", 1.5, 1.0),
}
FILES = {"M1": "Sanjaya_170000.pth", "M2": "Roshan_270000.pth", "F1": "Nipunika_210000.pth"}
# Numbers are written in digits on the screen, and must be written as words to be spoken.
SPOKEN = [("1983 ජූලි 24", "එක්දහස් නවසිය අසූතුනේ, ජූලි විසිහතර"), ("1983 ජූලි", "එක්දහස් නවසිය අසූතුනේ, ජූලි"),
          ("ජූලි 23 වෙනිදා", "ජූලි විසිතුන්වෙනිදා")]
CAPTIONS = ["m01.n03", "m01.n06", "m01.n10"]
# An action of the player, not something that is said. The title is only shown.
SILENT = {"m01.c08", "m01.title"}
# Lines for which another take was clearer than take 7, judged by a speech recogniser.
TAKES = {
    "m01.c01": 1, "m01.c02": 1, "m01.c03": 5, "m01.d04": 1, "m01.d16": 1, "m01.d27": 1,
    "m01.i01": 1, "m01.i05": 2, "m01.n02": 4, "m01.n05": 2, "m01.n08": 3, "p01.d02": 5,
    "p01.d03": 3, "p01.d04": 1,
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


def lines():
    """Every line that is said aloud, with its speaker."""
    found = {}
    for file in sorted((ROOT / "content" / "prototype").glob("*.json")):
        for talk in json.loads(file.read_text("utf-8"))["Dialogues"]:
            for node in talk["Nodes"]:
                found[node["Key"]] = node["Speaker"]
                for choice in node.get("Choices", []):
                    found[choice["Key"]] = "nimal"
    found.update({key: "" for key in CAPTIONS})
    return {k: v for k, v in found.items() if k not in SILENT}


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
        name, steps, pace = CAST[speaker]
        model, ratio = self.model(name), 2 ** (steps / 12)
        model.length_scale = pace * ratio
        model.inference_noise_scale, model.inference_noise_scale_dp = 0.55, 0.6
        torch.manual_seed(take)
        ids = torch.tensor([model.tokenizer.text_to_ids(roman(text))])
        with torch.no_grad():
            wave = model.inference(ids)["model_outputs"].squeeze().numpy()
        # Playing it faster or slower changes the voice, and the pace above makes up for the time.
        return finish(np.interp(np.arange(0, len(wave) - 1, ratio), np.arange(len(wave)), wave))


def main():
    speakers, target, only = Speakers(sys.argv[1]), Path(sys.argv[2]), sys.argv[3:]
    target.mkdir(parents=True, exist_ok=True)
    texts = json.loads((ROOT / "content/localization/si.json").read_text("utf-8"))["entries"]
    for key, speaker in lines().items():
        if only and key not in only and CAST[speaker][0] not in only:
            continue
        wave = speakers.say(texts[key]["text"], speaker, TAKES.get(key, 7))
        soundfile.write(target / f"{key}.ogg", wave, RATE, format="OGG", subtype="VORBIS")
        print(f"{key} {speaker or 'narrator'} {len(wave) / RATE:.1f}s", flush=True)


if __name__ == "__main__":
    main()
