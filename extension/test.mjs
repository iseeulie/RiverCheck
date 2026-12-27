// Run with Node 18+. Synthetic inputs only. No browser or network access.
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {identify,scan,report} from './scan.mjs';
const read = path => readFileSync(new URL(path,import.meta.url),'utf8');
const manifest=JSON.parse(read('manifest.json'));
const names=JSON.parse(read('services.json'));
assert.equal(manifest.manifest_version,3);
assert.deepEqual(manifest.permissions,['tabs']);
for (const key of ['background','host_permissions','content_scripts','optional_permissions']) assert.ok(!(key in manifest));
assert.equal(manifest.incognito,'not_allowed');
assert.ok(manifest.content_security_policy.extension_pages.includes("connect-src 'none'"));
for(const icon of Object.values(manifest.icons)) assert.ok(read(icon).length>10);
for(const file of ['scan.mjs','popup.mjs']) assert.doesNotMatch(read(file),/\b(fetch|XMLHttpRequest|WebSocket|localStorage|sessionStorage|indexedDB|innerHTML)\b|\.tabs\.(remove|update|move|create)/);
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
assert.equal(identify({url:'https://app.gtowizard.com/solutions',title:'Hand Review - GTO Wizard'}).category,'Close');
assert.equal(identify({url:'https://zenosolver.com/study',title:'Hand review – Zeno'}).category,'Close');
assert.equal(identify({url:'https://zenosolver.com/',title:'Zeno Solver Review'}).category,'Review');
for(const title of ['Zeno – study','Dashboard - GTO Wizard','Apex Solver · Tournament poker study'])
  assert.equal(identify({url:'https://www.google.com/search?q=tool',title}),null);
const tabs = ['app.gtowizard.com','chatgpt.com','chatgpt.com','example.org','other.test'].map((host,index)=>({
  index,windowId:41623,id:14256+index,url:'https://'+host+'/secret?private=abc',title:index===4?'Secret AI chat':'private name'}));
tabs.push({incognito:true,title:'Claude',url:'https://claude.ai'});
const snapshot=scan(tabs);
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
assert.deepEqual(output,{format:'rivercheck-tabs-v1',total:5,neutral:1,items:[
  {category:'Close',service:'GTO Wizard',count:1},
  {category:'Review',service:'ChatGPT',count:2},
  {category:'Unknown',service:'Unidentified',count:1}
]});
assert.throws(()=>report({...snapshot,total:'private'}));
assert.throws(()=>report({...snapshot,rows:[{category:'Review',service:'private',positions:[1]}]}));
assert.deepEqual(report(scan([])).items,[]);
assert.equal(report(scan([{title:'Claude'},{url:'https://claude.ai'}])).items[0].count,2);

// Exercise the actual popup click handlers against in-memory stand-ins.
let queries=0,downloads=0,bad=false;
const mock = () => ({dataset:{},events:{},append(){},remove(){},replaceChildren(){},
  click(){downloads++},addEventListener(type,f){this.events[type]=f}});
const nodes = new Map();
globalThis.document={documentElement:mock(),body:mock(),createElement:mock,getElementById(id){
  if(!nodes.has(id)) nodes.set(id,mock());
  return nodes.get(id);
}};
globalThis.browser={i18n:{getUILanguage:()=> 'ru'},tabs:{query:async()=>{queries++;if(bad)throw Error('secret');return tabs}}};
globalThis.matchMedia=()=>({matches:false});
await import('./popup.mjs');
const click = key=>nodes.get(key).events.click();
assert.equal(queries,0);
assert.equal(document.documentElement.lang,'ru');
click('theme'); click('language');
assert.equal(document.documentElement.dataset.theme,'dark');
assert.equal(document.documentElement.lang,'en');
assert.equal(queries,0);
await click('scan');
assert.equal(queries,1);
assert.equal(downloads,0);
assert.equal(nodes.get('export').hidden,false);
click('export');
assert.equal(downloads,1);
assert.equal(queries,1);
bad=true;await click('scan');
assert.equal(nodes.get('export').hidden,true);
assert.doesNotMatch(nodes.get('status').textContent,/secret/);
console.log('Passed: '+names.length+' fixed labels, domain boundaries, private data, schema and popup events.');
