using System;
using System.Numerics;

namespace Glasswork.Surfaces;

public sealed partial class Surface
{
    private const int InitialFlights = 4;
    private const float InvisibleGhost = 1f / 510f;

    private MatchFlight[] flights = new MatchFlight[InitialFlights];
    private DeferredFlight[] deferredFlights = new DeferredFlight[InitialFlights];
    private int flightCount;
    private int deferredCount;
    private bool reverseFlights;

    /// <summary>The <see cref="BoxStyle.Match"/> key for <paramref name="name"/>: the hash <see cref="Key(ReadOnlySpan{char}, int, string)"/> uses, the same on every screen and every run, and never 0, which means no key.</summary>
    public static ulong MatchKey(ReadOnlySpan<char> name)
    {
        var key = NodeKeys.Hash(name);
        return key == 0UL ? 1UL : key;
    }

    // A navigation stack that turns back mid-transition keeps both screens declared, so no node is first declared to
    // carry the element back; at the next End the hidden partner of each running flight takes it instead.
    internal void ReverseFlights() => reverseFlights = true;

    // Pairs the nodes first declared this frame with a partner of the same key: one that stopped being declared this
    // frame first, then one exiting with its frozen paint, then one still declared and painted last frame; the first
    // entering node with a key takes it, and a key pairs once a frame. Runs before the sweep, while the last display
    // list and its chars are still there to freeze.
    private void PairMatches()
    {
        var entering = false;
        for (var node = 1; node < nodeCount; node++)
        {
            ref var state = ref slots[nodeSlots[node]];
            state.Match = styles[node].Match;
            entering |= state.Match != 0UL && state.Has(SlotFlags.Created);
        }

        if (reverseFlights)
        {
            reverseFlights = false;
            Reverse();
        }

        if (!entering)
        {
            return;
        }

        for (var node = 1; node < nodeCount; node++)
        {
            var slot = nodeSlots[node];
            var key = slots[slot].Match;
            if (key == 0UL || !slots[slot].Has(SlotFlags.Created) || PairedThisFrame(key))
            {
                continue;
            }

            var partner = FindPartner(key, slot);
            if (partner >= 0)
            {
                StartFlight(node, partner);
            }
        }
    }

    private int FindPartner(ulong key, int self)
    {
        var stopped = -1;
        var exiting = -1;
        var declared = -1;
        var highWater = slots.HighWater;
        for (var slot = 0; slot < highWater; slot++)
        {
            if (slot == self || !slots.IsLive(slot))
            {
                continue;
            }

            ref var state = ref slots[slot];
            if (state.Match != key || state.Kind == NodeKind.Value)
            {
                continue;
            }

            if (state.Has(SlotFlags.Exiting))
            {
                exiting = exiting < 0 && state.FrozenOpCount > 0 ? slot : exiting;
                continue;
            }

            if (state.LastOpCount == 0 || state.Has(SlotFlags.Created) || state.Has(SlotFlags.Matched))
            {
                continue;
            }

            if (state.DeclaredFrame != stamp)
            {
                stopped = stopped < 0 ? slot : stopped;
            }
            else if (declared < 0)
            {
                declared = slot;
            }
        }

        return stopped >= 0 ? stopped : exiting >= 0 ? exiting : declared;
    }

    private bool PairedThisFrame(ulong key)
    {
        for (var index = 0; index < flightCount; index++)
        {
            if (flights[index].Key == key && flights[index].StartedFrame == stamp)
            {
                return true;
            }
        }

        return false;
    }

    private void StartFlight(int node, int partnerSlot)
    {
        var slot = nodeSlots[node];
        var flight = default(MatchFlight);
        flight.Key = slots[slot].Match;
        flight.Owner = slots[slot].Key;
        flight.Slot = slot;
        flight.StartedFrame = stamp;
        flight.InPlace = Look.ReduceMotion;
        flight.Progress = new SpringValue(0f, Look.Spring);
        ref var partner = ref slots[partnerSlot];
        flight.FromRadius = partner.LastRadius;
        flight.FromOpacity = partner.LastOpacity;
        flight.GhostClip = partner.LastClip;
        flight.GhostOpacity = 1f;
        if (partner.Has(SlotFlags.Exiting))
        {
            StartFromExit(ref flight, in partner);
            flight.GhostOpStart = partner.FrozenOpStart;
            flight.GhostOpCount = partner.FrozenOpCount;
            flight.GhostCharStart = partner.FrozenCharStart;
            flight.GhostCharCount = partner.FrozenCharCount;
            partner.FrozenOpCount = 0;
            partner.FrozenCharCount = 0;
            slots.Release(partnerSlot);
        }
        else
        {
            flight.From = partner.LastRect;
            flight.GhostRect = partner.LastRect;
            frozen.Freeze(new ReadOnlySpan<DrawOp>(ops, partner.LastOpStart, partner.LastOpCount), new ReadOnlySpan<char>(previousChars, 0, previousCharCount),
                out flight.GhostOpStart, out flight.GhostCharStart);
            flight.GhostOpCount = partner.LastOpCount;
            flight.GhostCharCount = frozen.CharCount - flight.GhostCharStart;
            if (partner.DeclaredFrame == stamp)
            {
                flight.Source = partner.Key;
            }
            else
            {
                partner.Flags |= SlotFlags.Matched;
            }
        }

        slots[slot].Flags |= SlotFlags.Flying;
        if (flightCount == flights.Length)
        {
            Array.Resize(ref flights, flights.Length * 2);
        }

        flights[flightCount++] = flight;
    }

