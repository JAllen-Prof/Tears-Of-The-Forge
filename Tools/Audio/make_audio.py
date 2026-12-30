"""Makes every sound in the game. Nothing is recorded or downloaded, except HornsOfGod (see below).

Run: py Tools/Audio/make_audio.py [name ...]     (needs numpy and scipy)
Names are MenuTheme, GameplayTheme, MorningTheme, CinderWaltz, IntroTheme, Ambient, a loop or any sound effect below. Without names it makes everything.

The menu, gameplay and intro songs are arrangements of the one THEME. MorningTheme ("Embers of the Morning") has a
melody of its own, composed by the developer, and so has CinderWaltz. HornsOfGod.wav is a recording from the developer and
not made here: only its loudness was set to -21 LUFS, like the other songs. The instruments come from the roblox-reels plugin (MIT, see
roblox_reels/LICENSE). Sound effects with a pitch use notes of D minor, so they fit the music.
"""
import sys
from pathlib import Path

import numpy as np
from scipy.io import wavfile

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / "roblox_reels"))
import instruments as I  # noqa: E402
import sfx_gen as G  # noqa: E402
from dsp import (SR, bp, colored, dbg, fades, hp, integrated, lp, make_ir, modal, momentary_max, ns, pan,  # noqa: E402
                 phase, rng, smooth_noise, st, true_peak, tt)

OUT = HERE.parents[1] / "Assets" / "Resources" / "Audio"

# ---------------------------------------------------------------- the theme: 16 bars of 4/4 in D minor
# (bar, beat, length in beats, midi note)
THEME = [
    (0, 0, 1.5, 62), (0, 1.5, .5, 69), (0, 2, 1, 67), (0, 3, 1, 65),
    (1, 0, 2, 65), (1, 2, 1, 62), (1, 3, 1, 65),
    (2, 0, 1.5, 69), (2, 1.5, .5, 72), (2, 2, 1, 69), (2, 3, 1, 65),
    (3, 0, 3, 67), (3, 3, 1, 64),
    (4, 0, 1.5, 62), (4, 1.5, .5, 69), (4, 2, 1, 74), (4, 3, 1, 72),
    (5, 0, 1.5, 70), (5, 1.5, .5, 69), (5, 2, 2, 67),
    (6, 0, 1, 69), (6, 1, 1, 67), (6, 2, 1, 64), (6, 3, 1, 61),
    (7, 0, 4, 62),
    (8, 0, 2, 74), (8, 2, 1, 72), (8, 3, 1, 70),
    (9, 0, 2, 72), (9, 2, 2, 76),
    (10, 0, 1.5, 72), (10, 1.5, .5, 71), (10, 2, 2, 69),
    (11, 0, 3, 65), (11, 3, 1, 69),
    (12, 0, 2, 70), (12, 2, 1, 69), (12, 3, 1, 67),
    (13, 0, 1.5, 65), (13, 1.5, .5, 67), (13, 2, 2, 70),
    (14, 0, 2, 69), (14, 2, 2, 64),
    (15, 0, 4, 61),
]
CHORDS = "Dm Bb F C Dm Gm A Dm Bb C Am Dm Gm Bb A A".split()
# bass note, then the chord
NOTES = {
    "Dm": (38, [57, 62, 65]), "Bb": (34, [58, 62, 65]), "F": (41, [57, 60, 65]), "C": (36, [55, 60, 64]),
    "Gm": (43, [55, 58, 62]), "A": (33, [57, 61, 64]), "Am": (33, [57, 60, 64]),
}


# "Embers of the Morning": 8 bars, written by the developer in FL Studio as "The Morning". (beat, length in beats, midi note)
MORNING = [
    (0, 1, 69), (1, 2, 74), (3, 1, 76), (4, 2, 77), (6, 1, 76), (7, 1, 74), (8, 3, 72), (11, 1, 69),
    (12, 2, 76), (14, 1, 74), (15, 1, 72), (16, 1, 69), (17, 2, 74), (19, 1, 76), (20, 1, 77), (21, 1, 79),
    (22, 2, 82), (24, 1, 81), (25, 2, 79), (27, 1, 74), (28, 2, 76), (30, 2, 73),
]
# for each bar: the held chord, then the lower chord that pulses on every beat
MORNING_CHORDS = [
    ([57, 62, 65], [50, 57, 62]), ([58, 62, 65], [46, 53, 58]), ([57, 60, 65], [53, 57, 60]), ([55, 60, 64], [48, 55, 60]),
    ([57, 62, 64], [50, 57, 62]), ([58, 62, 65], [46, 53, 58]), ([58, 62, 67], [43, 50, 55]), ([57, 61, 64], [45, 52, 57]),
]


