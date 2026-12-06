---------------------------------------------------------------------
-- AureumAI - Pacote de Táticas: Laboratório de Somatologia / BioLab 3, 4 e 5
-- Compatível com Lua 5.0 e Lua 5.1.
-- Prioriza MVPs com Cinzas Vulcânicas (DEBUFF_ASH_A) e reação a cast.
---------------------------------------------------------------------
if MyTact == nil then MyTact = {} end

local PackKS = KS_ALWAYS
if AllowKS == 0 then
	PackKS = KS_NEVER
end

local function AddBioMVP(id)
	MyTact[id] = {TACT_ATTACK_TOP,SKILL_ALWAYS,KITE_NEVER,CAST_REACT,PUSH_NEVER,DEBUFF_ASH_A,CLASS_S,RESCUE_NEVER,-1,SNIPE_DISABLE,PackKS,3,CHASE_ALWAYS}
end

local function AddBioMob(id)
	MyTact[id] = {TACT_ATTACK_H,SKILL_ALWAYS,KITE_NEVER,CAST_REACT,PUSH_NEVER,DEBUFF_NEVER,CLASS_S,RESCUE_NEVER,-1,SNIPE_DISABLE,PackKS,1.5,CHASE_ALWAYS}
end

-- BioLab 3 - Mobs Comuns
AddBioMob(1634) -- Seyren Windsor (Bio 3)
AddBioMob(1635) -- Eremes Guile (Bio 3)
AddBioMob(1636) -- Harword Alt-Eisen (Bio 3)
AddBioMob(1637) -- Margaretha Sorin (Bio 3)
AddBioMob(1638) -- Cecil Damon (Bio 3)
AddBioMob(1639) -- Kathryne Keyron (Bio 3)

-- BioLab 3 - MVPs
AddBioMVP(1646) -- Lorde Seyren (MVP)
AddBioMVP(1647) -- Algoz Eremes (MVP)
AddBioMVP(1648) -- Mestre-Ferreiro Harword (MVP)
AddBioMVP(1649) -- Sumo-Sacerdotisa Margaretha (MVP)
AddBioMVP(1650) -- Atiradora de Elite Cecil (MVP)
AddBioMVP(1651) -- Arquimaga Kathryne (MVP)
AddBioMVP(1652) -- Egnigem Cenia (Bio 2)
AddBioMVP(1658) -- Egnigem Cenia (MVP Bio 2 rAthena)

-- BioLab 4 - Mobs Comuns
AddBioMob(2221) -- Paladino Randel (Bio 4)
AddBioMob(2222) -- Criador Flamel (Bio 4)
AddBioMob(2223) -- Professora Celia (Bio 4)
AddBioMob(2224) -- Mestre Chen (Bio 4)
AddBioMob(2225) -- Desordeira Gertie (Bio 4)
AddBioMob(2226) -- Menestrel Alphoccio (Bio 4)
AddBioMob(2227) -- Cigana Trentini (Bio 4)

-- BioLab 4 - MVPs
AddBioMVP(2235) -- Paladino Randel (MVP)
AddBioMVP(2236) -- Criador Flamel (MVP)
AddBioMVP(2237) -- Professora Celia (MVP)
AddBioMVP(2238) -- Mestre Chen (MVP)
AddBioMVP(2239) -- Desordeira Gertie (MVP)
AddBioMVP(2240) -- Menestrel Alphoccio (MVP)
AddBioMVP(2241) -- Cigana Trentini (MVP)

-- BioLab 5 (Tumba da Honra / EDDA) - MVPs e Sombras
AddBioMVP(3208) -- Eremes Guile (Tumba da Honra)
AddBioMVP(3209) -- Margaretha Sorin (Tumba da Honra)
AddBioMVP(3210) -- Kathryne Keyron (Tumba da Honra)
AddBioMVP(3211) -- Cecil Damon (Tumba da Honra)
AddBioMVP(3212) -- Harword Alt-Eisen (Tumba da Honra)
AddBioMVP(3213) -- Seyren Windsor (Tumba da Honra)
AddBioMVP(3226) -- Randel Lawrence (Tumba da Honra)
AddBioMVP(3227) -- Flamel Emule (Tumba da Honra)
AddBioMVP(3228) -- Celia Alde (Tumba da Honra)
AddBioMVP(3229) -- Chen Liu (Tumba da Honra)
AddBioMVP(3230) -- Gertie Wie (Tumba da Honra)
AddBioMVP(3231) -- Alphoccio Basil (Tumba da Honra)
AddBioMVP(3232) -- Trentini (Tumba da Honra)
AddBioMVP(3240) -- Seyren (Aura Amaldiçoada)
AddBioMVP(3241) -- Eremes (Aura Amaldiçoada)
AddBioMVP(3242) -- Harword (Aura Amaldiçoada)
AddBioMVP(3243) -- Margaretha (Aura Amaldiçoada)
AddBioMVP(3244) -- Cecil (Aura Amaldiçoada)
AddBioMVP(3245) -- Kathryne (Aura Amaldiçoada)
AddBioMVP(3246) -- Cenia (Aura Amaldiçoada)
