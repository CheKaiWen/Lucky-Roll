import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const out = path.join(root, 'Assets/CodexArt/Audio');
fs.mkdirSync(out, {recursive:true});
const sr=44100, tau=Math.PI*2;
const hz = midi => 440*Math.pow(2,(midi-69)/12);
const tri = phase => 2/Math.PI*Math.asin(Math.sin(phase));
let seed=82108;
function noise(){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/2147483648-1;}
function wav(name, samples){
  let peak=0;for(const value of samples)peak=Math.max(peak,Math.abs(value));
  const gain=peak>0?Math.min(1,0.78/peak):1;
  const data=Buffer.alloc(44+samples.length*2);
  data.write('RIFF',0);data.writeUInt32LE(data.length-8,4);data.write('WAVEfmt ',8);
  data.writeUInt32LE(16,16);data.writeUInt16LE(1,20);data.writeUInt16LE(1,22);
  data.writeUInt32LE(sr,24);data.writeUInt32LE(sr*2,28);data.writeUInt16LE(2,32);data.writeUInt16LE(16,34);
  data.write('data',36);data.writeUInt32LE(samples.length*2,40);
  let sum=0;
  for(let i=0;i<samples.length;i++){const v=Math.max(-1,Math.min(1,samples[i]*gain));data.writeInt16LE(Math.round(v*32767),44+i*2);sum+=v*v;}
  const target=path.join(out,name);if(fs.existsSync(target))throw new Error('Refusing to replace existing audio: '+target);
  fs.writeFileSync(target,data);
  return {file:name,sampleRate:sr,channels:1,seconds:samples.length/sr,peak:peak*gain,rms:Math.sqrt(sum/samples.length)};
}
function add(buffer,start,seconds,fn,level=1,wrap=false){
 const begin=Math.round(start*sr), length=Math.round(seconds*sr);
 for(let i=0;i<length;i++){const index=wrap?(begin+i)%buffer.length:begin+i;if(index<buffer.length)buffer[index]+=fn(i/sr,seconds)*level;}
}
function bell(freq,t){return (Math.sin(tau*freq*t)*Math.exp(-6*t)+0.23*Math.sin(tau*freq*2.01*t)*Math.exp(-11*t))*Math.min(1,t*500);}
function pluck(freq,t){return (0.7*tri(tau*freq*t)+0.3*Math.sin(tau*freq*t))*Math.exp(-8*t)*Math.min(1,t*450);}
const beat=60/112, duration=beat*32;
const music=new Float64Array(Math.round(duration*sr));
const chords=[[50,57,65],[48,55,64],[46,53,60],[48,55,64],[50,57,65],[53,60,67],[48,55,64],[45,52,60]];
const motif=[74,null,77,81,null,79,77,null,74,null,72,69,null,72,74,null];
for(let bar=0;bar<8;bar++){
 const start=bar*4*beat;
 for(let step=0;step<8;step++){
   const note=motif[(step+(bar%2)*8)%motif.length];
   if(note!==null)add(music,start+step*beat/2,0.65,t=>bell(hz(note),t),0.11,true);
   const arp=chords[bar][step%3]+12;
   add(music,start+step*beat/2,0.45,t=>pluck(hz(arp),t),0.045,true);
 }
 for(let b=0;b<4;b++){
   if(b%2===0)add(music,start+b*beat,0.22,t=>Math.sin(tau*(60*t+28*(1-Math.exp(-28*t))/28))*Math.exp(-19*t)*Math.min(1,t*300),0.13,true);
   else add(music,start+b*beat,0.09,t=>noise()*Math.exp(-55*t),0.035,true);
   add(music,start+(b+0.5)*beat,0.05,t=>noise()*Math.exp(-90*t),0.012,true);
 }
 const bass=hz(chords[bar][0]-12);
 add(music,start,2*beat,t=>Math.sin(tau*bass*t)*Math.exp(-2.5*t)*Math.min(1,t*100),0.09,true);
 add(music,start+2*beat,2*beat,t=>Math.sin(tau*bass*t)*Math.exp(-2.5*t)*Math.min(1,t*100),0.07,true);
}
// Remove DC without a fade: ring-wrapped note tails make a continuous loop.
const mean=music.reduce((a,b)=>a+b,0)/music.length;for(let i=0;i<music.length;i++)music[i]-=mean;
const report=[wav('MUS_NightMarket_Loop_v01.wav',music)];
const lucky=new Float64Array(Math.round(sr*1.0));
for(const [i,n] of [74,77,81].entries())add(lucky,i*0.09,0.65,t=>bell(hz(n),t),0.28);
report.push(wav('SFX_LuckyReady_v01.wav',lucky));
const curse=new Float64Array(Math.round(sr*0.65));
add(curse,0,0.6,t=>tri(tau*(330*t-85*t*t))*Math.exp(-7*t)*Math.min(1,t*400),0.25);
add(curse,0.08,0.5,t=>bell(246.94,t),0.13);
report.push(wav('SFX_Curse_v01.wav',curse));
const hit=new Float64Array(Math.round(sr*0.2));
add(hit,0,0.18,t=>(noise()*0.45+Math.sin(tau*740*t)*0.55)*Math.exp(-40*t)*Math.min(1,t*900),0.35);
report.push(wav('SFX_DiceHit_v01.wav',hit));
fs.writeFileSync(path.join(root,'Design/Art/AUDIO_REPORT.json'),JSON.stringify({originalProceduralSynthesis:true,bpm:112,meter:'4/4',bars:8,files:report},null,2));
console.log(JSON.stringify(report));
