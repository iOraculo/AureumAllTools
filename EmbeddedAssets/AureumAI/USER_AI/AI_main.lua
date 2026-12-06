---------------------------------------------------------------------
-- AureumAI - Motor Principal da IA de Homúnculo e Assistente
-- AureumAI-Engine-Version: 3.1.5
-- Baseado no AzzyAI 1.56 de Dr. Azzy (iRO Chaos)
-- Otimizado, traduzido para PT-BR e corrigido para servidores RO (Lua 5.0/5.1)
-- Expansões adicionais podem ser feitas nos arquivos H_Extra.lua e M_Extra.lua
---------------------------------------------------------------------
MainVersion="1.56"

-- Funções da biblioteca padrão Lua em cache local (compatível com Lua 5.0 e 5.1)
local math_floor	= math.floor
local math_ceil		= math.ceil
local math_abs		= math.abs
local math_max		= math.max
local math_min		= math.min
local math_sqrt		= math.sqrt
local math_rad		= math.rad
local math_deg		= math.deg
local math_atan2	= math.atan2
local math_sin		= math.sin
local math_cos		= math.cos
local math_random	= math.random
local pairs			= pairs
local ipairs		= ipairs
local pcall			= pcall
local tonumber		= tonumber
local tostring		= tostring
local io_open		= io.open
local os_exit		= os.exit

local LastAutoFriendCheck   = 0
local LastMobIDStr          = ""
local AttackDebuffLastTime  = 0
local AttackDebuffLastSkill = 0
local AttackDebuffLastLevel = 0
local AttackDebuffLastEnemy = 0

BossPresent                 = 0
BossTargetID                = 0
SurvivalMode                = 0
AureumBioExpTimeout         = 0
AureumSBR44Timeout          = 0
AureumSpiritAtkTimeout      = 0
AureumSpiritWizIndex        = 0
AureumSpiritTimers          = {}
AureumSpiritProvokeUntil    = {}
AureumSkillProbe            = {}
AureumMercDiagLines         = 0
AureumDetectedWindWalkID    = 0

if HVAN_EXPLOSION == nil then HVAN_EXPLOSION = 8016 end
if HFLI_SBR44 == nil then HFLI_SBR44 = 8012 end
-- IDs padrão das habilidades dos 5 Espíritos de Invocação do Espiritualista (AureumRO)
if SM_PROVOKE == nil then SM_PROVOKE = 6 end
if AL_HEAL == nil then AL_HEAL = 28 end
if AL_INCAGI == nil then AL_INCAGI = 29 end
if AL_BLESSING == nil then AL_BLESSING = 34 end
if AC_DOUBLE == nil then AC_DOUBLE = 46 end
if KN_BRANDISHSPEAR == nil then KN_BRANDISHSPEAR = 57 end
if AL_SANCTUARY == nil then AL_SANCTUARY = 70 end
if PR_MAGNIFICAT == nil then PR_MAGNIFICAT = 74 end
if WZ_METEOR == nil then WZ_METEOR = 83 end
if WZ_VERMILION == nil then WZ_VERMILION = 85 end
if WZ_STORMGUST == nil then WZ_STORMGUST = 89 end
if WZ_HEAVENDRIVE == nil then WZ_HEAVENDRIVE = 91 end
if CR_AUTOGUARD == nil then CR_AUTOGUARD = 249 end
if CR_REFLECTSHIELD == nil then CR_REFLECTSHIELD = 252 end
if CR_DEVOTION == nil then CR_DEVOTION = 255 end
if CR_DEFENDER == nil then CR_DEFENDER = 257 end
if SN_WINDWALK == nil then SN_WINDWALK = 383 end
-- IDs oficiais rAthena / AzzyAI de habilidades de Mercenários / Assistentes (8201..8240)
if MS_BASH == nil then MS_BASH = 8201 end
if MS_MAGNUM == nil then MS_MAGNUM = 8202 end
if MS_BOWLINGBASH == nil then MS_BOWLINGBASH = 8203 end
if MS_PARRYING == nil then MS_PARRYING = 8204 end
if MS_REFLECTSHIELD == nil then MS_REFLECTSHIELD = 8205 end
if ML_REFLECTSHIELD == nil then ML_REFLECTSHIELD = MS_REFLECTSHIELD end
if MS_BERSERK == nil then MS_BERSERK = 8206 end
if MA_DOUBLE == nil then MA_DOUBLE = 8207 end
if MA_SHOWER == nil then MA_SHOWER = 8208 end
if MA_SKIDTRAP == nil then MA_SKIDTRAP = 8209 end
if MA_CHARGEARROW == nil then MA_CHARGEARROW = 8214 end
if MA_SHARPSHOOTING == nil then MA_SHARPSHOOTING = 8215 end
if ML_PIERCE == nil then ML_PIERCE = 8216 end
if ML_BRANDISH == nil then ML_BRANDISH = 8217 end
if ML_SPIRALPIERCE == nil then ML_SPIRALPIERCE = 8218 end
if ML_DEFENDER == nil then ML_DEFENDER = 8219 end
if ML_AUTOGUARD == nil then ML_AUTOGUARD = 8220 end
if ML_DEVOTION == nil then ML_DEVOTION = 8221 end
if MER_MAGNIFICAT == nil then MER_MAGNIFICAT = 8222 end
if MER_QUICKEN == nil then MER_QUICKEN = 8223 end
if MER_SIGHT == nil then MER_SIGHT = 8224 end
if MER_PROVOKE == nil then MER_PROVOKE = 8232 end
if MER_KYRIE == nil then MER_KYRIE = 8238 end
if MER_BLESSING == nil then MER_BLESSING = 8239 end
if MER_INCAGI == nil then MER_INCAGI = 8240 end

ResCmdList			= List.new()
-- Variáveis globais principais são inicializadas em Const_.lua
AutoSkillCooldown		= {}
AutoSkillCooldown[HFLI_MOON]=0
AutoSkillCooldown[HVAN_CAPRICE]=0
AutoSkillCooldown[HVAN_CHAOTIC]=0
AutoSkillCooldown[HLIF_HEAL]=0
AutoSkillCooldown[MH_POISON_MIST]=0
AutoSkillCooldown[MH_LAVA_SLIDE]=0
AutoSkillCooldown[MH_STEINWAND]=0
AutoSkillCooldown[MH_SUMMON_LEGION]=0

local function ResetEnemyPos()
	for i=1,10 do
		EnemyPosX[i]=0
		EnemyPosY[i]=0
	end
end

PvpIgnoreUntil = {}
PvpRejectedStreak = 0
PvpMapPauseUntil = 0

-- Identifica se um ator é um jogador real (mesmo em mapas PvP/GdE/@pk de Facções
-- onde IsMonster(id) pode retornar 0 em mundo aberto ou 1 em arenas PvP).
-- Exclui NPCs, portais (tipo 45) e monstros do rAthena/Hercules (GID >= 100.000.000).
local function IsPlayerActor(id)
	if id == nil or id <= 0 or id == MyID then
		return 0
	end
	local owner = GetV(V_OWNER, MyID)
	if id == owner then
		return 1
	end
	if id >= 100000000 then
		return 0
	end
	local atype = GetV(V_HOMUNTYPE, id)
	if atype ~= nil then
		-- Classes jogáveis no RO: 4001..4350 (Transclasses/Bebês/3ª) ou 0..27 com GID de conta
		if atype >= 4001 and atype <= 4350 then
			return 1
		end
		if atype >= 0 and atype <= 27 and id > MagicNumber2 then
			return 1
		end
		return 0
	else
		-- Sem V_HOMUNTYPE (ex.: assistente /merai): contas ficam em > MagicNumber2 e < 100.000.000
		if IsMonster(id) == 1 then
			if id >= 2000000 then
				return 1
			end
		elseif id > MagicNumber2 then
			return 1
		end
	end
	return 0
end

local function IsPriorityMobTarget(id)
	if id == nil or id == 0 or IsMonster(id) ~= 1 or IsPlayerActor(id) == 1 then
		return 0
	end
	if GetV(V_MOTION, id) == MOTION_DEAD then
		return 0
	end
	local bt = GetTact(TACT_BASIC, id)
	if bt == TACT_ATTACK_H then
		return 1
	end
	if bt == TACT_ATTACK_TOP and (AvoidMVPMode == nil or AvoidMVPMode == 0) then
		return 1
	end
	return 0
end

-- =====================================================================
-- Contexto Mercenário/Assistente (/merai) + Sondagem Adaptativa de Skills
-- =====================================================================
local function AureumIsMerc(myid)
	if AureumIsMercContext == 1 or TypeString == "M" then
		return 1
	end
	if IsHomun ~= nil and IsHomun(myid) == 0 then
		return 1
	end
	return 0
end

-- Encontra a melhor coordenada de chão (x, y) dentro de maxRange que atinge mais monstros em aoeRadius
local function AureumFindBestGroundCoord(myid, enemy, maxRange, aoeRadius)
	local gx, gy = GetV(V_POSITION, enemy)
	if gx == nil or gx <= 0 then
		return nil, nil
	end
	if AoEMaximizeTargets ~= 1 or Targets == nil then
		return gx, gy
	end
	local mx, my = GetV(V_POSITION, myid)
	if mx == nil or mx <= 0 then
		return gx, gy
	end
	local bestX, bestY = gx, gy
	local bestHits = 0
	for cand, _ in pairs(Targets) do
		if (IsMonster(cand) == 1 or IsPlayerActor(cand) == 1) and GetV(V_MOTION, cand) ~= MOTION_DEAD then
			local cx, cy = GetV(V_POSITION, cand)
			if cx ~= nil and cx > 0 and math_max(math_abs(mx - cx), math_abs(my - cy)) <= maxRange then
				local hits = 0
				for other, _ in pairs(Targets) do
					if (IsMonster(other) == 1 or IsPlayerActor(other) == 1) and GetV(V_MOTION, other) ~= MOTION_DEAD then
						local ox, oy = GetV(V_POSITION, other)
						if ox ~= nil and ox > 0 and math_max(math_abs(cx - ox), math_abs(cy - oy)) <= aoeRadius then
							hits = hits + 1
						end
					end
				end
				if hits > bestHits or (hits == bestHits and cand == enemy) then
					bestHits = hits
					bestX = cx
					bestY = cy
				end
			end
		end
	end
	return bestX, bestY
end

-- Log diagnóstico leve e limitado (só grava em disco quando EnableTelemetry == 1; máx. 40 linhas, <3 KB)
local function AureumMercDiagLog(msg, reset)
	if EnableTelemetry ~= 1 then
		return
	end
	if reset == 1 then
		AureumMercDiagLines = 0
	end
	if AureumMercDiagLines >= 40 then
		return
	end
	AureumMercDiagLines = AureumMercDiagLines + 1
	local baseDir = ConfigPath or "./AI/USER_AI/"
	local mode = (reset == 1) and "w" or "a"
	local f = io_open(baseDir.."data/AureumMercDiag.txt", mode)
	if f == nil then
		f = io_open("AureumMercDiag.txt", mode)
	end
	if f ~= nil then
		f:write(tostring(msg).."\n")
		f:close()
	end
end

-- Escaneia GetV(V_SKILLATTACKRANGE) nas faixas aceitas pelo Ragexe (8201..8241 e 8400..8457, <0.1ms)
-- para auto-detectar eventual Caminho do Vento custom 82xx/84xx; varre 1..1000 só se EnableTelemetry == 1.
local function AureumScanMercSkills(myid)
	AureumDetectedWindWalkID = 0
	if V_SKILLATTACKRANGE == nil then
		return
	end
	local baseR = GetV(V_SKILLATTACKRANGE, myid, 9999)
	local baseRL = nil
	if V_SKILLATTACKRANGE_LEVEL ~= nil then
		baseRL = GetV(V_SKILLATTACKRANGE_LEVEL, myid, 9999, 1)
	end
	local wantLog = (EnableTelemetry == 1)
	local foundStr = ""
	local foundCount = 0
	local function checkRange(sStart, sEnd)
		for sid = sStart, sEnd do
			local r = GetV(V_SKILLATTACKRANGE, myid, sid)
			local rl = nil
			if baseRL ~= nil then
				rl = GetV(V_SKILLATTACKRANGE_LEVEL, myid, sid, 1)
			end
			local diffR = (r ~= nil and r ~= baseR)
			local diffRL = (baseRL ~= nil and rl ~= nil and rl ~= baseRL)
			if diffR or diffRL then
				if wantLog and foundCount < 24 then
					foundCount = foundCount + 1
					if foundStr ~= "" then foundStr = foundStr.." " end
					if diffRL and rl ~= r then
						foundStr = foundStr..sid.."(r="..tostring(r).."/rl="..tostring(rl)..")"
					else
						foundStr = foundStr..sid.."(r="..tostring(r)..")"
					end
				end
				-- Auto-detecção de Caminho do Vento nas faixas permitidas pelo Ragexe (8201..8241 / 8400..8457)
				if AureumSpiritType == 5 and AureumDetectedWindWalkID == 0 and ((sid >= 8201 and sid <= 8241) or (sid >= 8400 and sid <= 8457)) and sid ~= MA_DOUBLE and sid ~= MA_SHOWER and sid ~= MA_CHARGEARROW and sid ~= MA_SHARPSHOOTING and (r ~= nil and r <= 0) then
					AureumDetectedWindWalkID = sid
				end
			end
		end
	end
	if wantLog then
		checkRange(1, 1000)
	end
	checkRange(8201, 8241)
	checkRange(8400, 8457)
	if wantLog then
		if foundStr == "" then foundStr = "(nenhum diferente de baseR)" end
		AureumMercDiagLog("SCAN baseR="..tostring(baseR).." baseRL="..tostring(baseRL).." autoWW="..tostring(AureumDetectedWindWalkID).." found: "..foundStr, 0)
	end
end

-- Verifica buffs pendentes de confirmação (SP caiu pelo custo mínimo ou iniciou conjuração/animação -> confirma duração total;
-- se expirou sem cair SP nem conjurar -> avança candidato ID/alvo/nível e pausa 10 min após ciclo completo!)
local function AureumCheckPendingBuffs(myid)
	if AureumSkillProbe == nil then
		return
	end
	local now = GetTick()
	local curSP = GetV(V_SP, myid) or 0
	local maxSP = GetV(V_MAXSP, myid) or 0
	local mot = GetV(V_MOTION, myid)
	local isCasting = (MOTION_CASTING ~= nil and mot == MOTION_CASTING)
	local isSkillMot = (MOTION_SKILL ~= nil and mot == MOTION_SKILL)
	for key, st in pairs(AureumSkillProbe) do
		if st.isBuff == 1 and st.pending == 1 then
			local timerKey = st.timerKey or key
			local reqDrop = st.minSpDrop or 1
			local spDropped = (maxSP > 0 and st.lastSP ~= nil and (st.lastSP - curSP) >= reqDrop)
			if spDropped or isCasting or isSkillMot then
				st.pending = 0
				st.locked = 1
				st.failStreak = 0
				st.cycleFails = 0
				AureumSpiritTimers[timerKey] = st.lastCast + (st.fullDuration or 60000)
				if isCasting then
					-- Evita interromper barra de conjuração (ex: Magnificat / Santuário) com outro buff
					if AutoSkillTimeout < now + 500 then
						AutoSkillTimeout = now + 500
						AutoSkillCastTimeout = AutoSkillTimeout
					end
				end
				AureumMercDiagLog("["..now.."] OK "..key.." sid="..tostring(st.lastSid).." lv="..tostring(st.lastLvl).." targ="..tostring(st.lastTarget).." sp="..tostring(st.lastSP).."->"..tostring(curSP).." mot="..tostring(mot), 0)
				TraceAI("AureumAI Buff ["..key.."] confirmado (ID "..tostring(st.lastSid).." Nv."..tostring(st.lastLvl).." alvo "..tostring(st.lastTarget)..")")
			elseif now >= (st.confirmDeadline or 0) then
				st.pending = 0
				st.cycleFails = (st.cycleFails or 0) + 1
				if st.locked ~= 1 then
					local total = st.candCount or 1
					if total > 1 then
						st.idx = (st.idx or 1) + 1
						if st.idx > total then
							st.idx = 1
						end
					end
					if st.cycleFails >= total then
						-- Completou 1 ciclo sem confirmação (ex: skill < 8000 bloqueada pelo cliente Ragexe ou ausente):
						-- pausa 10 min (600s) para não roubar AutoSkillTimeout nem gerar tentativas repetidas!
						st.cycleFails = 0
						AureumSpiritTimers[timerKey] = now + 600000
						AureumMercDiagLog("["..now.."] CYCLE_FAIL "..key.." sp="..tostring(curSP).." (wait 600s)", 0)
						TraceAI("AureumAI Buff ["..key.."]: indisponível via Lua (Ragexe/servidor); pausando sondagem por 10 min")
					else
						-- Tenta o próximo candidato (ID/alvo/nível) rapidamente sem travar por 60s-240s!
						AureumSpiritTimers[timerKey] = now + 900
						AureumMercDiagLog("["..now.."] MISS "..key.." sid="..tostring(st.lastSid).." lv="..tostring(st.lastLvl).." targ="..tostring(st.lastTarget).." sp="..tostring(curSP).." -> next #"..tostring(st.idx), 0)
						TraceAI("AureumAI Buff ["..key.."]: sem confirmação -> tentando candidato #"..tostring(st.idx).." em 0.9s")
					end
				else
					-- Candidato já confirmado falhou por lag/ACD: tenta novamente rápido até 2x, depois aguarda 20s
					if st.cycleFails <= 2 then
						AureumSpiritTimers[timerKey] = now + 1500
					else
						st.cycleFails = 0
						AureumSpiritTimers[timerKey] = now + 20000
					end
				end
			end
		end
	end
end

-- Conjura buff de Mercenário/Espírito com confirmação real (SP/cast) e sondagem enxuta de:
-- * ID (skill de mercenário 82xx <-> skill de jogador)
-- * Alvo em self-buffs (myid -> owner)
-- * Nível (prefLvl -> 5 -> 1)
-- Só grava a recarga longa (60s-240s) DEPOIS de confirmar que o buff realmente saiu!
local function AureumCastSmartBuff(myid, key, timerKey, fullDuration, acdDelay, prefLvl, target, altTarget, id1, id2, isGround, gx, gy, minSpDrop)
	local cands = {}
	local n = 0
	local function addCand(sid, slvl, targ)
		if sid == nil or sid <= 0 or slvl == nil or slvl <= 0 then
			return
		end
		for i = 1, n do
			if cands[i][1] == sid and cands[i][2] == slvl and cands[i][3] == targ then
				return
			end
		end
		n = n + 1
		cands[n] = {sid, slvl, targ}
	end
	local hasAltTarget = (isGround ~= 1 and altTarget ~= nil and altTarget ~= 0 and altTarget ~= target)

	addCand(id1, prefLvl, target)
	addCand(id2, prefLvl, target)
	if hasAltTarget then
		addCand(id1, prefLvl, altTarget)
		addCand(id2, prefLvl, altTarget)
	end
	if prefLvl > 5 then
		addCand(id1, 5, target)
		addCand(id2, 5, target)
	end
	if prefLvl > 1 then
		addCand(id1, 1, target)
		addCand(id2, 1, target)
	end
	if n == 0 then
		return 0, 0
	end

	local now = GetTick()
	local curSP = GetV(V_SP, myid) or 0
	local maxSP = GetV(V_MAXSP, myid) or 0
	local st = AureumSkillProbe[key]
	if st == nil then
		st = {idx = 1, failStreak = 0, cycleFails = 0, lastSP = nil, lastCast = 0, locked = 0, isBuff = 1, pending = 0}
		AureumSkillProbe[key] = st
	end
	if st.idx > n or st.idx < 1 then
		st.idx = 1
	end
	local chosen = cands[st.idx]
	local sid, slvl, targ = chosen[1], chosen[2], chosen[3]
	st.isBuff = 1
	st.timerKey = timerKey
	st.fullDuration = fullDuration
	st.minSpDrop = minSpDrop or 1
	st.candCount = n
	st.lastSP = curSP
	st.lastCast = now
	st.lastSid = sid
	st.lastLvl = slvl
	st.lastTarget = targ

	AureumMercDiagLog("["..now.."] CAST "..key.." #"..st.idx.."/"..n.." sid="..sid.." lv="..slvl.." targ="..tostring(targ).." sp="..curSP.."/"..maxSP, 0)

	if isGround == 1 then
		SkillGround(myid, slvl, sid, gx, gy)
	else
		SkillObject(myid, slvl, sid, targ)
	end

	local effAcd = acdDelay or 600
	AutoSkillTimeout = now + effAcd
	AutoSkillCastTimeout = AutoSkillTimeout
	if maxSP > 0 then
		-- Resolve a confirmação ANTES de AutoSkillTimeout expirar para evitar falso positivo por skills de combate
		local confirmWin = effAcd - 50
		if confirmWin < 350 then confirmWin = 350 end
		if confirmWin > 1400 then confirmWin = 1400 end
		st.pending = 1
		st.confirmDeadline = now + confirmWin
		AureumSpiritTimers[timerKey] = now + confirmWin + 900
	else
		st.pending = 0
		AureumSpiritTimers[timerKey] = now + fullDuration
	end
	return sid, slvl
end

-- Conjura skill ofensiva de Mercenário/Espírito com sondagem adaptativa de ID (Jogador <-> 82xx) e nível (prefLvl -> 5 -> 3 -> 1)
-- Se o servidor rejeitar silenciosamente o ID/nível (SP não cai após 2 tentativas), alterna automaticamente!
local function AureumCastSmartSkill(myid, key, prefLvl, target, id1, id2, isGround, gx, gy)
	-- Finaliza verificação de buffs pendentes antes de gastar SP com skill de combate
	AureumCheckPendingBuffs(myid)
	local cands = {}
	local n = 0
	local function addCand(sid, slvl)
		if sid == nil or sid <= 0 or slvl == nil or slvl <= 0 then
			return
		end
		for i = 1, n do
			if cands[i][1] == sid and cands[i][2] == slvl then
				return
			end
		end
		n = n + 1
		cands[n] = {sid, slvl}
	end
	addCand(id1, prefLvl)
	addCand(id2, prefLvl)
	if prefLvl > 5 then
		addCand(id1, 5)
		addCand(id2, 5)
	end
	if prefLvl > 3 then
		addCand(id1, 3)
		addCand(id2, 3)
	end
	if prefLvl > 1 then
		addCand(id1, 1)
		addCand(id2, 1)
	end
	if n == 0 then
		return 0, 0
	end

	local now = GetTick()
	local curSP = GetV(V_SP, myid) or 0
	local maxSP = GetV(V_MAXSP, myid) or 0
	local mot = GetV(V_MOTION, myid)
	local isCasting = (MOTION_CASTING ~= nil and mot == MOTION_CASTING)
	local st = AureumSkillProbe[key]
	if st == nil then
		st = {idx = 1, failStreak = 0, lastSP = nil, lastCast = 0, locked = 0}
		AureumSkillProbe[key] = st
	else
		if st.lastCast > 0 and st.lastSP ~= nil and (now - st.lastCast) >= 300 and maxSP > 0 then
			if curSP < st.lastSP or isCasting then
				st.failStreak = 0
				st.locked = 1
			elseif st.locked ~= 1 and curSP >= st.lastSP then
				st.failStreak = st.failStreak + 1
				if st.failStreak >= 2 and n > 1 then
					st.idx = st.idx + 1
					if st.idx > n then
						st.idx = 1
					end
					st.failStreak = 0
					TraceAI("AureumAI Probe ["..key.."]: alternando para candidato #"..st.idx.." (ID "..cands[st.idx][1].." Nv."..cands[st.idx][2]..")")
				end
			end
		end
	end
	if st.idx > n or st.idx < 1 then
		st.idx = 1
	end
	local chosen = cands[st.idx]
	local sid, slvl = chosen[1], chosen[2]
	st.lastSP = curSP
	st.lastCast = now

	if isGround == 1 then
		SkillGround(myid, slvl, sid, gx, gy)
	else
		SkillObject(myid, slvl, sid, target)
	end
	return sid, slvl
end

-- Conta quantos monstros vivos estão próximos de um alvo (usado por AoE de Mercenários)
local function AureumCountNearbyMobs(centerTarget, radius)
	if Targets == nil then
		return 1
	end
	local cx, cy = GetV(V_POSITION, centerTarget)
	if cx == nil or cx <= 0 then
		return 1
	end
	local count = 0
	for other, _ in pairs(Targets) do
		if (IsMonster(other) == 1 or IsPlayerActor(other) == 1) and GetV(V_MOTION, other) ~= MOTION_DEAD then
			local ox, oy = GetV(V_POSITION, other)
			if ox ~= nil and ox > 0 and math_max(math_abs(cx - ox), math_abs(cy - oy)) <= radius then
				count = count + 1
			end
		end
	end
	if count < 1 then count = 1 end
	return count
end

-- Resolve classe efetiva de Mercenário Clássico (1=Arqueiro, 2=Espadachim, 3=Lanceiro, 4=Suporte)
local function AureumResolveMercClass(myid)
	if AureumMercClass ~= nil and AureumMercClass >= 1 and AureumMercClass <= 4 then
		return AureumMercClass
	end
	-- Fallback automático quando GetMerType(myid) retorna 0 em servidores private
	if MercType == nil or MercType == 0 then
		local atkRange = GetV(V_ATTACKRANGE, myid) or 1
		if atkRange >= 5 then
			return 1 -- Arqueiro
		elseif atkRange >= 2 then
			return 3 -- Lanceiro
		else
			return 2 -- Espadachim
		end
	end
	return 0
end

-- =====================================================================
-- Mercenários Clássicos (/merai — Arqueiro, Espadachim, Lanceiro, Suporte)
-- Garante que skills ofensivas e buffs disparem mesmo quando GetMerType()==0
-- =====================================================================
local function TryAureumClassicMercCombat(myid, enemy)
	if AureumIsMerc(myid) ~= 1 or (AureumSpiritType ~= nil and AureumSpiritType > 0) then
		return 0
	end
	local mclass = AureumResolveMercClass(myid)
	if mclass <= 0 then
		return 0
	end
	if UseAttackSkill ~= 1 or enemy == nil or enemy == 0 then
		return 0
	end
	if GetV(V_MOTION, enemy) == MOTION_DEAD then
		return 0
	end
	if IsMonster(enemy) ~= 1 and IsPlayerActor(enemy) ~= 1 then
		return 0
	end
	if GetTact(TACT_SKILL, enemy) == SKILL_NEVER then
		return 0
	end
	if AvoidMVPMode >= 1 and GetTact(TACT_BASIC, enemy) == TACT_ATTACK_TOP then
		return 0
	end
	local now = GetTick()
	if now < AutoSkillTimeout then
		return 0
	end
	local dist = GetDistanceA(myid, enemy)
	if dist == -1 then
		return 0
	end
	local curSP = GetV(V_SP, myid) or 0
	local maxSP = GetV(V_MAXSP, myid) or 0
	local reserve = AttackSkillReserveSP or 0
	local availSP = curSP - reserve
	if maxSP > 0 and availSP < 8 then
		return 0
	end
	local mobMin = AutoMobCount or 2
	if DynamicBossMode == 1 and BossPresent == 1 and BossAutoMobCount > 0 then
		mobMin = math_min(mobMin, BossAutoMobCount)
	end
	local delay = AutoSkillDelay or 400
	if delay < 300 then delay = 300 end

	-- 1) Arqueiro: Chuva de Flechas (AoE) ou Rajada de Flechas (Alvo Único)
	if mclass == 1 then
		if dist <= 9 then
			if AutoMobMode ~= 0 and AureumCountNearbyMobs(enemy, 2) >= mobMin and (maxSP == 0 or availSP >= 15) then
				local gx, gy = AureumFindBestGroundCoord(myid, enemy, 9, 2)
				if gx ~= nil and gx > 0 then
					local sid, slvl = AureumCastSmartSkill(myid, "merc_shower", 10, enemy, MA_SHOWER, MA_DOUBLE, 1, gx, gy)
					AutoSkillTimeout = now + delay
					AutoSkillCastTimeout = AutoSkillTimeout
					TraceAI("AureumAI Mercenário Arqueiro: AoE "..sid.." Nv."..slvl.." em ("..gx..","..gy..")")
					return 1
				end
			end
			if maxSP == 0 or availSP >= 12 then
				local sid, slvl = AureumCastSmartSkill(myid, "merc_double", 10, enemy, MA_DOUBLE, AC_DOUBLE, 0, 0, 0)
				AutoSkillTimeout = now + delay
				AutoSkillCastTimeout = AutoSkillTimeout
				TraceAI("AureumAI Mercenário Arqueiro: Rajada "..sid.." Nv."..slvl.." em "..enemy)
				return 1
			end
		end
		return 0
	end

	-- 2) Espadachim: Impacto de Tyr / Impacto Explosivo (AoE) ou Golpe Fulminante
	if mclass == 2 then
		if dist <= 2 then
			if AutoMobMode ~= 0 and AureumCountNearbyMobs(enemy, 2) >= mobMin and (maxSP == 0 or availSP >= 15) then
				local sid, slvl = AureumCastSmartSkill(myid, "merc_bowling", 10, enemy, MS_BOWLINGBASH, MS_MAGNUM, 0, 0, 0)
				AutoSkillTimeout = now + delay
				AutoSkillCastTimeout = AutoSkillTimeout
				TraceAI("AureumAI Mercenário Espadachim: AoE "..sid.." Nv."..slvl.." em "..enemy)
				return 1
			end
			if maxSP == 0 or availSP >= 8 then
				local sid, slvl = AureumCastSmartSkill(myid, "merc_bash", 10, enemy, MS_BASH, MS_BOWLINGBASH, 0, 0, 0)
				AutoSkillTimeout = now + delay
				AutoSkillCastTimeout = AutoSkillTimeout
				TraceAI("AureumAI Mercenário Espadachim: Golpe "..sid.." Nv."..slvl.." em "..enemy)
				return 1
			end
		end
		return 0
	end

	-- 3) Lanceiro: Brandir Lança (AoE) ou Perfurar / Perfurar em Espiral
	if mclass == 3 then
		if dist <= 3 then
			if AutoMobMode ~= 0 and AureumCountNearbyMobs(enemy, 2) >= mobMin and (maxSP == 0 or availSP >= 12) then
				local bTarget = enemy
				if GetBestBrandishTarget ~= nil then
					local cand = GetBestBrandishTarget(myid)
					if cand ~= nil and cand > 0 then
						bTarget = cand
					end
				end
				local sid, slvl = AureumCastSmartSkill(myid, "merc_brandish", 10, bTarget, ML_BRANDISH, KN_BRANDISHSPEAR, 0, 0, 0)
				AutoSkillTimeout = now + delay
				AutoSkillCastTimeout = AutoSkillTimeout
				TraceAI("AureumAI Mercenário Lanceiro: Brandir "..sid.." Nv."..slvl.." em "..bTarget)
				return 1
			end
			if maxSP == 0 or availSP >= 10 then
				local sid, slvl = AureumCastSmartSkill(myid, "merc_pierce", 10, enemy, ML_PIERCE, ML_SPIRALPIERCE, 0, 0, 0)
				AutoSkillTimeout = now + delay
				AutoSkillCastTimeout = AutoSkillTimeout
				TraceAI("AureumAI Mercenário Lanceiro: Perfurar "..sid.." Nv."..slvl.." em "..enemy)
				return 1
			end
		end
		return 0
	end

	return 0
end

