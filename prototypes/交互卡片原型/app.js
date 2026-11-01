const scenes={sugar:{icon:'🥫',title:'半破糖水罐',description:'罐身破损，里面还留有珍贵的糖水。',slot:'背包 · 消耗品',use:'饮用糖水',result:'喝下糖水，暂时不用担心饥饿。',effect:'饥饿增长暂停',duration:'8 个游戏小时'},ice:{icon:'🧊',title:'冰块',description:'从冷藏柜取得冰块。隔热背包可以保存它。',slot:'背包 · 消耗品',use:'敷在伤处',result:'冰块缓解了受伤带来的疼痛。',effect:'疼痛缓解；生命值不变',duration:'待数值平衡决定'},register:{icon:'▣',title:'老式机械收银机',description:'机器静静地摆在柜台上。',slot:'背包 · 材料'}};
let current='sugar',step=0,timer;
const $=id=>document.getElementById(id);
function stats(items){$('stats').replaceChildren(...items.map(([name,value])=>{const div=document.createElement('div'),dt=document.createElement('dt'),dd=document.createElement('dd');dt.textContent=name;dd.textContent=value;div.append(dt,dd);return div}))}
function flow(labels,active){$('flow').replaceChildren(...labels.map((label,i)=>{const li=document.createElement('li');li.textContent=label;if(i<=active)li.className='done';return li}))}
function choices(items){$('choices').replaceChildren(...items.map(([label,handler])=>{const button=document.createElement('button');button.textContent=label;button.onclick=handler;return button}))}
function render(){
 const s=scenes[current];$('icon').textContent=s.icon;$('title').textContent=s.title;$('choices').replaceChildren();$('action').hidden=true;$('reset').hidden=step===0;
 const art=current==='register'?'事件选择卡':step===3?'恢复结果卡':current==='ice'?'冰块拾取卡':'糖水拾取卡';$('card-art').src='卡片视觉/'+art+'.png';$('card-art').alt=art+'视觉概念';
 if(current==='register'){
  flow(['检查收银机','嘶哑播报','抽屉弹开','拾取零钱'],Math.min(step,3));
  if(step===0){$('badge').textContent='发现';$('eyebrow').textContent='可交互物件';$('description').textContent=s.description;stats([['状态','抽屉关闭'],['提示','检查机器']]);$('action').hidden=false;$('action').textContent='检查收银机'}
  if(step===1){$('badge').textContent='交互结果卡';$('eyebrow').textContent='播报中';$('description').textContent='嘶哑的播报声从机器中传出……';stats([['声音','嘶哑播报（文字占位）'],['抽屉','等待播报结束']])}
  if(step===2){$('badge').textContent='交互结果卡';$('eyebrow').textContent='咔哒！';$('description').textContent='播报结束，钱匣弹开，露出一些零钱。';stats([['抽屉','已弹开'],['发现','零钱']]);$('action').hidden=false;$('action').textContent='拾取零钱'}
  if(step===3){$('badge').textContent='拾取卡';$('eyebrow').textContent='拾取成功';$('title').textContent='零钱';$('description').textContent='零钱可以带到工作台熔成金属。';stats([['数量','一些（待平衡）'],['存放位置',s.slot]])}return;
 }
 flow(['发现物品','拾取成功','选择使用','查看效果'],Math.min(step,3));
 if(step===0){$('badge').textContent='发现';$('eyebrow').textContent='可拾取物品';$('description').textContent=s.description;stats([['数量','1'],['位置','场景中']]);$('action').hidden=false;$('action').textContent='拾取'}
 if(step===1){$('badge').textContent='拾取卡';$('eyebrow').textContent='拾取成功';$('description').textContent='物品已放入背包。';stats([['数量','1'],['存放位置',s.slot]]);$('action').hidden=false;$('action').textContent='查看物品'}
 if(step===2){$('badge').textContent='选择事件卡';$('eyebrow').textContent='选择行动';$('description').textContent=s.description;stats([['当前状态',current==='ice'?'受伤（演示）':'可饮用'],['物品数量','1']]);choices([[s.use,()=>{step=3;render()}],['留在背包',()=>{step=4;render()}]])}
 if(step===3){$('badge').textContent='交互结果卡';$('eyebrow').textContent='使用成功';$('description').textContent=s.result;stats([['效果',s.effect],['持续时间',s.duration]])}
 if(step===4){$('badge').textContent='交互结果卡';$('eyebrow').textContent='已收好';$('description').textContent='物品留在背包，之后可以再使用。';stats([['物品数量','1'],['存放位置',s.slot]]);choices([['返回物品',()=>{step=2;render()}]])}
}
document.querySelectorAll('.tab').forEach(b=>b.onclick=()=>{clearTimeout(timer);document.querySelector('.tab.active').classList.remove('active');b.classList.add('active');current=b.dataset.scene;step=0;render()});
$('action').onclick=()=>{if(current==='register'&&step===0){step=1;render();timer=setTimeout(()=>{step=2;render()},2500)}else{step++;render()}};
$('reset').onclick=()=>{clearTimeout(timer);step=0;render()};render();
