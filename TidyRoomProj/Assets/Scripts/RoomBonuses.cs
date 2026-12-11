using System;

namespace TidyRoom
{
    [Serializable]
    public sealed class RoomBonusInventory
    {
        public int freezer,hammer,wand,brush;
        public long infiniteLivesEndUtc;
        public long infiniteFreezerEndUtc,infiniteHammerEndUtc,infiniteWandEndUtc,infiniteBrushEndUtc;
    }

    public sealed partial class RoomGame
    {
        public bool HasInfiniteLives => state?.bonuses!=null &&
            state.bonuses.infiniteLivesEndUtc>DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        bool GrantStoreProduct(ShopEntry product)
        {
            if(product.coinAmount<0 || product.boosterCount<0 || product.infiniteLivesMinutes<0 || product.freezer<0 || product.hammer<0 || product.wand<0 || product.brush<0 || product.infiniteFreezerMinutes<0)return false;
            state.bonuses??=new RoomBonusInventory();
            var bonuses=state.bonuses;
            try
            {
                int coins,freezer,hammer,wand,brush;
                long until=bonuses.infiniteLivesEndUtc,freezerUntil=bonuses.infiniteFreezerEndUtc;
                checked
                {
                    coins=state.coins+product.coinAmount;
                    freezer=bonuses.freezer+product.boosterCount+product.freezer;
                    hammer=bonuses.hammer+product.boosterCount+product.hammer;
                    wand=bonuses.wand+product.boosterCount+product.wand;
                    brush=bonuses.brush+product.boosterCount+product.brush;
                    if(product.infiniteLivesMinutes>0)
                        until=Math.Max(until,DateTimeOffset.UtcNow.ToUnixTimeSeconds())+product.infiniteLivesMinutes*60L;
                    if(product.infiniteFreezerMinutes>0)
                        freezerUntil=Math.Max(freezerUntil,DateTimeOffset.UtcNow.ToUnixTimeSeconds())+product.infiniteFreezerMinutes*60L;
                }
                DateTimeOffset.FromUnixTimeSeconds(until);DateTimeOffset.FromUnixTimeSeconds(freezerUntil);
                state.coins=coins;
                bonuses.freezer=freezer;bonuses.hammer=hammer;bonuses.wand=wand;bonuses.brush=brush;
                bonuses.infiniteLivesEndUtc=until;
                bonuses.infiniteFreezerEndUtc=freezerUntil;
                state.noAds|=product.noAds;
                return true;
            }
            catch(OverflowException){return false;}
            catch(ArgumentOutOfRangeException){return false;}
        }
    }
}
