import cv2,sys,numpy as np
src,out,start,end,n,cols,w=sys.argv[1],sys.argv[2],int(sys.argv[3]),int(sys.argv[4]),int(sys.argv[5]),int(sys.argv[6]),int(sys.argv[7])
crop=[int(v) for v in sys.argv[8].split(',')] if len(sys.argv)>8 else None
c=cv2.VideoCapture(src)
tiles=[]
for f in np.linspace(start,end,n).astype(int):
    c.set(cv2.CAP_PROP_POS_FRAMES,int(f)); ok,im=c.read()
    if not ok: continue
    if crop: im=im[crop[1]:crop[3],crop[0]:crop[2]]
    h=int(im.shape[0]*w/im.shape[1]); im=cv2.resize(im,(w,h),interpolation=cv2.INTER_AREA)
    cv2.putText(im,str(f),(4,18),cv2.FONT_HERSHEY_SIMPLEX,0.55,(0,255,255),2)
    tiles.append(im)
rows=[np.hstack(tiles[i:i+cols]+[np.zeros_like(tiles[0])]*(cols-len(tiles[i:i+cols]))) for i in range(0,len(tiles),cols)]
cv2.imwrite(out,np.vstack(rows),[cv2.IMWRITE_JPEG_QUALITY,85])
