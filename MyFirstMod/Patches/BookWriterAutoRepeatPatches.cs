using System.Collections;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;

namespace ExpMultiplierMod;

internal static class BookWriterAutoRepeatState
{
    private sealed class Snapshot
    {
        public int Lv;
        public BookWriterType BookWriterType;
        public int BookWriterHeroID;
        public ItemData? TargetBookData;
        public ItemData? CombineBookData;
        public KungfuSkillLvData? TargetSkillData;

        public static Snapshot Create(BookWriterData targetBookWriter)
        {
            return new Snapshot
            {
                Lv = targetBookWriter.lv,
                BookWriterType = targetBookWriter.bookWriterType,
                BookWriterHeroID = targetBookWriter.bookWriterHeroID,
                TargetBookData = targetBookWriter.targetBookData,
                CombineBookData = targetBookWriter.combineBookData,
                TargetSkillData = targetBookWriter.targetSkillData
            };
        }

        public void RestoreForRestart(BookWriterData targetBookWriter)
        {
            targetBookWriter.lv = Lv;
            targetBookWriter.bookWriterType = BookWriterType;
            targetBookWriter.bookWriterHeroID = BookWriterHeroID;
            targetBookWriter.targetBookData = TargetBookData;
            targetBookWriter.combineBookData = CombineBookData;
            targetBookWriter.targetSkillData = TargetSkillData;
            targetBookWriter.workStarted = true;
            targetBookWriter.workPercent = 0f;
        }
    }

    public static BookWriterData? LastBookWriter;
    public static bool RestartScheduled;
    private static Snapshot? LastSnapshot;
    private static BookWriterData? _watchingWriter;
    private static object? _watchToken;

    public static string Describe(BookWriterData? targetBookWriter)
    {
        if (targetBookWriter == null)
            return "<null>";

        int skillId = targetBookWriter.targetSkillData?.skillID ?? -1;
        int targetBookId = targetBookWriter.targetBookData?.itemID ?? -1;
        return $"type={targetBookWriter.bookWriterType}; lv={targetBookWriter.lv}; hero={targetBookWriter.bookWriterHeroID}; skill={skillId}; book={targetBookId}; started={targetBookWriter.workStarted}; percent={targetBookWriter.workPercent:F2}";
    }

    public static bool IsSupported(BookWriterData? targetBookWriter)
    {
        if (targetBookWriter == null)
            return false;

        return targetBookWriter.bookWriterType == BookWriterType.Memory;
    }

    public static void RememberAndWatch(BookWriterData targetBookWriter)
    {
        LastBookWriter = targetBookWriter;
        LastSnapshot = Snapshot.Create(targetBookWriter);
        _watchingWriter = targetBookWriter;
        _watchToken = new object();

        Plugin.LOG.Msg($"[自动续做] 开始：{Describe(targetBookWriter)}");
        MelonCoroutines.Start(WatchUntilFinished((object)_watchToken, targetBookWriter));
    }

    public static void Clear()
    {
        LastBookWriter = null;
        LastSnapshot = null;
        RestartScheduled = false;
        _watchingWriter = null;
        _watchToken = null;
    }

    private static IEnumerator WatchUntilFinished(object token, BookWriterData initialWriter)
    {
        bool sawWorking = initialWriter.workStarted || initialWriter.workPercent > 0.001f;

        while (ReferenceEquals(_watchToken, token))
        {
            var currentWriter = ResolveCurrentWriter(initialWriter);
            if (currentWriter == null || !IsSupported(currentWriter))
                yield break;

            LastBookWriter = currentWriter;

            bool isWorking = currentWriter.workStarted || currentWriter.workPercent > 0.001f;
            if (isWorking)
                sawWorking = true;
            else if (sawWorking && IsResetState(currentWriter))
            {
                if (!RestartScheduled)
                {
                    RestartScheduled = true;
                    MelonCoroutines.Start(RestartNextFrame(currentWriter));
                }
                yield break;
            }

            yield return null;
        }
    }

