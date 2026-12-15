import numpy as np,sys
S=float(sys.argv[1]); out=sys.argv[2]; views=[int(v) for v in sys.argv[3].split(',')]; hip=np.array([0,0,-.011])
s=np.load('sol.npz'); X=s['X']; J=list(s['J']); cam=s['cam']; th=s['th']; fr=list(s['frames']); f,h,d,phi,x0=cam
b=np.load('bow.npz'); B=dict(zip(b['names'],b['B'])); bt=dict(zip(b['fs'],b['t']))
E={j:X[i] for i,j in enumerate(J)}; up=np.array([0,1.,0]); aim=B['stir']-B['butt']; aim[1]=0; aim/=np.linalg.norm(aim); right=np.cross(up,aim)
gr=min(E[k][1] for k in (29,30,31,32)); org=(E[23]+E[24])/2
D=lambda v: np.array([v@right,v[1],v@aim])
def inv(t,v): c,q=np.cos(t),np.sin(t); return np.array([c*v[0]-q*v[2],v[1],q*v[0]+c*v[2]])
cp,sp=np.cos(phi),np.sin(phi); L=['fov %.3f'%np.degrees(2*np.arctan(540/f))]
for v in views:
    t=bt.get(v, np.interp(v,fr,th)); C=inv(t,np.array([-x0,h,-d]))-org; C[1]+=org[1]-gr
    L.append('%d '%v+' '.join('%.4f'%q for q in [*(D(C)*S+hip),*D(inv(t,np.array([0,-sp,cp]))),*D(inv(t,np.array([0,cp,sp])))]))
L.append('fp 0 1.632 0.14 0 0 1 0 1 0 75')
open(out,'w').write('\n'.join(L)+'\n')
