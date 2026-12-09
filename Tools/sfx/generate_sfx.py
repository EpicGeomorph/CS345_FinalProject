"""Generates the game's sound effects into Assets/Resources/Audio/Sfx as 44.1 kHz 16-bit mono WAVs.

Every cue is synthesised from noise, sines and filters with the Python standard library only, and every random
choice comes from a random.Random seeded with the cue's name, so a run always writes the same files. Sfx.cs loads
each clip by its file name: a downloaded sound saved under the same name (WAV or OGG) replaces it with no code change.

    python3 Tools/sfx/generate_sfx.py
"""

import math
import os
import random
import struct
import wave

RATE = 44100
OUT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources", "Audio", "Sfx")
PEAK = 0.7          # one-shots peak at -3 dBFS; Sfx.cs sets how loud each plays
LOOP_PEAK = 0.5     # beds that run under everything else peak at -6 dBFS
EDGE_SECONDS = 0.004
ATTACK_EDGE_SECONDS = 0.0005
COEFF_STEP = 16     # a swept filter recomputes its coefficients every this many samples


# ---- building blocks -------------------------------------------------------------------------------------------

def samples(seconds):
    return int(round(seconds * RATE))


def silence(seconds):
    return [0.0] * samples(seconds)


def white(seconds, rng):
    return [rng.uniform(-1.0, 1.0) for _ in range(samples(seconds))]


def brown(seconds, rng):
    """Integrated white noise with a leak, so it stays centred: a deep rumble."""
    out, level = [], 0.0
    for _ in range(samples(seconds)):
        level = 0.995 * level + 0.05 * rng.uniform(-1.0, 1.0)
        out.append(level)
    return out


def at(value, t):
    """A filter or oscillator parameter is a number or a function of time in seconds."""
    return value(t) if callable(value) else value


def lowpass(x, cutoff):
    out, y = [], 0.0
    for i, s in enumerate(x):
        a = math.exp(-2.0 * math.pi * at(cutoff, i / RATE) / RATE)
        y = (1.0 - a) * s + a * y
        out.append(y)
    return out


def highpass(x, cutoff):
    return [s - l for s, l in zip(x, lowpass(x, cutoff))]


def bandpass(x, centre, q):
    """RBJ constant-peak band-pass biquad; the centre may sweep."""
    out = []
    x1 = x2 = y1 = y2 = 0.0
    b0 = b2 = a1 = a2 = 0.0
    for i, s in enumerate(x):
        if i % COEFF_STEP == 0:
            w = 2.0 * math.pi * min(at(centre, i / RATE), RATE * 0.45) / RATE
            alpha = math.sin(w) / (2.0 * q)
            a0 = 1.0 + alpha
            b0, b2 = alpha / a0, -alpha / a0
            a1, a2 = -2.0 * math.cos(w) / a0, (1.0 - alpha) / a0
        y = b0 * s + b2 * x2 - a1 * y1 - a2 * y2
        x2, x1, y2, y1 = x1, s, y1, y
        out.append(y)
    return out


def tone(seconds, freq, phase=0.0):
    """A sine whose frequency may glide."""
    out = []
    for i in range(samples(seconds)):
        out.append(math.sin(phase))
        phase += 2.0 * math.pi * at(freq, i / RATE) / RATE
    return out


def saw(seconds, freq):
    out, phase = [], 0.0
    for i in range(samples(seconds)):
        out.append(2.0 * phase - 1.0)
        phase = (phase + at(freq, i / RATE) / RATE) % 1.0
    return out


def shape(x, envelope):
    return [s * envelope(i / RATE) for i, s in enumerate(x)]


def decay(seconds, attack=0.002):
    """A fast rise then an exponential fall with the given time constant."""
    return lambda t: min(1.0, t / attack) * math.exp(-t / seconds)


def glide(start, end, seconds):
    """An exponential pitch glide from start to end Hz over the given time, then holding."""
    return lambda t: start * (end / start) ** min(1.0, t / seconds)


def gain(x, amount):
    return [s * amount for s in x]