    public static IEnumerator RestartNextFrame(BookWriterData currentWriter)
    {
        yield return null;

        RestartScheduled = false;

        if (!Plugin.Instance.AutoRepeatBookWriterWork.Value)
            yield break;

        var snapshot = LastSnapshot;
        if (currentWriter == null || snapshot == null || !IsSupported(currentWriter))
            yield break;

        snapshot.RestoreForRestart(currentWriter);

        int moneyCost = currentWriter.GetMoneyCost();
        HeroData? playerHero = GameController.Instance?.worldData?.GetHero(0);
        if (moneyCost > 0)
        {
            if (playerHero == null)
            {
                Plugin.LOG.Warning($"[自动续做] 未找到玩家角色，无法扣除续做费用 {moneyCost}");
                yield break;
            }

            if (!currentWriter.HaveMoney())
            {
                Plugin.LOG.Msg($"[自动续做] 金钱不足，停止自动续做：cost={moneyCost}");
                yield break;
            }

            playerHero.ChangeMoney(-moneyCost, true);
        }

        HeroData? targetHero = currentWriter.GetBookWriterHero();
        if (targetHero != null)
            targetHero.bookWriteWorking = true;

        LastBookWriter = currentWriter;
        _watchingWriter = currentWriter;
        _watchToken = new object();

        Plugin.LOG.Msg($"[自动续做] 直接恢复进行中状态：{Describe(currentWriter)}; heroWorking={(targetHero != null ? targetHero.bookWriteWorking : false)}");
        MelonCoroutines.Start(WatchUntilFinished((object)_watchToken, currentWriter));
    }

    private static BookWriterData? ResolveCurrentWriter(BookWriterData initialWriter)
    {
        if (TryFindMatchingWriter(GameController.Instance?.worldData?.playerBookWriter, initialWriter, out var playerWriter))
            return playerWriter;

        if (TryFindMatchingWriter(BookWriterUIController.Instance?.targetBookWriterList, initialWriter, out var uiWriter))
            return uiWriter;

        return _watchingWriter ?? initialWriter;
    }

    private static bool TryFindMatchingWriter(Il2CppSystem.Collections.Generic.List<BookWriterData>? list, BookWriterData target, out BookWriterData? writer)
    {
        if (list != null)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var candidate = list[i];
                if (candidate != null && IsLikelySameSlot(candidate, target))
                {
                    writer = candidate;
                    return true;
                }
            }
        }

        writer = null;
        return false;
    }

    private static bool IsLikelySameSlot(BookWriterData candidate, BookWriterData target)
    {
        if (candidate.bookWriterType != target.bookWriterType)
            return false;

        if (candidate.lv != target.lv)
            return false;

        int candidateSkillId = candidate.targetSkillData?.skillID ?? -1;
        int targetSkillId = target.targetSkillData?.skillID ?? -1;
        if (candidateSkillId >= 0 || targetSkillId >= 0)
            return candidateSkillId == targetSkillId;

        int candidateBookId = candidate.targetBookData?.itemID ?? -1;
        int targetBookId = target.targetBookData?.itemID ?? -1;
        if (candidateBookId >= 0 || targetBookId >= 0)
            return candidateBookId == targetBookId;

        return candidate.bookWriterHeroID == target.bookWriterHeroID;
    }

    private static bool IsResetState(BookWriterData targetBookWriter)
    {
        return targetBookWriter.bookWriterHeroID < 0 &&
               targetBookWriter.targetBookData == null &&
               targetBookWriter.combineBookData == null &&
               targetBookWriter.targetSkillData == null;
    }
}

public class BookWriterWorkCapturePatch
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(GameController), nameof(GameController.ManageBookWriter))]
    public static void Prefix(BookWriterData targetBookWriter, ForceData targetForce)
    {
        bool canStart = targetBookWriter.CanStartWork();
        if (!canStart)
            return;

        if (!BookWriterAutoRepeatState.IsSupported(targetBookWriter))
            return;

        BookWriterAutoRepeatState.RememberAndWatch(targetBookWriter);
    }
}

public class BookWriterAutoRepeatPatch
{
    // 保留这个类型用于 Harmony 注册。
}
