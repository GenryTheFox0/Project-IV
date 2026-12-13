'use strict';
let catalogRows, visible=[],offset=0,which='all',busyCatalog=false;
const poses=new Map();
let showMix=false,showCrawl=false;
function refreshMix(){
  const c=selected(), picks=c.animations||[];
  $('mixBox').hidden=$('group').value!=='Анимации';
  if($('mixBox').hidden)return;
  $('mixStatus').textContent='Подборка IV Line Classic  ·  '+picks.length+' / 8';
  const box=$('basket');box.replaceChildren();
  if(!picks.length)box.textContent='По умолчанию в игре четыре позы. Добавь свою для замены списка.';
  for(const key of picks){
    const b=element('button',(poses.get(key)||key)+'  ×');
    b.onclick=()=>pick(key);
    box.append(b);
  }
}
function pick(key){
  if(state.busy||!poses.has(key))return;
  let c=selected();
  if(c.animations.includes(key))c.animations=c.animations.filter(x=>x!==key);
  else if(c.animations.length<8)c.animations.push(key);
  else return notice('В подборке уже 8 поз. Сначала убери одну.');
  update();fill();
}
function animationsOnly(){
  if(!catalogRows){showMix=true;return}
  which='all';$('pattern').value='';$('group').value='Анимации';subset();
}
$('mix').onclick=animationsOnly;
$('runLine').onclick=()=>{if(!selected().enabled||!selected().selected.includes('ivline'))change('ivline',true);notice('Выбран IV Line Classic. Анимации откроются на '+selected().menu+'.')};
function loadNames(key){
  try{return new Set(JSON.parse(localStorage.getItem('iv.'+key)||'[]'))}catch{return new Set()}
}
const stars=loadNames('stars'),recent=loadNames('recent');
function remember(k,s){localStorage.setItem('iv.'+k,JSON.stringify([...s]))}
function element(tag,text){
  const n=document.createElement(tag);n.textContent=text;return n;
}
function bookmark(key){recent.delete(key);recent.add(key);while(recent.size>50)recent.delete(recent.values().next().value);remember('recent',recent)}
function normalizeCatalog(value){
  return value.toLowerCase().replaceAll('ё','е')
    .replace(/медитац[а-я]*/gu,'медит').replace(/танц[а-я]*/gu,'тан')
    .replace(/танец/gu,'тан').replace(/лежать|лежа|прон\b/gu,'лежа');
}
function synonyms(kind,name){
  if(kind==='Словари'){
    const synonyms=[];
    if(name.includes('prone'))synonyms.push('лежа положение ползание');
    if(name.includes('crawl'))synonyms.push('ползание');
    if(name.includes('crouch'))synonyms.push('присед');
    if(name.includes('transition'))synonyms.push('переход');
    if(name.includes('idle'))synonyms.push('покой');
    if(name.includes('walk'))synonyms.push('ходьба');
    if(name.includes('lateral'))synonyms.push('боком');
    if(name.includes('backwards'))synonyms.push('назад');
    if(name.includes('jason'))synonyms.push('джейсон');
    if(name.includes('lucia'))synonyms.push('люсия лусия');
    return synonyms.join(' ');
  }
  if(kind==='Анимации'&&/на (спине|животе)|леж[аиё]/i.test(name))return 'лежа prone';
  return '';
}
function subset(){
  if(!catalogRows)return;
  offset=0;
  const text=normalizeCatalog($('pattern').value).trim().split(/\s+/);
  const target=$('group').value;
  visible=catalogRows.filter(r=>(which==='all'||(which==='fav'?stars:recent).has(r.id))&&(!target||target===r.kind)&&text.every(x=>r.source.includes(x)));
  if(which==='recent'){const order=[...recent].reverse();visible.sort((a,b)=>order.indexOf(a.id)-order.indexOf(b.id))}
  $('pins').classList.toggle('pinned',which==='fav');$('recents').classList.toggle('pinned',which==='recent');
  $('catalogHits').textContent=visible.length.toLocaleString('ru')+' из '+catalogRows.length.toLocaleString('ru');
  $('catalogHelp').textContent=target==='Словари'
    ?'Имена и число клипов из GTA VI Explorer. «3D» открывает просмотр на сайте. Наличие записи не гарантирует, что движение работает в игре.'
    :'Справочник Kerosene 0.11.0. Скопируй имя для поиска в тренере. Доступность модели проверяет сама игра. Звезда сохраняет запись в избранное.';
  fill();
}
function fill(){
  refreshMix();
  const place=$('results');place.replaceChildren();
  if(!visible.length)place.textContent='Совпадений нет. Попробуй другую категорию или убери часть запроса.';
  for(const item of visible.slice(offset,offset+30)){
    const row=element('div',''),name=element('span',item.name);
    name.append(element('small',item.detail));
    const star=element('button',stars.has(item.id)?'★':'☆');star.className='star'+(stars.has(item.id)?' pinned':'');
    star.title='Избранное';star.ariaLabel='Избранное · '+item.name;
    star.onclick=()=>{stars.has(item.id)?stars.delete(item.id):stars.add(item.id);remember('stars',stars);if(which==='fav')subset();else fill()};
    const cp=element('button','Копировать');
    cp.onclick=()=>{bookmark(item.id);send('copy',{name:item.copy})};
    row.append(star,name,cp);
    if(item.kind==='Анимации'){
      const on=selected().animations.includes(item.key);
      const b=element('button',on?'✓ В подборке':'+ В Classic');
      if(on)b.classList.add('added');
      b.onclick=()=>pick(item.key);row.append(b);
    }
    if(item.kind==='Словари'){
      const preview=element('button',item.play?'3D ↗':'На сайте ↗');
      preview.onclick=()=>{bookmark(item.id);send('preview',{name:item.name,threeD:item.play})};
      row.append(preview);
    }
    place.append(row);
  }
  $('prev').disabled=offset===0;$('next').disabled=offset+30>=visible.length;
  $('counter').textContent=(visible.length?Math.floor(offset/30)+1:0)+' / '+Math.ceil(visible.length/30);
}
async function openCatalog(){
  if(busyCatalog)return;
  if(catalogRows){fill();return}
  busyCatalog=true;
  $('catalogHits').textContent='Загружаю каталог…';
  try {
    const data=await (await fetch('catalog.json')).json();
    catalogRows=[];
    const kinds=new Set();
    for(let i=0;i<data.length;i++){
      const [kind,name,id,category,play]=data[i],dict=kind==='Словари';
      kinds.add(kind);
      const detail=dict?category+' клип. · GTA VI Explorer':[kind,category,id!==name?id:''].filter(Boolean).join('   /   ');
      if(kind==='Анимации')poses.set(id,name);
      catalogRows.push({kind,name,key:id,id:kind+':'+(dict?name:id)+':'+i,play:!!play,source:normalizeCatalog(name+' '+detail+' '+synonyms(kind,name)),detail,copy:kind==='Персонажи'||kind==='Транспорт'?id:name});
      if(i%7000===6999)await new Promise(r=>setTimeout(r,0));
    }
    $('group').add(new Option('Все разделы',''));
    for(const k of kinds)$('group').add(new Option(k,k));
    if(showMix){showMix=false;animationsOnly()}else if(showCrawl){showCrawl=false;filterProne()}else subset();
  } catch(e){$('catalogHits').textContent='Ошибка чтения';notice(e.message)}
  finally{busyCatalog=false}
}
$('prev').onclick=()=>{offset=Math.max(0,offset-30);fill();document.querySelector('main').scrollTop=0};
$('next').onclick=()=>{offset+=30;fill();document.querySelector('main').scrollTop=0};
$('pins').onclick=()=>{which=which==='fav'?'all':'fav';subset()};
$('recents').onclick=()=>{which=which==='recent'?'all':'recent';subset()};
function filterProne(){if(!catalogRows){showCrawl=true;return}which='all';$('pattern').value='@male_generic@normal@prone';$('group').value='Словари';subset()}
$('crawl').onclick=filterProne;
$('useKer').onclick=()=>$('startKer').click();
$('group').onchange=subset;
let delay;
$('pattern').oninput=()=>{clearTimeout(delay);delay=setTimeout(subset,130)};
