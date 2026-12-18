import * as T from 'three';

const up = new T.Vector3(0,1,0);
const amber = 0xf4cd72;
const paint = colour => new T.MeshStandardMaterial({color:colour,roughness:.76});
const steel = paint(0x324d50), paper = paint(0xf1e7cf), safety = paint(0xd67d3c);
const box = new T.BoxGeometry(1,1,1);

function part(parent, geometry, material, x,y,z, w=1,h=1,d=1) {
  const mesh=new T.Mesh(geometry,material);
  mesh.position.set(x,y,z); mesh.scale.set(w,h,d); parent.add(mesh);
  return mesh;
}

function decal(parent, w,h, lines, {floor=false, background='#203a3a', accent='#efd89d'}={}) {
  const canvas=document.createElement('canvas');
  canvas.width=512; canvas.height=192;
  const ctx=canvas.getContext('2d');
  ctx.fillStyle=background; ctx.fillRect(0,0,512,192);
  ctx.fillStyle=accent; ctx.fillRect(0,0,512,9);
  ctx.textAlign='center'; ctx.textBaseline='middle';
  lines.forEach((line,i)=>{
    ctx.fillStyle=i===0?'#fff5db':accent;
    ctx.font=i===0?'bold 64px Arial':'bold 38px Arial';
    ctx.fillText(line,256,lines.length===1?98:(i===0?72:139),476);
  });
  const map=new T.CanvasTexture(canvas); map.colorSpace=T.SRGBColorSpace; map.anisotropy=4;
  const mesh=part(parent,new T.PlaneGeometry(w,h),new T.MeshBasicMaterial({map}),0,0,0);
  if(floor) mesh.rotation.x=-Math.PI/2;
  return mesh;
}

function cone() {
  const group=new T.Group();
  part(group,box,steel,0,-.061,0,.112,.016,.112);
  part(group,new T.CylinderGeometry(.012,.046,.13,12),safety,0,.008,0);
  part(group,new T.CylinderGeometry(.025,.033,.027,12),paper,0,.010,0);
  return group;
}

function docket() {
  const group=new T.Group();
  part(group,box,paper,0,0,0,.148,.008,.102);
  const face=decal(group,.144,.097,['BLOCKED ROUTE','INCIDENT TICKET'],{floor:true,background:'#79512d'});
  face.position.y=.0045;
  return group;
}

// The landing and reach distances are in metres. A station can be approached from a seated pose.
export function stationPose(sign) {
  const forward=new T.Vector3(0,0,1).applyQuaternion(sign.quaternion);
  const tray=sign.position.clone().addScaledVector(forward,.22);
  tray.y-=.46;
  const eye=tray.clone().addScaledVector(forward,.52);
  eye.y+=.38;
  const aim=eye.clone().sub(forward);
  return {tray,view:[...eye.toArray(),...aim.toArray()]};
}

export function stopLocations(pallet, eye, vehicle) {
  const towards=new T.Vector3(eye.x-pallet.x,0,eye.z-pallet.z).normalize();
  const side=new T.Vector3(towards.z,0,-towards.x);
  if(side.dot(vehicle.clone().sub(pallet))<0) side.negate();
  const at=(forward,lateral)=>pallet.clone().addScaledVector(towards,forward).addScaledVector(side,lateral);
  return {stop_and_report:at(1.32,0),beside_load:at(.29,-.79),use_vehicle_shortcut:at(.64,1.65)};
}