local function DoAureumClassicMercBuffs(myid, buffmode)
	if AureumIsMerc(myid) ~= 1 or (AureumSpiritType ~= nil and AureumSpiritType > 0) then
		return 0
	end
	local mclass = AureumResolveMercClass(myid)
	if mclass <= 0 then
		return 0
	end
	local now = GetTick()
	if now < AutoSkillTimeout then
		return 0
	end
	local owner = GetV(V_OWNER, myid)
	local curSP = GetV(V_SP, myid) or 0
	local maxSP = GetV(V_MAXSP, myid) or 0
	local distOwner = GetDistanceA(myid, owner)
	local function modeMatch(opt)
		if opt == nil or opt <= 0 then return false end
		return (opt == buffmode) or (opt == 1 and (MyState == IDLE_ST or MyState == FOLLOW_ST))
	end

	-- Buff ofensivo (Rapidez: Espadachim / Lanceiro / Arqueiro)
	if (mclass == 2 or mclass == 3 or mclass == 1) and modeMatch(UseOffensiveBuff) and (maxSP == 0 or curSP >= 20) and now >= (AureumSpiritTimers["m_quicken"] or 0) then
		local sid, slvl = AureumCastSmartBuff(myid, "m_quicken", "m_quicken", 90000, 550, 5, myid, owner, MER_QUICKEN, 0, 0, 0, 0)
		TraceAI("AureumAI Mercenário: Rapidez ("..sid.." Nv."..slvl..") ativada")
		return 1
	end

	-- Buffs defensivos (Espadachim: Aparar Golpe | Lanceiro: Bloqueio + Escudo Refletor)
	if mclass == 2 and modeMatch(UseDefensiveBuff) and (maxSP == 0 or curSP >= 30) and now >= (AureumSpiritTimers["m_parry"] or 0) then
		local sid, slvl = AureumCastSmartBuff(myid, "m_parry", "m_parry", 55000, 700, 10, myid, owner, MS_PARRYING, 0, 0, 0, 0)
		TraceAI("AureumAI Mercenário Espadachim: Aparar Golpe ("..sid.." Nv."..slvl..")")
		return 1
	end
	if mclass == 3 and modeMatch(UseDefensiveBuff) and (maxSP == 0 or curSP >= 20) and now >= (AureumSpiritTimers["m_autoguard"] or 0) then
		local sid, slvl = AureumCastSmartBuff(myid, "m_autoguard", "m_autoguard", 240000, 700, 10, myid, owner, ML_AUTOGUARD, CR_AUTOGUARD, 0, 0, 0)
		TraceAI("AureumAI Mercenário Lanceiro: Bloqueio ("..sid.." Nv."..slvl..")")
		return 1
	end
	if mclass == 3 and modeMatch(UseDefensiveBuff) and (maxSP == 0 or curSP >= 35) and now >= (AureumSpiritTimers["m_reflect"] or 0) then
		local sid, slvl = AureumCastSmartBuff(myid, "m_reflect", "m_reflect", 240000, 700, 10, myid, owner, MS_REFLECTSHIELD, CR_REFLECTSHIELD, 0, 0, 0)
		TraceAI("AureumAI Mercenário Lanceiro: Escudo Refletor ("..sid.." Nv."..slvl..")")
		return 1
	end
	if mclass == 3 and UseSacrificeOwner == 1 and distOwner ~= -1 and distOwner <= 9 and (maxSP == 0 or curSP >= 25) and now >= (AureumSpiritTimers["m_devotion"] or 0) then
		local sid, slvl = AureumCastSmartBuff(myid, "m_devotion", "m_devotion", 45000, 900, 5, owner, nil, ML_DEVOTION, CR_DEVOTION, 0, 0, 0)
		TraceAI("AureumAI Mercenário Lanceiro: Redenção ("..sid.." Nv."..slvl..") no dono")
		return 1
	end

	-- Buffs de Suporte (Bênção, Agi, Kyrie, Magnificat) — com ACD real entre cada buff!
	if modeMatch(UseBlessingOwner) and distOwner ~= -1 and distOwner <= 9 and (maxSP == 0 or curSP >= 20) and now >= (AureumSpiritTimers["m_bless_owner"] or 0) then
		local sid, slvl = AureumCastSmartBuff(myid, "m_bless_owner", "m_bless_owner", 180000, 700, 10, owner, nil, MER_BLESSING, AL_BLESSING, 0, 0, 0)
		TraceAI("AureumAI Mercenário: Bênção ("..sid.." Nv."..slvl..") no dono")
		return 1
	end
	if modeMatch(UseIncAgiOwner) and distOwner ~= -1 and distOwner <= 9 and (maxSP == 0 or curSP >= 20) and now >= (AureumSpiritTimers["m_agi_owner"] or 0) then
		local sid, slvl = AureumCastSmartBuff(myid, "m_agi_owner", "m_agi_owner", 180000, 1300, 10, owner, nil, MER_INCAGI, AL_INCAGI, 0, 0, 0)
		TraceAI("AureumAI Mercenário: Aumentar Agilidade ("..sid.." Nv."..slvl..") no dono")
		return 1
	end
	if modeMatch(UseKyrieOwner) and distOwner ~= -1 and distOwner <= 9 and (maxSP == 0 or curSP >= 20) and now >= (AureumSpiritTimers["m_kyrie_owner"] or 0) then
		local sid, slvl = AureumCastSmartBuff(myid, "m_kyrie_owner", "m_kyrie_owner", 90000, 1100, 10, owner, nil, MER_KYRIE, 0, 0, 0, 0)
		TraceAI("AureumAI Mercenário: Kyrie Eleison ("..sid.." Nv."..slvl..") no dono")
		return 1
	end
	if modeMatch(UseAutoMag) and (maxSP == 0 or curSP >= 25) and now >= (AureumSpiritTimers["m_mag"] or 0) then
		local sid, slvl = AureumCastSmartBuff(myid, "m_mag", "m_mag", 60000, 1500, 5, myid, owner, MER_MAGNIFICAT, PR_MAGNIFICAT, 0, 0, 0)
		TraceAI("AureumAI Mercenário: Magnificat ("..sid.." Nv."..slvl..")")
		return 1
	end
	return 0
end

-- =====================================================================
-- Espíritos de Invocação do Espiritualista (AureumRO — Rebalance Taekwon)
-- 1 = Cavaleiro | 2 = Templário | 3 = Bruxo | 4 = Sacerdote | 5 = Caçador
-- =====================================================================
local function TryAureumSpiritCombat(myid, enemy)
	if AureumIsMerc(myid) ~= 1 or AureumSpiritType == nil or AureumSpiritType <= 0 then
		return 0
	end
	if UseAttackSkill ~= 1 or enemy == nil or enemy == 0 then
		return 0
	end
	if GetV(V_MOTION, enemy) == MOTION_DEAD then
		return 0
	end
	if IsMonster(enemy) ~= 1 and IsPlayerActor(enemy) ~= 1 then
		return 0
	end
	if GetTact(TACT_SKILL, enemy) == SKILL_NEVER then
		return 0
	end
	if AvoidMVPMode >= 1 and GetTact(TACT_BASIC, enemy) == TACT_ATTACK_TOP then
		return 0
	end
	local now = GetTick()
	if now < AutoSkillTimeout or now < AureumSpiritAtkTimeout then
		return 0
	end
	local dist = GetDistanceA(myid, enemy)
	if dist == -1 then
		return 0
	end
	local curSP = GetV(V_SP, myid) or 0
	local maxSP = GetV(V_MAXSP, myid) or 0
	local delay = SpiritSkillDelay or 1500

	-- 1) Espírito do Cavaleiro: Provocar (puxa aggro do dono/MVP) + Brandir Lança (Nv. 10)
	if AureumSpiritType == 1 then
		local owner = GetV(V_OWNER, myid)
		if SpiritKnightProvoke == 1 and IsPlayerActor(enemy) == 0 and dist <= 9 and (maxSP == 0 or curSP >= 10) then
			local targetOfEnemy = GetV(V_TARGET, enemy)
			local needProvoke = (targetOfEnemy == owner or IsPriorityMobTarget(enemy) == 1)
			local nextProvoke = AureumSpiritProvokeUntil[enemy] or 0
			if needProvoke and now >= nextProvoke then
				local sid, slvl = AureumCastSmartSkill(myid, "sp_knight_provoke", 10, enemy, MER_PROVOKE, SM_PROVOKE, 0, 0, 0)
				AureumSpiritProvokeUntil[enemy] = now + 4500
				AureumSpiritAtkTimeout = now + 600
				AutoSkillTimeout = now + (AutoSkillDelay or 350)
				AutoSkillCastTimeout = AutoSkillTimeout
				TraceAI("AureumRO Espírito do Cavaleiro: Provocar ("..sid.." Nv."..slvl..") em "..enemy)
				return 1
			end
		end
		if SpiritKnightBrandish == 1 and dist <= 3 and (maxSP == 0 or curSP >= 10) then
			local bTarget = enemy
			if GetBestBrandishTarget ~= nil then
				local cand = GetBestBrandishTarget(myid)
				if cand ~= nil and cand > 0 then
					bTarget = cand
				end
			end
			local sid, slvl = AureumCastSmartSkill(myid, "sp_knight_brandish", 10, bTarget, ML_BRANDISH, KN_BRANDISHSPEAR, 0, 0, 0)
			AureumSpiritAtkTimeout = now + delay
			AutoSkillTimeout = now + (AutoSkillDelay or 400)
			AutoSkillCastTimeout = AutoSkillTimeout
			TraceAI("AureumRO Espírito do Cavaleiro: Brandir Lança ("..sid.." Nv."..slvl..") em "..bTarget)
			return 1
		end
		return 0
	end

	-- 3) Espírito do Bruxo: Magias de área (+50% dano final, sem ataque básico)
	--    Nevasca (89), Chuva de Meteoros (83), Ira de Thor (85), Fúria da Terra (91)
	if AureumSpiritType == 3 then
		if dist > 9 or (maxSP > 0 and curSP < 15) then
			return 0
		end
		local list = {}
		local count = 0
		local function addWizSpell(enabled, skillId, lvl, minSp, keyName)
			if enabled == 1 and (maxSP == 0 or curSP >= minSp) then
				count = count + 1
				list[count] = {skillId, lvl, keyName}
			end
		end
		local prio = SpiritWizPriority or 0
		if prio == 1 then
			addWizSpell(SpiritWizStormGust, WZ_STORMGUST, 10, 40, "sp_wiz_sg")
			addWizSpell(SpiritWizMeteor, WZ_METEOR, 10, 35, "sp_wiz_ms")
			addWizSpell(SpiritWizVermilion, WZ_VERMILION, 10, 35, "sp_wiz_lov")
			addWizSpell(SpiritWizHeavenDrive, WZ_HEAVENDRIVE, 10, 20, "sp_wiz_hd")
		elseif prio == 2 then
			addWizSpell(SpiritWizMeteor, WZ_METEOR, 10, 35, "sp_wiz_ms")
			addWizSpell(SpiritWizStormGust, WZ_STORMGUST, 10, 40, "sp_wiz_sg")
			addWizSpell(SpiritWizVermilion, WZ_VERMILION, 10, 35, "sp_wiz_lov")
			addWizSpell(SpiritWizHeavenDrive, WZ_HEAVENDRIVE, 10, 20, "sp_wiz_hd")
		elseif prio == 3 then
			addWizSpell(SpiritWizVermilion, WZ_VERMILION, 10, 35, "sp_wiz_lov")
			addWizSpell(SpiritWizStormGust, WZ_STORMGUST, 10, 40, "sp_wiz_sg")
			addWizSpell(SpiritWizMeteor, WZ_METEOR, 10, 35, "sp_wiz_ms")
			addWizSpell(SpiritWizHeavenDrive, WZ_HEAVENDRIVE, 10, 20, "sp_wiz_hd")
		elseif prio == 4 then
			addWizSpell(SpiritWizHeavenDrive, WZ_HEAVENDRIVE, 10, 20, "sp_wiz_hd")
			addWizSpell(SpiritWizStormGust, WZ_STORMGUST, 10, 40, "sp_wiz_sg")
			addWizSpell(SpiritWizMeteor, WZ_METEOR, 10, 35, "sp_wiz_ms")
			addWizSpell(SpiritWizVermilion, WZ_VERMILION, 10, 35, "sp_wiz_lov")
		else
			-- Rotação equilibrada entre todas as magias ligadas
			addWizSpell(SpiritWizStormGust, WZ_STORMGUST, 10, 40, "sp_wiz_sg")
			addWizSpell(SpiritWizMeteor, WZ_METEOR, 10, 35, "sp_wiz_ms")
			addWizSpell(SpiritWizVermilion, WZ_VERMILION, 10, 35, "sp_wiz_lov")
			addWizSpell(SpiritWizHeavenDrive, WZ_HEAVENDRIVE, 10, 20, "sp_wiz_hd")
		end
		if count == 0 then
			return 0
		end
		local chosen
		if prio >= 1 and prio <= 4 then
			chosen = list[1]
		else
			AureumSpiritWizIndex = AureumSpiritWizIndex + 1
			if AureumSpiritWizIndex > count then
				AureumSpiritWizIndex = 1
			end
			chosen = list[AureumSpiritWizIndex]
		end
		local gx, gy = AureumFindBestGroundCoord(myid, enemy, 9, 4)
		if gx == nil or gx <= 0 then
			return 0
		end
		local sid, slvl = AureumCastSmartSkill(myid, chosen[3], chosen[2], enemy, chosen[1], 0, 1, gx, gy)
		AureumSpiritAtkTimeout = now + (SpiritSkillDelay or 1800)
		AutoSkillTimeout = now + (AutoSkillDelay or 400)
		AutoSkillCastTimeout = AutoSkillTimeout
		TraceAI("AureumRO Espírito do Bruxo: magia "..sid.." Nv."..slvl.." em ("..gx..","..gy..")")
		return 1
	end

	-- 5) Espírito do Caçador: Rajada de Flechas (Nv. 10) à distância
	if AureumSpiritType == 5 then
		if SpiritHunterDoubleStrafe == 1 and dist <= 9 and (maxSP == 0 or curSP >= 10) then
			local sid, slvl = AureumCastSmartSkill(myid, "sp_hunter_ds", 10, enemy, MA_DOUBLE, AC_DOUBLE, 0, 0, 0)
			AureumSpiritAtkTimeout = now + delay
			AutoSkillTimeout = now + (AutoSkillDelay or 350)
			AutoSkillCastTimeout = AutoSkillTimeout
			TraceAI("AureumRO Espírito do Caçador: Rajada de Flechas ("..sid.." Nv."..slvl..") em "..enemy)
			return 1
		end
		return 0
	end

	return 0
end

local function DoAureumSpiritSupport(myid, buffmode)
	if AureumIsMerc(myid) ~= 1 or AureumSpiritType == nil or AureumSpiritType <= 0 then
		return 0
	end
	local now = GetTick()
	if now < AutoSkillTimeout then
		return 0
	end
	local owner = GetV(V_OWNER, myid)
	local curSP = GetV(V_SP, myid) or 0
	local maxSP = GetV(V_MAXSP, myid) or 0
	local distOwner = GetDistanceA(myid, owner)

	-- 2) Espírito do Templário (Guardião): Redenção, Bloqueio, Escudo Refletor, Aura Sagrada (todos Nv. 5; 82xx primeiro!)
	if AureumSpiritType == 2 then
		if SpiritCrusDevotion == 1 and (maxSP == 0 or curSP >= 20) and distOwner ~= -1 and distOwner <= 9 and now >= (AureumSpiritTimers["devotion"] or 0) then
			local sid, slvl = AureumCastSmartBuff(myid, "sp_crus_devotion", "devotion", 45000, 900, 5, owner, nil, ML_DEVOTION, CR_DEVOTION, 0, 0, 0, 15)
			TraceAI("AureumRO Espírito do Templário: Redenção ("..sid.." Nv."..slvl..") no dono")
			return 1
		end
		if SpiritCrusAutoGuard == 1 and (maxSP == 0 or curSP >= 20) and now >= (AureumSpiritTimers["autoguard"] or 0) then
			local sid, slvl = AureumCastSmartBuff(myid, "sp_crus_ag", "autoguard", 240000, 700, 5, myid, owner, ML_AUTOGUARD, CR_AUTOGUARD, 0, 0, 0, 10)
			TraceAI("AureumRO Espírito do Templário: Bloqueio ("..sid.." Nv."..slvl..") ativado")
			return 1
		end
		if SpiritCrusReflect == 1 and (maxSP == 0 or curSP >= 30) and now >= (AureumSpiritTimers["reflect"] or 0) then
			local sid, slvl = AureumCastSmartBuff(myid, "sp_crus_rs", "reflect", 240000, 700, 5, myid, owner, MS_REFLECTSHIELD, CR_REFLECTSHIELD, 0, 0, 0, 20)
			TraceAI("AureumRO Espírito do Templário: Escudo Refletor ("..sid.." Nv."..slvl..") ativado")
			return 1
		end
		if SpiritCrusDefender == 1 and (maxSP == 0 or curSP >= 20) and now >= (AureumSpiritTimers["defender"] or 0) then
			local sid, slvl = AureumCastSmartBuff(myid, "sp_crus_def", "defender", 160000, 700, 5, myid, owner, ML_DEFENDER, CR_DEFENDER, 0, 0, 0, 15)
			TraceAI("AureumRO Espírito do Templário: Aura Sagrada ("..sid.." Nv."..slvl..") ativada")
			return 1
		end
		return 0
	end

	-- 4) Espírito do Sacerdote (Suporte): Curar Nv.10, Santuário Nv.10, Bênção Nv.10, Agi Nv.10, Magnificat Nv.5 (82xx primeiro!)
	if AureumSpiritType == 4 then
		local ownerHP = HPPercent(owner)
		local healThresh = HealOwnerHP or 80
		if SpiritPriestHeal == 1 and ownerHP < healThresh and (maxSP == 0 or curSP >= 15) and distOwner ~= -1 and distOwner <= 9 and now >= (AureumSpiritTimers["heal"] or 0) then
			local sid, slvl = AureumCastSmartSkill(myid, "sp_priest_heal", 10, owner, AL_HEAL, 0, 0, 0, 0)
			AureumSpiritTimers["heal"] = now + 1100
			AutoSkillTimeout = now + 1100
			AutoSkillCastTimeout = AutoSkillTimeout
			TraceAI("AureumRO Espírito do Sacerdote: Curar ("..sid.." Nv."..slvl..") no dono (HP "..ownerHP.."%)")
			return 1
		end
		local sancThresh = SpiritSanctuaryHP or 65
		if SpiritPriestSanctuary == 1 and (ownerHP < sancThresh or GetAggroCount(owner) >= 2) and (maxSP == 0 or curSP >= 20) and distOwner ~= -1 and distOwner <= 9 and now >= (AureumSpiritTimers["sanctuary"] or 0) then
			local ox, oy = GetV(V_POSITION, owner)
			if ox ~= nil and ox > 0 then
				local sid, slvl = AureumCastSmartBuff(myid, "sp_priest_sanc", "sanctuary", 15000, 1500, 10, owner, nil, AL_SANCTUARY, 0, 1, ox, oy, 15)
				TraceAI("AureumRO Espírito do Sacerdote: Santuário ("..sid.." Nv."..slvl..") aos pés do dono")
				return 1
			end
		end
		if SpiritPriestBlessing == 1 and (maxSP == 0 or curSP >= 20) and distOwner ~= -1 and distOwner <= 9 and now >= (AureumSpiritTimers["blessing"] or 0) then
			local sid, slvl = AureumCastSmartBuff(myid, "sp_priest_bless", "blessing", 180000, 700, 10, owner, nil, MER_BLESSING, AL_BLESSING, 0, 0, 0, 20)
			TraceAI("AureumRO Espírito do Sacerdote: Bênção ("..sid.." Nv."..slvl..") no dono")
			return 1
		end
		if SpiritPriestIncAgi == 1 and (maxSP == 0 or curSP >= 20) and distOwner ~= -1 and distOwner <= 9 and now >= (AureumSpiritTimers["incagi"] or 0) then
			-- Aumentar Agilidade Nv.10 tem 1.0s de pós-conjuração (ACD): aguarda 1300ms antes do Magnificat!
			local sid, slvl = AureumCastSmartBuff(myid, "sp_priest_agi", "incagi", 180000, 1300, 10, owner, nil, MER_INCAGI, AL_INCAGI, 0, 0, 0, 15)
			TraceAI("AureumRO Espírito do Sacerdote: Aumentar Agilidade ("..sid.." Nv."..slvl..") no dono")
			return 1
		end
		if SpiritPriestMagnificat == 1 and (maxSP == 0 or curSP >= 20) and now >= (AureumSpiritTimers["magnificat"] or 0) then
			-- Self/party buff: tenta MER_MAGNIFICAT(8222) primeiro, depois PR_MAGNIFICAT(74), com minSpDrop=20
			local sid, slvl = AureumCastSmartBuff(myid, "sp_priest_mag", "magnificat", 60000, 1500, 5, myid, owner, MER_MAGNIFICAT, PR_MAGNIFICAT, 0, 0, 0, 20)
			TraceAI("AureumRO Espírito do Sacerdote: Magnificat ("..sid.." Nv."..slvl..") ativado")
			return 1
		end
		return 0
	end

	-- 5) Espírito do Caçador: Caminho do Vento (auto-detectado 82xx+ ou SN_WINDWALK=383; minSpDrop=35 evita falso positivo da Rajada -12 SP)
	if AureumSpiritType == 5 then
		if SpiritHunterWindWalk == 1 and (maxSP == 0 or curSP >= 35) and now >= (AureumSpiritTimers["windwalk"] or 0) then
			local ww1 = (AureumDetectedWindWalkID ~= nil and AureumDetectedWindWalkID > 0) and AureumDetectedWindWalkID or SN_WINDWALK
			local ww2 = (ww1 ~= SN_WINDWALK) and SN_WINDWALK or 0
			local sid, slvl = AureumCastSmartBuff(myid, "sp_hunter_ww", "windwalk", 240000, 550, 10, myid, owner, ww1, ww2, 0, 0, 0, 35)
			TraceAI("AureumRO Espírito do Caçador: Caminho do Vento ("..sid.." Nv."..slvl..") ativado")
			return 1
		end
	end

	return 0
end

-- Prioridade #1 para habilidades reformuladas do AureumRO:
-- * Homúnculos: Vanilmirth Bioexplosão (8016) / Filir S.B.R.44 (8012)
-- * Assistentes/Espíritos do Espiritualista (/merai): Espíritos + Mercenários Clássicos
local function TryAureumSpecialSkill(myid, enemy)
	if AureumIsMerc(myid) == 1 then
		if AureumSpiritType ~= nil and AureumSpiritType > 0 then
			return TryAureumSpiritCombat(myid, enemy)
		end
		return TryAureumClassicMercCombat(myid, enemy)
	end
	if IsHomun(myid) ~= 1 or UseAttackSkill ~= 1 or enemy == nil or enemy == 0 then
		return 0
	end
	-- Bioexplosão e S.B.R.44 só atingem monstros no AureumRO (nunca jogadores em @pk/Facções)
	if IsPlayerActor(enemy) == 1 then
		return 0
	end
	if IsMonster(enemy) ~= 1 or GetV(V_MOTION, enemy) == MOTION_DEAD then
		return 0
	end
	if GetTact(TACT_SKILL, enemy) == SKILL_NEVER then
		return 0
	end
	if AvoidMVPMode >= 1 and GetTact(TACT_BASIC, enemy) == TACT_ATTACK_TOP then
		return 0
	end
	local now = GetTick()
	if now < AutoSkillTimeout then
		return 0
	end
	local htype = GetV(V_HOMUNTYPE, myid)

	-- Verifica se há algum alvo prioritário (Placas / Prioridade Alta / MVP) vivo na tela
	-- quando AureumSpecialPriorityOnly == 1 para não gastar a recarga de 10s em monstros comuns
	local saveForPriority = false
	if AureumSpecialPriorityOnly == 1 then
		for cand, _ in pairs(Targets) do
			if IsPriorityMobTarget(cand) == 1 then
				saveForPriority = true
				break
			end
		end
	end

	-- 1) Vanilmirth evoluído: Bioexplosão (HVAN_EXPLOSION = 8016, alvo selecionado, alcance 9, explosão 9x9)
	if UseVanilBioExplosion == 1 and (htype == 12 or htype == 16) and now >= AureumBioExpTimeout then
		local bioRange = 9
		local minMobs = VanilBioExplosionMinMobs or 1
		if minMobs < 1 then minMobs = 1 end
		local distEnemy = GetDistanceA(myid, enemy)
		if distEnemy ~= -1 and distEnemy <= bioRange then
			-- Escolhe o alvo dentro de 9 células que maximiza monstros atingidos na explosão 9x9 (raio 4)
			local bestTarget = enemy
			local bestHits = 0
			local bestPrioHits = 0
			local mx, my = GetV(V_POSITION, myid)
			for cand, _ in pairs(Targets) do
				if IsMonster(cand) == 1 and IsPlayerActor(cand) == 0 and GetV(V_MOTION, cand) ~= MOTION_DEAD and not (AvoidMVPMode >= 1 and GetTact(TACT_BASIC, cand) == TACT_ATTACK_TOP) then
					local cx, cy = GetV(V_POSITION, cand)
					if cx ~= -1 and mx ~= -1 and math_max(math_abs(mx - cx), math_abs(my - cy)) <= bioRange then
						local hits = 0
						local prioHits = 0
						for other, _ in pairs(Targets) do
							if IsMonster(other) == 1 and IsPlayerActor(other) == 0 and GetV(V_MOTION, other) ~= MOTION_DEAD then
								local ox2, oy2 = GetV(V_POSITION, other)
								if ox2 ~= -1 and math_max(math_abs(cx - ox2), math_abs(cy - oy2)) <= 4 then
									hits = hits + 1
									if saveForPriority and IsPriorityMobTarget(other) == 1 then
										prioHits = prioHits + 1
									end
								end
							end
						end
						local isBetter = false
						if saveForPriority then
							if prioHits > bestPrioHits then
								isBetter = true
							elseif prioHits == bestPrioHits and (hits > bestHits or (hits == bestHits and cand == enemy)) then
								isBetter = true
							end
						else
							if hits > bestHits or (hits == bestHits and cand == enemy) then
								isBetter = true
							end
						end
						if isBetter then
							bestHits = hits
							bestPrioHits = prioHits
							bestTarget = cand
						end
					end
				end
			end
			if bestHits >= minMobs and (not saveForPriority or bestPrioHits >= 1) then
				local lvl = VanilBioExplosionLevel or 3
				if lvl < 1 then lvl = 1 elseif lvl > 3 then lvl = 3 end
				SkillObject(myid, lvl, HVAN_EXPLOSION, bestTarget)
				AureumBioExpTimeout = now + (VanilBioExplosionCooldown or 10000)
				AutoSkillTimeout = now + (AutoSkillDelay or 300)
				AutoSkillCastTimeout = now + (AutoSkillDelay or 300)
				TraceAI("AureumRO: Bioexplosão (8016 Nv."..lvl..") disparada em "..bestTarget.." (hits 9x9: "..bestHits..")")
				return 1
			end
		end
	end

	-- 2) Filir evoluído: S.B.R.44 (HFLI_SBR44 = 8012, 5400% ATQ, recarga 10s, sem perda de lealdade)
	if UseFilirSBR44 == 1 and (htype == 11 or htype == 15) and now >= AureumSBR44Timeout then
		if (not saveForPriority) or IsPriorityMobTarget(enemy) == 1 then
			local sbrRange = 1
			local rawRange = GetV(V_SKILLATTACKRANGE, myid, HFLI_SBR44)
			if rawRange ~= nil and rawRange > 1 then
				sbrRange = rawRange
			end
			local distEnemy = GetDistanceA(myid, enemy)
			if distEnemy ~= -1 and distEnemy <= sbrRange then
				local lvl = FilirSBR44Level or 3
				if lvl < 1 then lvl = 1 elseif lvl > 3 then lvl = 3 end
				SkillObject(myid, lvl, HFLI_SBR44, enemy)
				AureumSBR44Timeout = now + (FilirSBR44Cooldown or 10000)
				AutoSkillTimeout = now + (AutoSkillDelay or 300)
				AutoSkillCastTimeout = now + (AutoSkillDelay or 300)
				TraceAI("AureumRO: S.B.R.44 (8012 Nv."..lvl..") disparada em "..enemy)
				return 1
			end
		end
	end

	return 0
end

-- Reduz dinamicamente o nível de habilidades ofensivas/AoE quando o SP está baixo,
-- preservando debuffs críticos (DEBUFF_ATK como Cinzas Vulcânicas).
local function ScaleSkillLevelBySP(skill, baseLevel, skilltype)
	if DynamicSPScale ~= 1 or baseLevel == nil or baseLevel <= 1 then
		return baseLevel
	end
	if skilltype == DEBUFF_ATK or IsHomun(MyID) ~= 1 then
		return baseLevel
	end
	local spPct = SPPercent(MyID)
	local lowPct = SPScaleLowPercent or 18
	local midPct = SPScaleMidPercent or 35
	if spPct < lowPct then
		local lowLvl = SPScaleLowLevel or 1
		if lowLvl < 1 then lowLvl = 1 end
		return math_min(baseLevel, lowLvl)
	elseif spPct < midPct then
		return math_max(1, math_ceil(baseLevel / 2))
	end
	return baseLevel
end

-----------Verificação de Configuração----------------

