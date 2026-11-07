import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
const root=path.resolve(import.meta.dirname,'../..'), output=path.join(root,'Assets/CodexArt/Audio/SevenLands_v03'), review=path.join(root,'Design/Art/Review/Music_v03');
const design=JSON.parse(fs.readFileSync(path.join(root,'Design/Art/SEVEN_LANDS_MUSIC_V03.json'),'utf8').replace(/^\uFEFF/,''));
const SR=44100,TAU=Math.PI*2,PPQ=480;
fs.mkdirSync(path.join(output,'MIDI'),{recursive:true});fs.mkdirSync(review,{recursive:true});
const sha=b=>crypto.createHash('sha256').update(b).digest('hex');
const hz=m=>440*2**((m-69)/12);
let rngState=7731;function rnd(){rngState=(Math.imul(rngState,1664525)+1013904223)>>>0;return rngState/4294967296;}
const cache=new Map();
function voice(kind,midi,gate){
 const key=kind+':'+midi+':'+gate.toFixed(4);if(cache.has(key))return cache.get(key);
 const f=hz(midi),tail=kind==='pad'?.5:kind==='glass'?.38:kind==='bass'?.08:.13,len=Math.ceil((gate+tail)*SR),a=new Float32Array(len);
 let filtered=0;const cutoff=kind==='bass'?1250:kind==='air'?2400:kind==='brass'?3300:5400,lp=1-Math.exp(-TAU*cutoff/SR);
 for(let i=0;i<len;i++){const t=i/SR,at=Math.min(1,t/(kind==='pad'?.09:kind==='air'?.027:.006)),release=t<=gate?1:Math.max(0,1-(t-gate)/tail)**2;
 const p=TAU*f*t,pluck=Math.exp(-t/(kind==='wood'?.13:kind==='wire'?.20:.32));let v;
 if(kind==='silk')v=Math.sin(p+.95*Math.sin(2*p)*Math.exp(-12*t))*.58+Math.sin(2*p)*.2*pluck+Math.sin(3*p)*.12*Math.exp(-9*t);
 else if(kind==='wood')v=(Math.sin(p)*.72+Math.sin(p*2.01)*.24*Math.exp(-14*t)+Math.sin(p*4.02)*.1*Math.exp(-24*t))*Math.exp(-t/.26);
 else if(kind==='wire'){const bend=TAU*f*.004*(1-Math.exp(-t*30))/30;v=Math.sin(p+bend+1.35*Math.sin(2*p)*Math.exp(-8*t))*.65+Math.sin(3*p)*.13*Math.exp(-7*t);}
 else if(kind==='brass')v=.48*Math.sin(p+.003*Math.sin(TAU*5*t))+.28*Math.sin(2*p)+.14*Math.sin(3*p)*Math.exp(-t*3)+.07*Math.sin(4*p);
 else if(kind==='air')v=.7*Math.sin(p+.09*Math.sin(TAU*4.8*t))+.19*Math.sin(2*p+.07*Math.sin(TAU*3.3*t))+.04*Math.sin(7*p)*Math.exp(-8*t);
 else if(kind==='reed')v=.56*Math.sin(p+.17*Math.sin(TAU*5*t))+.22*Math.sin(2*p)+.12*Math.sin(4*p)*Math.exp(-2*t);
 else if(kind==='accordion')v=.43*Math.sin(p)+.26*Math.sin(p*1.0018)+.16*Math.sin(2*p)+.08*Math.sin(3*p)+.04*Math.sin(4*p);
 else if(kind==='glass')v=(Math.sin(p)+.29*Math.sin(p*2.001)+.11*Math.sin(p*3.99))*Math.exp(-t/Math.max(.16,gate*.65));
 else if(kind==='pad')v=.4*Math.sin(p)+.32*Math.sin(p*1.0013)+.18*Math.sin(2*p)*Math.exp(-.4*t);
 else if(kind==='bass')v=.76*Math.sin(p)+.20*Math.sin(2*p)+.07*Math.sin(3*p)*Math.exp(-10*t);
 else if(kind==='pluck')v=(.67*Math.sin(p)+.23*Math.sin(2*p)+.13*Math.sin(3*p))*Math.exp(-t/.2);
 else throw Error('Unknown voice '+kind);
 const sustain=['silk','wire','reed'].includes(kind)?(.42+.58*Math.exp(-t*6)):kind==='bass'?(.55+.45*Math.exp(-t*11)):1;
 filtered+=lp*(v*at*release*sustain-filtered);a[i]=filtered;
 }cache.set(key,a);return a;
}
const drums=new Map();
function drum(kind){
 if(drums.has(kind))return drums.get(kind);
 const len=Math.round(SR*(kind==='kick'?.3:kind==='snare'?.19:kind==='hat'?.07:kind==='low'?.22:.13)),a=new Float32Array(len);let lowNoise=0;
 for(let i=0;i<len;i++){const t=i/SR,n=rnd()*2-1;lowNoise+=.25*(n-lowNoise);const atk=Math.min(1,t*1500);let v;
 if(kind==='kick')v=Math.sin(TAU*(46*t+100*(1-Math.exp(-32*t))/32))*Math.exp(-20*t)*atk;
 else if(kind==='snare')v=((n-lowNoise)*.63+Math.sin(TAU*185*t)*.33)*Math.exp(-24*t)*atk;
 else if(kind==='hat')v=(n-lowNoise)*Math.exp(-70*t)*atk*.36;
 else if(kind==='low')v=(Math.sin(TAU*(95*t+50*(1-Math.exp(-24*t))/24))*.85+lowNoise*.12)*Math.exp(-19*t)*atk;
 else v=(Math.sin(TAU*285*t)*.45+(n-lowNoise)*.26)*Math.exp(-42*t)*atk;
 a[i]=v*(i<len-160?1:(len-1-i)/160);
 }drums.set(kind,a);return a;
}
function event(arr,track,t,d,n,v=.7,kind=null,pan=0){if(n===null)return;arr.push({track,t,d,n,v,kind,pan});}
function compose(s,boss){
 const bars=boss?s.bossBars:s.bars,bpm=boss?s.bossBpm:s.bpm,events=[],theme=boss?s.bossTheme:s.theme;
 const swing=t=>s.groove==='swing'&&Math.abs(t%1-.5)<.001?t+.105:t;
 for(let bar=0;bar<bars;bar++){
 const section=Math.floor(bar/8),local=bar%8,pattern=theme[(bar+(section===2?2:0))%4],chord=s.chords[bar%8],start=bar*s.beats;
 const breakdown=!boss&&section%4===2&&local<2;
 for(let i=0;i<pattern.length;i++){
 let n=pattern[i];if(n===null)continue;
 if(!boss&&s.id!=='japan'&&local===3&&i===pattern.length-2)continue;
 if(breakdown&&i%2)continue;
 const shift=section%4===1&&local>=4?12:section%4===3&&i===0?12:0;
 const t=swing(i*.5),gate=.5*(s.groove==='swing'?.62:s.id==='japan'?.94:.8);
 event(events,'lead',start+t,gate,s.root+n+12+shift,(boss?.78:.68)*(i%2?.9:1),s.lead,-.12);
 }
 // Each region uses its own harmonic rhythm, bass movement and percussion pattern.
 const pads=s.id==='vegas'?[.5,2.5]:s.id==='russia'?[1,2]:s.id==='india'?[0,2]:s.id==='malaysia'?[0,1.5]:s.id==='japan'?[0]:s.id==='arabia'?[0,2.5]:[0,2];
 for(const t of pads){const gate=s.id==='japan'?s.beats*.82:s.id==='vegas'?.36:s.id==='russia'?.3:.65;for(const [j,n]of chord.entries())event(events,'harmony',start+t,gate,s.root+n,(s.id==='japan'?.29:.22)*(boss?1.12:1),s.id==='japan'?'pad':s.id==='vegas'?'brass':'pluck',-.55+j*.35);}
 let bass;
 if(s.id==='vegas')bass=[[0,chord[0]],[1,chord[1]],[2,chord[2]],[3,bar%2?7:10]];
 else if(s.id==='malaysia')bass=[[0,chord[0]],[1.5,chord[2]],[2.5,chord[1]]];
 else if(s.id==='india')bass=[[0,chord[0]],[1,chord[2]],[2,chord[0]],[3,chord[1]]];
 else if(s.id==='russia')bass=[[0,chord[0]]];
 else if(s.id==='japan')bass=[[0,chord[0]],[2.5,chord[2]]];
 else if(s.id==='arabia')bass=[[0,chord[0]],[1.5,chord[2]],[2.75,chord[1]]];
 else bass=[[0,chord[0]],[1.5,chord[2]],[2,chord[0]],[3.25,chord[1]]];
 for(const [t,n]of bass)if(t<s.beats)event(events,'bass',start+t,s.id==='russia'?.7:.39,s.root+n-12,boss?.62:.53,'bass',0);
 // Countermelody enters late, with region-specific pulse grouping and register.
 if(section%4===1||section%4===3||boss&&local>=4){for(let i=0;i<chord.length;i++){const t=s.id==='russia'?i*.5+.25:s.id==='india'?i*.75+.25:i*.75+.5;if(t<s.beats)event(events,'counter',start+t,.3,s.root+chord[i]+24,.18,boss?'wire':'glass',.48);}}
 const grooves={
 market:{kick:[0,2],snare:[1,3],hat:[.5,1.5,2.5,3.5],low:[1.75,3.75]},
 swing:{kick:[0,2.5],snare:[1,3],hat:[swing(.5),swing(1.5),swing(2.5),swing(3.5)],low:[3.75]},
 temple:{kick:[0,2.5],snare:[1.75],hat:[.5,1.5,2,3.5],low:[3]},
 kampung:{kick:[0,1.5],snare:[1,2.5],hat:[.5,1.5,2.5],low:[2]},
 kolam:{kick:[0,1,2],snare:[1.5,3],hat:[.5,1.5,2.5,3],low:[2.75]},
 bazaar:{kick:[0,2.75],snare:[1.5,3.5],hat:[.5,1,2,3],low:[2.5]},
 winter:{kick:[0],snare:[1,2],hat:[.5,1.5,2.5],low:local%4===3?[2.5]:[]}
 }[s.groove];
 for(const [kind,times]of Object.entries(grooves))for(const t of times)if(t<s.beats&&(!breakdown||kind==='hat'))event(events,'drums',start+t,.1,kind==='kick'?36:kind==='snare'?38:kind==='hat'?42:45,(kind==='hat'?.28:kind==='kick'?.57:.37)*(boss?1.15:1),kind,kind==='hat'?.35:kind==='snare'?-.12:0);
 if(boss&&local%4===3){for(let k=0;k<3;k++){const t=s.beats-.75+k*.25;event(events,'drums',start+t,.1,45,.31,'low',-.3+k*.3);}}
 }return {events,bars,bpm,beats:bars*s.beats};
}
function varlen(n){const b=[n&127];while(n>>=7)b.unshift((n&127)|128);return Buffer.from(b);}
function chunk(tag,b){const h=Buffer.alloc(8);h.write(tag);h.writeUInt32BE(b.length,4);return Buffer.concat([h,b]);}
function midi(s,score,name){
 const tempo=Math.round(60000000/score.bpm),tm=Buffer.alloc(3);tm.writeUIntBE(tempo,0,3);
 const meta=Buffer.concat([Buffer.from([0,255,81,3]),tm,Buffer.from([0,255,88,4,s.denominator===8?s.beats*2:s.beats,s.denominator===8?3:2,24,8]),varlen(Math.round(score.beats*PPQ)),Buffer.from([255,47,0])]);
 const tracks=[chunk('MTrk',meta)];
 const configs=[['lead',0,s.gm],['harmony',1,88],['bass',2,38],['counter',3,10],['drums',9,0]];
 for(const [track,ch,program]of configs){const ev=[];ev.push({tick:0,rank:0,data:Buffer.from([0xc0|ch,program])});const title=Buffer.from(name+' / '+track);ev.push({tick:0,rank:0,data:Buffer.concat([Buffer.from([255,3]),varlen(title.length),title])});
 for(const e of score.events.filter(e=>e.track===track)){const on=Math.round(e.t*PPQ),off=Math.min(Math.round(score.beats*PPQ),Math.round((e.t+e.d)*PPQ));ev.push({tick:on,rank:2,data:Buffer.from([0x90|ch,e.n,Math.max(1,Math.round(e.v*112))])},{tick:off,rank:1,data:Buffer.from([0x80|ch,e.n,0])});}
 ev.sort((a,b)=>a.tick-b.tick||a.rank-b.rank);const data=[];let at=0;for(const e of ev){data.push(varlen(e.tick-at),e.data);at=e.tick;}data.push(varlen(Math.round(score.beats*PPQ)-at),Buffer.from([255,47,0]));tracks.push(chunk('MTrk',Buffer.concat(data)));
 }const h=Buffer.alloc(6);h.writeUInt16BE(1,0);h.writeUInt16BE(tracks.length,2);h.writeUInt16BE(PPQ,4);return Buffer.concat([chunk('MThd',h),...tracks]);
}
function render(s,boss){
 cache.clear();rngState=7731+s.id.split('').reduce((a,c)=>a+c.charCodeAt(0),0)+(boss?1000:0);
 const score=compose(s,boss),seconds=score.beats*60/score.bpm,N=Math.round(seconds*SR),left=new Float32Array(N),right=new Float32Array(N),beat=60/score.bpm;
 for(const e of score.events){const wave=e.track==='drums'?drum(e.kind):voice(e.kind,e.n,e.d*beat),at=Math.round(e.t*beat*SR),gain=e.v*(e.track==='lead'?.24:e.track==='harmony'?.13:e.track==='bass'?.31:e.track==='counter'?.13:.24),angle=(e.pan+1)*Math.PI/4,gl=Math.cos(angle)*gain,gr=Math.sin(angle)*gain;for(let i=0;i<wave.length;i++){const j=(at+i)%N;left[j]+=wave[i]*gl;right[j]+=wave[i]*gr;}}
 // Circular feed-forward stereo delays preserve the loop's tails without a fade-to-silence restart.
 const dl=Math.round(beat*.75*SR),dr=Math.round(beat*1.25*SR),room=Math.round(.031*SR);
 const ol=new Float32Array(N),or=new Float32Array(N);let sumL=0,sumR=0;
 for(let i=0;i<N;i++){const a=(i-dl+N)%N,b=(i-dr+N)%N,c=(i-room+N)%N;ol[i]=Math.tanh((left[i]+right[a]*.13+left[b]*.065+right[c]*.08)*1.5);or[i]=Math.tanh((right[i]+left[b]*.13+right[a]*.065+left[c]*.08)*1.5);sumL+=ol[i];sumR+=or[i];}
 sumL/=N;sumR/=N;let energy=0,peak=0;for(let i=0;i<N;i++){ol[i]-=sumL;or[i]-=sumR;energy+=ol[i]**2+or[i]**2;peak=Math.max(peak,Math.abs(ol[i]),Math.abs(or[i]));}
 const rms=Math.sqrt(energy/(2*N)),gain=Math.min(.14/rms,.85/peak),wav=Buffer.alloc(44+N*4);wav.write('RIFF');wav.writeUInt32LE(wav.length-8,4);wav.write('WAVEfmt ',8);wav.writeUInt32LE(16,16);wav.writeUInt16LE(1,20);wav.writeUInt16LE(2,22);wav.writeUInt32LE(SR,24);wav.writeUInt32LE(SR*4,28);wav.writeUInt16LE(4,32);wav.writeUInt16LE(16,34);wav.write('data',36);wav.writeUInt32LE(N*4,40);
 let diff=0;for(let i=0;i<N;i++){const l=Math.round(ol[i]*gain*32767),r=Math.round(or[i]*gain*32767);wav.writeInt16LE(l,44+i*4);wav.writeInt16LE(r,46+i*4);diff+=Math.abs(l-r);}
 const cue='music_'+(boss?'boss_':'combat_')+s.id,name='MUS_'+(boss?'Boss_':'Combat_')+s.id+'_v03',file=path.join(output,name+'.wav'),mid=midi(s,score,name);
 if(fs.existsSync(file))throw Error('Will not overwrite existing music '+file);
 const tmp=path.join(review,name+'.tmp');fs.writeFileSync(tmp,wav);fs.renameSync(tmp,file);fs.writeFileSync(path.join(output,'MIDI',name+'.mid'),mid);
 const previewN=Math.min(Math.round(12*SR),N),preview=Buffer.from(wav.subarray(0,44+previewN*4));preview.writeUInt32LE(preview.length-8,4);preview.writeUInt32LE(previewN*4,40);for(let i=0;i<previewN;i++){const fade=Math.min(1,i/(SR*.03),(previewN-1-i)/(SR*.25));for(let c=0;c<2;c++){const at=44+i*4+c*2;preview.writeInt16LE(Math.round(preview.readInt16LE(at)*Math.max(0,fade)),at);}}fs.writeFileSync(path.join(review,name+'_preview.wav'),preview);
 return {region:s.id,type:boss?'boss':'combat',cue,title:boss?s.bossTitle:s.title,file:path.relative(root,file).replaceAll('\\','/'),midi:'Assets/CodexArt/Audio/SevenLands_v03/MIDI/'+name+'.mid',seconds:N/SR,bpm:score.bpm,timeSignature:(s.denominator===8?s.beats*2:s.beats)+'/'+s.denominator,bars:score.bars,sampleRate:SR,pcmBits:16,channels:2,loop:true,rmsDbfs:20*Math.log10(rms*gain),peakDbfs:20*Math.log10(peak*gain),seamDelta:Math.max(Math.abs(ol[0]-ol[N-1]),Math.abs(or[0]-or[N-1]))*gain,stereoDifferent:diff>0,sha256:sha(wav),midiSha256:sha(mid),noteFingerprint:sha(Buffer.from(JSON.stringify(score.events.filter(e=>e.track==='lead').map(e=>[e.t,e.d,e.n])))),listenedByHuman:false,realInstrumentRecording:false};
}
const results=[];
for(const s of design.tracks)for(const boss of [false,true]){const r=render(s,boss);results.push(r);console.log(JSON.stringify({cue:r.cue,seconds:r.seconds,peakDbfs:r.peakDbfs,seam:r.seamDelta}));}
if(new Set(results.map(r=>r.sha256)).size!==14||new Set(results.map(r=>r.noteFingerprint)).size!==14)throw Error('Duplicate music');
const report={version:3,generatedAt:new Date().toISOString(),method:'Original hand-authored composition rendered with original disclosed software synthesis. Not a real orchestra, not generated by an external music model.',allHumanAuditionPending:true,files:results};
fs.writeFileSync(path.join(output,'music-manifest.json'),JSON.stringify(report,null,2)+'\n');
fs.writeFileSync(path.join(review,'render-report.json'),JSON.stringify(report,null,2)+'\n');
fs.writeFileSync(path.join(output,'music-ready.json'),JSON.stringify({version:3,files:14}));
console.log(JSON.stringify({finished:true,tracks:14,totalSeconds:results.reduce((a,r)=>a+r.seconds,0)}));