# "Cinder Waltz": two parts of 16 bars of 3/4. (bar, beat, length in beats, midi note)
WALTZ_A = [
    (0, 0, 2, 69), (0, 2, 1, 74), (1, 0, 2, 77), (1, 2, 1, 76), (2, 0, 2, 74), (2, 2, 1, 70), (3, 0, 3, 67),
    (4, 0, 2, 67), (4, 2, 1, 72), (5, 0, 2, 76), (5, 2, 1, 74), (6, 0, 2, 72), (6, 2, 1, 69), (7, 0, 3, 65),
    (8, 0, 1, 65), (8, 1, 1, 70), (8, 2, 1, 74), (9, 0, 2, 77), (9, 2, 1, 74), (10, 0, 1, 67), (10, 1, 1, 70), (10, 2, 1, 74),
    (11, 0, 2, 79), (11, 2, 1, 77), (12, 0, 2, 76), (12, 2, 1, 73), (13, 0, 1, 69), (13, 1, 1, 73), (13, 2, 1, 76),
    (14, 0, 3, 74), (15, 0, 2, 69), (15, 2, 1, 73),
]
WALTZ_B = [
    (0, 0, 1.5, 72), (0, 1.5, .5, 74), (0, 2, 1, 76), (1, 0, 3, 77), (2, 0, 1.5, 76), (2, 1.5, .5, 74), (2, 2, 1, 72), (3, 0, 3, 67),
    (4, 0, 1.5, 69), (4, 1.5, .5, 72), (4, 2, 1, 74), (5, 0, 3, 77), (6, 0, 1.5, 76), (6, 1.5, .5, 74), (6, 2, 1, 72), (7, 0, 3, 69),
    (8, 0, 2, 74), (8, 2, 1, 77), (9, 0, 2, 82), (9, 2, 1, 81), (10, 0, 2, 81), (10, 2, 1, 77), (11, 0, 3, 72),
    (12, 0, 2, 70), (12, 2, 1, 74), (13, 0, 2, 79), (13, 2, 1, 77), (14, 0, 2, 76), (14, 2, 1, 73), (15, 0, 3, 69),
]
WALTZ_A_CHORDS = "Dm Dm Gm Gm C C F F Bb Bb Gm Gm A A Dm A".split()
WALTZ_B_CHORDS = "F F C C Dm Dm Am Am Bb Bb F F Gm Gm A A".split()


def anvil(r, vel=0.6, f=1046.5):
    """a hammer on an anvil: bright, inharmonic and short"""
    y = modal(1.6, [(f, .7, .45), (f * 1.51, .5, .3), (f * 2.63, .5, .2), (f * 4.1, .3, .1), (f * 6.2, .2, .05)], r)
    t = tt(1.6)
    y += hp(r.standard_normal(len(t)), 3000) * np.exp(-t / .002) * .5
    return fades(y * vel, .0005, .1)


def strings(f, dur, vel, r, rel=.28, players=4, top=9000):
    """a small bowed section in stereo: slow attack, and vibrato that starts once the note is held"""
    n = ns(dur + rel)
    t = np.arange(n) / SR
    env = np.minimum(1, t / .11) ** 1.3 * (.82 + .18 * np.sin(np.pi * np.clip(t / dur, 0, 1)))
    env[ns(dur):] *= np.linspace(1, 0, n - ns(dur)) ** 2
    out = np.zeros((2, n))
    for i in range(players):
        depth = r.uniform(9, 14) * np.clip((t - .18) / .35, 0, 1)
        cents = (r.uniform(-6, 6) - 14 * np.exp(-t / .04) + 3 * smooth_noise(n, r, 2)
                 + depth * np.sin(2 * np.pi * r.uniform(4.7, 5.5) * t + r.uniform(0, 6.28)))
        ph = phase(f * 2 ** (cents / 1200))
        y = np.zeros(n)
        for k in range(1, int(min(24, top / f)) + 1):
            # the bow gets brighter as the note swells
            y += k ** -.55 / (1 + (k * f / 4200) ** 3) * env ** (1 + .06 * k) * np.sin(k * ph + r.uniform(0, 6.28))
        out += pan(y, -.55 + 1.1 * i / max(1, players - 1))
    bow = bp(r.standard_normal(n), 1800, 6000, 1) * env * .012
    return (out / np.sqrt(players) + bow) * vel


