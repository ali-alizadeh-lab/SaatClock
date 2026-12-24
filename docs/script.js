const $=s=>document.querySelector(s),$$=s=>[...document.querySelectorAll(s)],root=document.documentElement;
$$('.dl').forEach(a=>a.href='https://github.com/ali-alizadeh-lab/SaatClock/releases/download/v2.0.1/SaatClock-v2.0.1-Windows.zip');
const clock=$('#clock'),half=(c,v)=>`<span class="h ${c}"><b>${v}</b></span>`,card=v=>half('u',v)+half('l',v);
clock.innerHTML='<span class="d"></span><span class="d"></span><span class="sep">:</span><span class="d"></span><span class="d"></span>';
const digits=$$('.d');
function tick(){const n=new Date(),s=[n.getHours(),n.getMinutes()].map(x=>String(x).padStart(2,'0')).join('');
digits.forEach((d,i)=>{const v=s[i],o=d.dataset.v;if(v===o)return;d.dataset.v=v;
d.innerHTML=o===undefined?card(v):half('u',v)+half('l',o)+half('u fu',o)+half('l fl',v);
clearTimeout(d.t);d.t=setTimeout(()=>d.innerHTML=card(v),650)});
clock.setAttribute('aria-label',s.slice(0,2)+':'+s.slice(2));setTimeout(tick,1000-Date.now()%1000)}tick();
$('#skin').onclick=()=>clock.classList.toggle('ivory');
const texts=$$('[data-fa]');texts.forEach(e=>e.dataset.en=e.textContent);
function setLang(l){root.lang=l;root.dir=l==='fa'?'rtl':'ltr';texts.forEach(e=>e.textContent=e.dataset[l]);$('#lang').textContent=l==='fa'?'English':'فارسی';try{localStorage.setItem('lang',l)}catch{}}
let saved;try{saved=localStorage.getItem('lang')}catch{}setLang(saved==='fa'?'fa':'en');
$('#lang').onclick=()=>setLang(root.lang==='fa'?'en':'fa');
const nav=$('#nav'),menu=$('#menu'),toggle=o=>{nav.classList.toggle('open',o);menu.setAttribute('aria-expanded',o)};
menu.onclick=()=>toggle(!nav.classList.contains('open'));nav.onclick=e=>{if(e.target.closest('a'))toggle(false)};
addEventListener('keydown',e=>{if(e.key==='Escape')toggle(false)});
addEventListener('scroll',()=>$('header').classList.toggle('scrolled',scrollY>20),{passive:true});
const box=$('#box');$$('.gallery button').forEach(b=>b.onclick=()=>{const i=b.firstElementChild;Object.assign(box.querySelector('img'),{src:i.src,alt:i.alt});box.showModal()});box.onclick=()=>box.close();
$('#year').textContent=new Date().getFullYear();
if('IntersectionObserver'in window){const io=new IntersectionObserver(es=>es.forEach(e=>{if(e.isIntersecting){e.target.classList.add('seen');io.unobserve(e.target)}}));$$('section:not(.hero)').forEach(s=>io.observe(s));root.classList.add('js')}
