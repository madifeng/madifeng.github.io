// Draw the city at half resolution for a crisp pixel-art skyline.
(() => {
  const g = document.getElementById('sky').getContext('2d')
  let seed = 797
  const random = n => (seed = (Math.imul(seed,1664525) + 1013904223)>>>0) / 4294967296 * n | 0
  const box = (x,y,w,h,c) => {g.fillStyle=c; g.fillRect(Math.round(x),Math.round(y),w,h)}
  function grad(y,h,colors){
    let f=g.createLinearGradient(0,y,0,y+h)
    colors.forEach((color,i)=>f.addColorStop(i/(colors.length-1),color))
    box(0,y,400,h,f)
  }
  grad(0,180,['#1a1b46','#4b3c7a','#c05978','#ff9368','#ffcc84'])
  for(let i=0;i<148;i++)box(random(400),random(110),1,1,['#ffffda','#ffa17e','#ffffff73'][random(3)])
  for(const [x,y] of [[275,22],[194,43],[344,69],[382,12],[116,24],[32,21]]){
    box(x-2,y,5,1,'#ffe5b983');box(x,y-2,1,5,'#ffe5b983');box(x,y,1,1,'#ffeff7')
  }
  const sun=(r,c)=>{
    for(let i=-r;i<=r;i++){
      let dx=Math.round(Math.sqrt(r*r-i*i))
      box(252-dx,87+i,2*dx,1,c)
    }
  }
  sun(113,'#ff78651a');sun(96,'#ff875017');sun(86,'#ff96661f');sun(77,'#ffa04838');sun(71,'#ffb2548a')
  let f=g.createLinearGradient(0,20,0,154)
  f.addColorStop(0,'#fff5be');f.addColorStop(.46,'#ffcf67');f.addColorStop(1,'#ff7358');sun(68,f)
  for(let i=0;i<6;i++)box(184,85+i*9,136,1+i,'#f06b5cd4')
  for(const [x,y,w] of [[166,55,45],[105,60,86],[304,68,85],[283,72,51],[84,91,112],[129,97,91],[342,86,64],[269,114,100]]){
    box(x,y,w,2,'#f78775cf');box(x+w*.35,y-2,Math.round(w*.55),2,'#f78775cf')
    box(x-4,y+4,Math.round(w*.6),1,'#ffc081da')
  }
  // Layered rooftops, aerials, illuminated windows and a foreground fence.
  for(let d=0;d<3;d++){
    let x=-5
    while(x<400){
      const w=9+random(14)+d*4
      const y=104+random(36)+d*9-(x<145||x>314?random(53):0)
      const c=['#87456b','#4a3860','#202344'][d]
      box(x,y,w,190-y,c)
      if(random(4))box(x+2,y-5,w-8,5,c)
      if(random(3)===0){
        let h=random(22)+12
        box(x+6,y-h,1,h,c); box(x+5,y-h,3,2,'#ff8367')
      }
      box(x,y,2,185-y,['#b1596a','#8a4868','#48385a'][d])
      for(let k=x+4;k<x+w-1;k+=4)
       for(let j=y+4;j<179;j+=6)
        if(random(6)<3)box(k,j,random(2)+1,3,['#ffb376','#fe906c','#ed7176','#695e98','#68c6cc'][random(5)]+['60','a1','dd'][d])
      x+=w-1
    }
  }
  for(let i=0;i<3;i++)for(let x=0;x<401;x++){
    let y=11+i*4+Math.sin(x/400*Math.PI)*(28-i*4)-x*.083
    box(x,y,1,1,'#151a3b')
  }
  for(const x of [73,354]){
    box(x,5,4,177,'#161b35');box(x-10,16,24,3,'#191c3c')
    for(let i=-8;i<=10;i+=6)box(x+i,12,2,4,'#161b35')
    box(x-5,29,14,23,'#141936');box(x-4,29,9,22,'#312747')
    box(x-5,29,14,2,'#805066')
  }
  for(let x=0;x<400;x+=46)box(x,145,3,35,'#171c33')
  for(let y of [147,158,170])box(0,y,400,2,'#151b36')
  box(0,177,400,4,'#161c36');box(0,177,400,1,'#fb8275')
  grad(181,69,['#433453','#1c233e','#0b1529'])
  for(let i=-14;i<=14;i++)for(let y=0;y<70;y++)box(240+i*(27+y*.6),181+y,1,1,'#10142f9c')
  for(let y of [186,196,211,235]){
    box(0,y,400,1,'#0c152a');box(0,y+1,400,1,'#90557751')
  }
  for(let i=0;i<54;i++){
    let x=random(400),y=100+random(142)
    box(x,y,1+random(2),1,['#ffa467','#ffd98c','#fff0a9','#f27572'][random(4)])
  }
})()