class Song:
    """A seamless loop: anything that rings past the end carries on at the start."""

    def __init__(self, bpm, bars, seed):
        self.beat = 60 / bpm
        self.n = ns(bars * 4 * self.beat)
        self.dry = np.zeros((2, self.n))
        self.send = np.zeros((2, self.n))
        self.r = rng(seed)

    def voice(self):
        return rng(int(self.r.integers(1 << 30)))

    def add(self, x, bar, beat, gain=1.0, p=0.0, send=0.25):
        x = (pan(x, p) if x.ndim == 1 else x) * gain
        start = ns((bar * 4 + beat) * self.beat + (self.r.normal(0, .004) if bar + beat > 0 else 0))
        i = (start + np.arange(x.shape[1])) % self.n
        for ch in range(2):
            np.add.at(self.dry[ch], i, x[ch])
            np.add.at(self.send[ch], i, x[ch] * send)

    def finish(self, lufs, rt60):
        ir = make_ir(rt60, 7, hf=1.4)
        wet = np.stack([np.fft.irfft(np.fft.rfft(self.send[c]) * np.fft.rfft(ir[c], self.n), self.n) for c in range(2)])
        # Filtering the loop twice over and keeping the second pass leaves no step at the seam.
        x = hp(np.tile(self.dry + wet, 2), 28)[:, self.n:]
        x *= dbg(lufs - integrated(x))
        # Round off only the loudest peaks.
        knee, top = .6, .84
        over = np.abs(x) > knee
        x[over] = np.sign(x[over]) * (knee + (top - knee) * np.tanh((np.abs(x[over]) - knee) / (top - knee)))
        return x


def chord_pad(s, bar, name, vel, bars=1, warm=800):
    low, chord = NOTES[name]
    length = bars * 4 * s.beat
    s.add(I.pad([I.m2f(m) for m in [low + 12] + chord], length, vel, s.voice(), att=.7, rel=1.3, warm=warm), bar, 0, send=.4)


def menu_theme():
    """slow and heavy: pads, low drums, distant anvil, the theme on soft horns, then bells on top"""
    s = Song(72, 24, 72)
    form = CHORDS[:2] + ["Gm", "A"] + CHORDS + ["Dm", "Bb", "Gm", "A"]
    for bar, name in enumerate(form):
        low, chord = NOTES[name]
        full = 12 <= bar < 20
        chord_pad(s, bar, name, .32)
        s.add(I.brass(I.m2f(low), 3.4 * s.beat, .35 if full else .28, s.voice(), "soft"), bar, 0, .30, send=.3)
        if bar % 2 == 0 or full:
            s.add(I.timpani(I.m2f(low + 12), .55 if full else .4, s.voice()), bar, 0, .8, send=.4)
        if full:
            s.add(I.timpani(I.m2f(low + 12), .3, s.voice()), bar, 2.5, .8, send=.4)
        if bar % 2 == 1:
            s.add(anvil(s.voice(), .30), bar, 2, .30, .45, send=.9)
        for k in range(8):
            note = (chord + [chord[1] + 12])[[0, 1, 2, 3, 2, 1, 2, 1][k]] + 12
            s.add(I.musicbox(I.m2f(note), .30, s.voice()), bar, k * .5, .22, .5 * np.sin(k), send=.6)
    for bar, beat, length, note in THEME:
        at = bar + 4
        s.add(I.brass(I.m2f(note), length * s.beat * .95, .5, s.voice(), "soft", scoop=-10, rel=.18), at, beat, .36, -.15, .45)
        if bar >= 8:
            s.add(I.brass(I.m2f(note - 12), length * s.beat * .95, .45, s.voice(), "soft", scoop=-10, rel=.18), at, beat, .28, .25, .45)
            s.add(I.glock(I.m2f(note + 12), .35, s.voice()), at, beat, .22, .3, .7)
    return s.finish(-19, 3.2)


def gameplay_theme():
    """lighter and steady, made to sit behind the machines for hours: plucked pattern, soft beat, theme on bells"""
    s = Song(92, 40, 92)
    # intro | theme on bells | breath | theme on horns, bells answering | way back to the start
    form = CHORDS[:4] + CHORDS + ["Dm", "Bb", "F", "C"] + CHORDS[:8] + ["Bb", "C", "Dm", "Dm", "Bb", "C", "A", "A"]
    drums = lambda bar: 4 <= bar < 20 or 24 <= bar < 36
    for bar, name in enumerate(form):
        low, chord = NOTES[name]
        chord_pad(s, bar, name, .20, warm=650)
        bass = low + 12 if low < 36 else low
        for beat, vel in ((0, .7), (1.5, .45), (2.5, .55)) if drums(bar) else ((0, .5),):
            s.add(I.pluck(I.m2f(bass), vel, s.voice(), 1.1, .3), bar, beat, .55, send=.1)
        shape = [0, 2, 1, 3, 2, 1, 3, 2] if bar % 2 == 0 else [0, 1, 2, 3, 1, 2, 3, 1]
        for k, i in enumerate(shape):
            note = (chord + [chord[0] + 12])[i]
            s.add(I.pluck(I.m2f(note), .5 if k % 4 == 0 else .34, s.voice(), .8, .45), bar, k * .5, .30, .35 * (-1) ** k, .3)
        if drums(bar):
            for beat in (0, 2):
                s.add(I.timpani(73.4, .35, s.voice(), 1.0), bar, beat, .55, send=.12)
            for beat in (1, 3):
                s.add(I.brush(.5, s.voice()), bar, beat, .32, .1, .3)
            for k in range(8):
                s.add(I.brush(.16 if k % 2 else .24, s.voice(), .12), bar, k * .5, .30, -.3, .1)
            if bar % 4 == 3:
                s.add(anvil(s.voice(), .22), bar, 3, .22, .5, .8)
    for bar, beat, length, note in THEME:
        s.add(I.vibes(I.m2f(note + 12), .5, s.voice(), 2.0, damp=length * s.beat + .25), bar + 4, beat, .34, .12, .45)
        if bar < 8:
            s.add(I.brass(I.m2f(note), length * s.beat * .95, .42, s.voice(), "soft", scoop=-10, rel=.15), bar + 24, beat, .32, -.15, .4)
            if length >= 1.5:
                s.add(I.vibes(I.m2f(note + 24), .3, s.voice(), 1.6), bar + 24, beat + 1, .2, .35, .6)
    for bar, note in ((32, 74), (33, 76), (34, 77), (36, 74), (37, 72), (38, 73)):
        s.add(I.vibes(I.m2f(note), .45, s.voice(), 3.0), bar, 0, .32, .12, .5)
    return s.finish(-21, 1.9)


