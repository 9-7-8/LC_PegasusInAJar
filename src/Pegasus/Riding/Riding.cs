using System.Collections.Generic;
using System.Linq;
using GameNetcodeStuff;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PegasusMod
{
    /// <summary>Riding, on the rider's own game. The player isn't put in one of the game's seated animations: that would
    /// stop giants grabbing them, and stop them using items or scanning. Only their walking is turned off, and they're
    /// kept on the pegasus's back.</summary>
    internal static class Riding
    {
        internal struct Keys { public Vector2 Move; public bool Up, Down; public float Look; }
#if DEBUG
        internal static System.Func<Keys> Pretend; // the self-test's keys
#endif
        static bool placing;                       // we're putting the player down ourselves

        /// <summary>How fast a player runs when they aren't carrying anything (m/s): their own speed times the game's running multiplier.</summary>
        internal static float RunSpeed(PlayerControllerB p) => (p != null ? p.movementSpeed : 4.6f) * 2.25f * Plugin.C.Speed.Value;

        /// <summary>The same, slowed by what they're carrying and what's in its bags (see Cargo.Extra). The game's carryWeight is 1 with nothing and 2 at 105 lb.</summary>
        internal static float TopSpeed(PlayerControllerB p, float bags) => RunSpeed(p) / (1f + Plugin.C.WeightEffect.Value * (Mathf.Max(0f, p.carryWeight - 1f) + bags));

        internal static bool Busy(PlayerControllerB p) => p.isTypingChat || p.inTerminalMenu || p.quickMenuManager != null && p.quickMenuManager.isMenuOpen;

        static Keys Read(PlayerControllerB p)
        {
#if DEBUG
            if (Pretend != null) return Pretend();
#endif
            var k = new Keys { Look = p.gameplayCamera.transform.eulerAngles.y };
            if (Busy(p)) return k;
            var a = IngamePlayerSettings.Instance.playerInput.actions;
            k.Move = a.FindAction("Move").ReadValue<Vector2>();
            k.Up = a.FindAction("Jump").IsPressed();
            k.Down = a.FindAction("Crouch").IsPressed();
            return k;
        }

        internal static void Steer(Pegasus p, float dt)
        {
            var player = p.RiderPlayer;
            var c = Plugin.C;
            var k = Read(player);
            float top = TopSpeed(player, Cargo.Extra(p)), full = Mathf.Max(0.1f, RunSpeed(player));
            float faster = full / c.StartTime.Value, slower = full / (p.Air ? c.AirStop.Value : c.GroundStop.Value);

            var want = Vector3.zero;
            if (k.Move.sqrMagnitude > 0.04f)
            {
                // It turns its body towards where you're pushing, then goes the way it's facing. Its momentum takes a while to follow.
                float way = k.Look + Mathf.Atan2(k.Move.x, k.Move.y) * Mathf.Rad2Deg;
                bool turned = p.Turn(Mathf.MoveTowardsAngle(p.Yaw, way, (p.Air ? c.AirTurn.Value : c.GroundTurn.Value) * dt));
                float off = Mathf.Abs(Mathf.DeltaAngle(p.Yaw, way));
                float go = off < 60f ? 1f : Mathf.Lerp(1f, 0.25f, (off - 60f) / 120f); // slower while turning right round
                want = Quaternion.Euler(0f, p.Yaw, 0f) * Vector3.forward * (top * go * Mathf.Clamp01(k.Move.magnitude));
                // No room to turn: it steps sideways or backwards out of there instead
                if (!turned && off > 30f) want = Quaternion.Euler(0f, way, 0f) * Vector3.forward * Mathf.Min(1.5f, top);
            }
            bool down = p.Stamina <= 0f || p.Dying || p.Data != null && p.Data.Food <= 0f;
            if (p.Air)
            {
                if (down) want.y = -4f;             // too tired, hungry or hurt: it glides down, and can still be steered
                else if (k.Up != k.Down) want.y = (k.Up ? 1f : -1f) * top * c.Climb.Value;
            }
            else if (k.Up && !down && p.Stamina > 0.1f) p.TakeOff(4f);
            p.Drive(want, faster, slower, dt);
        }

        internal static void On(Pegasus p)
        {
            var player = p.RiderPlayer;
            if (player.isCrouching) player.Crouch(false);
            player.disableMoveInput = true;
        }

        /// <summary>Off the pegasus. "down" puts the player beside it, unless something else has already moved or grabbed them.</summary>
        internal static void Off(Pegasus p, bool down)
        {
            var player = Pegasus.Local;
            if (player == null) return;
            player.disableMoveInput = false;
            player.fallValue = 0f; player.fallValueUncapped = 0f;
            if (!down) CoronerSupport.LeftInTheAir(p);
            if (!down && p != null && p.Thrown) Throw.Begin(p.Deadly);
            if (!down || player.isPlayerDead || player.inAnimationWithEnemy != null || player.isInsideFactory) return;
            if (p == null || Vector3.Distance(player.transform.position, p.transform.position) > 6f) return;
            // nowhere beside it: where it's standing
            Move(player, (Beside(p.transform, player.thisController.slopeLimit, out var at) ? at + Vector3.up * 0.1f : p.transform.position + Vector3.up * 0.2f));
        }

        /// <summary>Somewhere beside the pegasus to get off: its left side if it can, then its right, behind it, in front, then the
        /// corners. Players may slide on ground steeper than their slope limit, so it's the first side that's well under that.
        /// If none are, it's the gentlest.</summary>
        internal static bool Beside(Transform t, float slopeLimit, out Vector3 spot)
        {
            spot = Vector3.zero;
            int solid = StartOfRound.Instance.collidersAndRoomMaskAndDefault;
            float gentlest = float.MaxValue;
            foreach (var side in Sides(t))
            {
                var at = t.position + side;
                if (Physics.Linecast(t.position + Vector3.up * 1.4f, at + Vector3.up * 1.4f, solid, QueryTriggerInteraction.Ignore)) continue;
                if (!Pegasus.Ground(at, 1.2f, 4f, out var hit)) continue;
                at.y = hit.point.y;
                if (Physics.CheckCapsule(at + Vector3.up * 0.7f, at + Vector3.up * 2f, 0.4f, solid, QueryTriggerInteraction.Ignore)) continue;
                float slope = Steepest(at);
                if (slope < gentlest) { gentlest = slope; spot = at; }
                if (slope <= slopeLimit - 10f) return true; // sides are in order, so the first gentle one wins
            }
            return gentlest < float.MaxValue;
        }

        internal static Vector3[] Sides(Transform t) => new[]
        {
            -t.right * 1.7f, t.right * 1.7f, -t.forward * 2.4f, t.forward * 2.4f,
            (-t.right - t.forward).normalized * 2.4f, (t.right - t.forward).normalized * 2.4f, (-t.right + t.forward).normalized * 2.4f, (t.right + t.forward).normalized * 2.4f,
        };

        /// <summary>The steepest ground under someone's feet here, in degrees: the middle and four points around it.</summary>
        internal static float Steepest(Vector3 at)
        {
            float most = 0f;
            foreach (var o in new[] { Vector3.zero, Vector3.forward * 0.35f, Vector3.back * 0.35f, Vector3.left * 0.35f, Vector3.right * 0.35f })
                most = Mathf.Max(most, Pegasus.Ground(at + o, 1.2f, 1.5f, out var hit) ? Vector3.Angle(hit.normal, Vector3.up) : 90f);
            return most;
        }

        // ---------------- how riders look to everyone ----------------
        static readonly Dictionary<PlayerControllerB, Transform[]> legs = new Dictionary<PlayerControllerB, Transform[]>();

        /// <summary>Left thigh, shin and foot, then the right ones. Null if this player's model doesn't have them.</summary>
        internal static Transform[] Legs(PlayerControllerB p)
        {
            if (legs.TryGetValue(p, out var l) && (l == null || l[0] != null)) return l;
            if (legs.Count > 64) legs.Clear(); // from lobbies that have ended
            var all = p.playerBodyAnimator != null ? p.playerBodyAnimator.GetComponentsInChildren<Transform>(true) : new Transform[0];
            l = new[] { "thigh.L", "shin.L", "foot.L", "thigh.R", "shin.R", "foot.R" }.Select(n => all.FirstOrDefault(t => t.name == n)).ToArray();
            if (l.Any(t => t == null))
            {
                string found = string.Join(", ", l.Where(t => t != null).Select(t => t.name));
                Plugin.Log.LogWarning($"Riders won't look like they're sitting, because some of their leg bones weren't found. These were: {found}");
                l = null;
            }
            return legs[p] = l;
        }

        internal const float MostTwist = 75f; // how far their chest and head turn from the way the pegasus faces (degrees)

        /// <summary>A rider's hips, and the bones from there up to their head. The game turns a player's whole body to
        /// where they're looking, but a rider's hips have to face the same way as the pegasus.</summary>
        class Torso
        {
            internal Transform Hips; internal Transform[] Up; // lowest first, with the head last
            internal Quaternion[] Was, Set;                   // how the animation had each one, and how we left it
            internal Pegasus On; internal float Twist;
        }
        static readonly Dictionary<PlayerControllerB, Torso> torsos = new Dictionary<PlayerControllerB, Torso>();

        static Torso TorsoOf(PlayerControllerB p, Transform[] l)
        {
            if (torsos.TryGetValue(p, out var t) && (t == null || t.Hips != null)) return t;
            if (torsos.Count > 64) torsos.Clear();
            t = new Torso { Hips = l[0].parent };
            // Nothing here can move the player's own camera
            if (t.Hips == null || !l[3].IsChildOf(t.Hips) || p.gameplayCamera != null && p.gameplayCamera.transform.IsChildOf(t.Hips))
            {
                Plugin.Log.LogWarning("Riders' bodies will face where they're looking, because this player's hips can't be turned by themselves");
                return torsos[p] = null;
            }
            var up = new List<Transform>();
            for (var b = t.Hips.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "spine.004"); b != null && b != t.Hips; b = b.parent) up.Insert(0, b);
            t.Up = up.ToArray(); t.Was = new Quaternion[up.Count]; t.Set = new Quaternion[up.Count];
            return torsos[p] = t;
        }

        /// <summary>Which way their hips face, flat. It's worked out from where their legs join, so it doesn't depend on how the model's bones are turned.</summary>
        internal static Vector3 HipsFacing(Transform[] l) => Vector3.ProjectOnPlane(Vector3.Cross(l[3].position - l[0].position, Vector3.up), Vector3.up).normalized;

        /// <summary>After the game's animations, sits them facing forwards with their legs around the pegasus, and turns their
        /// chest and head towards where they're looking. It only changes how they look: the game's seated flags stay off (see above).</summary>
        static void Sit(PlayerControllerB player, Pegasus p)
        {
            var l = Legs(player);
            if (l == null) return;
            var ahead = Vector3.ProjectOnPlane(p.Back.forward, Vector3.up).normalized;
            var t = TorsoOf(player, l);
            if (t != null)
            {
                // The animation may not have moved the bones since last time, so nothing here adds to what it did then
                t.Hips.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(HipsFacing(l), ahead, Vector3.up), Vector3.up) * t.Hips.rotation;
                float look = Mathf.DeltaAngle(Quaternion.LookRotation(ahead).eulerAngles.y, player.transform.eulerAngles.y);
                if (t.On != p) { t.On = p; t.Twist = 0f; }
                // Nearly straight behind them, it keeps to the side it's already on, so they don't flick from side to side
                float to = Mathf.Abs(look) > 150f && Mathf.Abs(t.Twist) > 1f ? MostTwist * Mathf.Sign(t.Twist) : Mathf.Clamp(look, -MostTwist, MostTwist);
                t.Twist = Mathf.Lerp(t.Twist, to, 1f - Mathf.Exp(-8f * Time.deltaTime));
                for (int i = 0; i < t.Up.Length; i++)
                {
                    var b = t.Up[i];
                    if (!b.localRotation.Equals(t.Set[i])) t.Was[i] = b.localRotation; // the animation has moved it
                    b.localRotation = t.Was[i];
                    b.rotation = Quaternion.AngleAxis(t.Twist / t.Up.Length, Vector3.up) * b.rotation;
                    t.Set[i] = b.localRotation;
                }
            }
            for (int side = 0; side < 2; side++)
            {
                var outwards = p.Back.right * (side == 0 ? -1f : 1f);
                Point(l[side * 3], l[side * 3 + 1], outwards * 0.62f + p.Back.forward * 0.62f - p.Back.up * 0.48f);
                Point(l[side * 3 + 1], l[side * 3 + 2], outwards * 0.06f - p.Back.forward * 0.28f - p.Back.up);
            }
        }

        /// <summary>Turns this bone so that the next one is this way from it.</summary>
        static void Point(Transform bone, Transform next, Vector3 way) =>
            bone.rotation = Quaternion.FromToRotation(next.position - bone.position, way) * bone.rotation;

        static void Move(PlayerControllerB player, Vector3 to)
        {
            placing = true;
            try { player.TeleportPlayer(to); } finally { placing = false; }
        }

        internal static bool LowEnough(Pegasus p) => !p.Air || Pegasus.Ground(p.transform.position, 0.5f, 3f, out _);

        internal const float LeastFood = 0.02f; // it has to have at least this much to let you on, so it doesn't keep changing its mind
        internal static bool Hungry(Pegasus x) => x.Data != null && !x.Data.Wild && x.Data.Food < LeastFood;

        internal static bool CanMount(PlayerControllerB p, Pegasus x) =>
            x.Known && x.Data != null && !x.Dead && !x.Dying && !Hungry(x) && Time.time >= x.RestUntil && x.Rider < 0 && !p.isPlayerDead && !p.isInsideFactory && (!p.isInHangarShipRoom || x.InShipNow) && p.inAnimationWithEnemy == null && !p.inSpecialInteractAnimation
            && !p.isClimbingLadder && Pegasus.RiddenBy(p) == null && StartOfRound.Instance.shipHasLanded && !StartOfRound.Instance.shipIsLeaving;

        /// <summary>The pegasus this player is looking at from close by, if there's nothing else there to use.</summary>
        internal static Pegasus LookedAt(PlayerControllerB p)
        {
            if (p.hoveringOverTrigger != null || p.cursorTip != null && !string.IsNullOrEmpty(p.cursorTip.text) && p.cursorTip.text != shown) return null;
            var cam = p.gameplayCamera.transform;
            Pegasus best = null; float bestFar = 4.5f;
            foreach (var x in Pegasus.All)
            {
                if (x.Dead) continue;
                // The nearest point of its body to the middle of the view
                var body = x.transform.position + Vector3.up * 1.4f;
                var to = body - cam.position;
                float along = Mathf.Clamp(Vector3.Dot(to, cam.forward), 0f, 4.5f);
                var near = cam.position + cam.forward * along - body;
                if (near.magnitude > 1.5f || to.magnitude >= bestFar) continue;
                if (Physics.Linecast(cam.position, body, StartOfRound.Instance.collidersAndRoomMaskAndDefault, QueryTriggerInteraction.Ignore)) continue;
                best = x; bestFar = to.magnitude;
            }
            return best;
        }
        internal static string Tip => $"Ride : {RideTips.Key("Interact", "E")}";
        internal static string WildTip => $"Jump on : {RideTips.Key("Interact", "E")}";
        static string shown; // the prompt we last showed, so it doesn't count as something else to use

        /// <summary>Everything this player can do with the pegasus they're looking at.</summary>
        static string Prompt(PlayerControllerB p, Pegasus x) => ((CanMount(p, x) ? x.Data.Wild ? WildTip : Tip : "") + Cargo.Tips(p, x)).TrimStart('\n');


        [HarmonyPatch(typeof(PlayerControllerB))]
        internal static class Patches
        {
            static bool Me(PlayerControllerB p) => p != null && p == Pegasus.Local;

            /// <summary>Keeps every rider on their pegasus. This comes before the game places the camera.</summary>
            [HarmonyPrefix, HarmonyPatch("LateUpdate")]
            static void KeepOn(PlayerControllerB __instance)
            {
                if (Pegasus.All.Count == 0) return;
                var p = Pegasus.RiddenBy(__instance);
                if (p == null || __instance.isPlayerDead || __instance.inAnimationWithEnemy != null) return;
                __instance.transform.position = p.SeatAt;
                if (!Me(__instance)) return;
                __instance.fallValue = 0f; __instance.fallValueUncapped = 0f; // riding isn't falling
                __instance.externalForces = Vector3.zero; __instance.externalForceAutoFade = Vector3.zero;
                Physics.SyncTransforms();
            }

            [HarmonyPostfix, HarmonyPatch("LateUpdate")]
            static void SitDown(PlayerControllerB __instance)
            {
                if (Pegasus.All.Count == 0) return;
                var p = Pegasus.RiddenBy(__instance);
                if (p != null && !__instance.isPlayerDead && __instance.inAnimationWithEnemy == null) Sit(__instance, p);
            }

            [HarmonyPrefix, HarmonyPatch("Jump_performed")]
            static bool NoJump(PlayerControllerB __instance) => !Me(__instance) || Pegasus.RiddenBy(__instance) == null;

            [HarmonyPrefix, HarmonyPatch("Crouch_performed")]
            static bool NoCrouch(PlayerControllerB __instance) => !Me(__instance) || Pegasus.RiddenBy(__instance) == null;

            /// <summary>E gets on, or off near the ground.</summary>
            [HarmonyPrefix, HarmonyPatch("Interact_performed")]
            static bool Interact(PlayerControllerB __instance, InputAction.CallbackContext context)
            {
                if (!Me(__instance) || !context.performed || __instance.isPlayerDead || Busy(__instance)) return true;
                var riding = Pegasus.RiddenBy(__instance);
                if (riding != null)
                {
                    if (riding.Break != Breaking.No) { if (Wild.CanBail(riding)) Net.Act("bail", riding.Id); else Hud.Say("It's too high to jump off now"); }
                    else if (LowEnough(riding)) Net.Act("off", riding.Id);
                    else Hud.Say("Land first");
                    return false;
                }
                var x = LookedAt(__instance);
                if (x == null) return true;
                if (!CanMount(__instance, x))
                {
                    if (x.Rider < 0 && Hungry(x)) Hud.Say("It's too hungry to be ridden");
                    else if (x.Rider < 0 && Time.time < x.RestUntil) Hud.Say("Give it a moment to calm down");
                    return true;
                }
                Net.Act("ride", x.Id);
                return false;
            }

            [HarmonyPostfix, HarmonyPatch("SetHoverTipAndCurrentInteractTrigger")]
            static void ShowTip(PlayerControllerB __instance)
            {
                if (!Me(__instance) || Pegasus.All.Count == 0 || __instance.cursorTip == null || __instance.isGrabbingObjectAnimation) return;
                if (!string.IsNullOrEmpty(__instance.cursorTip.text)) return;
                var x = LookedAt(__instance);
                string text = x != null ? Prompt(__instance, x) : "";
                if (text.Length > 0) __instance.cursorTip.text = shown = text;
            }

            /// <summary>Something else moved the player (like the ship's teleporter), so they're not riding any more.</summary>
            [HarmonyPrefix, HarmonyPatch("TeleportPlayer")]
            static void Teleported(PlayerControllerB __instance)
            {
                if (placing || !Me(__instance)) return;
                var p = Pegasus.RiddenBy(__instance);
                if (p == null) return;
                Net.Act("off", p.Id);
                p.Rider = -1; // straight away, so they aren't pulled back
                Off(p, false);
            }
        }
    }
}
