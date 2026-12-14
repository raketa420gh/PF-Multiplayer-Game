import numpy as np,sys
S=float(sys.argv[1]) if len(sys.argv)>1 else 0.89
s=np.load('sol.npz'); X=s['X']; J=list(s['J']); cam=s['cam']; th=s['th']; frames=list(s['frames'])
f,h,dist,phi,x0=cam
P={j:X[i] for i,j in enumerate(J)}
up=np.array([0,1.,0]); ears=(P[7]+P[8])/2; fwd=P[0]-ears; fwd[1]=0; fwd/=np.linalg.norm(fwd); right=np.cross(up,fwd)
ground=min(P[k][1] for k in (29,31,30,32)); org=(P[23]+P[24])/2
def toQ(p): q=p-org; return np.array([q@right,p[1]-ground,q@fwd])*S
def dirQ(v): return np.array([v@right,v[1],v@fwd])
def Ryinv(t,v):
    c,s_=np.cos(t),np.sin(t)  # inverse of x'=c x + s z ; z'=-s x + c z
    return np.array([c*v[0]-s_*v[2],v[1],s_*v[0]+c*v[2]])
cp,sp=np.cos(phi),np.sin(phi)
out=[]
for fr in (200,520,700,1150):
    i=min(range(len(frames)),key=lambda k:abs(frames[k]-fr)); t=th[i]
    C=Ryinv(t,np.array([-x0,h,-dist])); F=Ryinv(t,np.array([0,-sp,cp])); U=Ryinv(t,np.array([0,cp,sp]))
    out.append('%d %s %s %s'%(fr,' '.join('%.4f'%v for v in toQ(C)),' '.join('%.4f'%v for v in dirQ(F)),' '.join('%.4f'%v for v in dirQ(U))))
open('cams.txt','w').write('fov %.3f\n'%np.degrees(2*np.arctan(540/f))+'\n'.join(out)+'\n')
print(open('cams.txt').read())
N={0:'nose',2:'Leye',5:'Reye',7:'Lear',8:'Rear',11:'Lsh',12:'Rsh',13:'Lelb',14:'Relb',15:'Lwr',16:'Rwr',17:'Lpinky',18:'Rpinky',19:'Lindex',20:'Rindex',21:'Lthumb',22:'Rthumb',23:'Lhip',24:'Rhip',25:'Lknee',26:'Rknee',27:'Lank',28:'Rank',29:'Lheel',30:'Rheel',31:'Ltoe',32:'Rtoe'}
for j in J: print('%-7s %+.3f %.3f %+.3f'%(N[j],*toQ(P[j])))
