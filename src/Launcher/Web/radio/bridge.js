'use strict';
const parentOrigin='https://projectvi.local', id='JWxoRY7AFSw';
let player,ready=false,expected={play:false,position:65.28,volume:30}, timer=0;
const status=(kind,values={})=>parent.postMessage({channel:'projectvi-recording',kind,...values},parentOrigin);
function snapshot(kind='position'){
  if(!ready)return;
  try{status(kind,{time:player.getCurrentTime(),duration:player.getDuration(),state:player.getPlayerState(),video:player.getVideoData().video_id});}
  catch{}
}
function apply(command){
  if(command.volume!==undefined)expected.volume=Math.max(0,Math.min(100,command.volume));
  if(command.position!==undefined)expected.position=Math.max(0,Math.min(224,command.position));
  if(command.play!==undefined)expected.play=!!command.play;
  if(!ready)return;
  player.setVolume(expected.volume);
  if(command.position!==undefined)player.seekTo(expected.position,true);
  if(command.play===true){player.unMute();player.playVideo();}
  else if(command.play===false)player.pauseVideo();
}
window.addEventListener('message',e=>{
  if(e.origin!==parentOrigin||e.source!==parent||e.data?.channel!=='projectvi-command')return;
  apply(e.data);
});
window.onYouTubeIframeAPIReady=()=>{
  player=new YT.Player('track',{
    width:'100%',height:'100%',videoId:id,host:'https://www.youtube.com',
    playerVars:{enablejsapi:1,origin:location.origin,playsinline:1,controls:1,rel:0,autoplay:0},
    events:{
      onReady(){
        ready=true;player.setVolume(expected.volume);
        status('ready');clearInterval(timer);timer=setInterval(()=>snapshot(),160);
      },
      onStateChange(){snapshot('state');},
      onAutoplayBlocked(){status('gesture');},
      onError(e){status('error',{code:e.data});}
    }
  });
};
const api=document.createElement('script');api.src='https://www.youtube.com/iframe_api';
api.onerror=()=>status('error',{code:'network'});document.head.append(api);
