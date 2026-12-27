using System;
using System.Collections.Generic;
using System.Linq;
using JaggedEar.Core;
using JaggedEar.Core.Graph;
using JaggedEar.Core.Input;
using JaggedEar.Core.Screens;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using JaggedEar.Module.Input;
using JaggedEar.Module.UI;
using UnityEngine;
using Screen = JaggedEar.Core.Screens.Screen;

namespace JaggedEar.Module.Screens
{
    /// <summary>Every key the mod binds, whatever the screen, as its categories ("Global keys",
    /// "Battle keys"...), each opening its actions (<see cref="CategoryKeysScreen"/>); Reset all keys
    /// ends the list. The keys that do something HERE are <see cref="HelpScreen"/>'s (F1).</summary>
    public sealed class KeyHelpScreen : Screen
    {
        public override string Key => "mod.keys";
        public override bool IsActive() => false; // only ever a child of the mod menu

        public override void Build(GraphBuilder b)
        {
            b.PushContext(Strings.ModKeyHelp, Strings.RoleList);
            foreach (InputCategory category in Enum.GetValues(typeof(InputCategory)))
            {
                var c = category;
                if (!InputManager.Actions.Any(a => a.Category == c)) continue;
                b.AddItem(ControlId.Structural("keys:" + c), GameNodes.Button(() => Strings.ModKeyCategory(c.ToString()),
                    () => PushChild(new CategoryKeysScreen(c))));
            }
            b.AddItem(ControlId.Structural("keys:resetall"), GameNodes.Button(() => Strings.KeysResetAll, AskResetAll, AnyChanged));
            b.PopContext();
        }

        private static bool AnyChanged()
        {
            foreach (var a in InputManager.Actions)
                if (KeyBindings.IsRebindable(a) && !KeyBindings.IsDefault(a)) return true;
            return false;
        }