export function makeTaskProps(scene,bay,views,site,signColours={}) {
  const gateGroup=new T.Group(), zoneGroup=new T.Group(), stationGroup=new T.Group(), holster=new T.Group();
  scene.add(gateGroup,zoneGroup,stationGroup,holster);
  const gates=new Map(), zones=new Map(), stations=new Map();
  const held={place_marker:cone(),file_ticket:docket()};
  Object.values(held).forEach(prop=>scene.add(prop));
  const ring=new T.RingGeometry(.32,.37,36); ring.rotateX(-Math.PI/2);
  const disk=new T.CircleGeometry(.43,28); disk.rotateX(-Math.PI/2);
  const hitMaterial=new T.MeshBasicMaterial({visible:false,side:T.DoubleSide});
  const enterAim=new T.Vector3(...views.entry.slice(0,3));
  function pad(parent,id,point,label,span) {
    const group=new T.Group(); parent.add(group); group.position.copy(point); group.position.y+=.032;
    const rim=part(group,ring,new T.MeshBasicMaterial({color:amber}),0,.008,0,span,1,span);
    const hit=part(group,disk,hitMaterial,0,.013,0,span,1,span);
    hit.userData.targetId=id;
    const plate=decal(group,.55*span,.22*span,[label],{floor:true,background:signColours[id]??signColours.control});
    plate.position.set(0,.006,0);
    return {group,hit,rim};
  }
  for(const id of ['route_a','vehicle_shortcut','route_b']) {
    const sign=bay.targets.get(id).sign;
    const p=sign.position.clone();
    if(site) {
      const front=enterAim.clone().sub(p); front.y=0;
      p.addScaledVector(front.normalize(),.65);
    } else p.z=1.04;
    p.y=enterAim.y-1.58;
    const label=site?.landmarks[id].code??({route_a:'A',vehicle_shortcut:'V',route_b:'B'})[id];
    const gate=pad(gateGroup,id,p,label,1.48);
    gate.group.rotation.y=sign.rotation.y;
    // Low gate posts frame the threshold without hiding the actual route sign.
    for(const x of [-.58,.58]) {
      part(gate.group,box,steel,x,.27,0,.075,.54,.075);
      part(gate.group,box,paper,x,.43,0,.08,.080,.08);
    }
    const landing=p.clone().add(new T.Vector3(0,0,.73).applyQuaternion(sign.quaternion));
    landing.y=enterAim.y;
    gate.view=[...landing.toArray(),...sign.position.toArray()];
    gates.set(id,gate);
  }
  for(const [id,label] of Object.entries({stop_and_report:'WAIT HERE',beside_load:'PALLET EDGE',use_vehicle_shortcut:'AISLE'})) {
    // All three positions use the same visual treatment during assessment.
    zones.set(id,pad(zoneGroup,id,new T.Vector3(),id==='stop_and_report'?'WALKWAY':label,1.05));
  }
  for(const id of ['emergency_point','supervisor_help_point','general_information_board']) {
    const sign=bay.targets.get(id).sign;
    const station=new T.Group();
    const {tray,view}=stationPose(sign);
    station.position.copy(tray); station.quaternion.copy(sign.quaternion); stationGroup.add(station);
    part(station,box,steel,0,-.036,0,.39,.06,.26);
    for(const x of [-.182,.182]) part(station,box,steel,x,.001,0,.021,.058,.26);
    part(station,box,steel,0,.005,-.116,.38,.066,.02);
    const rim=part(station,box,new T.MeshBasicMaterial({color:amber}),0,-.003,.12,.36,.016,.012);
    const face=decal(station,.33,.115,[site?.landmarks[id].label??({emergency_point:'EMERGENCY',supervisor_help_point:'SUPERVISOR',general_information_board:'INFORMATION'})[id],'REPORT TRAY'],{floor:true,background:signColours[id]});
    face.position.y=-.003;
    const hit=part(station,box,hitMaterial,0,.035,0,.41,.13,.29); hit.userData.targetId=id;
    stations.set(id,{group:station,hit,rim,view});
  }
  part(holster,box,steel,0,-.077,0,.22,.026,.17);
  const holsterLabel=decal(holster,.215,.048,['GRIP TO PICK UP'],{background:signColours.control});
  holsterLabel.position.set(0,-.073,.086);
  for(const prop of Object.values(held)) prop.visible=false;
  const ghost=cone(); ghost.scale.setScalar(2.2); scene.add(ghost); ghost.visible=false;
  gateGroup.visible=zoneGroup.visible=stationGroup.visible=holster.visible=false;
  const stow=new T.Vector3();
  function resetTool(mode) {
    if(!held[mode]) return;
    scene.attach(held[mode]); held[mode].position.copy(stow); held[mode].quaternion.copy(holster.quaternion);
  }
  function setPose(pose,mode) {
    holster.rotation.y=pose.yaw;
    if(mode==='file_ticket')holster.position.set(-.13,-.25,-.25);
    else holster.position.set(0,-.30,-.35);
    holster.position.applyAxisAngle(up,pose.yaw).add(new T.Vector3(pose.x,pose.y,pose.z));
    stow.copy(holster.position);
    if(mode==='file_ticket') stow.y-=.061;
    resetTool(mode);
  }
  function display(vm,immersive) {
    const mode=vm.exercise?.mode;
    gateGroup.visible=mode==='route_gate';
    zoneGroup.visible=mode==='place_marker';
    stationGroup.visible=mode==='file_ticket';
    const active=mode==='route_gate'?gates:mode==='place_marker'?zones:mode==='file_ticket'?stations:null;
    if(active){
      for(const [id,object] of active)object.group.visible=vm.exercise.choices.some(choice=>choice.choice_id===id);
      mark(active,null,vm.highlight);
    }
    holster.visible=immersive && !!held[mode];
    for(const [name,prop] of Object.entries(held)) prop.visible=holster.visible && name===mode;
    if(zoneGroup.visible || vm.placedMarker) {
      const pose=site?.obstructions[vm.obstacle]??[vm.obstacle==='obstruction_a'?-2.56:2.56,0,-.63,0];
      const inspect=views[vm.obstacle==='obstruction_a'?'inspect_a':'inspect_b'];
      const locations=stopLocations(new T.Vector3(...pose.slice(0,3)),new T.Vector3(...inspect.slice(0,3)),bay.targets.get('vehicle_shortcut').sign.position);
      for(const [id,p] of Object.entries(locations)) {
        const group=zones.get(id).group;
        group.position.copy(p); group.position.y+=.034;
        group.rotation.y=Math.atan2(inspect[0]-p.x,inspect[2]-p.z);
      }
    }
    if(!zoneGroup.visible) {
      ghost.visible=!!vm.placedMarker;
      if(ghost.visible)ghost.position.copy(zones.get(vm.placedMarker).group.position).y+=.15;
    }
  }
  function mark(collection,hover,hint) {
    for(const [id,object] of collection) object.rim.material.color.setHex(id===hover?0xfdf9e6:id===hint?0x87e6dd:amber);
  }
  return {gates,zones,stations,held,ghost,holster,display,setPose,resetTool,mark};
}
