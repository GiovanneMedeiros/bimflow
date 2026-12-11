# Como contribuir

Obrigado pelo interesse! Sugestões, relatos de bug e pull requests são bem-vindos.

## Ambiente

- .NET 8 SDK
- Revit 2025 ou 2026 (só para testar o add-in; os testes do Core rodam em qualquer sistema)

```bash
dotnet test
dotnet build src/BimFlow.Revit -p:RevitVersion=2026
```

## Organização do código

- **`BimFlow.Core`**: toda regra de negócio. Não pode referenciar a API do Revit.
- **`BimFlow.Revit`**: só lê o modelo, chama o Core e grava o resultado em transações.
- **`BimFlow.Mcp`**: ferramentas expostas para agentes de IA.

Lógica nova vai no Core, sempre com teste.

## Pull requests

1. Crie uma branch a partir de `main` (`feat/nome-curto` ou `fix/nome-curto`).
2. Use [Conventional Commits](https://www.conventionalcommits.org/pt-br/): `feat:`, `fix:`, `docs:`, `test:`, `refactor:`, `ci:`.
3. Garanta que `dotnet test` passa e que o build não gera avisos (o projeto trata avisos como erros).
4. Descreva o que mudou e, se for visual, anexe um print ou GIF do Revit.

## Nova regra de verificação

1. Implemente `IValidationRule` (ou herde de `ElementRule`) em `src/BimFlow.Core/Validation/Rules.cs`.
2. Registre o tipo no `RuleSetLoader`.
3. Adicione testes em `tests/BimFlow.Core.Tests/ValidationTests.cs`.
4. Documente no README e no `rules.json`.
