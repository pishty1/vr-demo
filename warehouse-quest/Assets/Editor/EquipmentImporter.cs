using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

// Tools/bake-equipment.py emits one coloured mesh per prop. Unity serializes
// the result at import, so the headset never parses GLB or loads source atlases.
[ScriptedImporter(1,"wmesh")]
public sealed class EquipmentImporter : ScriptedImporter
{
    public override void OnImportAsset(AssetImportContext context){
        using var reader=new BinaryReader(File.OpenRead(context.assetPath));
        int count=reader.ReadInt32(),indices=reader.ReadInt32();
        if(count<3||count>65535||indices<=0||indices%3!=0||8L+count*27L+indices*2L!=reader.BaseStream.Length)
            throw new InvalidDataException(context.assetPath);
        var points=new Vector3[count];var normals=new Vector3[count];var colours=new Color32[count];
        Vector3 ReadVector()=>new(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
        for(int i=0;i<count;i++){
            points[i]=ReadVector();normals[i]=ReadVector();
            colours[i]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),255);
        }
        var triangles=new int[indices];
        for(int i=0;i<indices;i++)triangles[i]=reader.ReadUInt16();
        var mesh=new Mesh{name=Path.GetFileNameWithoutExtension(context.assetPath)};
        mesh.vertices=points;mesh.normals=normals;mesh.colors32=colours;mesh.triangles=triangles;
        mesh.RecalculateBounds();mesh.UploadMeshData(true);
        context.AddObjectToAsset("mesh",mesh);context.SetMainObject(mesh);
    }
}