def morning_theme():
    """the developer's song: its melody five times over, growing from strings alone to the whole forge and back"""
    s = Song(100.4, 40, 104)
    for bar in range(40):
        part, step = divmod(bar, 8)
        chord, pulse = MORNING_CHORDS[step]
        beating, full = part in (2, 3), part == 3
        if part > 0:
            s.add(I.pad([I.m2f(m) for m in chord], 4 * s.beat, .30, s.voice(), att=.35, rel=.9, warm=950), bar, 0, send=.4)
            s.add(strings(I.m2f(pulse[0]), 3.9 * s.beat, .34 if beating else .22, s.voice(), players=2, top=2200), bar, 0, .30, send=.25)
        elif step >= 4:
            # a first glow under the lonely melody
            s.add(I.pad([I.m2f(m) for m in chord], 4 * s.beat, .07 + .03 * (step - 4), s.voice(), att=.8, rel=.9, warm=600), bar, 0, send=.6)
        if part in (1, 2, 3):
            up = chord + [chord[0] + 12]
            for k, i in enumerate([0, 1, 2, 3, 2, 1, 2, 1]):
                s.add(I.pluck(I.m2f(up[i] + 12), .42 if k % 4 == 0 else .28, s.voice(), .8, .4), bar, k * .5, .22, .45 * (-1) ** k, .4)
        elif part == 4:
            for k, i in enumerate([0, 1, 2, 1]):
                s.add(I.musicbox(I.m2f(chord[i] + 12), .30, s.voice()), bar, k, .24, .4 * (-1) ** k, .6)
        if beating:
            for beat in range(4):
                for m in pulse:
                    s.add(I.pluck(I.m2f(m), .62 if beat == 0 else .46, s.voice(), .75, .35), bar, beat, .34, -.2, .15)
                s.add(I.brush(.22, s.voice(), .12), bar, beat + .5, .30, -.3, .1)
            for beat, vel in ((0, .5), (2, .34)) + (((3.5, .26),) if full else ()):
                s.add(I.timpani(I.m2f(pulse[0]), vel, s.voice(), 1.2), bar, beat, .6, send=.2)
            for beat in (1, 3):
                s.add(I.brush(.5, s.voice()), bar, beat, .30, .15, .3)
            if step % 4 == 3:
                s.add(anvil(s.voice(), .24, 1174.7), bar, 3, .22, .5, .8)
        if full:
            s.add(I.brass(I.m2f(pulse[0]), 3.6 * s.beat, .4, s.voice(), "soft"), bar, 0, .24, .1, .3)
    # a drum roll into the first beat of the pulse
    for k in range(8):
        s.add(I.timpani(I.m2f(45), .08 + .035 * k, s.voice(), 1.0), 15, 2 + k * .25, .5, send=.3)
    for part, gain in enumerate((.40, .40, .43, .46, .38)):
        for beat, length, note in MORNING:
            at, long = part * 8, length * s.beat
            s.add(strings(I.m2f(note), long * .97, .62, s.voice()), at, beat, gain, -.1, .5)
            if part == 3:
                s.add(strings(I.m2f(note - 12), long * .97, .5, s.voice(), players=3), at, beat, .26, send=.4)
                s.add(I.glock(I.m2f(note + 12), .35, s.voice()), at, beat, .16, .3, .7)
            if part == 4 and length >= 2:
                s.add(I.vibes(I.m2f(note + 12), .3, s.voice(), 1.8), at, beat + 1, .20, .35, .7)
    # horns answer in the third and fourth rounds, in the long notes of the melody
    for part in (2, 3):
        for beat, length, note in ((2, 2, 65), (6, 2, 62), (9, 3, 65), (14, 2, 64), (18, 2, 65), (22, 2, 65), (26, 2, 67), (29, 3, 64)):
            s.add(I.brass(I.m2f(note), length * s.beat * .95, .42, s.voice(), "soft", scoop=-10, rel=.2), part * 8, beat,
                  .22 if part == 2 else .30, .3, .45)
    return s.finish(-21, 2.4)


