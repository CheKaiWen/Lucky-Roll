import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import {fileURLToPath} from 'node:url';
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..');
const manifest=JSON.parse(fs.readFileSync(path.join(root,'Design/Art/AUDIO_PACK_V02.json'),'utf8'));
const results=[];
for(const item of manifest.files){
 const b=fs.readFileSync(path.join(root,item.path));
 if(b.toString('ascii',0,4)!=='RIFF'||b.toString('ascii',8,12)!=='WAVE')throw Error('Invalid WAV '+item.id);
 const length=b.readUInt32LE(40),rate=b.readUInt32LE(24),bits=b.readUInt16LE(34),channels=b.readUInt16LE(22);
 if(length!==b.length-44||bits!==16||channels!==1||rate!==44100)throw Error('Unexpected WAV format '+item.id);
 let peak=0,sum=0,dc=0;
 for(let i=44;i<b.length;i+=2){const v=b.readInt16LE(i)/32768;peak=Math.max(peak,Math.abs(v));sum+=v*v;dc+=v;}
 const count=length/2;
 if(peak>=0.999 || sum===0)throw Error('Clipped or silent WAV '+item.id);
 const boundaryJump=Math.abs(b.readInt16LE(44)-b.readInt16LE(b.length-2))/32768;
 results.push({id:item.id,sha256:crypto.createHash('sha256').update(b).digest('hex'),peak,rms:Math.sqrt(sum/count),mean:dc/count,seconds:count/rate,music:!!item.music,loop:!!item.loop,loopBoundaryJump:item.loop?boundaryJump:null});
}
const hashes=new Set(results.map(x=>x.sha256));
if(hashes.size!==results.length)throw Error('Duplicated audio files');
const report={files:results.length,uniqueFiles:hashes.size,music:results.filter(x=>x.music).length,sfx:results.filter(x=>!x.music).length,allPcmHeadersValid:true,noneClipped:true,noneSilent:true,results};
fs.writeFileSync(path.join(root,'Design/Art/AUDIO_PACK_V02_VALIDATION.json'),JSON.stringify(report,null,2));
console.log(JSON.stringify({...report,results:undefined}));
