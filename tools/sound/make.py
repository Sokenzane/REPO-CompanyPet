"""Mixes the dog's sounds: python3 make.py <sounds folder of the npm package game-sound-effects> <assets folder> [preview folder]

Recordings are CC0 (Kenney, OpenGameArt). The barks are a real dog, played faster and through a tin can.
The pant is made of real breaths and the whistle is a real one, both from recordings/ ("202 More Sound Effects" by OwlishMedia, CC0).
The growl is a real dog too, two takes joined, also in recordings/ (OpenGameArt, CC0).
The whine is computed.
"""
import gzip, os, struct, subprocess, sys, wave
import numpy as np

SRC, OUT = sys.argv[1], sys.argv[2]
HERE = os.path.dirname(os.path.abspath(__file__))
RATE = 24000


def load(name):
    path = f'{HERE}/{name}.wav' if name.startswith('recordings/') else f'{SRC}/{name}.mp3'
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', path, '-ac', '1', '-ar', str(RATE), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
    x = np.frombuffer(raw, '<f4').astype(float)
    return x / max(1e-6, abs(x).max())


def speed(x, k):
    """k > 1: higher and shorter."""
    return np.interp(np.arange(0, len(x) - 1, k), np.arange(len(x)), x)


def soft(x, cut):
    """Gentle low-pass, twice one pole."""
    f = np.fft.rfftfreq(len(x) * 2, 1 / RATE)
    return np.fft.irfft(np.fft.rfft(x, len(x) * 2) / (1 + (f / cut) ** 2), len(x) * 2)[:len(x)]


def rumble(x, cut):
    """Takes the rumble out, below cut."""
    f = np.fft.rfftfreq(len(x) * 2, 1 / RATE)
    g = (f / cut) ** 4
    return np.fft.irfft(np.fft.rfft(x, len(x) * 2) * g / (1 + g), len(x) * 2)[:len(x)]


def breath(at, length, k):
    """One breath of the recording, cut out, faster, as loud as the others."""
    x = speed(breaths[int(at * RATE):int((at + length) * RATE)], k)
    x = edges(x, .02, .06)
    return x / max(1e-6, np.sqrt((x ** 2).mean())) * .16


def tin(x, ms=2.1, back=.45, mix=.5):
    """The voice of something hollow."""
    d = int(RATE * ms / 1000)
    y = np.concatenate([x, np.zeros(d * 12)])
    w = y.copy()
    for i in range(d, len(w)):
        w[i] += back * w[i - d]
    return y * (1 - mix) + w * mix * .7


def edges(x, a=.004, b=.03):
    x = x.copy()
    n, m = max(1, int(a * RATE)), max(1, int(b * RATE))
    x[:n] *= np.linspace(0, 1, n)
    x[-m:] *= np.linspace(1, 0, m)
    return x


def put(length, *parts):
    y = np.zeros(int(length * RATE))
    for at, gain, x in parts:
        i = int(at * RATE)
        x = x[:max(0, len(y) - i)]
        y[i:i + len(x)] += gain * x
    return y


def tone(length, pitch, shape, wobble=0):
    """A round voice that follows a pitch curve (Hz) and a loudness curve, both as points over the length."""
    t = np.linspace(0, 1, int(length * RATE))
    f = np.interp(t, np.linspace(0, 1, len(pitch)), pitch) * (1 + wobble * np.sin(2 * np.pi * 7 * t * length))
    p = 2 * np.pi * np.cumsum(f) / RATE
    y = np.sin(p) + .35 * np.sin(2 * p) + .12 * np.sin(3 * p)
    return y * np.interp(t, np.linspace(0, 1, len(shape)), shape)


