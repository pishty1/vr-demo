import * as THREE from 'three';

export const places = {
  entry: 'Visitor entrance', junction: 'Route junction', inspect_a: 'Bench A walkway',
  inspect_b: 'Bench B walkway', report_view: 'Reporting points', overview: 'Visitor entrance'
};
// x, eye height, z, look-at x, look-at y, look-at z. Floor coordinates are in metres.
export const views = {
  overview: [1.05,2.12,5.15, -.5,1.58,-3.9], entry: [0,1.58,4.38, 0,1.26,-2.8],
  junction: [0,1.58,2.9, 0,1.11,-3.9], inspect_a: [-1.72,1.58,2.15, -2.16,.24,-.2],
  inspect_b: [1.72,1.58,2.15, 2.16,.24,-.2], report_view: [0,1.58,-5.55, 0,1.56,-7.45]
};
export const landmarks = {
  route_a: ['A','BENCH A','PEDESTRIAN ROUTE',-2.56,2.05,-3.12],
  vehicle_shortcut: ['V','VEHICLE AREA','VEHICLE ACCESS',0,2.32,-3.75],
  route_b: ['B','BENCH B','PEDESTRIAN ROUTE',2.56,2.05,-3.12],
  emergency_point: ['+','EMERGENCY','EMERGENCY POINT',-2.22,1.65,-7.28],
  supervisor_help_point: ['S','SUPERVISOR','HELP POINT',0,1.65,-7.28],
  general_information_board: ['i','INFORMATION','GENERAL NOTICEBOARD',2.22,1.65,-7.28]
};

function faceTexture(width, height, paint) {
  const canvas = document.createElement('canvas');
  canvas.width = width; canvas.height = height;
  const ctx = canvas.getContext('2d');
  paint(ctx, width, height);
  const texture = new THREE.CanvasTexture(canvas);
  texture.colorSpace = THREE.SRGBColorSpace;
  texture.anisotropy = 4;
  return texture;
}

