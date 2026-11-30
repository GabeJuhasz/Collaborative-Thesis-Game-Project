using TMPro;
using UnityEngine;

public class ShipVitalsHUD : MonoBehaviour
{
    [Header("Health and shield source")]
    [SerializeField] private HpAndShieldBars source;

    [Header("HUD numbers")]
    [SerializeField] private TMP_Text hullText;
    [SerializeField] private TMP_Text shieldText;

    [Header("Diagnostics (Play mode)")]
    [SerializeField] private bool testDisplay;
    [SerializeField] private string status;
    [SerializeField] private float lastHull;
    [SerializeField] private float lastShield;

    void LateUpdate()
    {
        // Read after the source updates. 在上游更新后读取原始值。
        bool hasSource = source != null && source.isActiveAndEnabled;
        if (hasSource)
        {
            lastHull = HpAndShieldBars.hp;
            lastShield = HpAndShieldBars.shield;
        }

        if (hullText == null || shieldText == null || hullText == shieldText)
        {
            status = "Assign two separate HUD text objects.";
            return;
        }

        // Test the HUD without changing gameplay data. 单独测试显示。
        if (testDisplay)
        {
            status = "HUD test: Hull 75, Shield 25";
            ShowNumbers(75f, 25f);
            return;
        }

        if (!hasSource)
        {
            status = source == null ? "Source not assigned." : "Source is disabled.";
            hullText.text = "--";
            shieldText.text = "--";
            return;
        }

        status = "Reading live values.";
        ShowNumbers(lastHull, lastShield);
    }

    void ShowNumbers(float hull, float shield)
    {
        hullText.SetText("{0}", Mathf.RoundToInt(hull));
        shieldText.SetText("{0}", Mathf.RoundToInt(shield));
    }
}
