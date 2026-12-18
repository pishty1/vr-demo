import * as THREE from 'three';
import { buildBay, views as sampleViews, places as samplePlaces } from './bay.js';
import { makeTaskProps, stopLocations } from './task-props.js';
import { questInput } from './quest-input.js';

function wrap(ctx, text, maxWidth) {
  const lines = [];
  let line = '';
  for(const word of text.split(/\s+/)) {
    const next = line ? line+' '+word : word;
    if(line && ctx.measureText(next).width > maxWidth) { lines.push(line); line=word; }
    else line=next;
  }
  if(line) lines.push(line);
  return lines;
}

// Every XR hit rectangle is drawn from the same list of actions used by the desktop UI.
function wristboard(onAction) {
  const paper=document.createElement('canvas');
  paper.width=1024; paper.height=1280;
  const ctx=paper.getContext('2d');
  const texture=new THREE.CanvasTexture(paper);
  texture.colorSpace=THREE.SRGBColorSpace;
  texture.generateMipmaps=false; texture.minFilter=THREE.LinearFilter;
  const mesh=new THREE.Mesh(new THREE.PlaneGeometry(.87,1.0875),new THREE.MeshBasicMaterial({map:texture,side:THREE.FrontSide,depthTest:false,depthWrite:false}));
  mesh.visible=false; mesh.renderOrder=20;
  let hits=[], page=0, pages=[], active=null;
  function paint() {
    const vm=active;
    ctx.fillStyle='#142d2b'; ctx.fillRect(0,0,1024,1280);
    ctx.fillStyle='#e4be67'; ctx.fillRect(0,0,1024,12);
    ctx.fillStyle='#d4c78f'; ctx.font='bold 32px Arial'; ctx.fillText(vm.eyebrow.toUpperCase(),45,70,934);
    let y=128;
    ctx.font='bold 55px Arial'; ctx.fillStyle='#fff8e8';
    for(const line of wrap(ctx,vm.title,930)) { ctx.fillText(line,45,y); y+=61; }
    y+=4; ctx.font='34px Arial'; ctx.fillStyle='#e1e9df';
    const description=vm.xrBody ?? vm.body.join(' ');
    const allLines=wrap(ctx,description,930);
    const actions=[...(!vm.targets.length?vm.choices:[]),...vm.buttons].filter(a=>!a.desktopOnly && !a.disabled);
    const textLimit=Math.max(2,Math.min(9,Math.floor((870-y)/42)));
    pages=[];
    while(allLines.length>textLimit) pages.push({lines:allLines.splice(0,textLimit),actions:[]});
    const lastLines=allLines;
    const capacity=Math.max(2,Math.floor((1174-y-lastLines.length*42-16)/84));
    const needsPager=pages.length>0||actions.length>capacity;
    const per=capacity-(needsPager?1:0);
    if(!actions.length) pages.push({lines:lastLines,actions:[]});
    for(let i=0;i<actions.length;i+=per) pages.push({lines:lastLines,actions:actions.slice(i,i+per)});
    page=Math.min(page,pages.length-1);
    for(const line of pages[page].lines) {ctx.fillText(line,45,y); y+=42;}
    y+=16; hits=[];
    const controls=[...pages[page].actions];
    if(pages.length>1) controls.push({id:'xr-page',label:'More  ·  '+(page+1)+' / '+pages.length});
    for(const a of controls) {
      const selected=a.id===vm.selected;
      const primary=a.kind==='primary'||selected;
      ctx.fillStyle=primary?'#f0cd79':'#304b46'; ctx.fillRect(44,y,936,70);
      ctx.fillStyle=primary?'#182d27':'#f9f5e6'; ctx.font='bold 33px Arial';
      ctx.fillText((selected?'✓  ':'')+a.label,67,y+46,889);
      hits.push({y,bottom:y+70,id:a.id}); y+=84;
    }
    ctx.font='25px Arial'; ctx.fillStyle='#bfd1bf';
    ctx.fillText('Point with either controller and press the trigger.',45,1240);
    texture.needsUpdate=true;
  }
  function buttonAt(uv) {
    if(!uv||uv.x<44/1024||uv.x>980/1024) return;
    const y=(1-uv.y)*1280;
    return hits.find(h=>y>=h.y&&y<=h.bottom)?.id;
  }
  return {mesh, draw(vm) { active=vm; page=0; paint(); },
    hit(uv,press) {
      const id=buttonAt(uv);
      if(!id||id!==buttonAt(press))return;
      if(id==='xr-page') { page=(page+1)%pages.length; paint(); }
      else onAction(id);
    }
  };
}

