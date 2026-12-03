# Encurtador de links

## Problema
Links longos quebram em mensagens, e-mails e materiais impressos, e não dá para medir quantas vezes eles foram acessados.

## Objetivo
Permitir que uma pessoa transforme uma URL longa em um link curto, compartilhe esse link e acompanhe quantos acessos ele recebeu.

## Usuários
- Criador de link: gera links curtos e acompanha os acessos
- Visitante: clica no link curto e chega ao destino

## Histórias
- Como criador, quero encurtar uma URL para compartilhar um link menor
- Como criador, quero escolher o código do link para usar um nome legível
- Como criador, quero ver quantos acessos meu link recebeu
- Como visitante, quero ser redirecionado ao destino sem passar por tela intermediária

## Requisitos funcionais
- RF-1: o sistema recebe uma URL de destino e devolve um link curto; cada pedido gera um link novo, com contador próprio, mesmo que a URL de destino já tenha sido encurtada antes
- RF-2: o código do link tem 7 caracteres alfanuméricos gerados automaticamente
- RF-3: o criador pode informar um código próprio, entre 4 e 20 caracteres, contendo apenas letras e números; maiúsculas e minúsculas são distintas ("Promo" e "promo" são códigos diferentes)
- RF-4: acessar o link curto existente redireciona para a URL de destino
- RF-5: cada acesso a um link válido incrementa o contador daquele link; o contador mede o total de acessos, incluindo repetições, e não o número de pessoas distintas
- RF-6: o criador pode definir uma data e hora de expiração para o link, em UTC; o link deixa de funcionar no instante indicado
- RF-7: o total de acessos de um link é público: qualquer pessoa que conheça o código pode consultá-lo
- RF-8: os links continuam válidos após reinício da aplicação

## Regras de negócio
- RN-1: o código do link é único em todo o sistema e nunca é reutilizado, mesmo após o link expirar
- RN-2: a URL de destino precisa usar http ou https
- RN-3: link expirado não redireciona e não conta acesso
- RN-4: o contador de acessos nunca diminui
- RN-5: a URL de destino não pode apontar para o próprio encurtador

## Casos de borda
- Código já em uso (inclusive por link expirado): recusar a criação e explicar o motivo
- Código inexistente no acesso: informar ao visitante, em mensagem legível, que o link não existe
- Link expirado no acesso: informar ao visitante, em mensagem legível e diferente da de link inexistente, que o link expirou
- URL de destino com mais de 2048 caracteres: recusar
- URL de destino apontando para o próprio encurtador: recusar
- Data e hora de expiração no passado: recusar na criação

## Fora do escopo
- Cadastro e login de usuários
- Domínio personalizado
- Relatório com origem geográfica do acesso
- Edição do destino de um link já criado
- Contagem de pessoas distintas ou filtragem de acessos automáticos

## Critérios de aceite
- Criar um link e acessá-lo redireciona para o destino informado
- Dois links não podem ter o mesmo código
- Encurtar a mesma URL duas vezes gera dois links distintos
- Os códigos "Promo" e "promo" podem coexistir como links diferentes
- Link com data de expiração vencida responde com a mensagem de link expirado e não incrementa o contador
- Código de link expirado não pode ser usado em um novo link
- Acessar um código inexistente responde com a mensagem de link inexistente
- Após reiniciar a aplicação, um link criado antes continua funcionando