    // An exiting partner hands over its frozen paint where its own exit has taken it: the rect its exit scale and
    // slide show now, and the share of its paint its fade shows now, so the flight picks it up without a jump.
    private void StartFromExit(ref MatchFlight flight, in SlotState partner)
    {
        var eased = TransitionMath.Progress(partner.TransitionTime * partner.TransitionSeconds, partner.TransitionSeconds);
        var exitScale = TransitionMath.Scale(partner.Transition, eased, false);
        var exitOffset = TransitionMath.Offset(partner.Transition, eased, false, partner.FrozenRect.Size, SlideDistance * Scale);
        var shown = partner.BakedOpacity > 0f ? TransitionMath.Opacity(partner.Transition, eased, false) / partner.BakedOpacity : 0f;
        flight.From = new Rect(Retransform(partner.FrozenRect.Min, in partner, exitScale, exitOffset), Retransform(partner.FrozenRect.Max, in partner, exitScale, exitOffset));
        flight.GhostRect = partner.FrozenRect;
        flight.GhostOpacity = shown;
        flight.FromOpacity = partner.LastOpacity * shown;
    }

    private void Reverse()
    {
        for (var index = flightCount - 1; index >= 0; index--)
        {
            var source = flights[index].Source;
            var owner = flights[index].Slot;
            if (source == 0UL || !IsDeclared(in flights[index]) || slots[owner].LastOpCount == 0)
            {
                continue;
            }

            var sourceNode = NodeOf(source);
            if (sourceNode < 0)
            {
                continue;
            }

            EndFlight(index);
            StartFlight(sourceNode, owner);
        }
    }

    // Runs after the sweep: a flight whose node went away ends, the others advance, and one that has landed ends.
    private void AdvanceFlights()
    {
        for (var index = flightCount - 1; index >= 0; index--)
        {
            ref var flight = ref flights[index];
            if (!IsDeclared(in flight))
            {
                EndFlight(index);
                continue;
            }

            if (flight.StartedFrame == stamp)
            {
                continue;
            }

            flight.Progress.Retarget(1f, Look.Spring);
            flight.Progress.Advance(DeltaSeconds);
            if (flight.Progress.IsSettled)
            {
                EndFlight(index);
            }
        }
    }

    private void EndFlight(int index)
    {
        ref var flight = ref flights[index];
        if (IsAlive(in flight))
        {
            slots[flight.Slot].Flags &= ~SlotFlags.Flying;
        }

        var opStart = flight.GhostOpStart;
        var opLength = flight.GhostOpCount;
        var charStart = flight.GhostCharStart;
        var charLength = flight.GhostCharCount;
        flight.GhostOpCount = 0;
        flight.GhostCharCount = 0;
        if (opLength > 0 || charLength > 0)
        {
            ReleaseArena(opStart, opLength, charStart, charLength);
        }

        flights[index] = flights[--flightCount];
        flights[flightCount] = default;
    }

    private bool IsAlive(in MatchFlight flight) => slots.IsLive(flight.Slot) && slots[flight.Slot].Key == flight.Owner;

    private bool IsDeclared(in MatchFlight flight) => IsAlive(in flight) && slots[flight.Slot].DeclaredFrame == stamp;

    private int FlightOf(int slot)
    {
        for (var index = 0; index < flightCount; index++)
        {
            if (flights[index].Slot == slot && IsAlive(in flights[index]))
            {
                return index;
            }
        }

        return -1;
    }

