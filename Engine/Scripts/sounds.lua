-- Built-in sounds (the hardcoded sounds of Civ2 MGE). Replaces Sounds.json.
--
-- The game runs this file and reads the table in the global "soundConfig". A scenario can change any of this
-- with its own sounds.lua next to its RULES.txt. It sets soundConfig the same way and only needs the entries it changes;
-- they replace the ones here per event, domain, unit and improvement. A ToT @SOUNDS line in RULES.txt replaces
-- the main (repeated) part of that unit's Attack and AttackAir sounds.
--
-- A sound is either
--   "FILE"                                    one file, played once
--   { start = "A", loop = "B", stop = "C" }   A once, B once per attack animation cycle, C once
--   { start = "A", sound = "B", stop = "C" }  the same, but B played once
-- Every part is optional. "" means no sound (e.g. a scenario switching a built-in sound off).
-- ".wav" is added when a file name has no extension. Files are looked for in the scenario's "Sound" folder,
-- the scenario folder, then the game's "Sound" folder.
--
-- The global "tot" is true for ToT rules. It picks the improvement IDs: ToT has Transporter at ID 35.
--
-- Unit events: Attack, AttackAir (the defender is an air unit), Died, OutOfFuel, LostAtSea, ArrivedInCity, Spy
-- Units without their own entry (e.g. Extra Land/Ship/Air and new ToT units) use their domain's sounds.

local cheers = { "cheers1", "cheers2", "cheers3" }

-- Sounds that don't depend on the unit
local events = {
  Move = "MOVPIECE",
  IllegalMove = "NEG1",           -- unit with 0 attack attacking, zone of control, can't attack air units
  CityBuilt = "BLDCITY",          -- a new city is founded
  CityCaptured = "BARRACKS",      -- a city is captured or lost
  CityWindowClosed = "MOVPIECE",  -- the city window is closed
  CityButton = "MOVPIECE",        -- a button in the city window
  SellImprovement = "SELL",       -- an improvement is sold in the city
  SellRefused = "NEG1",           -- selling refused
  CivilDisorder = "CIVDISOR",     -- a city falls into civil disorder
  Purchase = "POS1",              -- production is bought in the city window
  NewGovernment = "NEWGOVT",      -- the newspaper announces a new government
}

-- Improvement sounds by ID (the position in @IMPROVE in RULES.TXT), MGE rules.
-- A list plays one of its files at random. ID 38 is the "(Capitalization)" placeholder and has no sound.
local mgeImprovements = {
  [1] = cheers,                 -- Palace
  [2] = "BARRACKS",             -- Barracks
  [3] = cheers,                 -- Granary
  [4] = cheers,                 -- Temple
  [5] = cheers,                 -- MarketPlace
  [6] = cheers,                 -- Library
  [7] = cheers,                 -- Courthouse
  [8] = cheers,                 -- City Walls
  [9] = "AQUEDUCT",             -- Aqueduct
  [10] = "NEWBANK",             -- Bank
  [11] = "CATHEDRL",            -- Cathedral
  [12] = cheers,                -- University
  [13] = cheers,                -- Mass Transit
  [14] = cheers,                -- Colosseum
  [15] = cheers,                -- Factory
  [16] = cheers,                -- Manufacturing Plant
  [17] = cheers,                -- SDI Defense
  [18] = cheers,                -- Recycling Center
  [19] = cheers,                -- Power Plant
  [20] = cheers,                -- Hydro Plant
  [21] = cheers,                -- Nuclear Plant
  [22] = "STKMARKT",            -- Stock Exchange
  [23] = cheers,                -- Sewer System
  [24] = cheers,                -- Supermarket
  [25] = cheers,                -- Superhighways
  [26] = cheers,                -- Research Lab
  [27] = cheers,                -- SAM Missile Battery
  [28] = cheers,                -- Coastal Fortress
  [29] = cheers,                -- Solar Plant
  [30] = cheers,                -- Harbor
  [31] = cheers,                -- Offshore Platform
  [32] = cheers,                -- Airport
  [33] = cheers,                -- Police Station
  [34] = cheers,                -- Port Facility
  [35] = "BLDSPCSH",            -- SS Structural
  [36] = "BLDSPCSH",            -- SS Component
  [37] = "BLDSPCSH",            -- SS Module
  [39] = "NEWONDER",            -- Pyramids
  [40] = "NEWONDER",            -- Hanging Gardens
  [41] = "NEWONDER",            -- Colossus
  [42] = "NEWONDER",            -- Lighthouse
  [43] = "NEWONDER",            -- Great Library
  [44] = "NEWONDER",            -- Oracle
  [45] = "NEWONDER",            -- Great Wall
  [46] = "NEWONDER",            -- Sun Tzu's War Academy
  [47] = "NEWONDER",            -- King Richard's Crusade
  [48] = "NEWONDER",            -- Marco Polo's Embassy
  [49] = "NEWONDER",            -- Michelangelo's Chapel
  [50] = "NEWONDER",            -- Copernicus' Observatory
  [51] = "NEWONDER",            -- Magellan's Expedition
  [52] = "NEWONDER",            -- Shakespeare's Theatre
  [53] = "NEWONDER",            -- Leonardo's Workshop
  [54] = "NEWONDER",            -- J. S. Bach's Cathedral
  [55] = "NEWONDER",            -- Isaac Newton's College
  [56] = "NEWONDER",            -- Adam Smith's Trading Co.
  [57] = "NEWONDER",            -- Darwin's Voyage
  [58] = "NEWONDER",            -- Statue of Liberty
  [59] = "NEWONDER",            -- Eiffel Tower
  [60] = "NEWONDER",            -- Women's Suffrage
  [61] = "NEWONDER",            -- Hoover Dam
  [62] = "NEWONDER",            -- Manhattan Project
  [63] = "NEWONDER",            -- United Nations
  [64] = "NEWONDER",            -- Apollo Program
  [65] = "NEWONDER",            -- SETI Program
  [66] = "NEWONDER",            -- Cure for Cancer
}

