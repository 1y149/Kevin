(() => {
  'use strict';
  const $ = s => document.querySelector(s);
  const params = new URLSearchParams(location.search);
  const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;
  const host = window.chrome?.webview;
  const voiceLines = window.PROLOGUE_VOICE_LINES;
  if(!Array.isArray(voiceLines)||voiceLines.length!==5)throw Error('Missing narration manifest');
  let voiceIndex=-1,voiceBlocked=false,voiceFault=null;
  const voices=voiceLines.map(line=>{const clip=new Audio('资源/口播/'+line.file);clip.preload='auto';clip.volume=.9;clip.playbackRate=1;clip.addEventListener('error',()=>{voiceFault=line.file;$('#key-feedback').textContent='口播加载失败 / AUDIO ERROR';console.error('Narration asset failed: '+line.file);});return clip;});
  const chapterTimes=[0,Math.max(3.6,voiceLines[1].duration+1)];
  chapterTimes.push(chapterTimes[1]+Math.max(3.7,voiceLines[2].duration+1));
  const closingTime=chapterTimes[2]+Math.max(2.8,voiceLines[3].duration+1);
  const model = { reveal: 0, rotation: 0, morph: 0, gather: 0, progress: .07, energy: 0, pulse: 0 };
  let running = false, finished = false, entering = false, audio, enabled = true, launchTimer, main, intro;
  const canvas = $('#field'), ctx = canvas.getContext('2d');
  const dpr = Math.min(devicePixelRatio, 2);
  canvas.width = 1440 * dpr; canvas.height = 900 * dpr;
  ctx.scale(dpr, dpr);
  function fit() { $('#stage').style.transform = `translate(-50%,-50%) scale(${Math.min(innerWidth / 1440, innerHeight / 900)})`; }
  addEventListener('resize', fit); fit();
  function clock() { $('#clock').textContent = new Date().toLocaleTimeString('en-GB', { hour12: false }) + ' / LOCAL'; }
  clock(); setInterval(clock, 1000);
  function message(action) { if (host) host.postMessage(action); }
  function stopNarration(){for(const clip of voices){clip.pause();clip.currentTime=0;}}
  function narrate(index){
    stopNarration();voiceIndex=index;
    if(!enabled)return;
    voiceBlocked=false;
    voices[index].play().catch(error=>{
      if(error.name==='AbortError')return;
      if(error.name==='NotAllowedError'){voiceBlocked=true;$('#key-feedback').textContent='点击或按键开启声音';return;}
      voiceFault=voiceLines[index].file;$('#key-feedback').textContent='口播播放失败 / AUDIO ERROR';console.error(error);
    });
  }
  function soundToggle(force) {
    enabled = force === undefined ? !enabled : force;
    $('#sound').setAttribute('aria-pressed', String(enabled)); $('#sound span').textContent = enabled ? '开' : '关';
    if (enabled) { audio ??= new AudioContext(); audio.resume(); tone(330, .12, .025);if(voiceIndex>=0)narrate(voiceIndex); }
    else stopNarration();
    if(finished&&host&&params.get('preview')!=='1'){clearTimeout(launchTimer);launchTimer=setTimeout(launch,enabled?Math.max(2600,(voiceLines[4].duration+.3)*1000):2600);}
  }
  function tone(freq, duration = .2, volume = .035, when = 0) {
    if (!audio || !enabled) return;
    const osc = audio.createOscillator(), gain = audio.createGain(), t = audio.currentTime + when;
    osc.type = 'sine'; osc.frequency.setValueAtTime(freq, t); osc.frequency.exponentialRampToValueAtTime(freq * .985, t + duration);
    gain.gain.setValueAtTime(0, t); gain.gain.linearRampToValueAtTime(volume, t + .012); gain.gain.exponentialRampToValueAtTime(.0001, t + duration);
    osc.connect(gain); gain.connect(audio.destination); osc.start(t); osc.stop(t + duration + .02);
  }
  function chord(last = false) { (last ? [220,330,440,660] : [220,330,494]).forEach((f,i) => tone(f, .8, .025, i * .08)); }
  function feedback(code, text) {
    const key = document.querySelector(`[data-key="${code}"]`);
    key.classList.add('pressed');setTimeout(()=>key.classList.remove('pressed'),180);
    $('#key-feedback').textContent=text;
    if(enabled){audio ??= new AudioContext();audio.resume();tone(code==='Escape'?220:440,.14,.025);}
    gsap.fromTo(model,{pulse:.01},{pulse:1,duration:reduced?.01:.65,ease:'power2.out',overwrite:'auto'});
  }
  $('#sound').onclick = () => soundToggle();
  const rings = [], points = [];
  for (let a = 0; a < 24; a++) {
    const ring = [];
    for (let b = 0; b <= 80; b++) {
      const u = a / 24 * Math.PI * 2, v = b / 80 * Math.PI * 2;
      const x = Math.cos(v) * Math.cos(u), y = Math.sin(v), z = Math.cos(v) * Math.sin(u);
      const norm = Math.max(Math.abs(x), Math.abs(y), Math.abs(z));
      const p = {x,y,z,cx:x / norm * .77,cy:y / norm * .77,cz:z / norm * .77};
      ring.push(p);
      if (b % 5 === 0 && b < 80) points.push(p);
    }
    rings.push(ring);
  }
  function project(p, rot, morph, gather, i = 0) {
    let x = p.x + (p.cx - p.x) * morph, y = p.y + (p.cy - p.y) * morph, z = p.z + (p.cz - p.z) * morph;
    const x1 = x * Math.cos(rot) + z * Math.sin(rot), z1 = -x * Math.sin(rot) + z * Math.cos(rot);
    const y1 = y * Math.cos(.33) - z1 * Math.sin(.33), z2 = y * Math.sin(.33) + z1 * Math.cos(.33);
    const k = 3.7 / (3.7 + z2), r = 195 * model.reveal;
    let px = 1000 + x1 * r * k, py = 453 + y1 * r * k;
    if (gather > 0) {
      const q = i % 3, t = (i % 80) / 79;
      const tx = q === 0 ? -62 + t * 65 : q === 1 ? 3 - t * 65 : 34 + t * 68;
      const ty = q === 0 ? -48 + t * 48 : q === 1 ? t * 48 : 47;
      px += (1000 + tx - px) * gather; py += (453 + ty - py) * gather;
    }
    return {x:px,y:py,z:z2};
  }
  function render() {
    ctx.clearRect(0,0,1440,900);
    if (model.reveal < .005 || finished) return;
    const r = 237 * model.reveal;
    ctx.save(); ctx.globalAlpha = model.reveal;
    if(model.pulse>0&&model.pulse<1){ctx.globalAlpha=(1-model.pulse)*.65;ctx.strokeStyle='#db582f';ctx.lineWidth=1;ctx.beginPath();ctx.arc(1000,453,r+model.pulse*60,0,Math.PI*2);ctx.stroke();ctx.globalAlpha=model.reveal;}
    ctx.strokeStyle = '#88907b'; ctx.lineWidth = .55;
    ctx.setLineDash([2,5]); ctx.beginPath(); ctx.arc(1000,453,r,0,Math.PI * 2); ctx.stroke(); ctx.setLineDash([]);
    for (let i = 0; i < 72; i++) {
      const a = i / 72 * Math.PI * 2, big = i % 6 === 0;
      ctx.strokeStyle = i % 18 === 0 ? '#d95b31' : '#9caa91';
      ctx.beginPath();ctx.moveTo(1000+Math.cos(a)*(r+7),453+Math.sin(a)*(r+7));ctx.lineTo(1000+Math.cos(a)*(r+(big?15:10)),453+Math.sin(a)*(r+(big?15:10)));ctx.stroke();
    }
    ctx.globalAlpha = model.reveal * (1 - model.gather);
    const a = model.rotation * .65 - 1.2;
    ctx.strokeStyle = '#d2552e'; ctx.lineWidth = 1.5; ctx.beginPath(); ctx.arc(1000,453,r+21,a,a+.44); ctx.stroke();
    ctx.fillStyle = '#d2552e';ctx.fillRect(1000+Math.cos(a)*(r+21)-2.5,453+Math.sin(a)*(r+21)-2.5,5,5);
    ctx.font = '8px Consolas'; ctx.fillStyle = '#8b9380'; ctx.fillText('Y / POSSIBILITY',970,453-r-28);ctx.fillText('X / INTENT',1000+r+20,460);
    ctx.strokeStyle = '#a3aa98';ctx.lineWidth = .5;
    ctx.beginPath();ctx.moveTo(986,453);ctx.lineTo(1014,453);ctx.moveTo(1000,439);ctx.lineTo(1000,467);ctx.stroke();
    for (let a = 0; a < rings.length; a++) {
      ctx.beginPath();
      for(let b = 0; b < rings[a].length; b++) {
        const p = project(rings[a][b],model.rotation,model.morph,model.gather,a*81+b);
        if(b === 0)ctx.moveTo(p.x,p.y); else ctx.lineTo(p.x,p.y);
      }
      ctx.strokeStyle = a % 6 === 0 ? `rgba(111,126,89,${.48+model.energy*.2})` : 'rgba(46,58,35,.22)'; ctx.lineWidth = a%6===0 ? .75 : .5; ctx.stroke();
    }
    ctx.globalAlpha = model.reveal;
    for(let i = 0; i < points.length; i++) {
      const p = project(points[i],model.rotation,model.morph,model.gather,i);
      ctx.fillStyle = i % 29 === 0 ? '#d2552e' : `rgba(37,52,27,${.35+(1-p.z)/5})`;
      const size = i % 29 === 0 ? 2.8 : 1.3;ctx.fillRect(p.x-size/2,p.y-size/2,size,size);
    }
    ctx.globalAlpha = model.reveal*(1-model.gather);ctx.strokeStyle='#8f9980';ctx.lineWidth=.5;
    [[825,275,-1],[1175,631,1]].forEach(([x,y,s])=>{ctx.beginPath();ctx.moveTo(x,y);ctx.lineTo(x+s*40,y);ctx.lineTo(x+s*55,y-s*16);ctx.stroke();});
    ctx.restore();
  }
  let ambient = 0;
  gsap.ticker.add((time,dt) => { if(!reduced && !document.hidden && !finished) { ambient += dt*.000095; model.rotation = ambient; } render(); });
  function copy(phase) {
    const data = [
      ['01 / THE FIRST SPARK','一切，从一个<br>想法开始<span class="accent">。</span>','EVERYTHING BEGINS WITH AN IDEA.','你带来方向。我们一起，让它发生。','等待你的第一个想法','AWAITING YOUR FIRST SPARK','You bring the direction. Together, we make it happen.'],
      ['02 / UNDERSTAND THE INTENT','先理解，<br>再向前<span class="accent">。</span>','UNDERSTAND FIRST. THEN MOVE FORWARD.','把问题看清，让每一步都有方向。','让模糊的想法，逐渐清晰','GIVING SHAPE TO YOUR INTENT','See the problem clearly. Give every step a direction.'],
      ['03 / BUILD THE POSSIBILITY','让想法，<br>有迹可循<span class="accent">。</span>','MAKE IDEAS REAL, ONE STEP AT A TIME.','从一次推演，到真正可用的成果。','把可能，写进现实','TURNING POSSIBILITY INTO SOMETHING REAL','From an exploration to something you can actually use.'],
      ['04 / READY WHEN YOU ARE','下一步，<br>一起创造<span class="accent">。</span>',"TOGETHER, LET'S CREATE WHAT COMES NEXT.",'不止给出答案，也把事情做完。','序章已毕，创造开始','THE PROLOGUE ENDS. THE WORK BEGINS.','Beyond the answer. All the way to getting it done.']
    ][phase];
    $('#eyebrow').textContent=data[0];$('#headline').innerHTML=data[1];$('#subtitle').textContent=data[2];$('#description').textContent=data[3];$('#status').textContent=data[4];$('#statusEn').textContent=data[5];
    $('#descriptionEn').textContent=data[6];if(phase>0)narrate(phase);
    document.querySelectorAll('.steps span').forEach((s,i)=>s.classList.toggle('active',i<=phase));
  }
  function transition(phase) {
    const tl=gsap.timeline();
    tl.to(['#headline','#subtitle','#description','#descriptionEn','#eyebrow'],{autoAlpha:0,y:-9,duration:.21,stagger:.025})
      .call(()=>{copy(phase);tone(phase===2?392:294,.35,.04);})
      .fromTo(['#eyebrow','#headline','#subtitle','#description','#descriptionEn'],{y:16},{y:0,autoAlpha:1,duration:.65,stagger:.065,ease:'power3.out'});
    return tl;
  }
  function end(animate = true) {
    finished=true;running=false;$('#stage').dataset.state='complete';chord(true);
    narrate(4);
    gsap.set('#finale',{autoAlpha:1});
    if(animate)gsap.fromTo(['.final-kicker','.final-word','#finale h2','.final-rule','#finale p','.final-actions'],{y:22,autoAlpha:0},{y:0,autoAlpha:1,duration:reduced ? .01 : .8,stagger:reduced ? 0 : .09,ease:'power3.out'});
    if(host && params.get('preview')!=='1')launchTimer=setTimeout(launch,enabled?Math.max(2600,(voiceLines[4].duration+.3)*1000):2600);
  }
  function begin({silent=false}={}) {
    if(running||finished||entering)return;
    running=true;clearTimeout(launchTimer);intro.progress(1);$('#stage').dataset.state='playing';
    if(!silent&&enabled){audio ??= new AudioContext();audio.resume();}chord();
    const openingRemaining=enabled&&voiceIndex===0&&!voices[0].paused?Math.max(0,voiceLines[0].duration-voices[0].currentTime+.15):0;
    main=gsap.timeline({delay:openingRemaining,onComplete:()=>end(false),onUpdate:()=>gsap.set('#progress',{scaleX:model.progress})});
    main.to(['#begin','#keyhint'],{autoAlpha:0,y:5,duration:.3},0)
      .to(model,{progress:.35,energy:.4,duration:3,ease:'power1.inOut'},0)
      .add(transition(1),.3)
      .to(model,{morph:1,duration:2.7,ease:'power2.inOut'},1)
      .add(transition(2),chapterTimes[1])
      .to(model,{morph:0,energy:1,progress:.75,duration:chapterTimes[2]-chapterTimes[1]-.3,ease:'power2.inOut'},chapterTimes[1]+.2)
      .add(transition(3),chapterTimes[2])
      .to(model,{gather:1,progress:1,duration:closingTime-chapterTimes[2]-.4,ease:'power3.inOut'},chapterTimes[2]+.2)
      .to('.orbit-label',{autoAlpha:0,duration:.4},chapterTimes[2]+.7)
      .to('#wipe',{scaleY:1,duration:.45,ease:'power3.inOut'},closingTime)
      .set('#finale',{autoAlpha:1},closingTime+.45)
      .call(()=>{$('#stage').dataset.state='finishing';},[],closingTime+.45)
      .set(['.final-kicker','.final-word','#finale h2','.final-rule','#finale p','.final-actions'],{y:22,autoAlpha:0},closingTime+.45)
      .set('#wipe',{transformOrigin:'top'},closingTime+.45)
      .to('#wipe',{scaleY:0,duration:.65,ease:'power3.inOut'},closingTime+.5)
      .to(['.final-kicker','.final-word','#finale h2','.final-rule','#finale p','.final-actions'],{y:0,autoAlpha:1,duration:.8,stagger:.09,ease:'power3.out'},closingTime+.6);
    if(reduced)main.timeScale(20);
  }
  function launch() {
    clearTimeout(launchTimer);
    if(entering)return;
    stopNarration();
    entering=true;
    if(host){$('#stage').dataset.state='launching';message('launch');}
    else { end();stopNarration();$('#enter').textContent='预览模式 · 已触发进入 Codex'; $('#enter').style.minWidth='300px'; }
  }
  function skip() {if(entering)return;stopNarration();clearTimeout(launchTimer);intro.kill();if(main)main.kill();feedback('Escape','BYPASS → CODEX');finished=true;running=false;launchTimer=setTimeout(()=>{gsap.set('#opening',{autoAlpha:0});gsap.set('#wipe',{scaleY:0});launch();},120);}
  function advance(code) {
    if(entering)return;
    feedback(code,finished?'ENTERING CODEX':running?'NEXT CHAPTER':'CONFIRMED');
    if(finished){launch();return;}
    if(!running){begin();return;}
    const next=[chapterTimes[1],chapterTimes[2],main.duration()].find(t=>t>main.time()+.15);
    if(next===undefined)return;
    main.delay(0).time(next);
  }
  function replay() {
    stopNarration();voiceIndex=-1;clearTimeout(launchTimer);if(main)main.kill();gsap.killTweensOf(['#finale',model]);finished=false;running=false;entering=false;model.gather=0;model.morph=0;model.progress=.07;model.energy=0;model.pulse=0;copy(0);$('#key-feedback').textContent='KEYBOARD READY';
    gsap.set('#finale',{autoAlpha:0});gsap.set('.orbit-label',{autoAlpha:1});gsap.set(['#begin','#keyhint'],{autoAlpha:1,y:0});gsap.set('#progress',{scaleX:.07});
    gsap.set(['#eyebrow','#headline','#subtitle','#description','#descriptionEn'],{autoAlpha:1,y:0});
    $('#enter').innerHTML='进入 Codex <span>↗</span>';$('#enter').style.minWidth='';open();
  }
  function open() {
    $('#stage').dataset.state='opening';gsap.set('#opening',{autoAlpha:1});gsap.set(model,{reveal:0});
    gsap.set(['#cursor','#opening-word','.opening-center p'],{autoAlpha:0,y:12});
    intro=gsap.timeline({onComplete:()=>{ $('#stage').dataset.state='waiting';if(params.get('autoplay')==='1')begin({silent:true}); }});
    intro.to('#cursor',{autoAlpha:1,y:0,duration:.5},.12)
      .call(()=>narrate(0),[],.8)
      .to('#opening-word',{autoAlpha:1,y:0,duration:.7,ease:'power3.out'},.6)
      .to('.opening-center p',{autoAlpha:1,y:0,duration:.7},.95)
      .to('#opening',{autoAlpha:0,duration:.65,ease:'power2.inOut'},1.95)
      .to(model,{reveal:1,duration:1.2,ease:'power3.out'},2.05)
      .fromTo('.copy',{autoAlpha:0,y:15},{autoAlpha:1,y:0,duration:.8},2.2);
    if(reduced)intro.timeScale(20);
  }
  $('#begin').onclick=()=>{feedback('Enter','CONFIRMED');begin();};$('#skip').onclick=skip;$('#enter').onclick=launch;$('#replay').onclick=replay;
  $('#close').onclick=()=>{stopNarration();clearTimeout(launchTimer);if(host)message('close');else{intro.pause();main?.pause();$('#close').setAttribute('aria-label','动画已暂停');}};
  addEventListener('keydown',e=>{
    if(e.repeat||e.isComposing||e.ctrlKey||e.altKey||e.metaKey)return;
    const code=e.code==='NumpadEnter'?'Enter':e.code||(e.key===' '?'Space':e.key);
    if(code==='Escape'){e.preventDefault();skip();}
    else if(code==='Enter'||code==='Space'){
      const button=e.target.closest('button');
      if(button&&button.id!=='begin')return;
      e.preventDefault();advance(code);
    }
  });
  document.addEventListener('visibilitychange',()=>{if(audio){if(document.hidden)audio.suspend();else if(enabled)audio.resume();}});
  window.prologue={begin,skip,replay,seek(seconds){if(!main)begin({silent:true});main.pause().time(seconds);render();},get state(){return $('#stage').dataset.state;},get duration(){return main?.duration();},get voice(){return {index:voiceIndex,playing:voiceIndex>=0&&!voices[voiceIndex].paused,blocked:voiceBlocked,error:voiceFault,time:voiceIndex>=0?voices[voiceIndex].currentTime:0};}};
  addEventListener('focus',e=>{if(e.target===window)document.body.focus({preventScroll:true});});
  open();document.body.focus({preventScroll:true});message('ready');
})();