def mix(length_seconds, *layers):
    """Sums (offset seconds, signal) layers onto a silent track."""
    out = silence(length_seconds)
    for offset, signal in layers:
        start = samples(offset)
        for i, s in enumerate(signal):
            if start + i < len(out):
                out[start + i] += s
    return out


def comb(x, delay, feedback, damp):
    buffer, out, index, store = [0.0] * delay, [], 0, 0.0
    for s in x:
        y = buffer[index]
        store = y * (1.0 - damp) + store * damp
        buffer[index] = s + store * feedback
        index = (index + 1) % delay
        out.append(y)
    return out


def allpass(x, delay, feedback=0.5):
    buffer, out, index = [0.0] * delay, [], 0
    for s in x:
        b = buffer[index]
        buffer[index] = s + b * feedback
        index = (index + 1) % delay
        out.append(b - s)
    return out


def reverb(x, wet, size=1.0, tail=0.6):
    """A small Schroeder room: four damped combs into two all-passes, mixed under the dry sound."""
    padded = x + silence(tail)
    combs = [comb(padded, int(ms * size * RATE / 1000), 0.78, 0.3) for ms in (29.7, 37.1, 41.1, 43.7)]
    room = [sum(values) / 4.0 for values in zip(*combs)]
    room = allpass(allpass(room, int(5.0 * RATE / 1000)), int(1.7 * RATE / 1000))
    return [d + wet * r for d, r in zip(padded, room)]


def tape_band(x):
    """CCTV audio: no deep bass, no air, like a cheap microphone on a pole."""
    return lowpass(highpass(x, 140.0), 5500.0)


def vibe(seconds, freq, rng):
    """A vibraphone note: fundamental plus its fourth partial, with the motor's tremolo."""
    rate = 5.5
    phase = rng.uniform(0.0, 2.0 * math.pi)
    body = mix(seconds, (0.0, tone(seconds, freq)), (0.0, gain(tone(seconds, freq * 4.0), 0.18)))
    ring = decay(0.55, 0.004)
    return shape(body, lambda t: ring(t) * (1.0 - 0.3 * (0.5 + 0.5 * math.sin(2 * math.pi * rate * t + phase))))


def metal_tick(seconds, partials, length):
    return shape(mix(seconds, *[(0.0, gain(tone(seconds, f), 1.0 / (n + 1))) for n, f in enumerate(partials)]), decay(length, 0.0005))


def flutter(seconds, rng, low, high, min_step, max_step):
    """A random level held for short random steps: the crackle in paper and static."""
    table = []
    while len(table) < samples(seconds):
        table += [rng.uniform(low, high)] * samples(rng.uniform(min_step, max_step))
    return lambda t: table[min(samples(seconds) - 1, int(t * RATE))]


def normalise(x, peak):
    top = max(abs(s) for s in x) or 1.0
    return [s * peak / top for s in x]


def fade_edges(x):
    """Ramps the very start and end, so no clip clicks on or off; the start's ramp is short to keep attacks sharp."""
    out = list(x)
    for seconds, forwards in ((ATTACK_EDGE_SECONDS, True), (EDGE_SECONDS, False)):
        n = samples(seconds)
        for i in range(min(n, len(out))):
            out[i if forwards else -1 - i] *= i / n
    return out


def make_loop(x, cross_seconds):
    """Folds the last cross_seconds over the start with an equal-power crossfade, so the clip loops seamlessly."""
    cross = samples(cross_seconds)
    body = x[:-cross]
    tail = x[-cross:]
    for i in range(cross):
        k = i / cross
        body[i] = body[i] * math.sin(k * math.pi / 2) + tail[i] * math.cos(k * math.pi / 2)
    return body


# ---- the cues --------------------------------------------------------------------------------------------------

