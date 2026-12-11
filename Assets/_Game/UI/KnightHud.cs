using UnityEngine;
using Walogamejam.Combat;
using Walogamejam.Player;

namespace Walogamejam.UI
{
    public class KnightHud : MonoBehaviour
    {
        KnightCombat knight;
        PlayerMovement movement;
        Texture2D disc;
        GUIStyle centered;
        float previousHealth = -1, hurtUntil;
        void Update()
        {
            if (!knight.IsSpawned || !knight.IsOwner) return;
            float hp = knight.HealthFraction;
            if (previousHealth > hp && Walogamejam.Enemies.WaveDirector.Instance?.Phase == Walogamejam.Enemies.WavePhase.Active) hurtUntil = Time.unscaledTime + .32f;
            previousHealth = hp;
        }
        static readonly Color Track = new Color(0.05f, 0.06f, 0.08f, 0.68f);

        void Awake()
        {
            knight = GetComponent<KnightCombat>();
            movement = GetComponent<PlayerMovement>();
        }

        void OnDestroy()
        {
            if (disc != null) Destroy(disc);
        }

        void OnGUI()
        {
            if (!knight.IsSpawned || !knight.IsOwner || Event.current.type != EventType.Repaint) return;
            if (disc == null)
            {
                disc = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                        disc.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(32 - Vector2.Distance(new Vector2(x,y), new Vector2(31.5f,31.5f)))));
                disc.Apply();
                centered = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 19 };
                centered.normal.textColor = Color.white;
            }
            var savedMatrix = GUI.matrix;
            var savedColor = GUI.color;
            float scale = Mathf.Min(Screen.width / 1000f, Screen.height / 600f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale, bottom = Screen.height / scale, mid = width / 2;
            float hurt = Mathf.Clamp01((hurtUntil - Time.unscaledTime) / .32f);
            if (hurt > 0)
            {
                var red = new Color(.85f,.10f,.12f,.58f * hurt);
                Paint(new Rect(0,0,width,7),red,Texture2D.whiteTexture);
                Paint(new Rect(0,bottom-7,width,7),red,Texture2D.whiteTexture);
                Paint(new Rect(0,0,7,bottom),red,Texture2D.whiteTexture);
                Paint(new Rect(width-7,0,7,bottom),red,Texture2D.whiteTexture);
            }
            var progress = Walogamejam.Economy.PlayerProgression.Local;
            var wallet = Walogamejam.Economy.PlayerWallet.Local;
            if (progress != null && wallet != null)
            {
                int level = progress.LevelFor(wallet.Xp, out int earned, out int needed);
                GUI.Label(new Rect(mid - 184,bottom - 48,36,30),level.ToString(),centered);
                Bar(new Rect(mid - 145,bottom - 21,290,3),earned / (float)Mathf.Max(1,needed),new Color(.88f,.73f,.34f));
            }
            float aimY = bottom * .5f;
            Paint(new Rect(mid - 1.5f, aimY - 1.5f, 3, 3), Color.white, disc);
            if (knight.HitConfirmed)
            {
                var color = new Color(1f, .83f, .52f);
                Paint(new Rect(mid - 10, aimY - 1, 5, 2), color, Texture2D.whiteTexture);
                Paint(new Rect(mid + 5, aimY - 1, 5, 2), color, Texture2D.whiteTexture);
                Paint(new Rect(mid - 1, aimY - 10, 2, 5), color, Texture2D.whiteTexture);
                Paint(new Rect(mid - 1, aimY + 5, 2, 5), color, Texture2D.whiteTexture);
            }
            Bar(new Rect(mid - 145, bottom - 38, 290, 13), knight.HealthFraction, new Color(0.8f,0.13f,0.16f));
            for (int i = 0; i < movement.MaxDashCharges; i++)
            {
                float fill = i < movement.DashCharges ? 1 : i == movement.DashCharges ? movement.DashRechargeProgress : 0;
                Bar(new Rect(mid - movement.MaxDashCharges * 16 + i * 32, bottom - 65, 28, 4), fill, new Color(1,1,1,0.7f));
            }
            var orb = new Rect(24, bottom - 78, 52, 52);
            Paint(orb, Track, disc);
            float fillHeight = orb.height * knight.ManaFraction;
            if (fillHeight > 0)
            {
                GUI.BeginGroup(new Rect(orb.x, orb.yMax - fillHeight, orb.width, fillHeight));
                Paint(new Rect(0, fillHeight - orb.height, orb.width, orb.height), new Color(0.12f,0.45f,0.9f), disc);
                GUI.EndGroup();
            }
            Ability(width - 130, bottom - 76, "Q", knight.ShieldWait);
            Ability(width - 70, bottom - 76, knight.HasWeapon ? "E" : "–", knight.HasWeapon ? knight.SlamWait : 0);
            GUI.Label(new Rect(width - 160, bottom - 104, 150, 24), Walogamejam.Combat.Weapons.Name(knight.HasWeapon ? knight.Weapon : Walogamejam.Combat.WeaponKind.None), centered);
            var pickup = knight.LookedAtPickup;
            if (pickup != null && pickup.IsSpawned)
            {
                var owner = Walogamejam.Combat.Weapons.ClassOf(pickup.Kind);
                string prompt = owner == knight.Character
                    ? $"{KeyBindings.Display("Interact")} · Al: {Walogamejam.Combat.Weapons.Name(pickup.Kind)}"
                    : $"{Walogamejam.Combat.Weapons.Name(pickup.Kind)} · yalnız {Walogamejam.Combat.Weapons.ClassName(owner)}";
                GUI.Label(new Rect(mid - 160, aimY + 24, 320, 26), prompt, centered);
            }
            if (knight.Empowered) GUI.Label(new Rect(mid - 30, bottom - 64, 60, 24), "+50%", centered);
            string archerState = knight.ArcherHasted ? "HIZ +50%" : knight.ArcherSlowed ? "YAVAŞ −50%" : null;
            if (knight.QuickShotActive) archerState = archerState == null ? "HIZLI OK" : archerState + " · HIZLI OK";
            if (archerState != null) GUI.Label(new Rect(mid - 90, bottom - 64, 180, 24), archerState, centered);
            if (knight.ShieldActive)
                for (int i = -1; i <= 1; i++)
                    GUI.Label(new Rect(mid + i * 20 - 10, bottom - 62, 20, 22), "⬟", centered);
            GUI.matrix = savedMatrix;
            GUI.color = savedColor;
        }

        void Ability(float x, float y, string key, float wait)
        {
            var rect = new Rect(x, y, 48, 48);
            Paint(rect, new Color(1,1,1,0.48f), disc);
            Paint(new Rect(x+2, y+2, 44, 44), Track, disc);
            GUI.color = Color.white;
            GUI.Label(rect, key, centered);
            if (wait > 0) GUI.Label(new Rect(x, y+39, 48, 24), Mathf.CeilToInt(wait).ToString(), centered);
        }

        static void Bar(Rect rect, float fraction, Color color)
        {
            Paint(rect, Track, Texture2D.whiteTexture);
            rect.width *= Mathf.Clamp01(fraction);
            Paint(rect, color, Texture2D.whiteTexture);
        }

        static void Paint(Rect rect, Color color, Texture texture)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, texture);
            GUI.color = Color.white;
        }
    }
}
