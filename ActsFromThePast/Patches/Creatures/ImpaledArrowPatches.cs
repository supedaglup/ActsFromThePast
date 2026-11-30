using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace ActsFromThePast.Patches.Creatures;

/// <summary>
/// The Fool's "Impaled" arrows on Acts From The Past enemies.
///
/// Base game enemies have two special slots in their skeleton (ARROW_HIT_FRONT / ARROW_HIT_BACK), and the arrow
/// rides on those so it moves with the animation. The Slay the Spire 1 skeletons don't have them, so the game used
/// to stick the arrow at the enemy's centre point, where it floated still while the body moved.
///
/// After the game places the arrow, we move it to the centre of what the skeleton draws, find the skeleton bone
/// closest to that point and pin the arrow to that bone with a SpineBoneNode, keeping its exact position and angle. From then on it follows that
/// part of the body (bobbing, attacking, getting hit). The game's own "pull the arrow out" code already works with
/// the nodes we store, so retrieving the arrow and cleaning up behave like the base game.
///
/// Size: the base game draws every arrow at the same size. Many Slay the Spire 1 enemies are much smaller than
/// Slay the Spire 2 ones (lice, small slimes, gremlins...), so on those the arrow is shrunk to match the enemy's
/// hitbox, down to 60% for the tiniest ones. Normal and big enemies keep the full-size arrow.
/// </summary>
[HarmonyPatch(typeof(NImpaledArrowVfx), nameof(NImpaledArrowVfx._Ready))]
public static class ImpaledArrowFollowBonePatch
{
    /// <summary>Hitbox size (square root of width x height) at and above which the arrow is full size.</summary>
    private const float FullSizeHitbox = 220f;

    private const float MinArrowScale = 0.6f;

    public static void Postfix(
        NImpaledArrowVfx __instance,
        Creature ____creature,
        Node2D ____frontArrowVisual,
        Node2D ____backArrowVisual,
        ref Node2D ____frontSlotNode,
        ref Node2D ____backSlotNode)
    {
        try
        {
            if (____creature?.Monster == null) return;
            if (____creature.Monster.GetType().Assembly != typeof(ImpaledArrowFollowBonePatch).Assembly) return;
            if (____frontArrowVisual == null || ____backArrowVisual == null) return;
            if (____frontSlotNode != null) return; // the game already pinned it to a skeleton (shouldn't happen for ours)

            var creatureNode = NCombatRoom.Instance?.GetCreatureNode(____creature);
            if (creatureNode == null) return;
            var visuals = creatureNode.Visuals;

            var scale = ArrowScaleFor(visuals);

            if (creatureNode.HasSpineAnimation && !visuals.IsUsingPhobiaModeBody && visuals.Body != null)
            {
                var body = visuals.Body;

                // Aim for the middle of what the skeleton actually draws. The game uses the creature's CenterPos
                // marker, which on many Slay the Spire 1 enemies sits off to the side of the body.
                var target = SkeletonCenter(body);
                if (target is { } centre)
                {
                    var shift = centre - __instance.GlobalPosition;
                    ____frontArrowVisual.GlobalPosition += shift;
                    ____backArrowVisual.GlobalPosition += shift;
                }

                var boneName = FindClosestVisibleBone(body, target ?? ____frontArrowVisual.GlobalPosition);
                var front = boneName != null ? CreateBoneFollower(body, boneName, "AftpArrowFront") : null;
                if (front != null)
                {
                    // Front half: rides on the bone, drawn on top of the enemy.
                    ____frontArrowVisual.Reparent(front, true);

                    // Back half: it has to be drawn BEHIND the enemy. Children of the Spine sprite are always drawn
                    // over its body parts (ShowBehindParent has no effect there), so the back half lives in the
                    // creature's visuals root instead, placed before the body and marked "behind parent" (the same
                    // place the base game puts it for enemies without arrow slots). A RemoteTransform2D on the bone
                    // copies the bone's movement onto it every frame.
                    var back = new Node2D { Name = "AftpArrowBack", ShowBehindParent = true };
                    visuals.AddChild(back);
                    if (body.GetParent() == visuals) visuals.MoveChild(back, body.GetIndex());
                    back.GlobalTransform = front.GlobalTransform;
                    ____backArrowVisual.Reparent(back, true);

                    var follow = new RemoteTransform2D
                    {
                        Name = "AftpArrowBackFollow",
                        UseGlobalCoordinates = true,
                        UpdatePosition = true,
                        UpdateRotation = true,
                        UpdateScale = true,
                    };
                    front.AddChild(follow);
                    follow.RemotePath = follow.GetPathTo(back);

                    ____frontSlotNode = front;
                    ____backSlotNode = back;
                }
            }

            if (scale < 0.999f)
            {
                ____frontArrowVisual.Scale *= scale;
                ____backArrowVisual.Scale *= scale;
            }
        }
        catch (Exception e)
        {
            Log.Warn($"[ActsFromThePast] Could not pin the impaled arrow to the skeleton: {e.Message}");
        }
    }

