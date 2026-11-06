import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';

const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..');
const out=path.join(root,'Assets/CodexArt/Audio/Pack_v02');
fs.mkdirSync(out,{recursive:true});
const SR=44100, TAU=Math.PI*2, report=[];
let seed=76082108;
const random=()=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296;};
const noise=()=>random()*2-1;
const hz=n=>440*2**((n-69)/12);
const sine=(f,t)=>Math.sin(TAU*f*t);
const triangle=(f,t)=>2/Math.PI*Math.asin(sine(f,t));
function note(f,t,kind='pluck'){
 const attack=Math.min(1,t*250);
 if(kind==='bell')return attack*(sine(f,t)*Math.exp(-5*t)+0.22*sine(f*2.003,t)*Math.exp(-9*t)+0.08*sine(f*3.99,t)*Math.exp(-13*t));
 if(kind==='pad')return (sine(f,t)+0.25*sine(f*1.003,t)+0.18*sine(f*2,t))*Math.min(1,t*8)*Math.exp(-1.4*t);
 if(kind==='bass')return (0.65*triangle(f,t)+0.35*sine(f,t))*attack*Math.exp(-4*t);
 if(kind==='lead')return (0.6*sine(f*(1+0.002*sine(5,t)),t)+0.23*triangle(f,t))*attack*Math.exp(-3.8*t);
 return attack*(triangle(f,t)*0.62+sine(f*2,t)*0.2+sine(f,t)*0.18)*Math.exp(-9*t);
}
function add(buf,start,length,fn,gain=1,wrap=false){const a=Math.round(start*SR),count=Math.round(length*SR);for(let i=0;i<count;i++){const ix=wrap?(a+i)%buf.length:a+i;if(ix<buf.length)buf[ix]+=fn(i/SR,length)*gain;}}
function write(name,buf,meta={}){
 const target=path.join(out,name+'.wav');
 if(fs.existsSync(target))throw Error('Existing audio is protected: '+name);
 let dc=0;for(const v of buf)dc+=v;dc/=buf.length;
 let peak=0;for(let i=0;i<buf.length;i++){buf[i]-=dc;peak=Math.max(peak,Math.abs(buf[i]));}
 const desired=meta.music?0.58:0.72,gain=peak>0?Math.min(2.5,desired/peak):1;
 const data=Buffer.alloc(44+buf.length*2);data.write('RIFF');data.writeUInt32LE(data.length-8,4);data.write('WAVEfmt ',8);data.writeUInt32LE(16,16);data.writeUInt16LE(1,20);data.writeUInt16LE(1,22);data.writeUInt32LE(SR,24);data.writeUInt32LE(SR*2,28);data.writeUInt16LE(2,32);data.writeUInt16LE(16,34);data.write('data',36);data.writeUInt32LE(buf.length*2,40);
 let sum=0;for(let i=0;i<buf.length;i++){const v=Math.tanh(buf[i]*gain);data.writeInt16LE(Math.round(v*32767),44+i*2);sum+=v*v;}
 fs.writeFileSync(target,data);report.push({id:name,path:path.relative(root,target).replaceAll('\\','/'),seconds:buf.length/SR,pcmBits:16,sampleRate:SR,channels:1,rms:Math.sqrt(sum/buf.length),...meta});
}
function effect(name,seconds,draw){const buf=new Float64Array(Math.round(seconds*SR));draw(buf);for(let i=Math.max(0,buf.length-220);i<buf.length;i++)buf[i]*=(buf.length-1-i)/220;write(name,buf);}
function burst(buf,t,seconds,freq,level=.3){add(buf,t,seconds,x=>(noise()*.5+sine(freq,x)*.5)*Math.exp(-30*x)*Math.min(1,x*1200),level);}
function chord(buf,start,notes,kind='bell',level=.1,len=.8){for(const n of notes)add(buf,start,len,t=>note(hz(n),t,kind),level);}

