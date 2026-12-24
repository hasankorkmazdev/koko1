using System;

namespace GeoWar.Simulation
{
    // Bir oyun gününün ekonomi hesabı. Kurallar docs/ECONOMY.md, ENERGY.md ve RESOURCES.md dosyalarındadır.
    // Tam sayı kullanır ve her gün için bellek ayırmaz.
    public static class EconomySimulator
    {
        private const int Permille = EconomyDefinition.Permille;
        private const long Million = EconomyDefinition.Million;
        private const long OneUnit = EconomyDefinition.MilliPerUnit;
        private const int NothingMissing = -1;

        public static void AdvanceDay(EconomyDefinition definition, WorldState world)
        {
            for (int country = 0; country < world.CountryCount; country++)
            {
                AdvanceCountry(definition, world, country);
            }

            FinishDay(definition, world);
        }

        // Tüm ülkeler hesaplandıktan sonra günü kapatır: pazar kapanır, tarih ilerler.
        // Askeri veri verilmezse AI silahı ve mühimmatı da öbür ürünler gibi satar.
        public static void FinishDay(EconomyDefinition definition, WorldState world, MilitaryDefinition military = null)
        {
            Tributes.AdvanceDay(world);
            Shipments.DeliverArrivals(definition, world);
            SettleMarket(definition, world, military);
            SurveyCommands.AdvanceDay(world);
            Rebellions.AdvanceDay(definition, world);
            world.Day++;
            TaxCommands.AdvanceDate(world);
        }

        // Ülkeleri karelere dağıtmak için tek başına çağrılabilir. Askeri veri verilmezse ordu stoktan bir şey almaz.
        public static void AdvanceCountry(EconomyDefinition definition, WorldState world, int country, MilitaryDefinition military = null)
        {
            int stockBase = country * world.ResourceCount;
            Array.Clear(world.DailyProduced, stockBase, world.ResourceCount);
            Array.Clear(world.DailyConsumed, stockBase, world.ResourceCount);
            Array.Clear(world.DailyShortage, stockBase, world.ResourceCount);
            Array.Clear(world.DailyUsed, stockBase * world.UseCount, world.ResourceCount * world.UseCount);
            Array.Clear(world.PlannedOutputMilli, stockBase, world.ResourceCount);
            world.PlannedEnergyMilli[country] = 0;

            GridUpgrades.AdvanceDay(definition, world, country);
            RunEnergy(definition, world, country, stockBase);
            RunFacilities(definition, world, country, stockBase);
            if (military != null)
            {
                RunArmy(definition, military, world, country, stockBase);
            }

            RunCities(definition, world, country, stockBase);
            EconomicIndex.AddDay(definition, world, country);
            RollEvent(definition, world, country);
            AiFacilities.Plan(definition, military, world, country);
        }

        public static int LevelSpeedPermille(BalanceData balance, int level)
        {
            return Permille + (level - 1) * balance.LevelBonusPermille;
        }

        // Fabrikanın istediği enerji, hızı gibi seviyeyle artar: docs/ENERGY.md 4.2.
        public static long FactoryEnergyMilli(BalanceData balance, int level)
        {
            return balance.FactoryEnergyNeedMilli * LevelSpeedPermille(balance, level) / Permille;
        }

