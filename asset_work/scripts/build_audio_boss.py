"""The two boss tracks: MUS_Boss (the fight) and MUS_BossRage (the boss below 30% HP).

  python3 asset_work/scripts/build_audio_boss.py [MUS_Boss|MUS_BossRage]

Written note by note, unlike the generated biome tracks of build_audio_hd.py, whose rendering and mastering it reuses.
Both share one theme: D minor at 150 bpm, then E minor at 180 bpm over guitars, organ and double kick.
"""

import random
import sys
from types import SimpleNamespace

import pretty_midi

import build_audio_hd as hd

NAMES = {"C": 0, "C#": 1, "D": 2, "Eb": 3, "E": 4, "F": 5, "F#": 6, "G": 7, "G#": 8, "A": 9, "Bb": 10, "B": 11}
CHORDS = {"m": (0, 3, 7), "M": (0, 4, 7)}


def pitch(name):
    return NAMES[name[:-1]] + 12 * (int(name[-1]) + 1)


def tune(text):
    """'D4:1 F4:.5 -:1 | ...' -> one [(pitch or None, beats)] list per bar; every bar must fill four beats."""
    bars = []
    for bar in text.split("|"):
        notes = [(None if n == "-" else pitch(n), float(d)) for n, d in (item.split(":") for item in bar.split())]
        assert abs(sum(d for _, d in notes) - 4) < 1e-6, bar
        bars.append(notes)
    return bars


# The theme: eight bars over Dm Dm Bb C | Dm Gm A A.
THEME = tune("D4:1 F4:.5 A4:1.5 G4:.5 F4:.5 | E4:.5 F4:.5 D4:2 A3:1 | F4:1 Bb4:1.5 A4:.5 G4:1 | E4:1 G4:1 C5:1.5 Bb4:.5 |"
             "A4:1.5 F4:.5 D5:2 | Bb4:1 D5:.5 Bb4:.5 G4:2 | A4:1 C#5:1 E5:1.5 D5:.5 | C#5:3 -:1")
THEME_CHORDS = "Dm Dm BbM CM Dm Gm AM AM"
# Wide, singing answer.
SONG = tune("D5:2 F5:2 | E5:2 C5:2 | D5:1.5 E5:.5 F5:2 | A5:3 -:1 | D5:1 F5:1 Bb5:2 | G5:2 E5:2 | A5:2 F5:2 | E5:2 C#5:2")
SONG_CHORDS = "BbM CM Dm Dm BbM CM FM AM"
CLIMB_CHORDS = "Gm Gm Dm Dm EbM EbM AM AM"


class Score:
    def __init__(self, bpm, shift, seed):
        self.pm = pretty_midi.PrettyMIDI(initial_tempo=bpm)
        self.beat = 60.0 / bpm
        self.shift = shift
        self.rnd = random.Random(seed)
        self.parts = {}
        self.bar = 0

    def part(self, name, program, volume, pan=64, drum=False):
        inst = pretty_midi.Instrument(program=program, is_drum=drum, name=name)
        inst.control_changes += [pretty_midi.ControlChange(7, volume, 0.0), pretty_midi.ControlChange(10, pan, 0.0)]
        self.pm.instruments.append(inst)
        self.parts[name] = inst

    def note(self, part, p, beat, length, velocity, gate=0.92):
        inst = self.parts[part]
        start = max(0.0, (self.bar * 4 + beat) * self.beat + self.rnd.uniform(-0.005, 0.005))
        v = int(max(1, min(127, velocity + self.rnd.uniform(-5, 5))))
        p = p if inst.is_drum else p + self.shift
        inst.notes.append(pretty_midi.Note(v, p, start, start + max(0.04, length * self.beat * gate)))

    def melody(self, part, bar, velocity, octave=0):
        beat = 0.0
        for p, d in bar:
            if p is not None:
                self.note(part, p + 12 * octave, beat, d, velocity + (8 if beat % 2 == 0 else 0))
            beat += d

    def chord(self, name):
        return NAMES[name[:-1]], CHORDS[name[-1]]

    def pad(self, part, name, low, velocity, beats=((0, 4),)):
        """Close voicing with every chord tone in the octave above `low`."""
        root, tones = self.chord(name)
        for beat, length in beats:
            for t in tones:
                self.note(part, low + (root + t - low) % 12, beat, length, velocity)

    def ostinato(self, part, name, low, velocity, steps):
        """Sixteenths; `steps` are chord indices (3 = the root an octave up), None = rest. Accents fall 3+3+2."""
        root, tones = self.chord(name)
        base = low + (root - low) % 12
        for i, s in enumerate(steps):
            if s is not None:
                self.note(part, base + (12 if s == 3 else tones[s]), i * 0.25, 0.25, velocity + (18 if i % 8 in (0, 3, 6) else 0), 0.8)

    def drums(self, hits):
        for key, beats, velocity in hits:
            for b in beats:
                self.note("drums", key, b, 0.25, velocity)


