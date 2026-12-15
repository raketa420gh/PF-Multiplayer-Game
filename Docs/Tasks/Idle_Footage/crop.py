import cv2,sys,numpy as np
c=cv2.VideoCapture('D:/GameDevelopment/animations_refs/crossbow_idle_anim_ref.mp4')
rows=[]
for a in sys.argv[2:]:
    f,x,y,w,h=[int(v) for v in a.split(',')]
    c.set(1,f); ok,im=c.read(); im=cv2.convertScaleAbs(im[y:y+h,x:x+w],alpha=1.7,beta=15)
    k=950/w; im=cv2.resize(im,None,fx=k,fy=k,interpolation=cv2.INTER_CUBIC)
    for gx in range((x//50+1)*50,x+w,50):
        X=int((gx-x)*k); cv2.line(im,(X,0),(X,im.shape[0]),(90,90,0),1); cv2.putText(im,str(gx),(X+2,12),0,0.42,(0,255,255),1)
    for gy in range((y//50+1)*50,y+h,50):
        Y=int((gy-y)*k); cv2.line(im,(0,Y),(950,Y),(90,90,0),1); cv2.putText(im,str(gy),(2,Y-2),0,0.42,(0,255,255),1)
    cv2.putText(im,str(f),(40,40),0,0.9,(0,0,255),2)
    rows.append(im)
H=max(r.shape[0] for r in rows); rows=[cv2.copyMakeBorder(r,0,H-r.shape[0],0,0,0) for r in rows]
if len(rows)%2: rows.append(rows[0]*0)
cv2.imwrite(sys.argv[1],np.vstack([np.hstack(rows[i:i+2]) for i in range(0,len(rows),2)]),[1,88])
