namespace LxHdCode
{
    public sealed class ChamberFireChain
    {
        int totalEntry;
        float latest;
        public bool PickEntry(float nowEntry,bool pairEntry)
        {
            if(!pairEntry){totalEntry=0;return false;}
            totalEntry=totalEntry<1 || nowEntry-latest>.5f?1:totalEntry+1;latest=nowEntry;
            return totalEntry%3==0;
        }
    }
    public sealed class ChamberObjectResponseRules
    {
        bool laterShrink,containsTapped;
        float idleEntry,followingAllowed;
        int latest=-1;
        public int ChoiceTotal=>latest<0?8:7;
        public void Pulse(float difference)=>idleEntry+=difference;
        public void RackShrunk()=>laterShrink=true;
        public int PickEntry(float nowEntry,bool pairEntry,bool clueReset,bool takenViaFire,int candidateEntry)
        {
            bool eligibleEntry=laterShrink || containsTapped && idleEntry>=7 && clueReset;
            laterShrink=false;containsTapped=true;idleEntry=0;
            if(!eligibleEntry || !pairEntry || takenViaFire || nowEntry<followingAllowed)return -1;
            followingAllowed=nowEntry+20;
            int offsetEntry=ChartChoice(candidateEntry,latest,8);latest=offsetEntry;return offsetEntry;
        }
        public static int ChartChoice(int candidateEntry,int priorEntry,int totalEntry)
        {
            if(candidateEntry<0)candidateEntry=0;
            int choicesEntry=totalEntry-(priorEntry>=0?1:0);
            if(candidateEntry>=choicesEntry)candidateEntry=choicesEntry-1;
            return priorEntry>=0 && candidateEntry>=priorEntry?candidateEntry+1:candidateEntry;
        }
    }
}