function doInit(myid)
	local logstring="Verificando configuração..."
	-- Corrige clientes Ragexe modernos onde GetV(V_HOMUNTYPE, merc) retorna 0 em vez de nil
	if AureumIsMercContext == 1 or TypeString == "M" then
		IsHomun = function() return 0 end
	end
	local isHomun = IsHomun(myid)
	if isHomun == 0 then -- Contorno necessário pois GetV(V_MERTYPE,id) não diferencia todos os assistentes
		MercType=GetMerType(myid)
		if (MercType == nil or MercType == 0) and AureumMercClass ~= nil and AureumMercClass > 0 then
			if AureumMercClass == 1 and ARCHER10 ~= nil then MercType = ARCHER10
			elseif AureumMercClass == 2 and SWORDMAN10 ~= nil then MercType = SWORDMAN10
			elseif AureumMercClass == 3 and LANCER10 ~= nil then MercType = LANCER10 end
		end
	end

	-- Normaliza chaves legadas/opcionais para compatibilidade entre versões do AzzyAI
	if BerserkMode == nil then BerserkMode = BerzerkMode or 0 end
	if UseBerserkMobbed == nil then UseBerserkMobbed = UseBerzerkMobbed or 0 end
	if UseBerserkSkill == nil then UseBerserkSkill = UseBerzerkSkill or 0 end
	if UseBerserkAttack == nil then UseBerserkAttack = UseBerzerkAttack or 0 end
	if Berserk_SkillAlways == nil then Berserk_SkillAlways = Berzerk_SkillAlways or 0 end
	if Berserk_Dance == nil then Berserk_Dance = Berzerk_Dance or 0 end
	if Berserk_IgnoreMinSP == nil then Berserk_IgnoreMinSP = Berzerk_IgnoreMinSP or 0 end
	if Berserk_ComboAlways == nil then Berserk_ComboAlways = 0 end
	if PVPmode == nil then PVPmode = PVPMode or 0 end
	if AoEFixedLevel == nil then AoEFixedLevel = AOEFixedLevel or 0 end
	if SteinWandTelePause == nil then SteinWandTelePause = StienWandTelePause or 0 end
	if AutoDetectPlant == nil then AutoDetectPlant = AutoDetectPlants or 0 end
	if UseSmartBulwark == nil then UseSmartBulwark = 0 end
	if LagReduction == nil then LagReduction = 0 end
	if DoNotAttackMoving == nil then DoNotAttackMoving = 0 end
	if UseDieterLavaSlide == nil then UseDieterLavaSlide = 0 end
	if UseDieterVolcanicAsh == nil then UseDieterVolcanicAsh = 0 end
	if LavaSlideMode == nil then LavaSlideMode = 0 end
	if PoisonMistMode == nil then PoisonMistMode = 0 end
	if EleanorDoNotSwitchMode == nil then EleanorDoNotSwitchMode = 0 end
	if PainkillerFriends == nil then PainkillerFriends = 0 end
	if PainkillerFriendsSave == nil then PainkillerFriendsSave = 0 end
	if IdleWalkSP == nil then IdleWalkSP = 0 end
	if DefensiveBuffOwnerMobbed == nil then DefensiveBuffOwnerMobbed = 0 end
	if DefensiveBuffOwnerHP == nil then DefensiveBuffOwnerHP = 0 end
	if ForceKite == nil then ForceKite = 0 end
	if AutoSkillLimit == nil then AutoSkillLimit = 100 end
	if AshMaximizeTargets == nil then AshMaximizeTargets = 0 end
	if ReapplyAttackDebuff == nil then ReapplyAttackDebuff = 0 end
	if AttackDebuffReapplyDelay == nil then AttackDebuffReapplyDelay = 0 end
	if AllowKS == nil then AllowKS = -1 end
	-- Novas opções avançadas do AureumAI
	if DynamicBossMode == nil then DynamicBossMode = 0 end
	if BossAutoMobCount == nil then BossAutoMobCount = 1 end
	if BossUseGraniticArmor == nil then BossUseGraniticArmor = 0 end
	if BossPriorityOnly == nil then BossPriorityOnly = 0 end
	if BossCastReact == nil then BossCastReact = 0 end
	if BossCastReactCastle == nil then BossCastReactCastle = 1 end
	if BossCastReactSteinWand == nil then BossCastReactSteinWand = 1 end
	if BossCastReactSilentBreeze == nil then BossCastReactSilentBreeze = 1 end
	if DynamicSPScale == nil then DynamicSPScale = 0 end
	if SPScaleMidPercent == nil then SPScaleMidPercent = 35 end
	if SPScaleLowPercent == nil then SPScaleLowPercent = 18 end
	if SPScaleLowLevel == nil then SPScaleLowLevel = 1 end
	if SmartPyroclastic == nil then SmartPyroclastic = 0 end
	if PyroclasticCustomDuration == nil then PyroclasticCustomDuration = 0 end
	if SmartObstacleAvoid == nil then SmartObstacleAvoid = 1 end
	if AvoidMVPMode == nil then AvoidMVPMode = 0 end
	if SurvivalRetreatHP == nil then SurvivalRetreatHP = 0 end
	if SurvivalResumeHP == nil then SurvivalResumeHP = 55 end
	if AssistOwnerMode == nil then AssistOwnerMode = 0 end
	if DefendOwnerFirst == nil then DefendOwnerFirst = 0 end
	if EnableTelemetry == nil then EnableTelemetry = 0 end
	if TelemetryInterval == nil then TelemetryInterval = 60000 end
	if SpawnDelay == nil then SpawnDelay = 0 end
	-- Habilidades reformuladas do servidor AureumRO (Bioexplosão 9x9, S.B.R.44 5400%, Cura da Lif 1s)
	if UseVanilBioExplosion == nil then UseVanilBioExplosion = 1 end
	if VanilBioExplosionLevel == nil then VanilBioExplosionLevel = 3 end
	if VanilBioExplosionCooldown == nil then VanilBioExplosionCooldown = 10000 end
	if VanilBioExplosionMinMobs == nil then VanilBioExplosionMinMobs = 1 end
	if UseFilirSBR44 == nil then UseFilirSBR44 = 1 end
	if FilirSBR44Level == nil then FilirSBR44Level = 3 end
	if FilirSBR44Cooldown == nil then FilirSBR44Cooldown = 10000 end
	if AureumSpecialPriorityOnly == nil then AureumSpecialPriorityOnly = 0 end
	if AureumLifFastHeal == nil then AureumLifFastHeal = 1 end
	-- Delay de Bioexplosão / S.B.R.44 e Espíritos do Espiritualista reseta ao telar / trocar de mapa
	AureumBioExpTimeout = 0
	AureumSBR44Timeout = 0
	AureumSpiritAtkTimeout = 0
	AureumSpiritWizIndex = 0
	AureumSpiritTimers = {}
	AureumSpiritProvokeUntil = {}
	AureumSkillProbe = {}
	-- Classe do Mercenário Clássico & Espíritos de Invocação do Espiritualista (AureumRO)
	if AureumMercClass == nil then AureumMercClass = 0 end
	if AureumSpiritType == nil then AureumSpiritType = 0 end
	if SpiritSkillDelay == nil then SpiritSkillDelay = 1500 end
	if SpiritKnightProvoke == nil then SpiritKnightProvoke = 1 end
	if SpiritKnightBrandish == nil then SpiritKnightBrandish = 1 end
	if SpiritCrusDevotion == nil then SpiritCrusDevotion = 1 end
	if SpiritCrusAutoGuard == nil then SpiritCrusAutoGuard = 1 end
	if SpiritCrusReflect == nil then SpiritCrusReflect = 1 end
	if SpiritCrusDefender == nil then SpiritCrusDefender = 1 end
	if SpiritWizStormGust == nil then SpiritWizStormGust = 1 end
	if SpiritWizMeteor == nil then SpiritWizMeteor = 1 end
	if SpiritWizVermilion == nil then SpiritWizVermilion = 1 end
	if SpiritWizHeavenDrive == nil then SpiritWizHeavenDrive = 1 end
	if SpiritWizPriority == nil then SpiritWizPriority = 0 end
	if SpiritPriestHeal == nil then SpiritPriestHeal = 1 end
	if SpiritPriestBlessing == nil then SpiritPriestBlessing = 1 end
	if SpiritPriestIncAgi == nil then SpiritPriestIncAgi = 1 end
	if SpiritPriestMagnificat == nil then SpiritPriestMagnificat = 1 end
	if SpiritPriestSanctuary == nil then SpiritPriestSanctuary = 1 end
	if SpiritSanctuaryHP == nil then SpiritSanctuaryHP = 65 end
	if SpiritHunterWindWalk == nil then SpiritHunterWindWalk = 1 end
	if SpiritHunterDoubleStrafe == nil then SpiritHunterDoubleStrafe = 1 end
	if HealOwnerHP == nil then HealOwnerHP = 80 end
	-- Garante transição instantânea de estados (IDLE -> CHASE -> ATTACK no mesmo tick ao telar)
	if FastChange_I2C == nil or FastChange_I2C == 0 then FastChange_I2C = 1 end
	if FastChange_C2A == nil or FastChange_C2A == 0 then FastChange_C2A = 1 end
	if FastChange_F2I == nil or FastChange_F2I == 0 then FastChange_F2I = 1 end
	if FastChange_A2C == nil or FastChange_A2C == 0 then FastChange_A2C = 1 end
	if FastChangeLimit == nil or FastChangeLimit < 3 then FastChangeLimit = 3 end

	-- Corrige tabelas MyPVPTact[0] / MyTact[0] legadas (ex: AzzyAI 1.55 sem índices 11..13)
	-- Evita spam contínuo de "Default PVP tactic 11/13 is undefined!" em AAI_ERROR.log
	if MyPVPTact == nil then MyPVPTact = {} end
	if MyPVPTact[0] == nil then MyPVPTact[0] = {} end
	local pvpDefaults = {
		TACT_IGNORE or 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
		KS_NEVER or 0, 1, CHASE_NORMAL or -1
	}
	for i = 1, 13 do
		if MyPVPTact[0][i] == nil then
			MyPVPTact[0][i] = pvpDefaults[i]
		end
	end
	if MyTact ~= nil and MyTact[0] ~= nil then
		for i = 1, 13 do
			if MyTact[0][i] == nil then
				MyTact[0][i] = pvpDefaults[i]
			end
		end
	end

	-- Aplica a política de KS configurada em H_Config.lua / M_Config.lua
	if MyTact ~= nil then
		if AllowKS == 0 and MyTact[0] ~= nil then
			MyTact[0][TACT_KS] = KS_NEVER
			logstring=logstring.."\nAllowKS=0: proteção contra KS ativada na tática padrão (KS_NEVER)."
		elseif AllowKS == 1 and MyTact[0] ~= nil then
			MyTact[0][TACT_KS] = KS_ALWAYS
			logstring=logstring.."\nAllowKS=1: KS liberado na tática padrão (KS_ALWAYS)."
		elseif AllowKS == 2 then
			for k,v in pairs(MyTact) do
				if v ~= nil and v[TACT_KS] ~= nil then
					v[TACT_KS] = KS_ALWAYS
				end
			end
			logstring=logstring.."\nAllowKS=2: KS liberado globalmente para todas as táticas (servidor private)."
		end
	end

	if AureumIsMerc(myid) == 1 then
		local own = GetV(V_OWNER, myid)
		local hp, mhp = GetV(V_HP, myid), GetV(V_MAXHP, myid)
		local sp, msp = GetV(V_SP, myid), GetV(V_MAXSP, myid)
		AureumMercDiagLog("INIT v3.1.5 MyID="..tostring(myid).." Owner="..tostring(own).." IsHomun="..tostring(isHomun).." TypeString="..tostring(TypeString).." SpiritType="..tostring(AureumSpiritType).." MercClass="..tostring(AureumMercClass).." MercType="..tostring(MercType).." HP="..tostring(hp).."/"..tostring(mhp).." SP="..tostring(sp).."/"..tostring(msp), 1)
		AureumScanMercSkills(myid)
	end

	-- Corrige ausência da tabela de tempo de reutilização de MH_VOLCANIC_ASH no H_SkillList.lua original
	-- Evita spam em AAI_ERROR.log a cada conjuração de Cinzas Vulcânicas e corrige AshTimeout.
	if SkillInfo ~= nil and MH_VOLCANIC_ASH ~= nil and SkillInfo[MH_VOLCANIC_ASH] ~= nil and SkillInfo[MH_VOLCANIC_ASH][9] == nil then
		SkillInfo[MH_VOLCANIC_ASH][9] = SkillInfo[MH_VOLCANIC_ASH][8] or {12000,14000,16000,18000,20000}
	end
	-- Cura pelas Mãos da Lif no AureumRO: recarga de 1 segundo e sem poção
	if AureumLifFastHeal == 1 and SkillInfo ~= nil and HLIF_HEAL ~= nil and SkillInfo[HLIF_HEAL] ~= nil then
		SkillInfo[HLIF_HEAL][6] = {1000,1000,1000,1000,1000}
		SkillInfo[HLIF_HEAL][8] = {1000,1000,1000,1000,1000}
	end

	if (UseAttackSkill==0 and UseSkillOnly==1) then
		UseSkillOnly = 0
		logstring=logstring.."\nUseAttackSkill==0 com UseSkillOnly==1 quebraria a IA. UseSkillOnly ajustado para 0."
	end
	local maxSP = GetV(V_MAXSP,MyID)
	if DanceMinSP < 0 then
		DanceMinSP=math_floor(maxSP*DanceMinSP/100)*-1
	end
	if ChaseSPPauseSP < 0 then
		ChaseSPPauseSP=math_floor(maxSP*ChaseSPPauseSP/100)*-1
	end
	MyMaxSP=maxSP
	MyLastSP=GetV(V_SP,MyID)
	local loadtimesuccess = pcall(loadtimeouts)
	if loadtimesuccess==false then
		logstring=logstring.."\nNão foi possível carregar os timeouts do dono "..GetV(V_OWNER,MyID).." (normal na primeira execução nesta conta)."
	end
	local htype = 0
	if isHomun == 1 then
		htype = GetV(V_HOMUNTYPE,myid)
		if GetV(V_SKILLATTACKRANGE,myid,HVAN_CAPRICE) > 1 then -- Era um Vanilmirth
			OldHomunType=VANILMIRTH
		end
		if GetV(V_SKILLATTACKRANGE,myid,MH_ERASER_CUTTER) == 1 then
			if UseEiraEraseCutter~=0 and htype==EIRA then
				logstring=logstring.."\nUseEiraEraseCutter desativado - o homúnculo não possui a habilidade!"
			end
			UseEiraEraseCutter=0
		end
		if GetV(V_SKILLATTACKRANGE,myid,MH_XENO_SLASHER) == 1 then
			if UseEiraXenoSlasher~=0 and htype==EIRA then
				logstring=logstring.."\nUseEiraXenoSlasher desativado - o homúnculo não possui a habilidade!"
			end
			UseEiraXenoSlasher=0
		end
		if GetV(V_SKILLATTACKRANGE,myid,MH_STAHL_HORN) == 1 then
			if UseBayeriStahlHorn~=0 and htype==BAYERI then
				logstring=logstring.."\nUseBayeriStahlHorn desativado - o homúnculo não possui a habilidade!"
			end
			UseBayeriStahlHorn=0
		end
		if GetV(V_SKILLATTACKRANGE,myid,MH_HEILIGE_STANGE) == 1 then
			if UseBayeriHailegeStar~=0 and htype==BAYERI then
				logstring=logstring.."\nUseBayeriHailegeStar desativado - o homúnculo não possui a habilidade!"
			end
			UseBayeriHailegeStar=0
		end
		if GetV(V_SKILLATTACKRANGE,myid,MH_NEEDLE_OF_PARALYZE) == 1 then
			if UseSeraParalyze~=0 and htype==SERA then
				logstring=logstring.."\nUseSeraParalyze desativado - o homúnculo não possui a habilidade!"
			end
			UseSeraParalyze=0
		end
		if GetV(V_SKILLATTACKRANGE,myid,MH_POISON_MIST) < 2 then
			if UseSeraPoisonMist~=0 and htype==SERA then
				logstring=logstring.."\nUseSeraPoisonMist desativado - o homúnculo não possui a habilidade!"
			end
			if UseSeraPainkiller~=0 and htype==SERA then
				logstring=logstring.."\nUseSeraPainkiller desativado - o homúnculo não possui a habilidade!"
			end
			UseSeraPoisonMist=0
			UseSeraPainkiller=0
		end
		-- Contorno de compatibilidade: vários clientes RO retornam alcance 1 para MH_LAVA_SLIDE mesmo quando o Dieter possui a skill.
		-- Mantém UseDieterLavaSlide conforme configurado pelo usuário em vez de desativar automaticamente.
		if GetV(V_SKILLATTACKRANGE,myid,MH_LAVA_SLIDE) == 1 then
			if UseDieterLavaSlide~=0 and htype==DIETER then
				logstring=logstring.."\nUseDieterLavaSlide mantido ativo (contorno de alcance 1 do cliente aplicado)."
			end
		end
	end
	local startLogName = "AAIStartM.txt"
	if isHomun == 1 then
		startLogName = "AAIStartH.txt"
	end
	local OutFile=io_open(startLogName,"a")
	if OutFile == nil then
		TraceAI("Sem permissão de escrita na pasta do RO ("..startLogName.."), continuando sem gravar log inicial.")
		logappend("AAI_ERROR","Sem permissão de escrita na pasta do RO ("..startLogName..").")
	else
		OutFile:write(logstring)
		OutFile:close()
	end
	local mskill,mlevel=GetMobSkill(MyID)
	if mskill==0 and ((htype==SERA and PoisonMistMode~=0) or (htype==DIETER and LavaSlideMode~=0)) then
		mskill,mlevel=GetSightOrAoE(MyID)
	end
	if mskill~=0 and mlevel~=0 and AoEReserveSP==1 and AutoMobMode~=0 then
		ReserveSP=GetSkillInfo(mskill,3,mlevel)
	end
	OnInit()
	if AggressiveRelogTracking~=1 then
		MagTimeout=MagTimeout+500
		SOffensiveTimeout=SOffensiveTimeout+500
		SDefensiveTimeout=SDefensiveTimeout+500
		SOwnerBuffTimeout=SOwnerBuffTimeout+500
		GuardTimeout=GuardTimeout+500
		QuickenTimeout=QuickenTimeout+500
		OffensiveOwnerTimeout	= OffensiveOwnerTimeout+500
		DefensiveOwnerTimeout	= DefensiveOwnerTimeout+500
		OtherOwnerTimeout		= OtherOwnerTimeout+500
	else
		local timelag=LastAITime_ART-GetTick()
		MagTimeout=MagTimeout+timelag
		SOffensiveTimeout=SOffensiveTimeout+timelag
		SDefensiveTimeout=SDefensiveTimeout+timelag
		SOwnerBuffTimeout=SOwnerBuffTimeout+timelag
		GuardTimeout=GuardTimeout+timelag
		QuickenTimeout=QuickenTimeout+timelag
		OffensiveOwnerTimeout	= OffensiveOwnerTimeout+timelag
		DefensiveOwnerTimeout	= DefensiveOwnerTimeout+timelag
		OtherOwnerTimeout		= OtherOwnerTimeout+timelag
	end
	AdjustCapriceLevel()
	UpdateTimeoutFile()
	DoneInit=1
end
function AdjustCapriceLevel()
	local msp=GetV(V_MAXSP,MyID)
	if msp < 30 and VanCapriceLevel==nil then
		if msp >=28 then
			VanCapriceLevel=4
		elseif msp >=26 then
			VanCapriceLevel=3
		elseif msp >=24 then
			VanCapriceLevel=2
		else
			VanCapriceLevel=1
		end
	end
end
function loadtimeouts()
	local owner = GetV(V_OWNER,MyID)
	local isHomun = IsHomun(MyID)
	if isHomun==1 then
		dofile(ConfigPath.."data/H_"..owner.."Timeouts.lua")
	else
		dofile(ConfigPath.."data/M_"..owner.."Timeouts.lua")
	end
	if AggressiveRelogTracking==1 then
		if isHomun==1 then
			dofile(AggressiveRelogPath.."H_"..owner.."Time.lua")
		else
			dofile(AggressiveRelogPath.."M_"..owner.."Time.lua")
		end
	end
end

--########################################
--### Amizade automática (legado)      ###
--### por Misch; versão nova Dr. Azzy  ###
--########################################

if (AssumeHomun==1) then
	if (NewAutoFriend==0) then
		local Hactors = GetActors()
		if Hactors ~= nil and Hactors[1] ~= nil then
			local Howner = GetV(V_OWNER,Hactors[1])
			local OX,OY = GetV(V_POSITION,Howner)
			for i,v in ipairs(Hactors) do
				if (v ~= Howner) then
					if (IsMonster(v)==0) then
						local FX,FY = GetV(V_POSITION,v)
						if (FX==OX and FY==OY and v<100000) then -- não é um jogador
							MyFriends[v]=2
						end
					end
				end
			end
		end
	else
		NeedToDoAutoFriend=1
		TraceAI("Ativando NeedToDoAutoFriend")
	end
end
--####################################
--######## Processamento de Comandos ########
--####################################

function	OnMOVE_CMD (x,y)
	TraceAI ("OnMOVE_CMD")
	local owner = GetV(V_OWNER,MyID)
	if GetDistanceAPR(owner,x,y) > 15 or x==0 or y==0 then -- Comando de movimento inválido
		local ox,oy=GetV(V_POSITION,owner)
		logappend("AAI_ERROR","Comando de movimento para posição inválida "..formatpos(x,y).." pos. dono "..formatpos(ox,oy))
		TraceAI("OnMOVE_CMD - Comando ignorado; posição inválida registrada")
		return
	end

	ResetCounters()
	if ( x == MyDestX and y == MyDestY and MOTION_MOVE == GetV(V_MOTION,MyID)) then
		return
	end

	MyMoveX,MyMoveY=x,y
	MyDestX,MyDestY=x,y
	Move (MyID,MyDestX,MyDestY)
	MyState = MOVE_CMD_ST
	if (MirAIFriending==1) then -- emula o processo de amizade do MirAI
		TraceAI("Iniciando rotina de amizade")
		local actors = GetActors() or {}
		for i,v in ipairs(actors) do
			if (IsMonster(v)~=1 and v~=owner and v~=MyID) then
				local xx,yy=GetV(V_POSITION,v)
				if (xx==x and (yy+1==y or yy-1==y)) then
					if (MyFriends[v]==nil) then
						MyFriends[v] = 1
						UpdateFriends()
						MyState=FRIEND_CIRCLE_ST
						TraceAI("Amigo adicionado")
						NewFriendX,NewFriendY=xx,yy
						return
					else
						MyFriends[v] = nil
						UpdateFriends()
						MyState=FRIEND_CROSS_ST
						TraceAI("Amigo removido")
						NewFriendX,NewFriendY=xx,yy
						return
					end
				end
			end
		end
	end
end


function	OnSTOP_CMD ()

	TraceAI ("OnSTOP_CMD")
	logappend("AAI_ERROR","STOP_CMD recebido (comando inesperado)!")
	if (GetV(V_MOTION,MyID) ~= MOTION_STAND) then
		Move (MyID,GetV(V_POSITION,MyID))
	end
	MyState = IDLE_ST
	MyDestX = 0
	MyDestY = 0
	MyEnemy = 0
	ResetEnemyPos()
	MySkill = 0

end


function	OnATTACK_OBJECT_CMD (id)
	TraceAI ("OnATTACK_OBJECT_CMD")
	ResetCounters()
	MySkill = 0
	MyEnemy = id
	BypassKSProtect=1
	if (UseBerserkAttack==1) then
		BerserkMode=1
	end
	MyState = CHASE_ST
	OnCHASE_ST()
end


function	OnATTACK_AREA_CMD (x,y)

	TraceAI ("OnATTACK_AREA_CMD")
	logappend("AAI_ERROR","ATTACK_AREA_CMD recebido (comando inesperado)!")
	if (x ~= MyDestX or y ~= MyDestY or MOTION_MOVE ~= GetV(V_MOTION,MyID)) then
		Move (MyID,x,y)
	end
	MyDestX = x
	MyDestY = y
	MyEnemy = 0
	ResetEnemyPos()
	MyState = ATTACK_AREA_CMD_ST

end

function	OnPATROL_CMD (x,y)

	TraceAI ("OnPATROL_CMD")
	logappend("AAI_ERROR","PATROL_CMD recebido (comando inesperado)!")
	MyPatrolX , MyPatrolY = GetV (V_POSITION,MyID)
	MyDestX = x
	MyDestY = y
	Move (MyID,x,y)
	MyState = PATROL_CMD_ST

end


function	OnHOLD_CMD ()

	TraceAI ("OnHOLD_CMD")
	logappend("AAI_ERROR","HOLD_CMD recebido (comando inesperado)!")
	MyDestX = 0
	MyDestY = 0
	MyEnemy = 0
	ResetEnemyPos()
	MyState = HOLD_CMD_ST

end


function	OnSKILL_OBJECT_CMD (level,skill,id)

	TraceAI ("OnSKILL_OBJECT_CMD"..skill.." "..id.." "..level)
	if AureumIsMerc(MyID) == 1 then
		AureumMercDiagLog("["..tostring(GetTick()).."] MANUAL_OBJ skill="..tostring(skill).." lv="..tostring(level).." targ="..tostring(id), 0)
	end
	ResetCounters()
	if skill==MH_PAIN_KILLER and IsPlayer(id)==1 and PainkillerFriends~=0 and id~=GetV(V_OWNER,MyID) then
		MyPState = MyState
		MyState = PROVOKE_ST
		MyPEnemy = id
		MyPSkill = skill
		MyPSkillLevel = level
		MyPMode = id
		if MyFriends[id]~=FRIEND then
			MyFriends[id]=PKFRIEND
			if PainkillerFriendsSave==1 then
				UpdateFriends()
			end
		end
		return OnPROVOKE_ST()
	else
		MySkillLevel = level
		MySkill = skill
		MyEnemy = id
		if IsMonster(id)==1 and SuperPassive~=1 then
			BypassKSProtect=1
			if (UseBerserkSkill==1) then
				BerserkMode=1
			end
			MyState = CHASE_ST
			OnCHASE_ST()
		else
			MyState = SKILL_OBJECT_CMD_ST
		end
	end
end


function	OnSKILL_AREA_CMD (level,skill,x,y)
	ResetCounters()
	TraceAI ("OnSKILL_AREA_CMD")
	if AureumIsMerc(MyID) == 1 then
		AureumMercDiagLog("["..tostring(GetTick()).."] MANUAL_AREA skill="..tostring(skill).." lv="..tostring(level).." pos=("..tostring(x)..","..tostring(y)..")", 0)
	end
	local targetx,targety=Closest(MyID,x,y,AttackRange(MyID,skill,level))
	Move (MyID,targetx,targety)
	MyDestX = x
	MyDestY = y
	MySkillLevel = level
	MySkill = skill
	MyState = SKILL_AREA_CMD_ST

end

function	OnFOLLOW_CMD ()
	ReturnToMoveHold = 0
	if (MyState ~= FOLLOW_CMD_ST) then
		if StickyStandby > 0 then
			ShouldStandby=1
		end
		BetterMoveToOwner (MyID,FollowStayBack)
		MyState = FOLLOW_CMD_ST
		MyEnemy = 0
		ResetEnemyPos()
		MySkill = 0
		TraceAI ("OnFOLLOW_CMD")
	else
		if StickyStandby > 0 then
			ShouldStandby=0
		end
		MyState = IDLE_ST
		MyEnemy = 0
		ResetEnemyPos()
		MySkill = 0
		TraceAI ("FOLLOW_CMD_ST --> IDLE_ST")
	end

end




function	ProcessCommand (msg)

	if	(msg[1] == MOVE_CMD) then
		TraceAI ("MOVE_CMD")
		OnMOVE_CMD (msg[2],msg[3])
	elseif	(msg[1] == STOP_CMD) then
		TraceAI ("STOP_CMD")
		OnSTOP_CMD ()
	elseif	(msg[1] == ATTACK_OBJECT_CMD) then
		TraceAI ("ATTACK_OBJECT_CMD")
		OnATTACK_OBJECT_CMD (msg[2])
	elseif	(msg[1] == ATTACK_AREA_CMD) then
		TraceAI ("ATTACK_AREA_CMD")
		OnATTACK_AREA_CMD (msg[2],msg[3])
	elseif	(msg[1] == PATROL_CMD) then
		TraceAI ("PATROL_CMD")
		OnPATROL_CMD (msg[2],msg[3])
	elseif	(msg[1] == HOLD_CMD) then
		TraceAI ("HOLD_CMD")
		OnHOLD_CMD ()
	elseif	(msg[1] == SKILL_OBJECT_CMD) then
		TraceAI ("SKILL_OBJECT_CMD")
		OnSKILL_OBJECT_CMD (msg[2],msg[3],msg[4],msg[5])
	elseif	(msg[1] == SKILL_AREA_CMD) then
		TraceAI ("SKILL_AREA_CMD")
		OnSKILL_AREA_CMD (msg[2],msg[3],msg[4],msg[5])
	elseif	(msg[1] == FOLLOW_CMD) then
		TraceAI ("FOLLOW_CMD")
		OnFOLLOW_CMD ()
	end
end

function ResetCounters()
	MyPState				= 0
	MyPSkill				= 0
	MyPEnemy				= 0
	MyPSkillLevel			= 0
	MySkillUsedCount		= 0
	ChaseGiveUpCount		= 0
	AttackGiveUpCount		= 0
	ChaseDebuffUsed			= 0
	AttackDebuffUsed		= 0
	AttackDebuffLastTime	= 0
	AttackDebuffLastSkill	= 0
	AttackDebuffLastLevel	= 0
	AttackDebuffLastEnemy	= 0
	BypassKSProtect			= 0
	BerserkMode				= 0
	ReturnToState			= 0
	NewFriend				= 0
	FriendMotionTime		= 0
	FriendCircleIter		= 0
	FriendCircleTimeout		= 0
	AtkPosbugFixTimeout		= 0
	SkillObjectCMDTimeout	= 0
	FollowTryCount			= 0
	MyMoveX,MyMoveY			= 0,0
	if CastSkillMode < 0 then
		CastSkill=0
		CastSkillLevel=0
		CastSkillMode=0
	end
	return
end

--###############################
--######## Processamento de Estados ########
--###############################


function	OnIDLE_ST ()
	TraceAI ("OnIDLE_ST")
	ResetCounters()
	MySkill					= 0
	MyDestX					= 0
	MyDestY					= 0
	MyEnemy					= 0
	if (DoIdleTasks()==nil) then
		return
	end
	-- Controle de standby persistente (StickyStandby)
	if (ShouldStandby==1 and StickyStandby > 0) then
		MyState=FOLLOW_CMD_ST
		return
	end
	local hpPct = HPPercent(MyID)
	local spPct = SPPercent(MyID)
	-- Seleção de alvo
	if SuperPassive~=1 then
		local	object = SelectEnemy(GetFriendTargets())
		if (object ~= 0) then							-- Dono/amigo atacado
			MyState = CHASE_ST
			MyEnemy = object
			TraceAI ("IDLE_ST -> CHASE_ST : MYOWNER_ATTACKED_IN")
			if (FastChangeCount < FastChangeLimit and FastChange_I2C ==1) then
				OnCHASE_ST()
			end
			return
		end
		local aggro
		if (AssistOwnerMode ~= 1 and hpPct > AggroHP and (spPct > AggroSP or AggroSP==0) and (ShouldStandby == 0 or StickyStandby ==0) ) then
			aggro=1
		else
			aggro=0
		end
		object=SelectEnemy(GetEnemyList(MyID,aggro))
		if object~=0 then
			MyState = CHASE_ST
			MyEnemy = object
			TraceAI ("IDLE_ST -> CHASE_ST : ATTACKED_IN")
			if (FastChangeCount < FastChangeLimit and FastChange_I2C ==1) then
				return OnCHASE_ST()
			end
			return
		end
		if (aggro==1 and TankMonsterCount < TankMonsterLimit) then
			object = SelectEnemy(GetEnemyList(MyID,-1))
			if (object ~= 0) then
				MyState = TANKCHASE_ST
				MyEnemy = object
				TraceAI ("IDLE_ST -> TANKCHASE_ST")
				return
			end
		end
	end
	-- Seguindo o dono
	local distance
	if ReturnToMoveHold ~=0 then
		distance = GetDistanceAP(MyID,StickyX,StickyY)
	else
		distance = GetDistanceFromOwner(MyID)
	end
	local canIdleWalk = (UseIdleWalk~=0 and hpPct > AggroHP and spPct > math_max(AggroSP,IdleWalkSP))
	if canIdleWalk then -- Verificação de caminhada ociosa
		if ( distance > GetMoveBounds() or distance == -1) then		-- Dono fora de alcance
			MyState = FOLLOW_ST
			TraceAI ("IDLE_ST -> FOLLOW_ST")
			return
		else
			TraceAI("IDLE_ST -> IDLEWALK_ST, modo de caminhada ociosa = "..UseIdleWalk)
			MyState=IDLEWALK_ST
		end
	elseif (( distance > DiagonalDist(FollowStayBack+1) and not (ChaseSPPause==1 and GetV(V_SP,MyID) < ChaseSPPauseSP and GetTick() - math_max(LastMovedTime,LastSPTime) > (5000-ChaseSPPauseTime)))or distance == -1) then		-- Dono fora de alcance
		MyState = FOLLOW_ST
		TraceAI ("IDLE_ST -> FOLLOW_ST")
		return OnFOLLOW_ST()
	end
	if UseAutoHeal==3 then
		if DoHealingTasks(MyID) == 1 then
			return
		end
	end
	DoAutoBuffs(-2)
	if canIdleWalk then
		TraceAI("IDLE_ST -> IDLEWALK_ST, modo de caminhada ociosa = "..UseIdleWalk)
		MyState=IDLEWALK_ST
	end
end

function	OnFOLLOW_ST ()

	TraceAI ("OnFOLLOW_ST - tentativas de seguir: "..FollowTryCount)
	local dist = GetDistanceFromOwner(MyID)
	if dist > GetMoveBounds() then
		ReturnToMoveHold = 0
		StickyX,StickyY=0,0
	end
	if ReturnToMoveHold ~=0 then
		dist = GetDistanceAP(MyID,StickyX,StickyY)
	end
	if (dist <= DiagonalDist(FollowStayBack+1)) then		-- Destino alcançado
		FollowTryCount=0
		MyState = IDLE_ST
		TraceAI ("FOLLOW_ST -> IDLE_ST")
		if (FastChangeCount < FastChangeLimit and FastChange_F2I==1) then
			FastChangeCount = FastChangeCount+1
			return OnIDLE_ST()
		end
	else
		local myMotion = GetV(V_MOTION,MyID)
		if (FollowTryCount > FollowTryPanic and myMotion~=MOTION_MOVE) then
			if FollowTryCount > 2*FollowTryPanic then
				if FollowTryCount > 3*FollowTryPanic then
					TraceAI("FOLLOW_ST -> IDLE_ST - Não conseguiu seguir mesmo em emergência; desistindo")
					MyState=IDLE_ST
					if (FastChangeCount < FastChangeLimit and FastChange_F2I==1) then
						FastChangeCount = FastChangeCount+1
						return OnIDLE_ST()
					end
					return
				else
					if ReturnToMoveHold ==0 then
						MoveToOwner(MyID)
						FollowTryCount=FollowTryCount+1
						TraceAI("Seguimento de emergência - MoveToOwner() chamado")
					else
						TraceAI("FOLLOW_ST -> IDLE_ST - Não conseguiu alcançar posição fixa; desistindo")
						MyState=IDLE_ST
						if (FastChangeCount < FastChangeLimit and FastChange_F2I==1) then
							FastChangeCount = FastChangeCount+1
							return OnIDLE_ST()
						end
						return
					end
				end
			else
				FollowTryCount=FollowTryCount+1
				if ReturnToMoveHold==0 then
					BetterMoveToOwner (MyID,1)
				else
					BetterMoveToLoc(MyID,1,StickyX,StickyY)
				end
			end
		else
			local dx,dy
			if ReturnToMoveHold==0 then
				dx,dy=BetterMoveToOwnerXY(MyID,FollowStayBack)
			else
				dx,dy=BetterMoveToLocXY(MyID,FollowStayBack,StickyX,StickyY)
			end
			local mx,my=GetV(V_POSITION,MyID)
			if math_abs(my-dy) <=1 then
				if math_abs(mx-dx) <=1 then -- Possível loop de ida e volta; verifica histórico
					if MyPosY[1]==my then
						for v=2,5,1 do
							if MyPosX[v]==dx then
								MoveToOwner(MyID)
								FollowTryCount=FollowTryCount+1
								TraceAI("Loop de ida e volta detectado; aplicando medida de emergência")
								break
							end
							if v==5 then
								MyDestX,MyDestY=dx,dy
								Move(MyID,MyDestX,MyDestY)
							end
						end
					else
						MyDestX,MyDestY=dx,dy
						Move(MyID,MyDestX,MyDestY)
					end
				else
					MyDestX,MyDestY=dx,dy
					Move(MyID,MyDestX,MyDestY)
				end
			else
				MyDestX,MyDestY=dx,dy
				Move(MyID,MyDestX,MyDestY)
			end
			if (myMotion ~= MOTION_MOVE) then
				FollowTryCount=FollowTryCount+1
			else
				FollowTryCount=0
			end
		end
		TraceAI ("FOLLOW_ST -> FOLLOW_ST dest="..MyDestX..","..MyDestY)
		return
	end
