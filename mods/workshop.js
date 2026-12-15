'use strict'
;(() => {
  const get = id => document.getElementById(id)
  const make = (tag, text, cls) => {
    const node = document.createElement(tag)
    if (text !== undefined) node.textContent = text
    if (cls) node.className = cls
    return node
  }
  const link = (href, text, cls = 'text-link') => {
    const node = make('a', text, cls)
    const url = new URL(href, location.href)
    if (url.protocol !== 'https:' && url.origin !== location.origin) throw Error('Untrusted link')
    node.href = href
    if (url.origin !== location.origin) {
      node.target = '_blank'
      node.rel = 'noopener noreferrer'
    }
    return node
  }
  function image(src, alt) {
    const img = make('img')
    img.src = src
    img.alt = alt
    return img
  }
  function selectOptions(select, values) {
    for (const name of [...new Set(values)].sort((a,b) => a.localeCompare(b, 'zh-CN'))) {
      const option = make('option', name)
      option.value = name
      select.append(option)
    }
  }
  function list(tag, values) {
    const node = make(tag)
    for (const item of values) node.append(make('li', item))
    return node
  }
  function info(title) {
    const node = make('section', undefined, 'info')
    node.append(make('h2', title))
    get('detail').append(node)
    return node
  }
  const collection = window.MDF_MODS
  const params = new URLSearchParams(location.search)
  const input = get('search'), game = get('game'), type = get('type'), order = get('sort')
  const catalog = get('catalog')
  const fileSize = n => n >= 1048576 ? (n / 1048576).toFixed(1) + ' MB' : Math.max(1,Math.ceil(n / 1024)) + ' KB'
  const describe = m => m.game + ' · ' + m.type
  function filters() {
    let query = new URLSearchParams()
    for (const el of [input,game,type,order]) {
      if (el.value && (el !== order || el.value !== 'new')) query.set(el.id, el.value)
    }
    return query
  }
  const route = query => query.toString() ? '?' + query.toString() : './'
  function display(update) {
    const keywords = input.value.trim().toLocaleLowerCase().split(/\s+/)
    const data = collection.filter(m => {
      const haystack = [m.title,m.game,m.type,m.summary].join(' ').toLocaleLowerCase()
      return (!game.value || m.game === game.value) && (!type.value || m.type === type.value) &&
        keywords.every(word => haystack.includes(word))
    }).sort((a,b) => order.value === 'az'
       ? a.title.localeCompare(b.title,'zh-CN')
       : b.versions[0].date.localeCompare(a.versions[0].date) || a.title.localeCompare(b.title,'zh-CN'))
    const q = filters()
    if (update && /^https?:$/.test(location.protocol)) history.replaceState(null,'',route(q))
    catalog.replaceChildren()
    get('count').textContent = data.length === collection.length ? data.length+' 件作品' : data.length+' / '+collection.length+' 件作品'
    get('empty').hidden = collection.length > 0
    get('noResults').hidden = !collection.length || data.length !== 0
    document.querySelector('.filters').hidden = !collection.length
    for (const m of data) {
      const v = m.versions[0]
      const target = new URLSearchParams(q)
      target.set('mod',m.id)
      const card = link(route(target),undefined,'card')
      const img = image(m.images[0],'')
      img.loading = 'lazy'
      const text = make('div',undefined,'content')
      const meta = make('div',undefined,'meta')
      meta.append(make('span',v.version),make('time',v.date))
      text.append(make('div',describe(m),'taxonomy'),make('h3',m.title),make('p',m.summary),meta)
      card.append(img,text)
      catalog.append(card)
    }
  }
  function library() {
    selectOptions(game,collection.map(m=>m.game))
    selectOptions(type,collection.map(m=>m.type))
    for (const el of [input,game,type,order]) {
      if (params.has(el.id)) el.value = params.get(el.id)
      if (!el.value) el.value = el === order ? 'new' : ''
      el.addEventListener(el===input ? 'input' : 'change',()=>display(true))
    }
    get('reset').onclick=()=>{
      input.value=game.value=type.value=''
      order.value='new'
      display(true)
      input.focus()
    }
    display(false)
  }
  function gallery(m) {
    const dialog = get('lightbox')
    const button = make('button',undefined,'viewer')
    button.append(image(m.images[0],m.title+' 效果预览'),make('span','放大查看 · '+m.images.length+' 张'))
    let current = 0
    function show(n) {
      current = (n + m.images.length) % m.images.length
      get('large').src=m.images[current]
      get('large').alt=m.title+' 预览图 '+(current+1)
      get('number').textContent=(current+1)+' / '+m.images.length
    }
    get('prev').hidden=get('next').hidden=m.images.length===1
    get('prev').onclick=()=>show(current-1)
    get('next').onclick=()=>show(current+1)
    button.onclick=()=>{show(0);dialog.showModal()}
    dialog.querySelector('.close').onclick=()=>dialog.close()
    dialog.onkeydown=e=>{
      if(e.key==='ArrowLeft') show(current-1)
      if(e.key==='ArrowRight') show(current+1)
    }
    return button
  }
  function download(v,cls) {
    const anchor = link(v.download,'下载 '+v.version+(v.size?' · '+fileSize(v.size):''),cls)
    if(v.download.startsWith('files/'))anchor.download=''
    return anchor
  }
  function detail(m) {
    const page = get('detail')
    get('library').hidden=true
    page.hidden=false
    params.delete('mod')
    page.append(link(route(params),'← 返回作品库','back'))
    if(!m){
      document.title='找不到作品 · MDF Studio'
      const h = make('h1','该作品尚未发布或已下架')
      h.id = 'name'
      page.append(h)
      return
    }
    document.title=m.title+' · '+m.game+' · MDF Studio'
    const latest=m.versions[0]
    const panel=make('div',undefined,'lead'), copy=make('div')
    const title=make('h1',m.title)
    title.id='name'
    copy.append(make('div',describe(m),'taxonomy'),title,make('p',m.summary,'summary'),
      make('p',latest.version+' · '+latest.date+' 更新','compatible'),
      make('p','适配 '+latest.compatibility,'compatible'))
    const controls=make('div',undefined,'controls')
    if(latest.download) controls.append(download(latest,'primary'))
    if(m.workshop) controls.append(link(m.workshop,'前往 Steam 创意工坊 ↗',latest.download?'external':'primary'))
    copy.append(controls)
    const resources=make('div',undefined,'resources')
    for(const [key,label] of [['video','演示视频'],['source','查看源码'],['feedback','反馈问题']]) {
      if(m[key])resources.append(link(m[key],label+' ↗'))
    }
    if(resources.childNodes.length)copy.append(resources)
    panel.append(gallery(m),copy)
    page.append(panel)
    if(m.description) info('功能介绍').append(make('p',m.description))
    if(m.dependencies?.length) info('前置依赖').append(list('ul',m.dependencies))
    info('安装说明').append(list('ol',m.install))
    const changes=info('版本与更新记录')
    m.versions.forEach((v,i)=>{
      const box=make('section',undefined,'release')
      const name=make('h3',v.version)
      if(!i)name.append(make('small','最新版'))
      box.append(name,make('p',v.date+' · 适配 '+v.compatibility),list('ul',v.changes))
      if(v.download)box.append(download(v))
      if(v.sha256){
        const hash=make('details')
        hash.append(make('summary','查看 SHA-256 校验值'),make('code',v.sha256))
        box.append(hash)
      }
      changes.append(box)
    })
  }
  try{
    if(!Array.isArray(collection)) throw Error('Catalog missing')
    if(params.has('mod'))detail(collection.find(m=>m.id===params.get('mod')))
    else library()
  } catch(error){
    get('detail').hidden=get('library').hidden=true
    get('problem').hidden=false
    console.error(error)
  }
})()
