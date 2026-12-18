using System;
using System.Collections.Generic;

namespace FirstShift
{
    // Quantities are game measures. One mix yields three trays, each fills a tin.
    // The mark travels with the dough so a packer can recognise their own batch.
    internal sealed class Bakehouse
    {
        internal const int Yield=3, RackSize=2;
        internal const float MixTime=9, OvenTime=12, LiftTime=12;
        internal readonly int[] measures=new int[3];
        internal static readonly int[] Recipe={2,1,1};
        readonly Queue<int> dough=new(6),cool=new(RackSize);
        internal int CooledLot(int slot){
            int index=0;
            foreach(int lot in cool)if(index++==slot)return lot;
            return 0;
        }
        internal int Dough=>dough.Count;
        internal int Cooled=>cool.Count;
        internal int stock=4, version, mixed, supplied, collected, handMixed, submitted;
        internal int ovenLot,liftLot;
        internal float oven,lift,mixer,delivery;
        internal bool weighing,queued;
        internal bool Full=>cool.Count==RackSize;
        internal bool Heating=>ovenLot!=0 && oven<OvenTime;
        internal bool Raising=>liftLot!=0;
        internal bool Running=>mixer>0;
        internal bool Correct=>measures[0]==2 && measures[1]==1 && measures[2]==1;
        internal string hint="";
        int nextLot=2,mixingLot;
        internal int Inventory=>Dough+Cooled+(ovenLot==0?0:1)+(liftLot==0?0:1);

        internal Bakehouse(){
            // Open mid-shift with two cooled trays and a further four in process.
            dough.Enqueue(1);dough.Enqueue(1);
            ovenLot=liftLot=1;
            cool.Enqueue(1);cool.Enqueue(1);
        }

        internal bool Weigh(string key){
            if(key=="weighBatch"){
                if(queued)return false;
                weighing=!weighing;
                Array.Clear(measures,0,measures.Length);
                hint=weighing?"Load the three ingredients, then start the mixer.":"The crew will take the next batch.";
            }else{
                if(!weighing)return false;
                int i=key switch {"flour"=>0,"sugar"=>1,"butter"=>2,_=>-1};
                if(i>=0){
                    if(measures[i]==Recipe[i]){
                        hint="That measure is full. Check the other two.";
                        version++;return false;
                    }
                    measures[i]++;
                    hint=Correct?"All measures ready. Select Mix.":"";
                }else if(key=="mix"){
                    if(!Correct){
                        hint="Check the measures. Two flour, one sugar, one butter.";
                        version++;return false;
                    }
                    submitted++;
                    weighing=false;
                    queued=true;
                    hint="Your batch is next in the mixer.";
                    Array.Clear(measures,0,measures.Length);
                    StartMix();
                }else return false;
            }
            version++;return true;
        }

        void StartMix(){
            if(Running || stock==0 || Dough>3 || (!queued && (weighing || Dough>1)))return;
            // Negative lots identify an operator mix. Ingredients leave stores once.
            mixingLot=queued?-nextLot:nextLot;
            nextLot++;stock--;mixer=MixTime;
            if(queued){queued=false;hint="Your dough is mixing.";}
            if(stock<=1 && delivery==0)delivery=18;
            version++;
        }

        internal int TakeTray(){
            if(Cooled==0)return 0;
            collected++;version++;
            return cool.Dequeue();
        }

        // PackingLine supplies steps no larger than 50 ms. A downstream stage
        // must have room before the upstream stage gives up its lot.
        internal void Advance(float dt){
            if(delivery>0){
                delivery=Math.Max(0,delivery-dt);
                if(delivery==0){stock+=3;supplied++;version++;}
            }
            if(Running){
                mixer=Math.Max(0,mixer-dt);
                if(mixer==0){
                    for(int n=0;n<Yield;n++)dough.Enqueue(mixingLot);
                    mixed++;version++;
                    if(mixingLot<0){
                        handMixed++;
                        if(!weighing && !queued)hint="Look for the red strip on your three trays.";
                    }
                }
            }
            if(Raising){
                lift=Math.Min(LiftTime,lift+dt);
                if(lift>=LiftTime && !Full){
                    cool.Enqueue(liftLot);
                    liftLot=0;lift=0;version++;
                }
            }
            if(Heating){
                oven=Math.Min(OvenTime,oven+dt);
                if(oven>=OvenTime)version++;
            }
            if(ovenLot!=0 && oven>=OvenTime && !Raising){
                liftLot=ovenLot;ovenLot=0;oven=0;version++;
            }
            if(ovenLot==0 && Dough>0 && !Full){
                ovenLot=dough.Dequeue();version++;
            }
            StartMix();
        }
    }
}
