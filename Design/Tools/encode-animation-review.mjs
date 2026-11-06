import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import {fileURLToPath} from 'node:url';
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..');
const folder=path.join(root,'Design/Art/Review/AnimationPreviewFrames');
const meta=JSON.parse(fs.readFileSync(path.join(folder,'frames.json'),'utf8'));
const {width,height,frames,fps}=meta;
const parts=[];
function u16(n){const b=Buffer.alloc(2);b.writeUInt16LE(n);return b;}
parts.push(Buffer.from('GIF89a'),u16(width),u16(height),Buffer.from([0xf7,0,0]));
const sources=[];
const counts=new Uint32Array(32768),red=new Float64Array(32768),green=new Float64Array(32768),blue=new Float64Array(32768);
for(let frame=0;frame<frames;frame++){
 const source=fs.readFileSync(path.join(folder,'frame_'+String(frame).padStart(2,'0')+'.rgb'));
 if(source.length!==width*height*3)throw Error('Unexpected Unity render dimensions');
 sources.push(source);
 for(let i=0;i<source.length;i+=3){const key=((source[i]>>3)<<10)|((source[i+1]>>3)<<5)|(source[i+2]>>3);counts[key]++;red[key]+=source[i];green[key]+=source[i+1];blue[key]+=source[i+2];}
}
const keys=[];for(let i=0;i<counts.length;i++)if(counts[i])keys.push(i);
function box(items){
 const lo=[31,31,31],hi=[0,0,0];let weight=0;
 for(const key of items){const v=[key>>10,(key>>5)&31,key&31];weight+=counts[key];for(let c=0;c<3;c++){lo[c]=Math.min(lo[c],v[c]);hi[c]=Math.max(hi[c],v[c]);}}
 const ranges=hi.map((value,c)=>value-lo[c]);const axis=ranges.indexOf(Math.max(...ranges));
 return {items,weight,axis,score:items.length>1?ranges[axis]*Math.log2(weight+1):0};
}
const boxes=[box(keys)];
while(boxes.length<256){
 let index=0;for(let i=1;i<boxes.length;i++)if(boxes[i].score>boxes[index].score)index=i;
 const selected=boxes[index];if(selected.score===0)break;
 const shift=(2-selected.axis)*5;selected.items.sort((a,b)=>((a>>shift)&31)-((b>>shift)&31));
 let cumulative=0,split=1;
 for(let i=0;i<selected.items.length;i++){cumulative+=counts[selected.items[i]];if(cumulative>=selected.weight/2){split=Math.max(1,Math.min(selected.items.length-1,i+1));break;}}
 boxes.splice(index,1,box(selected.items.slice(0,split)),box(selected.items.slice(split)));
}
const palette=Buffer.alloc(768);
for(let i=0;i<boxes.length;i++){
 let r=0,g=0,b=0;for(const key of boxes[i].items){r+=red[key];g+=green[key];b+=blue[key];}
 palette[i*3]=Math.round(r/boxes[i].weight);palette[i*3+1]=Math.round(g/boxes[i].weight);palette[i*3+2]=Math.round(b/boxes[i].weight);
}
const colourMap=new Uint8Array(32768);
for(const key of keys){
 const r=red[key]/counts[key],g=green[key]/counts[key],b=blue[key]/counts[key];let best=0,distance=Infinity;
 for(let i=0;i<boxes.length;i++){const d=(r-palette[i*3])**2*.3+(g-palette[i*3+1])**2*.59+(b-palette[i*3+2])**2*.11;if(d<distance){distance=d;best=i;}}
 colourMap[key]=best;
}
parts.push(palette,Buffer.from([0x21,0xff,11]),Buffer.from('NETSCAPE2.0'),Buffer.from([3,1,0,0,0]));
const hashes=[];
for(let frame=0;frame<frames;frame++){
 const source=sources[frame];
 hashes.push(crypto.createHash('sha256').update(source).digest('hex'));
 const delay=Math.round((frame+1)*100/fps)-Math.round(frame*100/fps);
 parts.push(Buffer.from([0x21,0xf9,4,4]),u16(delay),Buffer.from([0,0,0x2c]),u16(0),u16(0),u16(width),u16(height),Buffer.from([0,8]));
 // Frequent CLEAR codes keep all LZW symbols at 9 bits. This is deliberately
 // simple and lossless after preview-only palette quantisation, not source editing.
 const bytes=[];let bits=0,accumulator=0,literals=0;
 const emit=code=>{accumulator|=code<<bits;bits+=9;while(bits>=8){bytes.push(accumulator&255);accumulator>>>=8;bits-=8;}};
 emit(256);
 for(let y=0;y<height;y++)for(let x=0;x<width;x++){
   if(literals===200){emit(256);literals=0;}
   const offset=((height-1-y)*width+x)*3;
   emit(colourMap[((source[offset]>>3)<<10)|((source[offset+1]>>3)<<5)|(source[offset+2]>>3)]);literals++;
 }
 emit(257);if(bits>0)bytes.push(accumulator&255);
 const compressed=Buffer.from(bytes);
 for(let i=0;i<compressed.length;i+=255){const block=compressed.subarray(i,Math.min(i+255,compressed.length));parts.push(Buffer.from([block.length]),block);}
 parts.push(Buffer.from([0]));
}
parts.push(Buffer.from([0x3b]));
const target=path.join(root,'Design/Art/Review/Hero_Animations_12fps.gif');
fs.writeFileSync(target,Buffer.concat(parts));
const report={file:target,width,height,frames,fps,palette:'global weighted median cut',durationSeconds:frames/fps,uniqueRenderedFrames:new Set(hashes).size,frameHashes:hashes};
if(report.uniqueRenderedFrames<8)throw Error('Animation preview is not advancing sufficiently');
fs.writeFileSync(path.join(root,'Design/Art/Review/GIF_VALIDATION.json'),JSON.stringify(report,null,2));
console.log(JSON.stringify({...report,frameHashes:undefined}));
