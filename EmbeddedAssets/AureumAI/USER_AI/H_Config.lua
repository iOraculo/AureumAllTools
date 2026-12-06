---------------------------------------------------------------------
-- AureumAI - Configuração do Homúnculo (H_Config.lua)
-- Baseado no AzzyAI 1.56 - Perfil padrão otimizado para Dieter MVP
-- Todos os valores seguem o padrão numérico do AzzyAI (0 = desativado)
---------------------------------------------------------------------

-- ==================================================================
-- Opções Gerais e Comportamento de Combate
-- ==================================================================
AggroHP                  = 0     -- HP mínimo (%) para atacar proativamente (0 = sempre)
AggroSP                  = 0     -- SP mínimo (%) para atacar proativamente (0 = sempre)
OldHomunType             = 2     -- Tipo de homúnculo antigo (1=Lif, 2=Amistr, 3=Filir, 4=Vanilmirth)
UseSkillOnly             = 0     -- 0 = ataque normal + skills, 1 = apenas skills, -1 = skill durante perseguição
UseAttackSkill           = 1     -- 1 = permite usar habilidades ofensivas automaticamente
OpportunisticTargeting   = 1     -- 1 = troca de alvo se surgir um inimigo prioritário mais próximo
DoNotChase               = 0     -- 1 = não persegue inimigos (apenas ataca ao alcance)
UseDanceAttack           = 1     -- 1 = ativa dance attack (passo lateral entre ataques para aumentar ASPD)
SuperPassive             = 0     -- 1 = modo totalmente passivo (não ataca nada)
FleeHP                   = 0     -- HP (%) abaixo do qual o homúnculo tenta fugir/kiting
RescueOwnerLowHP         = 40    -- HP (%) do dono para ativar resgate automático
LiveMobID                = 0     -- 1 = grava MobID.lua em tempo real para o assistente

-- Controle de KS (Kill Steal) - ideal para servidores private
-- 0 = Desativado (respeita proteção contra KS usando KS_NEVER no padrão)
-- 1 = Ativado no padrão (KS_ALWAYS para monstros comuns, respeita táticas individuais de MVPs)
-- 2 = Ativado globalmente (ignora proteção contra KS em TODOS os monstros, inclusive MVPs)
AllowKS                  = 1

-- ==================================================================
-- Caminhada Ociosa (Idle Walk) e Troca de Lugar (Amistr)
-- ==================================================================
UseIdleWalk              = 0     -- 0=desativado, 1=órbita, 2=cruz, 3=retângulo, 4=aleatório, 5/6=rota
IdleWalkSP               = 20    -- SP mínimo (%) para realizar caminhada ociosa
IdleWalkDistance         = 3     -- Raio (em células) da caminhada ociosa
UseCastleRoute           = 0     -- 1 = usa Troca de Lugar (Castling) nas rotas absolutas
RelativeRoute            = 1     -- 1 = rota relativa à posição do dono, 0 = coordenadas absolutas
UseCastleDefend          = 0     -- 1 = usa Troca de Lugar quando o dono está cercado
CastleDefendThreshold    = 4     -- Peso mínimo de monstros no dono para ativar Troca de Lugar

-- ==================================================================
-- Habilidades Ofensivas, AoE e Combos
-- ==================================================================
AttackSkillReserveSP     = 0     -- SP reservado antes de usar skills ofensivas (0 = ideal para Transclasse e S)
AutoMobMode              = 2     -- 0 = desativado, 1 = conta apenas mobs agressivos, 2 = conta todos os mobs
AutoMobCount             = 1     -- Quantidade mínima de alvos para disparar skills em área (AoE)
AutoComboMode            = 0     -- 0 = desativado, 1 = conforme tática, 2 = sempre usar combos (Eleanor)
AutoComboSkill           = 0     -- Reservado pelo configurador do AzzyAI
AutoComboSpheres         = 10    -- Esferas mínimas para combos automáticos da Eleanor
UseHomunSSkillChase      = 0     -- 1 = usa skills de Homúnculo S durante perseguição
UseHomunSSkillAttack     = 1     -- 1 = usa skills de Homúnculo S durante o ataque
AutoSkillDelay           = 200   -- Atraso mínimo (ms) entre tentativas de conjuração
AutoSkillLimit           = 100   -- Limite padrão de skills por alvo
AoEMaximizeTargets       = 1     -- 1 = escolhe a célula/alvo que atinge o maior número de inimigos em AoE
AshMaximizeTargets       = 1     -- 1 = escolhe a melhor célula para Cinzas Vulcânicas (Volcanic Ash)
AoEReserveSP             = 0     -- 1 = reserva SP suficiente para uma conjuração da skill AoE
AoEFixedLevel            = 1     -- 1 = usa sempre o nível configurado na skill AoE
CastTimeRatio            = .80   -- Proporção estimada do tempo de conjuração variável (0.0 a 1.0)