        private static void RunEnergy(EconomyDefinition definition, WorldState world, int country, int stockBase)
        {
            BalanceData balance = definition.Balance;
            long produced = 0;
            long peopleDemand = world.CountryPopulation[country] * balance.PopulationEnergyMilliPerMillion / Million;
            long factoryDemand = 0;

            int end = world.CountryFacilityStart[country + 1];
            for (int i = world.CountryFacilityStart[country]; i < end; i++)
            {
                int facility = world.CountrySlots[i];
                if (FacilityCommands.UsesEnergy(definition, world, facility))
                {
                    factoryDemand += FactoryEnergyMilli(balance, world.FacilityLevel[facility]);
                    continue;
                }

                // Santral inşaatta, yıkımda, AR-GE'de ve durdurulmuşken üretmez.
                int recipe = world.FacilityRecipe[facility];
                if (recipe == WorldState.NoRecipe || definition.Kinds[recipe] != RecipeKind.Energy || !FacilityCommands.IsInService(world, facility)
                    || FacilityCommands.IsUpgrading(world, facility) || world.FacilityPaused[facility])
                {
                    continue;
                }

                if (Rebellions.IsCityStopped(world, world.FacilityCity[facility]))
                {
                    world.FacilityAlarm[facility] = WorldState.AlarmStopped;
                    continue;
                }

                int speed = InputSpeedPermille(definition, world, world.FacilityCity[facility], world.FacilityBuilding[facility], world.FacilityLevel[facility], Permille);
                int missing = MissingInput(definition, world, stockBase, recipe, speed);
                if (missing != NothingMissing)
                {
                    RaiseAlarm(world, facility, missing);
                    NoteInputShortage(definition, world, stockBase, recipe, speed);
                    continue;
                }

                ConsumeInputs(definition, world, stockBase, recipe, speed, ResourceUses.Special(world, ResourceUses.EnergyPlants));
                world.FacilityAlarm[facility] = WorldState.AlarmNone;
                AddExperience(definition, world, facility, Permille);
                produced += definition.EnergyMilliPerDay[recipe] * speed / Permille;
            }

            // Önce kapasitenin üstü boşa gider, sonra kalandan kayıp düşülür.
            long delivered = Math.Min(produced, world.GridCapacityMilli[country]);
            delivered -= delivered * world.GridLossPermille[country] / Permille;

            world.EnergyProducedMilli[country] = produced;
            world.EnergyDeliveredMilli[country] = delivered;
            world.EnergyPeopleDemandMilli[country] = peopleDemand;
            world.EnergyFactoryDemandMilli[country] = factoryDemand;
            world.EnergyRatioPermille[country] = EnergyCommands.Ratio(delivered, peopleDemand + factoryDemand);
            EnergyCommands.ApplyShares(world, country);
        }

        private static void RunFacilities(EconomyDefinition definition, WorldState world, int country, int stockBase)
        {
            BalanceData balance = definition.Balance;
            int energyRatio = world.EnergyFactoryPermille[country];

            int end = world.CountryFacilityStart[country + 1];
            for (int i = world.CountryFacilityStart[country]; i < end; i++)
            {
                int facility = world.CountrySlots[i];
                world.FacilityOutputSpeedPermille[facility] = 0;

                if (world.FacilityBuilding[facility] == WorldState.NoBuilding)
                {
                    continue;
                }

                if (world.FacilityBuildDays[facility] > 0 && world.FacilityDemolishDays[facility] == 0)
                {
                    NotePlanned(definition, world, country, facility);
                }

                if (AdvanceTimers(definition, world, facility))
                {
                    continue;
                }

                int recipe = world.FacilityRecipe[facility];
                if (recipe == WorldState.NoRecipe || world.FacilityPaused[facility])
                {
                    continue;
                }

                RecipeKind kind = definition.Kinds[recipe];
                if (kind == RecipeKind.Energy)
                {
                    continue;
                }

                if (Rebellions.IsCityStopped(world, world.FacilityCity[facility]))
                {
                    world.FacilityAlarm[facility] = WorldState.AlarmStopped;
                    continue;
                }

                int city = world.FacilityCity[facility];
                int work = WorkPermille(balance, world, city, kind, energyRatio);
                int speed = InputSpeedPermille(definition, world, city, world.FacilityBuilding[facility], world.FacilityLevel[facility], work);

                // Girdisi eksik tesis çalışmaz; makine ömrü ve yedek parça da harcamaz.
                int missing = MissingInput(definition, world, stockBase, recipe, speed);
                if (missing != NothingMissing)
                {
                    RaiseAlarm(world, facility, missing);
                    NoteInputShortage(definition, world, stockBase, recipe, speed);
                    continue;
                }

                if (kind == RecipeKind.Factory && !TryRunFactoryUpkeep(definition, world, facility, stockBase))
                {
                    RaiseAlarm(world, facility, world.FacilityMachineDays[facility] <= 0 ? definition.Machine : definition.Spare);
                    continue;
                }

                ConsumeInputs(definition, world, stockBase, recipe, speed, definition.OutputResource[definition.OutputStart[recipe]]);

                world.FacilityAlarm[facility] = WorldState.AlarmNone;
                AddExperience(definition, world, facility, work);
                int outputSpeed = OutputSpeedPermille(kind, speed, world.FacilityKombinaPermille[facility]);
                world.FacilityOutputSpeedPermille[facility] = outputSpeed;
                DeliverOutputs(definition, world, recipe, outputSpeed, stockBase);
            }
        }