function initPlan(container, onAction, site) {
  const ns='http://www.w3.org/2000/svg';
  const svg=document.createElementNS(ns,'svg');
  svg.setAttribute('viewBox','0 0 660 540'); svg.setAttribute('aria-label','Warehouse floor plan');
  function add(tag,attrs,parent=svg,content) {
    const e=document.createElementNS(ns,tag);
    for(const [k,v] of Object.entries(attrs)) e.setAttribute(k,v);
    if(content) e.textContent=content;
    parent.append(e); return e;
  }
  function rect(x,y,w,h,fill,attrs={}) { return add('rect',{x,y,width:w,height:h,fill,...attrs}); }
  function label(x,y,str,size=15,fill='#e6e8d4',parent=svg) { return add('text',{x,y,fill,'font-size':size,'text-anchor':'middle','font-family':'Arial,sans-serif','font-weight':'bold'},parent,str); }
  function floorMarkers(vm,positions) {
    if(vm.exercise?.mode!=='place_marker')return;
    for(const [i,{choice_id:id,label:title}] of vm.exercise.choices.entries()){
      const [x,y]=positions[id],g=add('g',{'data-target':id,class:'map-target'});
      g.onclick=()=>onAction('choice:'+id);
      add('title',{},g,title);
      add('circle',{cx:x,cy:y,r:13,fill:'#334e47',stroke:vm.highlight===id?'#88e9df':'#f4cf80','stroke-width':3},g);
      label(x,y+5,String(i+1),14,'#fff6de',g);
    }
  }
  container.append(svg);
  return vm=>{
    svg.replaceChildren();
    if (site) {
      const coords = [...Object.values(site.landmarks).map(l=>l.pose),...Object.values(site.views).map(v=>v.eye),...Object.values(site.obstructions)];
      const xs=coords.map(p=>p[0]), zs=coords.map(p=>p[2]);
      const scale=Math.min(500/Math.max(1,Math.max(...xs)-Math.min(...xs)),395/Math.max(1,Math.max(...zs)-Math.min(...zs)));
      const centreX=(Math.min(...xs)+Math.max(...xs))/2, centreZ=(Math.min(...zs)+Math.max(...zs))/2;
      const xy=p=>[330+(p[0]-centreX)*scale,256+(p[2]-centreZ)*scale];
      rect(10,12,640,515,'#213d39',{stroke:'#859b86','stroke-width':2});
      label(330,40,site.name,19);
      for(const [id,l] of Object.entries(site.landmarks)) {
        const [x,y]=xy(l.pose),active=vm.targets.includes(id);
        const g=add('g',{'data-target':id});
        if(active){g.setAttribute('class','map-target');g.onclick=()=>onAction('choice:'+id);}
        add('rect',{x:x-46,y:y-12,width:92,height:25,rx:3,fill:active?'#e1c378':'#314d46',stroke:vm.highlight===id?'white':'#829581'},g);
        const text=label(x,y+4,l.label,11,active?'#20342b':'#e6e8d4',g);
        if(l.label.length>14) {text.setAttribute('textLength',85);text.setAttribute('lengthAdjust','spacingAndGlyphs');}
      }
      if(vm.obstacle) {
        const [x,y]=xy(site.obstructions[vm.obstacle]); rect(x-9,y-9,18,18,'#ca9862'); label(x,y+25,'Pallet',11);
        if(vm.exercise?.mode==='place_marker') {
          const pallet=new THREE.Vector3().fromArray(site.obstructions[vm.obstacle]);
          const eye=new THREE.Vector3().fromArray(site.views[vm.obstacle==='obstruction_a'?'inspect_a':'inspect_b'].eye);
          const lane=new THREE.Vector3().fromArray(site.landmarks.vehicle_shortcut.pose);
          const locations=stopLocations(pallet,eye,lane);
          floorMarkers(vm,Object.fromEntries(Object.entries(locations).map(([id,p])=>[id,xy(p.toArray())])));
        }
      }
      const [x,y]=xy((site.views[vm.anchor]??site.views.entry).eye);
      add('circle',{cx:x,cy:y,r:7,fill:'#c6ecd3',stroke:'#132b21','stroke-width':2});
      label(330,505,'Site landmarks · top view',13);
      return;
    }
    rect(10,12,640,515,'#213d39',{stroke:'#859b86','stroke-width':2});
    for(let x=30;x<646;x+=20) add('path',{d:'M'+x+' 13v510',stroke:'#2c4943'});
    for(let y=32;y<520;y+=20) add('path',{d:'M10 '+y+'h640',stroke:'#2c4943'});
    for(const x of [31,555]) for(let y=116;y<405;y+=69) {
      rect(x,y,73,61,'#65746a',{stroke:'#a69a71','stroke-width':2});
      rect(x+8,y+8,24,43,'#b39871'); rect(x+38,y+8,25,43,'#b39871');
    }
    add('path',{d:'M195 142V403H465V142',stroke:'#e5cb76','stroke-width':54,fill:'none'});
    add('path',{d:'M195 142V403H465V142',stroke:'#57756a','stroke-width':47,fill:'none'});
    for(const x of [195,465]) for(const y of [250,340]) add('path',{d:'M'+(x-9)+' '+(y+6)+'l9 -9 9 9',stroke:'#e7e5cb','stroke-width':4,fill:'none'});
    rect(277,170,106,192,'#574f39',{stroke:'#c0a766','stroke-dasharray':'6 5'});
    for(let y=190;y<350;y+=19) add('path',{d:'M285 '+y+'l12 -12m66 12 12 -12',stroke:'#a99762','stroke-width':4});
    const planTargets={
      route_a:[195,136,'Bench A'],vehicle_shortcut:[330,205,'Vehicle area'],route_b:[465,136,'Bench B'],
      emergency_point:[171,62,'Emergency'],supervisor_help_point:[330,62,'Supervisor'],general_information_board:[489,62,'Information']
    };
    for(const [id,[x,y,title]] of Object.entries(planTargets)) {
      const active=vm.targets.includes(id);
      const g=add('g',{'data-target':id});
      if(active) { g.setAttribute('class','map-target'); g.onclick=()=>onAction('choice:'+id); }
      add('rect',{x:x-61,y:y-19,width:122,height:38,rx:3,fill:active?'#e1c378':'#314d46',stroke:vm.highlight===id?'#fff':active?'#f6e5ad':'#7f9988','stroke-width':vm.highlight===id?5:2},g);
      label(x,y+5,title,15,active?'#21342c':'#e1e5d0',g);
    }
    if(vm.obstacle==='obstruction_a'||vm.obstacle==='obstruction_b') {
      const x=vm.obstacle==='obstruction_a'?195:465;
      rect(x-29,276,58,32,'#c49c6e',{stroke:'#ddc399','stroke-width':2});
      rect(x-3,276,6,32,'#e5c697'); label(x,328,'Pallet',14);
      const side=x===195?1:-1;
      floorMarkers(vm,{stop_and_report:[x,351],beside_load:[x-40*side,305],use_vehicle_shortcut:[x+91*side,320]});
    }
    const here={overview:[330,452],entry:[330,452],junction:[330,411],inspect_a:[217,380],inspect_b:[443,380],report_view:[330,119]}[vm.anchor]||[330,452];
    add('circle',{cx:here[0],cy:here[1],r:11,fill:'#a9ddbf',stroke:'#172e26','stroke-width':3});
    label(330,496,'Visitor entrance',16);
  };
}