KICK, SNARE, HAT, CRASH, CHINA, TOMS = 36, 38, 42, 49, 52, (50, 48, 47, 45, 43, 41)
GALLOP = (0, 0, 3, 0, 0, 2, 0, 0, 0, 0, 3, 0, 0, 2, 1, 2)
TAIKO = (0, 0.75, 1.5, 2, 2.75, 3.5)


def fill(score, start=2.0):
    """Toms rolling down into the next section."""
    count = int((4 - start) * 4)
    for i in range(count):
        score.note("drums", TOMS[min(5, i * 6 // count)], start + i * 0.25, 0.25, 78 + 38 * i / count)


def boss():
    s = Score(150, 0, 7)
    s.part("low", 48, 126, 50)
    s.part("pluck", 45, 122, 78)
    s.part("bass", 34, 104)
    s.part("horns", 60, 94, 54)
    s.part("brass", 61, 100, 72)
    s.part("strings", 48, 108, 80)
    s.part("choir", 52, 92)
    s.part("timpani", 47, 110)
    s.part("taiko", 116, 120)
    s.part("bell", 14, 110)
    s.part("drums", 0, 118, drum=True)

    def engine(chord, power, last=False):
        root, _ = s.chord(chord)
        s.ostinato("low", chord, 38, 62 + 22 * power, GALLOP)
        s.ostinato("pluck", chord, 50, 58 + 20 * power, GALLOP)
        for b in TAIKO:
            s.note("taiko", 38 if b % 2 == 0 else 45, b, 0.5, 74 + 30 * power)
        for i in range(8):
            s.note("bass", 26 + (root - 26) % 12, i * 0.5, 0.5, 74 + 20 * power + (10 if i % 4 == 0 else 0), 0.85)
        if power > 0.4:
            s.drums([(KICK, (0, 1.5, 2, 2.75), 100), (SNARE, (1, 3), 96), (HAT, [i * 0.5 for i in range(8)], 50)])
        if last:
            fill(s)

    # Intro: the engine starts, a bell tolls.
    for i, chord in enumerate("Dm Dm EbM Dm".split()):
        engine(chord, 0.25 + 0.1 * i, i == 3)
        s.note("bell", 62 if i % 2 == 0 else 57, 0, 4, 96)
        s.pad("choir", chord, 50, 60 + 10 * i)
        s.note("timpani", 38, 0, 1, 104)
        s.bar += 1
    # Theme on the horns, then with everybody.
    for turn in range(2):
        for i, chord in enumerate(THEME_CHORDS.split()):
            engine(chord, 0.6 + 0.25 * turn, i == 7)
            if i % 4 == 0:
                s.drums([(CRASH, (0,), 92)])
            s.melody("horns", THEME[i], 100)
            if turn:
                s.melody("brass", THEME[i], 90)
                s.melody("strings", THEME[i], 92, 1)
            s.pad("choir", chord, 55, 62 + 16 * turn)
            s.bar += 1
    # Answer: strings sing over half-time drums.
    for i, chord in enumerate(SONG_CHORDS.split()):
        root, _ = s.chord(chord)
        s.melody("strings", SONG[i], 100)
        s.melody("horns", SONG[i], 78, -1)
        s.pad("choir", chord, 53, 84)
        s.ostinato("pluck", chord, 50, 66, (0, 1, 2, 3) * 4)
        s.note("bass", 26 + (root - 26) % 12, 0, 2, 96)
        s.note("bass", 26 + (root - 26) % 12, 2, 2, 88)
        s.note("timpani", 38 + (root - 38) % 12, 0, 1, 108)
        s.drums([(KICK, (0, 0.75, 2.5), 100), (SNARE, (2,), 104), (HAT, range(4), 48)] + ([(CRASH, (0,), 88)] if i % 4 == 0 else []))
        for b in (0, 1.5, 3, 3.5):
            s.note("taiko", 38, b, 0.5, 96)
        if i == 7:
            fill(s)
        s.bar += 1
    # Climb: brass stabs, strings run up after them.
    for i, chord in enumerate(CLIMB_CHORDS.split()):
        engine(chord, 0.75 + 0.03 * i, i in (3, 7))
        root, tones = s.chord(chord)
        s.pad("brass", chord, 55 + (i // 2) * 2, 106, ((0, 0.5), (0.75, 0.5), (1.5, 0.5)))
        s.pad("horns", chord, 48, 96, ((0, 0.5), (0.75, 0.5), (1.5, 0.5)))
        run = [62 + (root + t - 62) % 12 + 12 * o for o in (0, 1) for t in tones]
        for k, p in enumerate(sorted(run) + [max(run)] * 2):
            s.note("strings", p, 2 + k * 0.25, 0.25, 84 + 3 * k)
        s.pad("choir", chord, 55 + (i // 4) * 5, 76 + 3 * i)
        if i % 4 == 0:
            s.drums([(CRASH, (0,), 96)])
        s.bar += 1
    # Turnaround: unison riff, back to the start.
    for i, chord in enumerate("Dm BbM Gm AM".split()):
        engine(chord, 0.9, i == 3)
        for part, octave in (("horns", 0), ("brass", 0), ("strings", 1)):
            s.melody(part, THEME[0] if i % 2 == 0 else tune("A4:.5 -:.5 A4:.5 -:.5 Bb4:1 A4:1")[0] if i == 1 else THEME[7], 98, octave)
        s.pad("choir", chord, 57, 88)
        s.bar += 1
    return s, SimpleNamespace(reverb=0.6, wet=0.2, lufs=-15.0)


def rage():
    s = Score(180, 2, 13)
    s.part("chug", 30, 114, 34)
    s.part("chug2", 29, 106, 94)
    s.part("bass", 34, 108)
    s.part("low", 48, 98, 46)
    s.part("organ", 19, 82)
    s.part("choir", 52, 108)
    s.part("brass", 61, 110, 70)
    s.part("trombone", 57, 104, 54)
    s.part("strings", 48, 112, 82)
    s.part("timpani", 47, 108)
    s.part("taiko", 116, 104)
    s.part("bell", 14, 112)
    s.part("drums", 0, 106, drum=True)

    def riff(chord, power, chug=(0, 0.25, 0.5, 1, 1.25, 1.5, 2, 2.25, 2.5, 2.75, 3, 3.5)):
        """Palm-muted fifths, the bass with them."""
        root, _ = s.chord(chord)
        low = 38 + (root - 38) % 12
        for b in chug:
            accent = b in (0, 1, 2, 3)
            for part in ("chug", "chug2"):
                s.note(part, low, b, 0.25, 78 + 24 * power * accent, 0.7)
                s.note(part, low + 7, b, 0.25, 72 + 24 * power * accent, 0.7)
            s.note("bass", low - 12, b, 0.25, 92 + 14 * accent, 0.85)

    def beat(double, last=False, crash=False):
        kicks = [i * 0.25 for i in range(16)] if double else (0, 0.5, 0.75, 1.5, 2, 2.5, 2.75, 3.5)
        s.drums([(KICK, kicks, 92 if double else 104), (SNARE, (1, 3), 112), (HAT, [i * 0.5 for i in range(8)], 54)])
        if crash:
            s.drums([(CRASH, (0,), 100)])
        for b in (0, 1.5, 3):
            s.note("taiko", 38, b, 0.5, 104)
        if last:
            fill(s)

    # Four bars of alarm: it opens at full strength, the cutscene is over in two seconds.
    for i, chord in enumerate("Dm EbM Dm EbM".split()):
        riff(chord, 1)
        beat(i > 1, i == 3, True)
        s.ostinato("strings", chord, 74, 82 + 4 * i, (0, 0, 1, 1) * 4)
        s.pad("choir", chord, 57, 100, ((0, 1.5), (1.5, 1.5), (3, 1)))
        s.pad("trombone", chord, 48, 100, ((0, 0.5), (1.5, 0.5), (3, 0.5)))
        s.note("bell", 62, 0, 4, 108)
        s.note("timpani", 38, 0, 1, 112)
        s.bar += 1
    # Theme, twice: brass and choir, then an octave up with organ and running strings.
    for turn in range(2):
        for i, chord in enumerate(THEME_CHORDS.split()):
            riff(chord, 1)
            beat(turn == 1, i == 7, i % 4 == 0)
            s.melody("brass", THEME[i], 108)
            s.melody("trombone", THEME[i], 100)
            s.pad("choir", chord, 57, 88 + 10 * turn, ((0, 2), (2, 2)))
            s.ostinato("low", chord, 50, 78, GALLOP)
            if turn:
                s.melody("strings", THEME[i], 104, 1)
                s.pad("organ", chord, 60, 86)
            s.bar += 1
        if turn == 0:
            # Strings tear through the chords between the two themes.
            for i, chord in enumerate(CLIMB_CHORDS.split()):
                riff(chord, 0.8)
                beat(True, i == 7, i % 2 == 0)
                s.ostinato("strings", chord, 62 + (i // 2) * 2, 92 + 2 * i, (0, 1, 2, 3, 2, 1, 2, 3) * 2)
                s.pad("brass", chord, 55, 104, ((0, 0.5), (1.5, 0.5), (3, 0.5)))
                s.pad("choir", chord, 57, 84 + 3 * i)
                s.bar += 1
    # Half-time: the choir and the organ tower over slow, heavy blows.
    for i, chord in enumerate(SONG_CHORDS.split()):
        riff(chord, 1, (0, 0.25, 0.5, 1.5, 1.75, 2, 2.25, 2.5, 3.5, 3.75))
        s.drums([(KICK, (0, 0.25, 0.5, 1.5, 1.75, 2.5, 3.5, 3.75), 106), (SNARE, (2,), 118), (CHINA, range(4), 58)])
        s.melody("choir", SONG[i], 112)
        s.melody("strings", SONG[i], 104)
        s.melody("brass", SONG[i], 92, -1)
        s.pad("organ", chord, 53, 96)
        s.note("bell", 62 + (s.chord(chord)[0] - 62) % 12, 0, 4, 100)
        s.note("timpani", 38 + (s.chord(chord)[0] - 38) % 12, 0, 1, 114)
        for b in (0, 1.5, 2, 3.5):
            s.note("taiko", 38, b, 0.5, 108)
        if i == 7:
            fill(s, 1.0)
        s.bar += 1
    # Eight bars creeping upwards by semitones, faster and faster blows, into the alarm again.
    for i, chord in enumerate("Dm EbM EM FM F#m Gm G#M AM".split()):
        riff(chord, 1)
        beat(True, i in (3, 7), True)
        s.pad("brass", chord, 53 + i, 100 + i, [(b, 0.4) for b in ((0, 1.5, 3) if i < 4 else (0, 1, 2, 3))])
        s.pad("trombone", chord, 46 + i, 98 + i, [(b, 0.4) for b in ((0, 1.5, 3) if i < 4 else (0, 1, 2, 3))])
        s.ostinato("strings", chord, 62 + i, 92 + 2 * i, (0, 3, 2, 3, 1, 3, 2, 3) * 2)
        s.pad("choir", chord, 57 + i, 92 + 3 * i)
        s.bar += 1
    return s, SimpleNamespace(reverb=0.5, wet=0.15, lufs=-14.0)


def main():
    only = set(sys.argv[1:])
    for name, write in (("MUS_Boss", boss), ("MUS_BossRage", rage)):
        if only and name not in only:
            continue
        score, look = write()
        seconds = score.bar * 4 * score.beat
        audio = hd.master_music(hd.render_midi(score.pm, name, seconds + 6.0), look)
        audio = hd.wrap_tail(audio, int(seconds * hd.SR))
        audio = hd.peak_safety(hd.loudness_normalize(audio, look.lufs))
        hd.write_ogg(audio, hd.os.path.join(hd.AUDIO, "Music", name + ".ogg"))
        print(f"MUSIC {name} {seconds:.1f}s bars={score.bar}", flush=True)
    print("AUDIO_BOSS_OK")


if __name__ == "__main__":
    main()
