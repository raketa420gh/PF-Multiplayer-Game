import fs from 'fs';import * as T from 'three';
import {MeshoptDecoder as MD} from 'three/examples/jsm/libs/meshopt_decoder.module.js';await MD.ready;
const Q=T.Quaternion,V=T.Vector3,M=T.Matrix4;
// ---- glb: nodes + clips, world transforms at time t
export function glb(file){
  const b=fs.readFileSync(file);let o=12,j,bin;while(o<b.length){const n=b.readUInt32LE(o),t=b.readUInt32LE(o+4),d=b.subarray(o+8,o+8+n);if(t===0x4E4F534A)j=JSON.parse(d.toString());else bin=d;o+=8+n;}
  const raw=bin,dec={};const acc=i=>{const a=j.accessors[i],v0=j.bufferViews[a.bufferView],x=v0.extensions?.EXT_meshopt_compression,n={SCALAR:1,VEC2:2,VEC3:3,VEC4:4,MAT4:16}[a.type];let v=v0,bin=raw;
    if(x){bin=dec[a.bufferView]??=(()=>{const u=new Uint8Array(x.count*x.byteStride);MD.decodeGltfBuffer(u,x.count,x.byteStride,new Uint8Array(raw.subarray(x.byteOffset||0,(x.byteOffset||0)+x.byteLength)),x.mode,x.filter||'NONE');return Buffer.from(u.buffer)})();v={byteStride:v0.byteStride};}
    const off=(v.byteOffset||0)+(a.byteOffset||0);
    const Z={5126:4,5122:2,5120:1,5121:1,5123:2,5125:4}[a.componentType],ct=a.componentType,un={5121:255,5123:65535}[ct],bs=v.byteStride||0;if(!Z)throw Error('ctype '+a.componentType);const r=new Float32Array(a.count*n);for(let k=0;k<r.length;k++){const at=bs?off+Math.floor(k/n)*bs+(k%n)*Z:off+k*Z;r[k]=ct===5125?bin.readUInt32LE(at):un?(ct===5121?bin[at]:bin.readUInt16LE(at))/(a.normalized?un:1):Z===4?bin.readFloatLE(at):Z===2?Math.max(-1,bin.readInt16LE(at)/32767):Math.max(-1,bin.readInt8(at)/127);}return r;};
  const N=j.nodes,par=N.map(()=>-1);N.forEach((n,i)=>(n.children||[]).forEach(c=>par[c]=i));
  const clips={};for(const a of j.animations||[]){const ch=a.channels.map(c=>{const s=a.samplers[c.sampler];return{n:c.target.node,p:c.target.path,t:acc(s.input),v:acc(s.output),i:s.interpolation||'LINEAR'}});clips[a.name]={ch,dur:Math.max(...ch.map(c=>c.t[c.t.length-1])),t0:Math.min(...ch.map(c=>c.t[0]))};}
  const world=(name,t)=>{const L=N.map(n=>({p:new V(...(n.translation||[0,0,0])),q:new Q(...(n.rotation||[0,0,0,1])),s:new V(...(n.scale||[1,1,1]))}));
    if(name){const c=clips[name];if(!c)throw Error(file+' no clip '+name);for(const h of c.ch){if(h.p==='weights')continue;const n=h.p==='rotation'?4:3;let k=0;while(k<h.t.length-1&&h.t[k+1]<=t)k++;const k2=Math.min(k+1,h.t.length-1);let f=k2>k?(t-h.t[k])/(h.t[k2]-h.t[k]):0;f=Math.max(0,Math.min(1,f));if(h.i==='STEP')f=0;
      const st=h.i==='CUBICSPLINE'?3*n:n,of=h.i==='CUBICSPLINE'?n:0,A=[...h.v.subarray(k*st+of,k*st+of+n)],B=[...h.v.subarray(k2*st+of,k2*st+of+n)];const l=L[h.n];
      if(n===4)l.q.set(...A).slerp(new Q(...B),f);else(h.p==='scale'?l.s:l.p).set(...A).lerp(new V(...B),f);}}
    const W=[],get=i=>W[i]||(W[i]=(par[i]<0?new M():get(par[i]).clone()).multiply(new M().compose(L[i].p,L[i].q,L[i].s)));const r={};N.forEach((n,i)=>{const p=new V,q=new Q,s=new V;get(i).decompose(p,q,s);r[n.name]={p,q,s}});return r;};
  return{clips,world,j,acc,par:n=>{const i=par[N.findIndex(x=>x.name===n)];return i<0?null:N[i]?.name},name:i=>N[i].name};
}
// ---- FBX 6.1 ascii (Skeleton Outlaw)
export function fbx6(file,poseFile){
  const x=fs.readFileSync(file,'latin1').split(/\r?\n/),S=46186158000,mod={},par={};let cur=null,take=false,chan=[],curves={},depth=[],key=null;
  for(let i=0;i<x.length;i++){const l=x[i].trim();if(l.startsWith('Takes:'))take=true;let m;
    if(!take){if(m=l.match(/^Model: "Model::([^"]+)", "(\w+)"/)){cur=m[1];mod[cur]??={}}
      else if(cur&&(m=l.match(/^Property: "Lcl (\w+)", "[^"]+", "[^"]*",(.*)/)))mod[cur][m[1]]=m[2].split(',').map(Number);
      else if(m=l.match(/^Connect: "OO", "Model::([^"]+)", "Model::([^"]+)"/))par[m[1]]=m[2];}
    else{if(m=l.match(/^Model: "Model::([^"]+)"/)){cur=m[1];chan=[]}
      else if(m=l.match(/^Channel: "(\w+)"/)){if('TRS'.includes(m[1])&&m[1].length===1)chan=[m[1]];else if('XYZ'.includes(m[1]))chan=[chan[0],m[1]];}
      else if(m=l.match(/^Default: (.*)/)){if(chan.length===2)(curves[cur]??={})[chan.join('')]={d:+m[1],k:[]}}
      else if((m=l.match(/^(\d+),(-?[\d.e+-]+),[LCU]/))&&chan.length===2)curves[cur][chan.join('')].k.push([+m[1]/S,+m[2]]);
      else if(m=l.match(/^LocalTime: (\d+),(\d+)/))take=+m[2]/S;}}
  // connects come before takes in this file; if not, second pass
  for(const l of x){const m=l.match(/Connect: "OO", "Model::([^"]+)", "Model::([^"]+)"/);if(m)par[m[1]]=m[2];}
  delete par[undefined];
  const val=(c,t)=>{const k=c.k;if(!k.length)return c.d;if(t<=k[0][0])return k[0][1];for(let i=1;i<k.length;i++)if(t<=k[i][0]){const f=(t-k[i-1][0])/(k[i][0]-k[i-1][0]);let a=k[i-1][1],b=k[i][1];return[a,b,f]}return k[k.length-1][1]};
  const D=Math.PI/180;const q=(r)=>new Q().setFromEuler(new T.Euler(r[0]*D,r[1]*D,r[2]*D,'ZYX'));
  const names=Object.keys(mod);let end=0;for(const n in curves)for(const c in curves[n])if(curves[n][c].k.length)end=Math.max(end,curves[n][c].k.at(-1)[0]);
  const local=(n,t)=>{const m=mod[n]||{},c=curves[n];const g=(ch,d)=>{if(t==null||!c||!c[ch+'X'])return[d,d,0];const A=[],B=[];let f=0;for(const a of'XYZ'){const v=val(c[ch+a],t);if(Array.isArray(v)){A.push(v[0]);B.push(v[1]);f=v[2]}else{A.push(v);B.push(v)}}return[A,B,f]};
    const R=g('R',m.Rotation||[0,0,0]),P=g('T',m.Translation||[0,0,0]),Sc=g('S',m.Scaling||[1,1,1]);return new M().compose(new V(...P[0]).lerp(new V(...P[1]),P[2]),q(R[0]).slerp(q(R[1]),R[2]),new V(...Sc[0]))};
  const world=t=>{const W={},get=n=>W[n]||(W[n]=(par[n]&&mod[par[n]]?get(par[n]).clone():new M()).multiply(local(n,t)));const r={};for(const n of names){const p=new V,qq=new Q,s=new V;get(n).decompose(p,qq,s);r[n]={p,q:qq}}return r;};
  return{world,dur:end,names,parent:par};
}
