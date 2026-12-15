"""Original soft cartoon SFX. Deterministic, standard-library-only PCM synthesis.

Run from anywhere: python tools/make_sfx.py. Validates the encoded WAVs too.
"""
from array import array
import hashlib
import math
from pathlib import Path
import random
import sys
import wave

RATE = 44100
TAU = 2 * math.pi
OUT = Path(__file__).resolve().parents[1] / 'Game/Assets/_Project/Audio'
LOOPS = {'ProjectorHum', 'PhoneChatter', 'Grumble', 'Boo', 'PopcornPour', 'Mop'}
DURATIONS = {
    'TicketPrint': .55, 'Cash': .6, 'PopcornPour': 4., 'Overflow': .8,
    'DoorOpen': .9, 'ProjectorHum': 4., 'ProjectorBreak': .85, 'Boo': 4.,
    'PhoneChatter': 4., 'Grumble': 4., 'Mop': 4., 'RepairHit': .45,
    'RepairMiss': .45, 'Applause': 2.8,
}


def noise(count, rng):
    # Two low-pass stages round off the high-frequency noise. Warm up across
    # the wrap so the loop has the same filter history at either end.
    raw = [rng.uniform(-1, 1) for _ in range(count)]
    a = b = 0.
    result = [0.] * count
    for i in range(count + 2048):
        j = (i - 2048) % count
        a += .16 * (raw[j] - a)
        b += .16 * (a - b)
        if i >= 2048:
            result[j] = b
    return result


def voice(t, pitch, speed, offset=0):
    # Wordless wah-wah: a rounded voiced fundamental and moving formants.
    phase = TAU * pitch * t + .8 * math.sin(TAU * .5 * t + offset)
    wah = .5 + .5 * math.sin(TAU * speed * t + offset)
    return (.7 * math.sin(phase) + .23 * math.sin(3 * phase) * wah
            + .13 * math.sin(5 * phase) * (1 - wah)) * (.25 + .75 * wah)


def synth(name):
    rng = random.Random(1010 + list(DURATIONS).index(name))
    count = round(DURATIONS[name] * RATE)
    soft = noise(count, rng)
    result = [0.] * count
    claps = []
    if name == 'Applause':
        claps = [(rng.uniform(.04, 2.5), rng.uniform(.03, .085), rng.uniform(.4, 1)) for _ in range(95)]
    for i in range(count):
        t = i / RATE
        n = soft[i]
        if name == 'ProjectorHum':
            v = .65 * math.sin(TAU * 60 * t) + .15 * math.sin(TAU * 120 * t) + .18 * n
            v *= .85 + .15 * math.sin(TAU * 6 * t)
        elif name == 'PhoneChatter':
            v = voice(t, 150, 3) + .25 * voice(t, 225, 2, 1)
        elif name == 'Grumble':
            v = voice(t, 90, 1, .5) * .8 + n * .15
        elif name == 'Boo':
            v = sum(voice(t, pitch, .5, j * 1.3) for j, pitch in enumerate((100, 125, 155, 180, 210))) / 3
        elif name == 'PopcornPour':
            v = n * (.35 + .65 * math.sin(TAU * 7 * t) ** 2) + .12 * math.sin(TAU * 320 * t) * math.sin(TAU * 11 * t) ** 12
        elif name == 'Mop':
            v = n * (.15 + .85 * math.sin(TAU * t) ** 2)
        elif name == 'TicketPrint':
            v = n * (.4 + .6 * math.sin(TAU * 16 * t) ** 2) + .12 * math.sin(TAU * 180 * t)
        elif name == 'Cash':
            v = sum(math.sin(TAU * f * t) * math.exp(-t * (5 + j)) for j, f in enumerate((440, 660, 880))) / 3
        elif name == 'Overflow':
            v = n * .8 + math.sin(TAU * (180 * t - 65 * t * t)) * math.exp(-4 * t)
        elif name == 'DoorOpen':
            v = .3 * n + .6 * math.sin(TAU * (100 * t + 30 * t * t)) * math.sin(math.pi * t / .9)
        elif name == 'ProjectorBreak':
            v = .5 * n * math.exp(-5 * t) + math.sin(TAU * (180 * t - 65 * t * t)) * math.exp(-3 * t)
        elif name == 'RepairHit':
            v = (math.sin(TAU * 523.25 * t) + .4 * math.sin(TAU * 784 * t)) * math.exp(-7 * t)
        elif name == 'RepairMiss':
            v = math.sin(TAU * (220 * t - 100 * t * t)) * math.exp(-6 * t) + .15 * n
        else:  # A small audience, with many overlapping, short noise claps.
            v = n * sum(gain * math.sin(math.pi * (t - start) / length) ** 2
                        for start, length, gain in claps if 0 <= t - start <= length)
        result[i] = v
    if name in LOOPS:
        # Smooth endpoint correction retains motion through the boundary.
        # Spread the tiny endpoint difference over the last 40 ms.
        width = round(.04 * RATE)
        delta = result[-1] - result[0]
        for j in range(width):
            u = j / (width - 1)
            result[count - width + j] -= delta * u * u * (3 - 2 * u)
    else:
        fade = round(.015 * RATE)
        for i in range(count):
            edge = min(1., i / fade, (count - 1 - i) / fade)
            result[i] *= math.sin(edge * math.pi / 2) ** 2
    peak = max(map(abs, result))
    target = .25 if name in LOOPS else 10 ** (-3 / 20)
    return array('h', (round(v / peak * target * 32767) for v in result))


def validate(path, name):
    with wave.open(str(path), 'rb') as wav:
        assert (wav.getnchannels(), wav.getsampwidth(), wav.getframerate()) == (1, 2, RATE)
        assert wav.getnframes() == round(DURATIONS[name] * RATE)
        pcm = array('h', wav.readframes(wav.getnframes()))
    if sys.byteorder != 'little':
        pcm.byteswap()
    peak = max(map(abs, pcm)) / 32767
    expected = .25 if name in LOOPS else 10 ** (-3 / 20)
    assert abs(peak - expected) < .0001
    seam = abs(pcm[-1] - pcm[0]) / 32767
    if name in LOOPS:
        assert seam < .0001, (name, seam)
        # Slopes beside the seam must also be modest (no disguised click).
        assert max(abs(pcm[1] - pcm[0]), abs(pcm[-1] - pcm[-2])) / 32767 < .05
    else:
        assert pcm[0] == pcm[-1] == 0
    print(f'{name:16} {len(pcm) / RATE:4.2f}s peak={20 * math.log10(peak):5.2f}dB seam={seam:.6f}')


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for name in DURATIONS:
        pcm = synth(name)
        if sys.byteorder != 'little':
            pcm.byteswap()
        path = OUT / (name + '.wav')
        with wave.open(str(path), 'wb') as wav:
            wav.setparams((1, 2, RATE, 0, 'NONE', 'not compressed'))
            wav.writeframes(pcm.tobytes())
        validate(path, name)
    digest = hashlib.sha256(b''.join((OUT / (n + '.wav')).read_bytes() for n in DURATIONS)).hexdigest()
    print('14 WAVs validated; SHA256:', digest)


if __name__ == '__main__':
    main()
