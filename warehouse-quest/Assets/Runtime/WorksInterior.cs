using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        void DressWorks(){
            // Dedicated return elevator and overhead pan carrier above the public aisle.
            Shaft(21,6,-7,10.9f);
            Guard(19.55f,22.46f,12,-7,1.43f,1.43f);
            Fit(Iron,21,15.9f,-19,1.32f,.2f,24);
            Fit(Iron,25.5f,15.9f,-31,10.26f,.2f,1.32f);
            foreach(float side in new[]{-.64f,.64f}){
                Fit(Brass,21+side,16,-19,.05f,.11f,24);
                for(int j=0;j<6;j++)Fit(Enamel,21+side,17,-8-j*4,.071f,2,.071f);
                Fit(Iron,30+side,14.52f,-31,.092f,3.21f,.091f);
            }
            Plate("EMPTY PANS    /    RETURN",21,9.19f,-4.81f,4.24f,Enamel);
            // Raised pipe manifold feeds the tempering vessels from the cocoa hoist.
            Fit(Copper,5.25f,9,-7,.32f,4.73f,.32f);
            Fit(Copper,26.64f,11.24f,-7,43.07f,.23f,.23f);
            foreach(float x in new[]{40,44,48})Fit(Copper,x,10.11f,-7,.19f,2.24f,.19f);
            // Distinct storage areas and the two handcart routes at the north windows.
            peopleOnCarts=staff.Count;
            for(int n=0;n<2;n++){
                float y=n*12;
                var cart=Moving(handTruck,works,Vector3.zero);
                Moving(n==0?crateModel:closedTin,cart,new(.04f,.33f,0));trolleys.Add(cart);
                staff.Add(new WarehouseCrew(works,model.Flat(Color.white,true),0,0,n==0,bakery:true));
                Guard(27,52,y,-6.41f,2.61f,3.28f);
                for(int i=0;i<9;i++){
                    float x=28.6f+2.65f*i;
                    Fit(Chestnut,x,y+.167f,-5.73f,2.25f,.33f,2.15f);
                    if(n==0){
                        for(int k=0;k<1+i%3;k++){
                            Fit(Chestnut,x,y+.74f+k*.85f,-5.73f,2.1f,.81f,1.92f);
                            foreach(float dx in new[]{-.68f,.68f})Fit(Iron,x+dx,y+.74f+k*.85f,-5.73f,.063f,.828f,1.97f);
                            Fit(Ivory,x,y+.74f+k*.85f,-6.71f,.78f,.29f,.021f);
                        }
                    }else{
                        Drum("Ingredient bin",new(x,y+1.66f,-5.7f),1.85f,2.64f,Porcelain);
                        foreach(float h in new[]{.51f,2.05f,3.01f})Drum("Enamel ring",new(x,y+h,-5.7f),1.89f,.1f,Enamel);
                        Fit(Copper,x,y+3.92f,-5.7f,.16f,1.87f,.16f);
                    }
                }
                if(n==1){
                    Fit(Copper,39.22f,y+4.87f,-5.7f,21.47f,.22f,.22f);
                    Fit(Copper,28.6f,y+4.87f,-18.4f,.22f,.22f,25.46f);
                    Fit(Copper,28.6f,y+3.52f,-31,.22f,2.89f,.22f);
                }
                Plate(n==0?"RETURNABLE CASES":"SUGAR   /   RESERVE",37,y+3.32f,-3.65f,5.16f,Enamel);
            }
            FinishSection();
            // Overhead aisle signs at each end of the stairs.
            foreach(int n in new[]{0,1,2}){
                float y=6*n;
                Fit(Enamel,36,y+3.52f,-25.2f,5.72f,.85f,.15f);
                string title=n==2?"2    /    BAKEHOUSE":n==1?"1    /    PACKING":"G    /    DESPATCH";
                WorkText(works,title,new(36,y+3.52f,-25.11f),.26f,5.43f,Ivory);
                foreach(float x in new[]{34f,38f})Fit(Brass,x,y+4.7f,-25.2f,.043f,2.5f,.043f);
                // Transverse beams mark the boundaries between rooms.
                foreach(float x in new[]{16f,31f,56f}){
                    if(n==1 || (n==0 && x!=16))continue;
                    float start=n==0?-28:-28.42f;
                    Fit(n==2?Berry:SlateBlue,x,y+4.56f,start+.52f,.24f,2.51f,4.09f);
                    Fit(Brass,x,y+3.31f,start+.52f,.29f,.075f,4.14f);
                    Fit(Enamel,x,y+1.72f,start-.88f,.16f,3.45f,.17f);
                    Fit(Enamel,x,y+1.72f,start+2.37f,.16f,3.45f,.17f);
                    Barrier("Portal post",new(x,y+1,start+2.37f),new(.18f,2,.19f));
                }
            }
        }
    }
}
