using System;
namespace FirstShift
{
    // One numbered lot per tray. Each transport owns its contents until
    // the next department accepts them, including when a lift is blocked.
    internal sealed partial class WorksFlow
    {
        internal sealed class Route
        {
            internal readonly int[] slots;
            internal float period;
            internal float phase;
            internal int input,output;
            internal int Count=>input-output;
            internal int End=>slots[slots.Length-1];
            internal Route(int length,float seconds){slots=new int[length];period=seconds;}
            internal bool Put(int id){
                if(slots[0]!=0 || id==0)return false;
                slots[0]=id;input++;return true;
            }
            internal void Tick(float dt,Func<int,bool> accept){
                phase=Math.Min(1,phase+dt/period);
                if(phase<1)return;
                if(End!=0){
                    if(!accept(End))return;
                    output++;
                }
                Array.Copy(slots,0,slots,1,slots.Length-1);
                slots[0]=0;phase=0;
            }
        }
        internal readonly Route mill=new(7,1.9f),mixer=new(8,1.98f),oven=new(14,2f),
            down=new(3,1.75f),cool=new(12,1.95f),chocolate=new(13,2.12f),inspect=new(10,2),
            tinshop=new(6,2.1f),tinLift=new(3,1.9f),tinFeed=new(13,2),
            packing=new(12,2.2f),cases=new(16,2.25f),warehouse=new(10,2.5f);
        internal const int TrayPool=72;
        internal readonly Route returns=new(22,1.89f);
        internal int pans=TrayPool;
        internal int grain=24,metal=24,cocoa=1200,deliveries,cut,stamped,glazed,rejected,packed,boxed,loaded,shipped,departures;
        internal float elapsed,delivery,rail=-1,hoist=-1;
        internal bool stopTins,stopRail;
        internal WorksFlow(){Advance(328);}
        bool Return(int id){pans++;return true;}
        bool Check(int id){
            if(returns.slots[0]!=0)return false;
            if(id%17==0){lastReject=id;rejectTime=elapsed;Get(id).step=Step.Rejected;rejected++;return returns.Put(id);}
            if(paper==0 || labels==0 || tinFeed.End==0 || tinFeed.phase<1 || !packing.Put(id))return false;
            ref var lot=ref Get(id);
            lot.step=Step.Packing;lot.tin=tinFeed.End;lot.serial=packed+1;
            manifest[lot.serial%manifest.Length]=id;byKind[lot.kind]++;lastTin=id;paper--;labels--;
            tinFeed.slots[tinFeed.slots.Length-1]=0;tinFeed.output++;packed++;return returns.Put(id);
        }
        bool Box(int id){
            if((packing.output+1)%4!=0)return true;
            if(wood==0 || !cases.Put(id))return false;
            wood--;lastCase=id;CaseStep(id,Step.Case);boxed++;return true;
        }
        bool Dispatch(int id){
            if(stopRail||rail>=0||hoist>=0||loaded==6)return false;
            hook=id;CaseStep(id,Step.Loading);hoist=0;return true;
        }
        internal void Advance(float seconds){
            while(seconds>0){
                float dt=Math.Min(.05f,seconds);seconds-=dt;elapsed+=dt;
                float previous=delivery;delivery+=dt;
                if(previous<21 && delivery>=21)Receive();
                if(previous<28 && delivery>=28){metal=Math.Min(48,metal+20);paper=Math.Min(60,paper+20);labels=Math.Min(60,labels+20);wood=Math.Min(15,wood+5);}
                if(previous<35 && delivery>=35){cocoa=Math.Min(2400,cocoa+600);cream=Math.Min(900,cream+360);}
                if(delivery>=40)delivery-=40;
                if(rail>=0){
                    float before=rail;rail+=dt;
                    if(before<6 && rail>=6)Ship();
                    if(rail>=12)rail=-1;
                }else if(hoist>=0){
                    hoist+=dt;
                    if(hoist>=7){hoist=-1;wagon[loaded]=hook;CaseStep(hook,Step.Wagon);if(++loaded==6){departures++;rail=0;}}
                }
                warehouse.Tick(dt,Dispatch);cases.Tick(dt,Store);packing.Tick(dt,Box);
                returns.Tick(dt,Return);inspect.Tick(dt,Check);chocolate.Tick(dt,Finish);cool.Tick(dt,Cooled);
                down.Tick(dt,Lower);oven.Tick(dt,OvenOut);mixer.Tick(dt,Mix);mill.Tick(dt,Grind);
                tinFeed.Tick(dt,Hold);tinLift.Tick(dt,tinFeed.Put);tinshop.Tick(dt,tinLift.Put);
                if(mill.phase==0 && grain>0 && mill.Put(cut+1)){StartLot(++cut);}
                if(tinshop.phase==0 && !stopTins && metal>0 && tinshop.Put(stamped+1)){stamped++;metal--;}
            }
        }
        static bool Hold(int id)=>false;
    }
}
