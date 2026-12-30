---
--- The rules of the governments. Like improvements.lua, the values are effects added to each government, see
--- civ.core.GovernmentEffects. The numbers come from the Civ2 wiki (Government (Civ2), Tax rate (Civ2)).
--- Values that Rules.txt (@COSMIC) already has, like the support of the units, are read from there.
--- A scenario can have its own governments.lua, which is then used instead of this one.
---
-- Governments, as numbered in Rules.txt: 0 Anarchy, 1 Despotism, 2 Monarchy, 3 Communism, 4 Fundamentalism, 5 Republic, 6 Democracy

-- MaxRate: the highest percentage the tax, luxury and science rates can be set to
-- (Fundamentalism's lower effective science rate comes from Rules.txt)
civ.getGovernment(0).Effects.Add(civ.core.GovernmentEffects.MaxRate, 60)    -- Anarchy
civ.getGovernment(1).Effects.Add(civ.core.GovernmentEffects.MaxRate, 60)    -- Despotism
civ.getGovernment(2).Effects.Add(civ.core.GovernmentEffects.MaxRate, 70)    -- Monarchy
civ.getGovernment(3).Effects.Add(civ.core.GovernmentEffects.MaxRate, 80)    -- Communism
civ.getGovernment(4).Effects.Add(civ.core.GovernmentEffects.MaxRate, 80)    -- Fundamentalism
civ.getGovernment(5).Effects.Add(civ.core.GovernmentEffects.MaxRate, 80)    -- Republic
civ.getGovernment(6).Effects.Add(civ.core.GovernmentEffects.MaxRate, 100)   -- Democracy

-- NoCommerce: the cities collect no taxes and do no research, and their trade is lost (Anarchy)
civ.getGovernment(0).Effects.Add(civ.core.GovernmentEffects.NoCommerce, 1)  -- Anarchy

-- NoUpkeep: the improvements cost no upkeep (Anarchy)
civ.getGovernment(0).Effects.Add(civ.core.GovernmentEffects.NoUpkeep, 1)    -- Anarchy

-- Tithes: improvements (not wonders) that make citizens content give one gold per citizen they make content instead of costing
-- upkeep (Fundamentalism). Its science loss and its effective science rate come from Rules.txt (@COSMIC).
civ.getGovernment(4).Effects.Add(civ.core.GovernmentEffects.Tithes, 1)      -- Fundamentalism

-- Martial law (Happiness (Civ2) on the wiki): military units in a city make unhappy citizens content.
-- MartialLawPerUnit: citizens made content by each unit, MartialLawMaxUnits: how many units count
civ.getGovernment(0).Effects.Add(civ.core.GovernmentEffects.MartialLawPerUnit, 1)   -- Anarchy
civ.getGovernment(1).Effects.Add(civ.core.GovernmentEffects.MartialLawPerUnit, 1)   -- Despotism
civ.getGovernment(2).Effects.Add(civ.core.GovernmentEffects.MartialLawPerUnit, 1)   -- Monarchy
civ.getGovernment(3).Effects.Add(civ.core.GovernmentEffects.MartialLawPerUnit, 2)   -- Communism
for i = 0, 3 do
  civ.getGovernment(i).Effects.Add(civ.core.GovernmentEffects.MartialLawMaxUnits, 3)
end

-- Military units outside the cities (and the fortresses near them) make citizens of their home city unhappy.
-- UnhappyPerUnitAbroad: citizens made unhappy by each unit, FreeUnitsAbroad: units of a city that cause none
civ.getGovernment(5).Effects.Add(civ.core.GovernmentEffects.UnhappyPerUnitAbroad, 1)  -- Republic
civ.getGovernment(5).Effects.Add(civ.core.GovernmentEffects.FreeUnitsAbroad, 1)       -- Republic: the first unit is free
civ.getGovernment(6).Effects.Add(civ.core.GovernmentEffects.UnhappyPerUnitAbroad, 2)  -- Democracy

-- Revolution (Anarchy (Civ2) and Oedo year on the wiki): a civilization can choose the governments whose advance it knows
-- (Despotism always), never Anarchy. The numbers are the indexes of the advances (advances.lua).
civ.getGovernment(2).Effects.Add(civ.core.GovernmentEffects.RequiresAdvance, 54)   -- Monarchy needs Monarchy
civ.getGovernment(3).Effects.Add(civ.core.GovernmentEffects.RequiresAdvance, 15)   -- Communism needs Communism
civ.getGovernment(4).Effects.Add(civ.core.GovernmentEffects.RequiresAdvance, 31)   -- Fundamentalism needs Fundamentalism
civ.getGovernment(5).Effects.Add(civ.core.GovernmentEffects.RequiresAdvance, 71)   -- Republic needs The Republic
civ.getGovernment(6).Effects.Add(civ.core.GovernmentEffects.RequiresAdvance, 21)   -- Democracy needs Democracy
civ.getGovernment(0).Effects.Add(civ.core.GovernmentEffects.NotChoosable, 1)       -- Anarchy

-- Anarchy ends in an "Oedo year", every OedoCycle turns (the turns whose number divided by the cycle leaves OedoOffset),
-- and lasts at most MaxAnarchyTurns. The wiki doesn't say which turn numbers are Oedo years, change OedoOffset if they are others.
civ.getGovernment(0).Effects.Add(civ.core.GovernmentEffects.OedoCycle, 4)          -- Anarchy
civ.getGovernment(0).Effects.Add(civ.core.GovernmentEffects.OedoOffset, 0)         -- Anarchy
civ.getGovernment(0).Effects.Add(civ.core.GovernmentEffects.MaxAnarchyTurns, 5)    -- Anarchy

-- PoliceRelief: citizens fewer made unhappy by units abroad in a city with a Police Station (improvements.lua)
civ.getGovernment(6).Effects.Add(civ.core.GovernmentEffects.PoliceRelief, 1)          -- Democracy
