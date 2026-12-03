const {chromium}=require('playwright');
const fs=require('fs'),path=require('path'),assert=require('assert/strict');
const {pathToFileURL}=require('url');
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});
 try{
  const page=await browser.newPage({viewport:{width:380,height:362}}),errors=[];
  page.on('pageerror',e=>errors.push(e.message));
  await page.goto(pathToFileURL(path.resolve(__dirname,'../web/index.html')).href);
  const dir=path.resolve(__dirname,'../characters/claude');
  const info=JSON.parse(fs.readFileSync(path.join(dir,'character.json'),'utf8'));info.poses={};
  for(const file of fs.readdirSync(dir).filter(f=>/\.(png|webp)$/.test(f))){const p=file.replace(/\.(png|webp)$/,'').split('-')[0];(info.poses[p]??=[]).push(pathToFileURL(path.join(dir,file)).href);}
  await page.evaluate(info=>{init({characters:{claude:info}});setCharacter('claude',true);setShowName(false);setBehavior({idleEnabled:false});},info);
  for(const pose of ['idle','pat','pout','sleeping','drag','walk_right','thinking','reading','writing','happy','asking','dizzy']){
   await page.evaluate(p=>setPose(p,true),pose);
   await page.waitForFunction(()=>active.complete&&active.naturalWidth>0);
   assert.equal(await page.evaluate(()=>active.naturalWidth),512,'sprite did not decode: '+pose);
  }
  assert.equal(await page.locator('#caption').isVisible(),false,'nameplate was visible');
  await page.evaluate(()=>{setPose('idle',true);handleClick('pat');});
  await page.waitForFunction(()=>pose==='pat');
  assert.ok(info.lines.pat.includes(await page.locator('#bubble').textContent()),'petting response missing');
  await page.evaluate(()=>{clickSequence.cancel();clearTimeout(revertTimer);setPose('idle',true);setMotionActive(true);});
  assert.equal(await page.evaluate(()=>pose),'drag','carried pose missing');
  await page.evaluate(()=>{for(let i=0;i<14;i++)shaken();setMotionActive(false);});
  await page.waitForFunction(()=>pose==='redhot',null,{timeout:5000});
  await page.waitForFunction(()=>pose==='sulk',null,{timeout:6000});
  for(let i=0;i<3;i++)await page.evaluate(()=>handleClick('pat'));
  await page.waitForFunction(()=>pose==='forgiven'||pose==='coaxed',null,{timeout:4000});
  await page.evaluate(()=>{clickSequence.cancel();clearTimeout(revertTimer);clearTimeout(sulkTimer);anger=0;sulking=false;motionMood.clear();setPose('reading',true);say('认真翻书中。');});
  await page.waitForFunction(()=>active.complete&&active.naturalWidth===512);
  await page.waitForTimeout(500);
  await page.addStyleTag({content:'html,body{background:#f4f0fa !important}'});
  fs.mkdirSync(path.resolve(__dirname,'../build'),{recursive:true});
  await page.screenshot({path:path.resolve(__dirname,'../build/桌宠渲染验证.png')});
  assert.deepEqual(errors,[]);
  console.log('PASS: 12 sprite poses decode; no nameplate; click-to-pet; carried pose; shake -> angry -> sulk -> calming pats; no page errors.');
 }finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1});
