---------------------------------------------------------------------
-- AureumAI - Preset: Sera (Analgésico + Legião + Névoa Venenosa)
-- Como usar: copie este arquivo para USER_AI/H_Config.lua
---------------------------------------------------------------------

-- Geral e Combate
AggroHP                  = 20
AggroSP                  = 0
OldHomunType             = 2     -- Ajuste conforme seu homúnculo pré-S (1=Lif, 2=Amistr, 3=Filir, 4=Vanil)
UseSkillOnly             = 0
UseAttackSkill           = 1
OpportunisticTargeting   = 1
DoNotChase               = 0
UseDanceAttack           = 1
SuperPassive             = 0
FleeHP                   = 0
RescueOwnerLowHP         = 50
LiveMobID                = 0
AllowKS                  = 1     -- 0 = sem KS, 1 = KS no padrão, 2 = KS global (private)

-- Caminhada Ociosa e Castling
UseIdleWalk              = 0
IdleWalkSP               = 30
IdleWalkDistance         = 3
UseCastleRoute           = 0
RelativeRoute            = 1
UseCastleDefend          = 0
CastleDefendThreshold    = 4

-- Habilidades Ofensivas e AoE
AttackSkillReserveSP     = 200   -- Reserva SP para Analgésico (Painkiller)
AutoMobMode              = 2
AutoMobCount             = 2
AutoComboMode            = 0
AutoComboSkill           = 0
AutoComboSpheres         = 10
UseHomunSSkillChase      = 1
UseHomunSSkillAttack     = 1
AutoSkillDelay           = 250
AutoSkillLimit           = 100
AoEMaximizeTargets       = 1
AshMaximizeTargets       = 0
AoEReserveSP             = 0
AoEFixedLevel            = 1
CastTimeRatio            = .80
ReapplyAttackDebuff      = 1
AttackDebuffReapplyDelay = 0

-- Sera (ativo)
UseSeraParalyze          = 1     -- Agulha Paralisante
SeraParalyzeLevel        = 5
UseSeraPoisonMist        = 1     -- Névoa Venenosa
SeraPoisonMistLevel      = 5
PoisonMistMode           = 0     -- 0 = ofensivo em grupo, 1 = idle sob o dono, 3 = ASAP sob o dono
UseSeraCallLegion        = 1     -- Convocar Legião
SeraCallLegionLevel      = 5
UseSeraPainkiller        = 3     -- Analgésico no dono (3 = ASAP, 1 = ocioso)
PainkillerFriends        = 0     -- Altere para 1 ou 3 para aplicar Analgésico em amigos
PainkillerFriendsSave    = 0

-- Demais Homúnculos S
UseDieterLavaSlide       = 0
DieterLavaSlideLevel     = 10
LavaSlideMode            = 0
UseDieterVolcanicAsh     = 0
UseDieterMagmaFlow       = 0
UseDieterGraniticArmor   = 0
UseDieterPyroclastic     = 0
DieterPyroclasticLevel   = 10
UseEiraEraseCutter       = 0
EiraEraseCutterLevel     = 0
UseEiraXenoSlasher       = 0
EiraXenoSlasherLevel     = 0
UseEiraSilentBreeze      = 0
EiraSilentBreezeLevel    = 5
UseEiraOveredBoost       = 0
UseBayeriStahlHorn       = 0
BayeriStahlHornLevel     = 5
UseBayeriHailegeStar     = 0
BayeriHailegeStarLevel   = 5
UseBayeriAngriffModus    = 0
UseBayeriGoldenPherze    = 0
UseBayeriSteinWand       = 0
BayeriSteinWandLevel     = 5
UseSteinWandSelfMob      = 2
UseSteinWandOwnerMob     = 2
UseSteinWandTele         = 0
SteinWandTelePause       = 0
UseEleanorSonicClaw      = 0
EleanorSonicClawLevel    = 5
EleanorSilverveinLevel   = 5
EleanorMidnightLevel     = 5
EleanorDoNotSwitchMode   = 0

-- Buffs e Cura
UseDefensiveBuff         = 3
UseOffensiveBuff         = 0
UseSmartBulwark          = 1
DefensiveBuffOwnerMobbed = 0
UseProvokeOwner          = 0
ProvokeOwnerMobbed       = 3
LifEscapeLevel           = 5
FilirFlitLevel           = 1
FilirAccelLevel          = 1
AmiBulwarkLevel          = 5
HealSelfHP               = 50
HealOwnerHP              = 60
UseAutoHeal              = 0
HealOwnerBreeze          = 0

-- Posicionamento, Kiting, Standby e Berserk
FollowStayBack           = 2
StationaryAggroDist      = 9
MobileAggroDist          = 9
StationaryMoveBounds     = 14
MobileMoveBounds         = 8
DoNotUseRest             = 1
RestXOff                 = 2
RestYOff                 = 0
MoveSticky               = 0
MoveStickyFight          = 0
DoNotAttackMoving        = 0
KiteMonsters             = 0
KiteBounds               = 8
KiteStep                 = 5
KiteParanoidStep         = 2
KiteThreshold            = 3
KiteParanoidThreshold    = 2
KiteParanoid             = 0
ForceKite                = 0
UseAutoPushback          = 0
AutoPushbackThreshold    = 2
DefendStandby            = 1
StickyStandby            = 0
UseBerserkMobbed         = 3
UseBerserkSkill          = 1
UseBerserkAttack         = 0
Berserk_SkillAlways      = 1
Berserk_Dance            = 1
Berserk_IgnoreMinSP      = 0
Berserk_ComboAlways      = 0

-- Avançado
SpawnDelay               = 0
ChaseSPPause             = 0
ChaseSPPauseSP           = -50
ChaseSPPauseTime         = 2000
AttackTimeLimit          = 20000
StandbyFriending         = 1
MirAIFriending           = 0
UseAvoid                 = 0
TankMonsterLimit         = 10
AssumeHomun              = 0
AttackLastFullSP         = 0
DanceMinSP               = 0
PVPmode                  = 0
LagReduction             = 0

-- Recursos Inteligentes AureumAI
DynamicBossMode           = 1
BossAutoMobCount          = 1
BossUseGraniticArmor      = 0
BossPriorityOnly          = 0
BossCastReact             = 1
BossCastReactCastle       = 1
BossCastReactSteinWand    = 0
BossCastReactSilentBreeze = 0
DynamicSPScale            = 1
SPScaleMidPercent         = 40
SPScaleLowPercent         = 20
SPScaleLowLevel           = 1
SmartPyroclastic          = 0
PyroclasticCustomDuration = 0
SmartObstacleAvoid        = 1
AvoidMVPMode              = 0
SurvivalRetreatHP         = 20
SurvivalResumeHP          = 55
AssistOwnerMode           = 0
EnableTelemetry           = 0
TelemetryInterval         = 60000

LastSavedDate            = "27/11/2026 00:00:00"
