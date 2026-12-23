using System;
using System.Collections.Generic;

namespace GeoWar.Simulation
{
    // AI ülkesinin tesis kararları: docs/AI.md 2. Oyuncunun komutlarını kullanır, kural atlamaz.
    // Ülke başına seyrek çalışır; ara diziler bir kez ayrılır, karar günü bellek ayırmaz.
    public static class AiFacilities
    {
        private const int Permille = EconomyDefinition.Permille;
        private const long OneUnit = EconomyDefinition.MilliPerUnit;
        private const int FirstLevel = 1;
        private const int NoSlot = -1;
        private const int NoResource = -1;
        private const int ResumeDivisor = 2;

        // Kurma sırası: docs/AI.md 2.3.
        private const int PeopleNeed = 0;
        private const int FactoryNeed = 1;
        private const int ArmyNeed = 2;

        private enum Outcome : byte
        {
            // Eksik yok; sıradakine geçilir.
            NotNeeded,

            // Tesis kuruldu veya şebeke gelişti.
            Built,

            // Malzeme yolda; tesis sonraki kararda kurulur, bu karar biter.
            Waiting,

            // Bu eksik için kurulacak yer, girdi veya satıcı yok; sıradakine geçilir.
            Blocked,

            // Hazinede yedek kalmıyor; bu karar biter.
            NoMoney
        }

        // Kaynak başına: bugünkü üretim, inşaatı süren ve durdurulmuş tesislerin üretimi.
        private static long[] _supply = new long[0];

        // Kaynak başına: o kaynağı yapan çalışan ve durdurulmuş devlet tesislerinin günlük üretimi.
        private static long[] _capacity = new long[0];

        // Kaynak başına: satmadan elinde tutacağı miktar (docs/AI.md 1.2).
        private static long[] _hold = new long[0];

        // Kaynak başına: durdurulacak ilk tesis (seviyesi en düşük çalışan) ve başlatılacak ilk tesis (seviyesi en yüksek durdurulan).
        private static int[] _pauseSlot = new int[0];
        private static int[] _resumeSlot = new int[0];
        private static bool[] _needed = new bool[0];
        private static bool[] _armyGood = new bool[0];

        // Eksikler, kurma sırasıyla.
        private static int[] _needs = new int[0];
        private static int[] _needClass = new int[0];
        private static long[] _needDays = new long[0];
        private static int _needCount;

        private static readonly List<int> _makers = new List<int>();

        public static void Plan(EconomyDefinition definition, MilitaryDefinition military, WorldState world, int country)
        {
            BalanceData balance = definition.Balance;
            if (world.CountryPlayerControlled[country]
                || (world.Day + country) % balance.AiPlanningIntervalDays != 0
                || world.CountryCityStart[country + 1] == world.CountryCityStart[country])
            {
                return;
            }

            Prepare(definition, world);
            bool atWar = WarCommands.IsAtWar(world, country);
            ScanFacilities(definition, world, country);
            CollectNeeds(definition, military, world, country, atWar);
            ManageFacilities(definition, world, country);
            Build(definition, world, country);
        }

        private static void Prepare(EconomyDefinition definition, WorldState world)
        {
            int count = world.ResourceCount;
            if (_supply.Length < count)
            {
                _supply = new long[count];
                _capacity = new long[count];
                _hold = new long[count];
                _pauseSlot = new int[count];
                _resumeSlot = new int[count];
                _needed = new bool[count];
                _armyGood = new bool[count];
                _needs = new int[count];
                _needClass = new int[count];
                _needDays = new long[count];
            }

            if (_makers.Capacity < definition.RecipeCount)
            {
                _makers.Capacity = definition.RecipeCount;
            }

            // Savunma sanayinin ürünleri ordunun eksiğidir; savunma sanayi devlete aittir (docs/ECONOMY.md 5.1).
            Array.Clear(_armyGood, 0, count);
            for (int recipe = 0; recipe < definition.RecipeCount; recipe++)
            {
                int building = definition.RecipeBuilding[recipe];
                if (building == WorldState.NoBuilding || !definition.BuildingStateOnly[building])
                {
                    continue;
                }

                for (int output = definition.OutputStart[recipe]; output < definition.OutputStart[recipe + 1]; output++)
                {
                    _armyGood[definition.OutputResource[output]] = true;
                }
            }
        }

