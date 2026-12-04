'use strict';

const $ = id => document.getElementById(id);
const all = selector => [...document.querySelectorAll(selector)];
const send = (type, values = {}) => window.chrome.webview.postMessage({type, ...values});
const note = detail => send('mediaEvent', {detail});
const clock = value => {
  const s = Math.max(0, Math.floor(Number(value) || 0));
  return Math.floor(s / 60) + ':' + String(s % 60).padStart(2, '0');
};
const HOOK = 30.22;
const PREROLL = 2.45;
const order = ['duo', 'lucia', 'jason'];
const castOrder = ['lucia','jason','cal','boobie','drequan','dimez','raul','brian'];
const characters = {
  duo: { title: 'Люсия и Джейсон', poster:'JASON & LUCIA', accent:'#ff72bd',edge:'#72f9ef',
    line:'После сорвавшегося дела их связывает один выбор — доверять друг другу.' },
  lucia: { title: 'Люсия Каминос', label:'Люсия', poster:'LUCIA', accent:'#ff6cab',edge:'#ffc080',
    line:'Вышла из тюрьмы в Леониде. Теперь у неё есть план и человек, ради которого стоит рискнуть.',
    bio: 'За воротами тюрьмы её ждёт Леонида. Люсия хочет дать своим близким другую жизнь и знает, ради кого готова рисковать.' },
  jason: { title: 'Джейсон Дюваль', label:'Джейсон', poster:'JASON', accent:'#65ffea',edge:'#b18bff',
    line:'Бывший военный с островов Кис. Встреча с Люсией меняет его планы.',
    bio: 'После армии Джейсон осел на островах Кис и стал работать на Брайана. Встреча с Люсией даёт ему повод задуматься, какой жизни он хочет.' },
  cal: {title:'Кэл Хэмптон',label:'Кэл',poster:'CAL',accent:'#8ee6ff',edge:'#e3b969',
    bio:'Приятель Джейсона с островов Кис. С пивом и радиоприёмником Кэл может часами слушать береговую охрану и искать подтверждения своим теориям.'},
  boobie: {title:'Буби Айк',label:'Буби',poster:'BOOBIE',accent:'#ff9976',edge:'#f5cc63',
    bio:'Буби вырос на улицах Вайс-Сити. Сегодня у него недвижимость, клуб и студия звукозаписи. Вместе с Дре’Куаном он ищет следующий большой хит.'},
  drequan: {title:'Дре’Куан Прист',label:'Дре’Куан',poster:'DREQUAN',accent:'#ff858b',edge:'#7af2de',
    bio:'Дре’Куан мечтал делать музыку ещё до того, как мог себе это позволить. В Only Raw Records он помогает дуэту Real Dimez выйти на большую сцену.'},
  dimez: {title:'Real Dimez',label:'Real Dimez',poster:'REAL DIMEZ',accent:'#f78bff',edge:'#7ff5be',
    bio:'Бэй-Люкс и Рокси знакомы со школы. Первый громкий трек открыл им двери в индустрию, а контракт с Only Raw Records дал шанс закрепиться.'},
  raul: {title:'Рауль Баутиста',label:'Рауль',poster:'RAUL',accent:'#b296ff',edge:'#ffbe9d',
    bio:'Обаяние и хладнокровие помогают Раулю собирать команды для ограблений банков. С каждым делом ставки для его людей растут.'},
  brian: {title:'Брайан Хедер',label:'Брайан',poster:'BRIAN',accent:'#ffc37b',edge:'#84dabb',
    bio:'Старая школа контрабандистов Кис. Брайан ведёт дела с лодочной верфи и поселил Джейсона в одном из своих домов.'}
};
const defaultState = {
  gameDirectory: '', hasBuild: false, sdkReady: false, runtimeReady: false,
  locales: [], locale: '', controls: 'auto', capture: true, frameGeneration: 0, uiLanguage: 'ru',
  scene: 'duo', auto: true, live: true, intro: true, volume: 30,
  music: true, sound: true, mode: 'studio', musicFile: '', hasMusic: false,
  hasBackground: false, background: '', running: false, trailerCue: HOOK, fileCue: 0
};
let state = {...defaultState}, initialized = false, page = 'home', scene = 'duo', hero = 'lucia';
let sceneToken = 0, foreground = null, sceneKey = '', displayedKey = '', trackKey = '', trackToken = 0;
let minimized = false, theater = false, showStudio = false, pendingToast, nextAudioProof = false;
let previousMusic = null;
let introActive = true, introTicket = 0, introRaf = 0, introWatchdog = 0;
let ctx, analysis, gain, bins, pcm;
const eqBars = [];
const score = $('score');
const screen = [$('screenA'), $('screenB')];
let frontFigure=$('figureA'), portraitId='duo';
const verifiedVideos=new Set();
const framesLogged = new WeakMap();
const pageNames = ['home','heroes','builds','settings','media'];
const translatedLabels = all('[data-en]').map(element => [element, element.textContent]);
const phrase = (russian, english) => state.uiLanguage === 'en' ? english : russian;