def cinder_waltz():
    """a small dance in 3/4: a music box alone, the strings, then the whole forge turns, and the box is left again"""
    s = Song(112, 48, 316)  # 64 bars of three beats
    add = lambda x, bar, beat, *how, **more: s.add(x, 0, bar * 3 + beat, *how, **more)
    # way in | first part | second part | first part again, full | way out
    form = ["Dm", "Dm", "Bb", "Bb", "Gm", "Gm", "A", "A"] + WALTZ_A_CHORDS + WALTZ_B_CHORDS + WALTZ_A_CHORDS + ["Dm", "Dm", "Bb", "Bb", "Gm", "Gm", "A", "A"]
    for bar, name in enumerate(form):
        low, chord = NOTES[name]
        bass = low + 12 if low < 36 else low
        dancing, full = 8 <= bar < 56, 40 <= bar < 56
        if bar % 2 == 0:
            add(I.pad([I.m2f(m) for m in [bass] + chord], 6 * s.beat, .28 if dancing else .16, s.voice(), att=.5, rel=1.1, warm=850), bar, 0, send=.4)
        add(I.pluck(I.m2f(bass), .7 if dancing else .4, s.voice(), 1.2, .3), bar, 0, .55, send=.12)
        for beat in (1, 2):
            for k, m in enumerate(chord):
                add(I.pluck(I.m2f(m), (.42 if beat == 1 else .34) if dancing else .22, s.voice(), .6, .4), bar, beat, .22, -.3 + .3 * k, .25)
            if dancing:
                add(I.brush(.38 if beat == 1 else .28, s.voice(), .14), bar, beat, .30, .2, .2)
        if dancing:
            add(I.timpani(I.m2f(bass if bass >= 38 else bass + 12), .5 if full else .32, s.voice(), 1.1), bar, 0, .55, send=.2)
        if bar % 4 == 3 and dancing:
            add(anvil(s.voice(), .24, 1174.7), bar, 2, .20, .5, .8)
        if full:
            add(I.brass(I.m2f(bass), 2.6 * s.beat, .4, s.voice(), "soft"), bar, 0, .24, .1, .3)
            for k in range(6):
                add(I.pluck(I.m2f((chord + [chord[0] + 12])[[0, 1, 2, 3, 2, 1][k]] + 12), .3, s.voice(), .7, .45), bar, k * .5, .17, .5 * (-1) ** k, .4)
    # The box plays bits of the tune before and after the dance.
    for start, notes in ((0, WALTZ_A[:7]), (56, WALTZ_A[:7])):
        for bar, beat, length, note in notes:
            add(I.musicbox(I.m2f(note + 12), .42, s.voice()), start + bar, beat, .34, .1, .6)
    for bar, note in ((4, 74), (5, 70), (6, 73), (60, 74), (61, 70), (62, 73), (63, 69)):
        add(I.musicbox(I.m2f(note + 12), .30, s.voice()), bar, 0, .30, -.2, .7)
    for start, notes, gain in ((8, WALTZ_A, .36), (24, WALTZ_B, .42), (40, WALTZ_A, .44)):
        for bar, beat, length, note in notes:
            at, long = start + bar, length * s.beat
            if start == 8:
                add(I.vibes(I.m2f(note + 12), .45, s.voice(), 1.8, damp=long + .25), at, beat, .30, .15, .45)
                add(strings(I.m2f(note), long * .95, .45, s.voice(), players=3), at, beat, gain * .7, -.1, .5)
                continue
            add(strings(I.m2f(note), long * .96, .62, s.voice()), at, beat, gain, -.1, .5)
            if start == 40:
                add(I.brass(I.m2f(note - 12), long * .95, .45, s.voice(), "soft", scoop=-10, rel=.18), at, beat, .28, .25, .4)
                add(I.glock(I.m2f(note + 12), .35, s.voice()), at, beat, .15, .3, .7)
            elif length >= 3:
                # horns answer the long notes
                add(I.brass(I.m2f(note - 12), 1.8 * s.beat, .4, s.voice(), "soft", scoop=-10, rel=.2), at, 1, .24, .3, .45)
    return s.finish(-21, 2.2)


