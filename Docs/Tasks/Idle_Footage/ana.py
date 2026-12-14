import numpy as np,sys
s=np.load(sys.argv[1]); X=s['X'].copy(); J=list(s['J']); cam=s['cam']; th=s['th']
N={0:'nose',2:'Leye',5:'Reye',7:'Lear',8:'Rear',11:'Lsh',12:'Rsh',13:'Lelb',14:'Relb',15:'Lwr',16:'Rwr',17:'Lpinky',18:'Rpinky',19:'Lindex',20:'Rindex',21:'Lthumb',22:'Rthumb',23:'Lhip',24:'Rhip',25:'Lknee',26:'Rknee',27:'Lank',28:'Rank',29:'Lheel',30:'Rheel',31:'Ltoe',32:'Rtoe'}
P={N[j]:X[i] for i,j in enumerate(J)}
# camera-frame depth check at frame 0: z = X.z + dist (theta=0)
print('cam',np.round(cam,3),' depth frame0 Lank %.2f Rank %.2f (smaller = nearer)'%(P['Lank'][2],P['Rank'][2]))
up=np.array([0,1.,0])
ears=(P['Lear']+P['Rear'])/2; fwd=P['nose']-ears; fwd[1]=0; fwd/=np.linalg.norm(fwd)
chir=np.dot(np.cross(up,fwd),P['Rsh']-P['Lsh'])
print('chirality (should be >0):',round(float(chir),3))
if len(sys.argv)>2 and sys.argv[2]=='flip':
    pass
right=np.cross(up,fwd)
ground=min(P[k][1] for k in ('Lheel','Ltoe','Rtoe','Rheel'))
org=(P['Lhip']+P['Rhip'])/2
def loc(p): q=p-org; return np.array([np.dot(q,right),p[1]-ground,np.dot(q,fwd)])
Q={k:loc(v) for k,v in P.items()}
for k in N.values(): print('%-7s x %+.3f y %.3f z %+.3f'%(k,*Q[k]))
def yaw(a,b):
    v=Q[b]-Q[a]; return np.degrees(np.arctan2(-v[2],v[0]))  # yaw of the L->R line: + = turned right (right side back)
print('pelvis yaw %.1f  shoulders yaw %.1f  (deg, + = turned to the right)'%(yaw('Lhip','Rhip'),yaw('Lsh','Rsh')))
def ln(a,b): return np.linalg.norm(Q[a]-Q[b])
print('lengths: Lthigh %.3f Lshin %.3f Rthigh %.3f Rshin %.3f Lupper %.3f Lfore %.3f Rupper %.3f Rfore %.3f shoulders %.3f hips %.3f'%(ln('Lhip','Lknee'),ln('Lknee','Lank'),ln('Rhip','Rknee'),ln('Rknee','Rank'),ln('Lsh','Lelb'),ln('Lelb','Lwr'),ln('Rsh','Relb'),ln('Relb','Rwr'),ln('Lsh','Rsh'),ln('Lhip','Rhip')))
def ang(a,b,c):
    u=Q[a]-Q[b]; v=Q[c]-Q[b]; return np.degrees(np.arccos(np.dot(u,v)/np.linalg.norm(u)/np.linalg.norm(v)))
print('angles: Lknee %.0f Rknee %.0f Lelbow %.0f Relbow %.0f'%(ang('Lhip','Lknee','Lank'),ang('Rhip','Rknee','Rank'),ang('Lsh','Lelb','Lwr'),ang('Rsh','Relb','Rwr')))
for s_ in 'LR':
    v=Q[s_+'toe']-Q[s_+'heel']; print(s_,'foot yaw %.0f pitch %.0f len %.3f'%(np.degrees(np.arctan2(v[0],v[2])),np.degrees(np.arcsin(v[1]/np.linalg.norm(v))),np.linalg.norm(v)))
head_fwd_deg=np.degrees(np.arctan2(fwd[0],fwd[2])); print('head dir in solve frame (deg from +z toward +x): %.1f ; theta0=0 means camera sees from -z'%head_fwd_deg)
np.save('Q.npy',Q,allow_pickle=True)
