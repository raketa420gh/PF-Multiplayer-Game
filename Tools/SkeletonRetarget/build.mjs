import fs from 'fs';import * as T from 'three';import {FBXLoader} from 'three/examples/jsm/loaders/FBXLoader.js';import {mergeVertices} from 'three/examples/jsm/utils/BufferGeometryUtils.js';
import {glb,fbx6} from './src.mjs';import {L} from './list.mjs';import {rerig} from './rig.mjs';import {glbMesh,outlawMesh} from './orig.mjs';
const [,,SC,PR]=process.argv,OUT=PR+'/Docs/Tasks/SkeletonAnimations/data/',FPS=30,Q=T.Quaternion,V=T.Vector3;
globalThis.document={createElementNS:()=>({addEventListener(){},removeEventListener(){},set src(v){}})};globalThis.window=globalThis;console.warn=()=>{};
const b64=a=>Buffer.from(a.buffer,a.byteOffset,a.byteLength).toString('base64');
// ---- target: our skeleton, every bone re-based to an identity rest rotation
const fb=fs.readFileSync(PR+'/Assets/Game/Models/Monsters/Skeleton/Skeleton.fbx'),g=new FBXLoader().parse(fb.buffer.slice(fb.byteOffset,fb.byteOffset+fb.length),'');g.updateMatrixWorld(true);
let mesh;g.traverse(o=>{if(o.isSkinnedMesh)mesh=o});const bones=mesh.skeleton.bones,BN=bones.map(b=>b.name),par=bones.map(b=>BN.indexOf(b.parent?.name)),rest=bones.map(b=>b.getWorldPosition(new V));
const at=n=>rest[BN.indexOf(n)];
let geo=mesh.geometry.clone();geo.applyMatrix4(mesh.matrixWorld);geo=mergeVertices(geo,1e-5);const pos=geo.attributes.position,si=geo.attributes.skinIndex,sw=geo.attributes.skinWeight;
console.log('feet',JSON.stringify(rerig(BN,par,rest,pos,geo.attributes.normal,si,sw)));
{const f=(n,k)=>Float32Array.from(geo.attributes[n].array),nq=new Int8Array(pos.count*3),uv=f('uv'),w8=new Uint8Array(pos.count*4),i8=new Uint8Array(pos.count*4);f('normal').forEach((v,i)=>nq[i]=Math.round(v*127));for(let i=0;i<w8.length;i++){w8[i]=Math.round(sw.array[i]*255);i8[i]=si.array[i]}
fs.writeFileSync(OUT+'skeleton.js','window.SKELETON='+JSON.stringify({bones:BN,parent:par,rest:rest.map(p=>p.toArray().map(x=>+x.toFixed(5))),pos:b64(f('position')),nor:b64(nq),uv:b64(uv),si:b64(i8),sw:b64(w8),idx:b64(Uint32Array.from(geo.index.array))})+';\n');console.log('verts',pos.count,'tris',geo.index.count/3);}
// ---- source rigs
const side=s=>s==='Left'?'l':'r',F=['Thumb','Index','Middle','Ring','Pinky'],FS=['Proximal','Intermediate','Distal'];
function mapUE(head){const m={Hips:'pelvis',Spine:'spine_01',Chest:'spine_02',UpperChest:'spine_03',Neck:'neck_01',Head:head};for(const S of['Left','Right']){const s=side(S);Object.assign(m,{[S+'_Shoulder']:'clavicle_'+s,[S+'_UpperArm']:'upperarm_'+s,[S+'_LowerArm']:'lowerarm_'+s,[S+'_Hand']:'hand_'+s,[S+'_UpperLeg']:'thigh_'+s,[S+'_LowerLeg']:'calf_'+s,[S+'_Foot']:'foot_'+s,[S+'_Toes']:'ball_'+s});F.forEach(f=>FS.forEach((k,i)=>m[`${S}_${f}${k}`]=`${f.toLowerCase()}_0${i+1}_${s}`));}return m;}
function mapOUT(){const m={Hips:'ORG-hips',Spine:'ORG-spine',Chest:['ORG-spine','ORG-chest'],UpperChest:'ORG-chest',Neck:'ORG-neck',Head:'ORG-head'};for(const S of['Left','Right']){const s=S[0];Object.assign(m,{[S+'_Shoulder']:'ORG-shoulder_'+s,[S+'_UpperArm']:'ORG-upper_arm_'+s,[S+'_LowerArm']:'ORG-forearm_'+s,[S+'_Hand']:'ORG-hand_'+s,[S+'_UpperLeg']:'ORG-thigh_'+s,[S+'_LowerLeg']:'ORG-shin_'+s,[S+'_Foot']:'ORG-foot_'+s,[S+'_Toes']:'ORG-toe_'+s});F.forEach(f=>FS.forEach((k,i)=>m[`${S}_${f}${k}`]=`ORG-${f==='Thumb'?'thumb':'f_'+f.toLowerCase()}_0${i+1}_${s}`));}return m;}
function mapKK(){const m={Hips:'hips',Spine:'spine',Chest:['spine','chest'],UpperChest:'chest',Neck:['chest','head'],Head:'head'};for(const S of['Left','Right']){const s='.'+side(S);Object.assign(m,{[S+'_Shoulder']:'chest',[S+'_UpperArm']:'upperarm'+s,[S+'_LowerArm']:'lowerarm'+s,[S+'_Hand']:'hand'+s,[S+'_UpperLeg']:'upperleg'+s,[S+'_LowerLeg']:'lowerleg'+s,[S+'_Foot']:'foot'+s,[S+'_Toes']:'toes'+s});}return m;}
const rigs={},odata={};
function makeRig(k,R,parent){const K=`${SC}/dl/kkanim/KayKit_Character_Animations_1.1/Mannequin Character/characters/Mannequin_`,f={kk:K+'Medium.glb',kkl:K+'Large.glb',ual:`${PR}/Assets/Game/Models/Animations/${ual.UAL2}`,m2m:`${SC}/dl/m2m/static/assets/human/model.glb`}[k];
  const g=k==='out'?outlawMesh(`${SC}/dl/outlaw/SkeletonOutlaw/Source Model/SkeletonOutlaw.fbx`,R,parent):glbMesh(f,glb,glb(f).world(null,0));
  if(k!=='out')g.rest.forEach((p,i)=>{const r=R[g.bones[i]];if(!r)throw Error(k+' '+g.bones[i]);const e=r.p.distanceTo(p)/g.height,a=r.q.angleTo(g.restQ[i])*57.3;if(e>.02||a>3)(g.off??=[]).push(g.bones[i]+' '+e.toFixed(2)+'/'+a.toFixed(0))});if(g.off)console.log(k,'bind differs from the T-pose clip:',g.off.length,g.off.slice(0,6).join());
  // grip points: how the pack itself seats a weapon
  const at=n=>g.rest[g.bones.indexOf(n)],hand={kk:['hand.r','hand.l'],kkl:['hand.r','hand.l'],ual:['hand_r','hand_l'],m2m:['hand_r','hand_l'],out:['ORG-hand_R','ORG-hand_L']}[k],H=.97/g.height;
  g.hand=hand.map(n=>g.bones.indexOf(n));g.grip=k.startsWith('kk')?['handslot.r','handslot.l'].map((n,i)=>R[n].p.clone().sub(R[hand[i]].p).multiplyScalar(H).toArray()):null;return g;}
