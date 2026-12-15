import numpy as np
from scipy.optimize import least_squares
s=np.load('sol.npz'); cam=s['cam']; frames=list(s['frames']); th=s['th']; X=s['X']; J=list(s['J']); L=np.load('xb.npz')['lm']
P={'rtip':{0:(1150,268),300:(1328,250),408:(757,267),600:(635,263)},
'ltip':{408:(1233,272),600:(1130,275),765:(805,275),780:(637,268),795:(605,262),900:(645,250)},
'nut':{0:(1120,230),300:(1165,231),765:(768,228),780:(750,227),795:(785,224)},
'butt':{300:(905,250),765:(960,250)},
'stir':{0:(1362,259),300:(1395,250),408:(1020,272),600:(870,270)}}
fs=sorted({f for p in P.values() for f in p}); names=list(P)
def proj(x,t):
    f,h,d,phi,x0=cam; c,S=np.cos(t),np.sin(t)
    a=c*x[...,0]+S*x[...,2]+x0; z=-S*x[...,0]+c*x[...,2]+d; y=x[...,1]-h
    cp,sp=np.cos(phi),np.sin(phi); yc=cp*y+sp*z; zc=-sp*y+cp*z
    return np.stack([960+f*a/zc,540-f*yc/zc],-1)
t0=np.interp(fs,frames,th)
body=[J.index(j) for j in (0,11,12,13,14,15,16,23,24,25,26,27,28)]
def res(p,full=False):
    t=p[:len(fs)]; B=p[len(fs):].reshape(-1,3); r=[];lab=[]
    for i,n in enumerate(names):
        for f,uv in P[n].items():
            e=proj(B[i],t[fs.index(f)])-uv; r+=list(e); lab.append((n,f,np.round(e,1)))
    for k,f in enumerate(fs):
        e=(proj(X[body],t[k])-L[f][[J[b] for b in body],:2])*(L[f][[J[b] for b in body],3:4]>.8)
        r+=list((e*0.15).ravel())
    return lab if full else np.array(r)
mid=(X[J.index(15)]+X[J.index(16)])/2
r=least_squares(res,np.r_[t0,np.tile(mid,len(names))],loss='soft_l1',f_scale=3)
t=r.x[:len(fs)]; B=r.x[len(fs):].reshape(-1,3)
for l in res(r.x,True): print(*l)
print('yaw',[(f,round(np.degrees(a),1),round(np.degrees(b),1)) for f,a,b in zip(fs,t0,t)])
up=np.array([0,1.,0]); D=dict(zip(names,B))
E={J[i]:X[i] for i in range(len(J))}
ears=(E[7]+E[8])/2; hf=E[0]-ears; hf[1]=0; hf/=np.linalg.norm(hf)
aim=D['stir']-D['butt']; print('aim vs head deg', np.degrees(np.arctan2(np.cross(hf,aim)@up,hf@aim)),'elev',np.degrees(np.arcsin(aim[1]/np.linalg.norm(aim))),'len',np.linalg.norm(aim))
pr=D['rtip']-D['ltip']; print('prod len',np.linalg.norm(pr),'angle to aim',np.degrees(np.arccos(pr@aim/np.linalg.norm(pr)/np.linalg.norm(aim))),'rise R',np.degrees(np.arcsin(pr[1]/np.linalg.norm(pr))))
np.savez('bow.npz',B=B,names=names,fs=fs,t=t)
fwd=aim.copy(); fwd[1]=0; fwd/=np.linalg.norm(fwd); right=np.cross(up,fwd)
gr=min(E[k][1] for k in (29,30,31,32)); org=(E[23]+E[24])/2
print('AIM FRAME (z=aim)')
Q=lambda q: np.round([ (q-org)@right, q[1]-gr, (q-org)@fwd],3)
for n in names: print(n,Q(D[n]))
N={0:'nose',7:'Lear',8:'Rear',11:'Lsh',12:'Rsh',13:'Lelb',14:'Relb',15:'Lwr',16:'Rwr',17:'Lpinky',18:'Rpinky',19:'Lidx',20:'Ridx',21:'Lth',22:'Rth',23:'Lhip',24:'Rhip',25:'Lkn',26:'Rkn',27:'Lank',28:'Rank',29:'Lheel',30:'Rheel',31:'Ltoe',32:'Rtoe'}
for k,n in N.items():
    e=np.array([proj(E[k],a)-L[f][k,:2] for f,a in zip(frames,th) if L[f][k,3]>.8 and abs(f%8)==0]); print(n,Q(E[k]),'med px',np.round(np.median(np.linalg.norm(e,axis=1)),1) if len(e) else None)