def chapter_whoosh(rng):
    """The chapter card's bars close in: air swells to a peak as the rule draws (0.75 s), then dies away."""
    length, peak = 1.4, 0.75

    def swell(t):
        return (t / peak) ** 2.5 if t < peak else math.exp(-(t - peak) / 0.18)

    def centre(t):
        return 250.0 * 8.0 ** (t / peak) if t < peak else 2000.0 * 0.45 ** ((t - peak) / 0.4)

    air = bandpass(white(length, rng), centre, 1.1)
    body = gain(lowpass(white(length, rng), 320.0), 2.5)
    sub = gain(tone(length, glide(38.0, 52.0, peak)), 0.25)
    return reverb(shape(mix(length, (0, air), (0, body), (0, sub)), swell), 0.35, 1.6, 0.8)


def chapter_impact(rng):
    """The title lands: a soft, deep boom with a long, dark tail."""
    length = 2.0
    boom = shape(tone(length, glide(72.0, 38.0, 0.5)), decay(0.7, 0.012))
    over = gain(shape(tone(length, glide(144.0, 76.0, 0.5)), decay(0.3, 0.012)), 0.3)
    thump = gain(shape(lowpass(white(length, rng), 260.0), decay(0.12, 0.008)), 3.0)
    return lowpass(reverb(mix(length, (0, boom), (0, over), (0, thump)), 0.4, 1.8, 1.0), 2200.0)


def iris_close(rng):
    """The iris closes on the detective: a swish falling in pitch, gathering until the screen is shut."""
    length = 0.75
    air = bandpass(white(length, rng), glide(3200.0, 450.0, 0.7), 1.4)
    body = gain(lowpass(white(length, rng), 500.0), 1.2)
    swell = lambda t: (min(1.0, t / 0.6) ** 2) * (1.0 if t < 0.6 else math.exp(-(t - 0.6) / 0.05))
    return reverb(shape(mix(length, (0, air), (0, body)), swell), 0.2, 1.0, 0.3)


def iris_open(rng):
    """The next scene opens from the centre: a swish rising and thinning out."""
    length = 0.8
    air = bandpass(white(length, rng), glide(450.0, 2800.0, 0.75), 1.4)
    body = gain(lowpass(white(length, rng), 500.0), 0.8)
    return reverb(shape(mix(length, (0, air), (0, body)), decay(0.28, 0.06)), 0.2, 1.0, 0.3)


def tape_insert(rng):
    """A cassette slides into the deck, the carriage clunks down and the motor spins up."""
    length = 0.75
    slide = shape(bandpass(white(0.14, rng), 1500.0, 1.0), lambda t: (t / 0.14) ** 2)
    clunk = mix(0.2,
                (0, shape(tone(0.2, glide(115.0, 80.0, 0.08)), decay(0.06))),
                (0, gain(shape(lowpass(white(0.2, rng), 3000.0), decay(0.015, 0.0005)), 1.5)))
    click = mix(0.05, (0, gain(shape(highpass(white(0.05, rng), 2000.0), decay(0.004, 0.0003)), 0.6)),
                (0, gain(metal_tick(0.05, [2200.0, 3500.0], 0.02), 0.4)))
    motor = gain(shape(lowpass(saw(0.4, glide(60.0, 96.0, 0.15)), 700.0),
                       lambda t: min(1.0, t / 0.08) * min(1.0, (0.4 - t) / 0.15)), 0.18)
    return tape_band(mix(length, (0, slide), (0.13, clunk), (0.21, click), (0.26, motor), (0.43, click)))


def tape_bed(rng):
    """Four seconds of tape hiss over mains hum, looping: the bed under the whole tape."""
    loop, cross = 4.0, 0.25    # 60 Hz fits 240 whole cycles in 4 s, so the hum meets itself at the seam
    length = loop + cross
    hiss = gain(highpass(white(length, rng), 2800.0), 0.35)
    wash = gain(lowpass(white(length, rng), 1200.0), 0.25)
    hum = mix(length, *[(0, gain(tone(length, f), a)) for f, a in ((60.0, 0.5), (120.0, 0.28), (180.0, 0.14), (240.0, 0.06))])
    return make_loop(mix(length, (0, hiss), (0, wash), (0, hum)), cross)


