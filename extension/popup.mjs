import {scan, report} from './scan.mjs';

const byId = id => document.getElementById(id);
const api = globalThis.browser || globalThis.chrome;
let ru = (api.i18n.getUILanguage() || '').toLowerCase().startsWith('ru');
let dark = matchMedia('(prefers-color-scheme: dark)').matches;
let snapshot = null, busy = false, state = '';
const t = (a,b) => ru ? a : b;
function texts() {
  return {
    title:t('Проверка вкладок','Check open tabs'),
    intro:snapshot ? t('Разверните строку, чтобы найти вкладки. Закройте ненужные вручную.','Expand a row to locate tabs. Close any you do not need yourself.')
      : t('Разовая проверка названий и адресов вкладок во всех обычных окнах этого профиля. Вкладки останутся открыты.','Check tab titles and addresses once across regular windows in this profile. Tabs stay open.'),
    privacy:t('Всё на устройстве. В JSON только названия сервисов из справочника, категории и числа. Проверка может пропустить подсказки.','On this device only. JSON contains fixed service names, categories and counts. Some tools may go undetected.'),
    Close:t('Лучше закрыть','Consider closing'),Review:t('Проверить','Review'),Unknown:t('Неясно','Uncertain'),
    domain:t('Совпал домен сервиса. Проверьте, открыт ли помощник или анализ раздач.','Service domain matched. Check for assistance or hand analysis.'),
    label:t('Совпало только название. Проверьте страницу вручную.','Title match only. Check the page manually.'),
    study:t('Заголовок похож на страницу покерного тренажёра. Если это она, закройте её перед игрой.','The title matches a poker study page. If confirmed, close it before play.'),
    sharing:t('Проверьте удалённый доступ и показ экрана.','Check remote access and screen sharing.'),
    limited:t('Недостаточно данных для проверки.','Not enough information to classify.'),
    poker:t('В названии есть признаки покерной аналитики.','The title suggests a poker analysis tool.'),
    ai:t('Название похоже на чат с ИИ.','The title suggests an AI chat.'),
    failed:t('Проверка недоступна. Проверьте разрешение на доступ к вкладкам.','Scan failed. Check the tabs permission.'),
    exportError:t('Не удалось создать отчёт.','Could not create the report.'),
    saved:t('Запрошено сохранение JSON.','JSON download requested.')
  };
}
function element(tag, text) {
  const el = document.createElement(tag);
  if (text !== undefined) el.textContent = text;
  return el;
}
function draw() {
  const strings = texts();
  document.documentElement.lang = ru ? 'ru' : 'en';
  document.documentElement.dataset.theme = dark ? 'dark' : 'light';
  for (const id of ['title','intro','privacy']) byId(id).textContent = strings[id];
  byId('language').textContent = t('EN','RU');
  byId('theme').textContent = dark ? t('День','Light') : t('Ночь','Dark');
  byId('scan').disabled = busy;
  byId('scan').textContent = busy ? t('Проверяем…','Checking…') :
    snapshot ? t('Ещё раз','Scan again') : t('Проверить вкладки','Scan tabs');
  byId('export').textContent = t('Сохранить JSON','Save JSON');
  byId('export').hidden = !snapshot;
  const results = byId('results');
  results.replaceChildren();
  results.hidden = !snapshot?.rows.length;
  byId('status').textContent = strings[state] || '';
  if (!snapshot) return;
  const {total,neutral,rows} = snapshot;
  const summary = t('Всего ','Total ') + total + t('  ·  Без отметки ','  ·  Unmarked ') + neutral;
  byId('status').textContent = summary + (state ? ' · '+strings[state] : '');
  for (const category of ['Close','Review','Unknown']) {
    const group = rows.filter(r => r.category === category);
    if (!group.length) continue;
    const count = group.reduce((n,r) => n + r.positions.length,0);
    const heading = element('h2', strings[category] + ' · ' + count);
    heading.className = category;
    results.append(heading);
    for (const row of group) {
      const section = element('details');
      const name = row.service === 'Unidentified' ? ({poker:t('Покерный инструмент','Poker tool'),ai:t('ИИ-помощник','AI assistant'),limited:t('Мало данных','Limited details')})[row.reason] : row.service;
      const label = element('summary', name);
      label.append(element('span','× '+row.positions.length));
      const where = row.positions.map(([window, tab]) =>
        t('Окно ','Window ') + window + t(' / вкладка ',' / tab ') + (tab ?? '?')).join(' · ');
      section.append(label, element('p',strings[row.reason]), element('p',where));
      results.append(section);
    }
  }
}
byId('language').addEventListener('click', () => { ru = !ru; draw(); });
byId('theme').addEventListener('click', () => { dark = !dark; draw(); });
byId('scan').addEventListener('click', async () => {
  if (busy) return;
  snapshot = null;
  state = '';
  busy = true;
  draw();
  try { snapshot = scan(await api.tabs.query({})); }
  catch { state = 'failed'; }
  finally { busy = false; draw(); }
});
byId('export').addEventListener('click', () => {
  if (!snapshot || busy) return;
  try {
    const json = JSON.stringify(report(snapshot),null,2);
    const link = element('a');
    link.href = URL.createObjectURL(new Blob([json],{type:'application/json'}));
    link.download = 'RiverCheck-tabs.json';
    document.body.append(link);
    try { link.click(); state = 'saved'; }
    finally { link.remove(); setTimeout(() => URL.revokeObjectURL(link.href),3000); }
  } catch { state = 'exportError'; }
  draw();
});
draw();
