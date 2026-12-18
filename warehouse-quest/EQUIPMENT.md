# Warehouse equipment in 1.29

The Unity project includes the processed models. Opening or building it requires no asset downloads. The [visual tour](../output/quest/Simulator-1.29.0/index.html) shows editor captures of the finished equipment.

## Sources

Seven [Grab3D](https://grab3d.com/) downloads use the same [CC0 dedication](Grab3D-CC0.txt). Their authors describe procedural geometry and textures with AI-assisted scripting. The table links to the source GLBs. All eight Unity meshes use a shared vertex-colour material with no imported texture atlases.

| Source | Unity meshes | Triangles per instance |
| --- | --- | --- |
| [Barcode scanner](https://grab3d.com/dl/barcode-scanner/barcode-scanner.glb) | Reader, Cradle | 1,068 and 497 |
| [Forklift](https://grab3d.com/dl/forklift/forklift.glb) | Forklift | 9,938 |
| [Pallet jack](https://grab3d.com/dl/pallet-jack/pallet-jack.glb) | PumpTruck | 4,728 |
| [Pallet rack](https://grab3d.com/dl/pallet-rack/pallet-rack.glb) | Reserve | 5,645 |
| [Conveyor](https://grab3d.com/dl/conveyor-belt/conveyor-belt.glb) | Conveyor | 3,472 |
| [Hard hat](https://grab3d.com/dl/hard-hat/hard-hat.glb) | Helmet | 1,200 |
| [Electrical cabinet](https://grab3d.com/dl/electrical-cabinet/electrical-cabinet.glb) | Cabinet | 2,848 |

The dispatch slab and painted routes use the [Poly Haven Concrete Floor](https://polyhaven.com/a/concrete_floor) [1K diffuse map](https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/concrete_floor/concrete_floor_diff_1k.jpg) under [CC0](https://polyhaven.com/license). Unity builds the Android version at 512 px with mipmaps. Wall and floor shading approximate the overhead lights in the existing stereo shader.

## Rebuilding the models

Save the seven GLBs in one directory with the original filenames. Check their hashes against the list below. From the project root run the following with Blender 3.4.1.

```sh
blender -b --factory-startup --python-exit-code 1 -P Tools/bake-equipment.py -- /path/to/glbs
```

The script splits the dock and scanner, removes the coil and static conveyor parcels, simplifies the meshes and stores colour, normals and positions. Unity's EquipmentImporter reads the resulting .wmesh files in the editor. Recheck the split and placement if any source hash changes. The rear shelves share one mesh. The two staging workers share a helmet mesh. The course picker uses another instance of the handheld reader. Training and Dispatch share the forklift mesh. Training uses an 87% scale instance to fit the lane. The Unity bake omits the web demo’s original parked vehicle.

The parked vehicles and cabinet are scenery with collision volumes. Mission actions, grabbable stock and moving parcels still use their existing controls. The [equipment test](../output/quest/Simulator-1.29.0/editor.log) counts 41,886 triangles for the imported dispatch instances. This excludes the training bay (including the additional 9,938-triangle forklift instance), procedural details and the rest of the scene. Check performance in a worn headset before drawing conclusions about frame rate.

## Source SHA-256

```
766cef0c56c06d35133202618f55e9cb4aa1c0cf7f45bfc8517d48af9eaa9847  barcode-scanner.glb
8553423995ae7d2248e78afec1d48d5d7f4e329dc2a9af409ddc5ee390d86e8a  forklift.glb
bdce107b98d25c5706bee2bcd0190cb770c04b2b70d6f6ef54f9e2d2e2c8ac4f  pallet-jack.glb
6f0384283cdf36e2639c25cd4cbda97eba8cede8b4d4c53574791dfb4c3912db  pallet-rack.glb
735be657ac703d39408fd1432790a2d6f6480b77e5e5d908a313cb38f6b0ae1b  conveyor-belt.glb
93688f7d51f71af5410abbbb60f475c148700d3504daf1d5339466cf5d27cdc0  hard-hat.glb
ba969aa608ba619eb93b55ae0bea83b17981e5722c90f562ec799ed7bdf713c0  electrical-cabinet.glb
5e06d0fb226f671470f59bf7798954b6965c9ed56dd45084dfd012e15737e444  concrete_floor_diff_1k.jpg
```

## Crew in 1.36

[Quaternius Universal Base Characters](https://quaternius.itch.io/universal-base-characters) Standard, [CC0 1.0](Quaternius-CC0.txt). The free archive used here has SHA-256 `fdbf1804c90dfc1ea03e992bff7da2dfd1a79318e13270a660180f9308455f40`.

The free kit provides the male and female Superhero base meshes. Receiving uses the male head, Dispatch adds a beard and the bench picker uses the female head. The baker samples the facial textures into vertex colours and fits sleeve and trouser contours from cross-sections of the source limbs. The jackets, helmets, boots, gloves, glasses and control rig remain local. No hidden body under the clothes or source atlas is required on Quest.

Extract the Standard archive with the glTF files, matching binaries and textures. From `warehouse-quest` run the following command with Blender 3.4.1.

```sh
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python-exit-code 1 -P Tools/bake-crew.py -- /path/to/extracted/kit
```

The five generated files in `Assets/Resources/Crew` contain sections in rig order. Each section stores two little-endian 32-bit counts, positions and RGB bytes, then 16-bit triangle indices. The runtime joins the pieces into the existing skinned mesh per worker. The three meshes together use 19,181 triangles, up from 10,960. Helmets and scanner meshes are separate and unchanged. The acceptance check allows fewer than 7,000 triangles per worker, previously 5,000. This is a geometry check only. Measure actual frame times on a worn headset.
