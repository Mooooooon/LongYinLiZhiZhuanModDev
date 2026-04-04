using Il2Cpp;
using UnityEngine;

namespace ExpMultiplierMod;

internal static class ExploreGoalRevealFeature
{
    public static void RevealFinalTile(ExploreController? controller)
    {
        if (controller == null || !Plugin.Instance.RevealExploreGoalInFog.Value)
            return;

        try
        {
            var panelData = controller.explorePanelData;
            if (panelData != null)
                panelData.showFinal = true;

            var finalGrid = controller.finalGrid;
            if (finalGrid == null)
                return;

            if (!finalGrid.activeSelf)
                finalGrid.SetActive(true);

            var tileUnit = finalGrid.GetComponent<ExploreTileUnitController>();
            if (tileUnit == null)
                return;

            tileUnit.FinalTile = true;
            tileUnit.Seen = true;
            tileUnit.needFade = false;
            tileUnit.needCheckFade = false;
            tileUnit.needRefreshColor = true;

            var tileData = tileUnit.exploreTileData;
            if (tileData != null)
                tileData.seen = true;

            tileUnit.RefreshColor();
        }
        catch (System.Exception ex)
        {
            Plugin.LOG.Warning($"终点显露失败: {ex}");
        }
    }
}
