<div align="center">

<a href="https://aureumro.com/">
  <img src="docs/aureumro-4tools-banner.png" alt="AureumTools — Suíte Tudo-em-Um Oficial para AureumRO" width="100%" />
</a>

<br /><br />

[![Plataforma](https://img.shields.io/badge/Windows-.NET%204.7.2-D4AF37?style=for-the-badge&labelColor=120C03)](#compila%C3%A7%C3%A3o-e-testes)
[![Versão](https://img.shields.io/badge/Vers%C3%A3o-v3.1.0%20All--in--One-ECC861?style=for-the-badge&labelColor=120C03)](#funcionalidades-unificadas)
[![Idiomas](https://img.shields.io/badge/Idiomas-PT--BR%20%7C%20EN--US-A67E1A?style=for-the-badge&labelColor=120C03)](#interface-e-identidade-visual)

**Suíte oficial tudo-em-um em um único executável (`AureumTools.exe`) para o [AureumRO](https://aureumro.com/).**  
Reúne em um só aplicativo nativo Windows: **AureumTools** (Multi-Conta 3 em 1, Spammer, Autopot/Ygg, Auto-skill, Anti-debuffs, Macros, Montaria, AureumCollection, **AureumFarm**) + **AureumAI v3.1.5** (IA Lua para Homúnculos, Mercenários e Espíritos com Configurador Visual embutido) + **Auto-Voter** (Roleta Diária & Votação Automática 12h nativa via Edge/Chrome, sem Python).

</div>

---

## ✨ Funcionalidades Unificadas

### ⚔️ AureumTools (Combate, Multi-Conta 3 em 1 & AureumCollection)
- **Multi-Conta 3 em 1:** 3 contas independentes (`Conta 1 | Conta 2 | Conta 3`) em uma única janela.
- **AureumCollection:** Coleção de Cartas (28 coleções / 140 cartas) e Coleção de Mapas (311 mapas / 27 cidades com setas, drops e localizador de mapa atual).
- **Combate & Utilidades:** Autopot + Yggdrasil unificados, Spammer com prioridade de ações, Auto-skill por classe, Consumíveis (Comuns & ROPs), Anti-debuffs, Macros (Troca / Músicas / ATK×DEF), Montaria (Rédea), `@refresh` e Auto-Fuga.

### 💰 AureumFarm (Calculadora de Farm & Zeny/Hora Offline)
- **OCR 100% Nativo Offline (zero navegador):** lê o Zeny direto da janela do Ragnarok com prévia ampliada `3x`, ajuste automático de contraste (Otsu + polaridade auto) e filtro anti-glitch.
- **Seleção Visual na Tela + Mini-HUD:** arraste sobre a área desejada na tela (com coordenadas relativas ao cliente), adicione lucro de drops (`+ Loot`), pause automaticamente em cidades e exporte sessões para CSV.

### ❖ AureumAI v3.1.5 (Embutido)
- **Motor Lua 5.0/5.1 e Pacotes de Táticas embutidos** dentro de `AureumTools.exe` (`AI_main.lua`, `H_Extra.lua`, `M_Extra.lua`, `Placas_Eden_Tactics.lua`, `Cheffenia_Tactics.lua`, `BioLab_Tactics.lua`, `Instancias_Tactics.lua`, `Farm_AFK_Tactics.lua`).
- **Aba dedicada `AureumAI`:** detecção automática da pasta do AureumRO, instalação/atualização em `AI\USER_AI` com backup automático e servidor local integrado para o **Configurador Visual AureumAI** (sem pasta `app/` externa e sem janela CMD).

### ☑ Auto-Voter (AureumVoter 100% Nativo em C#)
- **Zero Python / Zero Playwright:** controla diretamente o **Microsoft Edge** ou **Google Chrome** instalado via Chrome DevTools Protocol (`ClientWebSocket`).
- **Aba dedicada `Auto-Voter` unificada (tela única):** tabela ao vivo de todas as contas com Roleta e cronômetro regressivo de Votos por segundo, botão **Sincronizar** (consulta o estado real em `aureumro.com` para cada conta), ajuste manual de horário (`Hora`), exclusão rápida (`✕` / `Excluir` / `Delete`), painel lateral retrátil (`Ocultar Painel`) de Agenda 12h + lembretes, console ao vivo e **Painel Web completo**.
- **Compatível com agendamento e linha de comando (CLI):**
  ```powershell
  AureumTools.exe --voter --headless --sem-pausa
  AureumTools.exe --voter --status
  AureumTools.exe --voter --ui
  AureumTools.exe --voter --so-votos --conta usuario1 usuario2
  ```

---

## 🛠️ Compilação e Testes

```powershell
# Restaurar pacotes NuGet e dependências de testes
nuget restore 4RTools.csproj -PackagesDirectory packages
dotnet restore tests/4RTools.Tests/4RTools.Tests.csproj

# Compilar em modo Release (gera único bin\Release\AureumTools.exe via Costura.Fody)
msbuild 4RTools.sln /p:Configuration=Release /p:Platform="Any CPU"

# Executar testes unitários (.NET + xUnit)
dotnet test tests/4RTools.Tests/4RTools.Tests.csproj -c Release

# Validar scripts Lua (Linux/CI)
cd EmbeddedAssets/AureumAI
lua5.1 ../../tests/AureumAI/run_tests.lua
```
