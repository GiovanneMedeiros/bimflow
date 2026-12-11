# Roteiro para gravar a demonstração

Grave depois de testar tudo no Revit. Use um projeto pequeno e limpo, com 2 ou 3 pavimentos, alguns ambientes, portas e janelas. Deixe **de propósito** alguns problemas para o verificador encontrar: uma porta sem Marca, duas portas com a mesma Marca, uma parede sem material.

Ferramentas gratuitas: **ScreenToGif** para os GIFs e **OBS Studio** para o vídeo.

## GIFs para o README (5–10 s cada, salvar em `docs/img/`)

| Arquivo | O que mostrar |
|---|---|
| `pranchas.gif` | Clicar em Gerar Pranchas → prévia → Sim → navegador de projeto com as pranchas novas. |
| `numeracao.gif` | Planta com ambientes sem número → Numerar Ambientes → prévia → números aparecendo. |
| `verificacao.gif` | Verificar Modelo → janela com os problemas → elementos selecionados em azul na vista. |
| `quantitativos.gif` | Exportar Quantitativos → Abrir no Excel → planilha com m², m³. |
| `agente.gif` | Claude Desktop respondendo uma pergunta sobre o modelo. |

Depois, no README, troque o bloco comentado da demonstração pelos GIFs.

## Vídeo para o LinkedIn (60–90 s, tela dividida: Claude à esquerda, Revit à direita)

1. **0–5 s:** texto na tela: "Conversando com o Revit em português".
2. **5–20 s:** "Faz um resumo do modelo." O Claude lista os pavimentos e as quantidades.
3. **20–35 s:** "Quantas portas tem no térreo?" O Claude responde com o total e os tipos.
4. **35–55 s:** "Verifica se o modelo está no padrão e seleciona os problemas." O Claude explica os erros e os elementos ficam selecionados no Revit.
5. **55–75 s:** "Cria as pranchas que faltam." O Claude mostra o plano e pede confirmação; você responde "pode criar" e as pranchas aparecem no Revit.
6. **75–90 s:** texto na tela: "Código aberto: github.com/GiovanneMedeiros/bimflow · C# · Revit API · MCP".

Dicas: aumente a fonte do Claude Desktop, esconda abas e notificações, e grave em 1080p. Sem narração, só texto na tela em momentos-chave.
