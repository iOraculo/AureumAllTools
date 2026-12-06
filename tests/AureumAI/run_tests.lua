---------------------------------------------------------------------
-- AureumAI - Suíte de Testes Automatizados (tests/run_tests.lua)
-- Execução: lua5.1 tests/run_tests.lua (a partir da raiz do projeto)
---------------------------------------------------------------------

local passed = 0
local failed = 0

local function verificar(nome, condicao, detalhe)
	if condicao then
		passed = passed + 1
		print("  [OK] " .. nome)
	else
		failed = failed + 1
		print("  [FALHA] " .. nome .. (detalhe and (" -> " .. tostring(detalhe)) or ""))
	end
end

-- ==================================================================
-- 1. Verificação de compatibilidade com Lua 5.0 (sem #, %, gmatch, ...)
-- ==================================================================
print("\n=== 1. Compatibilidade Lua 5.0 e Sintaxe ===")
local arquivosLua = {
	"USER_AI/AI_main.lua",
	"USER_AI/H_Config.lua",
	"USER_AI/H_Tactics.lua",
	"USER_AI/H_Extra.lua",
	"USER_AI/M_Config.lua",
	"USER_AI/M_Tactics.lua",
	"USER_AI/M_Extra.lua",
	"presets/Filir_Transclasse_Config.lua",
	"presets/Vanilmirth_Transclasse_Config.lua",
	"presets/Amistr_Transclasse_Config.lua",
	"presets/Lif_Transclasse_Config.lua",
	"presets/Dieter_MVP_Config.lua",
	"presets/Sera_Suporte_Config.lua",
	"presets/Eira_Ofensivo_Config.lua",
	"presets/Bayeri_Tank_Config.lua",
	"presets/Eleanor_Combo_Config.lua",
	"presets/taticas/Cheffenia_Tactics.lua",
	"presets/taticas/BioLab_Tactics.lua",
	"presets/taticas/Instancias_Tactics.lua",
	"presets/taticas/Farm_AFK_Tactics.lua",
	"presets/taticas/Placas_Eden_Tactics.lua",
}

local function removerComentariosEStrings(conteudo)
	conteudo = string.gsub(conteudo, "%-%-%[%[.-%]%]", "")
	conteudo = string.gsub(conteudo, "%-%-[^\n]*", "")
	conteudo = string.gsub(conteudo, '"[^"\\\n]*"', '""')
	return conteudo
end

for _, caminho in ipairs(arquivosLua) do
	local fn, err = loadfile(caminho)
	verificar("Sintaxe válida: " .. caminho, fn ~= nil, err)
	local f = io.open(caminho, "r")
	if f then
		local texto = f:read("*a")
		f:close()
		local limpo = removerComentariosEStrings(texto)
		local temHash = string.find(limpo, "#[%w_]") ~= nil
		local temMod = string.find(limpo, "%%") ~= nil
		local temGmatch = string.find(limpo, "string%.gmatch") ~= nil
		verificar("Compatível com Lua 5.0: " .. caminho, (not temHash) and (not temMod) and (not temGmatch))
	end
end

-- ==================================================================
-- 2. Ambiente simulado do cliente Ragnarok Online + base AzzyAI 1.56
-- ==================================================================
print("\n=== 2. Testes Funcionais e de Regressão ===")

local tick = 10000
local actions = {}
local actors_db = {}
local skill_ranges = {}
local modtwro_calls = 0

function TraceAI(s) end
function GetTick() return tick end
function MoveToOwner(id) table.insert(actions, {"MoveToOwner", id}) end
function Move(id, x, y) table.insert(actions, {"Move", id, x, y}) end
function Attack(id, target) table.insert(actions, {"Attack", id, target}) end
function SkillObject(id, lvl, skill, target) table.insert(actions, {"SkillObject", id, lvl, skill, target}) end
function SkillGround(id, lvl, skill, x, y) table.insert(actions, {"SkillGround", id, lvl, skill, x, y}) end
function GetMsg(id) return {0} end
function GetResMsg(id) return {0} end
function GetActors()
	local list = {}
	for id, _ in pairs(actors_db) do
		table.insert(list, id)
	end
	return list
end
function IsMonster(id)
	local a = actors_db[id]
	return (a and a.isMonster) or 0
end

-- Constantes essenciais do AzzyAI (Const_.lua / H_SkillList.lua)
V_OWNER, V_POSITION, V_TYPE, V_MOTION, V_ATTACKRANGE = 0, 1, 2, 3, 4
V_TARGET, V_SKILLATTACKRANGE, V_HOMUNTYPE, V_HP, V_SP = 5, 6, 7, 8, 9
V_MAXHP, V_MAXSP, V_MERTYPE = 10, 11, 12
V_POSITION_APPLY_SKILLATTACKRANGE, V_SKILLATTACKRANGE_LEVEL = 13, 14

LIF, AMISTR, FILIR, VANILMIRTH = 1, 2, 3, 4
EIRA, BAYERI, SERA, DIETER, ELEANOR = 48, 49, 50, 51, 52

MOTION_STAND, MOTION_MOVE, MOTION_ATTACK, MOTION_DEAD = 0, 1, 2, 3
MOTION_DAMAGE, MOTION_SIT, MOTION_SKILL, MOTION_CASTING, MOTION_ATTACK2 = 4, 6, 7, 8, 9
MotionClassLU = {[0]=0,[1]=1,[2]=3,[3]=-1,[4]=2,[6]=0,[7]=4,[8]=5,[9]=3}
FriendAttack = {[MOTION_ATTACK]=1,[MOTION_ATTACK2]=1,[MOTION_SKILL]=1,[MOTION_CASTING]=1}

NONE_CMD, MOVE_CMD, STOP_CMD, ATTACK_OBJECT_CMD, ATTACK_AREA_CMD = 0, 1, 2, 3, 4
PATROL_CMD, HOLD_CMD, SKILL_OBJECT_CMD, SKILL_AREA_CMD, FOLLOW_CMD = 5, 6, 7, 8, 9

MAIN_ATK, S_ATK, DEBUFF_ATK, MOB_ATK, COMBO_ATK, MINION_ATK, GRAPPLE_ATK = 0, 1, 2, 3, 4, 5, 6

TACT_BASIC, TACT_SKILL, TACT_KITE, TACT_CAST, TACT_PUSHBACK = 1, 2, 3, 4, 5
TACT_DEBUFF, TACT_SKILLCLASS, TACT_RESCUE, TACT_SP, TACT_SNIPE = 6, 7, 8, 9, 10
TACT_KS, TACT_WEIGHT, TACT_CHASE = 11, 12, 13

TACT_TANKMOB, TACT_TANK, TACT_IGNORE = -2, -1, 0
TACT_ATTACK_L, TACT_ATTACK_M, TACT_ATTACK_H = 2, 3, 4
TACT_REACT_L, TACT_REACT_M, TACT_REACT_H, TACT_REACT_SELF = 5, 7, 8, 9
TACT_SNIPE_L, TACT_SNIPE_M, TACT_SNIPE_H = 10, 11, 12
TACT_ATK_L_REACT_M, TACT_ATTACK_LAST, TACT_ATTACK_TOP = 13, 14, 15

SKILL_NEVER, SKILL_ALWAYS = 0, 100
KITE_NEVER, KITE_REACT, KITE_ALWAYS = 0, 1, 2
CAST_PASSIVE, CAST_REACT, CAST_REACT_ANY = 0, 1, 9
CAST_REACT_MAIN, CAST_REACT_S, CAST_REACT_MOB, CAST_REACT_DEBUFF, CAST_REACT_MINION = 10, 11, 12, 13, 15
PUSH_NEVER, PUSH_SELF, PUSH_FRIEND = 0, 1, 2
DEBUFF_NEVER, DEBUFF_ANY_C, DEBUFF_ANY_A, DEBUFF_ASH_A = 0, -1, 1, 8043
CLASS_BOTH, CLASS_OLD, CLASS_S, CLASS_MOB, CLASS_COMBO_1, CLASS_COMBO_2 = -1, 0, 1, 2, 3, 4
CLASS_MINION, CLASS_GRAPPLE, CLASS_GRAPPLE_1, CLASS_GRAPPLE_2, CLASS_MIN_OLD, CLASS_MIN_S = 5, 6, 7, 8, 9, 10
RESCUE_NEVER, RESCUE_FRIEND, RESCUE_RETAINER, RESCUE_SELF, RESCUE_OWNER, RESCUE_ALL = 0, 1, 2, 3, 4, 5
KS_POLITE, KS_NEVER, KS_ALWAYS = -1, 0, 1
SNIPE_DISABLE, SNIPE_OK = 0, 1
CHASE_NORMAL, CHASE_ALWAYS, CHASE_NEVER, CHASE_CLEVER = -1, 0, 1, 2
FRIEND, RETAINER, PKFRIEND = 1, 2, 3

IDLE_ST, FOLLOW_ST, CHASE_ST, ATTACK_ST, MOVE_CMD_ST = 0, 1, 2, 3, 4
STOP_CMD_ST, ATTACK_OBJECT_CMD_ST, ATTACK_AREA_CMD_ST, PATROL_CMD_ST, HOLD_CMD_ST = 5, 6, 7, 8, 9
SKILL_OBJECT_CMD_ST, SKILL_AREA_CMD_ST, FOLLOW_CMD_ST = 10, 11, 12
IDLEWALK_ST, ORBITWALK_ST, REST_ST, TANKCHASE_ST, TANK_ST = 100, 101, 102, 103, 104
PROVOKE_ST, FRIEND_CROSS_ST, FRIEND_CIRCLE_ST, MOVE_CMD_HOLD_ST = 105, 106, 107, 108

HLIF_HEAL, HLIF_AVOID, HAMI_CASTLE, HAMI_DEFENCE, HFLI_MOON, HVAN_CAPRICE, HVAN_CHAOTIC = 8001, 8002, 8005, 8006, 8009, 8013, 8014
MH_SUMMON_LEGION, MH_NEEDLE_OF_PARALYZE, MH_POISON_MIST, MH_PAIN_KILLER = 8018, 8019, 8020, 8021
MH_ERASER_CUTTER, MH_XENO_SLASHER, MH_SILENT_BREEZE, MH_STYLE_CHANGE = 8024, 8025, 8026, 8027
MH_SONIC_CRAW, MH_SONIC_CLAW, MH_SILVERVEIN_RUSH, MH_MIDNIGHT_FRENZY = 8028, 8028, 8029, 8030
MH_STAHL_HORN, MH_STEINWAND, MH_HEILIGE_STANGE = 8031, 8033, 8034
MH_TINDER_BREAKER, MH_CBC, MH_EQC = 8036, 8037, 8038
MH_GRANITIC_ARMOR, MH_LAVA_SLIDE, MH_PYROCLASTIC, MH_VOLCANIC_ASH = 8040, 8041, 8042, 8043
ML_BRANDISH, MA_SHOWER, MA_SHARPSHOOTING, MS_BOWLINGBASH, MER_MAGNIFICAT = 8217, 8208, 8215, 8203, 8222

SkillInfo = {}
SkillInfo[HAMI_CASTLE] = {"Troca de Lugar",{0,0,0,0,0},{10,10,10,10,10},{0,0,0,0,0},{0,0,0,0,0},{1000,1000,1000,1000,1000},0,{0,0,0,0,0}}
SkillInfo[HAMI_DEFENCE] = {"Fortaleza",{0,0,0,0,0},{20,25,30,35,40},{0,0,0,0,0},{0,0,0,0,0},{1000,1000,1000,1000,1000},0,{38000,33000,30000,30000,30000}}
SkillInfo[MH_GRANITIC_ARMOR] = {"Armadura de Granito",{0,0,0,0,0},{40,50,60,70,80},{0,0,0,0,0},{0,0,0,0,0},{1000,1000,1000,1000,1000},0,{60000,60000,60000,60000,60000}}
SkillInfo[MH_PYROCLASTIC] = {"Piroclástico",{0,0,0,0,0},{40,50,60,70,80},{0,0,0,0,0},{0,0,0,0,0},{1000,1000,1000,1000,1000},0,{60000,90000,120000,150000,180000}}
SkillInfo[MH_STEINWAND] = {"Stein Wand",{0,0,0,0,0},{50,60,70,80,90},{0,0,0,0,0},{0,0,0,0,0},{1000,1000,1000,1000,1000},0,{20000,20000,20000,20000,20000}}
SkillInfo[MH_SILENT_BREEZE] = {"Brisa Silenciosa",{9,9,9,9,9},{30,35,40,45,50},{0,0,0,0,0},{0,0,0,0,0},{1000,1000,1000,1000,1000},1,{0,0,0,0,0}}
SkillInfo[MH_LAVA_SLIDE] = {"Lava Slide",{7,7,7,7,7,7,7,7,7,7},{40,45,50,55,60,65,70,75,80,85},{1000,1000,1000,1000,1000,1000,1000,1000,1000,1000},{5000,5000,5000,4500,4500,4500,4000,4000,4000,3500},{1000,1000,1000,1000,1000,1000,1000,1000,1000,1000},2,{8000,10000,12000,14000,16000,18000,20000,22000,24000,26000},{5000,5000,5000,5000,5000,5000,5000,5000,5000,5000}}
SkillInfo[MH_VOLCANIC_ASH] = {"Volcanic Ash",{7,7,7,7,7},{60,65,70,75,80},{1000,1000,1000,1000,1000},{4000,3500,3000,2500,2000},{1000,1000,1000,1000,1000},2,{12000,14000,16000,18000,20000}} -- propositalmente sem [9] como no upstream!
SkillInfo[MH_HEILIGE_STANGE] = {"Heilige Stange",{9,9,9,9,9},{60,68,76,84,100},{1800,1600,1400,1200,1000},{200,400,600,800,1000},{5000,5000,5000,5000,5000},1,{0,0,0,0,0},{0,0,0,0,0}}
SkillInfo[MH_PAIN_KILLER] = {"Painkiller",{1,1,1,1,1},{48,52,56,60,64},{1200,1000,800,600,400},{1000,1200,1400,1600,1800},{1000,1000,1000,1000,1000},1,{59000,59000,59000,59000,59000}}
SkillInfo[HVAN_CAPRICE] = {"Capricho",{9,9,9,9,9},{22,24,26,28,30},{0,0,0,0,0},{0,0,0,0,0},{2000,2000,2000,2000,2000},1,{0,0,0,0,0}}
SkillInfo[HLIF_HEAL] = {"Cura pelas Mãos",{9,9,9,9,9},{13,16,19,22,25},{0,0,0,0,0},{0,0,0,0,0},{20000,20000,20000,20000,20000},1,{20000,20000,20000,20000,20000}}

SkillAOEInfo = {}
SkillAOEInfo[MH_LAVA_SLIDE] = {{7,7,7,7,7,7,7,7,7,7},0}
SkillAOEInfo[MH_VOLCANIC_ASH] = {{3,3,3,3,3},0}
SkillAOEInfo[MH_HEILIGE_STANGE] = {{3,3,3,3,5},0}

-- Globais do AzzyAI
LastAITime, MyState, MyPState, MyEnemy, MyPEnemy = 0, IDLE_ST, 0, 0, 0
MyDestX, MyDestY, MyMoveX, MyMoveY, MyPatrolX, MyPatrolY = 0, 0, 0, 0, 0, 0
MyID, MySkill, MySkillLevel, MyPSkill, MyPSkillLevel, MyPMode = 0, 0, 0, 0, 0, 0
MySpheres, LastAIDelay, MyMaxSP, MyLastSP, ReserveSP = 0, 0, 0, 0, 0
MyASAPBuffs = {0,0,0,0,0,0,0,0,0,0}
MyPosX, MyPosY = {0,0,0,0,0,0,0,0,0,0}, {0,0,0,0,0,0,0,0,0,0}
OwnerPosX, OwnerPosY = {0,0,0,0,0,0,0,0,0,0}, {0,0,0,0,0,0,0,0,0,0}
EnemyPosX, EnemyPosY = {0,0,0,0,0,0,0,0,0,0}, {0,0,0,0,0,0,0,0,0,0}
MyMotions = {0,0,0,0,0,0,0,0,0,0}
MyStates = {-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1}
MyEnemies = {-1,-1,-1,-1,-1,-1,-1,-1,-1,-1,-1}
SeraLegionBugHist, SeraLegionTotalHist = {0,0,0,0,0}, {0,0,0,0,0}
SkillFailCount = {0,0,0,0,0,0,0,0,0,0,0,0,0}; SkillFailCount[-1] = 0
SkillRetryLimit = {4,4,4,3,3,3,3,0,2,2,3,3,3}; SkillRetryLimit[-1] = 2
PKFriendsTimeout = {}; AshTimeout = {0,0,0}; RegenTick = {0,{0,0,0}}
QuickenTimeout, GuardTimeout, MagTimeout, SightTimeout = 0, 0, 0, 0
SOffensiveTimeout, SDefensiveTimeout, SOwnerBuffTimeout = 0, 0, 0
ProvokeOwnerTimeout, ProvokeSelfTimeout, SacrificeTimeout = 0, 0, 0
OffensiveOwnerTimeout, DefensiveOwnerTimeout, OtherOwnerTimeout = 0, 0, 0
SteinWandTimeout, AutoSkillTimeout, AttackTimeout, AutoSkillCastTimeout = 0, 0, 0, 0
TankHitTimeout, SkillObjectCMDTimeout, AIInitTick = 0, 0, 0
IdleWalkTries, RouteWalkDirection, KiteDestX, KiteDestY = 0, 1, 0, 0
MyStart, MySkillUsedCount, ChaseGiveUpCount, AttackGiveUpCount = 0, 0, 0, 0
ChaseDebuffUsed, AttackDebuffUsed, FollowTryCount, FastChangeCount = 0, 0, 0, 0
MyAttackStanceX, MyAttackStanceY, NeedToDoAutoFriend, ShouldStandby = 0, 0, 0, 0
BypassKSProtect, MercType, ReturnToMoveHold, TankMonsterCount = 0, 0, 0, 0
ReturnToState, NewFriendX, NewFriendY, FriendMotionTime = 0, 0, 0, 0
FriendCircleIter, FriendCircleTimeout, DoneInit, AtkPosbugFixTimeout = 0, 0, 0, 0
EleanorMode, LastAITime_ART, StickyX, StickyY = 0, 0, 0, 0
CastSkill, CastSkillLevel, CastSkillMode, CastSkillTime, CastSkillState = 0, 0, 0, 0, 0
LastSPTime, LastMovedTime, SteinWandPauseTime = 0, 0, 0
MyBuffSPCosts, MyBuffSPCost, LagReductionCD, AllTargetUnreachable = {}, 0, 0, 0
Actors, Players, Monsters, Targets, Summons, Retainers = {}, {}, {}, {}, {}, {}
IsActive, AAIActors, MobID, TakenCells, Unreachable = {}, {}, {}, {}, {}
MyFriends, MyAvoid, MyRoute, MyPVPTact, BasicDebuffs = {}, {}, {}, {[0]={0,0,0,0,0,0,0,0,0,0,0,0,0}}, {}
LogEnable = {["AAI_ERROR"]=0,["AAI_SKILLFAIL"]=0}
MagicNumber, MagicNumber2 = 42000, 100000
ChaseGiveUp, AttackGiveUp, FollowTryPanic, SphereTrackFactor, SkillObjectCMDLimit = 6, 10, 3, 3, 12
FastChange_C2I, FastChange_C2A, FastChange_A2C, FastChange_A2I, FastChange_I2C, FastChange_F2I, FastChangeLimit = 1, 1, 1, 0, 0, 0, 1
AttackDebuffLimit, NewAutoFriend, KSMercHomun, AggressiveRelogTracking = 1, 1, 0, 0
ConfigPath, AggressiveRelogPath, TypeString = "/tmp/aureumai_test/", "/tmp/aureumai_test/", "H"

-- Stubs auxiliares mínimos do AzzyUtil.lua / Stubs.lua
List = {}
function List.new() return {first=0, last=-1} end
function List.pushright(l, v) l.last=l.last+1; l[l.last]=v end
function List.popleft(l) if l.first > l.last then return nil end local v=l[l.first]; l[l.first]=nil; l.first=l.first+1; return v end
function List.clear(l) l.first=0; l.last=-1 end
function List.size(l) return l.last - l.first + 1 end

function OnInit() end
function OnAIstart() end
function OnAImiddle() end
function OnAIEnd() end
function OnIdleTasks() return 0 end
function OnAttackStart() return 0 end
function OnChaseStart() return 0 end
function OnAutoBuffs() return 1 end
function OnFailUnknownMode() end
function logappend() end
function modulo(a,b) return a - math.floor(a/b)*b end
function absceil(x) if x>0 then return math.ceil(x) else return math.floor(x) end end
function formatpos(x,y) return tostring(x)..","..tostring(y) end
function FormatSkill(s,l) return tostring(s).."("..tostring(l)..")" end
function FormatMotion(m) return tostring(m) end
function modtwroSend() modtwro_calls = modtwro_calls + 1 end
function UpdateFriends() end
function KiteOK() return 0 end
function DiagonalDist(d) return d end

function GetV(what, id, skill, level)
	local a = actors_db[id]
	if what == V_OWNER then return a and a.owner or 0
	elseif what == V_POSITION then if not a then return -1,-1 end return a.x, a.y
	elseif what == V_MOTION then return a and a.motion or 0
	elseif what == V_ATTACKRANGE then return a and a.range or 1
	elseif what == V_TARGET then return a and a.target or 0
	elseif what == V_SKILLATTACKRANGE or what == V_SKILLATTACKRANGE_LEVEL then return skill_ranges[skill] or 1
	elseif what == V_HOMUNTYPE then return a and a.homunType or 0
	elseif what == V_HP then return a and a.hp or 1000
	elseif what == V_SP then return a and a.sp or 1000
	elseif what == V_MAXHP then return a and a.maxhp or 1000
	elseif what == V_MAXSP then return a and a.maxsp or 1000
	elseif what == V_MERTYPE then return a and a.merType or nil
	end
	return 0
end

function IsHomun(id) return (GetV(V_MERTYPE,id) == nil) and 1 or 0 end
function GetMerType() return 0 end
function IsPlayer(id) return (id ~= nil and id > MagicNumber2) and 1 or 0 end
function IsFriend(id) return (id == GetV(V_OWNER,MyID) or MyFriends[id] == FRIEND or MyFriends[id] == RETAINER) and 1 or 0 end
function IsFriendOrSelf(id) return (id == MyID or IsFriend(id) == 1) and 1 or 0 end
function GetTargetClass(id) if id==MyID then return 1 elseif IsFriend(id)==1 then return 2 elseif id==0 then return 0 else return -2 end end
function HPPercent(id) return math.floor(100 * GetV(V_HP,id) / math.max(1,GetV(V_MAXHP,id))) end
function SPPercent(id) return math.floor(100 * GetV(V_SP,id) / math.max(1,GetV(V_MAXSP,id))) end
function GetDistance(x1,y1,x2,y2) return math.floor(math.sqrt((x1-x2)^2+(y1-y2)^2)) end
function GetDistanceP(x1,y1,x2,y2) return GetDistance(x1,y1,x2,y2) end
function GetDistance2(id1,id2) local x1,y1=GetV(V_POSITION,id1); local x2,y2=GetV(V_POSITION,id2); if x1==-1 or x2==-1 then return -1 end return GetDistance(x1,y1,x2,y2) end
function GetDistanceA(id1,id2) local x1,y1=GetV(V_POSITION,id1); local x2,y2=GetV(V_POSITION,id2); if x1==-1 or x2==-1 then return 999 end return GetDistance(x1,y1,x2,y2) end
function GetDistance3(id1,id2) local x1,y1=GetV(V_POSITION,id1); local x2,y2=GetV(V_POSITION,id2); if x1==-1 or x2==-1 then return -1 end return math.sqrt((x1-x2)^2+(y1-y2)^2) end
function GetDistanceAP(id1,x2,y2) local x1,y1=GetV(V_POSITION,id1); if x1==-1 or x2==-1 then return 999 end return GetDistance(x1,y1,x2,y2) end
function GetDistanceAR(id1,id2) local x1,y1=GetV(V_POSITION,id1); local x2,y2=GetV(V_POSITION,id2); if x1==-1 or x2==-1 then return 999 end return math.max(math.abs(x1-x2),math.abs(y1-y2)) end
function GetDistanceAPR(id1,x2,y2) local x1,y1=GetV(V_POSITION,id1); if x1==-1 or x2==-1 then return 999 end return math.max(math.abs(x1-x2),math.abs(y1-y2)) end
function GetDistanceRect(id1,id2) return GetDistanceAR(id1,id2) end
function GetDistanceFromOwner(id) return GetDistance2(GetV(V_OWNER,id),id) end
function GetMoveBounds()
	if OwnerPosX[1]==OwnerPosX[10] and OwnerPosY[1]==OwnerPosY[10] then return StationaryMoveBounds else return MobileMoveBounds end
end
function GetAggroDist()
	if OwnerPosX[1]==OwnerPosX[10] and OwnerPosY[1]==OwnerPosY[10] then return StationaryAggroDist else return MobileAggroDist end
end
function IsOutOfSight(id1,id2) local x1,y1=GetV(V_POSITION,id1); local x2,y2=GetV(V_POSITION,id2); return (x1==-1 or x2==-1 or math.max(math.abs(x1-x2),math.abs(y1-y2)) > 20) end
function GetSkillInfo(skill,info,level)
	if SkillInfo[skill] and SkillInfo[skill][info] then
		local t = SkillInfo[skill][info]
		if type(t) == "table" then return t[level] or 0 else return t end
	end
	return 0
end
function AttackRange(myid,skill,level)
	if skill == nil or skill == 0 then return GetV(V_ATTACKRANGE,myid) end
	return GetSkillInfo(skill,2,level)
end
function IsInAttackSight(myid,target,skill,level)
	if skill == nil then skill, level = MySkill, MySkillLevel end
	return GetDistanceA(myid,target) <= AttackRange(myid,skill,level)
end
function AdjustOpp(x,y,ox,oy) return x + 2*(ox-x), y + 2*(oy-y) end
function AdjustCW(x,y,ox,oy) return x + (oy-y), y - (ox-x) end
function AdjustCCW(x,y,ox,oy) return x - (oy-y), y + (ox-x) end
function Closest(myid,ox,oy,range) return ox,oy end
function AdjustStandPoint(x,y) return x,y end
function GetStandPoint(myid,target,skill,level,alt) local tx,ty=GetV(V_POSITION,target); return tx-1, ty end
function BetterMoveToOwner(myid,r) MoveToOwner(myid) end
function BetterMoveToOwnerXY(myid,r) local ox,oy=GetV(V_POSITION,GetV(V_OWNER,myid)); return ox+1,oy end
function BetterMoveToLoc(myid,r,x,y) Move(myid,x,y) end
function BetterMoveToLocXY(myid,r,x,y) return x,y end
function IsToRight() return 0 end
function GetDanceCell(x,y) return x+1,y end
function GetAggroCount() local c=0; for k,v in pairs(Targets) do if v[2]>0 then c=c+1 end end return c end
local rawGetTactCalls = 0
function GetTact(t,m)
	rawGetTactCalls = rawGetTactCalls + 1
	if IsPlayer(m) == 1 then
		if PVPmode ~= 0 then
			return GetPVPTact(t, m)
		else
			return 0
		end
	end
	local e = GetV(V_HOMUNTYPE,m)
	local entry = MyTact[e] or MyTact[0]
	local v = entry[t]
	if t == TACT_SP and v == -1 then return AttackSkillReserveSP end
	if t == TACT_CHASE then
		if v == CHASE_ALWAYS then return 0 elseif v == CHASE_NEVER then return 1 else return DoNotChase end
	end
	return v
end
function GetPVPTact() return 0 end -- Simula AzzyUtil.lua quebrado (antes de H_Extra.lua sobrescrever!)
function IsRescueTarget() return 0 end
function GetGuardSkill(id) return (OldHomunType == AMISTR) and HAMI_DEFENCE or 0, AmiBulwarkLevel end
function GetQuickenSkill() return 0,0 end
function GetProvokeSkill() return 0,0 end
function GetSacrificeSkill() return 0,0 end
function GetOffensiveOwnerSkill() return 0,0,0 end
function GetDefensiveOwnerSkill() return 0,0,0 end
function GetOtherOwnerSkill() return 0,0,0 end
function GetSOffensiveSkill() return 0,0,0 end
function GetSDefensiveSkill() return 0,0,0 end
function GetSOwnerBuffSkill(id)
	if GetV(V_HOMUNTYPE,id)==DIETER and UseDieterPyroclastic~=nil and UseDieterPyroclastic~=0 then
		return MH_PYROCLASTIC, 5, UseDieterPyroclastic
	end
	return 0,0,0
end
function GetHealingSkill() return 0,0 end
function GetPushbackSkill() return 0,0 end
function GetAtkSkill(id)
	if id ~= nil then
		local ht = GetV(V_HOMUNTYPE,id)
		if ht == VANILMIRTH or ht == 8 or ht == 12 or ht == 16 then
			return HVAN_CAPRICE, 5
		end
	end
	return 0,0
end
function GetSAtkSkill() return 0,0 end
function GetComboSkill() return 0,0 end
function GetGrappleSkill() return 0,0 end
function GetMinionSkill() return 0,0 end
function GetMobSkill(id)
	if GetV(V_HOMUNTYPE,id)==DIETER and UseDieterLavaSlide==1 and LavaSlideMode==0 then
		return MH_LAVA_SLIDE, DieterLavaSlideLevel
	end
	return 0,0
end
function GetSightOrAoE(id)
	if GetV(V_HOMUNTYPE,id)==DIETER and UseDieterLavaSlide==1 and LavaSlideMode~=0 then
		return MH_LAVA_SLIDE, DieterLavaSlideLevel, LavaSlideMode
	end
	return 0,0,0
end
function GetDebuffSkill(id)
	if GetV(V_HOMUNTYPE,id)==DIETER and UseDieterVolcanicAsh==1 then
		return MH_VOLCANIC_ASH, 5
	end
	return 0,0
end
function GetTargetedSkills(id)
	local as,al = GetAtkSkill(id)
	local ms,ml = GetMobSkill(id)
	local ds,dl = GetDebuffSkill(id)
	return {{MAIN_ATK,as,al},{S_ATK,0,0},{COMBO_ATK,0,0},{GRAPPLE_ATK,0,0},{MOB_ATK,ms,ml},{DEBUFF_ATK,ds,dl},{MINION_ATK,0,0}}
end
function DoSkill(skill,level,target,mode,targx,targy)
	local tmode = GetSkillInfo(skill,7)
	if tmode == 0 then
		SkillObject(MyID,level,skill,MyID)
	elseif tmode == 1 then
		SkillObject(MyID,level,skill,target)
	elseif tmode == 2 then
		local x,y = targx, targy
		if x == nil then x,y = GetV(V_POSITION,target) end
		SkillGround(MyID,level,skill,x,y)
	end
	AutoSkillCastTimeout = tick + AutoSkillDelay
	AutoSkillTimeout = tick + AutoSkillDelay + 500
end

-- Limpa estado temporário de execuções anteriores para determinismo total
os.execute("rm -rf /tmp/aureumai_test")

-- Carrega os arquivos do AureumAI (USER_AI/)
dofile("USER_AI/H_Config.lua")
dofile("USER_AI/H_Tactics.lua")
dofile("USER_AI/AI_main.lua")
dofile("USER_AI/H_Extra.lua")

-- Verificações de versão e integridade das táticas
verificar("MainVersion compatível com AzzyAI 1.56", string.gfind(MainVersion, "%d.%d%d")() == "1.56")

local hCount, hValid = 0, true
for k, v in pairs(MyTact) do
	hCount = hCount + 1
	for i = 1, 13 do
		if v[i] == nil then hValid = false end
	end
end
verificar("H_Tactics.lua possui 75 entradas válidas (13 campos cada)", hCount == 75 and hValid)

-- Setup de atores: Dono, Outro Jogador, Dieter e MVP Lorde Seyren (1646)
local OWNER, OTHER_PLAYER, DIETER_ID, MVP_ID = 200001, 200002, 10001, 50001
actors_db[OWNER] = {x=100, y=100, motion=MOTION_STAND, hp=10000, maxhp=10000, sp=1000, maxsp=1000, isMonster=0}
actors_db[OTHER_PLAYER] = {x=108, y=100, motion=MOTION_ATTACK, target=MVP_ID, isMonster=0}
actors_db[DIETER_ID] = {owner=OWNER, x=101, y=100, motion=MOTION_STAND, range=1, hp=10000, maxhp=10000, sp=900, maxsp=1000, homunType=DIETER, isMonster=0}
actors_db[MVP_ID] = {x=102, y=100, motion=MOTION_STAND, hp=50000, maxhp=50000, homunType=1646, target=OTHER_PLAYER, isMonster=1}
skill_ranges[MH_LAVA_SLIDE] = 1 -- simula cliente clássico que retorna alcance 1
skill_ranges[MH_VOLCANIC_ASH] = 7

-- Teste 1: doInit, Lava Slide workaround, Volcanic Ash [9] patch, UseSmartBulwark e LagReduction=0
AI(DIETER_ID)
verificar("doInit concluído com sucesso", DoneInit == 1)
verificar("Workaround Dieter Lava Slide preservado quando alcance == 1", UseDieterLavaSlide == 1)
verificar("SkillInfo[MH_VOLCANIC_ASH][9] corrigido automaticamente", SkillInfo[MH_VOLCANIC_ASH][9] ~= nil)
verificar("LagReduction=0 não chama modtwroSend()", modtwro_calls == 0)

local usouBulwark = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == HAMI_DEFENCE then usouBulwark = true end
end
verificar("UseSmartBulwark conjura HAMI_DEFENCE no Amistr/Dieter", usouBulwark)

-- Teste 2: AllowKS (0 = desativado, 1 = padrão, 2 = global inclusive MVP)
AllowKS = 0; DoneInit = 0; doInit(DIETER_ID)
verificar("AllowKS=0 aplica KS_NEVER na tática padrão", MyTact[0][TACT_KS] == KS_NEVER)
verificar("AllowKS=0 bloqueia KS em MVP alvejado por outro jogador", IsNotKS(DIETER_ID, MVP_ID) == 0)

AllowKS = 1; DoneInit = 0; doInit(DIETER_ID)
verificar("AllowKS=1 aplica KS_ALWAYS na tática padrão", MyTact[0][TACT_KS] == KS_ALWAYS)
verificar("AllowKS=1 respeita KS_NEVER em MVP", IsNotKS(DIETER_ID, MVP_ID) == 0)

AllowKS = 2; DoneInit = 0; doInit(DIETER_ID)
verificar("AllowKS=2 libera KS globalmente (inclusive MVPs)", MyTact[1646][TACT_KS] == KS_ALWAYS and IsNotKS(DIETER_ID, MVP_ID) == 1)

-- Teste 3: Dieter em MVP -> Volcanic Ash + Lava Slide + Reaplicação periódica de Volcanic Ash
actors_db[MVP_ID].target = OWNER
tick = 15000
GuardTimeout = tick + 60000
SDefensiveTimeout = tick + 60000
AutoSkillTimeout = 0
actions = {}
AI(DIETER_ID) -- seleciona MVP e inicia combate
tick = 15200
AutoSkillTimeout = 0
AI(DIETER_ID) -- primeiro ataque: Cinzas Vulcânicas
local usouAsh1 = false
for _, a in ipairs(actions) do
	if a[1] == "SkillGround" and a[4] == MH_VOLCANIC_ASH then usouAsh1 = true end
end
verificar("Dieter conjura Cinzas Vulcânicas (Volcanic Ash) no MVP", usouAsh1)

actions = {}
tick = 20000 -- 4.8s depois (dentro da duração de 20s): deve usar Lava Slide
AutoSkillTimeout = 0
AI(DIETER_ID)
local usouLava = false
for _, a in ipairs(actions) do
	if a[1] == "SkillGround" and a[4] == MH_LAVA_SLIDE then usouLava = true end
end
verificar("Dieter conjura Errupção de Magma (Lava Slide) após debuff", usouLava)

actions = {}
tick = 36000 -- >20s depois da 1ª Cinzas Vulcânicas em combate ativo: deve reaplicar automaticamente!
AttackTimeout = tick + 20000
AutoSkillTimeout = 0
AI(DIETER_ID)
local reaplicouAsh = false
for _, a in ipairs(actions) do
	if a[1] == "SkillGround" and a[4] == MH_VOLCANIC_ASH then reaplicouAsh = true end
end
verificar("ReapplyAttackDebuff reaplica Cinzas Vulcânicas em MVP longo", reaplicouAsh)

-- Teste 4: GetBestAoECoord (Soma de Prefixos 2D em H_Extra.lua)
actors_db[50002] = {x=105, y=104, motion=MOTION_STAND, homunType=1005, target=OWNER, isMonster=1}
actors_db[50003] = {x=106, y=104, motion=MOTION_STAND, homunType=1005, target=OWNER, isMonster=1}
actors_db[50004] = {x=105, y=105, motion=MOTION_STAND, homunType=1005, target=OWNER, isMonster=1}
Targets[50002] = {0, 2}; Targets[50003] = {0, 2}; Targets[50004] = {0, 2}
local bx, by = GetBestAoECoord(DIETER_ID, MH_LAVA_SLIDE, 10)
verificar("GetBestAoECoord (2D prefix sum) retorna coordenada válida ao alcance", bx ~= -1 and GetDistance(101, 100, bx, by) <= 7)

-- Teste 5: GetBestBrandishTarget retorna ID numérico (não tabela!)
local bTarget = GetBestBrandishTarget(DIETER_ID)
verificar("GetBestBrandishTarget retorna ID numérico válido do monstro", type(bTarget) == "number" and bTarget == MVP_ID)

-- Teste 6: convpriority TACT_REACT_L
verificar("convpriority(TACT_REACT_L, 1) retorna 2", convpriority(TACT_REACT_L, 1) == 2)

-- Teste 7: Modo 7 (LavaSlide/Sight) vs Modo 9 (ProvokeOwner) em OnPROVOKE_ST
SightTimeout, ProvokeOwnerTimeout = 0, 0
MyState, MyPState, MyPEnemy, MyPSkill, MyPSkillLevel, MyPMode = PROVOKE_ST, IDLE_ST, OWNER, MH_LAVA_SLIDE, 10, 7
tick = 40000
OnPROVOKE_ST()
verificar("OnPROVOKE_ST modo 7 atualiza SightTimeout sem alterar ProvokeOwnerTimeout", SightTimeout > tick and ProvokeOwnerTimeout == 0)

-- Teste 8: FailSkillUse com PainkillerFriends e nil
PKFriendsTimeout[200099] = 999999
OtherOwnerTimeout = 999999
SkillFailCount[13] = 0
FailSkillUse(200099)
verificar("FailSkillUse(ID jogador) reseta PKFriendsTimeout sem alterar OtherOwnerTimeout", PKFriendsTimeout[200099] == 1 and OtherOwnerTimeout == 999999)
FailSkillUse(nil)
verificar("FailSkillUse(nil) executa sem erro", true)

-- Teste 9: CAST_REACT define constante numérica SKILL_OBJECT_CMD_ST
MyTact[1646][TACT_CAST] = CAST_REACT_MOB
actors_db[MVP_ID].motion = MOTION_CASTING
MyState = IDLE_ST; MyEnemy = 0
tick = 50000; AutoSkillTimeout = 0
AI(DIETER_ID)
verificar("CAST_REACT mantém MyState numérico (não função)", type(MyState) == "number")

-- Teste 10: OnATTACK_ST AdjustOpp move para célula oposta
actions = {}
MyState = ATTACK_ST; MyEnemy = MVP_ID; MyStates[1] = ATTACK_ST
actors_db[DIETER_ID].x, actors_db[DIETER_ID].y, actors_db[DIETER_ID].target = 101, 100, 0
actors_db[MVP_ID].x, actors_db[MVP_ID].y, actors_db[MVP_ID].motion = 102, 100, MOTION_STAND
AttackGiveUpCount = 7; AttackTimeout = tick + 20000
OnATTACK_ST()
local moveuOposto = false
for _, a in ipairs(actions) do
	if a[1] == "Move" and a[3] == 103 and a[4] == 100 then moveuOposto = true end
end
verificar("OnATTACK_ST AdjustOpp move para célula oposta (103,100)", moveuOposto)

-- Teste 11: GetIdleWalkDest com rota e rota nula
MyRoute = {{0,2},{2,2},{2,0}}; UseIdleWalk = 5; RelativeRoute = 1; RouteWalkDirection = 1
actors_db[DIETER_ID].x, actors_db[DIETER_ID].y = 100, 102
local rx, ry = GetIdleWalkDest(DIETER_ID)
verificar("GetIdleWalkDest avança corretamente na rota (ipairs)", rx == 102 and ry == 102)
MyRoute = nil
local sx, sy = GetIdleWalkDest(DIETER_ID)
verificar("GetIdleWalkDest trata MyRoute == nil sem crash", sx == 100 and sy == 102 and UseIdleWalk == 0)

-- ==================================================================
-- 3. Testes dos Novos Recursos Inteligentes do AureumAI
-- ==================================================================
print("\n=== 3. Recursos Inteligentes (Boss, SP, Piroclástico, Obstáculos, Cache, Telemetria) ===")

-- Restaura H_Config / H_Tactics limpos para os testes de recursos avançados
dofile("USER_AI/H_Config.lua")
dofile("USER_AI/H_Tactics.lua")
DoneInit = 0
doInit(DIETER_ID)

-- Teste 12: Modo Boss Dinâmico (detecção de MVP, BossAutoMobCount e BossUseGraniticArmor)
actors_db[50002] = nil; actors_db[50003] = nil; actors_db[50004] = nil
actors_db[DIETER_ID].x, actors_db[DIETER_ID].y = 101, 100
actors_db[DIETER_ID].sp, actors_db[DIETER_ID].maxsp = 900, 1000
actors_db[MVP_ID].x, actors_db[MVP_ID].y, actors_db[MVP_ID].motion, actors_db[MVP_ID].target = 102, 100, MOTION_STAND, OWNER
DynamicBossMode = 1
AutoMobCount = 5 -- alto no farm comum
BossAutoMobCount = 1
BossUseGraniticArmor = 1
UseDieterGraniticArmor = 0
UseDieterPyroclastic = 0
tick = 60000
SDefensiveTimeout = 0
GuardTimeout = tick + 60000
AttackGiveUpCount = 0
AttackDebuffUsed = 1 -- simula que Cinzas já foi aplicada, testando Lava Slide com 1 MVP
AttackDebuffLastTime = 0
MyState = ATTACK_ST; MyEnemy = MVP_ID; MyEnemies[1] = MVP_ID; MySkill = 0
AutoSkillTimeout = 0; AttackTimeout = tick + 20000
actions = {}
AI(DIETER_ID)
verificar("DynamicBossMode detecta MVP (BossPresent=1 e BossTargetID)", BossPresent == 1 and BossTargetID == MVP_ID)
local usouGranitoBoss = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == MH_GRANITIC_ARMOR then usouGranitoBoss = true end
end
verificar("BossUseGraniticArmor conjura Armadura de Granito contra MVP mesmo com UseDieterGraniticArmor=0", usouGranitoBoss)

actions = {}
tick = 62000
SDefensiveTimeout = tick + 60000
GuardTimeout = tick + 60000
AttackGiveUpCount = 0
UseDieterVolcanicAsh = 0 -- isola o teste de BossAutoMobCount no Lava Slide
MyState = ATTACK_ST; MyEnemy = MVP_ID; MyEnemies[1] = MVP_ID; MySkill = 0
AutoSkillTimeout = 0; AttackTimeout = tick + 20000
AI(DIETER_ID)
UseDieterVolcanicAsh = 1
local usouLavaEm1Boss = false
for _, a in ipairs(actions) do
	if a[1] == "SkillGround" and a[4] == MH_LAVA_SLIDE then usouLavaEm1Boss = true end
end
verificar("BossAutoMobCount=1 libera Lava Slide em 1 MVP mesmo com AutoMobCount=5", usouLavaEm1Boss)

-- Teste 13: BossCastReact (Castling Amistr, Stein Wand Bayeri, Brisa Silenciosa Eira)
BossCastReact = 1
BossCastReactCastle = 1
BossCastReactSteinWand = 1
BossCastReactSilentBreeze = 1
MyTact[1646][TACT_CAST] = CAST_REACT
actors_db[MVP_ID].motion = MOTION_CASTING
actors_db[MVP_ID].target = OWNER
MyState = IDLE_ST; MyEnemy = 0; MySkill = 0
tick = 70000; AutoSkillTimeout = 0
actions = {}
AI(DIETER_ID)
local usouCastleBoss = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == HAMI_CASTLE then usouCastleBoss = true end
end
verificar("BossCastReact ativa Troca de Lugar (Amistr/Dieter) quando MVP conjura no dono", usouCastleBoss)

-- Bayeri -> Stein Wand
actors_db[DIETER_ID].homunType = BAYERI
OldHomunType = VANILMIRTH
tick = 72000; AutoSkillTimeout = 0
actions = {}
AI(DIETER_ID)
local usouSteinBoss = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == MH_STEINWAND then usouSteinBoss = true end
end
verificar("BossCastReact ativa Stein Wand (Bayeri) contra conjuração de MVP", usouSteinBoss)

-- Eira -> Brisa Silenciosa
actors_db[DIETER_ID].homunType = EIRA
tick = 74000; AutoSkillTimeout = 0
actions = {}
AI(DIETER_ID)
local usouBreezeBoss = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == MH_SILENT_BREEZE then usouBreezeBoss = true end
end
verificar("BossCastReact ativa Brisa Silenciosa (Eira) contra conjuração de MVP", usouBreezeBoss)

-- Restaura Dieter + Amistr
actors_db[DIETER_ID].homunType = DIETER
OldHomunType = AMISTR
actors_db[MVP_ID].motion = MOTION_STAND

-- Teste 14: DynamicSPScale (escala Lava Slide em SP médio/crítico, mas preserva Cinzas Vulcânicas)
DynamicSPScale = 1
SPScaleMidPercent = 35
SPScaleLowPercent = 18
SPScaleLowLevel = 1
DieterLavaSlideLevel = 5
AttackSkillReserveSP = 0
ReserveSP = 0

-- SP 25% (<35%): Lava Slide lv 5 deve reduzir para ceil(5/2) = 3
actors_db[DIETER_ID].sp = 250
AttackDebuffUsed = 1; MyState = ATTACK_ST; MyEnemy = MVP_ID; MySkill = 0
tick = 80000; AutoSkillTimeout = 0; AttackTimeout = tick + 20000
actions = {}
AI(DIETER_ID)
local lavaMidLvl = 0
for _, a in ipairs(actions) do
	if a[1] == "SkillGround" and a[4] == MH_LAVA_SLIDE then lavaMidLvl = a[3] end
end
verificar("DynamicSPScale reduz Lava Slide lv 5 -> lv 3 com SP em 25%", lavaMidLvl == 3)

-- SP 10% (<18%): Lava Slide lv 5 deve reduzir para SPScaleLowLevel = 1
actors_db[DIETER_ID].sp = 100
MyState = ATTACK_ST; MyEnemy = MVP_ID; MySkill = 0
tick = 82000; AutoSkillTimeout = 0; AttackTimeout = tick + 20000
actions = {}
AI(DIETER_ID)
local lavaLowLvl = 0
for _, a in ipairs(actions) do
	if a[1] == "SkillGround" and a[4] == MH_LAVA_SLIDE then lavaLowLvl = a[3] end
end
verificar("DynamicSPScale reduz Lava Slide lv 5 -> lv 1 com SP crítico em 10%", lavaLowLvl == 1)

-- SP 10% mas debuff (Cinzas Vulcânicas) deve manter nível 5 intacto!
AttackDebuffUsed = 0; AttackDebuffLastTime = 0
MyState = ATTACK_ST; MyEnemy = MVP_ID; MySkill = 0
tick = 84000; AutoSkillTimeout = 0; AttackTimeout = tick + 20000
actions = {}
AI(DIETER_ID)
local ashLowSpLvl = 0
for _, a in ipairs(actions) do
	if a[1] == "SkillGround" and a[4] == MH_VOLCANIC_ASH then ashLowSpLvl = a[3] end
end
verificar("DynamicSPScale preserva Cinzas Vulcânicas (DEBUFF_ATK) no nível máximo (5)", ashLowSpLvl == 5)
actors_db[DIETER_ID].sp = 900

-- Teste 15: SmartPyroclastic + PyroclasticCustomDuration
UseDieterPyroclastic = 1
SmartPyroclastic = 1
PyroclasticCustomDuration = 123000
SOwnerBuffTimeout = 0
BossPresent = 0
MyState = IDLE_ST
Targets = {}
actors_db[OWNER].motion = MOTION_STAND
tick = 90000; AutoSkillTimeout = 0
actions = {}
DoAutoBuffs(1)
local usouPyroIdle = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == MH_PYROCLASTIC then usouPyroIdle = true end
end
verificar("SmartPyroclastic evita conjurar Piroclástico com dono fora de combate e sem MVP", not usouPyroIdle)

-- Agora com MVP presente (ou combate): deve conjurar e usar PyroclasticCustomDuration
BossPresent = 1
actions = {}
DoAutoBuffs(1)
local usouPyroBoss = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == MH_PYROCLASTIC then usouPyroBoss = true end
end
verificar("SmartPyroclastic conjura Piroclástico com MVP presente e aplica duração customizada", usouPyroBoss and SOwnerBuffTimeout == AutoSkillCastTimeout + 123000)
UseDieterPyroclastic = 0

-- Teste 16: SmartObstacleAvoid (desvio lateral CW/CCW quando preso em obstáculo)
SmartObstacleAvoid = 1
MyState = CHASE_ST; MyEnemy = MVP_ID; MySkill = 0
actors_db[DIETER_ID].x, actors_db[DIETER_ID].y, actors_db[DIETER_ID].motion = 100, 100, MOTION_STAND
actors_db[MVP_ID].x, actors_db[MVP_ID].y = 104, 100
MyPosX[1], MyPosY[1] = 100, 100
MyPosX[3], MyPosY[3] = 100, 100
MyStates[1], MyStates[2], MyStates[3] = CHASE_ST, CHASE_ST, CHASE_ST
ChaseGiveUpCount = 1 -- será incrementado para 2 (par -> AdjustCW)
AureumResetTickCache()
actions = {}
OnCHASE_ST()
local desviouLateral = false
for _, a in ipairs(actions) do
	-- AdjustCW(100,100, 104,100) => (100, 96)
	if a[1] == "Move" and a[3] == 100 and a[4] == 96 then desviouLateral = true end
end
verificar("SmartObstacleAvoid executa desvio perpendicular (AdjustCW) ao travar", desviouLateral)

-- Teste 17: Cache por ciclo (tick) em H_Extra.lua (OnAIstart limpa cache de GetTact e AureumGetPos)
OnAIstart()
rawGetTactCalls = 0
local t1 = GetTact(TACT_BASIC, MVP_ID)
local t2 = GetTact(TACT_BASIC, MVP_ID)
local t3 = GetTact(TACT_BASIC, MVP_ID)
verificar("Cache por tick de GetTact evita chamadas duplicadas no mesmo ciclo", t1 == TACT_ATTACK_TOP and t2 == t1 and t3 == t1 and rawGetTactCalls == 1)
OnAIstart()
local t4 = GetTact(TACT_BASIC, MVP_ID)
verificar("OnAIstart limpa o cache de GetTact para o novo ciclo", t4 == TACT_ATTACK_TOP and rawGetTactCalls == 2)

-- Teste 18: Telemetria opcional (EnableTelemetry = 1)
os.execute("mkdir -p /tmp/aureumai_test/data")
AureumResetStats()
EnableTelemetry = 1
TelemetryInterval = 5000
actors_db[DIETER_ID].x, actors_db[DIETER_ID].y = 101, 100
actors_db[MVP_ID].x, actors_db[MVP_ID].y = 102, 100
MyState = ATTACK_ST; MyEnemy = MVP_ID; MySkill = 0
tick = 100000; AutoSkillTimeout = 0; AttackTimeout = tick + 20000
AI(DIETER_ID)
FailSkillUse(-1)
if AureumOnUnreachable ~= nil then AureumOnUnreachable(MVP_ID) end
tick = 106000; AutoSkillTimeout = 0; AttackTimeout = tick + 20000
AI(DIETER_ID)
local statFile = io.open("/tmp/aureumai_test/data/AureumStats_H.txt", "r")
local statContent = ""
if statFile then
	statContent = statFile:read("*a")
	statFile:close()
end
verificar("EnableTelemetry contabiliza ticks/falhas/inalcançáveis/boss e grava AureumStats_H.txt",
	AureumStats.ticks >= 2 and AureumStats.skillFails == 1 and AureumStats.unreachables == 1 and AureumStats.bossDetections >= 1 and string.find(statContent, "Relatório de Telemetria") ~= nil)
EnableTelemetry = 0

-- Teste 19: Servidores Private rAthena / Hercules (GIDs de monstros >= 110000000 > MagicNumber2)
local PRIV_OWNER, PRIV_VANIL, PRIV_MOB = 2000001, 110000001, 110000500
actors_db[PRIV_OWNER] = {x=100, y=100, motion=MOTION_STAND, hp=10000, maxhp=10000, sp=1000, maxsp=1000, isMonster=0}
actors_db[PRIV_VANIL] = {owner=PRIV_OWNER, x=101, y=100, motion=MOTION_STAND, range=1, hp=3000, maxhp=3000, sp=250, maxsp=250, homunType=VANILMIRTH, isMonster=0}
actors_db[PRIV_MOB]   = {x=102, y=100, motion=MOTION_STAND, hp=10000, maxhp=10000, homunType=1002, target=0, isMonster=1}
MyState = IDLE_ST; MyEnemy = 0; MySkill = 0
GuardTimeout = 200000; SDefensiveTimeout = 200000
tick = 120000; AutoSkillTimeout = 0; AttackTimeout = tick + 20000
actions = {}
AI(PRIV_VANIL)
tick = 120600; AutoSkillTimeout = 0; AttackTimeout = tick + 20000
actions = {}
AI(PRIV_VANIL)
local atacouMobHighGID = false
for _, a in ipairs(actions) do
	if a[1] == "Attack" and a[3] == PRIV_MOB then atacouMobHighGID = true end
end
verificar("Servidor private (rAthena/Hercules): monstro com GID 110000500 não é confundido com jogador e é atacado automaticamente",
	IsPlayer(PRIV_MOB) == 0 and Monsters[PRIV_MOB] == 1 and atacouMobHighGID)
actors_db[PRIV_OWNER] = nil; actors_db[PRIV_VANIL] = nil; actors_db[PRIV_MOB] = nil

-- Teste 20: AvoidMVPMode (1 = congela totalmente ao ver MVP; 2 = apenas ignora MVPs)
local NORM_MOB = 110000777
actors_db[NORM_MOB] = {x=101, y=101, motion=MOTION_STAND, hp=5000, maxhp=5000, homunType=1002, target=0, isMonster=1}
actors_db[DIETER_ID].x, actors_db[DIETER_ID].y = 101, 100
actors_db[MVP_ID].x, actors_db[MVP_ID].y, actors_db[MVP_ID].motion = 102, 100, MOTION_STAND
AvoidMVPMode = 1
GuardTimeout = 0 -- mesmo com buff vencido, não deve conjurar nada!
MyState = IDLE_ST; MyEnemy = 0; MySkill = 0
tick = 130000; AutoSkillTimeout = 0
actions = {}
AI(DIETER_ID)
verificar("AvoidMVPMode=1 congela completamente (0 ações) ao detectar MVP vivo na tela",
	BossPresent == 1 and #actions == 0 and MyState == IDLE_ST and MyEnemy == 0)

-- AvoidMVPMode=2: ignora o MVP, mas ataca o monstro comum ao lado!
AvoidMVPMode = 2
GuardTimeout = tick + 60000; SDefensiveTimeout = tick + 60000
MyState = IDLE_ST; MyEnemy = 0; MySkill = 0
tick = 131000; AutoSkillTimeout = 0; AttackTimeout = tick + 20000
actions = {}
AI(DIETER_ID)
tick = 131600; AutoSkillTimeout = 0; AttackTimeout = tick + 20000
actions = {}
AI(DIETER_ID)
local atacouComum = false
local atacouMvp = false
for _, a in ipairs(actions) do
	if a[1] == "Attack" and a[3] == NORM_MOB then atacouComum = true end
	if a[1] == "Attack" and a[3] == MVP_ID then atacouMvp = true end
end
verificar("AvoidMVPMode=2 ignora MVP e ataca monstro comum normalmente", atacouComum and not atacouMvp and Targets[MVP_ID] == nil)
AvoidMVPMode = 0
actors_db[NORM_MOB] = nil

-- Teste 21: Proteção de Lealdade / Modo Sobrevivência (SurvivalRetreatHP / SurvivalResumeHP)
local SURV_MOB = 110000888
actors_db[SURV_MOB] = {x=106, y=100, motion=MOTION_STAND, hp=5000, maxhp=5000, homunType=1002, target=DIETER_ID, isMonster=1}
actors_db[MVP_ID].x, actors_db[MVP_ID].y = 140, 140 -- afasta o MVP do cenário
actors_db[OWNER].x, actors_db[OWNER].y, actors_db[OWNER].target = 100, 100, 0
actors_db[DIETER_ID].x, actors_db[DIETER_ID].y = 105, 100
actors_db[DIETER_ID].hp, actors_db[DIETER_ID].maxhp = 1500, 10000 -- 15% HP (<= 20%)
SurvivalRetreatHP = 20
SurvivalResumeHP = 55
SurvivalMode = 0
UseAutoHeal = 0
GuardTimeout = 200000; SDefensiveTimeout = 200000
MyState = ATTACK_ST; MyEnemy = SURV_MOB; MySkill = 0
tick = 140000; AutoSkillTimeout = 0; AttackTimeout = tick + 20000
actions = {}
AI(DIETER_ID)
local atacouSobrev = false
local moveuParaDono = false
for _, a in ipairs(actions) do
	if a[1] == "Attack" then atacouSobrev = true end
	if a[1] == "Move" or a[1] == "MoveToOwner" then moveuParaDono = true end
end
verificar("SurvivalRetreatHP=20 ativa recuo em 15% HP, cancela ataque e corre para o dono",
	SurvivalMode == 1 and MyEnemy == 0 and MyState == FOLLOW_ST and not atacouSobrev and moveuParaDono)

-- Histerese: em 40% HP (entre 20% e 55%) continua em modo sobrevivência sem oscilar
actors_db[DIETER_ID].hp = 4000
tick = 141000
actions = {}
AI(DIETER_ID)
verificar("SurvivalResumeHP=55 mantém recuo em 40% HP (histerese evita vai-e-volta)",
	SurvivalMode == 1 and MyEnemy == 0)

-- Recuperação: em 60% HP (>= 55%) sai do modo sobrevivência e volta a combater
actors_db[DIETER_ID].hp = 6000
actors_db[DIETER_ID].x, actors_db[DIETER_ID].y = 105, 100
tick = 142000; AutoSkillTimeout = 0; AttackTimeout = tick + 20000
actions = {}
AI(DIETER_ID)
tick = 142600; AutoSkillTimeout = 0; AttackTimeout = tick + 20000
actions = {}
AI(DIETER_ID)
local retomouAtaque = false
for _, a in ipairs(actions) do
	if a[1] == "Attack" and a[3] == SURV_MOB then retomouAtaque = true end
end
verificar("SurvivalResumeHP=55 desativa modo sobrevivência em 60% HP e retoma ataque",
	SurvivalMode == 0 and retomouAtaque)
actors_db[DIETER_ID].hp = 10000
SurvivalRetreatHP = 0
SurvivalMode = 0
actors_db[SURV_MOB] = nil

-- Teste 22: Modo Guarda-Costas / Foco Sincronizado (AssistOwnerMode = 1)
local GUARD_MOB = 110000999
actors_db[GUARD_MOB] = {x=102, y=100, motion=MOTION_STAND, hp=5000, maxhp=5000, homunType=1002, target=0, isMonster=1}
actors_db[OWNER].x, actors_db[OWNER].y, actors_db[OWNER].target, actors_db[OWNER].motion = 100, 100, 0, MOTION_STAND
actors_db[DIETER_ID].x, actors_db[DIETER_ID].y = 101, 100
AssistOwnerMode = 1
GuardTimeout = 200000; SDefensiveTimeout = 200000
MyState = IDLE_ST; MyEnemy = 0; MySkill = 0
tick = 150000; AutoSkillTimeout = 0; AttackTimeout = tick + 20000
actions = {}
AI(DIETER_ID)
tick = 150600
AI(DIETER_ID)
local puxouPassivo = false
for _, a in ipairs(actions) do
	if a[1] == "Attack" and a[3] == GUARD_MOB then puxouPassivo = true end
end
verificar("AssistOwnerMode=1 não puxa monstros passivos quando o dono está ocioso",
	not puxouPassivo and MyEnemy == 0)

-- Dono mira/ataca o monstro -> homúnculo foca imediatamente o mesmo alvo!
actors_db[OWNER].target = GUARD_MOB
tick = 151200; AutoSkillTimeout = 0; AttackTimeout = tick + 20000
actions = {}
AI(DIETER_ID)
tick = 151800; AutoSkillTimeout = 0; AttackTimeout = tick + 20000
actions = {}
AI(DIETER_ID)
local focouAlvoDono = false
for _, a in ipairs(actions) do
	if a[1] == "Attack" and a[3] == GUARD_MOB then focouAlvoDono = true end
end
verificar("AssistOwnerMode=1 foca imediatamente o alvo que o dono está atacando",
	focouAlvoDono)

-- Dono sem alvo, mas monstro ataca o dono -> homúnculo defende imediatamente!
actors_db[OWNER].target = 0
actors_db[GUARD_MOB].target = OWNER
actors_db[GUARD_MOB].motion = MOTION_ATTACK
MyState = IDLE_ST; MyEnemy = 0; MySkill = 0
tick = 152400; AutoSkillTimeout = 0; AttackTimeout = tick + 20000
actions = {}
AI(DIETER_ID)
tick = 153000; AutoSkillTimeout = 0; AttackTimeout = tick + 20000
actions = {}
AI(DIETER_ID)
local defendeuDono = false
for _, a in ipairs(actions) do
	if a[1] == "Attack" and a[3] == GUARD_MOB then defendeuDono = true end
end
verificar("AssistOwnerMode=1 defende imediatamente quando um monstro ataca o dono",
	defendeuDono)
AssistOwnerMode = 0
actors_db[GUARD_MOB] = nil

-- Teste 23: Dance Attack (UseDanceAttack = 1 cancela animação com passo lateral para aumentar ASPD)
local DANCE_MOB = 110001111
actors_db[DANCE_MOB] = {x=102, y=100, motion=MOTION_STAND, hp=5000, maxhp=5000, homunType=1002, target=DIETER_ID, isMonster=1}
actors_db[OWNER].x, actors_db[OWNER].y, actors_db[OWNER].target = 100, 100, 0
actors_db[DIETER_ID].x, actors_db[DIETER_ID].y = 101, 100
UseDanceAttack = 1
UseAttackSkill = 0 -- força ataque básico (MySkill == 0) para isolar o Dance Attack
MyAttackStanceX, MyAttackStanceY = 0, 0
MyState = ATTACK_ST; MyEnemy = DANCE_MOB; MySkill = 0; MyStates[1] = ATTACK_ST
AttackGiveUpCount = 0
GuardTimeout = 200000; SDefensiveTimeout = 200000
tick = 160000; AutoSkillTimeout = tick + 5000; AttackTimeout = tick + 20000
actions = {}
OnATTACK_ST()
local danceMoveOut, danceAtk, danceMoveBack = false, false, false
for _, a in ipairs(actions) do
	if a[1] == "Move" and a[3] == 102 and a[4] == 100 then danceMoveOut = true end
	if danceMoveOut and a[1] == "Attack" and a[3] == DANCE_MOB then danceAtk = true end
	if danceAtk and a[1] == "Move" and a[3] == 101 and a[4] == 100 then danceMoveBack = true end
end
verificar("UseDanceAttack=1 executa Dance Attack (Move lateral -> Attack -> Move de volta)",
	danceMoveOut and danceAtk and danceMoveBack)

-- Com UseDanceAttack=0 não faz os passos laterais
UseDanceAttack = 0; BerserkMode = 0
actions = {}
OnATTACK_ST()
local moveuSemDance = false
for _, a in ipairs(actions) do
	if a[1] == "Move" then moveuSemDance = true end
end
verificar("UseDanceAttack=0 ataca parado sem executar passos de Dance Attack", not moveuSemDance)
UseAttackSkill = 1
actors_db[DANCE_MOB] = nil

-- Teste 24: Ataque + Skill instantâneos no 1º tick após telar (SpawnDelay = 0 + FastChange + Fix MobileAggroDist)
local TP_OWNER, TP_VANIL, TP_MOB_MID, TP_MOB_DISTANT, TP_MOB_NEAR = 2000010, 110002001, 110002010, 110002012, 110002011
dofile("presets/Vanilmirth_Transclasse_Config.lua")
dofile("USER_AI/H_Tactics.lua")
OwnerPosX, OwnerPosY = {0,0,0,0,0,0,0,0,0,0}, {0,0,0,0,0,0,0,0,0,0}
actors_db[TP_OWNER]   = {x=100, y=100, motion=MOTION_STAND, hp=10000, maxhp=10000, sp=1000, maxsp=1000, isMonster=0}
actors_db[TP_VANIL]   = {owner=TP_OWNER, x=101, y=100, motion=MOTION_STAND, range=1, hp=3000, maxhp=3000, sp=250, maxsp=250, homunType=VANILMIRTH, isMonster=0}
actors_db[TP_MOB_MID] = {x=105, y=100, motion=MOTION_STAND, hp=8000, maxhp=8000, homunType=1002, target=0, isMonster=1}
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0
AutoSkillTimeout = 0; GuardTimeout = 300000; SDefensiveTimeout = 300000
tick = 170000
actions = {}
AI(TP_VANIL) -- 1º tick exato pós-teleporte (0ms)!
local tpSkillMid, tpMoveMid = false, false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == HVAN_CAPRICE and a[5] == TP_MOB_MID then tpSkillMid = true end
	if a[1] == "Move" then tpMoveMid = true end
end
verificar("Pós-teleporte (0ms, monstro a 4 células): dispara Capricho + já inicia aproximação (Move) no 1º tick",
	SpawnDelay == 0 and tpSkillMid and tpMoveMid)

-- Asa de Mosca / Teleporte no MESMO mapa durante combate: salta para (250,250) com monstro a 10 células (> MobileAggroDist=7)!
actors_db[TP_MOB_MID] = nil
actors_db[TP_OWNER].x, actors_db[TP_OWNER].y = 250, 250
actors_db[TP_VANIL].x, actors_db[TP_VANIL].y = 251, 250
actors_db[TP_MOB_DISTANT] = {x=260, y=250, motion=MOTION_STAND, hp=8000, maxhp=8000, homunType=1002, target=0, isMonster=1}
MyState = ATTACK_ST; MyEnemy = 999999 -- simula combate antigo interrompido pela Asa de Mosca
AutoSkillTimeout = 0
tick = 170500
actions = {}
AI(TP_VANIL)
local tpMovedDistant = false
for _, a in ipairs(actions) do
	if a[1] == "Move" then tpMovedDistant = true end
end
verificar("Asa de Mosca no mesmo mapa: sincroniza OwnerPosX e engaja monstro afastado (10 células) no 1º tick sem esperar 10 ciclos",
	GetAggroDist() == StationaryAggroDist and MyEnemy == TP_MOB_DISTANT and tpMovedDistant)

-- Mesmo teste com monstro colado (1 célula): IDLE -> CHASE -> ATTACK no 1º tick!
actors_db[TP_MOB_DISTANT] = nil
actors_db[TP_MOB_NEAR] = {x=252, y=250, motion=MOTION_STAND, hp=8000, maxhp=8000, homunType=1002, target=0, isMonster=1}
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0
AutoSkillTimeout = 0
tick = 171000
actions = {}
AI(TP_VANIL)
local tpSkillNear, tpAtkNear = false, false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == HVAN_CAPRICE and a[5] == TP_MOB_NEAR then tpSkillNear = true end
	if a[1] == "Attack" and a[3] == TP_MOB_NEAR then tpAtkNear = true end
end
verificar("Pós-teleporte (0ms, monstro corpo-a-corpo): dispara Attack + Capricho no 1º tick",
	tpSkillNear and tpAtkNear)
actors_db[TP_OWNER] = nil; actors_db[TP_VANIL] = nil; actors_db[TP_MOB_NEAR] = nil

-- Teste 25: Habilidades Reformuladas do AureumRO (Bioexplosão 9x9, S.B.R.44 5400%, Cura da Lif 1s)
local AU_OWNER, AU_VANIL_H, AU_FILIR_H = 2000020, 110003001, 110003002
local AU_MOB_A, AU_MOB_B, AU_MOB_ISO, AU_MOB_TP = 110003010, 110003011, 110003012, 110003013
dofile("presets/Vanilmirth_Transclasse_Config.lua")
dofile("USER_AI/H_Tactics.lua")
OwnerPosX, OwnerPosY = {0,0,0,0,0,0,0,0,0,0}, {0,0,0,0,0,0,0,0,0,0}
actors_db[AU_OWNER]   = {x=100, y=100, motion=MOTION_STAND, hp=10000, maxhp=10000, sp=1000, maxsp=1000, isMonster=0}
actors_db[AU_VANIL_H] = {owner=AU_OWNER, x=101, y=100, motion=MOTION_STAND, range=9, hp=5960, maxhp=5960, sp=991, maxsp=991, homunType=12, isMonster=0} -- 12 = VANILMIRTH_H
actors_db[AU_MOB_ISO] = {x=102, y=100, motion=MOTION_STAND, hp=8000, maxhp=8000, homunType=1002, target=0, isMonster=1}
actors_db[AU_MOB_A]   = {x=108, y=100, motion=MOTION_STAND, hp=8000, maxhp=8000, homunType=1002, target=0, isMonster=1}
actors_db[AU_MOB_B]   = {x=109, y=100, motion=MOTION_STAND, hp=8000, maxhp=8000, homunType=1002, target=0, isMonster=1}
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0
AutoSkillTimeout = 0; GuardTimeout = 400000; SDefensiveTimeout = 400000
tick = 180000
actions = {}
AI(AU_VANIL_H)
local usouBio1, bioAlvoGrupo, usouCapricho1 = false, false, false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == HVAN_EXPLOSION and a[3] == 3 then
		usouBio1 = true
		if a[5] == AU_MOB_A or a[5] == AU_MOB_B then bioAlvoGrupo = true end
	end
	if a[1] == "SkillObject" and a[4] == HVAN_CAPRICE then usouCapricho1 = true end
end
verificar("AureumRO Vanilmirth evoluído: Bioexplosão (8016 Nv.3) tem prioridade #1 sobre Capricho e mira o grupo 9x9",
	usouBio1 and bioAlvoGrupo and not usouCapricho1)

-- Dentro dos 10s de recarga (3s depois): usa Capricho normalmente e não repete Bioexplosão
tick = 183000; AutoSkillTimeout = 0
actions = {}
AI(AU_VANIL_H)
local usouBioCd, usouCaprichoCd = false, false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == HVAN_EXPLOSION then usouBioCd = true end
	if a[1] == "SkillObject" and a[4] == HVAN_CAPRICE then usouCaprichoCd = true end
end
verificar("AureumRO Vanilmirth evoluído: respeita recarga de 10s da Bioexplosão e usa Capricho no intervalo",
	not usouBioCd and usouCaprichoCd)

-- Ao telar (Asa de Mosca apenas 2s depois, antes dos 10s!): recarga reseta e dispara Bioexplosão na hora!
actors_db[AU_MOB_ISO] = nil; actors_db[AU_MOB_A] = nil; actors_db[AU_MOB_B] = nil
actors_db[AU_OWNER].x, actors_db[AU_OWNER].y = 300, 300
actors_db[AU_VANIL_H].x, actors_db[AU_VANIL_H].y = 301, 300
actors_db[AU_MOB_TP] = {x=306, y=300, motion=MOTION_STAND, hp=8000, maxhp=8000, homunType=1002, target=0, isMonster=1}
tick = 185000; AutoSkillTimeout = 0
actions = {}
AI(AU_VANIL_H)
local bioAposTeleporte = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == HVAN_EXPLOSION and a[5] == AU_MOB_TP then bioAposTeleporte = true end
end
verificar("AureumRO Vanilmirth evoluído: teleporte reseta delay da Bioexplosão e dispara imediatamente no 1º tick",
	bioAposTeleporte)
actors_db[AU_VANIL_H] = nil

-- Filir evoluído (11 = FILIR_H): S.B.R.44 (8012 Nv.3) como prioridade #1 + reset ao telar
dofile("presets/Filir_Transclasse_Config.lua")
actors_db[AU_FILIR_H] = {owner=AU_OWNER, x=305, y=300, motion=MOTION_STAND, range=1, hp=7440, maxhp=7440, sp=613, maxsp=613, homunType=11, isMonster=0}
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0
AutoSkillTimeout = 0; GuardTimeout = 400000; SDefensiveTimeout = 400000
tick = 190000
actions = {}
AI(AU_FILIR_H)
local usouSBR = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == HFLI_SBR44 and a[3] == 3 and a[5] == AU_MOB_TP then usouSBR = true end
end
verificar("AureumRO Filir evoluído: S.B.R.44 (8012 Nv.3) dispara como prioridade #1 em combate", usouSBR)

-- Lif: Cura pelas Mãos ajustada para recarga de 1000 ms (1s) no doInit
verificar("AureumRO Lif: Cura pelas Mãos (HLIF_HEAL) ajustada para recarga de 1s (1000ms)",
	SkillInfo[HLIF_HEAL][6][5] == 1000 and SkillInfo[HLIF_HEAL][8][5] == 1000)

actors_db[AU_OWNER] = nil; actors_db[AU_FILIR_H] = nil; actors_db[AU_MOB_TP] = nil

-- Teste 26: Modo PvP Facções (Bandeira de Facções / @pk)
local PVP_OWNER, PVP_VANIL, PVP_RIVAL, PVP_RIVAL_AGGRO, PVP_FRIEND = 2000040, 110004001, 2000050, 2000051, 2000052
local saved_actors_26 = actors_db
actors_db = {}
dofile("presets/Vanilmirth_Transclasse_Config.lua")
dofile("USER_AI/H_Tactics.lua")
OwnerPosX, OwnerPosY = {0,0,0,0,0,0,0,0,0,0}, {0,0,0,0,0,0,0,0,0,0}
actors_db[PVP_OWNER]  = {x=100, y=100, motion=MOTION_STAND, hp=10000, maxhp=10000, sp=1000, maxsp=1000, homunType=4019, isMonster=0}
actors_db[PVP_VANIL]  = {owner=PVP_OWNER, x=101, y=100, motion=MOTION_STAND, range=9, hp=5960, maxhp=5960, sp=991, maxsp=991, homunType=12, isMonster=0}
actors_db[PVP_RIVAL]  = {x=103, y=100, motion=MOTION_STAND, hp=15000, maxhp=15000, homunType=4008, target=0, isMonster=1} -- Lorde rival marcado hostil pelo @pk
actors_db[PVP_FRIEND] = {x=102, y=101, motion=MOTION_STAND, hp=15000, maxhp=15000, homunType=4010, target=0, isMonster=1} -- Amigo marcado na lista
MyFriends[PVP_FRIEND] = FRIEND

-- 26a) Com PVPmode = 0: NÃO ataca jogador rival mesmo se o servidor marcar isMonster=1
PVPmode = 0
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0
AutoSkillTimeout = 0; GuardTimeout = 500000; SDefensiveTimeout = 500000
tick = 200000
actions = {}
AI(PVP_VANIL)
local atacouComPvpOff = false
for _, a in ipairs(actions) do
	if (a[1] == "Attack" and a[3] == PVP_RIVAL) or (a[1] == "SkillObject" and a[5] == PVP_RIVAL) then
		atacouComPvpOff = true
	end
end
verificar("PvP Facções (PVPmode=0): ignora jogador rival mesmo marcado hostil pelo @pk",
	not atacouComPvpOff and MyEnemy ~= PVP_RIVAL)

-- 26b) Com PVPmode = 1 (Defesa / Revidar): NÃO ataca jogador parado/passando,
--      mas revida IMEDIATAMENTE quando ele ataca o dono (com Capricho, pulando Bioexplosão)!
PVPmode = 1
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0
AutoSkillTimeout = 0; GuardTimeout = 500000; SDefensiveTimeout = 500000
tick = 201000
actions = {}
AI(PVP_VANIL)
local atacouParadoNoDefesa = false
for _, a in ipairs(actions) do
	if (a[1] == "Attack" and a[3] == PVP_RIVAL) or (a[1] == "SkillObject" and a[5] == PVP_RIVAL) then
		atacouParadoNoDefesa = true
	end
