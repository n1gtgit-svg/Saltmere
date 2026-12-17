"""Original loopable ambience. Synthesise in the frequency domain, then encode as mono Vorbis."""
import numpy as np,subprocess
from pathlib import Path
out=Path(__file__).resolve().parents[1]/'Assets/Resources'
rng=np.random.default_rng(6602)
rate=24000;n=rate*18;t=np.arange(n)/rate
f=np.fft.rfftfreq(n,1/rate)
def noise(lo,hi):
 spectrum=rng.normal(size=len(f))+1j*rng.normal(size=len(f))
 y=np.fft.irfft(spectrum/np.sqrt(1+(lo/(f+.1))**6)/np.sqrt(1+(f/hi)**5))
 return y/np.std(y)
def wave(cycles):return np.sin(t*cycles*np.pi/9)
def save(name,y):
 y=np.tanh(y/np.std(y)*.19)
 subprocess.run(['ffmpeg','-loglevel','error','-y','-f','f32le','-ar',str(rate),'-ac','1','-i','-','-c:a','libvorbis','-q:a','2',str(out/(name+'.ogg'))],input=y.astype('<f4').tobytes(),check=True)
wind=noise(65,345)*(.76+.18*wave(2)+.18*wave(3))+.11*noise(500,1800)*(.62+.3*wave(5))
save('CoastWind',wind)
surf=noise(50,350)*(.48+.19*wave(4)+.09*wave(7))
for j in range(5):
 u=(t-3.54*j)%18
 surf+=noise(490,5100)*(.94+.3*wave(3))*(1-np.exp(-6*u))*np.exp(-u*.87)
save('TidalWash',surf)
rain=noise(100,4800)*(.87+.08*wave(3))+.46*noise(220,650)
for j in range(780):
 u=np.arange(660)/rate
 rain[(rng.integers(n)+np.arange(660))%n]+=rng.uniform(.4,2.4)*np.sin(2*np.pi*rng.uniform(820,3130)*u)*np.exp(-u*152)
save('RainRoof',rain)
save('CityHum',noise(44,176)*.51+noise(170,810)*(.19+.078*wave(3))+wave(1800)*.05+wave(2700)*.043)
