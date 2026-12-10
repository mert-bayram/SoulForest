using UnityEngine;
using Walogamejam.Economy;
using Walogamejam.Enemies;

namespace Walogamejam.UI
{
    // Temporary wave readout at the top of the screen; replaced when the real HUD art lands.
    public sealed class WaveHud : MonoBehaviour
    {
        GUIStyle style, banner;

        void OnGUI()
        {
            var director = WaveDirector.Instance;
            if (director == null || !director.IsSpawned || director.Wave == 0) return;
            style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontSize = 22, fontStyle = FontStyle.Bold };
            style.normal.textColor = Color.white;
            string text = director.Phase switch
            {
                WavePhase.Active => $"Dalga {director.Wave}{(director.IsBossWave ? "  ·  BOSS" : "")}  ·  Kalan düşman: {director.EnemiesRemaining}",
                WavePhase.Defeat => $"YENİLGİ  ·  Herkes yerde  ·  Ulaşılan dalga: {director.Wave}",
                _ => $"Dalga {director.Wave} tamamlandı  ·  Sonraki dalga: {Mathf.CeilToInt(director.PrepRemaining)} sn",
            };
            GUI.Label(new Rect(0, 12, Screen.width, 40), text, style);
            var wallet = PlayerWallet.Local;
            var progression = PlayerProgression.Local;
            string level = progression != null ? $"  ·  Level {progression.Level}{(progression.SkillPoints > 0 ? $"  ·  Skill point: {progression.SkillPoints} (Tab)" : "")}" : "";
            if (wallet != null) GUI.Label(new Rect(0, 44, Screen.width, 32), $"Altın: {wallet.Gold}  ·  XP: {wallet.Xp}{level}", style);
            if (Time.unscaledTime < PlayerProgression.LevelUpUntil)
            {
                banner ??= new GUIStyle(style) { fontSize = 42, alignment = TextAnchor.MiddleCenter };
                banner.normal.textColor = new Color(1f, .85f, .25f);
                GUI.Label(new Rect(0, Screen.height * .28f, Screen.width, 60), "LEVEL UP", banner);
            }
        }
    }
}