end
verificar("PvP Facções Modo 1 (Defesa/Revidar): NÃO ataca jogador parado/passando sem agressão",
	not atacouParadoNoDefesa and MyEnemy ~= PVP_RIVAL)

actors_db[PVP_RIVAL].target = PVP_OWNER
actors_db[PVP_RIVAL].motion = MOTION_ATTACK
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0
AutoSkillTimeout = 0; GuardTimeout = 500000; SDefensiveTimeout = 500000
tick = 201500
actions = {}
AI(PVP_VANIL)
local revidouCapricho, gastouBioEmPlayer, atacouAmigo = false, false, false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == HVAN_CAPRICE and a[5] == PVP_RIVAL then revidouCapricho = true end
	if a[1] == "SkillObject" and a[4] == HVAN_EXPLOSION and a[5] == PVP_RIVAL then gastouBioEmPlayer = true end
	if (a[1] == "Attack" and a[3] == PVP_FRIEND) or (a[1] == "SkillObject" and a[5] == PVP_FRIEND) then atacouAmigo = true end
end
verificar("PvP Facções Modo 1 (Defesa/Revidar): revida rival atacando o dono com Capricho, pula Bioexplosão e protege amigos",
	MyEnemy == PVP_RIVAL and revidouCapricho and not gastouBioEmPlayer and not atacouAmigo)

