# SolidAPI
Central de comunicação para aparelhos inteligentes e provar que funciona com um sistema de rega que se gere sozinho.

## Documentação da API

O contrato da API está em `SolidApi/Docs/openapi.yaml` e é o documento principal do Swagger UI (`http://localhost:8765/swagger`). O seletor tem também o documento gerado a partir do código, para confirmar o que já está implementado.

**Regra do grupo:** quem mudar uma rota atualiza também o `openapi.yaml`. As operações marcadas com "POR IMPLEMENTAR" perdem a marca quando ficarem feitas.
