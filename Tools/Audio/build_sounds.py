"""
Creates the sounds of the combat. All of them are made by math, there is no recording.

    pip install numpy
    python Tools/Audio/build_sounds.py
"""
import hashlib
import wave
from pathlib import Path

import numpy as np

OUTPUT = Path(__file__).resolve().parents[2] / "Assets/Resources/Combat/Sounds"
RATE = 22050
dice = np.random.default_rng(7)


def time(seconds):
    return np.arange(int(RATE * seconds)) / RATE


def noise(seconds):
    return dice.uniform(-1, 1, int(RATE * seconds))


def fade(seconds, speed):
    return np.exp(-time(seconds) * speed)


def low(sound, cutoff):
    """Take off what is higher than the cutoff, that can change along the sound"""
    alpha = 1 - np.exp(-2 * np.pi * np.broadcast_to(cutoff, sound.shape) / RATE)
    result, last = np.empty_like(sound), 0.0
    for i, value in enumerate(sound):
        last += alpha[i] * (value - last)
        result[i] = last
    return result


def high(sound, cutoff):
    return sound - low(sound, cutoff)


def slide(seconds, start, end, speed=8.0, shape="sine"):
    """Tone that goes from one pitch to the other"""
    pitch = end + (start - end) * fade(seconds, speed)
    phase = np.cumsum(pitch) / RATE
    if shape == "square":
        return np.sign(np.sin(2 * np.pi * phase))
    if shape == "saw":
        return 2 * (phase % 1) - 1
    return np.sin(2 * np.pi * phase)


def mix(*sounds):
    result = np.zeros(max(len(x) for x in sounds))
    for sound in sounds:
        result[:len(sound)] += sound
    return result


def late(sound, seconds):
    return np.concatenate([np.zeros(int(RATE * seconds)), sound])


def bubbles(seconds, amount, start, end):
    """Wet sound"""
    result = np.zeros(int(RATE * seconds))
    for _ in range(amount):
        size = dice.uniform(.02, .07)
        pitch = dice.uniform(start, end)
        drop = slide(size, pitch, pitch * dice.uniform(.4, 1.8), 30) * np.hanning(int(RATE * size))
        place = int(dice.uniform(0, max(.001, seconds - .08)) ** 1.0 * RATE)
        result[place:place + len(drop)] += drop * dice.uniform(.3, 1)
    return result


def voice(seconds, start, end, speed, rough):
    """Throat of a monster"""
    t = time(seconds)
    base = slide(seconds, start, end, speed, "saw") * (1 + rough * np.sin(2 * np.pi * 31 * t))
    body = low(base + noise(seconds) * .5, 900) + low(base, 300)
    return body * np.sin(np.pi * np.clip(t / seconds, 0, 1)) ** .6


def notes(pitches, size, shape="square"):
    return mix(*[late(slide(size * 1.8, p, p, 1, shape) * fade(size * 1.8, 9), i * size) for i, p in enumerate(pitches)])


