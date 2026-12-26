"""Soft, round sound effects and natural ambience beds (CPU only).

  python3 asset_work/scripts/build_audio_soft.py [name ...]

Layers the recordings in asset_work/audio_src (see CREDITS.md there) into game sounds. Rule for anything that repeats in
a fight: a soft attack, most energy below 2 kHz, and the same loudness for every file, so the volumes in ProjectSetup.cs
compare directly. Names ending in _2 / _3 are variations that AudioService picks from at random.
"""
import os
import sys

import numpy as np
import soundfile as sf
from pedalboard import HighpassFilter, HighShelfFilter, LowpassFilter, Pedalboard, Reverb

from build_audio_hd import AUDIO, ROOT, SR, crossfade_loop, loudness_normalize, peak_safety, write_ogg

SOURCES = os.path.join(ROOT, "asset_work", "audio_src")
SFX_LUFS = -18.0


def load(name, semitones=0.0, trim=False):
    audio, rate = sf.read(os.path.join(SOURCES, name + ".ogg"), always_2d=True, dtype="float32")
    audio = audio.T if audio.shape[1] == 2 else np.repeat(audio.T, 2, axis=0)
    if trim:        # start where the sound really begins, so it lands together with the action
        loud = np.abs(audio).max(axis=0)
        audio = audio[:, max(0, int(np.argmax(loud > loud.max() * 0.25)) - int(0.004 * rate)):]
    step = rate / SR * 2 ** (semitones / 12)
    at = np.arange(0, audio.shape[1] - 1, step)
    return np.stack([np.interp(at, np.arange(audio.shape[1]), ch) for ch in audio]).astype(np.float32)


# name: (seconds, lowpass Hz, attack seconds, [(source, semitones, offset seconds, gain), ...])
DROP, BLOOP, BUBBLE, SWISH = "earshot/drip_drop", "earshot/drip_bloop", "earshot/drip_bubble", "earshot/swish_soft"
KALIMBA, POP = "earshot/pluck_kalimba_soft", "earshot/pop_2"
SFX = {
    # The basic bolt fires about twice a second: a small round "bloop" with a breath of air, no sparkle.
    "SFX_Cast": (0.30, 2200, 0.008, [(DROP, 0, 0, 0.8), (SWISH, 0, 0, 0.25)]),
    "SFX_Cast_2": (0.30, 2200, 0.008, [(DROP, 2, 0, 0.8), (SWISH, 1, 0, 0.25)]),
    "SFX_Cast_3": (0.30, 2200, 0.008, [(BUBBLE, 3, 0, 0.8), (SWISH, -1, 0, 0.25)]),
    # Slimes and bosses shoot lower and darker, so incoming fire is told apart from the hero's own.
    "SFX_EnemyCast": (0.34, 1500, 0.010, [(DROP, -7, 0, 0.8), (SWISH, -5, 0, 0.35)]),
    "SFX_Hit": (0.28, 2600, 0.004, [("cc0/slime_16", 0, 0, 0.8), (POP, -5, 0, 0.35)]),
    "SFX_Hit_2": (0.28, 2600, 0.004, [("cc0/slime_04", -3, 0, 0.8), (POP, -4, 0, 0.35)]),
    "SFX_Hit_3": (0.30, 2600, 0.004, [("cc0/slime_15", -2, 0, 0.7), (POP, -6, 0, 0.35)]),
    "SFX_BoltHit": (0.24, 2400, 0.004, [(POP, 3, 0, 0.8), (BLOOP, 0, 0.01, 0.3)]),
    "SFX_BoltHit_2": (0.24, 2400, 0.004, [(POP, 5, 0, 0.8), (BLOOP, 2, 0.01, 0.3)]),
    "SFX_BoltHit_3": (0.24, 2400, 0.004, [(POP, 1, 0, 0.8), (BLOOP, -2, 0.01, 0.3)]),
    "SFX_EnemyDeath": (0.60, 2600, 0.006, [("cc0/slime_09", -2, 0, 0.8), ("cc0/plop_02", -3, 0.10, 0.5)]),
    "SFX_EnemyDeath_2": (0.60, 2600, 0.006, [("cc0/slime_10", 0, 0, 1.0), ("cc0/plop_02", 0, 0.12, 0.5)]),
    "SFX_RangedHit": (0.40, 2800, 0.004, [("earshot/punch_body", 2, 0, 0.8), (BLOOP, -5, 0, 0.5)]),
    "SFX_PlayerHit": (0.45, 2200, 0.004, [("earshot/punch_body", -2, 0, 0.9), ("earshot/pro_impact_short", 0, 0, 0.5)]),
    "SFX_Splash": (0.45, 2800, 0.004, [("cc0/splash_05", -1, 0, 0.8), (DROP, -3, 0, 0.4)]),
    "SFX_Explode": (0.90, 2600, 0.004, [("earshot/explosion_near", -2, 0, 0.9), ("earshot/pro_impact_short", -3, 0, 0.6)]),
    "SFX_Dash": (0.45, 2400, 0.020, [("earshot/swipe_hand", 0, 0, 0.6), (SWISH, 0, 0, 0.8)]),
    "SFX_Ice": (0.55, 3200, 0.006, [("earshot/ice_cubes", -5, 0, 0.35), (KALIMBA, 12, 0, 0.5), (KALIMBA, 19, 0.05, 0.25)]),
    "SFX_Freeze": (0.40, 3000, 0.008, [("earshot/ice_cubes", -7, 0, 0.35), (KALIMBA, 15, 0, 0.35)]),
    "SFX_Lightning": (1.60, 3200, 0.006, [("earshot/thunder_crack", 0, 0, 1.0)]),
    "SFX_Fire": (0.80, 2800, 0.020, [("cc0/spell_fire_07", 0, 0, 3.0), ("earshot/pro_impact_short", 3, 0.05, 0.4)]),
    "SFX_Arcane": (0.80, 2600, 0.020, [("cc0/magical_3", 0, 0, 1.0), (BLOOP, -3, 0.02, 0.3)]),
    "SFX_Portal": (1.60, 3000, 0.040, [("cc0/magical_1_0", 0, 0, 1.0), ("earshot/bubble_rise", -4, 0.10, 0.2)]),
    # The arena doors: a latch, then heavy wood swinging open; the close is one round thud.
    "SFX_DoorOpen": (1.45, 2800, 0.006, [("cc0/wooded_box_open", -5, 0, 0.5), ("cc0/door_open_2", -4, 0.06, 0.9)]),
    "SFX_DoorClose": (0.80, 2200, 0.004, [("cc0/door_close_4", -4, 0, 0.9), ("cc0/slam_03", -5, 0.03, 0.4)]),
    "SFX_UI": (0.16, 3000, 0.003, [("earshot/fit_pop_lip_pop", 0, 0, 0.8)]),
}