-- Reaplicação automática de debuffs de ataque (ex: Cinzas Vulcânicas em MVPs longos)
-- 1 = ativado (reaplica automaticamente após expirar a duração), 0 = apenas 1 vez por alvo
ReapplyAttackDebuff      = 1
-- Intervalo (ms) para reaplicar debuff no mesmo alvo (0 = usa automaticamente a duração da skill)
AttackDebuffReapplyDelay = 0

-- ==================================================================
-- Habilidades Específicas de Homúnculos S
-- ==================================================================
-- Eira
UseEiraEraseCutter       = 0
EiraEraseCutterLevel     = 0
UseEiraXenoSlasher       = 0
EiraXenoSlasherLevel     = 0
UseEiraSilentBreeze      = 0
EiraSilentBreezeLevel    = 5
UseEiraOveredBoost       = 0

-- Bayeri
UseBayeriStahlHorn       = 1
BayeriStahlHornLevel     = 5
UseBayeriHailegeStar     = 1
BayeriHailegeStarLevel   = 5
UseBayeriAngriffModus    = 0
UseBayeriGoldenPherze    = 0
UseBayeriSteinWand       = 0
BayeriSteinWandLevel     = 5
UseSteinWandSelfMob      = 2
UseSteinWandOwnerMob     = 2
UseSteinWandTele         = 0
SteinWandTelePause       = 0

-- Sera
UseSeraParalyze          = 0
SeraParalyzeLevel        = 5
UseSeraPoisonMist        = 0
SeraPoisonMistLevel      = 5
PoisonMistMode           = 1     -- 0 = ofensivo em grupo, 1 = buff em repouso, 3 = ASAP sob o dono
UseSeraCallLegion        = 1
SeraCallLegionLevel      = 5
UseSeraPainkiller        = 0
PainkillerFriends        = 0
PainkillerFriendsSave    = 0

-- Eleanor
UseEleanorSonicClaw      = 1
EleanorSonicClawLevel    = 5
EleanorSilverveinLevel   = 5
EleanorMidnightLevel     = 5
EleanorDoNotSwitchMode   = 0

-- Dieter
UseDieterLavaSlide       = 1     -- 1 = ativa Errupção de Magma (Lava Slide)
DieterLavaSlideLevel     = 10    -- Nível da Errupção de Magma (1 a 10)
LavaSlideMode            = 0     -- 0 = ofensivo em combate, 1 = em idle, 3 = ASAP sob o dono, 4 = contínuo
UseDieterVolcanicAsh     = 1     -- 1 = ativa Cinzas Vulcânicas (Volcanic Ash)
UseDieterMagmaFlow       = 0     -- Fluxo de Magma (0=off, 1=idle, 2=berserk, 3=ASAP)
UseDieterGraniticArmor   = 0     -- Armadura de Granito (0=off, 1=idle, 2=berserk, 3=ASAP)
UseDieterPyroclastic     = 0     -- Piroclástico (0=off, 1=idle, 2=berserk, 3=ASAP)
DieterPyroclasticLevel   = 10

-- ==================================================================
-- Buffs Automáticos e Cura (0=desativado, 1=ocioso, 2=berserk, 3=ASAP)
-- ==================================================================
UseDefensiveBuff         = 3     -- Buff defensivo do homúnculo antigo (ex: Fortaleza do Amistr)
UseOffensiveBuff         = 0     -- Buff ofensivo do homúnculo antigo (ex: Sede de Sangue / Pica-Pau)
UseSmartBulwark          = 1     -- 1 = reserva SP de outros buffs antes de conjurar Fortaleza (Amistr)
DefensiveBuffOwnerMobbed = 0     -- Qtd. mínima de mobs no dono para buff defensivo no dono (0 = sempre)
UseProvokeOwner          = 0
ProvokeOwnerMobbed       = 3
LifEscapeLevel           = 5
FilirFlitLevel           = 1
FilirAccelLevel          = 1
AmiBulwarkLevel          = 5

