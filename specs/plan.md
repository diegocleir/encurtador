# Plano técnico

## Contexto
Implementa a especificação do encurtador de links, respeitando a constituição do projeto.

## Arquitetura
- API HTTP em Minimal API, um arquivo de endpoints por recurso
- Camada de aplicação com LinkService, dona das regras RN-1 a RN-5, inclusive as validações de URL e de código
- Camada de dados em EF Core e um repositório por agregado
- Endpoint só faz o binding da entrada, chama o serviço e traduz o resultado em resposta

## Decisões
- D-1: PostgreSQL em produção, conforme a constituição, e SQLite apenas nos testes automatizados. O RF-8 exige persistência entre reinícios, atendida pelo PostgreSQL. O SQLite nos testes dá execução rápida e sem infraestrutura, mas pode esconder diferenças entre os bancos, como a collation do índice do código (ver D-6); por isso o teste concorrente da T-8 e o da unicidade da T-6 também devem rodar contra PostgreSQL quando houver ambiente disponível
- D-2: contador incrementado por UPDATE atômico no banco, e não lido e reescrito na aplicação, para atender a RN-4 sob acesso concorrente
- D-3: código do link gerado com alfabeto sem caracteres ambíguos, para reduzir erro de digitação em link lido em voz alta. Vale só para códigos automáticos; códigos próprios aceitam qualquer letra e número (RF-3)
- D-4: unicidade do código garantida por índice único no banco, além da checagem no serviço, porque a checagem sozinha tem corrida
- D-5: o endpoint de estatísticas é público, sem chave nem header, conforme o RF-7
- D-6: o índice único de Code usa collation sensível a maiúsculas e minúsculas, para que "Promo" e "promo" coexistam (RF-3)
- D-7: a RN-5 compara o host da URL de destino com o host base configurado do encurtador (opção BaseUrl), e não com o host da requisição

## Dependências
- Provider EF Core para PostgreSQL (Npgsql.EntityFrameworkCore.PostgreSQL): exigido pela constituição, que manda PostgreSQL via EF Core
- Provider EF Core para SQLite (Microsoft.EntityFrameworkCore.Sqlite), só no projeto de testes: banco em memória rápido para os testes, conforme D-1
- Microsoft.AspNetCore.Mvc.Testing, só no projeto de testes: sobe a API em memória para os testes de integração exigidos pela constituição (um por endpoint)
- Microsoft.EntityFrameworkCore.Design, só no projeto da API: ferramenta de geração de migrações do EF Core (T-2)
- Nenhuma outra dependência nova

## Modelo de dados
Link
- Id, Code (único, collation sensível a maiúsculas e minúsculas), TargetUrl, CreatedAtUtc, ExpiresAtUtc (nulo), AccessCount

## Contratos
- POST /api/links entrada: targetUrl, code opcional, expiresAtUtc opcional
- POST /api/links saída: 201 com shortUrl e code
- POST /api/links erros:
  - 400 com ProblemDetails e mensagem em português, para URL inválida, URL acima de 2048 caracteres, URL apontando para o próprio encurtador, código fora do formato e expiração no passado
  - 409 com ProblemDetails e mensagem em português explicando o motivo, para código já em uso (inclusive de link expirado)
- GET /{code} redireciona com 302
- GET /{code} erros: 404 com mensagem legível em português de link inexistente, ou 410 com mensagem legível em português, diferente da anterior, de link expirado
- GET /api/links/{code}/stats é público e devolve o total de acessos; 404 se o código não existe

## Riscos
- Concorrência na criação de código próprio, mitigada por D-4
- Diferença de comportamento entre SQLite (testes) e PostgreSQL (produção), mitigada pelos testes em PostgreSQL descritos em D-1
- Crescimento da tabela de links sem política de limpeza, fora de escopo por ora
