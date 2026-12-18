import sampleModule from '../../warehouse-first-visit.module.json';
import site from 'virtual:warehouse-site';
import { createSession, changeSession, variant, taskOf, report, outcomeNames, resultNames, csvReport, localRecords, recordKey, RECORD_PREFIX, interactionNames } from './session.js';
import { initViewer } from './viewer.js';
import { places } from './bay.js';

const $=id=>document.getElementById(id);
const headings=['Choose your route','Mark where you stop','File the incident ticket'];
const shortNames=['Pedestrian route','Blocked walkway','Reporting point'];
const moduleData=site?.module??sampleModule;
const editionPath=new URL('./',document.baseURI).pathname;
function belongsToEdition(key,s) {
  return s.module?.module_id===moduleData.module_id && s.module.environment_id===moduleData.environment_id
    && s.site?.name===site?.name && key===recordKey(editionPath,s);
}
let surface='desktop_controls';
const destinations=site?.destinations??{practice:'Bench A',assessment:'Bench B'};
const siteStatus=site ? (site.approval?'Site instructions · '+site.approval:'Draft site instructions') : 'Training demo · Fictional workplace';
const pilotBuild=['pilot','site'].includes(import.meta.env.MODE);
if(site) {
  document.querySelector('.foot > span').textContent=siteStatus;
  document.querySelector('.foot a').remove();
  document.title='First Shift · '+site.name;
}
if (pilotBuild) $('capture-link').remove();
else {
  const query = new URLSearchParams(location.search);
  if (['practice','room-preview','inspect'].some(key => query.has(key))) {
    location.replace('./room.html' + location.search + location.hash);
  }
}

let screen='home', current=null, selected=null, hint='', viewpoint=null, detail=0, latest=[], listFailed=false;
let activeSince=null, renderViewer, vm, locked=false, pausePending=false, toastTimer, recordsPage=0;
const now=()=>new Date().toISOString();
const idLabel=s=>s.id.slice(0,8).toUpperCase();
const dateLabel=t=>new Date(t).toLocaleString('en-GB',{day:'numeric',month:'short',year:'numeric',hour:'2-digit',minute:'2-digit'});
const button=(id,label,kind='',extras={})=>({id,label,kind,...extras});
const node=(tag,cls,text)=>{
  const e=document.createElement(tag); if(cls) e.className=cls;
  if(text!=null) e.textContent=text; return e;
};
function notice(message) {
  $('notice').textContent=message;
  clearTimeout(toastTimer); toastTimer=setTimeout(()=>$('notice').textContent='',6500);
}
function getRecords() {
  try { latest=localRecords(localStorage,RECORD_PREFIX,belongsToEdition); listFailed=false; }
  catch { latest=[]; listFailed=true; }
}

