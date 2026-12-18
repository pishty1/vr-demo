import * as T from 'three';

const el = id => document.getElementById(id);
const renderer = new T.WebGLRenderer({antialias:true});
renderer.setPixelRatio(Math.min(devicePixelRatio,1.5));
renderer.xr.enabled = true;
renderer.xr.setReferenceSpaceType('local-floor');
document.body.prepend(renderer.domElement);
const scene = new T.Scene();
scene.background = new T.Color(0x354944);
const camera = new T.PerspectiveCamera(66,1,0.03,80);
camera.position.set(0,1.58,0);
camera.lookAt(0,0.95,-2.8);
function resize(){
  if(renderer.xr.isPresenting) return;
  renderer.setSize(innerWidth,innerHeight);
  camera.aspect=innerWidth/innerHeight;
  camera.updateProjectionMatrix();
}
resize(); addEventListener('resize',resize);
const targets=[];
const controllers=[];
const ray=new T.Raycaster();
function box(x,y,z,w,h,d,color){
  const mesh=new T.Mesh(new T.BoxGeometry(w,h,d),new T.MeshBasicMaterial({color}));
  mesh.position.set(x,y,z);scene.add(mesh);return mesh;
}
function panel(x,y,z,w,h,lines,action){
  const canvas=document.createElement('canvas');
  canvas.width=1024; canvas.height=Math.round(1024*h/w);
  const g=canvas.getContext('2d');
  g.fillStyle='#142e29';g.fillRect(0,0,canvas.width,canvas.height);
  g.textAlign='center';g.textBaseline='middle';
  g.font='600 '+Math.min(96,Math.floor(canvas.height/(lines.length+0.6)),Math.floor(1720/Math.max(...lines.map(s=>s.length))))+'px system-ui';
  g.fillStyle='#fff4d8';
  lines.forEach((s,i)=>g.fillText(s,512,(i+.5)*canvas.height/lines.length,966));
  const texture=new T.CanvasTexture(canvas);texture.colorSpace=T.SRGBColorSpace;
  const mesh=new T.Mesh(new T.PlaneGeometry(w,h),new T.MeshBasicMaterial({map:texture,side:T.DoubleSide}));
  mesh.position.set(x,y,z);scene.add(mesh);
  if(action){mesh.userData.act=action;targets.push(mesh);}
  return mesh;
}
function mockRoom(){
  box(0,-.07,-2,7,.14,9,0x87897c);
  box(0,1.6,-3.75,7,3.2,.12,0xc4c6b6);
  box(-3.4,1.6,-1,.15,3.2,6,0x9aaea0);
  box(3.4,1.6,-1,.15,3.2,6,0x9aaea0);
  box(.25,1.05,-3.62,1.26,2.1,.13,0x41584c);
  box(.70,.98,-3.52,.15,.045,.06,0xe4deb9);
  box(0,.006,-2.24,2.25,.012,.085,0xffcb50);
  panel(-1.03,1.52,-3.62,1.15,.50,['VISITORS','Wait at the line','for an escort.']);
}
const spots=[];
function addSpot(pos,index){
  const group=new T.Group();group.position.fromArray(pos); group.position.y+=.028;
  const ring=new T.Mesh(new T.RingGeometry(.18,.235,48),new T.MeshBasicMaterial({color:0xe2fffa,side:T.DoubleSide}));
  ring.rotation.x=-Math.PI/2;group.add(ring);scene.add(group);
  const hit=new T.Mesh(new T.CylinderGeometry(.255,.255,.045,36),new T.MeshBasicMaterial({visible:false}));
  group.add(hit);hit.userData.act=()=>select(index);targets.push(hit);spots.push(ring);
}
let picked=null,first=null,attempts=0,done=false,board;
function select(i){if(done)return;picked=i;draw();}
function confirm(){
  if(picked===null||done)return;
  first??=picked;attempts++;
  done=picked===0;picked=null;draw();
}
function reset(){picked=null;first=null;attempts=0;done=false;draw();}
function draw(){
  const lines=done?['Correct. Wait here for your escort.',first===0?'First choice: waiting line.':'First choice: doorway.','Attempts: '+attempts+'   |   Select to restart']:
    picked!==null?['Position selected.', 'Select this panel to confirm.']:
    attempts?['You crossed the visitor line.','Find the posted waiting point.','Point and trigger to try again.']:
    ['Your escort is beyond the door.','Where would you wait?', 'Point at a spot and press the trigger.'];
  el('message').textContent=lines.join(' ');
  spots.forEach((s,i)=>s.material.color.setHex(i===picked?0xffce57:0xe2fffa));
  if(board){
    targets.splice(targets.indexOf(board),1);scene.remove(board);
    board.geometry.dispose();board.material.map.dispose();board.material.dispose();
  }
  board=panel(1.27,1.45,-2.45,1.31,.47,lines,()=>done?reset():confirm());
  board.rotation.y=-.38;
  const buttons=el('actions');buttons.replaceChildren();
  const add=(label,fn)=>{const b=document.createElement('button');b.textContent=label;b.onclick=fn;buttons.append(b);};
  if(done)add('Restart',reset);
  else{add('Left spot',()=>select(0));add('Right spot',()=>select(1));if(picked!==null)add('Confirm',confirm);}
}
function act(){ray.intersectObjects(targets,false)[0]?.object.userData.act();}
renderer.domElement.addEventListener('click',e=>{
  ray.setFromCamera(new T.Vector2(2*e.clientX/innerWidth-1,1-2*e.clientY/innerHeight),camera);act();
});
for(let i=0;i<2;i++){
  const c=renderer.xr.getController(i);
  const beam=new T.Line(new T.BufferGeometry().setFromPoints([new T.Vector3(),new T.Vector3(0,0,-1)]),new T.LineBasicMaterial({color:0xd5fff6}));
  c.add(beam);scene.add(c);controllers.push({c,beam});
  c.addEventListener('selectstart',()=>{ray.setFromXRController(c);act();});
}
function inspectRoom(){
  document.title='Captured room';
  document.querySelector('h1').textContent='Captured room';
  el('mode').textContent='iPhone scan';
  el('message').textContent='Drag to look around, or enter VR on Quest.';
  const practice=document.createElement('a');
  practice.textContent='Open practice exercise';
  practice.href='./?practice';
  practice.style.color='#c0ebd9';
  el('actions').append(practice);
  const canvas=renderer.domElement;
  canvas.style.touchAction='none';
  canvas.style.cursor='grab';
  camera.rotation.order='YXZ';
  canvas.addEventListener('pointerdown',e=>{
    if(!e.isPrimary || e.button!==0)return;
    canvas.setPointerCapture(e.pointerId);
  });
  canvas.addEventListener('pointermove',e=>{
    if(!canvas.hasPointerCapture(e.pointerId)||renderer.xr.isPresenting)return;
    camera.rotation.y-=e.movementX*.004;
    camera.rotation.x=T.MathUtils.clamp(camera.rotation.x-e.movementY*.004,-1.45,1.45);
  });
}