end


function	OnCHASE_ST ()
	MyAttackStanceX,MyAttackStanceY = 0,0
	TraceAI ("OnCHASE_ST")
	local now = GetTick()
	local aggro = GetAggroCount()
	if(aggro > UseBerserkMobbed and UseBerserkMobbed > 0)then
		BerserkMode=1
	end
	if DoAutoBuffs(-1) == 1 then
		DoAutoBuffs(2)
	end
	local skill,level
	if (UseSkillOnly==1 and MySkill ~= 0) then
		skill,level=GetAtkSkill(MyID)
	else
		skill=nil
		level=nil
	end
	if(IsNotKS(MyID,MyEnemy)==0) then
		local reason=GetKSReason(MyID,MyEnemy)
		TraceAI ("CHASE_ST -> IDLE_ST : Inimigo já possui dono (KS) "..reason)
		MyState = IDLE_ST
		MyEnemy = 0
		ResetEnemyPos()
		MyDestX, MyDestY = 0,0
		ChaseGiveUpCount=0
		if (FastChangeCount < FastChangeLimit and FastChange_C2I == 1) then
			FastChangeCount = FastChangeCount+1
			return OnIDLE_ST()
		end
		return
	end
	if (true == IsOutOfSight(MyID,MyEnemy)) then	-- Inimigo fora de visão
		MyState = IDLE_ST
		MyEnemy = 0
		ResetEnemyPos()
		MyDestX, MyDestY = 0,0
		TraceAI ("CHASE_ST -> IDLE_ST : Inimigo fora de visão")
		ChaseGiveUpCount=0

		if (FastChangeCount < FastChangeLimit and FastChange_C2I == 1) then
			FastChangeCount = FastChangeCount+1
			return OnIDLE_ST()
		end
		return
	end
	local myMotion = GetV(V_MOTION,MyID)
	if myMotion~=MOTION_MOVE then
		if ChaseGiveUpCount > ChaseGiveUp then
			Unreachable[MyEnemy]=1
			if AureumOnUnreachable ~= nil then AureumOnUnreachable(MyEnemy) end
			if SelectEnemy(GetEnemyList(MyID,-2)) == MyEnemy then -- Alvo de resgate inalcançável
				TraceAI("CHASE_ST -> FOLLOW_ST : Alvo "..MyEnemy.." marcado como inalcançável, mas é alvo de resgate! Tentando seguir o dono para nova linha de ataque")
				MyState = FOLLOW_ST
				MyEnemy = 0
				ResetEnemyPos()
				MyDestX,MyDestY=0,0
				ChaseGiveUpCount=0
				return OnFOLLOW_ST()
			elseif AllTargetUnreachable==1 then
				MyState = FOLLOW_ST
				MyDestX, MyDestY = 0,0
				TraceAI ("CHASE_ST -> FOLLOW_ST : Todos os alvos inalcançáveis; sem acesso a "..MyEnemy)
				ChaseGiveUpCount=0
				MyEnemy = 0
				ResetEnemyPos()
				return OnFOLLOW_ST()
			else
				MyState = IDLE_ST
				MyDestX, MyDestY = 0,0
				TraceAI ("CHASE_ST -> IDLE_ST : Marcando alvo "..MyEnemy.." como inalcançável")
				ChaseGiveUpCount=0
				MyEnemy = 0
				ResetEnemyPos()
				if (FastChangeCount < FastChangeLimit and FastChange_C2I == 1) then
					FastChangeCount = FastChangeCount+1
					return OnIDLE_ST()
				end
				return
			end
		end
		ChaseGiveUpCount=ChaseGiveUpCount+1
	elseif MyEnemies[3]==MyEnemy and GetDistanceAPR(MyEnemy,MyPosX[3],MyPosY[3]) <= GetDistanceAR(MyID,MyEnemy) then
		ChaseGiveUpCount=ChaseGiveUpCount+1
		TraceAI("CHASE_ST: Sem aproximação - estávamos a "..GetDistanceAPR(MyEnemy,MyPosX[3],MyPosY[3]).." células há 2 ciclos, agora "..GetDistanceAR(MyID,MyEnemy).." (incrementando ChaseGiveUpCount)")
	end
	OnChaseStart()
	if OpportunisticTargeting ==1 and MySkill==0 and SuperPassive~=1 and IsRescueTarget(MyEnemy)==0 then
		if (AssistOwnerMode ~= 1 and HPPercent(MyID) > AggroHP and (SPPercent(MyID) > AggroSP or AggroSP==0) and (ShouldStandby == 0 or StickyStandby ==0)) then
			aggro=1
		else
			aggro=0
		end
		local object=SelectEnemy(GetEnemyList(MyID,aggro),MyEnemy)
		if object ~= 0 then
			local lockBoss = (DynamicBossMode == 1 and BossPriorityOnly == 1 and BossPresent == 1 and GetTact(TACT_BASIC,MyEnemy) == TACT_ATTACK_TOP and GetTact(TACT_BASIC,object) ~= TACT_ATTACK_TOP)
			if not lockBoss then
				TraceAI("Troca oportunista de alvo - saindo de "..MyEnemy.." para "..object)
				MyEnemy=object
				ResetEnemyPos()
			end
		end
	elseif ((MySkill==MH_TINDER_BREAKER or MySkill==MH_EQC or MySkill==MH_CBC) and EleanorMode==0) or ((MySkill==MH_SONIC_CRAW or MySkill==MH_SILVERVEIN_RUSH or MySkill==MH_MIDNIGHT_FRENZY) and EleanorMode==1) then
		if EleanorDoNotSwitchMode == 1 then
			TraceAI("Instruído a usar "..FormatSkill(MySkill,MySkillLevel).." mas está no modo errado e EleanorDoNotSwitchMode==1")
			logappend("AAI_ERROR","Instruído a usar "..FormatSkill(MySkill,MySkillLevel).." mas está no modo errado e EleanorDoNotSwitchMode==1")
		else
			if AutoSkillTimeout < now then
				DoSkill(MH_STYLE_CHANGE,1,MyID,8)
			end
		end
	end
	if (true == IsInAttackSight(MyID,MyEnemy,skill,level)) then  -- Inimigo ao alcance de ataque
		MyState = ATTACK_ST
		AttackTimeout=now+AttackTimeLimit
		ExChaseGiveUpCount=ChaseGiveUpCount
		ChaseGiveUpCount=0
		TraceAI ("CHASE_ST -> ATTACK_ST : ENEMY_INATTACKSIGHT_IN")
		if (FastChangeCount < FastChangeLimit and FastChange_C2A == 1) then
			FastChangeCount = FastChangeCount+1
			return OnATTACK_ST()
		end
		return
	elseif TryAureumSpecialSkill(MyID, MyEnemy) == 1 then
		-- Prioridade #1 AureumRO (Bioexplosão / S.B.R.44 / Mercenários / Espíritos) disparada durante perseguição
		-- Retorna imediatamente para evitar que Move() na mesma tick cancele o pacote da skill
		if AureumIsMerc(MyID) == 1 then
			return
		end
	elseif AureumIsMerc(MyID) == 1 and AureumSpiritType == 3 and GetDistanceA(MyID, MyEnemy) ~= -1 and GetDistanceA(MyID, MyEnemy) <= 9 then
		-- Espírito do Bruxo já está ao alcance de magia (<= 9): mantém distância segura sem andar até o melee
		return
	elseif UseSkillOnly == -1 and (now >= AutoSkillTimeout) then
		local tact_skill,tact_debuff,tact_sp,tact_skillclass=GetTact(TACT_SKILL,MyEnemy),GetTact(TACT_DEBUFF,MyEnemy),GetTact(TACT_SP,MyEnemy),GetTact(TACT_SKILLCLASS,MyEnemy)
		local skilltouse={-1,0,0}
		local SkillList=GetTargetedSkills(MyID)
		local availsp = GetV(V_SP,MyID)
		if BerserkMode~=1 or Berserk_IgnoreMinSP ~=1 then
			availsp = availsp - tact_sp
		end
		TraceAI("Iniciando rotina de skill durante perseguição")
		local skill_level
		if (tact_skill < 0) then		-- Valor negativo de TACT_SKILL -> 1 conjuração da skill
			skill_level=tact_skill*-1	-- com nível igual ao valor absoluto
			tact_skill=1			-- do campo TACT_SKILL.
		else
			skill_level=11
		end
		local effMobCount = AutoMobCount
		if DynamicBossMode == 1 and BossPresent == 1 and BossAutoMobCount > 0 then
			effMobCount = math_min(effMobCount, BossAutoMobCount)
		end
		local canUseMoreSkills = (MySkillUsedCount < tact_skill or tact_skill==SKILL_ALWAYS or (BerserkMode==1 and Berserk_SkillAlways==1))
		for i,v in ipairs(SkillList) do
			local skilltype=v[1]
			if v[2]~=0 then
				if IsInAttackSight(MyID,MyEnemy,v[2],v[3])==true then
					if (skilltype == MOB_ATK and UseHomunSSkillChase==1 and AutoMobMode~=0 and canUseMoreSkills) then
						local mobskill_level=skill_level
						if AoEFixedLevel == 1 then
							mobskill_level=v[3]
						end
						local mobmode=0
						if AutoMobMode==2 then
							mobmode=1
						end
						local effLvl = ScaleSkillLevelBySP(v[2], math_min(v[3],mobskill_level), skilltype)
						local mobskillcount=GetMobCount(v[2],effLvl,MyEnemy,mobmode)
						if (mobskillcount >= effMobCount or tact_skillclass == CLASS_MOB) then
							if (availsp >= GetSkillInfo(v[2],3,effLvl)) then
								if (skilltouse[1] < 2) then
									skilltouse=v
								end
							end
						end
					elseif (skilltype == DEBUFF_ATK and ChaseDebuffUsed==0) then
						if (tact_debuff*-1 == v[2] or (tact_debuff==-1 and BasicDebuffs[v[2]]~=nil)) then
							if (availsp-ReserveSP >= GetSkillInfo(v[2],3,math_min(v[3],skill_level))) then
								skilltouse=v
							end
						end
					elseif (skilltype==MAIN_ATK and canUseMoreSkills and (tact_skillclass < 1 or tact_skillclass==CLASS_MIN_OLD)) then
						local effLvl = ScaleSkillLevelBySP(v[2], math_min(v[3],skill_level), skilltype)
						if (availsp-ReserveSP >= GetSkillInfo(v[2],3,effLvl)) then
							skilltouse=v
						end
					elseif (skilltype==S_ATK and UseHomunSSkillChase==1 and canUseMoreSkills and (tact_skillclass==CLASS_S or tact_skillclass==CLASS_BOTH or tact_skillclass==CLASS_MIN_S or ((tact_skillclass==CLASS_COMBO_1 or tact_skillclass==CLASS_COMBO_2) and v[2]==MH_SONIC_CLAW))) then
						local effLvl = ScaleSkillLevelBySP(v[2], math_min(v[3],skill_level), skilltype)
						if (availsp-ReserveSP >= GetSkillInfo(v[2],3,effLvl)) then
							skilltouse=v
						end
					elseif (skilltype==COMBO_ATK and UseHomunSSkillChase==1 and (AutoComboMode==2 or (AutoComboMode==1 and (tact_skillclass == CLASS_COMBO_1 or tact_skillclass==CLASS_COMBO_2)) or Berserk_ComboAlways==1) and canUseMoreSkills and (v[2] == MH_SILVERVEIN_RUSH or tact_skillclass~=CLASS_COMBO_1)) then
						local effLvl = ScaleSkillLevelBySP(v[2], math_min(v[3],skill_level), skilltype)
						if (availsp-ReserveSP >= GetSkillInfo(v[2],3,effLvl)) then
							skilltouse=v
						end
					elseif (skilltype==GRAPPLE_ATK and UseHomunSSkillChase==1 and (AutoComboMode==2 or (AutoComboMode==1 and tact_skillclass > 5) or Berserk_ComboAlways==1) and canUseMoreSkills and (v[2] == MH_TINDER_BREAKER or (v[2]==MH_CBC and tact_skillclass~=CLASS_GRAPPLE) or tact_skillclass==CLASS_GRAPPLE_2)) then
						local effLvl = ScaleSkillLevelBySP(v[2], math_min(v[3],skill_level), skilltype)
						if (availsp-ReserveSP >= GetSkillInfo(v[2],3,effLvl)) then
							skilltouse=v
						end
					elseif (skilltype==MINION_ATK and UseHomunSSkillChase==1 and canUseMoreSkills and (tact_skillclass==CLASS_MINION or tact_skillclass==CLASS_MIN_OLD or tact_skillclass==CLASS_MIN_S)) then
						local effLvl = ScaleSkillLevelBySP(v[2], math_min(v[3],skill_level), skilltype)
						if (availsp-ReserveSP >= GetSkillInfo(v[2],3,effLvl)) then
							skilltouse=v
						end
					end
				end
			end
		end
		if skilltouse[2]~=0 then
			TraceAI("Usando habilidade durante perseguição: "..skilltouse[2])
			local slvl=skilltouse[3]
			if skill_level~=11 and (AoEFixedLevel ~= 1 or skilltouse[1]~=MOB_ATK) then
				slvl=skill_level
			end
			slvl = ScaleSkillLevelBySP(skilltouse[2], slvl, skilltouse[1])
			DoSkill(skilltouse[2],slvl,MyEnemy)
			if skilltouse[1] == DEBUFF_ATK then
				ChaseDebuffUsed=1
			end
			MySkillUsedCount=MySkillUsedCount+1
		end
	else
		TraceAI("Fora de alcance e sem habilidade de perseguição disponível")
	end
	if (GetTact(TACT_CHASE,MyEnemy)~=1) then
		local alt = 0
		if (ChaseGiveUpCount >= 4 and MyPosX[1] == MyPosX[3] and MyPosY[1]==MyPosY[3]) then
			alt=math_random(2)
			TraceAI("Usando movimento alternativo "..alt)
		end
		local ex,ey=GetV(V_POSITION,MyEnemy)
		local x,y
		if MyStates[1]==CHASE_ST and MyStates[2]==ATTACK_ST and MyStates[3]==CHASE_ST and MyEnemy==MyEnemies[2] and IsPlayer(MyEnemy)~=1 and EnemyPosX[3]==ex and EnemyPosY[3]==ey then
			local mx,my=GetV(V_POSITION,MyID)
			x,y=AdjustOpp(mx,my,ex,ey)
			Unreachable[MyEnemy]=1
			if AureumOnUnreachable ~= nil then AureumOnUnreachable(MyEnemy) end
			TraceAI("CHASE_ST: Loop ataque/perseguição detectado com alvo imóvel; aplicando AdjustOpp e reduzindo prioridade.")
		elseif SmartObstacleAvoid == 1 and ChaseGiveUpCount >= 2 and ChaseGiveUpCount <= ChaseGiveUp and MyPosX[1] == MyPosX[3] and MyPosY[1] == MyPosY[3] and AdjustCW ~= nil and AdjustCCW ~= nil then
			local mx,my=GetV(V_POSITION,MyID)
			if modulo(ChaseGiveUpCount, 2) == 0 then
				x,y = AdjustCW(mx,my,ex,ey)
			else
				x,y = AdjustCCW(mx,my,ex,ey)
			end
			TraceAI("SmartObstacleAvoid: desviando lateralmente de obstáculo para ("..x..","..y..")")
		elseif EnemyPosX[3]~=0 and EnemyPosY[3]~=0 and (ex~=EnemyPosX[3] or ey~=EnemyPosY[3]) and MyEnemy==MyEnemies[3] and alt==0 then
			local dx,dy = ex-EnemyPosX[3],ey-EnemyPosY[3]
			local r=AttackRange(MyID,MySkill,MySkillLevel)
			x,y = Closest(MyID,ex+dx,ey+dy,r,alt)
			x,y = AdjustStandPoint(x,y,ex,ey,r,alt)
		else
			x,y = GetStandPoint(MyID,MyEnemy,MySkill,MySkillLevel,alt)
			if x==-1 or y==-1 then
				if AttackRange(MyID,MySkill,MySkillLevel) < 2 or alt > 0 then
					MyState = IDLE_ST
					Unreachable[MyEnemy]=1
					if AureumOnUnreachable ~= nil then AureumOnUnreachable(MyEnemy) end
					MyEnemy = 0
					ResetEnemyPos()
					MyDestX, MyDestY = 0,0
					TraceAI ("CHASE_ST -> IDLE_ST : Todas as células ao redor do alvo estão ocupadas.")
					ChaseGiveUpCount=0
					if (FastChangeCount < FastChangeLimit and FastChange_C2I == 1) then
						FastChangeCount = FastChangeCount+1
						return OnIDLE_ST()
					end
					return
				else
					x,y = GetStandPoint(MyID,MyEnemy,MySkill,MySkillLevel,1)
					if x==-1 or y==-1 then
						MyState = IDLE_ST
						Unreachable[MyEnemy]=1
						if AureumOnUnreachable ~= nil then AureumOnUnreachable(MyEnemy) end
						MyEnemy = 0
						ResetEnemyPos()
						MyDestX, MyDestY = 0,0
						TraceAI ("CHASE_ST -> IDLE_ST : Não foi encontrada célula livre ao redor do alvo.")
						ChaseGiveUpCount=0
						if (FastChangeCount < FastChangeLimit and FastChange_C2I == 1) then
							FastChangeCount = FastChangeCount+1
							return OnIDLE_ST()
						end
						return
					end
				end
			end
		end
		local owner = GetV(V_OWNER,MyID)
		local distOwner = GetDistanceAPR(owner,x,y)
		if distOwner < GetMoveBounds() then
			if ((x~=MyDestX or y~=MyDestY) or myMotion~=MOTION_MOVE) then
				MyDestX, MyDestY=x,y
				Move (MyID,MyDestX,MyDestY)
				TraceAI ("CHASE_ST -> CHASE_ST : DESTCHANGED_IN "..MyDestX..","..MyDestY.." dist="..distOwner)
			else
				TraceAI("CHASE_ST -> CHASE_ST : Destino inalterado "..MyDestX..","..MyDestY.." dist="..distOwner)
			end
		else
			MyState = IDLE_ST
			Unreachable[MyEnemy]=1
			MyEnemy = 0
			ResetEnemyPos()
			MyDestX, MyDestY = 0,0
			TraceAI ("CHASE_ST -> IDLE_ST : Perseguir alvo excederia o limite de distância. dest="..x..","..y.." dist="..distOwner)
			ChaseGiveUpCount=0
			if (FastChangeCount < FastChangeLimit and FastChange_C2I == 1) then
				FastChangeCount = FastChangeCount+1
				return OnIDLE_ST()
			end
		end
	end
	return
end




function OnATTACK_ST ()
	local now = GetTick()
	local owner = GetV(V_OWNER,MyID)
	local enemyMotion = GetV(V_MOTION,MyEnemy)
	if (true == IsOutOfSight(MyID,MyEnemy)) then -- Primeiro verifica se o inimigo sumiu da tela.
		MyState = IDLE_ST
		MyEnemy = 0
		ResetEnemyPos()
		MySkillUsedCount = 0
		TraceAI ("ATTACK_ST -> IDLE_ST -- alvo desapareceu")
		return OnIDLE_ST()
	end
	if (MOTION_DEAD == enemyMotion) then   -- Inimigo morto: descarta alvo.
		MyState = IDLE_ST
		MyEnemy = 0
		ResetEnemyPos()
		MySkillUsedCount = 0
		TraceAI ("ATTACK_ST -> IDLE_ST -- inimigo morto")
		return OnIDLE_ST()
	end
	local mytarg=GetV(V_TARGET,MyID)
	if mytarg~=MyEnemy and MyStates[1]==ATTACK_ST then
		AttackGiveUpCount=AttackGiveUpCount+1
		-- Em @pk / Facções modo Agressivo (PVPmode==2, mundo aberto onde IsMonster==0), se o servidor
		-- rejeitar o ataque por 3 ciclos seguidos (mesma facção, @pk desligado ou cidade segura),
		-- pausa esse jogador por 15s e volta a atacar monstros/rivais reais.
		if PVPmode == 2 and IsPlayerActor(MyEnemy) == 1 and IsMonster(MyEnemy) ~= 1 and AttackGiveUpCount >= 3 and enemyMotion ~= MOTION_DAMAGE then
			local eTarg = GetV(V_TARGET, MyEnemy)
			local oTarg = GetV(V_TARGET, GetV(V_OWNER, MyID))
			if eTarg ~= MyID and IsFriend(eTarg) == 0 and oTarg ~= MyEnemy then
				PvpIgnoreUntil[MyEnemy] = now + 15000
				Targets[MyEnemy] = nil
				PvpRejectedStreak = PvpRejectedStreak + 1
				if PvpRejectedStreak >= 3 then
					PvpMapPauseUntil = now + 15000
				end
				TraceAI("PVP Facções: jogador "..MyEnemy.." não atacável (mesma facção/zona segura) — pausando alvo por 15s")
				MyState = IDLE_ST
				MyEnemy = 0
				ResetEnemyPos()
				MySkillUsedCount = 0
				AttackGiveUpCount = 0
				return OnIDLE_ST()
			end
		end
		if AttackGiveUpCount > 4 then
			local tx,ty=GetV(V_POSITION,MyEnemy)
			local x,y=GetV(V_POSITION,MyID)
			if AttackGiveUpCount < 7 then
				Move(MyID,tx,ty)
				TraceAI("ATTACK_ST: Sem confirmar ataque após 5 ciclos - movendo para a célula do monstro")
			elseif AttackGiveUpCount < AttackGiveUp then
				local nx,ny=AdjustOpp(x,y,tx,ty)
				Move(MyID,nx,ny)
				TraceAI("ATTACK_ST: Sem confirmar ataque - movendo para o lado oposto "..nx..","..ny)
			elseif AttackGiveUpCount > AttackGiveUp and MyEnemies[AttackGiveUp]==MyEnemy and MyStates[AttackGiveUp]==ATTACK_ST then
				MyState = IDLE_ST
				Unreachable[MyEnemy]=1
				MyEnemy = 0
				ResetEnemyPos()
				MySkillUsedCount = 0
				TraceAI("ATTACK_ST -> IDLE_ST - Impossível atingir alvo após reposicionamento; marcando como inalcançável")
				return OnIDLE_ST()
			end
		end
	else -- Ataque realizado com sucesso
		if PVPmode ~= nil and PVPmode >= 1 and IsPlayerActor(MyEnemy) == 1 then
			PvpRejectedStreak = 0
		end
		if enemyMotion==MOTION_DAMAGE then
			local t=1
			for k,v in pairs(Actors) do
				if k~=MyID then
					if GetV(V_TARGET,k)==MyEnemy then
						t=0
						break
					end
				end
			end
			if t==1 then
				AttackTimeout=now+AttackTimeLimit
				TraceAI("AttackTimeout reiniciado - ataque confirmado")
			end
		end
	end
	if (AttackTimeout < now and AttackTimeLimit > 0) then -- Tempo limite de ataque atingido.
		MyState = FOLLOW_ST
		Unreachable[MyEnemy]=1
		MyEnemy = 0
		ResetEnemyPos()
		MySkillUsedCount = 0
		TraceAI ("ATTACK_ST -> FOLLOW_ST -- tempo limite de ataque atingido (possível posbug); retornando ao dono")
		return OnFOLLOW_ST()
	end

	local aggro = GetAggroCount()
	if(aggro > UseBerserkMobbed and UseBerserkMobbed > 0)then
		BerserkMode=1
	end
	DoAutoBuffs(2)
	local skill,level
	if UseSkillOnly==1 then
		skill,level=GetAtkSkill(MyID)
	elseif MySkill~=0 then
		skill,level=MySkill,MySkillLevel
	else
		skill,level=nil,nil
	end
	if (false == IsInAttackSight(MyID,MyEnemy,skill,level)) then  -- Verifica se ainda está ao alcance; se não, volta a perseguir
		ResetCounters()
		MyState=CHASE_ST
		TraceAI ("ATTACK_ST -> CHASE_ST  : ENEMY_OUTATTACKSIGHT_IN MyEnemy: "..MyEnemy.." distância: "..GetDistanceA(MyID,MyEnemy))
		if (FastChangeCount < FastChangeLimit and FastChange_A2C == 1) then
			FastChangeCount = FastChangeCount+1
			return OnCHASE_ST()
		end
		return
	end
	if (MyAttackStanceX==0) then
		local x,y=GetV(V_POSITION,MyID)
		MyAttackStanceX,MyAttackStanceY=x,y
		if LogEnable["AAI_DANCE"]==1 then
			logappend("AAI_DANCE","Posição de combate definida em "..MyDestX..","..MyDestY.." pos. atual: "..x..","..y)
		end
	end
	if (UseAutoPushback > 0) then
		if DoAutoPushback(MyID) == nil then
			return
		end
	end
	OnAttackStart()
	local tact_skill,tact_debuff,tact_sp,tact_skillclass=GetTact(TACT_SKILL,MyEnemy),GetTact(TACT_DEBUFF,MyEnemy),GetTact(TACT_SP,MyEnemy),GetTact(TACT_SKILLCLASS,MyEnemy)
	local skill_level
	local isHomun = IsHomun(MyID)
	local myHomunType = 0
	if isHomun == 1 then
		myHomunType = GetV(V_HOMUNTYPE,MyID)
	end

	-- Rotina de sniping (ataque à distância)
	if (isHomun==1 and SuperPassive~=1 and BerserkMode==0 and (now >= AutoSkillTimeout) and aggro <= AutoMobCount and GetTact(TACT_SNIPE,MyEnemy)==SNIPE_OK and (ShouldStandby == 0 or StickyStandby ==0)) then
		local target=SelectEnemy(GetEnemyList(MyID,2)) -- Já valida alcance da skill para escolher alvo ao alcance
		if target ~=0 then
			local snipeskill,snipelevel=0,0
			local snipe_tact_skillclass=GetTact(TACT_SKILLCLASS,target)
			if snipe_tact_skillclass == CLASS_MINION then
				snipeskill,snipelevel=GetMinionSkill(MyID)
			end
			if snipeskill==0 and (snipe_tact_skillclass == CLASS_S or snipe_tact_skillclass == CLASS_BOTH or snipe_tact_skillclass == CLASS_MIN_S) then
				snipeskill,snipelevel=GetSAtkSkill(MyID)
			end
			if snipeskill==0 and (snipe_tact_skillclass == CLASS_OLD or snipe_tact_skillclass == CLASS_BOTH or snipe_tact_skillclass == CLASS_MIN_OLD) then
				snipeskill,snipelevel=GetAtkSkill(MyID)
			end
			if snipeskill ~=0 then
				local slevel = GetTact(TACT_SKILL,target)
				if slevel < 0 then
					slevel=-1*slevel
					if slevel > snipelevel then
						slevel = snipelevel
					end
					if ((GetV(V_SP,MyID)-ReserveSP >= GetTact(TACT_SP,target)+GetSkillInfo(snipeskill,3,slevel))) then
						TraceAI("Ataque snipe em "..target.." "..snipeskill.." "..slevel)
						DoSkill(snipeskill,slevel,target)
					end
				end
			end
		end
	end


	-- Início da rotina de seleção de habilidade
	local skilltouse = {-1,0,0}
	-- Primeiro dígito (1): -1 = sem skill, 0 alvo único, 2 debuff, 3 área/mob
	-- Segundo dígito (2): ID da skill
	-- Terceiro dígito (3): nível da skill

	-- Reaplicação periódica automática de debuffs (ex: Cinzas Vulcânicas em MVPs longos)
	if ReapplyAttackDebuff == 1 and AttackDebuffUsed >= AttackDebuffLimit and AttackDebuffLastTime > 0 then
		if AttackDebuffLastEnemy ~= MyEnemy then
			AttackDebuffUsed = 0
			AttackDebuffLastTime = 0
		else
			local reapplyWait = AttackDebuffReapplyDelay
			if reapplyWait <= 0 and AttackDebuffLastSkill ~= 0 then
				reapplyWait = GetSkillInfo(AttackDebuffLastSkill,8,AttackDebuffLastLevel)
				if reapplyWait == nil or reapplyWait <= 0 then
					reapplyWait = 15000
				end
			end
			if reapplyWait > 0 and (now - AttackDebuffLastTime) >= reapplyWait then
				AttackDebuffUsed = 0
				TraceAI("Reaplicação periódica de debuff liberada contra alvo "..MyEnemy)
			end
		end
	end

	local usedAureumSpecial = 0
	if (MySkill==0 and UseAttackSkill == 1 and now >= AutoSkillTimeout) then
		usedAureumSpecial = TryAureumSpecialSkill(MyID, MyEnemy)
	end
	if (usedAureumSpecial == 0 and MySkill==0 and UseAttackSkill == 1 and now >= AutoSkillTimeout) then
		if (tact_skill < 0) then		-- Valor negativo de TACT_SKILL -> 1 conjuração da skill
			skill_level=tact_skill*-1	-- com nível igual ao valor absoluto
			tact_skill=1				-- do campo TACT_SKILL.
		else
			skill_level=11
		end
		local SkillList=GetTargetedSkills(MyID)
		TraceAI("Iniciando rotina automática de habilidades")
		local availsp = GetV(V_SP,MyID)
		if BerserkMode~=1 or Berserk_IgnoreMinSP ~=1 then
			availsp = availsp - tact_sp
		end
		local effMobCount = AutoMobCount
		if DynamicBossMode == 1 and BossPresent == 1 and BossAutoMobCount > 0 then
			effMobCount = math_min(effMobCount, BossAutoMobCount)
		end
		local canUseMoreSkills = (MySkillUsedCount < tact_skill or tact_skill==SKILL_ALWAYS or (BerserkMode==1 and Berserk_SkillAlways==1))
		for i,v in ipairs(SkillList) do
			local skilltype=v[1]
			if v[2]~=0 then
				if IsInAttackSight(MyID,MyEnemy,v[2],v[3])==true then
					if (skilltype == MOB_ATK and UseHomunSSkillAttack==1 and AutoMobMode~=0 and canUseMoreSkills) then
						local mobskill_level=skill_level
						if AoEFixedLevel == 1 then
							mobskill_level=v[3]
						end
						local mobmode=0
						if AutoMobMode==2 then
							mobmode=1
						end
						local effLvl = ScaleSkillLevelBySP(v[2], math_min(v[3],mobskill_level), skilltype)
						local mobskillcount=GetMobCount(v[2],effLvl,MyEnemy,mobmode)
						if (mobskillcount >= effMobCount or tact_skillclass == CLASS_MOB) then
							if (availsp >= GetSkillInfo(v[2],3,effLvl)) then
								if (skilltouse[1] < 2) then
									skilltouse=v
								end
							end
						end
					elseif (skilltype == DEBUFF_ATK and AttackDebuffUsed < AttackDebuffLimit and (IsFriendOrSelf(GetV(V_TARGET,MyEnemy))==1 or AttackDebuffWhenAttacked~=1)) then
						if (tact_debuff == v[2] or (tact_debuff==1 and BasicDebuffs[v[2]]~=nil)) then
							if (availsp-ReserveSP >= GetSkillInfo(v[2],3,math_min(v[3],skill_level))) then
								skilltouse=v
							end
						end
					elseif (skilltype==MAIN_ATK and canUseMoreSkills and (tact_skillclass < 1 or tact_skillclass==CLASS_MIN_OLD)) then
						local effLvl = ScaleSkillLevelBySP(v[2], math_min(v[3],skill_level), skilltype)
						if (availsp-ReserveSP >= GetSkillInfo(v[2],3,effLvl)) then
							skilltouse=v
						end
					elseif (skilltype==S_ATK and UseHomunSSkillAttack==1 and canUseMoreSkills and (tact_skillclass==CLASS_S or tact_skillclass==CLASS_BOTH or tact_skillclass==CLASS_MIN_S or ((tact_skillclass==CLASS_COMBO_1 or tact_skillclass==CLASS_COMBO_2) and v[2]==MH_SONIC_CLAW))) then
						local effLvl = ScaleSkillLevelBySP(v[2], math_min(v[3],skill_level), skilltype)
						if (availsp-ReserveSP >= GetSkillInfo(v[2],3,effLvl)) then
							skilltouse=v
						end
					elseif (skilltype==COMBO_ATK and UseHomunSSkillAttack==1 and (AutoComboMode==2 or (AutoComboMode==1 and (tact_skillclass == CLASS_COMBO_1 or tact_skillclass==CLASS_COMBO_2)) or Berserk_ComboAlways==1) and canUseMoreSkills and (v[2] == MH_SILVERVEIN_RUSH or tact_skillclass~=CLASS_COMBO_1)) then
						local effLvl = ScaleSkillLevelBySP(v[2], math_min(v[3],skill_level), skilltype)
						if (availsp-ReserveSP >= GetSkillInfo(v[2],3,effLvl)) then
							skilltouse=v
						end
					elseif (skilltype==GRAPPLE_ATK and UseHomunSSkillAttack==1 and (AutoComboMode==2 or (AutoComboMode==1 and tact_skillclass > 5) or Berserk_ComboAlways==1) and canUseMoreSkills and (v[2] == MH_TINDER_BREAKER or (v[2]==MH_CBC and tact_skillclass~=CLASS_GRAPPLE) or tact_skillclass==CLASS_GRAPPLE_2)) then
						local effLvl = ScaleSkillLevelBySP(v[2], math_min(v[3],skill_level), skilltype)
						if (availsp-ReserveSP >= GetSkillInfo(v[2],3,effLvl)) then
							skilltouse=v
						end
					elseif (skilltype==MINION_ATK and UseHomunSSkillAttack==1 and canUseMoreSkills and (tact_skillclass==CLASS_MINION or tact_skillclass==CLASS_MIN_OLD or tact_skillclass==CLASS_MIN_S)) then
						local effLvl = ScaleSkillLevelBySP(v[2], math_min(v[3],skill_level), skilltype)
						if (availsp-ReserveSP >= GetSkillInfo(v[2],3,effLvl)) then
							skilltouse=v
						end
					end
				end
			end
		end
	end
	-- Finaliza a seleção da habilidade
	if skilltouse[1]~= -1 then
		MySkill=skilltouse[2]
		if (isHomun==1 and skill_level~=11 and (skilltouse[1]~=MOB_ATK or AoEFixedLevel ~= 1)) then
			MySkillLevel=skill_level -- Apenas homúnculos podem conjurar níveis abaixo do máximo
		else
			MySkillLevel=skilltouse[3]
		end
		MySkillLevel = ScaleSkillLevelBySP(MySkill, MySkillLevel, skilltouse[1])
		if (skilltouse[1] == DEBUFF_ATK) then
			AttackDebuffUsed=AttackDebuffUsed+1
			AttackDebuffLastTime=now
			AttackDebuffLastSkill=MySkill
			AttackDebuffLastLevel=MySkillLevel
			AttackDebuffLastEnemy=MyEnemy
		else
			MySkillUsedCount=MySkillUsedCount+1
		end
	end

	-- Executa ataque normal e/ou habilidade selecionada
	-- Não dispara Attack() após usedAureumSpecial==1 na mesma tick para evitar cancelar o pacote da skill no cliente RO
	if (UseSkillOnly ~= 1 and usedAureumSpecial ~= 1 and not (AureumIsMerc(MyID) == 1 and AureumSpiritType == 3)) then
		Attack (MyID,MyEnemy)
		TraceAI("Ataque normal contra: "..MyEnemy)
		if myHomunType == ELEANOR and ((EleanorDoNotSwitchMode==1 and EleanorMode==-1) or EleanorMode==1) then
			MySpheres = math_max(math_min(10,MySpheres+1/SphereTrackFactor),0)
			UpdateTimeoutFile()
		end
	end
	if (MySkill ~=0) then
		TraceAI("Ataque com habilidade: "..MySkill.." alvo: "..MyEnemy.." nível: "..MySkillLevel)
		local SkillTarget=MyEnemy
		local SkillTargetX,SkillTargetY=nil,nil
		if (MySkill==MA_SHARPSHOOTING and AoEMaximizeTargets==1) then
			local target,hitcount=GetBestFASTarget(MyID)
			TraceAI(target.." - "..hitcount)
			if hitcount > 0 and target~=-1 then
				SkillTarget=target
			elseif hitcount== 0 then
				MySkill=0
			end
			TraceAI("Ataque com habilidade: "..MySkill.." (FAS) alvo: "..SkillTarget.." inimigo: "..MyEnemy)
		elseif (MySkill==ML_BRANDISH and AoEMaximizeTargets==1) then
			local target=GetBestBrandishTarget(MyID)
			if target~=-1 then
				SkillTarget=target
			end
			TraceAI("Ataque com habilidade: "..MySkill.." (brandish) alvo: "..SkillTarget.." inimigo: "..MyEnemy)
		elseif (MySkill==MH_HEILIGE_STANGE or MySkill==MS_BOWLINGBASH) and AoEMaximizeTargets==1 then
			local target=GetBestAoETarget(MyID,MySkill,MySkillLevel)
			if target~=-1 then
				SkillTarget=target
			end
			TraceAI("Ataque com habilidade: "..MySkill.." (Alvo AoE) alvo: "..SkillTarget.." inimigo: "..MyEnemy)
		elseif ((MySkill==MH_XENO_SLASHER or MySkill==MH_LAVA_SLIDE or MySkill==MA_SHOWER or MySkill==MH_POISON_MIST) and AoEMaximizeTargets==1) or (MySkill==MH_VOLCANIC_ASH and AshMaximizeTargets==1) then
			local targx,targy=GetBestAoECoord(MyID,MySkill,MySkillLevel)
			if targx~=-1 then
				SkillTargetX,SkillTargetY=targx,targy
			end
			TraceAI("Ataque com habilidade: "..MySkill.." (Coordenada AoE) alvo: "..SkillTarget.." inimigo: "..MyEnemy)
		end
		if MySkill ~=0 then
			if myHomunType == ELEANOR then
				MySpheres = math_max(math_min(10,MySpheres+1/SphereTrackFactor),0)
				UpdateTimeoutFile()
			end
			DoSkill(MySkill,MySkillLevel,SkillTarget,-1,SkillTargetX,SkillTargetY)
		end
	end
	if ((UseSkillOnly ~= 1 and UseDanceAttack==1 and GetV(V_SP,MyID) >= DanceMinSP) or (BerserkMode==1 and Berserk_Dance==1) or (panicmode==1 and Panic_UseDanceAttack==1 and HPPercent(MyID) > FleeHP)) and (isHomun==1 and MySkill==0) and GetDistanceRect(MyEnemy,owner) < 13 then
		local nx,ny=GetDanceCell(MyAttackStanceX,MyAttackStanceY,MyEnemy)
		if GetDistanceAPR(owner,nx,ny) >= GetMoveBounds() then
			if LogEnable["AAI_DANCE"]==1 then
				logappend("AAI_DANCE","Dance attack cancelado: próximo demais do limite de movimento "..GetDistanceAPR(owner,nx,ny).." "..GetMoveBounds())
			end
		else
			if LogEnable["AAI_DANCE"]==1 then
				logappend("AAI_DANCE","Dance attack entre "..MyAttackStanceX..","..MyAttackStanceY.." e "..nx..","..ny)
			end
			Move(MyID,nx,ny)
			Attack(MyID,MyEnemy)
			Move(MyID,MyAttackStanceX,MyAttackStanceY)
		end
	end
	MySkill = 0
	MySkillLevel=0