export function buildBay(scene,signColours,{includeLift=true}={}) {
  const structure = [], fittings = [];
  let pieces = structure;
  const cube = new THREE.BoxGeometry(1,1,1);
  const transform = new THREE.Object3D();
  let seed = 4522;
  function random() {
    seed = (Math.imul(1664525,seed) + 1013904223) >>> 0;
    return seed / 4294967296;
  }
  function box(x,y,z,w,h,d,color,rotation = 0,tilt = 0) {
    transform.position.set(x,y,z);
    transform.scale.set(w,h,d);
    transform.rotation.set(0,rotation,tilt);
    transform.updateMatrix();
    pieces.push([transform.matrix.clone(), color]);
  }
  const floorMap = faceTexture(256,256,(c,w,h) => {
    const image = c.createImageData(w,h);
    for(let i=0;i<image.data.length;i+=4) {
      const v = 134 + random()*16;
      image.data[i]=v; image.data[i+1]=v+2; image.data[i+2]=v-2; image.data[i+3]=255;
    }
    c.putImageData(image,0,0);
    c.strokeStyle='rgba(60,67,65,.22)'; c.lineWidth=1.5; c.strokeRect(0,0,w,h);
  });
  floorMap.wrapS=floorMap.wrapT=THREE.RepeatWrapping; floorMap.repeat.set(8,10);
  const slab = new THREE.Mesh(new THREE.PlaneGeometry(28.24,15.1),new THREE.MeshStandardMaterial({map:floorMap,roughness:.92}));
  slab.position.set(6.99,0,-.1); slab.rotation.x=-Math.PI/2; slab.receiveShadow=true; scene.add(slab);

  // Painted route edges and crossing bars stay fixed in both visits.
  for(const x of [-2.56,2.56]) {
    box(x,.008,-.8,1.34,.008,7.1,0x637a70);
    for(const side of [-1,1]) box(x+side*.68,.015,-.8,.065,.01,7.2,0xf4d362);
  }
  box(0,.009,2.72,6.55,.009,.7,0x637a70);
  box(0,.015,3.05,6.56,.01,.065,0xf4d362);
  for (const x of [-1.37,1.37]) box(x,.014,-1.5,.06,.01,6.25,0xe1bf68);
  for(let z=-4.35;z<1.2;z+=.54) {
    for(const x of [-1.21,1.21]) box(x,.018,z,.095,.009,.45,0xddbe65,x<0?.62:-.62);
  }
  // Enclosure, clerestory, corrugated walls and repeated steel portal frames.
  box(6.99,3.1,-7.68,28.38,6.2,.22,0xc4c9bf);
  box(6.99,.62,-7.54,28.28,1.24,.10,0x536864);
  for(const x of [-7.1,21.08]) {
    box(x,3,-.2,.18,6.0,15.2,0xb4c0b9);
    for(let z=-7.3;z<7.2;z+=.45) box(x-Math.sign(x)*.07,3.0,z,.065,5.95,.036,0x9ca9a3);
  }
  box(6.99,5.94,-.1,28.58,.1,15.3,0xa6b1ab);
  for(let z=-7.1;z<7.8;z+=2.75) {
    box(6.99,5.48,z,28.18,.22,.16,0x415553);
    for(const x of [-6.93,6.93,20.91]) {
      box(x,2.69,z,.18,5.38,.17,0x465c58);
      box(x-Math.sign(x)*.90,5.02,z,2.0,.105,.14,0x506560,0,x<0?.42:-.42);
    }
    for(const x of [-2.1,2.1,11.9,16.1]) {
      box(x,5.24,z,.17,.09,1.28,0x697873);
      box(x,5.18,z,.145,.025,1.21,0xf7f1ce);
    }
  }
  for(let x=-5.8;x<20.7;x+=1.45) {
    box(x,4.12,-7.52,1.35,1.16,.06,0xd5e5db);
    box(x,4.12,-7.45,.038,1.16,.03,0x859792);
    box(x,4.12,-7.43,1.36,.04,.03,0x859792);
  }
  // The roller shutter and its protected jambs mark the loading end of the bay.
  box(5.15,1.67,-7.42,2.95,3.34,.12,0x445453);
  for(let y=.13;y<3.12;y+=.17)box(5.15,y,-7.33,2.76,.147,.06,0x83928f);
  for(const x of [3.65,6.65]){
    box(x,1.67,-7.28,.11,3.33,.16,0x596762);
    box(x,.42,-6.99,.16,.84,.16,0xdbaf49);
    box(x,.56,-6.99,.17,.15,.17,0x494c43);
  }
  pieces = fittings;
  const tones=[0xb78c61,0xc69b69,0xab8159,0xcbab78,0xa78464,0xc3a47c];
  function carton(x,base,z,w,h,d) {
    const color = tones[Math.floor(random()*tones.length)];
    box(x,base+h/2,z,w,h,d,color);
    box(x,base+h*.51,z,w*.105,h*1.012,d*1.006,0xd3b788);
    box(x,base+h*.51,z,w*1.002,h*.115,d*1.006,0xb4946b);
    box(x+w*.28,base+h*.66,z+d*.506,w*.19,h*.19,.006,0xe2dbc6);
  }
  for(const side of [-1,1]) {
    const x=side*4.98;
    for(let post=0;post<5;post++) {
      const z=-6.05+post*2.6;
      for(const dx of [-.73,.73]) {
        box(x+dx,1.99,z,.095,3.98,.12,0x355e63);
        box(x+dx,.10,z,.20,.2,.24,0xe7b647);
      }
      for(const y of [1.05,2.42,3.79]) box(x,y,z,1.53,.082,.09,0x526f71);
    }
    for(let bay=0;bay<4;bay++) {
      const z=-4.75+bay*2.6;
      for(const level of [.23,1.55,2.86]) {
        box(x,level,z,1.48,.09,2.49,0x786a57);
        for(const dx of [-.75,.75]) box(x+dx,level+.025,z,.08,.14,2.56,0xbc6534);
        for(let k=0;k<3;k++) {
          const zc=z-.83+k*.82;
          const h=.46+random()*.36;
          carton(x,level+.055,zc,1.02+random()*.25,h,.70);
          if(random()>.37) carton(x+.05,level+.055+h,zc,.83,.28+random()*.16,.63);
        }
      }
    }
  }
  // Inbound stock occupies the east wall, leaving a cross aisle at reception.
  for(const z of [-4.8,-1.6,1.6,4.8]) {
    for(const dx of [-.88,.88])for(const dz of [-1.46,1.46]){
      box(18.85+dx,2.05,z+dz,.10,4.1,.12,0x355e63);
      box(18.85+dx,.19,z+dz,.19,.38,.19,0xe7b647);
    }
    for(const level of [.22,1.53,2.84]){
      box(18.85,level,z,1.84,.10,3,0x786a57);
      box(17.93,level,z,.09,.17,3.02,0xbc6534);
      for(const dz of [-.94,0,.94]){
        const h=.42+random()*.29;
        carton(18.7,level+.06,z+dz,1.22,h,.81);
        if(random()>.35)carton(18.7,level+.06+h,z+dz,.94,.37,.72);
      }
    }
  }
  // Crated freight on timber skids, with steel bands, waybills and fork pockets.
  for(const z of [-4.5,-1.4,1.8]){
    for(const dz of [-.59,0,.59])box(12.8,.09,z+dz,2.15,.18,.17,0x896849);
    for(let n=0;n<7;n++)box(11.91+n*.3,.22,z,.26,.09,1.58,0xad8359);
    box(12.8,.89,z,1.94,1.25,1.38,0xa98960);
    for(const dz of [-.46,.46])box(12.8,.91,z+dz,1.96,1.30,.048,0x45585b);
    box(11.819,.99,z,.015,.22,.31,0xe2dbc6);
  }
  // Flush checker plate at the receiving threshold and inset concrete pour joints.
  box(10.5,.009,4.6,2.8,.014,1.1,0x73858a);
  for(const x of [10.5,15.6])box(x,.004,-.2,.021,.006,14.5,0x79817e);
  for(const z of [-3.6,.2,4])box(13.98,.004,z,13.8,.006,.022,0x79817e);
  // Workbenches with tool boards and two bollards at vehicle access.
  for(const x of [-2.56,2.56]) {
    for(const dx of [-.55,.55]) for(const dz of [-.26,.26]) box(x+dx,.46,-4.22+dz,.075,.92,.075,0x435754);
    box(x,.94,-4.22,1.33,.105,.60,0xad8359);
    box(x,1.18,-4.49,1.26,.45,.05,0x617470);
    box(x-.37,1.02,-4.18,.36,.09,.23,0x374c4e);
  }
  for(const x of [-1.05,1.05]) {
    box(x,.31,-3.38,.12,.62,.12,0xe5b74a);
    box(x,.43,-3.38,.126,.14,.126,0x3d4944);
  }
  // Unity installs its shared equipment mesh separately.
  if(includeLift){
    // A parked lift gives the vehicle lane a recognisable scale and use.
    const truckX=.69,truckZ=-1.68,yaw=-.15;
    const truckPoint=(x,y,z)=>new THREE.Vector3(x,y,z).applyAxisAngle(THREE.Object3D.DEFAULT_UP,yaw).add(new THREE.Vector3(truckX,0,truckZ));
    function truckBox(x,y,z,w,h,d,color){const p=truckPoint(x,y,z);box(p.x,p.y,p.z,w,h,d,color,yaw);}
    const yellow=0xcb9437, frame=0x354044;
    truckBox(0,.30,-.12,.91,.32,1.48,frame);
    truckBox(0,.51,-.32,.94,.35,1.05,yellow);
    truckBox(0,.75,-.64,.87,.37,.40,yellow);
    truckBox(0,.70,-.06,.47,.09,.40,frame);
    truckBox(0,.91,-.24,.46,.36,.09,frame);
    truckBox(0,.88,.31,.46,.16,.13,0x566364);
    for(const x of [-.40,.40]) {
      for(const z of [-.59,.39])truckBox(x,1.31,z,.056,1.23,.07,frame);
      truckBox(x,1.98,-.10,.08,.065,1.10,yellow);
      truckBox(x*.85,1.03,.64,.075,1.97,.13,frame);
      truckBox(x*.68,.12,.96,.083,.064,.73,0x586566);
    }
    for(const z of [-.60,-.28,.05,.38])truckBox(0,1.98,z,.82,.055,.055,frame);
    for(const y of [.22,.53,1.80])truckBox(0,y,.65,.70,.065,.09,frame);
    truckBox(-.27,.83,-.83,.12,.07,.035,0xb65839);
    truckBox(.27,.83,-.83,.12,.07,.035,0xb65839);
    const tyre=new THREE.CylinderGeometry(1,1,1,16); tyre.rotateZ(Math.PI/2);
    const wheels=new THREE.InstancedMesh(tyre,new THREE.MeshStandardMaterial({roughness:.86}),8);
    let wheel=0;
    for(const x of [-.46,.46])for(const z of [-.58,.43]){
      const radius=z>0 ? .276 : .224;
      for(const hub of [false,true]){
        transform.position.copy(truckPoint(x+(hub?Math.sign(x)*.078:0),radius,z));
        const outerRadius=hub ? radius*.48 : radius;
        transform.rotation.set(0,yaw,0); transform.scale.set(hub ? .046 : .165,outerRadius,outerRadius);
        transform.updateMatrix(); wheels.setMatrixAt(wheel,transform.matrix);
        wheels.setColorAt(wheel++,new THREE.Color(hub?0x7d8273:0x252e30));
      }
    }
    wheels.castShadow=true; scene.add(wheels);
  }
  for(const [i,x] of [-2.22,0,2.22].entries()) {
    box(x,1.42,-7.42,1.6,1.7,.14,i===2?0x836d50:0x4f655f);
    box(x,.98,-7.31,.88,.08,.18,0x9a9e8e);
  }

  // Fixture details distinguish the three reporting points at close range.
  box(-2.22,1.17,-7.26,.46,.32,.16,0x974b39);
  box(-2.22,1.17,-7.16,.08,.19,.06,0xe0dace);
  box(0,.95,-7.12,1.12,.07,.37,0xa98960);
  box(.27,1.04,-7.13,.29,.10,.16,0x344947);
  box(.27,1.10,-7.13,.25,.045,.075,0x656c60);
  for(const [x,y] of [[1.84,1.20],[2.13,1.11],[2.42,1.21],[2.64,1.08]]) {
    box(x,y,-7.315,.18,.235,.014,0xe3dfca);
    for(const shift of [0,.039,-.045]) box(x,y+shift,-7.305,.132,.008,.01,0x839083);
  }
  const tint = new THREE.Color();
  for (const batch of [structure, fittings]) {
    const body = new THREE.InstancedMesh(cube,new THREE.MeshStandardMaterial({roughness:.88}),batch.length);
    batch.forEach(([m,color],i) => { body.setMatrixAt(i,m); body.setColorAt(i,tint.setHex(color)); });
    body.castShadow=batch===fittings;
    body.receiveShadow=true;
    scene.add(body);
  }

  return buildInteractions(scene,undefined,signColours);
}