        // İnşaatı süren tesisin birinci seviyedeki üretimi. AI aynı eksik için ikinci tesis kurmasın diye sayılır: docs/AI.md 2.2.
        private static void NotePlanned(EconomyDefinition definition, WorldState world, int country, int facility)
        {
            int recipe = world.FacilityRecipe[facility];
            if (recipe == WorldState.NoRecipe)
            {
                return;
            }

            if (definition.Kinds[recipe] == RecipeKind.Energy)
            {
                world.PlannedEnergyMilli[country] += definition.EnergyMilliPerDay[recipe];
                return;
            }

            int stockBase = country * world.ResourceCount;
            for (int output = definition.OutputStart[recipe]; output < definition.OutputStart[recipe + 1]; output++)
            {
                world.PlannedOutputMilli[stockBase + definition.OutputResource[output]] += definition.OutputMilliPerDay[output];
            }
        }

        // İnşaat, yıkım ve yükseltme süresini işletir. Süre işlediyse true döner: tesis o gün çalışmaz.
        private static bool AdvanceTimers(EconomyDefinition definition, WorldState world, int facility)
        {
            int demolishDays = world.FacilityDemolishDays[facility];
            if (demolishDays > 0)
            {
                world.FacilityDemolishDays[facility] = demolishDays - 1;
                if (demolishDays == 1)
                {
                    FacilityCommands.ClearSlot(definition, world, facility);
                }

                return true;
            }

            int buildDays = world.FacilityBuildDays[facility];
            if (buildDays > 0)
            {
                world.FacilityBuildDays[facility] = buildDays - 1;
                if (buildDays == 1)
                {
                    FacilityCommands.RecomputeKombina(definition, world, world.FacilityCity[facility]);
                    world.RoutesDirty |= definition.BuildingIsTransport[world.FacilityBuilding[facility]];
                }

                return true;
            }

            int upgradeDays = world.FacilityUpgradeDays[facility];
            if (upgradeDays > 0)
            {
                world.FacilityUpgradeDays[facility] = upgradeDays - 1;
                if (upgradeDays == 1)
                {
                    world.FacilityLevel[facility]++;
                    world.FacilityExperience[facility] = 0;
                }

                return true;
            }

            return false;
        }

        // Tesis ne kadar çalışırsa o kadar deneyim kazanır; seviye açılınca deneyim dolu bekler.
        private static void AddExperience(EconomyDefinition definition, WorldState world, int facility, int work)
        {
            long need = FacilityCommands.ExperienceNeeded(definition, world.FacilityLevel[facility]);
            long experience = world.FacilityExperience[facility];
            if (experience < need)
            {
                world.FacilityExperience[facility] = Math.Min(need, experience + work);
            }
        }

        // Şehirdeki tesisin seviyeden bağımsız çalışma oranı: memnuniyet, taviz ve enerji düşürür. Kaynak penceresinin önerileri de bunu kullanır.
        public static int WorkPermille(BalanceData balance, WorldState world, int city, RecipeKind kind, int energyRatio)
        {
            long work = Permille;

            int satisfaction = world.Satisfaction[city];
            if (satisfaction < balance.LowSatisfactionPermille)
            {
                work = work * satisfaction / balance.LowSatisfactionPermille;
            }

            if (world.CityConcessionDays[city] > 0)
            {
                work = work * balance.ConcessionProductionPermille / Permille;
            }

            // Çıkarma tesisleri enerji kullanmaz.
            if (kind == RecipeKind.Factory)
            {
                work = work * energyRatio / Permille;
            }

            return (int)work;
        }