-- Improvement sounds by ID for ToT rules (the @IMPROVE list of ToT Original; Scifi has the same IDs with other names).
-- ToT has Transporter at ID 35, so everything from SS Structural onwards is one higher than in MGE.
local totImprovements = {
  [1] = cheers,                 -- Palace
  [2] = "BARRACKS",             -- Barracks
  [3] = cheers,                 -- Granary
  [4] = cheers,                 -- Temple
  [5] = cheers,                 -- MarketPlace
  [6] = cheers,                 -- Library
  [7] = cheers,                 -- Courthouse
  [8] = cheers,                 -- City Walls
  [9] = "AQUEDUCT",             -- Aqueduct
  [10] = "NEWBANK",             -- Bank
  [11] = "CATHEDRL",            -- Cathedral
  [12] = cheers,                -- University
  [13] = cheers,                -- Mass Transit
  [14] = cheers,                -- Colosseum
  [15] = cheers,                -- Factory
  [16] = cheers,                -- Manufacturing Plant
  [17] = cheers,                -- SDI Defense
  [18] = cheers,                -- Recycling Center
  [19] = cheers,                -- Power Plant
  [20] = cheers,                -- Hydro Plant
  [21] = cheers,                -- Nuclear Plant
  [22] = "STKMARKT",            -- Stock Exchange
  [23] = cheers,                -- Sewer System
  [24] = cheers,                -- Supermarket
  [25] = cheers,                -- Superhighways
  [26] = cheers,                -- Research Lab
  [27] = cheers,                -- SAM Missile Battery
  [28] = cheers,                -- Coastal Fortress
  [29] = cheers,                -- Solar Plant
  [30] = cheers,                -- Harbor
  [31] = cheers,                -- Offshore Platform
  [32] = cheers,                -- Airport
  [33] = cheers,                -- Police Station
  [34] = cheers,                -- Port Facility
  -- 35 Transporter: no sound
  [36] = "BLDSPCSH",            -- SS Structural
  [37] = "BLDSPCSH",            -- SS Component
  [38] = "BLDSPCSH",            -- SS Module
  -- 39 (Capitalization): no sound
  [40] = "NEWONDER",            -- Pyramids
  [41] = "NEWONDER",            -- Hanging Gardens
  [42] = "NEWONDER",            -- Colossus
  [43] = "NEWONDER",            -- Lighthouse
  [44] = "NEWONDER",            -- Great Library
  [45] = "NEWONDER",            -- Oracle
  [46] = "NEWONDER",            -- Great Wall
  [47] = "NEWONDER",            -- Sun Tzu's War Academy
  [48] = "NEWONDER",            -- King Richard's Crusade
  [49] = "NEWONDER",            -- Marco Polo's Embassy
  [50] = "NEWONDER",            -- Michelangelo's Chapel
  [51] = "NEWONDER",            -- Copernicus' Observatory
  [52] = "NEWONDER",            -- Magellan's Expedition
  [53] = "NEWONDER",            -- Shakespeare's Theatre
  [54] = "NEWONDER",            -- Leonardo's Workshop
  [55] = "NEWONDER",            -- J. S. Bach's Cathedral
  [56] = "NEWONDER",            -- Isaac Newton's College
  [57] = "NEWONDER",            -- Adam Smith's Trading Co.
  [58] = "NEWONDER",            -- Darwin's Voyage
  [59] = "NEWONDER",            -- Statue of Liberty
  [60] = "NEWONDER",            -- Eiffel Tower
  [61] = "NEWONDER",            -- Women's Suffrage
  [62] = "NEWONDER",            -- Hoover Dam
  [63] = "NEWONDER",            -- Manhattan Project
  [64] = "NEWONDER",            -- United Nations
  [65] = "NEWONDER",            -- Apollo Program
  [66] = "NEWONDER",            -- SETI Program
  [67] = "NEWONDER",            -- Cure for Cancer
}

local domains = {
  Land = { Attack = "SWORDFGT" },
  Sea = { Attack = { loop = "MEDGUN", stop = "LARGEXPL" } },
  Air = { Attack = "DIVEBOMB", AttackAir = "AIRCOMBT", Died = "DIVCRASH", OutOfFuel = "ENGNSPUT" },
}

