// Run with Node 18+. Synthetic inputs only. No browser or network access.
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {identify,scan,report} from './scan.mjs';
const read = path => readFileSync(new URL(path,import.meta.url),'utf8');
const manifest=JSON.parse(read('manifest.json'));
const names=JSON.parse(read('services.json'));
assert.equal(manifest.manifest_version,3);
assert.equal(manifest.version,'1.0.1');
assert.deepEqual(manifest.permissions,['tabs']);
for (const key of ['background','host_permissions','content_scripts','optional_permissions']) assert.ok(!(key in manifest));
assert.equal(manifest.incognito,'not_allowed');
assert.ok(manifest.content_security_policy.extension_pages.includes("connect-src 'none'"));
for(const icon of Object.values(manifest.icons)) assert.ok(read(icon).length>10);
for(const file of ['scan.mjs','popup.mjs','locales.mjs']) assert.doesNotMatch(read(file),/\b(fetch|XMLHttpRequest|WebSocket|localStorage|sessionStorage|indexedDB|innerHTML)\b|\.tabs\.(update|move|create)/);
const catalog = JSON.parse('['+read('scan.mjs').split('const services = [')[1].split('];')[0]+']');
assert.deepEqual(names,[...catalog.map(r=>r[1]),'Unidentified']);
assert.equal(names.length,new Set(names).size);
for(const [category,service,hosts,titles] of catalog) {
  for(const host of hosts.split(' ').filter(Boolean)) {
    const result=identify({url:'https://'+host+'/session?private=secret'});
    assert.equal(result?.service,service,host);
    assert.equal(result?.category,category);
  }
  for(const label of titles.split('|')) {
    const result=identify({title:'Test — '+label});
    assert.equal(result?.service,service,label);
    assert.equal(result?.category,'Review');
  }
}
for(const url of ['https://chatgpt.com.example.org/', 'https://chatgpt.com@other.test/', 'https://example.org/?x=claude.ai','https://notgtowizard.com','https://gtowizard.com/blog/123','https://huggingface.co/chatbot','about:blank','chrome://extensions/']) assert.equal(identify({url}),null,url);
for(const title of ['poker','AI','AI tools','News | ChatGPT','Обзор GTO Wizard','Google Search - poker solver','poker game','Калькулятор','ИИ новости']) assert.equal(identify({title}),null,title);
for(const title of ['Custom poker trainer','Novel AI chat','Новая нейросеть чат','Калькулятор эквити','Тренажёр префлопа']) assert.equal(identify({title}).category,'Unknown');
for(const title of ['Pokerrechner','Calculadora de póker','Análise de mãos de pôquer','Pokerassistent','Estatísticas de pôquer'])
  assert.equal(identify({title}).reason,'poker',title);
for(const title of ['KI-Assistent','Asistente de IA','Assistente de inteligência artificial','Chat mit künstlicher Intelligenz'])
  assert.equal(identify({title}).reason,'ai',title);
for(const title of ['Reglas de póker','Pokerturnier','Regras do pôquer','Guia de calculadora de pôquer','Anleitung Pokerrechner','Asistente de correo'])
  assert.equal(identify({title}),null,title);
assert.equal(identify({url:'https://app.gtowizard.com/solutions',title:'Hand Review - GTO Wizard'}).category,'Close');
assert.equal(identify({url:'https://zenosolver.com/study',title:'Hand review – Zeno'}).category,'Close');
assert.equal(identify({url:'https://zenosolver.com/',title:'Zeno Solver Review'}).category,'Review');
for(const cue of ['Anleitung','Bewertungen','Ratgeber','Guía','Reseña','Artículo','Guia','Comparação','Notícias','Ajuda']){
  const title=cue+' | GTO Wizard';
  assert.equal(identify({title}),null,cue);
  assert.equal(identify({title,url:'https://gtowizard.com/'}).category,'Review',cue);
  assert.equal(identify({title,url:'https://app.gtowizard.com/solutions'}).category,'Close',cue);
}
for(const title of ['Zeno – study','Dashboard - GTO Wizard','Apex Solver · Tournament poker study']){
  assert.equal(identify({url:'https://www.google.com/search?q=tool',title}),null);
  assert.equal(identify({url:'file:///local-demo.html',title}).category,'Close');
  for(const url of ['https://example.org/', 'http://app.gtowizard.com.example.org/', 'https://zenosolver.com@other.test/']){
    const hit=identify({url,title});
    assert.equal(hit.category,'Review');
    assert.equal(hit.service,identify({title}).service);
    assert.equal(hit.reason,'study');
  }
}
assert.equal(identify({url:'https://claude.ai/',title:'Zeno – study'}).service,'Claude');
const tabs = ['app.gtowizard.com','chatgpt.com','chatgpt.com','example.org','other.test'].map((host,index)=>({
  index,windowId:41623,id:14256+index,url:'https://'+host+'/secret?private=abc',title:index===4?'Secret AI chat':'private name'}));
