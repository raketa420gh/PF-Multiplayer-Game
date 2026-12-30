// Writes the new rig (rig.mjs) into a copy of the Tripo FBX: control points, normals, skin clusters, bone positions, bind pose.
// Names, ids, UVs, materials and bone rotations stay, so Unity keeps every reference to the model.
// node fbx.mjs <Skeleton.source.fbx> <Skeleton.fbx>
import fs from 'fs';import zlib from 'zlib';import * as T from 'three';import {rerig} from './rig.mjs';
const [,,SRC,DST]=process.argv,b=fs.readFileSync(SRC),V=T.Vector3,M=T.Matrix4;
if(b.readUInt32LE(23)>=7500)throw Error('64-bit FBX');
const SZ={f:4,i:4,d:8,l:8,b:1,c:1},ONE={Y:2,C:1,I:4,F:4,D:8,L:8};
function read(o){const end=b.readUInt32LE(o),np=b.readUInt32LE(o+4),pl=b.readUInt32LE(o+8),nl=b[o+12];if(!end)return null;const name=b.toString('latin1',o+13,o+13+nl);let q=o+13+nl;const n={name,p:[],k:[],end,nul:false},stop=q+pl;
  for(let i=0;i<np;i++){const t=String.fromCharCode(b[q]),s=q++;if('SR'.includes(t))q+=4+b.readUInt32LE(q);else if(SZ[t])q+=12+b.readUInt32LE(q+8);else q+=ONE[t];n.p.push({t,raw:b.subarray(s,q)})}
  q=stop;while(q<end){const k=read(q);if(!k){n.nul=true;break}n.k.push(k);q=k.end}return n}
