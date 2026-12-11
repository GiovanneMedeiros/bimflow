# Decisões técnicas

Registro curto das principais escolhas do projeto e do porquê de cada uma.

## 1. Separar a lógica (Core) da API do Revit

**Contexto.** A API do Revit só funciona dentro do Revit. Código que mistura regra de negócio com chamadas à API só pode ser testado abrindo o Revit manualmente.

**Decisão.** O add-in converte elementos em `ElementInfo` (um record simples, em unidades métricas) e devolve o resultado ao Revit. Todas as decisões ficam em `BimFlow.Core`, que não referencia o Revit.

**Consequência.** Os testes rodam em segundos em qualquer sistema operacional e no CI. O add-in fica fino e fácil de revisar.

## 2. Planejar → confirmar → executar

**Decisão.** Toda operação que altera o modelo tem dois passos. Um *planner* puro calcula o que vai mudar (`SheetPlanner.Plan`, `NumberingPlanner.Plan`), e um serviço aplica o plano numa transação.

**Consequência.** O usuário vê uma prévia antes de confirmar. O agente de IA ganha um modo `dry_run` sem código extra, e os testes verificam o plano sem precisar do Revit.

## 3. Chaves de categoria em vez de nomes traduzidos

**Contexto.** Em um Revit em português a categoria se chama "Paredes"; em inglês, "Walls".

**Decisão.** As regras usam `BuiltInCategory` (`OST_Walls`). Parâmetros aceitam vários nomes (`["Mark", "Marca"]`).

## 4. Ponte TCP local + ExternalEvent

**Contexto.** O servidor MCP é um processo separado, iniciado pelo cliente de IA. A API do Revit só pode ser chamada na thread principal.

**Alternativas.**
- *HttpListener:* no Windows, exige permissão de administrador (URL ACL) para escutar uma porta.
- *Named pipes:* funcionam, mas o TCP em loopback é mais simples de testar em qualquer SO.

**Decisão.** `TcpListener` em `127.0.0.1`, com mensagens JSON delimitadas por linha. Os pedidos entram numa `ConcurrentQueue` e são executados por um `IExternalEventHandler`.

**Segurança.**
- Só aceita conexões locais, e só depois que o usuário liga a ponte.
- Usa um token de 256 bits por sessão, num arquivo em `%APPDATA%` (acessível apenas ao usuário logado), comparado com `CryptographicOperations.FixedTimeEquals`.
- Aceita apenas uma lista fechada de comandos, sem execução de código arbitrário.
- Comandos de escrita são simulação por padrão.

## 5. Uma transação por operação

Cada ferramenta abre uma única `Transaction` nomeada ("BimFlow - Gerar pranchas"). Se der erro no meio, o Revit desfaz tudo, e o usuário desfaz a operação inteira com um Ctrl+Z.

## 6. Numeração em duas passadas

Trocar diretamente 101 ↔ 102 deixaria dois ambientes com o mesmo número por um instante. Por isso, primeiro todos os ambientes que vão mudar recebem um número temporário único, e só depois o definitivo.

## 7. Regras em JSON

O padrão muda de escritório para escritório. As regras ficam em `rules.json`, ao lado da DLL, e são relidas a cada verificação. Um JSON inválido gera uma mensagem dizendo qual regra e qual campo estão errados. Expressões regulares têm timeout, para uma regra mal escrita não travar o Revit.