function notice(text) {
  $('toast').textContent = text;
  $('toast').classList.add('visible');
  clearTimeout(pendingToast);
  pendingToast = setTimeout(() => $('toast').classList.remove('visible'), 4200);
}
function prefs(values, local = true) {
  if (local) Object.assign(state, values);
  send('preferences', values);
}
function flash() {
  if (!state.live) return;
  const element = $('sweep');
  element.classList.remove('run');
  void element.offsetWidth;
  element.classList.add('run');
}
function graph() {
  if (ctx) return ctx;
  ctx = new AudioContext({latencyHint:'interactive'});
  gain = ctx.createGain();
  analysis = ctx.createAnalyser();
  analysis.fftSize = 512;
  analysis.smoothingTimeConstant = .72;
  bins = new Uint8Array(analysis.frequencyBinCount);
  pcm = new Float32Array(analysis.fftSize);
  const music = ctx.createMediaElementSource(score);
  music.connect(gain).connect(analysis).connect(ctx.destination);
  gain.gain.value = state.volume / 100;
  return ctx;
}
function tone(kind, from, to, when, length, volume, pan = 0) {
  if (!ctx || ctx.state !== 'running' || !state.sound || state.volume === 0) return;
  const start = ctx.currentTime + when;
  const osc = ctx.createOscillator(), envelope = ctx.createGain(), stereo = ctx.createStereoPanner();
  osc.type = kind;
  osc.frequency.setValueAtTime(from, start);
  osc.frequency.exponentialRampToValueAtTime(to, start + length);
  const level = volume * Math.sqrt(state.volume / 100);
  envelope.gain.setValueAtTime(.0001, start);
  envelope.gain.exponentialRampToValueAtTime(Math.max(.0002,level), start + Math.min(.009,length * .2));
  envelope.gain.exponentialRampToValueAtTime(.0001, start + length);
  stereo.pan.value = pan;
  osc.connect(envelope).connect(stereo).connect(ctx.destination);
  osc.start(start); osc.stop(start + length + .02);
  osc.onended = () => { osc.disconnect(); envelope.disconnect(); stereo.disconnect(); };
}
function sound(kind) {
  if (!ctx || !state.sound || minimized) return;
  if (kind === 'focus') { tone('sine', 875,1120,0,.055,.043); return; }
  if (kind === 'intro') {
    tone('sine', 78,42,0,.43,.24); tone('triangle',330,660,.10,.28,.07,-.35);
    tone('sine',494,988,.20,.34,.055,.35); return;
  }
  if (kind === 'scene') {
    tone('sine',260,410,0,.15,.10,-.33);tone('triangle',460,690,.045,.19,.06,.33);return;
  }
  if (kind === 'impact') {
    tone('sine',104,45,0,.23,.22);tone('triangle',659,988,.018,.14,.06,.16);return;
  }
  tone('sine',510,290,0,.087,.12);tone('triangle',785,610,.025,.06,.04,.13);
}
for(let i=0;i<10;i++) {const b=document.createElement('i');$('equalizer').append(b);eqBars.push(b);}
for(const id of castOrder) {
  const entry=characters[id], button=document.createElement('button');
  button.className='cast-chip';button.dataset.cast=id;button.title=entry.title;button.setAttribute('aria-label',entry.title);
  const picture=document.createElement('img');picture.src='cast/'+id+'.png';picture.alt='';
  const label=document.createElement('span');label.textContent=entry.label;
  button.append(picture,label);button.onclick=()=>chooseHero(id);$('castStrip').append(button);
}
let lastMeter = 0;
function meter(now) {
  if (ctx && !minimized && !document.hidden && now-lastMeter>55) {
    lastMeter=now;
    analysis.getByteFrequencyData(bins);
    analysis.getFloatTimeDomainData(pcm);
    let total=0; for(const sample of pcm) total+=sample*sample;
    const rms=Math.sqrt(total/pcm.length);
    const pulse=Math.min(1,rms*8);
    document.documentElement.style.setProperty('--pulse',pulse.toFixed(3));
    document.documentElement.style.setProperty('--glow-px',(8 + pulse*15).toFixed(1)+'px');
    const columns=[1,2,4,6,9,13,19,28,41,63];
    eqBars.forEach((bar,i)=>{bar.style.transform='scaleY('+Math.max(.12,bins[columns[i]]/255).toFixed(3)+')';});
    if(nextAudioProof && !score.paused && ctx.state==='running' && rms>.003) {
      nextAudioProof=false;
      note('audio_output mode='+state.mode+' context='+ctx.state+' t='+score.currentTime.toFixed(2)+' rms='+rms.toFixed(4));
    }
  }
  requestAnimationFrame(meter);
}
requestAnimationFrame(meter);

