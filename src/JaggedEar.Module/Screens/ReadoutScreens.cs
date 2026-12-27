using System.Collections.Generic;
using System.Linq;
using JaggedEar.Core.Graph;
using JaggedEar.Core.Screens;
using JaggedEar.Core.Settings;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using JaggedEar.Module.Table;
using JaggedEar.Module.UI;

namespace JaggedEar.Module.Screens
{
    /// <summary>The mod menu's What is spoken: the kinds of thing that are read out by parts.</summary>
    internal sealed class ReadoutsScreen : Screen
    {
        public override string Key => "mod.readouts";
        public override bool IsActive() => false; // only ever a child of the mod menu

        public override void Build(GraphBuilder b)
        {
            b.PushContext(Strings.Get("readouts"), Strings.RoleList);
            foreach (var readout in Readouts.All)
            {
                var r = readout;
                b.AddItem(ControlId.Structural("readout:" + r.Key), GameNodes.Button(() => r.Label, () => PushChild(new ReadoutScreen(r))));
            }
            b.PopContext();
        }

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ => ParentScreen?.RemoveChild(this));
        }
    }

    /// <summary>One readout's parts in the order they are read: Enter on one opens its settings, Left and
    /// Right move it earlier and later.</summary>
    internal sealed class ReadoutScreen : Screen
    {
        private readonly Readout _readout;

        public ReadoutScreen(Readout readout) => _readout = readout;

        /// <summary>Open the settings of what is in focus, from anywhere.</summary>
        public static void Focused()
        {
            string kind = Navigation.FocusedNode?.Vtable.Announcements.Select(a => a?.Kind).FirstOrDefault(k => k != null && k.Contains("."));
            var readout = kind == null ? null : Readouts.Find(kind.Substring(0, kind.IndexOf('.')));
            if (readout == null) Core.Speech.Say(Strings.Get("readout.nothing"), interrupt: true);
            else ScreenManager.Current?.PushChild(new ReadoutScreen(readout));
        }

        public override string Key => "mod.readout";
        public override bool IsActive() => false;

        public override void Build(GraphBuilder b)
        {
            b.PushContext(_readout.Label, Strings.RoleList);
            foreach (string part in _readout.Order)
            {
                string p = part;
                b.AddItem(ControlId.Structural("part:" + p), new NodeVtable
                {
                    Announcements = new[]
                    {
                        GameNodes.LabelPart(() => Readout.PartLabel(p)),
                        new NodeAnnouncement(() => State(p), kind: AnnouncementKinds.Value),
                    },
                    SearchText = () => Readout.PartLabel(p),
                    OnActivate = () => PushChild(new PartScreen(_readout, p)),
                    OnAdjust = (sign, large) =>
                    {
                        _readout.Move(p, sign);
                        Core.Speech.Say(Place(p), interrupt: true);
                    },
                });
            }
            b.AddItem(ControlId.Structural("part:reset"), GameNodes.Button(() => Strings.Get("readout.reset"), () =>
            {
                _readout.Reset();
                Core.Speech.Say(Strings.Get("readout.reset_done"), interrupt: true);
            }));
            b.PopContext();
        }

        private string State(string part)
        {
            var states = new List<string> { Strings.Get(_readout.Speaks(part) ? "part.spoken" : _readout.Buffers(part) ? "part.buffer_only" : "part.hidden") };
            if (_readout.Speaks(part) && !_readout.Buffers(part)) states.Add(Strings.Get("part.not_in_buffer"));
            if (_readout.IsShort(part)) states.Add(Strings.Get("part.short"));
            return string.Join(", ", states);
        }

        // Where a part moved to: after the one it now follows.
        private string Place(string part)
        {
            var order = _readout.Order.ToList();
            int at = order.IndexOf(part);
            return at <= 0 ? Strings.Get("part.first") : Strings.F("part.after", Readout.PartLabel(order[at - 1]));
        }

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ => ParentScreen?.RemoveChild(this));
        }
    }

    /// <summary>One part's settings: spoken, in the buffer, in short, and its place.</summary>
    internal sealed class PartScreen : Screen
    {
        private readonly Readout _readout;
        private readonly string _part;

        public PartScreen(Readout readout, string part)
        {
            _readout = readout;
            _part = part;
        }

        public override string Key => "mod.part";
        public override bool IsActive() => false;

        public override void Build(GraphBuilder b)
        {
            b.PushContext(Readout.PartLabel(_part), Strings.RoleList);
            b.AddItem(ControlId.Structural("part:speak"), ModSettingsScreen.Toggle(() => Strings.Get("part.speak"), () => _readout.Speaks(_part), v => _readout.SetSpeaks(_part, v)));
            b.AddItem(ControlId.Structural("part:buffer"), ModSettingsScreen.Toggle(() => Strings.Get("part.buffer"), () => _readout.Buffers(_part), v => _readout.SetBuffers(_part, v)));
            if (_readout.CanShorten(_part))
                b.AddItem(ControlId.Structural("part:short"), ModSettingsScreen.Toggle(() => Strings.Get("part.shorten"), () => _readout.IsShort(_part), v => _readout.SetShort(_part, v)));
            b.AddItem(ControlId.Structural("part:earlier"), GameNodes.Button(() => Strings.Get("part.earlier"), () => Move(-1)));
            b.AddItem(ControlId.Structural("part:later"), GameNodes.Button(() => Strings.Get("part.later"), () => Move(1)));
            b.PopContext();
        }

        private void Move(int by)
        {
            _readout.Move(_part, by);
            var order = _readout.Order.ToList();
            int at = order.IndexOf(_part);
            Core.Speech.Say(at <= 0 ? Strings.Get("part.first") : Strings.F("part.after", Readout.PartLabel(order[at - 1])), interrupt: true);
        }

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ => ParentScreen?.RemoveChild(this));
        }
    }
}