-- 26c) Com PVPmode = 2 (Agressivo) em mundo aberto (@pk / Bandeira de Facções onde isMonster=0):
--      ataca proativamente jogador rival parado/andando (sem precisar que ele ataque antes),
--      usando GetPVPTact completo de H_Extra.lua, e ignora NPCs/portais (GID >= 110000000)!
PVPmode = 2
actors_db[PVP_RIVAL] = nil
local PVP_NPC = 110009999
actors_db[PVP_NPC] = {x=101, y=101, motion=MOTION_STAND, hp=100, maxhp=100, homunType=45, target=0, isMonster=0} -- Portal/NPC Kafra
actors_db[PVP_RIVAL_AGGRO] = {x=102, y=100, motion=MOTION_STAND, hp=15000, maxhp=15000, homunType=4013, target=0, isMonster=0} -- Rival @pk andando/parado com isMonster=0
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0
AutoSkillTimeout = 0; GuardTimeout = 500000; SDefensiveTimeout = 500000
tick = 202000
actions = {}
AI(PVP_VANIL)
local atacouRivalAberto, atacouNpc = false, false
for _, a in ipairs(actions) do
	if (a[1] == "SkillObject" and a[4] == HVAN_CAPRICE and a[5] == PVP_RIVAL_AGGRO) or (a[1] == "Attack" and a[3] == PVP_RIVAL_AGGRO) then
		atacouRivalAberto = true
	end
	if (a[1] == "SkillObject" and a[5] == PVP_NPC) or (a[1] == "Attack" and a[3] == PVP_NPC) then
		atacouNpc = true
	end