function readCue() { return state.mode==='file' ? Number(state.fileCue)||0 : Number.isFinite(state.trailerCue)?state.trailerCue:HOOK; }
function canPlayScore() {
  return state.music && !minimized && !state.running && !theater && !showStudio && state.mode!=='studio';
}
function radioUi() {
  $('radioKind').textContent = state.mode==='studio' ? 'JUSTICE · BANDCAMP' : state.mode==='file' ? 'ЛОКАЛЬНАЯ ДОРОЖКА' : 'JUSTICE · МИКС ТРЕЙЛЕРА';
  $('trackTitle').textContent = state.mode==='file' ? (state.musicFile.replace(/\.[^.]+$/,'')||'Аудиофайл') : 'Flower in a Hurricane';
  $('sourceLabel').textContent = state.mode==='studio' ? 'Полная запись в плеере исполнителя' : state.mode==='file' ?
    (state.hasMusic ? state.musicFile : 'Файл недоступен') : 'Flower in a Hurricane · версия из трейлера';
  const playing = state.mode!=='studio' && !score.paused && !score.ended;
  $('musicToggle').classList.toggle('playing',playing);
  $('musicToggle').classList.toggle('web-player',state.mode==='studio');
  if(state.mode==='studio') { $('time').textContent='WEB';$('seek').value='0';$('seek').style.setProperty('--played','0%'); }
  $('musicToggle').setAttribute('aria-label',state.mode==='studio' ? 'Открыть плеер Justice' : playing ? 'Пауза музыки' : 'Включить музыку');
  $('musicToggle').title=$('musicToggle').getAttribute('aria-label');
  $('volume').disabled=state.mode==='studio';
  $('seek').disabled=state.mode==='studio' || !Number.isFinite(score.duration);
  $('setCue').disabled=state.mode==='studio' || !Number.isFinite(score.duration);
}
function updateScore() {
  if (!initialized) return;
  if (gain) gain.gain.setTargetAtTime(state.volume/100, ctx.currentTime,.035);
  if (canPlayScore() && score.readyState>=2) {
    graph().resume().catch(()=>{});
    score.play().catch(err => {
      if (err.name==='NotAllowedError') notice('Нажми кнопку воспроизведения, чтобы включить звук.');
    });
  } else if (!canPlayScore()) score.pause();
  radioUi();
}
async function loadScore(lead=0,force=false,position=null) {
  const key = state.mode==='file' ? 'file:'+state.musicFile+':'+state.hasMusic : state.mode;
  if (!force && key===trackKey) {updateScore();return;}
  trackKey=key;
  const token=++trackToken;
  score.pause();
  score.onloadedmetadata=null; score.oncanplay=null;
  if (state.mode==='studio') {radioUi();return;}
  if (state.mode==='file' && !state.hasMusic) {notice('Выбранный аудиофайл недоступен.');radioUi();return;}
  if (state.mode !== 'file') return;
  try {
    const url = await localFiles.get('music', state.musicFile + ':' + state.musicRevision);
    if (token !== trackToken) return;
    score.src = url;
  } catch (error) {
    if (token === trackToken) notice(error.message);
    return;
  }
  const cue=position===null?Math.max(0,readCue()-lead):Math.max(0,position);
  let prepared=false;
  score.onloadedmetadata=()=>{
    if(token!==trackToken) return;
    score.currentTime=Math.min(cue,Math.max(0,score.duration-.2));
    prepared=true;
    note('music_loaded mode='+state.mode+' duration='+score.duration.toFixed(2)+' start='+score.currentTime.toFixed(2));
    updateScore();
  };
  score.oncanplay=()=>{if(token===trackToken && prepared) updateScore();};
  nextAudioProof=true;
  score.load(); radioUi();
}
score.addEventListener('playing',()=>{nextAudioProof=true;radioUi();});
score.addEventListener('pause',radioUi);
score.addEventListener('ended',()=>{if(canPlayScore()){score.currentTime=Math.min(readCue(),Math.max(0,score.duration-.2));updateScore();}});
score.addEventListener('timeupdate',()=>{
  const fraction=Number.isFinite(score.duration)&&score.duration>0?score.currentTime/score.duration:0;
  $('time').textContent=state.mode==='studio'?'LIVE':clock(score.currentTime);
  $('seek').value=String(Math.round(fraction*1000));$('seek').style.setProperty('--played',Math.round(fraction*100)+'%');
});
score.addEventListener('error',()=>{
  if(!score.src || state.mode==='studio')return;
  note('audio_error code='+(score.error?.code||0)+' mode='+state.mode);
  notice('Аудиодорожка не открылась. Доступны плеер Justice и выбор своего файла.');
  radioUi();
});
function toggleMusic() {
  sound('tap');
  if (state.mode==='studio') {openStudio();return;}
  const wants=score.paused;
  prefs({music:wants});
  if(wants)graph().resume().catch(()=>{});
  updateScore();
}
function openStudio() {
  if(theater)closeTheater();
  if(state.mode!=='studio')previousMusic={mode:state.mode,enabled:state.music,position:Number.isFinite(score.currentTime)?score.currentTime:readCue()};
  showStudio=true;
  prefs({mode:'studio',music:true});
  score.pause();trackKey='studio';
  $('studio').hidden=false;
  if(!$('studioFrame').firstChild) {
    const frame=document.createElement('iframe');
    frame.title='Justice — Flower in a Hurricane на Bandcamp';
    frame.allow='autoplay; encrypted-media';
    frame.setAttribute('sandbox','allow-scripts allow-same-origin');
    frame.src='https://bandcamp.com/EmbeddedPlayer/v=2/album=140357069/size=large/bgcol=171020/linkcol=ff74b3/tracklist=false/artwork=small/';
    frame.addEventListener('load',()=>note('artist_player_loaded album=140357069'));
    $('studioFrame').append(frame);
  }
  radioUi();
}
function stopStudio() {
  showStudio=false;$('studio').hidden=true;$('studioFrame').replaceChildren();
}
function closeStudio(resume=null) {
  stopStudio();
  const previous=previousMusic || {mode:'studio',enabled:true,position:0};
  previousMusic=null;
  if(state.mode==='studio')prefs({mode:previous.mode,music:resume===null?previous.enabled:resume});
  loadScore(0,true,previous.position);
}

