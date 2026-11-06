import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import crypto from 'node:crypto';
const root=path.resolve(import.meta.dirname,'..');
const rgbaCache=new Map();
function readPng(file){
 if(rgbaCache.has(file))return rgbaCache.get(file);
 const b=fs.readFileSync(file);if(b.toString('hex',0,8)!=='89504e470d0a1a0a')throw Error('Not PNG '+file);
 let at=8,w,h,depth,type,interlace,parts=[];
 while(at<b.length){const len=b.readUInt32BE(at),tag=b.toString('ascii',at+4,at+8),d=b.subarray(at+8,at+8+len);
 if(tag==='IHDR'){w=d.readUInt32BE(0);h=d.readUInt32BE(4);depth=d[8];type=d[9];interlace=d[12];}
 if(tag==='IDAT')parts.push(d);at+=len+12;}
 if(depth!==8||![2,6].includes(type)||interlace!==0)throw Error('Unsupported PNG encoding '+file);
 const channels=type===6?4:3,stride=w*channels,raw=zlib.inflateSync(Buffer.concat(parts)),unfiltered=Buffer.alloc(stride*h),pixels=Buffer.alloc(w*h*4);
 const paeth=(a,b,c)=>{const p=a+b-c,pa=Math.abs(p-a),pb=Math.abs(p-b),pc=Math.abs(p-c);return pa<=pb&&pa<=pc?a:pb<=pc?b:c;};
 for(let y=0;y<h;y++){const f=raw[y*(stride+1)];for(let x=0;x<stride;x++){const ix=y*stride+x,up=y?unfiltered[ix-stride]:0,left=x>=channels?unfiltered[ix-channels]:0,ul=y&&x>=channels?unfiltered[ix-stride-channels]:0;
 const add=f===0?0:f===1?left:f===2?up:f===3?Math.floor((left+up)/2):f===4?paeth(left,up,ul):NaN;if(!Number.isFinite(add))throw Error('Filter');unfiltered[ix]=(raw[y*(stride+1)+x+1]+add)&255;}}
 let zero=0,opaque=0,partial=0,isolated=0,minX=w,minY=h,maxX=-1,maxY=-1;
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){const i=y*w+x,s=i*channels,d=i*4;pixels[d]=unfiltered[s];pixels[d+1]=unfiltered[s+1];pixels[d+2]=unfiltered[s+2];const a=channels===4?unfiltered[s+3]:255;pixels[d+3]=a;if(a===0)zero++;else if(a===255)opaque++;else partial++;if(a>10){minX=Math.min(minX,x);minY=Math.min(minY,y);maxX=Math.max(maxX,x);maxY=Math.max(maxY,y);}}
 if(channels===4)for(let y=1;y<h-1;y++)for(let x=1;x<w-1;x++){if(pixels[(y*w+x)*4+3]<32)continue;let n=0;for(let dy=-1;dy<=1;dy++)for(let dx=-1;dx<=1;dx++)if((dx||dy)&&pixels[((y+dy)*w+x+dx)*4+3]>=32)n++;if(n<=1)isolated++;}
 const result={w,h,channels,pixels,alphaZero:zero,alphaOpaque:opaque,alphaPartial:partial,isolatedAlphaPixels:isolated,bounds:[minX,minY,maxX+1,maxY+1]};rgbaCache.set(file,result);return result;
}

export {readPng};

