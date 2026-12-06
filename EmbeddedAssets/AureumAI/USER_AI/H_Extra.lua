---------------------------------------------------------------------
-- AureumAI - Extensões e Otimizações para Homúnculo (H_Extra.lua)
-- Carregado automaticamente ao final de AI.lua pelo AzzyAI original.
-- Aplica correções, cache por ciclo (tick), telemetria opcional e
-- otimizações de performance sobre AzzyUtil.lua sem quebrar a
-- verificação de versão (AUVersion) do AzzyAI upstream.
-- Compatível com Lua 5.0 e Lua 5.1.
---------------------------------------------------------------------

local math_abs   = math.abs
local math_max   = math.max
local math_min   = math.min
local math_floor = math.floor
local math_sqrt  = math.sqrt
local pairs      = pairs
local ipairs     = ipairs
local io_open    = io.open

-- Garante que a tabela de reutilização de Cinzas Vulcânicas exista
if SkillInfo ~= nil and MH_VOLCANIC_ASH ~= nil and SkillInfo[MH_VOLCANIC_ASH] ~= nil and SkillInfo[MH_VOLCANIC_ASH][9] == nil then
	SkillInfo[MH_VOLCANIC_ASH][9] = SkillInfo[MH_VOLCANIC_ASH][8] or {12000,14000,16000,18000,20000}
end

-- ==================================================================
-- 0. Cache por ciclo (tick) para posições e consultas GetTact
--    Limpo automaticamente a cada ciclo em OnAIstart().
-- ==================================================================
local TickPosX = {}
local TickPosY = {}
local TickTact = {}

function AureumResetTickCache()
	TickPosX = {}
	TickPosY = {}
	TickTact = {}
end

function AureumGetPos(id)
	if id == nil then
		return -1, -1
	end
	local x = TickPosX[id]
	if x ~= nil then
		return x, TickPosY[id]
	end
	local gx, gy = GetV(V_POSITION, id)
	TickPosX[id] = gx
	TickPosY[id] = gy
	return gx, gy
end

local function DistChebyshevCached(id1, id2)
	local x1, y1 = AureumGetPos(id1)
	local x2, y2 = AureumGetPos(id2)
	if x1 == -1 or x2 == -1 then
		return -1
	end
	return math_max(math_abs(x1 - x2), math_abs(y1 - y2))
end

local function DistEuclidCached(id1, id2)
	local x1, y1 = AureumGetPos(id1)
	local x2, y2 = AureumGetPos(id2)
	if x1 == -1 or x2 == -1 then
		return -1
	end
	local dx = x1 - x2
	local dy = y1 - y2
	return math_sqrt(dx * dx + dy * dy)
end

-- ==================================================================
-- 0.4b. Tática PVP / Bandeira de Facções (@pk) completa (13 campos)
--       Substitui GetPVPTact() do AzzyUtil.lua (que tratava qualquer
--       jogador com IsMonster(m)==0 como ALLY/TACT_IGNORE e só tinha
--       8 campos em H_PVP_Tact.lua, impedindo atacar em @pk aberto).
-- ==================================================================
local AureumPvpDefaultTact = {
	TACT_ATTACK_H,   -- 1: TACT_BASIC (ataca proativamente com prioridade alta)
	SKILL_ALWAYS,    -- 2: TACT_SKILL (usa Capricho/Pica-Pau/skills)
	KITE_NEVER,      -- 3: TACT_KITE
	CAST_REACT,      -- 4: TACT_CAST
	PUSH_NEVER,      -- 5: TACT_PUSHBACK
	DEBUFF_NEVER,    -- 6: TACT_DEBUFF
	CLASS_BOTH,      -- 7: TACT_SKILLCLASS (compatível com Transclasse e Homun S)
	RESCUE_NEVER,    -- 8: TACT_RESCUE
	-1,              -- 9: TACT_SP (-1 = AttackSkillReserveSP)
	SNIPE_DISABLE,   -- 10: TACT_SNIPE
	KS_ALWAYS,       -- 11: TACT_KS (sem bloqueio de KS em PvP/Facções)
	2,               -- 12: TACT_WEIGHT
	CHASE_ALWAYS     -- 13: TACT_CHASE (persegue o rival)
}

