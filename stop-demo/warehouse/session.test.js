import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createSession, changeSession, variant, taskOf, report, csvReport, localRecords, recordKey, RECORD_PREFIX } from './session.js';

const module = JSON.parse(readFileSync(new URL('../../warehouse-first-visit.module.json',import.meta.url)));
const date='2026-12-08T12:00:00Z';
const fresh=()=>createSession(module,'test-session',date);
const change=(s,action,value)=>changeSession(s,action,value,date,10);
const correct=s=>change(s,'answer',taskOf(s).correct_choice_id);
function assessment() {
  let s=change(fresh(),'begin');
  for(let i=0;i<3;i++) s=change(correct(s),'next');
  assert.equal(s.phase,'handover');
  return change(s,'begin');
}

test('practice allows retry and demonstration, never adds to assessment',()=>{
  let s=change(fresh(),'begin');
  s=change(s,'answer','vehicle_shortcut');
  assert.equal(change(s,'next'),s);
  assert.equal(change(s,'demonstrate'),s);
  s=change(s,'retry');
  s=change(s,'answer','route_b');
  s=change(s,'demonstrate');
  assert.equal(s.practice.D1.demonstrated,true);
  assert.equal(s.practice.D1.attempts[0].choice,'vehicle_shortcut');
  assert.equal(change(s,'next').taskIndex,1);
  assert.equal(report(s).counts.not_answered,3);
});
test('first assessment commitment persists across reload and cannot be overwritten',()=>{
  let s=assessment();
  assert.equal(taskOf(s).correct_choice_id,'route_b');
  s=JSON.parse(JSON.stringify(change(s,'answer','route_a')));
  assert.equal(change(s,'answer','route_b'),s);
  assert.equal(change(s,'hint'),s);
  s=change(s,'next'); s=change(correct(s),'next'); s=correct(s);
  const r=report(s);
  assert.equal(r.overall,'review_needed');
  assert.equal(r.rows[0].firstChoice,'Pedestrian route to Bench A');
  assert.equal(r.counts.correct_independent,2);
  assert.equal(s.status,'completed');
  for(const action of ['end','answer','next','checkpoint']) assert.equal(change(s,action,'route_b'),s);
});
test('hint and explicit trainer assistance count independently of practice',()=>{
  let s=assessment();
  s=change(s,'hint'); s=change(correct(s),'next');
  s=change(s,'assistance'); s=change(correct(s),'next');
  s=correct(s);
  assert.equal(report(s).overall,'supported');
  assert.equal(report(s).counts.correct_assisted,2);
  assert.equal(report(s).rows[1].facilitator,true);
  assert.match(csvReport(s),/correct_assisted/);
});
test('skip, end early, untouched tasks and independent completion are distinct',()=>{
  let s=assessment();
  assert.equal(change(s,'answer','unrecognised'),s);
  s=change(s,'answer','skip'); s=change(s,'end');
  const r=report(s);
  assert.equal(r.overall,'incomplete');
  assert.equal(r.counts.skipped,1); assert.equal(r.counts.not_answered,2);
  let a=assessment(); a=change(correct(a),'next'); a=change(correct(a),'next'); a=correct(a);
  assert.equal(report(a).overall,'independent'); assert.equal(report(a).counts.correct_independent,3);
  const retake=createSession(module,'new-id',date,a.id);
  assert.equal(retake.previousId,a.id); assert.equal(retake.phase,'briefing');
  assert.deepEqual(retake.assessment,{});
});
test('records use saved module snapshot and CSV protects commas and quotes',()=>{
  const s=assessment();
  variant(s).tasks[0].choices[1].label='Walkway "B", visitors';
  const answered=correct(s);
  assert.equal(report(answered).rows[0].firstChoice,'Walkway "B", visitors');
  assert.match(csvReport(answered),/"Walkway ""B"", visitors"/);
  const pairs=[['other','x'],[RECORD_PREFIX+'invalid','bad json'],[RECORD_PREFIX+s.id,JSON.stringify(answered)]];
  const storage={length:pairs.length,key:i=>pairs[i][0],getItem:k=>pairs.find(([key])=>key===k)?.[1]};
  assert.equal(localRecords(storage)[0].id,s.id); assert.equal(localRecords(storage).length,1);
});

test('physical assessment records only a valid gesture for the current task on an immersive surface',()=>{
  let s=assessment();
  const act=(session,choice,mode,surface='immersive_vr')=>changeSession(session,'answer',{choice,mode},date,10,surface);
  assert.equal(act(s,'route_b','place_marker'),s);
  assert.equal(act(s,'route_b','route_gate','floor_plan'),s);
  assert.equal(act(s,'skip','route_gate'),s);
  s=act(s,'route_a','route_gate');
  assert.equal(act(s,'route_b','route_gate'),s);
  s=change(s,'next');
  s=act(s,'beside_load','place_marker');
  s=change(s,'next');
  s=act(s,'supervisor_help_point','file_ticket');
  const rows=report(s).rows;
  assert.deepEqual(rows.map(r=>r.interaction),['route_gate','place_marker','file_ticket']);
  assert.deepEqual(rows.map(r=>r.outcome),['incorrect','incorrect','correct_independent']);
  assert.ok(rows.every(r=>r.surface==='immersive_vr'));
  assert.match(csvReport(s),/"physical_interaction"/);
  assert.match(csvReport(s),/"file_ticket"/);
});

test('an older module version retains its own storage identity and first answers',()=>{
  const old=fresh(), later=fresh();
  old.module.module_version='0.1.0'; old.module.environment_version='0.1.0';
  old.module.variants.forEach(v=>v.tasks[0].interaction_mode='world_target_choice');
  const existing=change(change(old,'begin'),'answer','route_a');
  assert.equal(existing.practice.D1.attempts[0].interaction,undefined);
  assert.equal(recordKey('/pilot/',old),recordKey('/pilot/',existing));
  assert.notEqual(recordKey('/pilot/',old),recordKey('/pilot/',later));
  assert.notEqual(recordKey('/pilot/',old),recordKey('/different-site/',old));
});
