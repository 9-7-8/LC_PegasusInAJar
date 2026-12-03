using System;

namespace PegasusMod
{
    // Coat colours adapted from Procedural Horse Coats by 9-7-8 (https://github.com/9-7-8/Procedural-Horse-Coats), used with
    // permission: BodyNoise, BayCoat, PigmentField (the dilution), GreyCoat and WhitePattern, rewritten in C# for this pegasus.
    // None of its artwork is used: the pigment colours come from Pigment() below instead of its chart.
    // Nothing here uses Unity, so tools/coat_preview can make coats without the game.

    /// <summary>One pegasus's colours. They all come from its coat number, so they're the same every time and in every game.</summary>
    internal class Coat
    {
        internal enum Base { Chestnut, Bay, Black }
        internal enum Dilution { None, Cream, DoubleCream, Champagne, Dun, Silver }
        internal enum White { None, Tobiano, Splash, Sabino, Leopard, Roan }

        internal readonly int Number;
        internal readonly Base Colour;
        internal readonly Dilution Dilute;
        internal readonly White Pattern;
        internal readonly bool Flaxen, Magic;
        internal readonly double Spread, Grey;   // Grey: 0 = not grey, up to 1 = nearly white
        internal readonly double Star, Stripe, Snip;
        internal readonly double[] Sock = new double[4];   // how far up each leg the white goes, 0 to 1
        internal readonly double[] LegJitter = new double[4];
        internal readonly int Palette;
        readonly long seed;
        readonly double dappleSize, dappleDepth, patternAmount, shade;

        /// <summary>A repeatable list of numbers from 0 to 1. Only ever add new ones at the end: changing the order changes every coat.</summary>
        class Roll
        {
            ulong s;
            internal Roll(int n) { unchecked { s = (ulong)(uint)n * 0x9E3779B97F4A7C15UL + 0x1234567UL; } }
            internal double Next()
            {
                unchecked
                {
                    ulong z = s += 0x9E3779B97F4A7C15UL;
                    z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                    z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                    return ((z ^ (z >> 31)) >> 11) / (double)(1L << 53);
                }
            }
        }

        internal Coat(int number)
        {
            Number = number;
            var r = new Roll(number);
            unchecked { seed = (long)number * 0x5DEECE66DL + 0xBL; }
            double c = r.Next();
            Colour = c < 0.34 ? Base.Chestnut : c < 0.74 ? Base.Bay : Base.Black;
            Spread = r.Next(); shade = r.Next();
            double d = r.Next();
            Dilute = d < 0.50 ? Dilution.None : d < 0.66 ? Dilution.Cream : d < 0.73 ? Dilution.DoubleCream : d < 0.80 ? Dilution.Champagne : d < 0.91 ? Dilution.Dun : Dilution.Silver;
            Flaxen = r.Next() < 0.35;
            double g = r.Next(), how = r.Next();
            Grey = g < 0.20 ? 0.2 + 0.8 * how : 0;
            dappleSize = 1.1 + 0.9 * r.Next(); dappleDepth = 0.55 + 0.45 * r.Next();
            double w = r.Next();
            Pattern = w < 0.56 ? White.None : w < 0.68 ? White.Tobiano : w < 0.75 ? White.Splash : w < 0.84 ? White.Sabino : w < 0.92 ? White.Leopard : White.Roan;
            patternAmount = r.Next();
            double face = r.Next();
            Star = face < 0.45 ? 0.5 + 0.5 * r.Next() : 0 * r.Next();
            Stripe = r.Next() < 0.28 ? 0.35 + 0.65 * r.Next() : 0 * r.Next();
            Snip = r.Next() < 0.2 ? 0.5 + 0.5 * r.Next() : 0 * r.Next();
            for (int i = 0; i < 4; i++) { double a = r.Next(), b = r.Next(); Sock[i] = a < 0.4 ? 0.12 + 0.5 * b * b : 0; }
            for (int i = 0; i < 4; i++) LegJitter[i] = 0.86 + 0.28 * r.Next();
            Magic = r.Next() < 0.12;
            Palette = (int)(r.Next() * Palettes.GetLength(0)) % Palettes.GetLength(0);
        }