        // Girdinin harcandığı hız: seviye ve çalışma oranı; yoğun yatak aynı tesisle daha çok üretir.
        public static int InputSpeedPermille(EconomyDefinition definition, WorldState world, int city, int building, int level, int work)
        {
            int speed = (int)((long)LevelSpeedPermille(definition.Balance, level) * work / Permille);
            return (int)((long)speed * FacilityCommands.DepositPermille(world, city, building) / Permille);
        }

        // Kombina bonusu verimdir: aynı girdiyle daha çok ürün çıkar.
        public static int OutputSpeedPermille(RecipeKind kind, int inputSpeed, int kombinaPermille)
        {
            return kind == RecipeKind.Factory ? inputSpeed * (Permille + kombinaPermille) / Permille : inputSpeed;
        }

        // Fabrikalar makine ve yedek parça ister; ikisi yoksa üretim yapmaz.
        private static bool TryRunFactoryUpkeep(EconomyDefinition definition, WorldState world, int facility, int stockBase)
        {
            BalanceData balance = definition.Balance;

            if (world.FacilityMachineDays[facility] <= 0)
            {
                long oneMachine = OneUnit * definition.ResourceScale[definition.Machine];
                if (!TryTake(world, stockBase, definition.Machine, oneMachine))
                {
                    return false;
                }

                world.FacilityMachineDays[facility] = balance.MachineLifeDays;
            }

            if (!TryTake(world, stockBase, definition.Spare, balance.FactorySpareMilli))
            {
                return false;
            }

            world.FacilityMachineDays[facility]--;
            return true;
        }

        private static bool TryTake(WorldState world, int stockBase, int resource, long amount)
        {
            int index = stockBase + resource;
            if (world.Stock[index] < amount)
            {
                world.DailyShortage[index] += amount - world.Stock[index];
                return false;
            }

            world.Stock[index] -= amount;
            world.DailyConsumed[index] += amount;
            ResourceUses.Add(world, index, ResourceUses.Special(world, ResourceUses.Upkeep), amount);
            return true;
        }

        // Girdisi yetmeyen tesisin eksiği: tesis çalışmadı ama ihtiyaç duruyor.
        private static void NoteInputShortage(EconomyDefinition definition, WorldState world, int stockBase, int recipe, int speed)
        {
            int end = definition.InputStart[recipe + 1];
            for (int i = definition.InputStart[recipe]; i < end; i++)
            {
                long need = definition.InputMilliPerDay[i] * speed / Permille;
                int index = stockBase + definition.InputResource[i];
                if (world.Stock[index] < need)
                {
                    world.DailyShortage[index] += need - world.Stock[index];
                }
            }
        }

        private static void RaiseAlarm(WorldState world, int facility, int missing)
        {
            world.FacilityAlarm[facility] = WorldState.AlarmActive;
            world.FacilityMissing[facility] = missing;
        }

        // Stoğu yetmeyen ilk girdi; hepsi yetiyorsa NothingMissing.
        private static int MissingInput(EconomyDefinition definition, WorldState world, int stockBase, int recipe, int speed)
        {
            int end = definition.InputStart[recipe + 1];
            for (int i = definition.InputStart[recipe]; i < end; i++)
            {
                long need = definition.InputMilliPerDay[i] * speed / Permille;
                if (world.Stock[stockBase + definition.InputResource[i]] < need)
                {
                    return definition.InputResource[i];
                }
            }

            return NothingMissing;
        }

        // Girdi, verilen kullanıma yazılır: tesisin ürünü veya enerji santralleri.
        private static void ConsumeInputs(EconomyDefinition definition, WorldState world, int stockBase, int recipe, int speed, int use)
        {
            int end = definition.InputStart[recipe + 1];
            for (int i = definition.InputStart[recipe]; i < end; i++)
            {
                long need = definition.InputMilliPerDay[i] * speed / Permille;
                int index = stockBase + definition.InputResource[i];
                world.Stock[index] -= need;
                world.DailyConsumed[index] += need;
                ResourceUses.Add(world, index, use, need);
            }
        }

        private static void DeliverOutputs(EconomyDefinition definition, WorldState world, int recipe, int speed, int stockBase)
        {
            int end = definition.OutputStart[recipe + 1];
            for (int i = definition.OutputStart[recipe]; i < end; i++)
            {
                long amount = definition.OutputMilliPerDay[i] * speed / Permille;
                int index = stockBase + definition.OutputResource[i];
                world.Stock[index] += amount;
                world.DailyProduced[index] += amount;
            }
        }

