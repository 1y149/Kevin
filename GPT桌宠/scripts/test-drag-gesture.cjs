const assert = require('assert/strict');
const Motion = require('../web/pet-motion.js');
const physics = require('../web/dsh-physics.js');
function gesture(points, settle = 0) {
  let now = 0, next = null;
  const events = [];
  const motion = new Motion(physics, event => events.push(event), callback => { next = callback; return 1; }, () => { next = null; }, () => now);
  motion.begin({id:1,x:600,y:300,downX:700,downY:400,px:700,py:400,time:0,physics:{...physics.DEFAULT_PHYSICS},bounds:{minX:0,maxX:1600,minY:0,maxY:900},enabled:true});
  function frame(time) {now=time;const callback=next;next=null;if(callback)callback();}
  for (const [time,x] of points) {while(now+16<time)frame(now+16);motion.pointer({id:1,px:x,py:400,time});frame(time);}
  const until=now+settle;while(now<until)frame(now+16);
  motion.stop();return events.filter(event=>event.shake);
}
assert.equal(gesture([[30,1300]],2500).length,0,'a single straight drag and spring settling must not count as shaking');
assert.equal(gesture(Array.from({length:24},(_,i)=>[(i+1)*60,700+(i%2?20:-20)]),500).length,0,'small cursor corrections must not count as shaking');
assert.equal(gesture([[150,850],[300,550],[450,850],[600,700]],1000).length,0,'brief repositioning must not count as sustained shaking');
const deliberate=gesture(Array.from({length:24},(_,i)=>[(i+1)*200,i%2?550:850]));
assert.ok(deliberate.length>=2,'sustained large deliberate shaking should still be detected');
assert.ok(deliberate.length<=5,'shake events should be rate limited');
console.log('PASS: straight drag, small corrections and brief repositioning do not trigger shake; sustained large shaking does.');