const arr=p=>{const n=p.raw.readUInt32LE(1),e=p.raw.readUInt32LE(5);let d=p.raw.subarray(13);if(e)d=zlib.inflateSync(d);const a=new Uint8Array(d).buffer;return p.t==='d'?new Float64Array(a,0,n):new Int32Array(a,0,n)};
const mk=a=>{const t=a instanceof Float64Array?'d':'i',z=zlib.deflateSync(Buffer.from(a.buffer,a.byteOffset,a.byteLength)),h=Buffer.alloc(13);h.write(t,0,'latin1');h.writeUInt32LE(a.length,1);h.writeUInt32LE(1,5);h.writeUInt32LE(z.length,9);return{t,raw:Buffer.concat([h,z])}};
const dbl=v=>{const r=Buffer.alloc(9);r.write('D',0,'latin1');r.writeDoubleLE(v,1);return{t:'D',raw:r}};
const str=p=>p.raw.toString('latin1',5).split('\0')[0],id=p=>p.raw.readBigInt64LE(1),kid=(n,k)=>n.k.find(x=>x.name===k);
const top=[];let o=27;for(;;){const n=read(o);if(!n){o+=13;break}top.push(n);o=n.end}const tail=b.subarray(o);
const obj=top.find(n=>n.name==='Objects').k,con=top.find(n=>n.name==='Connections').k.map(c=>[id(c.p[1]),id(c.p[2])]);
const geo=obj.find(n=>n.name==='Geometry'),models=obj.filter(n=>n.name==='Model'),limbs=models.filter(m=>str(m.p[2])==='LimbNode'),clusters=obj.filter(n=>n.name==='Deformer'&&str(n.p[2])==='Cluster');
const pose=new Map(kid({k:obj},'Pose').k.filter(n=>n.name==='PoseNode').map(n=>[id(kid(n,'Node').p[0]),kid(n,'Matrix')])),mat=n=>new M().fromArray(arr(n.p[0]));
const byId=new Map(models.map(m=>[id(m.p[0]),m])),parentOf=m=>byId.get(con.find(c=>c[0]===id(m.p[0])&&byId.has(c[1]))?.[1]);
const BN=limbs.map(m=>str(m.p[1])),par=limbs.map(m=>limbs.indexOf(parentOf(m))),boneOf=new Map(clusters.map(c=>[con.find(k=>k[1]===id(c.p[0])&&byId.has(k[0]))[0],c]));
// world here is the FBX file's Z-up; rig.mjs works in Y-up: (x,y,z) -> (x,z,-y)
const up=v=>new V(v.x,v.z,-v.y),back=v=>new V(v.x,-v.z,v.y);
const meshM=mat(pose.get(id(models.find(m=>str(m.p[2])==='Mesh').p[0]))),probe=mat(pose.get(id(limbs[BN.indexOf('Head')].p[0])));const zUp=probe.elements[14]>.5;const tw=zUp?up:v=>v.clone(),fw=zUp?back:v=>v.clone();
const world=limbs.map(m=>mat(pose.get(id(m.p[0])))),rest=world.map(m=>tw(new V().setFromMatrixPosition(m)));
const P=arr(kid(geo,'Vertices').p[0]),I=arr(kid(geo,'PolygonVertexIndex').p[0]),LN=kid(geo,'LayerElementNormal'),N=arr(kid(LN,'Normals').p[0]),NI=arr(kid(LN,'NormalsIndex').p[0]),nC=I.length,nP=P.length/3;
const infl=Array.from({length:nP},()=>[]);limbs.forEach((m,bi)=>{const c=boneOf.get(id(m.p[0]));if(!c||!kid(c,'Indexes'))return;const x=arr(kid(c,'Indexes').p[0]),w=arr(kid(c,'Weights').p[0]);x.forEach((v,i)=>infl[v].push([bi,w[i]]))});
const cp=i=>I[i]<0?~I[i]:I[i],A=k=>new T.BufferAttribute(new Float64Array(nC*k),k),pos=A(3),nor=A(3),si=A(4),sw=A(4),nm=new T.Matrix3().getNormalMatrix(meshM);
for(let i=0;i<nC;i++){const v=tw(new V().fromArray(P,cp(i)*3).applyMatrix4(meshM)),m=tw(new V().fromArray(N,NI[i]*3).applyMatrix3(nm).normalize());pos.setXYZ(i,v.x,v.y,v.z);nor.setXYZ(i,m.x,m.y,m.z);const e=infl[cp(i)].sort((x,y)=>y[1]-x[1]).slice(0,4),t=e.reduce((s,x)=>s+x[1],0);e.forEach((x,j)=>{si.setComponent(i,j,x[0]);sw.setComponent(i,j,x[1]/t)})}
console.log(`points ${nP}, corners ${nC}, bones ${BN.length}, z-up ${zUp}`,rerig(BN,par,rest,pos,nor,si,sw));
const inv=meshM.clone().invert(),nb=new T.Matrix3().getNormalMatrix(inv),nP2=new Float64Array(P.length),nN=new Float64Array(nC*3),W=BN.map(()=>new Map());
for(let i=0;i<nC;i++){const c=cp(i);fw(new V().fromBufferAttribute(pos,i)).applyMatrix4(inv).toArray(nP2,c*3);fw(new V().fromBufferAttribute(nor,i)).applyMatrix3(nb).normalize().toArray(nN,i*3);for(let j=0;j<4;j++)if(sw.getComponent(i,j)>0)W[si.getComponent(i,j)].set(c,sw.getComponent(i,j))}
kid(geo,'Vertices').p=[mk(nP2)];kid(LN,'Normals').p=[mk(nN)];kid(LN,'NormalsIndex').p=[mk(Int32Array.from({length:nC},(_,i)=>i))];
const now=world.map((m,i)=>m.clone().setPosition(fw(rest[i])));
limbs.forEach((m,i)=>{const pw=par[i]>=0?now[par[i]]:mat(pose.get(id(parentOf(m).p[0]))),po=par[i]>=0?world[par[i]]:pw,l=new V().setFromMatrixPosition(pw.clone().invert().multiply(now[i])),lo=new V().setFromMatrixPosition(po.clone().invert().multiply(world[i]));
  const t=kid(m,'Properties70').k.find(p=>str(p.p[0])==='Lcl Translation'),was=new V(...[4,5,6].map(k=>t.p[k].raw.readDoubleLE(1)));if(was.distanceTo(lo)>1e-4)throw Error('bind pose and node disagree: '+BN[i]+was.distanceTo(lo));
  t.p.splice(4,3,dbl(l.x),dbl(l.y),dbl(l.z));pose.get(id(m.p[0])).p=[mk(Float64Array.from(now[i].elements))];
  const c=boneOf.get(id(m.p[0]));if(!c)return;const L=kid(c,'TransformLink'),TR=kid(c,'Transform'),old=mat(L),nw=old.clone().setPosition(fw(rest[i]));if(new V().setFromMatrixPosition(old).distanceTo(new V().setFromMatrixPosition(world[i]))>1e-4)throw Error('cluster space '+BN[i]);
  TR.p=[mk(Float64Array.from(nw.clone().invert().multiply(old).multiply(mat(TR)).elements))];L.p=[mk(Float64Array.from(nw.elements))];
  c.k=c.k.filter(k=>k.name!=='Indexes'&&k.name!=='Weights');const e=[...W[i]].sort((x,y)=>x[0]-y[0]);if(e.length)c.k.splice(c.k.findIndex(k=>k.name==='Transform'),0,{name:'Indexes',p:[mk(Int32Array.from(e,x=>x[0]))],k:[]},{name:'Weights',p:[mk(Float64Array.from(e,x=>x[1]))],k:[]});});
const write=(n,at)=>{const pb=Buffer.concat(n.p.map(p=>p.raw)),h=Buffer.alloc(13+n.name.length);let q=at+h.length+pb.length;const ks=n.k.map(k=>{const r=write(k,q);q+=r.length;return r});if(n.nul){ks.push(Buffer.alloc(13));q+=13}h.writeUInt32LE(q,0);h.writeUInt32LE(n.p.length,4);h.writeUInt32LE(pb.length,8);h[12]=n.name.length;h.write(n.name,13,'latin1');return Buffer.concat([h,pb,...ks])};
const out=[b.subarray(0,27)];let q=27;for(const n of top){const r=write(n,q);out.push(r);q+=r.length}out.push(Buffer.alloc(13));q+=13;
// footer: 16-byte id, padding to 16, version, 120 zeros, magic
const foot=tail.subarray(0,16),pad=16-((q+16)%16)||16,end=tail.subarray(tail.length-140);out.push(foot,Buffer.alloc(pad),end);
fs.writeFileSync(DST,Buffer.concat(out));console.log('unweighted bones:',BN.filter((_,i)=>!W[i].size).join(' '));