end


-------------------
-- ROTINAS DE TANK --
-------------------

function	OnTANKCHASE_ST ()
	local skill,level
	if (UseSkillOnly==1) then
		skill,level=GetAtkSkill(MyID)
	elseif (UseSkillOnly==-1) then
		skill,level=GetAtkSkill(MyID)
		if (GetV(V_SP,MyID)-GetTact(TACT_SP,MyEnemy) < GetSkillInfo(skill,3,level)) then
			skill,level=nil,nil
		end
	else
		skill,level=nil,nil
	end
	TraceAI ("OnTANKCHASE_ST")
	if (true == IsOutOfSight(MyID,MyEnemy) or (ChaseGiveUpCount > ChaseGiveUp and GetV(V_MOTION,MyID)~=MOTION_MOVE)) then	-- Inimigo fora de visão
		if (ChaseGiveUpCount>ChaseGiveUp) then
			Unreachable[MyEnemy]=1
		end

		MyState = IDLE_ST
		MyEnemy = 0
		ResetEnemyPos()
		MyDestX, MyDestY = 0,0
		TraceAI ("TANKCHASE_ST -> IDLE_ST : ENEMY_OUTSIGHT_IN")
		ChaseGiveUpCount=0

		return
	end
	if (true == IsInAttackSight(MyID,MyEnemy)) then  -- Inimigo ao alcance de ataque
		ChaseGiveUpCount=0
		if(IsNotKS(MyID,MyEnemy)==1) then
			MyState = TANK_ST
			MySkillUsedCount=0
			TraceAI ("TANKCHASE_ST -> TANK_ST : ENEMY_INATTACKSIGHT_IN")
			return OnTANK_ST()
		else
			MyState = IDLE_ST
			MyEnemy = 0
			ResetEnemyPos()
			MyDestX, MyDestY = 0,0
			TraceAI ("TANKCHASE_ST -> IDLE_ST : Inimigo já possui dono (KS)")
		end

		return
	end
	TraceAI("Perseguição tank: verificando skill ao perseguir")
	if UseSkillOnly == -1 and (GetTick() >= AutoSkillTimeout) then
		local dist=GetDistanceA(MyID,MyEnemy)
		local tact_debuff,tact_skill,tact_sp,tact_skillclass=GetTact(TACT_DEBUFF,MyEnemy),GetTact(TACT_SKILL,MyEnemy),GetTact(TACT_SP,MyEnemy),GetTact(TACT_SKILLCLASS,MyEnemy)
		local skilltouse={-1,0,0}
		local SkillList=GetTargetedSkills(MyID)
		TraceAI("Iniciando rotina de skill durante perseguição tank")
		local skill_level
		if (tact_skill < 0) then		-- Valor negativo de TACT_SKILL -> 1 conjuração da skill
			skill_level=tact_skill*-1	-- com nível igual ao valor absoluto
			tact_skill=1			-- do campo TACT_SKILL.
		else
			skill_level=11
		end
		local curSP = GetV(V_SP,MyID)
		for i,v in ipairs(SkillList) do
			local skilltype=v[1]
			if v[2]~=0 then
				local effLvl = math_min(v[3],skill_level)
				if (curSP >= tact_sp+GetSkillInfo(v[2],3,effLvl) and GetSkillInfo(v[2],2,effLvl) >= dist) then
					if (skilltype == MOB_ATK and (MySkillUsedCount < tact_skill or tact_skill==SKILL_ALWAYS or (BerserkMode==1 and Berserk_SkillAlways==1))) then
						if (tact_skillclass == CLASS_MOB) then
							if (skilltouse[1] < 2) then
								skilltouse=v
							end
						end
					elseif (skilltype == DEBUFF_ATK and ChaseDebuffUsed==0) then
						if (tact_debuff*-1 == v[2] or (tact_debuff==-1 and BasicDebuffs[v[2]]~=nil)) then
							skilltouse=v
						end
					elseif (skilltype==MAIN_ATK and (MySkillUsedCount < tact_skill or tact_skill==SKILL_ALWAYS or (BerserkMode==1 and Berserk_SkillAlways==1)) and tact_skillclass~=CLASS_S) then
						skilltouse=v
					elseif (skilltype==S_ATK and UseHomunSSkillChase==1 and (MySkillUsedCount < tact_skill or tact_skill==SKILL_ALWAYS or (BerserkMode==1 and Berserk_SkillAlways==1)) and tact_skillclass~=CLASS_OLD) then
						skilltouse=v
					end
				end
			end
		end
		if skilltouse[2]~=0 then
			TraceAI("Usando habilidade durante perseguição tank: "..skilltouse[2])
			local slvl=skilltouse[3]
			if skill_level~=11 then
				slvl=skill_level
			end
			DoSkill(skilltouse[2],slvl,MyEnemy,-1)
			if skilltouse[1] == DEBUFF_ATK then
				ChaseDebuffUsed=1
			end
			MySkillUsedCount=MySkillUsedCount+1
		end
	else
		TraceAI("Fora de alcance e sem habilidade de perseguição disponível")
	end
	ChaseGiveUpCount=ChaseGiveUpCount+1
	MyDestX, MyDestY = GetStandPoint(MyID,MyEnemy,MySkill,MySkillLevel,0)
	if MyDestX==-1 or MyDestY==-1 then
		Unreachable[MyEnemy]=1
		MyState = IDLE_ST
		MyEnemy = 0
		ResetEnemyPos()
		MyDestX, MyDestY = 0,0
		TraceAI ("TANKCHASE_ST -> IDLE_ST : Alvo cercado sem célula livre; descartado")
		ChaseGiveUpCount=0
		return
	end
	if (GetTact(TACT_CHASE,MyEnemy)~=1) then
		Move (MyID,MyDestX,MyDestY)
		TraceAI ("TANKCHASE_ST -> TANKCHASE_ST : DESTCHANGED_IN"..MyDestX.." "..MyDestY)
	end
	return
end

function OnTANK_ST()
	if (GetV(V_MOTION,MyEnemy)==MOTION_DEAD or IsOutOfSight(MyID,MyEnemy)) then
		MyState=IDLE_ST
		TraceAI("TANK_ST -> IDLE_ST - Alvo morto ou fora de visão")
		return
	end
	local enemyTarget = GetV(V_TARGET,MyEnemy)
	if (enemyTarget~=MyID and (TankHitTimeout + 2500) < GetTick()) then
		if (IsInAttackSight(MyID,MyEnemy)==true) then
			Attack(MyID,MyEnemy)
			TankHitTimeout = GetTick()
		else
			MyState=TANKCHASE_ST
			TraceAI("TANK_ST -> TANKCHASE_ST - Alvo fora de alcance")
		end
		return
	end
	if enemyTarget==MyID then
		TraceAI("TANK_ST -> IDLE_ST - Alvo tankado com sucesso")
		MyState=IDLE_ST
	end
end

--------------------
--- ROTINA DE DESCANSO ---
--------------------
function	OnREST_ST ()
	TraceAI("OnREST_ST")
	if (DoIdleTasks()==nil) then
		return
	end
	if SuperPassive~=1 then
		local	object = SelectEnemy(GetFriendTargets())
		if (object ~= 0) then		-- Verifica monstros atacando o dono
			MyState = CHASE_ST
			MyEnemy = object
			TraceAI ("REST_ST -> CHASE_ST : MYOWNER_ATTACKED_IN")
			return
		end
		object = SelectEnemy(GetEnemyList(MyID,0))
		if (object ~= 0) then
			MyState = CHASE_ST
			MyEnemy = object
			TraceAI ("REST_ST -> CHASE_ST : ATTACKED_IN")
			return
		end
	end

	-- Se não houver ameaças, retorna ao ponto de descanso

	local owner = GetV(V_OWNER,MyID)
	local x,y=GetV(V_POSITION,MyID)
	local ox,oy=GetV(V_POSITION,owner)
	local xoff=x-ox
	local yoff=y-oy
	TraceAI(xoff.." "..ox.." "..x)
	if (GetV(V_MOTION,owner)~=MOTION_SIT) then
		MyState=IDLE_ST
		TraceAI("REST_ST -> IDLE_ST: Dono levantou")
	elseif (xoff~=RestXOff or yoff~=RestYOff) then
		MyDestX=ox+RestXOff
		MyDestY=oy+RestYOff
		TraceAI("REST_ST -> REST_ST: movendo de "..formatpos(x,y).." para "..formatpos(MyDestX,MyDestY))
		Move(MyID,MyDestX,MyDestY)
	else
		TraceAI("REST_ST -> REST_ST: No ponto de descanso")
	end
end

-----------------------------
--- Rotinas de animação de amizade ---
-----------------------------
function	OnFRIEND_CIRCLE_ST()
	local x,y = GetV(V_POSITION,MyID)
	local dist = GetDistance(x,y,NewFriendX,NewFriendY)
	TraceAI("OnFRIEND_CIRCLE_ST"..x..","..y.." "..dist)
	if FriendCircleIter == 0 then
		if dist > 2 then
			Move(MyID,NewFriendX,NewFriendY)
			FriendCircleTimeout=FriendCircleTimeout+1
			if FriendCircleTimeout > 16 then
				MyState=IDLE_ST
				TraceAI("Cancelando círculo de amizade: tempo esgotado")
			end
			return
		else
			FriendCircleIter=1
		end
	end
	if FriendCircleIter ==1 then
		if x==NewFriendX and y==NewFriendY-2 then
			FriendCircleIter=2
			FriendCircleTimeout=0
		else
			Move(MyID,NewFriendX,NewFriendY-2)
			FriendCircleTimeout=FriendCircleTimeout+1
			if FriendCircleTimeout>4 then
				FriendCircleIter=2
				FriendCircleTimeout=0
				TraceAI("Desistindo do passo do círculo 1")
			end
			return
		end
	end
	if FriendCircleIter ==2 then
		if x==NewFriendX-2 and y==NewFriendY then
			FriendCircleIter=3
			FriendCircleTimeout=0
		else
			Move(MyID,NewFriendX-2,NewFriendY)
			FriendCircleTimeout=FriendCircleTimeout+1
			if FriendCircleTimeout>4 then
				FriendCircleIter=3
				FriendCircleTimeout=0
				TraceAI("Desistindo do passo do círculo 2")
			end
			return
		end
	end
	if FriendCircleIter ==3 then
		if x==NewFriendX and y==NewFriendY+2 then
			FriendCircleIter=4
			FriendCircleTimeout=0
		else
			Move(MyID,NewFriendX,NewFriendY+2)
			FriendCircleTimeout=FriendCircleTimeout+1
			if FriendCircleTimeout>4 then
				FriendCircleIter=4
				FriendCircleTimeout=0
				TraceAI("Desistindo do passo do círculo 3")
			end
			return
		end
	end
	if FriendCircleIter ==4 then
		if x==NewFriendX+2 and y==NewFriendY then
			FriendCircleIter=5
			FriendCircleTimeout=0
		else
			Move(MyID,NewFriendX+2,NewFriendY)
			FriendCircleTimeout=FriendCircleTimeout+1
			if FriendCircleTimeout>4 then
				FriendCircleIter=5
				FriendCircleTimeout=0
				TraceAI("Desistindo do passo do círculo 4")
			end
			return
		end
	end
	if FriendCircleIter == 5 then
		if x==NewFriendX and y==NewFriendY-2 then
			FriendCircleIter=0
			FriendCircleTimeout=0
			MyState=IDLE_ST
			TraceAI("Animação de amizade concluída")
			return
		else
			Move(MyID,NewFriendX,NewFriendY-2)
			FriendCircleTimeout=FriendCircleTimeout+1
			if FriendCircleTimeout>4 then
				FriendCircleIter=0
				FriendCircleTimeout=0
				MyState=IDLE_ST
				TraceAI("Desistindo do passo do círculo 5")
			end
			return
		end
	end
end

function	OnFRIEND_CROSS_ST()
	local x,y = GetV(V_POSITION,MyID)
	local dist = GetDistance(x,y,NewFriendX,NewFriendY)
	TraceAI("OnFRIEND_CROSS_ST"..x..","..y.." "..dist)
	if FriendCircleIter == 0 then
		if dist > 2 then
			Move(MyID,NewFriendX,NewFriendY)
			FriendCircleTimeout=FriendCircleTimeout+1
			if FriendCircleTimeout > 16 then
				MyState=IDLE_ST
				TraceAI("Cancelando cruz de amizade: tempo esgotado")
			end
			return
		else
			FriendCircleIter=1
		end
	end
	if FriendCircleIter ==1 then
		if x==NewFriendX-2 and y==NewFriendY then
			FriendCircleIter=2
			FriendCircleTimeout=0
		else
			Move(MyID,NewFriendX-2,NewFriendY)
			FriendCircleTimeout=FriendCircleTimeout+1
			if FriendCircleTimeout>4 then
				FriendCircleIter=2
				FriendCircleTimeout=0
				TraceAI("Desistindo do passo da cruz 1")
			end
			return
		end
	end
	if FriendCircleIter ==2 then
		if x==NewFriendX+2 and y==NewFriendY then
			FriendCircleIter=3
			FriendCircleTimeout=0
		else
			Move(MyID,NewFriendX+2,NewFriendY)
			FriendCircleTimeout=FriendCircleTimeout+1
			if FriendCircleTimeout>4 then
				FriendCircleIter=3
				FriendCircleTimeout=0
				TraceAI("Desistindo do passo da cruz 2")
			end
			return
		end
	end
	if FriendCircleIter ==3 then
		if x==NewFriendX-2 and y==NewFriendY then
			FriendCircleIter=4
			FriendCircleTimeout=0
		else
			Move(MyID,NewFriendX-2,NewFriendY)
			FriendCircleTimeout=FriendCircleTimeout+1
			if FriendCircleTimeout>4 then
				FriendCircleIter=4
				FriendCircleTimeout=0
				TraceAI("Desistindo do passo da cruz 3")
			end
			return
		end
	end
	if FriendCircleIter ==4 then
		if x==NewFriendX+2 and y==NewFriendY then
			FriendCircleIter=5
			FriendCircleTimeout=0
		else
			Move(MyID,NewFriendX+2,NewFriendY)
			FriendCircleTimeout=FriendCircleTimeout+1
			if FriendCircleTimeout>4 then
				FriendCircleIter=5
				FriendCircleTimeout=0
				TraceAI("Desistindo do passo da cruz 4")
			end
			return
		end
	end
	if FriendCircleIter == 5 then
		if x==NewFriendX-2 and y==NewFriendY then
			FriendCircleIter=0
			FriendCircleTimeout=0
			MyState=IDLE_ST
			TraceAI("Animação de amizade concluída")
			return
		else
			Move(MyID,NewFriendX-2,NewFriendY)
			FriendCircleTimeout=FriendCircleTimeout+1
			if FriendCircleTimeout>4 then
				FriendCircleIter=0
				FriendCircleTimeout=0
				MyState=IDLE_ST
				TraceAI("Desistindo do passo da cruz 5")
			end
			return
		end
	end
end

-------------------
-- Processamento dos estados de comando
-------------------

function	OnMOVE_CMD_ST ()

	TraceAI ("OnMOVE_CMD_ST")
	local owner = GetV(V_OWNER,MyID)
	if GetDistanceAPR(owner,MyMoveX,MyMoveY) > 15 then
		TraceAI("OnMOVE_CMD_ST -> IDLE_ST: Tentativa de mover para fora da tela")
		logappend("AAI_ERROR","Em MOVE_CMD_ST tentando mover para "..formatpos(MyMoveX,MyMoveY).." enquanto o dono está em "..formatpos(GetV(V_POSITION,owner)))
		MyState=IDLE_ST
		return OnIDLE_ST()
	end
	local x, y = GetV (V_POSITION,MyID)
	if (x == MyMoveX and y == MyMoveY) then
		StickyX,StickyY=0,0
		if (MoveSticky ~= 0) then
			if (ReturnToMoveHold==0) then
				ReturnToMoveHold = 1
				StickyX,StickyY=x,y
			else
				ReturnToMoveHold = 0
			end
		end
		TraceAI("OnMOVE_CMD_ST -> IDLE_ST: Chegou ao destino "..formatpos(x,y))
		MyState=IDLE_ST
		return OnIDLE_ST()
	elseif GetV(V_MOTION,MyID) == MOTION_STAND or MyDestX~=MyMoveX or MyDestY~=MyMoveY then
		MyDestX,MyDestY=MyMoveX,MyMoveY
		Move(MyID,MyDestX,MyDestY)
	end
end

function	OnMOVE_CMD_HOLD_ST ()

	TraceAI ("OnMOVE_CMD_HOLD_ST")
	MySkillUsedCount		= 0
	ChaseGiveUpCount		= 0
	AttackGiveUpCount		= 0
	ChaseDebuffUsed			= 0
	AttackDebuffUsed		= 0
	BypassKSProtect			= 0
	BerserkMode			= 0
	if (DoIdleTasks()==nil) then
		return
	end
	if (MoveStickyFight==1 and SuperPassive~=1 ) then
		local	object = SelectEnemy(GetFriendTargets())
		if (object ~= 0) then							-- Dono/amigo atacado
			MyState = CHASE_ST
			MyEnemy = object
			TraceAI ("MOVE_CMD_HOLD_ST -> CHASE_ST : MYOWNER_ATTACKED_IN")
			if (FastChangeCount < FastChangeLimit and FastChange_I2C ==1) then
				OnCHASE_ST()
			end
			return
		end
		object = SelectEnemy(GetEnemyList(MyID,0))
		if (object ~= 0) then							-- Inimigo detectado/atacando
			MyState = CHASE_ST
			MyEnemy = object
			TraceAI ("MOVE_CMD_HOLD_ST -> CHASE_ST : ATTACKED_IN")
			if (FastChangeCount < FastChangeLimit and FastChange_I2C ==1) then
				OnCHASE_ST()
			end
			return
		end
		object = SelectEnemy(GetEnemyList(MyID,-1))
		if (object ~= 0) then
			MyState = TANKCHASE_ST
			MyEnemy = object
			TraceAI ("MOVE_CMD_HOLD_ST -> TANKCHASE_ST")
			return
		end
	end
end


function OnSTOP_CMD_ST ()


end




function OnATTACK_OBJECT_CMD_ST ()



end


function OnATTACK_AREA_CMD_ST ()

	TraceAI ("OnATTACK_AREA_CMD_ST")

	local	object = SelectEnemy(GetFriendTargets())
	if (object == 0) then
		object = SelectEnemy(GetEnemyList(MyID,0))
	end

	if (object ~= 0) then							-- Dono/amigo atacado or ATTACKED_IN
		MyState = CHASE_ST
		MyEnemy = object
		return
	end

	local x , y = GetV (V_POSITION,MyID)
	if (x == MyDestX and y == MyDestY) then			-- Destino alcançado
		MyState = IDLE_ST
	end

end




function OnPATROL_CMD_ST ()

	TraceAI ("OnPATROL_CMD_ST")

	local	object = SelectEnemy(GetFriendTargets())
	if (object == 0) then
		object = SelectEnemy(GetEnemyList(MyID,0))
	end

	if (object ~= 0) then							-- Dono/amigo atacado or ATTACKED_IN
		MyState = CHASE_ST
		MyEnemy = object
		TraceAI ("PATROL_CMD_ST -> CHASE_ST : ATTACKED_IN")
		return
	end

	local x , y = GetV (V_POSITION,MyID)
	if (x == MyDestX and y == MyDestY) then			-- Destino alcançado
		MyDestX = MyPatrolX
		MyDestY = MyPatrolY
		MyPatrolX = x
		MyPatrolY = y
		Move (MyID,MyDestX,MyDestY)
	end

end


-----------------------------------------------------------------------
-- Estado legado HOLD_CMD do cliente RO (raramente enviado)
-- Mantém posição e ataca apenas inimigos ao alcance direto
----------------------------------------------------------------------

function OnHOLD_CMD_ST ()

	TraceAI ("OnHOLD_CMD_ST")
	logappend("AAI_ERROR","Entrou em HOLD_CMD_ST inesperadamente")
	if (MyEnemy ~= 0) then
		local d = GetDistance2(MyEnemy,MyID)
		if (d ~= -1 and d <= GetV(V_ATTACKRANGE,MyID)) then
			Attack (MyID,MyEnemy)
		else
			MyEnemy = 0
			ResetEnemyPos()
		end
		return
	end

	local	object = SelectEnemy(GetFriendTargets())
	if (object == 0) then
		object = SelectEnemy(GetEnemyList(MyID,0))
		if (object == 0) then
			return
		end
	end

	MyEnemy = object

end




function OnSKILL_OBJECT_CMD_ST ()
	if IsInAttackSight(MyID,MyEnemy,MySkill,MySkillLevel) then
		DoSkill(MySkill,MySkillLevel,MyEnemy)
		TraceAI("SKILL_OBJECT_CMD_ST -> IDLE_ST - habilidade utilizada")
		MyState=IDLE_ST
		MyDestX,MyDestY,MyEnemy,MySkill,MySkillLevel=0,0,0,0,0
		return
	elseif IsOutOfSight(MyID,MyEnemy) then
		TraceAI("SKILL_OBJECT_CMD_ST -> IDLE_ST - alvo fora da tela")
		MyState=IDLE_ST
		MyDestX,MyDestY,MyEnemy,MySkill,MySkillLevel=0,0,0,0,0
		return
	elseif SkillObjectCMDTimeout>SkillObjectCMDLimit then
		TraceAI("SKILL_OBJECT_CMD_ST -> IDLE_ST - Não alcançou o alvo para usar habilidade "..MySkill.." em "..MyEnemy)
		MyState=IDLE_ST
		MyDestX,MyDestY,MyEnemy,MySkill,MySkillLevel=0,0,0,0,0
		return OnIDLE_ST()
	else
		local x,y= GetStandPoint(MyID,MyEnemy,MySkill,MySkillLevel,0)
		if x == -1 or y == -1 then
			TraceAI("SKILL_OBJECT_CMD_ST -> IDLE_ST - alvo cercado sem célula válida")
			MyState=IDLE_ST
			MyDestX,MyDestY,MyEnemy,MySkill,MySkillLevel=0,0,0,0,0
			return OnIDLE_ST()
		end
		if x < 10 and y < 10 then
			local owner = GetV(V_OWNER,MyID)
			local ex,ey=GetV(V_POSITION,MyEnemy)
			local hx,hy=GetV(V_POSITION,MyID)
			local ox,oy=GetV(V_POSITION,owner)
			logappend("AAI_ERROR","Movimento anômalo em progresso: h "..formatpos(hx,hy).." "..FormatMotion(GetV(V_MOTION,MyID)).." e "..formatpos(ex,ey).." "..FormatMotion(GetV(V_MOTION,MyEnemy)).." o "..formatpos(ox,oy).." "..FormatMotion(GetV(V_MOTION,owner)).." dest "..formatpos(x,y))
		end
		Move(MyID,x,y)
		SkillObjectCMDTimeout=SkillObjectCMDTimeout+1
		return
	end
end




function OnSKILL_AREA_CMD_ST ()

	TraceAI ("OnSKILL_AREA_CMD_ST")

	local x , y = GetV (V_POSITION,MyID)
	local range = AttackRange(MyID,MySkill,MySkillLevel)
	if (GetDistance(x,y,MyDestX,MyDestY) <= range) then	-- Destino alcançado
		DoSkill(MySkill,MySkillLevel,0,nil,MyDestX,MyDestY)
		MyState = IDLE_ST
		MySkill = 0
	else
		local targetx,targety=Closest(MyID,MyDestX,MyDestY,range)
		TraceAI("Movendo para "..formatpos(targetx,targety).." de "..formatpos(x,y))
		if GetDistanceAPR(GetV(V_OWNER,MyID),targetx,targety) > GetMoveBounds() then
			MyState = IDLE_ST
			MySkill = 0
			TraceAI("OnSKILL_AREA_CMD_ST -> IDLE_ST: Destino fora do limite")
		else
			Move (MyID,targetx,targety)
		end
	end

