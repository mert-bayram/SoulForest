using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace SoulForest.UI
{
    // Main menu "Tuş ayarları" page: one row per keyboard/mouse binding of the Player map, click to rebind
    // (Esc cancels). Look stays on mouse movement. Saved locally through KeyBindings.
    public sealed class KeyBindingsPage
    {
        static readonly Dictionary<string, string> Names = new()
        {
            ["Move"] = "Hareket", ["Look"] = "Bakış", ["Jump"] = "Zıpla / hayalet yukarı",
            ["Dash"] = "Atılma / hayalet aşağı", ["Crouch"] = "Çömel / kayma (bunny)", ["Attack"] = "Saldırı", ["AltAttack"] = "İkincil saldırı",
            ["CharacterAbility"] = "Karakter yeteneği", ["WeaponAbility"] = "Silah yeteneği",
            ["Interact"] = "Etkileşim / kaldır", ["Shop"] = "Mağaza", ["Stats"] = "Oyuncu listesi",
            ["MoveTurret"] = "Taret taşı", ["Ready"] = "Hazırım", ["VoteYes"] = "Oylama: evet", ["VoteNo"] = "Oylama: hayır",
        };
        static readonly Dictionary<string, string> Parts = new()
        {
            ["up"] = "ileri", ["down"] = "geri", ["left"] = "sol", ["right"] = "sağ",
        };

        readonly VisualElement list;
        readonly Action<string> status;
        readonly List<(InputAction action, int index, Button button)> rows = new();
        InputActionRebindingExtensions.RebindingOperation operation;

        public KeyBindingsPage(VisualElement list, Action<string> status)
        {
            this.list = list;
            this.status = status;
        }

        public void Build()
        {
            Cancel();
            list.Clear();
            rows.Clear();
            var map = KeyBindings.PlayerMap;
            if (map == null) return;
            foreach (var action in map.actions)
            {
                if (action.name == "Sprint") continue; // Running is automatic.
                if (action.name == "Look")
                {
                    AddRow(L10n.T(Names["Look"]), L10n.T("Fare hareketi"), null, -1);
                    continue;
                }
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    var binding = action.bindings[i];
                    if (binding.isComposite || !IsKeyboardMouse(binding)) continue;
                    string label = Names.TryGetValue(action.name, out var n) ? L10n.T(n) : action.name;
                    if (binding.isPartOfComposite) label += " (" + (Parts.TryGetValue(binding.name, out var p) ? L10n.T(p) : binding.name) + ")";
                    AddRow(label, null, action, i);
                }
            }
            Refresh();
        }

        public void ResetAll()
        {
            Cancel();
            KeyBindings.ResetToDefaults();
            Refresh();
            status(L10n.T("Varsayılan tuşlar geri yüklendi."));
        }

        // Leaving the page aborts a pending rebind (the action is re-enabled in Finish).
        public void Cancel() => operation?.Cancel();
        /// <summary>A rebind is waiting for a key (ESC then cancels it rather than leaving the page).</summary>
        public bool Listening => operation != null;

        static bool IsKeyboardMouse(InputBinding binding)
        {
            if (!string.IsNullOrEmpty(binding.groups)) return binding.groups.Contains(KeyBindings.KeyboardGroup);
            string path = binding.effectivePath ?? "";
            return path.StartsWith("<Keyboard>") || path.StartsWith("<Mouse>");
        }

        void AddRow(string label, string fixedText, InputAction action, int index)
        {
            var row = new VisualElement();
            row.AddToClassList("row");
            var name = new Label(label);
            name.AddToClassList("slot");
            row.Add(name);
            var button = new Button { text = fixedText ?? "" };
            button.AddToClassList("key-button");
            if (action == null) button.SetEnabled(false);
            else button.clicked += () => Start(action, index, button);
            row.Add(button);
            list.Add(row);
            if (action != null) rows.Add((action, index, button));
        }

        void Refresh()
        {
            foreach (var (action, index, button) in rows)
                button.text = action.GetBindingDisplayString(index);
        }

        void Start(InputAction action, int index, Button button)
        {
            Cancel();
            // Every map of the asset stays disabled while a binding changes (see KeyBindings.WhileDisabled).
            var wasEnabled = new List<InputActionMap>();
            foreach (var map in action.actionMap.asset.actionMaps)
                if (map.enabled) { wasEnabled.Add(map); map.Disable(); }
            button.text = L10n.T("Tuşa bas… (Esc: iptal)");
            status(null);
            operation = action.PerformInteractiveRebinding(index)
                .WithControlsHavingToMatchPath("<Keyboard>")
                .WithControlsHavingToMatchPath("<Mouse>")
                .WithControlsExcluding("<Mouse>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .WithControlsExcluding("<Mouse>/scroll")
                .WithControlsExcluding("<Mouse>/press")
                .WithControlsExcluding("<Keyboard>/anyKey")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(.1f)
                .OnComplete(op => Finish(action, index, wasEnabled, true))
                .OnCancel(op => Finish(action, index, wasEnabled, false))
                .Start();
        }

        void Finish(InputAction action, int index, List<InputActionMap> wasEnabled, bool changed)
        {
            operation?.Dispose();
            operation = null;
            foreach (var map in wasEnabled) map.Enable();
            Refresh();
            if (!changed) return;
            KeyBindings.Save();
            status(Conflict(action, index));
        }

        // Warns (does not block) when the new key is already used by another Player binding.
        string Conflict(InputAction changed, int changedIndex)
        {
            string path = changed.bindings[changedIndex].effectivePath;
            foreach (var (action, index, _) in rows)
            {
                if (action == changed && index == changedIndex) continue;
                if (string.Equals(action.bindings[index].effectivePath, path, StringComparison.OrdinalIgnoreCase))
                    return L10n.F("Uyarı: {0} başka bir işlemde de kullanılıyor ({1}).", changed.GetBindingDisplayString(changedIndex), (Names.TryGetValue(action.name, out var n) ? L10n.T(n) : action.name));
            }
            return null;
        }
    }
}
