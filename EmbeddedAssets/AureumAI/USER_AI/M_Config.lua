---------------------------------------------------------------------
-- AureumAI - Configuração do Assistente / Mercenário (M_Config.lua)
-- Baseado no AzzyAI 1.56
---------------------------------------------------------------------

-- ==================================================================
-- Opções Gerais de Combate
-- ==================================================================
AggroHP                  = 60    -- HP mínimo (%) para atacar proativamente
AggroSP                  = 0     -- SP mínimo (%) para atacar proativamente
OldHomunType             = 3     -- Reservado pelo configurador
UseSkillOnly             = -1    -- -1 = usa skills durante perseguição e combate
UseAttackSkill           = 1     -- 1 = ativa habilidades ofensivas
OpportunisticTargeting   = 0     -- 1 = troca de alvo por inimigo mais próximo
DoNotChase               = 0     -- 1 = não persegue inimigos
UseDanceAttack           = 0     -- 1 = ativa dance attack
SuperPassive             = 0     -- 1 = modo totalmente passivo
AttackLastHPSP           = 80    -- HP/SP mínimo para alvos TACT_ATTACK_LAST
UseIdleWalk              = 0     -- Modo de caminhada ociosa (0 = desativado)
IdleWalkSP               = 80    -- SP mínimo (%) para caminhada ociosa
IdleWalkDistance         = 4     -- Distância da caminhada ociosa
RelativeRoute            = 1     -- 1 = rota relativa ao dono
FleeHP                   = 0     -- HP (%) abaixo do qual foge/faz kiting

-- Controle de KS (Kill Steal)
-- 0 = Desativado (respeita proteção contra KS)
-- 1 = Ativado no padrão (KS_ALWAYS em MyTact[0])
-- 2 = Ativado globalmente (ignora proteção contra KS em todos os monstros)
AllowKS                  = 0

-- ==================================================================
-- Opções de Habilidades Ofensivas e AoE
-- ==================================================================
AttackSkillReserveSP     = 0     -- SP reservado antes de usar skills ofensivas
AutoMobMode              = 2     -- 0 = off, 1 = só mobs agressivos, 2 = todos os mobs
AutoMobCount             = 2     -- Qtd. mínima de monstros para disparar skill em área
AutoComboMode            = 1
AutoComboSkill           = 0
AutoComboSpheres         = 10
UseAutoPushback          = 0     -- 1 = empurra monstros próximos (Flecha Repulsora / Armadilha)
AutoPushbackThreshold    = 2     -- Distância (células) para ativar empurrão
UseHomunSSkillChase      = 1
UseHomunSSkillAttack     = 1
AutoSkillDelay           = 400   -- Atraso mínimo (ms) entre conjurações
AutoSkillLimit           = 100   -- Limite padrão de skills por alvo
AoEMaximizeTargets       = 1     -- 1 = escolhe o melhor alvo/célula para habilidades em área
AoEReserveSP             = 0
AoEFixedLevel            = 0
CastTimeRatio            = .80   -- Proporção do tempo de conjuração variável
ReapplyAttackDebuff      = 1     -- 1 = reaplica debuffs em lutas longas
AttackDebuffReapplyDelay = 0     -- 0 = usa a duração padrão da skill

-- ==================================================================
-- Opções de Buffs Automáticos (0=off, 1=ocioso, 2=berserk, 3=ASAP)
-- ==================================================================
UseDefensiveBuff         = 1     -- Bloqueio / Aparar Golpe / Escudo Refletor
UseOffensiveBuff         = 1     -- Rapidez com Lança / Espada / Arco
UseProvokeOwner          = 1     -- Provocar no dono
UseProvokeSelf           = 0     -- Provocar em si mesmo
UseSacrificeOwner        = 0     -- Redenção no dono
UseAutoMag               = 0     -- Magnificat automático (Arqueiro Nv. 4)
UseAutoSight             = 1     -- Chama Reveladora automática
DefensiveBuffOwnerHP     = 0     -- HP (%) do dono para buff defensivo (0 = ignora limite de HP)
DefensiveBuffOwnerMobbed = 0     -- Qtd. mínima de mobs no dono para buff defensivo
ProvokeOwnerMobbed       = 0
UseBlessingOwner         = 1     -- Bênção no dono
UseBlessingSelf          = 0     -- Bênção em si mesmo
UseIncAgiSelf            = 0     -- Aumentar Agilidade em si mesmo
UseIncAgiOwner           = 1     -- Aumentar Agilidade no dono
UseKyrieSelf             = 0     -- Kyrie Eleison em si mesmo
UseKyrieOwner            = 0     -- Kyrie Eleison no dono

-- ==================================================================
-- Movimentação e Posicionamento
-- ==================================================================
FollowStayBack           = 2
StationaryAggroDist      = 12
MobileAggroDist          = 7
StationaryMoveBounds     = 14
MobileMoveBounds         = 9
DoNotUseRest             = 0
RestXOff                 = -2
RestYOff                 = 0
MoveSticky               = 0
MoveStickyFight          = 0
DoNotAttackMoving        = 0

-- ==================================================================
-- Opções de Kiting
-- ==================================================================
KiteMonsters             = 0
KiteBounds               = 10
KiteStep                 = 5
KiteParanoidStep         = 2
KiteThreshold            = 3
KiteParanoidThreshold    = 2
KiteParanoid             = 0
ForceKite                = 0

-- ==================================================================
-- Comportamento em Standby (Ctrl+T)
-- ==================================================================
DefendStandby            = 0
StickyStandby            = 1

