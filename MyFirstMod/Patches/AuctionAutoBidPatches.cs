using HarmonyLib;
using Il2Cpp;

namespace ExpMultiplierMod;

[HarmonyPatch(typeof(AuctionController), nameof(AuctionController.StartAuctionRound))]
internal static class AuctionAutoBidRoundPatch
{
    private static void Prefix()
    {
        Plugin.Instance.ResetAuctionAutoBidState();
    }
}

[HarmonyPatch(typeof(AuctionController), nameof(AuctionController.StartAuctionDeal))]
internal static class AuctionAutoBidDealPatch
{
    private static void Prefix()
    {
        Plugin.Instance.ResetAuctionAutoBidState();
    }
}
