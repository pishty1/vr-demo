using System;

namespace FirstShift
{
    // The belt holds nine discrete positions. Index 4 is the inspection bench.
    // Each worker carries one tin for six seconds, then walks back empty.
    internal sealed class PackingLine
    {
        internal const int Bench=4, Last=8, Batch=6;
        internal enum Step { Inspect, Seal, Sent }
        internal enum Round { Golden, Broken, Burnt }
        internal sealed class Parcel
        {
            internal readonly int id,lot;
            internal readonly Round[] sample=new Round[3];
            internal Step step;
            internal bool corrected,oblong;
            internal float position,closedAt;
            internal Parcel(int number,int slot,int sourceLot=1){
                lot=sourceLot;
                id=number;
                position=slot;
                if(slot>Bench){step=Step.Sent;return;}
                switch(number%Batch){
                    case 1:sample[1]=Round.Broken;break;
                    case 2:sample[0]=Round.Burnt;break;
                    case 4:sample[2]=Round.Broken;sample[0]=Round.Burnt;break;
                    case 5:sample[2]=Round.Burnt;break;
                }
            }
            internal int Fault=>Array.FindIndex(sample,r=>r!=Round.Golden);
        }

        internal bool railTin {get;private set;}
        internal int Capacity=>railTin?3:2;
        internal int Cases=>delivered/Capacity;
        internal int removed;
        internal readonly Bakehouse bakery=new();
        internal const float LoadTime=12;
        internal float caseReleased=-LoadTime;
        internal int loaded,allLoaded,handPacked;
        internal bool Transit=>elapsed-caseReleased<LoadTime;
        internal bool WaitingForTray=>incoming==0 && bakery.Cooled==0;
        internal bool BakerIdle=>InputHeld||WaitingForTray;
        int incomingLot,otherSquare,otherOblong;
        bool dispatchOblong,caseForOrder;
        internal bool OrderOnBelt=>Transit && caseForOrder;
        internal PackingLine(bool oblong=false){
            railTin=oblong;
            foreach(int slot in new[]{8,4,1})belt[slot]=new Parcel(next++,slot);
        }
        internal bool ChangeTin(){
            if(packed!=0)return false;
            railTin=!railTin;changes++;
            return true;
        }

        internal readonly Parcel[] belt=new Parcel[Last+1];
        internal int packed,allSent,delivered,corrections,firstPass;
        internal int changes;
        float firstSeal,lastSeal;
        internal float PerMinute=>packed<2?0:60*(packed-1)/(lastSeal-firstSeal);
        internal float incoming, outgoing, elapsed;
        internal bool carryingOut, covering, complete;
        internal string feedback="";
        internal int Waiting { get { int n=0; for(int i=0;i<Bench;i++)if(belt[i]!=null)n++;return n; } }
        internal int Ready { get { int n=0; for(int i=Bench+1;i<=Last;i++)if(belt[i]!=null)n++;return n; } }
        internal Parcel Current => belt[Bench]?.position==Bench?belt[Bench]:null;
        internal bool Manual=>covering && packed<Batch;
        internal bool InputHeld=>incoming==0 && belt[0]!=null;
        internal bool Rolling {
            get {
                for(int i=0;i<belt.Length;i++)if(belt[i]!=null && belt[i].position<i)return true;
                return false;
            }
        }
        internal int Quality=>attempts==0?-1:(int)Math.Round(100.0*firstPass/attempts);
        int attempts,next,firstId,dispatchId;
        float demoDelay;

        internal void TakeOver(){
            if(covering)return;
            covering=true;
            changes++;
            var tin=belt[Bench];
            if(tin!=null && tin.step!=Step.Sent)tin.step=Step.Inspect;
            feedback="";
        }