// Purpose-built variants keep repeated movement and attacks from sounding identical.
for(let i=1;i<=3;i++){
 effect('SFX_ThrowDice_'+i,.32,b=>{add(b,0,.2,t=>noise()*Math.sin(Math.PI*t/.2)**2*Math.exp(-6*t),.2);add(b,.015,.2,t=>note(750+i*87,t,'pluck'),.12);});
 effect('SFX_DiceImpact_'+i,.24,b=>{burst(b,0,.09,800+i*90,.32);burst(b,.028,.13,1350+i*65,.2);});
 effect('SFX_Dash_'+i,.36,b=>{add(b,0,.3,t=>noise()*Math.sin(Math.PI*t/.3)*Math.exp(-7*t),.27);add(b,0,.24,t=>sine(1250-2700*t,t)*Math.exp(-15*t),.07);});
 effect('SFX_FootstepStone_'+i,.14,b=>{burst(b,0,.07,170+i*23,.18);add(b,.012,.09,t=>noise()*Math.exp(-60*t),.06);});
 effect('SFX_FootstepWood_'+i,.18,b=>{add(b,0,.16,t=>(sine(240+i*19,t)+.3*sine(570+i*31,t))*Math.exp(-32*t)*Math.min(1,t*1200),.19);});
 effect('SFX_LootCoin_'+i,.6,b=>{chord(b,0,[81+i,88+i],'bell',.14,.5);chord(b,.065,[93+i],'bell',.08,.5);});
 effect('SFX_UIClick_'+i,.12,b=>{add(b,0,.10,t=>note(720+i*63,t,'pluck'),.19);});
}
for(let i=1;i<=2;i++){
 effect('SFX_DiceMiss_'+i,.2,b=>burst(b,0,.17,370+i*40,.2));
 effect('SFX_PlayerHurt_'+i,.48,b=>{burst(b,0,.2,130+i*20,.26);add(b,.01,.4,t=>triangle(230-250*t,t)*Math.exp(-12*t)*Math.min(1,t*700),.18);});
 effect('SFX_EnemyHit_'+i,.23,b=>{burst(b,0,.15,330+i*45,.25);add(b,.012,.18,t=>note(170+i*30,t,'bass'),.12);});
 effect('SFX_EnemyDeath_'+i,.5,b=>{burst(b,0,.25,140+i*20,.22);add(b,0,.45,t=>sine(350-500*t,t)*Math.exp(-12*t)*Math.min(1,t*400),.13);});
 effect('SFX_BlastNormal_'+i,.65,b=>{burst(b,0,.45,75+i*13,.45);add(b,0,.55,t=>sine(95-65*t,t)*Math.exp(-10*t)*Math.min(1,t*900),.33);});
}
effect('SFX_PlayerDeath',1.1,b=>{burst(b,0,.3,110,.25);chord(b,.1,[62,57,53],'bell',.13,.95);});
effect('SFX_LootUpgrade',1.3,b=>{[74,77,81,86].forEach((n,i)=>chord(b,i*.09,[n],'bell',.15,.9));});
effect('SFX_UIHover',.09,b=>add(b,0,.08,t=>note(1050,t,'pluck'),.10));
effect('SFX_UIBack',.23,b=>{chord(b,0,[76],'pluck',.16,.15);chord(b,.065,[69],'pluck',.12,.15);});
effect('SFX_UIDeny',.3,b=>{chord(b,0,[55,56],'pluck',.14,.26);});
effect('SFX_BlastLucky',1.0,b=>{burst(b,0,.4,80,.3);chord(b,0,[74,77,81,86],'bell',.12,.95);});
effect('SFX_LuckyReady',.85,b=>[74,77,81].forEach((n,i)=>chord(b,i*.07,[n],'bell',.17,.65)));
effect('SFX_Curse',.8,b=>{chord(b,0,[61,62],'bell',.13,.7);add(b,0,.5,t=>triangle(440-420*t,t)*Math.exp(-8*t)*Math.min(1,t*400),.12);});
effect('SFX_Bust',.9,b=>{burst(b,0,.35,90,.32);add(b,0,.7,t=>triangle(280-250*t,t)*Math.exp(-8*t)*Math.min(1,t*500),.18);});
effect('SFX_RoomClear',1.2,b=>[62,65,69,74].forEach((n,i)=>chord(b,i*.08,[n],'bell',.14,.85)));
effect('SFX_DoorOpen',.7,b=>{add(b,0,.5,t=>noise()*.17*Math.sin(Math.PI*t/.5)*(.6+.4*sine(70,t)),.6);burst(b,.38,.17,190,.2);});
effect('SFX_BossWarning',1.2,b=>{chord(b,0,[38,45,50],'bell',.2,1.1);add(b,0,.95,t=>sine(85,t)*Math.exp(-4*t)*Math.min(1,t*40),.17);});
effect('SFX_SpawnWarning',.35,b=>{chord(b,0,[77],'pluck',.1,.3);chord(b,.09,[74],'pluck',.09,.2);});
effect('SFX_Bell108',2.4,b=>{[1,2.01,2.76,4.07].forEach((r,i)=>add(b,0,2.35,t=>sine(220*r,t)*Math.exp(-(1.8+i*.7)*t)*Math.min(1,t*600),.18/(i+1)));});

