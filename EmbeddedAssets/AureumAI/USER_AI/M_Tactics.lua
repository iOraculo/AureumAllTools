---------------------------------------------------------------------
-- AureumAI - Táticas do Assistente / Mercenário (M_Tactics.lua)
---------------------------------------------------------------------
MyTact={}

local DefaultKS = KS_NEVER
if AllowKS == 1 or AllowKS == 2 then
	DefaultKS = KS_ALWAYS
end

MyTact[0]={TACT_ATTACK_M,SKILL_ALWAYS,KITE_NEVER,CAST_REACT,PUSH_SELF,DEBUFF_NEVER,CLASS_BOTH,RESCUE_RETAINER,-1,SNIPE_OK,DefaultKS,1,CHASE_NORMAL} -- Padrão
MyTact[10]={TACT_REACT_M,SKILL_ALWAYS,KITE_REACT,CAST_REACT,PUSH_SELF,DEBUFF_NEVER,CLASS_BOTH,RESCUE_NEVER,-1,SNIPE_OK,KS_NEVER,1,CHASE_NORMAL} -- Invocação Padrão
MyTact[11]={TACT_REACT_M,SKILL_NEVER,KITE_NEVER,CAST_PASSIVE,PUSH_NEVER,DEBUFF_NEVER,CLASS_BOTH,RESCUE_NEVER,-1,SNIPE_OK,KS_NEVER,1,CHASE_NORMAL} -- Planta Detectada Automaticamente
TactLastSavedDate        = "27/11/2026 00:00:00"