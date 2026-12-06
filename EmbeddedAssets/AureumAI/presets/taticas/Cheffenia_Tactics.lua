---------------------------------------------------------------------
-- AureumAI - Pacote de Táticas: Cheffênia (Cheffenia_Tactics.lua)
-- Compatível com Lua 5.0 e Lua 5.1.
-- Uso: incorpore ao H_Tactics.lua via instalador/configurador web
--      ou carregue via dofile("./AI/USER_AI/presets/taticas/Cheffenia_Tactics.lua")
---------------------------------------------------------------------
if MyTact == nil then MyTact = {} end

local PackKS = KS_ALWAYS
if AllowKS == 0 then
	PackKS = KS_NEVER
end

local function AddMVP(id)
	MyTact[id] = {TACT_ATTACK_TOP,SKILL_ALWAYS,KITE_NEVER,CAST_REACT,PUSH_NEVER,DEBUFF_ASH_A,CLASS_S,RESCUE_NEVER,-1,SNIPE_DISABLE,PackKS,3,CHASE_ALWAYS}
end

-- MVPs Clássicos de Cheffênia
AddMVP(1038) -- Osíris
AddMVP(1039) -- Bafomé
AddMVP(1046) -- Doppelganger
AddMVP(1059) -- Abelha-Rainha (Mistress)
AddMVP(1086) -- Besouro-Ladrão Dourado (GTB)
AddMVP(1087) -- Orc Herói
AddMVP(1112) -- Drake
AddMVP(1115) -- Eddga
AddMVP(1147) -- Maya
AddMVP(1150) -- Flor do Luar
AddMVP(1157) -- Faraó
AddMVP(1159) -- Freeoni
AddMVP(1190) -- Senhor dos Orcs
AddMVP(1251) -- Cavaleiro da Tempestade
AddMVP(1252) -- Hatii (Garm)
AddMVP(1272) -- Senhor das Trevas
AddMVP(1312) -- General Tartaruga
AddMVP(1373) -- Senhor dos Mortos
AddMVP(1389) -- Drácula
AddMVP(1418) -- Serpente Suprema
AddMVP(1492) -- Samurai Encarnado
AddMVP(1511) -- Amon-Ra
AddMVP(1583) -- Tao Gunka
AddMVP(1623) -- RSX-0806
AddMVP(1630) -- Dama de Branco (Bacsojin)
AddMVP(1685) -- Vesper
AddMVP(1688) -- Lady Tanee
AddMVP(1708) -- Memória de Thanatos
AddMVP(1719) -- Detardeurus
AddMVP(1734) -- Kiel D-01
AddMVP(1751) -- Valquíria Randgris
AddMVP(1768) -- Pesar Noturno (Gloom Under Night)
AddMVP(1779) -- Ktullanux
AddMVP(1785) -- Atroce
AddMVP(1832) -- Ifrit
AddMVP(1871) -- Bispo Decadente (Fallen Bishop)
AddMVP(1873) -- Belzebu
AddMVP(1885) -- Gopinich
AddMVP(1917) -- Imperador Morroc
AddMVP(1956) -- Naght Sieger
AddMVP(1957) -- Entweihen Crothen
AddMVP(2068) -- Boitatá
AddMVP(2087) -- Rainha Scaraba
AddMVP(2156) -- Vazamento (Leak)
AddMVP(2165) -- Rainha Scaraba Dourada
