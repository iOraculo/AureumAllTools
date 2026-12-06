---------------------------------------------------------------------
-- AureumAI - Preset Transclasse: Amistr (Tanque + Fortaleza + Troca de Lugar)
-- Como usar: copie este arquivo para USER_AI/H_Config.lua
---------------------------------------------------------------------

-- Geral e Combate
AggroHP                  = 25
AggroSP                  = 0
OldHomunType             = 2     -- 2 = Amistr
UseSkillOnly             = 0
UseAttackSkill           = 1
OpportunisticTargeting   = 1
DoNotChase               = 0
UseDanceAttack           = 1     -- Passo lateral entre ataques básicos para aumentar ASPD
SuperPassive             = 0
FleeHP                   = 0
RescueOwnerLowHP         = 40
LiveMobID                = 0
AllowKS                  = 2     -- 0 = sem KS, 1 = KS no padrão, 2 = KS global (private)

-- Caminhada Ociosa e Castling
UseIdleWalk              = 0
IdleWalkSP               = 20
IdleWalkDistance         = 3
UseCastleRoute           = 0
RelativeRoute            = 1
UseCastleDefend          = 1     -- Usa Troca de Lugar quando vários monstros cercarem você
CastleDefendThreshold    = 3

-- Habilidades Ofensivas e AoE
AttackSkillReserveSP     = 0
AutoMobMode              = 0
AutoMobCount             = 2
AutoComboMode            = 0
AutoComboSkill           = 0
AutoComboSpheres         = 10
UseHomunSSkillChase      = 0
UseHomunSSkillAttack     = 0
AutoSkillDelay           = 300
AutoSkillLimit           = 100
AoEMaximizeTargets       = 0
AshMaximizeTargets       = 0
AoEReserveSP             = 0
AoEFixedLevel            = 0
CastTimeRatio            = .80
ReapplyAttackDebuff      = 0
AttackDebuffReapplyDelay = 0

-- Homúnculos S (desativados no servidor Transclasse)
UseDieterLavaSlide       = 0
DieterLavaSlideLevel     = 5
LavaSlideMode            = 0
UseDieterVolcanicAsh     = 0
UseDieterMagmaFlow       = 0
UseDieterGraniticArmor   = 0
UseDieterPyroclastic     = 0
DieterPyroclasticLevel   = 5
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

-- Buffs e Cura (Amistr: Fortaleza + Sede de Sangue)
UseDefensiveBuff         = 3     -- Fortaleza (Bulwark) ASAP
UseOffensiveBuff         = 3     -- Sede de Sangue (quando evoluído)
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
FollowStayBack           = 1
StationaryAggroDist      = 12
MobileAggroDist          = 7
StationaryMoveBounds     = 14
MobileMoveBounds         = 9
DoNotUseRest             = 0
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
UseBerserkMobbed         = 1
UseBerserkSkill          = 1
UseBerserkAttack         = 0
Berserk_SkillAlways      = 1
Berserk_Dance            = 1
Berserk_IgnoreMinSP      = 0
Berserk_ComboAlways      = 0

-- Avançado
SpawnDelay               = 0
ChaseSPPause             = 0
ChaseSPPauseSP           = -60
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
BossCastReact             = 1     -- Usa Troca de Lugar contra magia de MVP no dono
BossCastReactCastle       = 1
BossCastReactSteinWand    = 0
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
-- Habilidades Reformuladas AureumRO (Bioexplosão 9x9, S.B.R.44 5400%, Cura da Lif 1s)
UseVanilBioExplosion      = 1     -- 1 = Bioexplosão (8016) como prioridade #1 no Vanilmirth evoluído (reseta ao telar)
VanilBioExplosionLevel    = 3
VanilBioExplosionCooldown = 10000 -- 10s de recarga (resetada automaticamente ao telar)
UseFilirSBR44             = 1     -- 1 = S.B.R.44 (8012) como prioridade #1 no Filir evoluído (reseta ao telar)
FilirSBR44Level           = 3
FilirSBR44Cooldown        = 10000 -- 10s de recarga (resetada automaticamente ao telar)
AureumLifFastHeal         = 1     -- 1 = Cura pelas Mãos da Lif com recarga de 1s (sem poção no AureumRO)
EnableTelemetry           = 0
TelemetryInterval         = 60000

LastSavedDate            = "28/11/2026 00:00:00"
