let i=0;
const $=s=>document.querySelector(s), t=a=>a[i], L=(en,fa)=>i?fa:en;
const sec=(id,h,body)=>`<section id="${id}"><h2>${h}</h2>${body}</section>`;
function render(){
 const S=SITE, root=document.documentElement;
 root.lang=L('en','fa'); root.dir=L('ltr','rtl');
 $('#name').textContent=t(S.name); $('#lang').textContent=L('فارسی','English');
 const nav=[['about','About','درباره من'],['education','Education','تحصیلات'],['research','Research','پژوهش'],['skills','Skills','مهارت‌ها'],['software','Software','نرم‌افزار'],['publications','Publications','مقالات'],['activities','Activities','سوابق'],['contact','Contact','تماس']];
 const h=Object.fromEntries(nav.map(n=>[n[0],n[i+1]]));
 $('#nav').innerHTML=nav.map(n=>`<a href="#${n[0]}">${n[i+1]}</a>`).join('');
 $('#main').innerHTML=`<div class="hero"><div><h1>${L('Exploring Water Resources Through Modeling, Simulation &amp; Innovation','کاوش منابع آب با مدل‌سازی، شبیه‌سازی و نوآوری')}</h1><p dir="ltr">Water Resources Engineer | Researcher | Software Developer</p><a class="btn" href="#research">${L('See my research','پژوهش‌های من')}</a></div>
 <figure>${S.photo?`<img src="${S.photo}" alt="${t(S.name)}">`:`<span>${L('Portrait','تصویر پرتره')}</span>`}</figure>
 <svg viewBox="0 0 1200 220" preserveAspectRatio="none" aria-hidden="true"><g>${[30,55,95,140,100,60,35].map((v,k)=>`<rect x="${120+k*34}" width="22" height="${v*.6}"/>`).join('')}</g><path pathLength="1" d="M0 200C200 198 300 195 390 120S500 40 560 80S720 180 1200 196"/></svg></div>`
 +sec('about',h.about,`<p class="lead">${t(S.about)}</p>`)
 +sec('education',h.education,`<ol>${S.education.map(e=>`<li><h3>${t(e[0])}</h3><small>${t(e[1])}</small><p>${t(e[2])}</p></li>`).join('')}</ol>`)
 +sec('research',L('Research interests','علایق پژوهشی'),`<div class="grid lines">${S.interests.map(x=>`<article><i aria-hidden="true">${x[0]}</i><h3>${x[1+i]}</h3><p>${x[3+i]}</p></article>`).join('')}</div><h2>${L('Research projects','پروژه‌های پژوهشی')}</h2><div class="grid">${S.projects.map((p,k)=>`<article class="card"><div class="art a${k%2}"></div><small>${t(p.status)}</small><h3>${t(p.title)}</h3><p>${t(p.text)}</p><ul dir="ltr">${p.tags.map(g=>`<li>${g}</li>`).join('')}</ul></article>`).join('')}</div>`)
 +sec('skills',h.skills,`<div class="grid">${S.skills.map(g=>`<article><h3>${t(g[0])}</h3><ul dir="ltr">${Object.entries(g[1]).map(([n,l])=>`<li class="l${l}">${n} · ${['[level]','Proficient','Working knowledge','Learning'][l]}</li>`).join('')}</ul></article>`).join('')}</div>`)
 +sec('software',h.software,`<div class="split"><figure class="shot">${S.shot?`<img loading="lazy" src="${S.shot}" alt="SaatClock">`:`<span>${L('SaatClock screenshot','تصویر محیط SaatClock')}</span>`}</figure><div><h3>SaatClock – Windows Screensaver</h3><p>${L('A customisable clock screensaver for Windows, designed to be attractive and simple: modern interface, time and date, Persian calendar, visual themes and selectable backgrounds.','اسکرین‌سیور ساعت قابل شخصی‌سازی برای ویندوز: رابط مدرن، نمایش ساعت و تاریخ، تقویم شمسی، تم‌های بصری و انتخاب پس‌زمینه.')}</p><p dir="ltr">C# · .NET Framework 4.8</p><a class="btn" href="https://github.com/ali-alizadeh-lab/SaatClock">View on GitHub</a></div></div>`)
 +sec('publications',h.publications,S.publications.map(p=>`<article><small>${t(p.type)} · ${p.year}</small><h3>${p.title}</h3><p>${p.authors}. <em>${p.venue}</em></p><p>${p.abstract}</p><a href="${p.link}">DOI / PDF</a></article>`).join('')||`<p>${L('No publications listed yet.','هنوز مقاله‌ای ثبت نشده است.')}</p>`)
 +sec('activities',h.activities,`<div class="grid">${Object.entries(S.activities).map(([k,v])=>`<article><h3>${k.split('|')[i]}</h3>${v.map(a=>`<p><b>${t(a[0])}</b><br>${t(a[1])}</p>`).join('')||`<p>[${L('To be added','افزوده می‌شود')}]</p>`}</article>`).join('')}</div>`)
 +sec('contact',h.contact,`<div class="grid">${Object.entries(S.contact).map(([k,v])=>v?`<a class="btn" href="${k==='Email'?'mailto:':''}${v}">${k}</a>`:`<span class="btn off">${k}: [${L('add','افزودن')}]</span>`).join('')}</div>`);
}
const open=o=>{$('#nav').classList.toggle('open',o);$('#menu').setAttribute('aria-expanded',o)};
$('#menu').onclick=()=>open(!$('#nav').classList.contains('open'));
$('#nav').onclick=()=>open(false);
$('#lang').onclick=()=>{i=1-i;render()};
render();
