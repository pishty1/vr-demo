import { Vector3, MathUtils } from 'three';
import { fitFrame } from '../room-fit.js';

export const siteMarks = [
  ['entry','Mark the visitor’s starting position on the floor.'],
  ['forward','Mark the second measured floor point directly ahead of the visitor.'],
  ['right','Facing forward, mark the floor to the right of that second point.'],
  ['junction','Mark the floor at the route junction.'],
  ['inspect_a','Mark a safe observation position on the first walkway.'],
  ['inspect_b','Mark a safe observation position on the second walkway.'],
  ['report_view','Mark where a visitor can see the three reporting locations.'],
  ['route_a','Mark the centre of the first pedestrian route sign at viewing height.'],
  ['vehicle_shortcut','Mark the centre of the vehicle area sign at viewing height.'],
  ['route_b','Mark the centre of the second pedestrian route sign at viewing height.'],
  ['emergency_point','Mark the emergency point sign.'],
  ['supervisor_help_point','Mark the supervisor help point sign.'],
  ['general_information_board','Mark the general information board.'],
  ['obstruction_a','Mark the floor under the first practice pallet.'],
  ['obstruction_b','Mark the floor under the assessment pallet.']
];

export function fitWarehouse(template, points, metres, filename, name) {
  if(points.length!==siteMarks.length) throw Error('Mark all warehouse locations before exporting.');
  const {transform,...frame}=fitFrame(points,metres);
  const marked=Object.fromEntries(siteMarks.map(([id],i)=>[id,transform(points[i])]));
  const site=structuredClone(template);
  site.name=name.trim() || 'Warehouse site draft';
  site.approval='';
  site.module='module.json';
  site.scan={file:filename,...frame};
  function centre(ids) {
    return ids.reduce((v,id)=>v.add(marked[id]),new Vector3()).divideScalar(ids.length);
  }
  const routes=centre(['route_a','route_b','vehicle_shortcut']);
  const reports=centre(['supervisor_help_point','emergency_point','general_information_board']);
  const look={entry:routes,junction:routes,report_view:reports,inspect_a:marked.obstruction_a.clone(),inspect_b:marked.obstruction_b.clone()};
  look.inspect_a.y+=.6; look.inspect_b.y+=.6;
  for(const [id,v] of Object.entries(site.views)) {
    const eye=marked[id].clone(); eye.y+=1.58; v.eye=eye.toArray(); v.lookAt=look[id].toArray();
    if(Math.hypot(eye.x-look[id].x,eye.z-look[id].z)<.05) throw Error('The '+id+' observation point needs a clear view of its target.');
  }
  for(const [id,l] of Object.entries(site.landmarks)) {
    const eye=marked[['route_a','route_b','vehicle_shortcut'].includes(id)?'entry':'report_view'];
    const p=marked[id]; l.pose=[...p.toArray(),MathUtils.radToDeg(Math.atan2(eye.x-p.x,eye.z-p.z))];
  }
  for(const id of Object.keys(site.obstructions)) site.obstructions[id]=[...marked[id].toArray(),0];
  return site;
}