        // Ordu halktan önce alır: stok yetmezse eksik, halkın payından düşer.
        private static void RunArmy(EconomyDefinition definition, MilitaryDefinition military, WorldState world, int country, int stockBase)
        {
            ArmyNeeds needs = UnitSupply.DailyNeeds(military, world, country);
            int army = ResourceUses.Special(world, ResourceUses.Army);

            // Savaşı olmayan ülke mühimmat harcamaz; gün içinde savaş başlarsa ilk günün gücü stokta mühimmat olup olmadığına bakar.
            bool hasAmmo = needs.AmmoMilli > 0 || world.Stock[stockBase + definition.Ammunition] > 0;
            world.CountrySupply[country] = new ArmySupply
            {
                FoodPermille = TakeAvailable(world, stockBase, definition.Food, needs.FoodMilli, army),
                FuelPermille = TakeAvailable(world, stockBase, definition.Fuel, needs.FuelMilli, army),
                AmmoPermille = hasAmmo ? TakeAvailable(world, stockBase, definition.Ammunition, needs.AmmoMilli, army) : 0
            };
        }

        private static void RunCities(EconomyDefinition definition, WorldState world, int country, int stockBase)
        {
            BalanceData balance = definition.Balance;
            int cityStart = world.CountryCityStart[country];
            int cityEnd = world.CountryCityStart[country + 1];

            long population = 0;
            for (int i = cityStart; i < cityEnd; i++)
            {
                population += world.Population[world.CountryCities[i]];
            }

            world.CountryPopulation[country] = population;

            int peopleUse = ResourceUses.Special(world, ResourceUses.People);
            int foodRatio = TakeAvailable(world, stockBase, definition.Food, population * balance.FoodMilliPerMillion / Million, peopleUse);
            long goodsNeed = population * balance.GoodsMilliPerMillion / Million;
            int goodsRatio = (TakeAvailable(world, stockBase, definition.Medicine, goodsNeed, peopleUse)
                + TakeAvailable(world, stockBase, definition.Fuel, goodsNeed, peopleUse)) / 2;

            int countryTarget = balance.BaseSatisfactionPermille
                - (Permille - foodRatio) / 2
                - (Permille - goodsRatio) / 4
                - (Permille - world.EnergyPeoplePermille[country]) / 4;

            long income = 0;
            for (int i = cityStart; i < cityEnd; i++)
            {
                // Tavizdeki şehir vergi ödemez ve vergiden memnuniyet kaybetmez; isyandaki komşu hedefi düşürür.
                int city = world.CountryCities[i];
                int taxPercent = TaxCommands.EffectivePercent(world, city);
                int target = countryTarget
                    - TaxCommands.SatisfactionPenaltyPermille(balance, taxPercent)
                    - world.CityRebelNeighbors[city] * balance.RebellionNeighborPenaltyPermille;

                int satisfaction = world.Satisfaction[city];
                satisfaction += (target - satisfaction) / balance.SatisfactionStepDivisor;
                world.Satisfaction[city] = Math.Max(0, Math.Min(Permille, satisfaction));

                long people = world.Population[city];
                world.Population[city] = people + (foodRatio >= Permille
                    ? PopulationTable.DailyGrowth(people, world.CountryGrowthPerMillionPerYear[country], balance.GrowthSpeedPermille)
                    : -people * balance.StarvationPerMillionPerDay / Million);
                income += TaxCommands.DailyIncomeMilli(balance, people, taxPercent);
            }

            world.CountryTaxIncomeMilli[country] = income;
            world.Money[country] += income;
        }

        // Stokta ne varsa ihtiyaç kadar alır, kalanını eksik yazar. Karşılanan oranı döndürür.
        private static int TakeAvailable(WorldState world, int stockBase, int resource, long need, int use)
        {
            if (need <= 0)
            {
                return Permille;
            }

            int index = stockBase + resource;
            long taken = Math.Min(world.Stock[index], need);
            world.Stock[index] -= taken;
            world.DailyConsumed[index] += taken;
            ResourceUses.Add(world, index, use, taken);
            world.DailyShortage[index] += need - taken;
            return (int)(taken * Permille / need);
        }