        private static void ScanFacilities(EconomyDefinition definition, WorldState world, int country)
        {
            int stockBase = country * world.ResourceCount;
            for (int resource = 0; resource < world.ResourceCount; resource++)
            {
                _supply[resource] = world.DailyProduced[stockBase + resource] + world.PlannedOutputMilli[stockBase + resource];
                _capacity[resource] = 0;
                _pauseSlot[resource] = NoSlot;
                _resumeSlot[resource] = NoSlot;
            }

            int end = world.CountryFacilityStart[country + 1];
            for (int i = world.CountryFacilityStart[country]; i < end; i++)
            {
                int slot = world.CountrySlots[i];
                if (!FacilityCommands.CanPause(world, slot))
                {
                    continue;
                }

                int recipe = world.FacilityRecipe[slot];
                if (definition.Kinds[recipe] == RecipeKind.Energy || definition.OutputStart[recipe] == definition.OutputStart[recipe + 1])
                {
                    continue;
                }

                int resource = definition.OutputResource[definition.OutputStart[recipe]];
                long output = OutputMilli(definition, world, slot, recipe);
                _capacity[resource] += output;
                if (world.FacilityPaused[slot])
                {
                    _supply[resource] += output;
                    if (_resumeSlot[resource] == NoSlot || world.FacilityLevel[slot] > world.FacilityLevel[_resumeSlot[resource]])
                    {
                        _resumeSlot[resource] = slot;
                    }
                }
                else if (_pauseSlot[resource] == NoSlot || world.FacilityLevel[slot] < world.FacilityLevel[_pauseSlot[resource]])
                {
                    _pauseSlot[resource] = slot;
                }
            }
        }

        // Üretimi tüketimine yetmeyen ve stoğu elinde tutacağının altında olan kaynaklar: docs/AI.md 2.2.
        private static void CollectNeeds(EconomyDefinition definition, MilitaryDefinition military, WorldState world, int country, bool atWar)
        {
            _needCount = 0;
            int stockBase = country * world.ResourceCount;
            for (int resource = 0; resource < world.ResourceCount; resource++)
            {
                int index = stockBase + resource;
                _hold[resource] = MarketReserves.HoldMilli(definition, military, world, country, resource, atWar);
                long deficit = world.DailyConsumed[index] + world.DailyShortage[index] - _supply[resource];

                // Pazarda satılmadan bekleyen kendi malı da elindedir: stok azalınca geri çeker.
                long available = world.Stock[index] + world.InTransitMilli[index] + world.OfferMilli[index];
                _needed[resource] = deficit > 0 && available < _hold[resource];
                if (_needed[resource])
                {
                    AddNeed(resource, ClassOf(definition, resource), available / deficit);
                }
            }
        }

        private static int ClassOf(EconomyDefinition definition, int resource)
        {
            if (ProductionReport.IsPeopleNeed(definition, resource))
            {
                return PeopleNeed;
            }

            return _armyGood[resource] ? ArmyNeed : FactoryNeed;
        }

        // Sıra önce kurma sırasına, sonra stoğun kaç gün yeteceğine bakar; eşitlikte kaynak sırası kalır.
        private static void AddNeed(int resource, int needClass, long days)
        {
            int at = _needCount;
            while (at > 0 && (_needClass[at - 1] > needClass || (_needClass[at - 1] == needClass && _needDays[at - 1] > days)))
            {
                _needs[at] = _needs[at - 1];
                _needClass[at] = _needClass[at - 1];
                _needDays[at] = _needDays[at - 1];
                at--;
            }

            _needs[at] = resource;
            _needClass[at] = needClass;
            _needDays[at] = days;
            _needCount++;
        }

        // Girdisi hiçbir yerde olmayan tesisin girdisi, o eksiğin hemen arkasına girer: docs/AI.md 2.4.2.
        private static void AddInputNeed(int resource, int needClass, int after)
        {
            for (int i = 0; i < _needCount; i++)
            {
                if (_needs[i] == resource)
                {
                    return;
                }
            }

            for (int i = _needCount; i > after + 1; i--)
            {
                _needs[i] = _needs[i - 1];
                _needClass[i] = _needClass[i - 1];
                _needDays[i] = _needDays[i - 1];
            }

            _needs[after + 1] = resource;
            _needClass[after + 1] = needClass;
            _needDays[after + 1] = 0;
            _needCount++;
        }

