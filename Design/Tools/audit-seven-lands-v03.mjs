import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
const root=path.resolve(import.meta.dirname,'../..'),folder=path.join(root,'Assets/CodexArt/Audio/SevenLands_v03'),manifest=JSON.parse(fs.readFileSync(path.join(folder,'music-manifest.json'),'utf8'));
const problems=[],clips=[],hashes=new Set(),notes=new Set();
function vlq(b,state){let n=0,c;do{if(state.p>=b.length)throw Error('Truncated VLQ');c=b[state.p++];n=(n<<7)|(c&127);}while(c&128);return n;}
function verifyMidi(b){
 if(b.toString('ascii',0,4)!=='MThd'||b.readUInt32BE(4)!==6)throw Error('Bad MIDI header');
 const count=b.readUInt16BE(10),ppq=b.readUInt16BE(12);let p=14,noteOns=0,tracks=0,lastTick=0;
 while(p<b.length){if(b.toString('ascii',p,p+4)!=='MTrk')throw Error('Missing track');const len=b.readUInt32BE(p+4),end=p+8+len,state={p:p+8};let tick=0,ended=false;
 while(state.p<end){tick+=vlq(b,state);const status=b[state.p++];if(status===255){const tag=b[state.p++],n=vlq(b,state);if(tag===47)ended=true;state.p+=n;}else if((status&240)===192){state.p++;}else if((status&240)===144||(status&240)===128){const pitch=b[state.p++],velocity=b[state.p++];if(pitch>127||velocity>127)throw Error('Invalid MIDI note');if((status&240)===144&&velocity)noteOns++;}else throw Error('Unexpected MIDI event '+status);if(state.p>end)throw Error('MIDI overrun');}
 if(!ended)throw Error('No end-of-track');lastTick=Math.max(lastTick,tick);tracks++;p=end;
 }if(tracks!==count||count!==6||ppq!==480||noteOns<100)throw Error('MIDI structure failure');
 return {tracks,ppq,noteOns,beats:lastTick/ppq};
}
for(const track of manifest.files){
 const wav=fs.readFileSync(path.join(root,track.file)),issues=[];
 if(wav.toString('ascii',0,4)!=='RIFF'||wav.toString('ascii',8,16)!=='WAVEfmt '||wav.readUInt32LE(4)!==wav.length-8||wav.readUInt16LE(20)!==1||wav.readUInt16LE(22)!==2||wav.readUInt32LE(24)!==44100||wav.readUInt16LE(34)!==16||wav.readUInt32LE(40)!==wav.length-44)issues.push('WAV format/size');
 const n=(wav.length-44)/4;let peak=0,sum=0,dcL=0,dcR=0,clipped=0,different=0,silenceRun=0,maxSilence=0;
 for(let i=0;i<n;i++){const l=wav.readInt16LE(44+i*4),r=wav.readInt16LE(46+i*4);peak=Math.max(peak,Math.abs(l),Math.abs(r));sum+=l*l+r*r;dcL+=l;dcR+=r;if(Math.abs(l)>=32767||Math.abs(r)>=32767)clipped++;if(l!==r)different++;if(l===0&&r===0){silenceRun++;maxSilence=Math.max(maxSilence,silenceRun);}else silenceRun=0;}
 const hash=crypto.createHash('sha256').update(wav).digest('hex');
 if(hash!==track.sha256||hashes.has(hash))issues.push('Hash mismatch or duplicate');
 hashes.add(hash);if(notes.has(track.noteFingerprint))issues.push('Duplicate melody sequence');notes.add(track.noteFingerprint);
 const rms=Math.sqrt(sum/(n*2))/32768,seam=Math.max(Math.abs(wav.readInt16LE(44)-wav.readInt16LE(wav.length-4)),Math.abs(wav.readInt16LE(46)-wav.readInt16LE(wav.length-2)))/32768;
 if(clipped||peak/32768>.89||rms<.02||!different||seam>.025||maxSilence>4410)issues.push('Audio quality bound');
 let midi;try{midi=verifyMidi(fs.readFileSync(path.join(root,track.midi)));if(Math.abs(midi.beats*60/track.bpm-n/44100)>.002)issues.push('MIDI/WAV timing');}catch(e){issues.push(e.message);}
 const metaPath=path.join(root,track.file+'.meta'),meta=fs.existsSync(metaPath)?fs.readFileSync(metaPath,'utf8'):'';
 clips.push({cue:track.cue,file:track.file,seconds:n/44100,channels:2,sampleRate:44100,pcmBits:16,peakDbfs:20*Math.log10(peak/32768),rmsDbfs:20*Math.log10(rms),dc:[dcL/n/32768,dcR/n/32768],clippedSamples:clipped,stereoDifferentSamples:different,seamDelta:seam,maxExactSilenceMs:maxSilence/44.1,sha256:hash,metaExists:!!meta,midi,issues});
 if(issues.length)problems.push({cue:track.cue,issues});
}
if(clips.length!==14||hashes.size!==14||notes.size!==14)problems.push({reason:'Expected fourteen distinct tracks and note sequences'});
const out={checkedAt:new Date().toISOString(),trackCount:clips.length,uniqueAudio:hashes.size,uniqueLeadSequences:notes.size,totalSeconds:clips.reduce((a,c)=>a+c.seconds,0),allTechnicalChecksPass:problems.length===0,problems,humanAuditionComplete:false,codecLoopAuditionPending:true,webglBuildTested:false,clips};
fs.writeFileSync(path.join(root,'Design/Art/Review/Music_v03/validation.json'),JSON.stringify(out,null,2)+'\n');
console.log(JSON.stringify({tracks:clips.length,pass:out.allTechnicalChecksPass,totalSeconds:out.totalSeconds,problems},null,2));
if(problems.length)process.exitCode=1;

