using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Bir ülkenin başka bir ülkeye her gün ödediği haraç.
    public sealed class Tribute
    {
        public int Payer;
        public int Receiver;

        // Günlük vergi gelirinden giden pay.
        public int Permille;
        public int DaysLeft;
    }

    // Haraç ödemeleri: docs/DIPLOMACY.md 4.2.
    public static class Tributes
    {
        // Aynı iki ülke arasında tek haraç vardır.
        public static void Start(WorldState world, int payer, int receiver, int permille, int days)
        {
            CancelBetween(world, payer, receiver);
            world.Tributes.Add(new Tribute { Payer = payer, Receiver = receiver, Permille = permille, DaysLeft = days });
        }

        // Bütün ülkelerin o günkü vergisi toplandıktan sonra çağrılır.
        public static void AdvanceDay(WorldState world)
        {
            List<Tribute> tributes = world.Tributes;
            for (int i = 0; i < tributes.Count; i++)
            {
                Tribute tribute = tributes[i];
                long paid = DailyMilli(world, tribute);
                world.Money[tribute.Payer] -= paid;
                world.Money[tribute.Receiver] += paid;
                tribute.DaysLeft--;
            }

            for (int i = tributes.Count - 1; i >= 0; i--)
            {
                if (tributes[i].DaysLeft <= 0)
                {
                    tributes.RemoveAt(i);
                }
            }
        }

        // Hazinesi yetmeyen ülke elindekini verir.
        public static long DailyMilli(WorldState world, Tribute tribute)
        {
            long due = world.CountryTaxIncomeMilli[tribute.Payer] * tribute.Permille / EconomyDefinition.Permille;
            return Math.Max(0, Math.Min(due, world.Money[tribute.Payer]));
        }

        // Yoksa null.
        public static Tribute Find(WorldState world, int payer, int receiver)
        {
            foreach (Tribute tribute in world.Tributes)
            {
                if (tribute.Payer == payer && tribute.Receiver == receiver)
                {
                    return tribute;
                }
            }

            return null;
        }

        public static void CancelBetween(WorldState world, int a, int b)
        {
            for (int i = world.Tributes.Count - 1; i >= 0; i--)
            {
                Tribute tribute = world.Tributes[i];
                if ((tribute.Payer == a && tribute.Receiver == b) || (tribute.Payer == b && tribute.Receiver == a))
                {
                    world.Tributes.RemoveAt(i);
                }
            }
        }

        // Düşen ülke ne öder ne alır.
        public static void CancelAllOf(WorldState world, int country)
        {
            for (int i = world.Tributes.Count - 1; i >= 0; i--)
            {
                if (world.Tributes[i].Payer == country || world.Tributes[i].Receiver == country)
                {
                    world.Tributes.RemoveAt(i);
                }
            }
        }
    }
}