function GetPVPTact(t, m)
	if PVPmode == nil or PVPmode == 0 or m == nil or m == 0 then
		return 0
	end
	if m == MyID or IsFriendOrSelf(m) == 1 then
		if t == TACT_SKILL then return SKILL_NEVER end
		return 0
	end
	if MyFriends ~= nil and MyFriends[m] ~= nil then
		local fc = MyFriends[m]
		if fc == FRIEND or fc == ALLY or fc == RETAINER or fc == NEUTRAL then
			if t == TACT_SKILL then return SKILL_NEVER end
			return 0
		end
	end
	local val = AureumPvpDefaultTact[t]
	if val == nil then
		return 0
	end
	if t == TACT_SP and val == -1 then
		return AttackSkillReserveSP or 0
	elseif t == TACT_CHASE then
		return 0 -- 0 = persegue normalmente (DoNotChase = 0)
	end
	return val
end

-- Memoização por ciclo para GetTact(t, m), preservando comportamento
-- dinâmico de TACT_CHASE quando ChaseSPPause == 1 e roteando jogadores
-- diretamente para GetPVPTact() conforme PVPmode.
if AureumOriginalGetTact == nil and GetTact ~= nil then
	AureumOriginalGetTact = GetTact
	function GetTact(t, m)
		if t == nil or m == nil then
			return AureumOriginalGetTact(t, m)
		end
		if Players ~= nil and Players[m] == 1 then
			if PVPmode ~= nil and PVPmode >= 1 then
				return GetPVPTact(t, m)
			else
				return 0
			end
		end
		if t == TACT_CHASE and ChaseSPPause == 1 then
			return AureumOriginalGetTact(t, m)
		end
		local row = TickTact[m]
		if row ~= nil then
			local cached = row[t]
			if cached ~= nil then
				return cached
			end
		else
			row = {}
			TickTact[m] = row
		end
		local res = AureumOriginalGetTact(t, m)
		row[t] = res
		return res
	end
end

-- ==================================================================
-- 0.5. Telemetria / Diagnóstico Opcional (desativado por padrão)
--      Grava estatísticas leves em data/AureumStats_<H/M>.txt
-- ==================================================================
AureumStats = {
	ticks = 0,
	delaySum = 0,
	delayCount = 0,
	maxDelay = 0,
	lastTick = 0,
	casts = 0,
	skillFails = 0,
	unreachables = 0,
	bossDetections = 0,
	bossTicks = 0,
	lastBossPresent = 0,
	lastFlush = 0,
	startTick = 0,
}

function AureumResetStats()
	AureumStats.ticks = 0
	AureumStats.delaySum = 0
	AureumStats.delayCount = 0
	AureumStats.maxDelay = 0
	AureumStats.lastTick = 0
	AureumStats.casts = 0
	AureumStats.skillFails = 0
	AureumStats.unreachables = 0
	AureumStats.bossDetections = 0
	AureumStats.bossTicks = 0
	AureumStats.lastBossPresent = 0
	AureumStats.lastFlush = 0
	AureumStats.startTick = 0
end

function AureumOnSkillFail(mode)
	if EnableTelemetry == 1 then
		AureumStats.skillFails = AureumStats.skillFails + 1
	end
end

function AureumOnUnreachable(enemyId)
	if EnableTelemetry == 1 then
		AureumStats.unreachables = AureumStats.unreachables + 1
	end
end

if AureumOriginalDoSkill == nil and DoSkill ~= nil then
	AureumOriginalDoSkill = DoSkill
	function DoSkill(skill, level, target, mode, targx, targy)
		if EnableTelemetry == 1 then
			AureumStats.casts = AureumStats.casts + 1
		end
		return AureumOriginalDoSkill(skill, level, target, mode, targx, targy)
	end
end

function AureumFlushTelemetry(now)
	local cur = now or (GetTick ~= nil and GetTick() or 0)
	local baseDir = ConfigPath or "./AI/USER_AI/"
	local typeStr = TypeString or "H"
	local filePath = baseDir.."data/AureumStats_"..typeStr..".txt"
	local out = io_open(filePath, "w")
	if out == nil then
		return false
	end
	local avgDelay = 0
	if AureumStats.delayCount > 0 then
		avgDelay = math_floor((AureumStats.delaySum / AureumStats.delayCount) + 0.5)
	end
	local uptimeSec = 0
	if AureumStats.startTick > 0 and cur >= AureumStats.startTick then
		uptimeSec = math_floor((cur - AureumStats.startTick) / 1000)
	end
	out:write("=== AureumAI - Relatório de Telemetria ("..typeStr..") ===\n")
	out:write("Tempo ativo da sessão (s): "..uptimeSec.."\n")
	out:write("Ciclos (ticks) executados: "..AureumStats.ticks.."\n")
	out:write("Atraso médio entre ciclos (ms): "..avgDelay.."\n")
	out:write("Atraso máximo entre ciclos (ms): "..AureumStats.maxDelay.."\n")
	out:write("Habilidades conjuradas (DoSkill): "..AureumStats.casts.."\n")
	out:write("Falhas de conjuração (FailSkillUse): "..AureumStats.skillFails.."\n")
	out:write("Alvos marcados como inalcançáveis: "..AureumStats.unreachables.."\n")
	out:write("Detecções de MVP (BossPresent): "..AureumStats.bossDetections.."\n")
	out:write("Ciclos em Modo Boss: "..AureumStats.bossTicks.."\n")
	out:close()
	AureumStats.lastFlush = cur
	return true
