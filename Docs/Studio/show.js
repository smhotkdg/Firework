const $=id=>document.getElementById(id),ctx=$('art').getContext('2d')
function surface(){let a=document.createElement('canvas');a.width=W;a.height=H;return a}
let cool=false,lake=false,zoom=false,clean=false,auto=false,running=true,clock=0,last=0,aim=[800,232],mode='show',selected=0,bought=false,reward=-1
function glow(c,x,y,r,tint,a=1){
  let f=c.createRadialGradient(x,y,0,x,y,r)
  f.addColorStop(0,tint);f.addColorStop(.24,tint+'88');f.addColorStop(1,tint+'00')
  c.globalAlpha=a;c.fillStyle=f;c.fillRect(x-r,y-r,2*r,2*r);c.globalAlpha=1
}
function dot(c,x,y,r,color,a=1){
  c.globalAlpha=a;c.fillStyle=color;c.beginPath();c.arc(x,y,r,0,pi*2);c.fill();c.globalAlpha=1
}
function halo(c,l){c.globalCompositeOperation='lighter';for(let [x,y,r,col] of l)glow(c,x,y,r,col,.31);c.globalCompositeOperation='source-over'}
function sky(l){
  let b=surface(),c=b.getContext('2d'),g=c.createLinearGradient(0,0,0,waterline)
  ;(cool?['#091839','#213770','#725fa2','#f398ad']:['#101631','#322754','#974858','#f59951']).forEach((col,i)=>g.addColorStop([0,.48,.88,1][i],col))
  c.fillStyle=g;c.fillRect(0,0,W,H)
  for(let j=0;j<20;j++)glow(c,rand()*W,rand()*380,110+rand()*290,rgb('#c4678f','#498dd6'),.064)
  for(let j=0;j<680;j++)dot(c,rand()*W,rand()*460,.28+rand()*1.22,'#ffefce',.14+rand()*.66)
  glow(c,1183,161,158,'#ffe1b5',.22)
  dot(c,1183,161,33,'#fff0c2')
  for(let i=0;i<3;i++){
    c.fillStyle=(cool?['#72609c','#554f91','#383c75']:['#aa5868','#763c5a','#443350'])[i]
    c.beginPath();c.moveTo(0,500)
    for(let x=0;x<=W;x+=4)c.lineTo(x,345+i*44+S(x*.012+i*2)*26-68*Math.abs(x-800)/800+S(x*.032+i)*9+S(x*.065)*2)
    c.lineTo(W,500);c.fill()
  }
  c.drawImage(bank,0,0);halo(c,l)
  for(let x=0;x<W;x+=61)glow(c,x,waterline-11,52,rgb('#f88b49','#6ba1ef'),.095)
  if(cool){
    let mist=c.createLinearGradient(0,300,0,waterline)
    mist.addColorStop(0,'#a8cfff00');mist.addColorStop(.76,'#a09dd722');mist.addColorStop(1,'#8bece940')
    c.fillStyle=mist;c.fillRect(0,300,W,waterline-300)
    glow(c,1183,161,225,'#abffff',.14)
  }
  return b
}
let ripples=[]
seed=8
for(let i=0;i<1080;i++)ripples.push([rand()*W,rand(),rand(),rand()])
function water(c,t,e){
  const y=waterline,g=c.createLinearGradient(0,y,0,753)
  g.addColorStop(0,rgb('#8e5257','#336598'));g.addColorStop(.65,rgb('#402d51','#165072'));g.addColorStop(1,rgb('#1d2546','#133659'))
  c.fillStyle=g;c.fillRect(0,y,W,280)
  c.globalAlpha=.23
  for(let j=0;j<256;j+=3){
    let offset=(2+7*j/255)*S(j*2+t*2)+3*C(.26*j+t)
    c.drawImage(night,0,y-j*.55-2,W,3,offset,y+j,W,3)
  }
  c.globalAlpha=1
  for(let [x,v,r,n] of ripples){
    let yy=y+v*255,X=x+S(t*1.2+r*24)*9
    let value=Math.exp(-Math.abs(X-aim[0])/(62+v*90))*e
    let moon=Math.exp(-Math.abs(X-1183)/49)
    c.fillStyle=value>.25?rgb('#ffb159','#6fffe7'):moon>.28?'#ffdb93':rgb('#ffba8e','#83ebff')
    c.globalAlpha=Math.min(.88,(.035+value*.66+moon*.73)*(.4+n)*(1+.35*C(t*2+r*32)))
    c.fillRect(X,yy,3+v*27*r+5*n,1+v*2*r)
  }
  c.globalAlpha=1
  for(let i=0;i<16;i++){
    let x=160+i*91+S(i*54)*47,y1=y+29+(i*61%162)+S(t+i)*3,s=.4+(y1-y)/224
    if(i%3===0&&!lake)continue
    c.fillStyle='#492a3c';c.fillRect(x-10*s,y1,20*s,4*s)
    c.fillStyle=i%3?'#ffba61':'#fb7c9d';c.fillRect(x-6*s,y1-15*s,12*s,15*s)
    glow(c,x,y1-8*s,28*s,'#ff9f46',.6)
    for(let j=0;j<8;j++){c.globalAlpha=.66-j*.08;c.fillRect(x-6*s+5*S(j*5+t),y1+7+4*j,14*s,2)}
    c.globalAlpha=1
  }
}
function burst(c,t,x,y,k,other=false){
  if(t<0||t>3.1)return
  let tint=other?'#f695d4':rgb('#ff9844','#38e7ed'),cream=other?'#ffddc7':rgb('#fff1a3','#dcffff')
  c.globalCompositeOperation='lighter'
  if(t<.75){
    const rise=f=>[x+(other?x-300:x-800)*(f-1),710+(y-710)*(1.52*f-.52*f*f)]
    for(let i=0;i<38;i++){
      let f=(t-.006*i)/.75
      if(f<0)break
      let [a,b]=rise(f);dot(c,a+S(i*8+t*3)*i*.12,b,3-i*.066,cream,1-i/38)
      if(!i)glow(c,a,b,29,tint,.9)
    }
  }else{
    let age=t-.75,alpha=Math.max(0,1-age/2.27)
    glow(c,x,y,k*(38+age*129),tint,.46*alpha**3)
    glow(c,x,y,35*k,cream,Math.max(0,.84-age*3.2))
    seed=other?22441:8122
    for(let i=0;i<(other?84:172);i++){
      const angle=2.399963*i, depth=rand()*2-1, distance=Math.sqrt(1-depth*depth),
       v=(i%4?240:140)*k*distance*(.79+rand()*.31),life=.95+rand()*1.39,
       h=age-rand()*.071,z=rand(),a=1-h/life
      if(h<=0||a<0)continue
      const fx=C(angle)*v,fy=S(angle)*v
      let col=i%4===0?'#ff819d':i%3===0?cream:tint
      const position=u=>{
        const travel=1-Math.exp(-1.92*u),persp=1/(1-depth*travel*.17)
        return [x+travel*fx*persp+u*u*8,y+travel*fy*persp+u*u*36*k]
      }
      let [xx,yy]=position(h)
      let strength=Math.min(1,a*1.7)*(.87+.13*C(i+h*14))
      let r=(1.2+z*2.2)*k*strength
      for(let j=0;j<5;j++){
        let [tx,ty]=position(Math.max(0,h-(j+1)*(.034+.022*z)))
        c.strokeStyle=col;c.globalAlpha=strength*(.68-j*.13);c.lineWidth=Math.max(.4,r*(.83-.14*j))
        c.beginPath();c.moveTo(xx,yy);c.lineTo(tx,ty);c.stroke()
        if(j===0){glow(c,xx,yy,11*k,col,strength*.5);dot(c,xx,yy,r,cream,strength)}
        if(i%3===0)dot(c,tx+S(i+j*2)*5,ty+5,.85,col,strength)
        xx=tx;yy=ty
      }
    }
  }
  c.globalAlpha=1;c.globalCompositeOperation='source-over'
}
function sight(c,t,x,y){
  let r=t<.8?35:Math.min(116,35+(t-.8)*106)
  if(lake&&t<1.58){
    c.save();c.translate(x+34*S((t-1.55)*2),y+(t-1.55)*122);c.rotate(t*2)
    glow(c,0,0,44,'#ff6295',.63)
    for(let i=0;i<5;i++){c.rotate(2*pi/5);dot(c,0,10,8,'#ffbad2')}
    dot(c,0,0,4,'#ffdd83');c.restore()
  }
  if(clean||t>1.55&&t<4.8)return
  c.save();c.translate(x,y);c.lineWidth=2.6;c.strokeStyle='#fff6d5'
  c.shadowColor='#0c1730';c.shadowBlur=5
  for(let i=0;i<4;i++){
    c.rotate(pi/2);c.beginPath();c.arc(0,0,r,-.21,.21);c.stroke();dot(c,r+7,0,2.3,'#ffcf83')
  }
  if(t<.8||t>=4.8)dot(c,0,0,2.7,'#ffffea')
  c.restore()
}
function frame(t){
  const energy=Math.max(0,Math.min(1,(t-1.54)*14))*Math.exp(-Math.max(0,t-1.83)*1.39)
  let c=ctx,[x,y]=aim
  c.save()
  if(zoom){c.translate(800,450);c.scale(2.65,2.65);c.translate(zoom===1?-512:-1088,-656)}
  c.drawImage(night,0,0);water(c,t,energy)
  if(auto){burst(c,t-.23,504,301,.61,true);burst(c,t-1.32,1116,274,.52,true)}
  burst(c,t-.8,x,y,1)
  c.drawImage(pier,0,0);halo(c,lamps)
  if(bought){
    c.save();c.translate(1160,828);c.transform(1,0,-.24,.57,0,0)
    c.fillStyle='#d19854';c.fillRect(-132,-63,264,126)
    c.fillStyle='#ffe4a5';for(let j=-55;j<=55;j+=5)c.fillRect(-126,j,252,1.4)
    c.fillStyle='#527774';for(let i of [-122,112])c.fillRect(i,-63,10,126)
    c.restore()
  }
  for(let a of [332,1268])glow(c,a,762,110,'#ff8e29',.29)
  let edge=c.createLinearGradient(0,732,0,900)
  edge.addColorStop(0,'#1b0b2800');edge.addColorStop(1,'#100c26a1')
  c.fillStyle=edge;c.fillRect(0,732,W,168)
  actors(t,energy);c.drawImage(gl.domElement,0,0)
  if(lake)for(let i=0;i<72;i++){
    let X=(i*211+S(t+i)*36)%1600,Y=(i*143+t*150)%900
    c.save();c.translate(X,Y);c.rotate(t+i);c.fillStyle='#ffbbd8';c.beginPath();c.ellipse(0,0,4,1.7,0,0,pi*2);c.fill();c.restore()
  }
  sight(c,t,x,y);c.restore()
  $('status').textContent=t<.8?'지금 발사':t<1.55?'상승 중':t<3.8?(lake?'벚꽃 적중   +20':'직접 발사   +10'):'발사 준비'
  $('score').textContent=(t>1.55?(lake?20:10):0).toString()
  $('progress').value=t
}
