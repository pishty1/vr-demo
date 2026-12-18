using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        Transform provisions,receivingLift;
        readonly Transform[] consignments=new Transform[3];
        void BuildDock(){
            Barrier("Receiving fence",new(1.41f,1,-20),new(2.84f,2,5.94f));
            HallBox("Delivery apron",new(-15,-.12f,-20),new(30,.24f,20),Color.white,false,works,"concrete");
            foreach(float z in new[]{-15f,-25f})HallBox("Depot shed",new(-14,3,z),new(28,6,2),Color.white,false,works,"mill-brick");
            HallBox("Depot gate",new(-28,4,-20),new(.3f,8,15),Color.white,false,works,"mill-brick");
            foreach(float z in new[]{-17.05f,-22.95f}){
                Fit(Enamel,.22f,2.44f,z,.4f,4.88f,.25f);
                Fit(Brass,1.5f,.97f,z,2.9f,.079f,.083f);
                Fit(Enamel,2.79f,.49f,z,.1f,.98f,.1f);
            }
            Fit(Brass,2.67f,4.59f,-20,1.24f,.15f,1.32f);
            Fit(Iron,4.31f,4.51f,-20,2.6f,.29f,1.35f);
            Fit(Enamel,5.25f,4.54f,-18.5f,1.18f,.23f,24.34f);
            foreach(float z in new[]{-7f,-30f}){
                Fit(Enamel,5.25f,3.9f,z,1.41f,1.12f,1.35f);
                Fit(Iron,5.25f,2.79f,z,1.14f,1.15f,1.12f);
            }
            foreach(float z in new[]{-19.23f,-20.77f}){
                Fit(Iron,1.41f,2.88f,z,.18f,5.76f,.17f);
                Fit(Brass,1.41f,5.72f,z,.33f,.25f,.24f);
            }
            Fit(Iron,1.41f,5.76f,-20,.28f,.22f,1.83f);
            Fit(Enamel,.38f,.52f,-20,.93f,1.04f,1.29f);
            receivingLift=Detail("Stores lift",Vector3.zero,new(1.16f,.17f,1.32f),Enamel,works);
            provisions=WorkPart("Millbrook provisions",Vector3.zero,works);
            void Part(Vector3 at,Vector3 size,Color c)=>Detail("Delivery lorry",at,size,c,provisions);
            Part(new(-3.8f,.86f,0),new(7.6f,.36f,2.32f),Iron);
            Part(new(-6.54f,1.92f,0),new(2.07f,2.01f,2.33f),Enamel);
            Part(new(-6.74f,2.41f,0),new(1.79f,.7f,2.37f),Iron);
            Part(new(-5.49f,2.12f,0),new(.15f,2.24f,2.32f),Chestnut);
            foreach(float side in new[]{-1f,1f}){
                Part(new(-2.71f,1.35f,side*1.13f),new(5.42f,.64f,.112f),Berry);
                foreach(float x in new[]{-6.55f,-2.1f,-1.14f}){
                    var wheel=model.Shape(PrimitiveType.Cylinder,"Lorry wheel",provisions,new(x,.45f,side*1.12f),new(.9f,.125f,.9f),Iron,true);
                    wheel.transform.localRotation=Quaternion.Euler(90,0,0);
                }
            }
            for(int i=0;i<3;i++)consignments[i]=Moving(i==0?sack:crateModel,works,Vector3.zero);
            Fit(Brass,2.78f,.99f,-20,.065f,.075f,5.9f);
            Fit(Enamel,2.78f,.16f,-20,.1f,.32f,5.9f);
            foreach(float z in new[]{-18.49f,-20f,-21.51f})Fit(Enamel,2.78f,.51f,z,.08f,1.02f,.08f);

            Hum("mill-drive",1,-20,.23f);
        }
        void MoveDock(){
            float clock=factory.delivery;
            float truckX=-.14f-16*(1-Travel(0,8,clock)+Travel(26,38,clock));
            provisions.localPosition=new(truckX,0,-20);
            float height=0;
            for(int i=0;i<3;i++){
                float t=clock-8-7*i;
                height+=Travel(1.6f,4,t)-Travel(5.6f,7,t);
                var load=consignments[i];
                load.gameObject.SetActive(t<13);
                float x=Mathf.Lerp(truckX-.76f-1.19f*i,1.41f,Travel(0,1.6f,t));
                x=Mathf.Lerp(x,5.25f,Travel(4,6.5f,t));
                load.localPosition=new(x,1.04f+3.63f*Travel(1.6f,4,t)+(i==0?8.33f:i==1?-3.67f:2.33f)*Travel(i==0?6.5f:10,13,t),-20+(i==1?-10:i==2?13:0)*Travel(6.5f,10,t));
            }
            receivingLift.localPosition=new(1.41f,.955f+height*3.63f,-20);
        }
    }
}
