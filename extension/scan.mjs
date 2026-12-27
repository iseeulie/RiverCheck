// Only these constant labels can appear in a report. No page text is copied.
// Category, label, whitespace-separated hosts (optionally /path), exact title labels.
const services = [
  ["Close","GTO Wizard","gtowizard.com","gto wizard|gtowizard"],
  ["Close","GTOBase","gtobase.com","gto base|gtobase"],
  ["Close","DTO Poker","dto.poker","dto poker|dto trainer"],
  ["Close","PLO Mastermind","plomastermind.com","plo mastermind|plomastermind"],
  ["Close","ICMIZER","icmizer.com","icmizer|icmizer 3"],
  ["Close","PokerSnowie","pokersnowie.com","poker snowie|pokersnowie"],
  ["Close","HoldemResources","holdemresources.net","holdemresources|holdemresources calculator"],
  ["Close","Flopzilla","flopzilla.com","flopzilla|flopzilla pro"],
  ["Close","PioSOLVER","piosolver.com","piosolver"],
  ["Close","Equilab","","equilab"],
  ["Close","GTO+","gtoplus.com","gto+"],
  ["Close","Hand2Note","hand2note.com","hand2note"],
  ["Close","PokerTracker","pokertracker.com","pokertracker|pokertracker 4"],
  ["Close","SharkScope","sharkscope.com","sharkscope"],
  ["Close","PokerCoaching","pokercoaching.com","pokercoaching|pokercoaching.com"],
  ["Close","Upswing Poker","upswingpoker.com","upswing poker lab|upswing poker"],
  ["Close","BBZ Poker","bbzpoker.com","bbz poker|bbzpoker"],
  ["Close","Preflop Academy","preflopacademy.com","preflop academy"],
  ["Close","Poker Fighter","poker-fighter.com","poker fighter"],
  ["Review","ChatGPT","chatgpt.com chat.openai.com","chatgpt|chat gpt"],
  ["Review","OpenAI Playground","platform.openai.com","openai playground"],
  ["Review","Claude","claude.ai","claude|claude ai|claude code"],
  ["Review","Gemini","gemini.google.com","gemini|google gemini"],
  ["Review","Google AI Studio","aistudio.google.com","google ai studio"],
  ["Review","NotebookLM","notebooklm.google.com","notebooklm|google notebooklm"],
  ["Review","Copilot","copilot.microsoft.com","copilot|microsoft copilot|github copilot|microsoft 365 copilot"],
  ["Review","Perplexity","perplexity.ai","perplexity|perplexity ai"],
  ["Review","DeepSeek","chat.deepseek.com","deepseek|deepseek chat"],
  ["Review","Grok","grok.com","grok"],
  ["Review","Poe","poe.com","poe"],
  ["Review","Qwen","chat.qwen.ai qwen.ai","qwen|qwen chat"],
  ["Review","Mistral Le Chat","chat.mistral.ai","le chat|le chat mistral ai"],
  ["Review","Open WebUI","","open webui"],
  ["Review","HuggingChat","huggingface.co/chat","huggingchat"],
  ["Review","Z.ai","chat.z.ai","z.ai"],
  ["Review","GigaChat","giga.chat gigachat.devices.sberbank.ru","gigachat|гигачат"],
  ["Review","Alice AI","alice.yandex.ru alisa.yandex.ru","алиса ai|alice ai|яндекс gpt|yandexgpt|алиса аи"],
  ["Review","Kimi","kimi.com kimi.moonshot.cn","kimi chat|kimi ai"],
  ["Review","Chatbox","","chatbox ai"],
  ["Review","AnythingLLM","","anythingllm"],
  ["Review","OpenRouter","openrouter.ai/chat","openrouter chat"],
  ["Review","Character.AI","character.ai","character.ai"],
  ["Review","Genspark","genspark.ai","genspark"],
  ["Review","Phind","phind.com","phind"],
  ["Review","Ollama","ollama.com/chat","ollama chat"],
  ["Review","Google Meet","meet.google.com","google meet"],
  ["Review","Zoom","app.zoom.us","zoom meeting|zoom workplace"],
  ["Review","Discord","discord.com/channels","discord"],
  ["Review","Teams","teams.live.com teams.microsoft.com","microsoft teams"],
  ["Review","Chrome Remote Desktop","remotedesktop.google.com","chrome remote desktop"],
  ["Review","TeamViewer","web.teamviewer.com","teamviewer remote"],
  ["Review","AnyDesk","go.anydesk.com","anydesk remote"],
  ["Close","Zeno Solver","zenosolver.com","zeno solver|zenosolver"],
  ["Close","Apex Solver","","apex solver"]
];

