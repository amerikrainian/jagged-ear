using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine;
using Handelabra.SpiritIsland.Engine.Controller;
using Handelabra.SpiritIsland.View;
using JaggedEar.Core.Strings;
using HarmonyLib;
using JaggedEar.Module.Screens.Game;
using JaggedEar.Module.Table;

namespace JaggedEar.Module.Decisions
{
    /// <summary>A power that can be used now: Enter, then its target. A power on yourself, or with no
    /// target, is used at once.</summary>
    internal sealed class PowerDecision : Decision
    {
        public override int Rank => 2;

        private UsePowerActivation A => (UsePowerActivation)Activation;
        private UsePowerActivationView V => (UsePowerActivationView)View;

        public override IEnumerable<Choice> Choices()
        {
            var power = A.PowerToUse;
            if (power == null) yield break;
            var choice = Choice.Of(power, Use, State);
            choice.Id = Activation.Identifier;
            if (power.PowerElementOptionControllers?.Any() == true)
            {
                choice.Secondary = () => ThresholdScreen.Open(A, V);
                choice.SecondaryState = () => ThresholdScreen.Skipping(A, V);
            }
            yield return choice;
        }

        private string State()
        {
            if (A.CannotUsePowerReason.HasValue) return Strings.F("power.unusable", Core.Speech.SpriteName(A.CannotUsePowerReason.Value.ToString()).ToLowerInvariant());
            string without = ThresholdScreen.Skipping(A, V);
            if (Targets().Any()) return without;
            return without == null ? Strings.Get("power.no_targets") : Strings.Get("power.no_targets") + ", " + without;
        }

        private List<PowerTargetController> Targets()
            => A.PowerTargetChoices == null ? new List<PowerTargetController>()
                : A.PowerTargetChoices.DistinctAndExpandCombinedLands().Where(t => V.CanPowerTargetBeChosen(A, t))
                    .OrderBy(t => t is IslandLocationController land ? Lands.All().IndexOf(land) : -1).ToList();

        private void Use()
        {
            var targets = Targets();
            bool untargeted = A.PowerToUse.GetTargetType() == Handelabra.SpiritIsland.Engine.TargetType.None || A.IsSetAsidePowerTargetingYourself;
            if (targets.Count == 0 && !untargeted) { Core.Speech.Say(Strings.Get("power.no_targets"), interrupt: true); return; }
            if (untargeted || (targets.Count == 1 && targets[0] is SpiritController only && only == A.SpiritUsingPower))
            {
                V.UsePowerOnTarget(A, targets.FirstOrDefault() ?? A.SpiritUsingPower);
                return;
            }
            Aim.Begin(this, new ActivationViewOf(View), A.PowerToUse.Identifier, () => Strings.F("power.where", A.PowerToUse.Title),
                () => Targets().Select(t => Target(t)).Concat(Blocked()));
        }

        // Those in reach that the tutorial rules out.
        private IEnumerable<Choice> Blocked()
            => A.PowerTargetChoices.DistinctAndExpandCombinedLands().Where(t => V.GetCachedCanPowerTargetBeChosen(A, t) && !V.CanPowerTargetBeChosen(A, t))
                .OrderBy(t => t is IslandLocationController land ? Lands.All().IndexOf(land) : -1).Select(t => Choice.Blocked((BaseController)t, () => EnergyFor(t)));

        private Choice Target(PowerTargetController target)
        {
            var thing = (BaseController)target;
            return Choice.Of(thing, () => V.UsePowerOnTarget(A, target), () => EnergyFor(target));
        }

        private string EnergyFor(PowerTargetController target)
        {
            int? cost = A.GetEnergyCostForPowerTarget(target);
            return cost > 0 ? Strings.F("cost.energy", cost) : null;
        }

        // A power whose thresholds cost elements asks, once aimed, which to spend, on buttons over the
        // power: asked as another step here.
        [HarmonyPatch(typeof(PowerView), nameof(PowerView.ShowEffectChoices))]
        private static class SpendPatch
        {
            private static void Postfix(PowerView __instance, SelectEffectActivation activation, IEnumerable<Effect> effectChoices,
                System.Action<Effect> completionHandler)
            {
                if (activation != null) return; // a decision of its own, read as one
                var of = Open.Activations().OfType<UsePowerActivation>().FirstOrDefault(a => Interop.Live.View.FindPowerView(a.PowerToUse) == __instance);
                if (of == null) { Core.CoreLog.Error("power: elements to spend, but no open use of the power they are for"); return; }
                var view = Interop.Live.View;
                var choices = effectChoices.ToList();
                var decision = new PowerDecision();
                decision.Bind(of, view.ActivationViewFactory.GetViewForActivation(of, view));
                Aim.Begin(decision, new ActivationViewOf(decision.View), "spend", () => Strings.F("power.spend", of.PowerToUse.Title),
                    () => choices.Select(e => new Choice { Id = e.Identifier, Label = () => Spirits.Flat(e.Description), Take = () => completionHandler(e) }),
                    () => { __instance.ClearEffectChoices(); view.DimmingPanel.Hide(); BaseView.AllowDragging = true; });
            }
        }
    }
}
