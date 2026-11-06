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
const imageFolder=fs.existsSync(path.join(root,'images','1080p'))?'images/1080p':'images';
const files=fs.readdirSync(path.join(root,imageFolder)).filter(n=>n.endsWith('.png')).sort();
const exportPath=path.join(root,'review','delivery-export.json');
const exportInfo=fs.existsSync(exportPath)?JSON.parse(fs.readFileSync(exportPath,'utf8')):null;
const report={scope:'opening_malaysia only',generatedAt:new Date().toISOString(),nativeSizeRequirement:[1920,1080],images:[],variantComparisons:[],audioFiles:[],warnings:[],timeline:{}};
for(const name of files){const file=path.join(root,imageFolder,name),im=readPng(file);const meta=fs.existsSync(file+'.meta')?fs.readFileSync(file+'.meta','utf8'):'';
 report.images.push({file:imageFolder+'/'+name,width:im.w,height:im.h,channels:im.channels,opaque:im.alphaZero===0&&im.alphaPartial===0,alphaZero:im.alphaZero,alphaOpaque:im.alphaOpaque,alphaPartial:im.alphaPartial,isolatedAlphaPixels:im.isolatedAlphaPixels,alphaBounds:im.bounds,sha256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'),unityMetaExists:!!meta,filterMode:Number(meta.match(/filterMode:\s*(-?\d+)/)?.[1]??-1),mipmapEnabled:Number(meta.match(/enableMipMap:\s*(\d+)/)?.[1]??-1)});
}
for(const shot of ['s02','s07','s10']){
 const baseFile=path.join(root,imageFolder,shot+'_char.png');if(!fs.existsSync(baseFile))continue;const base=readPng(baseFile);
 for(const kind of ['mouth_open','blink']){const file=path.join(root,imageFolder,shot+'_char_'+kind+'.png');if(!fs.existsSync(file))continue;const variant=readPng(file);if(base.w!==variant.w||base.h!==variant.h){report.variantComparisons.push({shot,kind,sameCanvas:false,passesStrictInvariant:false});continue;}
 // Generous face ROI; differences outside even this wider rectangle disprove exact invariance.
 const delivered=exportInfo?.variants.find(v=>v.file===imageFolder+'/'+shot+'_char_'+kind+'.png');
 const rect=delivered?delivered.maskPixelBounds.map((n,i)=>n/(i%2?base.h:base.w)):(shot==='s02'?[.38,.12,.57,.38]:shot==='s07'?[.18,.08,.48,.5]:[.15,.08,.48,.5]);
 let outsideChanged=0,insideChanged=0,maxDelta=0;
 for(let y=0;y<base.h;y++)for(let x=0;x<base.w;x++){const at=(y*base.w+x)*4;if(base.pixels[at+3]===0&&variant.pixels[at+3]===0)continue;let delta=0;for(let c=0;c<4;c++)delta=Math.max(delta,Math.abs(base.pixels[at+c]-variant.pixels[at+c]));if(!delta)continue;maxDelta=Math.max(maxDelta,delta);if(x>=rect[0]*base.w&&x<rect[2]*base.w&&y>=rect[1]*base.h&&y<rect[3]*base.h)insideChanged++;else outsideChanged++;}
 report.variantComparisons.push({shot,kind,sameCanvas:true,faceRoiNormalizedTopLeft:rect,insideChangedPixels:insideChanged,outsideChangedPixels:outsideChanged,maxChannelDelta:maxDelta,passesStrictInvariant:outsideChanged===0&&insideChanged>0});
 }}
const timelinePath=path.join(root,'cutscene.json');
if(fs.existsSync(timelinePath)){const t=JSON.parse(fs.readFileSync(timelinePath,'utf8').replace(/^\uFEFF/,''));let refs=[],issues=[];
 if(t.id!=='opening_malaysia')issues.push('wrong id');
 if(!Array.isArray(t.shots)||!Array.isArray(t.lines))issues.push('missing arrays');
 let cursor=0;for(const s of t.shots){if(s.start!==cursor||s.end<=s.start)issues.push('gap/overlap at '+s.id);cursor=s.end;if(!Array.isArray(s.fx))issues.push('fx missing');for(const l of s.layers){if(l.file)refs.push(l.file);for(const k of ['order','fromPosition','toPosition','fromScale','toScale'])if(!(k in l))issues.push('missing '+k);}}
 if(cursor!==t.duration)issues.push('end mismatch');
 for(const l of t.lines){if(l.start<0||l.end<=l.start||l.end>t.duration)issues.push('line range '+l.id);if(!l.zh||!l.en)issues.push('missing subtitles '+l.id);if(l.voice)refs.push(l.voice);if(l.mouthLayer)refs.push(l.mouthLayer);}
 if(t.music)refs.push(t.music);for(const a of t.ambience)if(a.file)refs.push(a.file);for(const ref of refs){const full=path.resolve(root,ref);if(!full.startsWith(root+path.sep)||!fs.existsSync(full))issues.push('missing/unsafe ref '+ref);}
 report.timeline={parsed:true,duration:t.duration,shotCount:t.shots.length,lineCount:t.lines.length,references:[...new Set(refs)],issues,allReferencesExist:issues.length===0,musicAvailable:!!t.music,recordedVoiceCount:t.lines.filter(l=>l.voice).length};
}
for(const folder of ['voice','music','sfx'])if(fs.existsSync(path.join(root,folder)))for(const n of fs.readdirSync(path.join(root,folder)))if(/\.(wav|mp3|ogg)$/i.test(n))report.audioFiles.push(folder+'/'+n);
if(report.images.some(x=>x.file.includes('_bg')&&(x.width!==1920||x.height!==1080)))report.warnings.push('Backgrounds are native 1672x941, not the requested 1920x1080. No native 8K claim.');
if(report.images.some(x=>x.isolatedAlphaPixels>0))report.warnings.push('Some transparent layers contain isolated edge-alpha samples; a clean-edge visual QA is required.');
if(report.variantComparisons.some(x=>!x.passesStrictInvariant))report.warnings.push('Imagegen variants fail strict unchanged-pixel invariance. Do not enable full-image mouth swaps as production lip sync.');
if(!report.audioFiles.length)report.warnings.push('No actual dialogue, orchestral score or ambience WAV files. See EXTERNAL_TOOL_PROMPTS.md.');
fs.writeFileSync(path.join(root,'review','validation.json'),JSON.stringify(report,null,2)+'\n');
console.log(JSON.stringify({imageCount:report.images.length,variantComparisons:report.variantComparisons,timeline:report.timeline,warnings:report.warnings},null,2));