end







function OnFOLLOW_CMD_ST ()
	TraceAI ("OnFOLLOW_CMD_ST")
	local owner = GetV(V_OWNER,MyID)
	local d = GetDistanceA (owner,MyID)
	if ( d > FollowStayBack) then
		BetterMoveToOwner (MyID,FollowStayBack)
		return
	end
	-- Inicia rotina de amizade em standby
	if (StandbyFriending == 1 and GetV(V_MOTION,owner)==MOTION_SIT) then
		local actors = GetActors() or {}
		for i,v in ipairs(actors) do
			if (IsMonster(v)~=1) then
				TraceAI("Modificando lista de amigos")
				if (IsToRight(owner,v)==1) then
					if (MyFriends[v]==nil) then
						MyFriends[v] = 1
						UpdateFriends()
						MyState=FRIEND_CIRCLE_ST
						ReturnToState=FOLLOW_CMD_ST
						NewFriendX,NewFriendY=GetV(V_POSITION,v)
					end
				elseif (IsToRight(v,owner)==1) then
					if (MyFriends[v]~=nil) then
						MyFriends[v] = nil
						UpdateFriends()
						MyState=FRIEND_CROSS_ST
						ReturnToState=FOLLOW_CMD_ST
						NewFriendX,NewFriendY=GetV(V_POSITION,v)
					end
				end
			end
		end
	end
	-- Rotina de amizade concluída.
	if (DefendStandby == 1 and SuperPassive~=1) then
		local	object = SelectEnemy(GetFriendTargets())
		if (object ~= 0) then							-- Dono/amigo atacado
			MyState = CHASE_ST
			MyEnemy = object
			TraceAI ("FOLLOW_CMD_ST -> CHASE_ST : MYOWNER_ATTACKED_IN")
			if (FastChangeCount < FastChangeLimit and FastChange_I2C ==1) then
				OnCHASE_ST()
			end
			return
		end
		object = SelectEnemy(GetEnemyList(MyID,0))
		if (object ~= 0) then							-- Inimigo detectado/atacando
			MyState = CHASE_ST
			MyEnemy = object
			TraceAI ("FOLLOW_CMD_ST -> CHASE_ST : ATTACKED_IN ")
			if (FastChangeCount < FastChangeLimit and FastChange_I2C ==1) then
				OnCHASE_ST()
			end
			return
		end
	end
end


--#####################################
--### Rotinas de seleção de alvo ###
--#####################################
--[[
targets[actorid]=

MotionClass (Classe de animação)
-1 = Morto
0  = Parado
1  = Movendo
2  = Sofrendo dano
3  = Atacando
4  = Usando habilidade
5  = Conjurando
6  = Outro

TargetClass (Classe do alvo)
-2 = Jogador não-amigo
-1 = Monstro
0  = Nenhum
1  = Próprio homúnculo/assistente
2  = Amigo/Dono
]]--]]

function GetFriendTargets() -- retorna lista de alvos que amigos/dono estão atacando
	local targets = {}
	local owner = GetV(V_OWNER,MyID)
	local actors = GetActors() or {}
	for i,v in ipairs (actors) do
		if (IsFriend(v) == 1) then
			local motion=GetV(V_MOTION,v)
			local isOwnerAssist = (AssistOwnerMode == 1 and v == owner)
			if FriendAttack[motion]==1 or isOwnerAssist then
				local target=GetV(V_TARGET,v)
				if (target ~= nil and target ~= 0 and GetV(V_MOTION,target) ~= MOTION_DEAD) then
					local isPlayerTarget = IsPlayerActor(target)
					local canAttackTarget = false
					if isPlayerTarget == 1 then
						canAttackTarget = (PVPmode ~= nil and PVPmode >= 1 and target ~= owner and target ~= MyID and IsFriendOrSelf(target) == 0)
					elseif IsMonster(target) == 1 then
						canAttackTarget = true
					end
					if canAttackTarget then
						local tact=GetTact(TACT_BASIC,target)
						if (tact > 0 and tact ~=9 and not (AvoidMVPMode == 2 and tact == TACT_ATTACK_TOP)) then
							targets[target]={MotionClassLU[GetV(V_MOTION,target)] or 3,GetTargetClass(target),tact,GetTact(TACT_CAST,target)}
						end
					end
				end
			end
		end
	end
	return targets
end
-- Modos de aggro
-- 2 = snipe
-- 1 = agressivo
-- 0 = defensivo (não-agressivo)
-- -1 = tank
-- -2 = resgate


function	GetEnemyList (myid,aggro)
	local owner  = GetV(V_OWNER,myid)
	local enemys = {}
	local sskill,slevel,oskill,olevel,mskill,mlevel = 0,0,0,0,0,0
	if aggro==2 then
		sskill,slevel=GetSAtkSkill(MyID)
		oskill,olevel=GetAtkSkill(MyID)
		mskill,mlevel=GetMinionSkill(MyID)
	end
	local moveBounds = GetMoveBounds()
	local aggroDist = GetAggroDist()
	local aggroCount = nil
	local spPct = nil
	TraceAI("GetEnemyList com modo aggro "..aggro)
	for k,v in pairs(Targets) do
		local tact = GetTact(TACT_BASIC,k)
		local casttact=GetTact(TACT_CAST,k)
		if tact==TACT_TANKMOB then
			if aggroCount == nil then
				aggroCount = GetAggroCount()
			end
			if aggroCount > AutoMobCount then
				tact = TACT_ATTACK_M
			else
				tact = TACT_TANK
			end
		end
		local attackLastOK = true
		if tact == 14 and AttackLastFullSP ~= 0 then
			if spPct == nil then
				spPct = SPPercent(MyID)
			end
			attackLastOK = (spPct == 100)
		end
		if (0 < tact and (tact < 5 or tact >9) and aggro==1 and (DoNotAttackMoving ~=1 or v[1]~=1) and attackLastOK) or (tact > 9 and tact < 13 and aggro == 2 and k~=MyEnemy) or (v[2]>0 and tact>0 and (tact~=9 or v[2]==1) and (v[1]==3 or casttact >= CAST_REACT) and aggro~=2 and (aggro > -1 or (aggro==-2 and IsRescueTarget(k)==1))) or (tact == -1 and aggro==-1 and v[2]~=1) then
			if (IsNotKS(myid,k)==1 and v[1] > -1) then
				if aggro == 0 or (aggro~=2 and v[2]>0) then
					if (moveBounds >= GetDistanceRect(owner,k)) then
						enemys[k] = {v[1],v[2],tact,casttact}
					end
				elseif aggro~=2 then
					if (aggroDist >= GetDistanceA(owner,k)) then
						TraceAI("Adicionando à lista de alvos: "..k)
						enemys[k] = {v[1],v[2],tact,casttact}
					end
				else -- Sniping: verifica alcance da habilidade em vez da distância de aggro
					local dist = GetDistanceA(MyID,k)
					local tact_skill_class=GetTact(TACT_SKILLCLASS,k)
					if tact_skill_class==CLASS_MINION and mskill~=0 then
						if dist <= GetSkillInfo(mskill,2,mlevel) then
							enemys[k] = {v[1],v[2],tact,casttact}
						end
					elseif sskill~=0 and tact_skill_class~=CLASS_OLD then
						if dist <= GetSkillInfo(sskill,2,slevel) then
							enemys[k] = {v[1],v[2],tact,casttact}
						end
					elseif oskill~=0 and tact_skill_class~=CLASS_S then
						if dist <= GetSkillInfo(oskill,2,olevel) then
							enemys[k] = {v[1],v[2],tact,casttact}
						end
					end
				end
			end
		end
	end
	return enemys
end

-- Formato de retorno
-- enemys[n][1] = Classe de animação
-- enemys[n][2] = Classe do alvo
-- enemys[n][3] = Tática básica
-- enemys[n][4] = Tática de cast

function SelectEnemy(enemys,curenemy)
	local min_priority=-1
	local priority
	local min_dis = 100
	local dis
	local result=0
	local max_reachable=1
	local owner = GetV(V_OWNER, MyID)
	local defendFirst = (DefendOwnerFirst == 1)
	if curenemy~=nil then -- troca oportunista de alvo
		local dist = GetDistanceA(MyID,curenemy)
		local curTarg = GetV(V_TARGET,curenemy)
		local aggrotemp=0
		if IsFriendOrSelf(curTarg) ==1 then
			aggrotemp=1
		end
		min_priority=convpriority(GetTact(TACT_BASIC,curenemy),aggrotemp)
		local curHitsOwner = (defendFirst and curTarg == owner)
		if curHitsOwner then
			min_priority = min_priority + 15
		end
		local urgentOwnerAttacker = false
		if defendFirst and not curHitsOwner then
			for k,v in pairs(enemys) do
				if GetV(V_TARGET, k) == owner or (v[2] == 2 and (v[1] == 3 or v[4] >= CAST_REACT)) then
					urgentOwnerAttacker = true
					break
				end
			end
		end
		if dist < 3 and not urgentOwnerAttacker then
			return curenemy
		else
			min_dis = dist - 3
		end
	end
	for k,v in pairs(enemys) do
		local basepriority = v[3] -- tática básica
		local aggro
		if v[2]>0 and (v[1]==3 or v[4]>=CAST_REACT) then
			aggro=1
		else
			aggro=0
		end
		priority=convpriority(basepriority,aggro)
		if defendFirst and (GetV(V_TARGET, k) == owner or (v[2] == 2 and aggro == 1)) then
			priority = priority + 15
		end
		dis = GetDistanceA (MyID,k)
		local unreachable=Unreachable[k] or 0

		if (unreachable <= max_reachable) then
			if (priority > min_priority or (priority==min_priority and dis < min_dis)) then
				result = k
				min_dis = dis
				min_priority=priority
				max_reachable=unreachable
			end
		end
	end
	if max_reachable==1 then
		AllTargetUnreachable=1
	else
		AllTargetUnreachable=0
	end
	return result
end
function convpriority(base,agr)
	local priority
	if base > 9 and base < 13 then -- Modos snipe são tratados como ataque
		base = base-8
	end
	if base == 13 then
		if agr == 1 then
			base = 7
		else
			base = 2
		end
	end
	if base == 14 then
		base= 1
	end
	if base>6 and agr==1 then
		priority=base
	elseif base==4 or base==3 or base==15 then
		priority=base+1
		if agr==0 then
			priority=priority-2
		end
	elseif (base==5 and agr==1) then
		return 2
	elseif base==2 then
		return 1
	else
		return 0
	end
	return priority
end

--####################################################
--### DoIdleTasks - tarefas executadas em estado ocioso ###
--### como buffs automáticos e fila de comandos          ###
--####################################################

function DoIdleTasks()
	local cmd = List.popleft(ResCmdList)
	if (cmd ~= nil) then
		ProcessCommand (cmd)	-- Processa comando reservado
		return
	end
	if OnIdleTasks()==1 then
		return
	end
	if UseAutoHeal==2 then
		if DoHealingTasks(MyID)==1 then
			return
		end
	end
	if DoAutoBuffs(1) ~=1 then
		return
	end
	local owner = GetV(V_OWNER,MyID)
	if (UseSacrificeOwner == 1 and SacrificeTimeout ~=-1) then
		local now = GetTick()
		if (now > SacrificeTimeout) then
			local skill,level= GetSacrificeSkill(MyID)
			if (skill <= 0) then
				SacrificeTimeout = -1
			elseif (GetSkillInfo(skill,3,level) <= GetV(V_SP,MyID)) then
				DoSkill(skill,level,owner,7)
				SacrificeTimeout = now + GetSkillInfo(skill,8,level) -- Reaplica antes de expirar pois a contagem começa no início do cast.
				return
			end
		end
	end
	if (GetV(V_MOTION,owner)==MOTION_SIT and MyState~=REST_ST and DoNotUseRest~=1) then
		MyState=REST_ST
		TraceAI("DoIdleTasks - Dono sentado, MyState -> REST_ST")
		return
	end
	return 1
end

function DoAutoBuffs(buffmode)
	if AureumIsMerc(MyID) == 1 then
		AureumCheckPendingBuffs(MyID)
	end
	local now = GetTick()
	if now < AutoSkillTimeout then
		return 1
	end
	if buffmode==2 then -- Buffs exclusivos do modo Berserk
		if BerserkMode~=1 then
			return 1
		end
	end
	TraceAI("DoAutoBuffs"..buffmode)
	if AureumIsMerc(MyID) == 1 then
		if AureumSpiritType ~= nil and AureumSpiritType > 0 then
			if DoAureumSpiritSupport(MyID, buffmode) == 1 then
				return
			end
		else
			if DoAureumClassicMercBuffs(MyID, buffmode) == 1 then
				return
			end
		end
	end
	local owner = GetV(V_OWNER,MyID)
	local curSP = GetV(V_SP,MyID)
	if (UseProvokeOwner == buffmode and ProvokeOwnerTimeout ~=-1) then
		if (now > ProvokeOwnerTimeout) then
			local skill,level= GetProvokeSkill(MyID)
			if (skill <= 0) then
				ProvokeOwnerTimeout = -1
			elseif (GetSkillInfo(skill,3,level) <= curSP) then
				MyBuffSPCosts["ProvokeOwner"]=GetSkillInfo(skill,3,level)
				if MyASAPBuffs[3]==skill and buffmode==3 then
					ProvokeOwnerTimeout = now+20000 -- Evita loop infinito de buff ASAP
					logappend("AAI_ERROR","Buff ASAP cancelado para evitar loop; adiando por 20 segundos: "..FormatSkill(skill,level))
				else
					MyPState = MyState
					MyState = PROVOKE_ST
					MyPEnemy = owner
					MyPSkill = skill
					MyPSkillLevel = level
					MyPMode = 9
					TraceAI(MyPState.." -> PROVOKE_ST para usar "..FormatSkill(skill,level))
					return OnPROVOKE_ST()
				end
			end
		end
	end
	if OffensiveOwnerTimeout ~=-1 then
		TraceAI("Buff ofensivo de dono ativo")
		if (now > OffensiveOwnerTimeout) then
			local skill,level,opt = GetOffensiveOwnerSkill(MyID)
			TraceAI("Timeout OK "..tostring(opt).." "..FormatSkill(skill,level).." "..buffmode)
			if (skill <= 0) then
				OffensiveOwnerTimeout = -1
			elseif level==0 or opt~=buffmode then
				-- habilidade em recarga
			elseif (GetSkillInfo(skill,3,level) <= curSP) then
				MyBuffSPCosts["OffensiveOwner"]=GetSkillInfo(skill,3,level)
				if MyASAPBuffs[3]==skill and buffmode==3 then
					OffensiveOwnerTimeout = now+20000 -- Evita loop infinito de buff ASAP
					logappend("AAI_ERROR","Buff ASAP cancelado para evitar loop; adiando por 20 segundos: "..FormatSkill(skill,level))
				else
					MyPState = MyState
					MyState = PROVOKE_ST
					MyPEnemy = owner
					MyPSkill = skill
					MyPSkillLevel = level
					MyPMode = 11
					TraceAI(MyPState.." -> PROVOKE_ST para usar "..FormatSkill(skill,level))
					return OnPROVOKE_ST()
				end
			end
		end
	end
	if DefensiveOwnerTimeout ~=-1 then
		TraceAI("Buff defensivo de dono ativo")
		if (now > DefensiveOwnerTimeout) and (DefensiveBuffOwnerMobbed==0 or (DefensiveBuffOwnerMobbed <= GetAggroCount(owner) and (DefensiveBuffOwnerHP==0 or HPPercent(owner) < DefensiveBuffOwnerHP))) then
			local skill,level,opt = GetDefensiveOwnerSkill(MyID)
			TraceAI("Timeout OK "..tostring(opt).." "..FormatSkill(skill,level).." "..buffmode)
			if (skill <= 0) then
				DefensiveOwnerTimeout = -1
			elseif level==0 or opt~=buffmode then
				-- habilidade em recarga
			elseif (GetSkillInfo(skill,3,level) <= curSP) then
				MyBuffSPCosts["DefensiveOwner"]=GetSkillInfo(skill,3,level)
				if MyASAPBuffs[3]==skill and buffmode==3 then
					DefensiveOwnerTimeout = now+20000 -- Evita loop infinito de buff ASAP
					logappend("AAI_ERROR","Buff ASAP cancelado para evitar loop; adiando por 20 segundos: "..FormatSkill(skill,level))
				else
					MyPState = MyState
					MyState = PROVOKE_ST
					MyPEnemy = owner
					MyPSkill = skill
					MyPSkillLevel = level
					MyPMode = 12
					TraceAI(MyPState.." -> PROVOKE_ST para usar "..FormatSkill(skill,level))
					return OnPROVOKE_ST()
				end
			end
		end
	end
	if OtherOwnerTimeout ~=-1 then
		TraceAI("Outro buff de dono ativo "..now.." "..OtherOwnerTimeout)
		if (now > OtherOwnerTimeout) then
			local skill,level,opt = GetOtherOwnerSkill(MyID)
			TraceAI("Timeout OK "..tostring(opt).." "..FormatSkill(skill,level).." "..buffmode)
			if (skill <= 0) then
				OtherOwnerTimeout = -1
			elseif level==0 or opt~=buffmode then
				-- habilidade em recarga
			elseif (GetSkillInfo(skill,3,level) <= curSP) then
				MyBuffSPCosts["OtherOwner"]=GetSkillInfo(skill,3,level)
				if MyASAPBuffs[3]==skill and buffmode==3 then
					OtherOwnerTimeout = now+20000 -- Evita loop infinito de buff ASAP
					logappend("AAI_ERROR","Buff ASAP cancelado para evitar loop; adiando por 20 segundos: "..FormatSkill(skill,level))
				else
					MyPState = MyState
					MyState = PROVOKE_ST
					MyPEnemy = owner
					MyPSkill = skill
					MyPSkillLevel = level
					MyPMode = 13
					TraceAI(MyPState.." -> PROVOKE_ST para usar "..FormatSkill(skill,level))
					return OnPROVOKE_ST()
				end
			end
		end
	end

	if (UseProvokeSelf == buffmode and ProvokeSelfTimeout ~=-1) then
		if (now > ProvokeSelfTimeout) then
			local skill,level = GetProvokeSkill(MyID)
			if (skill <= 0) then
				ProvokeSelfTimeout = -1
			elseif (GetSkillInfo(skill,3,level) <= curSP) then
				DoSkill(skill,level,MyID)
				ProvokeSelfTimeout = now+GetSkillInfo(skill,8,level)
				return
			end
		end
	end
	if (UseOffensiveBuff == buffmode and QuickenTimeout ~=-1) then
		if (now > QuickenTimeout) then
			local skill,level = GetQuickenSkill(MyID)
			if (skill<=0) then
				QuickenTimeout = -1
			elseif level==0 then
				-- habilidade em recarga
			else
				if (GetSkillInfo(skill,3,level) <= curSP) then
					DoSkill(skill,level,MyID,2)
					QuickenTimeout = AutoSkillCastTimeout + GetSkillInfo(skill,8,level)
					UpdateTimeoutFile()
					return
				end
			end
		end
	end

	if (UseDefensiveBuff == buffmode and GuardTimeout ~=-1) then
		if (now > GuardTimeout) then
			local skill,level = GetGuardSkill(MyID)
			if (skill <= 0) then
				GuardTimeout = -1
			elseif level==0 then
				-- habilidade em recarga
			elseif skill==HAMI_DEFENCE and UseSmartBulwark ==1 then
				local spreq=MyBuffSPCost+GetSkillInfo(skill,3,level)
				if UseOffensiveBuff ~=0 and QuickenTimeout~=-1 then
					spreq=spreq+120
				end
				if spreq <= curSP then
					DoSkill(skill,level,MyID,1)
					GuardTimeout = AutoSkillCastTimeout + GetSkillInfo(skill,8,level)
					UpdateTimeoutFile()
					return
				end
			elseif (GetSkillInfo(skill,3,level) <= curSP) then
				DoSkill(skill,level,MyID,1)
				GuardTimeout = AutoSkillCastTimeout + GetSkillInfo(skill,8,level)
				UpdateTimeoutFile()
				return
			end
		end
	end
	if SOffensiveTimeout ~=-1 then
		if (now > SOffensiveTimeout) then
			local skill,level,opt = GetSOffensiveSkill(MyID)
			if (skill <= 0) then
				SOffensiveTimeout = -1
			elseif level==0 or opt~=buffmode then
				-- habilidade em recarga
			elseif (GetSkillInfo(skill,3,level) <= curSP) then
				MyBuffSPCosts["SOffensive"]=GetSkillInfo(skill,3,level)
				DoSkill(skill,level,MyID,4)
				SOffensiveTimeout = AutoSkillCastTimeout + GetSkillInfo(skill,8,level)
				UpdateTimeoutFile()
				return
			end
		end
	end
	if SDefensiveTimeout ~=-1 then
		TraceAI("Buff defensivo S ativo")
		if (now > SDefensiveTimeout) then
			local skill,level,opt = GetSDefensiveSkill(MyID)
			local bossGranitic = (DynamicBossMode == 1 and BossUseGraniticArmor == 1 and GetV(V_HOMUNTYPE,MyID) == DIETER and MH_GRANITIC_ARMOR ~= nil)
			if bossGranitic and BossPresent == 1 and buffmode == 3 and (skill <= 0 or opt ~= buffmode) then
				skill = MH_GRANITIC_ARMOR
				level = DieterGraniticArmorLevel or 5
				opt = 3
			end
			TraceAI("Timeout OK "..tostring(opt).." "..FormatSkill(skill,level).." "..buffmode)
			if (skill <= 0) then
				if not bossGranitic then
					SDefensiveTimeout = -1
				end
			elseif level==0 or opt~=buffmode then
				-- habilidade em recarga ou aguardando modo de buff
			elseif (GetSkillInfo(skill,3,level) <= curSP) then
				MyBuffSPCosts["SDefensive"]=GetSkillInfo(skill,3,level)
				DoSkill(skill,level,MyID,5)
				SDefensiveTimeout = AutoSkillCastTimeout + GetSkillInfo(skill,8,level)
				UpdateTimeoutFile()
				return
			end
		end
	end
	if SOwnerBuffTimeout ~=-1 then
		if (now > SOwnerBuffTimeout) then
			local skill,level,opt = GetSOwnerBuffSkill(MyID)
			if (skill <= 0) then
				SOwnerBuffTimeout = -1
			elseif level==0 or opt ~=buffmode then
				-- habilidade em recarga
			elseif (GetSkillInfo(skill,3,level) <= curSP) then
				local allowCast = true
				if skill == MH_PYROCLASTIC and SmartPyroclastic == 1 then
					local ownerMotion = GetV(V_MOTION, owner)
					local inCombat = (BossPresent == 1 or MyState == ATTACK_ST or MyState == CHASE_ST or GetAggroCount(owner) > 0 or ownerMotion == MOTION_ATTACK or ownerMotion == MOTION_ATTACK2 or ownerMotion == MOTION_SKILL)
					if not inCombat then
						allowCast = false
						TraceAI("SmartPyroclastic: adiando Piroclástico (dono fora de combate e sem MVP na tela)")
					end
				end
				if allowCast then
					MyBuffSPCosts["SOwnerBuff"]=GetSkillInfo(skill,3,level)
					DoSkill(skill,level,MyID,6)
					local buffDur = GetSkillInfo(skill,8,level)
					if skill == MH_PYROCLASTIC and PyroclasticCustomDuration > 0 then
						buffDur = PyroclasticCustomDuration
					end
					SOwnerBuffTimeout = AutoSkillCastTimeout + buffDur
					UpdateTimeoutFile()
					return
				end
			end
		end
	end
	if UseBayeriSteinWand == buffmode and SteinWandTimeout~=-1 then
		if now > SteinWandTimeout then
			if GetV(V_HOMUNTYPE,MyID)~=BAYERI then
				SteinWandTimeout=-1
			elseif GetSkillInfo(MH_STEINWAND,3,BayeriSteinWandLevel) <= curSP then
				if (GetAggroCount(MyID) >= UseSteinWandSelfMob and UseSteinWandSelfMob~=0) or (GetAggroCount(owner) >= UseSteinWandOwnerMob and UseSteinWandOwnerMob~=0) then
					DoSkill(MH_STEINWAND,BayeriSteinWandLevel,MyID,10)
					SteinWandTimeout=AutoSkillCastTimeout+GetSkillInfo(MH_STEINWAND,8,BayeriSteinWandLevel)
					return
				end
			end
		end
	end
	if (UseAutoMag == buffmode and MagTimeout ~=-1) then
		if (now > MagTimeout) then
			if (GetV(V_MERTYPE,MyID)~=4) then
				MagTimeout = -1
			elseif (40 <= curSP) then
				DoSkill(MER_MAGNIFICAT,1,MyID,3)
				MagTimeout = now + 34000
				UpdateTimeoutFile()
				return
			end
		end
	end
	if SightTimeout ~=-1 then
		TraceAI("tick:"..now.."SightTimeout"..SightTimeout)
		if (now > SightTimeout) then
			local skill,level,opt = GetSightOrAoE(MyID)
			if (skill <= 0) then
				SightTimeout = -1
			elseif level==0 or opt~=buffmode then
				-- habilidade em recarga
			elseif (GetSkillInfo(skill,3,level) <= curSP) then
				MyBuffSPCosts["SightOrAoE"]=GetSkillInfo(skill,3,level)
				if IsHomun(MyID)==1 then
					if MyASAPBuffs[3]==skill and buffmode==3 then
						SightTimeout = now+20000 -- Evita loop infinito de buff ASAP
						logappend("AAI_ERROR","Buff ASAP cancelado para evitar loop; adiando por 20 segundos: "..FormatSkill(skill,level))
					else
						MyPState = MyState
						MyState = PROVOKE_ST
						MyPEnemy = owner
						MyPSkill = skill
						MyPSkillLevel = level
						MyPMode = 7
						TraceAI(MyPState.." -> PROVOKE_ST: Usando habilidade AoE como buff "..MyPState.." "..MyState.." "..MyPEnemy.." "..MyPSkill.." "..MyPSkillLevel)
						return OnPROVOKE_ST()
					end
				else
					DoSkill(skill,level,MyID,7)
					SightTimeout = AutoSkillCastTimeout + GetSkillInfo(skill,8,level)
					return
				end
			end
		end
	end
	if PainkillerFriends ~=0 then
		local skill,level,opt = GetDefensiveOwnerSkill(MyID)
		opt = PainkillerFriends
		if skill <=0 then
			PainkillerFriends=0
		elseif level==0 or opt~=buffmode then
			-- habilidade em recarga
		elseif (GetSkillInfo(skill,3,level) > curSP) then
			-- SP insuficiente
		else
			TraceAI("Verificando Analgésico em amigos")
			for k,v in pairs(Players) do
				if MyFriends[k]==FRIEND or MyFriends[k]==PKFRIEND then
					if PKFriendsTimeout[k]==nil or PKFriendsTimeout[k] < now then
						MyPState = MyState
						MyState = PROVOKE_ST
						MyPEnemy = k
						MyPSkill = skill
						MyPSkillLevel = level
						MyPMode = k
						TraceAI(MyPState.." -> PROVOKE_ST para usar "..FormatSkill(skill,level).." no amigo "..k)
						return OnPROVOKE_ST()
					end
				end
			end
		end
	end
	return OnAutoBuffs(buffmode)
end

function DoHealingTasks (myid)
	local owner = GetV(V_OWNER,myid)
	local rhp=HPPercent(myid)
	local ohp=HPPercent(owner)
	local skill,level=GetHealingSkill(myid)
	if skill<=0 then
		UseAutoHeal=0
		return
	elseif level==0 or GetTick() < AutoSkillTimeout then
		return -- habilidade em recarga
	end
	local curSP = GetV(V_SP,myid)
	if rhp < HealSelfHP then
		if skill==HVAN_CHAOTIC then
			if curSP >= GetSkillInfo(skill,3,level) then
				TraceAI("Usando autocura: "..FormatSkill(skill,level))
				if ohp < HealOwnerHP and MyState==IDLE_ST then
					DoSkill(skill,5,myid)
				else
					DoSkill(skill,4,myid)
				end
				return 1
			else
				TraceAI("Sem SP para autocura")
			end
		end
	end
	if ohp < HealOwnerHP then
		if curSP >= GetSkillInfo(skill,3,level) then
			TraceAI("Usando habilidade de cura: "..FormatSkill(skill,level))
			DoSkill(skill,level,owner)
			return 1
		else
			TraceAI("Sem SP para cura")
			return
		end
	end
end

function UpdateTimeoutFile()
	local ShouldStandbyx
	if StickyStandby==2 then
		ShouldStandbyx=ShouldStandby
	else
		ShouldStandbyx=0
	end
	local owner = GetV(V_OWNER,MyID)
	local OutFile
	if IsHomun(MyID)==1 then
		OutFile=io_open(ConfigPath.."data/H_"..owner.."Timeouts.lua","w")
	else
		OutFile=io_open(ConfigPath.."data/M_"..owner.."Timeouts.lua","w")
	end
	if OutFile~=nil then
		OutFile:write("MagTimeout="..TimeoutConv(MagTimeout).."\nSOffensiveTimeout="..TimeoutConv(SOffensiveTimeout).."\nSDefensiveTimeout="..TimeoutConv(SDefensiveTimeout).."\nSOwnerBuffTimeout="..TimeoutConv(SOwnerBuffTimeout).."\nGuardTimeout="..TimeoutConv(GuardTimeout).."\nQuickenTimeout="..TimeoutConv(QuickenTimeout).."\nOffensiveOwnerTimeout="..TimeoutConv(OffensiveOwnerTimeout).."\nDefensiveOwnerTimeout="..TimeoutConv(DefensiveOwnerTimeout).."\nOtherOwnerTimeout="..TimeoutConv(OtherOwnerTimeout).."\nShouldStandby="..ShouldStandbyx.."\nRegenTick[1]="..RegenTick[1].."\nMySpheres="..MySpheres.."\nEleanorMode="..EleanorMode)
		OutFile:close()
	else
		TraceAI("Falha ao atualizar arquivo de timeouts")
		logappend("AAI_ERROR","Falha ao atualizar arquivo de timeouts do dono "..owner)
	end
	return
end

function TimeoutConv(a)
	if a==-1 then
		return 0
	else
		return a
	end
end

