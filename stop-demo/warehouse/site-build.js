import { readFile, open, stat, copyFile, mkdir } from 'node:fs/promises';
import { resolve, dirname, extname, join } from 'node:path';

const tasks = ['D1','D2','D3'];
const targets = ['route_a','vehicle_shortcut','route_b','emergency_point','supervisor_help_point','general_information_board'];
const anchors = ['entry','junction','inspect_a','inspect_b','report_view'];
const physicalModes=['route_gate','place_marker','file_ticket'];
const physicalTargets=[targets.slice(0,3),['stop_and_report','beside_load','use_vehicle_shortcut'],targets.slice(3)];
const object = value => value !== null && typeof value === 'object' && !Array.isArray(value);
const text = value => typeof value === 'string' && value.trim().length > 0;
const vector = (value,n) => Array.isArray(value) && value.length === n && value.every(Number.isFinite);
const insist = (value,message) => { if(!value) throw new Error('Site edition: '+message); };
function validateModule(m) {
  insist(text(m?.module_id) && text(m.module_version) && text(m.environment_id) && text(m.environment_version),'supply a versioned module and environment');
  insist(Array.isArray(m.briefing_rules)&&m.briefing_rules.length&&m.briefing_rules.every(text),'supply the site briefing');
  for (const phase of ['practice','assessment']) {
    const v=m.variants?.find(item=>item.phase===phase);
    insist(v?.tasks?.length===3,phase+' requires three decisions');
    v.tasks.forEach((t,i)=>{
      insist(t.task_id===tasks[i]&&text(t.prompt)&&m.learning_objectives?.some(o=>o.objective_id===t.objective_id&&text(o.text)),'invalid task '+t.task_id);
      insist(anchors.includes(t.spawn_anchor_id)&&t.allowed_viewpoint_ids?.includes(t.spawn_anchor_id)&&t.allowed_viewpoint_ids.every(x=>anchors.includes(x)),'invalid viewpoints for '+t.task_id);
      insist(t.choices?.length>=2&&t.choices.length<=4&&new Set(t.choices.map(c=>c.choice_id)).size===t.choices.length,'invalid choices for '+t.task_id);
      insist(t.choices.some(c=>c.choice_id===t.correct_choice_id)&&t.choices.every(c=>text(c.choice_id)&&c.choice_id!=='skip'&&text(c.label)&&text(c.feedback)),'invalid answer or feedback for '+t.task_id);
      insist(t.choices.every(c=>i===1?c.target_id===null:targets.includes(c.target_id)&&c.choice_id===c.target_id),'invalid physical targets for '+t.task_id);
      const legacy=i===1?'panel_choice':'world_target_choice';
      insist(t.interaction_mode===legacy || t.interaction_mode===physicalModes[i],'invalid interaction mode for '+t.task_id);
      if(t.interaction_mode===physicalModes[i]){
        insist(t.choices.every(c=>physicalTargets[i].includes(c.choice_id)),'unbound interaction choice for '+t.task_id);
        if(i===1)insist(t.prop_setup?.some(p=>p.active&&['obstruction_a','obstruction_b'].includes(p.pose_id)),'a marker exercise needs a visible pallet');
      }
      insist(text(t.hint?.text)&&Array.isArray(t.hint.highlight_target_ids)&&t.hint.highlight_target_ids.every(id=>targets.includes(id)),'invalid hint for '+t.task_id);
      insist(Array.isArray(t.prop_setup)&&t.prop_setup.every(p=>p.prop_id==='route_obstruction'&&['obstruction_storage','obstruction_a','obstruction_b'].includes(p.pose_id)),'invalid prop placement for '+t.task_id);
    });
  }
}

export async function loadSite(filename) {
  insist(filename,'run npm run build:site -- /path/to/site.json');
  const dir=dirname(resolve(filename));
  const config=JSON.parse(await readFile(resolve(filename),'utf8'));
  insist(text(config.name)&&text(config.module)&&text(config.destinations?.practice)&&text(config.destinations?.assessment),'supply the site, module and two destination names');
  const module=JSON.parse(await readFile(resolve(dir,config.module),'utf8'));
  validateModule(module);
  const { scan, views, landmarks, obstructions }=config;
  insist(object(scan)&&text(scan.file)&&scan.scale>0&&Number.isFinite(scan.scale)&&vector(scan.position,3)&&vector(scan.rotationDegrees,3),'supply a fitted scan transform in metres');
  for(const id of anchors) {
    const a=views?.[id];
    insist(text(a?.label)&&vector(a.eye,3)&&vector(a.lookAt,3)&&Math.hypot(a.eye[0]-a.lookAt[0],a.eye[2]-a.lookAt[2])>.05,'invalid viewpoint '+id);
  }
  for(const id of targets) {
    const l=landmarks?.[id];
    insist(text(l?.code)&&text(l.label)&&text(l.legend)&&vector(l.pose,4),'invalid sign '+id);
  }
  for(const id of ['obstruction_a','obstruction_b']) insist(vector(obstructions?.[id],4),'invalid pallet pose '+id);
  const input=resolve(dir,scan.file), ext=extname(input).toLowerCase();
  insist(['.ply','.spz'].includes(ext),'use a Gaussian PLY or SPZ file');
  const fd=await open(input,'r');const header=Buffer.alloc(16384);let length;
  try { length=(await fd.read(header)).bytesRead; } finally { await fd.close(); }
  if(ext==='.ply') {
    const h=header.toString('latin1',0,length).split('end_header')[0];
    insist(h.startsWith('ply')&&['f_dc_0','opacity','scale_0','rot_0'].every(field=>new RegExp('property \\w+ '+field+'(?:\\r?\\n)').test(h)),'PLY needs trained Gaussian properties');
  } else {
    const gzip=header[0]===31&&header[1]===139, magic=header.toString('ascii',0,4)==='NGSP';
    insist(gzip||magic,'the file has no SPZ signature');
  }
  insist((await stat(input)).isFile(),'scan must be a file');
  const approval=typeof config.approval==='string'?config.approval.trim():'';
  module.content_status=approval?'site_review_reference_supplied':'site_draft';
  const output='site/warehouse'+ext;
  const site={name:config.name,approval,destinations:config.destinations,views,landmarks,obstructions,
    scan:{file:output,position:scan.position,rotationDegrees:scan.rotationDegrees,scale:scan.scale},module};
  return {site, async copyInto(build) { await mkdir(join(build,'site'),{recursive:true}); await copyFile(input,join(build,output)); }};
}
