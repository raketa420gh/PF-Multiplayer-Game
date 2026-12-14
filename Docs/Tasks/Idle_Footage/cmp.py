import cv2,numpy as np,sys
folder=sys.argv[1]; out=sys.argv[2]; views=[int(v) for v in sys.argv[3].split(',')] if len(sys.argv)>3 else [200,520,700,1150]
cols=sys.argv[4] if len(sys.argv)>4 else 'abo'
c=cv2.VideoCapture('D:/GameDevelopment/idle_anim_ref.mp4')
rows=[]
for f in views:
    c.set(cv2.CAP_PROP_POS_FRAMES,f); ok,im=c.read()
    r=cv2.imread('%s/r_%d.png'%(folder,f)); r=cv2.resize(r,(1920,1080),interpolation=cv2.INTER_LINEAR)
    x0,x1,y0,y1=600,1260,150,1080
    a=im[y0:y1,x0:x1]; b=r[y0:y1,x0:x1]
    a=cv2.convertScaleAbs(a,alpha=1.3,beta=10)
    bi=b.astype(int); bg=np.abs(bi-31).sum(2)<40; floor=(bi.min(2)>150)&((bi.max(2)-bi.min(2))<45)
    m=(~bg&~floor).astype(np.uint8)*255; m=cv2.morphologyEx(m,cv2.MORPH_OPEN,np.ones((5,5),np.uint8))
    cnt,_=cv2.findContours(m,cv2.RETR_EXTERNAL,cv2.CHAIN_APPROX_NONE)
    ov=a.copy(); cv2.drawContours(ov,[k for k in cnt if cv2.contourArea(k)>2000],-1,(0,255,0),2)
    t={'a':a,'b':b,'o':ov}
    rows.append(np.hstack([cv2.resize(t[k],(330,465)) for k in cols]))
img=np.vstack(rows) if len(sys.argv)<=5 else np.hstack(rows)
cv2.imwrite(out,img,[cv2.IMWRITE_JPEG_QUALITY,85])
