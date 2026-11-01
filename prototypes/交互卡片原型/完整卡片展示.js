const entries=[
 ['糖水','糖水.png','拾取糖水','饮用糖水','饥饿增长暂停 8 个游戏小时','消耗品，饮用后消失'],
 ['冰块','冰块.png','拾取冰块','敷在伤处','缓解疼痛，生命值不变','隔冷隔热背包可保存冰块'],
 ['药水','药水.png','拾取药水','饮用药水','生命值恢复','恢复量待平衡'],
 ['水龙头','水龙头.png','检查水龙头','接水','水流入容器','需要可接水的容器'],
 ['衣服','衣服.png','拾取衣服','穿上衣服','已穿戴衣服','穿戴效果待确定'],
 ['镜子','镜子.png','靠近镜子','查看镜面','受到惊吓，理智下降','惊吓事件仅触发一次'],
 ['破窗','镜子.png','靠近破窗','向窗外看','窗外传来动静，理智下降','破窗图暂用镜面占位'],
 ['拐杖','拐杖.png','拾取拐杖','辅助行走','受伤时行走更快','也可作为应急武器'],
 ['扫帚','扫帚.png','拾取扫帚','打扫房间','房间变整洁，心情提高','也可作为应急武器'],
 ['工作台','工作台.png','检查工作台','制作绷带','制作完成：绷带','配方与消耗待确定'],
 ['零钱','零钱.png','拾取零钱','熔炼零钱','获得金属材料','在工作台熔炼；数量待平衡'],
 ['收音机','收音机.png','拾取收音机','播放收音机音频','播放你提供的录音','拾取时播放；可从背包再次播放']
];
const nav=document.getElementById('nav'),category=document.getElementById('category'),title=document.getElementById('title'),body=document.getElementById('body'),detail=document.getElementById('detail'),buttons=document.getElementById('buttons'),img=document.getElementById('item-image');let selected=0;
function action(label,fn){const b=document.createElement('button');b.textContent=label;b.onclick=fn;buttons.appendChild(b)}
const portable=new Set(['糖水','冰块','药水','衣服','拐杖','扫帚','零钱','收音机']),consumable=new Set(['糖水','冰块','药水']);
const radioAudio=new Audio('音频/收音机.m4a');radioAudio.preload='metadata';
function playRadio(){radioAudio.currentTime=0;radioAudio.play().catch(()=>{body.textContent='音频无法播放，请检查设备音量或浏览器音频权限。'});action('停止播放',()=>radioAudio.pause())}
const inventory=[];const collected=new Set();const bag=document.getElementById('bag'),grid=document.getElementById('bag-grid'),toggle=document.getElementById('bag-toggle');
function renderBag(){document.getElementById('bag-count').textContent=inventory.length+' / 8';grid.replaceChildren();for(let i=0;i<8;i++){const b=document.createElement('button');b.className='slot';const entry=inventory[i];if(entry){const image=document.createElement('img');image.src='物件图/'+entry[1];image.alt='';const name=document.createElement('span');name.textContent=entry[0];b.append(image,name);b.onclick=()=>{selected=entries.indexOf(entry);nav.querySelectorAll('button').forEach((x,n)=>x.classList.toggle('active',n===selected));bag.hidden=true;toggle.setAttribute('aria-expanded','false');show(2)}}else{b.disabled=true;b.textContent='空格'}grid.appendChild(b)}}
function show(stage){const e=entries[selected],isPortable=portable.has(e[0]),inBag=inventory.includes(e);category.textContent=['发现物件','拾取卡 / 交互提示','选择事件卡','交互结果卡'][stage];title.textContent=e[0];img.src='物件图/'+e[1];img.alt=e[0]+'示意图';body.textContent=stage===3?'已触发：'+e[4]:`效果预览：${e[4]}`;detail.textContent='说明：'+e[5];buttons.replaceChildren();if(stage===0){if(isPortable){if(inBag){body.textContent='物品已经在背包中。';action('查看行动',()=>show(2))}else if(collected.has(e[0])){body.textContent='这件物品已经拾取并使用。'}else action(e[2],()=>{if(inventory.length===8){body.textContent='背包已满，无法拾取。';return}inventory.push(e);collected.add(e[0]);renderBag();show(1);if(e[0]==='收音机')playRadio()})}else action(e[2],()=>show(1))}if(stage===1){if(isPortable)body.textContent='拾取成功，已放入背包。';action('选择行动',()=>show(2))}if(stage===2){action(e[3],()=>{if(isPortable&&!inventory.includes(e)){body.textContent='请先拾取物品。';return}if(consumable.has(e[0])){inventory.splice(inventory.indexOf(e),1);renderBag()}show(3);if(e[0]==='收音机')playRadio()});action('暂时离开',()=>show(0))}if(stage===3)action('返回',()=>show(0));if(e[0]==='收音机'&&!radioAudio.paused)action('停止播放',()=>{radioAudio.pause();show(stage)})}
toggle.onclick=()=>{bag.hidden=!bag.hidden;toggle.setAttribute('aria-expanded',String(!bag.hidden))};document.getElementById('bag-close').onclick=()=>{bag.hidden=true;toggle.setAttribute('aria-expanded','false')};renderBag();
img.onerror=()=>{img.alt='图片未加载，请保留“物件图”文件夹并重新打开整个原型文件夹。'};
entries.forEach((entry,i)=>{const b=document.createElement('button');b.textContent=entry[0];b.onclick=()=>{selected=i;nav.querySelectorAll('button').forEach((x,n)=>x.classList.toggle('active',n===i));show(0)};nav.appendChild(b)});nav.firstElementChild.classList.add('active');show(0);
