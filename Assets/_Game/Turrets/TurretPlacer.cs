using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using SoulForest.Combat;
using SoulForest.Economy;
using SoulForest.Enemies;

namespace SoulForest.Turrets
{
    // On the player prefab. Buying a turret (shop, Items page) opens a local placement preview: left click (Attack)
    // places it on flat open ground, Esc or the wave start cancels and refunds. Between waves H (MoveTurret) picks up
    // the turret under the crosshair for a move; Esc / wave start puts it back. The host validates every step.
    public sealed class TurretPlacer : NetworkBehaviour
    {
        [SerializeField] Turret turretPrefab;
        [Tooltip("Preview look (Assets/_Game/Materials/Runtime).")]
        [SerializeField] Material previewValid, previewInvalid;
        [SerializeField, Min(1)] float placeReach = 8;
        [Tooltip("Steepest ground accepted for a turret (degrees).")]
        [SerializeField, Range(0, 45)] float maxSlope = 15;
        [SerializeField, Min(1)] float pickReach = 5;

        readonly NetworkVariable<bool> placing = new();
        readonly NetworkVariable<ulong> moving = new(); // NetworkObjectId of the turret being moved, 0 = none

        int paidPersonal, paidBank; // host: refund of the pending purchase
        InputAction attack, moveTurret;
        Camera aimCamera;
        Transform preview;
        Renderer[] previewRenderers;
        bool previewOk;
        Vector3 previewPoint;
        GUIStyle prompt;

        public static TurretPlacer Local { get; private set; }
        /// <summary>The local player is placing or moving a turret (attack input is used for confirming).</summary>
        public static bool LocalBusy => Local != null && Local.Busy;

