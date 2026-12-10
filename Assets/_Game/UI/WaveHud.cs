using UnityEngine;
using Walogamejam.Enemies;

namespace Walogamejam.UI
{
    // Temporary wave readout at the top of the screen; replaced when the real HUD art lands.
    public sealed class WaveHud : MonoBehaviour
    {
        GUIStyle style;

        void OnGUI()
        {
            var director = WaveDirector.Instance;
            if (director == null || !director.IsSpawned || director.Wave == 0) return;
            style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontSize = 22, fontStyle = FontStyle.Bold };
            style.normal.textColor = Color.white;
            string text = director.Phase switch
            {
                WavePhase.Active => $"Dalga {director.Wave}  ·  Kalan düşman: {director.EnemiesRemaining}",
                WavePhase.Defeat => $"YENİLGİ  ·  Herkes yerde  ·  Ulaşılan dalga: {director.Wave}",
                _ => $"Dalga {director.Wave} tamamlandı  ·  Sonraki dalga: {Mathf.CeilToInt(director.PrepRemaining)} sn",
            };
            GUI.Label(new Rect(0, 12, Screen.width, 40), text, style);
        }
    }
}