def tape_engine(rng):
    """The car on the tape, far off and speeding up the whole 3.2 s drive; it never lifts off."""
    length = 3.4
    rpm = lambda t: 38.0 + 60.0 * (t / length) ** 1.3
    engine = lowpass(saw(length, rpm), lambda t: 350.0 + 900.0 * t / length)
    rumble = gain(lowpass(brown(length, rng), 220.0), 3.0)
    firing = lambda t: 0.8 + 0.2 * math.sin(2 * math.pi * rpm(t) * 0.5 * t)
    approach = lambda t: 0.12 + 0.88 * (t / length) ** 1.6
    return tape_band(shape(mix(length, (0, shape(engine, firing)), (0, rumble)), approach))


def tape_screech(rng):
    """Tyres fighting the road as the car swerves, cut off by the impact."""
    length = 1.2
    drift, wobble = [], 0.0
    for _ in range(samples(length) // COEFF_STEP + 1):
        wobble = 0.98 * wobble + rng.uniform(-6.0, 6.0)
        drift.append(wobble)
    pitch = lambda t: 1850.0 + 120.0 * math.sin(2 * math.pi * 7.0 * t) + drift[int(t * RATE) // COEFF_STEP]
    squeal = mix(length, (0, tone(length, pitch)), (0, gain(tone(length, lambda t: pitch(t) * 2.0), 0.25)))
    hiss = gain(bandpass(white(length, rng), 2600.0, 3.0), 4.0)
    grip = flutter(length, rng, 0.6, 1.0, 0.02, 0.06)
    envelope = lambda t: min(1.0, t / 0.08) * grip(t) * (0.6 + 0.4 * t / length)
    return tape_band(shape(mix(length, (0, squeal), (0, hiss)), envelope))


def tape_crash(rng):
    """The car hits the lamp post: a boom, crumpling metal, then glass and debris settling."""
    length = 2.2
    boom = shape(tone(length, glide(80.0, 42.0, 0.3)), decay(0.3, 0.003))
    burst = gain(shape(lowpass(white(length, rng), lambda t: 600.0 + 5400.0 * math.exp(-t / 0.15)), decay(0.25, 0.002)), 1.6)
    partials = [317.0, 541.0, 863.0, 1289.0, 1873.0, 2711.0]
    metal = gain(mix(length, *[(0, shape(tone(length, f, rng.uniform(0, 6.28)), decay(rng.uniform(0.25, 0.8), 0.003)))
                               for f in partials]), 0.22)
    dent = gain(metal_tick(0.5, [412.0, 997.0, 1544.0], 0.18), 0.4)
    glass = []
    for _ in range(28):
        when = 0.04 + rng.random() ** 2 * 1.2
        glass.append((when, gain(metal_tick(0.12, [rng.uniform(3000.0, 7000.0)], rng.uniform(0.02, 0.06)), rng.uniform(0.08, 0.25))))
    debris = [(when, gain(shape(lowpass(white(0.15, rng), 900.0), decay(0.03)), level)) for when, level in ((0.32, 0.5), (0.58, 0.35), (0.9, 0.2))]
    crash = mix(length, (0, boom), (0, burst), (0, metal), (0.09, dent), *glass, *debris)
    return tape_band(reverb(crash, 0.25, 1.3, 0.4))


def tape_static(rng):
    """A second of dead-channel static with crackle, looping; the tape plays it for as long as the picture is snow."""
    loop, cross = 1.0, 0.1
    length = loop + cross
    snow = bandpass(white(length, rng), 3000.0, 0.5)
    crackle = flutter(length, rng, 0.45, 1.0, 0.012, 0.04)
    pops = [(rng.uniform(0.0, length), gain(highpass(white(0.003, rng), 1500.0), rng.uniform(0.5, 1.2))) for _ in range(30)]
    return make_loop(tape_band(mix(length, (0, shape(snow, crackle)), *pops)), cross)


def creak(seconds, rng, rate, resonances):
    """A hinge: a train of stick-slip pulses at a wandering rate, ringing the door's wood."""
    pulses, t = silence(seconds), 0.0
    while t < seconds:
        pulses[min(len(pulses) - 1, samples(t))] = rng.uniform(0.6, 1.0)
        t += 1.0 / at(rate, t)
    return mix(seconds, *[(0, gain(bandpass(pulses, f, 9.0), 6.0)) for f in resonances])


def door_open(rng):
    """The handle's latch clicks twice and the door swings in on a dry hinge."""
    length = 1.1
    latch = normalise(metal_tick(0.06, [2300.0, 3700.0], 0.025), 0.6)
    swing = shape(creak(0.8, rng, lambda t: 32.0 + 22.0 * math.sin(math.pi * t / 0.8), [620.0, 1150.0]),
                  lambda t: math.sin(math.pi * min(1.0, t / 0.8)))
    return reverb(mix(length, (0, latch), (0.06, gain(latch, 0.7)), (0.14, normalise(swing, 1.0))), 0.15, 0.8, 0.3)


def door_close(rng):
    """A short creak, the door thuds into its frame and the latch catches."""
    length = 0.9
    swing = shape(creak(0.25, rng, 48.0, [700.0, 1300.0]), lambda t: math.sin(math.pi * min(1.0, t / 0.25)))
    thud = mix(0.3, (0, shape(tone(0.3, glide(88.0, 58.0, 0.1)), decay(0.12, 0.003))),
               (0, gain(shape(lowpass(white(0.3, rng), 420.0), decay(0.06, 0.002)), 3.0)))
    latch = metal_tick(0.06, [2100.0, 3400.0], 0.02)
    return reverb(mix(length, (0, normalise(swing, 0.45)), (0.27, normalise(thud, 1.0)), (0.33, normalise(latch, 0.4))), 0.2, 0.8, 0.3)


def room_tone(rng):
    """Six seconds of a quiet room, looping: walls holding back the street, and the building's faint hum."""
    loop, cross = 6.0, 0.5    # 60 Hz fits 360 whole cycles in 6 s
    length = loop + cross
    rumble = gain(lowpass(brown(length, rng), 240.0), 4.0)
    air = gain(highpass(white(length, rng), 2000.0), 0.03)
    hum = gain(tone(length, 60.0), 0.08)
    return make_loop(mix(length, (0, rumble), (0, air), (0, hum)), cross)


def stamp_hit(rng, low, length):
    hit = shape(tone(length, glide(low * 2.0, low, 0.12)), decay(0.16, 0.002))
    rubber = gain(shape(lowpass(white(length, rng), 900.0), decay(0.03, 0.001)), 1.5)
    desk = gain(shape(bandpass(white(length, rng), 220.0, 3.0), decay(0.1, 0.001)), 2.5)
    return mix(length, (0, hit), (0, rubber), (0, desk))


def stamp_thud(rng):
    """CASE CLOSED comes down: a heavy rubber stamp on a wooden desk, in a quiet office."""
    return reverb(stamp_hit(rng, 48.0, 0.8), 0.3, 1.4, 0.6)


def press_rumble(rng):
    """The front page runs: a printing press thumping out sheets over its own rumble."""
    length = 2.8
    rumble = gain(lowpass(brown(length, rng), 180.0), 4.0)
    beats = []
    for n in range(int(length / 0.18)):
        heavy = n % 2 == 0
        if heavy:
            hit = mix(0.1, (0, shape(tone(0.1, glide(150.0, 100.0, 0.04)), decay(0.04))),
                      (0, gain(shape(bandpass(white(0.1, rng), 1200.0, 2.0), decay(0.025)), 2.0)))
        else:
            hit = gain(shape(bandpass(white(0.06, rng), 2600.0, 1.5), decay(0.015)), 1.2)
        beats.append((n * 0.18 + rng.uniform(-0.004, 0.004), gain(hit, 0.6)))
    envelope = lambda t: min(1.0, t / 0.4) * min(1.0, (length - t) / 0.8)
    return reverb(shape(mix(length, (0, rumble), *beats), envelope), 0.2, 1.2, 0.4)


def swish(seconds, rng, centre, q, rise):
    return shape(bandpass(white(seconds, rng), centre, q), lambda t: (t / rise) ** 2 if t < rise else math.exp(-(t - rise) / 0.04))


def flop(rng, frequency, length):
    return mix(length, (0, gain(shape(bandpass(white(length, rng), frequency, 1.0), decay(0.03, 0.001)), 2.0)),
               (0, gain(shape(tone(length, 130.0), decay(0.05)), 0.5)))


def case_file_open(rng):
    """A manila case file is opened: the cover lifts with a swish and falls open on the desk."""
    length = 0.55
    return reverb(mix(length, (0, swish(0.3, rng, 1800.0, 0.9, 0.22)), (0.24, gain(flop(rng, 600.0, 0.2), 0.7))), 0.12, 0.7, 0.2)


def case_file_close(rng):
    """The case file is shut: a quick swish and the cover slaps down."""
    length = 0.5
    slap = mix(0.2, (0, flop(rng, 900.0, 0.2)), (0, gain(shape(tone(0.2, 115.0), decay(0.06)), 0.6)))
    return reverb(mix(length, (0, swish(0.18, rng, 2200.0, 0.9, 0.14)), (0.15, slap)), 0.12, 0.7, 0.2)


def page_turn(rng):
    """A page of the case file is turned: a crackling paper rustle."""
    length = 0.5
    crackle = flutter(length, rng, 0.3, 1.0, 0.004, 0.012)
    hump = lambda t: math.sin(math.pi * min(1.0, t / 0.42)) ** 1.5
    paper = bandpass(white(length, rng), lambda t: 2800.0 + 1500.0 * t, 0.8)
    crinkle = gain(bandpass(white(length, rng), 1200.0, 2.0), 0.6)
    return shape(mix(length, (0, paper), (0, crinkle)), lambda t: hump(t) * crackle(t))


def tag_select(rng):
    """A paper tag is picked: a small, dry card tick."""
    length = 0.12
    card = gain(shape(bandpass(white(length, rng), 2500.0, 2.0), decay(0.012, 0.0005)), 3.0)
    return mix(length, (0, card), (0, gain(metal_tick(length, [1800.0], 0.02), 0.3)))


def word_place(rng):
    """A word is set into the theory: a soft, woody tap of a pencil on the page."""
    length = 0.22
    tap = shape(tone(length, glide(980.0, 820.0, 0.03)), decay(0.022, 0.0008))
    body = gain(shape(tone(length, 240.0), decay(0.04, 0.001)), 0.5)
    grit = gain(shape(lowpass(white(length, rng), 3000.0), decay(0.008, 0.0005)), 0.8)
    return reverb(mix(length, (0, tap), (0, body), (0, grit)), 0.1, 0.6, 0.15)


def theory_wrong(rng):
    """The theory doesn't hold: a dull wooden knock and two low, muted notes sinking a semitone."""
    length = 0.8
    knock = gain(shape(lowpass(white(length, rng), 500.0), decay(0.03, 0.001)), 2.0)

    def muted(freq):
        return shape(mix(0.5, (0, tone(0.5, freq)), (0, gain(tone(0.5, freq * 2.0), 0.35))), decay(0.16, 0.006))

    return reverb(mix(length, (0, knock), (0.01, muted(116.54)), (0.14, muted(110.0))), 0.2, 1.0, 0.3)


def theory_confirmed(rng):
    """The theory proves out: the CONFIRMED stamp comes down and a warm vibraphone chord rings under it."""
    length = 1.8
    stamp = stamp_hit(rng, 62.0, 0.5)
    chord = mix(1.6, *[(0, gain(vibe(1.6, f, rng), 0.3)) for f in (261.63, 329.63, 392.0, 493.88)])
    return reverb(mix(length, (0, stamp), (0.06, chord)), 0.3, 1.4, 0.6)


def clue_found(rng):
    """Evidence is pinned: a pin taps the cork and two vibraphone notes rise."""
    length = 1.4
    pin = gain(metal_tick(0.05, [3000.0, 4700.0], 0.01), 0.5)
    return reverb(mix(length, (0, pin), (0.02, gain(vibe(1.2, 392.0, rng), 0.6)), (0.14, gain(vibe(1.2, 587.33, rng), 0.6))), 0.3, 1.3, 0.6)


def door_tag(rng):
    """A door's brass name tag is pressed: a small metal click."""
    length = 0.15
    click = gain(shape(highpass(white(length, rng), 3000.0), decay(0.002, 0.0002)), 0.6)
    return mix(length, (0, click), (0, metal_tick(length, [1700.0, 2950.0, 4410.0], 0.04)))


def choice_hover(rng):
    """The pointer moves to a dialogue choice: the faintest paper tick."""
    length = 0.09
    tick = gain(shape(bandpass(white(length, rng), 3000.0, 3.0), decay(0.006, 0.0003)), 3.0)
    return mix(length, (0, tick), (0, gain(metal_tick(length, [2400.0], 0.01), 0.3)))


def choice_select(rng):
    """A dialogue choice is made: a typewriter key strikes the platen."""
    length = 0.2
    key = gain(shape(highpass(white(length, rng), 2500.0), decay(0.003, 0.0002)), 0.8)
    slug = gain(shape(bandpass(white(length, rng), 2000.0, 2.5), decay(0.025, 0.0005)), 2.0)
    platen = gain(shape(tone(length, 220.0), decay(0.03, 0.001)), 0.6)
    return reverb(mix(length, (0, key), (0.006, slug), (0.006, platen)), 0.08, 0.5, 0.1)


def toast(rng):
    """A paper slip slides up (0.26 s, as Toast's entrance) and is pinned."""
    length = 0.55
    pin = gain(metal_tick(0.06, [2600.0, 4100.0], 0.025), 0.5)
    return reverb(mix(length, (0, gain(swish(0.3, rng, 2000.0, 1.0, 0.22), 0.8)), (0.26, pin)), 0.12, 0.7, 0.2)


ONE_SHOTS = {
    "ChapterWhoosh": chapter_whoosh,
    "ChapterImpact": chapter_impact,
    "IrisClose": iris_close,
    "IrisOpen": iris_open,
    "TapeInsert": tape_insert,
    "TapeEngine": tape_engine,
    "TapeScreech": tape_screech,
    "TapeCrash": tape_crash,
    "DoorOpen": door_open,
    "DoorClose": door_close,
    "StampThud": stamp_thud,
    "PressRumble": press_rumble,
    "CaseFileOpen": case_file_open,
    "CaseFileClose": case_file_close,
    "PageTurn": page_turn,
    "TagSelect": tag_select,
    "WordPlace": word_place,
    "TheoryWrong": theory_wrong,
    "TheoryConfirmed": theory_confirmed,
    "ClueFound": clue_found,
    "DoorTag": door_tag,
    "ChoiceHover": choice_hover,
    "ChoiceSelect": choice_select,
    "Toast": toast,
}

LOOPS = {
    "TapeBed": tape_bed,
    "TapeStatic": tape_static,
    "RoomTone": room_tone,
}


def write(name, signal):
    path = os.path.join(OUT_DIR, name + ".wav")
    frames = b"".join(struct.pack("<h", max(-32767, min(32767, int(round(s * 32767))))) for s in signal)
    with wave.open(path, "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes(frames)
    peak = max(abs(s) for s in signal)
    print(f"{name + '.wav':22} {len(signal) / RATE:5.2f} s   peak {20 * math.log10(peak):6.1f} dBFS")


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    for name, make in ONE_SHOTS.items():
        write(name, normalise(fade_edges(make(random.Random(name))), PEAK))
    for name, make in LOOPS.items():
        write(name, normalise(make(random.Random(name)), LOOP_PEAK))   # no edge fades: the seam is already smooth


if __name__ == "__main__":
    main()