    // Inside the motion pass, after a node's rect and transform: a flying node takes the interpolated rect and carries
    // its children with a uniform scale that fits its own laid-out rect into it, a flying node's children fade in, and
    // a partner still declared while its element flies is hidden.
    private void ResolveMatch(int node, int parentNode, ref SlotState state)
    {
        if (flightCount > 0 && slots[nodeSlots[parentNode]].Has(SlotFlags.Flying))
        {
            FadeContent(node, parentNode);
        }

        if (flightCount > 0 && state.Has(SlotFlags.Flying))
        {
            Fly(node);
        }

        state.LastOpacity = transforms[node].Opacity;
        if (flightCount > 0 && IsHiddenSource(nodeKeys[node]))
        {
            transforms[node] = Faded(transforms[node], 0f);
        }
    }

    private void FadeContent(int node, int parentNode)
    {
        var index = FlightOf(nodeSlots[parentNode]);
        if (index < 0 || flights[index].InPlace)
        {
            return;
        }

        transforms[node] = Faded(transforms[node], flights[index].Progress.Current);
    }

    private void Fly(int node)
    {
        var index = FlightOf(nodeSlots[node]);
        if (index < 0)
        {
            return;
        }

        ref var flight = ref flights[index];
        var progress = flight.Progress.Current;
        var normal = transforms[node];
        if (flight.InPlace)
        {
            transforms[node] = Faded(normal, progress);
            return;
        }

        var target = normal.Apply(animatedRects[node]);
        var current = new Rect(Vector2.Lerp(flight.From.Min, target.Min, progress), Vector2.Lerp(flight.From.Max, target.Max, progress));
        var fit = MathF.Min(Ratio(current.Width, target.Width), Ratio(current.Height, target.Height));
        var moved = normal.Then(fit, target.Center, current.Center - target.Center, 1f);
        transforms[node] = new NodeTransform(moved.Scale, moved.Translate, Easing.Lerp(flight.FromOpacity, normal.Opacity, progress));
        finalRects[node] = Snap(current);
    }

    private bool IsHiddenSource(ulong key)
    {
        for (var index = 0; index < flightCount; index++)
        {
            if (flights[index].Source == key)
            {
                return true;
            }
        }

        return false;
    }

    private Corners FlightRadius(int node, Corners own)
    {
        if (flightCount == 0 || !slots[nodeSlots[node]].Has(SlotFlags.Flying))
        {
            return own;
        }

        var index = FlightOf(nodeSlots[node]);
        if (index < 0 || flights[index].InPlace)
        {
            return own;
        }

        var from = flights[index].FromRadius;
        var progress = flights[index].Progress.Current;
        return new Corners(
            Easing.Lerp(from.TopLeft, own.TopLeft, progress),
            Easing.Lerp(from.TopRight, own.TopRight, progress),
            Easing.Lerp(from.BottomRight, own.BottomRight, progress),
            Easing.Lerp(from.BottomLeft, own.BottomLeft, progress));
    }

    // A flying node paints over everything else, after the tree, so no clip of its own ancestors cuts its path; one
    // with an embedded widget inside keeps its place in the paint order (the embed's marker must stay in declaration
    // order) and flies under its ancestors' clips, and a cross-fade in place needs no escape.
    private void EmitChild(int child, int siblingIndex)
    {
        var index = flightCount > 0 && slots[nodeSlots[child]].Has(SlotFlags.Flying) ? FlightOf(nodeSlots[child]) : -1;
        if (index < 0)
        {
            EmitNode(child, siblingIndex);
            return;
        }

        if (flights[index].InPlace || HoldsEmbed(child))
        {
            EmitNode(child, siblingIndex);
            EmitMatchGhost(index, finalRects[child]);
            return;
        }

        if (deferredCount == deferredFlights.Length)
        {
            Array.Resize(ref deferredFlights, deferredFlights.Length * 2);
        }

        deferredFlights[deferredCount++] = new DeferredFlight(child, siblingIndex, index);
    }

    private void EmitFlights()
    {
        for (var index = 0; index < deferredCount; index++)
        {
            var deferred = deferredFlights[index];
            EmitNode(deferred.Node, deferred.SiblingIndex);
            EmitMatchGhost(deferred.Flight, finalRects[deferred.Node]);
        }

        deferredCount = 0;
    }

    private bool HoldsEmbed(int node)
    {
        for (var other = node; other < nodeCount && IsAncestorOrSelf(node, other); other++)
        {
            if (kinds[other] == NodeKind.Embed)
            {
                return true;
            }
        }

        return false;
    }