function OnPROVOKE_ST()
	-- Processamento do estado PROVOKE_ST (buffs/AoE no dono ou amigos)
	if MyPSkillLevel==nil then
		logappend("AAI_ERROR","MyPSkillLevel está nulo no início de OnPROVOKE_ST")
	end
	if MyPosX[1]==MyPosX[2] and MyPosY[1]==MyPosY[2] then
		SkillObjectCMDTimeout=SkillObjectCMDTimeout+1
	end
	local now = GetTick()
	local tx,ty=GetV(V_POSITION,MyPEnemy)
	if IsInAttackSight(MyID,MyPEnemy,MyPSkill,MyPSkillLevel) then
		if MyPMode == 7 then
			SightTimeout = now+GetSkillInfo(MyPSkill,8,MyPSkillLevel)
		elseif MyPMode == 9 then
			ProvokeOwnerTimeout = now+GetSkillInfo(MyPSkill,8,MyPSkillLevel)
		elseif MyPMode == 11 then
			OffensiveOwnerTimeout = now+GetSkillInfo(MyPSkill,8,MyPSkillLevel)
		elseif MyPMode == 12 then
			DefensiveOwnerTimeout = now+GetSkillInfo(MyPSkill,8,MyPSkillLevel)
		elseif MyPMode == 13 then
			OtherOwnerTimeout = now+GetSkillInfo(MyPSkill,8,MyPSkillLevel)
		elseif IsPlayer(MyPMode) == 1 then -- Detecta amigos de Analgésico (MyPMode contém o ID do amigo)
			PKFriendsTimeout[MyPMode]=now+GetSkillInfo(MyPSkill,8,MyPSkillLevel)
		end
		UpdateTimeoutFile()
		DoSkill(MyPSkill,MyPSkillLevel,MyPEnemy,MyPMode)
		MyState=MyPState
		TraceAI("PROVOKE_ST -> IDLE_ST - Buff/AoE aplicado, retornando ao estado "..MyState)
		MyDestX,MyDestY,MyPEnemy,MyPSkill,MyPState,MyPSkillLevel,MyPMode=0,0,0,0,0,0,0
		return
	elseif SkillObjectCMDTimeout>SkillObjectCMDLimit then
		TraceAI("PROVOKE_ST -> IDLE_ST - Não alcançou o alvo para aplicar buff/AoE")
		if (MyPMode==12) then
			DefensiveOwnerTimeout=now+20000
		elseif (MyPMode==7) then
			SightTimeout=now+10000
		elseif (MyPMode==9) then
			ProvokeOwnerTimeout=now+10000
		end
		if MyPState~=PROVOKE_ST then
			MyState=MyPState
		else
			MyState=0
		end
		SkillObjectCMDTimeout=0
		MyDestX,MyDestY,MyPEnemy,MyPSkill,MyPState,MyPSkillLevel,MyPMode=0,0,0,0,0,0,0
		return
	elseif SkillObjectCMDTimeout>(SkillObjectCMDLimit/2) then -- Dificuldade para alcançar célula ideal: tenta ir direto ao alvo
		local range = AttackRange(MyID,MyPSkill,MyPSkillLevel)
		if range > 2 and MyPEnemy==GetV(V_OWNER,MyID) then
			TraceAI("PROVOKE_ST -> PROVOKE_ST - Movendo para owner de "..formatpos(MyPosX[1],MyPosY[1]).." visando "..MyPEnemy.." em "..formatpos(tx,ty))
			MoveToOwner(MyID)
		else
			local x,y=GetStandPoint(MyID,MyPEnemy,MyPSkill,MyPSkillLevel,1)
			if x==-1 then
				TraceAI("PROVOKE_ST -> IDLE_ST - Alvo cercado sem células disponíveis!")
				if MyPState~=PROVOKE_ST then
					MyState=MyPState
				else
					MyState=0
				end
				SkillObjectCMDTimeout=0
				MyDestX,MyDestY,MyPEnemy,MyPSkill,MyPState,MyPSkillLevel,MyPMode=0,0,0,0,0,0,0
			else
				TraceAI("PROVOKE_ST -> PROVOKE_ST - Movendo (alt=1) para "..formatpos(x,y).." de "..formatpos(MyPosX[1],MyPosY[1]).." visando "..MyPEnemy.." em "..formatpos(tx,ty))
				Move(MyID,x,y)
			end
		end
		return
	else
		local x,y=GetStandPoint(MyID,MyPEnemy,MyPSkill,MyPSkillLevel,0)
		if x==-1 then
			TraceAI("PROVOKE_ST -> IDLE_ST - Alvo cercado sem células disponíveis!")
			if MyPState~=PROVOKE_ST then
				MyState=MyPState
			else
				MyState=0
			end
			SkillObjectCMDTimeout=0
			MyDestX,MyDestY,MyPEnemy,MyPSkill,MyPState,MyPSkillLevel,MyPMode=0,0,0,0,0,0,0
		else
			TraceAI("PROVOKE_ST -> PROVOKE_ST - Movendo para "..formatpos(x,y).." de "..formatpos(MyPosX[1],MyPosY[1]).." visando "..MyPEnemy.." em "..formatpos(tx,ty))
			Move(MyID,x,y)
		end
		return
	end
end

function	OnIDLEWALK_ST ()
	TraceAI ("OnIDLEWALK_ST")
	ResetCounters()
	MyEnemy					= 0
	if SPPercent(MyID) < IdleWalkSP then
		MyState=IDLE_ST
		TraceAI ("IDLEWALK_ST -> IDLE_ST : SP abaixo de IdleWalkSP - aguardando regeneração")
		return OnIDLE_ST()
	end
	if (DoIdleTasks()==nil) then
		return
	end
	-- Seleção de alvo
	if SuperPassive~=1 then
		local	object = SelectEnemy(GetFriendTargets())
		if (object ~= 0) then							-- Dono/amigo atacado
			MyState = CHASE_ST
			MyEnemy = object
			TraceAI ("IDLEWALK_ST -> CHASE_ST : MYOWNER_ATTACKED_IN")
			if (FastChangeCount < FastChangeLimit and FastChange_I2C ==1) then
				OnCHASE_ST()
			end
			return
		end
		local aggro
		if (HPPercent(MyID) > AggroHP and (SPPercent(MyID) > AggroSP or AggroSP==0) and (ShouldStandby == 0 or StickyStandby ==0)) then
			aggro=1
		else
			aggro=0
		end
		object=SelectEnemy(GetEnemyList(MyID,aggro))
		if object~=0 then
			MyState = CHASE_ST
			MyEnemy = object
			TraceAI ("IDLEWALK_ST -> CHASE_ST : ATTACKED_IN")
			if (FastChangeCount < FastChangeLimit and FastChange_I2C ==1) then
				return OnCHASE_ST()
			end
			return
		end
		if (aggro==1 and TankMonsterCount < TankMonsterLimit) then
			object = SelectEnemy(GetEnemyList(MyID,-1))
			if (object ~= 0) then
				MyState = TANKCHASE_ST
				MyEnemy = object
				TraceAI ("IDLEWALK_ST -> TANKCHASE_ST")
				return
			end
		end
	end
	-- Seguindo o dono
	local owner = GetV(V_OWNER,MyID)
	local distance = GetDistanceAR(MyID,owner)
	if ( distance > GetMoveBounds()) then		-- Dono fora de alcance
		MyState = FOLLOW_ST
		TraceAI ("IDLEWALK_ST -> FOLLOW_ST: Muito distante do dono: "..distance)
		return
	end
	if UseAutoHeal==3 then
		if DoHealingTasks(MyID) == 1 then
			return
		end
	end
	DoAutoBuffs(-2)
	-- Fim das tarefas ociosas padrão: executa movimentação ociosa (IdleWalk)
	local x,y=GetV(V_POSITION,MyID)
	local ox,oy=GetV(V_POSITION,owner)
	local motion=GetV(V_MOTION,MyID)
	if (GetDistanceAPR(MyID,MyDestX,MyDestY)<=1) then -- Chegou ao ponto de destino
		if OldHomunType==AMISTR and UseCastleRoute==1 and (UseIdleWalk==5 or UseIdleWalk==6) and RelativeRoute==0 and GetDistanceP(x,y,ox,oy) > 2 then
			if GetTick() > AutoSkillTimeout then
				DoSkill(HAMI_CASTLE,5,MyID)
				TraceAI("Rota Castling: conjurando Troca de Lugar")
			else
				TraceAI("Rota Castling: aguardando cooldown de skill")
			end
			return
		elseif UseCastleRoute==1 and OldHomunType==AMISTR and RelativeRoute==0 then
			TraceAI("Rota Castling configurada, mas indisponível: UseIdleWalk="..UseIdleWalk.." distância: "..GetDistanceP(x,y,ox,oy))
		end
		MyDestX,MyDestY=GetIdleWalkDest(MyID)
	elseif (GetDistanceAPR(MyID,MyDestX,MyDestY)>=1) and (IdleWalkTries > 6 or GetDistanceAPR(owner,MyDestX,MyDestY) > GetMoveBounds()) then
		MyDestX,MyDestY=GetIdleWalkDest(MyID)
		if MyDestX==ox and MyDestY==oy then
			MyDestX,MyDestY=Closest(MyID,MyDestX,MyDestY,1,1)
		end
		IdleWalkTries=0
		TraceAI("IDLEWALK_ST: Novo destino: "..MyDestX..","..MyDestY)
		return Move(MyID,MyDestX,MyDestY)
	elseif motion == MOTION_STAND then
		if IdleWalkTries == 4 then
			MyDestX,MyDestY=Closest(MyID,MyDestX,MyDestY,1,1)
			TraceAI("IDLEWALK_ST: Obstáculo encontrado - ajustando destino para: "..MyDestX..","..MyDestY)
		end
		TraceAI("IDLEWALK_ST: Sem movimento após "..IdleWalkTries.." tentando novamente: "..MyDestX..","..MyDestY)
		IdleWalkTries=IdleWalkTries+1
		return Move(MyID,MyDestX,MyDestY)
	else
		-- Em deslocamento
		return
	end
end

function GetIdleWalkDest(MyID)
	local mx,my=GetV(V_POSITION,MyID)
	local ox,oy=GetV(V_POSITION,GetV(V_OWNER,MyID))
	local xoff,yoff=mx-ox,my-oy
	TraceAI("Idlewalk"..xoff..","..yoff)
	if UseIdleWalk==1 then -- Órbita
		local stepsize = 30
		if IdleWalkDistance > 4 then
			stepsize=30
		else
			stepsize=45
		end
		local temp=math_deg(math_atan2(xoff,yoff))+stepsize/2
		if temp < 0 then
			temp=temp+360
		end
		local step = math_floor(temp/stepsize) + 1
		local angle=math_rad(step*stepsize)
		local destx=math_ceil(math_sin(angle)*IdleWalkDistance)+ox
		local desty=math_ceil(math_cos(angle)*IdleWalkDistance)+oy
		TraceAI("Destino Órbita: "..destx..","..desty.." dono: "..ox..","..oy.." minha pos: "..mx..","..my)
		return destx,desty
	elseif UseIdleWalk==2 then -- Cruz
		local temp=math_deg(math_atan2(xoff,yoff))+45
		if temp < 0 then
			temp=temp+360
		end
		local step = math_floor(temp/90)
		TraceAI("Passo Cruz "..step)
		if step == 0 then -- Norte -> Sul
			return ox,oy-IdleWalkDistance
		elseif step == 1 then -- Leste -> Norte
			return ox,oy+IdleWalkDistance
		elseif step == 2 then -- Sul -> Oeste
			return ox-IdleWalkDistance,oy
		else  -- Oeste -> Leste
			return ox+IdleWalkDistance,oy
		end
	elseif UseIdleWalk==3 then -- Retângulo
		local temp=math_deg(math_atan2(xoff,yoff))+22.5
		local tempt=temp
		if temp < 0 then
			temp=temp+360
		end
		local step = math_floor(temp/45) + 1
		local destx,desty = ox,oy
		if step > 0 and step < 4 then
			destx = ox + IdleWalkDistance
		elseif step >4 and step < 8 then
			destx = ox - IdleWalkDistance
		end
		if step ==8 or step == 1 or step == 7 then
			desty= oy + IdleWalkDistance
		elseif step > 2 and step < 6 then
			desty=oy-IdleWalkDistance
		end
		TraceAI("Destino Retângulo: "..destx..","..desty.." dono: "..ox..","..oy.." minha pos: "..mx..","..my.." temp: "..temp.." "..tempt.." step: "..step)
		return destx,desty
	elseif UseIdleWalk==4 then -- Aleatório
		local step = math_random(0,359)
		local angle=math_rad(step)
		local destx=absceil(math_sin(angle)*IdleWalkDistance)+ox
		local desty=absceil(math_cos(angle)*IdleWalkDistance)+oy
		TraceAI("Destino Aleatório: "..destx..","..desty.." dono: "..ox..","..oy.." minha pos: "..mx..","..my)
		return destx,desty
	elseif UseIdleWalk==5 or UseIdleWalk==6 then -- Caminhada por rota
		if MyRoute == nil then
			logappend("AAI_ERROR","MyRoute está nulo em GetIdleWalkDest()")
			UseIdleWalk=0
			return mx,my
		end
		local routelen=0
		local step = nil
		local dist = 999
		local posx,posy
		if RelativeRoute==1 then
			posx,posy=xoff,yoff
			TraceAI("Rota relativa "..xoff..","..yoff)
		else
			TraceAI("Rota absoluta "..mx..","..my)
			posx,posy=mx,my
		end

		for k,v in ipairs(MyRoute) do
			routelen=k
			if v[1]==posx and v[2]==posy then
				step=k
				dist=0
				TraceAI("Análise de rota: em route cell "..posx..","..posy.." passo da rota: "..k.." "..v[1]..","..v[2].." passo atual "..step.."/"..dist)
			else
				local distance=math_sqrt((v[1]-posx)^2+(v[2]-posy)^2)
				if distance < dist then
					dist=distance
					step=k
					TraceAI("Análise de rota: "..posx..","..posy.." passo da rota: "..k.." "..v[1]..","..v[2].." distance "..distance.." passo atual "..step.."/"..dist)
				end
			end
		end
		if step == nil or routelen < 2 then
			logappend("AAI_ERROR","MyRoute possui menos de 2 pontos em GetIdleWalkDest()")
			UseIdleWalk=0
			return mx,my
		end
		-- Posição atual na rota: 'step'
		local nextstep
		if RouteWalkDirection==1 and step==routelen then
			if UseIdleWalk==5 then
				RouteWalkDirection=-1
				nextstep=step-1
			else
				nextstep=1
			end
		elseif RouteWalkDirection==-1 and step==1 then
			if UseIdleWalk==5 then
				RouteWalkDirection=1
				nextstep=2
			else
				nextstep=routelen
			end
		else
			nextstep=step+1*RouteWalkDirection
		end
		TraceAI("Caminhada por rota - próximo passo "..nextstep.." de "..step)
		local destx,desty
		if RelativeRoute==1 then
			destx,desty = ox+MyRoute[nextstep][1],oy+MyRoute[nextstep][2]
		else
			destx,desty = MyRoute[nextstep][1],MyRoute[nextstep][2]
		end

		TraceAI("Destino da rota: "..destx..","..desty.." dono: "..ox..","..oy.." minha pos: "..mx..","..my.." pos: "..posx..","..posy.." routelen: "..routelen.." "..dist.." step: "..step.." nextstep= "..nextstep)
		return destx,desty
	else
		logappend("AAI_ERROR","Valor inválido de UseIdleWalk em GetIdleWalkDest()")
		UseIdleWalk=0
		return mx,my
	end
end
--######################
--### Empurrão Automático (DoAutoPushback) ###
--######################

function DoAutoPushback(myid)
	local actors = GetActors() or {}
	for i,v in ipairs(actors) do
		if (IsMonster(v)==1) then
			local tact= GetTact(TACT_PUSHBACK,v)
			local target =GetV(V_TARGET,v)
			if (tact==2 or (tact==1 and IsFriendOrSelf(target)==1))then
				local dist = GetDistanceA(target,v)
				TraceAI("Pushback: "..dist)
				if (dist <= AutoPushbackThreshold and dist~=-1) then
					TraceAI("Inimigos próximos: usando habilidade de empurrão")
					local skill,level=GetPushbackSkill(MyID)
					if (skill<=0) then
						UseAutoPushback=0
					elseif (GetV(V_SP,myid) >= GetSkillInfo(skill,3,level) and GetV(V_SKILLATTACKRANGE,MyID,skill) >= GetDistanceA(myid,v)) then
						DoSkill(skill,level,v)
						return
					end
					break
				end
			end
		elseif (IsFriendOrSelf(v)==0 and PVPmode ~=0) then
			local tact= GetPVPTact(TACT_PUSHBACK,v)
			local target =GetV(V_TARGET,v)
			if (tact==2 or (tact==1 and IsFriendOrSelf(target)==1))then
				local dist = GetDistanceA(target,v)
				if (dist <= AutoPushbackThreshold and dist~=-1) then
					TraceAI("Inimigos próximos: usando habilidade de empurrão")
					local skill,level=GetPushbackSkill(MyID)
					if (skill<=0) then
						UseAutoPushback=0
					elseif (GetV(V_SP,myid) >= GetSkillInfo(skill,3,level) and GetV(V_SKILLATTACKRANGE,MyID,skill) >= GetDistanceA(myid,v)) then
						DoSkill(skill,level,v)
						return
					end
					break
				end
			end
		end
	end
	return 1
end


--####################
--### Ajuste de Kiting (DoKiteAdjust) ###
--####################

function DoKiteAdjust(myid,enemy)
	local step
	local target=GetV(V_TARGET,enemy)
	if (IsFriend(target)==1 or target==MyID) then
		step=KiteStep
	else
		step=KiteParanoidStep
	end
	local x,y=GetV(V_POSITION,myid)
	local ox,oy=GetV(V_POSITION,GetV(V_OWNER,myid))
	local ex,ey=GetV(V_POSITION,enemy)
	local xoptions ={[2]=1,[0]=1,[1]=1}
	local yoptions ={[2]=1,[0]=1,[1]=1}
	local xdirection,ydirection=0,0
	if (x > ex) then
		xoptions[2]=0
	elseif (x < ex) then
		xoptions[1]=0
	else
		yoptions[0]=0
	end
	if (y > ey) then
		yoptions[2]=0
	elseif (y < ey) then
		yoptions[1]=0
	else
		xoptions[0]=0
	end
	if (ox > x) then
		if (xoptions[1]==1) then
			xdirection=1
		elseif (xoptions[0]==1) then
			xdirection=0
		elseif (xoptions[2]==1 and (ox-x+step) <= KiteBounds) then
			xdirection=-1
		elseif	(ey < y) then
			xdirection=0
		else
			xdirection=1
		end
	else
		if (xoptions[2]==1) then
			xdirection=-1
		elseif (xoptions[0]==1) then
			xdirection=0
		elseif (xoptions[1]==1 and (x-ox+step) <= KiteBounds) then
			xdirection=1
		elseif	(ey > y) then
			xdirection=0
		else
			xdirection=-1
		end
	end
	if (oy > y) then
		if (yoptions[1]==1) then
			ydirection=1
		elseif (yoptions[0]==1 and xdirection~=0) then
			ydirection=0
		elseif (yoptions[2]==1 and (oy-y+step) <= KiteBounds) then
			ydirection=-1
		elseif	(ex > x and xdirection~=0) then
			ydirection=0
		else
			ydirection=1
		end
	else
		if (yoptions[2]==1) then
			ydirection=-1
		elseif (yoptions[0]==1 and xdirection~=0) then
			ydirection=0
		elseif (yoptions[1]==1 and (y-oy+step) <= KiteBounds) then
			ydirection=1
		elseif	(ex < x and xdirection~=0) then
			ydirection=0
		else
			ydirection=-1
		end
	end
	TraceAI("Kiting na direção "..xdirection..","..ydirection.."")
	MyDestX=x+step*xdirection
	MyDestY=y+step*ydirection
	Move(myid,MyDestX,MyDestY)
end

function FailSkillUse(mode)
	if AureumOnSkillFail ~= nil then AureumOnSkillFail(mode) end
	local modex=mode
	local isPlayerMode = (mode~=nil and IsPlayer(mode)==1)
	if isPlayerMode then
		mode=13
	end
	if mode~=nil then
		if SkillFailCount[mode]==nil then
			SkillFailCount[mode]=0
		end
		local retryLimit = SkillRetryLimit[mode] or 0
		if SkillFailCount[mode] < retryLimit then
			if isPlayerMode then
				PKFriendsTimeout[modex]=1
			elseif mode == -1 then -- estado de ataque
				MySkillUsedCount=math_max(0,MySkillUsedCount-1)
			elseif mode==1 then
				GuardTimeout=1
			elseif mode==2 then
				QuickenTimeout=1
			elseif mode==3 then
				MagTimeout=1
			elseif mode==4 then
				SOffensiveTimeout=1
			elseif mode==5 then
				SDefensiveTimeout=1
			elseif mode==6 then
				SOwnerBuffTimeout=1
			elseif mode==7 then
				SightTimeout=1
			elseif mode==9 then
				ProvokeOwnerTimeout=1
			elseif mode==10 then
				SteinWandTimeout = 1
			elseif mode==11 then
				OffensiveOwnerTimeout = 1
			elseif mode==12 then
				DefensiveOwnerTimeout = 1
			elseif mode==13 then
				OtherOwnerTimeout = 1
			else
				OnFailUnknownMode(mode)
			end
			TraceAI("Falha na conjuração detectada: Modo "..mode.." tentativas falhas "..SkillFailCount[mode].." - tentando novamente")
			if LogEnable["AAI_SKILLFAIL"]==1 then
				logappend("AAI_SKILLFAIL","Falha na conjuração detectada: Modo "..mode.." tentativas falhas "..SkillFailCount[mode].." - tentando novamente")
			end
			SkillFailCount[mode]=SkillFailCount[mode]+1
		elseif mode~=0 then
			TraceAI("Falha na conjuração atingiu limite de tentativas: Modo "..mode.." tentativas falhas "..SkillFailCount[mode])
			if LogEnable["AAI_SKILLFAIL"]==1 then
				logappend("AAI_SKILLFAIL","Falha na conjuração atingiu limite de tentativas: Modo "..mode.." tentativas falhas "..SkillFailCount[mode])
			end
			SkillFailCount[mode]=0
		end
	end
	AutoSkillTimeout = 1
	AutoSkillCastTimeout = 1
	if AutoSkillCooldown[CastSkill]~=nil then
		AutoSkillCooldown[CastSkill]=1
	end
	CastSkill=0
	CastSkillLevel=0
	CastSkillMode=0
	CastSkillTime=0
	CastSkillState=0
end

--########################
--### Função Principal da IA ###
--########################