function clearSelection() { selected=null; hint=''; viewpoint=null; }
function elapsed() { return activeSince===null?0:performance.now()-activeSince; }
function clockState() {
  if(screen==='session' && current?.status==='in_progress' && (!document.hidden || surface==='immersive_vr')) activeSince??=performance.now();
  else activeSince=null;
}
async function writeRecord(next,base) {
  const key=recordKey(editionPath,next);
  const write=()=>{
    const raw=localStorage.getItem(key);
    const saved=raw && JSON.parse(raw);
    if((base && saved?.revision!==base.revision) || (!base && saved)) {
      current=saved||null; clearSelection();
      screen=current?.status==='in_progress'?'paused':current?'record':'home';
      throw Error('This session changed in another tab. The latest saved record is open.');
    }
    localStorage.setItem(key,JSON.stringify(next));
  };
  try {
    if(navigator.locks) await navigator.locks.request(key,write); else write();
  } catch(e) {
    if(e.name==='QuotaExceededError'||e.name==='SecurityError') throw Error('Session storage is unavailable. Enable storage or free space on this device, then try again.');
    throw e;
  }
  current=next; activeSince=null;
}
async function save(action,value) {
  if(!current) return;
  const next=changeSession(current,action,value,now(),elapsed(),surface);
  if(next!==current) await writeRecord(next,current);
}
function viewModel() {
  const m={eyebrow:'Site induction',title:'',body:[],buttons:[],choices:[],rows:[],rules:[],targets:[],anchor:'overview',obstacle:null,highlight:null,selected:null};
  const s=current;
  if(screen==='home') {
    const open=latest.find(r=>r.status==='in_progress');
    Object.assign(m,{eyebrow:'Visitor training  /  Module 01',title:'Warehouse induction',
      body:site?['Practise your first visit to '+site.name+'. Find your assigned destination, respond to a blocked walkway and locate the reporting point.']:['Make your first visit to the training bay. Find your bench, decide where to stop when the route is blocked, and locate the person who handles the report.'],
      facts:['3 decisions','6–8 min'],listTitle:'What you will do',
      rows:site?[['Site briefing',site.name],['Guided practice',destinations.practice],['Assessment',destinations.assessment]]:
        [['Find your assigned bench','Choose a gate'],['Stop at a blocked walkway','Place your marker'],['Report the obstruction','File a ticket']],
      xrBody:siteStatus+'. Practise three decisions at '+destinations.practice+', then try '+destinations.assessment+'. Point at a control with either hand and press the trigger to select it.',
      buttons:[button(open?'resume:'+open.id:'start',open?'Resume induction':'Start induction','primary'),
        ...(open?[button('start','Start a separate session','subtle')]:[])]});
    if(site) m.eyebrow=site.name;
    if(listFailed) m.note='This browser is blocking local session storage.';
    return m;
  }
  if(screen==='records') {
    const pageSize=5, start=recordsPage*pageSize;
    Object.assign(m,{eyebrow:'Trainer workspace',title:'Session records',
      body:[latest.length?'Open a record to review individual decisions or export a copy. Records stay in this browser on this device.':'Completed and paused inductions will appear here. Each learner receives an anonymous session code.'],
      records:latest.slice(start,start+pageSize),xrBody:'Choose a local session to view its decisions. An unfinished session can be resumed.',
      buttons:[...latest.slice(start,start+pageSize).map(r=>button('open:'+r.id,idLabel(r)+' · '+(r.status==='completed'?'Completed':r.status==='ended_early'?'Ended early':'In progress'),'',{xrOnly:true})),
        ...(recordsPage>0?[button('older:-1','Previous records')]:[]),...(start+pageSize<latest.length?[button('older:1','More records')]:[]),button('home','Induction home','subtle')]});
    if(listFailed) m.note='Local records could not be read in this browser.';
    return m;
  }
  if(!s) return m;
  const t=taskOf(s);
  if(t) {
    m.anchor=viewpoint??t.spawn_anchor_id;
    m.obstacle=t.prop_setup.find(p=>p.prop_id==='route_obstruction'&&p.active)?.pose_id??null;
  }
  if(screen==='paused'||screen==='end-check') {
    const ending=screen==='end-check';
    Object.assign(m,{eyebrow:'Session '+idLabel(s),title:ending?'End this session?':'Session paused',
      body:[ending?'The trainer will see an incomplete report with the answers saved so far.':'Your confirmed decisions are saved. Resume when you are ready to continue.'],
      buttons:ending?[button('end','End and see report','primary'),button('pause','Keep session')]:
        [button('continue-session','Resume induction','primary'),button('end-check','End session'),button('records','Session records','subtle')]});
    return m;
  }
  if(screen==='help') {
    Object.assign(m,{eyebrow:'Controls',title:'Look, select, confirm',
      body:['Use either controller, seated or standing. The front trigger aims at gates, stations and buttons. The side grip picks up and holds a prop. Release it to place the prop.',
        'The task card gives the current gesture. Open its Menu for a hint, pause or skip. On desktop, click a location or a labelled choice and confirm.'],
      buttons:[button('close-help','Return to decision','primary')]});
    return m;
  }
  if(screen==='record' && s.status==='in_progress') {
    const answered=Object.values(s.assessment).filter(entry=>entry.attempts.length).length;
    Object.assign(m,{eyebrow:'Session record  /  '+idLabel(s),title:'Induction in progress',
      body:[answered+' of 3 assessment decisions saved. The trainer debrief and exports unlock when the session ends.'],
      buttons:[button('resume:'+s.id,'Resume induction','primary'),button('end-check','End session'),button('records','Session records','subtle')]});
    return m;
  }
  if(screen==='detail') {
    const row=report(s).rows[detail];
    Object.assign(m,{eyebrow:'Assessment review  /  '+row.taskId,title:shortNames[detail],
      body:['First answer · '+row.firstChoice,...(row.interaction?[interactionNames[row.interaction]]:[]),'Assessment outcome · '+outcomeNames[row.outcome],row.explanation,'Expected response · '+row.expected],
      note:row.hints+' training hint(s) · '+(row.facilitator?'Trainer assistance recorded':'No trainer answer assistance recorded'),
      buttons:[button('back-report','Return to report','primary')]});
    return m;
  }
  if(screen==='record'||s.status!=='in_progress') {
    const r=report(s);
    const counts=r.counts;
    const actions=[button('retake','Start a linked retake','primary')];
    actions.push(button('export-csv','Download CSV','',{desktopOnly:true}),button('export-json','Download full record','',{desktopOnly:true}));
    r.rows.forEach((row,i)=>actions.push(button('detail:'+i,'Review · '+shortNames[i],'',{xrOnly:true})));
    actions.push(button('records','Session records','subtle'),button('home','Induction home','subtle'));
    Object.assign(m,{eyebrow:'Trainer debrief  /  '+idLabel(s),title:resultNames[r.overall],
      body:[counts.correct_independent+' of '+r.rows.length+' assessment decisions answered independently.'],
      listTitle:'First assessment answers',report:r,session:s,
      xrBody:counts.correct_independent+' independent, '+counts.correct_assisted+' with help, '+counts.incorrect+' incorrect, '+counts.skipped+' skipped, '+counts.not_answered+' unanswered. Review each decision below. Download the record in the browser after exiting VR.',
      buttons:actions});
    return m;
  }
  if(s.phase==='briefing'||s.phase==='handover') {
    const first=s.phase==='briefing';
    Object.assign(m,{eyebrow:first?'Site briefing  /  '+(site?.name??'Visitor entrance'):'Assessment briefing  /  '+destinations.assessment,title:first?'Before you enter':'Your turn at '+destinations.assessment,
      body:[first?'You are a visitor assigned to '+destinations.practice+'. Use these instructions for '+(site?.name??'this fictional workplace')+'.':'The same site instructions apply. This time your destination and the blocked walkway change.'],
      rules:first?s.module.briefing_rules.slice(site?0:1):['Each confirmed choice is recorded once.','You can request a hint or skip a decision.','Review your answers with the trainer at the end.'],
      xrBody:first?s.module.briefing_rules.slice(site?0:1).join(' '):'Your destination changes to '+destinations.assessment+'. Each confirmed choice is recorded once. Hints and skips are available. Feedback follows the final decision.',
      buttons:[button('begin',first?'Begin guided practice':'Begin assessment','primary'),button('help','Controls','subtle'),button('pause','Pause','subtle')]});
    return m;
  }
  const phase=s.phase, training=phase==='practice', number=s.taskIndex+1;
  const entry=s[phase][t.task_id], attempt=entry?.attempts.at(-1);
  m.eyebrow=(training?'Guided practice':'Assessment')+'  /  '+destinations[phase];
  m.progress=[number,variant(s).tasks.length];
  const physical=Object.hasOwn(interactionNames,t.interaction_mode);
  m.title=physical?headings[s.taskIndex]:['Choose your route','Respond to the obstruction','Find the reporting point'][s.taskIndex];
  m.body=[t.prompt];
  if(s.stage==='feedback') {
    if(attempt?.interaction==='place_marker')m.placedMarker=attempt.choice;
    if(training) {
      const correct=attempt?.choice===t.correct_choice_id;
      const shown=entry?.demonstrated;
      const choice=t.choices.find(c=>c.choice_id===(shown?t.correct_choice_id:attempt?.choice));
      m.title=shown?'Worked example':correct?'That follows the briefing':'Take another look';
      m.body=[choice.feedback];
      if(shown) m.note='Demonstrated response · '+choice.label;
      m.highlight=choice.target_id;
      if(correct||shown) m.buttons.push(button('next',number===3?'Go to assessment briefing':'Next decision','primary'));
      else {
        m.buttons.push(button('retry','Try this decision again','primary'));
        if(entry.attempts.length>=2) m.buttons.push(button('demonstrate','Show the response'));
      }
    } else {
      m.title='Decision recorded'; m.body=['Your answer is saved. You’ll review it after the last decision.'];
      m.buttons.push(button('next','Next decision','primary'));
    }
  } else {
    m.targets=t.choices.map(c=>c.target_id).filter(Boolean);
    m.choices=t.choices.map(c=>button('choice:'+c.choice_id,c.label));
    if(physical) m.exercise={key:[s.id,phase,t.task_id,entry?.attempts.length??0].join('/'),mode:t.interaction_mode,
      destination:destinations[phase],choices:t.choices,phase,step:number};
    m.selected=selected&&'choice:'+selected;
    const picked=t.choices.find(c=>c.choice_id===selected);
    m.highlight=picked?.target_id??(hint?t.hint.highlight_target_ids[0]:null);
    if(selected) m.note='Selected · '+(picked?.label??'Skip this decision');
    else if(hint) m.note=hint;
    if(t.interaction_mode==='place_marker')m.highlight=picked?.choice_id??(hint?t.correct_choice_id:null);
    m.xrBody=[t.prompt,m.note??(m.targets.length?'Point at one of the three warehouse signs and press the trigger.':'Select an action below, then confirm.')].join(' ');
    m.buttons.push(button('commit',selected==='skip'?'Confirm skip':'Confirm choice','primary',{disabled:!selected}));
    if(t.allowed_viewpoint_ids.length>1) m.buttons.push(button('view','Change viewpoint'));
    if(variant(s).allow_training_hints) m.buttons.push(button('hint','Training hint'));
    if(!training) {
      if(variant(s).allow_skip) m.buttons.push(button('choice:skip','Skip decision','subtle'));
      m.buttons.push(button('assistance',entry?.facilitator?'Trainer help recorded':'Mark trainer answer help','subtle',{disabled:entry?.facilitator}));
    }
    m.buttons.push(button('help','Controls','subtle'));
  }
  m.buttons.push(button('pause','Pause','subtle'));
  return m;
}

