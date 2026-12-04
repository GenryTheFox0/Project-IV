'use strict';
// Handles originate only from the native file picker, a dropped file, or the saved selection.
const localFiles=(()=>{
  const cache=new Map(), pending=new Map();
  let serial=0;
  function get(kind,key) {
    const previous=cache.get(kind);
    if(previous?.key===key)return previous.promise;
    if(previous)previous.promise.then(url=>URL.revokeObjectURL(url)).catch(()=>{});
    const request=++serial;
    const promise=new Promise((resolve,reject)=>{
      const timeout=setTimeout(()=>{pending.delete(request);reject(Error('Windows не ответила при чтении файла.'));},10000);
      pending.set(request,{resolve,reject,timeout});
      window.chrome.webview.postMessage({type:'localMedia',kind,request});
    });
    cache.set(kind,{key,promise});
    promise.catch(()=>{if(cache.get(kind)?.promise===promise)cache.delete(kind);});
    return promise;
  }
  window.chrome.webview.addEventListener('message',async e=>{
    if(e.data.type!=='localMedia')return;
    const job=pending.get(e.data.request);if(!job)return;
    pending.delete(e.data.request);clearTimeout(job.timeout);
    try{
      if(e.data.error)throw Error(e.data.error);
      const handle=e.additionalObjects?.[0];
      if(!handle || handle.kind!=='file')throw Error('Windows не передала выбранный файл.');
      const file=await handle.getFile();job.resolve(URL.createObjectURL(file));
    }catch(err){job.reject(err);}
  });
  return {get};
})();
