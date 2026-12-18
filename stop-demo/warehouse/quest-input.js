import * as T from 'three';

const idleInk=0xc4d8c9, focusInk=0xffdc88;
const gateTip='Aim at a gate. Hold the trigger, then release to enter.';
const markerTip='Pick up the cone with the side grip. Keep holding it.';
const reportTip='Point at a station and tap the trigger to visit its tray.';
const receiptTip='Grip the ticket. Move your hand over the tray and release.';
const up=new T.Vector3(0,1,0);
const temp=new T.Vector3(), handPoint=new T.Vector3(), toolPoint=new T.Vector3();

function taskCard() {
  const canvas=document.createElement('canvas'); canvas.width=896; canvas.height=270;
  const ctx=canvas.getContext('2d'), texture=new T.CanvasTexture(canvas);
  texture.colorSpace=T.SRGBColorSpace; texture.minFilter=T.LinearFilter; texture.generateMipmaps=false;
  const mesh=new T.Mesh(new T.PlaneGeometry(.83,.25),new T.MeshBasicMaterial({map:texture}));
  mesh.name='Task instructions'; mesh.visible=false;
  let last='';
  return {mesh,draw(vm,tip){
    const task=vm.exercise;
    const title=task.mode==='route_gate'?'Find '+task.destination:task.mode==='place_marker'?'Mark your waiting position':'File the blocked-route ticket';
    const label=(task.phase==='practice'?'PRACTICE':'ASSESSMENT')+'   '+task.step+' / 3';
    const key=[label,title,tip].join('|');
    if(key===last)return; last=key;
    ctx.fillStyle='#183633'; ctx.fillRect(0,0,896,270);
    ctx.fillStyle='#f2ca6a'; ctx.fillRect(0,0,10,270);
    ctx.font='bold 28px Arial'; ctx.fillText(label,28,46);
    ctx.fillStyle='#42645a'; ctx.fillRect(735,15,143,57);
    ctx.fillStyle='#fff9e7'; ctx.fillText('MENU',759,53);
    ctx.font='bold 47px Arial'; ctx.fillText(title,28,117,837);
    ctx.fillStyle='#e9efdf'; ctx.font='31px Arial';
    let line='',y=172;
    for(const word of tip.split(/\s+/)){
      const next=line?line+' '+word:word;
      if(line&&ctx.measureText(next).width>826){ctx.fillText(line,28,y);y+=37;line=word;}else line=next;
    }
    if(line)ctx.fillText(line,28,y);
    texture.needsUpdate=true;
  },isMenu(uv){return uv && uv.x>.81 && uv.y>.72;}};
}

function handVisual(renderer,rig,index) {
  const ray=renderer.xr.getController(index), grip=renderer.xr.getControllerGrip(index);
  rig.add(ray,grip);
  const shell=new T.Mesh(new T.CapsuleGeometry(.025,.065,4,12),new T.MeshStandardMaterial({color:0xe1e1cf,roughness:.55}));
  shell.rotation.x=-.45; shell.position.set(0,-.029,.014); grip.add(shell);
  const trigger=new T.Mesh(new T.SphereGeometry(.019,10,8),new T.MeshStandardMaterial({color:0x394844}));
  trigger.position.set(0,.002,-.021); grip.add(trigger);
  const beam=new T.Line(new T.BufferGeometry().setFromPoints([new T.Vector3(),new T.Vector3(0,0,-1)]),
    new T.LineBasicMaterial({color:idleInk,transparent:true,opacity:.62}));
  ray.add(beam);
  const tip=new T.Mesh(new T.SphereGeometry(.013,10,8),new T.MeshBasicMaterial({color:focusInk}));
  ray.add(tip); tip.visible=false;
  return {ray,grip,beam,tip,shell,source:null,pressed:null,hover:null,menuDown:false};
}