const specs=[
 {id:'MUS_Combat_NightMarket',bpm:120,root:50,kind:'pluck',energy:.7,bars:16},
 {id:'MUS_Combat_NeonCasino',bpm:132,root:45,kind:'lead',energy:.85,bars:16},
 {id:'MUS_Combat_MountainTemple',bpm:104,root:50,kind:'bell',energy:.55,bars:16},
 {id:'MUS_Boss_LuckyNumber',bpm:140,root:50,kind:'lead',energy:1,bars:16},
 {id:'MUS_Menu_TravellersCharm',bpm:90,root:50,kind:'bell',energy:.2,bars:8}
];
for(const spec of specs){
 const beat=60/spec.bpm,seconds=spec.bars*4*beat,b=new Float64Array(Math.round(seconds*SR));
 const scale=[0,3,5,7,10,12,15,17];
 const progress=[0,-2,-4,-2,0,3,-2,-5];
 const theme=[0,null,2,4,3,null,2,1,0,null,-1,0,2,1,null,-2];
 for(let bar=0;bar<spec.bars;bar++){
  const start=bar*4*beat,tonic=spec.root+progress[bar%8];
  const harmony=[tonic+12,tonic+15,tonic+19];
  for(const n of harmony)add(b,start,4*beat,t=>note(hz(n),t,'pad'),.025,true);
  for(let s=0;s<8;s++){
   const n=harmony[s%3]+(bar>=8?12:0);
   add(b,start+s*beat/2,.5,t=>note(hz(n),t,spec.kind),.07,true);
   const ix=theme[(s+(bar%2)*8)%16];
   if(ix!==null && (spec.energy>.3 || s%2===0)){
    const degree=((ix%scale.length)+scale.length)%scale.length;
    const octave=ix<0?-12:0;
    add(b,start+s*beat/2,.8,t=>note(hz(spec.root+24+scale[degree]+octave),t,'lead'),.065,true);
   }
  }
  for(let pulse=0;pulse<4;pulse++){
   add(b,start+pulse*beat,beat*.85,t=>note(hz(tonic-12+(pulse===3?7:0)),t,'bass'),.11*spec.energy,true);
   if(pulse===0||pulse===2||spec.energy>.9 && pulse===3)add(b,start+pulse*beat,.23,t=>sine(48+70*Math.exp(-30*t),t)*Math.exp(-18*t)*Math.min(1,t*1000),.18*spec.energy,true);
   if(pulse===1||pulse===3)add(b,start+pulse*beat,.17,t=>(noise()*.75+sine(185,t)*.25)*Math.exp(-23*t)*Math.min(1,t*1500),.105*spec.energy,true);
   for(let half=0;half<2;half++)add(b,start+(pulse+half*.5)*beat,.065,t=>noise()*Math.exp(-70*t)*Math.min(1,t*1800),.025*spec.energy,true);
  }
  if(bar%4===3 && spec.energy>.6)for(let fill=0;fill<4;fill++)add(b,start+3*beat+fill*beat/4,.14,t=>note(150-fill*17,t,'bass')+noise()*.1*Math.exp(-30*t),.08,true);
 }
 write(spec.id,b,{music:true,loop:true,bpm:spec.bpm,bars:spec.bars});
}
function sting(name,seconds,events){const b=new Float64Array(Math.round(seconds*SR));for(const event of events)chord(b,event[0],event[1],event[2]||'bell',event[3]||.12,event[4]||1.2);for(let i=b.length-3000;i<b.length;i++)b[i]*=(b.length-1-i)/3000;write(name,b,{music:true,loop:false});}
sting('MUS_Death_FadingFortune',5,[[0,[62,65,69],'pad',.12,2.5],[.6,[60,64,67],'bell',.10,2],[1.3,[58,62,65],'pad',.12,3],[2.4,[50,57,62],'bell',.12,2.5]]);
sting('MUS_Victory_LastToll',4.2,[[0,[62,65,69]],[.28,[65,69,74]],[.56,[69,74,77]],[.95,[62,69,74,77],'bell',.13,2.8]]);
sting('MUS_Hurt_Accent',.45,[[0,[62,63],'pluck',.17,.4]]);
const manifest={version:2,originalProceduralSynthesis:true,files:report};
fs.writeFileSync(path.join(root,'Design/Art/AUDIO_PACK_V02.json'),JSON.stringify(manifest,null,2));
fs.writeFileSync(path.join(out,'pack-ready.json'),JSON.stringify({version:2,files:report.length}));
console.log(JSON.stringify({files:report.length,music:report.filter(x=>x.music).length,sfx:report.filter(x=>!x.music).length,totalSeconds:report.reduce((s,x)=>s+x.seconds,0)}));
