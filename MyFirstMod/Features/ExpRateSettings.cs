using System.Globalization;
using UnityEngine;

namespace ExpMultiplierMod;

public partial class Plugin
{
    private const float DefaultExpRate = 1f;

    public float PracticalExpRateValue => CombatPracticeExpRate.Value;

    private void InitializeExpRateInputs()
    {
        NormalizePracticalExpRates();
        _combatExpInput = PracticalExpRateValue.ToString("F1", CultureInfo.InvariantCulture);
        _theoryExpInput = TheoryExpRate.Value.ToString("F1", CultureInfo.InvariantCulture);
        _livingSkillExpInput = LivingSkillExpRate.Value.ToString("F1", CultureInfo.InvariantCulture);
    }

    private void ApplyPracticalExpRate(float value)
    {
        CombatPracticeExpRate.Value = value;
        SeclusionTrainingExpRate.Value = value;
    }

    private bool NormalizePracticalExpRates()
    {
        float combatExp = CombatPracticeExpRate.Value;
        float seclusionExp = SeclusionTrainingExpRate.Value;

        if (Mathf.Approximately(combatExp, seclusionExp))
            return false;

        if (Mathf.Approximately(combatExp, DefaultExpRate) && !Mathf.Approximately(seclusionExp, DefaultExpRate))
            combatExp = seclusionExp;

        ApplyPracticalExpRate(combatExp);
        return true;
    }
}