HealSelfHP               = 50    -- HP (%) do homúnculo para autocura (Vanilmirth)
HealOwnerHP              = 50    -- HP (%) do dono para cura automática
UseAutoHeal              = 0     -- 0=off, 1=sempre (emergência), 2=ocioso, 3=após seguir
HealOwnerBreeze          = 0

-- ==================================================================
-- Movimentação, Alcance e Posicionamento
-- ==================================================================
FollowStayBack           = 2     -- Distância (células) mantida atrás do dono
StationaryAggroDist      = 8     -- Distância de aggro quando o dono está parado
MobileAggroDist          = 10    -- Distância de aggro quando o dono está em movimento
StationaryMoveBounds     = 14    -- Limite máximo de afastamento do dono parado
MobileMoveBounds         = 8     -- Limite máximo de afastamento do dono em movimento
DoNotUseRest             = 1     -- 1 = não entra em modo descanso quando o dono senta
RestXOff                 = 2     -- Deslocamento X em relação ao dono ao descansar
RestYOff                 = 0     -- Deslocamento Y em relação ao dono ao descansar
MoveSticky               = 0     -- 1 = mantém a posição após comando manual de movimento
MoveStickyFight          = 0     -- 1 = combate inimigos enquanto mantém a posição fixa
DoNotAttackMoving        = 0     -- 1 = evita atacar monstros em movimento

-- ==================================================================
-- Kiting e Empurrão (Pushback)
-- ==================================================================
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

-- ==================================================================
-- Modo Espera (Standby) e Modo Berserk
-- ==================================================================
DefendStandby            = 1     -- 1 = defende o dono mesmo em modo standby (Alt+T)
StickyStandby            = 0     -- 1 = permanece em standby após combater, 2 = salva entre mapas
UseBerserkMobbed         = 1     -- Ativa modo Berserk ao estar com mais de X monstros
UseBerserkSkill          = 1     -- Ativa modo Berserk ao receber comando manual de skill
UseBerserkAttack         = 0     -- Ativa modo Berserk ao receber comando manual de ataque
Berserk_SkillAlways      = 1     -- 1 = ignora limite de usos de skill no modo Berserk
Berserk_Dance            = 1     -- 1 = ativa dance attack no modo Berserk
Berserk_IgnoreMinSP      = 0     -- 1 = ignora reserva mínima de SP no modo Berserk
Berserk_ComboAlways      = 0     -- 1 = força uso de combos no modo Berserk

-- ==================================================================
-- Temporizadores e Opções Avançadas
-- ==================================================================
SpawnDelay               = 0     -- 0 = ataca/usa skill instantaneamente ao telar (ms de atraso)
ChaseSPPause             = 0     -- 1 = pausa perseguição para regenerar SP
ChaseSPPauseSP           = -60   -- Limite de SP (negativo = % do SP máximo)
ChaseSPPauseTime         = 2000  -- Janela de espera (ms) antes de pausar para regeneração
AttackTimeLimit          = 20000 -- Tempo máximo (ms) tentando atacar sem causar dano (antiposbug)
StandbyFriending         = 1     -- 1 = permite adicionar/remover amigos sentando ao lado em standby
MirAIFriending           = 0     -- 1 = emula método de amizade do MirAI
UseAvoid                 = 0     -- 1 = fecha o cliente se encontrar monstro da lista H_Avoid.lua
TankMonsterLimit         = 20    -- Máximo de monstros tankados simultaneamente
AssumeHomun              = 0     -- 1 = tenta identificar automaticamente o assistente como amigo
AttackLastFullSP         = 0     -- 1 = só ataca monstros TACT_ATTACK_LAST com SP 100%
DanceMinSP               = 0     -- SP mínimo para dance attack (negativo = % do SP máximo)
PVPmode                  = 0     -- 0 = desligado, 1 = defesa/revidar (@pk), 2 = agressivo (ataca rivais na tela)
LagReduction             = 0     -- 0 = desativado; >0 = reduz frequência de pacotes (twRO lag fix)

