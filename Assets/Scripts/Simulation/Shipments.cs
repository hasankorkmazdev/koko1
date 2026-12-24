using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // Yoldaki bir alım. Kapasiteyi aşan miktar parça parça gelir: ilk sefer ArrivalDay'de, sonra her gün bir sefer.
    public struct Shipment
    {
        public int Buyer;
        public int Seller;
        public int Resource;
        public int Transport;
        public int ArrivalDay;
        public long RemainingMilli;

        // Satın alınırken ödenen birim ücret: fiyat ve yol masrafı.
        public long UnitCostMilli;

        // Yolda kalan mal için ödenen ücret.
        public long CostMilli
        {
            get { return RemainingMilli * UnitCostMilli / EconomyDefinition.MilliPerUnit; }
        }
    }

    public static class Shipments
    {
        private const int GrowthFactor = 2;

        // Malı yola çıkarır. Rotanın var olduğunu çağıran doğrular.
        public static void Start(EconomyDefinition definition, WorldState world, int buyer, int seller, int resource, long amountMilli, long unitCostMilli)
        {
            int transport = CountryRoutes.Route(definition, world, buyer, seller);
            if (world.ShipmentCount == world.ShipmentList.Length)
            {
                Array.Resize(ref world.ShipmentList, world.ShipmentList.Length * GrowthFactor);
            }

            world.ShipmentList[world.ShipmentCount++] = new Shipment
            {
                Buyer = buyer,
                Seller = seller,
                Resource = resource,
                Transport = transport,
                ArrivalDay = world.Day + CountryRoutes.TransitDays(definition, world, buyer, seller, transport),
                RemainingMilli = amountMilli,
                UnitCostMilli = unitCostMilli
            };
            world.InTransitMilli[buyer * world.ResourceCount + resource] += amountMilli;
        }

        // Gün kapanırken vakti gelen seferleri alıcının stoğuna koyar. Biten kayıt sondakiyle yer değiştirir.
        public static void DeliverArrivals(EconomyDefinition definition, WorldState world)
        {
            for (int i = world.ShipmentCount - 1; i >= 0; i--)
            {
                ref Shipment shipment = ref world.ShipmentList[i];
                if (shipment.ArrivalDay > world.Day)
                {
                    continue;
                }

                long trip = Math.Min(shipment.RemainingMilli, definition.TripMilli(shipment.Transport, shipment.Resource));
                int index = shipment.Buyer * world.ResourceCount + shipment.Resource;
                world.Stock[index] += trip;
                world.InTransitMilli[index] -= trip;
                shipment.RemainingMilli -= trip;
                shipment.ArrivalDay = world.Day + 1;

                if (shipment.RemainingMilli == 0)
                {
                    world.ShipmentList[i] = world.ShipmentList[--world.ShipmentCount];
                }
            }
        }

        // Yoldaki mallar yeni alıcıya gelir; süresi değişmez. Alıcısı düşen ülkenin malı için çağrılır.
        public static void Redirect(WorldState world, int from, int to)
        {
            for (int i = 0; i < world.ShipmentCount; i++)
            {
                ref Shipment shipment = ref world.ShipmentList[i];
                if (shipment.Buyer != from)
                {
                    continue;
                }

                world.InTransitMilli[from * world.ResourceCount + shipment.Resource] -= shipment.RemainingMilli;
                world.InTransitMilli[to * world.ResourceCount + shipment.Resource] += shipment.RemainingMilli;
                shipment.Buyer = to;
            }
        }

        // Alıcının bu kaynaktaki sevkiyatları, en önce gelen başta.
        public static void CollectFor(WorldState world, int buyer, int resource, List<Shipment> shipments)
        {
            shipments.Clear();
            for (int i = 0; i < world.ShipmentCount; i++)
            {
                Shipment shipment = world.ShipmentList[i];
                if (shipment.Buyer == buyer && shipment.Resource == resource)
                {
                    shipments.Add(shipment);
                }
            }

            shipments.Sort(CompareArrival);
        }

        // Alıcının bütün sevkiyatları, en önce gelen başta.
        public static void CollectAll(WorldState world, int buyer, List<Shipment> shipments)
        {
            shipments.Clear();
            for (int i = 0; i < world.ShipmentCount; i++)
            {
                if (world.ShipmentList[i].Buyer == buyer)
                {
                    shipments.Add(world.ShipmentList[i]);
                }
            }

            shipments.Sort(CompareArrival);
        }

        private static int CompareArrival(Shipment a, Shipment b)
        {
            if (a.ArrivalDay != b.ArrivalDay)
            {
                return a.ArrivalDay.CompareTo(b.ArrivalDay);
            }

            return a.Resource != b.Resource ? a.Resource.CompareTo(b.Resource) : a.Seller.CompareTo(b.Seller);
        }

        public static int CountFor(WorldState world, int buyer)
        {
            int count = 0;
            for (int i = 0; i < world.ShipmentCount; i++)
            {
                if (world.ShipmentList[i].Buyer == buyer)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
