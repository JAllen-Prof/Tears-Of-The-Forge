"""Makes every sound in the game. Nothing is recorded or downloaded, so there is nothing to license.

Run: py Tools/Audio/make_audio.py [name ...]     (needs numpy and scipy)
Names are MenuTheme, GameplayTheme or any sound effect below. Without names it makes everything.

Both songs are arrangements of the one THEME. The instruments come from the roblox-reels plugin (MIT, see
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


def anvil(r, vel=0.6, f=1046.5):
    """a hammer on an anvil: bright, inharmonic and short"""
    y = modal(1.6, [(f, .7, .45), (f * 1.51, .5, .3), (f * 2.63, .5, .2), (f * 4.1, .3, .1), (f * 6.2, .2, .05)], r)
    t = tt(1.6)
    y += hp(r.standard_normal(len(t)), 3000) * np.exp(-t / .002) * .5
    return fades(y * vel, .0005, .1)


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


def ambient(r):
    """a low furnace roar with soft crackle, 12 s and seamless"""
    n, extra = ns(12), ns(2)
    x = []
    for _ in range(2):
        roar = lp(colored(n + extra, r, 1.6), 260) * (.8 + .2 * smooth_noise(n + extra, r, .4))
        air = bp(colored(n + extra, r, 1), 300, 1100, 1) * .10 * (.7 + .3 * smooth_noise(n + extra, r, .3))
        crackle = np.zeros(n + extra)
        crackle[r.integers(0, n + extra, 70)] = r.uniform(.3, 1, 70)
        x.append(roar + air + bp(crackle, 900, 5000, 1) * 1.2)
    x = np.stack(x)
    fade = np.sqrt(np.linspace(0, 1, extra))
    x[:, :extra] = x[:, :extra] * fade + x[:, n:] * fade[::-1]
    return x[:, :n]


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
}


def save(folder, name, x):
    path = OUT / folder / f"{name}.wav"
    path.parent.mkdir(parents=True, exist_ok=True)
    assert np.isfinite(x).all() and np.abs(x).max() < 1, name
    wavfile.write(path, SR, np.round(x.T * 32767).astype(np.int16))
    print(f"{name:14} {x.shape[-1] / SR:6.2f} s  {integrated(x) if x.shape[-1] > SR * 5 else momentary_max(st(x)):6.1f} LUFS"
          f"  peak {true_peak(x):5.1f} dB")


def main(names):
    songs = {"MenuTheme": menu_theme, "GameplayTheme": gameplay_theme}
    unknown = set(names) - set(songs) - set(SFX) - {"Ambient"}
    if unknown:
        sys.exit(f"Unknown sound: {', '.join(unknown)}")
    wanted = lambda name: not names or name in names
    for name, song in songs.items():
        if wanted(name):
            save("Music", name, song())
    if wanted("Ambient"):
        x = ambient(rng(5))
        save("Music", "Ambient", x * dbg(-36 - integrated(x)))
    for i, (name, (loudness, make)) in enumerate(SFX.items()):
        if wanted(name):
            x = make(rng(100 + i))
            x *= dbg(loudness - momentary_max(st(x)))
            save("Sfx", name, x * min(1, .89 / np.abs(x).max()))


if __name__ == "__main__":
    main(sys.argv[1:])
