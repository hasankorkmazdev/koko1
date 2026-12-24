using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    public enum TradeBlock : byte
    {
        None,
        NoAmount,
        OwnOffer,
        NoRoute,
        NoOffer,
        NoMoney,
        NoStock,
        AtWar,
        NoPrice
    }

    // Pazar: satış teklifleri ve alım. Kurallar docs/ECONOMY.md 2'dedir.
    // Satılan mal teklif olarak pazara çıkar, para alıcı çıkınca gelir. Alıcı satıcının fiyatını ve yol ücretini öder.
    // Oyuncunun fiyatı malı satışa koyduğu anda sabitlenir; AI o günkü piyasa fiyatından satar. Piyasa fiyatı gün sonunda arz ve talebe göre değişir.
    public static class MarketCommands
    {
        private const int Permille = EconomyDefinition.Permille;
        private const long OneUnit = EconomyDefinition.MilliPerUnit;

        // Yol ücreti başkentler arası mesafeden ve kullanılan ulaşım türünün maliyet çarpanından çıkar. Yol yoksa 0.
        public static int RoadFeePermille(EconomyDefinition definition, WorldState world, int buyer, int seller)
        {
            int transport = CountryRoutes.Route(definition, world, buyer, seller);
            if (transport == CountryRoutes.NoRoute)
            {
                return 0;
            }

            BalanceData balance = definition.Balance;
            long km = world.CountryDistanceKm[buyer * world.CountryCount + seller];
            long fee = km * balance.RoadFeePermillePerStep / balance.RoadFeeStepKm;
            return (int)(fee * definition.TransportCostPermille[transport] / Permille);
        }

        // Satıcının birim fiyatı: sabitlediği fiyat, yoksa piyasa fiyatı.
        public static long SellerPriceMilli(WorldState world, int seller, int resource)
        {
            long price = world.OfferPriceMilli[seller * world.ResourceCount + resource];
            return price > 0 ? price : world.PriceMilli[resource];
        }

        // Piyasa fiyatının verilen oranı. Oran sıfırdan büyükse fiyat da büyüktür.
        public static long ListPriceMilli(WorldState world, int resource, int pricePermille)
        {
            return pricePermille <= 0 ? 0 : Math.Max(1, world.PriceMilli[resource] * pricePermille / Permille);
        }

        // AI bu satıcının fiyatını öder mi: docs/AI.md 1.5.
        public static bool AiAcceptsPrice(EconomyDefinition definition, WorldState world, int seller, int resource)
        {
            return SellerPriceMilli(world, seller, resource) <= ListPriceMilli(world, resource, definition.Balance.MarketMaxPricePermille);
        }

        // Bir birimin alıcıya maliyeti: satıcının fiyatı ve yol ücreti.
        public static long UnitCostMilli(EconomyDefinition definition, WorldState world, int buyer, int seller, int resource)
        {
            long price = SellerPriceMilli(world, seller, resource);
            return price + price * RoadFeePermille(definition, world, buyer, seller) / Permille;
        }

        public static long BuyCostMilli(EconomyDefinition definition, WorldState world, int buyer, int seller, int resource, long amountMilli)
        {
            return amountMilli * UnitCostMilli(definition, world, buyer, seller, resource) / OneUnit;
        }

        // Satıcının eline geçen: kendi fiyatı. Yol ücreti yola gider.
        public static long SaleIncomeMilli(WorldState world, int seller, int resource, long amountMilli)
        {
            return amountMilli * SellerPriceMilli(world, seller, resource) / OneUnit;
        }

        public static long OfferMilli(WorldState world, int seller, int resource)
        {
            return world.OfferMilli[seller * world.ResourceCount + resource];
        }

        // Tükenmek üzere olan teklif listelenmez. Ölçü miktar değil değerdir: 12 top az değildir, 12 çelik azdır.
        private static bool IsListed(EconomyDefinition definition, WorldState world, int seller, int resource)
        {
            long offer = OfferMilli(world, seller, resource);
            return offer > 0 && offer * definition.BasePriceMilli[resource] / OneUnit >= definition.Balance.MarketMinOfferValue * OneUnit;
        }

        // Başka ülkelerin bu kaynakta listelenen toplam teklifi.
        public static long OthersOfferMilli(EconomyDefinition definition, WorldState world, int buyer, int resource)
        {
            long total = 0;
            for (int seller = 0; seller < world.CountryCount; seller++)
            {
                if (seller != buyer && IsListed(definition, world, seller, resource))
                {
                    total += OfferMilli(world, seller, resource);
                }
            }

            return total;
        }

        // Bu kaynağı satan ülkeler, en yakından uzağa. Kendi teklifi listelenmez.
        public static void CollectOffers(EconomyDefinition definition, WorldState world, int buyer, int resource, List<int> sellers)
        {
            sellers.Clear();
            int count = world.CountryCount;
            for (int i = 0; i < count; i++)
            {
                int seller = world.NearestCountries[buyer * count + i];
                if (seller != buyer && IsListed(definition, world, seller, resource))
                {
                    sellers.Add(seller);
                }
            }
        }

        public static TradeBlock CheckBuy(EconomyDefinition definition, WorldState world, int buyer, int seller, int resource, long amountMilli)
        {
            if (amountMilli <= 0)
            {
                return TradeBlock.NoAmount;
            }

            if (buyer == seller)
            {
                return TradeBlock.OwnOffer;
            }

            if (world.CountryAtWar[buyer * world.CountryCount + seller])
            {
                return TradeBlock.AtWar;
            }

            if (CountryRoutes.Route(definition, world, buyer, seller) == CountryRoutes.NoRoute)
            {
                return TradeBlock.NoRoute;
            }

            if (amountMilli > OfferMilli(world, seller, resource))
            {
                return TradeBlock.NoOffer;
            }

            return BuyCostMilli(definition, world, buyer, seller, resource, amountMilli) > world.Money[buyer] ? TradeBlock.NoMoney : TradeBlock.None;
        }

        // Bu tekliften alınabilecek en çok miktar: teklifin tamamı veya paranın yettiği tam birimler. Ticaret yapılamıyorsa 0.
        public static long MaxBuyMilli(EconomyDefinition definition, WorldState world, int buyer, int seller, int resource)
        {
            long offer = OfferMilli(world, seller, resource);
            TradeBlock block = CheckBuy(definition, world, buyer, seller, resource, offer);
            if (block != TradeBlock.NoMoney)
            {
                return block == TradeBlock.None ? offer : 0;
            }

            long units = Math.Max(0, world.Money[buyer]) / UnitCostMilli(definition, world, buyer, seller, resource);
            return Math.Min(offer, units * OneUnit);
        }

        // Miktarın verilen oranı, tam birime yukarı yuvarlanır; miktarın kendisini aşmaz.
        public static long ShareMilli(long amountMilli, int permille)
        {
            long share = amountMilli * permille / Permille;
            return Math.Min(amountMilli, (share + OneUnit - 1) / OneUnit * OneUnit);
        }

        // Yalnızca seçilen tekliften alır. Teklif veya para yetmezse hiç almaz.
        public static bool TryBuy(EconomyDefinition definition, WorldState world, int buyer, int seller, int resource, long amountMilli)
        {
            if (CheckBuy(definition, world, buyer, seller, resource, amountMilli) != TradeBlock.None)
            {
                return false;
            }

            Transfer(definition, world, buyer, seller, resource, amountMilli);
            return true;
        }

        // Para hemen el değiştirir, mal yola çıkar. Kontrol yapmaz: para, teklif ve rota çağıran tarafından doğrulanır.
        public static void Transfer(EconomyDefinition definition, WorldState world, int buyer, int seller, int resource, long amountMilli)
        {
            // Teklif bitince satıcının fiyatı silinir; birim ücret ondan önce okunur.
            long unitCost = UnitCostMilli(definition, world, buyer, seller, resource);
            world.Money[buyer] -= BuyCostMilli(definition, world, buyer, seller, resource, amountMilli);
            world.Money[seller] += SaleIncomeMilli(world, seller, resource, amountMilli);
            int offer = seller * world.ResourceCount + resource;
            world.OfferMilli[offer] -= amountMilli;
            if (world.OfferMilli[offer] == 0)
            {
                world.OfferPriceMilli[offer] = 0;
            }

            world.MarketDemand[resource] += amountMilli;
            Shipments.Start(definition, world, buyer, seller, resource, amountMilli, unitCost);
        }

        public static TradeBlock CheckList(WorldState world, int country, int resource, long amountMilli, int pricePermille)
        {
            if (amountMilli <= 0)
            {
                return TradeBlock.NoAmount;
            }

            if (pricePermille <= 0)
            {
                return TradeBlock.NoPrice;
            }

            return amountMilli > world.Stock[country * world.ResourceCount + resource] ? TradeBlock.NoStock : TradeBlock.None;
        }

        // Malı stoktan çıkarıp teklif yapar. Para gelmez; alıcı çıkınca gelir.
        // Fiyat bugünkü piyasa fiyatının verilen oranında sabitlenir; bekleyen mal da yeni fiyata geçer.
        public static bool TryList(WorldState world, int country, int resource, long amountMilli, int pricePermille)
        {
            if (CheckList(world, country, resource, amountMilli, pricePermille) != TradeBlock.None)
            {
                return false;
            }

            int index = country * world.ResourceCount + resource;
            world.Stock[index] -= amountMilli;
            world.OfferMilli[index] += amountMilli;
            world.OfferPriceMilli[index] = ListPriceMilli(world, resource, pricePermille);
            world.MarketSupply[resource] += amountMilli;
            return true;
        }

        // Satılmamış malın tamamını stoğa geri alır.
        public static bool TryWithdraw(WorldState world, int country, int resource)
        {
            int index = country * world.ResourceCount + resource;
            long amount = world.OfferMilli[index];
            if (amount <= 0)
            {
                return false;
            }

            world.OfferMilli[index] = 0;
            world.OfferPriceMilli[index] = 0;
            world.Stock[index] += amount;
            return true;
        }
    }
}