tabs.push({incognito:true,title:'Claude',url:'https://claude.ai'});
// A later export retains the original scan minute, rounded down.
const now=Date.now;
let snapshot;
try {
  Date.now=()=>30000000*60000+59999;
  snapshot=scan(tabs);
  Date.now=()=>30000011*60000;
  assert.equal(report(snapshot).scannedMinute,30000000);
} finally {Date.now=now;}
for (const [title, service] of [['Apex Solver · Tournament poker study','Apex Solver'],['Dashboard - GTO Wizard','GTO Wizard']]) {
  const hit = identify({title});
  assert.equal(hit.service,service);
  assert.equal(hit.category,'Close');
}
for (const title of ['Apex','Apex Legends','Apex Solver · Tournament poker study - review','Dashboard']) assert.equal(identify({title}),null);
for(const dash of ['-','‐','‑','‒','–','—','―','−']) {
  const hit = identify({title:'Zeno '+dash+' study'});
  assert.equal(hit.service,'Zeno Solver');
  assert.equal(hit.category,'Close');
}
for(const title of ['Zeno','Zeno – lectures','Ancient Zeno – study','Zeno – study news'])
  assert.equal(identify({title}),null);
for(const host of ['zenosolver.com','app.zenosolver.com','eu.study.zenosolver.com']) {
  const hit = identify({url:'https://'+host+'/training'});
  assert.equal(hit.category,'Close');
  assert.equal(hit.service,'Zeno Solver');
}
assert.equal(identify({url:'https://notzenosolver.com/'}),null);
assert.doesNotMatch(JSON.stringify(snapshot),/http|secret|private|41623|14256|\.com/i);
const output=report(snapshot);
assert.deepEqual(output,{format:'rivercheck-tabs-v2',scannedMinute:30000000,total:5,neutral:1,items:[
  {category:'Close',service:'GTO Wizard',count:1},
  {category:'Review',service:'ChatGPT',count:2},
  {category:'Unknown',service:'Unidentified',count:1}
]});
for(const scannedMinute of [undefined,NaN,-1,0.5,'1',4223371680]) assert.throws(()=>report({...snapshot,scannedMinute}));
for(const scannedMinute of [0,4223371679]) assert.equal(report({...snapshot,scannedMinute}).scannedMinute,scannedMinute);
assert.throws(()=>report({...snapshot,total:'private'}));
assert.throws(()=>report({...snapshot,rows:[{category:'Review',service:'private',positions:[1]}]}));
assert.deepEqual(report(scan([])).items,[]);
assert.equal(report(scan([{title:'Claude'},{url:'https://claude.ai'}])).items[0].count,2);

