'use strict';
const $=id=>document.getElementById(id);
const all=s=>[...document.querySelectorAll(s)];
const send=(type,extra={})=>chrome.webview.postMessage({type,...extra});
const rows=[
 ['line2','IV Line 2.0','zap','Бессмертие, спавн машин, арсенал, репутация и редактор миссий NeoTeam. На базе Kerosene.','N · U','tools'],
 ['ivline','IV Line Classic','camera','Версия Luau на VISE. Съёмка, подборка анимаций, погода и заезды.','N · U','tools'],
 ['kerosene','Kerosene','layers','Криминальный профиль, отношения, смена модели и альтернативная камера.','N','tools'],
 ['stance','Лечь · эксперимент','user-round','Project IV Runtime. Коротко — присесть, удерживай 0,5 с — лечь. Нажми снова, чтобы встать. Можно вместе с Jack Trainer.','Ctrl','tools'],
 ['jack','Jack Trainer','list','Тренер 0.4.0 на ModSDK. Меню персонажа, машин, мира и перемещений. Клавиша меняется в Mods → Quick menu.','LB + RB / F5','tools'],
 ['vice','ViceMenu','gamepad-2','Классическое меню из комплекта ViceHook 0.3.2 для одиночной игры.','F4','tools'],
 ['protagonist_switcher','Смена героя','users','Перейти от Джейсона к Люсии и обратно, когда доступна смена персонажей.','P','scripts'],
 ['auto_pitstop_hud','Приборная панель','gauge','Показывает скорость и состояние машины. Ctrl + K меняет единицы.','Alt + K','scripts'],
 ['photo_mode_director','Фотостудия','camera','Свет, замедление и скрытие HUD. Alt + R сбрасывает сцену.','Alt + G','scripts'],
 ['quick_bookmarks','Любимые места','map-pin','Пять точек на карте. Ctrl + Alt + цифра сохраняет место, Alt + цифра возвращает.','F11','scripts'],
 ['session_logger_hud','Журнал поездок','map','Экран со статистикой и избранными точками текущего сеанса.','F3','scripts'],
 ['dynamic_weather_cycle','Смена погоды','sun','Запускает цикл погоды. Не совмещается с ручным режиссёром.','Авто','scripts'],
 ['storm_director','Штормовой фронт','sun','От солнца до урагана. Точка и запятая меняют стадию, / запускает цикл, минус возвращает погоду и волны игре.',' .  /  , ','scripts'],
 ['custom','Мой скрипт','code-xml','Проект из мастерской. Изменения вступят в силу при следующем запуске.','Luau','scripts'],
 ['coop','ViceTwice','users-round','Совместная поездка для двух игроков или одиночное «Эхо». Эксперимент.','End','network']
];
const basic='-- Мой проект • VISE Luau\nlocal UI = require("ui_kit")\nlocal menu = UI.menu("Привет, Леонида", {\n    UI.action("Поздороваться", function()\n        UI.notify("Привет от NeoTeam!")\n    end),\n    UI.action("Закрыть", function(m) m:close() end)\n}, { footer = "Project IV" })\nUI.open_with(menu, {key = "N"})\nvise.on_tick(UI.tick)\n';
$('code').value=basic;
let state,filter='all',tab='library',timer,dirty=false,after=0,history=[];
const selected=()=>state.profiles[state.index];
const family=s=>['stance','jack'].includes(s)?'modsdk':['line2','kerosene','vice','coop'].includes(s)?s:'vise';
function notice(message){
  $('toast').textContent=message;$('toast').classList.add('on');
  clearTimeout(timer);timer=setTimeout(()=>$('toast').classList.remove('on'),4400);
}
function update(){send('update',{index:state.index,profile:selected()});render()}
function change(id,force=false){
  if(!state||state.busy)return;
  if(id==='stance' && state.index>8 && !selected().selected.includes('stance')){notice('Выбери Project IV Runtime на базе VODKA 0.5.1 или 0.5.5');return}
  if(id==='custom'&&!state.work){page('sdk');notice('Сначала сохрани проект');return}
  let c=selected(),on=c.selected.includes(id);
  if(on&&(!force||c.enabled))c.selected=c.selected.filter(x=>x!==id);
  else{
    const previous=c.selected;
    c.selected=c.selected.filter(x=>x!==id&&family(x)===family(id));
    const exclusive=['ivline','dynamic_weather_cycle','photo_mode_director','storm_director','custom'];
    if(exclusive.includes(id))c.selected=c.selected.filter(x=>!exclusive.includes(x));
    if(previous.some(x=>x!==id&&!c.selected.includes(x)))notice('Отключил несовместимые модули для этой сборки');
    c.selected.push(id);c.enabled=true;
  }
  if(!c.selected.length)c.enabled=false;
  update();
}
function render(){
  const c=selected(),enabled=c.enabled&&c.selected.length>0;
  for(const key of ['menu','quick','swap'])$(key).value=c[key];
  for(const hint of all('[data-k]'))hint.textContent=c[hint.dataset.k];
  $('betaStance').textContent=enabled&&c.selected.includes('stance')?'Отключить Ctrl':'Выбрать мод на Ctrl';
  if(tab==='catalog')refreshMix();
  $('branch').textContent=enabled?'Выбран «Хаос»':'Выбран «Сюжет»';
  $('build').value=state.index;
  $('device').hidden=state.index<9;$('device').value=c.console;
  $('master').setAttribute('aria-pressed',String(enabled));
  $('masterLabel').textContent=enabled?'Моды включены':'Моды выключены';
  const modNames=c.selected.map(id=>rows.find(r=>r[0]===id)?.[1]||id).join(' + ');
  $('status').textContent=state.running?'Игра запущена':state.busy?'Подготовка…':enabled?modNames+'   /   копия сохранений':'Без модов  /  основные сохранения';
  $('status').title=modNames;
  $('pin').textContent=$('pin2').textContent=enabled&&c.selected.includes('line2')?'Выключить IV Line 2.0':'Включить IV Line 2.0';
  $('pair').textContent=enabled&&c.selected.includes('coop')?'Выключить ViceTwice':'Включить ViceTwice';
  $('play').lastChild.textContent=enabled?' Играть с модами':' Играть';
  $('sdkInstall').textContent=state.sdk?'Открыть SDK':'Распаковать SDK';
  $('net').value=c.mode;
  if(document.activeElement!==$('address'))$('address').value=c.address;
  $('addressLine').hidden=c.mode!=='join';
  $('netNote').textContent={echo:'Локальный двойник повторяет движения. Подключение к сети не требуется.',off:'Соединение выключено. Режим можно выбрать в игре через End.',host:'После запуска с ViceTwice игра будет ждать друга в локальной сети. Порт UDP 7777.',join:'Укажи адрес друга. Подключение начнётся только при запуске с ViceTwice.'}[c.mode];
  for(const n of all('[data-filter]'))n.classList.toggle('active',n.dataset.filter===filter);
  const target=$('cards');target.replaceChildren();
  for(const [id,title,icon,desc,key,group] of rows){
    const checked=c.selected.includes(id);
    const hint=({line2:c.menu+' · '+c.quick,ivline:c.menu+' · '+c.quick,kerosene:c.menu,protagonist_switcher:c.swap})[id]||key;
    if(!(filter==='all'||group===filter||filter==='checked'&&checked))continue;
    const node=document.createElement('article');
    node.classList.toggle('chosen',checked);
    node.innerHTML='<i class="ico icon-'+icon+'"></i><button class="switch" aria-label="'+title+'" aria-pressed="'+checked+'"><b></b></button><h3>'+title+'</h3><p>'+desc+'</p><div><kbd>'+key+'</kbd><button class="ref">'+({line2:'Открыть',ivline:'Открыть',custom:'В мастерскую',coop:'Настроить'}[id]||'Источник ↗')+'</button></div>';
    node.querySelector('kbd').textContent=hint;
    node.querySelector('.switch').onclick=()=>change(id);
    node.querySelector('.ref').onclick=()=>{
      if(['line2','ivline','custom','coop'].includes(id))page(({line2:'line',ivline:'line',custom:'sdk',coop:'coop'})[id]);
      else send('source',{id:group==='scripts'?'sdk':id});
    };
    target.append(node);
  }
  if(!target.children.length)target.textContent='Выбери мод в библиотеке.';
  all('button:not([data-tab]),#build,#net,#device').forEach(b=>b.disabled=state.busy);
  $('restore').disabled=!state.work||state.busy;$('activate').disabled=!state.work||dirty||state.busy;
}
function page(id){
  tab=id;
  all('main>section').forEach(s=>s.hidden=s.id!==id);
  all('nav button').forEach(b=>b.classList.toggle('active',b.dataset.tab===id));
  document.querySelector('main').scrollTop=0;
  if(id==='log'){showLog();send('lines',{after})}
  if(id==='story')send('listPoints');
  if(id==='catalog')openCatalog();
}
function showLog(){
  const q=$('search').value.toLowerCase(),out=$('output');
  const end=out.scrollHeight-out.scrollTop-out.clientHeight<35;
  out.textContent=history.filter(l=>l.toLowerCase().includes(q)).join('\n')||'Пока нет записей';
  if(end)out.scrollTop=out.scrollHeight;
}
$('search').oninput=showLog;$('clear').onclick=()=>{history=[];showLog()};
setInterval(()=>{if(tab==='log'&&!document.hidden)send('lines',{after})},550);
for(const button of all('[data-tab]'))button.onclick=()=>page(button.dataset.tab);
$('mixOpen').onclick=async()=>{page('catalog');await animationsOnly()};
for(const button of all('[data-filter]'))button.onclick=()=>{filter=button.dataset.filter;render()};
for(const button of all('[data-source]'))button.onclick=()=>send('source',{id:button.dataset.source});
for(const button of all('[data-folder]'))button.onclick=()=>send('open',{id:button.dataset.folder});
$('master').onclick=()=>{
  const c=selected();
  if(!c.selected.length){filter='all';render();page('library');notice('Сначала выбери мод. Все переключатели сейчас выключены.');return}
  c.enabled=!c.enabled;update();
};
$('pin').onclick=$('pin2').onclick=()=>change('line2',true);
$('launchLine').onclick=()=>{if(!selected().enabled||!selected().selected.includes('line2'))change('line2',true);send('play')};
$('openMissions').onclick=()=>send('open',{id:'missions'});
for(const name of ['menu','quick','swap']){
  for(const key of ['N','U','P','T','O','Y'])$(name).add(new Option(key,key));
  $(name).onchange=()=>{
    const c=selected(),value=$(name).value;
    for(const k of ['menu','quick','swap'])if(c[k]===value)c[k]=c[name];
    c[name]=value;update();
  };
}
$('pair').onclick=()=>change('coop',true);
$('betaStance').onclick=()=>change('stance',true);
for(const b of all('[data-clip]'))b.onclick=()=>send('preview',{threeD:true,name:'gameplay@locomotion@male_generic@normal@prone@'+b.dataset.clip});
$('betaClips').onclick=async()=>{page('catalog');await filterProne()};
$('activate').onclick=()=>{if(!selected().selected.includes('custom')||!selected().enabled)change('custom',true);filter='checked';render();page('library')};
$('build').onchange=()=>{state.index=Number($('build').value);update();if(tab==='story')send('listPoints')};
$('net').onchange=()=>{selected().mode=$('net').value;update()};
$('address').onchange=()=>{selected().address=$('address').value.trim();update()};
$('device').onchange=()=>{selected().console=$('device').value;update();if(tab==='story')send('listPoints')};
$('pointMain').onclick=()=>send('snapshot',{title:$('saveName').value,chaos:false});
$('pointMods').onclick=()=>send('snapshot',{title:$('saveName').value,chaos:true});
$('startKer').onclick=()=>{if(!selected().enabled||!selected().selected.includes('kerosene'))change('kerosene',true);notice('Выбран Kerosene. В игре нажми '+selected().menu+'.')};
$('play').onclick=()=>send('play');
$('stage').onclick=()=>send('prepare');
$('sdkInstall').onclick=()=>send('sdk');
function edit(){dirty=true;$('activate').disabled=true;$('report').textContent='Есть несохранённые правки.'}
$('code').oninput=$('title').oninput=edit;
function load(id){
  if(dirty && !confirm('Заменить текущий текст? Несохранённые изменения будут потеряны.'))return;
  if(id==='new'){$('title').value='Мой первый мод';$('code').value=basic;edit()}
  else send('template',{id});
}
$('new').onclick=()=>load('new');$('example').onclick=()=>load('example');$('restore').onclick=()=>load('work');
$('remix').onclick=()=>{page('sdk');load('example')};
let checking=false;
async function syntax(action){
  if(checking)return;
  checking=true;
  const code=$('code').value,title=$('title').value;
  let vm;
  try{
    if(!code.trim())throw new Error('Введи код.');
    $('report').textContent='Компилирую в памяти…';
    const {LuauState}=await import('./luau/index.js');
    vm=await LuauState.createAsync();
    vm.loadstring(code,'main.luau',true);
    if(code!==$('code').value||title!==$('title').value)throw new Error('Код изменился. Проверь ещё раз.');
    $('report').textContent='Синтаксис верный. Проверено строк · '+code.split('\n').length+'. Для проверки игровых функций нужен запуск с модом.';
    if(action!=='check'){send('write',{title,code,pack:action==='pack'})}
  } catch(e){$('report').textContent='Проверка · '+e.message}
  finally{vm?.destroy();checking=false}
}
for(const id of ['check','write','pack'])$(id).onclick=()=>syntax(id);
document.addEventListener('keydown',e=>{if(e.key==='F12'){e.preventDefault();send('capture')}if(e.ctrlKey&&e.code==='KeyS'&&tab==='sdk'){e.preventDefault();syntax('write')}});
chrome.webview.addEventListener('message',e=>{
  const msg=e.data;
  if(msg.type==='state'){
    state=msg;
    if(!$('build').options.length)for(const [id,name]of Object.entries(state.names))$('build').add(new Option(name,id));
    render();
  }else if(msg.type==='points'){
    const list=$('points');list.replaceChildren();
    if(!msg.items.length)list.textContent='Для этой сборки пока нет точек.';
    for(const entry of msg.items){
      const r=document.createElement('div');r.className='bar';
      const info=document.createElement('span');info.textContent=entry.title+'  ·  '+entry.time+'  /  '+(entry.chaos?'Хаос':'Сюжет');info.style.marginRight='auto';r.append(info);
      for(const chaos of [true,false]){
        const b=document.createElement('button');b.textContent=chaos?'В «Хаос»':'В «Сюжет»';
        b.onclick=()=>send('restore',{id:entry.id,chaos});r.append(b);
      }
      list.append(r);
    }
  }else if(msg.type==='note'){
    if(msg.message.startsWith('Проект сохранён')||msg.message.startsWith('Готово'))dirty=false;
    notice(msg.message);
  }else if(msg.type==='consoleLines'){
    after=msg.cursor;history=history.concat(msg.lines.map(l=>l.time+'  '+l.text)).slice(-600);showLog();
  }else if(msg.type==='code'){$('code').value=msg.text;$('title').value=msg.title;dirty=false;$('report').textContent='Загружен проект · '+msg.title}
});
page('library');send('ready');
