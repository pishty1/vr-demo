import template from './warehouse/site.example.json';
import { siteMarks, fitWarehouse } from './warehouse/site-layout.js';
import * as T from 'three';
import {OrbitControls} from 'three/addons/controls/OrbitControls.js';
import {SparkRenderer,SplatMesh} from '@sparkjsdev/spark';
import {fitRoom} from './room-fit.js';

const $=id=>document.getElementById(id);
const view=document.querySelector('main');
const renderer=new T.WebGLRenderer({antialias:true});
view.append(renderer.domElement);
const scene=new T.Scene();
scene.background=new T.Color(0x32423e);
scene.add(new SparkRenderer({renderer}));
const camera=new T.PerspectiveCamera(55,1,.001,1000);
camera.position.set(0,1,3);
const controls=new OrbitControls(camera,renderer.domElement);
new ResizeObserver(()=>{
  const {clientWidth:w,clientHeight:h}=view;
  if(!w||!h)return;
  renderer.setSize(w,h,false);camera.aspect=w/h;camera.updateProjectionMatrix();
}).observe(view);
renderer.setAnimationLoop(()=>renderer.render(scene,camera));

const roomPrompts=['Mark the floor where the learner starts.','Mark the floor at the centre of the threshold.','Facing the door from the start, mark the floor to the right of the threshold.','Mark the correct waiting spot just before the tape.','Mark the second spot near the doorway.'];
const markSets={room:[],warehouse:[]};
let marks=markSets.room;
let room,file,url,radius;
function warehouse(){ return $('workflow').value==='warehouse'; }
function prompts(){ return warehouse()?siteMarks.map(mark=>mark[1]):roomPrompts; }
function config(){
  if(warehouse()) return fitWarehouse(template,marks.map(m=>m.position),$('distance').valueAsNumber,file.name,$('site-name').value);
  return fitRoom(marks.map(m=>m.position),$('distance').valueAsNumber,'./scan/'+encodeURIComponent(file.name));
}
function update(){
  $('undo').disabled=!marks.length;
  let ready=false;
  const steps=prompts();
  let message=steps[marks.length];
  if(warehouse() && message) message=(marks.length+1)+' / '+steps.length+' · '+message;
  if(marks.length===steps.length){
    try{config();ready=true;message=warehouse()?'All locations marked. Save site.json to build the site edition.':'Try the exercise to check scale and placement before saving.';}
    catch(e){message=e.message;}
  }
  $('preview').hidden=warehouse(); $('site-guidance').hidden=!warehouse(); $('site-name-label').hidden=!warehouse();
  $('save').textContent=warehouse()?'Save site.json':'Save room.json';
  $('preview').disabled=$('save').disabled=!ready;
  if(room)$('status').textContent=message;
}
function popMark(){const m=marks.pop();if(m){scene.remove(m);m.geometry.dispose();m.material.dispose();}}
$('workflow').onchange=()=>{
  for(const mark of marks) scene.remove(mark);
  marks=markSets[$('workflow').value];
  for(const mark of marks) scene.add(mark);
  $('status').textContent='Open your scan to mark the exercise locations.';update();
};
if(new URLSearchParams(location.search).has('warehouse')) {
  $('workflow').value='warehouse'; marks=markSets.warehouse;
}
update();
$('undo').onclick=()=>{popMark();update();};
$('distance').oninput=update;
$('file').onchange=async()=>{
  const next=$('file').files[0];if(!next)return;
  $('file').disabled=true;
  for(const set of Object.values(markSets)) {
    for(const mark of set) {scene.remove(mark); mark.geometry.dispose(); mark.material.dispose();}
    set.length=0;
  }
  if(room){scene.remove(room);room.dispose();room=null;}
  if(url)URL.revokeObjectURL(url);
  file=next;url=URL.createObjectURL(next);update();
  $('status').textContent='Loading '+file.name+'…';
  try{
    room=new SplatMesh({fileBytes:await file.arrayBuffer(),fileName:file.name,raycastable:true});
    await room.initialized;
    const bounds=room.getBoundingBox(true);
    radius=bounds.getSize(new T.Vector3()).length()/2;
    if(!Number.isFinite(radius)||radius<=0)throw Error('The splat has no usable extent.');
    scene.add(room);bounds.getCenter(controls.target);
    camera.position.copy(controls.target).addScaledVector(new T.Vector3(.35,.25,1.5),radius);
    camera.far=Math.max(1000,radius*20);camera.updateProjectionMatrix();controls.update();update();
  }catch(e){room?.dispose();room=null;$('status').textContent='Could not open scan. '+e.message;}
  finally{$('file').disabled=false;}
};
renderer.domElement.ondblclick=e=>{
  if(!room||marks.length===prompts().length)return;
  const rect=renderer.domElement.getBoundingClientRect();
  const ray=new T.Raycaster();
  ray.setFromCamera(new T.Vector2((e.clientX-rect.left)/rect.width*2-1,1-(e.clientY-rect.top)/rect.height*2),camera);
  const hit=ray.intersectObject(room,false)[0];
  if(!hit){$('status').textContent='No surface there. '+prompts()[marks.length];return;}
  const m=new T.Mesh(new T.SphereGeometry(radius*.008),new T.MeshBasicMaterial({color:0xffc44e,depthTest:false}));
  m.renderOrder=999;m.position.copy(hit.point);scene.add(m);marks.push(m);update();
};
$('save').onclick=()=>{
  const link=document.createElement('a');
  link.href=URL.createObjectURL(new Blob([JSON.stringify(config(),null,2)],{type:'application/json'}));
  link.download=warehouse()?'site.json':'room.json';link.click();setTimeout(()=>URL.revokeObjectURL(link.href),1000);
};
$('preview').onclick=()=>{
  const cfg={...config(),scan:url,fileName:file.name};
  sessionStorage.setItem('room-preview',JSON.stringify(cfg));
  window.open('./room.html?room-preview','_blank');
};
