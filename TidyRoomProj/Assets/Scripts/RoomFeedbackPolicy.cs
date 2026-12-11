namespace TidyRoom
{
    public sealed class RoomFireChain
    {
        int count;
        float last;
        public bool Pick(float now,bool match)
        {
            if(!match){count=0;return false;}
            count=count<1 || now-last>.5f?1:count+1;last=now;
            return count%3==0;
        }
    }
    public sealed class RoomItemFeedbackPolicy
    {
        bool afterShrink,hasTapped;
        float idle,nextAllowed;
        int last=-1;
        public int ChoiceCount=>last<0?8:7;
        public void Tick(float delta)=>idle+=delta;
        public void TrayShrunk()=>afterShrink=true;
        public int Pick(float now,bool match,bool hintClear,bool takenByFire,int candidate)
        {
            bool eligible=afterShrink || hasTapped && idle>=7 && hintClear;
            afterShrink=false;hasTapped=true;idle=0;
            if(!eligible || !match || takenByFire || now<nextAllowed)return -1;
            nextAllowed=now+20;
            int index=MapChoice(candidate,last,8);last=index;return index;
        }
        public static int MapChoice(int candidate,int previous,int count)
        {
            if(candidate<0)candidate=0;
            int choices=count-(previous>=0?1:0);
            if(candidate>=choices)candidate=choices-1;
            return previous>=0 && candidate>=previous?candidate+1:candidate;
        }
    }
}
