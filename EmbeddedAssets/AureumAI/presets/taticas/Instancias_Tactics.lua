---------------------------------------------------------------------
-- AureumAI - Pacote de Táticas: Instâncias (Instancias_Tactics.lua)
-- Cobre OGH, Covil de Vermes, Malangdo, Nidhogg, Fábrica de Brinquedos,
-- Pesadelo Musical, Torre do Demônio, Torre Sem Fim e Templo do Demônio Rei.
-- Compatível com Lua 5.0 e Lua 5.1.
---------------------------------------------------------------------
if MyTact == nil then MyTact = {} end

local PackKS = KS_ALWAYS
if AllowKS == 0 then
	PackKS = KS_NEVER
end

local function AddBoss(id)
	MyTact[id] = {TACT_ATTACK_TOP,SKILL_ALWAYS,KITE_NEVER,CAST_REACT,PUSH_NEVER,DEBUFF_ASH_A,CLASS_S,RESCUE_NEVER,-1,SNIPE_DISABLE,PackKS,3,CHASE_ALWAYS}
end

-- Ninho de Nidhogg
AddBoss(2022) -- Sombra de Nidhogg

-- Caverna do Polvo / Esconderijo de Malangdo
AddBoss(2187) -- Celacanto Sombrio
AddBoss(2188) -- Celacanto Cruel
AddBoss(2189) -- Celacanto Mutante
AddBoss(2190) -- Celacanto Violento
AddBoss(2202) -- Kraken

-- Antiga Glast Heim (OGH Normal e Sombria)
AddBoss(2475) -- Origem da Maldição
AddBoss(2476) -- Amdarais
AddBoss(3150) -- Amdarais Sombrio
AddBoss(3151) -- Origem da Escuridão

-- Covil de Vermes (Faceworm's Nest)
AddBoss(2529) -- Rainha Verme
AddBoss(2530) -- Verme Sombrio com Rosto

-- Torneio de Magia / Sara & Fenrir
AddBoss(2560) -- Ahdara
AddBoss(2561) -- Procyon
AddBoss(2562) -- Atria
AddBoss(2563) -- Fay Kanavion
AddBoss(2564) -- Fenris Fenrir

-- Fábrica do Terror (Horror Toy Factory)
AddBoss(2996) -- Céline Kimi

-- Pesadelo Musical (Charleston / Piano / Charleston Crisis)
AddBoss(3073) -- Réquiem de Marfim
AddBoss(3108) -- Sustenido
AddBoss(3109) -- Bemol
AddBoss(3124) -- Charleston 3

-- Templo do Demônio Rei / Sala Final
AddBoss(3097) -- Desespero de Morroc (Demi-God)
AddBoss(3254) -- Bijou (Salão de Ymir)

-- Torre Sem Fim (Endless Tower)
AddBoss(1956) -- Naght Sieger
AddBoss(1957) -- Entweihen Crothen
