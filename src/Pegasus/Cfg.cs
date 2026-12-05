using BepInEx.Configuration;
using UnityEngine.InputSystem;

namespace PegasusMod
{
    /// <summary>Every setting, in BepInEx's config file (nine78.pegasusinajar.cfg). LethalConfig shows them too.</summary>
    internal class Cfg
    {
        public readonly ConfigEntry<int> JarPrice, BagPrice, CarrotPrice, HayPrice;
        public readonly ConfigEntry<bool> FullJars, PutAway, CrewCanHurt;
        public readonly ConfigEntry<Key> BagKey, UnloadKey;
        public readonly ConfigEntry<string> MoonChances;
        public readonly ConfigEntry<float> RidingHunger, IdleHunger, Grazing, CarrotFood, Healing, LightningDamage, Volume;
        public readonly ConfigEntry<float> WildSafest, WildRiskiest, TameChance, TameBonus, ThrowMin, ThrowMax, ThrowDeath;
        public readonly ConfigEntry<float> Speed, WeightEffect, StartTime, GroundStop, AirStop, GroundTurn, AirTurn, Climb, Stamina, Rest, MaxHeight;
        public readonly ConfigEntry<float> Wander, ReturnMin, ReturnMax, WaitAtJar;

        public Cfg(ConfigFile c)
        {
            ConfigEntry<float> F(string s, string k, float v, float lo, float hi, string d) => c.Bind(s, k, v, new ConfigDescription(d, new AcceptableValueRange<float>(lo, hi)));

            const string J = "Jar";
            JarPrice = c.Bind(J, "Price", 120, new ConfigDescription("What a jar costs in the store. Restart the game after changing it.", new AcceptableValueRange<int>(0, 10000)));
            FullJars = c.Bind(J, "NewJarsHaveAPegasus", false, "New jars come with a tame pegasus inside, instead of being empty. With this on, you don't need to find and tame a wild one.");
            PutAway = c.Bind(J, "PutAwayWhenLeaving", true, "When the ship leaves, pegasi that are still outdoors go into empty jars in the ship, one in each. Any without a jar are left behind. A pegasus inside the ship doesn't need a jar: it becomes a little figurine until the ship lands again, with this on or off. It doesn't do anything at the Company if Company R&D is installed, because they stay there.");

            const string R = "Riding";
            Speed = F(R, "Speed", 1f, 0.1f, 5f, "How fast it goes, compared with a running player who isn't carrying anything. It's the same on the ground and in the air.");
            WeightEffect = F(R, "WeightEffect", 0.25f, 0f, 2f, "How much weight slows it, compared with how much it slows a player. 0.25 = a quarter as much, so 105 lb leaves it at 80% speed.");
            StartTime = F(R, "SecondsToFullSpeed", 1.5f, 0.1f, 10f, "How long it takes to reach full speed.");
            GroundStop = F(R, "SecondsToStopOnGround", 1.5f, 0.1f, 10f, "How long it takes to stop from full speed on the ground.");
            AirStop = F(R, "SecondsToStopInAir", 3.5f, 0.1f, 20f, "How long it takes to stop from full speed in the air, before it hovers.");
            GroundTurn = F(R, "TurnOnGround", 120f, 10f, 720f, "How fast it turns on the ground, in degrees a second.");
            AirTurn = F(R, "TurnInAir", 75f, 10f, 720f, "How fast it turns in the air, in degrees a second.");
            Climb = F(R, "ClimbSpeed", 0.6f, 0.1f, 2f, "How fast it rises and sinks, compared with how fast it goes forwards.");
            Stamina = F(R, "FlyingSeconds", 90f, 1f, 3600f, "How long it can stay in the air, including hovering. When it runs out, it glides down.");
            Rest = F(R, "RestSeconds", 30f, 1f, 3600f, "How long it takes to get all its stamina back on the ground.");
            MaxHeight = F(R, "MaxHeight", 60f, 5f, 300f, "How far above the highest outdoor monster point on the moon it can fly (m).");

            const string S = "Saddlebags";
            BagPrice = c.Bind(S, "SaddlebagPrice", 60, new ConfigDescription("What a saddlebag costs in the store. Restart the game after changing it.", new AcceptableValueRange<int>(0, 10000)));
            BagKey = c.Bind(S, "BagKey", Key.B, "The key that puts what you're holding in a saddlebag. With empty hands, it takes the last item out. Each player can choose their own.");
            UnloadKey = c.Bind(S, "UnloadKey", Key.U, "The key that unloads every saddlebag into the ship, when the pegasus is close to it. Each player can choose their own.");

            const string H = "Food and health";
            RidingHunger = F(H, "RidingHunger", 12f, 0f, 100f, "How much of its food it uses each minute while it's being ridden with no weight (%). It's twice as much at 200 lb, and keeps going up after that.");
            IdleHunger = F(H, "IdleHunger", 2f, 0f, 100f, "How much of its food it uses each minute when nobody is riding it and it can't graze: in the air, or at the Company (%).");
            Grazing = F(H, "GrazingPerTrip", 50f, 0f, 1000f, "How much food it would get from grazing for a whole trip, after its normal hunger (%). It grazes when nobody is riding it and it's on the ground, but never at the Company.");
            HayPrice = c.Bind(H, "HayPrice", 50, new ConfigDescription("What it costs to fill the haynet. A full net can feed an empty pegasus completely, or be shared.", new AcceptableValueRange<int>(0, 10000)));
            CarrotPrice = c.Bind(H, "CarrotPrice", 30, new ConfigDescription("What a carrot costs in the store. Restart the game after changing it.", new AcceptableValueRange<int>(0, 10000)));
            CarrotFood = F(H, "CarrotFood", 10f, 0f, 100f, "How much food a carrot gives a tame pegasus (%). It tames a wild one instead.");
            Healing = F(H, "HealingPerMinute", 5f, 0f, 100f, "How much health it gets back each minute when it's more than half full (%).");
            LightningDamage = F(H, "LightningDamage", 80f, 0f, 100f, "How much health lightning takes when it strikes the pegasus (%). Anyone close by is hurt or killed by it as usual.");
            CrewCanHurt = c.Bind(H, "CrewCanHurtIt", false, "Hits from other players on its rider hurt it too.");

            const string T = "Wild pegasi";
            WildSafest = F(T, "ChanceOnSafestMoons", 3f, 0f, 100f, "The chance each day that there's a wild pegasus on a moon with the safest risk level, D (%). Moons in between get a chance in between. There's never more than one a day, and never any at the Company.");
            WildRiskiest = F(T, "ChanceOnRiskiestMoons", 15f, 0f, 100f, "The same, for a moon with the riskiest level, S+++ (%).");
            MoonChances = c.Bind(T, "MoonChances", "", "Your own chances for some moons, which replace the ones above. For example: Experimentation:10, March:0");
            TameChance = F(T, "TameChance", 25f, 0f, 100f, "The chance that jumping on a wild one tames it the first time (%).");
            TameBonus = F(T, "TameChanceAfterEachThrow", 15f, 0f, 100f, "How much that chance goes up each time it throws someone off (%). Jumping off early doesn't change it.");
            ThrowMin = F(T, "ThrowHeightAtLeast", 18f, 0f, 100f, "The lowest it climbs before it throws its rider off (m). The fall always hurts, from any height, but only ThrowDeathChance decides whether it kills.");
            ThrowMax = F(T, "ThrowHeightAtMost", 34f, 0f, 100f, "The highest it climbs before it throws its rider off (m).");
            ThrowDeath = F(T, "ThrowDeathChance", 10f, 0f, 100f, "The chance that being thrown off kills the rider (%). The host rolls it once for each throw, so it's the same for everyone. Otherwise the landing hurts like a bad fall (30 to 80 health), but always leaves them alive. 0 = a throw never kills, 100 = it always does.");

            const string O = "Sounds";
            Volume = F(O, "Volume", 0.6f, 0f, 1f, "How loud its sounds are. 0 turns them off. Each player can choose their own, and monsters can't hear them.");

            const string W = "Wandering";
            Wander = F(W, "Distance", 40f, 2f, 200f, "How far it goes from its jar when nobody is riding it, in any direction (m).");
            ReturnMin = F(W, "ReturnAfterAtLeast", 60f, 5f, 3600f, "The shortest time before it goes back to its jar (seconds).");
            ReturnMax = F(W, "ReturnAfterAtMost", 180f, 5f, 3600f, "The longest time before it goes back to its jar (seconds).");
            WaitAtJar = F(W, "WaitAtJar", 10f, 0f, 600f, "How long it stays by its jar each time it's back (seconds).");
        }
    }
}