        // Satılmayan ürünün tesisini durdurur, ihtiyaç doğunca yeniden başlatır; zarar eden ürünü değiştirir: docs/AI.md 2.6.
        // AI yalnızca elinde tutacağından fazlasını satar ve stoğu azalınca önce kendi teklifini geri çeker; bu yüzden ölçü satılmadan bekleyen maldır.
        private static void ManageFacilities(EconomyDefinition definition, WorldState world, int country)
        {
            int stockBase = country * world.ResourceCount;
            for (int resource = 0; resource < world.ResourceCount; resource++)
            {
                if (_capacity[resource] == 0)
                {
                    continue;
                }

                int index = stockBase + resource;
                long unsold = world.OfferMilli[index];
                long limit = _capacity[resource] * definition.Balance.AiPauseOfferDays;
                if (_pauseSlot[resource] != NoSlot && unsold >= limit)
                {
                    FacilityCommands.TrySetPaused(world, _pauseSlot[resource], true);
                }
                else if (_resumeSlot[resource] != NoSlot && unsold < limit / ResumeDivisor)
                {
                    FacilityCommands.TrySetPaused(world, _resumeSlot[resource], false);
                }
            }

            int end = world.CountryFacilityStart[country + 1];
            for (int i = world.CountryFacilityStart[country]; i < end; i++)
            {
                SwitchIfLosing(definition, world, country, world.CountrySlots[i]);
            }
        }

        private static void SwitchIfLosing(EconomyDefinition definition, WorldState world, int country, int slot)
        {
            if (!FacilityCommands.CanPause(world, slot) || world.FacilityPaused[slot])
            {
                return;
            }

            int building = world.FacilityBuilding[slot];
            int recipe = world.FacilityRecipe[slot];
            int first = definition.BuildingRecipeStart[building];
            int last = definition.BuildingRecipeStart[building + 1];
            if (last - first < 2 || definition.OutputStart[recipe] == definition.OutputStart[recipe + 1])
            {
                return;
            }

            int speed = EconomySimulator.LevelSpeedPermille(definition.Balance, world.FacilityLevel[slot]);
            if (_needed[definition.OutputResource[definition.OutputStart[recipe]]] || ProfitMilli(definition, world, recipe, speed) >= 0)
            {
                return;
            }

            int best = WorldState.NoRecipe;
            long bestProfit = 0;
            for (int i = first; i < last; i++)
            {
                int other = definition.BuildingRecipes[i];
                long profit = ProfitMilli(definition, world, other, speed);
                if (other != recipe && profit > bestProfit && MissingInput(definition, world, country, other, speed) == NoResource)
                {
                    best = other;
                    bestProfit = profit;
                }
            }

            if (best != WorldState.NoRecipe)
            {
                FacilityCommands.TrySetRecipe(definition, world, slot, best);
            }
        }

        private static void Build(EconomyDefinition definition, WorldState world, int country)
        {
            int limit = definition.Balance.AiBuildsPerPlan;
            int built = 0;
            bool anyBuildable = false;

            // Enerji halkın ihtiyaçları içinde en önce gelir.
            Outcome outcome = SupplyEnergy(definition, world, country, 0);
            if (Counts(outcome, ref built, ref anyBuildable) || built >= limit)
            {
                return;
            }

            for (int i = 0; i < _needCount; i++)
            {
                outcome = BuildFor(definition, world, country, i);
                if (Counts(outcome, ref built, ref anyBuildable) || built >= limit)
                {
                    return;
                }
            }

            if (!anyBuildable)
            {
                Counts(BuildForMarket(definition, world, country), ref built, ref anyBuildable);
            }
        }

        // Kararın bitip bitmediği: malzeme yoldaysa veya para yetmiyorsa biter.
        private static bool Counts(Outcome outcome, ref int built, ref bool anyBuildable)
        {
            built += outcome == Outcome.Built ? 1 : 0;
            anyBuildable |= outcome == Outcome.Built || outcome == Outcome.Waiting || outcome == Outcome.NoMoney;
            return outcome == Outcome.Waiting || outcome == Outcome.NoMoney;
        }

