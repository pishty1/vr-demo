import {createServer} from '../../stop-demo/node_modules/vite/dist/node/index.js';
import {writeFile,mkdir} from 'node:fs/promises';
import {fileURLToPath} from 'node:url';
import {createRequire} from 'node:module';
const require=createRequire(import.meta.url);
const {chromium}=require(process.env.PLAYWRIGHT_PATH||'playwright');
const project=fileURLToPath(new URL('../../',import.meta.url));
const dest=fileURLToPath(new URL('../Assets/Resources/Bay/',import.meta.url));
const server=await createServer({root:project+'stop-demo',configFile:false,optimizeDeps:{noDiscovery:true,include:[]},server:{host:'127.0.0.1',port:0,fs:{allow:[project]}},logLevel:'error',
  plugins:[{name:'bake-entry',configureServer(s){s.middlewares.use('/bake.html',(_req,res)=>{res.setHeader('Content-Type','text/html');res.end('<!doctype html><title>Bake warehouse</title>');});}}]});
await server.listen();
const browser=await chromium.launch({executablePath:process.env.CHROMIUM_PATH||undefined,headless:true});
try{
 const page=await browser.newPage();await page.goto('http://127.0.0.1:'+server.httpServer.address().port+'/bake.html');
 const result=await page.evaluate(async path=>(await import(path)).collectBay(),'/@fs/'+project+'warehouse-quest/Tools/collect-bay.js');
 await mkdir(dest,{recursive:true});
 if(!process.argv.includes('--geometry-only'))for(const {id,data} of result.art)await writeFile(dest+id+'.png',Buffer.from(data,'base64'));
 await writeFile(dest+'geometry.json',JSON.stringify({parts:result.parts}));
 if(!process.argv.includes('--geometry-only'))await writeFile(dest+'layout.json',JSON.stringify(result.layout,null,2));
 console.log('Baked '+result.parts.length+' warehouse parts and '+result.art.length+' textures.');
}finally{await browser.close();await server.close();}
