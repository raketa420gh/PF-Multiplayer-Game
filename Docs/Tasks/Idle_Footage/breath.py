import numpy as np
from scipy.signal import savgol_filter
d=np.load('fists.npz'); L=d['lm']
names={0:'nose',11:'Lsh',12:'Rsh',13:'Lelb',14:'Relb',15:'Lwr',16:'Rwr',19:'Lidx',20:'Ridx',23:'Lhip',24:'Rhip',25:'Lknee',26:'Rknee'}
for a,b in ((20,450),(640,980),(1045,1283)):
    seg=L[a:b,:,:2]; t=np.arange(b-a)
    print('segment',a,b)
    for j,nm in names.items():
        s=savgol_filter(seg[:,j,:],15,2,axis=0); s=s-s.mean(0)
        # dominant period by autocorr of y
        out=[]
        for k in (0,1):
            y=s[:,k]; ac=np.correlate(y,y,'full')[len(y)-1:]; ac/=ac[0]
            # first local max after first zero crossing
            z=np.argmax(ac<0) if (ac<0).any() else 0
            p=z+np.argmax(ac[z:z+250]) if z>0 else 0
            out.append('%s p2p %.1f px period %d (ac %.2f)'%('xy'[k],y.max()-y.min(),p,ac[p] if p else 0))
        print(' %-6s'%nm,' | '.join(out))
