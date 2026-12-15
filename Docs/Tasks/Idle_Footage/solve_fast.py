import numpy as np,sys
from scipy.optimize import least_squares
from scipy.sparse import lil_matrix
import time
d=np.load(sys.argv[1]); L=d['lm']; W=d['wl']; n=len(L)
# motion per frame to find rotations
mv=np.r_[0,np.abs(np.diff(L[:,[11,12,23,24],0],axis=0)).mean(1)]
rot=np.convolve(mv>0.6,np.ones(9),'same')>0
frames=[f for f in range(n) if (rot[f] and f%3==0) or (not rot[f] and f%16==0)]
print('frames',len(frames),'rot frames',int(rot.sum()))
J=[0,2,5,7,8,11,12,13,14,15,16,17,18,19,20,21,22,23,24,25,26,27,28,29,30,31,32]
obs=L[frames][:,J,:2]; vis=(L[frames][:,J,3]>0.5)&(L[frames][:,J,1]<1068)
def yaw0(f):
    w=W[f]; v=w[23]-w[24]; return np.arctan2(v[2],v[0])
th0=np.unwrap([yaw0(f) for f in frames]); th0-=th0[0]
def proj(X,th,cam):
    f,h,dist,phi,x0=cam
    c,s=np.cos(th)[:,None],np.sin(th)[:,None]
    x=c*X[None,:,0]+s*X[None,:,2]+x0; z=-s*X[None,:,0]+c*X[None,:,2]+dist; y=X[None,:,1]-h
    cp,sp=np.cos(phi),np.sin(phi)
    yc=cp*y+sp*z; zc=-sp*y+cp*z
    return 960+f*x/zc, 540-f*yc/zc
def unpack(p):
    cam=p[:5]; th=np.r_[0,p[5:5+len(frames)-1]]; X=p[5+len(frames)-1:].reshape(-1,3); return cam,th,X
def res(p):
    cam,th,X=unpack(p); u,v=proj(X,th,cam)
    r=np.stack([(u-obs[:,:,0]),(v-obs[:,:,1])],-1)*vis[:,:,None]
    hip=X[J.index(23)],X[J.index(24)]; kn=X[J.index(25)],X[J.index(26)]; an=X[J.index(27)],X[J.index(28)]
    leg=sum(np.linalg.norm(a-b) for a,b in ((hip[0],kn[0]),(kn[0],an[0]),(hip[1],kn[1]),(kn[1],an[1])))/2
    return np.r_[r.ravel(),(leg-LEG)*2000,(cam[0]/cam[2]-FD)*0]
LEG=0.88
best=None
nF=len(frames); nJ=len(J); nP=5+nF-1+3*nJ
SP=lil_matrix((nF*nJ*2+2,nP),dtype=int); SP[:,:5]=1; SP[-2:,:]=1
for i in range(nF):
    for j in range(nJ):
        r0=(i*nJ+j)*2
        if i: SP[r0:r0+2,5+i-1]=1
        SP[r0:r0+2,5+nF-1+3*j:5+nF-1+3*j+3]=1
SP=SP.tocsr()
for sign in (1,-1):
  for f0,d0 in ((1575,3.5),(2500,5.5)):
    w=W[frames[0]][J]
    X0=np.stack([w[:,0],-w[:,1]+0.95,sign*w[:,2]],1)
    p0=np.r_[f0,1.0,d0,0.118,0.0,sign*th0[1:],X0.ravel()]
    FD=0
    r=least_squares(res,p0,loss='soft_l1',f_scale=4,max_nfev=150,jac_sparsity=SP,x_scale='jac')
    cam,th,X=unpack(r.x); u,v=proj(X,th,cam)
    e=np.sqrt(((u-obs[:,:,0])**2+(v-obs[:,:,1])**2)[vis])
    print(time.process_time(),flush=True)
    print('sign',sign,'init',f0,d0,'cost %.0f rms %.2f med %.2f'%(r.cost,np.sqrt((e**2).mean()),np.median(e)),'cam',np.round(cam,3))
    if best is None or r.cost<best[0]: best=(r.cost,r.x)
cam,th,X=unpack(best[1])
np.savez(sys.argv[2],cam=cam,th=th,X=X,J=J,frames=frames)
print('theta deg at frames', [(frames[i],round(float(np.degrees(th[i])),1)) for i in range(0,len(frames),12)])