    // The partner's frozen paint follows the flying rect, stretched from its own frozen rect, and fades out as the
    // flight lands; text and icons scale by the smaller stretch, so a label never rewraps on the way.
    private void EmitMatchGhost(int index, Rect target)
    {
        ref var flight = ref flights[index];
        var alpha = (1f - flight.Progress.Current) * flight.GhostOpacity;
        if (alpha <= InvisibleGhost || flight.GhostOpCount == 0)
        {
            return;
        }

        var from = flight.GhostRect;
        var to = flight.InPlace ? from : target;
        var stretch = new Vector2(Ratio(to.Width, from.Width), Ratio(to.Height, from.Height));
        var uniform = MathF.Min(stretch.X, stretch.Y);
        if (flight.InPlace)
        {
            PushClip(flight.GhostClip, Corners.Zero, Look.CornerStyle);
        }

        var source = frozen.Ops(flight.GhostOpStart, flight.GhostOpCount);
        for (var opIndex = 0; opIndex < source.Length; opIndex++)
        {
            var op = source[opIndex];
            if (op.Kind == DrawOpKind.EmbedSlot)
            {
                continue;
            }

            op.Rect = new Rect(to.Min + (op.Rect.Min - from.Min) * stretch, to.Min + (op.Rect.Max - from.Min) * stretch);
            op.Radius = op.Radius.Scaled(uniform);
            op.Offset *= uniform;
            op.Color = op.Color.MultiplyAlpha(alpha);
            if (op.Kind is DrawOpKind.Text or DrawOpKind.Icon)
            {
                op.TextStart = AppendChars(frozen.Chars(op.TextStart, op.TextLength));
                op.Scale = (op.Scale > 0f ? op.Scale : 1f) * uniform;
            }
            else
            {
                op.Thickness *= uniform;
            }

            Append(in op);
        }

        if (flight.InPlace)
        {
            PopClip();
        }
    }

    // Releases a block of the frozen arena and moves every later block's start down, the exiting copies' and the
    // flights' ghosts alike, since the arena compacts.
    private void ReleaseArena(int opStart, int opLength, int charStart, int charLength)
    {
        frozen.Release(opStart, opLength, charStart, charLength);
        var highWater = slots.HighWater;
        for (var other = 0; other < highWater; other++)
        {
            if (!slots.IsLive(other))
            {
                continue;
            }

            ref var otherState = ref slots[other];
            if (!otherState.Has(SlotFlags.Exiting) || otherState.FrozenOpCount == 0)
            {
                continue;
            }

            if (otherState.FrozenOpStart > opStart)
            {
                otherState.FrozenOpStart -= opLength;
            }

            if (otherState.FrozenCharStart > charStart)
            {
                otherState.FrozenCharStart -= charLength;
            }
        }

        for (var index = 0; index < flightCount; index++)
        {
            ref var flight = ref flights[index];
            if (flight.GhostOpCount > 0 && flight.GhostOpStart > opStart)
            {
                flight.GhostOpStart -= opLength;
            }

            if (flight.GhostCharCount > 0 && flight.GhostCharStart > charStart)
            {
                flight.GhostCharStart -= charLength;
            }
        }
    }

    // A matched node that stopped inside an ancestor now starting its exit is blanked in that ancestor's frozen copy,
    // since its paint flies with the flight instead.
    private void HideMatchedInside(in SlotState exiting)
    {
        var start = exiting.LastOpStart;
        var end = start + exiting.LastOpCount;
        var highWater = slots.HighWater;
        for (var slot = 0; slot < highWater; slot++)
        {
            if (!slots.IsLive(slot) || !slots[slot].Has(SlotFlags.Matched))
            {
                continue;
            }

            ref readonly var matched = ref slots[slot];
            if (matched.LastOpStart >= start && matched.LastOpStart + matched.LastOpCount <= end)
            {
                frozen.Hide(exiting.FrozenOpStart + matched.LastOpStart - start, matched.LastOpCount);
            }
        }
    }

    private static NodeTransform Faded(NodeTransform transform, float factor) => new(transform.Scale, transform.Translate, transform.Opacity * factor);

    private static float Ratio(float numerator, float denominator) => denominator > 0f ? numerator / denominator : 1f;

    private struct MatchFlight
    {
        public ulong Key;
        public ulong Owner;
        public ulong Source;
        public int Slot;
        public int StartedFrame;
        public bool InPlace;
        public SpringValue Progress;
        public Rect From;
        public Corners FromRadius;
        public float FromOpacity;
        public Rect GhostRect;
        public Rect GhostClip;
        public float GhostOpacity;
        public int GhostOpStart;
        public int GhostOpCount;
        public int GhostCharStart;
        public int GhostCharCount;
    }

    private readonly record struct DeferredFlight(int Node, int SiblingIndex, int Flight);
}