        private static void AskResetAll()
        {
            // No first: focus lands on it.
            ChoiceSubmenuScreen.Open(Strings.KeysResetAllAsk, new[]
            {
                new ChoiceOption(Strings.KeysNo, null),
                new ChoiceOption(Strings.KeysYes, () =>
                {
                    KeyBindings.ResetAll();
                    Speech.Say(Strings.KeysResetAllDone, interrupt: true);
                }),
            });
        }

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ => ParentScreen?.RemoveChild(this));
        }
    }

    /// <summary>One category's actions, "what it does: its keys", in the order they are registered.
    /// Enter on an action opens its keys (<see cref="ActionKeysScreen"/>).</summary>
    public sealed class CategoryKeysScreen : Screen
    {
        private readonly InputCategory _category;

        public CategoryKeysScreen(InputCategory category) => _category = category;

        public override string Key => "mod.categorykeys";
        public override bool IsActive() => false; // only ever a child of the key list

        public override void Build(GraphBuilder b)
        {
            b.PushContext(Strings.ModKeyCategory(_category.ToString()), Strings.RoleList, positions: false);
            foreach (var action in InputManager.Actions)
            {
                if (action.Category != _category) continue;
                var a = action;
                b.AddItem(ControlId.Structural("keys:" + a.Key), GameNodes.Button(() => Strings.HelpRow(a.DisplayLabel, a.BindingsDisplay),
                    () => PushChild(new ActionKeysScreen(a))));
            }
            b.PopContext();
        }

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ => ParentScreen?.RemoveChild(this));
        }
    }

    /// <summary>One action's keys, a child of a category's list: each binding (Enter: Replace or Remove),
    /// Add key, and Reset to default while the bindings differ from it. Changes save at once
    /// (<see cref="KeyBindings"/>). A protected action's last key cannot be removed, only replaced.</summary>
    public sealed class ActionKeysScreen : Screen
    {
        private readonly InputAction _action;

        public ActionKeysScreen(InputAction action) => _action = action;

        public override string Key => "mod.actionkeys";
        public override bool IsActive() => false; // only ever a child of a category's list

        public override void Build(GraphBuilder b)
        {
            b.PushContext(_action.DisplayLabel, Strings.RoleList);
            if (_action.Bindings.Count == 0)
                b.AddItem(ControlId.Structural("actionkeys:none"), GameNodes.Text(() => Strings.KeysNone));
            foreach (var binding in _action.Bindings)
            {
                var bound = binding;
                b.AddItem(ControlId.Structural("actionkeys:" + bound.Type + ":" + bound.Serialize()), GameNodes.Button(() => bound.DisplayName, () => Choose(bound)));
            }
            b.AddItem(ControlId.Structural("actionkeys:addkey"), GameNodes.Button(() => Strings.KeysAddKey, () => PushChild(new BindKeyScreen(_action, null))));
            b.AddItem(ControlId.Structural("actionkeys:reset"), GameNodes.Button(
                () => Strings.HelpRow(Strings.KeysReset, KeyBindings.DefaultsDisplay(_action) ?? Strings.KeysNone), Reset, () => !KeyBindings.IsDefault(_action)));
            b.PopContext();
        }

        // Replace or Remove, for one binding.
        private void Choose(InputBinding binding)
        {
            var self = this;
            bool removable = KeyBindings.CanRemove(_action, binding);
            ChoiceSubmenuScreen.Open(binding.DisplayName, new[]
            {
                new ChoiceOption(Strings.KeysReplace, () => self.PushChild(new BindKeyScreen(_action, binding))),
                new ChoiceOption(Strings.KeysRemove, () =>
                {
                    if (KeyBindings.Remove(_action, binding)) Speech.Say(Strings.KeysRemoved(binding.DisplayName), interrupt: true);
                }, enabled: removable, detail: removable ? null : Strings.KeysNeeded),
            });
        }

        private void Reset()
        {
            KeyBindings.Reset(_action);
            Speech.Say(Strings.KeysResetDone(_action.BindingsDisplay), interrupt: true);
        }

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ => ParentScreen?.RemoveChild(this));
        }
    }

    /// <summary>
    /// Waits for an action's new key: added, or in place of <c>replacing</c>. The mod stands down
    /// meanwhile (<see cref="CapturesRawInput"/>) and the keyboard is read directly. In phases: waiting
    /// until nothing is held, so the Enter that opened it is never taken; listening, for the first key
    /// that is not a modifier, with the Ctrl, Shift and Alt held then (Escape alone cancels); settling
    /// until nothing is held again, so the new key never reaches the mod as it closes. A key another
    /// action of the same category (or Global) has is refused, named, and the capture listens on; one
    /// only another category has is taken and that action named.
    /// </summary>
    public sealed class BindKeyScreen : Screen
    {
        private enum Phase { Waiting, Listening, Settling }

        private readonly InputAction _action;
        private readonly InputBinding _replacing;
        private Phase _phase = Phase.Waiting;

        public BindKeyScreen(InputAction action, InputBinding replacing)
        {
            _action = action;
            _replacing = replacing;
        }

        public override string Key => "mod.bindkey";
        public override bool IsActive() => false; // only ever a child of an action's keys
        public override bool CapturesRawInput => true;
        public override bool AllowsTypeahead => false;

        public override void Build(GraphBuilder b)
        {
            b.PushContext(null);
            b.AddItem(ControlId.Structural("bindkey:prompt"), GameNodes.Text(() => Strings.RebindKey(_action.DisplayLabel)));
            b.PopContext();
        }

        public override void OnUpdate()
        {
            try { Step(); }
            catch (Exception e)
            {
                CoreLog.Warning("BindKeyScreen: " + e.Message);
                Close();
            }
        }

        private void Step()
        {
            switch (_phase)
            {
                case Phase.Waiting:
                    if (!RawKeys.AnyHeld) _phase = Phase.Listening;
                    return;
                case Phase.Listening:
                    var key = RawKeys.FirstPressed();
                    if (key == null) return;
                    bool ctrl = RawKeys.CtrlHeld, shift = RawKeys.ShiftHeld, alt = RawKeys.AltHeld;
                    if (key == KeyCode.Escape && !ctrl && !shift && !alt)
                    {
                        Speech.Say(Strings.KeysCancelled, interrupt: true);
                        _phase = Phase.Settling;
                    }
                    else if (Take(new KeyboardBinding(key.Value, ctrl, shift, alt))) _phase = Phase.Settling;
                    return;
                case Phase.Settling:
                    if (!RawKeys.AnyHeld) Close();
                    return;
            }
        }

        // Applies the binding; false (listening on) when another action of its category has it.
        private bool Take(InputBinding binding)
        {
            string name = binding.DisplayName;
            var own = KeyBindings.Existing(_action, binding);
            if (own != null)
            {
                // The binding being replaced, pressed again: nothing changes.
                if (own == _replacing) { Speech.Say(Strings.KeysKept(name), interrupt: true); return true; }
                Speech.Say(Strings.KeysTaken(name, _action.DisplayLabel), interrupt: true);
                return false;
            }
            var conflict = KeyBindings.Conflict(_action, binding);
            if (conflict != null)
            {
                Speech.Say(Strings.KeysTaken(name, conflict.DisplayLabel), interrupt: true);
                return false;
            }
            if (_replacing != null) KeyBindings.Replace(_action, _replacing, binding);
            else KeyBindings.Add(_action, binding);
            var said = new List<string> { Strings.KeysBound(name) };
            foreach (var other in KeyBindings.Overlaps(_action, binding))
                said.Add(Strings.RebindConflict(name, other.DisplayLabel));
            Speech.Say(string.Join(". ", said), interrupt: true);
            return true;
        }

        private void Close() => ParentScreen?.RemoveChild(this);
    }
}