        // Magical coats: the body's two colours, then the mane, tail and wings (sRGB)
        static readonly double[,,] Palettes =
        {
            { { .18, .16, .42 }, { .34, .20, .58 }, { .55, .85, .95 } }, // night
            { { .95, .70, .78 }, { .99, .86, .80 }, { .78, .45, .72 } }, // rose
            { { .55, .86, .76 }, { .80, .95, .86 }, { .20, .52, .60 } }, // mint
            { { .98, .80, .46 }, { .99, .62, .42 }, { .93, .36, .42 } }, // sunrise
            { { .62, .76, .97 }, { .84, .84, .99 }, { .98, .94, .80 } }, // sky
            { { .24, .10, .12 }, { .46, .12, .10 }, { .98, .62, .20 } }, // ember
        };

        static double Clamp(double v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static double Step(double a, double b, double v) { double t = Clamp((v - a) / (b - a)); return t * t * (3 - 2 * t); }
        static double Lerp(double a, double b, double t) => a + (b - a) * t;

        // ---------------- pigment ----------------
        /// <summary>The colour of this much red and black pigment (0 to 1 each). Our own formula, not PCH's chart.</summary>
        static void Pigment(double red, double black, out double r, out double g, out double b)
        {
            // red alone: white hair, then gold, then chestnut
            double t = Clamp(red);
            if (t < 0.5) { double k = t * 2; r = Lerp(.93, .86, k); g = Lerp(.91, .68, k); b = Lerp(.87, .42, k); }
            else { double k = t * 2 - 1; r = Lerp(.86, .60, k); g = Lerp(.68, .31, k); b = Lerp(.42, .15, k); }
            double left = Math.Pow(1 - Clamp(black), 1.35);
            r = r * left + .075 * (1 - left); g = g * left + .065 * (1 - left); b = b * left + .065 * (1 - left);
        }

        /// <summary>White hairs over dark skin look grey, not cream.</summary>
        static void Cool(ref double r, ref double g, ref double b)
        {
            double l = 0.35 * r + 0.45 * g + 0.20 * b;
            r = Lerp(r, l * 0.99, .72); g = Lerp(g, l, .72); b = Lerp(b, l * 1.03, .72);
        }

        /// <summary>PCH's dilution: some of the black that's removed comes back as red, so diluted black turns brown instead of staying black.</summary>
        static void Thin(ref double red, ref double black, double keepRed, double keepBlack, double tint)
        {
            double was = black;
            black = Clamp(black * keepBlack); red = Clamp(red * keepRed + was * tint);
        }

        /// <summary>A light, plain version of the body colour, for the wings and for before the texture is ready.</summary>
        internal void Plain(out double r, out double g, out double b)
        {
            if (Magic) { r = Palettes[Palette, 1, 0]; g = Palettes[Palette, 1, 1]; b = Palettes[Palette, 1, 2]; return; }
            BodyPigment(out var red, out var black);
            Dilutes(Region.Body, 1, ref red, ref black);
            if (Grey > 0) { double keep = Lerp(0.46, 0.10, Grey); red *= Lerp(0.22, 0.02, Grey); black = Math.Max(black, 0.6) * keep; }
            Pigment(red, black, out r, out g, out b);
            if (Grey > 0) Cool(ref r, ref g, ref b);
        }

        /// <summary>The wings' colour. They're lighter than the body, and some are white.</summary>
        internal void Wings(out double r, out double g, out double b)
        {
            if (Magic) { r = Lerp(Palettes[Palette, 2, 0], 1, .25); g = Lerp(Palettes[Palette, 2, 1], 1, .25); b = Lerp(Palettes[Palette, 2, 2], 1, .25); return; }
            Plain(out r, out g, out b);
            double lighter = shade < 0.4 ? 1 : 0.15 + 0.5 * shade;
            r = Lerp(r, 1, lighter); g = Lerp(g, 1, lighter); b = Lerp(b, 1, lighter);
        }

        void BodyPigment(out double red, out double black)
        {
            red = 1;
            // PCH's bay: the black on the body rises slowly, then quickly, with the shade
            if (Colour == Base.Bay) black = 0.10 + (0.82 - 0.10) * Math.Pow(Spread, 1.7);
            else if (Colour == Base.Chestnut) black = 0.02 + 0.38 * Spread * Spread;
            else black = 0.90 + 0.10 * Spread;
        }

        void Dilutes(Region part, double leg, ref double red, ref double black)
        {
            bool hair = part == Region.Mane || part == Region.Tail;
            switch (Dilute)
            {
                case Dilution.Cream: Thin(ref red, ref black, hair && Colour == Base.Chestnut ? 0.12 : 0.55, 0.92, 0.02); break;
                case Dilution.DoubleCream: Thin(ref red, ref black, 0.12, 0.10, 0.22); break;
                case Dilution.Champagne: Thin(ref red, ref black, 0.62, 0.52, 0.22); break;
                case Dilution.Dun:
                    // its legs keep their colour, so it fades out down them
                    double k = IsLeg(part) ? Step(0.45, 1.0, leg) : hair || part == Region.Ear ? 0 : 1;
                    Thin(ref red, ref black, Lerp(1, 0.60, k), Lerp(1, 0.62, k), 0.06 * k);
                    break;
                case Dilution.Silver: // only lightens black, and the mane and tail most
                    if (hair) Thin(ref red, ref black, 0.15, 0.16, 0.10); else Thin(ref red, ref black, 1.0, 0.76, 0.10);
                    break;
            }
        }

        // ---------------- painting ----------------
        /// <summary>The whole texture: 3 bytes (sRGB) per pixel, bottom row first. Takes a while, so it isn't done on the game's main thread.</summary>
        internal byte[] Paint(CoatMap map)
        {
            var px = new byte[CoatMap.Size * CoatMap.Size * 3];
            Plain(out var pr, out var pg, out var pb);
            for (int i = 0; i < map.Part.Length; i++)
            {
                double r = pr, g = pg, b = pb;
                if (map.Part[i] != Region.None) At(map.Part[i], map.X[i], map.Y[i], map.Z[i], out r, out g, out b);
                px[i * 3] = (byte)(Clamp(r) * 255 + 0.5); px[i * 3 + 1] = (byte)(Clamp(g) * 255 + 0.5); px[i * 3 + 2] = (byte)(Clamp(b) * 255 + 0.5);
            }
            return px;
        }

        /// <summary>How far up this leg a point is: 0 at the hoof, 1 at the top.</summary>
        static double LegHeight(Region leg, double y) => Clamp((y + 0.02) / (leg <= Region.FrontRight ? 0.80 : 0.78));
        static bool IsLeg(Region p) => p >= Region.FrontLeft;
        /// <summary>How far along the face a point is: 0 at the top of the head, 1 at the nose.</summary>
        static double Along(double y, double z) => Clamp(((z - 0.62) * 0.75 + (1.66 - y) * 0.66) / 0.60);

        /// <summary>The colour at one place on the body.</summary>
        internal void At(Region part, double x, double y, double z, out double r, out double g, out double b)
        {
            // PCH's horse is about 32 units long, and this one is 2 m
            double ux = x * 16, uy = y * 16, uz = z * 16;
            bool hair = part == Region.Mane || part == Region.Tail;
            double leg = IsLeg(part) ? LegHeight(part, y) : 1;
            bool hoof = IsLeg(part) && y < 0.055;

            BodyPigment(out var red, out var black);
            double mottle = BodyNoise.Value(seed ^ 0x77, ux * 0.35, uy * 0.35, uz * 0.35) - 0.5;
            if (!hair) black = Clamp(black + mottle * 0.05);
            if (Colour == Base.Bay)
            {
                if (hair || part == Region.Ear) black = 1;
                else if (IsLeg(part))
                {
                    // black up each leg, solid at the bottom and then fading out (PCH's leg heights)
                    double band = Clamp((0.48 + Spread * 0.50) * LegJitter[(int)part - (int)Region.FrontLeft]);
                    black = Math.Max(black, 1 - Step(band * 0.55, band, leg));
                }
                else if (part == Region.Head)
                {
                    double face = 0.04 + Spread * Spread * 0.62;
                    black = Math.Max(black, 1 - Step(face * 0.3, face, 1 - Along(y, z)));
                }
                // a seal brown keeps paler tan at its muzzle and flanks
                double soft = Step(0.62, 0.95, Spread);
                if (soft > 0)
                {
                    double where = part == Region.Head ? Step(0.72, 0.95, Along(y, z)) : part == Region.Body ? (1 - Step(0.10, 0.28, Math.Sqrt((y - 0.80) * (y - 0.80) + (z + 0.30) * (z + 0.30)))) * 0.8 : 0;
                    black = Lerp(black, 0.28, soft * where);
                }
            }
            else if (Colour == Base.Chestnut && hair)
            {
                if (Flaxen) { red *= 0.30; black *= 0.3; } else black = Clamp(black + 0.08);
            }
            Dilutes(part, leg, ref red, ref black);
            if (Dilute == Dilution.Dun)
            {
                // a dark line along its back, and bars on its legs
                double line = part == Region.Body && y > 1.1 && z < 0.15 ? 1 - Step(0.012, 0.030, Math.Abs(x)) : 0;
                if (IsLeg(part) && leg > 0.35 && leg < 0.8)
                    line = Step(0.55, 0.85, Math.Sin(uy * 3.1 + (BodyNoise.Value(seed ^ 0x99, ux * .6, uy * .6, uz * .6) - .5) * 3)) * 0.7;
                black = Lerp(black, Colour == Base.Chestnut ? 0.45 : 0.85, line);
            }

            if (Grey > 0)
            {
                // PCH's grey: hair loses its colour with age. Dapples lose more than the web between them, most of all half way through
                double stage = Grey;
                if (part == Region.Head) stage = Clamp(stage + 0.34);
                else if (hair) stage = Clamp(stage + (shade - 0.5) * 0.52);
                else if (IsLeg(part)) stage = Clamp(stage - 0.45 * (1 - leg));
                double keep = Lerp(0.62, 0.06, stage), contrast = Math.Sin(Math.PI * Clamp(stage * 0.85 + 0.1)) * dappleDepth;
                if (part == Region.Body || IsLeg(part) && leg > 0.5)
                {
                    double s = 1.0 / dappleSize, n = BodyNoise.Value(seed ^ 0x51, ux * .22, uy * .22, uz * .22), m = BodyNoise.Value(seed ^ 0x52, uz * .22, ux * .22, uy * .22);
                    double d = BodyNoise.Cell(seed, (ux + (n - .5) * 1.6) * s, (uy + (m - .5) * 1.6) * s, (uz + (n - m) * 1.6) * s, out _);
                    keep = Lerp(keep * (1 - 0.6 * contrast), keep, Step(0.35, 0.78, d));
                }
                black = Math.Max(black, Colour == Base.Chestnut ? 0.55 : 0.75) * keep;
                red *= Lerp(0.30, 0.02, stage);
            }

            Pigment(red, black, out r, out g, out b);
            if (Grey > 0) Cool(ref r, ref g, ref b);
            if (Magic) Magical(part, hair, ux, uy, uz, leg, mottle, ref r, ref g, ref b);
            if (hair)
            {
                // strands: long streaks that follow the hair
                double streak = part == Region.Tail ? BodyNoise.Value(seed ^ 0x33, ux * 5, uy * .35, uz * 5) : BodyNoise.Value(seed ^ 0x33, ux * 5, (uy - uz) * .5, (uy + uz) * 4);
                double k = 0.86 + 0.26 * streak;
                r *= k; g *= k; b *= k;
            }

            double white = Whiteness(part, hair, x, y, z, ux, uy, uz, leg);
            if (hoof)
            {
                // a hoof is pale under a white leg, and dark under a dark one
                double pale = white > 0.5 ? 1 : 0;
                r = Lerp(.17, .72, pale); g = Lerp(.15, .63, pale); b = Lerp(.14, .52, pale);
                return;
            }
            // pink skin shows at the nose under white
            double nose = part == Region.Head ? Step(0.90, 0.99, Along(y, z)) : 0;
            r = Lerp(r, Lerp(.96, .86, nose), white); g = Lerp(g, Lerp(.95, .68, nose), white); b = Lerp(b, Lerp(.92, .66, nose), white);
            if (nose > 0 && white < 0.5) { double dark = 1 - 0.35 * nose; r *= dark; g *= dark; b *= dark; }
        }

        void Magical(Region part, bool hair, double ux, double uy, double uz, double leg, double mottle, ref double r, ref double g, ref double b)
        {
            int which = hair || part == Region.Ear ? 2 : 0;
            double flow = Clamp(BodyNoise.Value(seed ^ 0x4D, ux * .13, uy * .13, uz * .13) * 1.5 - 0.25 + mottle * 0.2);
            for (int k = 0; k < 3; k++)
            {
                double v = which == 2 ? Palettes[Palette, 2, k] : Lerp(Palettes[Palette, 0, k], Palettes[Palette, 1, k], flow);
                if (IsLeg(part)) v = Lerp(Palettes[Palette, 2, k], v, Step(0.15, 0.6, leg)); // the legs fade to the mane's colour
                if (k == 0) r = v; else if (k == 1) g = v; else b = v;
            }
            if (Palette == 0 && !hair)
            {
                // the night coat has stars
                double d = BodyNoise.Cell(seed ^ 0x57, ux * .75, uy * .75, uz * .75, out var pick);
                double star = pick < 0.45 ? 1 - Step(0.08, 0.17, d) : 0;
                r = Lerp(r, .95, star); g = Lerp(g, .97, star); b = Lerp(b, 1, star);
            }
        }

        /// <summary>How white this place is: its face and leg markings, and its pattern.</summary>
        double Whiteness(Region part, bool hair, double x, double y, double z, double ux, double uy, double uz, double leg)
        {
            double jag = BodyNoise.Value(seed ^ 0x11, ux * 1.6, uy * 1.6, uz * 1.6) - 0.5, big = BodyNoise.Value(seed ^ 0x21, ux * .17, uy * .17, uz * .17);
            double white = 0;
            if (IsLeg(part))
            {
                double up = Sock[(int)part - (int)Region.FrontLeft];
                if (Pattern == White.Tobiano || Pattern == White.Splash) up = Math.Max(up, 0.55 + 0.45 * patternAmount);
                else if (Pattern == White.Sabino) up = Math.Max(up, 0.35 + 0.4 * patternAmount + jag * 0.35);
                if (up > 0) white = 1 - Step(up - 0.025, up + 0.025, leg + jag * 0.14);
            }
            else if (part == Region.Head)
            {
                double along = Along(y, z), across = Math.Abs(x) + jag * 0.012;
                bool front = y > 1.36 + (0.98 - z) * 0.62 - 0.02; // only the front of its face, not its cheeks
                if (front)
                {
                    if (Star > 0) { double dx = across / (0.030 * Star), dy = (along - 0.30) / (0.10 * Star); white = Math.Max(white, 1 - Step(0.8, 1.15, Math.Sqrt(dx * dx + dy * dy))); }
                    if (Stripe > 0 && along > 0.26 && along < 0.85) white = Math.Max(white, 1 - Step(0.020 * Stripe, 0.020 * Stripe + 0.010, across));
                }
                if (Snip > 0 && along > 0.86) white = Math.Max(white, 1 - Step(0.024 * Snip, 0.024 * Snip + 0.010, across));
                if (Pattern == White.Splash) white = Math.Max(white, Step(0.42, 0.50, along + jag * 0.10 - (front ? 0 : 0.12)));
                if (Pattern == White.Sabino && front) white = Math.Max(white, 1 - Step(0.035, 0.055, across + jag * 0.03));
            }
            double belly = Clamp((1.16 - y) / 0.55); // 0 along its back, 1 under its belly
            switch (Pattern)
            {
                case White.Tobiano: // big smooth patches that cross its back
                    if (part == Region.Body || hair || IsLeg(part)) white = Math.Max(white, Step(0.012, -0.012, 0.50 + 0.12 * (0.5 - patternAmount) - big - jag * 0.03));
                    break;
                case White.Splash: // as if it had walked through white paint
                    if (part == Region.Body || IsLeg(part)) white = Math.Max(white, Step(0, 0.03, 0.66 + 0.26 * patternAmount + (big - .5) * .16 - y));
                    if (part == Region.Tail) white = Math.Max(white, 1 - Step(0.60, 0.80, y));
                    break;
                case White.Sabino: // ragged patches from its belly, with flecks around them
                    if (part == Region.Body || IsLeg(part))
                    {
                        double edge = belly * 0.75 + (big - 0.5) * 0.7 + jag * 0.30 - (0.62 - 0.25 * patternAmount);
                        double fleck = BodyNoise.Value(seed ^ 0x31, ux * 3.3, uy * 3.3, uz * 3.3);
                        white = Math.Max(white, Math.Max(Step(0, 0.04, edge), Step(0.70, 0.76, fleck) * Step(-0.22, 0, edge)));
                    }
                    break;
                case White.Leopard: // a white blanket with spots of its own colour
                    if (part == Region.Body || IsLeg(part) && y > 0.30)
                    {
                        double reach = Lerp(-0.25, 0.75, patternAmount);
                        double blanket = 1 - Step(reach - 0.06, reach + 0.06, z + (big - .5) * .35 + jag * .08);
                        double d = BodyNoise.Cell(seed ^ 0x41, ux * .42, uy * .42, uz * .42, out var pick);
                        double spot = pick < 0.7 ? 1 - Step(0.24 + 0.12 * pick, 0.31 + 0.12 * pick, d) : 0;
                        white = Math.Max(white, blanket * (1 - spot));
                    }
                    break;
                case White.Roan: // white hairs all through its body, but not its head, legs or mane
                    if (part == Region.Body || IsLeg(part))
                    {
                        double hairs = BodyNoise.Value(seed ^ 0x61, ux * 6, uy * 6, uz * 6);
                        white = Math.Max(white, (IsLeg(part) ? Step(0.50, 0.95, leg) : 1) * (0.22 + 0.38 * patternAmount) * (0.55 + 0.9 * hairs) * Math.Min(1, 0.6 + big));
                    }
                    break;
            }
            return Clamp(white);
        }

#if DEBUG || COAT_PREVIEW // only the self-test and tools/coat_preview use it
        /// <summary>In a few words, for the wiki and the test.</summary>
        internal string Describe()
        {
            if (Magic) return "magical: " + new[] { "night", "rose", "mint", "sunrise", "sky", "ember" }[Palette];
            string s = Grey > 0 ? "grey " : "";
            s += Dilute == Dilution.None ? Colour.ToString().ToLowerInvariant() : $"{Colour.ToString().ToLowerInvariant()} {Dilute.ToString().ToLowerInvariant()}";
            return Pattern == White.None ? s : s + " " + Pattern.ToString().ToLowerInvariant();
        }
#endif
    }
}
