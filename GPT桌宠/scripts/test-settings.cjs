const {chromium}=require('playwright');
const {pathToFileURL}=require('url');
const path=require('path'),assert=require('assert/strict');
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true});
 try {
  const page=await browser.newPage({viewport:{width:560,height:780}}),errors=[];
  page.on('pageerror',e=>errors.push(e.message));
  await page.goto(pathToFileURL(path.resolve(__dirname,'../web/settings.html')).href);
  await page.evaluate(()=>setState({version:'0.5.2 GPT',platform:'windows',character:'claude',characters:[{id:'claude',name:'GPT',defaultName:'GPT',custom:''}],size:1,textSize:1,textLinked:true,showName:false,aura:'off',physicsEnabled:true,clickBounce:true,idleEnabled:true,runMode:'standalone',integrations:[{id:'codex',label:'GPT · 当前 Codex 聊天',installed:true,readonly:true,note:'本地事件接入'}],pets:[{id:'main',index:0,self:true,name:'GPT',mode:'claude'}],maxPets:5}));
  assert.equal(await page.locator('#customName').getAttribute('placeholder'),'GPT');
  assert.equal(await page.locator('#aura').evaluate(el=>el.closest('.card').dataset.tab),'look','appearance controls escaped their card');
  await page.locator('button[data-tab="claude"]').click();
  assert.equal(await page.locator('#integrations').getByText('已接入',{exact:true}).isVisible(),true);
  assert.equal(await page.locator('#integrations button').count(),0,'read-only local bridge must not offer obsolete Claude installers');
  assert.equal((await page.locator('body').textContent()).includes('Claude'),false);
  assert.deepEqual(errors,[]);
  console.log('PASS: GPT identity, valid settings layout, local bridge status, no obsolete installation buttons or page errors.');
 }finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1});
