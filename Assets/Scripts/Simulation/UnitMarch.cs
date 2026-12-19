using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Aynı emirle yola çıkan birlikler: birlikte gider, hedefe aynı gün varırlar. Kurallar docs/MILITARY.md 8'dedir.
    public sealed class UnitMarch
    {
        public readonly List<MilitaryUnit> Units = new List<MilitaryUnit>();

        // Sırayla geçilecek şehirler; sonuncusu hedeftir. Birlikler Route[Leg] ile Route[Leg + 1] arasındadır.
        public int[] Route;
        public int Leg;

        // Route[Leg] şehrinden bu yana alınan yol.
        public int LegKm;

        // En yavaş birliğin hızı.
        public int KmPerDay;

        public int Target
        {
            get { return Route[Route.Length - 1]; }
        }
    }
}