        private static void RollEvent(EconomyDefinition definition, WorldState world, int country)
        {
            BalanceData balance = definition.Balance;
            if (DeterministicRandom.Range(ref world.RandomState[country], (int)Million) >= balance.EventChancePerMillion)
            {
                return;
            }

            int cityStart = world.CountryCityStart[country];
            int cityCount = world.CountryCityStart[country + 1] - cityStart;
            if (cityCount == 0)
            {
                return;
            }

            int city = world.CountryCities[cityStart + DeterministicRandom.Range(ref world.RandomState[country], cityCount)];
            world.Satisfaction[city] = Math.Max(0, world.Satisfaction[city] - balance.EventSatisfactionHitPermille);
        }

        private static void SettleMarket(EconomyDefinition definition, WorldState world, MilitaryDefinition military)
        {
            BalanceData balance = definition.Balance;

            CountOffers(world);
            Array.Clear(world.MarketUnmetMilli, 0, world.ResourceCount);

            // Sıra her gün kayar: hep aynı ülke önce almasın.
            for (int i = 0; i < world.CountryCount; i++)
            {
                int country = (i + world.Day) % world.CountryCount;
                if (!world.CountryManualTrade[country])
                {
                    TradeForCountry(definition, world, military, country);
                }
            }

            for (int resource = 0; resource < world.ResourceCount; resource++)
            {
                long basePrice = definition.BasePriceMilli[resource];
                long price = world.PriceMilli[resource];
                long supply = world.MarketSupply[resource];
                long demand = world.MarketDemand[resource];
                long total = supply + demand;

                if (total > 0)
                {
                    long step = (demand - supply) * balance.PriceMaxStepPermille / total;
                    price += price * step / Permille;
                }

                // Fiyat zamanla yavaşça taban fiyata döner.
                price += (basePrice - price) * balance.PriceReversionPermille / Permille;
                long floor = basePrice / balance.PriceFloorDivisor;
                long ceiling = basePrice * balance.PriceCeilingMultiplier;
                world.PriceMilli[resource] = Math.Max(floor, Math.Min(ceiling, price));
                world.MarketSupply[resource] = 0;
                world.MarketDemand[resource] = 0;
            }
        }

        private static void CountOffers(WorldState world)
        {
            Array.Clear(world.MarketOfferTotal, 0, world.ResourceCount);
            for (int index = 0; index < world.OfferMilli.Length; index++)
            {
                world.MarketOfferTotal[index % world.ResourceCount] += world.OfferMilli[index];
            }
        }

        // AI ülkesi hedef stoğun altındaysa her gün satın alır. Satış listesini haftada bir günceller: o gün elinde tutacağından
        // fazlasını teklif olarak pazara koyar, elindeki tutacağının altına inmişse kendi satılmamış malını geri alır (docs/AI.md 1.4).
        private static void TradeForCountry(EconomyDefinition definition, WorldState world, MilitaryDefinition military, int country)
        {
            BalanceData balance = definition.Balance;
            int stockBase = country * world.ResourceCount;
            bool atWar = WarCommands.IsAtWar(world, country);
            bool listingDay = (world.Day + country) % balance.MarketListIntervalDays == 0;

            for (int resource = 0; resource < world.ResourceCount; resource++)
            {
                int index = stockBase + resource;
                long target = MarketReserves.TargetMilli(definition, military, world, country, resource, atWar);
                long keep = MarketReserves.HoldMilli(definition, military, world, country, resource, atWar);
                if (listingDay)
                {
                    TakeBackOffer(world, index, resource, keep - world.Stock[index]);
                }

                long stock = world.Stock[index];

                // Yoldaki mal da sayılır. Hedefin yarısının altına inince sipariş verir: her gün küçük sevkiyat açılmaz.
                long available = stock + world.InTransitMilli[index];
                if (available < target * balance.MarketReorderPermille / Permille)
                {
                    if (MarketReserves.IsArmyGood(definition, military, resource))
                    {
                        BuyForArmy(definition, world, country, resource, target - available);
                    }
                    else
                    {
                        world.MarketUnmetMilli[resource] += BuyCheapest(definition, world, country, resource, target - available, long.MaxValue);
                    }

                    continue;
                }

                // Çarpanla küçülmeyen en küçük miktardan azı satışa çıkmaz; yoksa artık mal çarpana göre farklı günlerde tükenir.
                long listed = stock - keep;
                if (listingDay && listed >= definition.ResourceScale[resource])
                {
                    world.Stock[index] -= listed;
                    world.OfferMilli[index] += listed;
                    world.MarketSupply[resource] += listed;
                    world.MarketOfferTotal[resource] += listed;
                }
            }
        }

