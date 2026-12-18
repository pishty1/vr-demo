import { defineConfig } from 'vite';
import { loadSite } from './warehouse/site-build.js';

export default defineConfig(async ({ mode }) => {
  const commercial = mode === 'pilot' || mode === 'site';
  const edition = mode === 'site' ? await loadSite(process.env.FIRST_SHIFT_SITE) : null;
  const outDir = edition ? process.env.FIRST_SHIFT_SITE_OUT || 'dist-site' : commercial ? 'dist-pilot' : 'dist';
  return {
    base: './',
    publicDir: commercial ? false : 'public',
    plugins: [{
      name: 'warehouse-edition',
      resolveId(id) { if(id === 'virtual:warehouse-site') return '\0warehouse-site'; },
      load(id) { if(id === '\0warehouse-site') return 'export default '+JSON.stringify(edition?.site??null); },
      async writeBundle() { if(edition) await edition.copyInto(outDir); }
    }],
    build: {
      outDir,
      license: { fileName: 'THIRD-PARTY-NOTICES.txt' },
      rollupOptions: { input: edition ? ['index.html'] : commercial ? ['index.html','pilot.html'] : ['index.html','pilot.html','room.html','room-setup.html'] }
    }
  };
});
