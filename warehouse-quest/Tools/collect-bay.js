// Authoring only. Bake the existing warehouse geometry and painted signage into Unity assets.
import * as T from '../../stop-demo/node_modules/three/build/three.module.js';
import {buildBay,views} from '../../stop-demo/warehouse/bay.js';
import {makeTaskProps} from '../../stop-demo/warehouse/task-props.js';

// Match the Unity signs and metalwork during authoring, with no extra Quest materials.
const signColours={
  route_a:'#98400f',route_b:'#98400f',vehicle_shortcut:'#5a482a',
  emergency_point:'#873d32',supervisor_help_point:'#563583',
  general_information_board:'#1b5098',control:'#29394f'
};
const metal=new Map([
  [0x355e63,0x3c526e],[0x526f71,0x64748a],[0x536864,0x65758a],
  [0x415553,0x48576b],[0x465c58,0x566374],[0x506560,0x637489],
  [0x445453,0x465469],[0x596762,0x66758a],[0x435754,0x566374],
  [0x374c4e,0x303d50],[0x4f655f,0x566374],[0x344947,0x232b37],
  [0x596862,0x66758a],[0x51645b,0x566374],[0x324d50,0x566374]
]);
export function collectBay() {
  const scene=new T.Scene(),bay=buildBay(scene,signColours,{includeLift:false}),pallet=scene.children.at(-1);
  const props=makeTaskProps(scene,bay,views,null,signColours), parts=[],art=[], maps=new Map();
  const layout={views:Object.entries(views).map(([id,a])=>({id,eye:a.slice(0,3),aim:a.slice(3)})),markers:[]};
  function encoded(array){
    const bytes=new Uint8Array(array.buffer); let text='';
    for(let start=0;start<bytes.length;start+=8192) text+=String.fromCharCode(...bytes.subarray(start,start+8192));
    return btoa(text);
  }
  function imageOf(map){
    if(!map)return '';
    if(!maps.has(map.image)){
      const id='paint-'+art.length;
      maps.set(map.image,id);art.push({id,data:map.image.toDataURL('image/png').split(',')[1]});
    }
    return maps.get(map.image);
  }
  const vec=new T.Vector3(),uv=new T.Vector2(),normalMat=new T.Matrix3(),tint=new T.Color();
  const white=new T.Color(1,1,1);
  const finishes=new Map();
  for(const [finish,colors] of Object.entries({
    tread:[0x73858a],
    carton:[0xb78c61,0xc69b69,0xab8159,0xcbab78,0xa78464,0xc3a47c,0xb98e5c,0xc9a36e],
    timber:[0x786a57,0xad8359,0x896849,0xb38c5d,0xa98960],
    cladding:[0xb4c0b9,0xc4c9bf],
    concrete:[0x637a70]
  }))for(const color of colors)finishes.set(color,finish);
  function collect(id,root,objects){
    scene.updateMatrixWorld(true);
    const inverse=root.matrixWorld.clone().invert(),groups=new Map();
    for(const object of objects){
      if(!object.isMesh||!object.material.visible)continue;
      const material=object.material, map=material.map, image=imageOf(map),lit=!!material.isMeshStandardMaterial;
      const geo=object.geometry,vertices=geo.getAttribute('position'),normals=geo.getAttribute('normal'),uvs=geo.getAttribute('uv');
      for(let k=0;k<(object.isInstancedMesh?object.count:1);k++){
        const m=new T.Matrix4().multiplyMatrices(inverse,object.matrixWorld); tint.copy(material.color);
        if(object.isInstancedMesh){
          const inst=new T.Matrix4();object.getMatrixAt(k,inst);m.multiply(inst);
          if(object.instanceColor){const c=new T.Color();object.getColorAt(k,c);tint.multiply(c);}
        }
        const replacement=metal.get(tint.getHex());
        const col=(replacement===undefined?tint.clone():new T.Color(replacement)).convertLinearToSRGB();
        // The authored box palette identifies the material on each instanced mesh.
        const finish=(id==='bay' && object.geometry.type==='PlaneGeometry' && map?.repeat.x===8)
          ? 'concrete' : (lit && !map ? finishes.get(tint.getHex()) : '') || '';
        const floorDetail=id==='bay' && object.isInstancedMesh && (finish==='tread' || tint.getHex()===0x79817e);
        const key=image+'/'+lit+'/'+finish+'/'+floorDetail;
        if(!groups.has(key))groups.set(key,{image,finish,lit,floorDetail,position:[],normal:[],uv:[],color:[],indices:[]});
        const g=groups.get(key),start=g.position.length/3;
        // Match the dispatch hall's green paint over its world-aligned concrete.
        if(finish==='concrete' && !map)col.setRGB(124/255,175/255,144/255);
        else if(finish)col.lerp(white,.82);
        normalMat.getNormalMatrix(m);
        for(let i=0;i<vertices.count;i++){
          vec.fromBufferAttribute(vertices,i).applyMatrix4(m);g.position.push(vec.x,vec.y,-vec.z);
          vec.fromBufferAttribute(normals,i).applyNormalMatrix(normalMat);g.normal.push(vec.x,vec.y,-vec.z);
          if(uvs)uv.fromBufferAttribute(uvs,i);else uv.set(0,0);
          g.uv.push(uv.x*(map?.repeat.x??1),uv.y*(map?.repeat.y??1));
          g.color.push(Math.round(255*col.r),Math.round(255*col.g),Math.round(255*col.b),255);
        }
        const ix=geo.index?.array;
        for(let i=0;i<(ix?.length??vertices.count);i+=3)g.indices.push(start+(ix?.[i]??i),start+(ix?.[i+2]??i+2),start+(ix?.[i+1]??i+1));
      }
    }
    parts.push({id,batches:[...groups.values()].map(g=>({image:g.image,finish:g.finish,lit:g.lit,floorDetail:g.floorDetail,position:encoded(new Float32Array(g.position)),
      normal:encoded(new Float32Array(g.normal)),uv:encoded(new Float32Array(g.uv)),color:encoded(new Uint8Array(g.color)),indices:encoded(new Int32Array(g.indices))}))});
  }
  const visible=[];scene.traverseVisible(o=>visible.push(o));collect('bay',scene,visible);
  function part(id,obj){const items=[];obj.traverse(o=>items.push(o));collect(id,obj,items);}
  part('pallet',pallet);part('cone',props.held.place_marker);part('ticket',props.held.file_ticket);part('stand',props.holster);
  for(const [kind,entries] of [['gate',props.gates],['station',props.stations]]){
    for(const [id,item] of entries){
      part(kind+'-'+id,item.group);
      layout.markers.push({kind,id,position:item.group.position.toArray(),yaw:item.group.rotation.y,sign:bay.targets.get(id).sign.position.toArray(),view:item.view});
    }
  }
  for(const [id,v] of props.zones)part('zone-'+id,v.group);
  for(const side of ['a','b']){
    props.display({exercise:{mode:'place_marker',choices:[...props.zones.keys()].map(choice_id=>({choice_id}))},obstacle:'obstruction_'+side},false);
    for(const [id,v] of props.zones)layout.markers.push({kind:'zone_'+side,id,position:v.group.position.toArray(),yaw:v.group.rotation.y});
  }
  return {parts,layout,art};
}