function draw() {
  clockState();
  vm=viewModel();
  const box=$('content'), actions=$('actions');
  const focused=document.activeElement?.dataset.action;
  box.replaceChildren(); actions.replaceChildren();
  document.querySelector('.sheet').classList.toggle('home',screen==='home');
  $('nav-training').toggleAttribute('aria-current',!['records','record','detail'].includes(screen));
  $('nav-records').toggleAttribute('aria-current',['records','record','detail'].includes(screen));
  for(const el of [$('nav-training'),$('nav-records')]) if(el.hasAttribute('aria-current')) el.setAttribute('aria-current','page');
  box.append(node('div','eyebrow',vm.eyebrow),node('h1',null,vm.title));
  if(vm.progress) {
    const [n,total]=vm.progress,bar=node('div','progress'); bar.setAttribute('aria-label','Decision '+n+' of '+total);
    for(let i=1;i<=total;i++) bar.append(node('i',i<n?'done':i===n?'now':'')); box.append(bar);
    box.append(node('p','step-no','Decision '+n+' of '+total));
  }
  vm.body.forEach(p=>box.append(node('p','intro',p)));
  if(vm.facts) { const div=node('div','facts'); vm.facts.forEach(f=>div.append(node('span',null,f))); box.append(div); }
  if(vm.listTitle) box.append(node('h2','section-title',vm.listTitle));
  if(vm.rows.length) {
    const rows=node('div','rows'); for(const [a,b] of vm.rows) { const row=node('div','row'); row.append(node('strong',null,a),node('span',null,b)); rows.append(row); } box.append(rows);
  }
  if(vm.rules.length) {const rules=node('ol','rules'); vm.rules.forEach(r=>rules.append(node('li',null,r))); box.append(rules);}
  function control(a, cls) {
    const b=node('button',cls+(a.kind?' '+a.kind:''),a.label);
    b.type='button'; b.dataset.action=a.id; b.disabled=!!a.disabled;
    if(a.kind==='primary') {const arrow=node('span','arrow','→'); arrow.setAttribute('aria-hidden','true'); b.append(arrow);}
    if(cls==='choice') b.setAttribute('aria-pressed',String(a.id===vm.selected));
    b.onclick=()=>run(a.id); return b;
  }
  if(vm.choices.length) {
    const list=node('div','choices'); list.setAttribute('aria-label','Answer choices');
    vm.choices.forEach(c=>list.append(control(c,'choice'))); box.append(list);
  }
  if(vm.records?.length) {
    const list=node('div','records');
    for(const s of vm.records) {
      const record=control(button('open:'+s.id,idLabel(s)),'record');
      record.append(node('small',null,dateLabel(s.startedAt)+' · '+(s.status==='completed'?'Completed':s.status==='ended_early'?'Ended early':'In progress'))); list.append(record);
    }
    box.append(list);
  }
  if(vm.note) box.append(node('p','note',vm.note));
  if(vm.report) {
    const {rows}=vm.report,s=vm.session;
    rows.forEach((r,i)=>{
      const item=node('div','report-item'),head=node('div','report-head');
      head.append(node('strong',null,shortNames[i]),node('span','outcome',outcomeNames[r.outcome]));
      item.append(head,node('p',null,'First answer · '+r.firstChoice));
      if(r.interaction) item.append(node('p',null,interactionNames[r.interaction]+' in VR'));
      if(r.hints||r.facilitator) item.append(node('p',null,[r.hints?r.hints+' training hint(s)':'',r.facilitator?'Trainer answer help':''].filter(Boolean).join(' · ')));
      if(r.outcome!=='correct_independent') item.append(node('p',null,'Revisit · '+r.expected));
      const d=node('details'); d.append(node('summary','meta','Feedback'),node('p',null,r.explanation)); item.append(d); box.append(item);
    });
    box.append(node('p','meta',dateLabel(s.startedAt)+' · '+idLabel(s)+' · '+(s.status==='completed'?'Completed':s.status==='ended_early'?'Ended early':'In progress')+' · '+Math.round(s.activeMs/1000)+' active seconds'),
      node('p','meta',(s.site?.name??'Fictional training bay')+' '+s.module.environment_version+' · Module '+s.module.module_version+' · Build '+s.build+(s.site?' · '+(s.site.approval||'Draft site instructions'):'')));
  }
  vm.buttons.filter(a=>!a.xrOnly).forEach(a=>actions.append(control(a,'btn')));
  $('place').textContent=site?(site.views[vm.anchor]??site.views.entry).label:places[vm.anchor]; $('view-label').textContent=site?.name??'Warehouse training bay';
  if(renderViewer) renderViewer(vm);
  if(focused) {
    const same=Array.from(document.querySelectorAll('[data-action]')).find(el=>el.dataset.action===focused&&!el.disabled);
    if(same) same.focus({preventScroll:true});
    else {const h=box.querySelector('h1');h.tabIndex=-1;h.focus({preventScroll:true});}
  }
}
function download(format) {
  const csv=format==='export-csv';
  const data=csv?csvReport(current):JSON.stringify({session:current,assessmentReport:report(current)},null,2);
  const url=URL.createObjectURL(new Blob([data],{type:csv?'text/csv;charset=utf-8':'application/json'}));
  const a=node('a'); a.href=url; a.download='warehouse-'+idLabel(current)+'.'+(csv?'csv':'json'); document.body.append(a); a.click(); a.remove();
  setTimeout(()=>URL.revokeObjectURL(url),30000);
}
async function handle(id) {
  if(id==='home'||id==='records') {
    if(screen==='session') await save('checkpoint');
    clearSelection(); screen=id; recordsPage=0; getRecords(); return;
  }
  if(id==='start'||id==='retake') {
    const s=createSession(moduleData,crypto.randomUUID(),now(),id==='retake'?current?.id:null);
    if(site) s.site={name:site.name,approval:site.approval};
    await writeRecord(s,null); clearSelection(); screen='session'; return;
  }
  if(id.startsWith('resume:')||id.startsWith('open:')) {
    const resume=id.startsWith('resume:'), key=id.split(':')[1];
    getRecords();
    const model=latest.find(s=>s.id===key);
    const raw=model && localStorage.getItem(recordKey(editionPath,model));
    if(!raw) throw Error('This record is unavailable on this device.');
    current=JSON.parse(raw); clearSelection(); screen=resume?'session':'record'; return;
  }
  if(id.startsWith('older:')) { recordsPage=Math.max(0,recordsPage+Number(id.split(':')[1])); return; }
  if(id==='pause'||id==='help') { await save('checkpoint'); screen=id==='pause'?'paused':'help'; return; }
  if(id==='end-check') {screen='end-check';return;}
  if(id==='end') {await save('end');clearSelection();screen='record';return;}
  if(id==='close-help'||id==='continue-session') { screen='session'; return; }
  if(id.startsWith('export-')) { download(id); return; }
  if(id.startsWith('detail:')) { detail=Number(id.split(':')[1]);screen='detail';return; }
  if(id==='back-report') {screen='record';return;}
  if(id.startsWith('choice:')) { selected=id.slice(7);return; }
  if(id==='view') {
    const t=taskOf(current), list=t.allowed_viewpoint_ids;
    viewpoint=list[(list.indexOf(viewpoint??t.spawn_anchor_id)+1)%list.length]; return;
  }
  if(id==='hint') { await save('hint'); hint=taskOf(current).hint.text; selected=null; return; }
  if(id==='assistance') { await save('assistance'); notice('Trainer answer assistance recorded.'); return; }
  if(id==='commit') { if(!selected) return; await save('answer',selected); }
  else if(['begin','retry','next','demonstrate'].includes(id)) await save(id);
  clearSelection();
}
async function run(id,global=false) {
  if(locked) return;
  if(!global&&!vm?.buttons.concat(vm.choices).some(a=>a.id===id&&!a.disabled) && !vm?.records?.some(r=>'open:'+r.id===id)) return;
  locked=true;
  try { await handle(id); }
  catch(e) { notice(e.message||'This action could not be saved. Try again.'); }
  finally { afterAction(); }
}
function requestPause() {
  if(screen!=='session'||current?.status!=='in_progress') return;
  if(locked) pausePending=true;
  else run('pause',true);
}
function afterAction() {
  locked=false; draw();
  if(pausePending){pausePending=false;requestPause();}
}
async function spatialAnswer(key,choice) {
  const task=vm?.exercise;
  if(locked || !task || task.key!==key || surface!=='immersive_vr' || !task.choices.some(c=>c.choice_id===choice)) return false;
  locked=true;
  try {
    await save('answer',{choice,mode:task.mode});
    clearSelection();
    return true;
  } catch(e) { notice(e.message||'Your action could not be saved. Please try again.'); return false; }
  finally { afterAction(); }
}
$('nav-training').onclick=()=>run('home',true);
$('nav-records').onclick=()=>run('records',true);
$('home').onclick=e=>{e.preventDefault();run('home',true);};
window.addEventListener('storage',e=>{
  if(!e.key?.startsWith(RECORD_PREFIX)) return;
  if(current && e.key===recordKey(editionPath,current) && e.newValue) {
    const fresh=JSON.parse(e.newValue);
    if(fresh.revision!==current.revision) {
      current=fresh; clearSelection();
      if(screen==='session') {screen=fresh.status==='in_progress'?'paused':'record';notice('This session was updated in another tab.');}
    }
  }
  getRecords(); draw();
});
document.addEventListener('visibilitychange',()=>{
  if(document.hidden&&surface!=='immersive_vr') requestPause();
});
getRecords(); draw();
initViewer({stage:$('stage'),canvas:$('view'),plan:$('plan'),toggle:$('toggle-plan'),vr:$('vr'),notice,site,onAnswer:spatialAnswer,
  onSurface:value=>{surface=value;},onAction:id=>run(id),onXREnd:requestPause})
  .then(update=>{renderViewer=update;draw();}).catch(()=>notice('The warehouse view could not be opened. Reload to try again.'));
if(import.meta.env.PROD && 'serviceWorker' in navigator) {
  navigator.serviceWorker.register('./sw.js').then(()=>navigator.serviceWorker.ready)
    .then(()=>$('offline').textContent='Saved for offline use').catch(()=>{});
}
