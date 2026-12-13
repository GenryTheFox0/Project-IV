'use strict';
// Keep the third-party player isolated from the native launcher's message bridge.
const studioSong=(()=>{
  const origin='https://radio.projectvi.local', id='JWxoRY7AFSw';
  let frame=null, watchdog=0, last=0, time=0, duration=225, playing=false, ready=false, failed=false;
  const listeners=new Set();
  const emit=(kind,detail={})=>{for(const f of listeners)f(kind,detail);};
  function mount(){
    if(frame)return;
    failed=false;ready=false;playing=false;time=0;last=0;
    document.body.classList.add('youtube-on');
    document.getElementById('youtubeDock').hidden=false;
    document.getElementById('songError').hidden=true;
    frame=document.createElement('iframe');frame.title='Flower In A Hurricane — Justice – Topic';
    frame.allow='autoplay; encrypted-media; fullscreen; picture-in-picture';
    frame.referrerPolicy='strict-origin-when-cross-origin';frame.src=origin+'/player.html';
    document.getElementById('youtubeMount').replaceChildren(frame);
    watchdog=setTimeout(()=>{if(!ready)error('network');},17500);
  }
  function unmount(){
    clearTimeout(watchdog);if(frame)frame.remove();frame=null;playing=false;ready=false;failed=false;last=0;
    document.body.classList.remove('youtube-on');document.getElementById('youtubeDock').hidden=true;
  }
  function command(values){if(frame)frame.contentWindow.postMessage({channel:'projectvi-command',...values},origin);}
  function error(code){
    clearTimeout(watchdog);failed=true;playing=false;
    const feedback=document.getElementById('songError');
    document.getElementById('songErrorText').textContent=code==='network'?'Сервис не ответил.':('Код плеера '+code+'.');
    feedback.hidden=false;emit('error',{code});
  }
  window.addEventListener('message',event=>{
    if(!frame || event.source!==frame.contentWindow || event.origin!==origin || event.data?.channel!=='projectvi-recording')return;
    const m=event.data;
    if(m.kind==='ready'){clearTimeout(watchdog);ready=true;failed=false;document.getElementById('songError').hidden=true;emit('ready');}
    else if(m.kind==='error')error(m.code);
    else if(m.kind==='gesture')emit('gesture');
    else if(m.kind==='state'||m.kind==='position'){
      if(m.video && m.video!==id)return;
      const was=playing;time=Number(m.time)||0;last=performance.now();duration=Number(m.duration)||duration;playing=m.state===1;
      if(was!==playing || m.kind==='state')emit('state',{playing,state:m.state});
      emit('time',{time,duration,playing});
    }
  });
  return {mount,unmount,command,on(fn){listeners.add(fn);},get ready(){return ready;},get failed(){return failed;},
    get playing(){return playing;},get duration(){return duration;},get time(){return time+(playing&&last?Math.min(.45,(performance.now()-last)/1000):0);}};
})();