end

-- Encadeia hooks OnAIstart e OnAImiddle preservando eventuais extensões anteriores
-- OnAImiddle executa em todo ciclo após detecção de atores/BossPresent e antes de
-- retornos antecipados (ex: DoAutoBuffs ASAP), garantindo telemetria precisa.
if AureumOriginalOnAIstart == nil then
	AureumOriginalOnAIstart = OnAIstart
	function OnAIstart()
		AureumResetTickCache()
		if AureumOriginalOnAIstart ~= nil then
			AureumOriginalOnAIstart()
		end
	end
end

if AureumOriginalOnAImiddle == nil then
	AureumOriginalOnAImiddle = OnAImiddle
	function OnAImiddle()
		if EnableTelemetry == 1 then
			local now = GetTick ~= nil and GetTick() or 0
			if AureumStats.startTick == 0 then
				AureumStats.startTick = now
				AureumStats.lastFlush = now
			end
			AureumStats.ticks = AureumStats.ticks + 1
			if AureumStats.lastTick > 0 and now >= AureumStats.lastTick then
				local dt = now - AureumStats.lastTick
				AureumStats.delaySum = AureumStats.delaySum + dt
				AureumStats.delayCount = AureumStats.delayCount + 1
				if dt > AureumStats.maxDelay then
					AureumStats.maxDelay = dt
				end
			end
			AureumStats.lastTick = now
			if BossPresent == 1 then
				AureumStats.bossTicks = AureumStats.bossTicks + 1
				if AureumStats.lastBossPresent == 0 then
					AureumStats.bossDetections = AureumStats.bossDetections + 1
				end
				AureumStats.lastBossPresent = 1
			else
				AureumStats.lastBossPresent = 0
			end
			local interval = TelemetryInterval or 60000
			if interval < 5000 then interval = 5000 end
			if (now - AureumStats.lastFlush) >= interval then
				AureumFlushTelemetry(now)
			end
		end
		if AureumOriginalOnAImiddle ~= nil then
			AureumOriginalOnAImiddle()
		end
	end
end

-- ==================================================================
-- 0.8. Compatibilidade com servidores private (rAthena / Hercules)
--      Monstros nesses emuladores usam GID >= 110000000 (> MagicNumber2).
--      Verificar IsMonster(id) == 1 ANTES de comparar com MagicNumber2
--      impede que monstros sejam tratados como jogadores!
-- ==================================================================
function IsPlayer(id)
	if id == nil or id <= 0 or id == MyID then
		return 0
	end
	if IsMonster(id) == 1 then
		return 0
	end
	if (id > MagicNumber2) then
		return 1
	else
		return 0
	end
end

function GetTargetClass(id)
	-- 0 = sem alvo, 1 = próprio homúnculo, 2 = dono/amigo, -1 = outro monstro, -2 = outro jogador
	if id == MyID then
		return 1
	elseif id == 0 or id == nil then
		return 0
	elseif IsMonster(id) == 1 then
		return -1
	elseif IsFriendOrSelf(id) == 1 then
		return 2
	elseif IsPlayer(id) == 1 then
		return -2
	else
		return 0
	end
end

-- ==================================================================
-- 1. IsNotKS otimizado com suporte direto a AllowKS == 2
-- ==================================================================
function IsNotKS(myid,target)
	if target == nil then
		return 0
	end
	-- Servidor private com KS liberado globalmente: retorno imediato O(1)
	if AllowKS == 2 then
		return 1
	end
	if (target == MyEnemy and BypassKSProtect == 1) then
		return 1
	end
	if (IsPlayer(target) == 1) or (PVPmode ~= nil and PVPmode >= 1 and Players ~= nil and Players[target] == 1) then
		return 1
	end
	local targettarget = GetV(V_TARGET,target)
	if (IsFriend(targettarget) == 1 or targettarget == myid) then
		return 1
	end
	local tactks = GetTact(TACT_KS,target)
	local motion = GetV(V_MOTION,target)
	if ((tactks == KS_POLITE or DoNotAttackMoving == 1) and motion == MOTION_MOVE) then
		return 0
	elseif (tactks == KS_ALWAYS) then
		return 1
	elseif targettarget > 0 and IsMonster(targettarget) ~= 1 and Actors[targettarget] == 1 then
		return 0
	else
		local actors = GetActors() or {}
		for i,v in ipairs(actors) do
			if (IsMonster(v) ~= 1 and IsFriendOrSelf(v) == 0) then
				if (GetV(V_TARGET,v) == target and (v > 100000 or KSMercHomun ~= 1)) then
					return 0
				end
			end
		end
		return 1
	end
