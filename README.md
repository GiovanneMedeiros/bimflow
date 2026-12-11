# BimFlow — automações para Revit com agente de IA

![CI](https://github.com/GiovanneMedeiros/bimflow/actions/workflows/ci.yml/badge.svg)
![.NET 8](https://img.shields.io/badge/.NET-8-512BD4)
![Revit 2025 | 2026](https://img.shields.io/badge/Revit-2025%20%7C%202026-0696D7)
![MCP](https://img.shields.io/badge/IA-Model%20Context%20Protocol-D97757)
![Licença MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-green)

Plugin para Autodesk Revit, escrito em C#, que automatiza tarefas repetitivas de modelagem e documentação. Também deixa um agente de IA (como o Claude) consultar e operar o modelo conversando em português.

> "Quantas portas tem no 2º pavimento?"
> "Verifica se o modelo está no padrão e me mostra os problemas."
> "Cria as pranchas que estão faltando."

<!-- Grave um GIF curto de cada ferramenta (ScreenToGif é gratuito), salve em docs/img/ e descomente:
![demonstração](docs/img/demo.gif)
-->

---

## Ferramentas

| Botão | O que faz | Tempo manual → com o plugin |
|---|---|---|
| **Gerar Pranchas** | Cria uma prancha com planta baixa centralizada para cada pavimento que ainda não tem, com numeração e nome padronizados (`ARQ-01 · PLANTA BAIXA - TÉRREO`). | minutos por pavimento → 1 clique |
| **Numerar Ambientes** | Numera os ambientes por pavimento, na ordem de leitura da planta (101, 102, 103...). Mostra a prévia antes de aplicar. | varia → 1 clique |
| **Verificar Modelo** | Confere o modelo contra regras do escritório e **seleciona** os elementos com problema. Gera um relatório CSV. | revisão visual → segundos |
| **Exportar Quantitativos** | Gera um CSV com contagem, área (m²), volume (m³) e comprimento (m) por categoria, tipo e pavimento. Abre direto no Excel. | tabelas manuais → 1 clique |
| **Agente IA** | Liga uma ponte local que permite a um agente de IA usar todas as ferramentas acima via [MCP](https://modelcontextprotocol.io). | — |

### Regras do Verificador (configuráveis em `rules.json`)

| Código | Regra |
|---|---|
| BF001 | Paredes, pisos e coberturas precisam ter material |
| BF002 | Portas e janelas precisam ter Marca preenchida |
| BF003 | A Marca não pode se repetir (evita erro no quadro de esquadrias) |
| BF004 | O nome do tipo de porta/janela deve ter as dimensões (ex.: `P1 - 80x210`) |
| BF005 | Ambientes precisam ter nome |

As regras ficam num JSON ao lado do plugin. Cada escritório ajusta o padrão sem recompilar nada.

---

## Arquitetura

```mermaid
flowchart LR
    subgraph Revit["Revit (Windows)"]
        UI["Botões na faixa de opções"] --> S["Serviços<br/>(SheetService, ValidationService...)"]
        Q["Fila + ExternalEvent<br/>(thread do Revit)"] --> S
        B["Ponte TCP local<br/>127.0.0.1 + token"] --> Q
        S --> X["ElementExtractor<br/>Revit → ElementInfo"]
    end
    S --> C["BimFlow.Core<br/>regras, numeração, pranchas,<br/>quantitativos, CSV"]
    M["BimFlow.Mcp<br/>servidor MCP (stdio)"] -->|JSON por linha| B
    M --> C
    IA["Cliente de IA<br/>(Claude Desktop, VS Code...)"] -->|MCP| M
    T["Testes xUnit + CI"] --> C
```

| Projeto | Responsabilidade | Depende do Revit? |
|---|---|---|
| `BimFlow.Core` | Toda a lógica: regras de verificação, numeração, planejamento de pranchas, quantitativos, exportação CSV e o protocolo da ponte. | **Não**, por isso é 100% testável |
| `BimFlow.Revit` | Add-in: lê o modelo, chama o Core e grava as alterações em transações. | Sim |
| `BimFlow.Mcp` | Servidor MCP que expõe as ferramentas para agentes de IA. | Não |
| `BimFlow.Core.Tests` | Testes unitários (xUnit). | Não |

### Decisões técnicas

- **Lógica separada da API do Revit.** O add-in só faz duas coisas: converte elementos do Revit em objetos simples (`ElementInfo`) e aplica o resultado. As decisões (que prancha criar, qual número dar, o que é erro) ficam no Core. Isso permite testar tudo em segundos, sem abrir o Revit, e rodar os testes no GitHub Actions.
- **Planejar antes de executar.** Toda ferramenta que altera o modelo primeiro gera um *plano* (`SheetPlan`, `NumberingResult`), mostrado ao usuário para confirmação. O mesmo plano vira o modo `dry_run` do agente de IA.
- **Independente de idioma.** As regras usam a chave da categoria (`OST_Walls`), não o nome traduzido ("Paredes"). Os parâmetros aceitam nomes alternativos (`Mark` / `Marca`). Assim funciona no Revit em português e em inglês.
- **Thread do Revit respeitada.** A API do Revit só pode ser usada na thread principal. Os pedidos do agente chegam pela rede em outra thread, entram numa fila e são executados via `ExternalEvent` quando o Revit está livre.
- **Segurança da ponte.** Escuta só em `127.0.0.1`, fica desligada até o usuário ativar, e exige um token aleatório de 256 bits gravado num arquivo que só o usuário logado lê (comparado em tempo constante). Comandos que alteram o modelo são simulação por padrão: o agente precisa mostrar o plano e pedir confirmação.
- **Transações atômicas.** Cada operação roda numa única transação: se algo falha, nada fica pela metade, e o usuário desfaz tudo com um único Ctrl+Z.
- **Numeração em duas passadas.** Para trocar 101 ↔ 102 sem criar números repetidos no meio do caminho, os ambientes recebem primeiro um número temporário.
- **CSV para o Excel brasileiro.** Separador `;`, vírgula decimal, UTF-8 com BOM e proteção contra *CSV injection*.

Mais detalhes em [docs/decisoes-tecnicas.md](docs/decisoes-tecnicas.md).

---

## Usando com um agente de IA

1. Instale o plugin (abaixo).
2. No Revit, abra um projeto e clique em **BimFlow → Agente IA**.
3. No Claude Desktop, adicione o servidor em `claude_desktop_config.json`:

```json
{
  "mcpServers": {
    "bimflow": { "command": "C:\\Users\\SEU-USUARIO-DO-WINDOWS\\AppData\\Local\\BimFlow\\mcp\\BimFlow.Mcp.exe" }
  }
}
```

4. Converse com o modelo.

| Ferramenta MCP | Altera o modelo? |
|---|---|
| `revit_model_summary` | não |
| `revit_list_levels` | não |
| `revit_count_elements` | não |
| `revit_validate_model` | não |
| `revit_get_quantities` | não |
| `revit_select_elements` | não (só seleciona) |
| `revit_create_sheets` | **sim**, com `dry_run` padrão |
| `revit_number_rooms` | **sim**, com `dry_run` padrão |

---

## Instalação

Requisitos: Windows, Revit 2025 ou 2026, [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

**Opção 1 — pacote pronto:** baixe o `.zip` da sua versão do Revit na página de [Releases](https://github.com/GiovanneMedeiros/bimflow/releases).

**Opção 2 — a partir do código:**

```powershell
git clone https://github.com/GiovanneMedeiros/bimflow.git
cd bimflow
.\scripts\install.ps1 -RevitVersion 2026
```

O script compila, copia o add-in para `%APPDATA%\Autodesk\Revit\Addins\2026` e publica o servidor MCP.

> Estudantes têm licença educacional gratuita do Revit no [Autodesk Education](https://www.autodesk.com/education/edu-software/overview).

## Desenvolvimento

```bash
dotnet test                       # roda os testes (funciona em Windows, Linux e macOS)
dotnet build src/BimFlow.Revit -p:RevitVersion=2025
```

Os testes cobrem regras de verificação, leitura do `rules.json` (incluindo mensagens de erro), numeração, planejamento de pranchas, quantitativos, CSV, aliases de categoria e o protocolo da ponte.

## Roadmap

- [ ] Ícones na faixa de opções
- [ ] Janela de configuração (WPF) para formato de numeração e prefixo de pranchas
- [ ] Regras novas: vistas sem prancha, elementos em workset errado, famílias não usadas
- [ ] Exportação `.xlsx` nativa
- [ ] Testes de integração dentro do Revit
- [ ] Instalador `.msi`

## Contribuindo

Veja o [guia de contribuição](CONTRIBUTING.md), o [changelog](CHANGELOG.md) e a [política de segurança](SECURITY.md).

## Licença

[MIT](LICENSE)