async function start(){
  const params=new URLSearchParams(location.search);
  const preview=params.has('room-preview');
  const config=preview ? JSON.parse(sessionStorage.getItem('room-preview')) : await (await fetch('./room.json')).json();
  if(!config) throw Error('Open the preview from Captured room setup.');
  const practice=params.has('practice');
  if(config.scan && !practice){
    const {SparkRenderer,SplatMesh}=await import('@sparkjsdev/spark');
    scene.add(new SparkRenderer({renderer}));
    const room=new SplatMesh({url:config.scan,fileName:config.fileName});
    room.position.fromArray(config.position);room.rotation.set(...config.rotationDegrees.map(T.MathUtils.degToRad));room.scale.setScalar(config.scale);
    scene.add(room);await room.initialized;el('mode').textContent='Captured room';
  }else{mockRoom();el('mode').textContent='Practice layout';}
  if(config.mode==='inspect' && !practice)inspectRoom();
  else{
    addSpot(practice?[-.30,0,-1.7]:config.waitingSpot,0);
    addSpot(practice?[.30,0,-3.3]:config.doorSpot,1);
    draw();
  }
  renderer.setAnimationLoop(()=>{
    if(renderer.xr.isPresenting)for(const {c,beam} of controllers){
      ray.setFromXRController(c);beam.scale.z=ray.intersectObjects(targets,false)[0]?.distance??3;
    }
    renderer.render(scene,camera);
  });
  if(await navigator.xr?.isSessionSupported('immersive-vr')){
    const button=el('vr');button.hidden=false;button.onclick=async()=>{
      try{const session=await navigator.xr.requestSession('immersive-vr',{requiredFeatures:['local-floor']});
        await renderer.xr.setSession(session);
      }catch(e){el('mode').textContent='VR start: '+e.message;}
    };
  }
}
start().catch(e=>{el('mode').textContent='Room failed to load: '+e.message;});
if('serviceWorker' in navigator)navigator.serviceWorker.register('./sw.js').then(()=>navigator.serviceWorker.ready).then(()=>el('offline').textContent='Saved for offline use').catch(()=>el('offline').textContent='Offline save unavailable');