def intro_theme():
    """plays once with the intro (ForgeIntro.cs): a cold drone, the fire at bar 4, the start of the theme, the title at bar 6"""
    s = Song(72, 10, 31)
    for bar in range(4):
        s.add(I.pad([I.m2f(m) for m in (38, 45, 50)], 4 * s.beat, .16 + .03 * bar, s.voice(), att=1.2, rel=1.4, warm=380), bar, 0, send=.6)
    s.add(anvil(s.voice(), .22, 587), 1, 1, .3, .4, .95)
    for bar, beat, note in ((2, 2.2, 74), (2, 3.2, 77), (3, .2, 81), (3, 1.2, 84), (3, 2, 86)):
        s.add(I.glock(I.m2f(note), .3, s.voice()), bar, beat, .3, .1, .9)
    for k in range(8):
        s.add(I.timpani(73.4, .12 + .05 * k, s.voice()), 3, 2 + k * .25, .6, send=.4)
    for bar, name in zip(range(4, 8), ("Dm", "Bb", "Dm", "Dm")):
        low, _ = NOTES[name]
        chord_pad(s, bar, name, .42, warm=1100)
        s.add(I.brass(I.m2f(low), 3.4 * s.beat, .45, s.voice(), "soft"), bar, 0, .36, send=.35)
        s.add(I.timpani(I.m2f(low + 12), .8, s.voice()), bar, 0, 1.0, send=.45)
    for bar, beat, length, note in [n for n in THEME if n[0] < 2] + [(2, 0, 4, 74), (2, 0, 4, 69)]:
        s.add(I.brass(I.m2f(note), length * s.beat * .95, .6, s.voice(), "soft", scoop=-10, rel=.4), bar + 4, beat, .42, -.1, .5)
    for note in (74, 81, 86):
        s.add(I.glock(I.m2f(note), .5, s.voice()), 6, 0, .3, .2, .9)
    x = s.finish(-19, 3.4)
    # It is not a loop: it starts from silence and ends in it.
    x[:, :ns(1)] *= np.linspace(0, 1, ns(1))
    x[:, -ns(3):] *= np.linspace(1, 0, ns(3)) ** 2
    return x


# ---------------------------------------------------------------- sound effects: mono, one clear event each
def mix(dur, *parts):
    """parts are (seconds, gain, sound)"""
    y = np.zeros(ns(dur))
    for at, gain, x in parts:
        i = ns(at)
        x = x[: len(y) - i]
        y[i: i + len(x)] += gain * x
    return fades(y, .001, min(.08, dur / 4))


def thud(r, f=70, dur=.35, tau=.09):
    t = tt(dur)
    y = np.sin(phase(f * (1 + .8 * np.exp(-t / .02)))) * np.exp(-t / tau)
    return y + lp(r.standard_normal(len(t)), 500) * np.exp(-t / .012) * .8


def plate(r, f=310, dur=.5, tau=.09):
    """a thick iron plate"""
    return modal(dur, [(f, 1, tau), (f * 1.62, .7, tau * .8), (f * 2.41, .5, tau * .6), (f * 3.9, .3, tau * .3)], r)


def bell(note, vel, r, dur=.9):
    return I.glock(I.m2f(note), vel, r, dur)


def seamless(make, dur, extra=2):
    """a loop: what goes on past the end fades into the start"""
    x = make(ns(dur + extra))
    n, over = ns(dur), ns(extra)
    fade = np.sqrt(np.linspace(0, 1, over))
    x[..., :over] = x[..., :over] * fade + x[..., n:] * fade[::-1]
    return x[..., :n]


def crackle(n, r, count, low, high):
    x = np.zeros(n)
    x[r.integers(0, n, count)] = r.uniform(.3, 1, count)
    return bp(x, low, high, 1)


def ambient(r):
    """a low furnace roar with soft crackle, 12 s"""
    def side(n):
        roar = lp(colored(n, r, 1.6), 260) * (.8 + .2 * smooth_noise(n, r, .4))
        air = bp(colored(n, r, 1), 300, 1100, 1) * .10 * (.7 + .3 * smooth_noise(n, r, .3))
        return roar + air + crackle(n, r, 70, 900, 5000) * 1.2
    return seamless(lambda n: np.stack([side(n), side(n)]), 12)


def fire(r):
    """the hearth from nearby: flames that flutter, and wood and coal that snap"""
    def make(n):
        flutter = .55 + .25 * smooth_noise(n, r, 5) + .2 * smooth_noise(n, r, .6)
        flames = bp(colored(n, r, 1.2), 90, 700, 1) * flutter
        return flames + crackle(n, r, 160, 1200, 6000) * 2.2 + crackle(n, r, 26, 350, 1800) * 6
    return seamless(make, 14)


def molten(r):
    """thick metal that pours: a heavy, wet rumble with slow bubbles"""
    def make(n):
        y = lp(colored(n, r, 1.4), 420) * (.75 + .25 * smooth_noise(n, r, 1.5))
        y += bp(colored(n, r, .8), 500, 1600, 1) * .16 * (.6 + .4 * smooth_noise(n, r, 3))
        for start in r.integers(0, n - ns(.3), 60):
            t = tt(r.uniform(.08, .22))
            bubble = np.sin(phase(r.uniform(90, 210) * (1 + 1.2 * t / t[-1]))) * np.sin(np.pi * t / t[-1]) ** 2
            y[start: start + len(t)] += bubble * r.uniform(.3, .9)
        return y
    return seamless(make, 11)


