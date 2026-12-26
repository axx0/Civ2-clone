namespace Model.Core
{
    /// <summary>
    /// The settings that can be switched on and off in the Graphic Options dialog.
    /// Each interface says which of them its game has and in which order (see IUserInterface.GraphicOptionSettings).
    /// </summary>
    public enum GraphicOption
    {
        ThroneRoom,
        DiplomacyScreen,
        AnimatedHeralds,
        CivilopediaForAdvances,
        HighCouncil,
        WonderMovies,
        AnimatedUnits,
        AnimatedTerrain
    }

    public class Options
    {
        public Options()
        {
            
        }
        public Options(GameInitializationConfig config)
        {
            SimplifiedCombat = config.SimplifiedCombat;
            Bloodlust = config.Bloodlust;
            DontRestartIfEliminated = config.DontRestartEliminatedPlayers;
            FlatEarth = config.FlatWorld;

            // A new game starts with sound effects on (saved games keep their own setting)
            SoundEffects = true;
        }

        // START GAME RULES
        public bool SimplifiedCombat { get; private set; }
        public bool Bloodlust { get; private set; }
        public bool DontRestartIfEliminated { get; private set; }
        public bool FlatEarth { get; private set; }

        // GAME OPTIONS
        public bool Music { get; set; }
        public bool SoundEffects { get; set; }
        public bool CheatMenu { get; set; }
        public bool AlwaysWaitAtEndOfTurn { get; set; }
        public bool AutosaveEachTurn { get; set; }
        public bool ShowEnemyMoves { get; set; }
        public bool NoPauseAfterEnemyMoves { get; set; }
        public bool FastPieceSlide { get; set; }
        public bool InstantAdvice { get; set; }
        public bool TutorialHelp { get; set; }
        public bool EnterClosestCityScreen { get; set; }
        public bool MoveUnitsWithoutMouse { get; set; }

        // GRAPHICS OPTIONS
        public bool ThroneRoomGraphics { get; set; }
        public bool DiplomacyScreenGraphics { get; set; }
        public bool AnimatedHeralds { get; set; }
        public bool CivilopediaForAdvances { get; set; }
        public bool HighCouncil { get; set; }
        public bool WonderMovies { get; set; }

        // Test of Time only. Kept just while the game runs, since the save layout of these two is not known yet.
        public bool AnimatedUnits { get; set; }
        public bool AnimatedTerrain { get; set; }

        /// <summary>
        /// "Enable throne room." in Game Options. Our own option: what it does is not decided yet, and it is not saved.
        /// </summary>
        public bool EnableThroneRoom { get; set; }

        // CITY REPORT OPTIONS
        public bool WarnWhenCityGrowthHalted { get; set; }
        public bool ShowCityImprovementsBuilt { get; set; }
        public bool ShowNonCombatUnitsBuilt { get; set; }
        public bool ShowInvalidBuildInstructions { get; set; }
        public bool AnnounceCitiesInDisorder { get; set; }
        public bool AnnounceOrderRestored { get; set; }
        public bool AnnounceWeLoveKingDay { get; set; }
        public bool WarnWhenFoodDangerouslyLow { get; set; }
        public bool WarnWhenPollutionOccurs { get; set; }
        public bool WarnChangProductWillCostShields { get; set; } = true;
        public bool ZoomToCityNotDefaultAction { get; set; }

        /// <summary>
        /// Cheat mode was enabled in this game (permanent). The Cheat menu itself is <see cref="CheatMenu"/>.
        /// </summary>
        public bool CheatMode { get; set; }
        public bool Grid { get; set; }
        public bool ScoringComplete { get; set; }
        public bool ScenarioFile { get; set; }
        public bool ScenarioFlagToggled { get; set; }

        public Options(bool[] optionsArray)
        {
            SimplifiedCombat = optionsArray[0];
            Bloodlust = optionsArray[1];
            DontRestartIfEliminated = optionsArray[2];
            FlatEarth = optionsArray[3];
            Music = optionsArray[4];
            SoundEffects = optionsArray[5];
            Grid = optionsArray[6];
            EnterClosestCityScreen = optionsArray[7];
            MoveUnitsWithoutMouse = optionsArray[8];
            TutorialHelp = optionsArray[9];
            InstantAdvice = optionsArray[10];
            FastPieceSlide = optionsArray[11];
            NoPauseAfterEnemyMoves = optionsArray[12];
            ShowEnemyMoves = optionsArray[13];
            AutosaveEachTurn = optionsArray[14];
            AlwaysWaitAtEndOfTurn = optionsArray[15];
            CheatMenu = optionsArray[16];
            WonderMovies = optionsArray[17];
            ThroneRoomGraphics = optionsArray[18];
            DiplomacyScreenGraphics = optionsArray[19];
            CivilopediaForAdvances = optionsArray[20];
            HighCouncil = optionsArray[21];
            AnimatedHeralds = optionsArray[22];
            CheatMode = optionsArray[23];
            ScoringComplete = optionsArray[24];
            ScenarioFile = optionsArray[25];
            ScenarioFlagToggled = optionsArray[26];
            WarnWhenCityGrowthHalted = optionsArray[27];
            ShowCityImprovementsBuilt = optionsArray[28];
            ShowNonCombatUnitsBuilt = optionsArray[29];
            ShowInvalidBuildInstructions = optionsArray[30];
            AnnounceCitiesInDisorder = optionsArray[31];
            AnnounceOrderRestored = optionsArray[32];
            AnnounceWeLoveKingDay = optionsArray[33];
            WarnWhenFoodDangerouslyLow = optionsArray[34];
            WarnWhenPollutionOccurs = optionsArray[35];
            WarnChangProductWillCostShields = optionsArray[36];
            ZoomToCityNotDefaultAction = optionsArray[37];
        }
    }
}

