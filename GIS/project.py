"""Generate a local metric center line, using WGS84 radii at the local origin.
Source and derived geographical data © OpenStreetMap contributors, ODbL 1.0."""
from pathlib import Path
import numpy as np
root=Path(__file__).parent
lat,lon=np.genfromtxt(root/'source.csv',delimiter=',',skip_header=1,usecols=(2,3)).T
phi=np.radians(lat[0])
e2=.00669437999014
d=1-e2*np.sin(phi)**2
x=np.radians(lon-lon[0])*6378137*np.cos(phi)/np.sqrt(d)
z=np.radians(lat-lat[0])*6378137*(1-e2)/d**1.5
s=np.r_[0,np.cumsum(np.hypot(np.diff(x),np.diff(z)))]
N=round(s[-1]/16)
def smooth(v):
 q=np.linspace(0,s[-1],N+1)
 a=np.interp(q,s,v)
 for i in range(8):
  a[1:-1]=.25*a[:-2]+.5*a[1:-1]+.25*a[2:]
 return a
x,z=smooth(x),smooth(z)
t=np.arctan2(np.gradient(x),np.gradient(z))
x+=5.25*np.cos(t)
z-=5.25*np.sin(t)
x-=x[0]
z-=z[0]
s=np.r_[0,np.cumsum(np.hypot(np.diff(x),np.diff(z)))]
print('Length',s[-1],'step',s[-1]/N,'endpoint',x[-1],z[-1],'max curvature',np.max(abs(np.diff(t)))/16)
q=np.arange(0,s[-1],16)
xx,zz=np.interp(q,s,x),np.interp(q,s,z)
np.savetxt(root/'centerline.csv',np.c_[q,xx,zz],delimiter=',',fmt='%.3f',header='meters,east,north')
print(len(q),q[-1])
p=root/'../UnityProject/Assets/Scripts/Coast.cs'
if p.exists():
 a,b=p.read_text().split('// ROUTE BEGIN')
 tail=b.split('// ROUTE END')[1]
 p.write_text(a+'// ROUTE BEGIN\n'+''.join('new Vector3(%.3ff,0,%.3ff),\n'%pair for pair in zip(xx,zz))+'// ROUTE END'+tail)
