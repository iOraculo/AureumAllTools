---------------------------------------------------------------------
-- AureumAI - Pacote de Táticas: Farm AFK e UP Rápido (Farm_AFK_Tactics.lua)
-- Otimizado para UP de Homúnculo em Caverna dos Orcs, Formigueiro,
-- Calabouço de Magma 2 e Juperos, ignorando plantas e invocações aliadas.
-- Compatível com Lua 5.0 e Lua 5.1.
---------------------------------------------------------------------
if MyTact == nil then MyTact = {} end

local PackKS = KS_ALWAYS
if AllowKS == 0 then
	PackKS = KS_NEVER
end

-- Tática padrão agressiva para farm contínuo
MyTact[0] = {TACT_ATTACK_H,SKILL_ALWAYS,KITE_NEVER,CAST_REACT,PUSH_NEVER,DEBUFF_NEVER,CLASS_BOTH,RESCUE_NEVER,-1,SNIPE_DISABLE,PackKS,1,CHASE_ALWAYS}

local function AddIgnore(id)
	MyTact[id] = {TACT_REACT_L,SKILL_NEVER,KITE_NEVER,CAST_REACT,PUSH_NEVER,DEBUFF_NEVER,CLASS_BOTH,RESCUE_NEVER,-1,SNIPE_OK,KS_NEVER,0,CHASE_NORMAL}
end

local function AddFarmMob(id, weight)
	MyTact[id] = {TACT_ATTACK_H,SKILL_ALWAYS,KITE_NEVER,CAST_REACT,PUSH_NEVER,DEBUFF_NEVER,CLASS_BOTH,RESCUE_NEVER,-1,SNIPE_DISABLE,PackKS,weight or 1,CHASE_ALWAYS}
end

-- Plantas, Baús, Cogumelos e Invocações (evita perder tempo batendo)
AddIgnore(13)   -- Baú do Tesouro
AddIgnore(1078) -- Planta Vermelha
AddIgnore(1079) -- Planta Azul
AddIgnore(1080) -- Planta Verde
AddIgnore(1081) -- Planta Amarela
AddIgnore(1082) -- Planta Branca
AddIgnore(1083) -- Planta Brilhante
AddIgnore(1084) -- Cogumelo Vermelho
AddIgnore(1085) -- Cogumelo Negro
AddIgnore(1555) -- Invocação Parasita
AddIgnore(1575) -- Invocação Flora
AddIgnore(1579) -- Invocação Hidra
AddIgnore(1589) -- Invocação Mandrágora
AddIgnore(1590) -- Invocação Geógrafo
AddIgnore(2158) -- Legião da Sera (Zangão)
AddIgnore(2159) -- Legião da Sera (Gigante)
AddIgnore(2160) -- Legião da Sera (Vespa)
AddIgnore(2308) -- Clones de Kagerou/Oboro

-- Caverna dos Orcs (UP Clássico)
AddFarmMob(1152, 1)   -- Orc Esqueleto
AddFarmMob(1153, 1.2) -- Orc Zumbi
AddFarmMob(1177, 1.5) -- Zenorc
AddFarmMob(1189, 2)   -- Orc Arqueiro

-- Formigueiro (Ant Hell)
AddFarmMob(1095, 1)   -- Andre
AddFarmMob(1105, 1)   -- Deniro
AddFarmMob(1160, 1)   -- Piere
AddFarmMob(1176, 1)   -- Vitata
AddFarmMob(1121, 1)   -- Giearth

-- Calabouço de Magma 2 (Nogg Road 2 - UP Homúnculo S)
AddFarmMob(1366, 1.5) -- Golem de Lava
AddFarmMob(1367, 1.2) -- Labareda
AddFarmMob(1383, 1.2) -- Explosão
AddFarmMob(1384, 1.5) -- Exterminador Terrestre (Deleter)
AddFarmMob(1385, 1.5) -- Exterminador Voador (Deleter)
AddFarmMob(1386, 1.5) -- Pesadelo Sombrio
AddFarmMob(1387, 1)   -- Gig

-- Ruínas de Juperos (UP Avançado AoE)
AddFarmMob(1668, 1.5) -- Arquidame
AddFarmMob(1669, 1.5) -- Dimik
AddFarmMob(1670, 1.5) -- Dimik Fogo
AddFarmMob(1671, 1.5) -- Dimik Água
AddFarmMob(1672, 1.5) -- Dimik Terra
AddFarmMob(1673, 1.5) -- Dimik Vento
AddFarmMob(1676, 1.2) -- Venatu
AddFarmMob(1677, 1.2) -- Venatu
AddFarmMob(1678, 1.2) -- Venatu
AddFarmMob(1679, 1.2) -- Venatu