function AI(myid)
	MyID = myid
	local now = GetTick()
	if LastAITime==now then -- Evita executar a IA duas vezes no mesmo tick.
		TraceAI("Chamada duplicada de AI() no mesmo tick bloqueada")
		return
	else
		if now < LastAITime then
			-- Trata reinício (wraparound 32-bit) de GetTick()
			ResetEnemyPos()
			LastAIDelay = 0
		else
			if LastAITime + 400 < now and LastAITime > 10 then
				TraceAI("Ticks de IA perdidos. Última chamada há "..(LastAITime-now).." ms")
				if LogEnable["AAI_SKILLFAIL"]==1 then
					logappend("AAI_SKILLFAIL", "Ticks de IA perdidos. Última chamada há "..(LastAITime-now).." ms")
				end
				ResetEnemyPos() -- Limpa histórico de posição quando há atraso entre ticks
			end
			LastAIDelay=now-LastAITime
		end
		LastAITime=now
	end
	if DoneInit == 0 then
		doInit(myid)
	end
	local owner = GetV(V_OWNER,myid)
	local isHomun = IsHomun(myid)
	local myHomunType = 0
	if isHomun == 1 then
		myHomunType = GetV(V_HOMUNTYPE,myid)
	end
	if AggressiveRelogTracking==1 then
		local OutFile
		if isHomun==1 then
			OutFile=io_open(AggressiveRelogPath.."H_"..owner.."Time.lua","w")
		else
			OutFile=io_open(AggressiveRelogPath.."M_"..owner.."Time.lua","w")
		end
		if OutFile~=nil then
			OutFile:write("LastAITime_ART="..LastAITime)
			OutFile:close()
		else
			TraceAI("Falha ao atualizar arquivo de tempo do AggressiveRelogTracking")
			logappend("AAI_ERROR","Falha ao atualizar arquivo de rastreamento de relog para dono "..owner)
		end
	end
	OnAIstart()
	-- ### AMIZADE AUTOMÁTICA ###
	-- Salva o ID em arquivo para que o homúnculo/assistente parceiro o reconheça
	-- Executado aqui pois o cliente só informa o MyID ao chamar AI()
	-- Executa apenas uma vez por sessão
	if (NeedToDoAutoFriend==1 and NewAutoFriend==1) then
		TraceAI("Now it's time para do the autofriend")
		local OutFile
		if (isHomun==1) then
			OutFile=io_open(ConfigPath.."data/H_"..owner..".txt","w")
		else
			OutFile=io_open(ConfigPath.."data/M_"..owner..".txt","w")
		end
		if OutFile~=nil then
			OutFile:write (myid)
			OutFile:close()
		else
			TraceAI("Falha ao criar arquivo de amizade automática.")
			logappend("AAI_ERROR","Falha ao criar arquivo de amizade automática para dono "..owner)
		end
		NeedToDoAutoFriend=0
	end

	--### MANUTENÇÃO E VALIDAÇÕES ###

	-- Proteção contra timeouts corrompidos muito distantes no futuro (valores anômalos de GetTick()).
	if GuardTimeout-now > 350000 then
		logappend("AAI_ERROR","GuardTimeout anômalo: "..GuardTimeout.." tempo atual: "..now)
		GuardTimeout=1
	end
	if MagTimeout-now > 350000 then
		logappend("AAI_ERROR","MagTimeout anômalo: "..MagTimeout.." tempo atual: "..now)
		MagTimeout=1
	end
	if QuickenTimeout-now > 1205000 then
		logappend("AAI_ERROR","QuickenTimeout anômalo: "..QuickenTimeout.." tempo atual: "..now)
		QuickenTimeout=1
	end
	if SOffensiveTimeout-now > 350000 then
		logappend("AAI_ERROR","SOffensiveTimeout anômalo: "..SOffensiveTimeout.." tempo atual: "..now)
		SOffensiveTimeout=1
	end
	if SDefensiveTimeout-now > 350000 then
		logappend("AAI_ERROR","SDefensiveTimeout anômalo: "..SDefensiveTimeout.." tempo atual: "..now)
		SDefensiveTimeout=1
	end
	if SOwnerBuffTimeout-now > 6000000 then
		logappend("AAI_ERROR","SOwnerBuffTimeout anômalo: "..SOwnerBuffTimeout.." tempo atual: "..now)
		SOwnerBuffTimeout=1
	end
	if OffensiveOwnerTimeout-now > 6000000 then
		logappend("AAI_ERROR","OffensiveOwnerTimeout anômalo: "..OffensiveOwnerTimeout.." tempo atual: "..now)
		OffensiveOwnerTimeout=1
	end
	if DefensiveOwnerTimeout-now > 6000000 then
		logappend("AAI_ERROR","DefensiveOwnerTimeout anômalo: "..DefensiveOwnerTimeout.." tempo atual: "..now)
		DefensiveOwnerTimeout=1
	end
	if OtherOwnerTimeout-now > 6000000 then
		logappend("AAI_ERROR","OtherOwnerTimeout anômalo: "..OtherOwnerTimeout.." tempo atual: "..now)
		OtherOwnerTimeout=1
	end
	local curMaxSP = GetV(V_MAXSP,MyID)
	if MyMaxSP~=curMaxSP then
		AdjustCapriceLevel()
		MyMaxSP=curMaxSP
	end
	if AIInitTick==0 or AIInitTick==1 or AIInitTick==nil then
		AIInitTick=now
	end
	FastChangeCount = 0
	--### Cálculo de SP para UseSmartBulwark:
	if UseSmartBulwark==1 then
		MyBuffSPCost=0
		for k,v in pairs(MyBuffSPCosts) do
			MyBuffSPCost=MyBuffSPCost+v
		end
	end

	--### COLETA DE DADOS DO MAPA ###
	for k,v in pairs(Unreachable) do
		local kmotion = GetV(V_MOTION,k)
		if (IsOutOfSight(myid,k)==true or kmotion==MOTION_DEAD or (IsFriendOrSelf(GetV(V_TARGET,k))==1 and kmotion~=MOTION_STAND)) then
			Unreachable[k]=nil
			TraceAI("Marcando alvo como alcançável: "..k)
		end
	end

	-- Leitura e histórico de posições
	local x,y=GetV(V_POSITION,MyID)
	local ox,oy=GetV(V_POSITION,owner)
	local ex,ey=0,0
	if MyEnemy ~= 0 then
		ex,ey=GetV(V_POSITION,MyEnemy)
	end
	local myMotion = GetV(V_MOTION,MyID)
	-- Detecta inicialização ou teleporte (Asa de Mosca / Teleporte no mesmo mapa: salto > 8 células em 1 tick).
	-- Sincroniza o histórico imediatamente para evitar 10 ticks (~1,5s) preso em MobileAggroDist!
	local isTeleportJump = (ox ~= nil and ox > 0 and OwnerPosX[1] ~= 0 and (math_abs(ox - OwnerPosX[1]) > 8 or math_abs(oy - OwnerPosY[1]) > 8))
	if ox ~= nil and ox > 0 and (OwnerPosX[10] == 0 or isTeleportJump) then
		for v=1,10 do
			OwnerPosX[v] = ox
			OwnerPosY[v] = oy
			if x ~= nil and x > 0 then
				MyPosX[v] = x
				MyPosY[v] = y
			end
		end
		ResetEnemyPos()
		AureumBioExpTimeout = 0
		AureumSBR44Timeout = 0
		AureumSpiritAtkTimeout = 0
		AureumSpiritProvokeUntil = {}
		PvpIgnoreUntil = {}
		PvpRejectedStreak = 0
		PvpMapPauseUntil = 0
		if isTeleportJump and (MyState == CHASE_ST or MyState == ATTACK_ST or MyState == FOLLOW_ST or MyState == IDLEWALK_ST) then
			MyState = IDLE_ST
			MyEnemy = 0
			MySkill = 0
			MyDestX, MyDestY = 0, 0
		end
		TraceAI("Teleporte/spawn detectado ("..ox..","..oy.."): histórico sincronizado para aggro imediato.")
	end
	for v=10,2,-1 do
		MyASAPBuffs[v],MyPosX[v],MyPosY[v],OwnerPosX[v],OwnerPosY[v],EnemyPosX[v],EnemyPosY[v],MyMotions[v],MyStates[v],MyEnemies[v]=MyASAPBuffs[v-1],MyPosX[v-1],MyPosY[v-1],OwnerPosX[v-1],OwnerPosY[v-1],EnemyPosX[v-1],EnemyPosY[v-1],MyMotions[v-1],MyStates[v-1],MyEnemies[v-1]
	end
	MyPosX[1],MyPosY[1],OwnerPosX[1],OwnerPosY[1],EnemyPosX[1],EnemyPosY[1],MyMotions[1],MyStates[1],MyEnemies[1]=x,y,ox,oy,ex,ey,myMotion,MyState,MyEnemy
	if MyState==PROVOKE_ST then
		MyASAPBuffs[1]=MyASAPBuffs[2]
	else
		MyASAPBuffs[1]=0
	end
	if x~=MyPosX[2] or y~=MyPosY[2] then
		LastMovedTime=now
	end
	-- Pré-processamento da lista de atores
	local actors=GetActors() or {}
	Actors={}
	OldPlayers=Players
	Players={}
	Monsters={}
	Summons={}
	Retainers={}
	Targets={}
	TakenCells={} -- Detecção de células ocupadas
	local tMobID=""
	TankMonsterCount=0
	BossPresent=0
	BossTargetID=0
	local seralegionCount=0
	SeraLegionList=""
	local seralegionActive=0
	local seralegionBugged=0
	local logActors = (LogEnable["AAI_ACTORS"]==1)
	local isSera = (myHomunType==SERA)
	for i,v in ipairs(actors) do
		local vx,vy = GetV(V_POSITION,v)
		TakenCells[vx.."_"..vy]=1
		local isMon = IsMonster(v)
		if AAIActors[v]~=1 then
			if logActors then
				if isHomun==1 then
					logappend("AAI_ACTORS","Actor "..v.." type "..GetV(V_HOMUNTYPE,v).." em "..vx..","..vy.." Is M="..isMon)
				else
					logappend("AAI_ACTORS","Actor "..v.." mertype "..GetV(V_MERTYPE,v).." em "..vx..","..vy.." Is M="..isMon)
				end
			end
			AAIActors[v]=1
		end
		local vmotion = GetV(V_MOTION,v)
		local vtype = nil
		if isHomun==1 or isMon==1 then
			vtype = GetV(V_HOMUNTYPE,v)
		end
		if vtype==1102 and vx==174 and vy==33 and vmotion==MOTION_STAND then
			-- Ignora a Bathory NPC do Grupo do Éden
		else
			-- Verificação inline de alcance de visão reutilizando posições já consultadas
			local inSight = (x ~= -1 and vx ~= -1 and myid ~= -1 and v ~= -1 and math_abs(x - vx) <= 20 and math_abs(y - vy) <= 20)
			if inSight then
				Actors[v]=1
				if isSera and vtype~=nil and vtype > 2157 and vtype < 2161 then
					seralegionCount=seralegionCount+1
					SeraLegionList=SeraLegionList..v.." "
					if vmotion==MOTION_STAND and math_max(math_abs(x - vx), math_abs(y - vy)) > 3 then
						seralegionBugged=seralegionBugged+1
					else
						seralegionActive=seralegionActive+1
					end
				end
				local isPlayerAct = IsPlayerActor(v)
				if (isMon~=1 and isPlayerAct==1 and v ~= MyID) then
					Players[v]=1
					if MyFriends[v]==FRIEND and owner~=v then -- Recém-apareceu na tela
						if OldPlayers[v]~=1 or AggressiveAutofriend==1 then
							local newfriendhidfile=io_open(ConfigPath.."data/H_"..v..".txt","r")
							local newfriendmidfile=io_open(ConfigPath.."data/M_"..v..".txt","r")
							TraceAI("Novo amigo na tela, verificando H_ID "..v)
							if newfriendhidfile~=nil then
								TraceAI("H_ID encontrado "..v)
								local newfriendhid=tonumber(newfriendhidfile:read("*line"))
								if newfriendhid~=nil then
									TraceAI("h_id: "..newfriendhid)
									MyFriends[newfriendhid]=RETAINER
								end
								newfriendhidfile:close()
							end
							if newfriendmidfile~=nil then
								TraceAI("Novo amigo na tela, verificando M_ID "..v)
								local newfriendmid=tonumber(newfriendmidfile:read("*line"))
								TraceAI("M_ID encontrado "..v)
								if newfriendmid~=nil then
									TraceAI("m_id: "..newfriendmid)
									MyFriends[newfriendmid]=RETAINER
								end
								newfriendmidfile:close()
							end
						end
					end
				elseif isMon==1 and isPlayerAct==1 then
					-- Jogador rival marcado como hostil pelo servidor (Bandeira de Facções / @pk / PvP / GdE)
					if v ~= MyID and v ~= owner then
						Players[v]=1
					end
				elseif isMon==1 then
					if LiveMobID == 1 and isHomun==1 then
						tMobID=tMobID.."MobID["..v.."]="..(vtype or GetV(V_HOMUNTYPE,v)).."\n"
					end
					Monsters[v]=1
					if (v < MagicNumber) then
						Summons[v]=1
					end
					if (AutoDetectPlant==1 and IsActive[v]~=1 and isHomun~=1) then
						-- Em clientes modernos onde o ID real do monstro (>=1000) é conhecido,
						-- plantas já são filtradas via M_Tactics; não oculta monstros comuns parados!
						if (vtype ~= nil and vtype >= 1000) then
							IsActive[v]=1
						elseif (vmotion==MOTION_STAND or vmotion==MOTION_DAMAGE or vmotion==MOTION_DEAD) then
							IsActive[v]=0
						else
							IsActive[v]=1
						end
					end
					local vtarg = GetV(V_TARGET,v)
					local vtact = GetTact(TACT_BASIC,v)
					if (vtact==TACT_TANK and vtarg==MyID) then
						TankMonsterCount=TankMonsterCount+1
					end
					local motionclass=MotionClassLU[vmotion]
					if motionclass==nil then
						motionclass=3
					end
					if (motionclass~=-1 and (IsActive[v]==1 or AutoDetectPlant~=1 or isHomun==1)) then
						local isMVP = (vtact == TACT_ATTACK_TOP)
						if isMVP and (DynamicBossMode == 1 or AvoidMVPMode >= 1) then
							BossPresent = 1
							if BossTargetID == 0 then
								BossTargetID = v
							end
						end
						if not (AvoidMVPMode == 2 and isMVP) then
							Targets[v]={motionclass,GetTargetClass(vtarg)}
						end
					end
				elseif (v < MagicNumber) then
					Retainers[v]=1
				end
			end
		end
	end
	if LiveMobID == 1 and isHomun==1 and tMobID ~="" and tMobID ~= LastMobIDStr then
		local midoutfile=io_open(AggressiveRelogPath.."MobID.lua","w")
		if midoutfile~=nil then
			midoutfile:write(tMobID)
			midoutfile:close()
			LastMobIDStr = tMobID
		else
			TraceAI("Falha ao atualizar MobID - verifique permissões ou AggressiveRelogPath.")
			logappend("AAI_ERROR","Falha ao atualizar arquivo MobID do dono "..owner)
		end
	end
	if LiveMobID == 1 and isHomun==0 then
		MobID={}
		if not pcall(function () dofile(AggressiveRelogPath.."MobID.lua") end) then
			logappend("AAI_ERROR", "Falha ao carregar MobID de "..AggressiveRelogPath.."MobID.lua")
		end
	end
	if isSera then
		for t=5,2,-1 do
			SeraLegionTotalHist[t]=SeraLegionTotalHist[t-1]
			SeraLegionBugHist[t]=SeraLegionBugHist[t-1]
		end
		SeraLegionTotalHist[1]=seralegionCount
		SeraLegionBugHist[1]=seralegionBugged
		SeraLegionCount=math_max(SeraLegionTotalHist[1],SeraLegionTotalHist[2],SeraLegionTotalHist[3],SeraLegionTotalHist[4],SeraLegionTotalHist[5])
		SeraLegionBugged=math_min(SeraLegionBugHist[1],SeraLegionBugHist[2],SeraLegionBugHist[3],SeraLegionBugHist[4],SeraLegionBugHist[5])
		SeraLegionActive=SeraLegionCount-SeraLegionBugged
		if SeraLegionCount==0 and now > AutoSkillTimeout and now < AutoSkillCooldown[MH_SUMMON_LEGION] then
			-- Sem insetos vivos durante cooldown: cast falhou ou foram mortos
			AutoSkillCooldown[MH_SUMMON_LEGION]=1
			TraceAI("Legião da Sera: cooldown cancelado (nenhum inseto presente)")
		elseif SeraLegionBugged > 2 then
			AutoSkillCooldown[MH_SUMMON_LEGION]=1
			TraceAI("Legião da Sera: cooldown cancelado (insetos travados)")
		end
	end
	if PVPmode ~= nil and PVPmode >= 1 then
		local ownerTarget = GetV(V_TARGET, owner)
		for k,v in pairs(Players) do
			if k ~= owner and k ~= MyID and IsFriendOrSelf(k) == 0 and IsPlayerActor(k) == 1 then
				local pmotion = GetV(V_MOTION,k)
				if pmotion ~= MOTION_DEAD then
					local pisMon = IsMonster(k)
					local ptarg = GetV(V_TARGET,k)
					local attackingUs = (ptarg == owner or ptarg == MyID or IsFriend(ptarg) == 1)
					local ownerTargeting = (ownerTarget == k)
					local shouldEngage = false
					if PVPmode == 1 then
						-- Modo 1 (Defesa / Revidar): só ataca se o rival atacar você/homúnculo/amigo ou se você mirar nele
						shouldEngage = (attackingUs or ownerTargeting)
					else
						-- Modo 2 (Agressivo): ataca qualquer rival na tela proativamente (com pausa automática para aliados/cidade)
						local ignoredUntil = PvpIgnoreUntil[k] or 0
						local proactiveOK = (now >= ignoredUntil and now >= PvpMapPauseUntil)
						shouldEngage = (pisMon==1 or attackingUs or ownerTargeting or proactiveOK)
					end
					if isHomun==1 then
						TraceAI("PVP Facções (modo "..PVPmode.."): Jogador "..k.." ("..(GetV(V_HOMUNTYPE,k) or 0)..") Animação: "..FormatMotion(pmotion).." Hostil? "..pisMon)
					else
						TraceAI("PVP Facções (modo "..PVPmode.."): Jogador "..k.." Animação: "..FormatMotion(pmotion).." Hostil? "..pisMon)
					end
					if shouldEngage then
						Targets[k] = {MotionClassLU[pmotion] or 3, GetTargetClass(ptarg)}
					end
				end
			end
		end
	end

	-- Nova rotina de amizade automática entre homúnculo e assistente
	if (NewAutoFriend==1 and AssumeHomun==1) then
		local friendedOK=0
		local retainercount=0
		for k,v in pairs(Retainers) do
			if (k~=MyID) then
				retainercount=retainercount+1
				if (MyFriends[k]==2) then
					friendedOK=1
				end
			end
		end
		if (retainercount > 0 and friendedOK==0 and now >= LastAutoFriendCheck + 2000) then
			LastAutoFriendCheck = now
			local InFile
			if (isHomun==1) then
				InFile=io_open(ConfigPath.."data/M_"..owner..".txt","r")
			else
				InFile=io_open(ConfigPath.."data/H_"..owner..".txt","r")
			end
			if InFile~=nil then
				local retainerid=tonumber(InFile:read("*a"))
				InFile:close()
				if (retainerid ~= nil) then
					MyFriends[retainerid]=2
				end
			end
		end
	end
	-- Monitor de SP e falhas de conjuração
	local clearcastskill=0  -- 1 = conjuração confirmada, 2 = falha detectada
	local sp = GetV(V_SP,MyID)
	local logSkillFail = (LogEnable["AAI_SKILLFAIL"]==1)
	if CastSkill~=0 then
		local castskillold = CastSkill
		local castskilloldlvl = CastSkillLevel -- Guarda skill/nível para o monitor de SP abaixo
		local fixedCast = GetSkillInfo(CastSkill,4,CastSkillLevel)
		local varCast = GetSkillInfo(CastSkill,5,CastSkillLevel)
		local skillcastingtime = fixedCast + varCast*CastTimeRatio
		if logSkillFail then
			logappend("AAI_SKILLFAIL", "Monitor de conjuração ativo: "..FormatSkill(CastSkill,CastSkillLevel).."mode"..CastSkillMode.."delay "..LastAIDelay.." motion "..myMotion)
		end
		if fixedCast + varCast == 0 then
			if LastAIDelay > 500 then
				-- Conjuração bem-sucedida
				TraceAI("Monitor de delay: conjuração confirmada - modo "..CastSkillMode.." skill "..FormatSkill(CastSkill,CastSkillLevel).." LastAIDelay "..LastAIDelay)
				if logSkillFail then
					logappend("AAI_SKILLFAIL","Conjuração confirmada - modo "..CastSkillMode.." skill "..FormatSkill(CastSkill,CastSkillLevel).." LastAIDelay "..LastAIDelay)
				end
				clearcastskill=1
				LastASAPTargBuffTime	=0
				LastASAPTargBuffTarg	=0
				LastASAPTargBuffMode	=0
			elseif now - CastSkillTime > 1000 then
				-- Sem sinal de cast instantâneo após 1s: considera falha
				TraceAI("Monitor de delay: sem sinal de cast instantâneo após 1s (falha) - modo "..CastSkillMode.." skill "..FormatSkill(CastSkill,CastSkillLevel))
				if logSkillFail then
					logappend("AAI_SKILLFAIL", "Sem sinal de cast instantâneo após 1s (falha) - modo "..CastSkillMode.." skill "..FormatSkill(CastSkill,CastSkillLevel))
				end
				clearcastskill=2
			end
		else
			if myMotion==MOTION_CASTING then
				CastSkillState=1
			elseif CastSkillState>0 then
				if LastAIDelay > 220 then
					-- Conjuração bem-sucedida
					if CastSkillMode==8 then
						if EleanorMode==1 then
							EleanorMode=0
						else
							EleanorMode=1
						end
						UpdateTimeoutFile()
					end
					TraceAI("Monitor de delay: conjuração confirmada via delay - modo "..CastSkillMode.." skill "..FormatSkill(CastSkill,CastSkillLevel).." LastAIDelay "..LastAIDelay)
					if logSkillFail then
						logappend("AAI_SKILLFAIL","Conjuração confirmada via delay - modo "..CastSkillMode.." skill "..FormatSkill(CastSkill,CastSkillLevel).." LastAIDelay "..LastAIDelay)
					end
					clearcastskill=1
				else
					CastSkillState=CastSkillState+1
					if CastSkillState > 2 then
						local flinch=0
						for v=1,10,1 do
							if MyMotions[v]==MOTION_DAMAGE then
								flinch=1
								break
							end
						end
						-- Habilidades de solo não são interrompíveis por dano
						if (flinch==1 and GetSkillInfo(CastSkill,7,CastSkillLevel)~=2) then
							TraceAI("Monitor de delay: conjuração interrompida - modo "..CastSkillMode.." skill "..FormatSkill(CastSkill,CastSkillLevel).." flinch: "..flinch.." conclusão prevista: "..(skillcastingtime + CastSkillTime))
							if logSkillFail then
								logappend("AAI_SKILLFAIL", "Conjuração interrompida - modo "..CastSkillMode.." skill "..FormatSkill(CastSkill,CastSkillLevel).." flinch: "..flinch.." conclusão prevista: "..(skillcastingtime + CastSkillTime))
							end
							clearcastskill=2
						else
							TraceAI("Monitor de delay: conjuração concluída sem interrupção - modo "..CastSkillMode.." skill "..FormatSkill(CastSkill,CastSkillLevel).." LastAIDelay "..LastAIDelay)
							if logSkillFail then
								logappend("AAI_SKILLFAIL","Conjuração concluída sem interrupção - modo "..CastSkillMode.." skill "..FormatSkill(CastSkill,CastSkillLevel).." LastAIDelay "..LastAIDelay)
							end
							clearcastskill=1
						end
					end
				end
			else -- CastSkillState == 0: ainda não iniciou cast, verifica se passou direto
				if LastAIDelay > 220 then
					-- Conjuração bem-sucedida
					if CastSkillMode==8 then
						if EleanorMode==1 then
							EleanorMode=0
						else
							EleanorMode=1
						end
						UpdateTimeoutFile()
					end
					TraceAI("Monitor de delay: conjuração confirmada - modo "..CastSkillMode.." skill "..FormatSkill(CastSkill,CastSkillLevel).." LastAIDelay "..LastAIDelay)
					if logSkillFail then
						logappend("AAI_SKILLFAIL","Conjuração confirmada - modo "..CastSkillMode.." skill "..FormatSkill(CastSkill,CastSkillLevel).." LastAIDelay "..LastAIDelay)
					end
					clearcastskill=1
				elseif now - CastSkillTime > 1000 then
					TraceAI("Monitor de delay: sem sinal de conjuração após 1s (falha) - modo "..CastSkillMode.." skill "..FormatSkill(CastSkill,CastSkillLevel))
					if logSkillFail then
						logappend("AAI_SKILLFAIL", "Sem sinal de conjuração após 1s (falha) - modo "..CastSkillMode.." skill "..FormatSkill(CastSkill,CastSkillLevel))
					end
					clearcastskill=2
				end
			end
		end
		-- Monitor de consumo e regeneração de SP
		local skillCost = GetSkillInfo(castskillold,3,castskilloldlvl)
		if sp-MyLastSP == RegenTick[1] - skillCost or MyLastSP - sp == skillCost then
			TraceAI("Monitor de SP: conjuração confirmada - modo "..CastSkillMode.." skill "..FormatSkill(CastSkill,CastSkillLevel).." LastAIDelay "..LastAIDelay)
			if logSkillFail then
				logappend("AAI_SKILLFAIL","Conjuração confirmada por consumo de SP - modo "..CastSkillMode.." skill "..FormatSkill(CastSkill,CastSkillLevel).." LastAIDelay "..LastAIDelay)
			end
			clearcastskill=1
			if sp-MyLastSP == RegenTick[1] - skillCost then
				LastSPTime=now
			end
		elseif MyLastSP<= sp then
			if sp-MyLastSP==RegenTick[1] and RegenTick[1]~=0 then
				LastSPTime=now
			end
		end
	else
		local spDelta = sp - MyLastSP
		if spDelta == RegenTick[1] and RegenTick[1]~=0 then
			LastSPTime=now
		elseif spDelta > 100 then
			-- Ignora salto alto de SP (poção/suporte do dono)
		elseif spDelta > 0 and spDelta ~= RegenTick[1] then
			LastSPTime=now
			if spDelta > math_floor(curMaxSP/100)+3 then -- Possível tick natural de regeneração de SP
				RegenTick[2][3]=RegenTick[2][2]
				RegenTick[2][2]=RegenTick[2][1]
				RegenTick[2][1]=spDelta
				if RegenTick[2][1]==spDelta and RegenTick[2][2]==spDelta and RegenTick[2][3]==spDelta then
					RegenTick[1]=spDelta
					TraceAI("Monitor de SP: novo tick de regeneração detectado: "..RegenTick[1])
					if logSkillFail then
						logappend("AAI_SKILLFAIL","Novo tick de regeneração de SP definido: "..RegenTick[1])
					end
					UpdateTimeoutFile()
				end
			end
		end
	end
	if clearcastskill==1 then
		if (CastSkill==MH_CBC or CastSkill==MH_EQC or CastSkill==MH_TINDER_BREAKER) then
			EleanorMode=0 -- modo agarrão (grappler)
			UpdateTimeoutFile()
		elseif (CastSkill==MH_SONIC_CLAW or CastSkill==MH_SILVERVEIN_RUSH or CastSkill==MH_MIDNIGHT_FRENZY) then
			EleanorMode=1
			UpdateTimeoutFile()
		end
		SkillFailCount[CastSkillMode]=0
		-- Modo contínuo de Lava Slide
		if (LavaSlideMode==4 and CastSkill==MH_LAVA_SLIDE) then
			SightTimeout=now+500
		end
		CastSkill=0
		CastSkillLevel=0
		CastSkillMode=0
		CastSkillTime=0
		CastSkillState=0
	elseif clearcastskill==2 then
		FailSkillUse(CastSkillMode)
	end
	MyLastSP=sp
	--### PROCESSAMENTO DE COMANDOS ###
	local msg	= GetMsg (myid)			-- comando imediato
	local rmsg	= GetResMsg (myid)		-- comando reservado

	if msg~=nil and msg[1] == NONE_CMD then
		if rmsg~=nil and rmsg[1] ~= NONE_CMD then
			if List.size(ResCmdList) < 10 then
				List.pushright (ResCmdList,rmsg)
			end
		end
	elseif msg~=nil then
		List.clear (ResCmdList)	-- Novo comando recebido: limpa fila de comandos reservados
		ProcessCommand (msg)	-- Processa comando imediato
	end


	OnAImiddle()

	--### PROTEÇÃO PÓS-TELEPORTE / MODO FURTIVO CONTRA MVP (AvoidMVPMode == 1) ###
	-- Ao detectar qualquer MVP vivo na tela, congela totalmente ações automáticas
	-- (sem andar, atacar, curar ou buffar) para não quebrar a invulnerabilidade de teleporte.
	if AvoidMVPMode == 1 and BossPresent == 1 then
		if MyState == IDLE_ST or MyState == FOLLOW_ST or MyState == CHASE_ST or MyState == ATTACK_ST or MyState == IDLEWALK_ST or MyState == TANK_ST or MyState == TANKCHASE_ST or MyState == PROVOKE_ST then
			MyState = IDLE_ST
			MyEnemy = 0
			MySkill = 0
			MyDestX, MyDestY = 0, 0
			TraceAI("AvoidMVPMode=1: MVP detectado na tela ("..BossTargetID..") - congelando para preservar proteção pós-teleporte.")
			OnAIEnd()
			return
		end
	end

	--### PROTEÇÃO DE LEALDADE / MODO SOBREVIVÊNCIA (SurvivalRetreatHP) ###
	-- Quando o HP do homúnculo/assistente cai abaixo de SurvivalRetreatHP%, recua para
	-- junto do dono, prioriza autocura/defesa e evita atacar até recuperar SurvivalResumeHP%.
	if SurvivalRetreatHP > 0 then
		local curHPPct = HPPercent(MyID)
		local resumePct = SurvivalResumeHP
		if resumePct <= SurvivalRetreatHP then
			resumePct = math_min(95, SurvivalRetreatHP + 25)
		end
		if SurvivalMode == 0 and curHPPct > 0 and curHPPct <= SurvivalRetreatHP then
			SurvivalMode = 1
			TraceAI("SurvivalRetreatHP: HP crítico ("..curHPPct.."% <= "..SurvivalRetreatHP.."%) - ativando recuo de sobrevivência!")
		elseif SurvivalMode == 1 and curHPPct >= resumePct then
			SurvivalMode = 0
			if MyState == FOLLOW_ST then
				MyState = IDLE_ST
			end
			TraceAI("SurvivalRetreatHP: HP recuperado ("..curHPPct.."% >= "..resumePct.."%) - retornando ao combate.")
		end
		if SurvivalMode == 1 then
			if MyState == IDLE_ST or MyState == FOLLOW_ST or MyState == CHASE_ST or MyState == ATTACK_ST or MyState == IDLEWALK_ST or MyState == TANK_ST or MyState == TANKCHASE_ST or MyState == PROVOKE_ST then
				MyEnemy = 0
				MySkill = 0
				MyState = FOLLOW_ST
				if isHomun == 1 and UseAutoHeal ~= 0 then
					if DoHealingTasks(MyID) == 1 then
						OnAIEnd()
						return
					end
				end
				if GetDistanceFromOwner(MyID) > (FollowStayBack + 1) then
					BetterMoveToOwner(MyID, FollowStayBack)
				else
					DoAutoBuffs(3)
				end
				OnAIEnd()
				return
			end
		end
	else
		SurvivalMode = 0
	end

	--### TRATAMENTO DE EMERGÊNCIAS ###

	-- Rotina de fuga automática (H_Avoid.lua)
	if (isHomun==1 and UseAvoid==1 and (now-AIInitTick) > 5000) then
		for i,v in ipairs(actors) do
			if MyAvoid[GetV(V_HOMUNTYPE,v)]==1 then
				os_exit()
			end
		end
	end
	if UseAutoHeal==1 then
		if DoHealingTasks(MyID) == 1 then
			return
		end
	end

	-- Evita que o homúnculo/assistente fique para trás
	-- Ativado apenas em situações críticas (fora de MoveBounds)
	-- Nos demais casos, IDLE_ST gerencia o retorno

	local dist2owner=GetDistanceRect(MyID,owner)
	if (MyState ~=FOLLOW_ST and dist2owner > GetMoveBounds()) then
		MyState=FOLLOW_ST
	end
	-- Aguarda tempo de invulnerabilidade após invocar/trocar de mapa
	if (now < (MyStart + SpawnDelay)) then
		return
	end
	if OldHomunType==AMISTR and UseCastleDefend ==1 then
		if now > AutoSkillTimeout then
			local mytargetweight =0
			local ownertargetweight =0
			for k,v in pairs(Targets) do
				if v[2]==1 then
					mytargetweight=mytargetweight+GetTact(TACT_WEIGHT,k)
				elseif v[2]==2 then
					if GetV(V_TARGET,k)==owner then
						ownertargetweight=ownertargetweight+GetTact(TACT_WEIGHT,k)
					end
				end
			end
			if CastleDefendThreshold <= ownertargetweight and ownertargetweight > mytargetweight then
				DoSkill(HAMI_CASTLE,5,MyID)
			end
		end
	end
	local object = SelectEnemy(GetEnemyList(MyID,-2))
	if (object~=0 and object ~= MyEnemy and MyState~=FOLLOW_ST) then
		MyEnemy=object
		MyState=CHASE_ST
		TraceAI("RESGATE ATIVADO - Alvo: "..object)
	end
	-- Reação defensiva automática contra conjuração de MVPs (BossCastReact)
	if BossCastReact == 1 and isHomun == 1 and AutoSkillTimeout < now then
		local curSP = GetV(V_SP,MyID)
		for k,v in pairs(Targets) do
			if v[1]==5 and (v[2]==1 or v[2]==2) and GetTact(TACT_BASIC,k)==TACT_ATTACK_TOP then
				if BossCastReactCastle==1 and v[2]==2 and (modulo(myHomunType,4)==AMISTR or OldHomunType==AMISTR) then
					if GetSkillInfo(HAMI_CASTLE,3,5) <= curSP then
						DoSkill(HAMI_CASTLE,5,MyID)
						TraceAI("BossCastReact: Troca de Lugar (Castling) ativada contra cast do MVP "..k)
						break
					end
				elseif BossCastReactSteinWand==1 and myHomunType==BAYERI then
					local swLvl = BayeriSteinWandLevel or 5
					if GetSkillInfo(MH_STEINWAND,3,swLvl) <= curSP then
						DoSkill(MH_STEINWAND,swLvl,MyID)
						TraceAI("BossCastReact: Stein Wand ativado contra cast do MVP "..k)
						break
					end
				elseif BossCastReactSilentBreeze==1 and myHomunType==EIRA and MH_SILENT_BREEZE~=nil then
					local sbLvl = EiraSilentBreezeLevel or 5
					if GetSkillInfo(MH_SILENT_BREEZE,3,sbLvl) <= curSP and IsInAttackSight(MyID,k,MH_SILENT_BREEZE,sbLvl) then
						DoSkill(MH_SILENT_BREEZE,sbLvl,k)
						TraceAI("BossCastReact: Brisa Silenciosa ativada contra cast do MVP "..k)
						break
					end
				end
			end
		end
	end

	-- Táticas especializadas de reação a conjuração inimiga (CAST_REACT)
	for k,v in pairs(Targets) do
		if v[1]==5 and (v[2]==1 or v[2]==2) then
			local tactcast = GetTact(TACT_CAST,k)
			if tactcast > CAST_REACT then
				local skill,level=0,0
				local targetedSkills = GetTargetedSkills(MyID)
				if tactcast > 1000 then
					for ii,vv in ipairs(targetedSkills) do
						if vv[2]==tactcast and vv[3]~=0 and vv[3]~=nil then
							skill=vv[2]
							level=vv[3]
							break
						end
					end
				else -- Resposta genérica por classe de habilidade
					for ii,vv in ipairs(targetedSkills) do
						if vv[2]~=0 and vv[3]~=0 and vv[3]~=nil then
							if tactcast==CAST_REACT_ANY
								or (tactcast==CAST_REACT_MAIN and vv[1]==MAIN_ATK)
								or (tactcast==CAST_REACT_S and vv[1]==S_ATK)
								or (tactcast==CAST_REACT_MOB and vv[1]==MOB_ATK)
								or (tactcast==CAST_REACT_DEBUFF and vv[1]==DEBUFF_ATK)
								or (tactcast==CAST_REACT_MINION and vv[1]==MINION_ATK) then
								skill=vv[2]
								level=vv[3]
								break
							end
						end
					end
				end
				if skill~=0 then
					MySkill=skill
					MySkillLevel=level
					MyEnemy=k
					MyState=SKILL_OBJECT_CMD_ST
					TraceAI("CAST_REACT ativado contra alvo "..k.." com tática "..tactcast.." usando "..FormatSkill(skill,level))
					break
				end
			elseif CAST_REACT_STIEN~=nil and tactcast == CAST_REACT_STIEN then
				if myHomunType==BAYERI then
					if AutoSkillTimeout < now and GetSkillInfo(MH_STEINWAND,3,5) <= GetV(V_SP,MyID) then
						DoSkill(MH_STEINWAND,5,MyID)
						TraceAI("CAST_REACT_STIEN ativado contra alvo "..k.." com tática "..tactcast)
						return
					end
				end
			elseif CAST_REACT_CASTLE~=nil and tactcast == CAST_REACT_CASTLE then
				if (modulo(myHomunType,4)==AMISTR or OldHomunType==AMISTR) and v[2]==2 then
					if AutoSkillTimeout < now and GetSkillInfo(HAMI_CASTLE,3,5) <= GetV(V_SP,MyID) then
						DoSkill(HAMI_CASTLE,5,MyID)
						TraceAI("CAST_REACT_CASTLE ativado contra alvo "..k.." com tática "..tactcast)
						return
					end
				end
			end
		end
	end

	if MyState~=PROVOKE_ST then
		if DoAutoBuffs(3) ~= 1 then
			if LogEnable["AAI_ASAP"]==1 then
				logappend("AAI_ASAP","ASAP BUFF "..MyState)
			end
			if MyState==PROVOKE_ST then -- Registra skill ASAP direcionada (Névoa Venenosa, Analgésico ou Errupção de Magma)
				MyASAPBuffs[1]=MyPSkill
			end
			return
		end
	end
	-- Verifica se deve ativar rotina de kiting
	if ((KiteMonsters==1 and (KiteOK(MyID)==1 or ForceKite == 1)) or HPPercent(MyID) < FleeHP) then
		if ((x==KiteDestX and y==KiteDestY) or (KiteDestX==0 and KiteDestY==0)) then
			local kitecalled=0
			for i,v in ipairs(actors) do
				if (Monsters[v]==1 and GetV(V_MOTION,v) ~= MOTION_DEAD) then
					local target=GetV(V_TARGET,v)
					local tact = GetTact(TACT_KITE,v)
					if ((IsFriendOrSelf(target)==1 and tact==1) or tact==2) then
						local threshold
						if (IsFriend(target)==1 or target==MyID) then
							threshold=KiteThreshold
						else
							threshold=KiteParanoidThreshold
						end
						if (GetDistanceA(MyID,v) <= threshold) then
							TraceAI("Inimigos próximos: iniciando rotina de kiting.")
							DoKiteAdjust(MyID,v)
							kitecalled=1
							break
						end
					end
				end
			end
			if (kitecalled == 0) then
				KiteDestX,KiteDestY=0,0
			end
		else
			Move(myid,KiteDestX,KiteDestY)
		end
	end
	-- Conjuração automática de Steinwand ao teleportar
	if now < SteinWandPauseTime then
		return
	end
	if UseSteinWandTele == 1 and myHomunType==BAYERI then
		if SteinWandPauseTime == 0 then
			if GetSkillInfo(MH_STEINWAND,3,BayeriSteinWandLevel) <= GetV(V_SP,MyID) then
				DoSkill(MH_STEINWAND,BayeriSteinWandLevel,MyID)
				SteinWandTimeout=AutoSkillCastTimeout+GetSkillInfo(MH_STEINWAND,8,BayeriSteinWandLevel)
				SteinWandPauseTime=SteinWandTelePause+now
				return
			end
		end
	end
	--### EXECUÇÃO DO ESTADO ATUAL ###
	-- Rastreamento de SP e atraso
	if (LagReduction and LagReduction ~= 0) then
		if LagReductionCD > 0 then
			LagReductionCD=LagReductionCD-1
		end
	end
	if LagReductionCD > 0 then
		TraceAI("Pulando execução de estado devido à redução de lag (LagReduction)")
	elseif (MyState == IDLE_ST) then
		OnIDLE_ST ()
	elseif (MyState == CHASE_ST) then
		OnCHASE_ST ()
	elseif (MyState == ATTACK_ST) then
		OnATTACK_ST ()
	elseif (MyState == FOLLOW_ST) then
		OnFOLLOW_ST ()
	elseif (MyState == MOVE_CMD_ST) then
		OnMOVE_CMD_ST ()
	elseif (MyState == STOP_CMD_ST) then
		OnSTOP_CMD_ST ()
	elseif (MyState == ATTACK_OBJECT_CMD_ST) then
		OnATTACK_OBJECT_CMD_ST ()
	elseif (MyState == ATTACK_AREA_CMD_ST) then
		OnATTACK_AREA_CMD_ST ()
	elseif (MyState == PATROL_CMD_ST) then
		OnPATROL_CMD_ST ()
	elseif (MyState == HOLD_CMD_ST) then
		OnHOLD_CMD_ST ()
	elseif (MyState == SKILL_OBJECT_CMD_ST) then
		OnSKILL_OBJECT_CMD_ST ()
	elseif (MyState == SKILL_AREA_CMD_ST) then
		OnSKILL_AREA_CMD_ST ()
	elseif (MyState == FOLLOW_CMD_ST) then
		OnFOLLOW_CMD_ST ()
	elseif (MyState == IDLEWALK_ST) then
		OnIDLEWALK_ST ()
	elseif (MyState == ORBITWALK_ST) then
		MyState = IDLEWALK_ST
		OnIDLEWALK_ST ()
	elseif (MyState == REST_ST) then
		OnREST_ST()
	elseif (MyState == TANKCHASE_ST) then
		OnTANKCHASE_ST()
	elseif (MyState == TANK_ST) then
		OnTANK_ST()
	elseif (MyState == PROVOKE_ST) then
		OnPROVOKE_ST()
	elseif (MyState == MOVE_CMD_HOLD_ST) then
		OnMOVE_CMD_HOLD_ST()
	elseif (MyState == FRIEND_CROSS_ST) then
		OnFRIEND_CROSS_ST()
	elseif (MyState == FRIEND_CIRCLE_ST) then
		OnFRIEND_CIRCLE_ST()
	else
		if NewState(MyState)==-1 then
			TraceAI("Estado inválido: "..tostring(MyState).." -> IDLE_ST")
			logappend("AAI_ERROR","MyState definido para estado inválido: "..tostring(MyState))
			MyState=IDLE_ST
		end
	end
	if (LagReduction and LagReduction ~= 0) then
		modtwroSend()
	end
	OnAIEnd()
end
