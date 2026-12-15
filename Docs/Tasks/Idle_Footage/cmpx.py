import cv2,numpy as np,sys
folder,out,views=sys.argv[1],sys.argv[2],[int(v) for v in sys.argv[3].split(',')]
box=[int(v) for v in sys.argv[4].split(',')] if len(sys.argv)>4 else (560,1420,0,1080)
W=int(sys.argv[5]) if len(sys.argv)>5 else 330
c=cv2.VideoCapture('D:/GameDevelopment/animations_refs/crossbow_idle_anim_ref.mp4'); cols=[]
for f in views:
    c.set(1,f); ok,im=c.read(); r=cv2.imread('%s/r_%d.png'%(folder,f)); r=cv2.resize(r,(1920,1080))
    x0,x1,y0,y1=box; a=cv2.convertScaleAbs(im[y0:y1,x0:x1],alpha=1.5,beta=12); b=r[y0:y1,x0:x1]
    ov=cv2.addWeighted(a,.55,b,.45,0); h=int(W*(y1-y0)/(x1-x0))
    cols.append(np.vstack([cv2.resize(t,(W,h),interpolation=cv2.INTER_AREA) for t in (a,b,ov)]))
cv2.imwrite(out,np.hstack(cols),[1,88])