export function buildInteractions(scene, site, signColours={}) {
  const cube = new THREE.BoxGeometry(1,1,1);
  function plane(texture,w,h,x,y,z,parent = scene) {
    const object = new THREE.Mesh(new THREE.PlaneGeometry(w,h),new THREE.MeshBasicMaterial({map:texture}));
    object.position.set(x,y,z);
    parent.add(object);
    return object;
  }
  const targets = new Map();
  const definitions = site ? Object.fromEntries(Object.entries(site.landmarks).map(([id,l])=>[id,[l.code,l.label,l.legend,...l.pose]])) : landmarks;
  for(const [id,[symbol,title,sub,x,y,z,yaw=0]] of Object.entries(definitions)) {
    const route = id.startsWith('route') || id === 'vehicle_shortcut';
    const w = route ? 1.61 : 1.39, h = route ? .62 : .58;
    const bg = signColours[id] ?? (id==='vehicle_shortcut' ? '#5a482a' : id==='emergency_point' ? '#754a40' : '#243b39');
    const accent = route ? '#f0d376' : '#ccdbbd';
    const tex=faceTexture(768,300,(c,W,H) => {
      c.fillStyle=bg; c.fillRect(0,0,W,H);
      c.fillStyle=accent; c.fillRect(0,0,11,H); c.fillRect(29,38,132,139);
      c.fillStyle=bg; c.font='bold 92px Arial'; c.textAlign='center'; c.fillText(symbol,94,142);
      c.textAlign='left'; c.fillStyle='#fff6da'; c.font='bold 62px Arial'; c.fillText(title,187,134,W-210);
      c.fillStyle=accent; c.fillRect(30,202,W-60,3); c.font='bold 32px Arial'; c.fillText(sub,32,258);
    });
    const sign=plane(tex,w,h,x,y,z);
    sign.name=id; sign.userData.targetId=id; sign.rotation.y=THREE.MathUtils.degToRad(yaw);
    if(route && !site) {
      const board=new THREE.Mesh(cube,new THREE.MeshStandardMaterial({color:0x596862}));
      board.scale.set(w+.025,h+.025,.032);
      board.position.z=-.019;
      sign.add(board);
      const post=new THREE.Mesh(cube,new THREE.MeshStandardMaterial({color:0x51645b}));
      post.position.set(x-w*.45,y/2,z-.05); post.scale.set(.065,y,.065); scene.add(post);
    }
    const frame=new THREE.Mesh(new THREE.PlaneGeometry(w+.095,h+.095),new THREE.MeshBasicMaterial({color:0xffd05b}));
    frame.position.copy(sign.position); frame.rotation.copy(sign.rotation); frame.translateZ(-.014); frame.visible=false; scene.add(frame);
    targets.set(id,{sign,frame});
  }
  const obstruction=new THREE.Group();
  const propBox=(x,y,z,w,h,d,color) => {
    const mesh=new THREE.Mesh(cube,new THREE.MeshStandardMaterial({color,roughness:.94}));
    mesh.position.set(x,y,z); mesh.scale.set(w,h,d); mesh.castShadow=true; mesh.receiveShadow=true; obstruction.add(mesh);
  };
  for (const x of [-.47,0,.47]) propBox(x,.075,0,.14,.15,.92,0x896849);
  for(let z=-.37;z<=.4;z+=.18) propBox(0,.18,z,1.32,.075,.13,0xb38c5d);
  for(const x of [-.32,.32]) {
    propBox(x,.51,0,.61,.58,.76,0xb98e5c); propBox(x,.51,0,.08,.587,.77,0xd7bd8e);
  }
  propBox(-.18,.99,-.04,.73,.37,.62,0xc9a36e); propBox(-.18,.99,-.04,.085,.38,.63,0xe0c596);
  const notice = faceTexture(512,146,(c,w,h) => {
    c.fillStyle='#edcf79'; c.fillRect(0,0,w,h); c.fillStyle='#343c34';
    c.textAlign='center'; c.font='bold 56px Arial'; c.fillText('DELIVERY',w/2,96);
  });
  plane(notice,.45,.13,-.24,.54,.39,obstruction);
  scene.add(obstruction); obstruction.visible=false;
  return {
    targets,
    setObstacle(pose) {
      obstruction.visible=pose==='obstruction_a'||pose==='obstruction_b';
      if (!obstruction.visible) return;
      const [x,y,z,yaw] = site ? site.obstructions[pose] : [pose==='obstruction_a'?-2.56:2.56,0,-.63,0];
      obstruction.position.set(x,y,z); obstruction.rotation.y=THREE.MathUtils.degToRad(yaw);
    },
    highlight(id) { for(const [name,t] of targets) t.frame.visible=name===id; }
  };
}
