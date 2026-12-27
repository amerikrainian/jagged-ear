using System;
using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine.Controller;

namespace JaggedEar.Module.Decisions
{
    /// <summary>
    /// The second half of a decision in two steps, held by the mod until it is made: the target of the
    /// power in hand, where the presence chosen goes. It stands in front of every other decision, Escape
    /// puts it down, and it falls away by itself once the game has moved on.
    /// </summary>
    internal sealed class Aim : Decision
    {
        private readonly Decision _of;
        private readonly string _what;
        private readonly Func<string> _prompt;
        private readonly Func<IEnumerable<Choice>> _choices;
        private Action _cancelled;

        public static Aim Current { get; private set; }

        private Aim(Decision of, string what, Func<string> prompt, Func<IEnumerable<Choice>> choices)
        {
            _of = of;
            _what = what;
            _prompt = prompt;
            _choices = choices;
        }

        public static void Begin(Decision of, ActivationViewOf view, string what, Func<string> prompt, Func<IEnumerable<Choice>> choices, Action cancelled = null)
        {
            var aim = new Aim(of, what, prompt, choices);
            aim.Bind(of.Activation, view.View);
            aim._cancelled = cancelled;
            Current = aim;
        }

        public static void Drop() => Current = null;

        /// <summary>Put it down without choosing.</summary>
        public static void Cancel()
        {
            var aim = Current;
            Current = null;
            aim?._cancelled?.Invoke();
        }

        /// <summary>Let it go once its decision is no longer open.</summary>
        public static void Tick(IEnumerable<Activation> open)
        {
            if (Current != null && !open.Contains(Current.Activation)) Current = null;
        }

        public override string Key => "aim:" + _of.Key + ":" + _what;
        public override bool IsExclusive => true;
        public override string Prompt => _prompt();

        public override IEnumerable<Choice> Choices()
        {
            foreach (var choice in _choices())
            {
                var take = choice.Take;
                choice.Take = () => { Drop(); take(); };
                yield return choice;
            }
        }

        public override IEnumerable<Choice> Buttons() { yield break; }
    }

    /// <summary>A view handed to an aim by the decision that owns it.</summary>
    internal struct ActivationViewOf
    {
        public Handelabra.SpiritIsland.View.ActivationView View;
        public ActivationViewOf(Handelabra.SpiritIsland.View.ActivationView view) => View = view;
    }
}