    private static float ArrowScaleFor(NCreatureVisuals visuals)
    {
        var bounds = visuals.GetNodeOrNull<Control>("%Bounds");
        if (bounds == null) return 1f;
        var size = bounds.Size;
        if (size.X <= 0 || size.Y <= 0) return 1f;
        var typical = Mathf.Sqrt(size.X * size.Y);
        return Mathf.Clamp(typical / FullSizeHitbox, MinArrowScale, 1f);
    }

    /// <summary>Centre of the skeleton's drawn area (its current pose), in global coordinates.</summary>
    private static Vector2? SkeletonCenter(Node2D body)
    {
        var skeleton = body.Call("get_skeleton").AsGodotObject();
        if (skeleton == null) return null;
        var bounds = skeleton.Call("get_bounds").AsRect2();
        if (bounds.Size.X <= 1f || bounds.Size.Y <= 1f) return null;
        return body.ToGlobal(bounds.GetCenter());
    }

    /// <summary>
    /// The bone nearest to <paramref name="globalPoint"/> among bones that currently show something (a slot with an
    /// attachment that isn't fully transparent), so the arrow sticks to a visible body part.
    /// </summary>
    private static string? FindClosestVisibleBone(Node2D body, Vector2 globalPoint)
    {
        var skeleton = body.Call("get_skeleton").AsGodotObject();
        if (skeleton == null) return null;

        var candidates = new HashSet<string>();
        foreach (var slotVariant in skeleton.Call("get_slots").AsGodotArray())
        {
            var slot = slotVariant.AsGodotObject();
            if (slot == null) continue;
            if (slot.Call("get_attachment").AsGodotObject() == null) continue;
            if (slot.Call("get_color").AsColor().A < 0.05f) continue;

            var bone = slot.Call("get_bone").AsGodotObject();
            var data = bone?.Call("get_data").AsGodotObject();
            var name = data?.Call("get_bone_name").AsString();
            if (!string.IsNullOrEmpty(name)) candidates.Add(name);
        }

        string? best = null;
        var bestDistance = float.MaxValue;
        foreach (var name in candidates)
        {
            var transform = body.Call("get_global_bone_transform", name).AsTransform2D();
            // Skip bones squashed to nothing (some animations hide parts that way).
            if (Mathf.Abs(transform.X.Cross(transform.Y)) < 1e-4f) continue;

            var distance = transform.Origin.DistanceSquaredTo(globalPoint);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = name;
            }
        }

        return best;
    }

    private static Node2D? CreateBoneFollower(Node2D body, string boneName, string nodeName)
    {
        var node = ClassDB.Instantiate("SpineBoneNode").AsGodotObject() as Node2D;
        if (node == null) return null;

        node.Name = nodeName;
        body.AddChild(node);
        node.Set("bone_name", boneName);
        node.Set("bone_mode", 0); // follow the bone

        // Put it on the bone right away (it would otherwise only move there on the next frame), so the arrow keeps
        // the exact spot and angle it was given when we move it under this node.
        node.GlobalTransform = body.Call("get_global_bone_transform", boneName).AsTransform2D();
        return node;
    }
}