        private static Outcome BuildFor(EconomyDefinition definition, WorldState world, int country, int position)
        {
            int resource = _needs[position];
            int bestRecipe = WorldState.NoRecipe;
            int bestCity = WorldState.NoCity;
            long bestGain = 0;

            ProductionReport.CollectMakers(definition, resource, _makers);
            for (int i = 0; i < _makers.Count; i++)
            {
                int recipe = _makers[i];
                if (definition.Kinds[recipe] != RecipeKind.Energy && ProfitMilli(definition, world, recipe, Permille) <= 0)
                {
                    continue;
                }

                int missing = MissingInput(definition, world, country, recipe, Permille);
                if (missing != NoResource)
                {
                    AddInputNeed(missing, _needClass[position], position);
                    continue;
                }

                FindCity(definition, world, country, recipe, resource, ref bestRecipe, ref bestCity, ref bestGain);
            }

            return Place(definition, world, country, bestRecipe, bestCity);
        }

        // Pazarda karşılanmayan talebi, dünyada inşaatı süren tesisler karşılamıyorsa en kârlı ürün kurulur: docs/AI.md 2.5.
        private static Outcome BuildForMarket(EconomyDefinition definition, WorldState world, int country)
        {
            int stockBase = country * world.ResourceCount;
            int bestRecipe = WorldState.NoRecipe;
            int bestCity = WorldState.NoCity;
            long bestProfit = 0;

            for (int resource = 0; resource < world.ResourceCount; resource++)
            {
                long open = world.MarketUnmetMilli[resource] - PlannedWorldwideMilli(world, resource);
                if (open <= 0 || world.OfferMilli[stockBase + resource] > 0)
                {
                    continue;
                }

                ProductionReport.CollectMakers(definition, resource, _makers);
                for (int i = 0; i < _makers.Count; i++)
                {
                    int recipe = _makers[i];
                    long profit = definition.Kinds[recipe] == RecipeKind.Energy ? 0 : ProfitMilli(definition, world, recipe, Permille);
                    if (profit <= bestProfit || MissingInput(definition, world, country, recipe, Permille) != NoResource)
                    {
                        continue;
                    }

                    int recipeChoice = WorldState.NoRecipe;
                    int city = WorldState.NoCity;
                    long gain = 0;
                    FindCity(definition, world, country, recipe, resource, ref recipeChoice, ref city, ref gain);
                    if (city != WorldState.NoCity && gain <= open)
                    {
                        bestRecipe = recipe;
                        bestCity = city;
                        bestProfit = profit;
                    }
                }
            }

            return Place(definition, world, country, bestRecipe, bestCity);
        }

        private static long PlannedWorldwideMilli(WorldState world, int resource)
        {
            long planned = 0;
            for (int country = 0; country < world.CountryCount; country++)
            {
                planned += world.PlannedOutputMilli[country * world.ResourceCount + resource];
            }

            return planned;
        }

        // Enerji, eklenecek talebe de yetmiyorsa önce şebekeye, sonra santrale bakılır: docs/AI.md 2.2.3 ve 2.4.3.
        private static Outcome SupplyEnergy(EconomyDefinition definition, WorldState world, int country, long extraDemandMilli)
        {
            long demand = world.EnergyPeopleDemandMilli[country] + world.EnergyFactoryDemandMilli[country] + extraDemandMilli;
            long produced = world.EnergyProducedMilli[country] + world.PlannedEnergyMilli[country];
            long capacity = world.GridCapacityMilli[country];
            long delivered = Math.Min(produced, capacity);
            delivered -= delivered * world.GridLossPermille[country] / Permille;
            if (delivered >= demand)
            {
                return Outcome.NotNeeded;
            }

            if (produced >= capacity)
            {
                return UpgradeGrid(definition, world, country);
            }

            int bestRecipe = WorldState.NoRecipe;
            int bestCity = WorldState.NoCity;
            long bestGain = 0;
            for (int recipe = 0; recipe < definition.RecipeCount; recipe++)
            {
                if (definition.Kinds[recipe] == RecipeKind.Energy
                    && definition.RecipeBuilding[recipe] != WorldState.NoBuilding
                    && MissingInput(definition, world, country, recipe, Permille) == NoResource)
                {
                    FindCity(definition, world, country, recipe, NoResource, ref bestRecipe, ref bestCity, ref bestGain);
                }
            }

            return Place(definition, world, country, bestRecipe, bestCity);
        }