end
verificar("PvP Facções Modo 2 (Agressivo @pk, isMonster=0): ataca rival proativamente (GetPVPTact) e nunca ataca NPC/portal",
	MyEnemy == PVP_RIVAL_AGGRO and atacouRivalAberto and not atacouNpc)

-- 26d) Modo 2 com jogador da mesma facção / zona segura (servidor rejeita Attack -> mytarg continua 0 por 3 ciclos):
--      entra em PvpIgnoreUntil e passa imediatamente para o monstro próximo sem travar!
local PVP_MOB_NEAR = 110004099
actors_db[PVP_MOB_NEAR] = {x=103, y=101, motion=MOTION_STAND, hp=5000, maxhp=5000, homunType=1002, target=0, isMonster=1}
actors_db[PVP_VANIL].target = 0 -- simula servidor rejeitando o ataque no player da mesma facção
for step = 1, 4 do
	tick = 202000 + step * 300
	AutoSkillTimeout = tick + 5000
	actions = {}
	AI(PVP_VANIL)
end
verificar("PvP Facções Modo 2 (mesma facção / cidade segura): pausa jogador não-atacável após 3 ciclos rejeitados e foca o monstro",
	(PvpIgnoreUntil[PVP_RIVAL_AGGRO] or 0) > tick and MyEnemy == PVP_MOB_NEAR)

