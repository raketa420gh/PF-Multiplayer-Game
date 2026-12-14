import cv2,sys,numpy as np,mediapipe as mp
from mediapipe.tasks import python as mpp
from mediapipe.tasks.python import vision
src=sys.argv[1]; out=sys.argv[2]
X0,Y0,X1,Y1=420,60,1440,1080
opt=vision.PoseLandmarkerOptions(base_options=mpp.BaseOptions(model_asset_path='pose_heavy.task'),running_mode=vision.RunningMode.VIDEO,num_poses=1,min_pose_detection_confidence=0.3,min_tracking_confidence=0.3)
lm=vision.PoseLandmarker.create_from_options(opt)
c=cv2.VideoCapture(src); n=int(c.get(cv2.CAP_PROP_FRAME_COUNT))
res=np.full((n,33,4),np.nan,np.float32); wl=np.full((n,33,3),np.nan,np.float32)
for i in range(n):
    ok,im=c.read()
    if not ok: break
    crop=cv2.cvtColor(im[Y0:Y1,X0:X1],cv2.COLOR_BGR2RGB)
    # pad bottom: feet touch the frame edge
    crop=cv2.copyMakeBorder(crop,0,120,0,0,cv2.BORDER_CONSTANT,value=(30,30,30))
    r=lm.detect_for_video(mp.Image(image_format=mp.ImageFormat.SRGB,data=np.ascontiguousarray(crop)),int(i*1000/60))
    if r.pose_landmarks:
        h,w=crop.shape[:2]
        res[i]=[(p.x*w+X0,p.y*h+Y0,p.z*w,p.visibility) for p in r.pose_landmarks[0]]
        wl[i]=[(p.x,p.y,p.z) for p in r.pose_world_landmarks[0]]
np.savez(out,lm=res,wl=wl)
print('detected',int(np.isfinite(res[:,0,0]).sum()),'of',n)
