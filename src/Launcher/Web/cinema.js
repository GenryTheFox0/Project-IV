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
const SONG_HOOK = 64.93;
const PREROLL = 8.5625;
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
  active: 0, profiles: [], controls:'auto', scene: 'duo', auto: true, live: true, intro: true, volume: 30,
  music: true, sound: true, mode: 'file', musicFile: '', hasMusic: false, requestedRecording:false,
  hasBackground: false, background: '', running: false, trailerCue: HOOK, fileCue: 0, youtubeCue: SONG_HOOK
};
let state = {...defaultState}, initialized = false, page = 'home', scene = 'duo', hero = 'lucia';
let sceneToken = 0, foreground = null, sceneKey = '', displayedKey = '', trackKey = '', trackToken = 0;
let minimized = false, theater = false, showStudio = false, pendingToast, nextAudioProof = false;
let previousMusic = null;
let youtubePosition=null, youtubeCommanded=null, endpointPeak=0, onlineMeterReported=false, onlinePlayingSince=0;
let introActive = true, introTicket = 0, introWatchdog = 0;
let slideTimer = 0;
let ctx, analysis, gain, bins, pcm;
const eqBars = [];
const score = $('score');
const screen = [$('screenA'), $('screenB')];
let frontFigure=$('figureA'), portraitId='duo';
const verifiedVideos=new Set();
const framesLogged = new WeakMap();
const pageNames = ['home','heroes','builds','graphics','media','controls','console','service'];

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
  if (!state.live || !state.effects || minimized) return;
  const el=$('sweep');
  for(const a of el.getAnimations())a.cancel();
  el.animate([{opacity:0,transform:'translateX(-55%)'},{opacity:.75,offset:.46},{opacity:0,transform:'translateX(60%)'}],{duration:380,easing:'ease-out'});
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
  const picture=document.createElement('img');picture.decoding='async';picture.src='thumbs/'+id+'.png';picture.alt='';
  const label=document.createElement('span');label.textContent=entry.label;
  button.append(picture,label);button.onclick=()=>chooseHero(id);$('castStrip').append(button);
}
let lastMeter = 0;
function meter(now) {
  if (ctx && !minimized && !state.running && !document.hidden && now-lastMeter>55 &&
      (!score.paused || state.mode === 'youtube' || state.mode === 'studio')) {
    lastMeter=now;
    analysis.getByteFrequencyData(bins);
    analysis.getFloatTimeDomainData(pcm);
    let total=0; for(const sample of pcm) total+=sample*sample;
    const remote=state.mode==='youtube'||state.mode==='studio';
    const rms=Math.sqrt(total/pcm.length);
    const pulse=Math.min(1,remote?endpointPeak*3.5:rms*8);
    const columns=[1,2,4,6,9,13,19,28,41,63];
    eqBars.forEach((bar,i)=>{
      const level=remote?Math.min(1,Math.max(0,pulse*2-i*.12)):bins[columns[i]]/255;
      bar.style.transform='scaleY('+Math.max(.12,level).toFixed(3)+')';
    });
    if(state.mode==='youtube' && studioSong.playing && !onlineMeterReported && endpointPeak>.003 && now-onlinePlayingSince>950){
      onlineMeterReported=true;note('recording_output video=JWxoRY7AFSw t='+studioSong.time.toFixed(2)+' windows_peak='+endpointPeak.toFixed(4));
    }
    if(nextAudioProof && !score.paused && ctx.state==='running' && rms>.003) {
      nextAudioProof=false;
      note('audio_output mode='+state.mode+' context='+ctx.state+' t='+score.currentTime.toFixed(2)+' rms='+rms.toFixed(4));
    }
  }
  setTimeout(()=>requestAnimationFrame(meter), minimized || document.hidden || state.running || score.paused && state.mode==='file' ? 350 : 40);
}
requestAnimationFrame(meter);

