import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import crypto from 'node:crypto';
import {readPng} from './png-io.mjs';
const root=path.resolve(import.meta.dirname,'..'), src=path.join(root,'images'), out=path.join(src,'1080p');
fs.mkdirSync(out,{recursive:true});
const W=1920,H=1080;
function crc32(buffer){let crc=0xffffffff;for(const byte of buffer){crc^=byte;for(let j=0;j<8;j++)crc=(crc>>>1)^((crc&1)?0xedb88320:0);}return (crc^0xffffffff)>>>0;}
function chunk(tag,data){const name=Buffer.from(tag),b=Buffer.alloc(data.length+12);b.writeUInt32BE(data.length,0);name.copy(b,4);data.copy(b,8);b.writeUInt32BE(crc32(Buffer.concat([name,data])),data.length+8);return b;}
function png(pixels,w=W,h=H){const ihdr=Buffer.alloc(13);ihdr.writeUInt32BE(w,0);ihdr.writeUInt32BE(h,4);ihdr[8]=8;ihdr[9]=6;const stride=w*4,raw=Buffer.alloc((stride+1)*h);for(let y=0;y<h;y++)pixels.copy(raw,y*(stride+1)+1,y*stride,(y+1)*stride);return Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',ihdr),chunk('IDAT',zlib.deflateSync(raw,{level:9})),chunk('IEND',Buffer.alloc(0))]);}
function resize(im){const dst=Buffer.alloc(W*H*4);for(let y=0;y<H;y++){const fy=Math.max(0,Math.min(im.h-1,(y+.5)*im.h/H-.5)),y0=Math.floor(fy),y1=Math.min(im.h-1,y0+1),ty=fy-y0;for(let x=0;x<W;x++){const fx=Math.max(0,Math.min(im.w-1,(x+.5)*im.w/W-.5)),x0=Math.floor(fx),x1=Math.min(im.w-1,x0+1),tx=fx-x0;const ix=[(y0*im.w+x0)*4,(y0*im.w+x1)*4,(y1*im.w+x0)*4,(y1*im.w+x1)*4],weights=[(1-tx)*(1-ty),tx*(1-ty),(1-tx)*ty,tx*ty];let a=0,r=0,g=0,b=0;for(let k=0;k<4;k++){const q=ix[k],wa=weights[k]*im.pixels[q+3];a+=wa;r+=im.pixels[q]*wa;g+=im.pixels[q+1]*wa;b+=im.pixels[q+2]*wa;}const d=(y*W+x)*4;if(a>0){dst[d]=Math.round(r/a);dst[d+1]=Math.round(g/a);dst[d+2]=Math.round(b/a);dst[d+3]=Math.round(a);}}}return dst;}
function cleanTinyAlpha(pixels){const seen=new Uint8Array(W*H),q=new Int32Array(W*H);let removed=0;
for(let i=0;i<W*H;i++){if(seen[i]||pixels[i*4+3]<8)continue;let head=0,tail=1;q[0]=i;seen[i]=1;while(head<tail){const at=q[head++],x=at%W,y=Math.floor(at/W);for(let dy=-1;dy<=1;dy++)for(let dx=-1;dx<=1;dx++){const nx=x+dx,ny=y+dy;if(!(dx||dy)||nx<0||nx>=W||ny<0||ny>=H)continue;const n=ny*W+nx;if(!seen[n]&&pixels[n*4+3]>=8){seen[n]=1;q[tail++]=n;}}}if(tail<=6){for(let j=0;j<tail;j++){pixels.fill(0,q[j]*4,q[j]*4+4);removed++;}}}
for(let i=0;i<W*H;i++)if(pixels[i*4+3]<=2){pixels.fill(0,i*4,i*4+4);}
return removed;}
const maskRects={
s02:{mouth_open:[.461,.282,.505,.326],blink:[.425,.184,.518,.244]},
s07:{mouth_open:[.388,.346,.432,.385],blink:[.349,.255,.451,.315]},
s10:{mouth_open:[.373,.310,.398,.353],blink:[.340,.238,.383,.283]}
};
const manifest={purpose:'Technical normalization and localized assembly of AI-generated edits. No new art is drawn procedurally.',sourceResolution:[1672,941],exportResolution:[W,H],native1080p:false,native8K:false,resampling:'alpha-premultiplied bilinear, less than 0.04% aspect change',alphaCleanup:'remove disconnected alpha>=8 components of <=6 pixels; alpha<=2 cleared; preserve larger intentional bloom and hair',baseExports:[],variants:[]};
const bases=fs.readdirSync(src).filter(n=>n.endsWith('.png')&&!/_(mouth_open|blink)\.png$/.test(n)).sort();
const exportPixels=new Map();
for(const name of bases){const original=readPng(path.join(src,name)),pixels=resize(original);const removed=original.channels===4?cleanTinyAlpha(pixels):0;fs.writeFileSync(path.join(out,name),png(pixels));exportPixels.set(name,pixels);manifest.baseExports.push({file:'images/1080p/'+name,source:'images/'+name,sourceWidth:original.w,sourceHeight:original.h,removedTinyAlphaPixels:removed});}
for(const shot of Object.keys(maskRects))for(const kind of ['mouth_open','blink']){const name=shot+'_char_'+kind+'.png',baseName=shot+'_char.png',base=exportPixels.get(baseName),candidate=resize(readPng(path.join(src,name))),result=Buffer.from(base),rect=maskRects[shot][kind],bounds=[Math.floor(rect[0]*W),Math.floor(rect[1]*H),Math.ceil(rect[2]*W),Math.ceil(rect[3]*H)],cx=(bounds[0]+bounds[2])/2,cy=(bounds[1]+bounds[3])/2,rx=(bounds[2]-bounds[0])/2,ry=(bounds[3]-bounds[1])/2;
for(let y=bounds[1];y<bounds[3];y++)for(let x=bounds[0];x<bounds[2];x++){const d=Math.sqrt(((x+.5-cx)/rx)**2+((y+.5-cy)/ry)**2);if(d>=1)continue;let t=Math.min(1,(1-d)/.24);t=t*t*(3-2*t);const at=(y*W+x)*4;for(let c=0;c<4;c++)result[at+c]=Math.round(base[at+c]*(1-t)+candidate[at+c]*t);}
let changedInside=0,changedOutside=0;
for(let y=0;y<H;y++)for(let x=0;x<W;x++){const at=(y*W+x)*4;let diff=false;for(let c=0;c<4;c++)if(result[at+c]!==base[at+c])diff=true;if(diff){if(x>=bounds[0]&&x<bounds[2]&&y>=bounds[1]&&y<bounds[3])changedInside++;else changedOutside++;}}
if(changedOutside!==0||changedInside===0)throw Error('Face invariant failed '+name);
fs.writeFileSync(path.join(out,name),png(result));manifest.variants.push({file:'images/1080p/'+name,sourceEdit:'images/'+name,base:'images/1080p/'+baseName,sourceTool:'OpenAI built-in image_gen.imagegen',method:'Only generated facial patch assembled over frozen exported base; feathered ellipse inside explicit bounds',maskNormalizedTopLeft:rect,maskPixelBounds:bounds,changedInside,changedOutside,passesPixelInvariant:changedOutside===0});
}
fs.writeFileSync(path.join(root,'review','delivery-export.json'),JSON.stringify(manifest,null,2)+'\n');
console.log(JSON.stringify({exports:manifest.baseExports.length+manifest.variants.length,variants:manifest.variants},null,2));

