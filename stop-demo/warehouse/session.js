// Durable decisions are separate from the learner's unconfirmed selection.
export const BUILD = '1.1.0';
export const RECORD_PREFIX = 'warehouse-induction.v1.';
export const interactionNames = {
  route_gate: 'Entered a gate', place_marker: 'Placed a waiting marker', file_ticket: 'Filed an incident ticket'
};

export function createSession(module, id, now, previousId = null) {
  return {
    schema: 1, id, previousId, build: BUILD, module: structuredClone(module),
    status: 'in_progress', phase: 'briefing', taskIndex: 0, stage: 'choosing',
    startedAt: now, updatedAt: now, endedAt: null, activeMs: 0, revision: 0,
    practice: {}, assessment: {}
  };
}

export function variant(session, phase = session.phase) {
  return session.module.variants.find(item => item.phase === phase);
}

export function taskOf(session) {
  return variant(session)?.tasks[session.taskIndex];
}

function progress(s) {
  const tasks = variant(s).tasks;
  s.stage = 'choosing';
  if (s.taskIndex + 1 < tasks.length) {
    s.taskIndex++;
    return;
  }
  s.phase = 'handover';
  s.taskIndex = 0;
}

export function changeSession(previous, action, value, now, elapsed = 0, surface = 'unspecified') {
  if (previous.status !== 'in_progress') return previous;
  const s = structuredClone(previous);
  const task = taskOf(s);
  const entry = task && (s[s.phase][task.task_id] ??= { hints: 0, facilitator: false, attempts: [], demonstrated: false });
  const choosing = entry && s.stage === 'choosing';
  switch (action) {
    case 'checkpoint':
      if (!elapsed) return previous;
      break;
    case 'begin':
      if (s.phase !== 'briefing' && s.phase !== 'handover') return previous;
      s.phase = s.phase === 'briefing' ? 'practice' : 'assessment';
      s.taskIndex = 0;
      s.stage = 'choosing';
      break;
    case 'hint':
      if (!choosing || !variant(s).allow_training_hints) return previous;
      entry.hints++;
      break;
    case 'assistance':
      if (!choosing || entry.facilitator) return previous;
      entry.facilitator = true;
      break;
    case 'answer': {
      if (!choosing) return previous;
      const physical = typeof value === 'object' && value !== null;
      const choiceId = physical ? value.choice : value;
      if (physical && (surface !== 'immersive_vr' || value.mode !== task.interaction_mode || !Object.hasOwn(interactionNames,value.mode))) return previous;
      const skip = !physical && value === 'skip' && variant(s).allow_skip;
      const choice = task.choices.find(c => c.choice_id === choiceId);
      if (!choice && !skip) return previous;
      if (s.phase === 'assessment' && entry.attempts.length) return previous;
      entry.attempts.push({ choice: skip ? null : choiceId, at: now, surface, assisted: !!(entry.hints || entry.facilitator),
        ...(physical ? {interaction:value.mode} : {}) });
      s.stage = 'feedback';
      if (s.phase === 'assessment' && s.taskIndex === variant(s).tasks.length - 1) {
        s.status = 'completed';
        s.phase = 'debrief';
        s.endedAt = now;
      }
      break;
    }
    case 'retry':
      if (s.phase !== 'practice' || s.stage !== 'feedback' || entry.attempts.at(-1)?.choice === task.correct_choice_id || entry.demonstrated) return previous;
      s.stage = 'choosing';
      break;
    case 'demonstrate':
      if (s.phase !== 'practice' || s.stage !== 'feedback' || entry.attempts.length < 2 || entry.attempts.at(-1)?.choice === task.correct_choice_id || entry.demonstrated) return previous;
      entry.demonstrated = true;
      break;
    case 'next':
      if (!task || s.stage !== 'feedback') return previous;
      if (s.phase === 'practice' && !entry.demonstrated && entry.attempts.at(-1)?.choice !== task.correct_choice_id) return previous;
      progress(s);
      break;
    case 'end':
      s.endedAt = now;
      s.status = 'ended_early';
      s.phase = 'debrief';
      break;
    default:
      return previous;
  }
  s.activeMs += Math.max(0, Math.round(elapsed));
  s.updatedAt = now;
  s.revision++;
  return s;
}

