# Riscos para as pessoas

> **Rascunho para a escola e a SECTI aprovarem.** Versão curta do relatório de impacto (LGPD, arts. 5º, XVII, e 38). Foi escrita porque o projeto lida com menores de 18 anos.

**O que o projeto faz com dados:** veja [1-usos-dos-dados.md](1-usos-dos-dados.md).

| O que pode dar errado | Quem sofre | O que o sistema já faz | O que a equipe precisa fazer |
|---|---|---|---|
| Alguém de fora ler telefone ou endereço | Quem doa e quem participa | Senha para entrar, bloqueio depois de tentativas erradas, contatos fechados para a equipe depois do prazo | Não dividir acesso. Desligar quem saiu no mesmo dia |
| Menor inscrito sem o responsável saber | Menores de 18 anos | Pergunta se tem 18 anos, exige nome e contato do responsável, confere a idade mínima quando a escola define uma e mostra em vermelho quem está sem a ficha assinada | Conferir a ficha antes da oficina. Sem ficha, falar com o responsável |
| Foto de quem não autorizou | Todos, mais ainda menores | Mostra quem autorizou, ao lado do lugar de anexar | Conferir foto por foto. Na dúvida, não anexar nem publicar |
| Descobrir quem deu uma nota ou opinião | Estudantes e participantes | Não pede nome, não grava a hora e só mostra resultado depois de encerrar, com três respostas ou mais | Recolher o papel em caixa fechada. Não olhar enquanto a pessoa responde |
| Descobrir pelo site quem vai à oficina | Quem participa | A resposta é igual quando o nome já está na lista, e o site só diz “últimas vagas” ou “vagas esgotadas”, sem o número | Estranhar nomes falsos em sequência. Quem já sabe o nome ainda pode descobrir se enviar vários deles e observar as vagas acabarem |
| Dados guardados para sempre | Todos | Lembra uma semana antes do fim do prazo dos contatos e mantém só as 8 cópias mais novas | Definir os prazos com a SECTI. Apagar o banco antigo guardado em `dados/copias` depois de restaurar, com o arquivo `-wal` se houver. Cuidar também do papel |
| Perder ou roubarem o computador ou uma cópia | Todos | O banco não tem senha própria: quem tem o arquivo lê os dados | Ligar a criptografia do disco e usar pendrive cifrado |
| Apagar ou mostrar dados a quem fingiu ser outra pessoa | Todos | Busca só para a coordenação, com registro de que houve busca | Conferir quem pede antes de mostrar ou apagar. Veja [4-pedidos.md](4-pedidos.md) |

**Risco que sobra:** _a escola e a SECTI preenchem depois de conferir a tabela._

- [ ] Prazos de guarda definidos
- [ ] Criptografia do disco ligada no computador do projeto
- [ ] Equipe leu e assinou o termo de acesso aos dados
- [ ] Encarregado de dados da SECTI conferiu estas folhas

Aprovado por: ______________________ Data: ____/____/______