function setMotion() {
  document.body.classList.toggle('still',!state.live);
  if(foreground) {
    if(state.live && !minimized && !state.running && !theater) foreground.play().catch(()=>{});
    else foreground.pause();
  }
}
function frameProof(video,id,token) {
  if(!video.requestVideoFrameCallback || verifiedVideos.has(id))return;
  const base=video.getVideoPlaybackQuality().totalVideoFrames;
  const check=(_,meta)=>{
    if(token!==sceneToken || foreground!==video)return;
    const frames=video.getVideoPlaybackQuality().totalVideoFrames-base;
    if(frames>=8 && video.readyState>=2) {
      if(framesLogged.get(video)!==token) {
        framesLogged.set(video,token);
        verifiedVideos.add(id);
        note('video_output scene='+id+' frames='+frames+' t='+meta.mediaTime.toFixed(2)+' size='+video.videoWidth+'x'+video.videoHeight);
      }
    } else video.requestVideoFrameCallback(check);
  };
  video.requestVideoFrameCallback(check);
}
function refreshSceneLabels() {
  const displayed=page==='heroes'?hero:scene;
  const char=characters[displayed];
  document.body.dataset.scene=displayed;
  document.body.style.setProperty('--scene',char.accent);
  document.body.style.setProperty('--edge',char.edge);
  $('posterName').textContent=char.poster;
  $('deckLabel').textContent=page==='heroes'?'ГЕРОИ ЛЕОНИДЫ':'СЦЕНЫ';
  $('sceneTitle').textContent=characters[scene].title;
  $('homeBio').textContent=characters[scene].line||'';
  $('sceneMeta').textContent='СЦЕНА 0'+(order.indexOf(scene)+1)+' / 03';
  all('[data-scene-to]').forEach(el=>{
    const picked=el.dataset.sceneTo===scene;
    el.classList.toggle('chosen',picked); el.setAttribute('aria-pressed',String(picked));
  });
  all('[data-cast]').forEach(el=>{el.classList.toggle('chosen',el.dataset.cast===hero);el.setAttribute('aria-pressed',String(el.dataset.cast===hero));});
  $('castIndex').textContent=String(castOrder.indexOf(hero)+1).padStart(2,'0')+' / 08';
  $('bioName').textContent=characters[hero].title;
  $('bioText').textContent=characters[hero].bio;
}
async function prepareFigure(id) {
  if(id===portraitId)return ()=>{};
  const next=frontFigure===$('figureA')?$('figureB'):$('figureA');
  next.classList.remove('visible');next.src='cast/'+id+'.png';
  try {await next.decode();}
  catch {return ()=>{frontFigure.classList.remove('visible');portraitId='';};}
  return ()=>{
    frontFigure.classList.remove('visible');next.classList.add('visible');frontFigure=next;portraitId=id;
  };
}
async function showScene(id,reason='manual') {
  const dossier=page==='heroes';
  if(dossier && !castOrder.includes(id))id='lucia';
  else if(!dossier && !order.includes(id))id='duo';
  const commitText=()=>{
    if(dossier)hero=id;
    else {scene=id;if(id!=='duo')hero=id;}
    refreshSceneLabels();
  };
  const custom = page!=='heroes' && state.hasBackground;
  const key=custom?'custom:'+state.background+':'+state.backgroundRevision+':'+id:id;
  if(sceneKey===key) {if(displayedKey===key)commitText();setMotion();return;}
  sceneKey=key;
  const token=++sceneToken;
  let customUrl = '';
  if (custom) {
    try { customUrl = await localFiles.get('background', state.background + ':' + state.backgroundRevision); }
    catch (error) { if (token === sceneToken) notice(error.message); }
  }
  if (token !== sceneToken) return;
  const figure=prepareFigure(id);
  const commit=async()=>{
    const display=await figure;
    if(token!==sceneToken)return false;
    display();commitText();displayedKey=key;return true;
  };
  const old=foreground;
  const poster=$('poster');
  const isImage=customUrl && /\.(png|jpe?g|webp|bmp)$/i.test(state.background);
  poster.src=isImage?customUrl:'media/'+id+'.jpg';
  if(isImage) {
    screen.forEach(v=>{v.pause();v.classList.remove('front');});foreground=null;commit();return;
  }
  const next=old===screen[0]?screen[1]:screen[0];
  next.onloadeddata=null; next.onended=null; next.onerror=null;
  next.pause();next.classList.remove('front');next.muted=true;
  next.src=customUrl || 'media/'+id+'.webm';
  next.onloadeddata=async()=>{
    if(!await commit())return;
    foreground=next; next.classList.add('front');
    if(old && old!==next) {
      old.classList.remove('front');
      setTimeout(()=>{if(foreground!==old && !old.classList.contains('front'))old.pause();},730);
    }
    if(reason==='manual')flash();
    setMotion();frameProof(next,id,token);
  };
  next.onended=()=>{
    if(token!==sceneToken)return;
    if(!custom && state.auto && page==='home' && !theater) {
      showScene(order[(order.indexOf(scene)+1)%order.length],'auto');
    } else {next.currentTime=0;setMotion();}
  };
  next.onerror=()=>{
    if(token!==sceneToken)return;
    if(old){old.classList.remove('front');old.pause();}
    foreground=null;
    commit();
    note('video_error '+key+' '+(next.error?.code||0));
    notice(custom?'Видео не открылось. Выбери MP4 или WebM в разделе «Медиа».':'Видеосцена не открылась.');
  };
  next.load();
}
function chooseHero(id) {
  if(!castOrder.includes(id))return;
  sound('scene');showScene(id);
}
function selectScene(id) {
  if(state.hasBackground) {state.hasBackground=false;state.background='';send('resetBackground');}
  prefs({scene:id});
  if(page==='heroes' && id==='duo')navigate('home');
  else if(page!=='home' && page!=='heroes')navigate('home');
  sound('scene');showScene(id);
}
function stepScene(amount) {
  if(page==='heroes')chooseHero(castOrder[(castOrder.indexOf(hero)+amount+castOrder.length)%castOrder.length]);
  else selectScene(order[(order.indexOf(scene)+amount+order.length)%order.length]);
}
function navigate(next) {
  if(!pageNames.includes(next))return;
  page=next;document.body.dataset.page=page;
  refreshSceneLabels();
  for(const id of pageNames){
    $(id).hidden=id!==page;
    $(id).classList.toggle('current',id===page);
    $(id).classList.remove('enter');
  }
  void $(page).offsetWidth;$(page).classList.add('enter');
  all('.nav-item').forEach(b=>{const on=b.dataset.pageTo===page;b.classList.toggle('active',on);b.setAttribute('aria-current',on?'page':'false');});
  if(page==='heroes')showScene(hero);
  else if(page==='home')showScene(scene,'page');
}
function saveGameSettings() {
  send('gameSettings', {locale:$('gameLocale').value, controls:$('gameControls').value,
    capture:$('captureMouse').checked, multiplier:Number($('frameGeneration').value)});
}
function renderSettings() {
  document.documentElement.lang = state.uiLanguage;
  translatedLabels.forEach(([element, russian]) => { element.textContent = phrase(russian, element.dataset.en); });
  $('languageToggle').textContent = phrase('EN', 'RU');
  $('homeProfile').textContent = 'Series X · 1080p' + (state.frameGeneration ? ` · DLSS ${state.frameGeneration}×` : '');
  const ready = state.hasBuild && state.sdkReady && state.runtimeReady;
  $('homeStatus').textContent = state.running ? phrase('Запуск', 'Starting') : ready ? phrase('Сборка готова', 'Ready') : state.hasBuild ? phrase('Требуется DLSS', 'DLSS required') : phrase('Папка Xbox не выбрана', 'Xbox folder not selected');
  $('statusLamp').classList.toggle('ready', ready);
  $('playText').textContent = state.hasBuild ? phrase('Играть', 'Play') : phrase('Выбрать Xbox-билд', 'Choose Xbox build');
  $('play').disabled = state.running || !state.runtimeReady;
  $('work').value = state.gameDirectory;
  $('installDlss').hidden = state.sdkReady;
  $('installDlss').disabled = state.running || !state.runtimeReady;
  $('gameLocale').replaceChildren(new Option(phrase('Как в Windows','Windows default'),''));
  for (const locale of state.locales) $('gameLocale').add(new Option(`${locale.name} · ${locale.code}`, locale.code));
  $('gameLocale').value = state.locale;
  $('gameLocale').disabled = !state.locales.length || state.running;
  $('frameGeneration').value = state.frameGeneration;
  $('gameControls').value = state.controls;
  $('captureMouse').checked = state.capture;
  $('motion').checked=state.live;$('autoScene').checked=state.auto;$('introToggle').checked=state.intro;$('sfx').checked=state.sound;
  $('volume').value=String(state.volume);$('volumeText').textContent=state.volume+'%';
  $('bgLabel').textContent=state.hasBackground?state.background:'Трейлеры Rockstar · 3 сцены';
}
function playBuild() {
  if(state.running || theater)return;
  if(state.hasBuild && !state.sdkReady){navigate('builds');return;}
  sound('impact');send('play');
}
function openTheater() {
  theater=true;
  if(showStudio)closeStudio();
  updateScore();setMotion();
  $('theater').hidden=false;
  const video=$('theaterVideo');
  video.src='media/launch-trailer.webm';video.volume=state.volume/100;
  video.play().catch(()=>notice('Нажми Play для просмотра трейлера.'));
  $('theaterClose').focus();
}
function closeTheater() {
  theater=false;const video=$('theaterVideo');video.pause();video.removeAttribute('src');video.load();
  $('theater').hidden=true;setMotion();updateScore();
}
function reveal(reason) {
  if(!introActive)return;
  introActive=false;clearTimeout(introWatchdog);cancelAnimationFrame(introRaf);
  const intro=$('intro');intro.classList.add('leaving');flash();
  if(reason==='cue'){sound('impact');note('menu_reveal target='+readCue().toFixed(2)+' audio='+score.currentTime.toFixed(2));}
  else note('menu_reveal '+reason);
  setTimeout(()=>{if(!introActive){intro.hidden=true;intro.classList.remove('leaving','play-intro');}},580);
}
function beginIntro() {
  const ticket=++introTicket;clearTimeout(introWatchdog);cancelAnimationFrame(introRaf);
  introActive=true;const el=$('intro');el.hidden=false;el.classList.remove('leaving','play-intro');
  const timed=canPlayScore() && readCue()>.4;
  const reduced=!state.live;
  const lead=reduced?.42:Math.min(PREROLL,readCue()||PREROLL);
  loadScore(lead,true);
  let started=false;
  const start=()=>{
    if(started || !introActive || ticket!==introTicket)return;
    started=true;el.classList.add('play-intro');sound('intro');
    if(!timed){introWatchdog=setTimeout(()=>reveal('visual'),reduced?420:2450);return;}
    const poll=()=>{
      if(!introActive || ticket!==introTicket)return;
      if(!score.paused && score.currentTime>=readCue()-.08){reveal('cue');return;}
      introRaf=requestAnimationFrame(poll);
    };
    introRaf=requestAnimationFrame(poll);
    introWatchdog=setTimeout(()=>reveal('audio timeout'),Math.max(3600,lead*1000+1400));
  };
  if(timed) {
    score.addEventListener('playing',start,{once:true});
    introWatchdog=setTimeout(()=>{if(!started)start();},900);
  } else start();
}
function activateBoot() {
  graph().resume().catch(()=>{});
  refreshSceneLabels();showScene(state.scene,'boot');renderSettings();
  if(state.mode==='studio')radioUi();
  if(state.intro)beginIntro();
  else {introActive=false;$('intro').hidden=true;loadScore(0,true);}
}
function applyState(msg) {
  const wasReady=initialized,beforeRunning=state.running, bg=state.background, valid=state.hasBackground;
  state={...state,...msg};
  initialized=true;
  if(!wasReady){activateBoot();return;}
  if(bg!==state.background || valid!==state.hasBackground){sceneKey='';showScene(scene,'source');}
  if(state.mode!=='studio' && showStudio)stopStudio();
  renderSettings();loadScore();setMotion();
  if(!beforeRunning && state.running && showStudio)stopStudio();
}
window.chrome.webview.addEventListener('message',e=>{
  const m=e.data;
  if(m.type==='state')applyState(m);
  else if(m.type==='notice')notice(m.text);
  else if(m.type==='window'){
    minimized=m.minimized;
    if(minimized && showStudio)stopStudio();
    if(minimized && theater)$('theaterVideo').pause();
    setMotion();updateScore();
  }
});
let lastHover=0;
document.addEventListener('pointerover',e=>{
  const b=e.target.closest('button');
  if(!b || b.contains(e.relatedTarget) || introActive || performance.now()-lastHover<130)return;
  if(b.matches('.nav-item,.scene-card,.launch,[data-hero]')){lastHover=performance.now();sound('focus');}
});
document.addEventListener('pointerdown',e=>{
  if(e.target.closest('button')){graph().resume().catch(()=>{});sound('tap');}
});
all('[data-page-to]').forEach(b=>b.addEventListener('click',()=>navigate(b.dataset.pageTo)));
all('[data-scene-to]').forEach(b=>b.addEventListener('click',()=>selectScene(b.dataset.sceneTo)));
all('[data-step]').forEach(b=>b.addEventListener('click',()=>stepScene(Number(b.dataset.step))));
all('[data-hero]').forEach(b=>b.addEventListener('click',()=>selectScene(b.dataset.hero)));
all('.trailer-open').forEach(b=>b.addEventListener('click',openTheater));
$('play').onclick=playBuild;$('heroNext').onclick=()=>stepScene(1);
$('winMin').onclick=()=>send('min');$('winMax').onclick=()=>send('max');$('winClose').onclick=()=>send('close');
$('buildForm').onsubmit=e=>{e.preventDefault();playBuild();};
$('pickWork').onclick=()=>send('pickWork');
$('installDlss').onclick=()=>send('installDlss');
$('classicMedia').onclick=()=>send('classicMedia');
$('bindings').onclick=()=>send('bindings');
$('languageToggle').onclick=()=>send('uiLanguage',{value:phrase('en','ru')});
['gameLocale','frameGeneration','gameControls','captureMouse'].forEach(id=>$(id).onchange=saveGameSettings);
all('[data-project-link]').forEach(button=>button.onclick=()=>send('projectLink',{site:button.dataset.projectLink}));
$('folder').onclick=()=>send('openFolder');$('log').onclick=()=>send('log');
$('pickBg').onclick=()=>send('pickBackground');$('resetBg').onclick=()=>send('resetBackground');
$('pickMusic').onclick=()=>send('pickMusic');
$('replayIntro').onclick=()=>{navigate('home');beginIntro();};
$('volume').oninput=()=>{state.volume=Number($('volume').value);$('volumeText').textContent=state.volume+'%';if(gain)gain.gain.setTargetAtTime(state.volume/100,ctx.currentTime,.03);};
$('volume').onchange=()=>prefs({volume:state.volume});
$('setCue').onclick=()=>{
  if(!Number.isFinite(score.duration))return;
  const key=state.mode==='file'?'fileCue':'trailerCue';prefs({[key]:score.currentTime});notice('Точка входа сохранена · '+clock(score.currentTime));
};
$('seek').oninput=()=>{if(Number.isFinite(score.duration))score.currentTime=score.duration*Number($('seek').value)/1000;};
$('motion').onchange=()=>{prefs({live:$('motion').checked});setMotion();};
$('autoScene').onchange=()=>prefs({auto:$('autoScene').checked});
$('introToggle').onchange=()=>prefs({intro:$('introToggle').checked});
$('sfx').onchange=()=>{prefs({sound:$('sfx').checked});if(state.sound)sound('scene');};
$('musicToggle').onclick=toggleMusic;$('studioOpen').onclick=openStudio;$('coverButton').onclick=openStudio;
$('studioClose').onclick=()=>closeStudio();
$('artistDownload').onclick=()=>send('official',{site:'bandcamp'});
$('theaterClose').onclick=closeTheater;$('introSkip').onclick=()=>reveal('skip');
$('artistSite').onclick=()=>send('official',{site:'bandcamp'});$('originVideo').onclick=()=>send('official',{site:'rockstar'});
$('photo').onclick=()=>send('photo');
document.addEventListener('keydown',e=>{
  if(e.key==='F12'){e.preventDefault();send('photo');return;}
  if(introActive && ['Escape','Enter',' '].includes(e.key)){e.preventDefault();reveal('skip');return;}
  if(e.key==='Escape'){
    if(theater)closeTheater();else if(showStudio)closeStudio();else navigate('home');e.preventDefault();return;
  }
  if(theater || e.target.matches('input,textarea,select') || e.repeat)return;
  if((page==='home'||page==='heroes') && ['ArrowRight','ArrowLeft'].includes(e.key)){
    e.preventDefault();stepScene(e.key==='ArrowRight'?1:-1);
  }
  if(e.key==='Enter' && page==='home' && !e.target.closest('button')){e.preventDefault();playBuild();}
});
send('ready');
