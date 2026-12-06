---------------------------------------------------------------------
-- AureumAI - Pacote de Táticas: Monstros das Placas (Éden AureumRO)
-- Prioriza (TACT_ATTACK_H, peso 2) todos os monstros das missões de
-- caça dos livros do Grupo Éden AureumRO (10+, 26+, 51+, 70+ e 91+).
-- Fonte: https://wiki.aureumro.com/wiki/%C3%89den_AureumRO
-- Compatível com Lua 5.0 e Lua 5.1.
---------------------------------------------------------------------
if MyTact == nil then MyTact = {} end

local PackKS = KS_ALWAYS
if AllowKS == 0 then
	PackKS = KS_NEVER
end

local function AddPlacaMob(id)
	MyTact[id] = {TACT_ATTACK_H,SKILL_ALWAYS,KITE_NEVER,CAST_REACT,PUSH_NEVER,DEBUFF_NEVER,CLASS_BOTH,RESCUE_NEVER,-1,SNIPE_DISABLE,PackKS,2,CHASE_ALWAYS}
end

-- === Livro 10+ (Placas Iniciais) ===
AddPlacaMob(1015) -- Zumbi
AddPlacaMob(1076) -- Esqueleto
AddPlacaMob(1013) -- Lobo
AddPlacaMob(1025) -- Jibóia
AddPlacaMob(1055) -- Muka
AddPlacaMob(1019) -- Peco Peco
AddPlacaMob(1014) -- Esporo

-- === Livro 26+ ===
AddPlacaMob(1023) -- Guerreiro Orc
AddPlacaMob(1273) -- Senhora Orc
AddPlacaMob(1586) -- Gato de Folha
AddPlacaMob(1153) -- Orc Zumbi
AddPlacaMob(1152) -- Orc Esqueleto
AddPlacaMob(1133) -- Kobold (Machado)
AddPlacaMob(1134) -- Kobold (Martelo)
AddPlacaMob(1135) -- Kobold (Maça)
AddPlacaMob(1282) -- Cobold Arqueiro
AddPlacaMob(1188) -- Bongun
AddPlacaMob(1026) -- Munak
AddPlacaMob(1246) -- Cookie
AddPlacaMob(1265) -- Cookie Natalino

-- === Livro 51+ ===
AddPlacaMob(1213) -- Grande Orc
AddPlacaMob(1189) -- Orc Arqueiro
AddPlacaMob(1369) -- Grand Peco
AddPlacaMob(1408) -- Borboleta Sangrenta
AddPlacaMob(1410) -- Pessegueira Encantada
AddPlacaMob(1117) -- Druida Maligno
AddPlacaMob(1192) -- Alma Penada
AddPlacaMob(1383) -- Estrondo
AddPlacaMob(1072) -- Kaho
AddPlacaMob(1381) -- Grizzly
AddPlacaMob(1367) -- Labareda
AddPlacaMob(1503) -- Árvore Maldita
AddPlacaMob(1504) -- Dullahan
AddPlacaMob(1506) -- Mascarado
AddPlacaMob(1264) -- Tritão
AddPlacaMob(1065) -- Strouf
AddPlacaMob(1771) -- Vanberk
AddPlacaMob(1772) -- Isilla

-- === Livro 70+ ===
AddPlacaMob(1770) -- Echio
AddPlacaMob(1769) -- Agav
AddPlacaMob(1319) -- Congelador
AddPlacaMob(1318) -- Aquecedor
AddPlacaMob(1315) -- Agressor
AddPlacaMob(1314) -- Batedor
AddPlacaMob(1316) -- Soldado
AddPlacaMob(1384) -- Deletério Terrestre
AddPlacaMob(1385) -- Deletério Voador
AddPlacaMob(1379) -- Pesadelo Sombrio
AddPlacaMob(1382) -- Diabólico
AddPlacaMob(1505) -- Loli Ruri
AddPlacaMob(1507) -- Serial Killer
AddPlacaMob(1676) -- Venatu
AddPlacaMob(1677) -- Venatu
AddPlacaMob(1678) -- Venatu
AddPlacaMob(1679) -- Venatu
AddPlacaMob(1669) -- Dimik
AddPlacaMob(1670) -- Dimik
AddPlacaMob(1671) -- Dimik
AddPlacaMob(1672) -- Dimik
AddPlacaMob(1673) -- Dimik
AddPlacaMob(1668) -- Archdam
AddPlacaMob(1775) -- Yeti
AddPlacaMob(1778) -- Gazeti
AddPlacaMob(1777) -- Titã de Gelo

-- === Livro 91+ ===
AddPlacaMob(1714) -- Ferus Vermelho
AddPlacaMob(1717) -- Ferus Verde
AddPlacaMob(1713) -- Acidus Dourado
AddPlacaMob(1716) -- Acidus Azul
AddPlacaMob(1098) -- Anubis
AddPlacaMob(1867) -- Banshee
AddPlacaMob(1864) -- Massacre
AddPlacaMob(1865) -- Zumbi Dilacerado
AddPlacaMob(1292) -- Diabinho
AddPlacaMob(1837) -- Imp
AddPlacaMob(1370) -- Succubus
AddPlacaMob(1219) -- Cavaleiro do Abismo
AddPlacaMob(1374) -- Incubus
AddPlacaMob(1148) -- Medusa
AddPlacaMob(2024) -- Golem de Bradium
AddPlacaMob(1987) -- Centopéia
AddPlacaMob(1986) -- Tatacho
AddPlacaMob(1995) -- Pinguicula
AddPlacaMob(2015) -- Pinguicula Sombria
AddPlacaMob(1993) -- Naga
AddPlacaMob(1991) -- Vespa Vagalume
AddPlacaMob(1831) -- Salamandra
AddPlacaMob(1833) -- Kasa
AddPlacaMob(1830) -- Arqueiro Guardião
AddPlacaMob(1829) -- Espadachim Guardião
AddPlacaMob(1634) -- Seyren Windsor (Bio 3)
AddPlacaMob(1635) -- Eremes Guile (Bio 3)
AddPlacaMob(1636) -- Harword Alt-Eisen (Bio 3)
AddPlacaMob(1637) -- Margaretha Sorin (Bio 3)
AddPlacaMob(1638) -- Cecil Damon (Bio 3)
AddPlacaMob(1639) -- Kathryne Keyron (Bio 3)
AddPlacaMob(2221) -- Randel Lawrence (Bio 4)
AddPlacaMob(2222) -- Flamel Emule (Bio 4)
AddPlacaMob(2223) -- Celia Alde (Bio 4)
AddPlacaMob(2224) -- Chen Liu (Bio 4)
AddPlacaMob(2225) -- Gertie Wie (Bio 4)
AddPlacaMob(2226) -- Alphoccio Basil (Bio 4)
AddPlacaMob(2227) -- Trentini (Bio 4)
