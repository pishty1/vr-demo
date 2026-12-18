import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { Vector3, Object3D } from 'three';
import { fitFrame, fitRoom } from '../room-fit.js';
import { fitWarehouse, siteMarks } from './site-layout.js';
import { stationPose, stopLocations } from './task-props.js';

const template=JSON.parse(readFileSync(new URL('./site.example.json',import.meta.url)));
const p=(x,y,z)=>new Vector3(x,y,z);

test('warehouse fitting preserves scale, elevations and the view-facing orientation of a sign',()=>{
  const marks={entry:p(0,0,0),forward:p(0,0,-4),right:p(2,0,-4),junction:p(0,0,-2),inspect_a:p(-1,0,-2),inspect_b:p(1,0,-2),report_view:p(0,.3,-6),
    route_a:p(-2,1.8,-4),vehicle_shortcut:p(0,1.8,-4),route_b:p(2,1.8,-4),
    emergency_point:p(-2,1.6,-9),supervisor_help_point:p(0,1.6,-9),general_information_board:p(2,1.6,-9),
    obstruction_a:p(-2,.15,-3),obstruction_b:p(2,.12,-3)};
  const raw=siteMarks.map(([key])=>marks[key].clone().multiplyScalar(.5).add(p(3,2,1)));
  const site=fitWarehouse(template,raw,4,'scan.ply','Dock 4');
  assert.equal(site.scan.scale,2);
  assert.deepEqual(site.scan.position,[-6,-4,-2]);
  const [x,y,z,yaw]=site.obstructions.obstruction_a;
  assert.deepEqual([x,z,yaw],[-2,-3,0]); assert.ok(Math.abs(y-.15)<1e-6);
  assert.equal(site.landmarks.supervisor_help_point.pose[3],0);
  assert.ok(site.landmarks.route_a.pose[3]>0);
  assert.ok(Math.abs(site.views.report_view.eye[1]-1.88)<1e-6);
  assert.equal(site.module,'module.json');assert.equal(site.approval,'');
});
test('the waiting-point exercise retains its two floor bindings and rejects collinear anchors',()=>{
  const points=[p(1,0,0),p(1,0,-2),p(2,0,-2),p(1,.02,-.5),p(1,0,-1.8)];
  const result=fitRoom(points,4,'./scan/test.ply');
  assert.deepEqual(result.waitingSpot,[0,0,-1]);assert.deepEqual(result.doorSpot,[0,0,-3.6]);
  assert.throws(()=>fitFrame([points[0],points[1],p(1,0,-1)],4));
  assert.throws(()=>fitWarehouse(template,points,4,'test.ply',''));
});
test('waiting markers follow either walkway and stay at the authored floor elevation',()=>{
  for(const sign of [-1,1]){
    const pallet=p(sign*2.5,.3,-1),eye=p(sign*2,1.88,3);
    const points=stopLocations(pallet,eye,p(0,0,-1));
    assert.ok(points.stop_and_report.z>pallet.z+1);
    assert.ok(Math.abs(points.use_vehicle_shortcut.x)<Math.abs(pallet.x));
    assert.ok(Math.abs(points.beside_load.x)>Math.abs(pallet.x));
    assert.ok(Object.values(points).every(point=>point.y===.3));
  }
});
test('a rotated reporting station puts the learner and the ticket tray on its front side',()=>{
  const sign=new Object3D(); sign.position.set(4,1.8,-6); sign.rotation.y=Math.PI/2;
  const {tray,view}=stationPose(sign);
  assert.ok(Math.abs(tray.x-4.22)<1e-6);
  assert.ok(Math.abs(view[0]-tray.x-.52)<1e-6);
  assert.ok(Math.abs(view[1]-tray.y-.38)<1e-6);
  assert.ok(view[3]<view[0]);
});