end

-- ==================================================================
-- 2. GetMobCount otimizado (sem logstring pesado, cache por tick de
--    posição e correção de 'myid' indefinido em ML_BRANDISH)
-- ==================================================================
function GetMobCount(skill,level,target,aggro)
	local mobcount = 0
	if skill == 0 or level == 0 or skill == nil or level == nil then
		return 0
	end
	local aoeEntry = SkillAOEInfo ~= nil and SkillAOEInfo[skill] or nil
	local skillaoe = (aoeEntry ~= nil and aoeEntry[1] ~= nil) and aoeEntry[1][level] or nil
	local x,y = AureumGetPos(MyID)
	if skillaoe == nil then
		if skill == ML_BRANDISH then
			for k,v in pairs(Targets) do
				if v[1] ~= -1 then
					if (v[2] > 0 or aggro ~= 0) then
						local dMe = DistChebyshevCached(MyID,k)
						if (dMe >= 0 and dMe <= 1 and DistChebyshevCached(target,k) <= 1) then
							mobcount = mobcount + GetTact(TACT_WEIGHT,k)
						elseif (dMe == 2 and DistEuclidCached(MyID,k) < 2.5 and DistEuclidCached(target,k) < 2.5) then
							mobcount = mobcount + GetTact(TACT_WEIGHT,k)
						end
					end
				end
			end
		elseif skill == MA_SHARPSHOOTING then
			local mx,my = AureumGetPos(target)
			local dx = math_abs(x - mx)
			local dy = math_abs(y - my)
			if ((dx == 0) or (dx == 1 and dy > 1) or (dx == 2 and dy > 6) or (dx == 3 and dy > 9) or (dx == 4 and dy > 11)) then
				if my > y then
					mobcount = GetFASTargetCount(MyID,0,1,aggro)
				elseif my < y then
					mobcount = GetFASTargetCount(MyID,0,-1,aggro)
				end
			elseif ((dy == 0) or (dy == 1 and dx > 1) or (dy == 2 and dx > 6) or (dy == 3 and dx > 9) or (dy == 4 and dx > 11)) then
				if mx > x then
					mobcount = GetFASTargetCount(MyID,1,0,aggro)
				elseif mx < x then
					mobcount = GetFASTargetCount(MyID,-1,0,aggro)
				end
			elseif mx > x then
				if my > y then
					mobcount = GetFASTargetCount(MyID,1,1,aggro)
				else
					mobcount = GetFASTargetCount(MyID,-1,1,aggro)
				end
			elseif my > y then
				mobcount = GetFASTargetCount(MyID,1,-1,aggro)
			else
				mobcount = GetFASTargetCount(MyID,-1,-1,aggro)
			end
		end
	else
		if GetSkillInfo(skill,7) == 0 then
			target = MyID
		end
		local tx,ty = AureumGetPos(target)
		if tx == -1 then
			return 0
		end
		local range = (skillaoe - 1) / 2
		local doLog = (LogEnable ~= nil and LogEnable["AAI_MOBCOUNT"] == 1)
		local logstring = ""
		for k,v in pairs(Targets) do
			if (v[2] > 0 or aggro ~= 0) then
				local kx,ky = AureumGetPos(k)
				if kx ~= -1 and math_max(math_abs(tx - kx), math_abs(ty - ky)) <= range then
					local tbas = GetTact(TACT_BASIC,k)
					if tbas ~= 0 then
						local w = GetTact(TACT_WEIGHT,k)
						mobcount = mobcount + w
						if doLog then
							logstring = logstring.."|"..k.."+"..w
						end
					end
				end
			end
		end
		if doLog then
			logappend("AAI_MOBCOUNT","Contagem AoE "..FormatSkill(skill,level).." raio "..range.." detalhe: "..logstring.." total: "..mobcount)
		end
	end
	return mobcount
end

-- ==================================================================
-- 3. GetBestAoETarget otimizado (elimina chamada duplicada a GetMobCount,
--    usa distância em cache por tick e valida alcance da habilidade)
-- ==================================================================
function GetBestAoETarget(myid,skill,level)
	local mcount = 0
	local result = -1
	local range = GetSkillInfo(skill,2,level)
	for k,v in pairs(Targets) do
		local dist = DistChebyshevCached(myid,k)
		if dist >= 0 and dist <= range then
			local c = GetMobCount(skill,level,k,1)
			if c > mcount then
				result = k
				mcount = c
			end
		end
	end
	return result
