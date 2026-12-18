import {Vector3, Matrix4, Euler, MathUtils} from 'three';

export function fitFrame(points, metres) {
  if(points.length < 3 || !Number.isFinite(metres) || metres <= 0) throw Error('Enter the measured distance between the first two floor marks.');
  const [start, threshold, right] = points;
  const back = start.clone().sub(threshold);
  const length = back.length();
  if(length < 1e-6) throw Error('Mark distinct start and threshold positions.');
  back.normalize();
  const across = right.clone().sub(threshold);
  across.addScaledVector(back,-across.dot(back));
  if(across.length() < length*.05) throw Error('Place the right-hand floor mark farther to the right.');
  across.normalize();
  const up = new Vector3().crossVectors(back,across);
  const rotation = new Matrix4().makeBasis(across,up,back).transpose();
  const scale = metres/length;
  const transform = p => p.clone().sub(start).applyMatrix4(rotation).multiplyScalar(scale);
  const angles = new Euler().setFromRotationMatrix(rotation);
  return {transform, position:transform(new Vector3()).toArray(),
    rotationDegrees:[angles.x,angles.y,angles.z].map(MathUtils.radToDeg), scale};
}

export function fitRoom(points, metres, scan) {
  if(points.length !== 5) throw Error('Mark all five locations in the scan.');
  const {transform,...frame}=fitFrame(points,metres);
  const floorPoint = p => { const v=transform(p); return [v.x,0,v.z]; };
  return {scan,...frame,waitingSpot:floorPoint(points[3]),doorSpot:floorPoint(points[4])};
}
