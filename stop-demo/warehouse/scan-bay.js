import { SparkRenderer, SplatMesh } from '@sparkjsdev/spark';
import { MathUtils } from 'three';
import { buildInteractions } from './bay.js';

export async function loadScanBay(scene,renderer,site) {
  const model = new SplatMesh({url:new URL(site.scan.file,document.baseURI).href});
  model.position.fromArray(site.scan.position);
  model.rotation.set(...site.scan.rotationDegrees.map(MathUtils.degToRad));
  model.scale.setScalar(site.scan.scale);
  scene.add(new SparkRenderer({renderer}),model);
  await model.initialized;
  return buildInteractions(scene,site);
}