-- ==================================================================
-- Temporizadores e Modo Berserk
-- ==================================================================
SpawnDelay               = 0
AttackTimeLimit          = 10000
ChaseSPPause             = 0
ChaseSPPauseSP           = 0
ChaseSPPauseTime         = 0
UseBerserkMobbed         = 0
UseBerserkSkill          = 0
UseBerserkAttack         = 0
Berserk_SkillAlways      = 0
Berserk_Dance            = 0
Berserk_IgnoreMinSP      = 0

-- ==================================================================
-- Opções Diversas
-- ==================================================================
StandbyFriending         = 1
MirAIFriending           = 1
TankMonsterLimit         = 4
AssumeHomun              = 1     -- 1 = reconhece automaticamente o homúnculo do mesmo dono como amigo
AutoDetectPlant          = 1     -- 1 = detecta automaticamente plantas/monstros imóveis
RescueOwnerLowHP         = 0
AttackLastFullSP         = 0
PVPmode                  = 0     -- 0 = desligado, 1 = defesa/revidar (@pk), 2 = agressivo (ataca rivais na tela)
LagReduction             = 0
LiveMobID                = 0

-- ==================================================================
-- Recursos Inteligentes AureumAI
-- ==================================================================
DynamicBossMode          = 1     -- 1 = reduz limiar de AoE quando um MVP (TACT_ATTACK_TOP) está na tela
BossAutoMobCount         = 1     -- Alvos mínimos para AoE em presença de MVP
BossPriorityOnly         = 0     -- 1 = prioriza manter foco no MVP durante perseguição
SmartObstacleAvoid       = 1     -- 1 = tenta desvio lateral inteligente (CW/CCW) ao travar em obstáculos
AvoidMVPMode             = 0     -- 0 = ataca MVPs normalmente, 1 = congela totalmente ao ver MVP (proteção de teleporte), 2 = apenas ignora MVPs
SurvivalRetreatHP        = 0     -- 0 = off; >0 = recua para junto do dono se HP cair abaixo desta %
SurvivalResumeHP         = 55    -- % de HP para retornar ao combate após recuo
AssistOwnerMode          = 0     -- 1 = Modo Guarda-Costas: foca apenas o alvo do dono ou monstros que atacarem vocês
DefendOwnerFirst         = 0     -- 1 = Prioriza imediatamente qualquer monstro/rival que esteja batendo em você

-- ==================================================================
-- Classe do Mercenário Clássico & Espíritos do Espiritualista (AureumRO)
-- AureumMercClass: 0 = Auto | 1 = Arqueiro | 2 = Espadachim | 3 = Lanceiro | 4 = Suporte
-- AureumSpiritType: 0 = Mercenário clássico | 1 = Cavaleiro | 2 = Templário
--                   3 = Bruxo (AoE)         | 4 = Sacerdote | 5 = Caçador
-- ==================================================================
AureumMercClass          = 0     -- Fallback de classe para Mercenários clássicos em servidores private
AureumSpiritType         = 0     -- Tipo do Espírito do Espiritualista (0 = mercenário clássico)
SpiritSkillDelay         = 1500  -- Intervalo mínimo (ms) entre skills ofensivas do Espírito
SpiritKnightProvoke      = 1     -- Cavaleiro: Provocar em monstros atacando o dono / prioritários
SpiritKnightBrandish     = 1     -- Cavaleiro: Brandir Lança (Nv. 10)
SpiritCrusDevotion       = 1     -- Templário: Redenção automática no dono
SpiritCrusAutoGuard      = 1     -- Templário: Bloqueio automático
SpiritCrusReflect        = 1     -- Templário: Escudo Refletor automático
SpiritCrusDefender       = 1     -- Templário: Aura Sagrada automática
SpiritWizStormGust       = 1     -- Bruxo: Nevasca (Nv. 10)
SpiritWizMeteor          = 1     -- Bruxo: Chuva de Meteoros (Nv. 10)
SpiritWizVermilion       = 1     -- Bruxo: Ira de Thor (Nv. 10)
SpiritWizHeavenDrive     = 1     -- Bruxo: Fúria da Terra (Nv. 5)
SpiritWizPriority        = 0     -- 0=Rotação, 1=Nevasca, 2=Meteoros, 3=Ira de Thor, 4=Fúria da Terra
SpiritPriestHeal         = 1     -- Sacerdote: Curar dono quando HP < HealOwnerHP
HealOwnerHP              = 80    -- HP (%) do dono para o Espírito do Sacerdote curar
SpiritPriestBlessing     = 1     -- Sacerdote: Bênção automática no dono
SpiritPriestIncAgi       = 1     -- Sacerdote: Aumentar Agilidade automática no dono
SpiritPriestMagnificat   = 1     -- Sacerdote: Magnificat automático
SpiritPriestSanctuary    = 1     -- Sacerdote: Santuário aos pés do dono
SpiritSanctuaryHP        = 65    -- HP (%) do dono para o Sacerdote abrir Santuário
SpiritHunterWindWalk     = 1     -- Caçador: Caminho do Vento automático
SpiritHunterDoubleStrafe = 1     -- Caçador: Rajada de Flechas (Nv. 10)

EnableTelemetry          = 0     -- 1 = grava relatório de diagnóstico em data/AureumStats_M.txt
TelemetryInterval        = 60000 -- Intervalo (ms) entre gravações de telemetria

LastSavedDate            = "29/11/2026 00:00:00"