        // Ordunun yedeği bir kez dolar, günlük ihtiyaç değildir: karşılanmayanı MarketUnmetMilli'ye yazılmaz, yoksa AI buna göre
        // her yere silah fabrikası kurar. Tesis kurarken olduğu gibi hazinede vergi payı kalır (docs/AI.md 1.3).
        private static void BuyForArmy(EconomyDefinition definition, WorldState world, int country, int resource, long wanted)
        {
            long budget = world.Money[country] - AiFacilities.ReserveMilli(definition, world, country);
            if (budget > 0)
            {
                BuyCheapest(definition, world, country, resource, wanted, budget);
            }
        }

        private static void TakeBackOffer(WorldState world, int index, int resource, long wanted)
        {
            long reclaimed = Math.Min(world.OfferMilli[index], wanted);
            if (reclaimed > 0)
            {
                world.OfferMilli[index] -= reclaimed;
                world.Stock[index] += reclaimed;
                world.MarketOfferTotal[resource] -= reclaimed;
            }
        }

        // En ucuz tekliften başlayarak satın alır; harcama bütçeyi ve hazineyi aşmaz. Alınamayan miktarı döndürür.
        internal static long BuyCheapest(EconomyDefinition definition, WorldState world, int buyer, int resource, long wanted, long budgetMilli)
        {
            while (wanted > 0 && world.MarketOfferTotal[resource] > 0)
            {
                int seller = CheapestSeller(definition, world, buyer, resource, out long unitCost);
                if (seller == WorldState.NoCountry)
                {
                    break;
                }

                long wantedHere = Math.Min(wanted, MarketCommands.OfferMilli(world, seller, resource));
                long affordable = unitCost == 0 ? 0 : Math.Max(0, Math.Min(world.Money[buyer], budgetMilli)) * OneUnit / unitCost;
                long amount = Math.Min(wantedHere, affordable);
                if (amount > 0)
                {
                    budgetMilli -= MarketCommands.BuyCostMilli(definition, world, buyer, seller, resource, amount);
                    MarketCommands.Transfer(definition, world, buyer, seller, resource, amount);
                    world.MarketOfferTotal[resource] -= amount;
                    wanted -= amount;
                }

                if (amount < wantedHere)
                {
                    // Parası en ucuzuna yetmedi; öbürlerine hiç yetmez.
                    break;
                }
            }

            // Karşılanamayan talep de fiyatı yükseltir.
            world.MarketDemand[resource] += wanted;
            return wanted;
        }

        // Yolu açık ve fiyatı kabul edilen satıcılardan fiyat ve yol ücreti toplamı en düşük olan; eşitlikte en yakını. Yoksa NoCountry.
        private static int CheapestSeller(EconomyDefinition definition, WorldState world, int buyer, int resource, out long bestCost)
        {
            int best = WorldState.NoCountry;
            bestCost = long.MaxValue;
            int count = world.CountryCount;
            int orderStart = buyer * count;
            for (int i = 0; i < count; i++)
            {
                int seller = world.NearestCountries[orderStart + i];
                if (seller == buyer
                    || MarketCommands.OfferMilli(world, seller, resource) <= 0
                    || CountryRoutes.Route(definition, world, buyer, seller) == CountryRoutes.NoRoute
                    || !MarketCommands.AiAcceptsPrice(definition, world, seller, resource))
                {
                    continue;
                }

                long cost = MarketCommands.UnitCostMilli(definition, world, buyer, seller, resource);
                if (cost < bestCost)
                {
                    best = seller;
                    bestCost = cost;
                }
            }

            return best;
        }
    }
}