PVPmode = 0
MyFriends[PVP_FRIEND] = nil

-- Teste 27: Ajuste Fino Bioexplosão (VanilBioExplosionMinMobs) & S.B.R.44 (AureumSpecialPriorityOnly)
actors_db = {}
local T27_OWNER, T27_VANIL, T27_FILIR = 2000060, 110005001, 110005002
local T27_MOB_SOLO, T27_MOB_PAIR, T27_MOB_PRIO = 110005010, 110005011, 110005012
dofile("presets/Vanilmirth_Transclasse_Config.lua")
dofile("USER_AI/H_Tactics.lua")
MyTact[1098] = {TACT_ATTACK_H,SKILL_ALWAYS,KITE_NEVER,CAST_REACT,PUSH_NEVER,DEBUFF_NEVER,CLASS_BOTH,RESCUE_NEVER,-1,SNIPE_DISABLE,KS_ALWAYS,2,CHASE_ALWAYS} -- Anubis (Placa)
OwnerPosX, OwnerPosY = {0,0,0,0,0,0,0,0,0,0}, {0,0,0,0,0,0,0,0,0,0}
actors_db[T27_OWNER]    = {x=100, y=100, motion=MOTION_STAND, hp=10000, maxhp=10000, sp=1000, maxsp=1000, homunType=4019, isMonster=0}
actors_db[T27_VANIL]    = {owner=T27_OWNER, x=101, y=100, motion=MOTION_STAND, range=9, hp=5960, maxhp=5960, sp=991, maxsp=991, homunType=12, isMonster=0}
actors_db[T27_MOB_SOLO] = {x=103, y=100, motion=MOTION_STAND, hp=8000, maxhp=8000, homunType=1002, target=0, isMonster=1}
VanilBioExplosionMinMobs = 2
AureumSpecialPriorityOnly = 0
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0
AutoSkillTimeout = 0; GuardTimeout = 600000; SDefensiveTimeout = 600000
tick = 210000
actions = {}
AI(T27_VANIL)
local bioSolo, capSolo = false, false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == HVAN_EXPLOSION then bioSolo = true end
	if a[1] == "SkillObject" and a[4] == HVAN_CAPRICE then capSolo = true end
