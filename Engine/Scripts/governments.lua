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
