"""Local procedural field recordings for Marine Drive. Run as a script to bake with NumPy."""
from pathlib import Path
import math
root=Path(__file__).resolve().parent/'sfx'

def bake():
    import wave
    import numpy as np
    root.mkdir(exist_ok=True)
    rng=np.random.default_rng(4126)
    rate=24000
    def clock(seconds):return np.arange(int(rate*seconds))/rate
    def hiss(t,low,high):
        f=np.fft.rfftfreq(len(t),1/rate)
        spectrum=np.fft.rfft(rng.standard_normal(len(t)))
        spectrum*=1/np.sqrt(1+(f/high)**4)/np.sqrt(1+(low/(f+.0001))**4)
        result=np.fft.irfft(spectrum,n=len(t))
        return result/np.std(result)
    def save(name,data):
        signal=np.asarray(data)
        with wave.open(str(root/(name+'.wav')),'wb') as out:
            out.setparams((1,2,rate,0,'NONE','NONE'))
            out.writeframes((signal/np.max(abs(signal))*31000).astype('<i2').tobytes())

    # Periodic swell. Different periods for the wash and the shore break.
    tau=2*np.pi
    t=clock(19)
    surf=.32*hiss(t,62,620)
    foam=hiss(t,720,5300)
    for onset,amp,width in [(1,.92,1.8),(6.5,.61,1.5),(8.4,.42,1.1),(13,1.04,1.9),(16.9,.35,1.6)]:
        d=(t-onset)%19
        surf+=amp*(1-np.exp(-d/.22))*np.exp(-d/width)*(foam+hiss(t,74,344))
        surf+=amp*.53*np.exp(-d/1.3)*hiss(t,58,122)
    save('surf',surf)
    t=clock(13)
    save('breeze',hiss(t,80,980)*(.8+.21*np.sin(tau*4*t/13)+.18*np.sin(tau*3*t/13))+.22*hiss(t,1700,5600))
    t=clock(11)
    rain=.31*hiss(t,990,6400)+.12*hiss(t,130,450)
    droplet=clock(.036)
    for _ in range(730):
        onset=rng.integers(0,len(t)-len(droplet))
        f=rng.uniform(750,3700)
        rain[onset:onset+len(droplet)] += np.exp(-droplet*173)*np.sin(tau*f* droplet*(1+droplet*15))*rng.uniform(.17,.85)
    save('rain',rain)
    t=clock(2)
    save('horn',sum(np.sin(tau*f*t)+.33*np.sin(tau*2*f*t)+.17*np.sin(tau*3*f*t) for f in (393,492)))
    for bike in (False,True):
        # Two revolutions per firing cycle. Low and high ranges overlap at 3,600 rpm.
        for high in (False,True):
            base=(120 if bike else 90) if high else (40 if bike else 32)
            shaft=tau*base*t+.027*np.sin(tau*5*t)
            pulse=shaft*(2 if bike else 3)
            engine=.58*np.sin(pulse)+.25*np.sin(shaft)+.16*np.sin(shaft*.5)
            for order in range(2,10):
                engine+=.39*np.sin(pulse*order+.19*order*np.sin(shaft))/(order**.94)
            engine+=.058*hiss(t,73,790)*(1+.4*np.sin(pulse))
            save(('bike' if bike else 'gt')+('hi' if high else 'lo'),engine)
    t=clock(3)
    save('road',hiss(t,94,490)+.32*hiss(t,1600,3100))
    for i in range(3):
        t=clock(.27)
        step=.66*hiss(t,42,187)*np.exp(-t*22)+.24*hiss(t,377,1129)*np.exp(-t*28)
        step+=.24*hiss(t,730,4970)*np.exp(-abs(t-.079)*53)
        save('step'+str(i),step*(1-np.exp(-t*280)))

class Sound:
    def __init__(self,base):
        from panda3d.core import Filename
        self.bank={}
        self.stride=0
        self.count=0
        self.horn=False
        self.volume=.82
        for name in ('rain','surf','breeze','horn','bikelo','bikehi','gtlo','gthi','road','step0','step1','step2'):
            path=root/(name+'.wav')
            if not path.exists(): continue
            s=base.loader.loadSfx(Filename.fromOsSpecific(str(path)))
            if not s:continue
            self.bank[name]=s
            if not name.startswith('step'):
                s.setLoop(True)
                s.setVolume(0)
                s.play()
    def update(self,dt,speed_kmh,rpm,bike,driving,horn,rain,walking,sea_distance):
        def mix(name,vol,rate=1):
            s=self.bank.get(name)
            if s:
                s.setVolume(min(1,vol*self.volume))
                s.setPlayRate(max(.38,min(2.45,rate)))
        cabin=.43 if driving and not bike else 1
        mix('surf',cabin*.63/(1+(abs(sea_distance)/21)**1.38))
        mix('rain',cabin*rain*.66)
        mix('breeze',cabin*(.078+min(.42,abs(speed_kmh)*.0027)))
        mix('horn',.41 if horn else 0)
        mix('road',min(abs(speed_kmh)*.0031,.35) if driving else 0,.72+abs(speed_kmh)*.004)
        for isbike,n in [(True,'bike'),(False,'gt')]:
            level=(.29+min(.24,rpm*.00004)) if driving and isbike==bike and rpm>50 else 0
            high=max(0,min(1,(rpm-(3600 if isbike else 2850))/1600))
            mix(n+'lo',level*math.sqrt(1-high),rpm/(2400 if isbike else 1920))
            mix(n+'hi',level*math.sqrt(high),rpm/(7200 if isbike else 5400))
        if walking and not driving:
            self.stride-=dt
            if self.stride<=0:
                self.stride=.418
                self.count=(self.count+1)%3
                key='step'+str(self.count)
                mix(key,.37,.92+self.count*.055)
                if key in self.bank:self.bank[key].play()
        else:self.stride=0

if __name__=='__main__':bake()