# name: (folder, LUFS, high shelf dB, lowpass Hz, [(source, semitones, gain), ...], [(one-shot, semitones, seconds from start, gain), ...])
BEDS = {
    "SFX_Rain": ("SFX", -23, 0, 8000, [("cc0/rain_loopable_4", -1, 1.0)], []),
    "SFX_Wind": ("SFX", -24, -4, 3500, [("earshot/wind_mountain", -3, 1.0)], []),
    "AMB_Forest": ("Ambience", -27, -4, 5000, [("cc0/Forest_Ambience", 0, 1.0)], []),
    "AMB_Night": ("Ambience", -28, -4, 4500, [("earshot/wind_mountain", -4, 1.0), ("earshot/night_crickets", -7, 0.22)],
                  [("earshot/owl_hoot", -1, 7.0, 0.10), ("earshot/owl_hoot", -3, 25.0, 0.07)]),
    "AMB_Snow": ("Ambience", -26, -4, 3000, [("earshot/wind_mountain", -2, 1.0)], []),
}
BED_SECONDS = 36.0


def build_sfx(name):
    seconds, cutoff, attack, layers = SFX[name]
    n = int(seconds * SR)
    out = np.zeros((2, n), np.float32)
    for source, semitones, offset, gain in layers:
        sound = load(source, semitones, trim=True)
        at = int(offset * SR)
        length = min(sound.shape[1], n - at)
        out[:, at:at + length] += sound[:, :length] * gain
    # Two gentle filters in a row: enough to take the edge off without dulling the body of the sound.
    out = Pedalboard([HighpassFilter(70), LowpassFilter(cutoff), LowpassFilter(cutoff * 1.6), Reverb(room_size=0.2, wet_level=0.07, dry_level=0.95)])(out, SR)
    rise, fall = int(attack * SR), int(min(0.12, seconds * 0.4) * SR)
    out[:, :rise] *= np.sin(np.linspace(0, np.pi / 2, rise)) ** 2
    out[:, -fall:] *= np.cos(np.linspace(0, np.pi / 2, fall)) ** 2
    # The meter needs 0.4 s, so very short sounds are measured with silence after them.
    padded = np.pad(out, ((0, 0), (0, max(0, int(0.45 * SR) - n))))
    out = loudness_normalize(padded, SFX_LUFS)[:, :n]
    write_ogg(peak_safety(out, 0.8), os.path.join(AUDIO, "SFX", name + ".ogg"))


def build_bed(name):
    folder, lufs, shelf, cutoff, layers, shots = BEDS[name]
    n = int((BED_SECONDS + 2.0) * SR)
    out = np.zeros((2, n), np.float32)
    for source, semitones, gain in layers:
        sound = load(source, semitones)
        while sound.shape[1] < n:       # short loops are chained with a crossfade
            f = int(1.5 * SR)
            t = np.linspace(0, np.pi / 2, f)
            joint = sound[:, -f:] * np.cos(t) + sound[:, :f] * np.sin(t)
            sound = np.concatenate([sound[:, :-f], joint, sound[:, f:]], axis=1).astype(np.float32)
        out += sound[:, :n] * gain
    for source, semitones, at, gain in shots:
        sound = load(source, semitones)
        i = int(at * SR)
        out[:, i:i + sound.shape[1]] += sound * gain
    out = Pedalboard([HighpassFilter(90), HighShelfFilter(2500, shelf), LowpassFilter(cutoff)])(out, SR)
    out = peak_safety(loudness_normalize(crossfade_loop(out, 2.0), lufs), 0.8)
    write_ogg(out, os.path.join(AUDIO, folder, name + ".ogg"), quality="3")


if __name__ == "__main__":
    only = set(sys.argv[1:])
    for name in SFX:
        if not only or name in only:
            build_sfx(name)
    for name in BEDS:
        if not only or name in only:
            build_bed(name)
    print("AUDIO_SOFT_OK", flush=True)