export async function initViewer({stage, canvas, plan, toggle, vr, notice, onAction, onAnswer, onXREnd, onSurface, site}) {
  const drawPlan=initPlan(plan,onAction,site);
  const views={...sampleViews}, places={...samplePlaces};
  if(site) {
    for(const [id,v] of Object.entries(site.views)) {views[id]=[...v.eye,...v.lookAt]; places[id]=v.label;}
    views.overview=views.entry; places.overview=places.entry;
  }
  let vm, mapMode=false, invalidated=true, renderer, scene, camera, rig, bay, board, props, quest, activeAnchor, pendingAnchor, lastPose, session, blink, blinkUntil=0;
  const ray=new THREE.Raycaster(), coords=new THREE.Vector2(), quat=new THREE.Quaternion(), vec=new THREE.Vector3();
  function anchor(id) {
    const a=views[id]||views.entry;
    if(renderer.xr.isPresenting) {
      pendingAnchor=a;
    } else {
      rig.position.set(0,0,0); rig.rotation.set(0,0,0);
      camera.position.set(a[0],a[1],a[2]); camera.lookAt(a[3],a[4],a[5]); rig.updateMatrixWorld(true);
    }
  }
  function positionBoard() {
    if(!lastPose) return;
    const {x,y,z,yaw}=lastPose;
    const side=!vm.exercise && vm.targets.length ? -.95 : 0;
    vec.set(side,-.08,-1.34).applyAxisAngle(THREE.Object3D.DEFAULT_UP,yaw);
    board.mesh.position.set(x+vec.x,y+vec.y,z+vec.z);
    board.mesh.lookAt(x,y-.08,z);
    if(!side && board.mesh.visible) {
      // Keep the menu within reach and in front of the fixtures at the reporting counter.
      board.mesh.scale.setScalar(.66);
      board.mesh.position.lerp(new THREE.Vector3(x,y,z),.34);
    } else board.mesh.scale.setScalar(1);
  }
  function alignXR(pose,a) {
    const p=pose.transform.position, o=pose.transform.orientation;
    const yaw=Math.atan2(a[0]-a[3],a[2]-a[5]);
    const headYaw=new THREE.Euler().setFromQuaternion(quat.set(o.x,o.y,o.z,o.w),'YXZ').y;
    rig.rotation.y=yaw-headYaw;
    vec.set(p.x,p.y,p.z).applyAxisAngle(THREE.Object3D.DEFAULT_UP,rig.rotation.y);
    rig.position.set(a[0]-vec.x,a[1]-vec.y,a[2]-vec.z);
    if(lastPose) blinkUntil=performance.now()+155;
    lastPose={x:a[0],y:a[1],z:a[2],yaw};
    rig.updateMatrixWorld(true);
    positionBoard(); quest.placeAt(lastPose);
  }
  function setMode(value) {
    mapMode=value; invalidated=true; if(!session) onSurface(value?'floor_plan':'desktop_3d'); stage.classList.toggle('map-mode',mapMode);
    toggle.textContent=mapMode?'Show 3D view':'Show floor plan';
    toggle.setAttribute('aria-pressed',String(mapMode));
  }
  function interact() {
    const objects=vm.targets.map(id=>bay.targets.get(id)?.sign).filter(Boolean);
    const mode=vm.exercise?.mode;
    const group=mode==='route_gate'?props.gates:mode==='place_marker'?props.zones:mode==='file_ticket'?props.stations:null;
    if(group) for(const {choice_id:id} of vm.exercise.choices) objects.push(group.get(id).hit);
    const hit=ray.intersectObjects(objects,false)[0];
    if(hit) onAction('choice:'+hit.object.userData.targetId);
  }
  try {
    renderer=new THREE.WebGLRenderer({canvas,antialias:true,alpha:false,powerPreference:'high-performance'});
    renderer.setPixelRatio(Math.min(devicePixelRatio||1,1.6));
    renderer.shadowMap.enabled=true; renderer.shadowMap.type=THREE.PCFShadowMap;
    renderer.shadowMap.autoUpdate=false; renderer.shadowMap.needsUpdate=true;
    renderer.xr.enabled=true; renderer.xr.setReferenceSpaceType('local');
    renderer.xr.setFramebufferScaleFactor(1);
    scene=new THREE.Scene();
    scene.background=new THREE.Color(0xbac9c1);
    scene.fog=new THREE.FogExp2(0xc4cec3,.035);
    camera=new THREE.PerspectiveCamera(60,1,.04,65);
    rig=new THREE.Group(); rig.add(camera); scene.add(rig);
    scene.add(new THREE.HemisphereLight(0xfff4d8,0x909b90,1.35));
    const sun=new THREE.DirectionalLight(0xffecd4,2.05); sun.position.set(-4,8,5); scene.add(sun);
    sun.castShadow=true; sun.shadow.mapSize.set(1024,1024);
    Object.assign(sun.shadow.camera,{left:-9,right:9,top:9,bottom:-9,near:.1,far:29});
    sun.shadow.bias=-.0006; sun.shadow.normalBias=.015;
    const fill=new THREE.DirectionalLight(0xccedee,.55); fill.position.set(3,4,-5); scene.add(fill);
    if(import.meta.env.MODE==='site') {
      const {loadScanBay}=await import('./scan-bay.js');
      bay=await loadScanBay(scene,renderer,site);
    } else bay=buildBay(scene);
    props=makeTaskProps(scene,bay,views,site);
    board=wristboard(id=>quest.menuAction(id)); scene.add(board.mesh);
    quest=questInput({renderer,rig,scene,board,props,bay,onAnswer,onAction,onInterrupted:onXREnd,
      returnToAnchor:()=>anchor(activeAnchor),onMenu:positionBoard,
      moveTo:view=>{ if(renderer.xr.isPresenting) pendingAnchor=view; }});
    blink=new THREE.Mesh(new THREE.SphereGeometry(.22,16,10),new THREE.MeshBasicMaterial({
      color:0x101616,side:THREE.BackSide,transparent:true,depthWrite:false,depthTest:false,toneMapped:false}));
    blink.visible=false; blink.renderOrder=10000; scene.add(blink);
    canvas.addEventListener('click',e=>{
      if(!vm||mapMode||renderer.xr.isPresenting) return;
      const r=canvas.getBoundingClientRect();
      coords.set((e.clientX-r.left)/r.width*2-1,1-(e.clientY-r.top)/r.height*2);
      ray.setFromCamera(coords,camera); interact();
    });
    function resize() {
      if(renderer.xr.isPresenting) return;
      const w=stage.clientWidth,h=stage.clientHeight;
      if(!w||!h) return;
      camera.aspect=w/h;
      camera.fov=THREE.MathUtils.radToDeg(2*Math.atan(Math.tan(THREE.MathUtils.degToRad(29))/Math.min(1,camera.aspect/1.22)));
      camera.updateProjectionMatrix(); renderer.setSize(w,h,false); invalidated=true;
    }
    new ResizeObserver(resize).observe(stage);
    resize();
    renderer.setAnimationLoop((_time,frame)=>{
      if(!vm) return;
      if(frame&&pendingAnchor) {
        const pose=frame.getViewerPose(renderer.xr.getReferenceSpace());
        if(pose) { alignXR(pose,pendingAnchor); pendingAnchor=null; }
      }
      if(frame) {
        quest.frame();
        blink.visible=performance.now()<blinkUntil;
        if(blink.visible){
          blink.position.set(lastPose.x,lastPose.y,lastPose.z);
          blink.material.opacity=Math.min(1,(blinkUntil-performance.now())/125);
        }
      }
      if(renderer.xr.isPresenting || (!mapMode && (invalidated || site))) {
        renderer.render(scene,camera); invalidated=false;
      }
    });
    setMode(false); toggle.onclick=()=>setMode(!mapMode);
    vr.onclick=async()=>{
      vr.disabled=true;
      try {
        if(session) { await session.end(); return; }
        session=await navigator.xr.requestSession('immersive-vr',{optionalFeatures:['local-floor']});
        onSurface('immersive_vr');
        session.addEventListener('visibilitychange',()=>{
          if(session && session.visibilityState!=='visible') {quest.cancel();onXREnd();}
        });
        session.addEventListener('end',()=>{
          session=null; onSurface(mapMode?'floor_plan':'desktop_3d'); lastPose=null; pendingAnchor=null;
          blink.visible=false;blinkUntil=0;quest.update(vm,false);
          requestAnimationFrame(()=>{ resize(); anchor(activeAnchor); onXREnd(); });
          vr.textContent='Enter VR'; vr.disabled=false;
        },{once:true});
        await renderer.xr.setSession(session);
        quest.update(vm,true); pendingAnchor=views[activeAnchor]||views.entry;
        vr.textContent='Exit VR';
      } catch { if(session) await session.end().catch(()=>{}); notice('VR could not start. Open this page in Quest Browser and try again.'); }
      finally { vr.disabled=false; }
    };
    if(await navigator.xr?.isSessionSupported('immersive-vr').catch(()=>false)) vr.hidden=false;
  } catch {
    renderer?.dispose(); renderer=null; setMode(true); toggle.hidden=true;
    stage.dataset.fallback='true';
    notice(site?'The site scan could not be displayed. Showing its landmark plan.':'Showing the interactive floor plan. 3D needs WebGL on this device.');
  }
  return vmNew=>{
    const movedObstacle=vm?.obstacle!==vmNew.obstacle;
    vm=vmNew; invalidated=true; drawPlan(vm);
    if(!renderer) return;
    const changedAnchor=activeAnchor!==vm.anchor;
    activeAnchor=vm.anchor;
    if(changedAnchor) anchor(activeAnchor);
    bay.setObstacle(vm.obstacle); bay.highlight(vm.highlight);
    if(movedObstacle) renderer.shadowMap.needsUpdate=true;
    quest.update(vm,renderer.xr.isPresenting); if(renderer.xr.isPresenting) positionBoard();
    canvas.setAttribute('aria-label','Warehouse 3D view from '+places[vm.anchor]);
  };
}
