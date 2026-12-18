from pathlib import Path
import math
import random
import struct
import wave

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT/'Assets/Resources/Audio/Game'
RATE = 22050


def write(name, length, synth, peak=.78, loop=False):
    rng = random.Random(name)
    samples = [synth(i/RATE, length, rng) for i in range(round(length*RATE))]
    mean = sum(samples)/len(samples)
    samples = [s-mean for s in samples]
    if loop:
        n = RATE//4
        for i in range(n):
            u = i/n
            samples[-n+i] = samples[-n+i]*(1-u)+samples[i]*u
    else:
        for i in range(len(samples)):
            samples[i] *= min(1, i/(RATE*.003), (len(samples)-1-i)/(RATE*.015))
    gain = peak/max(max(abs(s) for s in samples), .0001)
    pcm = b''.join(struct.pack('<h', round(max(-1,min(1,s*gain))*32767)) for s in samples)
    with wave.open(str(OUT/(name+'.wav')), 'wb') as wav:
        wav.setnchannels(1);wav.setsampwidth(2);wav.setframerate(RATE);wav.writeframes(pcm)
    print(name, f'{len(samples)/RATE:.2f}s')


def main():
    OUT.mkdir(parents=True,exist_ok=True)
    for name,freq,decay,length in [('pistol',180,25,.18),('rifle',130,32,.15),('cannon',74,10,.45),('shotgun',105,14,.3)]:
        write(name,length,lambda t,d,r,f=freq,k=decay: math.exp(-k*t)*(.5*r.uniform(-1,1)+.65*math.sin(2*math.pi*(f*t+95*(1-math.exp(-35*t))/35))),.82)
    for name,f in [('step_a',155),('step_b',182)]:
        write(name,.11,lambda t,d,r,f=f: math.exp(-45*t)*(.5*r.uniform(-1,1)+math.sin(2*math.pi*f*t)*.4),.45)
    write('jump',.23,lambda t,d,r: math.sin(2*math.pi*(220*t+600*t*t))*math.sin(math.pi*t/d)**1.3,.55)
    write('land',.2,lambda t,d,r: math.exp(-24*t)*(.5*r.uniform(-1,1)+math.sin(2*math.pi*(80*t-80*t*t))),.6)
    write('slide',.47,lambda t,d,r: r.uniform(-1,1)*math.sin(math.pi*t/d)*math.exp(-3*t)+.1*math.sin(2*math.pi*95*t),.48)
    write('hit',.17,lambda t,d,r: math.exp(-22*t)*(.6*r.uniform(-1,1)+.5*math.sin(2*math.pi*(290*t-500*t*t))),.7)
    write('enemy_down',.46,lambda t,d,r: math.exp(-9*t)*(.65*r.uniform(-1,1)+math.sin(2*math.pi*(150*t-100*t*t))),.72)
    write('player_down',.75,lambda t,d,r: math.sin(2*math.pi*(330*t-170*t*t))*.8*math.sin(math.pi*t/d)**1.2+.07*r.uniform(-1,1),.7)
    write('restart',.16,lambda t,d,r: math.sin(2*math.pi*(540*t+1600*t*t))*math.sin(math.pi*t/d),.5)
    write('light_hum',8,lambda t,d,r: .45*math.sin(2*math.pi*60*t)+.15*math.sin(2*math.pi*120*t)+.05*r.uniform(-1,1),.38,True)
    write('city_rain',8,lambda t,d,r: r.uniform(-1,1)*(.38+.1*math.sin(2*math.pi*t/8))+.08*math.sin(2*math.pi*43*t),.38,True)


if __name__=='__main__':main()
