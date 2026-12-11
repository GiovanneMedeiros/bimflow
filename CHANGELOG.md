# Changelog

Formato baseado em [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/). Versionamento [SemVer](https://semver.org/lang/pt-BR/).

## [0.1.0] - 2026-12-11

### Adicionado
- **Gerar Pranchas:** uma prancha com planta baixa por pavimento, com numeração e nome padronizados.
- **Numerar Ambientes:** numeração por pavimento em ordem de leitura da planta, com prévia.
- **Verificar Modelo:** regras configuráveis em `rules.json` (material, marca obrigatória e única, nomenclatura, ambientes nomeados), seleção dos elementos com problema e relatório CSV.
- **Exportar Quantitativos:** CSV com contagem, área, volume e comprimento por categoria, tipo e pavimento.
- **Agente IA:** ponte local com token de sessão e servidor MCP com 8 ferramentas para agentes de IA.
- Testes unitários do Core e CI no GitHub Actions (Revit 2025 e 2026).