breaths = rumble(load('recordings/breath'), 260)
call = edges(rumble(load('recordings/whistle'), 700)[int(.1 * RATE):int(.66 * RATE)], .01, .05)
bark = edges(tin(speed(load('opengameart/dog-1'), 1.28)))
bark2 = edges(tin(speed(load('opengameart/dog-3'), 1.42), 1.8))
small = edges(tin(speed(load('opengameart/dog-3'), 1.75), 1.5))
growl, grumble = (tin(speed(edges(rumble(load('recordings/' + n), 70)[int(.03 * RATE):int(.5 * RATE)], .05, .14), k), 3, .35, .4) for n, k in (('growl', .86), ('grumble', .92)))
click = load('impact-sounds/impactMetal_light_002')
sounds = {
    'step': put(.12, (0, .8, soft(speed(load('impact-sounds/impactMetal_light_001'), 1.3), 2600)), (0, .5, soft(load('impact-sounds/footstep_concrete_001'), 1800))),
    'pant': put(1.3, *[(k * .3 + shift, gain, soft(breath(at, length, pace), cut)) for k, (out, back) in enumerate([(.1, .5), (.94, 1.25), (1.74, 2.1), (2.58, 2.9)]) for shift, gain, at, length, pace, cut in [(0, 1 - .08 * k, out, .34, 1.75, 3000), (.17, .3, back, .22, 1.9, 2400)]]),
    'whine': put(.85, (0, .5, soft(tone(.75, [520, 640, 600, 430], [0, .7, 1, .6, 0], .015), 1500))),
    'happy': put(.75, (0, .75, soft(bark2, 3400)), (.27, .9, soft(small, 3400)), (.47, .35, soft(tone(.2, [620, 830], [0, 1, 0]), 1800))),
    'bark': put(.6, (0, 1, soft(bark, 3400))),
    'yelp': put(.9, (0, .9, soft(small, 3000)), (.17, .8, soft(small, 2800)), (.33, .55, soft(tone(.5, [880, 760, 560, 430], [0, 1, .7, .3, 0], .02), 1900))),
    'crunch': put(2.5, *[(at, g, soft(load(f'opengameart/eat-{n}'), 4200)) for at, g, n in [(.05, .9, 1), (.62, .8, 2), (1.35, .9, 4), (1.9, .6, 1)]]),
    'snap': put(.4, (0, .8, soft(load('impact-sounds/impactMetal_medium_001'), 3200)), (.03, .5, soft(load('opengameart/eat-1'), 3600))),
    'dig': put(3.3, *[(k * .2 + (k % 2) * .03, .5 + .2 * (k % 3), soft(speed(load('opengameart/dig-1')[:int(.3 * RATE)], 1.15 + .1 * (k % 3)), 2800)) for k in range(16)]),
    'latch': put(.7, (0, .8, soft(load('rpg-audio/metalLatch'), 4200)), (.1, .3, soft(load('opengameart/chain-2'), 3000))),
    'cash': put(1.3, (0, .8, soft(load('opengameart/cash-1'), 5000))),
    'refuse': put(.4, (0, .5, tone(.13, [330, 320], [0, 1, .8, 0])), (.16, .5, tone(.17, [262, 250], [0, 1, .8, 0]))),
    'whistle': put(1.25, (0, .8, soft(speed(call, .94), 2600)), (.66, .7, soft(speed(call, .99), 2400))),
    'down': put(1.7, (0, .7, soft(load('impact-sounds/impactMetal_heavy_002'), 2400)), (.18, .5, soft(load('impact-sounds/impactMetal_medium_003'), 2600)), (.3, .45, soft(tone(1.1, [520, 400, 210, 70], [0, 1, .8, .5, 0], .02), 1500)), (.95, .25, soft(click, 3000))),
}
sounds['growl'] = put(1.45, (0, .75, soft(grumble, 2400)), (.36, 1, soft(growl, 2600)), (.78, .6, soft(speed(grumble, 1.06), 2200)))
for name, x in sounds.items():
    x = edges(x / max(1e-6, abs(x).max()) * .85)
    s = np.round(x * 32767).astype(np.int32)
    delta = np.diff(s, prepend=0)
    data = b'BMS1' + struct.pack('<ii', RATE, len(s)) + ((delta + 32768) % 65536 - 32768).astype('<i2').tobytes()
    with open(f'{OUT}/sound_{name}.bin.gz', 'wb') as f:
        f.write(gzip.compress(data, 9, mtime=0))
    if len(sys.argv) > 3:
        os.makedirs(sys.argv[3], exist_ok=True)
        with wave.open(f'{sys.argv[3]}/{name}.wav', 'wb') as w:
            w.setparams((1, 2, RATE, len(s), 'NONE', ''))
            w.writeframes(s.astype('<i2').tobytes())
    print(f'{name:8} {len(s) / RATE:.2f} s  rms {np.sqrt((x ** 2).mean()):.3f}')
