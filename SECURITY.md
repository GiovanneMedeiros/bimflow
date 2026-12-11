# Segurança

## Modelo de segurança da ponte do agente de IA

- Desligada por padrão: só aceita conexões depois que o usuário clica em **Agente IA** no Revit.
- Escuta apenas em `127.0.0.1` (nenhuma conexão externa à máquina).
- Cada sessão gera um token aleatório de 256 bits, gravado em `%APPDATA%\BimFlow\bridge.token` (legível só pelo usuário logado) e apagado ao desligar. A comparação é feita em tempo constante.
- Aceita uma lista fechada de comandos. Não há execução de código arbitrário.
- Comandos que alteram o modelo são simulação por padrão (`dry_run = true`).

## Reportar uma vulnerabilidade

Não abra uma issue pública. Use a aba **Security → Report a vulnerability** deste repositório.
