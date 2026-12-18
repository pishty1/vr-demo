import { build } from 'vite';
import { execFileSync } from 'node:child_process';
import { mkdtemp, rm } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';

const file=process.argv[2];
if(!file) { console.error('Usage: npm run build:site -- /path/to/site.json'); process.exit(1); }
const config=resolve(file);
const stage=await mkdtemp(join(tmpdir(),'first-shift-build-'));
try {
  process.env.FIRST_SHIFT_SITE=config;
  process.env.FIRST_SHIFT_SITE_OUT=stage;
  await build({mode:'site'});
  execFileSync(process.execPath,['cache-build.js',stage],{stdio:'inherit'});
  execFileSync('python3',['package-pilot.py','--site',stage,dirname(config)],{stdio:'inherit'});
} finally {
  await rm(stage,{recursive:true,force:true});
}
