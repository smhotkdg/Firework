function kid(side){
  const g=group(root,side*3.6,-2.55,5.36)
  const cloth=side<0?rgb('#368faf','#5671bc'):rgb('#ed5446','#e26a96'), hair=side<0?'#322435':'#4c2639'
  const skin='#ffb68b',sash=side<0?'#f49f36':'#f9bc61'
  g.rotation.y=side*.68
  orb(g,0,.14,0,.54,.211,.43,cloth)
  for(let s of [-1,1]){
    orb(g,s*.23,.17,-.47,.197,.176,.41,cloth)
    orb(g,s*.24,.095,-.84,.17,.117,.187,'#e5cda3')
  }
  const body=group(g,0,.16,0)
  tube(body,0,.365,0,.304,.467,.76,cloth,24)
  orb(body,0,.72,0,.34,.165,.328,cloth)
  tube(body,0,.251,0,.45,.478,.196,sash,24)
  if(side>0)for(let s of [-1,1])orb(body,s*.155,.268,.439,.198,.15,.102,sash).rotation.z=s*.41
  for(let i=0;i<5;i++)orb(body,(i-2)*.129,.52+(i%2)*.1,.346-Math.abs(i-2)*.042,.029,.029,.02,'#fff0ba')
  const arms=[]
  for(let s of [-1,1]){
    let arm=group(body,s*.309,.665,0)
    orb(arm,0,-.237,0,.182,.306,.186,cloth)
    orb(arm,0,-.517,0,.133,.144,.134,skin)
    arms.push(arm)
  }
  const head=group(body,0,.967,0)
  orb(head,0,.207,0,.538,.515,.511,skin)
  for(let s of [-1,1]){
    orb(head,s*.514,.189,0,.103,.125,.089,skin)
    orb(head,s*.237,.17,-.46,.042,.069,.029,'#342030')
    orb(head,s*.344,.078,-.38,.073,.046,.036,'#fa7b6a')
  }
  orb(head,0,.406,.048,.584,.478,.558,hair)
  orb(head,0,.29,.206,.538,.43,.394,hair)
  for(let i=-5;i<=5;i++){
    let a=i*.36
    orb(head,.476*S(a),.253+.037*C(i*2),.414*C(a),.123,.24,.145,hair)
  }
  if(side>0){
    orb(head,.156,.856,.148,.266,.271,.279,hair)
    for(let i=0;i<5;i++)orb(head,.418+.104*S(1.257*i),.56+.101*C(1.257*i),.406,.074,.074,.062,'#ff6978')
    orb(head,.418,.56,.453,.065,.065,.05,'#ffe4a9')
  }else{
    for(let i=-1;i<=1;i++)orb(head,i*.152,.794,.016,.128,.139,.172,hair)
    tube(head,0,.425,.055,.601,.595,.086,'#5bc1bc',30)
    orb(head,-.454,.403,.429,.103,.102,.093,'#f8bd63')
  }
  return (time,hit)=>{
    let breathe=S(time*2+side)
    head.rotation.x=.2+.026*breathe+hit*.19
    head.rotation.y=side*(.18+.09*hit)
    body.position.y=.16+.012*breathe+hit*.086
    body.rotation.z=side*.043*breathe
    arms.forEach((arm,i)=>{arm.rotation.z=(i*2-1)*(.27+hit*((side<0)===!!i?2.63:.28)+hit*.12*S(time*15));arm.rotation.x=.74-hit*.47})
  }
}
function build(){
  materials.forEach(m=>m.dispose());materials=[]
  farBank();deck()
  stage=scene()
  children=[kid(-1),kid(1)]
  point(root,0,-1,6,0xffa340,4,7)
  light=point(root,0,2,2,rgb(0xffb358,0x87fbff),2,15)
}
function actors(t,energy){
  children.forEach((animate,i)=>animate(t,Math.min(1,energy*(1-.18*i))))
  light.intensity=7+energy*116
  gl.render(stage,cam)
}