end
verificar("VanilBioExplosionMinMobs=2: com 1 monstro sozinho guarda Bioexplosão e usa Capricho",
	not bioSolo and capSolo)

-- Com 2 monstros dentro do 9x9: dispara Bioexplosão!
actors_db[T27_MOB_PAIR] = {x=104, y=100, motion=MOTION_STAND, hp=8000, maxhp=8000, homunType=1002, target=0, isMonster=1}
AutoSkillTimeout = 0
tick = 211000
actions = {}
AI(T27_VANIL)
local bioGrupo = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == HVAN_EXPLOSION then bioGrupo = true end
end
verificar("VanilBioExplosionMinMobs=2: com 2 monstros no 9x9 dispara Bioexplosão imediatamente", bioGrupo)

-- Filir com AureumSpecialPriorityOnly=1: guarda S.B.R.44 contra mob comum quando há Anubis (Placa/TACT_ATTACK_H) vivo na tela
actors_db[T27_VANIL] = nil; actors_db[T27_MOB_PAIR] = nil
dofile("presets/Filir_Transclasse_Config.lua")
AureumSpecialPriorityOnly = 1
actors_db[T27_FILIR]    = {owner=T27_OWNER, x=102, y=100, motion=MOTION_STAND, range=1, hp=7440, maxhp=7440, sp=613, maxsp=613, homunType=11, isMonster=0}
actors_db[T27_MOB_PRIO] = {x=109, y=100, motion=MOTION_STAND, hp=20000, maxhp=20000, homunType=1098, target=0, isMonster=1} -- Anubis distante (TACT_ATTACK_H)
DoneInit = 0; MyState = ATTACK_ST; MyEnemy = T27_MOB_SOLO; MySkill = 0
AutoSkillTimeout = 0; GuardTimeout = 600000; SDefensiveTimeout = 600000
tick = 212000
actions = {}
AI(T27_FILIR)
local sbrEmComum = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == HFLI_SBR44 and a[5] == T27_MOB_SOLO then sbrEmComum = true end
end
verificar("AureumSpecialPriorityOnly=1 (Filir): guarda S.B.R.44 em mob comum quando há alvo de Placa vivo na tela",
	not sbrEmComum)

-- Ao encostar no alvo de Placa (Anubis): dispara S.B.R.44 imediatamente!
actors_db[T27_MOB_PRIO].x = 103
MyEnemy = T27_MOB_PRIO; MyState = ATTACK_ST; AutoSkillTimeout = 0
tick = 213000
actions = {}
AI(T27_FILIR)
local sbrEmPrio = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == HFLI_SBR44 and a[5] == T27_MOB_PRIO then sbrEmPrio = true end
end
verificar("AureumSpecialPriorityOnly=1 (Filir): dispara S.B.R.44 imediatamente ao engajar o alvo de Placa", sbrEmPrio)
VanilBioExplosionMinMobs = 1; AureumSpecialPriorityOnly = 0

-- Teste 28: Prioridade de Auto-Defesa (DefendOwnerFirst = 1)
actors_db = {}
local T28_OWNER, T28_FILIR = 2000070, 110006001
local T28_HITTING_HOMUN, T28_ATTACKING_OWNER = 110006010, 110006011
dofile("presets/Filir_Transclasse_Config.lua")
dofile("USER_AI/H_Tactics.lua")
MyTact[1098] = {TACT_ATTACK_H,SKILL_ALWAYS,KITE_NEVER,CAST_REACT,PUSH_NEVER,DEBUFF_NEVER,CLASS_BOTH,RESCUE_NEVER,-1,SNIPE_DISABLE,KS_ALWAYS,2,CHASE_ALWAYS}
OwnerPosX, OwnerPosY = {0,0,0,0,0,0,0,0,0,0}, {0,0,0,0,0,0,0,0,0,0}
actors_db[T28_OWNER]           = {x=100, y=100, motion=MOTION_STAND, hp=10000, maxhp=10000, sp=1000, maxsp=1000, homunType=4019, isMonster=0}
actors_db[T28_FILIR]           = {owner=T28_OWNER, x=101, y=100, motion=MOTION_STAND, range=1, hp=7440, maxhp=7440, sp=613, maxsp=613, homunType=11, isMonster=0}
actors_db[T28_HITTING_HOMUN]   = {x=102, y=100, motion=MOTION_ATTACK, hp=20000, maxhp=20000, homunType=1098, target=T28_FILIR, isMonster=1} -- Placa batendo no homun (prio 5, dist 1)
actors_db[T28_ATTACKING_OWNER] = {x=105, y=100, motion=MOTION_ATTACK, hp=8000, maxhp=8000, homunType=1002, target=T28_OWNER, isMonster=1} -- Mob comum batendo no dono (prio 4, dist 4)

DefendOwnerFirst = 0
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0
AutoSkillTimeout = 0; GuardTimeout = 700000; SDefensiveTimeout = 700000
tick = 220000
actions = {}
AI(T28_FILIR)
verificar("DefendOwnerFirst=0: mantém prioridade normal (foca mob de Placa colado no homúnculo)",
	MyEnemy == T28_HITTING_HOMUN)

DefendOwnerFirst = 1
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0
AutoSkillTimeout = 0; GuardTimeout = 700000; SDefensiveTimeout = 700000
tick = 221000
actions = {}
AI(T28_FILIR)
verificar("DefendOwnerFirst=1: prioriza imediatamente o monstro que está batendo no dono acima do mob no homúnculo",
	MyEnemy == T28_ATTACKING_OWNER)

DefendOwnerFirst = 0
actors_db = saved_actors_26

-- Teste 29: Espíritos de Invocação do Espiritualista (AureumRO — Rebalance Taekwon, /merai)
local SP_OWNER, SP_UNIT, SP_MOB = 2000090, 110009001, 110009010
local saved_actors_29 = actors_db
actors_db = {}
dofile("USER_AI/M_Config.lua")
dofile("USER_AI/M_Tactics.lua")
AllowKS = 2
OwnerPosX, OwnerPosY = {0,0,0,0,0,0,0,0,0,0}, {0,0,0,0,0,0,0,0,0,0}
actors_db[SP_OWNER] = {x=100, y=100, motion=MOTION_STAND, hp=5000, maxhp=10000, sp=1000, maxsp=1000, homunType=4049, isMonster=0}
actors_db[SP_UNIT]  = {owner=SP_OWNER, x=101, y=100, motion=MOTION_STAND, range=1, hp=18000, maxhp=18000, sp=1000, maxsp=1000, merType=99, isMonster=0}
actors_db[SP_MOB]   = {x=103, y=100, motion=MOTION_ATTACK, hp=8000, maxhp=8000, homunType=1023, target=SP_OWNER, isMonster=1}

