// New weights, joints and flat feet for the Tripo auto-rigged skeleton (model units: 0.97 tall, T-pose, +Z ahead)
import * as T from 'three';const V=T.Vector3,Q=T.Quaternion;
const ss=(a,b,x)=>{const t=Math.max(0,Math.min(1,(x-a)/(b-a)));return t*t*(3-2*t)};
export function rerig(BN,par,rest,pos,nor,si,sw,legacy){
  const n=pos.count,B=k=>BN.indexOf(k),W=[];
  for(const s of['Left','Right']){const k=s==='Left'?1:-1;rest[B(s+'_UpperLeg')].set(.060*k,.508,-.007);rest[B(s+'_LowerLeg')].set(.048*k,.318,.003);rest[B(s+'_Foot')].set(.045*k,.084,-.022);}
  for(let i=0;i<n;i++){const x=pos.getX(i),y=pos.getY(i),z=pos.getZ(i),a=Math.abs(x),S=x>0?'Left_':'Right_';const w={},put=(k,v)=>{if(v>0)w[k]=(w[k]||0)+v};
    const old=()=>{let t=0;const o={};for(let j=0;j<4;j++){let k=BN[si.getComponent(i,j)],v=sw.getComponent(i,j);if(/Shoulder|Chest|Spine|Neck|Head|Hips/.test(k))k=S+'UpperArm';v=v*v;o[k]=(o[k]||0)+v;t+=v}for(const k in o)put(k,o[k]/t)};
    const femur=y<.43||(a>.0535&&y<.5145&&!(Math.abs(z+.008)>.015&&y>.5&&a<.066));
    if(a>.104&&y>.65)old();
    else if(y<.60&&(y<.575||a>.022)){
      if(!femur)put('Hips',1);
      else{const knee=ss(.330,.306,y),ank=ss(.092,.080,y);put(S+'UpperLeg',1-knee);put(S+'LowerLeg',knee*(1-ank));if(knee*ank>0){const toe=ss(.012,.030,z);put(S+'Foot',knee*ank*(1-toe));put(S+'Toes',knee*ank*toe);}}}
    else if(y>.862||(y>.838&&z>.018))put('Head',1);
    else if(y>.812&&a<.032){const h=ss(.853,.868,y),k=ss(.812,.826,y);put('Head',h);put('Neck',(1-h)*k);put('UpperChest',(1-h)*(1-k));}
    else if(a<.026&&y<.66){const h=ss(.60,.575,y),c=ss(.605,.63,y),u=ss(.635,.66,y);put('Hips',h);put('Spine',(1-h)*(1-c));put('Chest',(1-h)*c*(1-u));put('UpperChest',(1-h)*c*u);}
    else{ // thorax is one rigid cage; clavicle bends out of the sternum, scapula rides with the shoulder
      const sc=(a-.086)*.684-(z+.018)*.729,blade=y>.70&&a>.034?ss(-.012,-.004,sc):0,clav=y>.798&&z>-.02?ss(.025,.075,a):0,tip=y>.74?ss(.078,.09,a):0,sh=Math.max(blade,clav,tip),arm=y>.74?ss(.092,.104,a):0;
      put(S+'UpperArm',arm);put(S+'Shoulder',(1-arm)*sh);put('UpperChest',(1-arm)*(1-sh));}
    W.push(w);}
  // flat feet: turn each foot about the ankle until heel and toes both carry, toes 6 degrees out
  const info={};for(const s of['Left','Right']){const k=s==='Left'?1:-1,A=rest[B(s+'_Foot')],T0=rest[B(s+'_Toes')],pts=[];for(let i=0;i<n;i++)if((W[i][s+'_Foot']||0)+(W[i][s+'_Toes']||0)>.98)pts.push(new V().fromBufferAttribute(pos,i).sub(A));
    const yaw=12.5*k/57.3,un=new Q().setFromAxisAngle(new V(0,1,0),-yaw);let best;for(let d=10;d<50;d+=.25){const q=new Q().setFromAxisAngle(new V(1,0,0),-d/57.3).multiply(un);let h=9,t=9;for(const p of pts){const v=p.clone().applyQuaternion(q);if(v.z<.0)h=Math.min(h,v.y);else if(v.z>.045)t=Math.min(t,v.y)}const e=Math.abs(h-t);if(!best||e<best.e)best={e,d,q,h}}
    const q=new Q().setFromAxisAngle(new V(0,1,0),6*k/57.3).multiply(best.q);info[s]={pitch:best.d,ankle:-best.h};
    for(let i=0;i<n;i++){const f=(W[i][s+'_Foot']||0)+(W[i][s+'_Toes']||0);if(!f)continue;const p=new V().fromBufferAttribute(pos,i),r=p.clone().sub(A).applyQuaternion(q).add(A);p.lerp(r,f);pos.setXYZ(i,p.x,p.y,p.z);const m=new V().fromBufferAttribute(nor,i).applyQuaternion(new Q().slerp(q,f));nor.setXYZ(i,m.x,m.y,m.z);}
    for(const t of['_Toes','_ToesEnd'])rest[B(s+t)].sub(A).applyQuaternion(q).add(A);
    const tj=rest[B(s+'_Toes')],te=rest[B(s+'_ToesEnd')];tj.x=A.x+Math.tan(6*k/57.3)*(tj.z-A.z);te.x=A.x+Math.tan(6*k/57.3)*(te.z-A.z);}
  let lo=9;for(let i=0;i<n;i++)lo=Math.min(lo,pos.getY(i));for(let i=0;i<n;i++)pos.setY(i,pos.getY(i)-lo);rest.forEach(r=>r.y-=lo);
  for(let i=0;i<n;i++){const e=Object.entries(W[i]).sort((a,b)=>b[1]-a[1]).slice(0,4),t=e.reduce((s,v)=>s+v[1],0);for(let j=0;j<4;j++){si.setComponent(i,j,e[j]?B(e[j][0]):0);sw.setComponent(i,j,e[j]?e[j][1]/t:0)}}
  return info;
}
