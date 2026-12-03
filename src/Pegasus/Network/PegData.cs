namespace PegasusMod
{
    /// <summary>One pegasus's details. These are kept when it's in its jar, and saved.</summary>
    internal class PegData
    {
        public int Id;          // the jar saves only this
        public string Name;
        public int Coat;        // all its colours come from this (see Coat.cs), so it must never change
        public float Stamina = 1f;
        public float Food = 1f, Health = 1f; // see Care
        public int Bags;        // how many saddlebags it has on
        public bool Wild; public int Tries;  // not tamed yet, and how many tries have failed (see Wild)
        public bool Stays;      // it's waiting outdoors at the Company (see CompanyStay)
        public bool Kept;       // it's in a jar that Company R&D is keeping at the Company
        public float X, Y, Z, Yaw; // where it's waiting
    }
}