end

-- ==================================================================
-- 4. GetBestAoECoord otimizado com Soma de Prefixos 2D (Summed-Area Table)
--    Avalia cada célula candidata em O(1) em vez de O(aoesize^2),
--    reduzindo ~11.000 buscas de tabela para ~225 somas no Lava Slide!
-- ==================================================================
function GetBestAoECoord(myid,skill,level)
	local aoeEntry = SkillAOEInfo ~= nil and SkillAOEInfo[skill] or nil
	if aoeEntry == nil or aoeEntry[1] == nil or aoeEntry[1][level] == nil then
		return -1,-1
	end
	local range = GetSkillInfo(skill,2,level)
	local aoesize = math_floor((aoeEntry[1][level] - 1) / 2)
	local myx,myy = AureumGetPos(myid)
	if myx == -1 then
		return -1,-1
	end

	-- Grade local cobrindo [myx - span, myx + span] x [myy - span, myy + span]
	local span = range + aoesize
	local size = span * 2 + 1
	local minX = myx - span
	local minY = myy - span
	local maxX = myx + span
	local maxY = myy + span

	-- Inicializa matriz de soma de prefixos (1-indexada com borda 0)
	local sat = {}
	for i = 0, size do
		local row = {}
		for j = 0, size do
			row[j] = 0
		end
		sat[i] = row
	end

	-- Popula pesos dos alvos válidos na grade
	local hasTargets = false
	for k,v in pairs(Targets) do
		local tbas = GetTact(TACT_BASIC,k)
		if tbas ~= 0 then
			local kx,ky = AureumGetPos(k)
			if kx >= minX and kx <= maxX and ky >= minY and ky <= maxY then
				local ix = kx - minX + 1
				local iy = ky - minY + 1
				sat[ix][iy] = sat[ix][iy] + GetTact(TACT_WEIGHT,k)
				hasTargets = true
			end
		end
	end

	if not hasTargets then
		return -1,-1
	end

	-- Constrói soma de prefixos 2D em uma única passada
	for i = 1, size do
		local row = sat[i]
		local prevRow = sat[i - 1]
		local rowSum = 0
		for j = 1, size do
			rowSum = rowSum + row[j]
			row[j] = rowSum + prevRow[j]
		end
	end

	-- Avalia todas as células dentro do alcance da skill em O(1) cada
	local mcount = 0
	local resultx, resulty = -1, -1
	local rangeSq = (range + 0.9999) * (range + 0.9999)
	for dx = -range, range do
		local dxSq = dx * dx
		local cx = dx + span + 1
		local x1 = cx - aoesize
		local x2 = cx + aoesize
		local rowX2 = sat[x2]
		local rowX1 = sat[x1 - 1]
		for dy = -range, range do
			if (dxSq + dy * dy) <= rangeSq then
				local cy = dy + span + 1
				local y1 = cy - aoesize
				local y2 = cy + aoesize
				local thiscount = rowX2[y2] - rowX1[y2] - rowX2[y1 - 1] + rowX1[y1 - 1]
				if thiscount > mcount then
					mcount = thiscount
					resultx = myx + dx
					resulty = myy + dy
				end
			end
		end
	end
	return resultx, resulty
end

-- ==================================================================
-- 5. GetBestBrandishTarget corrigido (bug upstream retornava tabela 'v'
--    em vez do ID do monstro 'k') e acelerado com cache de posição
-- ==================================================================
function GetBestBrandishTarget(myid)
	local maxmobs = 0
	local besttarget = -1
	for k,v in pairs(Targets) do
		local dSelfK = DistChebyshevCached(myid,k)
		if (dSelfK >= 0 and dSelfK <= 1) then
			local mobs = 0
			for kk,vv in pairs(Targets) do
				if GetTact(TACT_BASIC,kk) ~= 0 then
					local dMe = DistChebyshevCached(myid,kk)
					if (dMe >= 0 and dMe <= 1 and DistChebyshevCached(k,kk) <= 1) then
						mobs = mobs + 1
					elseif (dMe == 2 and DistEuclidCached(myid,kk) < 2.5 and DistEuclidCached(k,kk) < 2.5) then
						mobs = mobs + 1
					end
				end
			end
			if (mobs > maxmobs) then
				maxmobs = mobs
				besttarget = k
			end
		end
	end
	return besttarget
end
