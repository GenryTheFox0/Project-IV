'use strict';
const servicePage = (()=>{
  const el=id=>document.getElementById(id);
  const tabs=[...document.querySelectorAll('[data-kit]')];
  let tab='kit',busy=false,data=null,active=-1;
  const descriptions={
    agility:'Базовый компонент DirectX 12 для запуска игры.',
    sdl:'Окно игры, клавиатура и геймпад.',
    dlss:'Сглаживание DLAA и увеличение разрешения на видеокартах RTX.',
    'dlss-rr':'Убирает шум в отражениях и тенях при трассировке лучей.',
    'dlss-int8':'Ускорение DLSS для RTX 20 и 30. Для RTX 5060 не требуется.',
    fsr:'Масштабирование FSR и удвоение кадров.',
    xess:'Масштабирование XeSS и генерация кадров Intel.',
    streamline:'Генерация кадров DLSS и уменьшение задержки с Reflex.',
    mfg:'Дополнительные режимы генерации для старых RTX. Для RTX 5060 не требуется.'
  };
  function request(action,id=''){
    if(busy||!state.profiles[state.active]?.managed)return;
    busy=true;active=state.active;lock();
    send('kit',{action,id,index:active,tab});
  }
  const core = row=>state.required?.includes(row.id);
  const broken = row=>row.missing?.length || row.mismatched?.length;
  function lock(){
    el('installCore').disabled=busy||state.running||!data?.some(r=>core(r)&&broken(r));
    const playing=busy||state.running;
    for(const b of tabs)b.disabled=busy;
    el('recheck').disabled=busy;
    el('diagnostics').classList.toggle('scanning',busy);
    for(const b of document.querySelectorAll('#kitActions button,#kitRows button'))b.disabled=busy||(b.dataset.act!=='folder' && playing);
    el('installAll').disabled=playing||!data?.some(r=>r.missing?.length);
  }
  function item(tag,text,cls=''){
    const node=document.createElement(tag);node.textContent=text;node.className=cls;return node;
  }
  function draw(){
    const kit=tab==='kit',rows=el('kitRows');rows.replaceChildren();
    let good=0,bad=0,absent=0;
    const sorted=kit?[...data].sort((a,b)=>Number(core(b))-Number(core(a))):data;
    let group='';
    for(const r of sorted){
      if(kit){
        const label=core(r)?'Обязательные для стандартного запуска':'Дополнительные функции';
        if(group!==label){group=label;rows.append(item('h2',label,'kitSection'));}
      }
      const missing=r.missing?.length||0,modified=r.mismatched?.length||0;
      const type=kit?(missing||modified?'warn':'ok'):r.status;
      if(type==='ok')good++;
      if(type==='warn')bad++;
      if(missing)absent++;
      const line=item('div','','kitRow '+type);
      const title=item('div','');
      title.append(item('strong',r.title||r.name),item('small',kit?descriptions[r.id]:r.detail));
      if(missing||modified)title.append(item('small',[...r.missing,...r.mismatched].join(', '),'problem'));
      const label=kit?(missing?'Нет файлов':modified?'Другая версия':'SHA-256') : ({ok:'В порядке',info:'Сведения',warn:'Проверь'})[type];
      line.append(title,item('span',label,'token'));
      if(kit){
        const actions=item('div','','tools');
        function button(text,action,ico){
          const btn=item('button',text);
          btn.dataset.act=action;btn.prepend(item('i','','ico icon-'+ico));
          btn.title=text+' · '+r.title;
          btn.setAttribute('aria-label',btn.title);
          btn.onclick=()=>request(action,r.id);actions.append(btn);
        }
        if(missing||modified)button('Восстановить','repair','download');
        button('Из папки','import','hard-drive-download');button('Открыть','folder','folder-open');
        line.append(actions);
      }
      rows.append(line);
    }
    const count=kit?data.filter(r=>core(r)&&!broken(r)).length:0;
    el('installCore').hidden=!kit||count===state.required.length;
    el('kitTitle').textContent=kit?'Обязательные компоненты · '+count+' из '+state.required.length:bad?'Проверь пункты с отметкой · '+bad:'Проверка ПК завершена';
    el('kitInfo').textContent=kit?state.profiles[active].work:'Настройки Windows и драйвера остались прежними';
    el('installAll').hidden=!kit||count!==state.required.length;
    el('installAll').textContent=absent?'Все дополнительные':'Всё на месте';
    lock();
  }
  function open(){
    if (busy) return;
    data=null;active=state.active;
    const valid=state.profiles[active]?.managed;
    for (const b of tabs)b.setAttribute('aria-pressed',String(tab===b.dataset.kit));
    el('kitRows').replaceChildren();el('installCore').hidden=el('installAll').hidden=true;
    el('kitTitle').textContent=valid?'Проверяю '+state.profiles[active].name:'Выбери папку игры';
    el('kitIcon').className='ico icon-'+(tab==='pc'?'cpu':'badge-check');
    el('kitInfo').textContent=valid?'Читаю данные сборки':'Открой «Файлы игры».';
    el('kitActions').hidden=el('recheck').hidden=!valid;
    if(valid)request('scan');
  }
  el('modHub').onclick=()=>send('mods');
  el('supportIV').onclick=()=>el('supportBox').showModal();
  el('supportClose').onclick=()=>el('supportBox').close();
  for(const node of document.querySelectorAll('#supportBox [data-site]'))node.onclick=()=>send('official',{site:node.dataset.site});
  tabs.forEach(b=>b.onclick=()=>{tab=b.dataset.kit;open()});
  el('showLog').onclick=()=>navigate('console');
  el('recheck').onclick=open;
  el('openKit').onclick=()=>request('folder');
  el('original').onclick=()=>send('pickWork');
  el('importSave').onclick=()=>request('saves');
  el('installCore').onclick=()=>request('core');
  el('installAll').onclick=()=>request('install');
  el('warm').onclick=()=>{send('prewarm');navigate('console')};
  function receive(m){
    if(m.type==='kitEnd'){busy=false;lock();return}
    if(m.index!==state.active)return;
    if(m.type==='kitStatus')el('kitInfo').textContent=m.text;
    if(m.type==='kitError'){el('kitTitle').textContent='Проверка прервана';el('kitInfo').textContent=m.text}
    if(m.type==='kitResult'&&tab===m.page){data=m.result;draw()}
  }
  return {open,receive};
})();
// Only report gaps between visible frames, with a cooldown to avoid flooding logs on a busy machine.
{
  let prev=0,stamp=0;
  function watch(t){
    if(document.hidden||minimized||!initialized||state.running)prev=0;
    else {
      if(prev && t-prev>=250 && t-stamp>3000){
        stamp=t;
        note('frame_gap page='+page+' duration_ms='+Math.round(t-prev)+' accelerated='+!!state.hardwareMenu);
      }
      prev=t;
    }
    requestAnimationFrame(watch);
  }
  addEventListener('load',()=>requestAnimationFrame(watch),{once:true});
  document.addEventListener('visibilitychange',()=>{prev=0});
}
if (typeof PerformanceObserver!=='undefined' && PerformanceObserver.supportedEntryTypes.includes('longtask')){
  let last=-10000;
  new PerformanceObserver(entries=>{
    for(const t of entries.getEntries())if(t.duration>=180 && t.startTime-last>3000){
      last=t.startTime;note('slow_ui page='+page+' duration_ms='+Math.round(t.duration));
    }
  }).observe({type:'longtask'});
}