const catalog = services.map(([category, service, hosts, titles]) => ({
  category, service,
  hosts: hosts.split(' ').filter(Boolean).map(h => h.split('/')),
  labels: titles.split('|')
}));
const reading = new RegExp(String.raw`(?:^|[^\p{L}])(?:` + [
  String.raw`news|guide|blog|reviews?|article|youtube|reddit|tutorial|forum|comparison|wiki\p{L}*|sponsored|ads?|pricing|docs|help|how to|search`,
  String.raw`новост\p{L}*|стать[яи]|обзор\p{L}*|реклам\p{L}*|поиск\p{L}*|нашлось|скачать|инструкци\p{L}*|руководств\p{L}*|форум|википеди\p{L}*`,
  'anleitung(?:en)?|ratgeber|handbuch|bewertung(?:en)?|vergleich|hilfe|suche|nachrichten|werbung|preise',
  'gu[ií]as?|reseñas?|opiniones|art[ií]culos?|artigos?|comparativa|comparação|not[ií]cias?|ayuda|ajuda|búsqueda|busca|precios|preços|foro|fórum'
].join('|') + String.raw`)(?=$|[^\p{L}])`, 'iu');
const referencePath = /^\/(?:[a-z]{2}\/)?(?:blog|docs|learn|news|help|article|articles|support|about|pricing|forum)(?:\/|$)/i;
const poker = /^(poker|preflop|postflop|holdem|gto|equity|icm|покер\p{L}*|префлоп\p{L}*|постфлоп\p{L}*|раздач\p{L}*|эквити|гто)$/u;
const advice = /^(solver|trainer|calculator|analysis|analyzer|assistant|coach|advice|ranges?|chart|tracker|hud|bot|солвер\p{L}*|анализ\p{L}*|калькулятор\p{L}*|тренаж[её]р\p{L}*|тренер|подсказк\p{L}*|диапазон\p{L}*)$/u;
const intelligence = /^(ai|llm|gpt|ии|нейросет\p{L}*)$/u;
const conversation = /^(chat|chatbot|assistant|bot|playground|agent|чат|помощник|ассистент|бот|диалог|агент)$/;
const communication = new Set(['Google Meet','Teams','Discord','Zoom','Chrome Remote Desktop','TeamViewer','AnyDesk']);
const uncertain = reason => ({category:'Unknown',service:'Unidentified',reason});

export function identify(tab) {
  const raw = typeof tab.title === 'string' ? tab.title.slice(0,512) : '';
  let url;
  if (tab.url) {
    try { url = new URL(tab.url); } catch { return uncertain('limited'); }
    if (!['https:','http:','file:'].includes(url.protocol)) return null;
  }
  // Neither a title nor a URL is accessible for some browser-managed tabs.
  if (!url && !raw.trim()) return uncertain('limited');
  const host = url?.hostname.toLowerCase().replace(/\.$/,'') || '';
  const path = url?.pathname || '';
  if (referencePath.test(path)) return null;
  if (/^(?:www\.)?(?:google\.[a-z.]+|bing\.com|yandex\.(?:ru|com)|duckduckgo\.com)$/.test(host) && /^\/search/.test(path)) return null;
  const byHost = catalog.find(s => s.hosts.some(([domain, section]) =>
    (host === domain || host.endsWith('.'+domain)) &&
    (!section || path === '/'+section || path.startsWith('/'+section+'/'))));
  const title = raw.trim().toLowerCase().replace(/^\(\d+\)\s*/,'');
  if (byHost) {
    // Study tools use "Hand Review" as a workspace title.
    if (byHost.category === 'Close' && reading.test(title) &&
        !/^\/(?:[a-z]{2}\/)?(?:study|solutions|strategy|practice|train|trainer|training|analyze)(?:\/|$)/i.test(path))
      return {category:'Review',service:byHost.service,reason:'domain'};
    return {category:byHost.category, service:byHost.service,
      reason:communication.has(byHost.service) ? 'sharing' : 'domain'};
  }
  if (reading.test(title)) return null;
  // Study pages have distinctive titles. "Zeno" or "Apex" alone are ambiguous.
  // An unrelated web origin weakens the match. No title-only hit permits a close action.
  const study = service => ({category:url && url.protocol!=='file:'?'Review':'Close',service,reason:'study'});
  if (/^zeno\s*[-‐‑‒–—―−]\s*study$/iu.test(title))
    return study('Zeno Solver');
  if (/^apex solver\s*[·|‐‑‒–—―−-]\s*tournament poker study$/iu.test(title))
    return study('Apex Solver');
  if (/^dashboard\s*[-‐‑‒–—―−]\s*gto wizard$/iu.test(title))
    return study('GTO Wizard');
  const pieces = title.split(/\s+[-–—:]\s+|[|·•»›]/u).map(s => s.trim());
  const byTitle = catalog.find(s => s.labels.some(label => pieces.includes(label)));
  // Generic names and imitated titles are not reliable evidence of an actual site.
  if (byTitle) return {category:'Review',service:byTitle.service,reason:'label'};
  // For unfamiliar tools, a topic and an action are both required. These
  // guesses remain unidentified and cannot enable the tab close button.
  const words = raw.replace(/(\p{Ll})(\p{Lu})/gu,'$1 $2').toLowerCase()
    .replace(/\bpoker(rechner|analyse|handanalyse|trainer|solver|assistent|statistik)\b/gu,'poker $1')
    .replace(/\b(?:intelig[eê]ncia artificial|künstliche[rn]? intelligenz)\b/gu,'ai')
    .match(/\p{L}+/gu)?.map(w=>synonyms.get(w) ?? w) || [];
  if (words.some(s => poker.test(s)) && words.some(s => advice.test(s))) return uncertain('poker');
  if (words.some(s => intelligence.test(s)) && words.some(s => conversation.test(s))) return uncertain('ai');
  return null;
}