-- By unit type index (the order of @UNITS in RULES.txt)
local units = {
  [2] = { Attack = "SWORDFGT" },        -- Warriors
  [3] = { Attack = "SWORDFGT" },        -- Phalanx
  [4] = { Attack = "SWORDFGT" },        -- Archers
  [5] = { Attack = "SWORDFGT" },        -- Legion
  [6] = { Attack = "SWORDFGT" },        -- Pikemen
  [7] = { Attack = "INFANTRY" },        -- Musketeers
  [8] = { Attack = "MCHNGUNS" },        -- Fanatics
  [9] = { Attack = "INFANTRY" },        -- Partisans
  [10] = { Attack = "INFANTRY" },       -- Alpine Troops
  [11] = { Attack = "INFANTRY" },       -- Riflemen
  [12] = { Attack = "MCHNGUNS" },       -- Marines
  [13] = { Attack = "MCHNGUNS" },       -- Paratroopers
  [14] = { Attack = "MCHNGUNS" },       -- Mech. Inf.
  [15] = { Attack = "SWRDHORS" },       -- Horsemen
  [16] = { Attack = "SWRDHORS" },       -- Chariot
  [17] = { Attack = "ELEPHANT" },       -- Elephant
  [18] = { Attack = "SWRDHORS" },       -- Crusaders
  [19] = { Attack = "SWRDHORS" },       -- Knights
  [20] = { Attack = "CAVALRY" },        -- Dragoons
  [21] = { Attack = "CAVALRY" },        -- Cavalry
  [22] = { Attack = { loop = "MEDGUN", stop = "LARGEXPL" } },                      -- Armor
  [23] = { Attack = "CATAPULT" },       -- Catapult
  [24] = { Attack = { start = "FIRE---", loop = "MEDGUN", stop = "LARGEXPL" } },   -- Cannon
  [25] = { Attack = { start = "FIRE---", loop = "MEDGUN", stop = "LARGEXPL" } },   -- Artillery
  [26] = { Attack = { start = "FIRE---", loop = "MEDGUN", stop = "LARGEXPL" } },   -- Howitzer
  [27] = { Attack = "DIVEBOMB", AttackAir = "AIRCOMBT", Died = "DIVCRASH", OutOfFuel = "ENGNSPUT" },  -- Fighter
  [28] = { Attack = "DIVEBOMB", Died = "DIVCRASH", OutOfFuel = "ENGNSPUT" },                          -- Bomber
  [29] = { Attack = "HELISHOT", Died = "DIVCRASH" },                                                   -- Helicopter
  [30] = { Attack = "JETBOMB", AttackAir = "JETCOMBT", Died = "JETCRASH", OutOfFuel = "JETSPUTR" },   -- Stlth Ftr.
  [31] = { Attack = "JETBOMB", AttackAir = "JETCOMBT", Died = "JETCRASH", OutOfFuel = "JETSPUTR" },   -- Stlth Bmbr.
  [32] = { Attack = { loop = "BIGGUN", stop = "LARGEXPL" }, LostAtSea = "BOATSINK" },                 -- Trireme
  [33] = { Attack = { loop = "MEDGUN", stop = "LARGEXPL" } },                      -- Caravel
  [35] = { Attack = { loop = "MEDGUN", stop = "LARGEXPL" } },                      -- Frigate
  [36] = { Attack = { loop = "MEDGUN", stop = "LARGEXPL" } },                      -- Ironclad
  [37] = { Attack = { loop = "NAVBTTLE", stop = "LARGEXPL" } },                    -- Destroyer
  [38] = { Attack = { loop = "NAVBTTLE", stop = "LARGEXPL" } },                    -- Cruiser
  [39] = { Attack = { loop = "NAVBTTLE", stop = "LARGEXPL" } },                    -- AEGIS Cruiser
  [40] = { Attack = { loop = "NAVBTTLE", stop = "LARGEXPL" } },                    -- Battleship
  [41] = { Attack = "TORPEDOS" },                                                  -- Submarine
  [42] = { Attack = { loop = "MEDGUN", stop = "LARGEXPL" } },                      -- Carrier
  [44] = { Attack = "MISSILE", OutOfFuel = "JETSPUTR" },                           -- Cruise Msl.
  [45] = { Attack = "NUKEXPLO", OutOfFuel = "JETSPUTR" },                          -- Nuclear Msl.
  [46] = { Spy = "SPYSOUND" },                                                     -- Diplomat
  [47] = { Spy = "SPYSOUND" },                                                     -- Spy
  [48] = { ArrivedInCity = "MRKTPLCE" },                                           -- Caravan
  [49] = { ArrivedInCity = "DIESEL" },                                             -- Freight
  -- Settlers, Engineers, Galleon, Transport, Explorer: 0 attack, they get the IllegalMove sound
}

soundConfig = {
  events = events,
  domains = domains,
  units = units,
  improvements = tot and totImprovements or mgeImprovements,
}
