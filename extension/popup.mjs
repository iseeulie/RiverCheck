import {scan, report} from './scan.mjs';
import {locales} from './locales.mjs';

const byId = id => document.getElementById(id);
const api = globalThis.browser || globalThis.chrome;
let language = 'en', dark = matchMedia('(prefers-color-scheme: dark)').matches;
let snapshot = null, busy = false, state = '', notice = '', selected = null, disposed = false;
// Only the popup retains action targets. Keys are the exact position pairs
// from this scan. DOM handlers capture ordinal positions, never browser data.
let targets = new WeakMap();
const located = (s,[w,t]) => s.window+' '+w+' · '+s.tab+' '+(t ?? '?');
const domainMatch = row => row.reason === 'domain' || row.reason === 'sharing';
function eligible(tab) {
  return tab && [tab.id,tab.windowId,tab.index].every(n => Number.isSafeInteger(n) && n>=0)
    && tab.incognito===false && tab.active===false && tab.pinned===false && tab.audible===false
    && !tab.highlighted && !tab.mutedInfo?.muted && !tab.discarded && !tab.hidden
    && !tab.pendingUrl && tab.status==='complete' && typeof tab.title==='string'
    && typeof tab.url==='string' && /^https?:\/\//i.test(tab.url);
}
function remember(position,tab,hit) {
  if (!domainMatch(hit) || !eligible(tab)) return;
  const {id,windowId,index,url,title} = tab;
  targets.set(position,{id,windowId,index,url,title,service:hit.service});
}
function current(tab,expected) {
  return eligible(tab) && tab.id===expected.id && tab.windowId===expected.windowId
    && tab.index===expected.index && tab.title===expected.title && tab.url===expected.url;
}
function clear() {
  targets=new WeakMap();
  selected=null;
  snapshot=null;
}
globalThis.addEventListener('pagehide',()=>{ disposed=true; clear(); },{once:true});

function element(tag, text) {
  const el = document.createElement(tag);
  if (text !== undefined) el.textContent = text;
  return el;
}
for (const [code,s] of Object.entries(locales)) {
  const option=element('option',s.name);
  option.value=code;
  byId('language').append(option);
}
function requestClose(event,position) {
  if (!event.isTrusted || busy || selected || disposed || !targets.has(position)) return;
  selected=position;
  draw();
  byId('cancel').focus();
}
function draw() {
  const s = locales[language];
  document.documentElement.lang=language;
  document.documentElement.dataset.theme=dark?'dark':'light';
  byId('title').textContent=s.title;
  byId('intro').textContent=snapshot?s.results:s.intro;
  byId('privacy').textContent=s.privacy;
  byId('language').value=language;
  byId('language').setAttribute('aria-label',s.language);
  byId('theme').textContent=dark?s.light:s.dark;
  byId('scan').textContent=busy?s.checking:snapshot?s.again:s.scan;
  byId('export').textContent=s.save;
  byId('export').hidden=!snapshot;
  for(const id of ['scan','theme','language','export']) byId(id).disabled=busy || !!selected;
  byId('confirm').hidden=!selected;
  byId('cancel').textContent=s.cancel;
  byId('accept').textContent=s.accept;
  byId('accept').disabled=!selected || busy;
  byId('question').textContent=s.question;
  byId('target').textContent=selected?targets.get(selected).service+' · '+located(s,selected):'';
  byId('warning').textContent=s.warning;
  const results=byId('results');
  results.replaceChildren();
  results.hidden=!snapshot?.rows.length || !!selected;
  const messages=[state,notice].filter(Boolean).map(k=>s[k]);
  if(snapshot) messages.unshift(s.total+' '+snapshot.total,s.neutral+' '+snapshot.neutral);
  byId('status').textContent=messages.join(' · ');
  if (!snapshot || selected) return;
  for(const category of ['Close','Review','Unknown']) {
    const group=snapshot.rows.filter(r => r.category===category);
    if(!group.length) continue;
    const count=group.reduce((n,r)=>n+r.positions.length,0);
    const heading=element('h2',s[category]+' · '+count);
    heading.className=category;
    results.append(heading);
    for(const row of group) {
      const section=element('details');
      const name=row.service==='Unidentified'?s[row.reason+'Label']:row.service;
      const label=element('summary',name);
      label.append(element('span','× '+row.positions.length));
      section.append(label,element('p',s[row.reason]));
      for(const position of row.positions) {
        const line=element('div');
        line.className='position';
        line.append(element('span',located(s,position)));
        if (targets.has(position)) {
          const button=element('button',s.close);
          button.setAttribute('aria-label',s.close+' '+name+' · '+located(s,position));
          button.addEventListener('click',e=>requestClose(e,position));
          line.append(button);
        } else line.append(element('small',domainMatch(row)?s.protected:s.manual));
        section.append(line);
      }
      results.append(section);
    }
  }
}
async function refresh(result='',removedId=null) {
  clear();
  busy=true;
  state=notice='';
  draw();
  try {
    const tabs=await api.tabs.query({});
    if(disposed) return;
    snapshot=scan(tabs,remember);
    state=removedId!==null && tabs.some(t=>t.id===removedId)?'notClosed':result;
  } catch {
    clear();
    state=result==='closed'?'notClosed':result;
    notice=result?'stale':'failed';
  } finally {
    busy=false;
    if(!disposed) draw();
  }
}
byId('language').addEventListener('change',()=>{
  if(!busy && !selected && Object.hasOwn(locales,byId('language').value)){
    language=byId('language').value; draw();
  }
});
byId('theme').addEventListener('click',()=>{ if(!busy && !selected){ dark=!dark; draw(); } });
byId('scan').addEventListener('click',()=>{ if(!busy && !selected && !disposed) return refresh(); });
byId('cancel').addEventListener('click',()=>{ if(!busy){ selected=null; draw(); } });
byId('accept').addEventListener('click',async event=>{
  if(!event.isTrusted || event.detail>1 || !selected || busy || disposed) return;
  const expected=targets.get(selected);
  if(!expected) return;
  clear();
  busy=true;
  state=notice='';
  draw();
  let result='changed';
  try {
    const tab=await api.tabs.get(expected.id);
    if(disposed || document.hidden) return;
    // Check immediately before the single removal. Browser APIs do not offer
    // an atomic compare-and-close. Never retry or switch to another ID.
    if(current(tab,expected)) {
      result='notClosed';
      await api.tabs.remove(expected.id);
      result='closed';
    }
  } catch { /* Never display browser errors containing private data. */ }
  finally { if(!disposed) await refresh(result,result==='closed'?expected.id:null); }
});
byId('export').addEventListener('click',()=>{
  if(!snapshot || busy || selected || disposed) return;
  try {
    const json=JSON.stringify(report(snapshot),null,2);
    const link=element('a');
    link.href=URL.createObjectURL(new Blob([json],{type:'application/json'}));
    link.download='RiverCheck-tabs.json';
    document.body.append(link);
    try { link.click(); state='saved'; }
    finally { link.remove(); setTimeout(()=>URL.revokeObjectURL(link.href),3000); }
  } catch { state='exportError'; }
  draw();
});
draw();
