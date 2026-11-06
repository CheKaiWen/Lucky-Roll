import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import {fileURLToPath} from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const out = path.join(root, 'Design/Collaboration/Runtime');
fs.mkdirSync(out, {recursive:true});
const latestPath = path.join(out, 'latest.json');
const heartbeatPath = path.join(out, 'heartbeat.json');
const stopPath = path.join(out, 'STOP');
const once = process.argv.includes('--once');
if (process.argv.includes('--stop')) {
  fs.writeFileSync(stopPath, 'Requested local file monitor shutdown\n');
  console.log('Stop requested. The monitor checks every 10 seconds.');
  process.exit(0);
}
let previous = {};
try { previous = JSON.parse(fs.readFileSync(latestPath, 'utf8')).files || {}; } catch {}
const started = new Date().toISOString();
function writeJson(name, value) {
  const temporary = name + '.tmp';
  fs.writeFileSync(temporary, JSON.stringify(value, null, 2));
  fs.renameSync(temporary, name);
}
function scan() {
  const files = {};
  const unreadable = [];
  function visit(absolute) {
    if (!fs.existsSync(absolute)) return;
    let stat;
    try { stat = fs.lstatSync(absolute); } catch { unreadable.push(path.relative(root, absolute)); return; }
    if (stat.isSymbolicLink()) return;
    if (stat.isDirectory()) {
      if (path.basename(absolute) === 'Review' && absolute.includes('CodexArt')) return;
      try { for (const entry of fs.readdirSync(absolute)) visit(path.join(absolute, entry)); }
      catch { unreadable.push(path.relative(root, absolute)); }
      return;
    }
    const relative = path.relative(root, absolute).replaceAll('\\', '/');
    if (relative.endsWith('.meta') || path.basename(absolute).startsWith('~$') || relative.endsWith('.tmp')) return;
    try {
      const old = previous[relative];
      const hash = old && old.size === stat.size && old.mtimeMs === stat.mtimeMs ? old.sha256 : crypto.createHash('sha256').update(fs.readFileSync(absolute)).digest('hex');
      files[relative] = {size:stat.size, mtimeMs:stat.mtimeMs, sha256:hash};
    } catch { unreadable.push(relative); }
  }
  for (const folder of ['Assets', 'Packages', 'ProjectSettings']) visit(path.join(root, folder));
  for (const name of ['CLAUDE_STATUS.md', 'REQUESTS_TO_CODEX.md']) visit(path.join(root, 'Design/Collaboration', name));
  const changes = [];
  for (const [name, value] of Object.entries(files)) {
    if (!previous[name]) changes.push({path:name, kind:'added'});
    else if (previous[name].sha256 !== value.sha256) changes.push({path:name, kind:'modified'});
  }
  for (const name of Object.keys(previous)) {
    if (!(name in files) && !unreadable.some(item => name.startsWith(item.replaceAll('\\','/')))) changes.push({path:name, kind:'removed'});
  }
  const observedAt = new Date().toISOString();
  if (changes.length || !fs.existsSync(latestPath)) {
    writeJson(latestPath, {root, observedAt, files, unreadable});
    fs.appendFileSync(path.join(out, 'changes.ndjson'), JSON.stringify({observedAt, changes, unreadable}) + '\n');
  }
  previous = files;
  writeJson(heartbeatPath, {pid:process.pid, root, startedAt:started, observedAt, state:once?'snapshot':'watching', intervalSeconds:10, fileCount:Object.keys(files).length, unreadable});
  return changes;
}
if (fs.existsSync(heartbeatPath)) {
  try {
    const previousMonitor = JSON.parse(fs.readFileSync(heartbeatPath,'utf8'));
    if (previousMonitor.state === 'watching' && previousMonitor.pid !== process.pid) {
      try { process.kill(previousMonitor.pid,0); console.log('A monitor is already running; read Runtime/latest.json.'); process.exit(once?0:2); } catch (e) { if(e.code !== 'ESRCH') throw e; }
    }
  } catch(e) { if(e.code === 'EPERM') throw e; }
}
console.log(JSON.stringify({root, changes:scan().length, once}));
if (!once) {
  const timer = setInterval(() => {
    if(fs.existsSync(stopPath)) {
      writeJson(heartbeatPath,{pid:process.pid,root,startedAt:started,observedAt:new Date().toISOString(),state:'stopped'});
      fs.unlinkSync(stopPath);
      clearInterval(timer);
      return;
    }
    try { scan(); } catch(error) { fs.appendFileSync(path.join(out,'watcher-error.log'),new Date().toISOString()+' '+String(error)+'\n'); }
  },10000);
}
