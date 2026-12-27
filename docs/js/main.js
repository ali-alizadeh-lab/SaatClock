// [fa name, en name, fa text, en text]
const F=[
['علوم','Science','فعال در آموزش و پژوهش از ۱۳۳۴.','Active since 1955.'],
['کشاورزی','Agriculture','تأسیس ۱۳۳۴.','Founded 1955.'],
['مهندسی مواد و عمران','Materials and Civil Engineering','ریشه در دانشکده مهندسی ۱۳۴۳.','Rooted in the 1964 Faculty of Engineering.'],
['مهندسی مکانیک','Mechanical Engineering','علوم و کاربردهای مکانیک.','Mechanics and its applications.'],
['مهندسی برق و کامپیوتر','Electrical and Computer Engineering','برق، رایانه و فناوری‌های وابسته.','Electricity, computing and related technology.'],
['مهندسی شیمی، نفت و گاز','Chemical, Petroleum and Gas Engineering','مواد، فرایندها و صنایع انرژی.','Materials, processes and energy industries.'],
['دامپزشکی','Veterinary Medicine','تأسیس ۱۳۴۸؛ دومین در ایران پس از دانشگاه تهران.','Founded 1969; Iran’s second, after Tehran.'],
['ادبیات و علوم انسانی','Letters and Humanities','ادبیات در شهر حافظ.','Letters in the city of Hafez.'],
['اقتصاد، مدیریت و علوم اجتماعی','Economics, Management and Social Sciences','اقتصاد، مدیریت و جامعه.','Economy, management and society.'],
['حقوق و علوم سیاسی','Law and Political Science','آغاز با رشته حقوق در ۱۳۵۶.','Began with law in 1977.'],
['الهیات و معارف اسلامی','Theology and Islamic Studies','مطالعات دینی و اسلامی.','Religious and Islamic studies.'],
['علوم تربیتی و روان‌شناسی','Education and Psychology','آموزش و روان‌شناسی.','Education and psychology.'],
['هنر و معماری','Art and Architecture','هنر و معماری با پشتوانه میراث فارس.','Art and architecture informed by Fars heritage.'],
['فناوری‌های نوین','Modern Technologies','رشته‌های میان‌رشته‌ای.','Interdisciplinary fields.'],
['کشاورزی و منابع طبیعی داراب','Darab Agriculture and Natural Resources','تأسیس ۱۳۶۷ در داراب.','Founded 1988 in Darab.']];
const $=s=>document.querySelector(s),d=document.documentElement;
let en=false;
function cards(){
  $('#cards').replaceChildren(...F.map(f=>{
    const b=document.createElement('button');b.className='card';
    b.innerHTML=`<span aria-hidden="true">۞</span><b>${f[en?1:0]}</b>`;
    b.onclick=()=>{$('#info h3').textContent=f[en?1:0];$('#info p').textContent=f[en?3:2];$('#info').showModal()};
    return b}));
}
$('#lang').onclick=()=>{
  en=!en;d.lang=en?'en':'fa';d.dir=en?'ltr':'rtl';$('#lang').textContent=en?'فا':'EN';
  document.querySelectorAll('[data-en]').forEach(e=>{e.dataset.fa??=e.textContent;e.textContent=e.dataset[en?'en':'fa']});
  cards();
};
const menu=o=>{$('#nav').classList.toggle('open',o);$('#menu').setAttribute('aria-expanded',o)};
$('#menu').onclick=()=>menu(!$('#nav').classList.contains('open'));
$('#nav').onclick=()=>menu(false);
addEventListener('keydown',e=>e.key==='Escape'&&menu(false));
cards();
