# Guia do usuário

Depois de instalado, o BimFlow aparece como uma aba própria na faixa de opções do Revit.

## Gerar Pranchas

1. Abra o projeto e clique em **Gerar Pranchas**.
2. Confira a lista de pranchas que serão criadas e clique em **Sim**.

Pavimentos que já têm uma prancha com o mesmo nome são ignorados, e números já usados são pulados. O projeto precisa ter ao menos uma família de carimbo carregada.

## Numerar Ambientes

Numera por pavimento (do mais baixo para o mais alto), de cima para baixo e da esquerda para a direita na planta: 101, 102... no 1º pavimento, 201, 202... no 2º.

A prévia mostra o número antigo e o novo de cada ambiente. Nada muda até você confirmar, e tudo pode ser desfeito com Ctrl+Z.

## Verificar Modelo

Roda as regras do arquivo `rules.json` (fica na pasta do plugin). Ao final:

- os elementos com problema ficam **selecionados** no Revit;
- um relatório CSV é salvo em `Documentos\BimFlow`.

Para mudar as regras, edite o `rules.json`. Não precisa reiniciar o Revit.

## Exportar Quantitativos

Gera um CSV em `Documentos\BimFlow` com contagem, área, volume e comprimento por categoria, tipo e pavimento. O botão **Abrir no Excel** abre o arquivo direto.

## Agente IA

1. Clique em **Agente IA** (o botão muda para "ligado").
2. Abra o Claude Desktop com o servidor `bimflow` configurado (veja o README).
3. Pergunte em português, por exemplo:
   - "Faz um resumo do modelo."
   - "Quantas janelas tem no térreo?"
   - "Verifica o modelo e seleciona as portas com problema."
   - "Quais pranchas estão faltando? Cria elas."

Antes de alterar o modelo, o agente sempre mostra o que vai fazer e pede sua confirmação. Para desligar, clique de novo em **Agente IA**.

## Problemas comuns

| Mensagem | Solução |
|---|---|
| "Não consegui falar com o Revit" | Abra o Revit com um projeto e ligue o **Agente IA**. |
| "A porta 5577 já está em uso" | Outro Revit com o BimFlow está aberto. Feche-o ou desligue o agente nele. |
| "O Revit não respondeu a tempo" | Feche janelas abertas no Revit (elas bloqueiam comandos externos). |
| "Problema no arquivo de regras" | A mensagem indica a regra e o campo com erro no `rules.json`. |