function pulse(hand,intensity=.22,duration=30) {
  const motor=hand.source?.gamepad?.hapticActuators?.[0];
  if(motor?.pulse) Promise.resolve(motor.pulse(intensity,duration)).catch(()=>{});
}

export function questInput({renderer,rig,scene,board,props,bay,moveTo,returnToAnchor,onMenu,onAnswer,onAction,onInterrupted}) {
  const card=taskCard(); scene.add(card.mesh);
  const hands=[0,1].map(i=>handVisual(renderer,rig,i));
  const raycaster=new T.Raycaster();
  const gripStart=new T.Vector3();
  const bindings=new Map();
  let vm, key, immersive=false, menu=false, station=null, owner=null, pending=false, pose=null;
  let note='',noteUntil=0,activeObjects=[],highlightHint=null;
  const form=()=>vm?.exercise?.mode;
  function message(text){note=text;noteUntil=performance.now()+2000;}
  function stow() {
    if(owner&&form()) props.resetTool(form());
    owner=null; props.ghost.visible=false;
    for(const h of hands) {h.pressed=null;h.hover=null;h.tip.visible=false;}
  }
  function bind(mesh,type,id) {
    if(!mesh)return;
    bindings.set(mesh,{type,id}); activeObjects.push(mesh);
  }
  function refresh() {
    if(!vm)return;
    const mode=form(), working=immersive&&!!mode&&!menu;
    props.display(vm,immersive);
    board.mesh.visible=immersive && !working;
    card.mesh.visible=working;
    if(mode==='file_ticket'&&!station || !working) {
      props.holster.visible=false; if(mode) props.held[mode] && (props.held[mode].visible=false);
    }
    const menuButtons=vm.buttons.filter(b=>b.id!=='commit'||vm.selected==='choice:skip');
    if(board.mesh.visible)board.draw(mode && menu ? {...vm,targets:['spatial'],xrBody:vm.note||vm.body[0],
      buttons:[{id:'xr-close-menu',label:'Back to the task',kind:'primary'},
        ...(station?[{id:'xr-stations',label:'Choose another reporting station'}]:[]),...menuButtons]} : vm);
    bindings.clear();activeObjects=[];
    if(!immersive)return;
    if(board.mesh.visible) bind(board.mesh,'board','board');
    if(!working) {
      if(!mode) for(const id of vm.targets)bind(bay.targets.get(id)?.sign,'legacy',id);
      return;
    }
    bind(card.mesh,'card','card');
    if(mode==='route_gate'||mode==='file_ticket'){
      const collection=mode==='route_gate'?props.gates:props.stations;
      const type=mode==='route_gate'?'gate':'station';
      for(const {choice_id:id} of vm.exercise.choices) {
        bind(collection.get(id)?.hit,type,id);bind(bay.targets.get(id)?.sign,type,id);
      }
    }else if(mode==='place_marker'){
      for(const {choice_id:id} of vm.exercise.choices)bind(props.zones.get(id)?.hit,'zone',id);
    }
  }
  function update(next,inVR) {
    const nextKey=next.exercise?.key;
    if(nextKey!==key||immersive!==inVR) {
      if(immersive&&inVR&&(station||nextKey))returnToAnchor();
      stow(); menu=false;station=null;key=nextKey;note='';
    }
    vm=next;immersive=inVR;highlightHint=next.highlight;
    refresh();
    if(pose&&!owner)props.setPose(pose,form());
  }
  function placeAt(head) {
    pose=head;
    const scale=station ? .41 : 1;
    card.mesh.scale.setScalar(scale);
    card.mesh.position.set(0,station ? .18 : .25,-1.4*scale).applyAxisAngle(up,head.yaw).add(temp.set(head.x,head.y,head.z));
    card.mesh.lookAt(head.x,head.y,head.z);
    if(!owner)props.setPose(head,form());
  }
  function toggleMenu() {
    if(!vm?.exercise||pending)return;
    stow();menu=!menu;note='';refresh();onMenu();
  }
  function hit(hand) {
    if(!immersive||!vm||!hand.source||!hand.ray.visible || renderer.xr.getSession()?.visibilityState!=='visible')return null;
    hand.ray.updateWorldMatrix(true,false);
    raycaster.setFromXRController(hand.ray);
    const result=raycaster.intersectObjects(activeObjects,false).find(hit=>bindings.get(hit.object).type!=='card'||card.isMenu(hit.uv));
    if(!result)return null;
    const binding=bindings.get(result.object);
    return {...binding,distance:result.distance,uv:result.uv};
  }
  function trayContains(id,point) {
    const object=props.stations.get(id).group;
    const p=object.worldToLocal(temp.copy(point));
    return Math.abs(p.x)<.19 && Math.abs(p.z)<.14 && p.y>-.045 && p.y<.17;
  }
  function canFile(hand) {
    props.held.file_ticket.getWorldPosition(toolPoint);
    hand.grip.getWorldPosition(handPoint);
    return !!station && trayContains(station,toolPoint) && gripStart.distanceTo(handPoint)>.08;
  }
  function canGrab(hand) {
    const tool=props.held[form()];
    if(!tool?.visible||!hand.grip.visible||!hand.source)return false;
    hand.grip.getWorldPosition(handPoint);tool.getWorldPosition(toolPoint);
    if(handPoint.distanceTo(toolPoint)<.18)return true;
    hand.ray.updateWorldMatrix(true,false);raycaster.setFromXRController(hand.ray);
    const distance=raycaster.ray.origin.distanceTo(toolPoint);
    return distance<1.15 && raycaster.ray.distanceToPoint(toolPoint)<.095
      && temp.copy(toolPoint).sub(raycaster.ray.origin).dot(raycaster.ray.direction)>0;
  }
  async function commit(id,hand) {
    if(pending||!vm.exercise)return;
    pending=true;
    const mode=form(), actionKey=key;
    pulse(hand,.55,62);
    try {
      const saved=await onAnswer(actionKey,id);
      if(saved && immersive && mode==='route_gate' && vm.progress && !vm.exercise
          && renderer.xr.getSession()?.visibilityState==='visible')moveTo(props.gates.get(id).view);
      if(!saved) message('Your action was not saved. Please try again.');
    } finally {pending=false;}
  }
  function triggerDown(hand) {
    const target=hit(hand);
    if(!target||pending)return;
    // Capturing the task and target on press prevents a release from answering the next screen.
    hand.pressed={target,key,model:vm}; pulse(hand,.17,17);
  }
  function triggerUp(hand) {
    const press=hand.pressed;hand.pressed=null;
    if(!press||pending||press.key!==key||press.model!==vm)return;
    const target=hit(hand);
    if(!target||target.type!==press.target.type||target.id!==press.target.id)return;
    if(target.type==='card')toggleMenu();
    if(target.type==='board')board.hit(target.uv,press.target.uv);
    if(target.type==='legacy')onAction('choice:'+target.id);
    if(target.type==='gate')commit(target.id,hand);
    if(target.type==='station'&&!owner) {
      station=target.id; note='';moveTo(props.stations.get(station).view);refresh();pulse(hand);
    }
  }
  function grab(hand) {
    if(!immersive||menu||owner||pending||renderer.xr.getSession()?.visibilityState!=='visible'||!canGrab(hand))return;
    const object=props.held[form()];
    hand.grip.getWorldPosition(gripStart);
    hand.grip.attach(object);object.position.set(0,0,-.047);object.quaternion.identity();
    owner=hand; note=''; hand.pressed=null;pulse(hand,.4,45);
  }
  function release(hand) {
    if(hand!==owner)return;
    if(!hand.grip.visible || renderer.xr.getSession()?.visibilityState!=='visible'){stow();return;}
    const mode=form(),target=hit(hand);
    let id=null;
    if(mode==='place_marker' && target?.type==='zone')id=target.id;
    if(mode==='file_ticket'&&canFile(hand))id=station;
    stow();
    if(id)commit(id,hand);
    else message(mode==='file_ticket'?'Ticket returned. Release it over the opening of the tray.':'Marker returned. Aim at a floor circle before releasing.');
  }
  for(const hand of hands) {
    hand.ray.addEventListener('connected',e=>{hand.source=e.data;});
    hand.ray.addEventListener('disconnected',()=>{
      const wasUsing=owner===hand||!!hand.pressed;
      hand.source=null;hand.pressed=null;hand.hover=null; hand.menuDown=false;
      if(immersive&&(wasUsing||hands.every(h=>!h.source))){stow();onInterrupted();}
    });
    hand.ray.addEventListener('selectstart',()=>triggerDown(hand));
    hand.ray.addEventListener('selectend',()=>triggerUp(hand));
    hand.ray.addEventListener('squeezestart',()=>grab(hand));
    hand.ray.addEventListener('squeezeend',()=>release(hand));
  }
  function frame() {
    if(!immersive||!vm)return;
    let hover=null,preview=null,ready=false,armed=false;
    for(const hand of hands) {
      if(!hand.source)continue;
      if(owner===hand && !hand.grip.visible)stow();
      const button=hand.source.gamepad?.buttons?.[4]?.pressed??false;
      if(button&&!hand.menuDown)toggleMenu();
      hand.menuDown=button;
      const target=hit(hand);
      const hoverId=target?.type==='card'||target?.type==='board'?null:target?.id;
      if(hoverId && hand.hover!==hoverId)pulse(hand,.09,13);
      hand.hover=hoverId;
      if(hoverId)hover=hoverId;
      if(hand===owner && target?.type==='zone')preview=target.id;
      if(hand===owner && station&&form()==='file_ticket') {
        ready=canFile(hand);
      }
      if(hand.pressed?.target.type==='gate'&&hand.pressed.target.id===hoverId)armed=true;
      const focused=!!target||(!owner&&canGrab(hand));
      hand.beam.visible=hand.ray.visible && !(owner===hand&&form()==='file_ticket');
      hand.beam.scale.z=target?.distance??1.25;hand.beam.material.color.setHex(focused?focusInk:idleInk);
      hand.tip.visible=!!target&&hand.beam.visible;hand.tip.position.z=-(target?.distance??0);
      hand.shell.material.color.setHex(owner===hand?focusInk:0xe1e1cf);
    }
    if(!vm.exercise||menu)return;
    const mode=form(), collection=mode==='route_gate'?props.gates:mode==='place_marker'?props.zones:props.stations;
    props.mark(collection,ready?station:hover,highlightHint);
    props.ghost.visible=!!preview;
    if(preview)props.ghost.position.copy(props.zones.get(preview).group.position).y+=.15;
    let tip=gateTip;
    if(mode==='route_gate'&&armed)tip='Release to enter this gate. Aim away to cancel.';
    if(mode==='place_marker')tip=owner?(preview?'Release the grip to leave your marker here.':'Point the held cone at a floor circle. Release to mark it.'):markerTip;
    if(mode==='file_ticket')tip=station?(ready?'Release the side grip to file the ticket.':receiptTip):reportTip;
    if(vm.note&&!owner)tip=vm.note;
    if(note&&performance.now()<noteUntil)tip=note;
    card.draw(vm,tip);
  }
  function menuAction(id) {
    if(id==='xr-close-menu'){toggleMenu();return;}
    if(id==='xr-stations'){station=null;toggleMenu();returnToAnchor();return;}
    if(menu&&id==='view'){station=null;toggleMenu();}
    if(menu&&id==='hint')toggleMenu();
    onAction(id);
  }
  return {update,placeAt,frame,menuAction,cancel:stow};
}
