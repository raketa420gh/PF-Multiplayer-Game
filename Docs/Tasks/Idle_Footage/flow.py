# optical tracking of small patches: the detector's jitter is bigger than the breath
import cv2,numpy as np
from scipy.signal import savgol_filter
V='D:/GameDevelopment/animations_refs/crossbow_idle_anim_ref.mp4'
for a,b,pts in ((200,362,dict(nut=(1165,231),knot=(1325,250),butt=(905,250),lev=(1125,275),sho=(800,215),beard=(950,190),waist=(870,490),lelb=(1080,330))),(440,740,dict(stir=(860,270),rtip=(640,262),ltip=(1125,275),brow=(965,100),waist=(960,490))),(840,1015,dict(ltip=(645,250),waist=(1000,505),rsh=(1140,215)))):
    c=cv2.VideoCapture(V); c.set(1,a); ok,im=c.read(); p=cv2.cvtColor(im,6); P=np.array(list(pts.values()),np.float32).reshape(-1,1,2); ref=p.copy(); T=[]
    for f in range(a,b):
        if f>a: ok,im=c.read()
        g=cv2.cvtColor(im,6); q,st,e=cv2.calcOpticalFlowPyrLK(ref,g,P,None if f==a else prev.copy(),winSize=(31,31),maxLevel=2,flags=0 if f==a else cv2.OPTFLOW_USE_INITIAL_FLOW); prev=q; T.append(q[:,0]-P[:,0])
    T=np.array(T)
    print('seg',a,b)
    for i,n in enumerate(pts):
        s=savgol_filter(T[:,i],11,2,axis=0); y=s[:,1]; y=y-y.mean(); ac=np.correlate(y,y,'full')[len(y)-1:]; ac/=ac[0]; z=np.argmax(ac<0) if (ac<0).any() else 0; pr=z+np.argmax(ac[z:z+200]) if z else 0
        print('  %-6s x p2p %.1f  y p2p %.1f  period %d (%.2f)  y low(frame) %s'%(n,np.ptp(s[:,0]),np.ptp(y),pr,ac[pr],[int(a+k) for k in range(1,len(y)-1) if y[k]>y[k-1] and y[k]>=y[k+1] and y[k]>y.max()*.5]))