        private static Outcome UpgradeGrid(EconomyDefinition definition, WorldState world, int country)
        {
            if (EnergyCommands.IsGridAtMax(definition, world, country))
            {
                return Outcome.Blocked;
            }

            if (EnergyCommands.TryUpgradeGrid(definition, world, country))
            {
                return Outcome.Built;
            }

            long budget = world.Money[country] - ReserveMilli(definition, world, country);
            if (budget <= 0)
            {
                return Outcome.NoMoney;
            }

            bool waiting = false;
            int next = world.GridLevel[country];
            for (int i = definition.GridMaterialStart[next]; i < definition.GridMaterialStart[next + 1]; i++)
            {
                waiting |= BuyMaterial(definition, world, country, definition.GridMaterialResource[i], OrderCosts.GridMaterialMilli(definition, world, country, i), ref budget);
            }

            return waiting ? Outcome.Waiting : Outcome.Blocked;
        }

        // Tesis en çok üreteceği şehre kurulur; eşitlikte listede önce gelen kalır.
        private static void FindCity(EconomyDefinition definition, WorldState world, int country, int recipe, int resource, ref int bestRecipe, ref int bestCity, ref long bestGain)
        {
            int building = definition.RecipeBuilding[recipe];
            int end = world.CountryCityStart[country + 1];
            for (int i = world.CountryCityStart[country]; i < end; i++)
            {
                int city = world.CountryCities[i];
                if (Rebellions.IsCityStopped(world, city)
                    || FacilityCommands.UsedSlots(world, city) >= FacilityCommands.SlotCount(world, city)
                    || FacilityCommands.CheckPlacement(definition, world, city, building) != BuildBlock.None)
                {
                    continue;
                }

                long gain = NewOutputMilli(definition, world, city, building, recipe, resource);
                if (gain > bestGain)
                {
                    bestRecipe = recipe;
                    bestCity = city;
                    bestGain = gain;
                }
            }
        }

        // Yeni tesisin bu şehirde birinci seviyedeki günlük üretimi; santralde enerji. Yer seçiminde enerji oranı her şehirde aynıdır, sayılmaz.
        private static long NewOutputMilli(EconomyDefinition definition, WorldState world, int city, int building, int recipe, int resource)
        {
            RecipeKind kind = definition.Kinds[recipe];
            if (kind == RecipeKind.Energy)
            {
                return definition.EnergyMilliPerDay[recipe] * EconomySimulator.InputSpeedPermille(definition, world, city, building, FirstLevel, Permille) / Permille;
            }

            BalanceData balance = definition.Balance;
            int work = EconomySimulator.WorkPermille(balance, world, city, kind, Permille);
            int speed = EconomySimulator.InputSpeedPermille(definition, world, city, building, FirstLevel, work);
            int kombina = kind == RecipeKind.Factory ? FacilityCommands.LinkCount(definition, world, city, building) * balance.KombinaPermillePerLink : 0;
            int output = ProductionReport.FindOutput(definition, recipe, resource);
            return definition.OutputMilliPerDay[output] * EconomySimulator.OutputSpeedPermille(kind, speed, kombina) / Permille;
        }

        // Kurulu tesisin ana ürününden seviyesi ve yatağıyla günlük üretimi.
        private static long OutputMilli(EconomyDefinition definition, WorldState world, int slot, int recipe)
        {
            int speed = EconomySimulator.InputSpeedPermille(definition, world, world.FacilityCity[slot], world.FacilityBuilding[slot], world.FacilityLevel[slot], Permille);
            return definition.OutputMilliPerDay[definition.OutputStart[recipe]] * speed / Permille;
        }

