// World units. Both palettes share the orthographic lens and seeds.
const W=1600,H=900,pi=Math.PI,S=Math.sin,C=Math.cos, tilt=.255, unit=80
const rgb=(a,b)=>cool?b:a
const px=(x,y,z)=>[800+unit*x,450-unit*(C(tilt)*y-S(tilt)*z)]
let seed=34, rand=()=> (seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296
const gl=new T.WebGLRenderer({alpha:true,antialias:true,preserveDrawingBuffer:true})
gl.setSize(W,H);gl.setClearColor(0,0)
const cam=new T.OrthographicCamera(-10,10,5.625,-5.625,.1,120)
cam.position.set(0,45*S(tilt),45*C(tilt));cam.lookAt(0,0,0)
const cache=new Map()
function geo(key,fn){if(!cache.has(key))cache.set(key,fn());return cache.get(key)}
let root,lamps,light,children,stage,bank,pier,night,waterline,materials=[]
function scene(fog=false){
  root=new T.Scene()
  if(fog)root.fog=new T.Fog(rgb(0x7e638c,0x827fc1),49,69)
  root.add(new T.HemisphereLight(rgb(0xffeadd,0xcddcff),rgb(0x613750,0x333060),rgb(1.23,1.34)))
  for(let [x,y,z,col,pow] of [[-8,9,2,rgb(0xffbc89,0x9bdfff),1.85],[5,4,-6,rgb(0xff9b54,0x64e8ff),3.4]]){
    let d=new T.DirectionalLight(col,pow);d.position.set(x,y,z);root.add(d)
  }
  return root
}
const group=(parent,x=0,y=0,z=0)=>{let g=new T.Group();parent.add(g);g.position.set(x,y,z);return g}
function mesh(p,g,c,x,y,z,lit=true,alpha=1){
  const m=lit?new T.MeshStandardMaterial({color:c,roughness:.86}):new T.MeshBasicMaterial({color:c,transparent:alpha<1,opacity:alpha,depthWrite:alpha===1})
  materials.push(m)
  const o=new T.Mesh(g,m);p.add(o);o.position.set(x,y,z);return o
}
function box(p,x,y,z,w,h,d,c,r=.04,lit=true){
  return mesh(p,geo([w,h,d,r].join('/'),()=>r?new T.RoundedBoxGeometry(w,h,d,1,r):new T.BoxGeometry(w,h,d)),c,x,y,z,lit)
}
function orb(p,x,y,z,a,b,d,c,lit=true,alpha=1){
  let o=mesh(p,geo('orb',()=>new T.SphereGeometry(1,18,13)),c,x,y,z,lit,alpha)
  o.scale.set(a,b,d);return o
}
function tube(p,x,y,z,t,b,h,c,n=16,lit=true){
  return mesh(p,geo([t,b,h,n,'c'].join('/'),()=>new T.CylinderGeometry(t,b,h,n)),c,x,y,z,lit)
}
function rope(p,points,r,c){
  let curve=new T.CatmullRomCurve3(points.map(a=>new T.Vector3(...a)))
  return mesh(p,geo(JSON.stringify([points,r]),()=>new T.TubeGeometry(curve,16,r,6,false)),c,0,0,0)
}
function point(p,x,y,z,c,power,range){
  const l=new T.PointLight(c,power,range,1.8);l.position.set(x,y,z);p.add(l);return l
}
function snapshot(){
  let out=surface();gl.render(root,cam);out.getContext('2d').drawImage(gl.domElement,0,0);return out
}
function lantern(p,x,y,z,r,red=false){
  let c=red?'#ff7755':rgb('#ffdc87','#ffdf9c')
  orb(p,x,y,z,r,r*1.25,r,c,false)
  for(let s of [-1,1])tube(p,x,y+s*r*1.2,z,r*.53,r*.53,r*.22,'#492532')
  for(let s of [-.55,0,.55])orb(p,x,y+r*s,z,r*Math.sqrt(1-s*s*.62)*1.01,.009,r*Math.sqrt(1-s*s*.62)*1.01,red?'#e35440':'#f39b49',false)
  tube(p,x,y-r*1.6,z,r*.08,r*.11,.7*r,'#dc3441')
  lamps.push([...px(x,y,z),r*290,c])
}
function pine(x,y,z,h){
  let col=rgb('#1f4046','#145366')
  tube(root,x,y+h*.22,z,.045,.07,h*.48,'#3f2943',7)
  for(let i=0;i<3;i++)tube(root,x,y+h*(.43+i*.2),z,.014,h*(.25-i*.047),h*.56,col,9)
}
function roof(x,y,z,w,h,c){
  let o=tube(root,x,y,z,.12*w,.78*w,h,c,4);o.rotation.y=pi/4
  box(root,x,y-h*.5,z,1.09*w,.065,1.09*w,rgb('#622e39','#29345b'),.02)
  box(root,x,y-h*.5-.05,z,1.03*w,.032,1.03*w,'#ffa959',0,false)
}
function house(x,z,w,h,tiers){
  const base=-2.87
  for(let i=0;i<tiers;i++){
    const y=base+i*h*1.16
    box(root,x,y+h*.45,z,w,h*.9,w*.82,rgb('#914e47','#4f568d'))
    for(let k=-1;k<=1;k++){
      box(root,x+w*k*.28,y+h*.51,z+w*.416,w*.15,h*.36,.055,k===0?'#ffd998':'#f09e68',0,false)
      box(root,x+w*k*.28,y+h*.51,z+w*.45,.025,h*.39,.028,'#602f35',0)
    }
    if(!i){
      let e=z+w*.45
      box(root,x,y+.07,e,w*1.12,.1,.21,'#452d3a',.012)
      for(let side of [-1,1]) box(root,x+side*w*.47,y+.45*h,e,.048,h*.9,.042,'#462a40',.01)
      if(Math.abs(x)>3&&Math.round(Math.abs(x)*10)%3===0)
        box(root,x-.22*w,y+1.18*h,z,.14,.52,.18,rgb('#643440','#384365'))
    }
    roof(x,y+h*1.13,z,w*1.2,h*.58,rgb('#71394a','#2b4978'))
    w*=.86
  }
  if(tiers>1)tube(root,x,base+h*tiers*1.16+.38,z,0,.063,.78,'#eea64e')
  lamps.push([...px(x,base+h*.55,z),65,'#ff9955'])
}
function farBank(){
  scene(true);seed=33; lamps=[]
  for(let j=0;j<2;j++)for(let i=-11;i<=11;i++){
    let h=(.32+rand()*.67)*(1+Math.abs(i)*.12)
    orb(root,i,-3.45,-15+j*3,1.4,h,1.8,j?rgb('#353057','#284779'):rgb('#5b3965','#443974'))
  }
  for(let side of [-1,1]){
    for(let i=0;i<30;i++){
      let x=side*(2+rand()*9)
      pine(x,-2.9,-10-rand()*2.4,.4+rand()*1.14)
    }
    for(let i=0;i<10;i++){
      let x=side*(1.7+i*.94)
      house(x,-9.2+rand()*.7,.54+rand()*.45,.42+rand()*.53,i===5?(side>0?3:2):(i===2&&side<0?2:1))
    }
  }
  // A gently curved footbridge gives the village a focal point beneath the burst.
  for(let i=-11;i<=11;i++){
    const x=i*.167,y=-2.92+.39*(1-(i/11)**2)
    box(root,x,y,-7.79,.174,.115,.48,rgb('#8f352b','#614059'),.018)
    if(i%2===0){
      tube(root,x,y+.15,-7.56,.028,.032,.34,'#502b3a',8)
      orb(root,x,y+.34,-7.56,.044,.045,.044,'#ffd788',false)
    }
    if(i===-8||i===8)lantern(root,x,y+.49,-7.56,.097)
  }
  for(let z of [-7.56,-8])rope(root,[[-1.84,-2.66,z],[0,-2.27,z],[1.84,-2.66,z]],.032,rgb('#fb6f43','#a1635c'))
  for(let i=-22;i<=22;i++){
    if(Math.abs(i)<3)continue
    let x=i*.5
    orb(root,x,-3.07,-8.65,.64,.23+rand()*.13,.58,rgb('#282542','#1d3553'))
    if(i%2===0)lantern(root,x,-2.75,-8.12,.049,i%4===0)
  }
  bank=snapshot();waterline=Math.round(px(0,-3,-8.15)[1]);night=sky(lamps)
}
function blossom(p,x,y,z,scale){
  let brown=rgb('#573241','#382746')
  let g=group(p,x,y,z);g.scale.setScalar(scale)
  rope(g,[[0,-2,0],[.09,.6,0],[-.28,2.3,0],[.2,4.1,0]],.18,brown)
  for(let i=0;i<13;i++){
    let X=(rand()-.5)*4.8,Y=3.5+rand()*1.64-Math.abs(X)*.3,Z=rand()*1.6
    rope(g,[[0,.45,0],[X*.32,1.8,Z*.48],[X*.85,2.45,Z*.76],[X,Y,Z]],.064,brown)
    for(let k=0;k<13;k++){
      let r=.18+rand()*.38
      orb(g,X+rand()-.5,Y+rand()-.5,Z+rand()-.5,r,r*.87,r,lake?['#ce517f','#ef89ac','#faaaba','#bd4671'][k%4]:['#214a4c','#245b59','#263e55','#306154'][k%4])
    }
  }
}
function deck(){
  seed=773;scene();lamps=[]
  const dark=rgb('#6e3130','#37395b'), wood=rgb('#87463a','#4f4266')
  for(let i=0;i<14;i++){
    let z=4.5+i*.66
    box(root,0,-2.74,z,21,.26,.65,i%2?wood:rgb('#834234','#46395e'),.046)
    for(let x=-9;x<=9;x+=3)orb(root,x+i%2*1.4,-2.607,z,.043,.01,.043,dark)
  }
  for(let side of [-1,1]){
    let x=side*8.5
    blossom(root,side*10.23,-2.55,2.1,1.6)
    for(let j=0;j<2;j++){
      let a=side*(5.85+j*2.28)
      tube(root,a,-2.05,4.43,.177,.19,1.51,dark)
      tube(root,a,-1.31,4.43,.19,.19,.085,wood)
      for(let i=0;i<3;i++)tube(root,a,-1.55+i*.07,4.43,.2,.2,.052,'#d49a5c')
      rope(root,[[a,-1.48,4.43],[a+side*1.15,-1.79,4.43],[a+side*2.29,-1.48,4.43]],.049,'#cf975b')
      if(!j)lantern(root,a,-1,4.43,.21)
    }
    tube(root,x,-.3,5.22,.075,.117,4.65,dark)
    box(root,x,1.91,5.22,1.82,.13,.17,wood)
    for(let i of [-1,1]){
      let a=x+i*.58
      tube(root,a,1.68,5.22,.017,.017,.4,dark)
      lantern(root,a,1.14,5.22,.31,i===side)
    }
    rope(root,[[x,1.91,5.22],[side*10,1.94,4],[side*11,2.56,3]],.025,dark)
    point(root,x,.91,5.65,0xff8335,5,4)
    point(root,side*5.85,-1.15,4.9,0xff9a37,4,3)
    for(let j=0;j<28;j++){
      let r=.18+rand()*.4
      orb(root,side*(8.18+2.4*rand()),-2.43+rand()*.3,5.55+rand()*2.9,r,r,r,'#246054')
    }
  }
  orb(root,0,-2.595,6.78,1.21,.012,1.03,0x0c091d,false,.36)
  for(let x of [-3.6,3.6])orb(root,x,-2.597,5.35,1.02,.013,.66,'#140e23',false,.51)
  box(root,0,-2.47,6.59,1.48,.26,1.18,dark,.075)
  for(let i of [-1,1])box(root,i*.51,-2.32,6.59,.12,.065,.97,'#e49947')
  tube(root,0,-1.97,6.59,.39,.45,.94,'#283054')
  for(let i of [-2,-1,1,2])tube(root,0,-1.94+i*.211,6.59,.437,.437,.056,'#f8ae48')
  tube(root,0,-1.503,6.59,.332,.332,.036,'#120e20')
  orb(root,0,-1.47,6.59,.075,.043,.07,'#ffe89f',false)
  lamps.push([...px(0,-1.46,6.59),39,'#ffac41'])
  pier=snapshot()
}
