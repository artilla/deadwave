namespace DeadWave
{
    // Entitlements are derived from the saved count, including progress earned before this update.
    internal static class WeaponMastery
    {
        internal const int Sight = 5, Cobalt = 25, Gold = 100;
        internal static bool IsUnlock(int n) => n == Sight || n == Cobalt || n == Gold;
        internal static int Tier(int n) => n >= Gold ? 3 : n >= Cobalt ? 2 : n >= Sight ? 1 : 0;
        internal static int Goal(int n) => n < Sight ? Sight : n < Cobalt ? Cobalt : Gold;
        internal static string Rank(int n) => Tier(n) switch {
            3 => "MASTER", 2 => "EXPERT", 1 => "SHARPSHOOTER", _ => "ROOKIE"
        };
        internal static string Title(string id) => id switch {
            "pistol" => "DEADEYE", "pistol3" => "GUNSLINGER", "shotgun2" => "BREACHER",
            "scar" => "MARKSMAN", "minigun" => "JUGGERNAUT", _ => "VETERAN"
        };
        internal static string Unlocked(int n, string id) => Tier(n) switch {
            3 => GameText.Pair("GOLD", Title(id)), 2 => "COBALT FINISH", 1 => "PRECISION SIGHT", _ => ""
        };
    }
}