-- 29a) Espírito do Cavaleiro (1): usa Provocar em mob atacando o dono e depois Brandir Lança (Nv.10)
AureumSpiritType = 1; SuperPassive = 0; UseAttackSkill = 1; UseSkillOnly = -1; DefendOwnerFirst = 1
SpiritKnightProvoke = 1; SpiritKnightBrandish = 1
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0; AutoSkillTimeout = 0; tick = 240000
actions = {}
AI(SP_UNIT)
local cavProvocou = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and (a[4] == MER_PROVOKE or a[4] == SM_PROVOKE) and a[5] == SP_MOB then cavProvocou = true end
end
-- Próximo tick (mob já provocado -> Brandir Lança em alcance 2)
tick = 241200; AutoSkillTimeout = 0
actions = {}
AI(SP_UNIT)
local cavBrandiu = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and (a[4] == ML_BRANDISH or a[4] == KN_BRANDISHSPEAR) and a[5] == SP_MOB then cavBrandiu = true end
end
verificar("Espírito do Cavaleiro (AureumRO): usa Provocar no mob batendo no dono e Brandir Lança (Nv.10)",
	cavProvocou and cavBrandiu)

-- 29b) Espírito do Templário (2): Guardião passivo (não ataca) e conjura Redenção no dono
AureumSpiritType = 2; SuperPassive = 1; UseAttackSkill = 0; SpiritCrusDevotion = 1
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0; AutoSkillTimeout = 0; tick = 243000
actions = {}
AI(SP_UNIT)
local tempRedencao, tempAtacou = false, false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and (a[4] == ML_DEVOTION or a[4] == CR_DEVOTION) and a[5] == SP_OWNER then tempRedencao = true end
	if a[1] == "Attack" then tempAtacou = true end
end
verificar("Espírito do Templário (AureumRO): conjura Redenção no dono e não ataca monstros",
	tempRedencao and not tempAtacou)

-- 29c) Espírito do Bruxo (3): conjura magia AoE (Nevasca) à distância (5 células) sem dar ataque básico
actors_db[SP_MOB].x = 106; actors_db[SP_MOB].y = 100
AureumSpiritType = 3; SuperPassive = 0; UseAttackSkill = 1; UseSkillOnly = 1
SpiritWizStormGust = 1; SpiritWizMeteor = 1; SpiritWizPriority = 1
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0; AutoSkillTimeout = 0; tick = 245000
actions = {}
AI(SP_UNIT)
local bruxoAoE, bruxoMelee = false, false
for _, a in ipairs(actions) do
	if a[1] == "SkillGround" and a[4] == WZ_STORMGUST then bruxoAoE = true end
	if a[1] == "Attack" then bruxoMelee = true end
end
verificar("Espírito do Bruxo (AureumRO): dispara Nevasca AoE à distância sem ataque básico",
	bruxoAoE and not bruxoMelee)

-- 29d) Espírito do Sacerdote (4): cura o dono (HP 50% < 80%) com Curar Nv.10 sem atacar monstros
actors_db[SP_OWNER].hp = 5000
AureumSpiritType = 4; SuperPassive = 1; UseAttackSkill = 0; HealOwnerHP = 80; SpiritPriestHeal = 1
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0; AutoSkillTimeout = 0; tick = 247000
actions = {}
AI(SP_UNIT)
local sacCurou, sacAtacou = false, false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == AL_HEAL and a[5] == SP_OWNER then sacCurou = true end
	if a[1] == "Attack" then sacAtacou = true end
end
verificar("Espírito do Sacerdote (AureumRO): cura dono (<80% HP) automaticamente sem atacar monstros",
	sacCurou and not sacAtacou)

-- 29e) Espírito do Caçador (5): ativa Caminho do Vento (tick 1) e dispara Rajada de Flechas à distância (tick 2)
AureumSpiritType = 5; SuperPassive = 0; UseAttackSkill = 1; UseSkillOnly = -1
SpiritHunterWindWalk = 1; SpiritHunterDoubleStrafe = 1
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0; AutoSkillTimeout = 0; tick = 249000
actions = {}
AI(SP_UNIT)
local cacVento = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == SN_WINDWALK and a[5] == SP_UNIT then cacVento = true end
end
tick = 249600
actions = {}
AI(SP_UNIT)
local cacRajada = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and (a[4] == MA_DOUBLE or a[4] == AC_DOUBLE) and a[5] == SP_MOB then cacRajada = true end
end
verificar("Espírito do Caçador (AureumRO): ativa Caminho do Vento e dispara Rajada de Flechas à distância",
	cacVento and cacRajada)

AureumSpiritType = 0; SuperPassive = 0
actors_db = saved_actors_29

-- Teste 30: Correções v3.1.1 de Mercenários & Espíritos (/merai)
local saved_actors_30 = actors_db
local saved_IsHomun_30 = IsHomun
local saved_TypeString_30 = TypeString
local saved_MercCtx_30 = AureumIsMercContext
local M30_OWNER, M30_UNIT, M30_MOB1, M30_MOB2 = 2000070, 110008001, 110008010, 110008011

-- 30a) Bug de clientes modernos onde IsHomun(merc) retorna 1 (GetV(V_HOMUNTYPE)==0 ~= nil) em TypeString="M"
actors_db = {}
actors_db[M30_OWNER] = {x=100, y=100, motion=MOTION_STAND, hp=10000, maxhp=10000, sp=1000, maxsp=1000, isMonster=0}
actors_db[M30_UNIT]  = {owner=M30_OWNER, x=101, y=100, motion=MOTION_STAND, range=9, hp=8000, maxhp=8000, sp=500, maxsp=500, homunType=0, merType=nil, isMonster=0}
actors_db[M30_MOB1]  = {x=106, y=100, motion=MOTION_STAND, hp=9000, maxhp=9000, homunType=1002, target=0, isMonster=1}
dofile("USER_AI/M_Config.lua")
dofile("USER_AI/M_Tactics.lua")
TypeString = "M"
AureumIsMercContext = 0
-- Simula cliente moderno com AzzyUtil stock retornando IsHomun == 1 para mercenário (homunType=0 ~= nil)
IsHomun = function() return 1 end
AureumMercClass = 1; AureumSpiritType = 0; SuperPassive = 0; UseAttackSkill = 1; UseSkillOnly = -1; UseOffensiveBuff = 0; UseAutoMag = 0; UseBlessingOwner = 0; UseIncAgiOwner = 0
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0; AutoSkillTimeout = 0; tick = 260000
actions = {}
AI(M30_UNIT)
local m30_fixedIsHomun = (IsHomun(M30_UNIT) == 0)
local m30_archDouble, m30_archAtkSameTick = false, false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == MA_DOUBLE and a[5] == M30_MOB1 then m30_archDouble = true end
	if a[1] == "Attack" then m30_archAtkSameTick = true end
end
verificar("Mercenário /merai (cliente moderno V_HOMUNTYPE==0): corrige IsHomun->0 e dispara MA_DOUBLE sem Attack sobrescrever",
	m30_fixedIsHomun and m30_archDouble and not m30_archAtkSameTick)

-- 30b) Mercenários Clássicos com GetMerType()==0 (Arqueiro AoE, Espadachim, Lanceiro, Suporte)
-- Arqueiro AoE (2 monstros -> MA_SHOWER)
actors_db[M30_MOB2] = {x=107, y=100, motion=MOTION_STAND, hp=9000, maxhp=9000, homunType=1002, target=0, isMonster=1}
AureumMercClass = 1; AutoMobMode = 2; AutoMobCount = 2; AutoSkillTimeout = 0; tick = 261000
MyState = IDLE_ST; MyEnemy = 0; MySkill = 0
actions = {}
AI(M30_UNIT)
local m30_archShower = false
for _, a in ipairs(actions) do
	if a[1] == "SkillGround" and a[4] == MA_SHOWER then m30_archShower = true end
end
verificar("Mercenário Arqueiro (AureumMercClass=1, GetMerType=0): dispara Chuva de Flechas (MA_SHOWER) em grupo", m30_archShower)

-- Espadachim (AureumMercClass=2): ativa MER_QUICKEN (tick 1) e dispara MS_BOWLINGBASH em grupo (tick 2)
actors_db[M30_UNIT].x, actors_db[M30_UNIT].y, actors_db[M30_UNIT].range = 105, 100, 1
AureumMercClass = 2; UseOffensiveBuff = 3; UseDefensiveBuff = 0; AutoMobMode = 2; AutoMobCount = 2
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0; AutoSkillTimeout = 0; tick = 262000
actions = {}
AI(M30_UNIT)
local m30_swordQuicken = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == MER_QUICKEN and a[5] == M30_UNIT then m30_swordQuicken = true end
end
tick = 262700; AutoSkillTimeout = 0
actions = {}
AI(M30_UNIT)
local m30_swordBowling = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == MS_BOWLINGBASH then m30_swordBowling = true end
end
verificar("Mercenário Espadachim (AureumMercClass=2, GetMerType=0): ativa Rapidez (MER_QUICKEN) e dispara Impacto de Tyr (MS_BOWLINGBASH)",
	m30_swordQuicken and m30_swordBowling)

-- Lanceiro (AureumMercClass=3): dispara ML_BRANDISH em grupo
actors_db[M30_UNIT].range = 3
AureumMercClass = 3; UseOffensiveBuff = 0; UseDefensiveBuff = 0; AutoMobMode = 2; AutoMobCount = 2
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0; AutoSkillTimeout = 0; tick = 264000
actions = {}
AI(M30_UNIT)
local m30_spearBrandish = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == ML_BRANDISH then m30_spearBrandish = true end
end
verificar("Mercenário Lanceiro (AureumMercClass=3, GetMerType=0): dispara Brandir Lança (ML_BRANDISH) em grupo", m30_spearBrandish)

-- Suporte (AureumMercClass=4): conjura MER_BLESSING no dono
actors_db[M30_UNIT].x, actors_db[M30_UNIT].y = 101, 100
AureumMercClass = 4; UseBlessingOwner = 3; UseIncAgiOwner = 0; UseKyrieOwner = 0; UseAutoMag = 0; SuperPassive = 1
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0; AutoSkillTimeout = 0; tick = 265000
actions = {}
AI(M30_UNIT)
local m30_supBless = false
for _, a in ipairs(actions) do
	if a[1] == "SkillObject" and a[4] == MER_BLESSING and a[5] == M30_OWNER then m30_supBless = true end
end
verificar("Assistente Suporte (AureumMercClass=4, GetMerType=0): conjura Bênção (MER_BLESSING) no dono", m30_supBless)

-- 30c) Sondagem Adaptativa (AureumCastSmartSkill): Espírito do Cavaleiro alterna ML_BRANDISH(8217) -> KN_BRANDISHSPEAR(57) se SP não cair
actors_db[M30_UNIT].x, actors_db[M30_UNIT].y, actors_db[M30_UNIT].range = 105, 100, 1
actors_db[M30_UNIT].sp, actors_db[M30_UNIT].maxsp = 500, 500
AureumMercClass = 0; AureumSpiritType = 1; SuperPassive = 0; UseAttackSkill = 1; SpiritKnightProvoke = 0; SpiritKnightBrandish = 1; SpiritSkillDelay = 500
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0; AutoSkillTimeout = 0; tick = 270000
actions = {}; AI(M30_UNIT) -- tentativa 1: ML_BRANDISH (8217), SP permanece 500
local probe1 = 0
for _, a in ipairs(actions) do if a[1] == "SkillObject" then probe1 = a[4] end end
tick = 271000; AutoSkillTimeout = 0; AureumSpiritAtkTimeout = 0
actions = {}; AI(M30_UNIT) -- tentativa 2: ML_BRANDISH (8217), SP ainda 500 (failStreak=1)
tick = 272000; AutoSkillTimeout = 0; AureumSpiritAtkTimeout = 0
actions = {}; AI(M30_UNIT) -- tentativa 3: failStreak=2 -> alterna automaticamente para KN_BRANDISHSPEAR (57)!
local probe3 = 0
for _, a in ipairs(actions) do if a[1] == "SkillObject" then probe3 = a[4] end end
verificar("Sondagem Adaptativa (AureumCastSmartSkill): alterna ML_BRANDISH(8217) -> KN_BRANDISHSPEAR(57) quando servidor rejeita ID",
	probe1 == ML_BRANDISH and probe3 == KN_BRANDISHSPEAR)

-- Restaura estado global após Teste 30
AureumMercClass = 0; AureumSpiritType = 0; SuperPassive = 0
TypeString = saved_TypeString_30
AureumIsMercContext = saved_MercCtx_30
IsHomun = saved_IsHomun_30
actors_db = saved_actors_30

-- Teste 31: Confirmação real de Self-Buffs (Magnificat pós-ACD de Agi + Caminho do Vento em Espírito untargetable)
do
local saved_actors_31 = actors_db
local saved_TypeString_31 = TypeString
local saved_IsHomun_31 = IsHomun
local M31_OWNER, M31_UNIT = 2000080, 110008101
actors_db = {}
actors_db[M31_OWNER] = {x=100, y=100, motion=MOTION_STAND, hp=10000, maxhp=10000, sp=1000, maxsp=1000, isMonster=0}
actors_db[M31_UNIT]  = {owner=M31_OWNER, x=101, y=100, motion=MOTION_STAND, range=1, hp=5000, maxhp=5000, sp=1200, maxsp=1200, merType=99, isMonster=0}
dofile("USER_AI/M_Config.lua")
dofile("USER_AI/M_Tactics.lua")
TypeString = "M"
AureumSpiritType = 4; SuperPassive = 1; UseAttackSkill = 0
SpiritPriestHeal = 0; SpiritPriestSanctuary = 0; SpiritPriestBlessing = 1; SpiritPriestIncAgi = 1; SpiritPriestMagnificat = 1
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0; AutoSkillTimeout = 0

