# Tarefas

| ID | Tarefa | Origem | Depende de | Concluída quando |
| --- | --- | --- | --- | --- |
| T-1 | Criar projeto e estrutura de pastas | Constituição: Stack (.NET 10, Minimal API, EF Core, xUnit) | | Projeto compila |
| T-2 | Modelar a entidade link e a migração | RF-1, RF-8, D-1, D-6 | T-1 | Migração aplica no banco |
| T-3 | Gerar código aleatório de 7 caracteres | RF-2, D-3 | T-1 | Teste unitário cobre formato e alfabeto |
| T-4 | Validar URL de destino no LinkService | RN-2, RN-5, D-7, borda 2048 | T-1 | Testes unitários cobrem http, https, inválidos, mais de 2048 caracteres e URL apontando para o host do encurtador |
| T-5 | Criar link com código automático | RF-1 | T-2, T-3, T-4 | Teste de integração cria e retorna 201; teste cobre que a mesma URL encurtada duas vezes gera dois links com códigos distintos |
| T-6 | Aceitar código próprio com unicidade | RN-1, D-4 | T-5, T-10 | Teste de integração cria com código próprio; código duplicado retorna 409 com ProblemDetails; teste unitário cobre a checagem de unicidade do serviço |
| T-7 | Redirecionar por código | RF-4 | T-5 | Teste de integração retorna 302 |
| T-8 | Incrementar contador de forma atômica | RF-5, RN-4, D-2 | T-7 | Teste concorrente não perde contagem |
| T-9 | Endpoint público de estatísticas | RF-7, D-5 | T-5 | Teste de integração retorna 200 com o total de acessos, sem header; código inexistente retorna 404 |
| T-10 | Validar código próprio | RF-3, D-6 | T-1 | Testes unitários cobrem tamanho de 4 a 20 e apenas letras e números; teste mostra que "Promo" e "promo" coexistem como links diferentes |
| T-11 | Aceitar expiração na criação | RF-6, borda expiração no passado | T-5 | Teste unitário recusa data no passado; teste de integração cria link com expiresAtUtc válido e retorna 201 |
| T-12 | Bloquear redirecionamento e contagem de link expirado | RN-3, RF-6 | T-7, T-11 | Testes unitário e de integração: link expirado retorna 410, não redireciona e não incrementa o contador; o limite vale no instante indicado |
| T-13 | Manter reservado o código de link expirado | RN-1, borda código em uso | T-6, T-11 | Teste de integração: criar link com código de link expirado retorna 409 |
| T-14 | Mensagens legíveis de link inexistente e expirado | borda código inexistente, borda link expirado | T-7, T-12 | Teste de integração: 404 e 410 trazem mensagens em português, legíveis e diferentes entre si |
| T-15 | Traduzir erros de validação em 400 com ProblemDetails | Constituição: Qualidade (erro de validação retorna 400 com ProblemDetails) | T-4, T-10, T-11 | Teste de integração cobre 400 com ProblemDetails e mensagem em português para URL inválida, código fora do formato e expiração no passado |
| T-16 | Garantir persistência após reinício | RF-8, critério de aceite de reinício | T-7 | Teste de integração recria o host, mantém o banco e o link criado antes continua redirecionando |

## Segunda fase (fora do escopo atual)
- B-1: cache em memória dos links mais acessados. Exige requisito de desempenho na spec e decisão no plano que respeite a expiração exata (RN-3) e o contador (RN-4)
