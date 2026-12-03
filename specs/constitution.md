# Constituição do projeto

## Stack
- .NET 10, C#, Minial API
- Persistência e PostgresSQL via EF Core
- testes com xUnit

## Arquitetura
- Endpoint não acessa banco diretamente, sempre via serviço de aplicação
- Regra de negócio nãao vive no endpoit nem em handler HTTP
- Nenhuma dependência nova entra sem justificativa escrita no plano

## Qualidade
- Toda regra de negocio precisa ter teste unitário
- Todo endpoint precisa ter ao mesno um teste de integração de caminho feliz
- Erro de validação sempre retorna 400 com ProblemDetails

## Converções
- Nomes de classe e arquivo em ingles, mensagens de erro em português
- Commit no formato: tipo(escopo): descrição, com o identificado do requisito

## Governança
- Se o plano contradir a constituição, quem muda é o plano
- Se a contiuição precisa mudar, muda em commit separado