        public Turret Prefab => turretPrefab;
        public int Price => turretPrefab == null ? 0 : TryGetComponent<PlayerWallet>(out var w) ? w.ScalePrice(turretPrefab.Price, AugStat.TurretPrice) : turretPrefab.Price;
        public bool Busy => IsSpawned && (placing.Value || moving.Value != 0);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Local = null;

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;
            Local = this;
            var map = InputSystem.actions;
            attack = map.FindAction("Player/Attack", true);
            moveTurret = map.FindAction("Player/MoveTurret", true);
            aimCamera = GetComponentInChildren<Camera>(true);
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer && !NetworkManager.ShutdownInProgress) ServerCancel();
            if (Local == this) Local = null;
            if (preview != null) Destroy(preview.gameObject);
        }

        static bool Preparation => WaveDirector.Instance != null && WaveDirector.Instance.Phase == WavePhase.Preparation;

        void Update()
        {
            if (!IsSpawned) return;
            if (IsServer && Busy && !Preparation) ServerCancel(); // wave start cancels (refund / old place)
            if (!IsOwner) return;

            bool busy = Busy;
            ShowPreview(busy);
            if (!busy)
            {
                if (Preparation && !Down && Cursor.lockState == CursorLockMode.Locked && !SoulForest.UI.UIPointer.PanelOpen
                    && moveTurret.WasPressedThisFrame())
                {
                    var turret = LookedAtTurret();
                    if (turret != null) BeginMoveRpc(turret.NetworkObjectId);
                }
                return;
            }

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                CancelRpc();
                return;
            }
            if (Cursor.lockState != CursorLockMode.Locked || SoulForest.UI.UIPointer.PanelOpen) return;
            UpdatePreviewPose();
            if (previewOk && attack.WasPressedThisFrame()) ConfirmRpc(previewPoint, transform.eulerAngles.y);
        }

        bool Down => TryGetComponent<KnightCombat>(out var knight) && knight.IsDown;

        // ---------- Host ----------

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void BuyRpc()
        {
            if (Busy || !Preparation || turretPrefab == null || Down) return;
            var wallet = GetComponent<PlayerWallet>();
            int price = Price;
            int fromBank = Mathf.Max(0, price - wallet.Gold);
            if (!wallet.ServerSpendWithBank(price)) return;
            paidPersonal = price - fromBank;
            paidBank = fromBank;
            placing.Value = true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void BeginMoveRpc(ulong turretId)
        {
            if (Busy || !Preparation || Down) return;
            if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(turretId, out var obj) || !obj.TryGetComponent<Turret>(out var turret)) return;
            if (turret.Moving) return; // someone else carries it
            turret.ServerSetMoving(true);
            moving.Value = turretId;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void ConfirmRpc(Vector3 point, float yaw)
        {
            if (!Busy || !Preparation) return;
            var ignore = MovingTurret();
            if (Vector3.Distance(point, transform.position) > placeReach + 3) return;
            // Re-test the ground under the point on the host.
            if (!GroundAt(point + Vector3.up * 1.5f, Vector3.down, 3, out var hit) || Mathf.Abs(hit.point.y - point.y) > .3f) return;
            if (!CanPlace(hit.point, hit.normal, ignore)) return;
            var rotation = Quaternion.Euler(0, yaw, 0);
            if (ignore != null)
            {
                ignore.ServerMoveTo(hit.point, yaw);
                moving.Value = 0;
                return;
            }
            var turret = Instantiate(turretPrefab, hit.point, rotation);
            turret.SetBuyer(OwnerClientId);
            turret.NetworkObject.Spawn(true);
            placing.Value = false;
            paidPersonal = paidBank = 0;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void CancelRpc() => ServerCancel();

        internal void IncludeUnplacedRefund(Network.RunCheckpoint run, Network.RunPlayer player)
        {
            if (!placing.Value) return;
            player.gold += paidPersonal;
            run.bank += paidBank;
        }

        internal void ServerCancel()
        {
            if (placing.Value)
            {
                GetComponent<PlayerWallet>().ServerRefund(paidPersonal, paidBank);
                paidPersonal = paidBank = 0;
                placing.Value = false;
            }
            if (moving.Value != 0)
            {
                var turret = MovingTurret();
                if (turret != null) turret.ServerSetMoving(false); // old place, previous health
                moving.Value = 0;
            }
        }

        Turret MovingTurret() =>
            moving.Value != 0 && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(moving.Value, out var obj) && obj != null
                ? obj.GetComponent<Turret>() : null;

        // ---------- Shared rules (owner preview and host) ----------

        bool CanPlace(Vector3 point, Vector3 normal, Turret ignore)
        {
            if (normal.y < Mathf.Cos(maxSlope * Mathf.Deg2Rad)) return false;
            float spacing = turretPrefab.Spacing;
            foreach (var other in Turret.All)
            {
                if (other == null || other == ignore) continue;
                var gap = other.transform.position - point;
                gap.y = 0;
                if (gap.sqrMagnitude < spacing * spacing) return false; // no stacking
            }
            // Open space: no scenery (trees, rocks) in the turret's footprint. Players, enemies and pickups do not count.
            var hits = Physics.OverlapCapsule(point + Vector3.up * .55f, point + Vector3.up * 1.4f, .45f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            foreach (var c in hits)
                if (c.GetComponentInParent<NetworkObject>() == null) return false;
            return true;
        }

        // Nearest scenery hit (network objects such as players and enemies are skipped).
        static bool GroundAt(Vector3 origin, Vector3 direction, float distance, out RaycastHit ground)
        {
            ground = default;
            float best = float.PositiveInfinity;
            foreach (var hit in Physics.RaycastAll(origin, direction, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= best || hit.collider.GetComponentInParent<NetworkObject>() != null) continue;
                best = hit.distance;
                ground = hit;
            }
            return best < float.PositiveInfinity;
        }

        // ---------- Owner preview ----------

        void UpdatePreviewPose()
        {
            previewOk = false;
            if (aimCamera == null || preview == null) return;
            var ray = new Ray(aimCamera.transform.position, aimCamera.transform.forward);
            if (!GroundAt(ray.origin, ray.direction, placeReach, out var hit))
            {
                preview.gameObject.SetActive(false);
                return;
            }
            preview.gameObject.SetActive(true);
            previewPoint = hit.point;
            preview.SetPositionAndRotation(hit.point, Quaternion.Euler(0, transform.eulerAngles.y, 0));
            previewOk = CanPlace(hit.point, hit.normal, MovingTurret());
            foreach (var r in previewRenderers) r.sharedMaterial = previewOk ? previewValid : previewInvalid;
        }

        void ShowPreview(bool show)
        {
            if (!show)
            {
                if (preview != null) preview.gameObject.SetActive(false);
                return;
            }
            if (preview == null && turretPrefab != null)
            {
                var visual = turretPrefab.transform.Find("Visual");
                preview = Instantiate(visual != null ? visual.gameObject : turretPrefab.gameObject).transform;
                preview.name = "Turret preview";
                foreach (var c in preview.GetComponentsInChildren<Collider>(true)) Destroy(c);
                previewRenderers = preview.GetComponentsInChildren<Renderer>(true);
                foreach (var r in previewRenderers) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                preview.gameObject.SetActive(false);
            }
        }

        // Turret closest to the crosshair within reach.
        Turret LookedAtTurret()
        {
            if (aimCamera == null) return null;
            Turret best = null;
            float bestAngle = 20;
            var eye = aimCamera.transform.position;
            foreach (var turret in Turret.All)
            {
                if (turret == null || turret.Moving) continue;
                var to = turret.transform.position + Vector3.up * .8f - eye;
                if (to.magnitude > pickReach) continue;
                float angle = Vector3.Angle(aimCamera.transform.forward, to);
                if (angle >= bestAngle) continue;
                best = turret;
                bestAngle = angle;
            }
            return best;
        }

        void OnGUI()
        {

            SoulForest.UI.GameFont.Apply();
            if (!IsOwner || !IsSpawned || SoulForest.UI.UIPointer.PanelOpen) return;
            string text = null;
            if (Busy)
                text = L10n.F("{0} · {1}    Esc · İptal", SoulForest.UI.KeyBindings.Display("Attack"), L10n.T(moving.Value != 0 ? "Buraya taşı" : "Taret yerleştir"))
                       + (previewOk ? "" : L10n.T("\n(Düz ve boş zemine bak)"));
            else if (!Down)
            {
                var target = GetComponent<PlayerDownState>().InteractionTarget();
                if (target is PlayerDownState) return;
                var broken = target as Turret;
                if (broken != null)
                    text = L10n.F("{0} basılı tut · Tamir  %{1}", SoulForest.UI.KeyBindings.Display("Interact"), Mathf.RoundToInt(broken.RepairProgress * 100));
                else if (Preparation && LookedAtTurret() != null)
                    text = L10n.F("{0} · Tareti taşı", SoulForest.UI.KeyBindings.Display("MoveTurret"));
            }
            if (text == null) return;
            prompt ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, fontSize = 18, fontStyle = FontStyle.Bold };
            GUI.Label(new Rect(0, Screen.height * .62f, Screen.width, 60), text, prompt);
        }

    }
}