def winch(r):
    """the hammer goes up: a ratchet that slows down under the weight"""
    parts = [(0, .5, lp(colored(ns(7), r, 1.5), 160) * np.sin(np.pi * tt(7) / 7) ** .5 * .5)]
    for k in range(17):
        at = 7 * (.5 - np.sin(np.arcsin(1 - 2 * (k + .5) / 17) / 3))  # the same curve as SmoothStep in ForgeLife
        parts.append((at, r.uniform(.7, 1), mix(.4, (0, 1, plate(r, 210 + 14 * (k % 2), .35, .05)), (0, .7, thud(r, 80, .2, .04)))))
    return mix(7.3, *parts)


# name: (loudness, sound). Loudness is set here, so the game plays every clip at the same volume.
SFX = {
    "Click": (-29, lambda r: mix(.12, (0, 1, thud(r, 190, .1, .018)), (0, .25, G.clink(r, 2100, .08)))),
    "Open": (-27, lambda r: mix(.4, (0, .5, G.whoosh(.3, r, .10, 250, 1100, .8, .08)), (.09, .5, plate(r, 260, .3, .05)))),
    "Close": (-28, lambda r: mix(.3, (0, .4, G.whoosh(.2, r, .03, 220, 800, .8, .06)), (.03, .6, plate(r, 200, .25, .04)))),
    "Buy": (-22, lambda r: mix(1, (0, .5, G.clink(r, 2600)), (.02, .7, bell(81, .6, r)), (.10, .8, bell(86, .6, r)))),
    "Error": (-25, lambda r: mix(.4, (0, 1, I.brass(I.m2f(41), .10, .5, r, "tuba")), (.13, 1, I.brass(I.m2f(38), .16, .5, r, "tuba")))),
    "Place": (-18, lambda r: mix(.7, (0, 1.2, thud(r, 58, .45, .12)), (0, .5, plate(r, 240, .5, .08)), (.01, .15, anvil(r, .5, 880)))),
    "PickUp": (-23, lambda r: mix(.5, (0, .5, plate(r, 330, .3, .05)), (.02, .8, G.whoosh(.4, r, .20, 300, 1700, .8, .08)))),
    "Sell": (-20, lambda r: mix(1.1, *[(.05 * k, .4, G.clink(r)) for k in range(5)],
                              (.05, .7, bell(74, .6, r)), (.13, .7, bell(81, .6, r)), (.21, .8, bell(86, .6, r)))),
    "Rotate": (-27, lambda r: mix(.25, (0, .5, G.clink(r, 1900)), (.05, .6, plate(r, 420, .2, .03)), (.05, .3, thud(r, 120, .1, .02)))),
    "OreDrop": (-26, lambda r: mix(.3, (0, 1, thud(r, 130, .2, .03)), (.01, .4, bp(r.standard_normal(ns(.15)), 700, 3500, 1)
                                                                         * np.exp(-tt(.15) / .02)))),
    "OreSold": (-25, lambda r: mix(.6, (0, .4, G.whoosh(.3, r, .02, 250, 1200, .9, .08)), (.02, .5, G.clink(r, 2800)), (.03, .6, bell(81, .5, r, .5)))),
    "Footstep": (-30, lambda r: mix(.2, (0, 1, thud(r, 95, .15, .025)), (0, .35, plate(r, 380, .15, .02)))),
    "Jump": (-29, lambda r: mix(.3, (0, .8, G.whoosh(.25, r, .06, 250, 900, .8, .06)), (0, .5, plate(r, 420, .15, .02)))),
    "Land": (-25, lambda r: mix(.35, (0, 1, thud(r, 72, .3, .05)), (0, .4, plate(r, 300, .25, .035)))),
    "PlateUpgrade": (-17, lambda r: mix(2.6, (0, .5, G.whoosh(.8, r, .55, 120, 700, 1, .15)), (.55, 1.4, thud(r, 45, .8, .25)),
                                      (.55, .4, anvil(r, .6, 587)), *[(.6 + .12 * k, .5, bell(m, .6, r, 1.6)) for k, m in enumerate((74, 77, 81, 86))])),
    "HammerStrike": (-34, lambda r: mix(2.6, (0, 1.2, thud(r, 38, .9, .3)), (0, .5, plate(r, 130, 1.4, .35)), (.01, .3, anvil(r, .5, 440)),
                                       (.16, .25, lp(thud(r, 42, .8, .3), 300)), (.34, .14, lp(thud(r, 40, .8, .3), 200)))),
    "Ignite": (-15, lambda r: mix(3.2, (0, 1.4, thud(r, 40, 1, .35)), (0, .9, G.whoosh(1.4, r, .12, 120, 1500, 1, .4)),
                                 (.1, .8, lp(colored(ns(3), r, 1.4), 700) * np.exp(-tt(3) / .8)))),
    "Spark": (-25, lambda r: mix(1.4, (0, .6, bell(86, .5, r, 1.3)), (.08, .4, bell(93, .4, r, 1.2)), (0, .3, G.clink(r, 3200)))),
    "TitleHit": (-15, lambda r: mix(3.2, (0, 1.6, thud(r, 36, 1.2, .4)), (0, .7, plate(r, 146.8, 2.4, .6)), (0, .5, anvil(r, .7, 587)),
                                   (.02, .3, bell(74, .6, r, 2)))),
    # The hall. These come from far away, see GameAudio.PlayInHall.
    "Steam": (-24, lambda r: mix(2.2, (0, .9, hp(colored(ns(2.2), r, .4), 1400) * np.minimum(1, tt(2.2) / .06) * np.exp(-np.maximum(0, tt(2.2) - 1) / .3)),
                                (0, .5, plate(r, 520, .3, .04)))),
    "Bellows": (-22, lambda r: mix(2.4, (0, 1, G.whoosh(2.2, r, .7, 110, 620, 1, .45)), (0, .5, thud(r, 60, .4, .08)), (.1, .12, plate(r, 170, .8, .2)))),
    "Winch": (-27, winch),
    "Chain": (-29, lambda r: mix(1.6, *[(at, g, plate(r, f, .5, .07)) for at, g, f in
                                       ((0, .6, 640), (.13, .9, 570), (.31, .5, 720), (.42, .7, 610), (.8, .35, 560), (.98, .3, 690))])),
    # Two dull notes that fall, A and F: an upgrader could do nothing.
    "Reject": (-31, lambda r: mix(.35, (0, .7, plate(r, 220, .16, .03)), (.09, .9, plate(r, 174.6, .22, .035)), (.09, .3, thud(r, 90, .1, .02)))),
    # Mobility items.
    "Spring": (-22, lambda r: mix(.6, (0, .9, plate(r, 293.7, .4, .06)), (0, .8, thud(r, 80, .2, .04)), (.02, .9, G.whoosh(.5, r, .08, 260, 1500, .8, .2)))),
    "Whoosh": (-26, lambda r: mix(.9, (0, 1, G.whoosh(.85, r, .25, 200, 1300, .9, .3)))),
    "Infuse": (-19, lambda r: mix(2.4, (0, .7, G.whoosh(.9, r, .5, 140, 900, 1, .2)), (0, .5, thud(r, 50, .5, .15)),
                                 *[(.15 + .13 * k, .6, bell(m, .6, r, 1.6)) for k, m in enumerate((62, 69, 74, 77, 81))])),
    "Blink": (-23, lambda r: mix(1.1, (0, .8, G.whoosh(.35, r, .25, 400, 2600, .8, .06)), (.26, .6, bell(81, .5, r, .8)), (.32, .5, bell(88, .4, r, .8)))),
}

