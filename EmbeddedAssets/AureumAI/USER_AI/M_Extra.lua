---------------------------------------------------------------------
-- AureumAI - Extensões e Otimizações para Assistente (M_Extra.lua)
-- Carregado automaticamente ao final de AI_M.lua pelo AzzyAI original.
-- Garante detecção correta de contexto Mercenário/Espírito (/merai)
-- mesmo em clientes modernos onde GetV(V_HOMUNTYPE, id) retorna 0
-- em vez de nil (o que fazia o AzzyUtil.lua confundir Mercenário com
-- Homúnculo e desativar todas as habilidades!).
-- Compatível com Lua 5.0 e Lua 5.1.
---------------------------------------------------------------------

AureumIsMercContext = 1
TypeString = "M"

function IsHomun(myid)
	return 0
end

pcall(function() dofile("./AI/USER_AI/H_Extra.lua") end)
