const byId = id => document.getElementById(id)
function highScore(){
  try{
    const score = Number(localStorage.getItem('zbest'))
    if(Number.isSafeInteger(score) && score >= 0) byId('score').textContent=String(score).padStart(6,'0')
  }catch{}
}
highScore()
addEventListener('pageshow',highScore)
addEventListener('storage',highScore)

for (const dlg of document.querySelectorAll('dialog')) {
  dlg.querySelector('.close').onclick=()=>dlg.close()
  dlg.onclick=e=>{
    if(e.target!==dlg)return
    const r=dlg.getBoundingClientRect()
    if(e.clientX<r.left||e.clientX>r.right||e.clientY<r.top||e.clientY>r.bottom)dlg.close()
  }
}
const devices = document.querySelectorAll('[data-how]')
function choose(how){
  for(const b of devices){
    const on=b.dataset.how===how
    b.setAttribute('aria-pressed',String(on))
    byId(b.dataset.how).hidden=!on
  }
}
devices.forEach(b=>b.onclick=()=>choose(b.dataset.how))
byId('guide').onclick=()=>{
  choose(matchMedia('(pointer:coarse)').matches?'mobile':'desktop')
  byId('manual').showModal()
}
const shots = [...document.querySelectorAll('.shots button')]
let index=0
function show(i){
  index=(i+shots.length)%shots.length
  const img=shots[index].querySelector('img')
  byId('large').src=img.src
  byId('large').alt=img.alt
  byId('caption').textContent=img.alt
  byId('number').textContent=(index+1)+' / '+shots.length
}
shots.forEach((b,i)=>b.onclick=()=>{show(i);byId('lightbox').showModal()})
byId('next').onclick=()=>show(index+1)
byId('prev').onclick=()=>show(index-1)
byId('lightbox').onkeydown=e=>{
  if(e.key==='ArrowRight')show(index+1)
  if(e.key==='ArrowLeft')show(index-1)
}
let timer
byId('invite').onclick=async()=>{
  const url=new URL('./',location.href).href
  if(navigator.share){
    try{await navigator.share({title:document.title,url});return}
    catch(e){if(e.name==='AbortError')return}
  }
  try{
    await navigator.clipboard.writeText(url)
    const toast=document.querySelector('.toast')
    toast.textContent='游戏厅链接已复制'
    clearTimeout(timer)
    timer=setTimeout(()=>toast.textContent='',2300)
  }catch{
    const input=byId('copy').querySelector('input')
    input.value=url
    byId('copy').showModal()
    input.select()
  }
}

const mapButtons = [...document.querySelectorAll('[data-map]')]
function showMap(name){
  const id=name==='roof'?'roof':'street'
  for(const button of mapButtons)button.setAttribute('aria-pressed',String(button.dataset.map===id))
  for(const link of document.querySelectorAll('.actions a')){
    const u=new URL(link.href)
    u.searchParams.set('map',id)
    link.href=u.href
  }
}
function restoreMap(){
  try {showMap(localStorage.getItem('zmap'))} catch {showMap('street')}
}
mapButtons.forEach(button=>button.onclick=()=>{
  showMap(button.dataset.map)
  try{localStorage.setItem('zmap',button.dataset.map)}catch{}
})
restoreMap()
addEventListener('pageshow',restoreMap)
addEventListener('storage',e=>{if(e.key==='zmap')restoreMap()})