        // Fabrikada enerji yeni tesise de yetmeli; para kurulumdan sonra yedeğin altına inmemeli; malzeme eksikse alınır: docs/AI.md 2.4.
        private static Outcome Place(EconomyDefinition definition, WorldState world, int country, int recipe, int city)
        {
            if (recipe == WorldState.NoRecipe)
            {
                return Outcome.Blocked;
            }

            if (definition.Kinds[recipe] == RecipeKind.Factory)
            {
                Outcome energy = SupplyEnergy(definition, world, country, definition.Balance.FactoryEnergyNeedMilli);
                if (energy != Outcome.NotNeeded)
                {
                    return energy;
                }
            }

            int building = definition.RecipeBuilding[recipe];
            long budget = world.Money[country] - ReserveMilli(definition, world, country) - OrderCosts.BuildMoneyMilli(definition, world, city, building);
            if (budget < 0)
            {
                return Outcome.NoMoney;
            }

            if (FacilityCommands.CheckBuild(definition, world, country, city, building) == BuildBlock.NoMaterials)
            {
                bool waiting = false;
                for (int i = definition.BuildingMaterialStart[building]; i < definition.BuildingMaterialStart[building + 1]; i++)
                {
                    waiting |= BuyMaterial(definition, world, country, definition.BuildingMaterialResource[i], OrderCosts.BuildMaterialMilli(definition, world, city, i), ref budget);
                }

                return waiting ? Outcome.Waiting : Outcome.Blocked;
            }

            return FacilityCommands.TryBuild(definition, world, country, city, building, recipe) >= 0 ? Outcome.Built : Outcome.Blocked;
        }

        // Stokta ve yolda olandan fazlası alınır. Malzeme hâlâ eksik ama yoldaysa true döner.
        private static bool BuyMaterial(EconomyDefinition definition, WorldState world, int country, int resource, long needMilli, ref long budget)
        {
            int index = country * world.ResourceCount + resource;
            long missing = needMilli - world.Stock[index] - world.InTransitMilli[index];
            if (missing > 0 && budget > 0)
            {
                long before = world.Money[country];
                EconomySimulator.BuyNearest(definition, world, country, resource, missing, budget);
                budget -= before - world.Money[country];
            }

            return world.Stock[index] < needMilli && world.InTransitMilli[index] > 0;
        }

        private static long ReserveMilli(EconomyDefinition definition, WorldState world, int country)
        {
            return definition.Balance.AiReserveIncomeDays * world.CountryTaxIncomeMilli[country];
        }

        // Ürünün pazar değeri eksi girdinin, yedek parçanın ve makinenin günlük payı: docs/AI.md 2.4.1.
        private static long ProfitMilli(EconomyDefinition definition, WorldState world, int recipe, int speedPermille)
        {
            long profit = 0;
            for (int output = definition.OutputStart[recipe]; output < definition.OutputStart[recipe + 1]; output++)
            {
                profit += definition.OutputMilliPerDay[output] * speedPermille / Permille * world.PriceMilli[definition.OutputResource[output]] / OneUnit;
            }

            for (int input = definition.InputStart[recipe]; input < definition.InputStart[recipe + 1]; input++)
            {
                profit -= definition.InputMilliPerDay[input] * speedPermille / Permille * world.PriceMilli[definition.InputResource[input]] / OneUnit;
            }

            if (definition.Kinds[recipe] == RecipeKind.Factory)
            {
                BalanceData balance = definition.Balance;
                profit -= balance.FactorySpareMilli * world.PriceMilli[definition.Spare] / OneUnit;
                profit -= definition.ResourceScale[definition.Machine] * world.PriceMilli[definition.Machine] / balance.MachineLifeDays;
            }

            return profit;
        }

        // Stokta bir günlük girdisi, kendi üretimi veya yolu açık bir satıcısı olmayan ilk girdi; hepsi varsa NoResource.
        private static int MissingInput(EconomyDefinition definition, WorldState world, int country, int recipe, int speedPermille)
        {
            int stockBase = country * world.ResourceCount;
            for (int input = definition.InputStart[recipe]; input < definition.InputStart[recipe + 1]; input++)
            {
                int resource = definition.InputResource[input];
                int index = stockBase + resource;
                long need = definition.InputMilliPerDay[input] * speedPermille / Permille;
                if (world.Stock[index] < need && world.DailyProduced[index] == 0 && !HasSeller(definition, world, country, resource))
                {
                    return resource;
                }
            }

            return NoResource;
        }

        private static bool HasSeller(EconomyDefinition definition, WorldState world, int buyer, int resource)
        {
            for (int seller = 0; seller < world.CountryCount; seller++)
            {
                if (seller != buyer
                    && world.OfferMilli[seller * world.ResourceCount + resource] > 0
                    && CountryRoutes.Route(definition, world, buyer, seller) != CountryRoutes.NoRoute)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
