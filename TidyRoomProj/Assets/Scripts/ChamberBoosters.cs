using System;

namespace LxHdCode
{
    [Serializable]
    public sealed class ChamberBoostStock
    {
        public int freezer,hammer,wand,brush;
        public long infiniteLivesEndUtc;
        public long infiniteFreezerEndUtc,infiniteHammerEndUtc,infiniteWandEndUtc,infiniteBrushEndUtc;
    }

    public sealed partial class ChamberSession
    {
        public bool ContainsInfiniteHearts => statusEntry?.bonuses!=null &&
            statusEntry.bonuses.infiniteLivesEndUtc>DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        bool GrantRepositoryProduct(ShopElement productEntry)
        {
            if(productEntry.coinAmount<0 || productEntry.boosterCount<0 || productEntry.infiniteLivesMinutes<0 || productEntry.freezer<0 || productEntry.hammer<0 || productEntry.wand<0 || productEntry.brush<0 || productEntry.infiniteFreezerMinutes<0)return false;
            statusEntry.bonuses??=new ChamberBoostStock();
            var boosters=statusEntry.bonuses;
            try
            {
                int tokens,freezerEntry,hammerEntry,wandEntry,brushEntry;
                long untilEntry=boosters.infiniteLivesEndUtc,freezerUntilEntry=boosters.infiniteFreezerEndUtc;
                checked
                {
                    tokens=statusEntry.coins+productEntry.coinAmount;
                    freezerEntry=boosters.freezer+productEntry.boosterCount+productEntry.freezer;
                    hammerEntry=boosters.hammer+productEntry.boosterCount+productEntry.hammer;
                    wandEntry=boosters.wand+productEntry.boosterCount+productEntry.wand;
                    brushEntry=boosters.brush+productEntry.boosterCount+productEntry.brush;
                    if(productEntry.infiniteLivesMinutes>0)
                        untilEntry=Math.Max(untilEntry,DateTimeOffset.UtcNow.ToUnixTimeSeconds())+productEntry.infiniteLivesMinutes*60L;
                    if(productEntry.infiniteFreezerMinutes>0)
                        freezerUntilEntry=Math.Max(freezerUntilEntry,DateTimeOffset.UtcNow.ToUnixTimeSeconds())+productEntry.infiniteFreezerMinutes*60L;
                }
                DateTimeOffset.FromUnixTimeSeconds(untilEntry);DateTimeOffset.FromUnixTimeSeconds(freezerUntilEntry);
                statusEntry.coins=tokens;
                boosters.freezer=freezerEntry;boosters.hammer=hammerEntry;boosters.wand=wandEntry;boosters.brush=brushEntry;
                boosters.infiniteLivesEndUtc=untilEntry;
                boosters.infiniteFreezerEndUtc=freezerUntilEntry;
                statusEntry.noAds|=productEntry.noAds;
                return true;
            }
            catch(OverflowException){return false;}
            catch(ArgumentOutOfRangeException){return false;}
        }
    }
}
