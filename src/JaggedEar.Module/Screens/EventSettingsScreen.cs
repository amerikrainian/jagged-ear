using System;
using System.Collections.Generic;
using JaggedEar.Core.Events;
using JaggedEar.Core.Graph;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using JaggedEar.Module.UI;
using Screen = JaggedEar.Core.Screens.Screen;

namespace JaggedEar.Module.Screens
{
    /// <summary>
    /// The mod menu's Event announcements: the event kinds by group (Turn, Invaders,
    /// Spirits, Island, Other), each group opening its kinds (<see cref="EventGroupScreen"/>), each kind its settings
    /// (<see cref="EventKindScreen"/>). The settings are the kinds' own, in the host's store, read live
    /// by every event.
    /// </summary>
    public sealed class EventSettingsScreen : Screen
    {
        public override string Key => "mod.events";
        public override bool IsActive() => false; // only ever a child of the mod menu

        public override void Build(GraphBuilder b)
        {
            b.PushContext(Strings.EventSettings, Strings.RoleList);
            foreach (EventGroup group in Enum.GetValues(typeof(EventGroup)))
            {
                var g = group;
                bool any = false;
                foreach (var kind in EventKinds.All)
                    if (kind.Group == g) any = true;
                if (!any) continue;
                b.AddItem(ControlId.Structural("events:" + g), GameNodes.Button(() => Strings.EventGroup(g.ToString()),
                    () => PushChild(new EventGroupScreen(g))));
            }
            b.PopContext();
        }

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ => ParentScreen?.RemoveChild(this));
        }
    }

    /// <summary>One group's event kinds, in the order the mod declares them; Enter opens a kind's
    /// settings.</summary>
    public sealed class EventGroupScreen : Screen
    {
        private readonly EventGroup _group;

        public EventGroupScreen(EventGroup group) => _group = group;

        public override string Key => "mod.eventgroup";
        public override bool IsActive() => false; // only ever a child of Event announcements

        public override void Build(GraphBuilder b)
        {
            b.PushContext(Strings.EventGroup(_group.ToString()), Strings.RoleList);
            foreach (var kind in EventKinds.All)
            {
                if (kind.Group != _group) continue;
                var k = kind;
                b.AddItem(ControlId.Structural("eventkind:" + k.Key), GameNodes.Button(() => k.Label, () => PushChild(new EventKindScreen(k))));
            }
            b.PopContext();
        }

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ => ParentScreen?.RemoveChild(this));
        }
    }

    /// <summary>One kind's settings: whether it is spoken, whether it goes to the log.</summary>
    public sealed class EventKindScreen : Screen
    {
        private readonly EventKind _kind;

        public EventKindScreen(EventKind kind) => _kind = kind;

        public override string Key => "mod.eventkind";
        public override bool IsActive() => false; // only ever a child of a group

        public override void Build(GraphBuilder b)
        {
            var store = ModuleMain.Host?.Settings.Store;
            if (store == null) return;
            b.PushContext(_kind.Label, Strings.RoleList);
            b.AddItem(ControlId.Structural("eventkind:announce"), ModSettingsScreen.Toggle(() => Strings.EventAnnounce,
                () => _kind.Announces(store), v => store.SetBool(_kind.AnnounceKey, v)));
            b.AddItem(ControlId.Structural("eventkind:buffer"), ModSettingsScreen.Toggle(() => Strings.EventBuffer,
                () => _kind.Buffers(store), v => store.SetBool(_kind.BufferKey, v)));
            b.PopContext();
        }

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ => ParentScreen?.RemoveChild(this));
        }
    }
}
