function refresh(){
  document.body.classList.toggle('cool',cool)
  for(let [name,on] of Object.entries({warm:!cool,blue:cool,river:!lake,cherry:lake,automatic:auto,detail:zoom,hide:clean})){
    $(name).classList.toggle('active',on);$(name).setAttribute('aria-pressed',on)
  }
  $('detail').textContent=zoom===1?'다음 인물':zoom===2?'전체 장면':'인물 확대'
  $('hud').hidden=clean||zoom||mode!=='show'
  $('money').innerHTML='<b>●　'+(bought?10:22)+'금</b>　'+(bought?'관객 6 / 10':crowded?'만석 5 / 5':'관객 2 / 5')+(reward>=0?'　도감 · '+names[reward]:'')
  $('place').textContent=lake?'벚꽃 호수':'강변'
  $('play').textContent=running?'일시정지':'재생'
  frame(clock)
}
function palette(b){cool=b;build();refresh()}
function region(b){lake=b;build();refresh()}
function toggle(){running=!running;refresh()}
function shoot(){clock=0;running=true;mode='show';$('ux').innerHTML='';refresh()}
function resetAll(){crowded=bought=auto=clean=zoom=false;reward=-1;selected=0;aim=[800,232];shoot()}
let crowded=false
const names=['토성','별','하트'],desc=['비스듬히 감싸는 고리','다섯 갈래 별빛','하늘에 피는 하트']
const icons=['<circle cx="40" cy="40" r="20"/><ellipse cx="40" cy="40" rx="36" ry="9" transform="rotate(-25 40 40)"/>','<path d="M40 7 50 29 74 32 56 49 61 72 40 60 19 72 24 49 6 32 30 29Z"/>','<path d="M40 70Q-5 38 12 19Q26 6 40 23Q56 6 68 19Q84 38 40 70Z"/>']
function openFlow(next){
  mode=next
  if(next==='seat'){crowded=true;if(bought)mode='bought'}
  if(next==='cards'&&reward>=0)mode='done'
  const seat=mode==='seat'||mode==='bought'
  const content={
    seat:'<h2>한 명이 기다리고 있어요</h2><p>관객 5 / 5　 ·　 만석<br>강변에 돗자리를 펴면 다섯 자리가 늘어납니다.</p>',
    buy:'<h2>강변 돗자리</h2><p>수용 인원　5 → 10명<br>보유 금화　22 → 10금　 ·　 대기 중인 관객이 바로 입장합니다.</p>',
    bought:'<h2>돗자리를 펼쳤습니다</h2><p>관객 6 / 10　 ·　 대기 0명　 ·　 잔액 10금</p>',
    done:'<h2>'+names[reward]+' 불꽃을 도감에 담았습니다</h2><p>다음 공연에서 새 모양을 만나 보세요.</p>',
    cards:'<h2>다음 밤에 피울 불꽃은?</h2><div class="cards">'+names.map((n,i)=>'<button onclick="selected='+i+';openFlow(\'cards\')" class="'+(selected===i?'active':'')+'"><svg viewBox="0 0 80 80" stroke="currentColor" fill="none" stroke-width="3">'+icons[i]+'</svg>'+n+'<small>'+desc[i]+'</small></button>').join('')+'</div>'
  }
  let captions={seat:'강화 살펴보기',buy:'12금으로 구매',cards:names[selected]+' 선택 확정',done:'공연으로',bought:'공연으로'}
  $('ux').innerHTML=mode==='show'?'':'<article><div class="gold">'+(seat||mode==='buy'?'강변　/　좌석 확장':'첫날 정산　/　도감 보상')+'</div>'+content[mode]+'<div class="line"><button onclick="openFlow(\'show\')">닫기　Esc</button><button class="primary" onclick="confirmStep()">'+captions[mode]+'</button></div></article>'
  refresh()
}
function confirmStep(){
  if(mode==='seat')return openFlow('buy')
  if(mode==='buy'){bought=true;return openFlow('bought')}
  if(mode==='cards'){reward=selected;return openFlow('done')}
  openFlow('show')
}
$('progress').oninput=e=>{clock=+e.target.value;running=false;refresh()}
$('art').onclick=e=>{
  if(zoom)return
  const r=e.target.getBoundingClientRect(),x=(e.clientX-r.x)*W/r.width,y=(e.clientY-r.y)*H/r.height
  if(y>470)return
  aim=[Math.max(214,Math.min(1386,x)),Math.max(164,Math.min(425,y))];shoot()
}
onkeydown=e=>{
  if(e.repeat||e.target.tagName==="INPUT"&&e.code!=="Escape")return
  if(e.code==='KeyA'||e.code==='KeyB')palette(e.code==='KeyB')
  if(e.code==='Space'&&e.target.tagName!=='BUTTON'){e.preventDefault();toggle()}
  if(e.code==='KeyH'){clean=!clean;refresh()}
  if(e.code==='Escape')openFlow('show')
}
const recording=location.search.includes('capture')
running=!recording
palette(false)
function run(now){
  if(last&&running&&mode==='show'){clock=(clock+Math.min(.1,(now-last)/1000))%6;frame(clock)}
  last=now;requestAnimationFrame(run)
}
if(!recording)requestAnimationFrame(run)