# Loops of places in the hall, in mono: ForgeLife puts them where they belong.
LOOPS = {"Fire": (-27, fire), "Molten": (-27, molten)}


def save(folder, name, x):
    path = OUT / folder / f"{name}.wav"
    path.parent.mkdir(parents=True, exist_ok=True)
    assert np.isfinite(x).all() and np.abs(x).max() < 1, name
    wavfile.write(path, SR, np.round(x.T * 32767).astype(np.int16))
    print(f"{name:14} {x.shape[-1] / SR:6.2f} s  {integrated(x) if x.shape[-1] > SR * 5 else momentary_max(st(x)):6.1f} LUFS"
          f"  peak {true_peak(x):5.1f} dB")


def main(names):
    songs = {"MenuTheme": menu_theme, "GameplayTheme": gameplay_theme, "MorningTheme": morning_theme, "CinderWaltz": cinder_waltz,
             "IntroTheme": intro_theme}
    unknown = set(names) - set(songs) - set(SFX) - set(LOOPS) - {"Ambient"}
    if unknown:
        sys.exit(f"Unknown sound: {', '.join(unknown)}")
    wanted = lambda name: not names or name in names
    for name, song in songs.items():
        if wanted(name):
            save("Music", name, song())
    if wanted("Ambient"):
        x = ambient(rng(5))
        save("Music", "Ambient", x * dbg(-36 - integrated(x)))
    for i, (name, (loudness, make)) in enumerate(LOOPS.items()):
        if wanted(name):
            x = make(rng(50 + i))
            save("Hall", name, x * min(dbg(loudness - integrated(st(x))), .89 / np.abs(x).max()))
    for i, (name, (loudness, make)) in enumerate(SFX.items()):
        if wanted(name):
            x = make(rng(100 + i))
            x *= dbg(loudness - momentary_max(st(x)))
            save("Sfx", name, x * min(1, .89 / np.abs(x).max()))


if __name__ == "__main__":
    main(sys.argv[1:])