const synonyms=new Map([
  ['poker','póker póquer pôquer poquer'], ['calculator','rechner calculadora'],
  ['analysis','analyse handanalyse análisis analisis análise analise statistik estadísticas estatísticas'],
  ['analyzer','analizador analisador'], ['trainer','entrenador treinador entrenamiento treinamento'],
  ['ai','ia ki'], ['assistant','assistent assistentin asistente assistente'], ['agent','agente']
].flatMap(([key,words])=>words.split(' ').map(word=>[word,key])));

// Capture the scan time once, rounded down to the UTC minute. Export can happen later.
// Only the popup uses ordinal positions for its temporary actions. Reports omit them.
export function scan(tabs, onPosition) {
  const scannedMinute = Math.floor(Date.now()/60000);
  const rows = new Map(), windows = new Map();
  let total = 0, neutral = 0;
  for (const tab of tabs) {
    if (tab.incognito) continue;
    total++;
    if (!windows.has(tab.windowId)) windows.set(tab.windowId, windows.size+1);
    const hit = identify(tab);
    if (!hit) { neutral++; continue; }
    const key = hit.category+'|'+hit.service+'|'+hit.reason;
    if (!rows.has(key)) rows.set(key, {...hit, positions:[]});
    const index = Number.isSafeInteger(tab.index) && tab.index >= 0 ? tab.index+1 : null;
    const position = [windows.get(tab.windowId),index];
    rows.get(key).positions.push(position);
    onPosition?.(position,tab,hit);
  }
  return {scannedMinute,total,neutral,rows:[...rows.values()]};
}

export function report(snapshot) {
  const counts = new Map();
  for (const row of snapshot.rows) {
    const match = catalog.find(s => s.service === row.service);
    const isUnknown = row.category === 'Unknown' && row.service === 'Unidentified';
    if (!isUnknown && (!match || (row.category !== 'Review' && row.category !== match.category)))
      throw Error('Invalid report category');
    const key = row.category+'|'+row.service;
    if (!counts.has(key)) counts.set(key, {category:row.category,service:row.service,count:0});
    counts.get(key).count += row.positions.length;
  }
  const items = [...counts.values()];
  if (![snapshot.total,snapshot.neutral].every(n => Number.isSafeInteger(n) && n>=0) ||
      items.some(i => !Number.isSafeInteger(i.count) || i.count<1) ||
      items.reduce((n,i) => n+i.count, snapshot.neutral) !== snapshot.total) throw Error('Invalid counts');
  const {scannedMinute,total,neutral} = snapshot;
  // The desktop reader supports Unix time through 9999-12-31 23:59 UTC.
  if (!Number.isSafeInteger(scannedMinute) || scannedMinute<0 || scannedMinute>4223371679)
    throw Error('Invalid scan time');
  return {format:'rivercheck-tabs-v2',scannedMinute,total,neutral,items};
}
