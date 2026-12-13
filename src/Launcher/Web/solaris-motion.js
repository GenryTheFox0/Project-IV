'use strict';

// Adapted from GenryTheFox's Project Solaris launcher: Anim.Enter / OpenPanel,
// MainWindow's tab indicator and the seeded rings and streaks in FxLayer.
const motionFx = (() => {
  const rail = document.querySelector('.rail');
  const marker = document.getElementById('navGlow');
  const lights = document.getElementById('lights');
  const cubicOut = 'cubic-bezier(.215,.61,.355,1)';
  const running = new Set();
  let enabled = true;

  function tween(node, frames, duration, delay, easing = cubicOut) {
    const animation = node.animate(frames, {duration, delay, easing, fill:'backwards'});
    running.add(animation);
    animation.onfinish = animation.oncancel = () => running.delete(animation);
  }

  function slideIn(node, delay, x = 64) {
    tween(node, [
      {opacity:.55, translate:Math.min(x,15) + 'px 0'},
      {opacity:1, translate:'0 0'}
    ], 195, Math.min(42,delay));
  }

  function openPanel(node, delay) {
    tween(node,[{opacity:.74,translate:'0 6px'},{opacity:1,translate:'0 0'}],170,Math.min(delay,32));
  }

  function moveMarker(animate) {
    const button = rail.querySelector('.nav-item.active');
    if (!button) return;
    const origin = marker.getBoundingClientRect();
    const target = button.getBoundingClientRect();
    const offset = target.top - rail.getBoundingClientRect().top;
    marker.style.top = offset + 'px';
    marker.style.height = target.height + 'px';
    if (animate && enabled && origin.height > 0) {
      tween(marker, [{translate:'0 ' + (origin.top - target.top) + 'px'}, {translate:'0 0'}],
        300, 0, 'cubic-bezier(.25,.85,.25,1.12)');
    }
  }

  function enter(target) {
    for (const animation of running) animation.cancel();
    moveMarker(true);
    if (!enabled) return;
    const panels = target.querySelectorAll('.panel:not([hidden]), .profile-tabs');
    const elements = target.querySelectorAll('.heading, .home-left > *, .scene-caption, .bio > *, .control-modes > button');
    for (let i=0; i<elements.length; i++) slideIn(elements[i], 60 + i * 55, target.id === 'home' ? 42 : 64);
    for (let i=0; i<panels.length; i++) openPanel(panels[i], 110 + i * 55);
    if(target.id==='heroes'||target.id==='home')slideIn(document.querySelector('.scene-deck')??rail,0,9);
  }

  function makeLights() {
    let seed = 606;
    function between(min,max) {
      seed = (seed * 16807) % 2147483647;
      return min + seed / 2147483647 * (max - min);
    }
    for (let i=0; i<14; i++) {
      const ring = document.createElement('i');
      ring.className = 'light-ring';
      const size = between(7,20);
      ring.style.left = between(6,96) + '%';
      ring.style.width = size + 'px';
      ring.style.setProperty('--rise', between(22,40)+'s');
      ring.style.setProperty('--delay', -between(0,30)+'s');
      ring.style.setProperty('--turn', between(.9,1.6)+'s');
      ring.style.setProperty('--sway', between(20,60)+'px');
      ring.style.setProperty('--peak', between(.13,.33));
      lights.append(ring);
    }
    for (let i=0; i<4; i++) {
      const stripe = document.createElement('i');
      stripe.className = 'light-streak';
      stripe.style.top = between(14,86)+'%';
      stripe.style.width = between(13,28)+'%';
      stripe.style.animationDuration = between(7,13)+'s';
      stripe.style.animationDelay = (i*2.7 + between(.5,2))+'s';
      lights.append(stripe);
    }
  }

  function enable(value) {
    enabled = value;
    document.body.classList.toggle('quiet', !value);
    if (!value) {
      for (const animation of running) animation.cancel();
    }
  }

  function init() {
    makeLights();
    moveMarker(false);
    new ResizeObserver(() => moveMarker(false)).observe(rail);
    window.addEventListener('resize', () => moveMarker(false));
    document.fonts.ready.then(() => moveMarker(false));
  }
  return {init, enable, enter};
})();