        internal bool Try(string action){
            var tin=Current;
            if(!Manual || tin==null || tin.step==Step.Sent)return false;
            changes++;
            if(tin.step==Step.Inspect){
                int index=action switch {"left"=>0,"middle"=>1,"right"=>2,_=>-1};
                if(index>=0){
                    if(tin.sample[index]==Round.Golden)return Correct(tin,"That one is good. Keep the whole golden rounds.");
                    tin.sample[index]=Round.Golden;
                    removed++;
                }else if(action=="pack"){
                    if(tin.Fault>=0)return Correct(tin,tin.sample[tin.Fault]==Round.Burnt?
                        "One is burnt. Select the dark round.":"One is broken. Look for a missing edge.");
                    tin.step=Step.Seal;
                }else{feedback="Check the biscuits, then select Pack.";return false;}
            }else{
                if(action!="seal"){feedback="Ready to close the tin.";return false;}
                if(!tin.corrected){attempts++;firstPass++;}
                if(packed==0){firstId=tin.id;firstSeal=elapsed;}
                lastSeal=elapsed;
                packed++;
                if(tin.lot<0)handPacked++;
                tin.oblong=railTin;
                tin.closedAt=elapsed;tin.step=Step.Sent;
            }
            feedback="";
            return true;
        }
        bool Correct(Parcel box,string message){
            if(!box.corrected)attempts++;
            box.corrected=true;
            corrections++;
            feedback=message;
            return false;
        }

        internal void Advance(float seconds){
            // Small steps keep handoffs ordered even on a slow frame.
            while(seconds>0){
                float dt=Math.Min(seconds,.05f);
                Tick(dt);
                seconds-=dt;
            }
        }

        void ReleaseCase(bool forOrder){
            // The return walk takes twelve seconds, at least one full belt transit.
            caseReleased=elapsed;caseForOrder=forOrder;
        }

        void Tick(float dt){
            bool movingCase=Transit;
            elapsed+=dt;
            if(movingCase && !Transit){
                allLoaded++;
                if(caseForOrder){loaded++;complete=loaded*Capacity==Batch;}
                changes++;
            }
            int version=bakery.version;
            bakery.Advance(dt);
            float before=incoming;
            if(incoming==0)incomingLot=InputHeld?0:bakery.TakeTray();
            if(incomingLot!=0)incoming+=dt;
            if(version!=bakery.version)changes++;
            if(before<6 && incoming>=6){belt[0]=new Parcel(next++,0,incomingLot);changes++;}
            if(incoming>=12){incoming=0;incomingLot=0;changes++;}

            if(outgoing==0 && belt[Last]?.position==Last){
                dispatchId=belt[Last].id;dispatchOblong=belt[Last].oblong;
                belt[Last]=null;
                carryingOut=true;changes++;
            }
            if(carryingOut || outgoing>0){
                outgoing+=dt;
                if(carryingOut && outgoing>=6){
                    carryingOut=false;allSent++;changes++;
                    if(packed>0 && dispatchId>=firstId && dispatchId<firstId+Batch){
                        delivered++;
                        if(delivered%Capacity==0)ReleaseCase(true);
                    }else if(dispatchOblong){
                        if(++otherOblong==3){ReleaseCase(false);otherOblong=0;}
                    }else if(++otherSquare==2){ReleaseCase(false);otherSquare=0;}
                }
                if(outgoing>=12)outgoing=0;
            }

            for(int i=Last;i>=0;i--){
                var box=belt[i];
                if(box==null)continue;
                if(box.position<i){
                    box.position=Math.Min(i,box.position+dt*1.15f);
                    if(i==Bench && box.position==Bench)changes++;
                    continue;
                }
                if(i==Bench && box.step!=Step.Sent){
                    if(!Manual){
                        demoDelay+=dt;
                        if(demoDelay>=1.4f){
                            demoDelay=0;
                            if(box.Fault>=0)box.sample[box.Fault]=Round.Golden;
                            else {box.step++;box.oblong=railTin;box.closedAt=elapsed;}
                            changes++;
                        }
                    }
                    continue;
                }
                if(i==Bench && elapsed-box.closedAt<.68f)continue;
                if(i==Last || belt[i+1]!=null)continue;
                // Hold the next tin until there is a full pitch of clearance.
                if(i==Last-1 && outgoing>0 && outgoing<1.6f)continue;
                if(i==0 || i==Bench-1 || i==Bench)changes++;
                belt[i+1]=box;
                belt[i]=null;
            }
        }
    }
}
