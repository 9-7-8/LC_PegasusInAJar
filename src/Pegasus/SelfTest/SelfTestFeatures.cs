using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GameNetcodeStuff;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PegasusMod
{
    /// <summary>Everything built after the first version: fitting its whole body between walls, the sitting pose and coats.
    /// (--pegasus-features, from tools/selftest.sh plain features, without Company R&D.)</summary>
    internal static partial class SelfTest
    {
        static bool Features => HasFlag("--pegasus-features");

        static IEnumerator FeaturesRun()
        {
            var sor = StartOfRound.Instance; var me = sor.localPlayerController;
            int moon = Array.FindIndex(sor.levels, l => l.sceneName == "Level2Assurance"); // open, so no plants get in the way of the pictures
            if (moon < 0) moon = Array.FindIndex(sor.levels, l => l.sceneName == "Level1Experimentation");
            sor.levels[moon].currentWeather = LevelWeatherType.None;
            if (sor.currentLevelID != moon) { sor.ChangeLevelServerRpc(moon, Object.FindObjectOfType<Terminal>().groupCredits); yield return new WaitForSecondsRealtime(12f); }
            sor.StartGameServerRpc();
            yield return Until(() => sor.shipHasLanded, 150f);
            yield return Wait(5f);
            Check("features: land", () => sor.shipHasLanded ? null : "didn't land");
            if (failed > 0) yield break;
            foreach (var e in Object.FindObjectsOfType<EnemyAI>()) if (e.IsSpawned) e.NetworkObject.Despawn(true);
            RoundManager.Instance.currentLevel.maxOutsideEnemyPowerCount = 0; RoundManager.Instance.currentLevel.maxDaytimeEnemyPowerCount = 0;
            // the pictures are in the light by the ship, and the rest is where there's more room
            var light = OpenSpot(); var spot = OpenSpotAway();
            Note($"testing at {spot:F1}, {Vector3.Distance(spot, sor.elevatorTransform.position):0} m from the ship, with pictures at {light:F1}");
            GoOutdoors(me, light);
            yield return Wait(1f);
            var jar = MakeJar(me.transform.position + me.transform.forward * 1.2f + Vector3.up * 0.5f, sor.propsContainer, false);
            yield return Wait(3f);
            int id = jar.Peg;
            PegAnim tiny = jar.GetComponentInChildren<PegAnim>();
            yield return Until(() => tiny != null && tiny.Look != null && tiny.Look.Ready, 10f);
            Check("coat: the tiny pegasus in the jar has its own coat", () => tiny == null ? "no tiny pegasus" : tiny.Look == null ? "no coat" : tiny.Look.Number != Store.Get(id).Coat ? "a different coat" : tiny.Look.Texture == null ? "not painted" : tiny.Skin.forceRenderingOff ? "hidden" : null);
            Net.Act("open", jar.NetworkObjectId);
            yield return Wait(2f);
            var p = Pegasus.All.FirstOrDefault();
            Check("features: a pegasus to test with", () => p != null && p.Data?.Id == id ? null : "none");
            if (p == null) yield break;
            p.Mind.ReturnAt = Time.time + 5000f;
            yield return CoatPart(p, me);
            yield return UiPart(p, me);
            yield return SitPart(p, me);
            yield return WallPart(p, me, spot);
            yield return BagPart(p, me, jar, spot, light);
            p = Pegasus.All.FirstOrDefault(x => x.Data?.Id == id);
            Check("features: it's still here after the bags test", () => p != null ? null : "it isn't");
            if (p == null) yield break;
            p.Mind.ReturnAt = Time.time + 5000f;
            yield return CarePart(p, me, spot);
            yield return WildPart(me, jar, spot);
            yield return StormPart(p, me, spot);
            yield return DeathPart(p, me, jar, spot);
            yield return DropPart(spot);
            SoundPart();
            Check("the new settings are off or at their planned numbers by default", () =>
            {
                var c = Plugin.C;
                return (bool)c.FullJars.DefaultValue || (bool)c.CrewCanHurt.DefaultValue ? "something is on" : null;
            });
            Check("no Pegasus errors in the log", () => errors.Count == 0 ? null : string.Join(" || ", errors));
        }

        /// <summary>Open ground away from the ship, with the most room for the wall tests. It has to be nearly level all around.</summary>
        static Vector3 OpenSpotAway()
        {
            var ship = StartOfRound.Instance.elevatorTransform.position;
            int solid = StartOfRound.Instance.collidersAndRoomMaskAndDefault;
            Vector3 best = Vector3.zero; float steepest = 99f;
            for (float r = 28f; r < 95f; r += 4f)
                for (float a = 0f; a < 360f; a += 12f)
                {
                    var at = ship + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                    if (!Physics.Raycast(at + Vector3.up * 30f, Vector3.down, out var hit, 60f, solid, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.97f) continue;
                    if (Physics.CheckSphere(hit.point + Vector3.up * 8.6f, 7.5f, solid, QueryTriggerInteraction.Ignore)) continue;
                    // Open sky. It has to look down, because rocks can't be hit from inside or underneath
                    if (Physics.SphereCast(hit.point + Vector3.up * 100f, 5f, Vector3.down, out var sky, 100f, solid, QueryTriggerInteraction.Ignore) && sky.point.y > hit.point.y + 3f) continue;
                    float most = 0f; bool ok = true;
                    for (float b = 0f; ok && b < 360f; b += 30f)
                        foreach (float d in new[] { 2.5f, 5f, 7.5f })
                        {
                            ok &= Physics.Raycast(hit.point + Quaternion.Euler(0f, b, 0f) * Vector3.forward * d + Vector3.up * 4f, Vector3.down, out var side, 8f, solid, QueryTriggerInteraction.Ignore);
                            if (ok) most = Mathf.Max(most, Mathf.Abs(side.point.y - hit.point.y) / d);
                        }
                    if (ok && most < steepest) { steepest = most; best = hit.point; }
                }
            Check("features: there's level ground under open sky to test on", () => steepest < 0.45f ? null : $"the best slopes {steepest:0.00}");
            return steepest < 0.45f ? best : OpenSpot();
        }

        /// <summary>Rides it, with these keys.</summary>
        static IEnumerator Mount(Pegasus p, PlayerControllerB me)
        {
            keys = default; Riding.Pretend = () => keys;
            p.SetRider((int)me.playerClientId); Net.SendInfo(p);
            yield return Wait(0.8f);
        }

        static IEnumerator Dismount(Pegasus p, PlayerControllerB me)
        {
            Net.Act("off", p.Id);
            yield return Until(() => p.Rider == -1 && !me.disableMoveInput, 3f);
            Riding.Pretend = null;
            yield return Wait(0.3f);
        }

        // ---------------- coats
        static IEnumerator CoatPart(Pegasus p, PlayerControllerB me)
        {
            Check("coat: it's wearing its own, and the texture is on", () => p.Anim.Look == null ? "no coat" : p.Anim.Look.Number != p.Data.Coat ? "a different one"
                : p.Anim.Look.Texture == null || p.Anim.Skin.sharedMaterials[0].GetTexture("_BaseColorMap") != p.Anim.Look.Texture ? "no texture" : p.Anim.Look.Texture.width != CoatMap.Size ? "the wrong size" : null);
            int own = p.Data.Coat;
            yield return Mount(p, me); // so it stays still
            me.transform.rotation = Quaternion.Euler(0f, p.Yaw, 0f);
            var known = new List<int> { own };
            foreach (int n in new[] { 33, 46, 59, 28, 15, 2, 32, 60, 25, 31, 64, 42, 17, 71 })
            {
                p.Data.Coat = n; known.Add(n);
                yield return Until(() => p.Anim.Look.Number == n && p.Anim.Look.Ready, 10f);
                if (p.Anim.Look.Number != n || p.Anim.Look.Texture == null) { Check($"coat: number {n} is painted", () => "it isn't"); break; }
                yield return Picture($"20-coat-{n}", () => p.transform.position + Vector3.up * 1.4f, p.Yaw + 40f, 5f, 0.7f);
            }
            p.Data.Coat = own;
            yield return Until(() => p.Anim.Look.Number == own && p.Anim.Look.Ready, 10f);
            Check("coat: changing it works, and it can change back", () => p.Anim.Look.Number == own && p.Anim.Look.Texture != null ? null : "it's wrong");
            Check($"coat: only a few that nothing is wearing are kept ({Model.Looks.Count} of {known.Distinct().Count()})", () =>
                Model.Looks.Values.Any(l => l.Materials == null) ? "a deleted one is still listed" : Model.Looks.Values.Count(l => l.Users <= 0) > Model.SpareLooks ? "too many" : Model.Looks[own].Users != 1 ? $"its own has {Model.Looks[own].Users} users" : null);
            yield return Dismount(p, me);
        }

        static int bodyLayer;
        /// <summary>The game hides your own body from you, and shows only your arms and helmet. For pictures, this swaps them.</summary>
        static void ShowBody(PlayerControllerB me, bool show)
        {
            if (show) bodyLayer = me.thisPlayerModel.gameObject.layer;
            me.thisPlayerModel.gameObject.layer = show ? 0 : bodyLayer;
            me.thisPlayerModel.shadowCastingMode = show ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            me.thisPlayerModelArms.enabled = !show;
            if (me.localVisor != null) foreach (var r in me.localVisor.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = show;
        }

        // ---------------- sitting
        static IEnumerator SitPart(Pegasus p, PlayerControllerB me)
        {
            var legs = Riding.Legs(me);
            Check("sit: the player's legs were found", () => legs == null ? "they weren't" : null);
            if (legs == null) yield break;
            float Apart() => Vector3.Distance(legs[1].position, legs[4].position);
            // after the game's animations, and ours
            yield return new WaitForEndOfFrame();
            float standing = Apart();
            yield return Mount(p, me);
            yield return new WaitForEndOfFrame();
            float sitting = Apart(), feet = Vector3.Distance(legs[2].position, legs[5].position);
            float knees = (legs[0].position.y - legs[1].position.y) / Vector3.Distance(legs[0].position, legs[1].position);
            float hips = (legs[0].position.y + legs[3].position.y) / 2f - p.transform.position.y;
            Note($"sit: knees {standing:0.00} m apart standing, {sitting:0.00} m riding (feet {feet:0.00} m), hips {hips:0.00} m above the ground, thighs drop {knees:0.00} of their length");
            Check("sit: its rider's legs are either side of it", () => sitting < standing + 0.3f || feet < 0.5f ? "they aren't apart enough" : null);
            Check("sit: their thighs are bent forwards", () => knees > 0.75f ? "they're straight down" : null);
            Check("sit: they still aren't marked as seated", () => me.inSpecialInteractAnimation || me.inVehicleAnimation ? "they are" : null);
            // wherever they look, they face the same way as the pegasus, with each leg on its own side
            var bones = me.playerBodyAnimator.GetComponentsInChildren<Transform>(true);
            var head = bones.FirstOrDefault(b => b.name == "spine.004");
            var arms = new[] { "shoulder.L", "shoulder.R" }.Select(n => bones.FirstOrDefault(b => b.name == n)).ToArray();
            Check("sit: their head and shoulders were found", () => head == null || arms.Any(a => a == null) ? "they weren't" : null);
            if (head == null || arms.Any(a => a == null)) yield break;
            float Yaw(Vector3 v) => Quaternion.LookRotation(Vector3.ProjectOnPlane(v, Vector3.up)).eulerAngles.y;
            float chestAhead = 0f; Vector3 axis = Vector3.zero; float headAhead = 0f;
            ShowBody(me, true);
            foreach (float turn in new[] { 0f, 60f, 120f, 180f, -90f, -135f, 0f })
            {
                me.transform.rotation = Quaternion.Euler(0f, p.Yaw + turn, 0f);
                yield return Wait(1.5f);
                yield return new WaitForEndOfFrame();
                float body = Mathf.DeltaAngle(p.Yaw, me.transform.eulerAngles.y), camera = Mathf.DeltaAngle(p.Yaw, me.gameplayCamera.transform.eulerAngles.y);
                float hipsOff = Mathf.DeltaAngle(p.Yaw, Yaw(Riding.HipsFacing(legs)));
                float chest = Mathf.DeltaAngle(p.Yaw, Yaw(Vector3.Cross(arms[1].position - arms[0].position, Vector3.up)));
                if (axis == Vector3.zero)
                {
                    // whichever of the head bone's own directions is flattest
                    axis = new[] { Vector3.right, Vector3.up, Vector3.forward }.OrderBy(a => Mathf.Abs(head.TransformDirection(a).y)).First();
                    headAhead = Yaw(head.TransformDirection(axis)); chestAhead = chest;
                }
                float headTurn = Mathf.DeltaAngle(headAhead, Yaw(head.TransformDirection(axis)));
                float left = p.transform.InverseTransformPoint(legs[2].position).x, right = p.transform.InverseTransformPoint(legs[5].position).x;
                Note($"sit: looking {turn:0} degrees round (player {body:0}, camera {camera:0}): hips {hipsOff:0}, chest {chest - chestAhead:0}, head {headTurn:0}; feet at {left:0.00} and {right:0.00} m");
                Check($"sit: looking {turn:0} degrees round, the player and their camera really face that way", () => Near(Mathf.DeltaAngle(turn, body), 0f, 3f, "player") ?? Near(Mathf.DeltaAngle(turn, camera), 0f, 3f, "camera"));
                Check($"sit: looking {turn:0} degrees round, their hips still face forwards, and their feet are on their own sides", () => Near(hipsOff, 0f, 5f, "hips") ?? (left > -0.2f || right < 0.2f ? $"feet at {left:0.00} and {right:0.00}" : null));
                Check($"sit: looking {turn:0} degrees round, their chest isn't backwards, and their head turns as far as it can", () =>
                    Mathf.Abs(chest) > 85f ? $"their chest is {chest:0} degrees round" : Near(Mathf.Abs(headTurn), Mathf.Min(Mathf.Abs(turn), Riding.MostTwist), 8f, "head")
                    ?? (Mathf.Abs(turn) > 5f && Mathf.Abs(turn) < 150f && Mathf.Sign(headTurn) != Mathf.Sign(turn) ? "their head turned the wrong way" : null));
                yield return Picture($"21-sitting-looking-{turn:0}", () => p.transform.position + Vector3.up * 1.9f, p.Yaw + 90f, 4f, 0.5f, true, 0.25f);
            }
            me.transform.rotation = Quaternion.Euler(0f, p.Yaw, 0f);
            yield return Wait(1f);
            foreach (var t in new[] { 0f, 90f, 150f })
                yield return Picture($"21-sitting-{t:0}", () => p.transform.position + Vector3.up * 2f, p.Yaw + t, 3.6f, 0.4f);
            ShowBody(me, false);
            yield return Dismount(p, me);
            yield return Wait(0.5f);
            yield return new WaitForEndOfFrame();
            float after = Apart();
            Check("sit: getting off makes them stand normally again", () => Near(after, standing, 0.15f, "knees apart"));
            me.transform.rotation = Quaternion.Euler(0f, p.Yaw + 180f, 0f);
            yield return Wait(1f);
            yield return new WaitForEndOfFrame();
            Check("sit: after getting off, their hips turn with them again", () => Near(Mathf.DeltaAngle(me.transform.eulerAngles.y, Yaw(Riding.HipsFacing(legs))), 0f, 40f, "hips"));
        }

        // ---------------- walls
        static GameObject Wall(Vector3 at, float yaw, float wide, float high)
        {
            var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
            w.name = "PegasusTestWall"; w.layer = LayerMask.NameToLayer("Room");
            w.transform.position = at + Vector3.up * (high / 2f - 1f); w.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            w.transform.localScale = new Vector3(wide, high, 0.4f);
            w.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("HDRP/Lit"));
            return w;
        }

        /// <summary>The deepest any of its head, neck and rump bones are behind any of these walls' surfaces (m). Below 0 is clear.</summary>
        static float Through(Pegasus p, List<GameObject> walls)
        {
            float worst = -99f;
            foreach (var w in walls)
            {
                var box = w.GetComponent<BoxCollider>();
                foreach (var name in new[] { "b:Bone.002", "b:Bone.003", "b:Bone.013", "b:Bone.006" })
                {
                    var at = p.Anim.Bones[Array.IndexOf(Model.Bones, name)].position;
                    var local = w.transform.InverseTransformPoint(at);
                    if (Mathf.Abs(local.x) > 0.5f || Mathf.Abs(local.y) > 0.5f) continue;
                    worst = Mathf.Max(worst, (0.5f - Mathf.Abs(local.z)) * w.transform.localScale.z);
                }
                foreach (var e in Pegasus.Ends)
                {
                    var c = Pegasus.EndAt(p.transform.position, p.Yaw, e);
                    worst = Mathf.Max(worst, e.Size - Vector3.Distance(c, box.ClosestPoint(c)));
                }
            }
            return worst;
        }

        static IEnumerator WallPart(Pegasus p, PlayerControllerB me, Vector3 spot)
        {
            var walls = new List<GameObject>();
            IEnumerator Put(Vector3 at, float yaw)
            {
                if (Pegasus.Ground(at, 3f, 6f, out var h)) at.y = h.point.y;
                p.Place(at); p.Vel = Vector3.zero; p.Air = false; p.Yaw = yaw; p.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                keys = new Riding.Keys { Look = yaw };
                yield return Wait(0.5f);
            }
            void Clear() { foreach (var w in walls) Object.DestroyImmediate(w); walls.Clear(); Physics.SyncTransforms(); }
            yield return Mount(p, me);

            // Straight into a wall, on the ground and then in the air
            foreach (bool flying in new[] { false, true })
            {
                string how = flying ? "flying" : "on the ground";
                yield return Put(spot, 0f);
                if (flying) { keys.Up = true; yield return Wait(1.5f); keys.Up = false; yield return Wait(2f); }
                var at = p.transform.position;
                walls.Add(Wall(at + Vector3.forward * 5f, 0f, 14f, 12f));
                Physics.SyncTransforms();
                keys.Move = Vector2.up;
                float worst = -99f;
                for (float end = Time.time + 2.5f; Time.time < end;) { yield return new WaitForEndOfFrame(); worst = Mathf.Max(worst, Through(p, walls)); }
                float gap = 4.8f - (p.transform.position.z - at.z);
                Note($"walls, {how}: its middle stopped {gap:0.00} m from the wall, and its head was at most {worst:0.00} m into it");
                Check($"walls, {how}: it reaches the wall, but its head doesn't go in", () => gap > 2.2f ? $"it stopped {gap:0.0} m away, so this doesn't mean anything" : worst > 0.06f ? $"{worst:0.00} m in" : null);
                if (!flying) yield return Picture("22-at-a-wall", () => p.transform.position + Vector3.up * 1.6f, p.Yaw + 110f, 5f, 0.6f);
                keys.Move = Vector2.zero;
                // then turn all the way round there, both ways
                foreach (float by in new[] { 90f, 180f, 270f, 0f })
                {
                    keys.Look = by; keys.Move = Vector2.up * 0.25f;
                    worst = -99f;
                    for (float end = Time.time + 1.6f; Time.time < end;) { yield return new WaitForEndOfFrame(); worst = Mathf.Max(worst, Through(p, walls)); }
                    Check($"walls, {how}: turning towards {by:0} degrees beside it keeps all of it out", () => worst > 0.08f ? $"{worst:0.00} m in" : null);
                }
                keys.Move = Vector2.zero;
                Clear();
            }

            // Standing side-on against a wall, then turning to face it. Without the new code its head would go straight through
            yield return Put(spot, 90f);
            var side = p.transform.position;
            walls.Add(Wall(side + Vector3.forward * 1.0f, 0f, 14f, 8f));
            Physics.SyncTransforms();
            var head = Pegasus.Ends[0];
            float would = Pegasus.Into(side, 0f, head);
            Check("walls: facing the wall from here would put its head in it, so this test means something", () => would > 0.5f ? null : $"only {would:0.00} m");
            keys.Look = 0f; keys.Move = Vector2.up * 0.25f;
            float deepest = -99f;
            for (float end = Time.time + 2.5f; Time.time < end;) { yield return new WaitForEndOfFrame(); deepest = Mathf.Max(deepest, Through(p, walls)); }
            Note($"walls: turning to face it moved it back {side.z - p.transform.position.z:0.00} m. Its head was at most {deepest:0.00} m in, and it's facing {p.Yaw:0}");
            Check("walls: turning to face a wall beside it makes it step back", () => deepest > 0.08f ? $"{deepest:0.00} m in" : Mathf.Abs(Mathf.DeltaAngle(p.Yaw, 0f)) > 5f ? $"it's facing {p.Yaw:0}" : side.z - p.transform.position.z < 0.3f ? "it didn't move back" : null);
            keys.Move = Vector2.zero;
            Clear();

            // A dead end too narrow to turn round in: it can't turn, but it can get out again
            yield return Put(spot, 0f);
            var end0 = p.transform.position;
            walls.Add(Wall(end0 + Vector3.right * 1.1f, 90f, 8f, 8f));
            walls.Add(Wall(end0 + Vector3.left * 1.1f, 90f, 8f, 8f));
            walls.Add(Wall(end0 + Vector3.forward * 2.2f, 0f, 3f, 8f));
            Physics.SyncTransforms();
            keys.Look = 180f; keys.Move = Vector2.up;
            deepest = -99f; float turnedInside = 0f;
            for (float end = Time.time + 8f; Time.time < end && end0.z - p.transform.position.z < 7f;)
            {
                yield return new WaitForEndOfFrame();
                deepest = Mathf.Max(deepest, Through(p, walls));
                if (end0.z - p.transform.position.z < 2f) turnedInside = Mathf.Max(turnedInside, Mathf.Abs(Mathf.DeltaAngle(p.Yaw, 0f)));
            }
            float outBy = end0.z - p.transform.position.z;
            Note($"walls: in a narrow dead end it turned at most {turnedInside:0} degrees, got {outBy:0.0} m out, and was at most {deepest:0.00} m into a wall");
            Check("walls: it can get out of a dead end that's too narrow to turn in", () => outBy < 5f ? $"only {outBy:0.0} m" : deepest > 0.08f ? $"{deepest:0.00} m into a wall" : turnedInside > 80f ? $"it turned {turnedInside:0} degrees in there" : null);
            keys.Move = Vector2.zero;
            Clear();
            yield return Wait(1.5f);
            yield return Put(spot, 0f);
            yield return Dismount(p, me);
        }
    }
}
