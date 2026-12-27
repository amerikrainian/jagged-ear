using System;
using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine;
using Handelabra.SpiritIsland.Engine.Controller;
using Handelabra.SpiritIsland.Engine.Model;
using Handelabra.SpiritIsland.View;
using JaggedEar.Core.Graph;
using JaggedEar.Core.Screens;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using JaggedEar.Module.Decisions;
using JaggedEar.Module.Table;

namespace JaggedEar.Module.Screens.Game
{
    /// <summary>The thresholds a power meets, each to be used or skipped for this one use: what the game has
    /// on the power seen in full. Its view keeps what is skipped, and takes some with others (a higher
    /// threshold with the lower one it includes).</summary>
    internal sealed class ThresholdScreen : Screen
    {
        private readonly UsePowerActivation _use;
        private readonly UsePowerActivationView _view;
        private string _said;

        private ThresholdScreen(UsePowerActivation use, UsePowerActivationView view)
        {
            _use = use;
            _view = view;
        }

        public static void Open(UsePowerActivation use, UsePowerActivationView view)
        {
            if (!Skippable(use, view).Any()) { Core.Speech.Say(Strings.Get("power.no_skip"), interrupt: true); return; }
            ScreenManager.Current?.PushChild(new ThresholdScreen(use, view));
        }

        /// <summary>Those the game lets be skipped: met, and by elements (ElementOptionView.UpdateForUsePower).</summary>
        private static List<PowerElementOptionController> Skippable(UsePowerActivation use, UsePowerActivationView view)
        {
            if (!use.CanBeUsedByView || view.GameViewController.IsTutorialEnabled || !view._ignoringOptions.ContainsKey(use)) return new List<PowerElementOptionController>();
            bool Meets(PowerElementOptionController option, ElementSet with)
                => use.GameController.DoesPowerMeetElementalThreshold(null, use.PowerToUse, use.PowerUse, null, option, with, includePotentialElements: true);
            return use.PowerToUse.PowerElementOptionControllers.Where(o => Meets(o, null) && !Meets(o, new ElementSet())).ToList();
        }

        /// <summary>What a power is to be used without: "skipping 2 sun, 1 water", or null.</summary>
        public static string Skipping(UsePowerActivation use, UsePowerActivationView view)
        {
            var skipped = Skippable(use, view).Where(o => view.IsIgnoringElementOption(use, o)).Select(Cards.Costs).ToList();
            return skipped.Count == 0 ? null : Strings.F("power.skipping", string.Join("; ", skipped));
        }

        public override string Key => "thresholds";
        public override bool IsActive() => false; // only ever a child

        public override void Build(GraphBuilder b)
        {
            b.PushContext(Strings.F("power.thresholds", _use.PowerToUse.Title), Strings.RoleList);
            foreach (var option in Skippable(_use, _view))
            {
                var o = option;
                Func<string> label = () => Cards.Rule(_use.PowerToUse, o);
                b.AddItem(ControlId.Structural("threshold:" + _use.PowerToUse.PowerElementOptionControllers.IndexOf(o)), new NodeVtable
                {
                    Announcements = new[]
                    {
                        new NodeAnnouncement(() => State(o), kind: AnnouncementKinds.Value),
                        new NodeAnnouncement(label, kind: AnnouncementKinds.Label),
                    },
                    SearchText = label,
                    OnActivate = () => Toggle(o),
                    StateText = () => _said,
                });
            }
            b.PopContext();
        }

        private string State(PowerElementOptionController option) => Strings.Get(_view.IsIgnoringElementOption(_use, option) ? "power.skipped" : "power.used");

        // The state it now has, then whatever else went with it.
        private void Toggle(PowerElementOptionController option)
        {
            var all = Skippable(_use, _view);
            var before = all.ToDictionary(o => o, o => _view.IsIgnoringElementOption(_use, o));
            _view.ToggleIgnoringElementOption(_use, option, !before[option]);
            var others = all.Where(o => o != option && _view.IsIgnoringElementOption(_use, o) != before[o]).Select(Cards.Costs).ToList();
            _said = others.Count == 0 ? State(option) : Strings.F("power.with_it", State(option), string.Join("; ", others));
        }

        // The power used, undone or gone by other means.
        public override void OnUpdate()
        {
            if (!Decisions.Open.Activations().Contains(_use)) Close();
        }

        private void Close() => ParentScreen?.RemoveChild(this);

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ => Close());
        }
    }
}