export const outcomeNames = {
  correct_independent: 'Independent', correct_assisted: 'With help', incorrect: 'Review',
  skipped: 'Skipped', not_answered: 'Unanswered'
};
export const resultNames = {
  independent: 'Completed independently', supported: 'Completed with support',
  review_needed: 'Trainer review needed', incomplete: 'Incomplete session'
};

export function report(s) {
  const rows = variant(s, 'assessment').tasks.map(task => {
    const entry = s.assessment[task.task_id];
    const attempt = entry?.attempts[0];
    const choice = task.choices.find(c => c.choice_id === attempt?.choice);
    const expected = task.choices.find(c => c.choice_id === task.correct_choice_id);
    let outcome = 'not_answered';
    if (attempt) {
      if (attempt.choice === null) outcome = 'skipped';
      else if (attempt.choice !== expected.choice_id) outcome = 'incorrect';
      else outcome = attempt.assisted ? 'correct_assisted' : 'correct_independent';
    }
    return { taskId: task.task_id, objective: s.module.learning_objectives.find(o => o.objective_id === task.objective_id).text,
      firstChoice: choice?.label ?? (attempt ? 'Skipped' : 'Unanswered'), choiceId: attempt?.choice ?? null,
      expected: expected.label, surface: attempt?.surface ?? '', interaction: attempt?.interaction ?? '', explanation: (choice || expected).feedback, hints: entry?.hints ?? 0,
      facilitator: entry?.facilitator ?? false, outcome };
  });
  const counts = Object.fromEntries(Object.keys(outcomeNames).map(key => [key, rows.filter(r => r.outcome === key).length]));
  let overall = 'independent';
  if (s.status !== 'completed') overall = 'incomplete';
  else if (counts.incorrect || counts.skipped) overall = 'review_needed';
  else if (counts.correct_assisted) overall = 'supported';
  return { overall, counts, rows };
}

export function csvReport(s) {
  const headers = ['session','previous_session','module','module_version','environment','environment_version','site_name','site_review_reference','build','content_status','started_utc','ended_utc','active_seconds','session_status','result','task','objective','first_assessment_choice','expected_choice','outcome','delivery','hints','facilitator_help','feedback','physical_interaction'];
  const { overall, rows } = report(s);
  const lines = rows.map(r => [s.id,s.previousId,s.module.module_id,s.module.module_version,s.module.environment_id,s.module.environment_version,s.site?.name??'Fictional training bay',s.site?.approval,s.build,s.module.content_status,s.startedAt,s.endedAt,Math.round(s.activeMs/1000),s.status,overall,r.taskId,r.objective,r.firstChoice,r.expected,r.outcome,r.surface,r.hints,r.facilitator,r.explanation,r.interaction]);
  return [headers, ...lines].map(row => row.map(v => '"' + String(v ?? '').replaceAll('"','""') + '"').join(',')).join('\r\n') + '\r\n';
}

export function recordKey(path, s) {
  const m=s.module;
  return RECORD_PREFIX+encodeURIComponent(JSON.stringify([path,m.module_id,m.module_version,m.environment_id,m.environment_version,s.site?.name??'sample']))+'|'+s.id;
}

export function localRecords(storage, prefix = RECORD_PREFIX, belongs) {
  const items = [];
  for (let i = 0; i < storage.length; i++) {
    const key = storage.key(i);
    if (!key?.startsWith(prefix)) continue;
    try {
      const s = JSON.parse(storage.getItem(key));
      if (s.schema === 1 && (belongs ? belongs(key,s) : key === prefix + s.id)) items.push(s);
    } catch { /* An unreadable entry must not hide other records. */ }
  }
  return items.sort((a,b) => b.updatedAt.localeCompare(a.updatedAt));
}