assert.doesNotMatch(read('scan.mjs'),/\.tabs\.remove/);
assert.deepEqual(read('popup.mjs').match(/\.tabs\.remove\([^\n;]+/g),['.tabs.remove(expected.id)']);

// Exercise actual popup handlers using an isolated browser stub. All tab
// objects are synthetic. No test can connect to a browser.
import {locales} from './locales.mjs';
assert.deepEqual(Object.keys(locales),['en','de','es','pt-BR','ru']);
for (const strings of Object.values(locales)){
  assert.deepEqual(Object.keys(strings).sort(),Object.keys(locales.en).sort());
  assert.ok(Object.values(strings).every(s=>typeof s==='string' && s.trim().length));
}
let queries=0,downloads=0,bad=false,removed=[],gets=[],focus=null,pagehide;
const mock = tag=>({tag,dataset:{},events:{},attributes:{},children:[],append(...items){this.children.push(...items);},
  remove(){},replaceChildren(){this.children=[];},focus(){focus=this;},
  click(){downloads++;},addEventListener(type,f){this.events[type]=f;},setAttribute(k,v){this.attributes[k]=v;}});
const nodes = new Map();
globalThis.document={documentElement:mock('html'),body:mock('body'),createElement:mock,getElementById(id){
  if(!nodes.has(id)) nodes.set(id,mock(id));
  return nodes.get(id);
}};
globalThis.addEventListener=(type,fn)=>{if(type==='pagehide')pagehide=fn;};
const sample={id:55539,windowId:88415,index:3,title:'Private message',url:'https://zenosolver.com/study?tree=SECRET',
  status:'complete',incognito:false,pinned:false,audible:false,active:false};
let list=[],beforeGet=()=>{},beforeRemove=()=>{};
globalThis.browser={tabs:{
  query:async()=>{queries++; if(bad)throw Error('secret');return list.map(t=>({...t}));},
  get:async id=>{
    gets.push(id);await beforeGet();
    const tab=list.find(t=>t.id===id);if(!tab)throw Error('Secret title');return {...tab};
  },
  remove:async id=>{
    assert.equal(typeof id,'number');
    removed.push(id);
    if(beforeRemove()===false)return;
    list=list.filter(t=>t.id!==id);
  }
}};
globalThis.matchMedia=()=>({matches:false});
await import('./popup.mjs');
const node=key=>nodes.get(key);
const click=(key,e={isTrusted:true,detail:1})=>(typeof key==='string'?node(key):key).events.click(e);
const flatten=element=>[element,...element.children.flatMap(flatten)];
const buttons=()=>flatten(node('results')).filter(el=>el.tag==='button');
const status=()=>node('status').textContent;
const checkPrivacy=()=>assert.doesNotMatch(JSON.stringify([...nodes.values()]),/private message|secret|55539|88415|zenosolver\.com|https:/i);
const rescan=async (...items)=>{list=items;await click('scan');};
assert.equal(queries,0);
assert.equal(document.documentElement.lang,'en');
click('theme');
assert.equal(document.documentElement.dataset.theme,'dark');
for (const choice of ['de','es','pt-BR','ru','en']){
  node('language').value=choice;node('language').events.change();
  assert.equal(document.documentElement.lang,choice);
  assert.equal(node('title').textContent,locales[choice].title);
}
assert.equal(queries,0);
await rescan(...tabs);
assert.equal(queries,1);
assert.equal(downloads,0);
assert.equal(node('export').hidden,false);
click('export');
assert.equal(downloads,1);
assert.equal(queries,1);
bad=true;await click('scan');
assert.equal(node('export').hidden,true);
assert.doesNotMatch(status(),/secret/i);
bad=false;
const protections=[{active:true},{pinned:true},{incognito:true},{audible:true},{highlighted:true},
  {hidden:true},{mutedInfo:{muted:true}},{pendingUrl:'https://example.org'},{discarded:true},
  {status:'loading'},{id:undefined},{index:-1},{windowId:-1},{audible:undefined},{title:undefined}];
for(const change of protections){
  await rescan({...sample,...change});
  assert.equal(buttons().length,0,JSON.stringify(change));
}
for(const title of ['Zeno – study','Claude','Custom AI assistant','Dashboard - GTO Wizard']){
  await rescan({...sample,title,url:'https://example.org'});
  assert.equal(buttons().length,0,title);
}
await rescan(sample);
checkPrivacy();
const stale=buttons()[0];
click(stale,{isTrusted:false});
assert.equal(node('confirm').hidden,true);
await rescan(sample);click(stale);
assert.equal(node('confirm').hidden,true);
click(buttons()[0]);
assert.equal(focus,node('cancel'));
assert.equal(node('confirm').hidden,false);
assert.equal(node('target').textContent,'Zeno Solver · Window 1 · Tab 4');
checkPrivacy();
await click('accept',{isTrusted:false});
await click('accept',{isTrusted:true,detail:2});
assert.deepEqual(gets,[]);
click('cancel');
await click('accept');
assert.deepEqual(removed,[]);
for(const change of [...protections,{id:12},{windowId:27},{index:17},{title:'different'},
  {url:sample.url+'-different'}]){
  await rescan(sample);click(buttons()[0]);
  list=[{...sample,...change}];
  const count=queries;
  await click('accept');
  assert.equal(queries,count+1);
  assert.match(status(),/No action/);
  assert.deepEqual(removed,[]);
}
await rescan(sample);click(buttons()[0]);
beforeGet=()=>{throw Error('Secret');};
await click('accept');
assert.deepEqual(removed,[]);
checkPrivacy();
beforeGet=()=>{};
const other={...sample,id:21,index:2};
await rescan(other,sample);
click(buttons()[1]);
const count=queries;
const pending=click('accept');
await click('accept');
await pending;
assert.equal(queries,count+1);
assert.deepEqual(removed,[sample.id]);
assert.deepEqual(list,[other]);
assert.equal(buttons().length,1);
assert.match(status(),/Tab closed/);
checkPrivacy();
for(const op of [()=>false,()=>{throw Error('Secret');}]){
  beforeRemove=op;
  await rescan(sample);click(buttons()[0]);await click('accept');
  assert.match(status(),/Could not confirm/);
  checkPrivacy();
}
beforeRemove=()=>{bad=true;};
await rescan(sample);click(buttons()[0]);await click('accept');
assert.match(status(),/Could not update/);
assert.equal(node('export').hidden,true);
assert.equal(buttons().length,0);
bad=false;removed=[];beforeRemove=()=>{};
await rescan(sample);click(buttons()[0]);beforeGet=()=>pagehide();
await click('accept');assert.deepEqual(removed,[]);
console.log('Passed: '+names.length+' fixed labels, five languages, private export, per-tab consent, protection and stale-tab checks.');