function readCue() {
  if(state.mode==='youtube')return Number.isFinite(state.youtubeCue)?state.youtubeCue:SONG_HOOK;
  return state.mode==='file' ? Number(state.fileCue)||0 : Number.isFinite(state.trailerCue)?state.trailerCue:HOOK;
}
function canPlayOnline() {return page==='media' && state.mode==='youtube' && state.music && !minimized && !state.running && !theater && !showStudio;}
function syncOnline() {
  if(!studioSong.ready || studioSong.failed)return;
  const play=canPlayOnline(), command={volume:state.volume};
  if(youtubeCommanded!==play || youtubePosition!==null)command.play=play;
  if(youtubePosition!==null){command.position=youtubePosition; youtubePosition=null;}
  studioSong.command(command);youtubeCommanded=play;
}
studioSong.on((kind,data)=>{
  if(state.mode!=='youtube')return;
  if(kind==='ready'){youtubeCommanded=null;if(youtubePosition===null)youtubePosition=readCue();syncOnline();note('recording_ready video=JWxoRY7AFSw');}
  else if(kind==='error'){
    note('recording_error video=JWxoRY7AFSw code='+data.code);
    notice('YouTube не открыл запись. Можно повторить подключение или открыть плеер Justice на Bandcamp.');
  } else if(kind==='gesture'){note('recording_needs_gesture');notice('Нажми Play в плеере YouTube для звука.');}
  else if(kind==='state'){
    if(data.playing && !onlinePlayingSince){onlinePlayingSince=performance.now();note('recording_playing video=JWxoRY7AFSw t='+studioSong.time.toFixed(2));}
    if(!data.playing)onlinePlayingSince=0;
    if(data.state===0 && canPlayOnline()){youtubePosition=readCue();syncOnline();}
  } else if(kind==='time'){
    const fraction=data.duration>0?data.time/data.duration:0;
    $('time').textContent=clock(data.time);$('seek').value=String(Math.round(fraction*1000));
    $('seek').style.setProperty('--played',Math.round(fraction*100)+'%');
  }
  radioUi();
});
function canPlayScore() {
  return state.music && !minimized && !state.running && !theater && !showStudio && (state.mode==='trailer'||state.mode==='file'&&state.hasMusic);
}
function radioUi() {
  const yt=state.mode==='youtube';
  const awaiting=state.mode==='file' && !state.hasMusic;
  $('radioKind').textContent = awaiting?'Добавить трек':yt?'Justice · YouTube':state.mode==='studio' ? 'Justice · Bandcamp' : state.mode==='file' ?
    (state.requestedRecording?'Justice':'Моя музыка') : 'Justice · Трейлер';
  $('trackTitle').textContent = state.mode==='file' && state.hasMusic && !state.requestedRecording ?
    (state.musicFile.replace(/\.[^.]+$/,'')||'Аудиофайл') : 'Flower in a Hurricane';
  $('sourceLabel').textContent = yt?'Justice – Topic · полная запись с YouTube · 3:45':state.mode==='studio' ? 'Полная запись в плеере исполнителя' : state.mode==='file' ?
    (state.hasMusic ? state.musicFile : 'Перетащи запись в окно или выбери её на диске.') : 'Flower in a Hurricane · версия из трейлера';
  const playing = yt?studioSong.playing:state.mode!=='studio' && !score.paused && !score.ended;
  $('musicToggle').classList.toggle('playing',playing);
  $('musicToggle').classList.toggle('web-player',state.mode==='studio');
  $('musicToggle').classList.toggle('awaiting',awaiting);
  if(awaiting){$('time').textContent='—';$('seek').value='0';$('seek').style.setProperty('--played','0%');}
  if(state.mode==='studio') { $('time').textContent='WEB';$('seek').value='0';$('seek').style.setProperty('--played','0%'); }
  $('musicToggle').setAttribute('aria-label',awaiting?'Подключить файл Flower in a Hurricane':state.mode==='studio' ? 'Открыть плеер Justice' : playing ? 'Пауза музыки' : 'Включить музыку');
  $('musicToggle').title=$('musicToggle').getAttribute('aria-label');
  $('volume').disabled=state.mode==='studio';
  $('seek').disabled=awaiting || state.mode==='studio' || (yt?!studioSong.ready:!Number.isFinite(score.duration));
  $('setCue').disabled=$('seek').disabled;
}
function updateScore() {
  if (!initialized) return;
  if (gain) gain.gain.setTargetAtTime(state.volume/100, ctx.currentTime,.035);
  if (state.mode==='youtube')syncOnline();
  if (canPlayScore() && score.readyState>=2) {
    graph().resume().catch(()=>{});
    score.play().catch(err => {
      if (err.name==='NotAllowedError') notice('Нажми кнопку воспроизведения, чтобы включить звук.');
    });
  } else if (!canPlayScore()) score.pause();
  radioUi();
}
async function loadScore(lead=0,force=false,position=null) {
  const key = state.mode==='file' ? 'file:'+state.musicFile+':'+state.hasMusic+':'+state.musicRevision : state.mode;
  if (!force && key===trackKey) {updateScore();return;}
  trackKey=key;
  const token=++trackToken;
  score.pause();
  score.onloadedmetadata=null; score.oncanplay=null;
  if(state.mode==='youtube') {
    showStudio=false;$('studio').hidden=true;$('studioFrame').replaceChildren();
    studioSong.mount();youtubeCommanded=null;onlineMeterReported=false;onlinePlayingSince=0;
    youtubePosition=position!==null?position:Math.max(0,readCue()-lead);
    syncOnline();radioUi();return;
  }
  studioSong.unmount();youtubeCommanded=null;youtubePosition=null;
  if (state.mode==='studio') {radioUi();return;}
  if (state.mode==='file' && !state.hasMusic) {
    score.removeAttribute('src');score.load();radioUi();return;
  }
  let source='media/launch-trailer.webm';
  if(state.mode==='file'){
    try {source=await localFiles.get('music',key);}
    catch(err){if(token===trackToken){notice(err.message);note('audio_file_error '+err.message);}return;}
  }
  if(token!==trackToken)return;
  const cue=position===null?Math.max(0,readCue()-lead):Math.max(0,position);
  let prepared=false;
  score.onloadedmetadata=()=>{
    if(token!==trackToken) return;
    if(state.mode==='file' && readCue()>=score.duration-.4)state.fileCue=0;
    score.currentTime=cue>=score.duration-.4?0:cue;
    prepared=true;
    note('music_loaded mode='+state.mode+' duration='+score.duration.toFixed(2)+' start='+score.currentTime.toFixed(2));
    updateScore();
  };
  score.oncanplay=()=>{if(token===trackToken && prepared) updateScore();};
  nextAudioProof=true;
  score.src=source;score.load(); radioUi();
}
score.addEventListener('playing',()=>{nextAudioProof=true;radioUi();});
score.addEventListener('pause',radioUi);
score.addEventListener('ended',()=>{if(canPlayScore()){score.currentTime=Math.min(readCue(),Math.max(0,score.duration-.2));updateScore();}});
score.addEventListener('timeupdate',()=>{
  if(state.mode==='youtube')return;
  const fraction=Number.isFinite(score.duration)&&score.duration>0?score.currentTime/score.duration:0;
  $('time').textContent=state.mode==='studio'?'LIVE':clock(score.currentTime);
  $('seek').value=String(Math.round(fraction*1000));$('seek').style.setProperty('--played',Math.round(fraction*100)+'%');
});
score.addEventListener('error',()=>{
  if(!score.hasAttribute('src') || state.mode==='studio' || state.mode==='youtube')return;
  note('audio_error code='+(score.error?.code||0)+' mode='+state.mode);
  notice('Аудиодорожка не открылась. Доступны плеер Justice и выбор своего файла.');
  radioUi();
});
function toggleMusic() {
  sound('tap');
  if(state.mode==='file' && !state.hasMusic){send('pickSong');return;}
  if (state.mode==='studio') {openStudio();return;}
  if (state.mode==='youtube') {
    if(studioSong.failed){retrySong();return;}
    const wanted=!studioSong.playing;prefs({music:wanted});youtubeCommanded=null;syncOnline();radioUi();return;
  }
  const wants=score.paused;
  prefs({music:wants});
  if(wants)graph().resume().catch(()=>{});
  updateScore();
}
function openStudio() {
  if(page!=='media')navigate('media');
  if(theater)closeTheater();
  if(state.mode!=='studio')previousMusic={mode:state.mode,enabled:state.music,position:state.mode==='youtube'?studioSong.time:Number.isFinite(score.currentTime)?score.currentTime:readCue()};
  studioSong.unmount();
  showStudio=true;
  prefs({mode:'studio',music:true});
  score.pause();trackKey='studio';
  $('studio').hidden=false;
  if(!$('studioFrame').firstChild) {
    const frame=document.createElement('iframe');
    frame.title='Justice — Flower in a Hurricane на Bandcamp';
    frame.allow='autoplay; encrypted-media';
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
  const previous=previousMusic || {mode:'file',enabled:true,position:Number(state.fileCue)||0};
  previousMusic=null;
  if(state.mode==='studio')prefs({mode:previous.mode,music:resume===null?previous.enabled:resume});
  loadScore(0,true,previous.position);
}

function setMotion() {
  clearTimeout(slideTimer);
  const progress = document.querySelector('.scene-card.chosen i');
  for (const bar of all('.scene-card i')) {
    bar.getAnimations().forEach(animation => animation.cancel());
    bar.style.transform = 'scaleX(0)';
  }
  document.body.classList.toggle('still',!state.live);
  const background = page !== 'heroes' && state.hasBackground ? 'custom' : state.backdrop;
  document.body.dataset.backdrop = background;
  const animate = state.live && !introActive && !minimized && !state.running && !theater && ['heroes','home'].includes(page);
  if(foreground) {
    if(animate && ['cinema','custom'].includes(background)) foreground.play().catch(()=>{});
    else foreground.pause();
  }
  if (!['cinema','custom'].includes(background) && animate && state.auto && page === 'home' && !introActive) {
    if (!matchMedia('(prefers-reduced-motion: reduce)').matches)
      progress?.animate([{transform:'scaleX(0)'},{transform:'scaleX(1)'}], {duration:18000, fill:'forwards'});
    slideTimer = setTimeout(() => showScene(order[(order.indexOf(scene)+1)%order.length], 'auto'), 18000);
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
  $('posterName').textContent=characters[hero].poster;
  $('sceneTitle').textContent=characters[scene].title;
  $('homeBio').textContent=characters[scene].line||'';
  all('[data-scene-to]').forEach(el=>{
    const picked=el.dataset.sceneTo===scene;
    el.classList.toggle('chosen',picked); el.setAttribute('aria-pressed',String(picked));
  });
  all('[data-cast]').forEach(el=>{el.classList.toggle('chosen',el.dataset.cast===hero);el.setAttribute('aria-pressed',String(el.dataset.cast===hero));});
  $('castIndex').textContent=String(castOrder.indexOf(hero)+1).padStart(2,'0')+' / 08';
  $('bioName').textContent=characters[hero].title;
  $('bioText').textContent=characters[hero].bio;
}
// Only decode a full portrait for the current character and immediate neighbours.
// The thumbnail strip has its own small assets and never waits on these jobs.
const portraitCache=new Map();
let prefetchTicket=0;
function getPortrait(id) {
  let task=portraitCache.get(id);
  if(task)return task;
  const img=new Image();img.decoding='async';img.alt='';img.className='figure';
  img.src='cast/'+id+'.png';
  task=img.decode().then(()=>img,()=>{portraitCache.delete(id);return null});
  portraitCache.set(id,task);
  return task;
}
function primeNeighbours(id) {
  const token=++prefetchTicket;
  if(minimized||state.running||!['heroes','home'].includes(page))return;
  const list=page==='heroes'?castOrder:order;
  const pos=list.indexOf(id);
  if(pos<0)return;
  const neighbours=[list[(pos+1)%list.length],list[(pos+list.length-1)%list.length]];
  for(const name of portraitCache.keys())if(name!==id&&!neighbours.includes(name))portraitCache.delete(name);
  const warm=()=>requestIdleCallback(async()=>{
    if(token!==prefetchTicket||minimized||state.running||!neighbours.length||!['heroes','home'].includes(page))return;
    await getPortrait(neighbours.shift());
    if(neighbours.length)setTimeout(warm,100);
  },{timeout:1000});
  setTimeout(warm,100);
}
async function prepareFigure(id) {
  if(id===portraitId)return ()=>primeNeighbours(id);
  const next=await getPortrait(id);
  if(!next)return ()=>{note('portrait_decode_error '+id);};
  return ()=>{
    const old=frontFigure;
    if(old===next)return;
    old.classList.remove('visible');
    const stack=old.parentNode;
    if(!next.isConnected)stack.append(next);
    next.classList.add('visible');frontFigure=next;portraitId=id;
    for(const node of [...stack.children])if(node!==old && node!==next)node.remove();
    setTimeout(()=>{if(old!==frontFigure)old.remove()},310);
    primeNeighbours(id);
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
  const assetKey=state.background+':'+state.backgroundRevision;
  const key=custom?'custom:'+assetKey+':'+id:state.backdrop+':'+id;
  if(sceneKey===key) {if(displayedKey===key)commitText();setMotion();return;}
  sceneKey=key;
  const token=++sceneToken;
  // Labels and selected state must follow the click even on a cold disk.
  commitText();
  const figure=prepareFigure(id);
  const commit=async()=>{
    const display=await figure;
    if(token!==sceneToken)return false;
    display();displayedKey=key;return true;
  };
  const old=foreground;
  if(!custom && state.backdrop !== 'cinema'){
    screen.forEach(video => {
      video.pause();
      video.onloadeddata = video.onended = video.onerror = null;
      video.classList.remove('front');
      if (video.hasAttribute('src')) {
        video.removeAttribute('src');
        video.load();
      }
    });
    foreground = null;
    if(await commit())setMotion();
    return;
  }
  const poster=$('poster');
  const isImage=custom && /\.(png|jpe?g|webp|bmp)$/i.test(state.background);
  let customUrl=null;
  if(custom){
    try{customUrl=await localFiles.get('background',assetKey);}
    catch(err){if(token===sceneToken){notice(err.message);note('video_file_error '+err.message);}return;}
    if(token!==sceneToken)return;
  }
  if (!old || isImage) poster.src=isImage?customUrl:'media/'+id+'.jpg';
  if(isImage) {
    screen.forEach(v=>{v.pause();v.classList.remove('front');});foreground=null;
    if(await commit())setMotion();
    return;
  }
  const next=old===screen[0]?screen[1]:screen[0];
  next.onloadeddata=null; next.onended=null; next.onerror=null;
  next.pause();next.classList.remove('front');next.muted=true;
  next.src=custom?customUrl:'media/'+id+'.webm';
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
    poster.src='media/'+id+'.jpg';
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
  if(next===page)return;
  const previous = page;
  if(page==='builds' && next!=='builds')commitFields();
  if(next!=='media' && (state.mode==='youtube'||state.mode==='studio')){
    stopStudio();studioSong.unmount();previousMusic=null;
    prefs({mode:'file'});loadScore(0,true);
  }
  page=next;document.body.dataset.page=page;
  if(next!=='heroes' && next!=='home')++prefetchTicket;
  journal.toggle(page === 'console');
  refreshSceneLabels();
  for(const id of pageNames){
    $(id).hidden=id!==page;
    $(id).classList.toggle('current',id===page);
  }
  closeProfiles();
  setMotion();
  all('.nav-item').forEach(b=>{const on=b.dataset.pageTo===page;b.classList.toggle('active',on);b.setAttribute('aria-current',on?'page':'false');});
  if(page==='heroes')showScene(hero);
  else if(page==='home')showScene(scene,'page');
  if(page==='builds')fillFields(true);
  if(page==='graphics')renderGraphics();
  if(page==='controls')renderKeys(state.profiles[state.active]);
  if(page==='service')servicePage.open();
  if (previous !== next) {
    motionFx.enter($(page));
    sound('scene');
  }
}
let fieldSignature='';
function fillFields(force=false) {
  const p=state.profiles[state.active];if(!p || p.managed)return;
  const s=JSON.stringify([state.active,p.exe,p.work,p.args]);
  if(force || s!==fieldSignature) {
    $('exe').value=p.exe||'';$('work').value=p.work||'';$('args').value=p.args||'';fieldSignature=s;
  }
}
function commitFields(force=false) {
  const p=state.profiles[state.active];if(!p || p.managed)return;
  const next={exe:$('exe').value.trim(),work:$('work').value.trim(),args:$('args').value.trim()};
  if(force || p.exe!==next.exe || p.work!==next.work || p.args!==next.args)send('saveProfile',next);
}
function renderSettings() {
  if (!state.running) launchStatus = '';
  if (state.warming) launchStatus='Подготовка шейдеров';
  document.body.classList.toggle('in-game',state.running);
  if(state.running){++prefetchTicket;portraitCache.clear()}
  $('effects').checked = state.effects;
  $('hwMenu').checked = !!state.hardwareMenu;
  motionFx.enable(state.effects);
  $('launcherVersion').textContent = 'V2  /  ' + state.version;
  showProfile(state.profiles[state.active]);
  $('motion').checked=state.live;$('autoScene').checked=state.auto;$('introToggle').checked=state.intro;$('sfx').checked=state.sound;
  $('volume').value=String(state.volume);$('volumeText').textContent=state.volume+'%';
  $('bgLabel').textContent=state.hasBackground?state.background:'';
  $('resetBg').hidden = !state.hasBackground;
  const background = state.hasBackground ? 'custom' : state.backdrop;
  for(const button of all('[data-bg]'))button.setAttribute('aria-pressed',String(button.dataset.bg===background));
  $('volume').style.setProperty('--played',state.volume+'%');
  fillFields();
}
function playBuild() {
  if(state.running || theater)return;
  if (page === 'builds') commitFields();
  if (editingGraphics) {
    if (Object.keys(editingGraphics).some(key => editingGraphics[key] !== state.profiles[state.active].options[key])) {
      navigate('graphics');
      notice('Примени изменения графики или верни исходные настройки.');
      return;
    }
    editingGraphics = null;
  }
  const p=state.profiles[state.active];
  if(!p?.ready){navigate('builds');return;}
  if(!state.corePresent){navigate('service');notice('Установи обязательные компоненты для первого запуска.');return;}
  sound('impact');
  send('play');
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
  if (!introActive) return;
  introActive = false;
  clearTimeout(introWatchdog);
  const el = $('intro');
  const film = $('introFilm');
  film.onended = film.onerror = film.onplaying = film.onwaiting = null;
  film.pause();
  if (reason === 'skip' && canPlayScore() && Number.isFinite(score.duration)) {
    score.currentTime = Math.min(readCue(), score.duration - .2);
  }
  el.classList.add('leaving');
  document.body.classList.remove('revealing');
  if (reason !== 'skip') document.body.classList.add('arrive');
  if (reason !== 'skip') motionFx.enter($(page));
  setMotion();
  updateScore();
  note('menu_reveal ' + reason + ' video=' + film.currentTime.toFixed(2) + ' score=' + score.currentTime.toFixed(2));
  setTimeout(() => {
    if (introActive) return;
    el.hidden = true;
    el.classList.remove('leaving','fallback');
    document.body.classList.remove('arrive');
  }, 1180);
}

function beginIntro() {
  const ticket = ++introTicket;
  clearTimeout(introWatchdog);
  clearTimeout(slideTimer);
  introActive = true;
  document.body.classList.remove('arrive');
  document.body.classList.add('revealing');
  const el = $('intro');
  el.hidden = false;
  el.classList.remove('leaving','fallback');
  const film = $('introFilm');
  film.pause();
  film.currentTime = 0;
  let started = false;
  function fallback() {
    if (!introActive || ticket !== introTicket || el.classList.contains('fallback')) return;
    clearTimeout(introWatchdog);
    film.pause();
    updateScore();
    el.classList.add('fallback');
    note('intro_video_unavailable code=' + (film.error?.code || 0));
    introWatchdog = setTimeout(() => reveal('fallback'), 3200);
  }
  function start() {
    if (started || !introActive || ticket !== introTicket) return;
    started = true;
    clearTimeout(introWatchdog);
    film.onwaiting = () => {
      if (introActive && ticket === introTicket && canPlayScore()) score.pause();
    };
    film.onplaying = () => {
      if (!introActive || ticket !== introTicket) return;
      if (canPlayScore() && Number.isFinite(score.duration)) {
        const target = Math.max(0,readCue() - PREROLL) + film.currentTime;
        if (target < score.duration && Math.abs(score.currentTime - target) > .16) score.currentTime = target;
        updateScore();
      }
      note('intro_video ' + film.videoWidth + 'x' + film.videoHeight);
    };
    film.onended = () => reveal('film');
    film.onerror = fallback;
    film.play().catch(fallback);
    sound('intro');
    introWatchdog = setTimeout(() => reveal('timeout'), 11600);
  }
  if (canPlayScore()) {
    score.addEventListener('playing', start, {once:true});
    introWatchdog = setTimeout(start, 900);
  }
  loadScore(Math.min(PREROLL, readCue()), true);
  if (!canPlayScore()) start();
}
function activateBoot() {
  if(state.music || state.sound)graph().resume().catch(()=>{});
  setupProfiles();
  motionFx.init();
  document.body.dataset.backdrop = state.hasBackground ? 'custom' : state.backdrop;
  refreshSceneLabels();showScene(state.scene,'boot');renderSettings();
  if(state.mode==='studio')openStudio();
  if(state.intro)beginIntro();
  else {introActive=false;$('intro').hidden=true;loadScore(0,true);setMotion();}
}
function applyState(msg) {
  const wasReady=initialized,beforeRunning=state.running,beforeBackdrop=state.backdrop, bg=state.background, valid=state.hasBackground,revision=state.backgroundRevision;
  state={...state,...msg};
  all('[data-controls]').forEach(button=>button.setAttribute('aria-pressed',String(button.dataset.controls===state.controls)));
  initialized=true;
  if(!wasReady){activateBoot();return;}
  if(beforeBackdrop!==state.backdrop || bg!==state.background || valid!==state.hasBackground || revision!==state.backgroundRevision){sceneKey='';showScene(page==='heroes'?hero:scene,'source');}
  if(state.mode!=='studio' && showStudio)stopStudio();
  renderSettings();loadScore();
  if (page==='service')servicePage.open();
  if(beforeRunning!==state.running || beforeBackdrop!==state.backdrop || revision!==state.backgroundRevision)setMotion();
  if(!beforeRunning && state.running && showStudio)stopStudio();
}
window.chrome.webview.addEventListener('message',e=>{
  const m=e.data;
  if(m.type==='state')applyState(m);
  else if(m.type==='preparing'){
    for (const id of ['play','miniPlay','playProfile'])$(id).disabled=m.active;
    for (const id of ['playText','miniPlayText'])$(id).textContent=m.active?'Проверяю…':'Играть';
  }
  else if(m.type?.startsWith('kit'))servicePage.receive(m);
  else if(m.type==='consoleLines')journal.receive(m);
  else if(m.type==='launchStatus' && state.running) {
    launchStatus=m.status;
    $('playText').textContent=launchStatus;
    $('homeStatus').textContent=launchStatus==='Игра запущена'?'В игре':'Запуск';
    $('miniPlayText').textContent=launchStatus;
  }
  else if(m.type==='notice')notice(m.text);
  else if(m.type==='outputMeter')endpointPeak=Number(m.peak)||0;
  else if(m.type==='window'){
    minimized=m.minimized;
    document.body.classList.toggle('minimized', minimized);
    if (minimized && introActive) reveal('skip');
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
  if(state.sound && e.target.closest('button')){if(!ctx||ctx.state!=='running')graph().resume().catch(()=>{});sound('tap');}
});
all('[data-page-to]').forEach(b=>b.addEventListener('click',()=>navigate(b.dataset.pageTo)));
all('[data-controls]').forEach(button=>button.addEventListener('click',()=>{
  prefs({controls:button.dataset.controls});
  all('[data-controls]').forEach(item=>item.setAttribute('aria-pressed',String(item===button)));
  notice('Управление сохранено. Применится при следующем запуске.');
}));
all('[data-scene-to]').forEach(b=>b.addEventListener('click',()=>selectScene(b.dataset.sceneTo)));
all('[data-step]').forEach(b=>b.addEventListener('click',()=>stepScene(Number(b.dataset.step))));
all('[data-hero]').forEach(b=>b.addEventListener('click',()=>selectScene(b.dataset.hero)));
all('.trailer-open').forEach(b=>b.addEventListener('click',openTheater));
$('play').onclick=playBuild;$('heroNext').onclick=()=>stepScene(1);
$('miniPlay').onclick=playBuild;
$('winMin').onclick=()=>send('min');$('winMax').onclick=()=>send('max');$('winClose').onclick=()=>send('close');
$('buildForm').onsubmit=e=>{e.preventDefault();commitFields(true);};
for(const id of ['pickExe','pickWork'])$(id).onclick=()=>{commitFields();send(id);};
$('folder').onclick=()=>{commitFields();send('openFolder');};$('log').onclick=()=>send('log');
$('pickBg').onclick=()=>send('pickBackground');$('resetBg').onclick=()=>send('resetBackground');
for (const button of all('[data-bg]:not(#pickBg)')) {
  button.onclick = () => {
    prefs({backdrop:button.dataset.bg});
    if (state.hasBackground) send('resetBackground');
    else showScene(scene, 'source');
    renderSettings();
    setMotion();
  };
}
$('youtubeClose').onclick=()=>{studioSong.unmount();prefs({mode:'file',music:false});loadScore(0,true);};
$('pickMusic').onclick=()=>send('pickMusic');
$('replayIntro').onclick=()=>{navigate('home');beginIntro();};
$('volume').oninput=()=>{
  state.volume=Number($('volume').value);
  $('volumeText').textContent=state.volume+'%';
  $('volume').style.setProperty('--played',state.volume+'%');
  if(gain)gain.gain.setTargetAtTime(state.volume/100,ctx.currentTime,.03);
  if(state.mode==='youtube')studioSong.command({volume:state.volume});
};
$('volume').onchange=()=>prefs({volume:state.volume});
$('setCue').onclick=()=>{
  if(state.mode==='youtube'){prefs({youtubeCue:studioSong.time});notice('Точка входа сохранена · '+clock(studioSong.time));return;}
  if(!Number.isFinite(score.duration))return;
  const key=state.mode==='file'?'fileCue':'trailerCue';prefs({[key]:score.currentTime});notice('Точка входа сохранена · '+clock(score.currentTime));
};
$('seek').oninput=()=>{const f=Number($('seek').value)/1000;if(state.mode==='youtube')studioSong.command({position:studioSong.duration*f});else if(Number.isFinite(score.duration))score.currentTime=score.duration*f;};
$('motion').onchange=()=>{prefs({live:$('motion').checked});setMotion();};
$('effects').onchange=()=>{prefs({effects:$('effects').checked});motionFx.enable(state.effects);};
$('hwMenu').onchange=()=>{prefs({hardwareMenu:$('hwMenu').checked});notice('Режим меню изменится после перезапуска Prime. Графика игры останется прежней.');};
$('autoScene').onchange=()=>{prefs({auto:$('autoScene').checked});setMotion();};
$('introToggle').onchange=()=>prefs({intro:$('introToggle').checked});
$('sfx').onchange=()=>{prefs({sound:$('sfx').checked});if(state.sound)sound('scene');};
function useYoutube(){if(page!=='media')navigate('media');stopStudio();prefs({mode:'youtube',music:true});loadScore(0,true);}
function retrySong(){studioSong.unmount();useYoutube();}
$('youtubeOpen').onclick=useYoutube;$('retrySong').onclick=retrySong;$('songAlternate').onclick=openStudio;
$('openYoutubeSite').onclick=()=>send('official',{site:'youtube'});
$('restoreHook').onclick=()=>{
  prefs({youtubeCue:SONG_HOOK,fileCue:SONG_HOOK});
  if(state.mode==='file'&&state.hasMusic || state.mode==='youtube')loadScore(0,true);
  notice('Начало припева · 1:05');
};
$('musicToggle').onclick=toggleMusic;$('studioOpen').onclick=openStudio;$('coverButton').onclick=()=>send('pickSong');
$('musicFolder').onclick=()=>send('musicFolder');
$('studioClose').onclick=()=>closeStudio();
$('trailerMix').onclick=()=>{stopStudio();prefs({mode:'trailer',music:true});loadScore(0,true);};
$('theaterClose').onclick=closeTheater;$('introSkip').onclick=()=>reveal('skip');
$('artistSite').onclick=()=>send('official',{site:'bandcamp'});$('originVideo').onclick=()=>send('official',{site:'rockstar'});
$('photo').onclick=()=>send('photo');
let dropDepth=0;
function fileDrag(e){return Array.from(e.dataTransfer?.types||[]).includes('Files');}
document.addEventListener('dragenter',e=>{if(fileDrag(e)){e.preventDefault();dropDepth++;$('dropHint').hidden=false;}});
document.addEventListener('dragover',e=>{if(fileDrag(e)){e.preventDefault();e.dataTransfer.dropEffect='copy';}});
document.addEventListener('dragleave',e=>{if(fileDrag(e)){dropDepth=Math.max(0,dropDepth-1);if(!dropDepth)$('dropHint').hidden=true;}});
document.addEventListener('drop',e=>{
  e.preventDefault();dropDepth=0;$('dropHint').hidden=true;
  const file=e.dataTransfer?.files?.[0];
  if(!file)return;
  if(!/\.(mp3|wav|m4a|aac|ogg|opus|flac|mp4|webm)$/i.test(file.name)){notice('Перетащи аудиофайл или видео со звуковой дорожкой.');return;}
  if(typeof window.chrome.webview.postMessageWithAdditionalObjects==='function')
    window.chrome.webview.postMessageWithAdditionalObjects({type:'dropMusic'},[file]);
  else send('pickSong');
});
document.addEventListener('keydown',e=>{
  if ($('supportBox').open) return;
  if ($('keyDialog').open) return;
  if(e.key==='F12'){e.preventDefault();send('photo');return;}
  if(introActive && ['Escape','Enter',' '].includes(e.key)){e.preventDefault();reveal('skip');return;}
  if(introActive && e.key==='Tab'){e.preventDefault();$('introSkip').focus();return;}
  if(e.key==='Escape'){
    if(!$('profileMenu').hidden){closeProfiles();$('profilePicker').focus();e.preventDefault();return;}
    if(theater)closeTheater();else if(showStudio)closeStudio();else navigate('home');e.preventDefault();return;
  }
  if(theater || introActive || showStudio || e.target.matches('input,textarea,select') || e.repeat)return;
  if((page==='home'||page==='heroes') && ['ArrowRight','ArrowLeft'].includes(e.key)){
    e.preventDefault();stepScene(e.key==='ArrowRight'?1:-1);
  }
  if(e.key==='Enter' && page==='home' && !e.target.closest('button')){e.preventDefault();playBuild();}
});
send('ready');