const cache={},ual={UAL1:'UniversalAnimationLibrary/Unreal-Godot/UAL1_Standard.glb',UAL2:'UniversalAnimationLibrary2/Unreal-Godot/UAL2_Standard.glb'};
const PER={Idle00:58,Idle01:81,Idle02:54,Walk00:28,Run00:28,Attack00:34,Attack01:30,Attack02:36,Damage00:23,Damage01:28,Dead00:47,Dead01:50}; // the files hold the take repeated to frame 150
function source(c){
  if(c.src==='KK'){const [r,f]=c.file.split('_'),k=c.file,x=cache[k]??=glb(`${SC}/dl/kkanim/KayKit_Character_Animations_1.1/Animations/gltf/Rig_${r}/Rig_${r}_${f}.glb`);const cl=x.clips[c.clip];if(!cl)throw Error(c.id+' '+Object.keys(x.clips));return{map:mapKK(),rig:r==='Large'?'kkl':'kk',rest:x.world('T-Pose',0),at:t=>x.world(c.clip,t),t0:cl.t0,t1:cl.dur};}
  if(c.src==='M2M'){const x=glb(`${SC}/dl/m2m/static/assets/human/animations/${c.file}.glb`),n=Object.keys(x.clips)[0],r=cache.m2m??=glb(`${SC}/dl/m2m/static/assets/human/animations/rest-pose.glb`).world('Rest Pose',0);return{map:mapUE('head'),rig:'m2m',rest:r,at:t=>x.world(n,t),t0:x.clips[n].t0,t1:x.clips[n].dur};}
  if(ual[c.src]){const x=cache[c.src]??=glb(`${PR}/Assets/Game/Models/Animations/${ual[c.src]}`),cl=x.clips[c.clip];if(!cl)throw Error(c.id);return{map:mapUE('Head'),rig:'ual',rest:x.world('A_TPose',0),at:t=>x.world(c.clip,t),t0:cl.t0,t1:cl.dur};}
  const d=SC+'/dl/outlaw/SkeletonOutlaw/',x=fbx6(d+`Animations/SkeletonOutlaw@${c.file}.fbx`);return{map:mapOUT(),rig:'out',rest:x.world(null),parent:x.parent,at:t=>x.world(t),t0:1/30,t1:1/30+(PER[c.file]-(c.f.includes('l')?0:1))/30};
}
const CH={UpperArm:'LowerArm',LowerArm:'Hand',UpperLeg:'LowerLeg',LowerLeg:'Foot'},X=new V(1,0,0),Z=new V(0,0,1);
const HEAVY=n=>n.replace(/^(Left|Right)_/,'');
const rep=[],data=[];let wrist=0,wristId;const big={},armJump={};
for(const c of L){
  const s=source(c),m=s.map,R=s.rest,has=!!R[m.Left_IndexProximal],sp=n=>R[Array.isArray(m[n])?m[n][0]:m[n]]?.p,inv={};for(const k in R)inv[k]=R[k].q.clone().invert();
  for(const k in m)for(const n of[m[k]].flat())if(!R[n])throw Error(c.id+' bone '+n);
  // rest alignment
  const D={};for(const S of['Left_','Right_']){for(const k in CH)D[S+k]=new Q().setFromUnitVectors(at(S+CH[k]).clone().sub(at(S+k)).normalize(),sp(S+CH[k]).clone().sub(sp(S+k)).normalize());
    // palm: heading and roll from the knuckles, then every phalanx by its own direction on top of the palm
    const frame=(g)=>{const f=g('MiddleProximal').clone().sub(g('Hand')).normalize(),c=g('IndexProximal').clone().sub(g('PinkyProximal'));c.addScaledVector(f,-c.dot(f)).normalize();return new Q().setFromRotationMatrix(new T.Matrix4().makeBasis(f,new V().crossVectors(c,f),c))};
    D[S+'Hand']=has?frame(n=>sp(S+n)).multiply(frame(n=>at(S+n)).invert()):D[S+'LowerArm'];
    if(has)for(const f of F)FS.forEach((k,i)=>{const n=S+f+k,h=D[S+'Hand'];D[n]=i<2?new Q().setFromUnitVectors(at(S+f+FS[i+1]).clone().sub(at(n)).normalize().applyQuaternion(h),sp(S+f+FS[i+1]).clone().sub(sp(n)).normalize()).multiply(h):D[S+f+FS[1]]});}
  const mid=(w)=>w[m.Left_UpperLeg].p.clone().add(w[m.Right_UpperLeg].p).multiplyScalar(.5),sm=mid(R),tm=at('Left_UpperLeg').clone().add(at('Right_UpperLeg')).multiplyScalar(.5),legS=sp('Left_UpperLeg').distanceTo(sp('Left_LowerLeg'))+sp('Left_LowerLeg').distanceTo(sp('Left_Foot')),legT=at('Left_UpperLeg').distanceTo(at('Left_LowerLeg'))+at('Left_LowerLeg').distanceTo(at('Left_Foot')),ratio=legT/legS,hipOff=tm.clone().sub(at('Hips'));
  const dur=s.t1-s.t0,N=c.f.includes('p')?1:Math.max(2,Math.round(dur*FPS)+1),W=[],P=[],origW=[],roll={};
  for(let i=0;i<N;i++){const w=s.at(N===1?s.t0:s.t0+dur*i/(N-1)),dl=n=>w[n].q.clone().multiply(inv[n]),out=[];
    BN.forEach((n,b)=>{const k=m[n];let q;if(k)q=Array.isArray(k)?dl(k[0]).slerp(dl(k[1]),.5):dl(k);
      else q=out[par[b]]?out[par[b]].clone():new Q();
      if(k&&D[n])q.multiply(D[n]);
      if(!has){const x=n.match(/^(Left|Right)_(Thumb|Index|Middle|Ring|Pinky)(Proximal|Intermediate|Distal)$/);if(x){const l=x[1]==='Left',grip=l?/ss|dd|2h|bow|xbow|spear/.test(c.w):!!c.w;const k=FS.indexOf(x[3]);
        if(x[2]==='Thumb')q=out[par[b]].clone().multiply(new Q().setFromAxisAngle(X,grip?[.75,.35,.3][k]:.1)).multiply(new Q().setFromAxisAngle(Z,(l?-1:1)*(grip?[-.1,.1,.5][k]:.1)));
        else q=out[par[b]].clone().multiply(new Q().setFromAxisAngle(Z,(l?-1:1)*(grip?[1.2,1.5,.8]:[.25,.4,.25])[k]));}}
      if(c.src==='KK'&&c.w==='bow'){if(n==='Left_LowerArm')q.multiply(new Q().setFromAxisAngle(X,-.6));if(n==='Left_Hand')q.multiply(new Q().setFromAxisAngle(X,-Math.PI/2));} // the author's hand holds the bow palm down
      out[b]=q;});
    // wrist roll: most of it belongs to the forearm, otherwise the carpals wring
    for(const S of['Left_','Right_']){const l=BN.indexOf(S+'LowerArm'),h=BN.indexOf(S+'Hand'),ax=rest[h].clone().sub(rest[l]).normalize(),d=out[l].clone().invert().multiply(out[h]),t=ax.x*d.x+ax.y*d.y+ax.z*d.z;let an=2*Math.atan2(t,d.w);if(an>Math.PI)an-=2*Math.PI;if(an<-Math.PI)an+=2*Math.PI;if(roll[S]!==undefined)an+=2*Math.PI*Math.round((roll[S]-an)/2/Math.PI);roll[S]=an;out[l].multiply(new Q().setFromAxisAngle(ax,an*.7));if(Math.abs(an)>wrist){wrist=Math.abs(an);wristId=c.id}if(Math.abs(an)>1.9)(big[c.id]=Math.max(big[c.id]||0,Math.round(Math.abs(an)*57.3)))}
    const p=mid(w).sub(sm).multiplyScalar(ratio).add(tm).sub(hipOff.clone().applyQuaternion(out[0]));
    // feet: the ankle goes where the author put it, scaled by leg length; the knee keeps the author's direction
    for(const S of['Left_','Right_']){const u=BN.indexOf(S+'UpperLeg'),l=BN.indexOf(S+'LowerLeg'),f=BN.indexOf(S+'Foot'),h=rest[u].clone().sub(rest[0]).applyQuaternion(out[0]).add(p),t=rest[l].clone().sub(rest[u]),k=rest[f].clone().sub(rest[l]),A=t.length(),C=k.length(),
      g=w[m[S+'Foot']].p.clone().sub(w[m[S+'UpperLeg']].p).multiplyScalar(ratio).add(h);g.y=rest[f].y+(w[m[S+'Foot']].p.y-sp(S+'Foot').y)*ratio;
      const v=g.clone().sub(h),d=Math.min(v.length(),(A+C)*.9995),n=v.normalize(),td=t.clone().applyQuaternion(out[u]),kd=k.clone().applyQuaternion(out[l]),pole=td.clone().addScaledVector(n,-td.dot(n));
      if(pole.length()<.02*A)pole.copy(Z.clone().applyQuaternion(out[u])).addScaledVector(n,-Z.clone().applyQuaternion(out[u]).dot(n));pole.normalize();
      const c=Math.max(-1,Math.min(1,(A*A+d*d-C*C)/(2*A*d))),kn=n.clone().multiplyScalar(A*c).addScaledVector(pole,A*Math.sqrt(1-c*c));
      out[u].premultiply(new Q().setFromUnitVectors(td.normalize(),kn.clone().normalize()));out[l].premultiply(new Q().setFromUnitVectors(kd.normalize(),n.clone().multiplyScalar(d).sub(kn).normalize()));}
    W.push(out);P.push(p);origW.push(w);}
  // strip travel of locomotion
  let speed=0;if(c.f.includes('w')){const d=P[N-1].clone().sub(P[0]);d.y=0;speed=d.length()/dur;if(d.length()>.15){P.forEach((p,i)=>p.addScaledVector(d,-i/(N-1)));P.travel=d.clone().divideScalar(ratio)}}
  const travel=P.travel;
  // ground
  const wp=[],off=BN.map((_,b)=>par[b]<0?new V:rest[b].clone().sub(rest[par[b]])),low=W.map((o,i)=>{BN.forEach((_,b)=>wp[b]=par[b]<0?P[i].clone():off[b].clone().applyQuaternion(o[par[b]]).add(wp[par[b]]));let y=9,v=new V,a=new V;for(let k=0;k<pos.count;k+=13){a.set(0,0,0);for(let j=0;j<4;j++){const ww=sw.getComponent(k,j);if(!ww)continue;const b=si.getComponent(k,j);a.addScaledVector(v.fromBufferAttribute(pos,k).sub(rest[b]).applyQuaternion(o[b]).add(wp[b]),ww);}if(a.y<y)y=a.y;}return y;});
  const raw=[...low];low.forEach((v,i)=>low[i]=Math.sign(v)*Math.max(0,Math.abs(v)-.012)); // contact already comes from the feet, only real gaps are closed
  let fix;if(c.f.includes('w'))fix=low.map(()=>-Math.min(...low));else if(c.f.includes('u'))fix=low.map(()=>0);else if(c.f.includes('a'))fix=low.map(()=>-Math.min(low[0],low[N-1]));else fix=low.map((_,i)=>{let s=0,n=0;for(let k=-2;k<=2;k++){const j=i+k;if(j>=0&&j<N){s-=low[j];n++}}return s/n;});
  if(!c.f.includes('w'))fix=fix.map(v=>Math.max(0,v));
  // a fall or a hop keeps its flight: only push up what sinks below the line between the grounded ends
  if(!/[wuap]/.test(c.f)&&Math.min(...fix)<-.1){const a=fix[0],z=fix[N-1];fix=fix.map((v,i)=>Math.max(v,a+(z-a)*i/Math.max(1,N-1)));}
  if(c.f.includes('n'))fix=fix.map(()=>0);
  P.forEach((p,i)=>p.y+=fix[i]);
  if(c.src==='KK'&&c.f.includes('a')){const y0=low.map((l,i)=>l+fix[i]);P.forEach((p,i)=>p.y-=Math.max(0,y0[i])*.5);} // short-legged rig: hops scale up twice
  const X0=c.f.includes('w')?P[0]:P[0];const cx=X0.x,cz=X0.z;P.forEach(p=>{p.x-=cx;p.z-=cz});
  for(const n of['Left_LowerArm','Right_LowerArm']){const b=BN.indexOf(n);for(let i=1;i<N;i++){const a=W[i][b].angleTo(W[i-1][b])*57.3;const o=origW[i][m[n]].q.angleTo(origW[i-1][m[n]].q)*57.3,h=origW[i][m[n.replace('LowerArm','Hand')]].q.angleTo(origW[i-1][m[n.replace('LowerArm','Hand')]].q)*57.3;if(a>Math.max(o,h)+15)armJump[c.id]=[Math.round(a),Math.round(o),Math.round(h)]}}
  // pack locals
  const an=[],st={},qs=[];let jump=0;BN.forEach((_,b)=>{const l=W.map(o=>par[b]<0?o[b].clone():o[par[b]].clone().invert().multiply(o[b]));for(let i=1;i<N;i++){if(l[i].dot(l[i-1])<0)l[i].set(-l[i].x,-l[i].y,-l[i].z,-l[i].w);if(!/Thumb|Index|Middle|Ring|Pinky/.test(BN[b]))jump=Math.max(jump,l[i].angleTo(l[i-1]));}
    const same=l.every(q=>q.angleTo(l[0])<.002);if(same){if(l[0].angleTo(new Q())>.001)st[b]=l[0].toArray().map(x=>+x.toFixed(4))}else{an.push(b);qs.push(l)}});
  const arr=new Int16Array(N*an.length*4);for(let i=0;i<N;i++)qs.forEach((l,k)=>{const q=l[i].normalize();[q.x,q.y,q.z,q.w].forEach((v,j)=>arr[(i*an.length+k)*4+j]=Math.round(v*32767))});
  const pa=new Float32Array(N*3);P.forEach((p,i)=>p.toArray(pa,i*3));
  const key={KK:'kk',M2M:'m2m',UAL1:'ual',UAL2:'ual',OUT:'out'}[c.src];
  const seam=c.f.includes('l')?Math.max(...W[0].map((q,b)=>/Thumb|Index|Middle|Ring|Pinky/.test(BN[b])?0:q.angleTo(W[N-1][b]))):0;
  (data[key]??={})[c.id]={n:N,dur:+dur.toFixed(3),an,st,q:b64(arr),p:b64(pa)};
  // native mannequin
  const rig=rigs[s.rig]??=makeRig(s.rig,R,s.parent),H=.97/rig.height,od={an:[],st:{},pa:[]},NB=rig.bones.length,RQ=rig.restQ.map(q=>q.clone().invert()),oq=[],op=[];
  for(let b=0;b<NB;b++){const nm=rig.bones[b],pb=rig.parent[b],dw=origW.map(w=>w[nm].q.clone().multiply(RQ[b])),l=pb<0?dw:dw.map((q,i)=>origW[i][rig.bones[pb]].q.clone().multiply(RQ[pb]).invert().multiply(q)),lp=origW.map((w,i)=>{const p=w[nm].p.clone();if(pb<0){if(travel)p.addScaledVector(travel,-i/(N-1));return p}return p.sub(w[rig.bones[pb]].p).applyQuaternion(w[rig.bones[pb]].q.clone().multiply(RQ[pb]).invert())}),r0=pb<0?rig.rest[b]:rig.rest[b].clone().sub(rig.rest[pb]);
    for(let i=1;i<N;i++)if(l[i].dot(l[i-1])<0)l[i].set(-l[i].x,-l[i].y,-l[i].z,-l[i].w);
    if(l.every(q=>q.angleTo(l[0])<.003)){if(l[0].angleTo(new Q())>.002)od.st[b]=l[0].toArray().map(x=>+x.toFixed(4))}else{od.an.push(b);oq.push(l)}
    if(pb<0||lp.some(p=>p.distanceTo(r0)*H>.004)){od.pa.push(b);op.push(lp)}}
  {const a=new Int16Array(N*od.an.length*4),pp=new Float32Array(N*od.pa.length*3);for(let i=0;i<N;i++){oq.forEach((l,k)=>{const q=l[i].normalize();[q.x,q.y,q.z,q.w].forEach((v,j)=>a[(i*od.an.length+k)*4+j]=Math.round(v*32767))});op.forEach((l,k)=>l[i].toArray(pp,(i*od.pa.length+k)*3))}od.q=b64(a);od.p=b64(pp);}
  od.rig=s.rig;(odata[s.rig]??={})[c.id]=od;
  // check: sole height and slip of the planted foot against the author's, both in units of leg length
  {const e=[];let slip=0,sn=0;const F=[],G=[];for(let i=0;i<N;i++){const o=W[i],wq=[],fr=[],gr=[];BN.forEach((_,b)=>wq[b]=par[b]<0?P[i].clone():off[b].clone().applyQuaternion(o[par[b]]).add(wq[par[b]]));for(const S of['Left_Foot','Right_Foot']){fr.push(wq[BN.indexOf(S)].clone());gr.push(origW[i][m[S]].p.clone())}F.push(fr);G.push(gr);fr.forEach((v,k)=>e.push(Math.abs((v.y-at(k?'Right_Foot':'Left_Foot').y)/legT-(gr[k].y-sp(k?'Right_Foot':'Left_Foot').y)/legS)))}
   c.foot=[Math.max(...e),e.reduce((s,v)=>s+v,0)/e.length]}
  rep.push(['FOOT',(c.foot[0]*100).toFixed(1),(c.foot[1]*100).toFixed(1),c.id,dur.toFixed(2),'fix',Math.min(...fix).toFixed(3),Math.max(...fix).toFixed(3),'jump',(jump*57.3).toFixed(0),'seam',(seam*57.3).toFixed(0),'ends',fix[0].toFixed(2),fix[N-1].toFixed(2),speed?'v'+speed.toFixed(2):''].join(' '));
  c.dur=+dur.toFixed(2);
}
for(const k in rigs){const g=rigs[k],H=.97/g.height;fs.writeFileSync(OUT+`orig-${k}.js`,'(window.RIGS??={}).'+k+'='+JSON.stringify({bones:g.bones,parent:g.parent,rest:g.rest.map(p=>p.toArray().map(x=>+x.toFixed(5))),scale:H,hand:g.hand,hip:g.bones.indexOf(({kk:'hips',kkl:'hips',out:'ORG-hips'})[k]||'pelvis'),grip:g.grip,pos:b64(Float32Array.from(g.pos)),nor:b64(Int8Array.from(g.nor.map(v=>Math.round(v*127)))),si:b64(Uint8Array.from(g.si)),sw:b64(Uint8Array.from(g.sw.map(v=>Math.round(v*255)))),idx:b64(Uint32Array.from(g.idx))})+';\nObject.assign(window.ORIG??={},'+JSON.stringify(odata[k])+');\n');console.log(k,g.bones.length,g.pos.length/3,g.height.toFixed(2));}
for(const k in data)fs.writeFileSync(OUT+`clips-${k}.js`,'Object.assign(window.CLIPS??={},'+JSON.stringify(data[k])+');\n');
fs.writeFileSync(OUT+'list.js','window.LIST='+JSON.stringify(L.map(({id,src,file,clip,cat,title,w,f,note,dur})=>({id,src,file,clip,cat,title,w,loop:f.includes('l'),pose:f.includes('p'),note,dur})),null,0).replace(/\},\{/g,'},\n{')+';\n');
fs.writeFileSync(SC+'/w/report.txt',rep.join('\n'));

console.log('max wrist roll before sharing',(wrist*57.3).toFixed(0),wristId,'over 110:',JSON.stringify(big),'forearm jumps:',JSON.stringify(armJump));
