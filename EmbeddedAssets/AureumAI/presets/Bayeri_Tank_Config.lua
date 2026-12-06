---------------------------------------------------------------------
-- AureumAI - Preset: Bayeri (Stein Wand + Stahl Horn + Heilige Stange)
-- Como usar: copie este arquivo para USER_AI/H_Config.lua
---------------------------------------------------------------------

-- Geral e Combate
AggroHP                  = 0
AggroSP                  = 0
OldHomunType             = 2     -- 2 = Amistr (ajuste conforme seu homúnculo pré-S)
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
IdleWalkSP               = 20
IdleWalkDistance         = 3
UseCastleRoute           = 0
RelativeRoute            = 1
UseCastleDefend          = 1     -- Protege o dono usando Troca de Lugar (se ex-Amistr)
CastleDefendThreshold    = 3

-- Habilidades Ofensivas e AoE
AttackSkillReserveSP     = 250
AutoMobMode              = 2
AutoMobCount             = 2
AutoComboMode            = 0
AutoComboSkill           = 0
AutoComboSpheres         = 10
UseHomunSSkillChase      = 1
UseHomunSSkillAttack     = 1
AutoSkillDelay           = 200
AutoSkillLimit           = 100
AoEMaximizeTargets       = 1     -- Maximiza alvos de Heilige Stange
AshMaximizeTargets       = 0
AoEReserveSP             = 0
AoEFixedLevel            = 1
CastTimeRatio            = .80
ReapplyAttackDebuff      = 1
AttackDebuffReapplyDelay = 0

-- Bayeri (ativo)
UseBayeriStahlHorn       = 1     -- Chifre de Aço (Stahl Horn)
BayeriStahlHornLevel     = 5
UseBayeriHailegeStar     = 1     -- Lança Sagrada (Heilige Stange)
BayeriHailegeStarLevel   = 5
UseBayeriAngriffModus    = 0     -- Modo Ataque (0=off, 1=idle, 3=ASAP)
UseBayeriGoldenPherze    = 3     -- Brilho Dourado (Goldene Ferse: 1=idle, 3=ASAP)
UseBayeriSteinWand       = 3     -- Escudo Mágico (Stein Wand: 3=ASAP quando cercado)
BayeriSteinWandLevel     = 5
UseSteinWandSelfMob      = 2     -- Qtd. de mobs no Bayeri para ativar Stein Wand
UseSteinWandOwnerMob     = 2     -- Qtd. de mobs no dono para ativar Stein Wand
UseSteinWandTele         = 0     -- 1 = usa Stein Wand imediatamente ao teleportar
SteinWandTelePause       = 2500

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
UseSeraParalyze          = 0
SeraParalyzeLevel        = 5
UseSeraPoisonMist        = 0
SeraPoisonMistLevel      = 5
PoisonMistMode           = 0
UseSeraCallLegion        = 0
SeraCallLegionLevel      = 5
UseSeraPainkiller        = 0
PainkillerFriends        = 0
PainkillerFriendsSave    = 0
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
HealOwnerHP              = 50
UseAutoHeal              = 0
HealOwnerBreeze          = 0

-- Posicionamento, Kiting, Standby e Berserk
FollowStayBack           = 2
StationaryAggroDist      = 9
MobileAggroDist          = 10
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
UseBerserkMobbed         = 2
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
TankMonsterLimit         = 20
AssumeHomun              = 0
AttackLastFullSP         = 0
DanceMinSP               = 0
PVPmode                  = 0
LagReduction             = 0

-- Recursos Inteligentes AureumAI
DynamicBossMode           = 1
BossAutoMobCount          = 1
BossUseGraniticArmor      = 0
BossPriorityOnly          = 1
BossCastReact             = 1
BossCastReactCastle       = 1
BossCastReactSteinWand    = 1
BossCastReactSilentBreeze = 0
DynamicSPScale            = 1
SPScaleMidPercent         = 35
SPScaleLowPercent         = 18
SPScaleLowLevel           = 1
SmartPyroclastic          = 0
PyroclasticCustomDuration = 0
SmartObstacleAvoid        = 1
AvoidMVPMode              = 0
SurvivalRetreatHP         = 0
SurvivalResumeHP          = 55
AssistOwnerMode           = 0
EnableTelemetry           = 0
TelemetryInterval         = 60000

LastSavedDate            = "27/11/2026 00:00:00"