-- 31a) Sacerdote: Bênção (8239) -> Agi (8240, ACD 1.3s!) -> Magnificat (alterna 8222/myid -> 74/myid -> 8222/owner sem travar 60s!)
tick = 280000; actions = {}; AI(M31_UNIT) -- Bênção
local b31_bless = false
for _, a in ipairs(actions) do if a[1] == "SkillObject" and a[4] == MER_BLESSING and a[5] == M31_OWNER then b31_bless = true end end
actors_db[M31_UNIT].sp = 1136 -- SP caiu (-64) -> confirma Bênção (180s)!
tick = 280800; actions = {}; AI(M31_UNIT) -- Agi (deve impor ACD 1300ms -> AutoSkillTimeout = 282100)
local b31_agi = false
for _, a in ipairs(actions) do if a[1] == "SkillObject" and a[4] == MER_INCAGI and a[5] == M31_OWNER then b31_agi = true end end
actors_db[M31_UNIT].sp = 1091 -- SP caiu (-45) -> confirma Agi!
tick = 281400; actions = {}; AI(M31_UNIT) -- apenas 600ms pós-Agi: NÃO dispara Mag durante o ACD da Agi!
local b31_prematureMag = false
for _, a in ipairs(actions) do if a[1] == "SkillObject" and (a[4] == PR_MAGNIFICAT or a[4] == MER_MAGNIFICAT) then b31_prematureMag = true end end
tick = 282200; actions = {}; AI(M31_UNIT) -- pós-ACD: tenta MER_MAGNIFICAT(8222) em myid primeiro!
local b31_mag1Sid, b31_mag1Targ = 0, 0
for _, a in ipairs(actions) do if a[1] == "SkillObject" then b31_mag1Sid, b31_mag1Targ = a[4], a[5] end end
-- Simula falha em (8222, myid): SP permanece 1091 -> após confirmDeadline (~1400ms) avança rápido para PR_MAGNIFICAT(74)!
tick = 283800; actions = {}; AI(M31_UNIT) -- detecta falha sem travar 60s
tick = 284800; actions = {}; AI(M31_UNIT) -- dispara candidato #2: PR_MAGNIFICAT(74)
local b31_mag2Sid = 0
for _, a in ipairs(actions) do if a[1] == "SkillObject" then b31_mag2Sid = a[4] end end
-- Simula falha em (74, myid): SP permanece 1091 -> avança rápido para (MER_MAGNIFICAT=8222, alvo=owner)!
tick = 286400; actions = {}; AI(M31_UNIT)
tick = 287400; actions = {}; AI(M31_UNIT)
local b31_mag3Sid, b31_mag3Targ = 0, 0
for _, a in ipairs(actions) do if a[1] == "SkillObject" then b31_mag3Sid, b31_mag3Targ = a[4], a[5] end end
verificar("Espírito do Sacerdote: respeita ACD de Agi (1.3s) e sonda Magnificat (8222/myid -> 74/myid -> 8222/owner) sem travar 60s",
	b31_bless and b31_agi and not b31_prematureMag and b31_mag1Sid == MER_MAGNIFICAT and b31_mag1Targ == M31_UNIT and b31_mag2Sid == PR_MAGNIFICAT and b31_mag3Sid == MER_MAGNIFICAT and b31_mag3Targ == M31_OWNER)

-- 31b) Espírito do Caçador (Caminho do Vento): falha em alvo untargetable (myid) -> alterna rápido para alvo owner e confirma 240s quando SP cai >= 35
AureumSpiritType = 5; SuperPassive = 1; UseAttackSkill = 0; SpiritHunterWindWalk = 1
actors_db[M31_UNIT].sp = 500; actors_db[M31_UNIT].maxsp = 500
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0; AutoSkillTimeout = 0
tick = 290000; actions = {}; AI(M31_UNIT) -- candidato #1: (SN_WINDWALK, 10, myid)
local b31_ww1Targ = 0
for _, a in ipairs(actions) do if a[1] == "SkillObject" and a[4] == SN_WINDWALK then b31_ww1Targ = a[5] end end
-- Simula queda pequena de -12 SP (Rajada de Flechas do servidor): NÃO pode confirmar Caminho do Vento (minSpDrop=35)!
actors_db[M31_UNIT].sp = 488
tick = 290600; actions = {}; AI(M31_UNIT)
local b31_notFalseOk = (AureumSpiritTimers["windwalk"] == nil or AureumSpiritTimers["windwalk"] < 290000 + 200000)
tick = 291600; actions = {}; AI(M31_UNIT) -- candidato #2: (SN_WINDWALK, 10, owner)!
local b31_ww2Targ = 0
for _, a in ipairs(actions) do if a[1] == "SkillObject" and a[4] == SN_WINDWALK then b31_ww2Targ = a[5] end end
-- Agora SP cai -100 (488 -> 388): confirma e grava a duração real de 240s!
actors_db[M31_UNIT].sp = 388
tick = 291800; actions = {}; AI(M31_UNIT)
local b31_wwConfirmed = (AureumSpiritTimers["windwalk"] ~= nil and AureumSpiritTimers["windwalk"] >= 291600 + 200000)
verificar("Espírito do Caçador (Caminho do Vento): ignora queda falsa de -12 SP (Rajada), alterna myid -> owner e só grava 240s com queda real",
	b31_ww1Targ == M31_UNIT and b31_notFalseOk and b31_ww2Targ == M31_OWNER and b31_wwConfirmed)

-- Teste 32: IDs oficiais rAthena 82xx, Templário Nv.5 (Bloqueio/Refletor/Aura Sagrada), normalização MyPVPTact[0] e diagnóstico
verificar("IDs oficiais rAthena/AzzyAI 82xx: MS_REFLECTSHIELD=8205, MA_DOUBLE=8207, ML_BRANDISH=8217, ML_DEFENDER=8219, ML_AUTOGUARD=8220, ML_DEVOTION=8221, MER_MAGNIFICAT=8222, MER_BLESSING=8239, MER_INCAGI=8240",
	MS_REFLECTSHIELD == 8205 and MA_DOUBLE == 8207 and ML_BRANDISH == 8217 and ML_DEFENDER == 8219 and ML_AUTOGUARD == 8220 and ML_DEVOTION == 8221 and MER_MAGNIFICAT == 8222 and MER_BLESSING == 8239 and MER_INCAGI == 8240)

-- 32b) Templário (AureumSpiritType=2): Bloqueio(8220), Escudo Refletor(8205) e Aura Sagrada(8219) em Nv.5 + fallback jogador
AureumSpiritType = 2; SuperPassive = 1; UseAttackSkill = 0
SpiritCrusDevotion = 0; SpiritCrusAutoGuard = 1; SpiritCrusReflect = 1; SpiritCrusDefender = 1
actors_db[M31_UNIT].sp = 500; actors_db[M31_UNIT].maxsp = 500
MyPVPTact = {[0] = {0,0,0,0,0,0,0,0,0,0}} -- simula H_PVP_Tact.lua antigo sem índices 11..13!
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0; AutoSkillTimeout = 0
tick = 300000; actions = {}; AI(M31_UNIT) -- Bloqueio Nv.5 (ML_AUTOGUARD=8220)
local c32_agLv, c32_agSid = 0, 0
for _, a in ipairs(actions) do if a[1] == "SkillObject" then c32_agLv, c32_agSid = a[3], a[4] end end
actors_db[M31_UNIT].sp = 480 -- SP caiu (-20) -> confirma Bloqueio
tick = 300800; actions = {}; AI(M31_UNIT) -- Escudo Refletor Nv.5 (MS_REFLECTSHIELD=8205)
local c32_rs1Lv, c32_rs1Sid = 0, 0
for _, a in ipairs(actions) do if a[1] == "SkillObject" then c32_rs1Lv, c32_rs1Sid = a[3], a[4] end end
-- Simula servidor rejeitar MS_REFLECTSHIELD(8205): em 301700 Reflect agenda retry (+800ms) e já libera Aura Sagrada (ML_DEFENDER=8219 Nv.5)!
tick = 301700; actions = {}; AI(M31_UNIT)
local c32_def1Lv, c32_def1Sid = 0, 0
for _, a in ipairs(actions) do if a[1] == "SkillObject" then c32_def1Lv, c32_def1Sid = a[3], a[4] end end
actors_db[M31_UNIT].sp = 450 -- SP caiu (-30) -> confirma Aura Sagrada Nv.5!
tick = 302700; actions = {}; AI(M31_UNIT) -- agora Reflect retenta automaticamente com CR_REFLECTSHIELD(252) Nv.5!
local c32_rs2Lv, c32_rs2Sid = 0, 0
for _, a in ipairs(actions) do if a[1] == "SkillObject" then c32_rs2Lv, c32_rs2Sid = a[3], a[4] end end
verificar("Espírito do Templário: prioriza 82xx (8220/8205/8219) em Nv.5 e faz fallback para CR_REFLECTSHIELD(252)",
	c32_agSid == ML_AUTOGUARD and c32_agLv == 5 and c32_rs1Sid == MS_REFLECTSHIELD and c32_rs1Lv == 5 and c32_rs2Sid == CR_REFLECTSHIELD and c32_rs2Lv == 5 and c32_def1Sid == ML_DEFENDER and c32_def1Lv == 5)
verificar("Normalização automática de MyPVPTact[0][11..13] no doInit impede spam de AAI_ERROR.log",
	MyPVPTact[0][11] ~= nil and MyPVPTact[0][12] ~= nil and MyPVPTact[0][13] ~= nil)

-- 32c) Log diagnóstico silencioso por padrão (EnableTelemetry=0) e gravado só com EnableTelemetry=1
os.remove("/tmp/aureumai_test/data/AureumMercDiag.txt")
EnableTelemetry = 0; DoneInit = 0; tick = 304000; AI(M31_UNIT)
local silentDiag = io.open("/tmp/aureumai_test/data/AureumMercDiag.txt", "r")
if silentDiag then silentDiag:close() end
EnableTelemetry = 1; DoneInit = 0; tick = 304500; AI(M31_UNIT)
OnSKILL_OBJECT_CMD(10, 383, M31_UNIT)
local diagFile = io.open("/tmp/aureumai_test/data/AureumMercDiag.txt", "r")
local diagText = diagFile and diagFile:read("*a") or ""
if diagFile then diagFile:close() end
EnableTelemetry = 0
verificar("Log diagnóstico (AureumMercDiag.txt): silencioso com EnableTelemetry=0 e registra INIT v3.1.5 / SCAN / Ctrl+R com EnableTelemetry=1",
	silentDiag == nil and string.find(diagText, "INIT v3.1.5", 1, true) ~= nil and string.find(diagText, "SCAN baseR=", 1, true) ~= nil and string.find(diagText, "MANUAL_OBJ skill=383 lv=10", 1, true) ~= nil)

-- Teste 33: Scanner automático (faixas Ragexe 8201..8241 / 8400..8457) + pausa de 10 min (600s) após CYCLE_FAIL
skill_ranges[8241] = 0
AureumSpiritType = 5; SuperPassive = 1; UseAttackSkill = 0; SpiritHunterWindWalk = 1
actors_db[M31_UNIT].sp = 500; actors_db[M31_UNIT].maxsp = 500
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0; AutoSkillTimeout = 0
tick = 310000; actions = {}; AI(M31_UNIT)
local c33_autoWwSid = 0
for _, a in ipairs(actions) do if a[1] == "SkillObject" then c33_autoWwSid = a[4] end end
skill_ranges[8241] = nil
verificar("Scanner automático (AureumScanMercSkills): detecta Caminho do Vento na faixa Ragexe (8241 r=0) e dispara automaticamente",
	AureumDetectedWindWalkID == 8241 and c33_autoWwSid == 8241)

-- 33b) Após ciclo completo sem confirmação em skill bloqueada pelo Ragexe (383): pausa 10 min (600s) sem repetir a cada 30s
AureumSpiritType = 5; SuperPassive = 1; UseAttackSkill = 0; SpiritHunterWindWalk = 1
actors_db[M31_UNIT].sp = 500; actors_db[M31_UNIT].maxsp = 500
DoneInit = 0; MyState = IDLE_ST; MyEnemy = 0; MySkill = 0; AutoSkillTimeout = 0
local t33 = 320000
for step = 1, 12 do
	tick = t33; actions = {}; AI(M31_UNIT)
	t33 = t33 + 800
end
local c33_backoff600 = (AureumSpiritTimers["windwalk"] ~= nil and AureumSpiritTimers["windwalk"] >= 320000 + 500000)
verificar("Pausa inteligente de 10 min (600s) após CYCLE_FAIL evita tentativas repetidas em skills < 8000 bloqueadas pelo Ragexe",
	c33_backoff600)

AureumSpiritType = 0; SuperPassive = 0
TypeString = saved_TypeString_31
IsHomun = saved_IsHomun_31
actors_db = saved_actors_31
end

-- ==================================================================
-- 4. Validação de Presets, Pacotes Modulares de Táticas e Assistente
-- ==================================================================
print("\n=== 4. Validação de Presets, Pacotes de Táticas e Assistente ===")
local presets = {
	"presets/Filir_Transclasse_Config.lua",
	"presets/Vanilmirth_Transclasse_Config.lua",
	"presets/Amistr_Transclasse_Config.lua",
	"presets/Lif_Transclasse_Config.lua",
	"presets/Dieter_MVP_Config.lua",
	"presets/Sera_Suporte_Config.lua",
	"presets/Eira_Ofensivo_Config.lua",
	"presets/Bayeri_Tank_Config.lua",
	"presets/Eleanor_Combo_Config.lua",
}
for _, pr in ipairs(presets) do
	AllowKS = nil; ReapplyAttackDebuff = nil; DynamicBossMode = nil; DynamicSPScale = nil
	SurvivalRetreatHP = nil; AssistOwnerMode = nil
	dofile(pr)
	verificar("Preset carregado com novas opções AureumAI: " .. pr,
		AllowKS ~= nil and ReapplyAttackDebuff ~= nil and DynamicBossMode ~= nil and DynamicSPScale ~= nil and SurvivalRetreatHP ~= nil and AssistOwnerMode ~= nil)
end

local pacotesTaticas = {
	{caminho="presets/taticas/Placas_Eden_Tactics.lua", minimo=80},
	{caminho="presets/taticas/Cheffenia_Tactics.lua", minimo=40},
	{caminho="presets/taticas/BioLab_Tactics.lua", minimo=30},
	{caminho="presets/taticas/Instancias_Tactics.lua", minimo=20},
	{caminho="presets/taticas/Farm_AFK_Tactics.lua", minimo=30},
}
for _, pk in ipairs(pacotesTaticas) do
	MyTact = {}
	AllowKS = 2
	dofile(pk.caminho)
	local count, valido = 0, true
	for k, v in pairs(MyTact) do
		count = count + 1
		for i = 1, 13 do
			if v[i] == nil then valido = false end
		end
	end
	verificar("Pacote de táticas válido (" .. count .. " entradas): " .. pk.caminho, count >= pk.minimo and valido)
end

dofile("USER_AI/M_Config.lua")
dofile("USER_AI/M_Tactics.lua")
local mCount = 0
for _ in pairs(MyTact) do mCount = mCount + 1 end
verificar("M_Config.lua e M_Tactics.lua carregados corretamente", mCount == 3 and AutoDetectPlant == 1 and AllowKS ~= nil and DynamicBossMode ~= nil and SurvivalRetreatHP ~= nil and AssistOwnerMode ~= nil)

-- Limpa eventuais logs gerados em /tmp ou raiz
os.remove("AAIStartH.txt")
os.remove("AAIStartM.txt")
os.remove("AAI_ERROR.log")
os.remove("AureumMercDiag.txt")
os.remove("/tmp/aureumai_test/data/AureumStats_H.txt")
os.remove("/tmp/aureumai_test/data/AureumMercDiag.txt")

print(string.format("\nResumo: %d passaram, %d falharam.", passed, failed))
if failed > 0 then
	os.exit(1)
end