-- ==================================================================
-- Recursos Inteligentes AureumAI (Modo Boss, SP Dinâmico, Proteção)
-- ==================================================================
DynamicBossMode           = 1     -- 1 = detecta MVPs (TACT_ATTACK_TOP) na tela e ativa comportamento de Boss
BossAutoMobCount          = 1     -- Quantidade mínima de alvos para AoE quando há MVP na tela
BossUseGraniticArmor      = 1     -- 1 = Dieter usa Armadura de Granito automaticamente em combate contra MVP
BossPriorityOnly          = 1     -- 1 = evita trocar de alvo (oportunista) para mobs comuns enquanto persegue um MVP
BossCastReact             = 1     -- 1 = reação defensiva automática quando um MVP inicia conjuração (cast)
BossCastReactCastle       = 1     -- 1 = usa Troca de Lugar (Amistr) se o MVP estiver conjurando contra o dono
BossCastReactSteinWand    = 1     -- 1 = usa Stein Wand (Bayeri) contra conjuração de MVP
BossCastReactSilentBreeze = 1     -- 1 = usa Brisa Silenciosa (Eira) contra conjuração de MVP
DynamicSPScale            = 1     -- 1 = reduz nível de skills ofensivas/AoE com SP baixo (preserva Cinzas/debuffs)
SPScaleMidPercent         = 35    -- Abaixo desta % de SP, reduz skills ofensivas para metade do nível
SPScaleLowPercent         = 18    -- Abaixo desta % de SP, usa SPScaleLowLevel
SPScaleLowLevel           = 1     -- Nível mínimo usado quando SP está crítico (< SPScaleLowPercent)
SmartPyroclastic          = 1     -- 1 = Dieter só conjura Piroclástico em combate ou com MVP na tela
PyroclasticCustomDuration = 0     -- Duração customizada (ms) do Piroclástico em servidores private (0 = padrão oficial)
SmartObstacleAvoid        = 1     -- 1 = tenta desvio lateral inteligente (CW/CCW) ao ficar preso em obstáculos
AvoidMVPMode              = 0     -- 0 = ataca MVPs normalmente, 1 = congela totalmente ao ver MVP (proteção de teleporte), 2 = apenas ignora MVPs
SurvivalRetreatHP         = 0     -- 0 = off; >0 = recua para junto do dono e prioriza cura se HP cair abaixo desta % (protege lealdade)
SurvivalResumeHP          = 55    -- % de HP para sair do modo sobrevivência e voltar a atacar
AssistOwnerMode           = 0     -- 1 = Modo Guarda-Costas: só ataca o alvo do dono ou monstros que atacarem vocês
DefendOwnerFirst          = 0     -- 1 = Prioriza imediatamente qualquer monstro/rival que esteja batendo em você
-- Habilidades Reformuladas AureumRO (Bioexplosão 9x9, S.B.R.44 5400%, Cura da Lif 1s)
UseVanilBioExplosion      = 1     -- 1 = Bioexplosão (8016) como prioridade #1 no Vanilmirth evoluído (reseta ao telar)
VanilBioExplosionLevel    = 3
VanilBioExplosionCooldown = 10000 -- 10s de recarga (resetada automaticamente ao telar)
VanilBioExplosionMinMobs  = 1     -- Mínimo de monstros na área 9x9 para disparar Bioexplosão (1 = sempre, 2+ = guarda para grupos)
UseFilirSBR44             = 1     -- 1 = S.B.R.44 (8012) como prioridade #1 no Filir evoluído (reseta ao telar)
FilirSBR44Level           = 3
FilirSBR44Cooldown        = 10000 -- 10s de recarga (resetada automaticamente ao telar)
AureumSpecialPriorityOnly = 0     -- 1 = guarda Bioexplosão/S.B.R.44 para alvos prioritários (Placas/MVP) quando houver um vivo na tela
AureumLifFastHeal         = 1     -- 1 = Cura pelas Mãos da Lif com recarga de 1s (sem poção no AureumRO)
EnableTelemetry           = 0     -- 1 = grava relatório leve de diagnóstico em data/AureumStats_H.txt
TelemetryInterval         = 60000 -- Intervalo (ms) entre gravações de telemetria (mínimo 5000)

LastSavedDate            = "27/11/2026 00:00:00"