SOUNDS = {
    # Weapons
    "pulsar": lambda: mix(slide(.16, 1500, 240, 26, "square") * fade(.16, 24) * .6, high(noise(.05), 2500) * fade(.05, 60) * .5),
    "saw": lambda: low(slide(.13, 110, 150, 6, "saw") + noise(.13) * .7, 2400) * np.hanning(int(RATE * .13)) ** .3,
    "grinder": lambda: mix(low(noise(.5), 200 + 5000 * fade(.5, 22)) * fade(.5, 9) * 1.6, slide(.3, 170, 45, 16) * fade(.3, 11), late(high(noise(.04), 2000) * .25, .32), late(high(noise(.04), 1500) * .3, .42)),
    "shredder": lambda: mix(low(noise(.12), 400 + 6000 * fade(.12, 40)) * fade(.12, 30) * 1.3, slide(.08, 260, 90, 40) * fade(.08, 30)),
    "boomer": lambda: mix(slide(.3, 340, 70, 14) * fade(.3, 12), low(noise(.25), 900) * fade(.25, 16)),
    "forge": lambda: low(noise(.22), 1100) * np.hanning(int(RATE * .22)) ** .5 * 2,
    "lance": lambda: mix(slide(.9, 2400, 60, 7, "saw") * fade(.9, 5) * .5, slide(.7, 90, 40, 5) * fade(.7, 5), high(noise(.4), 3000) * fade(.4, 9) * .5),
    "empty": lambda: high(noise(.05), 1800) * fade(.05, 90),
    # Bodies
    "hit": lambda: mix(low(noise(.09), 1300) * fade(.09, 45), bubbles(.12, 3, 300, 700) * .4),
    "splat": lambda: mix(low(noise(.18), 300 + 2500 * fade(.18, 30)) * fade(.18, 22), bubbles(.24, 7, 200, 900) * .5),
    "gib": lambda: mix(low(noise(.4), 200 + 3500 * fade(.4, 18)) * fade(.4, 11) * 1.4, bubbles(.55, 22, 120, 800) * .55, slide(.2, 130, 45, 18) * fade(.2, 15), late(high(noise(.03), 2200) * fade(.03, 80) * .8, .05)),
    "burst": lambda: mix(slide(.35, 95, 38, 9) * fade(.35, 9), bubbles(.8, 40, 140, 1100) * .5, low(noise(.5), 1600) * fade(.5, 10)),
    "bite": lambda: mix(high(noise(.04), 1500) * fade(.04, 70), late(low(noise(.09), 1200) * fade(.09, 40), .05)),
    "scream": lambda: voice(.42, 900, 260, 5, .7),
    "growl": lambda: voice(.4, 190, 120, 6, .8),
    "roar": lambda: mix(voice(1.1, 130, 58, 3, .9) * 1.2, low(noise(1.1), 500) * np.hanning(int(RATE * 1.1)) * .8),
    "spit": lambda: mix(low(noise(.25), 2200) * np.hanning(int(RATE * .25)), bubbles(.25, 9, 300, 1200) * .5),
    "sting": lambda: slide(.14, 900, 2200, 18, "saw") * fade(.14, 22) * .6,
    # World
    "explosion": lambda: mix(low(noise(1.2), 90 + 3500 * fade(1.2, 9)) * fade(1.2, 4) * 2.2, slide(.7, 110, 28, 7) * fade(.7, 5) * 1.3),
    "slam": lambda: mix(slide(.5, 120, 30, 10) * fade(.5, 7) * 1.4, low(noise(.4), 700) * fade(.4, 10)),
    "metal": lambda: mix(*[slide(.4, p, p, 1) * fade(.4, 12) * .4 for p in (612, 1340, 2215, 3120)], high(noise(.03), 2000) * fade(.03, 60)),
    # Player
    "hurt": lambda: mix(voice(.24, 330, 170, 9, .2), low(noise(.08), 1400) * fade(.08, 40)),
    "dash": lambda: high(low(noise(.22), 2600), 500) * np.hanning(int(RATE * .22)),
    "pickup": lambda: notes((660, 990), .06),
    "unlock": lambda: notes((440, 554, 659, 880, 1109), .09),
    "victory": lambda: notes((392, 494, 587, 784), .13),
    "horn": lambda: low(sum(slide(1.5, p, p * .98, 2, "saw") for p in (73, 110, 147)), 700) * np.hanning(int(RATE * 1.5)) ** .5,
}


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    for name, create in SOUNDS.items():
        sound = create()
        end = min(200, len(sound))
        sound[-end:] *= np.linspace(1, 0, end)
        sound = np.tanh(sound / np.abs(sound).max() * 1.6) * .92
        with wave.open(str(OUTPUT / f"{name}.wav"), "wb") as file:
            file.setnchannels(1)
            file.setsampwidth(2)
            file.setframerate(RATE)
            file.writeframes((sound * 32767).astype("<i2").tobytes())

        meta = OUTPUT / f"{name}.wav.meta"
        if not meta.exists():
            guid = hashlib.md5(f"nebula-combat/{name}.wav".encode()).hexdigest()
            meta.write_text(f"fileFormatVersion: 2\nguid: {guid}\nAudioImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")


if __name__ == "__main__":
    main()
